using System;
using System.Collections.Generic;
using System.Globalization;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    public enum CityMapPinKind
    {
        ForSale = 0,
        LockedTier = 1,
        Owned = 2,
        Rival = 3
    }

    /// <summary>
    /// CityMap gorsel harita pini (UX-E / H-18). Konumlar map_city_overview
    /// gorselindeki uc mahalle noktasindan turetilir (0-1 normalize, Unity
    /// koordinati: sol-alt kok). Saf katman: kilit nedeni metinleri burada
    /// uretilir ve test edilir (D-18 Ingilizce).
    /// </summary>
    public class CityMapPin
    {
        public CityMapPinKind Kind = CityMapPinKind.ForSale;
        public VenueDefinitionData Venue;
        public RivalState Rival;
        public Neighborhood Neighborhood;
        public VenueTier Tier;
        public int Price;
        public string TitleEn = "";
        public string ShortLabelEn = "";
        /// <summary>Satin alinabilirse bos; degilse oyuncuya soylenen Ingilizce neden.</summary>
        public string LockReasonEn = "";
        public bool CanBuy;
        public float NormalizedX;
        public float NormalizedY;

        public string VenueId
        {
            get { return Venue != null ? Venue.Id : ""; }
        }
    }

    public static class CityMapPinCatalog
    {
        // map_city_overview.png: sari nokta (Harbor) sol, mor nokta (Market)
        // merkez-alt, kirmizi nokta (Seaside) sag-ust.
        private static void VenuePoint(Neighborhood neighborhood, out float x, out float y)
        {
            switch (neighborhood)
            {
                case Neighborhood.Market: x = 0.55f; y = 0.42f; return;
                case Neighborhood.Seaside: x = 0.80f; y = 0.68f; return;
                default: x = 0.24f; y = 0.64f; return;
            }
        }

        private static void RivalPoint(Neighborhood neighborhood, out float x, out float y)
        {
            switch (neighborhood)
            {
                case Neighborhood.Market: x = 0.48f; y = 0.56f; return;
                case Neighborhood.Seaside: x = 0.73f; y = 0.55f; return;
                default: x = 0.31f; y = 0.50f; return;
            }
        }

        private static void LockedPoint(Neighborhood neighborhood, out float x, out float y)
        {
            VenuePoint(neighborhood, out x, out y);
            x = Clamp01(x - 0.055f);
            y = Clamp01(y + 0.11f);
        }

        private static float Clamp01(float value)
        {
            if (value < 0.04f) return 0.04f;
            if (value > 0.96f) return 0.96f;
            return value;
        }

        public static string NeighborhoodNameEn(Neighborhood neighborhood)
        {
            switch (neighborhood)
            {
                case Neighborhood.Market: return "Market";
                case Neighborhood.Seaside: return "Seaside";
                default: return "Harbor";
            }
        }

        public static string GetNeighborhoodBlurbEn(Neighborhood neighborhood)
        {
            switch (neighborhood)
            {
                case Neighborhood.Market:
                    return "Market — the middle road. Fair prices, fair trouble.";
                case Neighborhood.Seaside:
                    return "Seaside — rich tourists, rich heat. Expensive doors, deeper pockets.";
                default:
                    return "Harbor — cheap rooms, thin walls, cops on every corner.";
            }
        }

        public static string FormatCash(int amount)
        {
            if (amount < 0) return "-$" + FormatAbs(-(long)amount);
            return "$" + FormatAbs(amount);
        }

        private static string FormatAbs(long amount)
        {
            string digits = amount.ToString(CultureInfo.InvariantCulture);
            var builder = new System.Text.StringBuilder(digits.Length + digits.Length / 3);
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) builder.Append(',');
                builder.Append(digits[i]);
            }
            return builder.ToString();
        }

        /// <summary>
        /// Bir mekanin alinabilirlik nedeni. Bos metin = alinabilir.
        /// Oncelik: harita kilidi > zaten sahip > basamak atlama > nakit.
        /// </summary>
        public static string GetLockReasonEn(GameState state, VenueDefinitionData target, IContentCatalog catalog)
        {
            if (state == null || target == null) return "Venue unavailable.";
            BalanceConfigData balance = catalog != null ? catalog.Balance : null;
            VenueInstanceState active = RelocationCalculator.FindActiveVenue(state);
            int requiredCash = balance != null ? balance.CityMapUnlockCash : 500;

            if (active == null && !BuildCityMapService.IsUnlocked(state, balance))
            {
                return "Need " + FormatCash(requiredCash) + " to open the city map.";
            }
            if (state.Venues != null)
            {
                for (int i = 0; i < state.Venues.Count; i++)
                {
                    VenueInstanceState owned = state.Venues[i];
                    if (owned != null && owned.Status != VenueStatus.Sold
                        && owned.VenueDefinitionId == target.Id)
                    {
                        return "Already yours.";
                    }
                }
            }
            if (active != null && (int)target.Tier != (int)active.Tier + 1)
            {
                int ownedTier = (int)active.Tier;
                if ((int)target.Tier > ownedTier + 1)
                {
                    return "Tier locked — own a Tier " + (ownedTier + 1) + " venue first.";
                }
                return "Tier locked — this is below your current tier.";
            }
            if (active == null && (int)target.Tier != (int)VenueTier.Tier1)
            {
                return "Tier locked — own a Tier 1 venue first.";
            }
            int cash = state.Resources != null ? state.Resources.Cash : 0;
            if (active == null && cash < target.PurchasePrice)
            {
                return "Need " + FormatCash(target.PurchasePrice) + ".";
            }
            if (active != null)
            {
                // Tasinmada eski mekan satisi kasaya girer; nakit + satis
                // fiyati karsiliyorsa pin acik sayilir (nakliye execution'da).
                VenueDefinitionData oldDefinition = null;
                if (catalog != null) catalog.TryGetVenue(active.VenueDefinitionId, out oldDefinition);
                int sale = oldDefinition != null && balance != null
                    ? new RelocationCalculator(catalog).CalculateSaleValue(active, oldDefinition, balance)
                    : 0;
                if (cash + sale < target.PurchasePrice)
                {
                    return "Need " + FormatCash(target.PurchasePrice)
                        + " — your venue sale is included.";
                }
            }
            return "";
        }

        public static bool CanBuy(GameState state, VenueDefinitionData target, IContentCatalog catalog)
        {
            return string.IsNullOrEmpty(GetLockReasonEn(state, target, catalog));
        }

        private static VenueDefinitionData FindVenueForTier(IContentCatalog catalog, Neighborhood neighborhood, VenueTier tier)
        {
            if (catalog == null || catalog.Venues == null) return null;
            VenueDefinitionData best = null;
            foreach (VenueDefinitionData definition in catalog.Venues)
            {
                if (definition == null || definition.Neighborhood != neighborhood || definition.Tier != tier) continue;
                if (best == null || string.CompareOrdinal(definition.Id, best.Id) < 0) best = definition;
            }
            return best;
        }

        /// <summary>
        /// Harita pinleri: her mahallede istenen basamagin satilik pini,
        /// bir ust basamagin kilitli onizlemesi, rakip pinleri ve aktif
        /// mekan pini. Rakip listesi bossa varsayilan rakipler kurulur
        /// (CityMap sahnesinde RivalManager yokken de isimler gorunsun).
        /// </summary>
        public static IReadOnlyList<CityMapPin> GetPins(GameState state, IContentCatalog catalog)
        {
            var result = new List<CityMapPin>();
            if (state == null || catalog == null) return result;
            RivalDefaults.EnsureDefaultRivals(state);

            VenueInstanceState active = RelocationCalculator.FindActiveVenue(state);
            int desiredTier = active != null ? (int)active.Tier + 1 : (int)VenueTier.Tier1;
            Neighborhood[] hoods = { Neighborhood.Harbor, Neighborhood.Market, Neighborhood.Seaside };

            for (int h = 0; h < hoods.Length; h++)
            {
                Neighborhood hood = hoods[h];
                float x, y;
                VenuePoint(hood, out x, out y);

                VenueDefinitionData desired = FindVenueForTier(catalog, hood, (VenueTier)desiredTier);
                if (desired != null)
                {
                    string reason = GetLockReasonEn(state, desired, catalog);
                    bool owned = active != null && active.VenueDefinitionId == desired.Id;
                    result.Add(new CityMapPin
                    {
                        Kind = owned ? CityMapPinKind.Owned : CityMapPinKind.ForSale,
                        Venue = desired,
                        Neighborhood = hood,
                        Tier = desired.Tier,
                        Price = desired.PurchasePrice,
                        TitleEn = VenueTitle(desired),
                        ShortLabelEn = owned
                            ? "Your venue"
                            : VenueShortName(desired) + " · " + FormatCash(desired.PurchasePrice)
                                + (string.IsNullOrEmpty(reason) ? "" : " (locked)"),
                        LockReasonEn = owned ? "" : reason,
                        CanBuy = !owned && string.IsNullOrEmpty(reason),
                        NormalizedX = x,
                        NormalizedY = y
                    });
                }

                int lockedTier = desiredTier + 1;
                if (lockedTier <= (int)VenueTier.Tier3)
                {
                    VenueDefinitionData locked = FindVenueForTier(catalog, hood, (VenueTier)lockedTier);
                    if (locked != null)
                    {
                        float lx, ly;
                        LockedPoint(hood, out lx, out ly);
                        result.Add(new CityMapPin
                        {
                            Kind = CityMapPinKind.LockedTier,
                            Venue = locked,
                            Neighborhood = hood,
                            Tier = locked.Tier,
                            Price = locked.PurchasePrice,
                            TitleEn = VenueTitle(locked),
                            ShortLabelEn = "Tier " + lockedTier + " · " + FormatCash(locked.PurchasePrice) + " (locked)",
                            LockReasonEn = GetLockReasonEn(state, locked, catalog),
                            CanBuy = false,
                            NormalizedX = lx,
                            NormalizedY = ly
                        });
                    }
                }
            }

            if (active != null)
            {
                float ax, ay;
                VenuePoint(active.Neighborhood, out ax, out ay);
                VenueDefinitionData activeDef = null;
                catalog.TryGetVenue(active.VenueDefinitionId, out activeDef);
                if (activeDef != null && !HasVenuePin(result, activeDef.Id))
                {
                    result.Add(new CityMapPin
                    {
                        Kind = CityMapPinKind.Owned,
                        Venue = activeDef,
                        Neighborhood = active.Neighborhood,
                        Tier = active.Tier,
                        Price = activeDef.PurchasePrice,
                        TitleEn = VenueTitle(activeDef),
                        ShortLabelEn = "Your venue",
                        LockReasonEn = "",
                        CanBuy = false,
                        NormalizedX = ax,
                        NormalizedY = ay
                    });
                }
            }

            if (state.Rivals != null)
            {
                for (int i = 0; i < state.Rivals.Count; i++)
                {
                    RivalState rival = state.Rivals[i];
                    if (rival == null) continue;
                    float rx, ry;
                    RivalPoint(rival.Neighborhood, out rx, out ry);
                    result.Add(new CityMapPin
                    {
                        Kind = CityMapPinKind.Rival,
                        Rival = rival,
                        Neighborhood = rival.Neighborhood,
                        Tier = rival.Tier,
                        Price = rival.VenueValue,
                        TitleEn = string.IsNullOrEmpty(rival.DisplayName) ? rival.RivalId : rival.DisplayName,
                        ShortLabelEn = "Rival: " + (string.IsNullOrEmpty(rival.DisplayName) ? rival.RivalId : rival.DisplayName),
                        LockReasonEn = "Rival venue — not for sale.",
                        CanBuy = false,
                        NormalizedX = rx,
                        NormalizedY = ry
                    });
                }
            }

            result.Sort(delegate (CityMapPin a, CityMapPin b)
            {
                int byHood = ((int)a.Neighborhood).CompareTo((int)b.Neighborhood);
                if (byHood != 0) return byHood;
                int byKind = ((int)a.Kind).CompareTo((int)b.Kind);
                if (byKind != 0) return byKind;
                return string.CompareOrdinal(a.TitleEn ?? "", b.TitleEn ?? "");
            });
            return result;
        }

        private static bool HasVenuePin(List<CityMapPin> pins, string venueId)
        {
            for (int i = 0; i < pins.Count; i++)
            {
                if (pins[i] != null && pins[i].VenueId == venueId) return true;
            }
            return false;
        }

        public static string VenueTitle(VenueDefinitionData venue)
        {
            if (venue == null) return "";
            string name = !string.IsNullOrEmpty(venue.DisplayNameEn) ? venue.DisplayNameEn : venue.Id;
            return NeighborhoodNameEn(venue.Neighborhood) + " · Tier " + (int)venue.Tier + " · " + name;
        }

        private static string VenueShortName(VenueDefinitionData venue)
        {
            return !string.IsNullOrEmpty(venue.DisplayNameEn) ? venue.DisplayNameEn : venue.Id;
        }

        /// <summary>Secili pin detay karti metni (Ingilizce, cok satirli).</summary>
        public static string DescribePinEn(CityMapPin pin, GameState state)
        {
            if (pin == null) return "Select a pin on the map.";
            var lines = new List<string>();
            int cash = state != null && state.Resources != null ? state.Resources.Cash : 0;
            if (pin.Kind == CityMapPinKind.Rival)
            {
                lines.Add(pin.TitleEn);
                lines.Add(NeighborhoodNameEn(pin.Neighborhood) + " · Tier " + (int)pin.Tier
                    + " · rival value " + FormatCash(pin.Price));
                if (pin.Rival != null)
                {
                    lines.Add("Attraction " + Math.Round(pin.Rival.Attraction)
                        + " · Reputation " + Math.Round(pin.Rival.Reputation));
                }
                lines.Add(pin.LockReasonEn);
                return string.Join("\n", lines.ToArray());
            }
            lines.Add(pin.TitleEn);
            lines.Add("Price " + FormatCash(pin.Price) + " · Your cash " + FormatCash(cash));
            if (pin.Venue != null && !string.IsNullOrEmpty(pin.Venue.ParavanNameEn))
            {
                lines.Add("Front: " + pin.Venue.ParavanNameEn);
            }
            lines.Add(GetNeighborhoodBlurbEn(pin.Neighborhood));
            if (pin.Kind == CityMapPinKind.Owned)
            {
                lines.Add("This is your current venue.");
            }
            else if (!string.IsNullOrEmpty(pin.LockReasonEn))
            {
                lines.Add(pin.LockReasonEn);
            }
            else
            {
                lines.Add(state != null && RelocationCalculator.FindActiveVenue(state) != null
                    ? "Relocating sells your current venue first."
                    : "Ready to buy.");
            }
            return string.Join("\n", lines.ToArray());
        }
    }
}
