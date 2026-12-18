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
        // map_city_overview.png: vurgulanan arsalar/iskele bolgesi.
        // Harbor = sol-alt liman, Market = ust-orta arsa, Seaside = sag sahil.
        // Koordinatlar 0-1 normalize (Unity: sol-alt kok).
        private static void VenuePoint(Neighborhood neighborhood, out float x, out float y)
        {
            switch (neighborhood)
            {
                case Neighborhood.Market: x = 0.54f; y = 0.69f; return;
                case Neighborhood.Seaside: x = 0.79f; y = 0.56f; return;
                default: x = 0.26f; y = 0.57f; return;
            }
        }

        private static void RivalPoint(Neighborhood neighborhood, out float x, out float y)
        {
            switch (neighborhood)
            {
                case Neighborhood.Market: x = 0.48f; y = 0.56f; return;
                case Neighborhood.Seaside: x = 0.72f; y = 0.54f; return;
                default: x = 0.31f; y = 0.50f; return;
            }
        }

        private static void LockedPoint(Neighborhood neighborhood, out float x, out float y)
        {
            switch (neighborhood)
            {
                case Neighborhood.Market: x = 0.49f; y = 0.80f; return;
                case Neighborhood.Seaside: x = 0.68f; y = 0.67f; return;
                default: x = 0.18f; y = 0.66f; return;
            }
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
                return "Preview — reach " + FormatCash(requiredCash)
                    + " on the street to unlock venue purchases.";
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

        /// <summary>
        /// Harita acikken nakit/state degisirse (or. debug top-up, pasif gelir) mevcut
        /// pinlerin kilit durumunu guncel durumdan yeniden hesaplar. Pin kimligi/konumu
        /// korunur; yalniz ForSale/LockedTier pinlerin kilit metni ve satin alinabilirligi
        /// tazelenir. Boylece eski nakitla olusmus "LOCKED" etiketi ve pasif BuyButton
        /// state degisiminden sonra bayat kalmaz.
        /// </summary>
        public static void RefreshAvailability(IReadOnlyList<CityMapPin> pins, GameState state, IContentCatalog catalog)
        {
            if (pins == null || state == null || catalog == null) return;
            for (int i = 0; i < pins.Count; i++)
            {
                CityMapPin pin = pins[i];
                if (pin == null || pin.Venue == null) continue;
                if (pin.Kind == CityMapPinKind.ForSale)
                {
                    string reason = GetLockReasonEn(state, pin.Venue, catalog) ?? "";
                    pin.LockReasonEn = reason;
                    pin.CanBuy = string.IsNullOrEmpty(reason);
                    pin.ShortLabelEn = VenueShortName(pin.Venue) + " · " + FormatCash(pin.Price)
                        + (pin.CanBuy ? "" : " (locked)");
                }
                else if (pin.Kind == CityMapPinKind.LockedTier)
                {
                    pin.LockReasonEn = GetLockReasonEn(state, pin.Venue, catalog) ?? "";
                    pin.CanBuy = false;
                }
            }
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
                        TitleEn = string.IsNullOrEmpty(rival.DisplayName)
                            ? MilestoneDefinitions.HumanizeId(rival.RivalId) : rival.DisplayName,
                        ShortLabelEn = "Rival: " + (string.IsNullOrEmpty(rival.DisplayName)
                            ? MilestoneDefinitions.HumanizeId(rival.RivalId) : rival.DisplayName),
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

        /// <summary>Harita üzerindeki yüzen pin etiketi (ad + kilit ibaresi; ham ID yok).</summary>
        public static string GetPinLabelEn(CityMapPin pin)
        {
            if (pin == null) return "";
            string name = pin.Rival != null
                ? pin.TitleEn
                : (pin.Venue != null && !string.IsNullOrEmpty(pin.Venue.DisplayNameEn) ? pin.Venue.DisplayNameEn : pin.TitleEn);
            if (string.IsNullOrEmpty(name)) name = pin.ShortLabelEn;
            if (pin.Kind == CityMapPinKind.LockedTier
                || (pin.Kind == CityMapPinKind.ForSale && !pin.CanBuy))
            {
                name = name + " · LOCKED";
            }
            return name;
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
                    // HUD ile ayni ad ve olcek: Reputation 0-5 yildiz degeri (35 -> 1.8).
                    float reputationRating = Math.Max(0f, Math.Min(100f, pin.Rival.Reputation)) / 20f;
                    lines.Add("Attraction " + Math.Round(pin.Rival.Attraction)
                        + " · Reputation " + reputationRating.ToString("0.0", CultureInfo.InvariantCulture));
                }
                lines.Add(pin.LockReasonEn);
                return string.Join("\n", lines.ToArray());
            }
            lines.Add(pin.TitleEn);
            lines.Add("Price " + FormatCash(pin.Price) + " · Rent " + FormatCash(pin.Venue != null ? pin.Venue.BaseRentPerNight : 0) + "/night");
            lines.Add("Your cash " + FormatCash(cash) + (pin.Venue != null && !string.IsNullOrEmpty(pin.Venue.ParavanNameEn)
                ? " · Front: " + pin.Venue.ParavanNameEn : ""));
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

    /// <summary>Harita pininin yerleşim sonucu (piksel, sol-üst kok; MapRoot 1380x776 referans).</summary>
    public struct CityMapPinMarker
    {
        public float PinCenterX;
        public float PinCenterY;
        public float LabelCenterX;
        public float LabelCenterY;
        public float LabelWidth;
        public float LabelHeight;
    }

    /// <summary>Harita üzerinde pin/etiketlerin altında kalmaması gereken dikdörtgen (sol-üst kok).</summary>
    public struct CityMapPinRect
    {
        public float X;
        public float Y;
        public float Width;
        public float Height;
    }

    /// <summary>
    /// Deterministik pin/etiket yerleşimi (BUG-R5-07): pin ikonları harita
    /// noktasına oturur; aynı noktaya düşen pinler hafif kaydırılır; etiket
    /// kapsülleri önceki etiket/pin kutularıyla çakışmayacak adaya taşınır ve
    /// harita sınırları içinde kalır. Saf C#, EditMode'da test edilir.
    /// </summary>
    public static class CityMapPinLayout
    {
        // ART retest12 (08*): pin ikonları 128 px kaynaktan küçülünce ~12 px'e
        // düşüyordu; pin kutusu 72x88'e büyütülür (ikon ~%12 daha okunur).
        public const float DefaultPinWidth = 72f;
        public const float DefaultPinHeight = 88f;
        public const float DefaultLabelHeight = 34f;
        public const float MinLabelWidth = 120f;
        public const float MaxLabelWidth = 230f;
        /// <summary>YOU balonunun kapsul olcusu (CityMapPanel.CreateYouBubble ile ayni).</summary>
        public const float YouBubbleWidth = 112f;
        public const float YouBubbleHeight = 36f;
        /// <summary>YOU balonu ile pin ustu arasindaki bosluk.</summary>
        public const float YouBubbleGap = 4f;
        private const float EdgeMargin = 8f;
        private const float LabelGap = 8f;
        private const float LabelSideGap = 10f;
        private const float OverlapPadding = 6f;

        public static float EstimateLabelWidth(string text)
        {
            if (string.IsNullOrEmpty(text)) return MinLabelWidth;
            float width = 24f;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ') width += 4.8f;
                else if (c == '·' || c == 'i' || c == 'l' || c == 'I' || c == '1') width += 5.6f;
                else if (char.IsUpper(c)) width += 10.8f;
                else width += 8.8f;
            }
            if (width < MinLabelWidth) return MinLabelWidth;
            if (width > MaxLabelWidth) return MaxLabelWidth;
            return width;
        }

        /// <summary>YOU balonunun pin merkezine gore dikdortgeni (sol-ust kok, harita koordinati).</summary>
        public static CityMapPinRect YouBubbleRect(float pinCenterX, float pinCenterY, float pinHeight = DefaultPinHeight)
        {
            float centerY = pinCenterY - (pinHeight * 0.5f + YouBubbleGap + YouBubbleHeight * 0.5f);
            return new CityMapPinRect
            {
                X = pinCenterX - YouBubbleWidth * 0.5f,
                Y = centerY - YouBubbleHeight * 0.5f,
                Width = YouBubbleWidth,
                Height = YouBubbleHeight
            };
        }

        public static CityMapPinRect PinRect(float pinCenterX, float pinCenterY,
            float pinWidth = DefaultPinWidth, float pinHeight = DefaultPinHeight)
        {
            return new CityMapPinRect
            {
                X = pinCenterX - pinWidth * 0.5f,
                Y = pinCenterY - pinHeight * 0.5f,
                Width = pinWidth,
                Height = pinHeight
            };
        }

        public static CityMapPinRect LabelRect(CityMapPinMarker marker)
        {
            return new CityMapPinRect
            {
                X = marker.LabelCenterX - marker.LabelWidth * 0.5f,
                Y = marker.LabelCenterY - marker.LabelHeight * 0.5f,
                Width = marker.LabelWidth,
                Height = marker.LabelHeight
            };
        }

        private static int Priority(CityMapPin pin)
        {
            if (pin == null) return 99;
            switch (pin.Kind)
            {
                case CityMapPinKind.Owned: return 0;
                case CityMapPinKind.ForSale: return 1;
                case CityMapPinKind.Rival: return 2;
                default: return 3;
            }
        }

        private struct Rect
        {
            public float X;
            public float Y;
            public float Width;
            public float Height;

            public float CenterX { get { return X + Width * 0.5f; } }
            public float CenterY { get { return Y + Height * 0.5f; } }
        }

        private static float OverlapArea(Rect a, Rect b, float padding)
        {
            float left = Math.Max(a.X, b.X - padding);
            float right = Math.Min(a.X + a.Width, b.X + b.Width + padding);
            float top = Math.Max(a.Y, b.Y - padding);
            float bottom = Math.Min(a.Y + a.Height, b.Y + b.Height + padding);
            if (right <= left || bottom <= top) return 0f;
            return (right - left) * (bottom - top);
        }

        private static Rect MakePinRect(float cx, float cy, float pinW, float pinH)
        {
            Rect r = new Rect();
            r.X = cx - pinW * 0.5f;
            r.Y = cy - pinH * 0.5f;
            r.Width = pinW;
            r.Height = pinH;
            return r;
        }

        private static Rect MakeLabelRect(float cx, float cy, float labelW, float labelH, float mapW, float mapH)
        {
            float clampedX = cx;
            float clampedY = cy;
            if (labelW + EdgeMargin * 2f >= mapW) clampedX = mapW * 0.5f;
            else clampedX = Math.Max(EdgeMargin + labelW * 0.5f, Math.Min(mapW - EdgeMargin - labelW * 0.5f, cx));
            if (labelH + EdgeMargin * 2f >= mapH) clampedY = mapH * 0.5f;
            else clampedY = Math.Max(EdgeMargin + labelH * 0.5f, Math.Min(mapH - EdgeMargin - labelH * 0.5f, cy));
            Rect r = new Rect();
            r.X = clampedX - labelW * 0.5f;
            r.Y = clampedY - labelH * 0.5f;
            r.Width = labelW;
            r.Height = labelH;
            return r;
        }

        public static IReadOnlyList<CityMapPinMarker> Compute(IReadOnlyList<CityMapPin> pins,
            float mapWidth, float mapHeight, float pinWidth = DefaultPinWidth,
            float pinHeight = DefaultPinHeight, float labelHeight = DefaultLabelHeight,
            IReadOnlyList<CityMapPinRect> avoidRects = null, int youPinIndex = -1)
        {
            CityMapPinMarker[] results = new CityMapPinMarker[pins != null ? pins.Count : 0];
            if (pins == null || pins.Count == 0 || mapWidth <= 0f || mapHeight <= 0f) return results;
            if (pinWidth <= 0f) pinWidth = DefaultPinWidth;
            if (pinHeight <= 0f) pinHeight = DefaultPinHeight;
            if (labelHeight <= 0f) labelHeight = DefaultLabelHeight;

            List<int> order = new List<int>();
            for (int i = 0; i < pins.Count; i++)
            {
                if (pins[i] != null) order.Add(i);
            }
            order.Sort(delegate (int a, int b)
            {
                int byPriority = Priority(pins[a]).CompareTo(Priority(pins[b]));
                if (byPriority != 0) return byPriority;
                return a.CompareTo(b);
            });

            List<Rect> obstacles = new List<Rect>();
            if (avoidRects != null)
            {
                for (int i = 0; i < avoidRects.Count; i++)
                {
                    CityMapPinRect r = avoidRects[i];
                    if (r.Width <= 0f || r.Height <= 0f) continue;
                    Rect obstacle = new Rect();
                    obstacle.X = r.X;
                    obstacle.Y = r.Y;
                    obstacle.Width = r.Width;
                    obstacle.Height = r.Height;
                    obstacles.Add(obstacle);
                }
            }
            List<Rect> placedPins = new List<Rect>();
            List<Rect> placedLabels = new List<Rect>();
            List<Rect> placedBubbles = new List<Rect>();

            for (int o = 0; o < order.Count; o++)
            {
                int index = order[o];
                CityMapPin pin = pins[index];
                bool isYou = youPinIndex >= 0 && index == youPinIndex;
                float nx = Math.Max(0f, Math.Min(1f, pin.NormalizedX));
                float ny = Math.Max(0f, Math.Min(1f, pin.NormalizedY));
                float anchorX = nx * mapWidth;
                float anchorY = (1f - ny) * mapHeight;

                // Pin ikonu: uc noktasi harita noktasinda; ayni noktaya dusen pinler kaydirilir.
                // Aday pinler onceki pinler, etiketler, YOU balonlari ve kacindirilan
                // dikdortgenlerle (detay karti) cakismayacak sekilde secilir.
                float baseX = anchorX;
                float baseY = anchorY - pinHeight * 0.5f;
                float pinCenterX;
                float pinCenterY;
                ChoosePinCenter(baseX, baseY, pinWidth, pinHeight, mapWidth, mapHeight, placedPins,
                    placedLabels, placedBubbles, obstacles, isYou, out pinCenterX, out pinCenterY);
                Rect pinRect = MakePinRect(pinCenterX, pinCenterY, pinWidth, pinHeight);
                Rect ownBubbleRect = default(Rect);
                bool hasOwnBubble = isYou;
                if (hasOwnBubble)
                {
                    CityMapPinRect bubble = YouBubbleRect(pinCenterX, pinCenterY, pinHeight);
                    ownBubbleRect = MakeRect(bubble.X, bubble.Y, bubble.Width, bubble.Height);
                }

                string labelText = CityMapPinCatalog.GetPinLabelEn(pin);
                float labelW = EstimateLabelWidth(labelText);
                float labelH = labelHeight;

                List<Rect> candidates = BuildLabelCandidates(pinCenterX, pinCenterY, pinWidth, pinHeight,
                    labelW, labelH, mapWidth, mapHeight);
                Rect chosen = candidates.Count > 0 ? candidates[0] : MakeLabelRect(pinCenterX, pinCenterY, labelW, labelH, mapWidth, mapHeight);
                float bestOverlap = float.MaxValue;
                for (int c = 0; c < candidates.Count; c++)
                {
                    Rect candidate = candidates[c];
                    float overlap = 0f;
                    // Etiket kendi pinine de binmesin (ozellikle capraz adaylar).
                    overlap += OverlapArea(candidate, pinRect, 2f);
                    if (hasOwnBubble) overlap += OverlapArea(candidate, ownBubbleRect, OverlapPadding);
                    for (int l = 0; l < placedLabels.Count; l++)
                        overlap += OverlapArea(candidate, placedLabels[l], OverlapPadding);
                    for (int p = 0; p < placedPins.Count; p++)
                        overlap += OverlapArea(candidate, placedPins[p], OverlapPadding * 0.5f);
                    for (int b = 0; b < placedBubbles.Count; b++)
                        overlap += OverlapArea(candidate, placedBubbles[b], OverlapPadding);
                    for (int ob = 0; ob < obstacles.Count; ob++)
                        overlap += OverlapArea(candidate, obstacles[ob], OverlapPadding);
                    if (overlap <= 0f)
                    {
                        chosen = candidate;
                        bestOverlap = 0f;
                        break;
                    }
                    if (overlap < bestOverlap)
                    {
                        bestOverlap = overlap;
                        chosen = candidate;
                    }
                }

                placedPins.Add(pinRect);
                if (hasOwnBubble) placedBubbles.Add(ownBubbleRect);
                placedLabels.Add(chosen);

                CityMapPinMarker marker = new CityMapPinMarker();
                marker.PinCenterX = pinCenterX;
                marker.PinCenterY = pinCenterY;
                marker.LabelCenterX = chosen.CenterX;
                marker.LabelCenterY = chosen.CenterY;
                marker.LabelWidth = labelW;
                marker.LabelHeight = labelH;
                results[index] = marker;
            }
            return results;
        }

        private static Rect MakeRect(float x, float y, float width, float height)
        {
            Rect r = new Rect();
            r.X = x;
            r.Y = y;
            r.Width = width;
            r.Height = height;
            return r;
        }

        private static void ChoosePinCenter(float baseX, float baseY, float pinW, float pinH,
            float mapW, float mapH, List<Rect> placedPins, List<Rect> placedLabels, List<Rect> placedBubbles,
            List<Rect> obstacles, bool isYou, out float centerX, out float centerY)
        {
            float minX = EdgeMargin + pinW * 0.5f;
            float maxX = mapW - EdgeMargin - pinW * 0.5f;
            float minY = EdgeMargin + pinH * 0.5f;
            float maxY = mapH - EdgeMargin - pinH * 0.5f;
            float clampedX = Math.Max(minX, Math.Min(maxX, baseX));
            float clampedY = Math.Max(minY, Math.Min(maxY, baseY));

            float[] offsets =
            {
                0f, 0f,
                0f, -(pinH * 0.72f),
                pinW * 0.95f, 0f,
                -(pinW * 0.95f), 0f,
                0f, pinH * 0.72f,
                pinW * 0.85f, -(pinH * 0.62f),
                -(pinW * 0.85f), -(pinH * 0.62f),
                pinW * 0.85f, pinH * 0.62f,
                -(pinW * 0.85f), pinH * 0.62f,
                0f, -(pinH * 1.45f),
                pinW * 1.6f, 0f,
                -(pinW * 1.6f), 0f,
                0f, pinH * 1.45f,
                pinW * 1.6f, -(pinH * 0.8f),
                -(pinW * 1.6f), -(pinH * 0.8f)
            };
            float bestOverlap = float.MaxValue;
            centerX = clampedX;
            centerY = clampedY;
            for (int i = 0; i < offsets.Length; i += 2)
            {
                float cx = Math.Max(minX, Math.Min(maxX, clampedX + offsets[i]));
                float cy = Math.Max(minY, Math.Min(maxY, clampedY + offsets[i + 1]));
                Rect candidate = MakePinRect(cx, cy, pinW, pinH);
                float overlap = 0f;
                for (int p = 0; p < placedPins.Count; p++)
                    overlap += OverlapArea(candidate, placedPins[p], 6f);
                for (int l = 0; l < placedLabels.Count; l++)
                    overlap += OverlapArea(candidate, placedLabels[l], 0f);
                for (int b = 0; b < placedBubbles.Count; b++)
                    overlap += OverlapArea(candidate, placedBubbles[b], 4f);
                for (int ob = 0; ob < obstacles.Count; ob++)
                    overlap += OverlapArea(candidate, obstacles[ob], 4f);
                if (isYou && overlap <= 0f)
                {
                    CityMapPinRect bubble = YouBubbleRect(cx, cy, pinH);
                    Rect bubbleRect = MakeRect(bubble.X, bubble.Y, bubble.Width, bubble.Height);
                    for (int p = 0; p < placedPins.Count; p++)
                        overlap += OverlapArea(bubbleRect, placedPins[p], 4f);
                    for (int l = 0; l < placedLabels.Count; l++)
                        overlap += OverlapArea(bubbleRect, placedLabels[l], 4f);
                    for (int b = 0; b < placedBubbles.Count; b++)
                        overlap += OverlapArea(bubbleRect, placedBubbles[b], 4f);
                    for (int ob = 0; ob < obstacles.Count; ob++)
                        overlap += OverlapArea(bubbleRect, obstacles[ob], 4f);
                }
                if (overlap <= 0f)
                {
                    centerX = cx;
                    centerY = cy;
                    return;
                }
                if (overlap < bestOverlap)
                {
                    bestOverlap = overlap;
                    centerX = cx;
                    centerY = cy;
                }
            }
        }

        private static List<Rect> BuildLabelCandidates(float pinX, float pinY, float pinW, float pinH,
            float labelW, float labelH, float mapW, float mapH)
        {
            List<Rect> list = new List<Rect>();
            float sideX = pinW * 0.5f + LabelSideGap + labelW * 0.5f;
            float sideY = pinH * 0.5f + LabelGap + labelH * 0.5f;
            float yStep = labelH + 8f;
            float xStep = labelW + 10f;

            // 1) Tercih sirasi: alt, ust, sag, sol, sonra caprazlar.
            AddCandidate(list, pinX, pinY + sideY, labelW, labelH, mapW, mapH);
            AddCandidate(list, pinX, pinY - sideY, labelW, labelH, mapW, mapH);
            AddCandidate(list, pinX + sideX, pinY, labelW, labelH, mapW, mapH);
            AddCandidate(list, pinX - sideX, pinY, labelW, labelH, mapW, mapH);
            AddCandidate(list, pinX + pinW * 0.5f + LabelSideGap + labelW * 0.5f, pinY + sideY, labelW, labelH, mapW, mapH);
            AddCandidate(list, pinX - pinW * 0.5f - LabelSideGap - labelW * 0.5f, pinY + sideY, labelW, labelH, mapW, mapH);
            AddCandidate(list, pinX + pinW * 0.5f + LabelSideGap + labelW * 0.5f, pinY - sideY, labelW, labelH, mapW, mapH);
            AddCandidate(list, pinX - pinW * 0.5f - LabelSideGap - labelW * 0.5f, pinY - sideY, labelW, labelH, mapW, mapH);

            // 2) Genisleyen halkalar: dikey/yatay kaydirma + spiral tarama.
            for (int ring = 1; ring <= 4; ring++)
            {
                AddCandidate(list, pinX, pinY + sideY + ring * yStep, labelW, labelH, mapW, mapH);
                AddCandidate(list, pinX, pinY - sideY - ring * yStep, labelW, labelH, mapW, mapH);
                AddCandidate(list, pinX + sideX + ring * xStep * 0.55f, pinY, labelW, labelH, mapW, mapH);
                AddCandidate(list, pinX - sideX - ring * xStep * 0.55f, pinY, labelW, labelH, mapW, mapH);
            }
            for (int ring = 1; ring <= 3; ring++)
            {
                float radius = 64f + ring * 56f;
                for (int step = 0; step < 12; step++)
                {
                    double angle = step * Math.PI / 6.0 + ring * 0.26;
                    float cx = pinX + (float)Math.Cos(angle) * (radius + labelW * 0.25f);
                    float cy = pinY + (float)Math.Sin(angle) * radius;
                    AddCandidate(list, cx, cy, labelW, labelH, mapW, mapH);
                }
            }
            return list;
        }

        private static void AddCandidate(List<Rect> list, float cx, float cy, float labelW, float labelH,
            float mapW, float mapH)
        {
            Rect rect = MakeLabelRect(cx, cy, labelW, labelH, mapW, mapH);
            // Ayni dikdortgeni tekrar ekleme (kenara kenetlenen adaylar).
            for (int i = 0; i < list.Count; i++)
            {
                if (Math.Abs(list[i].X - rect.X) < 0.5f && Math.Abs(list[i].Y - rect.Y) < 0.5f) return;
            }
            list.Add(rect);
        }
    }
}
