using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// MASTER kilometre taşı tablosunun (14 taş) veri karşılığı.
    /// SO asset'leri bu veriden üretilir (bkz. Data/Milestone.cs); testler ve
    /// FakeContentCatalog buradaki DTO listesini kullanır. Oyun içi metinler İngilizce (D-18).
    /// #6 ödülü D-05 gereği teknisyen kilidi İÇERMEZ (RewardKind=None).
    /// </summary>
    public static class MilestoneDefinitions
    {
        public const string IdCash500 = "cash_500_street";
        public const string IdStreetCheats3 = "street_cheats_3";
        public const string IdFirstVenue = "first_venue";
        public const string IdFirstRenovation = "first_renovation";
        public const string IdFirstStaff = "first_staff";
        public const string IdFirstSlot = "first_slot_machine";
        public const string IdBestNight1000 = "best_night_profit_1000";
        public const string IdReputation50 = "reputation_50";
        public const string IdMoveTier2 = "move_to_tier2_club";
        public const string IdRaidFree5 = "raid_free_5_nights";
        public const string IdCompleteTheme = "complete_theme";
        public const string IdFirstWhale = "first_whale";
        public const string IdMoveTier3 = "move_to_tier3_casino";
        public const string IdCityRank1 = "city_rank_1";

        public const string TitleFirstVenueOwner = "title_first_venue_owner";
        public const string TitleClubBoss = "title_club_boss";
        public const string TitleCasinoBaron = "title_casino_baron";
        public const string TitleKingOfTheHarbor = "title_king_of_the_harbor";

        public const string FeatureCityMap = "city_map";
        public const string FeatureFullGrid = "full_grid";
        public const string FeatureCandidateCountMax = "candidate_count_max";
        public const string FeatureTouristGroups = "tourist_groups";
        public const string FeatureCommissionerFavor = "commissioner_favor";
        public const string FeatureThemeCustomers = "theme_customers";
        public const string FeatureVipEvents = "vip_events";

        public static List<MilestoneDefinitionData> CreateWave1Milestones()
        {
            List<MilestoneDefinitionData> list = new List<MilestoneDefinitionData>();
            list.Add(Make(IdCash500, "First $500", "Hold $500 in cash to unlock the city map.", MilestoneMetric.CashOnHand, 500f, false, 0, MilestoneRewardKind.UnlockCityMap, 0, 0, 0, FeatureCityMap, ""));
            list.Add(Make(IdStreetCheats3, "Clean Fingers", "Pull off 3 street cheats without getting caught.", MilestoneMetric.SuccessfulStreetCheats, 3f, false, 0, MilestoneRewardKind.CheatSkill, 0, 0, 1, "", ""));
            list.Add(Make(IdFirstVenue, "Venue Owner", "Buy your first venue.", MilestoneMetric.FirstVenueOwned, 1f, false, 0, MilestoneRewardKind.Title, 0, 0, 0, "", TitleFirstVenueOwner));
            list.Add(Make(IdFirstRenovation, "Fixer-Upper", "Clean up and complete your first renovation.", MilestoneMetric.TotalRenovations, 1f, false, 1, MilestoneRewardKind.UnlockFullGrid, 0, 0, 0, FeatureFullGrid, ""));
            list.Add(Make(IdFirstStaff, "First Hire", "Hire your first staff member.", MilestoneMetric.FirstStaffHired, 1f, false, 1, MilestoneRewardKind.IncreaseCandidateCount, 0, 0, 0, FeatureCandidateCountMax, ""));
            // D-05: teknisyen kilidi bu taştan çıkarıldı; ödül şimdilik yok.
            list.Add(Make(IdFirstSlot, "First Slot", "Place your first slot machine.", MilestoneMetric.SlotMachinesPlaced, 1f, false, 1, MilestoneRewardKind.None, 0, 0, 0, "", ""));
            list.Add(Make(IdBestNight1000, "Big Night", "Make $1,000 profit in a single night.", MilestoneMetric.BestNightProfit, 1000f, false, 1, MilestoneRewardKind.AttributePoints, 0, 1, 0, "", ""));
            list.Add(Make(IdReputation50, "Known Name", "Reach 50 reputation. Tourist groups start visiting.", MilestoneMetric.ReputationReached, 50f, false, 1, MilestoneRewardKind.UnlockFeature, 0, 0, 0, FeatureTouristGroups, ""));
            list.Add(Make(IdMoveTier2, "Club Boss", "Move up to a tier 2 club.", MilestoneMetric.VenueTierReached, 2f, false, 2, MilestoneRewardKind.Title, 0, 0, 0, "", TitleClubBoss));
            list.Add(Make(IdRaidFree5, "Quiet Operator", "Run 5 nights in a row without a raid. The commissioner takes notice.", MilestoneMetric.RaidFreeNightsStreak, 5f, false, 2, MilestoneRewardKind.UnlockFeature, 0, 0, 0, FeatureCommissionerFavor, ""));
            list.Add(Make(IdCompleteTheme, "Signature Style", "Complete a decor theme.", MilestoneMetric.ThemesCompleted, 1f, false, 2, MilestoneRewardKind.UnlockFeature, 0, 0, 0, FeatureThemeCustomers, ""));
            list.Add(Make(IdFirstWhale, "Whale Caller", "Host your first whale. VIP events open up.", MilestoneMetric.WhalesServed, 1f, false, 2, MilestoneRewardKind.UnlockFeature, 0, 0, 0, FeatureVipEvents, ""));
            list.Add(Make(IdMoveTier3, "Casino Baron", "Move up to a tier 3 casino.", MilestoneMetric.VenueTierReached, 3f, false, 3, MilestoneRewardKind.Title, 0, 0, 0, "", TitleCasinoBaron));
            list.Add(Make(IdCityRank1, "King of the Harbor", "Reach city rank #1.", MilestoneMetric.CityRankNumber, 1f, true, 3, MilestoneRewardKind.Title, 0, 0, 0, "", TitleKingOfTheHarbor));
            return list;
        }

        private static MilestoneDefinitionData Make(string id, string displayNameEn, string descriptionEn, MilestoneMetric metric, float threshold, bool lowerIsBetter, int requiredTier, MilestoneRewardKind rewardKind, int rewardCash, int rewardAttributePoints, int rewardCheatSkill, string rewardFeatureId, string rewardTitleId)
        {
            MilestoneDefinitionData def = new MilestoneDefinitionData();
            def.Id = id;
            def.DisplayNameEn = displayNameEn;
            def.DescriptionEn = descriptionEn;
            def.Metric = metric;
            def.Threshold = threshold;
            def.LowerIsBetter = lowerIsBetter;
            def.RequiredTier = requiredTier;
            def.Wave = 1;
            def.IsSequential = true;
            def.RewardKind = rewardKind;
            def.RewardCash = rewardCash;
            def.RewardAttributePoints = rewardAttributePoints;
            def.RewardCheatSkill = rewardCheatSkill;
            def.RewardFeatureId = rewardFeatureId;
            def.RewardTitleId = rewardTitleId;
            return def;
        }
    }
}
