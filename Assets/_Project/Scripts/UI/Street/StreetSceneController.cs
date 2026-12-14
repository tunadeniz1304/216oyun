using System;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.UI
{
    /// <summary>
    /// Sokak sahnesinin nokta katmanı (H-03): dört tıklanabilir oyun noktasının
    /// kapalı/açık durumu ve hover ipucu metinlerini (oyun adı, bahis aralığı,
    /// yakalanma riski, bu gece kalan el) tek yerden tazeler. Sayıların hesabı
    /// StreetNightFlow/BalanceConfig'tedir; burada yalnızca sunulur.
    /// </summary>
    public class StreetSceneController : UnityEngine.MonoBehaviour
    {
        public event Action<GameKind> SpotClicked;

        private StreetSpotView[] _spots;

        private void Awake()
        {
            _spots = GetComponentsInChildren<StreetSpotView>(true);
            SubscribeSpots();
        }

        private void OnEnable()
        {
            SubscribeSpots();
        }

        private void OnDisable()
        {
            UnsubscribeSpots();
        }

        private void SubscribeSpots()
        {
            if (_spots == null) _spots = GetComponentsInChildren<StreetSpotView>(true);
            if (_spots == null) return;
            for (int i = 0; i < _spots.Length; i++)
            {
                if (_spots[i] == null) continue;
                _spots[i].Clicked -= OnSpotClicked;
                _spots[i].Clicked += OnSpotClicked;
            }
        }

        private void UnsubscribeSpots()
        {
            if (_spots == null) return;
            for (int i = 0; i < _spots.Length; i++)
                if (_spots[i] != null) _spots[i].Clicked -= OnSpotClicked;
        }

        private void OnSpotClicked(GameKind kind)
        {
            if (SpotClicked != null) SpotClicked(kind);
        }

        /// <summary>Noktaların kapalı durumunu ve ipucu metinlerini güncel duruma göre tazeler.</summary>
        public void RefreshSpots(GameState state, StreetNightFlow flow, BalanceConfigData balance, int cheatSkill)
        {
            if (_spots == null) return;
            int minBet = balance != null && balance.StreetBetMin > 0
                ? balance.StreetBetMin : StreetGameRules.MinBet;
            int maxBet = flow != null && state != null ? flow.GetMaxBet(state) : 0;
            for (int i = 0; i < _spots.Length; i++)
            {
                StreetSpotView spot = _spots[i];
                if (spot == null) continue;
                GameKind kind = spot.SpotKind;
                bool closed = state != null && StreetNightCalculator.IsGameClosed(state, kind);
                spot.SetClosed(closed);
                int playedHere = flow != null ? flow.GetHandsPlayed(kind) : 0;
                int handsCap = StreetGameRules.MaxHandsPerGamePerNight;
                float risk;
                string band = CatchRiskBand(kind, minBet, cheatSkill, out risk);
                string text = GetDisplayName(kind) + "\n"
                    + "$" + minBet + "–$" + maxBet + " · Catch risk: " + band
                    + "\nHands here tonight: " + playedHere + "/" + handsCap
                    + (closed ? "\nClosed tonight — try another corner." : "\nClick to play.");
                spot.SetTooltipText(text);
            }
        }

        public static string GetDisplayName(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.HiLo: return "Hi-Lo case";
                case GameKind.StreetCraps: return "Barbut wall";
                case GameKind.ShellGame: return "Shell box";
                case GameKind.HighCard: return "High-card lamp";
                default: return kind.ToString();
            }
        }

        /// <summary>
        /// Yakalanma riski rozeti: mevcut hesaplayıcının (StreetNightCalculator)
        /// risk formülüyle, bahis minimumken ve iyi bir zamanlamayla tahmini.
        /// Risk tabanları BalanceConfig'den UC-A'ya aittir; bant burada sunulur.
        /// </summary>
        public static string CatchRiskBand(GameKind kind, int bet, int cheatSkill, out float risk)
        {
            var input = new StreetCheatInput();
            input.Kind = kind;
            input.Bet = bet;
            input.CheatSkill = cheatSkill;
            input.OpponentAttention = 0.5f;
            input.ReflexQuality = 0.85f;
            input.GameDifficulty = StreetGameRules.GetDifficulty(kind);
            risk = StreetNightCalculator.CalculateCatchRisk(input);
            if (risk < 0.08f) return "Low";
            if (risk < 0.20f) return "Medium";
            return "High";
        }
    }
}
