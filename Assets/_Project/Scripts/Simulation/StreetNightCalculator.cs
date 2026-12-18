using System;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    // Sokak hilesi çözümleyici (ARCHITECTURE §5.5, IStreetNightCalculator).
    // Yakalanma riski (D-27 + BAL18-04): BALANCE Bölüm 3 oyun-bazlı tabanlar canlıdır —
    // risk = taban(oyun) x ödemeÖlçeği(Shell) x (1 + bahis/250) x kaliteÇarpanı x
    // dikkat/beceri/zorluk düzeltmeleri; Poor kalitede FailSpike eklenir. Nötr girdi
    // (dikkat 0,5; beceri 3; oyun zorluğu) tabanları bire bir verir; yüksek bahis
    // (1 + bahis/250) ve beceri 1 (x1,15) riski hissedilir biçimde yükseltir. Eski
    // toplamsal katsayı sabitleri uyumluluk için korunur; canlı formül tabanları kullanır.
    public class StreetNightCalculator : IStreetNightCalculator
    {
        public const float DifficultyRiskPerPoint = 0.015f;
        public const float BetRiskMax = 0.20f;
        public const float AttentionRiskMax = 0.15f;
        public const float SkillReductionMax = 0.12f;
        public const float ReflexReductionMax = 0.10f;
        public const float FailSpike = 0.06f;
        public const float MinCatchRisk = 0.01f;
        public const float MaxCatchRisk = 0.85f;

        // BALANCE Bölüm 3 + BAL18-04 yakalanma tabanları (başarılı hile denemesi başına).
        // Eski değerler (0,025/0,020/0,045/0,015) hile EV'sini bahsin %33-122'sine
        // çıkarıyordu; yeni tabanlar + %25 bahis kaybı + tüm gece neti cezasıyla
        // ($25, beceri 1, Good) efektif risk Hi-Lo ~%5,8 · Barbut ~%4,4 ·
        // Shell ~%12,2 · Yüksek kart ~%3,6 olur.
        public const float CatchBaseHiLo = 0.040f;
        public const float CatchBaseStreetCraps = 0.030f;
        public const float CatchBaseShellGame = 0.065f;
        public const float CatchBaseHighCard = 0.025f;
        // BAL18-04: yüksek ödemeli Shell (3,15x) hilesi kazanç çarpanıyla ölçeklenir:
        // 1 + (3,15 - 2) / 4 = 1,2875. Diğer oyunlarda ölçek 1'dir.
        public const float ShellPayoutRiskScale = 1.2875f;
        public const float PerfectQualityMultiplier = 0.85f;
        public const float GoodQualityMultiplier = 1.15f;
        public const float PoorQualityMultiplier = 2.2f;
        private const float PerfectQualityThreshold = 0.95f;

        public static float GetCatchBase(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.StreetCraps: return CatchBaseStreetCraps;
                case GameKind.ShellGame: return CatchBaseShellGame;
                case GameKind.HighCard: return CatchBaseHighCard;
                default: return CatchBaseHiLo;
            }
        }

        public static float CalculateCatchRisk(StreetCheatInput input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            float quality = Clamp01(input.ReflexQuality);
            float qualityMultiplier;
            bool poor;
            if (quality >= PerfectQualityThreshold)
            {
                qualityMultiplier = PerfectQualityMultiplier;
                poor = false;
            }
            else if (quality >= StreetCheatTiming.SuccessQualityThreshold)
            {
                qualityMultiplier = GoodQualityMultiplier;
                poor = false;
            }
            else
            {
                qualityMultiplier = PoorQualityMultiplier;
                poor = true;
            }
            float betFactor = 1f + Math.Max(0, input.Bet) / (float)StreetGameRules.BetRiskReference;
            // Nötr noktalar: dikkat 0,5 -> x1,0; beceri 3 -> x1,0.
            float attentionFactor = 0.75f + 0.5f * Clamp01(input.OpponentAttention);
            int skill = input.CheatSkill < 1 ? 1 : (input.CheatSkill > 5 ? 5 : input.CheatSkill);
            float skillFactor = 1.15f - 0.075f * (skill - 1);
            int baselineDifficulty = StreetGameRules.GetDifficulty(input.Kind);
            float difficultyFactor = 1f + (input.GameDifficulty - baselineDifficulty) * 0.03f;
            if (difficultyFactor < 0.5f) difficultyFactor = 0.5f;
            if (difficultyFactor > 1.5f) difficultyFactor = 1.5f;
            float payoutScale = input.Kind == GameKind.ShellGame ? ShellPayoutRiskScale : 1f;
            float risk = GetCatchBase(input.Kind) * payoutScale * betFactor * qualityMultiplier
                * attentionFactor * skillFactor * difficultyFactor;
            if (poor) risk += FailSpike;
            if (risk < MinCatchRisk) return MinCatchRisk;
            if (risk > MaxCatchRisk) return MaxCatchRisk;
            return risk;
        }

        public StreetCheatResolution ResolveCheat(GameState state, StreetCheatInput input, IGameRandom rng)
        {
            // state okunmaz: CheatSkill girdinin içindedir; çözüm saf ve yan etkisizdir.
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            float risk = CalculateCatchRisk(input);
            bool caught = rng.NextBool(risk);
            var resolution = new StreetCheatResolution();
            resolution.Caught = caught;
            resolution.CatchRisk = risk;
            resolution.ReflexQuality = input.ReflexQuality;
            resolution.EndReasonCode = caught ? "street_caught" : "street_not_caught";
            return resolution;
        }

        // Ceza = o gece sokakta kazanılan tüm net (tüm oyunların pozitif neti) + ana
        // paranın StreetCaughtStakeLossRatio'su (BAL18-04: varsayılan %25; MASTER'ın
        // %5'i sembolikti). Negatif değer 0 sayılır.
        public int CalculateCaughtPenalty(int bet, int streetCashWonTonight, BalanceConfigData balance)
        {
            float ratio = balance != null ? balance.StreetCaughtStakeLossRatio : 0.25f;
            int stakePart = (int)Math.Round(Math.Max(0, bet) * ratio, MidpointRounding.AwayFromZero);
            return Math.Max(0, streetCashWonTonight) + stakePart;
        }

        public void CloseGameForNight(GameState state, GameKind kind)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (state.Street.ClosedGameIds == null) state.Street.ClosedGameIds = new System.Collections.Generic.List<string>();
            string id = StreetGameRules.GetGameId(kind);
            if (id.Length > 0 && !state.Street.ClosedGameIds.Contains(id))
                state.Street.ClosedGameIds.Add(id);
            if (state.Street.ClosedUntilNight < state.NightNumber)
                state.Street.ClosedUntilNight = state.NightNumber;
        }

        public static bool IsGameClosed(GameState state, GameKind kind)
        {
            return IsGameClosed(state, kind, state != null ? state.NightNumber : 0);
        }

        public static bool IsGameClosed(GameState state, GameKind kind, int nightNumber)
        {
            if (state == null || state.Street == null || state.Street.ClosedGameIds == null) return false;
            if (nightNumber > state.Street.ClosedUntilNight) return false;
            string id = StreetGameRules.GetGameId(kind);
            return id.Length > 0 && state.Street.ClosedGameIds.Contains(id);
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }
}
