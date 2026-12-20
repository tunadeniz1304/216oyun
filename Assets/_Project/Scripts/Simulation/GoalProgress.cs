using System.Globalization;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Hedef görünürlüğü (H-01/H-02, D-27; D-29 ile $500 harita eşiği kalktı):
    /// ilk mekân paketi (mekân bedeli + ilk masa) ilerlemesinin saf hesapları
    /// ve metinleri. HUD ve CityMap paneli aynı eşikleri buradan okur.
    /// </summary>
    public static class GoalProgress
    {
        public const int DefaultFirstVenuePriceCash = 1500;
        public const int DefaultFirstTablePriceCash = 400;
        public const int DefaultFirstVenuePackageCash = DefaultFirstVenuePriceCash + DefaultFirstTablePriceCash;

        // En ucuz 1. basamak mekân bedeli; katalog yoksa varsayılan $1.500.
        public static int GetFirstVenuePriceCash(IContentCatalog catalog)
        {
            int best = int.MaxValue;
            if (catalog != null && catalog.Venues != null)
            {
                for (int i = 0; i < catalog.Venues.Count; i++)
                {
                    VenueDefinitionData venue = catalog.Venues[i];
                    if (venue == null || venue.Tier != VenueTier.Tier1) continue;
                    if (venue.PurchasePrice > 0 && venue.PurchasePrice < best) best = venue.PurchasePrice;
                }
            }
            return best != int.MaxValue ? best : DefaultFirstVenuePriceCash;
        }

        // İlk masa: Hi-Lo masası standart fiyatı; katalogda yoksa $400.
        public static int GetFirstTablePriceCash(IContentCatalog catalog)
        {
            int best = int.MaxValue;
            if (catalog != null && catalog.Items != null)
            {
                for (int i = 0; i < catalog.Items.Count; i++)
                {
                    ItemDefinitionData item = catalog.Items[i];
                    if (item == null || item.GameKind != GameKind.HiLo) continue;
                    if (item.PriceStandard > 0 && item.PriceStandard < best) best = item.PriceStandard;
                }
            }
            return best != int.MaxValue ? best : DefaultFirstTablePriceCash;
        }

        public static int GetFirstVenuePackageCash(int firstVenuePriceCash, int firstTablePriceCash)
        {
            int venue = firstVenuePriceCash > 0 ? firstVenuePriceCash : DefaultFirstVenuePriceCash;
            int table = firstTablePriceCash > 0 ? firstTablePriceCash : DefaultFirstTablePriceCash;
            return venue + table;
        }

        public static bool HasOwnedVenue(GameState state)
        {
            return MilestoneEvaluator.CountOwnedVenues(state) > 0;
        }

        public static int CashToGo(int cash, int threshold)
        {
            int remaining = threshold - cash;
            return remaining > 0 ? remaining : 0;
        }

        public static float ProgressFraction(int cash, int threshold)
        {
            if (threshold <= 0) return 1f;
            float ratio = cash / (float)threshold;
            if (ratio < 0f) return 0f;
            if (ratio > 1f) return 1f;
            return ratio;
        }

        public static string FormatFirstVenuePackage(int cash, int firstVenuePriceCash, int firstTablePriceCash)
        {
            int venuePrice = firstVenuePriceCash > 0 ? firstVenuePriceCash : DefaultFirstVenuePriceCash;
            int packageCash = GetFirstVenuePackageCash(venuePrice, firstTablePriceCash);
            int effectiveCash = cash > 0 ? cash : 0;
            string head = "First venue: " + FormatCash(venuePrice) + " + table ("
                + FormatCash(packageCash) + ")";
            if (effectiveCash >= packageCash) return head + " — ready";
            return head + " — " + FormatCash(CashToGo(effectiveCash, packageCash)) + " to go";
        }

        /// <summary>
        /// Mekândan haritaya yol (H-14, D-12/D-13): yalnızca Plan fazında,
        /// aktif mekân varken ve bir üst basamak mekân varken açılır.
        /// Basamak atlama (D-13) ve taşınma koşulları zaten
        /// BuildCityMapService/RelocationManager tarafındadır; burada
        /// yalnızca buna uygun bir mekân olup olmadığı kapısıdır.
        /// </summary>
        public static bool CanOpenCityMapFromVenue(GameState state, out string reason)
        {
            reason = "";
            if (state == null)
            {
                reason = "No active game.";
                return false;
            }
            VenueInstanceState activeVenue = RelocationCalculator.FindActiveVenue(state);
            if (activeVenue == null)
            {
                reason = "Buy a venue on the city map first.";
                return false;
            }
            if (state.CurrentPhase != NightPhase.Plan)
            {
                reason = "Finish tonight first — the city map opens from the Plan panel between nights.";
                return false;
            }
            if (activeVenue.Tier >= VenueTier.Tier3)
            {
                reason = "Tier 3 is the top — there is no higher venue to relocate to.";
                return false;
            }
            return true;
        }

        public static string FormatCash(int amount)
        {
            return "$" + amount.ToString("N0", CultureInfo.InvariantCulture);
        }
    }
}
