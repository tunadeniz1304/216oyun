using System;
using System.Collections.Generic;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Yüzey stili kimlikleri ve sprite anahtarı çözümü (Unity'siz). Stil kimlikleri
    /// tools/art/grid_kit/build_grid_kit.py içindeki skin adlarıdır; sprite anahtarı
    /// <c>&lt;stil&gt;/&lt;parça&gt;</c> (parça = dosya kökü, ör. <c>warm_wood/wall_left_seg</c>).
    /// Bilinmeyen, boş ya da null kimlik mutasyonsuz olarak <see cref="DefaultStyleId"/>'ye düşer.
    /// </summary>
    public static class VenueSurfaceStyles
    {
        public const string DefaultStyleId = "warm_wood";

        private static readonly string[] Known = { "warm_wood", "dark_slate", "mint_teal" };

        /// <summary>Bilinen stil kimlikleri (kopya; sıra sabit).</summary>
        public static IReadOnlyList<string> KnownStyleIds
        {
            get { return (string[])Known.Clone(); }
        }

        /// <summary>Kimlik bilinen bir stile (büyük/küçük harf ve boşluk duyarsız) karşılık geliyor mu.</summary>
        public static bool IsKnown(string styleId)
        {
            return TryCanonical(styleId, out _);
        }

        /// <summary>Kanonik stil kimliği; bilinmiyorsa varsayılan.</summary>
        public static string Resolve(string styleId)
        {
            return TryCanonical(styleId, out string canonical) ? canonical : DefaultStyleId;
        }

        /// <summary>Çözülmüş stil + parça adından sprite anahtarı: <c>&lt;stil&gt;/&lt;parça&gt;</c>.</summary>
        public static string SpriteKey(string styleId, VenueGridKitPieceKind kind)
        {
            return Resolve(styleId) + "/" + VenueGridKitMetrics.Get(kind).PartName;
        }

        private static bool TryCanonical(string styleId, out string canonical)
        {
            canonical = null;
            if (string.IsNullOrWhiteSpace(styleId)) return false;
            string trimmed = styleId.Trim();
            for (int i = 0; i < Known.Length; i++)
            {
                if (string.Equals(Known[i], trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    canonical = Known[i];
                    return true;
                }
            }
            return false;
        }
    }
}
