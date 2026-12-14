using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Yerleştirilmiş eşyanın izometrik görünümü iskeleti. Konum footprint
    /// merkezinden, sortingOrder footprint köşe hücresinden hesaplanır
    /// (sprite merkezinden değil; bkz. IsometricGridMath). Yön sprite'ı
    /// (0/90/180/270) sahne entegrasyonunda ItemDefinitionId -&gt; sprite eşlemesiyle
    /// atanır; konum rotasyonda değişmez, yalnızca sprite dosyası değişir.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ItemPlacementView : MonoBehaviour
    {
        private SpriteRenderer _renderer;

        public string PlacementId { get; private set; }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        public void Configure(ItemPlacementState placement, Vector3 roomOriginWorld)
        {
            if (placement == null)
            {
                return;
            }

            PlacementId = placement.PlacementId;
            IsoWorldPosition center = IsometricGridMath.FootprintCenterToWorld(
                placement.GridX, placement.GridY, placement.WidthCells, placement.HeightCells);
            transform.position = roomOriginWorld + new Vector3(center.X, center.Y, 0f);
            if (_renderer != null)
            {
                _renderer.sortingOrder = IsometricGridMath.GetSortingOrder(
                    placement.GridX, placement.GridY, placement.WidthCells, placement.HeightCells);
            }
        }
    }
}
