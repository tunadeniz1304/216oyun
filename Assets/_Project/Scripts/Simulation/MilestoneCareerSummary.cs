using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>Kariyer özeti verisi (60. gece veya erken bitiş, MASTER "Oyun sonu").</summary>
    [Serializable]
    public class CareerSummaryData
    {
        public string HighestTitleId = "";
        public List<string> TitleIds = new List<string>();
        public int VenueValue = 0;
        public int PlayerRank = 0;
        public int TotalProfitLifetime = 0;
        public int BestSingleNightProfit = 0;
        public int TotalCustomersServed = 0;
        public float CustomerTrust = 50f;
        public float Reputation = 0f;
        public int Cash = 0;
        public int NightsPlayed = 0;
        public string BiggestMomentCode = "";
        public bool IsGameOver = false;
        public GameEndReason EndReason = GameEndReason.None;
        public bool IsCareerComplete = false;
    }

    public static class CareerSummaryBuilder
    {
        public static CareerSummaryData Build(GameState state, IContentCatalog catalog)
        {
            CareerSummaryData data = new CareerSummaryData();
            if (state == null) return data;
            if (state.Player != null && state.Player.TitleIds != null)
            {
                data.TitleIds = new List<string>(state.Player.TitleIds);
                if (data.TitleIds.Count > 0) data.HighestTitleId = data.TitleIds[data.TitleIds.Count - 1];
            }
            data.VenueValue = DebtCalculator.CalculateTotalVenueValue(state, catalog);
            data.PlayerRank = RivalSimulator.CalculateLivePlayerRank(state, catalog);
            data.TotalProfitLifetime = state.Career.TotalProfitLifetime;
            data.BestSingleNightProfit = state.Career.BestSingleNightProfit;
            data.TotalCustomersServed = state.Career.TotalCustomersServed;
            data.CustomerTrust = state.Resources.CustomerTrust;
            data.Reputation = state.Resources.Reputation;
            data.Cash = state.Resources.Cash;
            data.NightsPlayed = Math.Max(state.Career.NightsPlayed, Math.Max(0, state.NightNumber - 1));
            data.IsGameOver = state.IsGameOver;
            data.EndReason = state.EndReason;
            data.IsCareerComplete = GameEndChecker.IsCareerTimeComplete(state);
            data.BiggestMomentCode = SelectBiggestMomentCode(state, data);
            return data;
        }

        public static string SelectBiggestMomentCode(GameState state, CareerSummaryData data)
        {
            if (state != null && state.EndReason == GameEndReason.Foreclosed) return "foreclosure";
            if (state != null && state.EndReason == GameEndReason.RaidSealed) return "raid_sealed";
            if (data != null && data.PlayerRank == 1 && RivalDefaultsExist(state)) return "city_rank_1";
            if (data != null && data.BestSingleNightProfit >= 1000) return "best_night_1000";
            int tier = MilestoneEvaluator.MaxOwnedTier(state);
            if (tier >= (int)VenueTier.Tier3) return "casino_opening";
            if (tier >= (int)VenueTier.Tier2) return "club_opening";
            if (tier >= (int)VenueTier.Tier1) return "venue_opening";
            return "career_summary";
        }

        private static bool RivalDefaultsExist(GameState state)
        {
            return state != null && state.Rivals != null && state.Rivals.Count > 0;
        }
    }

    /// <summary>
    /// Oyun sonu / kaybetme kontrolleri. Haczi DebtCalculator.ApplyNight,
    /// mühürlemeyi baskın kararı sonrası NightSimulator/EventManager uygular;
    /// buradaki denetimler gece sonu tek noktadan çağrılır.
    /// </summary>
    public static class GameEndChecker
    {
        public const float RaidHeatThreshold = 100f;

        /// <summary>60 gece doldu mu? (NightsPlayed veya NightNumber üzerinden)</summary>
        public static bool IsCareerTimeComplete(GameState state)
        {
            if (state == null) return false;
            int total = state.TotalNights > 0 ? state.TotalNights : 60;
            return state.Career.NightsPlayed >= total || state.NightNumber > total;
        }

        /// <summary>Kariyer özeti gösterilmeli mi: erken bitiş ya da süre dolumu, bir kez.</summary>
        public static bool ShouldShowCareerSummary(GameState state)
        {
            if (state == null || state.CareerSummaryShown) return false;
            return state.IsGameOver || IsCareerTimeComplete(state);
        }

        public static void MarkCareerSummaryShown(GameState state)
        {
            if (state != null) state.CareerSummaryShown = true;
        }

        /// <summary>Özet sonrası sınırsız devam. Kaybetmiş oyun ve süresi dolmamış kariyer sürdürülemez.</summary>
        public static bool ContinueEndless(GameState state)
        {
            if (state == null || state.IsGameOver || !IsCareerTimeComplete(state)) return false;
            state.IsEndless = true;
            state.CareerSummaryShown = true;
            return true;
        }

        /// <summary>
        /// Isı 100'e ulaşıp baskın atlatılamadıysa mekân mühürlenir.
        /// Yalnızca baskın kararı çözüldükten sonra (gece sonu) çağrılmalıdır.
        /// </summary>
        public static bool ApplyRaidSealIfNeeded(GameState state)
        {
            if (state == null || state.IsGameOver) return state != null && state.IsGameOver && state.EndReason == GameEndReason.RaidSealed;
            if (state.Resources.Heat >= RaidHeatThreshold)
            {
                state.IsGameOver = true;
                state.EndReason = GameEndReason.RaidSealed;
                state.CareerSummaryShown = false;
                return true;
            }
            return false;
        }

        public static GameEndReason CheckLoseConditions(GameState state)
        {
            if (state == null) return GameEndReason.None;
            if (state.IsGameOver) return state.EndReason;
            if (state.Resources.Heat >= RaidHeatThreshold) return GameEndReason.RaidSealed;
            return GameEndReason.None;
        }
    }
}
