using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    // JSON anahtar sozlugu (content/events/README) <-> Contracts enum/sozlugu
    // cevirileri ve GameState okuma yardimcilari. Saf katman, Unity yok.
    public static class EventsKeyMaps
    {
        public static bool TryStaffRoleKind(string roleKey, out StaffRoleKind kind)
        {
            kind = StaffRoleKind.Dealer;
            if (string.IsNullOrEmpty(roleKey))
            {
                return false;
            }

            switch (roleKey)
            {
                case "dealer": kind = StaffRoleKind.Dealer; return true;
                case "bouncer":
                case "security": kind = StaffRoleKind.Security; return true;
                case "waiter": kind = StaffRoleKind.Waiter; return true;
                case "bartender": kind = StaffRoleKind.Bartender; return true;
                case "technician": kind = StaffRoleKind.Technician; return true;
                case "cleaner": kind = StaffRoleKind.Cleaner; return true;
                case "door_attendant":
                case "doorman": kind = StaffRoleKind.Doorman; return true;
                case "accountant": kind = StaffRoleKind.Accountant; return true;
                case "manager": kind = StaffRoleKind.Manager; return true;
                case "artist": kind = StaffRoleKind.Artist; return true;
                default:
                    StaffRoleKind parsed;
                    if (Enum.TryParse<StaffRoleKind>(roleKey, true, out parsed))
                    {
                        kind = parsed;
                        return true;
                    }
                    return false;
            }
        }

        public static string StaffRoleKey(StaffRoleKind kind)
        {
            switch (kind)
            {
                case StaffRoleKind.Dealer: return "dealer";
                case StaffRoleKind.Security: return "bouncer";
                case StaffRoleKind.Waiter: return "waiter";
                case StaffRoleKind.Bartender: return "bartender";
                case StaffRoleKind.Technician: return "technician";
                case StaffRoleKind.Cleaner: return "cleaner";
                case StaffRoleKind.Doorman: return "door_attendant";
                case StaffRoleKind.Accountant: return "accountant";
                case StaffRoleKind.Manager: return "manager";
                case StaffRoleKind.Artist: return "artist";
                default: return kind.ToString().ToLowerInvariant();
            }
        }

        public static bool TryRoomKind(string roomKey, out RoomKind kind)
        {
            kind = RoomKind.None;
            if (string.IsNullOrEmpty(roomKey))
            {
                return false;
            }

            switch (roomKey)
            {
                case "main_hall": kind = RoomKind.MainHall; return true;
                case "front_business":
                case "front_paravan": kind = RoomKind.FrontParavan; return true;
                case "toilet_cloakroom": kind = RoomKind.ToiletCloakroom; return true;
                case "bar": kind = RoomKind.Bar; return true;
                case "slot_salon": kind = RoomKind.SlotSalon; return true;
                case "cash_office": kind = RoomKind.CashOffice; return true;
                case "secret_entrance": kind = RoomKind.HiddenEntrance; return true;
                case "vip_room": kind = RoomKind.VipRoom; return true;
                case "stage": kind = RoomKind.Stage; return true;
                default:
                    RoomKind parsed;
                    if (Enum.TryParse<RoomKind>(roomKey, true, out parsed))
                    {
                        kind = parsed;
                        return true;
                    }
                    return false;
            }
        }

        public static bool TryItemQuality(string qualityKey, out ItemQuality quality)
        {
            quality = ItemQuality.Standard;
            switch ((qualityKey ?? "").ToLowerInvariant())
            {
                case "cheap": quality = ItemQuality.Cheap; return true;
                case "standard": quality = ItemQuality.Standard; return true;
                case "luxury": quality = ItemQuality.Luxury; return true;
                default: return false;
            }
        }

        public static bool TryStaffTrait(string traitKey, out StaffTrait trait)
        {
            trait = StaffTrait.Unknown;
            switch ((traitKey ?? "").ToLowerInvariant())
            {
                case "honest": trait = StaffTrait.Honest; return true;
                case "light_fingers":
                case "lightfingers": trait = StaffTrait.LightFingers; return true;
                case "informant": trait = StaffTrait.Informant; return true;
                case "bruiser": trait = StaffTrait.Bruiser; return true;
                case "eager": trait = StaffTrait.Eager; return true;
                case "lazy": trait = StaffTrait.Lazy; return true;
                case "unknown": trait = StaffTrait.Unknown; return true;
                default: return false;
            }
        }

        public static bool TryArchetype(string archetypeKey, out CustomerArchetypeKind kind)
        {
            kind = CustomerArchetypeKind.LocalRegular;
            switch ((archetypeKey ?? "").ToLowerInvariant())
            {
                case "local_regular":
                case "localregular": kind = CustomerArchetypeKind.LocalRegular; return true;
                case "tourist": kind = CustomerArchetypeKind.Tourist; return true;
                case "gambler": kind = CustomerArchetypeKind.Gambler; return true;
                case "cheat": kind = CustomerArchetypeKind.Cheat; return true;
                case "undercover_cop":
                case "undercovercop": kind = CustomerArchetypeKind.UndercoverCop; return true;
                case "whale": kind = CustomerArchetypeKind.Whale; return true;
                default: return false;
            }
        }

        public static int GetAttributeValue(GameState state, string attributeKey)
        {
            if (state == null || state.Player == null || state.Player.Attributes == null)
            {
                return 0;
            }

            switch ((attributeKey ?? "").ToLowerInvariant())
            {
                case "charisma": return state.Player.Attributes.Charisma;
                case "streetsmarts":
                case "street_smarts": return state.Player.Attributes.StreetSmarts;
                case "cool":
                case "composure": return state.Player.Attributes.Cool;
                case "cheatskill":
                case "cheat_skill": return state.Player.CheatSkill;
                default: return 0;
            }
        }

        public static bool IsKnownAttributeKey(string attributeKey)
        {
            switch ((attributeKey ?? "").ToLowerInvariant())
            {
                case "charisma":
                case "streetsmarts":
                case "street_smarts":
                case "cool":
                case "composure":
                case "cheatskill":
                case "cheat_skill":
                    return true;
                default:
                    return false;
            }
        }

        public static FlagState FindFlag(GameState state, string key)
        {
            if (state == null || state.Flags == null || string.IsNullOrEmpty(key))
            {
                return null;
            }

            for (int i = 0; i < state.Flags.Count; i++)
            {
                if (state.Flags[i] != null && state.Flags[i].Key == key)
                {
                    return state.Flags[i];
                }
            }
            return null;
        }

        public static bool GetFlag(GameState state, string key)
        {
            FlagState flag = FindFlag(state, key);
            return flag != null && flag.BoolValue;
        }

        public static void SetFlag(GameState state, string key, bool boolValue, int intValue)
        {
            if (state == null || string.IsNullOrEmpty(key))
            {
                return;
            }
            if (state.Flags == null)
            {
                state.Flags = new List<FlagState>();
            }

            FlagState flag = FindFlag(state, key);
            if (flag == null)
            {
                flag = new FlagState();
                flag.Key = key;
                state.Flags.Add(flag);
            }
            flag.BoolValue = boolValue;
            flag.IntValue = intValue;
        }

        public static void ClearFlag(GameState state, string key)
        {
            if (state == null || state.Flags == null || string.IsNullOrEmpty(key))
            {
                return;
            }
            state.Flags.RemoveAll(delegate (FlagState f) { return f != null && f.Key == key; });
        }

        public static VenueInstanceState GetActiveVenue(GameState state)
        {
            if (state == null || state.Venues == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(state.ActiveVenueInstanceId))
            {
                for (int i = 0; i < state.Venues.Count; i++)
                {
                    VenueInstanceState venue = state.Venues[i];
                    if (venue != null && venue.InstanceId == state.ActiveVenueInstanceId)
                    {
                        return venue;
                    }
                }
            }

            for (int i = 0; i < state.Venues.Count; i++)
            {
                VenueInstanceState venue = state.Venues[i];
                if (venue != null && venue.Status == VenueStatus.Active)
                {
                    return venue;
                }
            }
            return null;
        }

        // 0 = sokak fazi, 1-3 = mekan basamagi (README kosul sozlugu).
        public static int GetActiveTier(GameState state)
        {
            if (state == null || state.CurrentMode == NightMode.Street)
            {
                return 0;
            }

            VenueInstanceState venue = GetActiveVenue(state);
            if (venue == null)
            {
                return 0;
            }
            return (int)venue.Tier;
        }

        public static bool HasActiveDebt(GameState state)
        {
            if (state == null || state.Debts == null)
            {
                return false;
            }
            for (int i = 0; i < state.Debts.Count; i++)
            {
                DebtState debt = state.Debts[i];
                if (debt != null && debt.Status == DebtStatus.Active && debt.RemainingPrincipal > 0)
                {
                    return true;
                }
            }
            return false;
        }

        public static IEnumerable<ItemPlacementState> EnumeratePlacements(GameState state)
        {
            VenueInstanceState venue = GetActiveVenue(state);
            if (venue == null || venue.Rooms == null)
            {
                yield break;
            }
            for (int r = 0; r < venue.Rooms.Count; r++)
            {
                RoomInstanceState room = venue.Rooms[r];
                if (room == null || room.Placements == null)
                {
                    continue;
                }
                for (int p = 0; p < room.Placements.Count; p++)
                {
                    if (room.Placements[p] != null)
                    {
                        yield return room.Placements[p];
                    }
                }
            }
        }

        public static ItemPlacementState FindPlacement(GameState state, string placementId)
        {
            if (string.IsNullOrEmpty(placementId))
            {
                return null;
            }
            foreach (ItemPlacementState placement in EnumeratePlacements(state))
            {
                if (placement.PlacementId == placementId)
                {
                    return placement;
                }
            }
            return null;
        }

        public static RoomInstanceState FindRoom(GameState state, string roomInstanceId)
        {
            VenueInstanceState venue = GetActiveVenue(state);
            if (venue == null || venue.Rooms == null || string.IsNullOrEmpty(roomInstanceId))
            {
                return null;
            }
            for (int i = 0; i < venue.Rooms.Count; i++)
            {
                if (venue.Rooms[i] != null && venue.Rooms[i].RoomInstanceId == roomInstanceId)
                {
                    return venue.Rooms[i];
                }
            }
            return null;
        }

        public static StaffMemberState FindStaffById(GameState state, string staffId)
        {
            if (state == null || state.Staff == null || string.IsNullOrEmpty(staffId))
            {
                return null;
            }
            for (int i = 0; i < state.Staff.Count; i++)
            {
                if (state.Staff[i] != null && state.Staff[i].StaffId == staffId)
                {
                    return state.Staff[i];
                }
            }
            return null;
        }

        public static bool HasStaffOnDuty(GameState state, string roleKey)
        {
            return FindStaffOnDuty(state, roleKey) != null;
        }

        public static StaffMemberState FindStaffOnDuty(GameState state, string roleKey)
        {
            if (state == null || state.Staff == null)
            {
                return null;
            }
            StaffRoleKind wanted;
            bool hasKind = TryStaffRoleKind(roleKey, out wanted);
            for (int i = 0; i < state.Staff.Count; i++)
            {
                StaffMemberState member = state.Staff[i];
                if (member == null || member.IsOnLeaveTonight)
                {
                    continue;
                }
                if (!string.IsNullOrEmpty(roleKey) && member.RoleDefinitionId == roleKey)
                {
                    return member;
                }
                if (hasKind && member.RoleKind == wanted)
                {
                    return member;
                }
            }
            return null;
        }

        public static bool HasStaffRole(GameState state, string roleKey)
        {
            return FindStaffOnDuty(state, roleKey) != null;
        }

        public static bool HasAnyStaffRole(GameState state, IList<string> roleKeys)
        {
            if (roleKeys == null)
            {
                return false;
            }
            for (int i = 0; i < roleKeys.Count; i++)
            {
                if (HasStaffOnDuty(state, roleKeys[i]))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool RoomKeyMatches(RoomInstanceState room, string roomKey)
        {
            if (room == null || string.IsNullOrEmpty(roomKey))
            {
                return false;
            }
            if (room.RoomDefinitionId == roomKey)
            {
                return true;
            }
            RoomKind kind;
            return TryRoomKind(roomKey, out kind) && room.Kind == kind;
        }

        public static bool HasRoom(GameState state, string roomKey)
        {
            VenueInstanceState venue = GetActiveVenue(state);
            if (venue == null || venue.Rooms == null)
            {
                return false;
            }
            for (int i = 0; i < venue.Rooms.Count; i++)
            {
                if (RoomKeyMatches(venue.Rooms[i], roomKey))
                {
                    return true;
                }
            }
            return false;
        }

        // itemKey eslesmesi: kesin ItemDefinitionId, oyun turu sablonlari
        // (slot_machine/roulette_table) ve "breakable_machine" sema anahtari.
        public static bool ItemKeyMatches(ItemPlacementState placement, string itemKey, IContentCatalog catalog)
        {
            if (placement == null || string.IsNullOrEmpty(itemKey))
            {
                return false;
            }
            if (placement.ItemDefinitionId == itemKey)
            {
                return true;
            }

            if (itemKey == "breakable_machine")
            {
                ItemDefinitionData definition;
                if (catalog != null && catalog.TryGetItem(placement.ItemDefinitionId, out definition))
                {
                    return definition.IsMachine;
                }
                return placement.GameKind == GameKind.Slot;
            }
            if (itemKey == "slot_machine")
            {
                return placement.GameKind == GameKind.Slot;
            }
            if (itemKey == "roulette_table")
            {
                return placement.GameKind == GameKind.Roulette;
            }
            return false;
        }

        public static bool HasItem(GameState state, string itemKey, IContentCatalog catalog)
        {
            foreach (ItemPlacementState placement in EnumeratePlacements(state))
            {
                if (ItemKeyMatches(placement, itemKey, catalog))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool HasItemType(GameState state, string itemTypeKey, IContentCatalog catalog)
        {
            foreach (ItemPlacementState placement in EnumeratePlacements(state))
            {
                if (ItemTypeMatches(placement, itemTypeKey, catalog))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool ItemTypeMatches(ItemPlacementState placement, string itemTypeKey, IContentCatalog catalog)
        {
            if (placement == null)
            {
                return false;
            }
            if (string.Equals(itemTypeKey, "machine", StringComparison.OrdinalIgnoreCase))
            {
                ItemDefinitionData definition;
                if (catalog != null && catalog.TryGetItem(placement.ItemDefinitionId, out definition))
                {
                    return definition.IsMachine;
                }
                return placement.GameKind == GameKind.Slot;
            }
            return string.Equals(placement.ItemDefinitionId, itemTypeKey, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsStormyNight(GameState state)
        {
            return GetFlag(state, "stormy_night");
        }
    }
}
