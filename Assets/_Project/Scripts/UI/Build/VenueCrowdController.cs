using System;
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
    /// Mekân gecesinin görsel kalabalığı (UX-C / P5, H-12; BUG-R4-01 ile birlikte):
    /// NightFlow dilim sonuçlarındaki kümülatif müşteri sayısı
    /// VenueCrowdPlanner ile koltuklara eşlenir; müşteriler kapıdan boş oyun
    /// noktasına kayar, krupiye masasının arkasında / garson-barmen bar yanında
    /// görünür, masa durum balonları (aktif / krupiyesiz / arıza) gösterilir.
    /// Gece sonunda müşteriler kapıya döner, personel ve balonlar temizlenir.
    /// VEN-M-03: gece görseli Open VE DecisionEvent boyunca yaşar; karar kartı
    /// kalabalığı/personeli silmez, yalnız gerçek gece sonu (Report/Plan, mod
    /// değişimi ya da yeni gece numarası) temizler.
    /// Sprite dizileri SceneBuilder ile, ayrıca her player build'inde ve Play
    /// mode sahne yüklemesinde VenueCrowdSpriteBinder ile Art/Generated'dan
    /// doldurulur (VEN-V-01); sahnenin ne zaman üretildiğine bağlı değildir.
    /// Bağlı olmayan poz anahtarı rolün taban sprite'ına düşer; renkli yer
    /// tutucu yalnız son çaredir ve Editor'de tek uyarıyla bildirilir.
    /// </summary>
    public class VenueCrowdController : MonoBehaviour
    {
        /// <summary>Bir karede gece görseli yaşam döngüsünün yapacağı iş.</summary>
        public enum NightVisualAction
        {
            None = 0,
            BeginNight = 1,
            EndNight = 2
        }

        [SerializeField] private Sprite[] customerSprites;
        [SerializeField] private Sprite[] staffSprites;

        private static Sprite _placeholderSprite;

        private BuildManager _buildManager;
        private NightController _nightController;
        private NightFlow _subscribedFlow;
        private Transform _customersRoot;
        private Transform _crowdRoot;
        private TableLifeFx _tableLifeFx;

        private readonly Dictionary<string, Sprite> _spritesByKey = new Dictionary<string, Sprite>();
        // VEN-V-01: tam eşleşmeyle çözülemeyen anahtar → kullanılan yedek (null: yedek yok).
        private readonly SortedDictionary<string, string> _unresolvedSprites =
            new SortedDictionary<string, string>(StringComparer.Ordinal);
        private bool _unresolvedReported;
        private readonly Dictionary<int, CustomerView> _customersByIndex = new Dictionary<int, CustomerView>();
        private readonly Dictionary<string, StaffView> _staffById = new Dictionary<string, StaffView>();
        private readonly Dictionary<string, VenueStatusBalloonView> _balloonsByPlacement = new Dictionary<string, VenueStatusBalloonView>();
        // VEN-M-01: sabit gece listesinin yalnızca ilk N figürü görünür.
        private List<VenueAmbientAssignment> _ambientPlan;
        private readonly List<GameObject> _ambientViews = new List<GameObject>();
        // FP-1b: ambient misafir gezinme durumu (personel sabit kalır); liste
        // _ambientViews ile aynı indekste ilerler (personel girdisi null).
        private sealed class AmbientWanderState
        {
            public CustomerView View;
            public List<VenueWanderTarget> Targets;
            public int Seed;
            public int Cycle;
            public int TargetIndex = -1;
            public float IdleRemaining;
            public bool IsWalking;
            public int SortingOrder = int.MinValue;
        }
        private readonly List<AmbientWanderState> _ambientWalkers = new List<AmbientWanderState>();
        private readonly Dictionary<RoomKind, List<VenueWanderTarget>> _ambientTargetsByRoom =
            new Dictionary<RoomKind, List<VenueWanderTarget>>();
        private VenueWalkGrid _ambientWalkGrid;
        private bool _ambientDirty = true;
        private int _lastAmbientCount = -1;
        private VenueRoomRenderer _roomRenderer;
        private VenueTier _lastAmbientTier = VenueTier.Street;
        private int _lastAmbientNight = -1;

        private VenueNightSnapshot _snapshot;
        private bool _snapshotReady;
        private bool _nightActive;
        private int _activeNightNumber;
        private int _sliceCustomersAccumulated;
        private VenueCrowdPlan _nightPlan;
        private float _untilNextEntry;
        private const float EntryInterval = 0.45f;
        // CustomerView.moveSpeed varsayılanı; müşteriler AddComponent ile kurulur.
        private const float CustomerWalkSpeed = 1.9f;
        // TECH1-ROUTE-02: gece sonunda sırası gelmemiş çıkışlar (kalan bekleme sn).
        private readonly List<KeyValuePair<CustomerView, float>> _pendingExits =
            new List<KeyValuePair<CustomerView, float>>();

        // Headless/test kaynakları: null ise BuildManager snapshot'ı ve NightFlow
        // müşteri sayısı kullanılır (oyun akışı bunları hiç ayarlamaz).
        private Func<VenueNightSnapshot> _snapshotSourceOverride;
        private Func<int> _arrivalsSourceOverride;

        private void OnEnable()
        {
            ResolveAll();
            EnsureWiring();
            if (_buildManager != null)
            {
                _buildManager.BuildChanged -= OnBuildChanged;
                _buildManager.BuildChanged += OnBuildChanged;
            }
            // HE-23: ambient misafirler yalnız kurulurken ölçeklenir ve önbellekte tutulur;
            // dünya ölçeği değişince yeniden kurulmazlarsa eski boyutta kalırlar.
            VenueWorldScale.Changed -= OnWorldScaleChanged;
            VenueWorldScale.Changed += OnWorldScaleChanged;
            RefreshSnapshotAndBalloons(false);
            if (!_nightActive) _ambientDirty = true;
        }

        private void Start()
        {
            ResolveAll();
            EnsureWiring();
            RefreshSnapshotAndBalloons(false);
            if (!_nightActive) _ambientDirty = true;
        }

        private void OnDisable()
        {
            if (_buildManager != null) _buildManager.BuildChanged -= OnBuildChanged;
            VenueWorldScale.Changed -= OnWorldScaleChanged;
            if (_tableLifeFx != null) _tableLifeFx.EndNight();
            UnsubscribeFlow();
        }

        private void OnDestroy()
        {
            VenueWorldScale.Changed -= OnWorldScaleChanged;
            ClearCrowd(instant: true);
            ClearAmbient();
            if (_crowdRoot != null) Destroy(_crowdRoot.gameObject);
        }

        private void Update()
        {
            EnsureWiring();
            GameState state = SessionState();
            if (state == null) return;
            TickNightLifecycle(state);
            ReportUnresolvedSpritesOnce();
            // FP-1b: #171 ambient figürleri statiktir; yalnız onlara gezinme uygulanır.
            TickAmbientWander(Time.deltaTime);
        }

        /// <summary>
        /// Mekân gecesi Open'dan Report'a kadar sürer; karar kartı (DecisionEvent)
        /// gecenin içindedir, sonu değildir (VEN-M-03).
        /// </summary>
        public static bool IsVenueNightRunning(NightMode mode, NightPhase phase)
        {
            return mode == NightMode.Venue
                && (phase == NightPhase.Open || phase == NightPhase.DecisionEvent);
        }

        /// <summary>
        /// Saf yaşam döngüsü kararı: gece görseli yalnız gece başında kurulur,
        /// yalnız gerçek gece sonunda (Report/Plan, mod değişimi) ya da gece
        /// numarası değişince (yeni gece) yeniden kurulur. Open ↔ DecisionEvent
        /// geçişi hiçbir şey yapmaz.
        /// </summary>
        public static NightVisualAction DecideNightVisualAction(
            bool nightActive, int activeNightNumber, NightMode mode, NightPhase phase, int nightNumber)
        {
            bool running = IsVenueNightRunning(mode, phase);
            if (!nightActive) return running ? NightVisualAction.BeginNight : NightVisualAction.None;
            if (!running) return NightVisualAction.EndNight;
            return nightNumber != activeNightNumber ? NightVisualAction.BeginNight : NightVisualAction.None;
        }

        /// <summary>
        /// Headless/test kancası: snapshot'ı BuildManager yerine, gelen müşteri
        /// sayısını NightFlow yerine verilen kaynaklardan okur. Oyun akışı çağırmaz;
        /// null geçmek varsayılan kaynaklara döner.
        /// </summary>
        public void UseHeadlessSources(Func<VenueNightSnapshot> snapshotSource, Func<int> arrivalsSource)
        {
            _snapshotSourceOverride = snapshotSource;
            _arrivalsSourceOverride = arrivalsSource;
            _snapshotReady = false;
            _ambientDirty = true;
            // Edit modda OnEnable çalışmaz; ölçek aboneliği headless kurulumda da kurulsun (HE-23).
            VenueWorldScale.Changed -= OnWorldScaleChanged;
            VenueWorldScale.Changed += OnWorldScaleChanged;
        }

        /// <summary>Update'in gece yaşam döngüsü adımını verilen durumla bir kez işletir (headless/test).</summary>
        public void TickNightLifecycle(GameState state)
        {
            TickNightLifecycle(state, Time.deltaTime);
        }

        public void TickNightLifecycle(GameState state, float deltaTime)
        {
            if (state == null) return;
            TickNight(state, deltaTime);
            SyncAmbient(state);
        }

        private void TickNight(GameState state, float deltaTime)
        {
            NightVisualAction action = DecideNightVisualAction(
                _nightActive, _activeNightNumber, state.CurrentMode, state.CurrentPhase, state.NightNumber);
            if (action == NightVisualAction.BeginNight)
            {
                BeginNightVisuals(state);
            }
            else if (action == NightVisualAction.EndNight)
            {
                EndNightVisuals(state);
            }
            TickPendingExits(deltaTime);

            // DecisionEvent'te sim duraklar: yeni varış eklenmez, mevcut kalabalık
            // ve personel yerinde kalır (kendi idle/yürüyüş tween'leri sürer).
            if (_nightActive && state.CurrentPhase == NightPhase.Open)
            {
                _untilNextEntry -= deltaTime;
                int next = _customersByIndex.Count;
                if (_untilNextEntry <= 0f && next < _nightPlan.Customers.Count && next < DesiredCustomers())
                {
                    _customersByIndex.Add(next, SpawnCustomer(_nightPlan.Customers[next]));
                    _untilNextEntry = EntryInterval;
                }
            }
        }

        private VenueTier ResolveAmbientTier(GameState state)
        {
            if (_snapshot != null && _snapshot.Tier != VenueTier.Street)
            {
                return VenueLayoutDefaults.NormalizeTier(_snapshot.Tier);
            }
            VenueInstanceState venue = state != null ? RelocationCalculator.FindActiveVenue(state) : null;
            if (venue != null) return VenueLayoutDefaults.NormalizeTier(venue.Tier);
            return VenueTier.Tier1;
        }

        private void SyncAmbient(GameState state)
        {
            if (_ambientDirty && !_nightActive) RefreshSnapshot(force: false);
            VenueTier tier = ResolveAmbientTier(state);
            int night = state.NightNumber;
            if (_ambientDirty || tier != _lastAmbientTier || night != _lastAmbientNight)
            {
                ClearAmbient();
                _ambientPlan = VenueCrowdPlanner.BuildAmbientAssignments(
                    _snapshot, tier, night, VenueCrowdPlanner.AmbientTargetTotal(tier));
                BuildAmbientWanderTargets(tier);
                _ambientDirty = false;
                _lastAmbientCount = -1;
                _lastAmbientTier = tier;
                _lastAmbientNight = night;
            }
            // Az yer kalmış bir salonda bile Plan, en yoğun gecenin dekoratif
            // tabanının yarısını geçmez. Karar kartında gece sayısı korunur.
            int count = _nightActive
                ? Math.Min(_ambientPlan.Count, VenueCrowdPlanner.AmbientCountFor(tier, _customersByIndex.Count, _staffById.Count))
                : Math.Min(_ambientPlan.Count, VenueCrowdPlanner.AmbientMinimum(tier)) / 2;
            if (count == _lastAmbientCount) return;
            _lastAmbientCount = count;
            for (int i = 0; i < _ambientViews.Count; i++)
            {
                bool visible = i < count;
                if (_ambientViews[i].activeSelf != visible) _ambientViews[i].SetActive(visible);
            }
            if (count > _ambientViews.Count) SpawnAmbientUntil(count);
        }

        private void SpawnAmbientUntil(int count)
        {
            EnsureCrowdRoot();
            Vector3 origin = RoomOrigin();
            for (int i = _ambientViews.Count; i < count; i++)
            {
                VenueAmbientAssignment a = _ambientPlan[i];
                var obj = new GameObject("Ambient_" + a.Key + "_" + a.SpriteKey);
                obj.transform.SetParent(_crowdRoot, false);
                obj.AddComponent<SpriteRenderer>();
                Sprite sprite = ResolveSprite(a.SpriteKey);
                bool placeholder = sprite == null;
                if (placeholder) sprite = GetPlaceholderSprite();
                Vector3 pos = origin + new Vector3(a.WorldX, a.WorldY, 0f);
                AmbientWanderState wanderer = null;
                if (a.IsStaff)
                {
                    StaffView view = obj.AddComponent<StaffView>();
                    Color tint = placeholder ? StaffTint(a.RoleKind) : Color.white;
                    view.Configure(a.Key, a.SpriteKey, sprite, tint, pos, a.SortingOrder, a.FaceLeft);
                }
                else
                {
                    CustomerView view = obj.AddComponent<CustomerView>();
                    Color tint = placeholder ? new Color(0.72f, 0.55f, 0.35f, 1f) : Color.white;
                    view.Configure(100000 + i, a.SpriteKey, sprite, tint, pos, pos, a.SortingOrder);
                    view.SetFacing(a.FaceLeft);
                    // Ayakta duran misafir hedefe yürüyüp her kare idle ofsetini sıfırlamasın.
                    view.enabled = false;
                    // FP-1b: gezinme döngüsü bu statik misafirler için WalkTo/Advance sürer.
                    wanderer = CreateAmbientWanderer(view, a, _lastAmbientNight, _lastAmbientTier);
                }
                obj.AddComponent<CrowdIdleBob>();
                _ambientViews.Add(obj);
                _ambientWalkers.Add(wanderer);
            }
        }

        private void BuildAmbientWanderTargets(VenueTier tier)
        {
            _ambientTargetsByRoom.Clear();
            _ambientWalkGrid = VenueCrowdPlanner.BuildAmbientWalkGrid(_snapshot, tier);
            List<VenueWanderTarget> all = VenueCrowdPlanner.BuildAmbientWanderTargets(_snapshot, tier);
            for (int i = 0; i < all.Count; i++)
            {
                VenueWanderTarget target = all[i];
                if (target == null) continue;
                List<VenueWanderTarget> list;
                if (!_ambientTargetsByRoom.TryGetValue(target.RoomKind, out list))
                {
                    list = new List<VenueWanderTarget>();
                    _ambientTargetsByRoom[target.RoomKind] = list;
                }
                list.Add(target);
            }
        }

        private AmbientWanderState CreateAmbientWanderer(CustomerView view, VenueAmbientAssignment assignment,
            int nightNumber, VenueTier tier)
        {
            if (view == null || assignment == null) return null;
            int seed = unchecked((int)VenueCrowdPlanner.StableHash(
                "wander|" + nightNumber + "|" + VenueLayoutDefaults.NormalizeTier(tier) + "|" + assignment.Key));
            var state = new AmbientWanderState();
            state.View = view;
            state.Seed = seed;
            state.Cycle = 0;
            state.TargetIndex = -1;
            state.IsWalking = false;
            state.IdleRemaining = CrowdWanderMath.IdleSeconds(seed, state.Cycle, A11ySettings.ReduceMotion);
            List<VenueWanderTarget> targets;
            if (!_ambientTargetsByRoom.TryGetValue(assignment.RoomKind, out targets))
            {
                _ambientTargetsByRoom.TryGetValue(RoomKind.MainHall, out targets);
            }
            state.Targets = targets;
            return state;
        }

        private void TickAmbientWander(float deltaTime)
        {
            int count = _ambientWalkers.Count;
            if (count == 0) return;
            bool reduceMotion = A11ySettings.ReduceMotion;
            int guestCount = 0;
            int active = 0;
            for (int i = 0; i < count; i++)
            {
                AmbientWanderState state = _ambientWalkers[i];
                if (state == null || state.View == null) continue;
                if (!state.View.gameObject.activeInHierarchy) continue;
                guestCount++;
                if (state.IsWalking) active++;
            }
            if (guestCount == 0) return;
            int maxWalkers = CrowdWanderMath.MaxWalkers(guestCount);
            Vector3 origin = RoomOrigin();
            for (int i = 0; i < count; i++)
            {
                AmbientWanderState state = _ambientWalkers[i];
                if (state == null || state.View == null) continue;
                if (!state.View.gameObject.activeInHierarchy) continue;
                if (state.IsWalking)
                {
                    // CustomerView yürüyüş bileşeni devre dışıdır (idle bob için);
                    // gezinme hareketini controller sürer.
                    state.View.Advance(deltaTime);
                    UpdateAmbientSorting(state, origin);
                    if (!state.View.IsMoving)
                    {
                        state.IsWalking = false;
                        if (active > 0) active--;
                        state.Cycle++;
                        state.IdleRemaining = CrowdWanderMath.IdleSeconds(state.Seed, state.Cycle, reduceMotion);
                    }
                    else
                    {
                        continue;
                    }
                }
                state.IdleRemaining -= deltaTime;
                if (state.IdleRemaining > 0f) continue;
                if (active >= maxWalkers || state.Targets == null || state.Targets.Count == 0)
                {
                    state.IdleRemaining = CrowdWanderMath.RetrySeconds;
                    continue;
                }
                int targetIndex = CrowdWanderMath.PickTargetIndex(
                    state.Seed, state.Cycle, state.TargetIndex, state.Targets.Count);
                if (targetIndex < 0)
                {
                    state.IdleRemaining = CrowdWanderMath.RetrySeconds;
                    continue;
                }
                VenueWanderTarget target = state.Targets[targetIndex];
                state.TargetIndex = targetIndex;
                // M13-QA-09: düz çizgi yerine eşyaları dolaşan yol; ulaşılamayan hedef atlanır.
                Vector3 ground = state.View.GroundPosition - origin;
                IsoWorldPosition[] path = _ambientWalkGrid != null
                    ? _ambientWalkGrid.FindPath(ground.x, ground.y, target.WorldX, target.WorldY)
                    : null;
                if (path == null)
                {
                    state.Cycle++;
                    state.IdleRemaining = CrowdWanderMath.RetrySeconds;
                    continue;
                }
                var points = new Vector3[path.Length];
                for (int p = 0; p < path.Length; p++)
                    points[p] = origin + new Vector3(path[p].X, path[p].Y, 0f);
                state.IsWalking = true;
                state.View.WalkPath(points);
                if (state.View.IsMoving)
                {
                    active++;
                }
                else
                {
                    state.IsWalking = false;
                    state.Cycle++;
                    state.IdleRemaining = CrowdWanderMath.IdleSeconds(state.Seed, state.Cycle, reduceMotion);
                }
                UpdateAmbientSorting(state, origin);
            }
        }

        private static void UpdateAmbientSorting(AmbientWanderState state, Vector3 origin)
        {
            if (state == null || state.View == null) return;
            Vector3 ground = state.View.GroundPosition;
            float gridX, gridY;
            IsometricGridMath.WorldToGrid(ground.x - origin.x, ground.y - origin.y, out gridX, out gridY);
            int cellX = (int)Math.Round(gridX);
            int cellY = (int)Math.Round(gridY);
            int order = VenueSorting.PersonOrder(
                (cellX + cellY) * IsometricGridMath.SortingOrderPerDiagonal, 1);
            if (order == state.SortingOrder) return;
            state.SortingOrder = order;
            state.View.SetSortingOrder(order);
        }

        private void ClearAmbient()
        {
            foreach (GameObject obj in _ambientViews)
            {
                if (obj == null) continue;
                // EditMode testlerinde Destroy çağrısı hata verir ve nesne yaşamaya devam eder
                // (eski ambient misafirler kalır); oyun dışında DestroyImmediate kullan.
                if (Application.isPlaying) Destroy(obj);
                else DestroyImmediate(obj);
            }
            _ambientViews.Clear();
            _ambientWalkers.Clear();
            _ambientTargetsByRoom.Clear();
        }

        // ---------------------------------------------------------------- gece

        private void BeginNightVisuals(GameState state)
        {
            _nightActive = true;
            _activeNightNumber = state.NightNumber;
            _sliceCustomersAccumulated = 0;
            _untilNextEntry = 0f;
            ClearCrowd(instant: true);
            if (!_snapshotReady) _ambientDirty = true;
            RefreshSnapshot(force: true);
            // Yerleşim gece boyunca sabit; rotaları her kare yeniden hesaplama.
            // M13-D (M13-QA-01): GridKit tek salon çiziminde personel oda içinde kalır; eski çizim aynen.
            _nightPlan = VenueCrowdPlanner.BuildPlan(_snapshot, int.MaxValue, state.NightNumber, nightOpen: true,
                confineStaffToRooms: IsGridKitDrawn(_snapshot != null ? _snapshot.Venue : null));
            SpawnStaff(_nightPlan);
            SyncBalloons(nightOpen: true);
            // FP-4: aktif masalarda masa hayatı efektleri (kart/fiş/çark/ışık/zar).
            EnsureTableLifeFx();
            if (_tableLifeFx != null) _tableLifeFx.BeginNight(BuildTableLifeSpots(_nightPlan.Slots), state.NightNumber);
        }

        private void EndNightVisuals(GameState state)
        {
            VenueCrowdPlan plan = _nightPlan;
            _nightActive = false;
            _nightPlan = null;
            if (_tableLifeFx != null) _tableLifeFx.EndNight();
            // Personel gece vardiyası biter; müşteriler kapıya kayar (ayrılış tween'i).
            ClearStaff();
            ScheduleExits(plan);
            // Az sonra yeni arıza/krupiyesiz durumu balonlara yansır.
            if (!_snapshotReady) _ambientDirty = true;
            RefreshSnapshot(force: true);
            SyncBalloons(nightOpen: false);
            _sliceCustomersAccumulated = 0;
        }

        // TECH1-ROUTE-02: eşit yollu müşteriler ortak koridorda üst üste yürümesin;
        // kapıya yakın olan önce kalkar, gerekirse sonraki kısa bir süre bekler.
        private void ScheduleExits(VenueCrowdPlan plan)
        {
            _pendingExits.Clear();
            var exiting = new List<CustomerView>(_customersByIndex.Values);
            var remaining = new float[exiting.Count];
            for (int i = 0; i < exiting.Count; i++)
            {
                int index = exiting[i] != null ? exiting[i].CustomerIndex : -1;
                remaining[i] = plan != null && index >= 0 && index < plan.Customers.Count
                    ? VenueCrowdPlanner.RouteLength(plan.Customers[index].Route) : 0f;
            }
            float[] delays = VenueCrowdPlanner.ExitDelays(remaining, CustomerWalkSpeed, VenueCrowdPlanner.ExitSpacing);
            for (int i = 0; i < exiting.Count; i++)
            {
                if (exiting[i] == null) continue;
                if (delays[i] <= 0f) exiting[i].BeginExit();
                else _pendingExits.Add(new KeyValuePair<CustomerView, float>(exiting[i], delays[i]));
            }
        }

        private void TickPendingExits(float deltaTime)
        {
            for (int i = _pendingExits.Count - 1; i >= 0; i--)
            {
                CustomerView view = _pendingExits[i].Key;
                float wait = _pendingExits[i].Value - deltaTime;
                if (view != null && wait > 0f)
                {
                    _pendingExits[i] = new KeyValuePair<CustomerView, float>(view, wait);
                    continue;
                }
                _pendingExits.RemoveAt(i);
                if (view != null) view.BeginExit();
            }
        }

        private int DesiredCustomers()
        {
            int fromSim = 0;
            if (_arrivalsSourceOverride != null)
            {
                fromSim = Math.Max(0, _arrivalsSourceOverride());
                return Math.Max(fromSim, _sliceCustomersAccumulated);
            }
            NightFlow flow = _nightController != null ? _nightController.Flow : null;
            if (flow != null && flow.Sim != null) fromSim = flow.Sim.CustomersArrived;
            return Math.Max(fromSim, _sliceCustomersAccumulated);
        }

        private CustomerView SpawnCustomer(VenueCustomerAssignment assignment)
        {
            EnsureCrowdRoot();
            var obj = new GameObject("Customer_" + assignment.CustomerIndex + "_" + assignment.SpriteKey);
            obj.transform.SetParent(_crowdRoot, false);
            obj.AddComponent<SpriteRenderer>();
            CustomerView view = obj.AddComponent<CustomerView>();
            obj.AddComponent<CrowdIdleBob>(); obj.AddComponent<CrowdWinBalloon>(); // RP-5: idle bob + oturma salınımı + kazanma balonu
            view.ArrivedAtDoor += OnCustomerArrivedAtDoor;
            Sprite sprite = ResolveSprite(assignment.SpriteKey);
            bool placeholder = sprite == null;
            if (placeholder) sprite = GetPlaceholderSprite();
            // P11C/P12 oturma pozu: eşleşen poz yoksa yürüyüş sprite'ı fallback olarak kalır.
            Sprite seatedSprite = placeholder ? null : ResolveSprite(assignment.SeatedSpriteKey);
            Color tint = placeholder ? ArchetypeTint(assignment.Archetype) : Color.white;
            view.ConfigureRoute(assignment, RoomOrigin(), sprite, tint, seatedSprite);
            return view;
        }

        private void OnCustomerArrivedAtDoor(CustomerView view)
        {
            if (view == null) return;
            _customersByIndex.Remove(view.CustomerIndex);
            Destroy(view.gameObject);
        }

        private void SpawnStaff(VenueCrowdPlan plan)
        {
            if (plan == null) return;
            EnsureCrowdRoot();
            Vector3 origin = RoomOrigin();
            for (int i = 0; i < plan.Staff.Count; i++)
            {
                VenueStaffAssignment assignment = plan.Staff[i];
                string key = string.IsNullOrEmpty(assignment.StaffId)
                    ? assignment.SpriteKey + "_" + i
                    : assignment.StaffId;
                if (_staffById.ContainsKey(key)) continue;
                var obj = new GameObject("Staff_" + assignment.RoleKind + "_" + key);
                obj.transform.SetParent(_crowdRoot, false);
                obj.AddComponent<SpriteRenderer>();
                StaffView view = obj.AddComponent<StaffView>();
                obj.AddComponent<CrowdIdleBob>(); // RP-5: personel idle bob
                Sprite sprite = ResolveSprite(assignment.SpriteKey);
                bool placeholder = sprite == null;
                if (placeholder) sprite = GetPlaceholderSprite();
                Color tint = placeholder ? StaffTint(assignment.RoleKind) : Color.white;
                Vector3 position = origin + new Vector3(assignment.WorldX, assignment.WorldY, 0f);
                bool faceLeft = assignment.OffsetX < -0.05f;
                view.Configure(assignment.StaffId, assignment.SpriteKey, sprite, tint, position, assignment.SortingOrder, faceLeft);
                _staffById[key] = view;
            }
        }

        private void SyncBalloons(bool nightOpen)
        {
            if (_snapshot == null) return;
            List<VenueSeatSlot> slots = VenueCrowdPlanner.BuildSlots(_snapshot);
            List<VenueTableStatusInfo> statuses = VenueCrowdPlanner.BuildTableStatuses(slots, nightOpen);
            var alive = new HashSet<string>();
            Vector3 origin = RoomOrigin();
            for (int i = 0; i < statuses.Count; i++)
            {
                VenueTableStatusInfo info = statuses[i];
                alive.Add(info.PlacementId);
                VenueStatusBalloonView view;
                if (!_balloonsByPlacement.TryGetValue(info.PlacementId, out view) || view == null)
                {
                    EnsureCrowdRoot();
                    var obj = new GameObject("StatusBalloon_" + info.PlacementId);
                    obj.transform.SetParent(_crowdRoot, false);
                    obj.AddComponent<SpriteRenderer>();
                    view = obj.AddComponent<VenueStatusBalloonView>();
                    _balloonsByPlacement[info.PlacementId] = view;
                }
                float clampMinX = float.NegativeInfinity;
                float clampMaxX = float.PositiveInfinity;
                if (_snapshot != null)
                {
                    VenueLayout layout = VenueLayoutDefaults.GetLayout(_snapshot.Tier);
                    clampMinX = layout.MinX;
                    clampMaxX = layout.MaxX;
                }
                view.Configure(info.PlacementId, info.Status,
                    origin + new Vector3(info.WorldX, info.WorldY, 0f), info.SortingOrder,
                    origin.x + clampMinX, origin.x + clampMaxX);
            }
            var stale = new List<string>();
            foreach (KeyValuePair<string, VenueStatusBalloonView> pair in _balloonsByPlacement)
            {
                if (!alive.Contains(pair.Key)) stale.Add(pair.Key);
            }
            for (int i = 0; i < stale.Count; i++)
            {
                VenueStatusBalloonView view = _balloonsByPlacement[stale[i]];
                _balloonsByPlacement.Remove(stale[i]);
                if (view != null) Destroy(view.gameObject);
            }
        }

        // ---------------------------------------------------------------- temizlik

        private void ClearStaff()
        {
            foreach (KeyValuePair<string, StaffView> pair in _staffById)
            {
                if (pair.Value != null) Destroy(pair.Value.gameObject);
            }
            _staffById.Clear();
        }

        private void ClearCrowd(bool instant)
        {
            _pendingExits.Clear();
            ClearStaff();
            var customers = new List<CustomerView>(_customersByIndex.Values);
            for (int i = 0; i < customers.Count; i++)
            {
                if (customers[i] == null) continue;
                customers[i].ArrivedAtDoor -= OnCustomerArrivedAtDoor;
                Destroy(customers[i].gameObject);
            }
            _customersByIndex.Clear();
            foreach (KeyValuePair<string, VenueStatusBalloonView> pair in _balloonsByPlacement)
            {
                if (pair.Value != null) Destroy(pair.Value.gameObject);
            }
            _balloonsByPlacement.Clear();
        }

        // ---------------------------------------------------------------- wiring

        /// <summary>
        /// HE-23: dünya ölçeği (VenueWorldScale) değişti; ambient misafirler yeni ölçekle yeniden
        /// kurulsun. Gece sırasında da geçerlidir (karşılaştırma kareleri gece karesidir), bu yüzden
        /// OnBuildChanged'in aksine _nightActive'e bakılmaz.
        /// </summary>
        private void OnWorldScaleChanged()
        {
            _ambientDirty = true;
        }

        private void OnBuildChanged()
        {
            _snapshotReady = false;
            if (!_nightActive)
            {
                _ambientDirty = true;
                RefreshSnapshotAndBalloons(false);
            }
        }

        private void OnSliceCompleted(NightSliceResult result)
        {
            if (result != null)
            {
                _sliceCustomersAccumulated += Math.Max(0, result.CustomersArrivedThisSlice);
                if (_tableLifeFx != null) _tableLifeFx.NotifySliceRevenue(result.GrossRevenueThisSlice);
            }
        }

        private void EnsureWiring()
        {
            ResolveAll();
            NightFlow flow = _nightController != null ? _nightController.Flow : null;
            if (flow != null && !object.ReferenceEquals(flow, _subscribedFlow))
            {
                UnsubscribeFlow();
                _subscribedFlow = flow;
                _subscribedFlow.SliceCompleted += OnSliceCompleted;
            }
        }

        private void UnsubscribeFlow()
        {
            if (_subscribedFlow != null) _subscribedFlow.SliceCompleted -= OnSliceCompleted;
            _subscribedFlow = null;
        }

        /// <summary>
        /// FP-4: gece görseli kökü altında tek TableLifeFx bileşeni oluşturur
        /// (gece başında kurulur, rapor/plan fazında EndNight ile söner).
        /// </summary>
        private void EnsureTableLifeFx()
        {
            if (_tableLifeFx != null) return;
            EnsureCrowdRoot();
            var obj = new GameObject("VenueTableLifeFx");
            obj.transform.SetParent(_crowdRoot, false);
            _tableLifeFx = obj.AddComponent<TableLifeFx>();
        }

        /// <summary>FP-4: aktif oyun masalarının dünya konumu + türü (salt veri).</summary>
        private List<TableLifeFx.TableSpot> BuildTableLifeSpots(List<VenueSeatSlot> slots)
        {
            var spots = new List<TableLifeFx.TableSpot>();
            if (slots == null) return spots;
            Vector3 origin = RoomOrigin();
            for (int i = 0; i < slots.Count; i++)
            {
                VenueSeatSlot slot = slots[i];
                if (slot == null || !slot.IsGame || !slot.IsActiveGame) continue;
                var spot = new TableLifeFx.TableSpot();
                spot.PlacementId = slot.PlacementId ?? "";
                spot.GameKind = slot.GameKind;
                spot.Position = origin + new Vector3(slot.CenterX, slot.CenterY, 0f);
                spot.SortingOrder = VenueSorting.ItemOrder(slot.FootprintSortingOrder);
                spots.Add(spot);
            }
            return spots;
        }

        private void RefreshSnapshotAndBalloons(bool nightOpen)
        {
            RefreshSnapshot(force: false);
            if (_snapshot != null) SyncBalloons(nightOpen);
        }

        private void RefreshSnapshot(bool force)
        {
            if (!force && _snapshotReady && _snapshot != null) return;
            _snapshot = null;
            _snapshotReady = false;
            if (_snapshotSourceOverride != null)
            {
                _snapshot = _snapshotSourceOverride();
                _snapshotReady = _snapshot != null;
                return;
            }
            GameState state = SessionState();
            if (state == null) return;
            ResolveAll();
            VenueInstanceState venue = _buildManager != null ? _buildManager.ActiveVenue : null;
            if (venue == null) return;
            IContentCatalog catalog = SessionCatalog();
            _snapshot = VenueSnapshotCalculator.Calculate(state, venue, catalog);
            _snapshotReady = _snapshot != null;
        }

        private void ResolveAll()
        {
            EnsureSpriteMap();
            ResolveCustomersRoot();
            ResolveManagers();
        }

        private void ResolveCustomersRoot()
        {
            if (_customersRoot == null)
            {
                GameObject root = GameObject.Find("CustomersRoot");
                _customersRoot = root != null ? root.transform : transform;
            }
        }

        private void EnsureCrowdRoot()
        {
            ResolveCustomersRoot();
            if (_crowdRoot == null)
            {
                var obj = new GameObject("VenueCrowdRoot");
                obj.transform.SetParent(_customersRoot, false);
                _crowdRoot = obj.transform;
            }
        }

        private bool IsGridKitDrawn(VenueInstanceState venue)
        {
            if (venue == null) return false;
            if (_roomRenderer == null) _roomRenderer = FindAnyObjectByType<VenueRoomRenderer>(FindObjectsInactive.Include);
            return _roomRenderer != null && _roomRenderer.IsGridKitActive(venue);
        }

        private Vector3 RoomOrigin()
        {
            ResolveCustomersRoot();
            return _customersRoot != null ? _customersRoot.position : transform.position;
        }

        private void ResolveManagers()
        {
            if (_buildManager == null)
            {
                _buildManager = GetComponent<BuildManager>();
                if (_buildManager == null)
                    _buildManager = FindAnyObjectByType<BuildManager>(FindObjectsInactive.Include);
            }
            if (_buildManager != null)
            {
                _buildManager.BuildChanged -= OnBuildChanged;
                _buildManager.BuildChanged += OnBuildChanged;
                if ((_buildManager.State == null || _buildManager.Catalog == null)
                    && GameSession.Instance != null && GameSession.Instance.State != null)
                {
                    IContentCatalog catalog = GameBootstrap.SnapshotOf(GameSession.Instance);
                    if (catalog != null) _buildManager.Initialize(GameSession.Instance.State, catalog);
                }
            }
            if (_nightController == null)
            {
                _nightController = GetComponent<NightController>();
                if (_nightController == null)
                    _nightController = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
            }
        }

        private GameState SessionState()
        {
            GameSession session = GameSession.Instance;
            return session != null ? session.State : null;
        }

        private IContentCatalog SessionCatalog()
        {
            GameSession session = GameSession.Instance;
            if (session == null || session.Catalog == null) return null;
            var content = session.Catalog as ContentCatalog;
            return content != null ? content.TakeSnapshot() : session.Catalog;
        }

        // ---------------------------------------------------------------- sprite/renk

#if UNITY_EDITOR
        // SceneBuilder seri dizileri, etkin bir denetleyicide de değiştirebilir.
        public void InvalidateCrowdSpriteCache()
        {
            _spritesByKey.Clear();
            _unresolvedSprites.Clear();
            _unresolvedReported = false;
        }
#endif

        private void EnsureSpriteMap()
        {
            if (_spritesByKey.Count > 0) return;
            AddSprites(customerSprites);
            AddSprites(staffSprites);
        }

        private void AddSprites(Sprite[] sprites)
        {
            if (sprites == null) return;
            for (int i = 0; i < sprites.Length; i++)
            {
                Sprite sprite = sprites[i];
                if (sprite != null && !string.IsNullOrEmpty(sprite.name))
                {
                    _spritesByKey[sprite.name.ToLowerInvariant()] = sprite;
                }
            }
        }

        /// <summary>
        /// Kalabalık sprite anahtarını bağlı dizilerden çözer: tam eşleşme →
        /// aynı rolün _01 varyantı → poz anahtarının rol tabanı; hiçbiri yoksa
        /// null (çağıran yer tutucu/yürüyüş pozu kullanır). Headless/test kancası.
        /// </summary>
        public Sprite ResolveCrowdSprite(string spriteKey)
        {
            return ResolveSprite(spriteKey);
        }

        /// <summary>
        /// VEN-V-01: P11C/P12 poz anahtarının rol taban sprite anahtarı (son çare
        /// yedeği). chr_staff_pNN_&lt;rol&gt;_&lt;poz&gt;_NN → chr_staff_&lt;rol&gt;_01;
        /// ayakta misafir pozu chr_guest_* → yerel müdavim sprite'ı. Oturma
        /// pozları (seated/sit) ve diğer anahtarlar null döner: CustomerView
        /// oturma pozu yoksa yürüyüş sprite'ını korur.
        /// </summary>
        public static string RoleBaseSpriteKey(string spriteKey)
        {
            if (string.IsNullOrEmpty(spriteKey)) return null;
            string key = spriteKey.ToLowerInvariant();
            if (key.Contains("_seated") || key.Contains("_sit_")) return null;
            const string posedStaffPrefix = "chr_staff_p";
            if (key.StartsWith(posedStaffPrefix, StringComparison.Ordinal))
            {
                int roleStart = key.IndexOf('_', posedStaffPrefix.Length);
                if (roleStart <= posedStaffPrefix.Length) return null;
                // "p11"/"p12" paket segmenti yalnız rakam olmalı (chr_staff_performer_01 poz değildir).
                for (int i = posedStaffPrefix.Length; i < roleStart; i++)
                {
                    if (!char.IsDigit(key[i])) return null;
                }
                int roleEnd = key.IndexOf('_', roleStart + 1);
                if (roleEnd <= roleStart + 1) return null;
                return "chr_staff_" + key.Substring(roleStart + 1, roleEnd - roleStart - 1) + "_01";
            }
            if (key.StartsWith("chr_guest_", StringComparison.Ordinal))
            {
                return VenueCrowdPlanner.SpriteKeyForArchetype(CustomerArchetypeKind.LocalRegular);
            }
            return null;
        }

        private Sprite ResolveSprite(string spriteKey)
        {
            if (string.IsNullOrEmpty(spriteKey)) return null;
            EnsureSpriteMap();
            string key = spriteKey.ToLowerInvariant();
            Sprite sprite;
            if (_spritesByKey.TryGetValue(key, out sprite)) return sprite;
            // Varyant dosyası eksikse aynı rolün 01 varyantına düş (renkli yer tutucu yerine gerçek sprite).
            if (key.Length > 3 && key[key.Length - 3] == '_' && key[key.Length - 2] == '0'
                && key[key.Length - 1] >= '1' && key[key.Length - 1] <= '9')
            {
                string baseKey = key.Substring(0, key.Length - 1) + "1";
                if (_spritesByKey.TryGetValue(baseKey, out sprite))
                {
                    NoteUnresolvedSprite(key, baseKey);
                    return sprite;
                }
            }
            // VEN-V-01: poz anahtarı bağlı değilse rolün taban sprite'ına düş.
            string roleBaseKey = RoleBaseSpriteKey(key);
            if (roleBaseKey != null && _spritesByKey.TryGetValue(roleBaseKey, out sprite))
            {
                NoteUnresolvedSprite(key, roleBaseKey);
                return sprite;
            }
            NoteUnresolvedSprite(key, null);
            return null;
        }

        private void NoteUnresolvedSprite(string key, string fallbackKey)
        {
            if (!_unresolvedSprites.ContainsKey(key)) _unresolvedSprites[key] = fallbackKey;
        }

        // VEN-V-01: Editor'de her bağlama için tek uyarı (aynı karedeki tüm eksikler).
        private void ReportUnresolvedSpritesOnce()
        {
#if UNITY_EDITOR
            if (_unresolvedReported || _unresolvedSprites.Count == 0) return;
            _unresolvedReported = true;
            var parts = new List<string>(_unresolvedSprites.Count);
            foreach (KeyValuePair<string, string> pair in _unresolvedSprites)
            {
                parts.Add(pair.Key + " -> " + (pair.Value ?? "yedek yok (yer tutucu / yürüyüş pozu)"));
            }
            Debug.LogWarning("[VenueCrowd] " + _unresolvedSprites.Count
                + " kalabalık sprite anahtarı VenueCrowdController dizilerinde bağlı değil (VEN-V-01): "
                + string.Join(", ", parts)
                + ". Art/Generated'da sprite'ı olduğunu doğrulayın; sahne için"
                + " 'House Edge/Build/Refresh Venue Crowd Sprites'.", this);
#endif
        }

        private static Sprite GetPlaceholderSprite()
        {
            if (_placeholderSprite != null) return _placeholderSprite;
            var texture = new Texture2D(16, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 16; x++)
                    texture.SetPixel(x, y, Color.white);
            texture.Apply();
            _placeholderSprite = Sprite.Create(texture, new Rect(0, 0, 16, 32), new Vector2(0.5f, 0.5f), 32f);
            return _placeholderSprite;
        }

        private static Color ArchetypeTint(CustomerArchetypeKind archetype)
        {
            switch (archetype)
            {
                case CustomerArchetypeKind.Tourist: return new Color(0.35f, 0.75f, 0.7f, 1f);
                case CustomerArchetypeKind.Gambler: return new Color(0.62f, 0.4f, 0.85f, 1f);
                case CustomerArchetypeKind.Cheat: return new Color(0.8f, 0.3f, 0.28f, 1f);
                case CustomerArchetypeKind.UndercoverCop: return new Color(0.45f, 0.55f, 0.8f, 1f);
                case CustomerArchetypeKind.Whale: return new Color(0.95f, 0.8f, 0.3f, 1f);
                default: return new Color(0.72f, 0.55f, 0.35f, 1f);
            }
        }

        private static Color StaffTint(StaffRoleKind roleKind)
        {
            switch (roleKind)
            {
                case StaffRoleKind.Bartender: return new Color(0.35f, 0.6f, 0.8f, 1f);
                case StaffRoleKind.Waiter: return new Color(0.85f, 0.75f, 0.45f, 1f);
                default: return new Color(0.3f, 0.35f, 0.55f, 1f);
            }
        }
    }
}
