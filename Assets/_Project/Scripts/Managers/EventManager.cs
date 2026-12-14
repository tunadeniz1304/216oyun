using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.Managers
{
    // EventManager iskeleti (§6.1, §9 WP6): anlik ikon yasam dongusu, gercek
    // zamanli tick ile zar, ihmal tirmanmasi ve karar karti kuyrugu.
    // Hesap saf EventsSelector/EventsLifecycle'tedir; burasi zamanlama ve
    // olay yayinidir. GameSession (WP1) gelince Configure ile baglanir.
    //
    // Surme modeli: AutoDriveFromUpdate acikken Update() yalnizca Open
    // fazinda TickOpen cagirir. NightController geldiginde AutoDrive'i kapatip
    // TickOpen(delta, paused)/OnSlice(sim) cagirmasi beklenir (hiz/duraklatma
    // NightController'a ait, D-08). Duraklatmada tirmanma sayaclari donar.
    public class EventManager : MonoBehaviour
    {
        public List<EventCard> EventCards = new List<EventCard>();
        public MonoBehaviour CatalogBehaviour;

        [Tooltip("Dalga 2a: gece basina 0-2 rastgele karar olayi (tier >= 1 mekanda, ilk 2 mekan gecesi muaf). Kapaliyken tirmanma kartlari yine dogar.")]
        public bool DecisionEventsEnabled = true;
        public int CurrentWave = 2;
        public float InstantRollChance = EventsSelector.DefaultInstantRollChance;
        [Tooltip("Gercek zamanli zar araligi (saniye); gece dilimi suresine gore ayarlanir.")]
        public float RollIntervalSeconds = 15f;
        public bool AutoDriveFromUpdate = true;

        public event Action<EventInstanceState> InstantSpawned;
        public event Action<EventInstanceState> InstantResolved;
        public event Action<EventsTickResult> InstantEscalated;
        public event Action<ExtendedEventDefinitionData> DecisionRequested;
        public event Action<EventsResolutionResult> ResolutionApplied;

        private GameState _state = null;
        private IContentCatalog _catalog = null;
        private IGameRandom _rng = null;
        private readonly EventsEffectApplier _applier = new EventsEffectApplier();
        private readonly EventsSelector _selector = new EventsSelector();
        private readonly List<ExtendedEventDefinitionData> _definitions = new List<ExtendedEventDefinitionData>();
        private readonly Dictionary<string, ExtendedEventDefinitionData> _byId = new Dictionary<string, ExtendedEventDefinitionData>();
        private readonly List<string> _shownDecisionTonight = new List<string>();
        private readonly Queue<string> _pendingDecisionQueue = new Queue<string>();
        private readonly DecisionNightScheduler _decisionScheduler = new DecisionNightScheduler();
        private float _rollTimer = 0f;
        private float _openElapsed = 0f;
        private bool _warnedMissingDependencies = false;

        public IReadOnlyList<ExtendedEventDefinitionData> Definitions
        {
            get { return _definitions; }
        }

        public GameState State
        {
            get { return _state; }
        }

        /// <summary>Bu gece için planlanmış, henüz açılmamış karar kartları.</summary>
        public IReadOnlyList<ScheduledDecisionCard> PlannedDecisionsTonight
        {
            get { return _decisionScheduler.Planned; }
        }

        public int QueuedDecisionCount
        {
            get { return _pendingDecisionQueue.Count; }
        }

        public bool HasPendingDecision
        {
            get { return _state != null && !string.IsNullOrEmpty(_state.PendingDecisionEventId); }
        }

        public void Configure(GameState state, IContentCatalog catalog, IGameRandom rng)
        {
            _state = state;
            _catalog = catalog;
            _rng = rng;
            _warnedMissingDependencies = false;
            RebuildDefinitions();
        }

        private void Awake()
        {
            if (_catalog == null && CatalogBehaviour is IContentCatalog)
            {
                _catalog = CatalogBehaviour as IContentCatalog;
            }
            RebuildDefinitions();
        }

        private void RebuildDefinitions()
        {
            _definitions.Clear();
            _byId.Clear();
            if (EventCards != null)
            {
                for (int i = 0; i < EventCards.Count; i++)
                {
                    EventCard card = EventCards[i];
                    if (card == null)
                    {
                        continue;
                    }
                    ExtendedEventDefinitionData ext = card.ToExtData();
                    _definitions.Add(ext);
                    _byId[ext.Id] = ext;
                    _selector.Register(ext);
                }
            }
            SyncSelectorSettings();
        }

        private void SyncSelectorSettings()
        {
            _selector.DecisionEventsEnabled = DecisionEventsEnabled;
            // Dalga 2a: karar olayları dalga 2 içeriktir; kayıt dalgası daha
            // küçükken bile Wave 2 havuzu açılır (GameState.CurrentWave ileride
            // 3+ olursa o esas alınır).
            int wave = CurrentWave;
            if (_state != null)
            {
                wave = Math.Max(wave, _state.CurrentWave);
            }
            _selector.CurrentWave = wave;
            _selector.InstantRollChance = InstantRollChance;
        }

        public ExtendedEventDefinitionData GetDefinition(string eventId)
        {
            ExtendedEventDefinitionData definition;
            return eventId != null && _byId.TryGetValue(eventId, out definition) ? definition : null;
        }

        public void BeginNight()
        {
            _shownDecisionTonight.Clear();
            _pendingDecisionQueue.Clear();
            _decisionScheduler.Clear();
            _rollTimer = 0f;
            _openElapsed = 0f;
            if (_state != null && _state.TonightPlan != null)
            {
                if (_state.TonightPlan.DecisionResolutionsTonight == null)
                {
                    _state.TonightPlan.DecisionResolutionsTonight = new List<DecisionResolutionState>();
                }
                else
                {
                    _state.TonightPlan.DecisionResolutionsTonight.Clear();
                }
            }
            // Dalga 2a: bu gecenin 0-2 karar kartını planla; TickOpen açılış
            // aralıkları doldukça geceyi durdurup kartı gösterir.
            RequestDecisionsForTonight();
            CollectNightEscalations();
        }

        public void OnNightEnded()
        {
            if (_state == null)
            {
                return;
            }
            List<EventInstanceState> active = new List<EventInstanceState>(_state.ActiveInstantEvents);
            for (int i = 0; i < active.Count; i++)
            {
                EventInstanceState instance = active[i];
                if (instance == null || instance.IsResolved)
                {
                    continue;
                }
                ExtendedEventDefinitionData definition = GetDefinition(instance.EventDefinitionId);
                if (definition == null)
                {
                    continue;
                }
                // Gece sonu: saniyeli tirmanma beklemeden ihmal uygulanir
                // (gece bazli tirmanmalar asagida ayri toplanir).
                EventsResolutionResult result = EventsLifecycle.ResolveIgnored(instance, definition, _state, _applier, _catalog);
                RaiseResolution(result);
                RaiseResolved(instance);
            }
            _decisionScheduler.Clear();
            CollectNightEscalations();
        }

        private void CollectNightEscalations()
        {
            if (_state == null)
            {
                return;
            }
            List<EventInstanceState> spawned = EventsLifecycle.CollectNightEscalations(_state, _definitions, _catalog);
            for (int i = 0; i < spawned.Count; i++)
            {
                HandleSpawnedInstance(spawned[i]);
            }
        }

        private void Update()
        {
            if (!AutoDriveFromUpdate)
            {
                return;
            }
            TickOpen(Time.deltaTime, false);
        }

        public void TickOpen(float deltaSeconds, bool isPaused)
        {
            if (_state == null || _state.CurrentPhase != NightPhase.Open)
            {
                return;
            }
            if (!EnsureDependencies())
            {
                return;
            }
            if (isPaused || deltaSeconds <= 0f)
            {
                return;
            }

            _openElapsed += deltaSeconds;
            _rollTimer += deltaSeconds;
            TickEscalations(deltaSeconds);

            float interval = Mathf.Max(0.01f, RollIntervalSeconds);
            if (_rollTimer >= interval)
            {
                _rollTimer %= interval;
                RollInstantNow(null);
            }
            TickDecisionSchedule(interval);
        }

        // Planlanan karar kartlarının açılış aralığı dolduysa kartı doğurur;
        // DecisionRequested ile kart açılır ve NightFlow geceyi durdurur.
        // Kart doluysa kuyruğa girer (HandleSpawnedInstance) ve seçim sonrası
        // ShowNextQueuedDecision ile gösterilir.
        private void TickDecisionSchedule(float intervalSeconds)
        {
            if (_state == null || _decisionScheduler.RemainingCount == 0)
            {
                return;
            }
            int completedIntervals = Mathf.FloorToInt(_openElapsed / Mathf.Max(0.01f, intervalSeconds));
            ExtendedEventDefinitionData due;
            while (_decisionScheduler.TryTakeDue(completedIntervals, out due))
            {
                EventInstanceState spawned = EventsLifecycle.SpawnDecision(due, _state);
                HandleSpawnedInstance(spawned);
            }
        }

        // NightController dilim basinda cagirabilir; Update surusunden farki
        // sim baglamindan kapali kapasite/alkol kosullarinin turetilmesidir.
        public IReadOnlyList<EventInstanceState> OnSlice(NightSimulationState sim)
        {
            List<EventInstanceState> spawned = new List<EventInstanceState>();
            if (_state == null || !EnsureDependencies())
            {
                return spawned;
            }
            SyncSelectorSettings();
            IReadOnlyList<ExtendedEventDefinitionData> picks =
                _selector.RollInstantEvents(_state, sim, _definitions, _catalog, _rng, null);
            for (int i = 0; i < picks.Count; i++)
            {
                EventInstanceState instance = SpawnInstant(picks[i]);
                if (instance != null)
                {
                    spawned.Add(instance);
                }
            }
            return spawned;
        }

        public IReadOnlyList<EventInstanceState> RollInstantNow(NightSimulationState sim)
        {
            return OnSlice(sim);
        }

        private void TickEscalations(float deltaSeconds)
        {
            List<EventInstanceState> active = new List<EventInstanceState>(_state.ActiveInstantEvents);
            for (int i = 0; i < active.Count; i++)
            {
                EventInstanceState instance = active[i];
                if (instance == null || instance.IsResolved || instance.SecondsToEscalate < 0f)
                {
                    continue;
                }
                ExtendedEventDefinitionData definition = GetDefinition(instance.EventDefinitionId);
                if (definition == null)
                {
                    continue;
                }
                ExtendedEventDefinitionData target = GetDefinition(definition.EscalatesToEventId);
                EventsTickResult tick = EventsLifecycle.Tick(instance, definition, target, _state, _applier, _catalog, deltaSeconds);
                if (tick.Resolution != null)
                {
                    RaiseResolution(tick.Resolution);
                    RaiseResolved(instance);
                }
                if (tick.Outcome != EventsTickOutcome.None && tick.SpawnedInstance != null)
                {
                    RaiseEscalated(tick);
                    HandleSpawnedInstance(tick.SpawnedInstance);
                }
            }
        }

        private EventInstanceState SpawnInstant(ExtendedEventDefinitionData definition)
        {
            if (definition == null || _state == null)
            {
                return null;
            }
            string targetPlacementId = FindTargetPlacementId(definition);
            int sliceIndex = Mathf.FloorToInt(_openElapsed / Mathf.Max(0.01f, RollIntervalSeconds));
            EventInstanceState instance = EventsLifecycle.CreateInstance(
                definition, _state, sliceIndex, targetPlacementId, "", "");
            HandleSpawnedInstance(instance, false);
            return instance;
        }

        private void HandleSpawnedInstance(EventInstanceState instance)
        {
            HandleSpawnedInstance(instance, true);
        }

        private void HandleSpawnedInstance(EventInstanceState instance, bool alreadySpawnedByLifecycle)
        {
            if (instance == null)
            {
                return;
            }
            ExtendedEventDefinitionData definition = GetDefinition(instance.EventDefinitionId);
            if (definition == null)
            {
                return;
            }

            if (definition.Kind == EventKind.Decision)
            {
                if (_state.PendingDecisionEventId == definition.Id &&
                    _state.PendingDecisionEventInstanceId == instance.InstanceId)
                {
                    if (!_shownDecisionTonight.Contains(definition.Id))
                    {
                        _shownDecisionTonight.Add(definition.Id);
                    }
                    RaiseDecisionRequested(definition);
                }
                else if (!_pendingDecisionQueue.Contains(definition.Id))
                {
                    _pendingDecisionQueue.Enqueue(definition.Id);
                }
                return;
            }

            bool autoResolved = EventsLifecycle.TryAutoResolve(instance, definition, _state, _applier, _catalog);
            if (autoResolved)
            {
                RaiseResolved(instance);
            }
            else
            {
                RaiseSpawned(instance);
            }
        }

        public EventsResolutionResult ResolveInstantAction(string instanceId)
        {
            return ResolveInstantAction(instanceId, 0, false);
        }

        public EventsResolutionResult ResolveInstantAction(string instanceId, int jackpotPayoutAmount)
        {
            return ResolveInstantAction(instanceId, jackpotPayoutAmount, jackpotPayoutAmount > 0);
        }

        public EventsResolutionResult ResolveInstantAction(string instanceId, int jackpotPayoutAmount, bool hasJackpotPayoutAmount)
        {
            EventInstanceState instance = FindActiveInstance(instanceId);
            EventsResolutionResult result = new EventsResolutionResult();
            result.ReasonCode = "instance_not_found";
            if (instance == null || _state == null)
            {
                return result;
            }
            ExtendedEventDefinitionData definition = GetDefinition(instance.EventDefinitionId);
            if (definition == null)
            {
                result.ReasonCode = "definition_not_found";
                return result;
            }

            result = EventsLifecycle.ResolveAction(
                instance, definition, _state, _applier, _catalog, jackpotPayoutAmount, hasJackpotPayoutAmount);
            RaiseResolution(result);
            RaiseResolved(instance);
            if (result.ShouldEscalateImmediate)
            {
                EscalateNow(result.EscalationTargetId, instance);
            }
            return result;
        }

        public EventsResolutionResult IgnoreInstant(string instanceId)
        {
            EventInstanceState instance = FindActiveInstance(instanceId);
            EventsResolutionResult result = new EventsResolutionResult();
            result.ReasonCode = "instance_not_found";
            if (instance == null || _state == null)
            {
                return result;
            }
            ExtendedEventDefinitionData definition = GetDefinition(instance.EventDefinitionId);
            if (definition == null)
            {
                result.ReasonCode = "definition_not_found";
                return result;
            }
            result = EventsLifecycle.ResolveIgnored(instance, definition, _state, _applier, _catalog);
            RaiseResolution(result);
            RaiseResolved(instance);
            return result;
        }

        private void EscalateNow(string targetEventId, EventInstanceState sourceInstance)
        {
            ExtendedEventDefinitionData target = GetDefinition(targetEventId);
            if (target == null || _state == null)
            {
                return;
            }
            EventInstanceState spawned = target.Kind == EventKind.Instant
                ? EventsLifecycle.CreateInstance(target, _state, sourceInstance != null ? sourceInstance.SpawnedSliceIndex : 0,
                    sourceInstance != null ? sourceInstance.TargetPlacementId : "",
                    sourceInstance != null ? sourceInstance.TargetStaffId : "",
                    sourceInstance != null ? sourceInstance.TargetRoomInstanceId : "")
                : EventsLifecycle.SpawnDecision(target, _state);
            HandleSpawnedInstance(spawned);
        }

        /// <summary>
        /// Bu gecenin 0-2 karar kartını seçip açılış aralıklarına planlar
        /// (Dalga 2a). Kartlar hemen doğmaz; TickOpen aralıkları doldukça
        /// SpawnDecision + DecisionRequested ile açılır. Tier &lt; 1'de ve
        /// ilk 2 mekân gecesinde (onboarding) hiç planlanmaz, RNG tüketilmez.
        /// Dönüş değeri planlanan kartlardır (BeginNight bunu çağırır).
        /// </summary>
        public IReadOnlyList<ExtendedEventDefinitionData> RequestDecisionsForTonight()
        {
            List<ExtendedEventDefinitionData> result = new List<ExtendedEventDefinitionData>();
            if (_state == null || !EnsureDependencies())
            {
                return result;
            }
            if (!DecisionEventsEnabled || !DecisionNightScheduler.CanScheduleTonight(_state))
            {
                return result;
            }
            SyncSelectorSettings();
            IReadOnlyList<ExtendedEventDefinitionData> picks = _selector.RollDecisionEvents(
                _state, _definitions, _catalog, _rng, _shownDecisionTonight);
            _decisionScheduler.PlanTonight(picks);
            for (int i = 0; i < picks.Count; i++)
            {
                if (picks[i] != null)
                {
                    result.Add(picks[i]);
                }
            }
            return result;
        }

        public EventsResolutionResult ResolvePendingDecision(string choiceId)
        {
            EventsResolutionResult result = new EventsResolutionResult();
            result.ReasonCode = "no_pending_decision";
            if (_state == null || string.IsNullOrEmpty(_state.PendingDecisionEventId))
            {
                return result;
            }
            ExtendedEventDefinitionData definition = GetDefinition(_state.PendingDecisionEventId);
            if (definition == null)
            {
                _state.PendingDecisionEventId = "";
                _state.PendingDecisionEventInstanceId = "";
                result.ReasonCode = "definition_not_found";
                return result;
            }

            result = EventsLifecycle.ResolveChoiceById(definition, choiceId, _state, _applier, _catalog);
            if (!result.Success)
            {
                return result;
            }

            // Seçilen sonuç gece raporuna veri olarak işlenir (satırı HC basar).
            DecisionNightScheduler.RecordResolution(
                _state, definition, EventsLifecycle.FindChoice(definition, choiceId));
            _state.PendingDecisionEventId = "";
            _state.PendingDecisionEventInstanceId = "";
            RaiseResolution(result);
            // Kuyruktaki sıradaki kart burada ATILMAZ: kart önce outcomeTextEn'i
            // gösterir, Continue ile kapanınca ShowNextQueuedDecision çağırır.
            return result;
        }

        /// <summary>Kart outcome ekranından devam edince kuyruktaki sıradaki kararı gösterir.</summary>
        public void ShowNextQueuedDecision()
        {
            if (_state == null || !string.IsNullOrEmpty(_state.PendingDecisionEventId))
            {
                return;
            }
            while (_pendingDecisionQueue.Count > 0)
            {
                string nextId = _pendingDecisionQueue.Dequeue();
                ExtendedEventDefinitionData definition = GetDefinition(nextId);
                if (definition == null)
                {
                    continue;
                }
                EventInstanceState spawned = EventsLifecycle.SpawnDecision(definition, _state);
                if (spawned != null && _state.PendingDecisionEventId == definition.Id)
                {
                    if (!_shownDecisionTonight.Contains(definition.Id))
                    {
                        _shownDecisionTonight.Add(definition.Id);
                    }
                    RaiseDecisionRequested(definition);
                }
                break;
            }
        }

        private EventInstanceState FindActiveInstance(string instanceId)
        {
            if (_state == null || _state.ActiveInstantEvents == null || string.IsNullOrEmpty(instanceId))
            {
                return null;
            }
            for (int i = 0; i < _state.ActiveInstantEvents.Count; i++)
            {
                EventInstanceState instance = _state.ActiveInstantEvents[i];
                if (instance != null && instance.InstanceId == instanceId)
                {
                    return instance;
                }
            }
            return null;
        }

        private string FindTargetPlacementId(ExtendedEventDefinitionData definition)
        {
            if (_state == null || definition == null)
            {
                return "";
            }
            ItemPlacementState best = null;
            foreach (ItemPlacementState placement in EventsKeyMaps.EnumeratePlacements(_state))
            {
                bool matches = false;
                if (definition.TargetGameKind != GameKind.None && placement.GameKind == definition.TargetGameKind)
                {
                    matches = true;
                }
                if (!matches && definition.Condition != null)
                {
                    for (int i = 0; i < definition.Condition.RequiredItems.Count && !matches; i++)
                    {
                        matches = EventsKeyMaps.ItemKeyMatches(placement, definition.Condition.RequiredItems[i], _catalog);
                    }
                    for (int i = 0; i < definition.Condition.RequiredItemTypes.Count && !matches; i++)
                    {
                        matches = EventsKeyMaps.ItemTypeMatches(placement, definition.Condition.RequiredItemTypes[i], _catalog);
                    }
                }
                if (!matches)
                {
                    continue;
                }
                if (best == null || placement.Durability < best.Durability)
                {
                    best = placement;
                }
            }
            return best == null ? "" : best.PlacementId;
        }

        private bool EnsureDependencies()
        {
            if (_rng != null)
            {
                return true;
            }
            if (!_warnedMissingDependencies)
            {
                _warnedMissingDependencies = true;
                Debug.LogWarning("[EventManager] IGameRandom bagli degil; Configure(state, catalog, rng) cagrilmali (WP1/WP2 entegrasyonu).");
            }
            return false;
        }

        private void RaiseSpawned(EventInstanceState instance)
        {
            if (InstantSpawned != null) { InstantSpawned(instance); }
        }

        private void RaiseResolved(EventInstanceState instance)
        {
            if (InstantResolved != null) { InstantResolved(instance); }
        }

        private void RaiseEscalated(EventsTickResult tick)
        {
            if (InstantEscalated != null) { InstantEscalated(tick); }
        }

        private void RaiseDecisionRequested(ExtendedEventDefinitionData definition)
        {
            if (DecisionRequested != null) { DecisionRequested(definition); }
        }

        private void RaiseResolution(EventsResolutionResult result)
        {
            if (ResolutionApplied != null) { ResolutionApplied(result); }
        }
    }
}
