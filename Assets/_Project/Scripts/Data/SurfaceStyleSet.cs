using System.Collections.Generic;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.Data
{
    /// <summary>
    /// M13-B: bir yüzey stilinin (duvar+zemin) 8 parça sprite'ı (6 zemin/duvar + 2 kapı boşluğu).
    /// <see cref="Id"/>, <see cref="VenueSurfaceStyles"/> kimliklerinden biridir (warm_wood, dark_slate, mint_teal).
    /// Sprite'lar Art/GridKit/&lt;stil&gt;/ altındaki kit PNG'leridir (PPU 128, pivot sözleşmesi
    /// <see cref="VenueGridKitMetrics"/> ve pivots.json). Asset'ler
    /// ScriptableObjects/SurfaceStyles/ altında durur; Generate All aynı alanları yeniden doldurur.
    /// </summary>
    [CreateAssetMenu(fileName = "NewSurfaceStyleSet", menuName = "House Edge/Surface Style Set")]
    public class SurfaceStyleSet : ScriptableObject
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public Sprite FloorTile;
        public Sprite WallLeftSeg;
        public Sprite WallRightSeg;
        public Sprite WallLeftEnd;
        public Sprite WallRightEnd;
        public Sprite CornerInner;
        public Sprite WallLeftDoor;
        public Sprite WallRightDoor;

        /// <summary>Parça türüne göre sprite (null olabilir: set eksik).</summary>
        public Sprite GetSprite(VenueGridKitPieceKind kind)
        {
            switch (kind)
            {
                case VenueGridKitPieceKind.Floor: return FloorTile;
                case VenueGridKitPieceKind.WallLeft: return WallLeftSeg;
                case VenueGridKitPieceKind.WallRight: return WallRightSeg;
                case VenueGridKitPieceKind.WallLeftEnd: return WallLeftEnd;
                case VenueGridKitPieceKind.WallRightEnd: return WallRightEnd;
                case VenueGridKitPieceKind.CornerInner: return CornerInner;
                case VenueGridKitPieceKind.WallLeftDoor: return WallLeftDoor;
                case VenueGridKitPieceKind.WallRightDoor: return WallRightDoor;
                default: return null;
            }
        }

        /// <summary>Sprite'ı atanmamış parça türleri (boş = set tam).</summary>
        public List<VenueGridKitPieceKind> MissingParts()
        {
            var missing = new List<VenueGridKitPieceKind>();
            foreach (VenueGridKitPieceKind kind in System.Enum.GetValues(typeof(VenueGridKitPieceKind)))
            {
                if (GetSprite(kind) == null) missing.Add(kind);
            }
            return missing;
        }
    }

    /// <summary>
    /// Stil kimliğinden <see cref="SurfaceStyleSet"/> arama katmanı (renderer'ın tek giriş noktası).
    /// ContentCatalog/IContentCatalog'a dokunmaz: sahne bileşeni set dizisini serileştirir ve burada
    /// katalog kurar. Bilinmeyen/boş kimlik varsayılan sete düşer
    /// (<see cref="VenueSurfaceStyles.DefaultStyleId"/>).
    /// </summary>
    public sealed class SurfaceStyleCatalog
    {
        private readonly SurfaceStyleLookup<SurfaceStyleSet> _lookup;

        public SurfaceStyleCatalog(IEnumerable<SurfaceStyleSet> sets)
        {
            var entries = new List<KeyValuePair<string, SurfaceStyleSet>>();
            if (sets != null)
            {
                foreach (SurfaceStyleSet set in sets)
                {
                    if (set != null) entries.Add(new KeyValuePair<string, SurfaceStyleSet>(set.Id, set));
                }
            }
            _lookup = new SurfaceStyleLookup<SurfaceStyleSet>(entries);
        }

        public int Count { get { return _lookup.Count; } }

        /// <summary>Kimlikten set; bilinmeyen kimlik varsayılana düşer; varsayılan da yoksa null.</summary>
        public SurfaceStyleSet Get(string styleId)
        {
            return _lookup.Get(styleId);
        }

        /// <summary>Kimlik + parça türünden sprite (set yoksa/eksikse null). Anahtar: <see cref="VenueSurfaceStyles.SpriteKey"/>.</summary>
        public Sprite GetSprite(string styleId, VenueGridKitPieceKind kind)
        {
            SurfaceStyleSet set = _lookup.Get(styleId);
            return set == null ? null : set.GetSprite(kind);
        }

        /// <summary>Bilinen stillerden katalogda olmayanlar (boş = 3 stil de kayıtlı).</summary>
        public List<string> MissingKnownStyleIds()
        {
            return _lookup.MissingKnownStyleIds();
        }
    }
}
