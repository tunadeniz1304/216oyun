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
    /// Sprite'lar SceneBuilder tarafından doldurulur; yoksa renkli yer tutucu.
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
        private readonly Dictionary<int, CustomerView> _customersByIndex = new Dictionary<int, CustomerView>();
        private readonly Dictionary<string, StaffView> _staffById = new Dictionary<string, StaffView>();
        private readonly Dictionary<string, VenueStatusBalloonView> _balloonsByPlacement = new Dictionary<string, VenueStatusBalloonView>();
        // RP-1: dekoratif (ekonomiden bağımsız) kalabalık — ayrı sözlük, gece
        // temizliğinden etkilenmez.
        private readonly Dictionary<string, GameObject> _ambientViews = new Dictionary<string, GameObject>();
        // FP-1b: ambient misafir gezinme durumu (personel sabit kalır).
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
        private bool _ambientDirty = true;
        private int _lastAmbientCount = -1;
        private VenueTier _lastAmbientTier = VenueTier.Street;
        private int _lastAmbientNight = -1;

        private VenueNightSnapshot _snapshot;
        private bool _snapshotReady;
        private bool _nightActive;
        private int _activeNightNumber;
        private int _sliceCustomersAccumulated;
        private int _nightNumber;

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
            RefreshSnapshotAndBalloons(false);
            _ambientDirty = true;
        }

        private void Start()
        {
            ResolveAll();
            EnsureWiring();
            RefreshSnapshotAndBalloons(false);
            _ambientDirty = true;
        }

        private void OnDisable()
        {
            if (_buildManager != null) _buildManager.BuildChanged -= OnBuildChanged;
            if (_tableLifeFx != null) _tableLifeFx.EndNight();
            UnsubscribeFlow();
        }

        private void OnDestroy()
        {
            ClearCrowd(instant: true);
            ClearAmbient();
            if (_crowdRoot != null) Destroy(_crowdRoot.gameObject);
        }

        private void Update()
        {
            EnsureWiring();
            GameState state = SessionState();
            if (state == null) return;
            TickNight(state);
            // RP-1: Plan ve Open fazlarında dekoratif kalabalık her zaman
            // görünür; gerçek müşteri/personel arttıkça toplam hedefe tamamlar.
            SyncAmbient(state);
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
        }

        /// <summary>Update'in gece yaşam döngüsü adımını verilen durumla bir kez işletir (headless/test).</summary>
        public void TickNightLifecycle(GameState state)
        {
            if (state == null) return;
            TickNight(state);
        }

        private void TickNight(GameState state)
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

            // DecisionEvent'te sim duraklar: yeni varış eklenmez, mevcut kalabalık
            // ve personel yerinde kalır (kendi idle/yürüyüş tween'leri sürer).
            if (_nightActive && state.CurrentPhase == NightPhase.Open)
            {
                int desired = DesiredCustomers();
                SyncCustomers(desired, state);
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
            VenueTier tier = ResolveAmbientTier(state);
            int night = state != null ? state.NightNumber : 1;
            int realCustomers = _customersByIndex.Count;
            int realStaff = _staffById.Count;
            int count = VenueCrowdPlanner.AmbientCountFor(tier, realCustomers, realStaff);
            if (!_ambientDirty && count == _lastAmbientCount && tier == _lastAmbientTier && night == _lastAmbientNight)
            {
                return;
            }
            _ambientDirty = false;
            _lastAmbientCount = count;
            _lastAmbientTier = tier;
            _lastAmbientNight = night;
            RebuildAmbient(tier, night, count);
        }

        private void RebuildAmbient(VenueTier tier, int nightNumber, int count)
        {
            ClearAmbient();
            if (count <= 0) return;
            EnsureCrowdRoot();
            Vector3 origin = RoomOrigin();
            List<VenueAmbientAssignment> assignments =
                VenueCrowdPlanner.BuildAmbientAssignments(_snapshot, tier, nightNumber, count);
            BuildAmbientWanderTargets(tier);
            for (int i = 0; i < assignments.Count; i++)
            {
                VenueAmbientAssignment a = assignments[i];
                if (a == null) continue;
                var obj = new GameObject("Ambient_" + a.Key + "_" + a.SpriteKey);
                obj.transform.SetParent(_crowdRoot, false);
                obj.AddComponent<SpriteRenderer>();
                Sprite sprite = ResolveSprite(a.SpriteKey);
                bool placeholder = sprite == null;
                if (placeholder) sprite = GetPlaceholderSprite();
                Vector3 pos = origin + new Vector3(a.WorldX, a.WorldY, 0f);
                if (a.IsStaff)
                {
                    StaffView view = obj.AddComponent<StaffView>();
                    Color tint = placeholder ? StaffTint(a.RoleKind) : Color.white;
                    view.Configure(a.Key, a.SpriteKey, sprite, tint, pos, a.SortingOrder, a.FaceLeft);
                    // FP-1b: ambient personel de idle bob alır (FP-1 kuralı: Reduce Motion'da söner).
                    obj.AddComponent<CrowdIdleBob>();
                }
                else
                {
                    CustomerView view = obj.AddComponent<CustomerView>();
                    Color tint = placeholder ? new Color(0.72f, 0.55f, 0.35f, 1f) : Color.white;
                    view.Configure(100000 + i, a.SpriteKey, sprite, tint, pos, pos, a.SortingOrder);
                    view.SetFacing(a.FaceLeft);
                    // FP-1b: ambient misafirler ayakta idle bob alır; gezinme döngüsü WalkTo ile sürer.
                    obj.AddComponent<CrowdIdleBob>();
                    AddAmbientWanderer(view, a, nightNumber, tier);
                }
                _ambientViews[a.Key] = obj;
            }
        }

        private void BuildAmbientWanderTargets(VenueTier tier)
        {
            _ambientTargetsByRoom.Clear();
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

        private void AddAmbientWanderer(CustomerView view, VenueAmbientAssignment assignment, int nightNumber, VenueTier tier)
        {
            if (view == null || assignment == null) return;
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
            _ambientWalkers.Add(state);
        }

        private void TickAmbientWander(float deltaTime)
        {
            int count = _ambientWalkers.Count;
            if (count == 0) return;
            bool reduceMotion = A11ySettings.ReduceMotion;
            int active = 0;
            for (int i = 0; i < count; i++)
            {
                AmbientWanderState state = _ambientWalkers[i];
                if (state != null && state.View != null && state.IsWalking) active++;
            }
            int maxWalkers = CrowdWanderMath.MaxWalkers(count);
            Vector3 origin = RoomOrigin();
            for (int i = 0; i < count; i++)
            {
                AmbientWanderState state = _ambientWalkers[i];
                if (state == null || state.View == null) continue;
                if (state.IsWalking)
                {
                    if (!state.View.IsMoving)
                    {
                        state.IsWalking = false;
                        if (active > 0) active--;
                        state.Cycle++;
                        state.IdleRemaining = CrowdWanderMath.IdleSeconds(state.Seed, state.Cycle, reduceMotion);
                    }
                    else
                    {
                        UpdateAmbientSorting(state, origin);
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
                Vector3 world = origin + new Vector3(target.WorldX, target.WorldY, 0f);
                state.TargetIndex = targetIndex;
                state.IsWalking = true;
                state.View.WalkTo(world);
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
            foreach (KeyValuePair<string, GameObject> pair in _ambientViews)
            {
                if (pair.Value != null) Destroy(pair.Value);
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
            _nightNumber = state.NightNumber;
            ClearCrowd(instant: true);
            RefreshSnapshot(force: true);
            VenueCrowdPlan plan = VenueCrowdPlanner.BuildPlan(_snapshot, 0, _nightNumber, nightOpen: true);
            SpawnStaff(plan);
            SyncBalloons(nightOpen: true);
            // FP-4: aktif masalarda masa hayatı efektleri (kart/fiş/çark/ışık/zar).
            EnsureTableLifeFx();
            if (_tableLifeFx != null) _tableLifeFx.BeginNight(BuildTableLifeSpots(plan.Slots), _nightNumber);
            int desired = DesiredCustomers();
            if (desired > 0) SyncCustomers(desired, state);
        }

        private void EndNightVisuals(GameState state)
        {
            _nightActive = false;
            if (_tableLifeFx != null) _tableLifeFx.EndNight();
            // Personel gece vardiyası biter; müşteriler kapıya kayar (ayrılış tween'i).
            ClearStaff();
            var exiting = new List<CustomerView>(_customersByIndex.Values);
            for (int i = 0; i < exiting.Count; i++)
            {
                if (exiting[i] != null) exiting[i].BeginExit();
            }
            // Az sonra yeni arıza/krupiyesiz durumu balonlara yansır.
            RefreshSnapshot(force: true);
            SyncBalloons(nightOpen: false);
            _sliceCustomersAccumulated = 0;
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

        private void SyncCustomers(int desired, GameState state)
        {
            if (state != null) _nightNumber = state.NightNumber;
            VenueCrowdPlan plan = VenueCrowdPlanner.BuildPlan(_snapshot, desired, _nightNumber, nightOpen: true);
            for (int i = 0; i < plan.Customers.Count; i++)
            {
                VenueCustomerAssignment assignment = plan.Customers[i];
                if (_customersByIndex.ContainsKey(assignment.CustomerIndex)) continue;
                CustomerView view = SpawnCustomer(assignment);
                if (view != null) _customersByIndex[assignment.CustomerIndex] = view;
            }
            PruneArrivedCustomers();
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
            Vector3 origin = RoomOrigin();
            VenueTier doorTier = _snapshot != null ? VenueLayoutDefaults.NormalizeTier(_snapshot.Tier) : VenueTier.Tier1;
            IsoWorldPosition doorPoint = VenueCrowdPlanner.DoorPositionFor(doorTier);
            Vector3 door = origin + new Vector3(doorPoint.X, doorPoint.Y, 0f);
            Vector3 seat = origin + new Vector3(assignment.SeatWorldX, assignment.SeatWorldY, 0f);
            view.Configure(assignment.CustomerIndex, assignment.SpriteKey, sprite, tint, door, seat, assignment.SortingOrder,
                seatedSprite, assignment.SeatedSpriteKey);
            return view;
        }

        private void OnCustomerArrivedAtDoor(CustomerView view)
        {
            if (view == null) return;
            _customersByIndex.Remove(view.CustomerIndex);
            Destroy(view.gameObject);
        }

        private void PruneArrivedCustomers()
        {
            var arrived = new List<int>();
            foreach (KeyValuePair<int, CustomerView> pair in _customersByIndex)
            {
                if (pair.Value != null && pair.Value.HasArrivedAtDoor) arrived.Add(pair.Key);
            }
            for (int i = 0; i < arrived.Count; i++)
            {
                CustomerView view;
                if (_customersByIndex.TryGetValue(arrived[i], out view))
                {
                    _customersByIndex.Remove(arrived[i]);
                    if (view != null) Destroy(view.gameObject);
                }
            }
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

        private void OnBuildChanged()
        {
            _snapshotReady = false;
            _ambientDirty = true;
            if (!_nightActive)
            {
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

        private Sprite ResolveSprite(string spriteKey)
        {
            if (string.IsNullOrEmpty(spriteKey)) return null;
            EnsureSpriteMap();
            Sprite sprite;
            if (_spritesByKey.TryGetValue(spriteKey.ToLowerInvariant(), out sprite)) return sprite;
            // Varyant dosyası eksikse aynı rolün 01 varyantına düş (renkli yer tutucu yerine gerçek sprite).
            string key = spriteKey.ToLowerInvariant();
            if (key.Length > 3 && key[key.Length - 3] == '_' && key[key.Length - 2] == '0'
                && key[key.Length - 1] >= '1' && key[key.Length - 1] <= '9')
            {
                string baseKey = key.Substring(0, key.Length - 1) + "1";
                if (_spritesByKey.TryGetValue(baseKey, out sprite)) return sprite;
            }
            return null;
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
