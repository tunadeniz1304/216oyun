using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.Core
{
    public class GameStateValidationResult
    {
        public List<string> Errors = new List<string>();

        public bool IsValid
        {
            get { return Errors.Count == 0; }
        }
    }

    // ARCHITECTURE §2.9 invariant denetimi. Yükleme ve yeni oyunda WP1
    // bu kontrolü uygular; bozuk kayıt reddedilir (SaveFileStore).
    // Katalog verilirse §2.9.3 ayak izi tutarlılığı da denetlenir;
    // katalogsuz çağrıda yalnızca kayıt içi tutarlılık bakılır.
    // Aralık düzeltmesi burada yapılmaz (yazıcılar clamp uygular);
    // Normalize yalnızca null nesne/liste/metni doldurur ve eski NightMode
    // değerini (D-29 öncesi sokak gecesi) Venue'ya çevirir.
    public static class GameStateValidator
    {
        public static GameStateValidationResult Validate(GameState state)
        {
            return Validate(state, null);
        }

        public static GameStateValidationResult Validate(GameState state, IContentCatalog catalog)
        {
            GameStateValidationResult result = new GameStateValidationResult();
            if (state == null)
            {
                result.Errors.Add("State is null.");
                return result;
            }

            if (string.IsNullOrEmpty(state.SaveId))
            {
                result.Errors.Add("SaveId is empty.");
            }

            if (state.NightNumber < 1)
            {
                result.Errors.Add("NightNumber must be >= 1.");
            }

            if (state.TotalNights < 1)
            {
                result.Errors.Add("TotalNights must be >= 1.");
            }

            if (state.IsGameOver && state.EndReason == GameEndReason.None)
            {
                result.Errors.Add("IsGameOver is true but EndReason is None.");
            }

            ValidatePlayer(state, result);
            ValidateResources(state, result);
            ValidateCollectionsPresent(state, result);

            if (state.Player != null && state.Player.Attributes != null)
            {
                ValidateAttribute(state.Player.Attributes.Charisma, "Player.Attributes.Charisma", result);
                ValidateAttribute(state.Player.Attributes.StreetSmarts, "Player.Attributes.StreetSmarts", result);
                ValidateAttribute(state.Player.Attributes.Cool, "Player.Attributes.Cool", result);
                if (state.Player.Attributes.UnspentPoints < 0)
                {
                    result.Errors.Add("Player.Attributes.UnspentPoints must be >= 0.");
                }
            }

            ValidateVenues(state, catalog, result);
            ValidateStaff(state, result);
            return result;
        }

        // Eski şema / eksik alan içeren kayıtlarda null kalan nesne ve
        // listeleri doldurur. Aralıkları düzeltmez; NightNumber gibi
        // değerler Validate'de olduğu gibi bozuk sayılmaya devam eder.
        public static void Normalize(GameState state)
        {
            if (state == null)
            {
                return;
            }

            if (state.Player == null)
            {
                state.Player = new PlayerState();
            }

            if (state.Player.Attributes == null)
            {
                state.Player.Attributes = new AttributesState();
            }

            state.Player.EquippedOutfitIds = NullToEmpty(state.Player.EquippedOutfitIds);
            state.Player.OwnedOutfitIds = NullToEmpty(state.Player.OwnedOutfitIds);
            state.Player.TitleIds = NullToEmpty(state.Player.TitleIds);
            state.Player.PerkIds = NullToEmpty(state.Player.PerkIds);
            state.Player.DisplayName = NullToEmpty(state.Player.DisplayName);
            state.Player.Nickname = NullToEmpty(state.Player.Nickname);
            // FIX-19: eski kayitlarda OriginId yoktur/bostur -> varsayilan koken.
            state.Player.OriginId = CharacterOriginCatalog.NormalizeId(state.Player.OriginId);
            state.Player.HairId = NullToEmpty(state.Player.HairId);
            state.Player.FaceId = NullToEmpty(state.Player.FaceId);
            state.Player.SkinToneId = NullToEmpty(state.Player.SkinToneId);
            state.SaveId = NullToEmpty(state.SaveId);
            state.ActiveVenueInstanceId = NullToEmpty(state.ActiveVenueInstanceId);
            state.PendingDecisionEventId = NullToEmpty(state.PendingDecisionEventId);
            state.PendingDecisionEventInstanceId = NullToEmpty(state.PendingDecisionEventInstanceId);

            if (state.Resources == null)
            {
                state.Resources = new ResourceState();
            }

            if (state.Secondary == null)
            {
                state.Secondary = new SecondaryState();
            }

            if (state.Career == null)
            {
                state.Career = new CareerStatsState();
            }

            // D-29: tek oyun modu Venue'dur. Eski kayitlardaki sokak gecesi
            // degeri (NightMode 0) ve tanimsiz degerler Venue'ya cevrilir;
            // mekan oncesi durum bos ActiveVenueInstanceId ile ifade edilir.
            state.CurrentMode = NormalizeMode(state.CurrentMode);
            if (state.TonightPlan != null)
            {
                state.TonightPlan.Mode = NormalizeMode(state.TonightPlan.Mode);
            }

            if (state.TonightPlan == null)
            {
                state.TonightPlan = new NightPlanState();
            }

            state.TonightPlan.StaffOnLeaveIds = NullToEmpty(state.TonightPlan.StaffOnLeaveIds);
            state.TonightPlan.SpecialModifierFlagKeys = NullToEmpty(state.TonightPlan.SpecialModifierFlagKeys);

            if (state.LatestRankSnapshot == null)
            {
                state.LatestRankSnapshot = new WeeklyRankSnapshotState();
            }

            state.LatestRankSnapshot.Entries = NullToEmpty(state.LatestRankSnapshot.Entries);

            state.Venues = NullToEmpty(state.Venues);
            state.Staff = NullToEmpty(state.Staff);
            state.PendingCandidates = NullToEmpty(state.PendingCandidates);
            state.Debts = NullToEmpty(state.Debts);
            state.Milestones = NullToEmpty(state.Milestones);
            state.Flags = NullToEmpty(state.Flags);
            state.UnlockedFeatureIds = NullToEmpty(state.UnlockedFeatureIds);
            state.Rivals = NullToEmpty(state.Rivals);
            state.RankHistory = NullToEmpty(state.RankHistory);
            state.ActiveInstantEvents = NullToEmpty(state.ActiveInstantEvents);

            for (int i = 0; i < state.Venues.Count; i++)
            {
                NormalizeVenue(state.Venues[i]);
            }

            for (int i = 0; i < state.RankHistory.Count; i++)
            {
                WeeklyRankSnapshotState snapshot = state.RankHistory[i];
                if (snapshot != null)
                {
                    snapshot.Entries = NullToEmpty(snapshot.Entries);
                }
            }
        }

        /// <summary>
        /// D-29: NightMode yalniz Venue degerini tasir. Eski sokak gecesi (0) ya da
        /// tanimsiz bir tamsayi Venue'ya doner (JsonUtility enum'u tamsayi yazar).
        /// </summary>
        public static NightMode NormalizeMode(NightMode mode)
        {
            return mode == NightMode.Venue ? mode : NightMode.Venue;
        }

        /// <summary>
        /// Mekan oncesi durum: hic aktif mekan yok (yeni oyun ya da v2 sokak
        /// kaydinin v3 karsiligi). Oyun CityMap'te ilk mekan secimiyle devam eder.
        /// </summary>
        public static bool IsBeforeFirstVenue(GameState state)
        {
            return state != null && string.IsNullOrEmpty(state.ActiveVenueInstanceId);
        }

        private static void NormalizeVenue(VenueInstanceState venue)
        {
            if (venue == null)
            {
                return;
            }

            venue.Rooms = NullToEmpty(venue.Rooms);
            venue.CompletedRenovationIds = NullToEmpty(venue.CompletedRenovationIds);
            if (venue.Metrics == null)
            {
                venue.Metrics = new VenueMetrics();
            }

            venue.InstanceId = NullToEmpty(venue.InstanceId);
            venue.VenueDefinitionId = NullToEmpty(venue.VenueDefinitionId);
            venue.DisplayName = NullToEmpty(venue.DisplayName);
            venue.ManagerStaffId = NullToEmpty(venue.ManagerStaffId);
            // M13-B: bilinmeyen kimlik mutasyonsuz korunur (okuma tarafı varsayılana düşürür); yalnız null -> "".
            venue.SurfaceStyleId = NullToEmpty(venue.SurfaceStyleId);

            for (int i = 0; i < venue.Rooms.Count; i++)
            {
                RoomInstanceState room = venue.Rooms[i];
                if (room == null)
                {
                    continue;
                }

                room.Placements = NullToEmpty(room.Placements);
                room.BlockedCells = NullToEmpty(room.BlockedCells);
                room.CompletedRenovationIds = NullToEmpty(room.CompletedRenovationIds);
                room.RoomInstanceId = NullToEmpty(room.RoomInstanceId);
                room.RoomDefinitionId = NullToEmpty(room.RoomDefinitionId);
            }
        }

        private static void ValidatePlayer(GameState state, GameStateValidationResult result)
        {
            if (state.Player == null)
            {
                result.Errors.Add("Player is null.");
                return;
            }

            if (state.Player.Attributes == null)
            {
                result.Errors.Add("Player.Attributes is null.");
            }

        }

        private static void ValidateResources(GameState state, GameStateValidationResult result)
        {
            if (state.Resources == null)
            {
                result.Errors.Add("Resources is null.");
            }
            else
            {
                ValidateRange100(state.Resources.Reputation, "Resources.Reputation", result);
                ValidateRange100(state.Resources.Heat, "Resources.Heat", result);
                ValidateRange100(state.Resources.CustomerTrust, "Resources.CustomerTrust", result);
                ValidateRange100(state.Resources.LastNightSatisfaction, "Resources.LastNightSatisfaction", result);
                ValidateRange100(state.Resources.TonightSatisfaction, "Resources.TonightSatisfaction", result);
            }

            if (state.Secondary == null)
            {
                result.Errors.Add("Secondary is null.");
            }
            else
            {
                ValidateRange100(state.Secondary.CommissionerRelation, "Secondary.CommissionerRelation", result);
                if (state.Secondary.CreditScore < 0 || state.Secondary.CreditScore > 100)
                {
                    result.Errors.Add("Secondary.CreditScore out of range [0,100].");
                }

                if (state.Secondary.CreditLimit < 0)
                {
                    result.Errors.Add("Secondary.CreditLimit must be >= 0.");
                }

                if (state.Secondary.Prestige < 0)
                {
                    result.Errors.Add("Secondary.Prestige must be >= 0.");
                }
            }
        }

        private static void ValidateCollectionsPresent(GameState state, GameStateValidationResult result)
        {
            if (state.Career == null)
            {
                result.Errors.Add("Career is null.");
            }

            if (state.TonightPlan == null)
            {
                result.Errors.Add("TonightPlan is null.");
            }

            if (state.LatestRankSnapshot == null)
            {
                result.Errors.Add("LatestRankSnapshot is null.");
            }

            RequireList(state.Venues, "Venues", result);
            RequireList(state.Staff, "Staff", result);
            RequireList(state.PendingCandidates, "PendingCandidates", result);
            RequireList(state.Debts, "Debts", result);
            RequireList(state.Milestones, "Milestones", result);
            RequireList(state.Flags, "Flags", result);
            RequireList(state.UnlockedFeatureIds, "UnlockedFeatureIds", result);
            RequireList(state.Rivals, "Rivals", result);
            RequireList(state.RankHistory, "RankHistory", result);
            RequireList(state.ActiveInstantEvents, "ActiveInstantEvents", result);
        }

        private static void ValidateVenues(GameState state, IContentCatalog catalog, GameStateValidationResult result)
        {
            if (state.Venues == null)
            {
                return;
            }

            HashSet<string> venueIds = new HashSet<string>();
            int activeVenueCount = 0;
            string activeVenueId = "";

            for (int i = 0; i < state.Venues.Count; i++)
            {
                VenueInstanceState venue = state.Venues[i];
                if (venue == null)
                {
                    result.Errors.Add("Venues[" + i + "] is null.");
                    continue;
                }

                if (!string.IsNullOrEmpty(venue.InstanceId) && !venueIds.Add(venue.InstanceId))
                {
                    result.Errors.Add("Duplicate venue InstanceId: " + venue.InstanceId);
                }

                if (venue.Status == VenueStatus.Active)
                {
                    activeVenueCount++;
                    activeVenueId = venue.InstanceId;
                }

                ValidateRooms(venue, catalog, result);
            }

            string activeId = state.ActiveVenueInstanceId == null ? "" : state.ActiveVenueInstanceId;
            if (activeId.Length > 0)
            {
                if (activeVenueCount != 1 || activeVenueId != activeId)
                {
                    result.Errors.Add("ActiveVenueInstanceId does not match the single Active venue.");
                }
            }
            else
            {
                if (activeVenueCount > 0)
                {
                    result.Errors.Add("An Active venue exists but ActiveVenueInstanceId is empty.");
                }

                // D-29: aktif mekani olmayan durum gecerlidir (mekan oncesi:
                // CityMap'te ilk mekan secimi ya da mekan kaybi sonrasi).
            }
        }

        private static void ValidateRooms(VenueInstanceState venue, IContentCatalog catalog, GameStateValidationResult result)
        {
            if (venue.Rooms == null)
            {
                result.Errors.Add("Venue " + venue.InstanceId + " Rooms is null.");
                return;
            }

            for (int r = 0; r < venue.Rooms.Count; r++)
            {
                RoomInstanceState room = venue.Rooms[r];
                if (room == null)
                {
                    result.Errors.Add("Venue " + venue.InstanceId + " Rooms[" + r + "] is null.");
                    continue;
                }

                if (room.Placements == null)
                {
                    result.Errors.Add("Room " + room.RoomInstanceId + " Placements is null.");
                    continue;
                }

                HashSet<string> placementIds = new HashSet<string>();
                for (int p = 0; p < room.Placements.Count; p++)
                {
                    ItemPlacementState placement = room.Placements[p];
                    if (placement == null)
                    {
                        result.Errors.Add("Room " + room.RoomInstanceId + " Placements[" + p + "] is null.");
                        continue;
                    }

                    if (!string.IsNullOrEmpty(placement.PlacementId) && !placementIds.Add(placement.PlacementId))
                    {
                        result.Errors.Add("Duplicate PlacementId in room " + room.RoomInstanceId + ": " + placement.PlacementId);
                    }

                    if (placement.RotationQuarterTurns < 0 || placement.RotationQuarterTurns > 3)
                    {
                        result.Errors.Add("Placement " + placement.PlacementId + " RotationQuarterTurns out of range [0,3].");
                    }

                    if (placement.WidthCells < 1 || placement.HeightCells < 1)
                    {
                        result.Errors.Add("Placement " + placement.PlacementId + " footprint must be >= 1x1.");
                    }

                    if (placement.Durability < 0 || placement.Durability > 100)
                    {
                        result.Errors.Add("Placement " + placement.PlacementId + " Durability out of range [0,100].");
                    }

                    if (catalog != null)
                    {
                        ValidateFootprintAgainstCatalog(placement, catalog, result);
                    }
                }
            }
        }

        private static void ValidateFootprintAgainstCatalog(ItemPlacementState placement, IContentCatalog catalog, GameStateValidationResult result)
        {
            ItemDefinitionData definition;
            if (!catalog.TryGetItem(placement.ItemDefinitionId, out definition) || definition == null)
            {
                result.Errors.Add("Placement " + placement.PlacementId + " references unknown item: " + placement.ItemDefinitionId);
                return;
            }

            int expectedWidth = definition.WidthCells;
            int expectedHeight = definition.HeightCells;
            if ((placement.RotationQuarterTurns % 2) != 0)
            {
                expectedWidth = definition.HeightCells;
                expectedHeight = definition.WidthCells;
            }

            if (placement.WidthCells != expectedWidth || placement.HeightCells != expectedHeight)
            {
                result.Errors.Add("Placement " + placement.PlacementId + " footprint does not match its definition and rotation.");
            }
        }

        private static void ValidateStaff(GameState state, GameStateValidationResult result)
        {
            if (state.Staff == null)
            {
                return;
            }

            for (int i = 0; i < state.Staff.Count; i++)
            {
                StaffMemberState member = state.Staff[i];
                if (member == null)
                {
                    result.Errors.Add("Staff[" + i + "] is null.");
                    continue;
                }

                ValidateAttribute(member.Skill, "Staff " + member.StaffId + " Skill", result);
                ValidateAttribute(member.Loyalty, "Staff " + member.StaffId + " Loyalty", result);
                if (member.Morale < 0 || member.Morale > 100)
                {
                    result.Errors.Add("Staff " + member.StaffId + " Morale out of range [0,100].");
                }

                if (member.Fatigue < 0 || member.Fatigue > 100)
                {
                    result.Errors.Add("Staff " + member.StaffId + " Fatigue out of range [0,100].");
                }

                if (!string.IsNullOrEmpty(member.AssignedPlacementId))
                {
                    ValidateAssignedPlacement(state, member, result);
                }
            }
        }

        private static void ValidateAssignedPlacement(GameState state, StaffMemberState member, GameStateValidationResult result)
        {
            VenueInstanceState foundVenue = null;
            bool found = false;
            if (state.Venues != null)
            {
                for (int v = 0; v < state.Venues.Count && !found; v++)
                {
                    VenueInstanceState venue = state.Venues[v];
                    if (venue == null || venue.Rooms == null)
                    {
                        continue;
                    }

                    for (int r = 0; r < venue.Rooms.Count && !found; r++)
                    {
                        RoomInstanceState room = venue.Rooms[r];
                        if (room == null || room.Placements == null)
                        {
                            continue;
                        }

                        for (int p = 0; p < room.Placements.Count; p++)
                        {
                            ItemPlacementState placement = room.Placements[p];
                            if (placement != null && placement.PlacementId == member.AssignedPlacementId)
                            {
                                found = true;
                                foundVenue = venue;
                                break;
                            }
                        }
                    }
                }
            }

            if (!found)
            {
                result.Errors.Add("Staff " + member.StaffId + " AssignedPlacementId not found: " + member.AssignedPlacementId);
                return;
            }

            if (!string.IsNullOrEmpty(member.AssignedVenueInstanceId) && foundVenue.InstanceId != member.AssignedVenueInstanceId)
            {
                result.Errors.Add("Staff " + member.StaffId + " assigned placement belongs to another venue.");
            }
        }

        private static void ValidateAttribute(int value, string field, GameStateValidationResult result)
        {
            if (value < 1 || value > 5)
            {
                result.Errors.Add(field + " out of range [1,5].");
            }
        }

        private static void ValidateRange100(float value, string field, GameStateValidationResult result)
        {
            if (float.IsNaN(value) || value < 0f || value > 100f)
            {
                result.Errors.Add(field + " out of range [0,100].");
            }
        }

        private static void RequireList<T>(List<T> list, string field, GameStateValidationResult result)
        {
            if (list == null)
            {
                result.Errors.Add(field + " is null.");
            }
        }

        private static string NullToEmpty(string value)
        {
            return value == null ? "" : value;
        }

        private static List<T> NullToEmpty<T>(List<T> value)
        {
            return value == null ? new List<T>() : value;
        }
    }
}
