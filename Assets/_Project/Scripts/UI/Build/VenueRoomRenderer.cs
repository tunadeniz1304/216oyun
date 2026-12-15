using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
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
        // Duvar sprite ölçüleri (1024x1024, PPU 128, merkez pivot): ölçülen
        // içerik genişliği / yüz yüksekliği / taban eğimi (piksel oranı).
        private const float LeftWallContentWidthPx = 688f;
        private const float LeftWallFaceHeightPx = 500f;
        private const float LeftWallSlope = 0.443f;
        private const float RightWallContentWidthPx = 449f;
        private const float RightWallFaceHeightPx = 422f;
        private const float RightWallSlope = 0.441f;
        private const float RomPixelsPerUnit = 128f;
        private const float TargetWallHeight = 1.95f;

        private const float LeftWallBaseLocalY = -1.961f;
        private const float RightWallBaseLocalY = -1.648f;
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

        private static readonly Color ShellFloorTint = new Color(0.36f, 0.41f, 0.50f, 0.92f);
        private static readonly Color ShellWallTint = new Color(0.48f, 0.52f, 0.60f, 0.92f);

        private BuildManager _buildManager;
        private GameSession _session;
        private Transform _tileRoot;
        private Camera _camera;
        private Transform _background;
        private string _signature = "";
        private bool _dirty = true;
        private bool _cameraSnapped;
        private bool _signatureReady;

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
            return sb.ToString();
        }

        public void Refresh(bool force)
        {
            Resolve();
            GameState state = SessionState();
            VenueInstanceState venue = ActiveVenue(state);
            if (!force && venue != null)
            {
                string sig = BuildSignature(venue);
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
            string signature = BuildSignature(venue);
            if (!force && _signatureReady && signature == _signature && _tileRoot != null && _tileRoot.gameObject != null)
            {
                return;
            }
            _signature = signature;
            _signatureReady = true;
            Rebuild(venue);
        }

        private void ClearTiles()
        {
            if (_tileRoot != null)
            {
                Destroy(_tileRoot.gameObject);
                _tileRoot = null;
            }
        }

        private void Rebuild(VenueInstanceState venue)
        {
            ClearTiles();
            var rootObj = new GameObject("RoomTiles");
            _tileRoot = rootObj.transform;
            _tileRoot.SetParent(transform, false);
            _tileRoot.position = Vector3.zero;

            VenueTier tier = VenueLayoutDefaults.NormalizeTier(venue.Tier);
            int tierNumber = (int)tier;
            VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
            for (int i = 0; i < layout.Rooms.Length; i++)
            {
                RoomLayout slot = layout.Rooms[i];
                RoomInstanceState owned = FindOwnedRoom(venue, slot.Kind);
                bool isOwned = owned != null;
                int width = isOwned ? Mathf.Clamp(owned.GridWidth, 1, slot.Width) : slot.Width;
                int height = isOwned ? Mathf.Clamp(owned.GridHeight, 1, slot.Height) : slot.Height;
                int state = isOwned
                    ? RoomTileSet.RenovationState(RoomTileSet.RenovationLevel(owned, venue))
                    : RoomTileSet.StateDamaged;
                Color floorTint = isOwned ? Color.white : ShellFloorTint;
                Color wallTint = isOwned ? Color.white : ShellWallTint;

                BuildRoomFloors(slot, width, height, tierNumber, floorTint);
                BuildRoomWalls(slot, width, height, tierNumber, state, wallTint, isOwned);
                if (isOwned)
                {
                    BuildRoomOpenings(slot, width, height, tierNumber, state);
                    if (tierNumber == RoomTileSet.MaxTier)
                    {
                        BuildTier3DefaultDecor(slot, owned);
                    }
                }
            }
        }

        private static RoomInstanceState FindOwnedRoom(VenueInstanceState venue, RoomKind kind)
        {
            if (venue == null || venue.Rooms == null) return null;
            for (int i = 0; i < venue.Rooms.Count; i++)
            {
                RoomInstanceState room = venue.Rooms[i];
                if (room == null) continue;
                if (VenueLayoutDefaults.ResolveRoomKind(room) == kind) return room;
            }
            return null;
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
            if (owned != null && owned.Placements != null && owned.Placements.Count > 0) return;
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
                obj.transform.position = new Vector3(world.X, world.Y, 0f);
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
            }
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

        private void BuildRoomWalls(RoomLayout slot, int width, int height, int tier, int state,
            Color tint, bool owned)
        {
            // Kuzey-bati (sol) duvar: x = GridX kenari, y boyunca height hucre.
            Sprite left = PickWallSprite(wallLeft, tier, state);
            PlaceWallRun(slot, width, height, true, left, tier, tint);
            // Kuzey-dogu (sag) duvar: y = GridY kenari, x boyunca width hucre.
            Sprite right = PickWallSprite(wallRight, tier, state);
            PlaceWallRun(slot, width, height, false, right, tier, tint);
        }

        private static Sprite PickWallSprite(Sprite[] set, int tier, int state)
        {
            if (set == null) return null;
            int index = (RoomTileSet.ClampTier(tier) - 1) * 3 + Mathf.Clamp(state, 0, 2);
            return index >= 0 && index < set.Length ? set[index] : null;
        }

        private void PlaceWallRun(RoomLayout slot, int width, int height, bool left, Sprite sprite,
            int tier, Color tint)
        {
            if (sprite == null) return;
            float span = (left ? height : width) * 0.5f;
            float contentWidthWorld = (left ? LeftWallContentWidthPx : RightWallContentWidthPx) / RomPixelsPerUnit;
            float faceHeightWorld = (left ? LeftWallFaceHeightPx : RightWallFaceHeightPx) / RomPixelsPerUnit;
            float slope = left ? LeftWallSlope : RightWallSlope;
            // Hedef duvar yuksekligi + egim 0.5 icin dogal parca uzunlugu.
            float naturalLen = contentWidthWorld * (TargetWallHeight / faceHeightWorld) * (slope / 0.5f);
            int count = Mathf.Max(1, Mathf.RoundToInt(span / Mathf.Max(0.5f, naturalLen)));
            float pieceLen = span / count;
            float scaleX = pieceLen / contentWidthWorld;
            // Egim 0.5'e esitlenir: taban cizgisi zemin kenariyla bire bir oturur.
            float scaleY = scaleX * (0.5f / slope);
            float baseLocalY = left ? LeftWallBaseLocalY : RightWallBaseLocalY;

            var runParent = new GameObject("Walls_" + slot.Kind + (left ? "_L" : "_R"));
            runParent.transform.SetParent(_tileRoot, false);
            for (int i = 0; i < count; i++)
            {
                float s = (i + 0.5f) / count;
                Vector2 basePoint = left
                    ? LeftEdgePoint(slot, height, s)
                    : RightEdgePoint(slot, width, s);
                var obj = new GameObject("W" + i);
                obj.transform.SetParent(runParent.transform, false);
                obj.transform.position = new Vector3(
                    basePoint.x,
                    basePoint.y - baseLocalY * scaleY,
                    0f);
                obj.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                var sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = tint;
                sr.sortingLayerName = "Default";
                int cellIndex = Mathf.Clamp(Mathf.FloorToInt(s * (left ? height : width)), 0,
                    (left ? height : width) - 1);
                int diag = slot.GridX + slot.GridY + cellIndex;
                sr.sortingOrder = VenueSorting.WallOrder(diag);
            }
        }

        private static Vector2 LeftEdgePoint(RoomLayout slot, int height, float s)
        {
            // Ust kose (hucre GridX,GridY ust tepesi) -> sol kose (GridX, GridY+height-1 sol tepesi).
            float topX = (slot.GridX - slot.GridY) * 0.5f;
            float topY = -(slot.GridX + slot.GridY) * 0.25f + 0.25f;
            return new Vector2(topX - s * height * 0.5f, topY - s * height * 0.25f);
        }

        private static Vector2 RightEdgePoint(RoomLayout slot, int width, float s)
        {
            float topX = (slot.GridX - slot.GridY) * 0.5f;
            float topY = -(slot.GridX + slot.GridY) * 0.25f + 0.25f;
            return new Vector2(topX + s * width * 0.5f, topY - s * width * 0.25f);
        }

        private void BuildRoomOpenings(RoomLayout slot, int width, int height, int tier, int state)
        {
            Sprite doorSprite = doors != null && tier - 1 >= 0 && tier - 1 < doors.Length ? doors[tier - 1] : null;
            bool main = slot.Kind == RoomKind.MainHall;
            // Gizli/kasa odalari kendi ozel kapi sprite'ini kullanir.
            if (slot.Kind == RoomKind.CashOffice && vaultDoor != null)
            {
                PlaceEdgeOpening(slot, width, height, false, SlotFraction(width, 1), vaultDoor,
                    new Vector2(0f, VaultBaseLocalY), 0.33f, Color.white, slot.GridX + slot.GridY + 1);
            }
            else if (slot.Kind == RoomKind.HiddenEntrance && secretDoor != null)
            {
                PlaceEdgeOpening(slot, width, height, true, SlotFraction(height, 1), secretDoor,
                    new Vector2(0f, SecretBaseLocalY), 0.33f, Color.white, slot.GridX + slot.GridY + 1);
            }
            else if (doorSprite != null)
            {
                if (main)
                {
                    PlaceEdgeOpening(slot, width, height, false, SlotFraction(width, Mathf.Max(1, width / 2)),
                        doorSprite, new Vector2(0f, DoorBaseLocalY), 0.36f, Color.white, slot.GridX + slot.GridY + width / 2);
                }
                else
                {
                    PlaceEdgeOpening(slot, width, height, true, SlotFraction(height, Mathf.Max(1, height / 3)),
                        doorSprite, new Vector2(0f, DoorBaseLocalY), 0.36f, Color.white, slot.GridX + slot.GridY + height / 3);
                }
            }
            if (windowBoarded != null && main)
            {
                // Ana salonun sol duvarinda tek tahta perde pencere (R-17).
                PlaceEdgeOpening(slot, width, height, true, SlotFraction(height, Mathf.Max(0, height - 2)),
                    windowBoarded, new Vector2(0f, WindowBaseLocalY), 0.28f, Color.white, slot.GridX + slot.GridY + height - 2);
            }
        }

        private static float SlotFraction(int cellCount, int cellIndex)
        {
            if (cellCount <= 0) return 0.5f;
            int clamped = Mathf.Clamp(cellIndex, 0, cellCount - 1);
            return (clamped + 0.5f) / cellCount;
        }

        private void PlaceEdgeOpening(RoomLayout slot, int width, int height, bool left, float s,
            Sprite sprite, Vector2 baseLocal, float scale, Color tint, int diag)
        {
            if (sprite == null) return;
            Vector2 basePoint = left
                ? LeftEdgePoint(slot, height, s)
                : RightEdgePoint(slot, width, s);
            var obj = new GameObject("Opening_" + slot.Kind);
            obj.transform.SetParent(_tileRoot, false);
            obj.transform.position = new Vector3(basePoint.x, basePoint.y - baseLocal.y * scale, 0f);
            obj.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = VenueSorting.ClampBelowUi(VenueSorting.WallOrder(diag) + 2);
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
            VenueCameraFraming framing = VenueLayoutDefaults.ComputeCameraFraming(tier, aspect, panelOpen);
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
