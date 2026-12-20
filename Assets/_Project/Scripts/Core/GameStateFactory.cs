using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.Core
{
    // Yeni oyun girdisi. Karakter yaratma ekranı (WP10) bu seçenekleri
    // doldurur; alanlar boş bırakılırsa güvenli varsayılanlar uygulanır.
    // SaveId / MasterSeed özellikle deterministik testler için verilebilir;
    // null/boş ise Guid karmasından üretilir (zaman tohuma girmez, §1.3).
    public class NewGameOptions
    {
        public string PlayerDisplayName = "";
        public string PlayerNickname = "";
        public string OriginId = "";
        public CharacterGender Gender = CharacterGender.Male;
        public string HairId = "";
        public string FaceId = "";
        public string SkinToneId = "";
        public List<string> StartingOutfitIds = new List<string>();
        public int Charisma = 1;
        public int StreetSmarts = 1;
        public int Cool = 1;
        public string SaveId = "";
        public int? MasterSeed = null;
    }

    // GameState'in tek üretim noktası (yeni oyun). Denge sayıları koda
    // gömülmez: başlangıç değerleri BalanceConfigData'dan okunur (§3.7, D-03);
    // BalanceConfigData sözleşme varsayılanları kabul ölçütüdür.
    public static class GameStateFactory
    {
        public const int DefaultTotalNights = 60;
        public const float NeutralSatisfaction = 50f;

        public static GameState CreateNewGame()
        {
            return CreateNewGame(null, null);
        }

        public static GameState CreateNewGame(BalanceConfigData balance)
        {
            return CreateNewGame(null, balance);
        }

        public static GameState CreateNewGame(NewGameOptions options, BalanceConfigData balance)
        {
            if (options == null)
            {
                options = new NewGameOptions();
            }

            if (balance == null)
            {
                balance = new BalanceConfigData();
            }

            string displayName = CleanOrDefault(options.PlayerDisplayName, "Player");
            string nickname = CleanOrDefault(options.PlayerNickname, displayName);
            List<string> starterOutfits = CleanIdList(options.StartingOutfitIds);

            GameState state = new GameState();
            state.SchemaVersion = SaveSchema.CurrentVersion;
            state.SaveId = CleanOrDefault(options.SaveId, Guid.NewGuid().ToString());
            state.MasterSeed = options.MasterSeed.HasValue
                ? NormalizeSeed(options.MasterSeed.Value)
                : DeriveSeedFromGuid(Guid.NewGuid());
            state.NightNumber = 1;
            state.TotalNights = balance.TotalNights > 0 ? balance.TotalNights : DefaultTotalNights;
            state.IsEndless = false;
            state.CurrentPhase = NightPhase.Plan;
            // D-29: sokak asamasi yok; oyun CityMap'te 1. basamak mekan
            // secimiyle baslar. Mod, mekan alinana kadar "mekan oncesi"
            // degerinde kalir (Venue modu aktif mekan ister, bkz.
            // GameStateValidator); yukleme rotasi SceneFlow.SceneForGame'dir.
            state.CurrentMode = NightMode.Street;
            state.CurrentNeighborhood = Neighborhood.Harbor;
            state.ActiveVenueInstanceId = "";

            state.Player.DisplayName = displayName;
            state.Player.Nickname = nickname;
            state.Player.OriginId = CharacterOriginCatalog.NormalizeId(options.OriginId);
            state.Player.Gender = SanitizeGender(options.Gender);
            state.Player.HairId = Clean(options.HairId);
            state.Player.FaceId = Clean(options.FaceId);
            state.Player.SkinToneId = Clean(options.SkinToneId);
            state.Player.EquippedOutfitIds = new List<string>(starterOutfits);
            state.Player.OwnedOutfitIds = new List<string>(starterOutfits);
            state.Player.TitleIds = new List<string>();
            state.Player.PerkIds = new List<string>();
            state.Player.Attributes.Charisma = ClampAttribute(options.Charisma);
            state.Player.Attributes.StreetSmarts = ClampAttribute(options.StreetSmarts);
            state.Player.Attributes.Cool = ClampAttribute(options.Cool);
            state.Player.Attributes.UnspentPoints = Math.Max(0, balance.AttributePointsAtStart);
            state.Player.CheatSkill = ClampAttribute(balance.StartingCheatSkill);

            state.Resources.Cash = balance.StartingCash;
            state.Resources.Reputation = ClampRange(balance.StartingReputation, 0f, 100f);
            state.Resources.Heat = ClampRange(balance.StartingHeat, 0f, 100f);
            state.Resources.CustomerTrust = ClampRange(balance.StartingCustomerTrust, 0f, 100f);
            state.Resources.LastNightSatisfaction = NeutralSatisfaction;
            state.Resources.TonightSatisfaction = NeutralSatisfaction;

            state.Secondary.CommissionerRelation = ClampRange(balance.StartingCommissionerRelation, 0f, 100f);
            state.Secondary.CreditScore = ClampInt(balance.StartingCreditScore, 0, 100);
            state.Secondary.CreditLimit = 0;
            state.Secondary.Prestige = 0;

            state.Career = new CareerStatsState();
            state.Street = new StreetState();
            // D-29: harita bastan aciktir ($500 esigi yok).
            state.Street.IsCityMapUnlocked = true;
            state.Street.ClosedGameIds = new List<string>();
            state.Street.ClosedUntilNight = 0;
            state.Street.CashEarnedTonight = 0;
            state.Street.HandsPlayedTonight = 0;

            state.Venues = new List<VenueInstanceState>();
            state.Staff = new List<StaffMemberState>();
            state.PendingCandidates = new List<StaffCandidateState>();
            state.Debts = new List<DebtState>();
            state.Milestones = new List<MilestoneProgressState>();
            state.Flags = new List<FlagState>();
            state.UnlockedFeatureIds = new List<string>();
            state.Rivals = new List<RivalState>();
            state.RankHistory = new List<WeeklyRankSnapshotState>();
            state.LatestRankSnapshot = new WeeklyRankSnapshotState();
            state.LatestRankSnapshot.Entries = new List<RankEntryState>();
            state.ActiveInstantEvents = new List<EventInstanceState>();
            state.PendingDecisionEventId = "";
            state.PendingDecisionEventInstanceId = "";
            state.TonightPlan = new NightPlanState();
            state.TonightPlan.Mode = NightMode.Street;
            state.TonightPlan.StaffOnLeaveIds = new List<string>();
            state.TonightPlan.SpecialModifierFlagKeys = new List<string>();
            state.IsGameOver = false;
            state.EndReason = GameEndReason.None;
            state.CareerSummaryShown = false;

            return state;
        }

        // Guid karmasından tohum: zaman veya sayaç tohuma girmez; bir kez
        // kayda yazıldıktan sonra tüm akış deterministiktir (§1.3).
        public static int DeriveSeedFromGuid(Guid guid)
        {
            byte[] bytes = guid.ToByteArray();
            unchecked
            {
                int seed = bytes[0] | (bytes[1] << 8) | (bytes[2] << 16) | (bytes[3] << 24);
                seed ^= bytes[4] | (bytes[5] << 8) | (bytes[6] << 16) | (bytes[7] << 24);
                return NormalizeSeed(seed);
            }
        }

        public static int NormalizeSeed(int seed)
        {
            return seed == int.MinValue ? int.MaxValue : seed;
        }

        internal static string Clean(string value)
        {
            return value == null ? "" : value.Trim();
        }

        internal static string CleanOrDefault(string value, string fallback)
        {
            string cleaned = Clean(value);
            return cleaned.Length > 0 ? cleaned : fallback;
        }

        internal static List<string> CleanIdList(List<string> ids)
        {
            List<string> result = new List<string>();
            if (ids == null)
            {
                return result;
            }

            for (int i = 0; i < ids.Count; i++)
            {
                string id = Clean(ids[i]);
                if (id.Length > 0 && !result.Contains(id))
                {
                    result.Add(id);
                }
            }

            return result;
        }

        internal static int ClampAttribute(int value)
        {
            if (value < 1)
            {
                return 1;
            }

            return value > 5 ? 5 : value;
        }

        internal static float ClampRange(float value, float min, float max)
        {
            if (float.IsNaN(value))
            {
                return min;
            }

            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }

        internal static int ClampInt(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }

        private static CharacterGender SanitizeGender(CharacterGender gender)
        {
            if (gender == CharacterGender.Female)
            {
                return CharacterGender.Female;
            }

            return CharacterGender.Male;
        }
    }
}
