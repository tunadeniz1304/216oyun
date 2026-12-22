using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// FIX-20 / VP9-32: Tier3 varsayilan dekor onizlemesinin tiklama yuzeyi.
    /// State'e yazmaz; yalnizca VenueRoomRenderer'a tiklama iletir (secim halkasi
    /// + ad/ipucu). BoxCollider2D sprite sinirina sigar.
    /// </summary>
    public class Tier3DecorPreviewView : MonoBehaviour
    {
        public string PreviewId { get; private set; }
        public string SpriteKey { get; private set; }
        public string DisplayName { get; private set; }
        public RoomKind Room { get; private set; }
        public int GridX { get; private set; }
        public int GridY { get; private set; }
        public int WidthCells { get; private set; }
        public int HeightCells { get; private set; }
        public int BaseSortingOrder { get; private set; }
        public Vector3 WorldCenter { get; private set; }
        public float WorldHalfHeight { get; private set; }

        private VenueRoomRenderer _owner;

        public void Initialize(VenueRoomRenderer owner, string previewId, string spriteKey,
            RoomLayout slot, Tier3DecorSpec spec, SpriteRenderer renderer)
        {
            _owner = owner;
            PreviewId = previewId ?? "";
            SpriteKey = spriteKey ?? "";
            DisplayName = Tier3DecorPreviewRules.DisplayName(SpriteKey);
            Room = slot.Kind;
            GridX = spec.GridX;
            GridY = spec.GridY;
            WidthCells = Mathf.Max(1, spec.WidthCells);
            HeightCells = Mathf.Max(1, spec.HeightCells);
            BaseSortingOrder = IsometricGridMath.GetSortingOrder(spec.GridX, spec.GridY, WidthCells, HeightCells)
                + IsometricGridMath.RoomSortingOffset(slot.GridX, slot.GridY);
            WorldCenter = transform.position;
            WorldHalfHeight = renderer != null && renderer.sprite != null
                ? Mathf.Max(0.25f, renderer.bounds.extents.y) : 0.5f;

            BoxCollider2D collider = GetComponent<BoxCollider2D>();
            if (collider == null) collider = gameObject.AddComponent<BoxCollider2D>();
            if (renderer != null && renderer.sprite != null)
            {
                // BoxCollider2D yerel uzaydadır; transform ölçeği otomatik uygulanır.
                Bounds local = renderer.sprite.bounds;
                collider.size = new Vector2(Mathf.Max(0.15f, local.size.x), Mathf.Max(0.15f, local.size.y));
                collider.offset = local.center;
            }
        }

        private void OnMouseDown()
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (_owner != null) _owner.HandlePreviewClicked(this);
        }
    }

    /// <summary>
    /// RP-1 çok odalı mekân kesiti: her oda için zemini rom_floor_* karolarıyla
    /// döşer, kuzey-batı/kuzey-doğu duvarlarını rom_wall_{left,right}_t{tier}_
    /// {durum}_a parçalarıyla, kapı/pencere/kasa/gizli geçitleri rom_* sprite'larıyla
    /// çizer. Yerleşim VenueLayoutDefaults'tadır (main_hall (0,0)'da; mantıksal
    /// ızgara ana salon zeminiyle bire bir hizalıdır). Sahip olunmayan ama o
    /// basamakta açılabilen odalar koyu bir "kabuk" olarak gösterilir.
    /// Ayrıca kamerayı basamağa göre çerçeveler (ortho, panel açıkken görünür
    /// alan merkezi) ve dış arka planı (bgd_*) kameranın arkasında tutar.
    /// </summary>
    public class VenueRoomRenderer : MonoBehaviour
    {
        // Duvar sprite ölçüleri artık VenueWallMetrics tablosundan gelir (18 sprite'ın
        // gerçek alpha>=128 içerik ölçümü: genişlik, yüz yüksekliği, eğim, taban).
        // Tüm paneller ortak VenueWallMetrics.WallRenderHeight yüksekliğinde çizilir;
        // yatayda panel sprite'tan kırpılır (bindirme/boşluk yok, üst ray sürekli).
        private const float DoorBaseLocalY = -2.508f;
        private const float WindowBaseLocalY = -2.617f;
        private const float VaultBaseLocalY = -2.984f;
        private const float SecretBaseLocalY = -3.20f;

        private const float FloorScaleWood = 0.1262f;
        private const float FloorScaleCarpet = 0.1432f;
        private const float FloorScaleTile = 0.1397f;
        private const float FloorScaleConcrete = 0.126f;

        [SerializeField] private Sprite floorWood;
        [SerializeField] private Sprite floorCarpet;
        [SerializeField] private Sprite floorTile;
        [SerializeField] private Sprite floorConcrete;
        // Dizin: (tier-1)*3 + state (0 damaged, 1 painted, 2 solid).
        [SerializeField] private Sprite[] wallLeft;
        [SerializeField] private Sprite[] wallRight;
        [SerializeField] private Sprite[] doors;
        [SerializeField] private Sprite windowBoarded;
        [SerializeField] private Sprite vaultDoor;
        [SerializeField] private Sprite secretDoor;
        // FIX-16: Tier3 bos odalarda varsayilan dekor onizlemesi (mevcut
        // ItemCatalog palace/luxury sprite'lari; oyun mekanigine yazilmaz).
        [SerializeField] private Sprite tier3StagePlatform;
        [SerializeField] private Sprite tier3BarCounter;
        [SerializeField] private Sprite tier3BarStool;
        [SerializeField] private Sprite tier3Chandelier;
        [SerializeField] private Sprite tier3VipTable;
        // INT-VENUE: P11C gece mekânı bar rafı + sahne podyumu arka plan dekoru
        // (tıklanabilir Tier3 önizlemesi değil; oda her durumda bu dekoru taşır).
        [SerializeField] private Sprite barShelfBottles;
        [SerializeField] private Sprite stagePodiumDecor;

        // M13-C: GridKit dali (iki arka duvar + izgara zemin). Bayrak kapaliysa eski yol birebir
        // calisir. Varsayilan VenueGridKitScene.DefaultEnabled; SceneBuilder surfaceStyles dizisini
        // (SurfaceStyleSet asset'leri) doldurur.
        [SerializeField] private bool useGridKit = VenueGridKitScene.DefaultEnabled;
        [SerializeField] private SurfaceStyleSet[] surfaceStyles;

        private static readonly Color ShellFloorTint = new Color(0.68f, 0.72f, 0.80f, 1f);
        private static readonly Color ShellWallTint = new Color(0.72f, 0.75f, 0.82f, 1f);

        private readonly Dictionary<string, Sprite> _croppedWallSprites = new Dictionary<string, Sprite>();
        private readonly List<Sprite> _croppedWallSpriteList = new List<Sprite>();

        private BuildManager _buildManager;
        private GameSession _session;
        private Transform _tileRoot;
        private Camera _camera;
        private Transform _background;
        private string _signature = "";
        private SurfaceStyleCatalog _surfaceCatalog;
        private bool _gridKitActive;
        private RoomLayout _gridKitRoom;
        private bool _dirty = true;
        private bool _cameraSnapped;
        private bool _signatureReady;
        // HE-76: cizilecek oda kumesi tamponu (Rebuild + UpdateCamera ayni kumeyi kullanir; kare basi alloc yok).
        private VenueDrawnRoom[] _drawnRoomBuffer;

        // FIX-20 / VP9-32: Tier3 dekor onizleme secimi (state'e yazilmaz).
        private readonly Dictionary<string, Tier3DecorPreviewView> _previewViews =
            new Dictionary<string, Tier3DecorPreviewView>();
        private Transform _previewRing;
        private SpriteRenderer _previewRingRenderer;
        private Canvas _previewTooltipCanvas;
        private TextMeshProUGUI _previewTooltipText;
        private Transform _selectedPreviewTransform;
        private string _selectedPreviewId = "";
        private float _selectedPreviewHalfHeight = 0.5f;
        private PlacementModeController _placementController;

        public event Action PreviewSelectionChanged;

        public string SelectedPreviewId { get { return _selectedPreviewId ?? ""; } }
        public bool HasPreviewSelection
        {
            get { return !string.IsNullOrEmpty(_selectedPreviewId) && _selectedPreviewTransform != null; }
        }
        public string SelectedPreviewName { get; private set; }
        public string SelectedPreviewHint { get; private set; }

        private const float PreviewTooltipCanvasWidth = 540f;
        private const float PreviewTooltipCanvasHeight = 64f;
        private const float PreviewTooltipScreenWidth = 430f;
        private static Sprite _previewRingSprite;
        private static Sprite _previewTooltipPillSprite;

        private void OnEnable()
        {
            Resolve();
            _dirty = true;
            Subscribe();
        }

        private void Start()
        {
            Resolve();
            Subscribe();
            Refresh(true);
            SnapCamera();
            UpdateCamera(0f, true);
        }

        private void OnDisable()
        {
            ClearPreviewSelectionInternal(false);
            Unsubscribe();
        }

        private void Update()
        {
            Resolve();
            Subscribe();
            if (_dirty || !_signatureReady)
            {
                _dirty = false;
                Refresh(false);
            }
            UpdateCamera(Time.unscaledDeltaTime, false);
            UpdatePreviewSelectionState();
            UpdatePreviewTooltipPose();
        }

        private void OnBuildChanged()
        {
            _dirty = true;
        }

        private void OnStateChanged()
        {
            _dirty = true;
        }

        private void Resolve()
        {
            if (_session == null) _session = GameSession.Instance;
            if (_buildManager == null)
            {
                _buildManager = GetComponent<BuildManager>();
                if (_buildManager == null)
                    _buildManager = FindAnyObjectByType<BuildManager>(FindObjectsInactive.Include);
            }
            if (_camera == null) _camera = Camera.main;
            if (_background == null)
            {
                GameObject bg = GameObject.Find("VenueBackground");
                if (bg != null) _background = bg.transform;
            }
        }

        private void Subscribe()
        {
            if (_buildManager != null)
            {
                _buildManager.BuildChanged -= OnBuildChanged;
                _buildManager.BuildChanged += OnBuildChanged;
            }
            if (_session != null)
            {
                _session.StateChanged -= OnStateChanged;
                _session.StateChanged += OnStateChanged;
            }
        }

        private void Unsubscribe()
        {
            if (_buildManager != null) _buildManager.BuildChanged -= OnBuildChanged;
            if (_session != null) _session.StateChanged -= OnStateChanged;
        }

        private GameState SessionState()
        {
            return _session != null ? _session.State : null;
        }

        private VenueInstanceState ActiveVenue(GameState state)
        {
            if (state != null)
            {
                VenueInstanceState found = RelocationCalculator.FindActiveVenue(state);
                if (found != null) return found;
            }
            return _buildManager != null ? _buildManager.ActiveVenue : null;
        }

        /// <summary>Oda/duvar degisimini tetikleyen imza; yalnizca degisince yeniden kurar.</summary>
        private static string BuildSignature(VenueInstanceState venue)
        {
            return BuildSignature(venue, null);
        }

        /// <summary>
        /// M13-C: <paramref name="gridKitStyleId"/> doluysa (GridKit aktif) cozulmus stil kimligi
        /// imzaya eklenir; stil degisince imza degisir ve Rebuild kosar. Bos/null = eski yol, imza
        /// eskisiyle ayni.
        /// </summary>
        public static string BuildSignature(VenueInstanceState venue, string gridKitStyleId)
        {
            var sb = new System.Text.StringBuilder(64);
            sb.Append((int)VenueLayoutDefaults.NormalizeTier(venue.Tier)).Append('|');
            sb.Append(venue.ParavanLevel).Append('|');
            sb.Append(venue.CompletedRenovationIds != null ? venue.CompletedRenovationIds.Count : 0).Append('|');
            if (venue.Rooms != null)
            {
                for (int i = 0; i < venue.Rooms.Count; i++)
                {
                    RoomInstanceState room = venue.Rooms[i];
                    if (room == null) continue;
                    RoomKind kind = VenueLayoutDefaults.ResolveRoomKind(room);
                    sb.Append((int)kind).Append(':').Append(room.GridWidth).Append('x').Append(room.GridHeight)
                        .Append(':').Append(RoomTileSet.RenovationLevel(room, venue))
                        .Append(':').Append(room.Placements != null ? room.Placements.Count : 0).Append(',');
                }
            }
            // TECH1-ROUTE-01: eşya taşıması (sayı aynı kalsa da) ana kapıyı başka hücreye geçirebilir.
            foreach (VenueOpeningPlan opening in VenueCrowdPlanner.BuildOpenings(venue, VenueLayoutDefaults.NormalizeTier(venue.Tier)))
            {
                if (opening.Room == RoomKind.MainHall && opening.Kind == VenueOpeningKind.Door)
                    sb.Append("door:").Append(opening.CellX).Append(',').Append(opening.CellY).Append(opening.Left ? 'L' : 'R');
            }
            sb.Append(VenueGridKitScene.SignatureSuffix(gridKitStyleId));
            return sb.ToString();
        }

        // ---------------------------------------------------------------- M13-C GridKit karari

        private SurfaceStyleCatalog SurfaceCatalog()
        {
            if (_surfaceCatalog == null) _surfaceCatalog = new SurfaceStyleCatalog(surfaceStyles);
            return _surfaceCatalog;
        }

        /// <summary>
        /// GridKit bu mekan icin aktifse cozulmus stil kimligini, degilse null dondurur
        /// (bayrak kapali / T2-T3 / baska oda satin alinmis / stil sprite'lari eksik = eski yol).
        /// </summary>
        private string ResolveGridKitStyle(VenueInstanceState venue)
        {
            if (!VenueGridKitScene.IsEligible(useGridKit, venue)) return null;
            string style = VenueSurfaceStyles.Resolve(venue.SurfaceStyleId);
            return VenueGridKitRenderer.IsStyleReady(SurfaceCatalog(), style) ? style : null;
        }

        /// <summary>Inspector/SceneBuilder/test: bayrak ve stil setleri.</summary>
        public void SetGridKit(bool enabled, SurfaceStyleSet[] styles)
        {
            useGridKit = enabled;
            surfaceStyles = styles;
            _surfaceCatalog = null;
            _dirty = true;
        }

        public bool UseGridKit { get { return useGridKit; } }

        /// <summary>
        /// M13-D: GridKit bu mekânda gerçekten çiziliyor mu (bayrak + T1 + yalnız ana salon + stil hazır).
        /// Kalabalık denetleyicisi personeli yalnız bu durumda oda içine kelepçeler; eski yol aynen kalır.
        /// </summary>
        public bool IsGridKitActive(VenueInstanceState venue)
        {
            return !string.IsNullOrEmpty(ResolveGridKitStyle(venue));
        }

        public void Refresh(bool force)
        {
            Resolve();
            GameState state = SessionState();
            VenueInstanceState venue = ActiveVenue(state);
            if (!force && venue != null)
            {
                string sig = BuildSignature(venue, ResolveGridKitStyle(venue));
                if (_signatureReady && sig == _signature && _tileRoot != null && _tileRoot.gameObject != null)
                {
                    return;
                }
            }
            if (venue == null)
            {
                ClearTiles();
                _signature = "";
                _signatureReady = false;
                return;
            }
            VenueLayoutDefaults.TryUpgradeLegacyRooms(venue);
            string gridKitStyle = ResolveGridKitStyle(venue);
            string signature = BuildSignature(venue, gridKitStyle);
            if (!force && _signatureReady && signature == _signature && _tileRoot != null && _tileRoot.gameObject != null)
            {
                return;
            }
            _signature = signature;
            _signatureReady = true;
            Rebuild(venue, gridKitStyle);
        }

        private void ClearTiles()
        {
            if (_tileRoot != null)
            {
                Destroy(_tileRoot.gameObject);
                _tileRoot = null;
            }
            _previewViews.Clear();
            _gridKitActive = false;
            for (int i = 0; i < _croppedWallSpriteList.Count; i++)
            {
                if (_croppedWallSpriteList[i] != null) Destroy(_croppedWallSpriteList[i]);
            }
            _croppedWallSpriteList.Clear();
            _croppedWallSprites.Clear();
        }

        private void Rebuild(VenueInstanceState venue, string gridKitStyle)
        {
            // Onizleme yeniden kurulurken secili onizleme kalkar (esya yerlestiyse
            // onizleme zaten kalkar; secim halkasi/IPUCU da temizlenir).
            ClearPreviewSelection();
            ClearTiles();
            var rootObj = new GameObject("RoomTiles");
            _tileRoot = rootObj.transform;
            _tileRoot.SetParent(transform, false);
            _tileRoot.position = Vector3.zero;

            // M13-C: GridKit dali. Eski zemin/duvar/kabuk/kapi cizimi atlanir (cift cizim yok);
            // musteri rotasiyla ayni kapi hucresi (VenueCrowdPlanner.BuildOpenings + TryGetEntrance)
            // GridKit'e verilir, boylece cizilen kapi ile musterinin kullandigi kapi ayni hucrededir.
            if (!string.IsNullOrEmpty(gridKitStyle) && VenueGridKitScene.TryGetMainHall(venue, out RoomLayout gridKitRoom))
            {
                VenueOpeningPlan? gridKitDoor = null;
                if (VenueLayoutDefaults.TryGetEntrance(
                    VenueCrowdPlanner.BuildOpenings(venue, VenueLayoutDefaults.NormalizeTier(venue.Tier)),
                    out VenueOpeningPlan mainDoor))
                    gridKitDoor = mainDoor;
                List<VenueGridKitPiece> pieces = VenueGridKitScene.PlanRoom(gridKitRoom, gridKitStyle, gridKitDoor);
                if (VenueGridKitRenderer.Build(_tileRoot, pieces, SurfaceCatalog()) > 0)
                {
                    _gridKitRoom = gridKitRoom;
                    _gridKitActive = true;
                    return;
                }
            }

            VenueTier tier = VenueLayoutDefaults.NormalizeTier(venue.Tier);
            int tierNumber = (int)tier;
            VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
            // HE-27/HE-76: eski yolda cizilen icerik = cercevelenen + taban cerceveye sigan kabuklar.
            // Sahip olunmayan kabuk odalar gorunur dekoru varsa (FIX-26 Tier3 onizlemeleri / Tier2+
            // backdrop) veya taban odalarin cercevesine tümüyle sigiyorsa cizilir; kume tek kaynaktan
            // (ResolveDrawnRooms) gelir, UpdateCamera ile ayni karar.
            Tier3DecorSpec[] tier3Decor = VenueLayoutDefaults.Tier3DefaultDecor();
            VenueBackdropDecorSpec[] backdropDecor = VenueDecorPlanner.SpecsForTests();
            if (_drawnRoomBuffer == null || _drawnRoomBuffer.Length < layout.Rooms.Length)
                _drawnRoomBuffer = new VenueDrawnRoom[layout.Rooms.Length];
            int drawnCount = VenueLayoutDefaults.ResolveDrawnRooms(tier, venue.Rooms, tier3Decor,
                backdropDecor, _drawnRoomBuffer);
            var ownedFlags = new bool[layout.Rooms.Length];
            var effectiveRooms = new List<RoomLayout>(drawnCount);
            var drawnStates = new List<int>(drawnCount);
            var drawnWallTints = new List<Color>(drawnCount);
            for (int i = 0; i < drawnCount; i++)
            {
                VenueDrawnRoom drawn = _drawnRoomBuffer[i];
                RoomLayout slot = drawn.Slot;
                bool isOwned = drawn.IsOwned;
                RoomInstanceState owned = drawn.OwnedRoom;
                int width = drawn.Width;
                int height = drawn.Height;
                ownedFlags[drawn.SlotIndex] = isOwned;
                int state = isOwned
                    ? RoomTileSet.RenovationState(RoomTileSet.RenovationLevel(owned, venue))
                    : RoomTileSet.StateDamaged;
                Color floorTint = isOwned ? Color.white : ShellFloorTint;
                Color wallTint = isOwned ? Color.white : ShellWallTint;
                effectiveRooms.Add(new RoomLayout(slot.Kind, slot.RoomDefinitionId,
                    slot.GridX, slot.GridY, width, height));
                drawnStates.Add(state);
                drawnWallTints.Add(wallTint);

                BuildRoomFloors(slot, width, height, tierNumber, floorTint);
                // FIX-26 (VP10-09 / BUG-R11-06): Tier3 varsayilan dekor onizlemesi
                // (bar, sahne, avize, VIP masa) yalniz "sahip olunan bos oda" degil,
                // Tier3 yerlesimindeki tum odalarda gorunur. Taze Tier3 mekani
                // yalnizca Main Hall ile acildigi icin Bar/Stage/VipRoom kabuk
                // kalıyor ve onizlemeler hic cizilmiyordu.
                if (tierNumber == RoomTileSet.MaxTier)
                {
                    BuildTier3DefaultDecor(slot, owned);
                }
                // INT-VENUE: Tier2/3 bar arkası şişe rafı + Tier3 sahne podyumu/perdesi.
                if (tierNumber >= (int)VenueTier.Tier2)
                {
                    BuildVenueBackdropDecor(slot, width, height, tier);
                }
            }

            // Görsel düzeltme: duvarlar oda başına iki arka duvar olarak değil,
            // odaların birleşik ayak izinin dışa bakan kuzey-batı / kuzey-doğu
            // sınırlarından çizilir. Böylece ortak oda sınırına çizilen duvar
            // arkadaki odayı kesmez; kapı/pencere de yalnız çizilen duvar
            // hücrelerinin üzerine oturur.
            List<VenueWallRun> wallRuns = VenueWallPlanner.BuildWallRuns(effectiveRooms);
            // Aynı düz çizgideki bitişik oda koşularını (ör. ana salon + slot
            // salon sağ duvarı) tek segmentte birleştir; panel ritmi ve duvar
            // yüksekliği oda sınırlarında kopmasın.
            List<VenueWallSegment> wallSegments = VenueWallPlanner.BuildWallSegments(wallRuns);
            int[] states = drawnStates.ToArray();
            Color[] wallTints = drawnWallTints.ToArray();
            for (int i = 0; i < wallSegments.Count; i++)
            {
                bool endOfLine = true;
                VenueWallSegment seg = wallSegments[i];
                for (int j = 0; j < wallSegments.Count; j++)
                {
                    if (j == i) continue;
                    VenueWallSegment other = wallSegments[j];
                    if (other.Left != seg.Left) continue;
                    if (seg.Left)
                    {
                        if (other.GridX == seg.GridX && other.GridY == seg.GridY + seg.Length) { endOfLine = false; break; }
                    }
                    else
                    {
                        if (other.GridY == seg.GridY && other.GridX == seg.GridX + seg.Length) { endOfLine = false; break; }
                    }
                }
                PlaceWallSegment(seg, states, wallTints, tierNumber, endOfLine);
            }

            // TECH1-ROUTE-01: ana kapı, müşteri rotasıyla aynı kaynaktan (eşya kapıyı
            // ya da eşiğini kapatıyorsa erişilebilir duvar hücresi) çizilir.
            List<VenueOpeningPlan> openings = VenueCrowdPlanner.BuildOpenings(venue, tier);
            for (int i = 0; i < openings.Count; i++)
            {
                if (!ownedFlags[openings[i].RoomIndex]) continue;
                PlaceEdgeOpening(openings[i], tierNumber, wallRuns);
            }
        }

        private Sprite FloorSpriteFor(RoomKind kind, int tier)
        {
            string file = RoomTileSet.FloorFileName(kind, tier);
            if (file == RoomTileSet.FloorWood) return floorWood;
            if (file == RoomTileSet.FloorCarpet) return floorCarpet;
            if (file == RoomTileSet.FloorTile) return floorTile;
            return floorConcrete;
        }

        private static float FloorScaleFor(RoomKind kind, int tier)
        {
            string file = RoomTileSet.FloorFileName(kind, tier);
            if (file == RoomTileSet.FloorWood) return FloorScaleWood;
            if (file == RoomTileSet.FloorCarpet) return FloorScaleCarpet;
            if (file == RoomTileSet.FloorTile) return FloorScaleTile;
            return FloorScaleConcrete;
        }

        private static Color FloorTintFor(RoomKind kind, int tier)
        {
            uint rgb = RoomTileSet.FloorTintRgb(kind, tier);
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }

        private void BuildRoomFloors(RoomLayout slot, int width, int height, int tier, Color tint)
        {
            Sprite sprite = FloorSpriteFor(slot.Kind, tier);
            if (sprite == null) return;
            float scale = FloorScaleFor(slot.Kind, tier);
            Color tierTint = FloorTintFor(slot.Kind, tier);
            Color effectiveTint = new Color(tint.r * tierTint.r, tint.g * tierTint.g, tint.b * tierTint.b, tint.a);
            var floorParent = new GameObject("Floor_" + slot.Kind);
            floorParent.transform.SetParent(_tileRoot, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    IsoWorldPosition world = IsometricGridMath.RoomCellCenterToWorld(
                        slot.GridX, slot.GridY, x, y);
                    var obj = new GameObject("F" + x + "_" + y);
                    obj.transform.SetParent(floorParent.transform, false);
                    obj.transform.position = new Vector3(world.X, world.Y, 0f);
                    obj.transform.localScale = new Vector3(scale, scale, 1f);
                    var sr = obj.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    sr.color = effectiveTint;
                    sr.sortingLayerName = "Default";
                    int diag = (slot.GridX + x) + (slot.GridY + y);
                    sr.sortingOrder = VenueSorting.FloorOrder + diag;
                }
            }
        }

        /// <summary>
        /// FIX-16: Tier3 odasinda oyuncu yerlesimi yoksa mevcut ItemCatalog
        /// sprite'lariyla varsayilan dekor onizlemesi cizer (sahne platformu,
        /// bar tezgahi + tabure, VIP masa + avize). State'e yazmaz; ilk esya
        /// yerlestiginde oda yerlesimi dolu oldugundan onizleme kalkar.
        /// </summary>
        private void BuildTier3DefaultDecor(RoomLayout slot, RoomInstanceState owned)
        {
            int placementCount = owned != null && owned.Placements != null ? owned.Placements.Count : 0;
            if (!Tier3DecorPreviewRules.ShouldShowDefaultDecor(owned != null, placementCount)) return;
            List<Tier3DecorSpec> specs = VenueLayoutDefaults.Tier3DefaultDecorFor(slot.Kind);
            if (specs == null || specs.Count == 0) return;
            var decorParent = new GameObject("Tier3Decor_" + slot.Kind);
            decorParent.transform.SetParent(_tileRoot, false);
            for (int i = 0; i < specs.Count; i++)
            {
                Tier3DecorSpec spec = specs[i];
                Sprite sprite = Tier3DecorSprite(spec.SpriteKey);
                if (sprite == null) continue;
                if (spec.GridX < 0 || spec.GridY < 0
                    || spec.GridX + Mathf.Max(1, spec.WidthCells) > slot.Width
                    || spec.GridY + Mathf.Max(1, spec.HeightCells) > slot.Height) continue;
                int w = Mathf.Max(1, spec.WidthCells);
                int h = Mathf.Max(1, spec.HeightCells);
                IsoWorldPosition world = IsometricGridMath.RoomFootprintCenterToWorld(
                    slot.GridX, slot.GridY, spec.GridX, spec.GridY, w, h);
                var obj = new GameObject("Decor_" + spec.SpriteKey + "_" + i);
                obj.transform.SetParent(decorParent.transform, false);
                // YOffset: tavana asilan dekor (avize) zeminden yukarida durur.
                obj.transform.position = new Vector3(world.X, world.Y + spec.YOffset, 0f);
                float scale = spec.Scale > 0f ? spec.Scale : 1f;
                obj.transform.localScale = new Vector3(scale, scale, 1f);
                var sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = Color.white;
                sr.sortingLayerName = "Default";
                int order = IsometricGridMath.GetSortingOrder(spec.GridX, spec.GridY, w, h)
                    + IsometricGridMath.RoomSortingOffset(slot.GridX, slot.GridY)
                    + spec.SortingBias;
                sr.sortingOrder = VenueSorting.ItemOrder(order);

                // FIX-20 / VP9-32: onizleme secilebilir (tiklama = secim halkasi + ad/ipucu).
                string previewId = Tier3DecorPreviewRules.PreviewId(slot.Kind, i, spec.SpriteKey);
                var preview = obj.AddComponent<Tier3DecorPreviewView>();
                preview.Initialize(this, previewId, spec.SpriteKey, slot, spec, sr);
                _previewViews[previewId] = preview;
            }
        }

        /// <summary>
        /// INT-VENUE: bar/podyum arka plan dekoru (P11C ART-P11C-13/14). Yerleşim
        /// VenueDecorPlanner'dan gelir; oda içine sığmıyorsa veya sprite atanmamışsa atlanır.
        /// </summary>
        private void BuildVenueBackdropDecor(RoomLayout slot, int width, int height, VenueTier tier)
        {
            List<VenueBackdropDecorSpec> specs = VenueDecorPlanner.DecorFor(tier, slot.Kind);
            if (specs == null || specs.Count == 0) return;
            Transform decorParent = null;
            for (int i = 0; i < specs.Count; i++)
            {
                VenueBackdropDecorSpec spec = specs[i];
                if (!VenueDecorPlanner.FitsRoom(spec, width, height)) continue;
                Sprite sprite = BackdropDecorSprite(spec.SpriteKey);
                if (sprite == null) continue;
                if (decorParent == null)
                {
                    var parentObj = new GameObject("BackdropDecor_" + slot.Kind);
                    decorParent = parentObj.transform;
                    decorParent.SetParent(_tileRoot, false);
                }
                IsoWorldPosition world = VenueDecorPlanner.WorldPosition(spec, slot.GridX, slot.GridY);
                var obj = new GameObject("Backdrop_" + spec.SpriteKey);
                obj.transform.SetParent(decorParent, false);
                obj.transform.position = new Vector3(world.X, world.Y, 0f);
                float scale = spec.Scale > 0f ? spec.Scale : 1f;
                obj.transform.localScale = new Vector3(scale, scale, 1f);
                var sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = Color.white;
                sr.sortingLayerName = "Default";
                sr.sortingOrder = VenueDecorPlanner.SortingOrder(spec, slot.GridX, slot.GridY);
            }
        }

        private Sprite BackdropDecorSprite(string spriteKey)
        {
            if (spriteKey == VenueDecorPlanner.BarShelfSpriteKey) return barShelfBottles;
            if (spriteKey == VenueDecorPlanner.StagePodiumSpriteKey) return stagePodiumDecor;
            return null;
        }

        // ---------------------------------------------------------------- FIX-20 dekor onizleme secimi

        private PlacementModeController ResolvePlacementController()
        {
            if (_placementController == null)
            {
                try
                {
                    _placementController = GetComponent<PlacementModeController>();
                    if (_placementController == null)
                        _placementController = FindAnyObjectByType<PlacementModeController>(FindObjectsInactive.Include);
                }
                catch (Exception) { _placementController = null; }
            }
            return _placementController;
        }

        private GameState CurrentState()
        {
            if (_session == null) _session = GameSession.Instance;
            return _session != null ? _session.State : null;
        }

        /// <summary>Onizleme tiklama: Buying/Moving aktifken karismaz; secim yalnizca gorseldir.</summary>
        public void HandlePreviewClicked(Tier3DecorPreviewView preview)
        {
            if (preview == null) return;
            Resolve();
            GameState state = CurrentState();
            if (state != null)
            {
                NightPhase phase = state.CurrentPhase;
                if (phase != NightPhase.Plan && phase != NightPhase.Open) return;
            }
            PlacementModeController controller = ResolvePlacementController();
            if (controller != null && controller.Mode != PlacementInteractionMode.None
                && controller.Mode != PlacementInteractionMode.Selected)
            {
                // Katalogdan hayalet yerlestirme/taşıma sirasinda onizleme tiklamasi
                // yerleştirme akisini bozmaz.
                return;
            }
            if (_selectedPreviewId == preview.PreviewId)
            {
                ClearPreviewSelection();
                return;
            }
            if (controller != null && controller.Mode == PlacementInteractionMode.Selected)
            {
                // Gercek esya secimi birakilir; onizleme secimi state'e yazmaz.
                controller.CancelPlacement();
            }
            SelectPreview(preview);
        }

        private void SelectPreview(Tier3DecorPreviewView preview)
        {
            _selectedPreviewId = preview.PreviewId ?? "";
            _selectedPreviewTransform = preview.transform;
            _selectedPreviewHalfHeight = preview.WorldHalfHeight;
            SelectedPreviewName = preview.DisplayName;
            SelectedPreviewHint = Tier3DecorPreviewRules.HintLine(preview.SpriteKey);

            ShowPreviewRing(preview);
            EnsurePreviewTooltip();
            if (_previewTooltipCanvas != null)
            {
                if (_previewTooltipText != null) _previewTooltipText.text = SelectedPreviewHint;
                _previewTooltipCanvas.gameObject.SetActive(true);
            }
            UpdatePreviewTooltipPose();
            AudioManager.Click();

            PlanPanelController plan = PlanPanelController.Active;
            GameState state = CurrentState();
            bool panelHintVisible = plan != null && plan.IsPanelExpanded;
            if (!panelHintVisible && state != null && state.CurrentPhase == NightPhase.Open && _session != null)
            {
                // Gece sahnesinde PLAN paneli kapali; ad/ipucu kisa toast ile de gorunur.
                _session.ShowToast(SelectedPreviewHint);
            }
            Action handler = PreviewSelectionChanged;
            if (handler != null) handler();
        }

        public void ClearPreviewSelection()
        {
            ClearPreviewSelectionInternal(true);
        }

        private void ClearPreviewSelectionInternal(bool notify)
        {
            bool had = !string.IsNullOrEmpty(_selectedPreviewId) || _selectedPreviewTransform != null;
            _selectedPreviewId = "";
            _selectedPreviewTransform = null;
            SelectedPreviewName = "";
            SelectedPreviewHint = "";
            if (_previewRing != null) _previewRing.gameObject.SetActive(false);
            if (_previewTooltipCanvas != null) _previewTooltipCanvas.gameObject.SetActive(false);
            if (had && notify)
            {
                Action handler = PreviewSelectionChanged;
                if (handler != null) handler();
            }
        }

        private void UpdatePreviewSelectionState()
        {
            if (!HasPreviewSelection) return;
            GameState state = CurrentState();
            if (state != null)
            {
                NightPhase phase = state.CurrentPhase;
                if (phase != NightPhase.Plan && phase != NightPhase.Open)
                {
                    ClearPreviewSelection();
                    return;
                }
            }
            // Gercek esya secimi/tasima/satin alma onceliklidir; onizleme halkasi kalkar.
            PlacementModeController controller = ResolvePlacementController();
            if (controller != null && controller.Mode != PlacementInteractionMode.None)
            {
                ClearPreviewSelection();
                return;
            }
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !ModalEscapeGuard.ConsumedThisFrame)
            {
                ModalEscapeGuard.Consume();
                ClearPreviewSelection();
            }
        }

        private void EnsurePreviewRing()
        {
            if (_previewRing != null) return;
            var ringObj = new GameObject("Tier3DecorPreviewRing", typeof(SpriteRenderer));
            ringObj.transform.SetParent(transform, false);
            _previewRingRenderer = ringObj.GetComponent<SpriteRenderer>();
            _previewRingRenderer.sprite = GetPreviewRingSprite();
            _previewRingRenderer.color = new Color(1f, 0.82f, 0.34f, 1f);
            _previewRingRenderer.sortingLayerName = "Default";
            _previewRing = ringObj.transform;
            ringObj.SetActive(false);
        }

        private void ShowPreviewRing(Tier3DecorPreviewView preview)
        {
            EnsurePreviewRing();
            int span = Mathf.Max(1, preview.WidthCells) + Mathf.Max(1, preview.HeightCells);
            float scale = span / 3f * 1.04f;
            _previewRing.localScale = new Vector3(scale, scale, 1f);
            _previewRing.position = new Vector3(preview.WorldCenter.x, preview.WorldCenter.y - 0.08f, 0f);
            _previewRingRenderer.sortingOrder = VenueSorting.ClampBelowUi(
                VenueSorting.ItemOrder(preview.BaseSortingOrder) - 1);
            _previewRing.gameObject.SetActive(true);
        }

        /// <summary>Zemin secim halkasi: elmas (eşkenar dörtgen) çerçeve, 96×48 px, 1.5×0.75 wu.</summary>
        private static Sprite GetPreviewRingSprite()
        {
            if (_previewRingSprite != null) return _previewRingSprite;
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
                    float line = Mathf.Clamp01(1f - Mathf.Abs(c - 0.86f) / 0.075f);
                    float fill = c < 0.86f ? 0.15f : 0f;
                    float glow = c > 0.86f && c < 1.10f ? 0.32f * (1f - (c - 0.86f) / 0.24f) : 0f;
                    float alpha = Mathf.Max(line, Mathf.Max(fill, glow));
                    pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _previewRingSprite = Sprite.Create(texture, new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f), 64f);
            _previewRingSprite.name = "Tier3DecorPreviewRing";
            return _previewRingSprite;
        }

        private void EnsurePreviewTooltip()
        {
            if (_previewTooltipCanvas != null) return;
            // FIX-26: Canvas kökünde Graphic olmamalı (aksi halde tooltip dolgusu
            // tüm ekrana yayılıp sahneyi karartır); arka plan ayrı "Pill" çocuğu.
            var canvasObj = new GameObject("Tier3DecorPreviewTooltip",
                typeof(RectTransform), typeof(Canvas));
            canvasObj.transform.SetParent(transform, false);
            var canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingLayerName = "Default";
            canvas.sortingOrder = VenueSorting.UiCanvasOrder - 50;
            var rect = canvasObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(PreviewTooltipCanvasWidth, PreviewTooltipCanvasHeight);
            rect.localScale = Vector3.one * 0.01f;

            var pillObj = new GameObject("Pill", typeof(RectTransform), typeof(Image));
            pillObj.transform.SetParent(canvasObj.transform, false);
            var pillRect = pillObj.GetComponent<RectTransform>();
            pillRect.anchorMin = Vector2.zero;
            pillRect.anchorMax = Vector2.one;
            pillRect.offsetMin = Vector2.zero;
            pillRect.offsetMax = Vector2.zero;
            var background = pillObj.GetComponent<Image>();
            background.sprite = GetPreviewTooltipPillSprite();
            background.color = Color.white;
            background.raycastTarget = false;

            var textObj = new GameObject("Label", typeof(RectTransform));
            textObj.transform.SetParent(canvasObj.transform, false);
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(18f, 8f);
            textRect.offsetMax = new Vector2(-18f, -8f);
            var text = textObj.AddComponent<TextMeshProUGUI>();
            text.fontSize = 22f;
            text.fontSizeMax = 22f;
            text.fontSizeMin = 15f;
            text.enableAutoSizing = true;
            text.alignment = TextAlignmentOptions.Center;
            text.verticalAlignment = VerticalAlignmentOptions.Middle;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.color = new Color32(0xF4, 0xF1, 0xE8, 0xFF);
            text.raycastTarget = false;
            UiFontRegistry.ApplyBold(text);
            _previewTooltipCanvas = canvas;
            _previewTooltipText = text;
            canvasObj.SetActive(false);
        }

        private static Sprite GetPreviewTooltipPillSprite()
        {
            if (_previewTooltipPillSprite != null) return _previewTooltipPillSprite;
            int w = Mathf.RoundToInt(PreviewTooltipCanvasWidth);
            int h = Mathf.RoundToInt(PreviewTooltipCanvasHeight);
            const float radius = 18f;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[w * h];
            Color32 fill = new Color32(0x16, 0x20, 0x3A, 0xEC);
            Color32 border = new Color32(0xE3, 0xB8, 0x60, 0xF2);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float qx = Mathf.Max(0f, Mathf.Max(radius - (x + 0.5f), (x + 0.5f) - (w - radius)));
                    float qy = Mathf.Max(0f, Mathf.Max(radius - (y + 0.5f), (y + 0.5f) - (h - radius)));
                    float dist = Mathf.Sqrt(qx * qx + qy * qy);
                    float inside = Mathf.Clamp01(radius - dist + 0.5f);
                    if (inside <= 0f) { pixels[y * w + x] = new Color(0f, 0f, 0f, 0f); continue; }
                    Color c = dist > radius - 2.4f ? border : fill;
                    c.a *= inside;
                    pixels[y * w + x] = c;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _previewTooltipPillSprite = Sprite.Create(texture, new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f), 100f);
            _previewTooltipPillSprite.name = "Tier3DecorPreviewTooltipPill";
            return _previewTooltipPillSprite;
        }

        private void UpdatePreviewTooltipPose()
        {
            if (_previewTooltipCanvas == null || !_previewTooltipCanvas.gameObject.activeSelf) return;
            if (_selectedPreviewTransform == null)
            {
                ClearPreviewSelection();
                return;
            }
            Camera cam = _camera != null ? _camera : (_camera = Camera.main);
            if (cam == null) return;
            float ppwu = Screen.height / Mathf.Max(0.01f, 2f * cam.orthographicSize);
            float targetWorldWidth = PreviewTooltipScreenWidth / Mathf.Max(1f, ppwu);
            float scale = targetWorldWidth / PreviewTooltipCanvasWidth;
            _previewTooltipCanvas.transform.localScale = new Vector3(scale, scale, 1f);
            Vector3 pos = _selectedPreviewTransform.position;
            float lift = Mathf.Max(0.35f, _selectedPreviewHalfHeight + 0.22f);
            _previewTooltipCanvas.transform.position = new Vector3(pos.x, pos.y + lift, 0f);
        }

        private Sprite Tier3DecorSprite(string key)
        {
            if (key == VenueLayoutDefaults.Tier3StageSprite) return tier3StagePlatform;
            if (key == VenueLayoutDefaults.Tier3BarCounterSprite) return tier3BarCounter;
            if (key == VenueLayoutDefaults.Tier3BarStoolSprite) return tier3BarStool;
            if (key == VenueLayoutDefaults.Tier3ChandelierSprite) return tier3Chandelier;
            if (key == VenueLayoutDefaults.Tier3VipTableSprite) return tier3VipTable;
            return null;
        }

        private static Sprite PickWallSprite(Sprite[] set, int tier, int state)
        {
            if (set == null) return null;
            int index = (RoomTileSet.ClampTier(tier) - 1) * 3 + Mathf.Clamp(state, 0, 2);
            return index >= 0 && index < set.Length ? set[index] : null;
        }

        /// <summary>Duvar hattının sprite parça sayısı (hedef duvar yüksekliğinde doğal parça boyu).</summary>
        public static int WallPieceCount(VenueWallRun run, int tier = 1, int state = RoomTileSet.StateDamaged)
        {
            var metric = VenueWallMetrics.Get(run.Left, tier, state);
            return VenueWallMetrics.PlanSegment(metric, run.Length * 0.5f, VenueWallMetrics.WallRenderHeight).PanelCount;
        }

        /// <summary>
        /// Duvar hattının her sprite parçasının sortingOrder'ı (parça sırasıyla).
        /// VEN-V-05: parçalar kendi merkez hücresinden değil, hattın en arka (ilk)
        /// hücresinden sıralanır; çok hücreli parça odadaki kişi/eşyanın önüne geçmez.
        /// </summary>
        public static int[] WallPieceSortingOrders(VenueWallRun run, int tier = 1, int state = RoomTileSet.StateDamaged)
        {
            int count = WallPieceCount(run, tier, state);
            var orders = new int[count];
            int order = VenueSorting.WallRunOrder(run);
            for (int i = 0; i < count; i++) orders[i] = order;
            return orders;
        }

        /// <summary>
        /// Açıklık (kapı/pencere/kasa/gizli geçit) sprite'ının sortingOrder'ı.
        /// VEN-V-12: oturduğu duvar hattının üstünde, oda içeriğinin altında.
        /// </summary>
        public static int OpeningSortingOrder(VenueOpeningPlan opening, IList<VenueWallRun> runs)
        {
            return VenueSorting.OpeningOrder(opening, runs);
        }

        /// <summary>
        /// VEN-V-12: açıklık sprite'ları sağ (kuzey-doğu) duvar yönünde çizilmiştir;
        /// sol (kuzey-batı) duvardakiler yatay aynalanır, yoksa ters eğimle taşar.
        /// </summary>
        public static bool OpeningFlipX(VenueOpeningPlan opening)
        {
            return opening.Left;
        }

        private void PlaceWallSegment(VenueWallSegment run, int[] states, Color[] wallTints,
            int tierNumber, bool endOfLine)
        {
            bool left = run.Left;
            int length = run.Length;
            float span = length * 0.5f;
            int owner = run.RoomIndex;
            if (owner < 0 || owner >= states.Length) owner = 0;
            int state = states[owner];
            Sprite sprite = PickWallSprite(left ? wallLeft : wallRight, tierNumber, state);
            if (sprite == null) return;
            Color tint = wallTints[owner];
            VenueWallSpriteMetric metric = VenueWallMetrics.Get(left, tierNumber, state);
            VenueWallPanelPlan plan = VenueWallMetrics.PlanSegment(
                metric, span, VenueWallMetrics.WallRenderHeight);

            var runParent = new GameObject("Walls_" + (left ? "L" : "R") + "_" + run.GridX + "_" + run.GridY
                + "_" + run.Room);
            runParent.transform.SetParent(_tileRoot, false);
            for (int i = 0; i < plan.PanelCount; i++)
            {
                float s = (i + 0.5f) / plan.PanelCount;
                Vector2 basePoint = EdgePoint(run.GridX, run.GridY, left, length, s);
                bool lastPanel = i == plan.PanelCount - 1;
                bool startAnchored = !(lastPanel && endOfLine);
                Sprite panelSprite = GetCroppedWallSprite(sprite, metric, left, plan.CropWidthPx, startAnchored);
                if (panelSprite == null) continue;

                var obj = new GameObject("W" + i);
                obj.transform.SetParent(runParent.transform, false);
                obj.transform.position = new Vector3(basePoint.x, basePoint.y, 0f);
                obj.transform.localScale = new Vector3(plan.ScaleX, plan.ScaleY, 1f);
                var sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = panelSprite;
                sr.color = tint;
                sr.sortingLayerName = "Default";
                // VEN-V-05: her panel hattin ilk hucresinden siralanir.
                sr.sortingOrder = VenueSorting.WallOrder(run.GridX + run.GridY);
            }
        }

        /// <summary>
        /// Duvar sprite'ından yatay kırpılmış panel sprite'ı (cache'li). Panel yüksekliği
        /// ve eğim tüm segmentte sabit kalır; kırpma genişliği pieceLen'e birebir eşit
        /// olduğu için komşu paneller bindirmez/boşluk bırakmaz.
        /// </summary>
        private Sprite GetCroppedWallSprite(Sprite source, VenueWallSpriteMetric metric,
            bool leftWall, float cropWidthPx, bool startAnchored)
        {
            if (source == null) return null;
            int widthKey = Mathf.RoundToInt(cropWidthPx * 100f);
            string key = source.name + "|" + widthKey + "|" + (leftWall ? "L" : "R")
                + "|" + (startAnchored ? "S" : "E");
            Sprite cached;
            if (_croppedWallSprites.TryGetValue(key, out cached) && cached != null) return cached;

            Rect src = source.rect;
            float cropStart = VenueWallMetrics.CropStartPx(metric, cropWidthPx, leftWall, startAnchored);
            float maxStart = Mathf.Max(0f, src.width - cropWidthPx);
            cropStart = Mathf.Clamp(cropStart, 0f, maxStart);
            float pivotY = VenueWallMetrics.CropPivotYNormalized(metric, cropStart, cropWidthPx);
            var rect = new Rect(src.x + cropStart, src.y, cropWidthPx, src.height);
            var pivot = new Vector2(0.5f, Mathf.Clamp(pivotY, 0f, 1f));
            Sprite cropped = Sprite.Create(source.texture, rect, pivot,
                VenueWallMetrics.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            cropped.name = source.name + "_crop" + widthKey;
            _croppedWallSprites[key] = cropped;
            _croppedWallSpriteList.Add(cropped);
            return cropped;
        }

        /// <summary>
        /// Duvar kenar çizgisi: (cellX,cellY) hücresinin üst köşesinden başlayıp
        /// left ise +y (aşağı-sol), değilse +x (aşağı-sağ) yönünde length hücre
        /// boyunca ilerler; s=0..1 arası konum döndürür (taban çizgisi).
        /// </summary>
        private static Vector2 EdgePoint(int cellX, int cellY, bool left, int length, float s)
        {
            float topX = (cellX - cellY) * 0.5f;
            float topY = -(cellX + cellY) * 0.25f + 0.25f;
            if (left) return new Vector2(topX - s * length * 0.5f, topY - s * length * 0.25f);
            return new Vector2(topX + s * length * 0.5f, topY - s * length * 0.25f);
        }

        private void PlaceEdgeOpening(VenueOpeningPlan opening, int tier, IList<VenueWallRun> runs)
        {
            Sprite sprite;
            float baseLocalY;
            float scale;
            switch (opening.Kind)
            {
                case VenueOpeningKind.Window:
                    sprite = windowBoarded;
                    baseLocalY = WindowBaseLocalY;
                    scale = 0.28f;
                    break;
                case VenueOpeningKind.Vault:
                    sprite = vaultDoor;
                    baseLocalY = VaultBaseLocalY;
                    scale = 0.33f;
                    break;
                case VenueOpeningKind.Secret:
                    sprite = secretDoor;
                    baseLocalY = SecretBaseLocalY;
                    scale = 0.33f;
                    break;
                default:
                    sprite = doors != null && tier - 1 >= 0 && tier - 1 < doors.Length
                        ? doors[tier - 1] : null;
                    baseLocalY = DoorBaseLocalY;
                    scale = 0.36f;
                    break;
            }
            if (sprite == null) return;
            Vector2 basePoint = EdgePoint(opening.CellX, opening.CellY, opening.Left, 1, 0.5f);
            var obj = new GameObject("Opening_" + opening.Room);
            obj.transform.SetParent(_tileRoot, false);
            obj.transform.position = new Vector3(basePoint.x, basePoint.y - baseLocalY * scale, 0f);
            obj.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = Color.white;
            sr.sortingLayerName = "Default";
            sr.flipX = OpeningFlipX(opening);
            sr.sortingOrder = OpeningSortingOrder(opening, runs);
        }

        // ---------------------------------------------------------------- kamera

        private void SnapCamera()
        {
            _cameraSnapped = false;
            UpdateCamera(0f, true);
        }

        private void UpdateCamera(float deltaTime, bool snap)
        {
            Resolve();
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            GameState state = SessionState();
            VenueInstanceState venue = ActiveVenue(state);
            VenueTier tier = venue != null ? VenueLayoutDefaults.NormalizeTier(venue.Tier) : VenueTier.Tier1;
            // FIX-7/FIX-11 (r10): PLAN paneli Plan fazında sağda açıktır ve kadraj
            // panelin solundaki görünür alana fit edilir. Gece/Open fazında panel
            // başta kapalıdır; sahne tam genişliğe açılır. Kullanıcı sağ üstteki
            // PLAN düğmesiyle paneli açarsa kamera panel payıyla yeniden çerçevelenir.
            PlanPanelController planPanel = PlanPanelController.Active;
            bool panelOpen = planPanel == null || planPanel.IsPanelExpanded;
            float aspect = _camera.aspect > 0.1f ? _camera.aspect : 16f / 9f;
            // HE-27/HE-76: eski yol de GridKit gibi yalnız çizilecek odaları çerçeveler: sahip
            // olunan odalar + görünür dekorlu kabuk odalar (FIX-26 Tier3 önizlemeleri /
            // Tier2+ backdrop) + taban çerçevesine sığan dekorsuz kabuklar. Küme tek kaynaktan
            // (ResolveDrawnRooms) gelir; sığan kabuklar çerçeveye eklenmediği için ölçek değişmez.
            // Spec listeleri sabit tablodur; çizim tamponu yeniden kullanılır (kare başı alloc yok).
            VenueLayout framingLayout = VenueLayoutDefaults.GetLayout(tier);
            if (_drawnRoomBuffer == null || _drawnRoomBuffer.Length < framingLayout.Rooms.Length)
                _drawnRoomBuffer = new VenueDrawnRoom[framingLayout.Rooms.Length];
            VenueCameraFraming framing = _gridKitActive
                ? VenueGridKitScene.ComputeFraming(tier, _gridKitRoom, aspect, panelOpen)
                : VenueLayoutDefaults.ComputeOwnedCameraFraming(tier, venue != null ? venue.Rooms : null,
                    aspect, panelOpen, VenueLayoutDefaults.Tier3DefaultDecor(), VenueDecorPlanner.SpecsForTests(),
                    _drawnRoomBuffer);
            Vector3 target = new Vector3(framing.CenterX, framing.CenterY, _camera.transform.position.z);
            if (snap || !_cameraSnapped)
            {
                _camera.transform.position = target;
                _camera.orthographicSize = framing.OrthoSize;
                _cameraSnapped = true;
            }
            else
            {
                float t = deltaTime <= 0f ? 1f : 1f - Mathf.Exp(-7f * Mathf.Min(deltaTime, 0.1f));
                _camera.transform.position = Vector3.Lerp(_camera.transform.position, target, t);
                _camera.orthographicSize = Mathf.Lerp(_camera.orthographicSize, framing.OrthoSize, t);
            }
            if (_background != null)
            {
                _background.position = new Vector3(_camera.transform.position.x, _camera.transform.position.y,
                    _background.position.z);
            }
        }

        // Inspector atamalari icin erisimciler (SceneBuilder / testler).
        public void SetTileSprites(Sprite wood, Sprite carpet, Sprite tile, Sprite concrete,
            Sprite[] leftWalls, Sprite[] rightWalls, Sprite[] doorSprites,
            Sprite window, Sprite vault, Sprite secret)
        {
            floorWood = wood;
            floorCarpet = carpet;
            floorTile = tile;
            floorConcrete = concrete;
            wallLeft = leftWalls;
            wallRight = rightWalls;
            doors = doorSprites;
            windowBoarded = window;
            vaultDoor = vault;
            secretDoor = secret;
        }
    }
}
