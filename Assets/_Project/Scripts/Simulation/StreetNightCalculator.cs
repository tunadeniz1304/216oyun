using System;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    // Sokak hilesi çözümleyici (ARCHITECTURE §5.5, IStreetNightCalculator).
    // Yakalanma riski: oyun zorluğu (eşik) + bahis büyüklüğü + karşı dikkat ile artar;
    // hile becerisi ve refleks kalitesi ile azalır. Refleks başarısızsa risk ani yükselir
    // (kâğıt prototipteki "eşik -3" kuralının katsayı karşılığı FailSpike).
    // Katsayılar WP9 varsayılanıdır; BalanceConfigData'ya taşınması PR'da WP0 önerisidir.
    public class StreetNightCalculator : IStreetNightCalculator
    {
        public const float DifficultyRiskPerPoint = 0.015f;
        public const float BetRiskMax = 0.20f;
        public const float AttentionRiskMax = 0.15f;
        public const float SkillReductionMax = 0.12f;
        public const float ReflexReductionMax = 0.10f;
        public const float FailSpike = 0.10f;
        public const float MinCatchRisk = 0.01f;
        public const float MaxCatchRisk = 0.85f;

        public static float CalculateCatchRisk(StreetCheatInput input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            float difficultyRisk = (input.GameDifficulty - 5) * DifficultyRiskPerPoint;
            float betRatio = Clamp01(input.Bet / (float)StreetGameRules.BetRiskReference);
            float betRisk = betRatio * BetRiskMax;
            float attentionRisk = Clamp01(input.OpponentAttention) * AttentionRiskMax;
            float skillRatio = Clamp01((input.CheatSkill - 1) / 4f);
            float skillReduction = skillRatio * SkillReductionMax;
            float quality = Clamp01(input.ReflexQuality);
            float reflexReduction = quality * ReflexReductionMax;
            float failSpike = quality < StreetCheatTiming.SuccessQualityThreshold ? FailSpike : 0f;
            float risk = difficultyRisk + betRisk + attentionRisk - skillReduction - reflexReduction + failSpike;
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

        // Ceza = o oyunda o gece kazanılanın tamamı + ana paranın %5'i (MASTER, §5.5).
        // streetCashWonTonight parametresi sözleşme gereği çağıran tarafça o oyunun
        // gece net kârı olarak verilir; negatif değer 0 sayılır.
        public int CalculateCaughtPenalty(int bet, int streetCashWonTonight, BalanceConfigData balance)
        {
            float ratio = balance != null ? balance.StreetCaughtStakeLossRatio : 0.05f;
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
