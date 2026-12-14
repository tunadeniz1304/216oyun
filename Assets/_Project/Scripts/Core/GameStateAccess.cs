using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Core
{
    // GameState okuma/erişim köprüsü. Mutasyon sahipliği ARCHITECTURE
    // §2.5 tablosundadır; bu sınıf ekonomi alanlarına genel yazıcı
    // değildir. Bayrak/özellik erişimi tabloya göre olay efektleri ve
    // milestone ödüllerinin, kaynak değişimi ResourceEffectApplier'ın işidir.
    public static class GameStateAccess
    {
        public static VenueInstanceState GetActiveVenue(GameState state)
        {
            if (state == null || string.IsNullOrEmpty(state.ActiveVenueInstanceId))
            {
                return null;
            }

            return FindVenue(state, state.ActiveVenueInstanceId);
        }

        public static VenueInstanceState FindVenue(GameState state, string instanceId)
        {
            if (state == null || state.Venues == null || string.IsNullOrEmpty(instanceId))
            {
                return null;
            }

            for (int i = 0; i < state.Venues.Count; i++)
            {
                VenueInstanceState venue = state.Venues[i];
                if (venue != null && venue.InstanceId == instanceId)
                {
                    return venue;
                }
            }

            return null;
        }

        public static StaffMemberState FindStaff(GameState state, string staffId)
        {
            if (state == null || state.Staff == null || string.IsNullOrEmpty(staffId))
            {
                return null;
            }

            for (int i = 0; i < state.Staff.Count; i++)
            {
                StaffMemberState member = state.Staff[i];
                if (member != null && member.StaffId == staffId)
                {
                    return member;
                }
            }

            return null;
        }

        public static bool TryFindPlacement(GameState state, string placementId, out VenueInstanceState venue, out RoomInstanceState room, out ItemPlacementState placement)
        {
            venue = null;
            room = null;
            placement = null;
            if (state == null || state.Venues == null || string.IsNullOrEmpty(placementId))
            {
                return false;
            }

            for (int v = 0; v < state.Venues.Count; v++)
            {
                VenueInstanceState candidateVenue = state.Venues[v];
                if (candidateVenue == null || candidateVenue.Rooms == null)
                {
                    continue;
                }

                for (int r = 0; r < candidateVenue.Rooms.Count; r++)
                {
                    RoomInstanceState candidateRoom = candidateVenue.Rooms[r];
                    if (candidateRoom == null || candidateRoom.Placements == null)
                    {
                        continue;
                    }

                    for (int p = 0; p < candidateRoom.Placements.Count; p++)
                    {
                        ItemPlacementState candidate = candidateRoom.Placements[p];
                        if (candidate != null && candidate.PlacementId == placementId)
                        {
                            venue = candidateVenue;
                            room = candidateRoom;
                            placement = candidate;
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public static ItemPlacementState FindPlacement(GameState state, string placementId)
        {
            VenueInstanceState venue;
            RoomInstanceState room;
            ItemPlacementState placement;
            if (TryFindPlacement(state, placementId, out venue, out room, out placement))
            {
                return placement;
            }

            return null;
        }

        public static bool TryGetFlag(GameState state, string key, out FlagState flag)
        {
            flag = null;
            if (state == null || state.Flags == null || string.IsNullOrEmpty(key))
            {
                return false;
            }

            for (int i = 0; i < state.Flags.Count; i++)
            {
                FlagState candidate = state.Flags[i];
                if (candidate != null && candidate.Key == key)
                {
                    flag = candidate;
                    return true;
                }
            }

            return false;
        }

        public static bool GetFlagBool(GameState state, string key, bool defaultValue)
        {
            FlagState flag;
            if (TryGetFlag(state, key, out flag))
            {
                return flag.BoolValue;
            }

            return defaultValue;
        }

        public static int GetFlagInt(GameState state, string key, int defaultValue)
        {
            FlagState flag;
            if (TryGetFlag(state, key, out flag))
            {
                return flag.IntValue;
            }

            return defaultValue;
        }

        // Olay/milestone efektleri içindir (§2.5). Aynı anahtar güncellemesi
        // yinelenen kayıt üretmez.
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

            FlagState existing;
            if (TryGetFlag(state, key, out existing))
            {
                existing.BoolValue = boolValue;
                existing.IntValue = intValue;
                return;
            }

            state.Flags.Add(new FlagState { Key = key, BoolValue = boolValue, IntValue = intValue });
        }

        public static bool HasUnlockedFeature(GameState state, string featureId)
        {
            if (state == null || state.UnlockedFeatureIds == null || string.IsNullOrEmpty(featureId))
            {
                return false;
            }

            return state.UnlockedFeatureIds.Contains(featureId);
        }

        // Milestone ödülleri içindir (§2.5). İdempotenttir; yeni eklendiğinde true döner.
        public static bool UnlockFeature(GameState state, string featureId)
        {
            if (state == null || string.IsNullOrEmpty(featureId))
            {
                return false;
            }

            if (state.UnlockedFeatureIds == null)
            {
                state.UnlockedFeatureIds = new List<string>();
            }

            if (state.UnlockedFeatureIds.Contains(featureId))
            {
                return false;
            }

            state.UnlockedFeatureIds.Add(featureId);
            return true;
        }
    }
}
