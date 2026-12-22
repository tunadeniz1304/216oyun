using System.Collections.Generic;
using HouseEdge.Data;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// M13-C: <see cref="VenueGridKitPlanner"/> çıktısını SpriteRenderer'larla çizen ince Unity katmanı.
    /// Geometri, sıralama ve sprite anahtarı planlayıcıdan gelir; burada yalnız GameObject kurulur.
    /// Sprite pivotu parça konumuna konur (pivot sözleşmesi: <see cref="VenueGridKitMetrics"/>).
    /// </summary>
    public static class VenueGridKitRenderer
    {
        /// <summary>
        /// Stilin 8 parçasının (6 zemin/duvar + sol/sağ kapı) sprite'ı da atanmış mı. Kapı sprite'ı
        /// eksik eski stil setinde false döner; renderer eski yola (PlaceEdgeOpening) düşer, böylece
        /// kapı hücresi boş kalmaz (sessiz görünmez delik yok) ve oyun kırılmaz.
        /// </summary>
        public static bool IsStyleReady(SurfaceStyleCatalog catalog, string styleId)
        {
            if (catalog == null) return false;
            return VenueGridKitScene.SpritesReady(kind => catalog.GetSprite(styleId, kind) != null);
        }

        /// <summary>
        /// Parçaları <paramref name="parent"/> altında çizer; çizilen parça sayısını döndürür.
        /// Herhangi bir parçanın sprite'ı yoksa hiçbir şey çizmez (0 döner; yarım oda/delik yok,
        /// çağıran önce <see cref="IsStyleReady"/> ile kontrol eder ve eski yola düşer).
        /// </summary>
        public static int Build(Transform parent, IList<VenueGridKitPiece> pieces, SurfaceStyleCatalog catalog)
        {
            if (parent == null || pieces == null || catalog == null) return 0;
            for (int i = 0; i < pieces.Count; i++)
            {
                VenueGridKitPiece piece = pieces[i];
                if (catalog.GetSprite(piece.StyleId, piece.Kind) == null) return 0;
            }
            var root = new GameObject("GridKit");
            root.transform.SetParent(parent, false);
            int drawn = 0;
            for (int i = 0; i < pieces.Count; i++)
            {
                VenueGridKitPiece piece = pieces[i];
                Sprite sprite = catalog.GetSprite(piece.StyleId, piece.Kind);
                var obj = new GameObject(piece.Kind + "_" + piece.CellX + "_" + piece.CellY);
                obj.transform.SetParent(root.transform, false);
                obj.transform.position = new Vector3(piece.WorldX, piece.WorldY, 0f);
                var sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = Color.white;
                sr.sortingLayerName = "Default";
                sr.sortingOrder = piece.SortingOrder;
                drawn++;
            }
            return drawn;
        }
    }
}
