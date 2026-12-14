using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Mekân basamağına göre arka plan sprite anahtarları (yalnız seçim; UX-C/HA
    /// sahnesine yalnız sprite seçimiyle temas). 1. basamak harap başlar,
    /// 2. basamak yarı harap gelir, 3. basamak temiz gelir (MASTER).
    /// Tadilat yapılmışsa yenilenmiş varyant seçilir.
    /// </summary>
    public static class VenueBackgroundKeys
    {
        public const string Tier1Ruined = "bgd_tier1_room_ruined";
        public const string Tier1Renovated = "bgd_tier1_room_renovated";
        public const string Tier2Worn = "bgd_tier2_room_worn";
        public const string Tier2Renovated = "bgd_tier2_room_renovated";
        public const string Tier3Luxury = "bgd_tier3_room_luxury";

        public const string ThemeCoffeehouse = "bgd_theme_wall_coffeehouse";
        public const string ThemeNeonClub = "bgd_theme_wall_neonclub";
        public const string ThemeRetroLasVegas = "bgd_theme_wall_vegas";
        public const string ThemePalaceLuxury = "bgd_theme_wall_palace";

        /// <summary>Tema duvarı arka plan anahtarı; tema yoksa null (basamak arka planı kullanılır).</summary>
        public static string GetThemeSpriteKey(ThemeKind theme)
        {
            switch (theme)
            {
                case ThemeKind.Coffeehouse: return ThemeCoffeehouse;
                case ThemeKind.NeonClub: return ThemeNeonClub;
                case ThemeKind.RetroLasVegas: return ThemeRetroLasVegas;
                case ThemeKind.PalaceLuxury: return ThemePalaceLuxury;
                default: return null;
            }
        }

        public static string GetSpriteKey(VenueTier tier, bool hasCompletedRenovation)
        {
            switch (tier)
            {
                case VenueTier.Tier2:
                    return hasCompletedRenovation ? Tier2Renovated : Tier2Worn;
                case VenueTier.Tier3:
                    return Tier3Luxury;
                default:
                    return hasCompletedRenovation ? Tier1Renovated : Tier1Ruined;
            }
        }

        public static bool HasCompletedRenovation(VenueInstanceState venue)
        {
            return venue != null && venue.CompletedRenovationIds != null && venue.CompletedRenovationIds.Count > 0;
        }
    }
}
