using System;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Yerleştirilmiş eşyanın izometrik görünümü. Konum footprint
    /// merkezinden, sortingOrder footprint köşe hücresinden hesaplanır
    /// (sprite merkezinden değil; bkz. IsometricGridMath).
    ///
    /// D-25 sprite eşlemesi: eşyalar yalnız iki yönlü üretilir — «A» görseli
    /// ve onun yatay aynası. Rotasyon durumu 0/90/180/270° aynen kalır;
    /// 0° ve 180° = «A» (flipX kapalı), 90° ve 270° = «A» flipX. Konum
    /// rotasyonda değişmez; dikdörtgen footprint'te W↔D takası yerleşim
    /// verisinde (WidthCells/HeightCells) tutulur.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ItemPlacementView : MonoBehaviour
    {
        /// <summary>Eşyaya tıklanınca yayımlanır (H-11: masaya oturma dinleyicileri).</summary>
        public static event Action<ItemPlacementView> Clicked;

        private SpriteRenderer _renderer;
        private BoxCollider2D _collider;
        private int _gridX;
        private int _gridY;
        private int _widthCells = 1;
        private int _heightCells = 1;

        public string PlacementId { get; private set; }
        public bool IsSelected { get; private set; }
        public int GridX { get { return _gridX; } }
        public int GridY { get { return _gridY; } }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            // OnMouseDown için tıklama alanı (sprite sınırından beslenir).
            _collider = GetComponent<BoxCollider2D>();
            if (_collider == null) _collider = gameObject.AddComponent<BoxCollider2D>();
            FitColliderToSprite();
        }

        private void OnMouseDown()
        {
            Action<ItemPlacementView> handler = Clicked;
            if (handler != null) handler(this);
        }

        private void FitColliderToSprite()
        {
            if (_collider == null || _renderer == null || _renderer.sprite == null) return;
            Bounds bounds = _renderer.bounds;
            Vector3 lossy = transform.lossyScale;
            float scaleX = Mathf.Approximately(lossy.x, 0f) ? 1f : Mathf.Abs(lossy.x);
            float scaleY = Mathf.Approximately(lossy.y, 0f) ? 1f : Mathf.Abs(lossy.y);
            float width = Mathf.Max(0.1f, bounds.extents.x * 2f / scaleX);
            float height = Mathf.Max(0.1f, bounds.extents.y * 2f / scaleY);
            _collider.size = new Vector2(width, height);
            // Sprite pivotu genelde taban merkezidir: görünüm transform
            // merkezinin üstünde durur, collider offseti bunu taşımalıdır.
            Vector3 delta = bounds.center - transform.position;
            _collider.offset = new Vector2(delta.x / scaleX, delta.y / scaleY);
        }

        public void Configure(ItemPlacementState placement, Vector3 roomOriginWorld)
        {
            Configure(placement, roomOriginWorld, null);
        }

        public void Configure(ItemPlacementState placement, Vector3 roomOriginWorld, Sprite aSprite)
        {
            if (placement == null)
            {
                return;
            }
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();

            PlacementId = placement.PlacementId;
            _gridX = placement.GridX;
            _gridY = placement.GridY;
            _widthCells = placement.WidthCells;
            _heightCells = placement.HeightCells;
            IsoWorldPosition center = IsometricGridMath.FootprintCenterToWorld(
                placement.GridX, placement.GridY, placement.WidthCells, placement.HeightCells);
            transform.position = roomOriginWorld + new Vector3(center.X, center.Y, 0f);
            if (_renderer != null)
            {
                if (aSprite != null) _renderer.sprite = aSprite;
                _renderer.flipX = IsMirroredQuarterTurn(placement.RotationQuarterTurns);
                // BUG-R4-01: dünya sprite'ı UI Canvas'ının altında kalmalı.
                // Canvas ScreenSpaceOverlay kurulur; ScreenSpaceCamera'ya
                // çevrilen görüntülerde de sortingOrder karşılaştırmasında
                // UI (VenueSorting.UiCanvasOrder) önde çizilsin diye dünya
                // düzeni taban ofsetiyle, UI'ın altında kelepçelenir.
                _renderer.sortingLayerName = "Default";
                _renderer.sortingOrder = VenueSorting.ItemOrder(IsometricGridMath.GetSortingOrder(
                    placement.GridX, placement.GridY, placement.WidthCells, placement.HeightCells));
            }
            FitColliderToSprite();
        }

        /// <summary>H-25: seçili eşya altın ton alır; seçim kalkınca nötr beyaza döner.</summary>
        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (_renderer != null)
            {
                _renderer.color = selected
                    ? new Color(1f, 0.88f, 0.45f, 1f)
                    : Color.white;
            }
        }

        /// <summary>Bu görünümün footprint'i verilen hücreyi kapsıyor mu?</summary>
        public bool ContainsCell(int cellX, int cellY)
        {
            return ContainsCell(_gridX, _gridY, _widthCells, _heightCells, cellX, cellY);
        }

        public static bool ContainsCell(int gridX, int gridY, int widthCells, int heightCells, int cellX, int cellY)
        {
            return cellX >= gridX && cellX < gridX + Math_Max1(widthCells)
                && cellY >= gridY && cellY < gridY + Math_Max1(heightCells);
        }

        private static int Math_Max1(int value)
        {
            return value < 1 ? 1 : value;
        }

        /// <summary>D-25: çeyrek dönüş 1/3 (90°/270°) ise «A» yatay aynalıdır.</summary>
        public static bool IsMirroredQuarterTurn(int rotationQuarterTurns)
        {
            int q = ((rotationQuarterTurns % 4) + 4) % 4;
            return q == 1 || q == 3;
        }
    }
}
