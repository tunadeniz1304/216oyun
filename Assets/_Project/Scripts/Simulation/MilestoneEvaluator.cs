using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    internal static class FlagUpsert
    {
        public static void Set(GameState state, string key, bool boolValue, int intValue)
        {
            if (state == null || string.IsNullOrEmpty(key)) return;
            foreach (FlagState flag in state.Flags)
            {
                if (flag != null && flag.Key == key)
                {
                    flag.BoolValue = boolValue;
                    flag.IntValue = intValue;
                    return;
                }
            }
            FlagState created = new FlagState();
            created.Key = key;
            created.BoolValue = boolValue;
            created.IntValue = intValue;
            state.Flags.Add(created);
        }

        public static FlagState Find(GameState state, string key)
        {
            if (state == null || string.IsNullOrEmpty(key)) return null;
            foreach (FlagState flag in state.Flags)
            {
                if (flag != null && flag.Key == key) return flag;
            }
            return null;
        }
    }

    public class MilestoneEvaluatorOptions
    {
        /// <summary>
        /// Sıralı kilit penceresi: ilk N taş açık, biri bitince sonraki açılır
        /// (MASTER: ekranda aktif 2-3 hedef; paper prototype "ilk 3 taş açılır").
        /// </summary>
        public int ActiveWindowSize = 3;
        public int CommissionerRelationBonusRaidFree5 = 10;
    }

    /// <summary>
    /// Milestone metrik okuma + eşik/ödül uygulama (ARCH §6.5).
    /// Tamamlanan taş yapışkandır: metrik sonra düşse de ödül ikinci kez verilmez.
    /// Kendinden önceki taş bitmeden sıralı taş tamamlanamaz; aynı Evaluate
    /// çağrısı içinde zincirleme tamamlama olur (pencere kuralı).
    /// </summary>
    public class MilestoneEvaluator : IMilestoneEvaluator
    {
        private readonly MilestoneEvaluatorOptions options;

        public MilestoneEvaluator() : this(new MilestoneEvaluatorOptions()) { }

        public MilestoneEvaluator(MilestoneEvaluatorOptions options)
        {
            this.options = options ?? new MilestoneEvaluatorOptions();
        }

        public MilestoneEvaluatorOptions Options { get { return options; } }

        public IReadOnlyList<MilestoneCompletionInfo> Evaluate(GameState state, IContentCatalog catalog)
        {
            List<MilestoneCompletionInfo> completions = new List<MilestoneCompletionInfo>();
            if (state == null || catalog == null || catalog.Milestones == null) return completions;
            EnsureProgressEntries(state, catalog);

            IReadOnlyList<MilestoneDefinitionData> defs = catalog.Milestones;
            for (int i = 0; i < defs.Count; i++)
            {
                MilestoneDefinitionData def = defs[i];
                if (def == null) continue;
                MilestoneProgressState progress = FindProgress(state, def.Id);
                if (progress == null) continue;
                float value = ReadMetric(def.Metric, state, catalog);
                progress.CurrentValue = value;
                if (progress.IsCompleted) continue;
                if (!IsUnlocked(defs, i, state)) continue;
                if (!IsThresholdMet(def, value)) continue;

                progress.IsCompleted = true;
                progress.CompletedNight = state.NightNumber;
                MilestoneCompletionInfo info = ApplyRewards(state, def);
                completions.Add(info);
            }
            return completions;
        }

        /// <summary>Kilidi açık, tamamlanmamış aktif hedefler (en fazla pencere boyutu).</summary>
        public IReadOnlyList<MilestoneDefinitionData> SelectActiveGoals(GameState state, IContentCatalog catalog, int maxCount)
        {
            List<MilestoneDefinitionData> goals = new List<MilestoneDefinitionData>();
            if (state == null || catalog == null || catalog.Milestones == null || maxCount <= 0) return goals;
            EnsureProgressEntries(state, catalog);
            IReadOnlyList<MilestoneDefinitionData> defs = catalog.Milestones;
            for (int i = 0; i < defs.Count && goals.Count < maxCount; i++)
            {
                MilestoneDefinitionData def = defs[i];
                if (def == null) continue;
                MilestoneProgressState progress = FindProgress(state, def.Id);
                if (progress != null)
                {
                    progress.CurrentValue = ReadMetric(def.Metric, state, catalog);
                    if (progress.IsCompleted) continue;
                }
                if (!IsUnlocked(defs, i, state)) continue;
                goals.Add(def);
            }
            return goals;
        }

        public IReadOnlyList<MilestoneDefinitionData> SelectActiveGoals(GameState state, IContentCatalog catalog)
        {
            return SelectActiveGoals(state, catalog, Math.Max(1, options.ActiveWindowSize));
        }

        private bool IsUnlocked(IReadOnlyList<MilestoneDefinitionData> defs, int index, GameState state)
        {
            if (!defs[index].IsSequential) return true;
            int window = Math.Max(1, options.ActiveWindowSize);
            if (index < window) return true;
            // Pencere dışı taş: kendinden önceki taş bitmişse açık.
            MilestoneProgressState previous = FindProgress(state, defs[index - 1].Id);
            return previous != null && previous.IsCompleted;
        }

        public static bool IsThresholdMet(MilestoneDefinitionData def, float value)
        {
            if (def == null) return false;
            if (def.LowerIsBetter) return value > 0f && value <= def.Threshold;
            return value >= def.Threshold;
        }

        /// <summary>HUD ilerleme çubuğu için 0..1 oranı.</summary>
        public static float CalculateProgress(MilestoneDefinitionData def, float currentValue)
        {
            if (def == null || def.Threshold <= 0f) return 0f;
            float ratio;
            if (def.LowerIsBetter)
            {
                if (currentValue <= 0f) return 1f;
                ratio = def.Threshold / currentValue;
            }
            else
            {
                ratio = currentValue / def.Threshold;
            }
            if (ratio < 0f) return 0f;
            if (ratio > 1f) return 1f;
            return ratio;
        }

        public MilestoneCompletionInfo ApplyRewards(GameState state, MilestoneDefinitionData def)
        {
            MilestoneCompletionInfo info = new MilestoneCompletionInfo();
            info.MilestoneId = def.Id;
            info.RewardCash = def.RewardCash;
            info.RewardTitleId = def.RewardTitleId ?? "";
            info.RewardFeatureId = def.RewardFeatureId ?? "";
            if (def.RewardCash != 0) state.Resources.Cash += def.RewardCash;
            if (def.RewardAttributePoints != 0 && state.Player != null && state.Player.Attributes != null)
                state.Player.Attributes.UnspentPoints += def.RewardAttributePoints;
            if (def.RewardCheatSkill != 0 && state.Player != null)
            {
                int skill = state.Player.CheatSkill + def.RewardCheatSkill;
                if (skill < 1) skill = 1;
                if (skill > 5) skill = 5;
                state.Player.CheatSkill = skill;
            }
            if (!string.IsNullOrEmpty(def.RewardTitleId) && state.Player != null && !state.Player.TitleIds.Contains(def.RewardTitleId))
                state.Player.TitleIds.Add(def.RewardTitleId);

            switch (def.RewardKind)
            {
                case MilestoneRewardKind.UnlockCityMap:
                    if (state.Street != null) state.Street.IsCityMapUnlocked = true;
                    AddFeature(state, MilestoneDefinitions.FeatureCityMap);
                    break;
                case MilestoneRewardKind.UnlockFullGrid:
                {
                    VenueInstanceState active = DebtCalculator.GetActiveVenue(state);
                    if (active != null) active.FullGridUnlocked = true;
                    AddFeature(state, MilestoneDefinitions.FeatureFullGrid);
                    break;
                }
                case MilestoneRewardKind.IncreaseCandidateCount:
                    AddFeature(state, MilestoneDefinitions.FeatureCandidateCountMax);
                    FlagUpsert.Set(state, "candidate_count_max_unlocked", true, 1);
                    break;
                case MilestoneRewardKind.UnlockFeature:
                    if (!string.IsNullOrEmpty(def.RewardFeatureId)) AddFeature(state, def.RewardFeatureId);
                    break;
                case MilestoneRewardKind.UnlockStaffRole:
                    if (!string.IsNullOrEmpty(def.RewardFeatureId)) AddFeature(state, "staff_role:" + def.RewardFeatureId);
                    break;
            }

            // MASTER #10 ödülü "komiserle ilişki iyileşir": enum'da karşılığı yok,
            // WP0'a alan önerisi PR'da ayrıca bildirilecek; şimdilik bu taş için uygulanır.
            if (def.Id == MilestoneDefinitions.IdRaidFree5 && state.Secondary != null)
            {
                float rel = state.Secondary.CommissionerRelation + options.CommissionerRelationBonusRaidFree5;
                if (rel < 0f) rel = 0f;
                if (rel > 100f) rel = 100f;
                state.Secondary.CommissionerRelation = rel;
            }
            FlagUpsert.Set(state, "milestone_completed_" + def.Id, true, state.NightNumber);
            return info;
        }

        public static void AddFeature(GameState state, string featureId)
        {
            if (state == null || string.IsNullOrEmpty(featureId)) return;
            if (!state.UnlockedFeatureIds.Contains(featureId)) state.UnlockedFeatureIds.Add(featureId);
        }

        public static void EnsureProgressEntries(GameState state, IContentCatalog catalog)
        {
            if (state == null || catalog == null || catalog.Milestones == null) return;
            foreach (MilestoneDefinitionData def in catalog.Milestones)
            {
                if (def == null || FindProgress(state, def.Id) != null) continue;
                MilestoneProgressState progress = new MilestoneProgressState();
                progress.MilestoneId = def.Id;
                progress.CurrentValue = ReadMetric(def.Metric, state, catalog);
                progress.IsCompleted = false;
                progress.CompletedNight = -1;
                state.Milestones.Add(progress);
            }
        }

        public static MilestoneProgressState FindProgress(GameState state, string milestoneId)
        {
            if (state == null || state.Milestones == null) return null;
            foreach (MilestoneProgressState p in state.Milestones)
            {
                if (p != null && p.MilestoneId == milestoneId) return p;
            }
            return null;
        }

        // ---------------------------------------------------------------- metrik okuma

        public static float ReadMetric(MilestoneMetric metric, GameState state, IContentCatalog catalog)
        {
            if (state == null) return 0f;
            switch (metric)
            {
                case MilestoneMetric.CashOnHand:
                    return state.Resources.Cash;
                case MilestoneMetric.SuccessfulStreetCheats:
                    return state.Career.SuccessfulStreetCheats;
                case MilestoneMetric.VenuesOwned:
                    return CountOwnedVenues(state);
                case MilestoneMetric.TotalRenovations:
                    return Math.Max(state.Career.TotalRenovationsDone, CountVenueRenovations(state));
                case MilestoneMetric.StaffHiredTotal:
                    return Math.Max(state.Career.StaffHiredTotal, state.Staff != null ? state.Staff.Count : 0);
                case MilestoneMetric.SlotMachinesPlaced:
                    return CountSlotMachines(state, catalog);
                case MilestoneMetric.BestNightProfit:
                    return state.Career.BestSingleNightProfit;
                case MilestoneMetric.ReputationReached:
                    return state.Resources.Reputation;
                case MilestoneMetric.VenueTierReached:
                    return (float)MaxOwnedTier(state);
                case MilestoneMetric.RaidFreeNightsStreak:
                    return state.Career.ConsecutiveRaidFreeNights;
                case MilestoneMetric.ThemesCompleted:
                    return CountThemedRooms(state);
                case MilestoneMetric.WhalesServed:
                    return state.Career.WhalesServedTotal;
                case MilestoneMetric.CityRankNumber:
                    return RivalSimulator.CalculateLivePlayerRank(state, catalog);
                case MilestoneMetric.FirstVenueOwned:
                    return CountOwnedVenues(state) > 0 ? 1f : 0f;
                case MilestoneMetric.FirstStaffHired:
                    return (state.Staff != null && state.Staff.Count > 0) || state.Career.StaffHiredTotal > 0 ? 1f : 0f;
                default:
                    return 0f;
            }
        }

        public static int CountOwnedVenues(GameState state)
        {
            int count = 0;
            if (state == null || state.Venues == null) return 0;
            foreach (VenueInstanceState v in state.Venues)
            {
                if (v != null && v.Status != VenueStatus.Sold) count++;
            }
            return count;
        }

        public static int MaxOwnedTier(GameState state)
        {
            int max = (int)VenueTier.Street;
            if (state == null || state.Venues == null) return max;
            foreach (VenueInstanceState v in state.Venues)
            {
                if (v != null && v.Status != VenueStatus.Sold && (int)v.Tier > max) max = (int)v.Tier;
            }
            return max;
        }

        private static int CountVenueRenovations(GameState state)
        {
            int count = 0;
            if (state == null || state.Venues == null) return 0;
            foreach (VenueInstanceState v in state.Venues)
            {
                if (v == null || v.Status == VenueStatus.Sold) continue;
                if (v.CompletedRenovationIds != null) count += v.CompletedRenovationIds.Count;
                if (v.Rooms != null)
                {
                    foreach (RoomInstanceState room in v.Rooms)
                    {
                        if (room != null && room.CompletedRenovationIds != null) count += room.CompletedRenovationIds.Count;
                    }
                }
            }
            return count;
        }

        private static int CountSlotMachines(GameState state, IContentCatalog catalog)
        {
            int count = 0;
            if (state == null || state.Venues == null) return 0;
            foreach (VenueInstanceState v in state.Venues)
            {
                if (v == null || v.Status == VenueStatus.Sold || v.Rooms == null) continue;
                foreach (RoomInstanceState room in v.Rooms)
                {
                    if (room == null || room.Placements == null) continue;
                    foreach (ItemPlacementState placement in room.Placements)
                    {
                        if (placement == null) continue;
                        if (placement.GameKind == GameKind.Slot) { count++; continue; }
                        ItemDefinitionData def;
                        if (catalog != null && catalog.TryGetItem(placement.ItemDefinitionId, out def) && def != null && def.GameKind == GameKind.Slot)
                            count++;
                    }
                }
            }
            return count;
        }

        private static int CountThemedRooms(GameState state)
        {
            int count = 0;
            if (state == null || state.Venues == null) return 0;
            foreach (VenueInstanceState v in state.Venues)
            {
                if (v == null || v.Status == VenueStatus.Sold || v.Rooms == null) continue;
                foreach (RoomInstanceState room in v.Rooms)
                {
                    if (room != null && room.ActiveTheme != ThemeKind.None) count++;
                }
            }
            return count;
        }
    }
}
