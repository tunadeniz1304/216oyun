using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Şehir haritası verisi (D-07/D-13): harita $500'de (BalanceConfigData.
    /// CityMapUnlockCash) açılır; her mahallede tek satılık mekân vardır ve
    /// basamak atlanamaz. Sahip olunan mekân yokken 1. basamak mekânlar,
    /// aktif mekân varken yalnızca bir üst basamağın mekânı listelenir.
    /// </summary>
    public static class BuildCityMapService
    {
        public static bool IsUnlocked(GameState state, BalanceConfigData balance)
        {
            if (state == null)
            {
                return false;
            }

            if (state.Street != null && state.Street.IsCityMapUnlocked)
            {
                return true;
            }

            int requiredCash = GoalProgress.GetCityMapUnlockCash(balance);
            return state.Resources != null && state.Resources.Cash >= requiredCash;
        }

        public static bool UnlockIfEligible(GameState state, BalanceConfigData balance)
        {
            if (state?.Street == null || state.Street.IsCityMapUnlocked || !IsUnlocked(state, balance))
                return false;
            state.Street.IsCityMapUnlocked = true;
            if (!state.UnlockedFeatureIds.Contains(StreetGameRules.CityMapFeatureId))
                state.UnlockedFeatureIds.Add(StreetGameRules.CityMapFeatureId);
            return true;
        }

        public static IReadOnlyList<VenueDefinitionData> GetAvailableVenues(GameState state, IContentCatalog catalog)
        {
            var result = new List<VenueDefinitionData>();
            if (state == null || catalog == null || catalog.Venues == null)
            {
                return result;
            }

            VenueInstanceState activeVenue = RelocationCalculator.FindActiveVenue(state);
            // Harita kilitliyken (D-07 esigi asilmadi, bayrak yok) ilk-alim
            // listesi bos; aktif mekan varken tasinma listesi kilitten bagimsiz.
            if (activeVenue == null && !IsUnlocked(state, catalog.Balance))
            {
                return result;
            }

            int desiredTier = activeVenue != null ? (int)activeVenue.Tier + 1 : (int)VenueTier.Tier1;

            var byNeighborhood = new Dictionary<Neighborhood, VenueDefinitionData>();
            foreach (VenueDefinitionData definition in catalog.Venues)
            {
                if (definition == null || (int)definition.Tier != desiredTier)
                {
                    continue;
                }

                if (IsAlreadyOwned(state, definition.Id))
                {
                    continue;
                }

                VenueDefinitionData existing;
                if (byNeighborhood.TryGetValue(definition.Neighborhood, out existing))
                {
                    // Mahalle başına tek mekân: aynı basamakta birden çok tanım
                    // varsa alfabetik ilk Id kazanır (deterministik).
                    if (string.CompareOrdinal(definition.Id, existing.Id) >= 0)
                    {
                        continue;
                    }
                }

                byNeighborhood[definition.Neighborhood] = definition;
            }

            foreach (KeyValuePair<Neighborhood, VenueDefinitionData> pair in byNeighborhood)
            {
                result.Add(pair.Value);
            }

            result.Sort(delegate (VenueDefinitionData a, VenueDefinitionData b)
            {
                int byTier = ((int)a.Tier).CompareTo((int)b.Tier);
                return byTier != 0 ? byTier : ((int)a.Neighborhood).CompareTo((int)b.Neighborhood);
            });
            return result;
        }

        public static VenueDefinitionData GetVenueForNeighborhood(IContentCatalog catalog, Neighborhood neighborhood)
        {
            if (catalog == null || catalog.Venues == null)
            {
                return null;
            }

            VenueDefinitionData best = null;
            foreach (VenueDefinitionData definition in catalog.Venues)
            {
                if (definition == null || definition.Neighborhood != neighborhood)
                {
                    continue;
                }

                if (best == null || (int)definition.Tier < (int)best.Tier
                    || ((int)definition.Tier == (int)best.Tier
                        && string.CompareOrdinal(definition.Id, best.Id) < 0))
                {
                    best = definition;
                }
            }

            return best;
        }

        private static bool IsAlreadyOwned(GameState state, string venueDefinitionId)
        {
            if (state.Venues == null)
            {
                return false;
            }

            foreach (VenueInstanceState venue in state.Venues)
            {
                if (venue != null && venue.Status != VenueStatus.Sold
                    && venue.VenueDefinitionId == venueDefinitionId)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
