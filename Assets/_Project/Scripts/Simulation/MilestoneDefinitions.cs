using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Harita/rapor gösterimi için salt okunur milestone özeti. Ham ID asla
    /// kullanıcıya gösterilmez; ad/açıklama/ödül/rozet insan-okur metinlerdir.
    /// </summary>
    public class MilestoneCardEntry
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public string DescriptionEn = "";
        public string RewardLabelEn = "";
        public string BadgeLabelEn = "";
        public float CurrentValue = 0f;
        public float Threshold = 0f;
        public float Progress01 = 0f;
        public bool IsCompleted = false;
        public bool IsUnlocked = false;
        public bool IsActive = false;
        public int CompletedNight = -1;
    }

    /// <summary>
    /// MASTER kilometre taşı tablosunun (D-29 sonrası 11 taş) veri karşılığı.
    /// HE-36: ilk mekân alımı (first_venue) kilometre taşı değildir; ödülü mekân
    /// satın alındığı anda verilir (bkz. GrantFirstVenueTitle).
    /// SO asset'leri bu veriden üretilir (bkz. Data/Milestone.cs); testler ve
    /// FakeContentCatalog buradaki DTO listesini kullanır. Oyun içi metinler İngilizce (D-18).
    /// #6 ödülü D-05 gereği teknisyen kilidi İÇERMEZ (RewardKind=None).
    /// </summary>
    public static class MilestoneDefinitions
    {
        /// <summary>Emekli taş (HE-36): katalogda yok; yalnız eski kayıtlardaki ID'nin adını çözmek için durur.</summary>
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

        public const string TitleBackRoomOwner = "title_back_room_owner";
        public const string TitleClubBoss = "title_club_boss";
        public const string TitleCasinoBaron = "title_casino_baron";
        public const string TitleKingOfTheHarbor = "title_king_of_the_harbor";

        public const string FeatureFullGrid = "full_grid";
        public const string FeatureCandidateCountMax = "candidate_count_max";
        public const string FeatureTouristGroups = "tourist_groups";
        public const string FeatureCommissionerFavor = "commissioner_favor";
        public const string FeatureThemeCustomers = "theme_customers";
        public const string FeatureVipEvents = "vip_events";

        public static List<MilestoneDefinitionData> CreateWave1Milestones()
        {
            List<MilestoneDefinitionData> list = new List<MilestoneDefinitionData>();
            list.Add(Make(IdFirstRenovation, "Fixer-Upper", "Clean up and complete your first renovation.", MilestoneMetric.TotalRenovations, 1f, false, 1, MilestoneRewardKind.UnlockFullGrid, 0, 0, FeatureFullGrid, ""));
            list.Add(Make(IdFirstStaff, "First Hire", "Hire your first staff member.", MilestoneMetric.FirstStaffHired, 1f, false, 1, MilestoneRewardKind.IncreaseCandidateCount, 0, 0, FeatureCandidateCountMax, ""));
            // D-05: teknisyen kilidi bu taştan çıkarıldı; ödül şimdilik yok.
            list.Add(Make(IdFirstSlot, "First Slot", "Place your first slot machine.", MilestoneMetric.SlotMachinesPlaced, 1f, false, 1, MilestoneRewardKind.None, 0, 0, "", ""));
            list.Add(Make(IdBestNight1000, "Big Night", "Make $1,000 profit in a single night.", MilestoneMetric.BestNightProfit, 1000f, false, 1, MilestoneRewardKind.AttributePoints, 0, 1, "", ""));
            list.Add(Make(IdReputation50, "Known Name", "Reach 50 reputation. Tourist groups start visiting.", MilestoneMetric.ReputationReached, 50f, false, 1, MilestoneRewardKind.UnlockFeature, 0, 0, FeatureTouristGroups, ""));
            list.Add(Make(IdMoveTier2, "Club Boss", "Move up to a tier 2 club.", MilestoneMetric.VenueTierReached, 2f, false, 2, MilestoneRewardKind.Title, 0, 0, "", TitleClubBoss));
            list.Add(Make(IdRaidFree5, "Quiet Operator", "Run 5 nights in a row without a raid. The commissioner takes notice.", MilestoneMetric.RaidFreeNightsStreak, 5f, false, 2, MilestoneRewardKind.UnlockFeature, 0, 0, FeatureCommissionerFavor, ""));
            list.Add(Make(IdCompleteTheme, "Signature Style", "Complete a decor theme.", MilestoneMetric.ThemesCompleted, 1f, false, 2, MilestoneRewardKind.UnlockFeature, 0, 0, FeatureThemeCustomers, ""));
            list.Add(Make(IdFirstWhale, "Whale Caller", "Host your first whale. VIP events open up.", MilestoneMetric.WhalesServed, 1f, false, 2, MilestoneRewardKind.UnlockFeature, 0, 0, FeatureVipEvents, ""));
            list.Add(Make(IdMoveTier3, "Casino Baron", "Move up to a tier 3 casino.", MilestoneMetric.VenueTierReached, 3f, false, 3, MilestoneRewardKind.Title, 0, 0, "", TitleCasinoBaron));
            list.Add(Make(IdCityRank1, "King of the Harbor", "Reach city rank #1.", MilestoneMetric.CityRankNumber, 1f, true, 3, MilestoneRewardKind.Title, 0, 0, "", TitleKingOfTheHarbor));
            return list;
        }

        /// <summary>
        /// Emekli first_venue tanımı (HE-36). Oyuna girmez; eski kayıtların gece raporu
        /// geçmişinde ham ID yerine "Back Room Owner" yazılması için ad çözümlemede kullanılır.
        /// </summary>
        private static MilestoneDefinitionData CreateRetiredFirstVenue()
        {
            return Make(IdFirstVenue, "Back Room Owner", "Buy your first venue.", MilestoneMetric.FirstVenueOwned, 1f, false, 0, MilestoneRewardKind.Title, 0, 0, "", TitleBackRoomOwner);
        }

        /// <summary>
        /// HE-36 (D-29): "Back Room Owner" unvanını mekân satın alma anında verir.
        /// Oyuncunun satılmamış mekânı yoksa ya da unvan zaten varsa hiçbir şey yapmaz;
        /// bu yüzden sonraki alımlarda ve taşınmalarda tekrar etmez.
        /// </summary>
        /// <returns>Unvan bu çağrıda eklendiyse true.</returns>
        public static bool GrantFirstVenueTitle(GameState state)
        {
            if (state == null || state.Player == null) return false;
            if (MilestoneEvaluator.CountOwnedVenues(state) <= 0) return false;
            if (state.Player.TitleIds == null) state.Player.TitleIds = new List<string>();
            if (state.Player.TitleIds.Contains(TitleBackRoomOwner)) return false;
            state.Player.TitleIds.Add(TitleBackRoomOwner);
            return true;
        }

        private static Dictionary<string, MilestoneDefinitionData> wave1Lookup;

        private static Dictionary<string, MilestoneDefinitionData> Wave1Lookup
        {
            get
            {
                if (wave1Lookup == null)
                {
                    wave1Lookup = new Dictionary<string, MilestoneDefinitionData>();
                    wave1Lookup[IdFirstVenue] = CreateRetiredFirstVenue();
                    foreach (MilestoneDefinitionData def in CreateWave1Milestones())
                    {
                        if (def != null && !string.IsNullOrEmpty(def.Id)) wave1Lookup[def.Id] = def;
                    }
                }
                return wave1Lookup;
            }
        }

        /// <summary>
        /// Katalogdaki tanım yoksa (veya adı boşsa) MASTER tablosundaki insan-okur
        /// tanımı, o da yoksa ID'yi okunur başlığa çevirir. Rapor/harita/UI için
        /// tek ad çözümleme noktası: ham ID (`first_venue`) döndürmez.
        /// </summary>
        public static MilestoneDefinitionData FindHumanDefinition(string milestoneId, IContentCatalog catalog)
        {
            if (string.IsNullOrEmpty(milestoneId)) return null;
            MilestoneDefinitionData def;
            if (catalog != null && catalog.TryGetMilestone(milestoneId, out def)
                && def != null && !string.IsNullOrEmpty(def.DisplayNameEn))
            {
                return def;
            }
            MilestoneDefinitionData fallback;
            if (Wave1Lookup.TryGetValue(milestoneId, out fallback)) return fallback;
            if (catalog != null && catalog.TryGetMilestone(milestoneId, out def) && def != null) return def;
            return null;
        }

        public static string ResolveDisplayName(string milestoneId, IContentCatalog catalog)
        {
            if (string.IsNullOrEmpty(milestoneId)) return "";
            MilestoneDefinitionData def = FindHumanDefinition(milestoneId, catalog);
            if (def != null && !string.IsNullOrEmpty(def.DisplayNameEn)) return def.DisplayNameEn;
            return HumanizeId(milestoneId);
        }

        public static string ResolveDescription(string milestoneId, IContentCatalog catalog)
        {
            if (string.IsNullOrEmpty(milestoneId)) return "";
            MilestoneDefinitionData def = FindHumanDefinition(milestoneId, catalog);
            if (def != null && !string.IsNullOrEmpty(def.DescriptionEn)) return def.DescriptionEn;
            return "";
        }

        public static string ResolveRewardLabel(string milestoneId, IContentCatalog catalog)
        {
            if (string.IsNullOrEmpty(milestoneId)) return "";
            MilestoneDefinitionData def = FindHumanDefinition(milestoneId, catalog);
            string reward = FormatRewardEn(def);
            return string.IsNullOrEmpty(reward) ? "Reward: Progress" : "Reward: " + reward;
        }

        public static string ResolveBadgeLabel(string milestoneId, IContentCatalog catalog)
        {
            if (string.IsNullOrEmpty(milestoneId)) return "";
            MilestoneDefinitionData def = FindHumanDefinition(milestoneId, catalog);
            return FormatBadgeEn(def);
        }

        /// <summary>Gece raporundaki tamamlanan milestone ID listesi için ad çözümleme (RP-2 kullanır).</summary>
        public static List<string> ResolveDisplayNames(IReadOnlyList<string> milestoneIds, IContentCatalog catalog)
        {
            List<string> names = new List<string>();
            if (milestoneIds == null) return names;
            for (int i = 0; i < milestoneIds.Count; i++)
            {
                string id = milestoneIds[i];
                if (string.IsNullOrEmpty(id)) continue;
                names.Add(ResolveDisplayName(id, catalog));
            }
            return names;
        }

        public static string FormatRewardEn(MilestoneDefinitionData def)
        {
            if (def == null) return "";
            List<string> parts = new List<string>();
            if (def.RewardCash > 0) parts.Add(FormatCash(def.RewardCash) + " cash");
            if (!string.IsNullOrEmpty(def.RewardTitleId)) parts.Add("Title — " + TitleLabel(def.RewardTitleId));
            switch (def.RewardKind)
            {
                case MilestoneRewardKind.UnlockFullGrid:
                    parts.Add("Full Grid");
                    break;
                case MilestoneRewardKind.IncreaseCandidateCount:
                    parts.Add("More Hire Candidates");
                    break;
                case MilestoneRewardKind.UnlockFeature:
                    if (!string.IsNullOrEmpty(def.RewardFeatureId)) parts.Add(FeatureLabel(def.RewardFeatureId));
                    break;
                case MilestoneRewardKind.UnlockStaffRole:
                    if (!string.IsNullOrEmpty(def.RewardFeatureId)) parts.Add("Staff Role: " + HumanizeId(def.RewardFeatureId));
                    break;
                case MilestoneRewardKind.AttributePoints:
                    if (def.RewardAttributePoints > 0) parts.Add("+" + def.RewardAttributePoints + " Attribute Point");
                    else parts.Add("Attribute Point");
                    break;
            }
            if (def.RewardAttributePoints > 0 && def.RewardKind != MilestoneRewardKind.AttributePoints)
                parts.Add("+" + def.RewardAttributePoints + " Attribute Point");
            if (parts.Count == 0) return "";
            return string.Join(" + ", parts.ToArray());
        }

        public static string FormatBadgeEn(MilestoneDefinitionData def)
        {
            if (def == null) return "";
            if (!string.IsNullOrEmpty(def.RewardTitleId))
            {
                switch (def.RewardTitleId)
                {
                    case TitleBackRoomOwner: return "BACK ROOM OWNER";
                    case TitleClubBoss: return "CLUB BOSS";
                    case TitleCasinoBaron: return "CASINO BARON";
                    case TitleKingOfTheHarbor: return "HARBOR KING";
                    default: return TitleLabel(def.RewardTitleId).ToUpperInvariant();
                }
            }
            switch (def.RewardKind)
            {
                case MilestoneRewardKind.UnlockFullGrid: return "FULL GRID";
                case MilestoneRewardKind.IncreaseCandidateCount: return "MORE HIRES";
                case MilestoneRewardKind.UnlockFeature:
                    if (!string.IsNullOrEmpty(def.RewardFeatureId)) return FeatureLabel(def.RewardFeatureId).ToUpperInvariant();
                    return "FEATURE";
                case MilestoneRewardKind.UnlockStaffRole: return "STAFF ROLE";
                case MilestoneRewardKind.AttributePoints: return "ATTRIBUTE";
                default:
                    return def.RewardCash > 0 ? "CASH REWARD" : "MILESTONE";
            }
        }

        private static string TitleLabel(string titleId)
        {
            switch (titleId)
            {
                case TitleBackRoomOwner: return "Back Room Owner";
                case TitleClubBoss: return "Club Boss";
                case TitleCasinoBaron: return "Casino Baron";
                case TitleKingOfTheHarbor: return "King of the Harbor";
                default: return HumanizeId(titleId);
            }
        }

        private static string FeatureLabel(string featureId)
        {
            switch (featureId)
            {
                case FeatureFullGrid: return "Full Grid";
                case FeatureCandidateCountMax: return "More Hire Candidates";
                case FeatureTouristGroups: return "Tourist Groups";
                case FeatureCommissionerFavor: return "Commissioner Favor";
                case FeatureThemeCustomers: return "Theme Customers";
                case FeatureVipEvents: return "VIP Events";
                default: return HumanizeId(featureId);
            }
        }

        public static string HumanizeId(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            string[] parts = id.Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return id;
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length == 0) continue;
                parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
            }
            return string.Join(" ", parts);
        }

        private static string FormatCash(int amount)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            if (amount < 0) return "-$" + Math.Abs((long)amount).ToString("N0", culture);
            return "$" + amount.ToString("N0", culture);
        }

        /// <summary>
        /// Şehir haritasındaki CITY MILESTONES kartı için salt okunur özetler:
        /// tamamlanan son taş (yeşil tik) + sıradaki açık/kilitli taşlar; toplam
        /// en fazla maxRows satır. state.Milestones üzerinde yazma yapmaz.
        /// </summary>
        public static IReadOnlyList<MilestoneCardEntry> BuildCityMilestones(GameState state, IContentCatalog catalog, int maxRows = 3)
        {
            List<MilestoneCardEntry> selected = new List<MilestoneCardEntry>();
            if (state == null || catalog == null || catalog.Milestones == null
                || catalog.Milestones.Count == 0 || maxRows <= 0) return selected;

            IReadOnlyList<MilestoneDefinitionData> defs = catalog.Milestones;
            int window = Math.Max(1, new MilestoneEvaluatorOptions().ActiveWindowSize);
            List<MilestoneCardEntry> all = new List<MilestoneCardEntry>();
            int cursor = -1;
            for (int i = 0; i < defs.Count; i++)
            {
                MilestoneDefinitionData def = defs[i];
                if (def == null) continue;
                MilestoneProgressState progress = MilestoneEvaluator.FindProgress(state, def.Id);
                bool completed = progress != null && progress.IsCompleted;
                float current = completed
                    ? progress.CurrentValue
                    : MilestoneEvaluator.ReadMetric(def.Metric, state, catalog);
                float ratio = completed ? 1f : MilestoneEvaluator.CalculateProgress(def, current);
                bool unlocked = !def.IsSequential || i < window;
                if (!unlocked && i > 0)
                {
                    MilestoneDefinitionData prev = defs[i - 1];
                    MilestoneProgressState prevProgress = prev != null ? MilestoneEvaluator.FindProgress(state, prev.Id) : null;
                    unlocked = prevProgress != null && prevProgress.IsCompleted;
                }

                MilestoneCardEntry entry = new MilestoneCardEntry();
                entry.Id = def.Id;
                entry.DisplayNameEn = ResolveDisplayName(def.Id, catalog);
                entry.DescriptionEn = ResolveDescription(def.Id, catalog);
                entry.RewardLabelEn = ResolveRewardLabel(def.Id, catalog);
                entry.BadgeLabelEn = ResolveBadgeLabel(def.Id, catalog);
                entry.CurrentValue = current;
                entry.Threshold = def.Threshold;
                entry.Progress01 = Math.Max(0f, Math.Min(1f, ratio));
                entry.IsCompleted = completed;
                entry.IsUnlocked = unlocked;
                entry.IsActive = unlocked && !completed;
                entry.CompletedNight = progress != null ? progress.CompletedNight : -1;
                all.Add(entry);
                if (cursor < 0 && !completed) cursor = all.Count - 1;
            }

            if (all.Count == 0) return selected;
            if (cursor < 0)
            {
                for (int i = Math.Max(0, all.Count - maxRows); i < all.Count; i++) selected.Add(all[i]);
                return selected;
            }
            if (cursor > 0) selected.Add(all[cursor - 1]);
            for (int i = cursor; i < all.Count && selected.Count < maxRows; i++) selected.Add(all[i]);
            for (int i = cursor - 2; i >= 0 && selected.Count < maxRows; i--) selected.Insert(0, all[i]);
            return selected;
        }

        private static MilestoneDefinitionData Make(string id, string displayNameEn, string descriptionEn, MilestoneMetric metric, float threshold, bool lowerIsBetter, int requiredTier, MilestoneRewardKind rewardKind, int rewardCash, int rewardAttributePoints, string rewardFeatureId, string rewardTitleId)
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
            def.RewardFeatureId = rewardFeatureId;
            def.RewardTitleId = rewardTitleId;
            return def;
        }
    }
}
