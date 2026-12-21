using System;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HouseEdge.UI
{
    /// <summary>
    /// FIX-11 (r10): yerleştirme geri bildirimi metinleri. Ham doğrulama anahtarları
    /// ("blocked_by_trash", "overlap", "out_of_bounds"...) kullanıcıya asla basılmaz;
    /// bunlar kısa, insan dili cümlelere eşlenir (tek mesajlık toast kartı).
    /// Saf C# — EditMode'da doğrudan test edilir.
    /// </summary>
    public static class PlacementFeedback
    {
        // R15 (BUG-R15-02): yerleştirme mesajları kısaltıldı; her biri 330 px toast
        // kartında en fazla 2 satıra sığar (18 px Barlow SemiBold, 272 px metin alanı).
        // Toast metni ile tek kaynak: bu sabitler/değerler PlacementModeController
        // tarafından doğrudan gösterilir, başka yerde kopyası tutulmaz.
        public const string BlockedByTrash = "Blocked by trash — clean it up first";
        public const string Occupied = "Blocked: overlap — rotate (R) or cancel (Esc)";
        public const string OutOfBounds = "Outside the room — pick a spot inside";
        public const string TierLocked = "Locked — upgrade your venue first";
        public const string PowerLimit = "Power limit — install electrical first";
        public const string NotEnoughCash = "Not enough cash for that";
        public const string PlacementGeneric = "Can't place here — try another spot";
        public const string MoveGeneric = "Can't move there — try another spot";

        /// <summary>Başarılı yerleştirme bildirimi (ör. "Placed Hi-Lo Table (Standard).").</summary>
        public static string Placed(string itemName, string qualityName)
        {
            string name = string.IsNullOrEmpty(itemName) ? "that item" : itemName;
            return "Placed " + name + " (" + (string.IsNullOrEmpty(qualityName) ? "Standard" : qualityName) + ").";
        }

        /// <summary>Başarılı taşıma bildirimi (ör. "Moved Hi-Lo Table.").</summary>
        public static string Moved(string itemName)
        {
            return "Moved " + (string.IsNullOrEmpty(itemName) ? "that item" : itemName) + ".";
        }

        /// <summary>Başarılı döndürme bildirimi.</summary>
        public static string Rotated(string itemName)
        {
            return "Rotated " + (string.IsNullOrEmpty(itemName) ? "that item" : itemName) + ".";
        }

        /// <summary>Başarılı satış bildirimi (ör. "Sold Chair for $60 (50%).").</summary>
        public static string Sold(string itemName, int refundCash)
        {
            return "Sold " + (string.IsNullOrEmpty(itemName) ? "that item" : itemName)
                + " for " + HudTextFormatter.FormatCash(refundCash) + " (50%).";
        }

        /// <summary>Ham doğrulama nedeni anahtarı mı? (küçük harf + alt çizgi)</summary>
        public static bool LooksLikeReasonCode(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsUpper(c) || c == ' ' || c == '.') return false;
            }
            return text.IndexOf('_') >= 0;
        }

        /// <summary>Geçersiz hayalet tıklaması için insan dili mesajı.</summary>
        public static string ForInvalidPlacement(string reasonCode, bool moving)
        {
            string code = reasonCode ?? "";
            switch (code)
            {
                case "blocked_by_trash": return BlockedByTrash;
                case "overlap": return Occupied;
                case "out_of_bounds": return OutOfBounds;
                case "tier_locked": return TierLocked;
                case "power_limit_exceeded": return PowerLimit;
                default: return moving ? MoveGeneric : PlacementGeneric;
            }
        }

        /// <summary>BuildManager/BuildVenueService başarısız sonucu için insan dili mesajı.</summary>
        public static string ForFailure(string reasonCode, string itemName, bool moving)
        {
            string code = reasonCode ?? "";
            string name = string.IsNullOrEmpty(itemName) ? "that item" : itemName;
            if (code == "insufficient_cash") return "Not enough cash for " + name;
            if (code == "placement_not_found") return "That item is no longer there";
            if (code == "blocked_by_trash" || code == "overlap" || code == "out_of_bounds"
                || code == "tier_locked" || code == "power_limit_exceeded")
            {
                return ForInvalidPlacement(code, moving);
            }
            return moving ? "Can't move " + name + " — try another spot" : "Can't place " + name + " here";
        }
    }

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
    ///
    /// RP-1: eşya ölçeği footprint'e göre referans hedeflerine çekilir
    /// (2x2 masa ~1.95 wu görünür genişlik, 2x1 bar ~1.5 wu, 1x1 slot
    /// ~0.7x1.2 wu) ve altına zemine oturan yumuşak temas gölgesi eklenir.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ItemPlacementView : MonoBehaviour
    {
        /// <summary>Eşyaya tıklanınca yayımlanır (H-11: masaya oturma dinleyicileri).</summary>
        public static event Action<ItemPlacementView> Clicked;

        public const float ScaleSquareLarge = 1.38f;
        public const float ScaleWide = 1.70f;
        public const float ScaleSmall = 1.0f;
        // RP-3 referans R-19 hayalet önizleme renkleri: geçerli yeşil #4AB16C,
        // geçersiz kırmızı #B8413A. FIX-26: aydınlık sahnede eşya silueti net
        // okunsun diye alfa %55 -> %66, hücre dolgusu 0.32 -> 0.38.
        public static readonly Color GhostValidColor = new Color(0.290f, 0.694f, 0.424f, 0.66f);
        public static readonly Color GhostInvalidColor = new Color(0.722f, 0.255f, 0.227f, 0.66f);

        // FIX-23 (r10 / VP10-13): ayak izi çerçevesi parlak yeşil/kırmızı —
        // taban GhostValidColor/GhostInvalidColor değerlerinden türetilir.
        public static readonly Color GhostValidFrameColor = BrightenGhostColor(GhostValidColor);
        public static readonly Color GhostInvalidFrameColor = BrightenGhostColor(GhostInvalidColor);
        public const float GhostFrameThickness = 0.085f;
        public const float GhostCellFillAlpha = 0.38f;

        // İpucu pili (vp10-13): hayaletin üstünde yüzen küçük koyu lacivert-altın
        // kapsül; 16–18 px metin. Metin ve ölçüler PlacementGhostHintLayout ile
        // tek kaynaktan gelir (test: 1920×1080 sınır kutusu).
        public const string GhostHintText = "Click to place · R rotate · Esc cancel";

        // WP-7 (V03): seçili eşya sahne üstünde altın ton + parlak ayak izi halkasıyla
        // işaretlenir. Halka duvar/karakter sıralamasının üstünde, UI ve hayalet
        // ipucunun altında durur (güncel/prefab eski sahnelerde de görünür).
        public static readonly Color SelectedTintColor = new Color(1f, 0.88f, 0.45f, 1f);
        public static readonly Color SelectionRingColor = new Color(1f, 0.82f, 0.34f, 1f);
        public const int SelectionRingSortingOrder = VenueSorting.UiCanvasOrder - 180;
        public const float SelectionRingBaseWidth = 1.5f;
        public const float SelectionRingBaseHeight = 0.75f;

        private static Color BrightenGhostColor(Color baseColor)
        {
            return new Color(
                Mathf.Min(1f, baseColor.r * 1.15f + 0.18f),
                Mathf.Min(1f, baseColor.g * 1.15f + 0.18f),
                Mathf.Min(1f, baseColor.b * 1.15f + 0.18f),
                0.93f);
        }

        /// <summary>Geçerli konum yeşil, geçersiz konum kırmızı (GhostValidColor / GhostInvalidColor).</summary>
        public static Color GhostTint(bool valid)
        {
            return valid ? GhostValidColor : GhostInvalidColor;
        }

        // HE-25: SpriteRenderer dokunun RGB'sini tint ile çarpar. Durum rengini
        // hafifçe karıştır, doygun yeşil/kırmızıyı hücre ve çerçevede koru.
        public static Color GhostSpriteTint(bool valid)
        {
            return Color.Lerp(Color.white, GhostTint(valid), 0.20f);
        }

        /// <summary>Ayak izi hücre dolgusu (aynı renk ailesi, daha düşük alfa).</summary>
        public static Color GhostCellColor(bool valid)
        {
            Color baseColor = GhostTint(valid);
            return new Color(baseColor.r, baseColor.g, baseColor.b, GhostCellFillAlpha);
        }

        /// <summary>Ayak izi dış çerçeve rengi: parlak yeşil (geçerli) / parlak kırmızı (geçersiz).</summary>
        public static Color GhostFrameColor(bool valid)
        {
            return valid ? GhostValidFrameColor : GhostInvalidFrameColor;
        }

        private SpriteRenderer _renderer;
        private BoxCollider2D _collider;
        private SpriteRenderer _shadow;
        private SpriteRenderer _selectionRing;
        private static Sprite _selectionRingSprite;
        private int _gridX;
        private int _gridY;
        private int _widthCells = 1;
        private int _heightCells = 1;
        private float _appliedScale = 1f;
        private bool _configured;
        private int _lastConfiguredGridX;
        private int _lastConfiguredGridY;
        private bool _fxCandidate;
        private int _fxCandidateFrame = -1;

        // HE-52: yerleştirme efekti yalnız BuildChanged ile aynı karede oluşan/taşınan
        // görünümde oynar; kayıttan yükleme ve ilk sahne senkronu tetiklemez.
        private static int _lastBuildChangedFrame = -1;
        private static bool _buildWatcherInstalled;
        private static BuildManager _hookedManager;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPlacementFxStatics()
        {
            _lastBuildChangedFrame = -1;
            _buildWatcherInstalled = false;
            _hookedManager = null;
            SceneManager.sceneLoaded -= OnBuildWatcherSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InstallBuildWatcher()
        {
            if (_buildWatcherInstalled) return;
            _buildWatcherInstalled = true;
            SceneManager.sceneLoaded += OnBuildWatcherSceneLoaded;
        }

        private static void OnBuildWatcherSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            HookBuildManager();
        }

        private static void HookBuildManager()
        {
            // R1-06: yönetici bulunduysa her eşyanın Awake'inde tam sahne aramasını atla.
            if (_hookedManager != null) return;
            BuildManager[] managers = UnityEngine.Object.FindObjectsByType<BuildManager>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < managers.Length; i++)
            {
                if (managers[i] == null) continue;
                managers[i].BuildChanged -= OnAnyBuildChanged;
                managers[i].BuildChanged += OnAnyBuildChanged;
                if (_hookedManager == null) _hookedManager = managers[i];
            }
        }

        private static void OnAnyBuildChanged()
        {
            _lastBuildChangedFrame = Time.frameCount;
        }

        public string PlacementId { get; private set; }
        public bool IsSelected { get; private set; }
        public int GridX { get { return _gridX; } }
        public int GridY { get { return _gridY; } }
        public float AppliedScale { get { return _appliedScale; } }

        private void Awake()
        {
            HookBuildManager();
            _renderer = GetComponent<SpriteRenderer>();
            // OnMouseDown için tıklama alanı (sprite sınırından beslenir).
            _collider = GetComponent<BoxCollider2D>();
            if (_collider == null) _collider = gameObject.AddComponent<BoxCollider2D>();
            FitColliderToSprite();
        }

        private void Update()
        {
            if (!_fxCandidate) return;
            if (_fxCandidateFrame == _lastBuildChangedFrame)
            {
                _fxCandidate = false;
                PlayPlacementFeedback();
                return;
            }
            if (Time.frameCount > _fxCandidateFrame) _fxCandidate = false;
        }

        private void PlayPlacementFeedback()
        {
            float scale = _appliedScale > 0f ? _appliedScale : 1f;
            var rest = new Vector3(scale, scale, 1f);
            transform.localScale = rest;
            UiJuice.PopIn(transform, rest);
            if (AudioManager.Instance == null) return;
            if (AudioManager.Instance.HasClip(SfxKind.CardPlace)) AudioManager.Instance.PlayCardPlace();
            else AudioManager.Instance.PlayConfirm();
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
            Configure(placement, roomOriginWorld, null, 0);
        }

        public void Configure(ItemPlacementState placement, Vector3 roomOriginWorld, Sprite aSprite)
        {
            Configure(placement, roomOriginWorld, aSprite, 0);
        }

        /// <summary>Çok odalı mekân: roomSortingOffset oda diyagonal ofsetidir.</summary>
        public void Configure(ItemPlacementState placement, Vector3 roomOriginWorld, Sprite aSprite, int roomSortingOffset)
        {
            if (placement == null)
            {
                return;
            }
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();

            bool firstConfigure = !_configured;
            bool moved = !firstConfigure && (placement.GridX != _lastConfiguredGridX || placement.GridY != _lastConfiguredGridY);
            _configured = true;
            _lastConfiguredGridX = placement.GridX;
            _lastConfiguredGridY = placement.GridY;
            if (firstConfigure || moved)
            {
                _fxCandidate = true;
                _fxCandidateFrame = Time.frameCount;
            }

            PlacementId = placement.PlacementId;
            _gridX = placement.GridX;
            _gridY = placement.GridY;
            _widthCells = Mathf.Max(1, placement.WidthCells);
            _heightCells = Mathf.Max(1, placement.HeightCells);
            IsoWorldPosition center = IsometricGridMath.FootprintCenterToWorld(
                _gridX, _gridY, _widthCells, _heightCells);
            transform.position = roomOriginWorld + new Vector3(center.X, center.Y, 0f);
            _appliedScale = ScaleForFootprint(_widthCells, _heightCells);
            transform.localScale = new Vector3(_appliedScale, _appliedScale, 1f);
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
                _renderer.sortingOrder = VenueSorting.ItemOrder(
                    IsometricGridMath.GetSortingOrder(_gridX, _gridY, _widthCells, _heightCells)
                    + roomSortingOffset);
            }
            EnsureShadow(roomSortingOffset);
            FitColliderToSprite();
        }

        /// <summary>
        /// RP-1 eşya ölçek hedefi: 2x2 oyun masası 1.38x (≈1.95 wu genişlik),
        /// 2x1 bar/oturma seti 1.70x (≈1.5 wu), 1x1 slot/dekor 1.0x.
        /// Hayalet önizleme de aynı değeri kullanır (VenuePlacementSync).
        /// </summary>
        public static float ScaleForFootprint(int widthCells, int heightCells)
        {
            // M13-F: dünya ölçeği faktörü (varsayılan 1) eşya ölçeğini pivot (hücre) etrafında çarpar.
            return BaseScaleForFootprint(widthCells, heightCells) * VenueWorldScale.Factor;
        }

        /// <summary>Dünya ölçeği faktörü uygulanmadan önceki RP-1 sınıf çarpanı (1.0 / 1.38 / 1.70).</summary>
        public static float BaseScaleForFootprint(int widthCells, int heightCells)
        {
            int w = Mathf.Max(1, widthCells);
            int h = Mathf.Max(1, heightCells);
            int max = Mathf.Max(w, h);
            int min = Mathf.Min(w, h);
            if (max <= 1) return ScaleSmall;
            if (min >= 2) return ScaleSquareLarge;
            return ScaleWide;
        }

        private void EnsureShadow(int roomSortingOffset)
        {
            if (_shadow == null)
            {
                var obj = new GameObject("Shadow");
                obj.transform.SetParent(transform, false);
                _shadow = obj.AddComponent<SpriteRenderer>();
                _shadow.sprite = GetContactShadowSprite();
                _shadow.sortingLayerName = "Default";
            }
            if (_shadow.sprite == null) _shadow.sprite = GetContactShadowSprite();
            float scale = Mathf.Max(0.01f, _appliedScale);
            int area = _widthCells * _heightCells;
            float worldWidth = (area >= 4 ? 1.65f : (area >= 2 ? 1.30f : 0.85f)) * VenueWorldScale.Factor;
            float worldHeight = worldWidth * 0.5f;
            // Gölge sprite'ı dünya 1x0.5 wu (PPU 64); ebeveyn ölçeğini geri al.
            _shadow.transform.localScale = new Vector3(worldWidth / scale, worldHeight / 0.5f / scale, 1f);
            _shadow.transform.localPosition = new Vector3(0f, -0.05f * VenueWorldScale.Factor / scale, 0f);
            _shadow.color = new Color(0f, 0f, 0f, 0.30f);
            int ownerOrder = _renderer != null ? _renderer.sortingOrder : VenueSorting.ItemOrder(0);
            _shadow.sortingOrder = VenueSorting.ClampBelowUi(ownerOrder - 1);
        }

        private static Sprite _contactShadowSprite;

        /// <summary>Yumuşak elips temas gölgesi (dünya 1x0.5 wu, merkez pivot).</summary>
        public static Sprite GetContactShadowSprite()
        {
            if (_contactShadowSprite != null) return _contactShadowSprite;
            const int width = 64;
            const int height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = (x + 0.5f - width * 0.5f) / (width * 0.5f);
                    float dy = (y + 0.5f - height * 0.5f) / (height * 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = d >= 1f ? 0f : Mathf.Pow(1f - d, 1.4f);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _contactShadowSprite = Sprite.Create(texture, new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f), 64f);
            _contactShadowSprite.name = "ContactShadow";
            return _contactShadowSprite;
        }

        /// <summary>H-25 / WP-7: seçili eşya altın ton + parlak elmas çerçeveyle işaretlenir.</summary>
        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (_renderer != null)
            {
                _renderer.color = selected ? SelectedTintColor : Color.white;
            }
            if (selected) UpdateSelectionRing();
            else HideSelectionRing();
        }

        /// <summary>Ayak izi boyutuna göre seçim halkası ölçeği (halka sprite'ı 1.5×0.75 wu).</summary>
        public static float SelectionRingScaleForFootprint(int widthCells, int heightCells)
        {
            int w = Mathf.Max(1, widthCells);
            int h = Mathf.Max(1, heightCells);
            return (w + h) / 3f * 1.05f;
        }

        private void UpdateSelectionRing()
        {
            if (_selectionRing == null)
            {
                var obj = new GameObject("SelectionRing");
                obj.transform.SetParent(transform, false);
                _selectionRing = obj.AddComponent<SpriteRenderer>();
                _selectionRing.sprite = GetSelectionRingSprite();
                _selectionRing.sortingLayerName = "Default";
                _selectionRing.color = SelectionRingColor;
            }
            float scale = Mathf.Max(0.01f, _appliedScale);
            float ringScale = SelectionRingScaleForFootprint(_widthCells, _heightCells) / scale;
            _selectionRing.transform.localPosition = Vector3.zero;
            _selectionRing.transform.localRotation = Quaternion.identity;
            _selectionRing.transform.localScale = new Vector3(ringScale, ringScale, 1f);
            _selectionRing.sortingOrder = SelectionRingSortingOrder;
            _selectionRing.gameObject.SetActive(true);
        }

        private void HideSelectionRing()
        {
            if (_selectionRing != null) _selectionRing.gameObject.SetActive(false);
        }

        private static Sprite GetSelectionRingSprite()
        {
            if (_selectionRingSprite != null) return _selectionRingSprite;
            const int w = 96;
            const int h = 48;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - w * 0.5f) / (w * 0.5f);
                    float dy = Mathf.Abs(y + 0.5f - h * 0.5f) / (h * 0.5f);
                    float c = dx + dy;
                    float line = Mathf.Clamp01(1f - Mathf.Abs(c - 0.86f) / 0.085f);
                    float glow = c > 0.86f && c < 1.10f ? 0.34f * (1f - (c - 0.86f) / 0.24f) : 0f;
                    pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(line, glow)));
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _selectionRingSprite = Sprite.Create(texture, new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f), 64f);
            _selectionRingSprite.name = "ItemSelectionRing";
            return _selectionRingSprite;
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
