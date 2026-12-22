using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Anlık olay günlüğü (RP-2, R-15): sol üstte OBJECTIVES altındaki krem
    /// EVENT LOG kartı. EventManager ikon spawn ettiğinde satır çıkar
    /// (ikon 40 px + olay metni 18 px + kalan süre); V59: satıra veya dünya
    /// pinine tıklama, olayı hemen çözmeden önce başlık/açıklama/seçenek/etki
    /// içeren olay kartını açar; olay karttaki eylem onaylanınca çözülür ve
    /// EVENT LOG satırı "· RESOLVED" durumuyla kalır. Oyun durmaz — gece
    /// gerçek zamanlı akmaya devam eder.
    /// </summary>
    public class InstantEventBar : MonoBehaviour
    {
        // FIX-18 (VP9-12 / BUG-R10-03): ikon 26 px'te kayboluyordu; 40 px ikon,
        // 44 px lacivert+altin plaka, altin/krem cerceveli krem satir ve hover
        // altin halkasi ile tiklanabilir satir net ayirt edilir.
        public const float RowWidth = HudLayout.EventLogWidth - 24f;
        public const float RowHeight = 48f;
        public const float RowSpacing = HudLayout.EventLogRowSpacing;
        public const float CardBaseHeight = 56f;
        public const float IconSize = 40f;
        public const float IconSizeMin = 36f;
        public const float IconSizeMax = 44f;
        public const float IconPlateSize = 44f;
        public const float IconPlateX = 2f;
        public const float CaptionLeft = 54f;
        public const float RowFrameThickness = 2f;
        public const float HoverRingThickness = 3f;
        public const int MaxVisibleRows = HudLayout.EventLogVisibleRows;
        public const string FallbackGlyphText = "!";

        public static readonly Color RowSurfaceColor = UiTheme.Cream100;
        public static readonly Color RowFrameColor = UiTheme.GoldBorder;
        public static readonly Color RowHoverRingColor = UiTheme.Gold400;
        public static readonly Color IconPlateColor = UiTheme.Navy800;
        public static readonly Color IconFrameColor = UiTheme.Gold400;
        public static readonly Color CaptionColor = UiTheme.Ink900;
        public static readonly Color FallbackGlyphColor = UiTheme.Gold400;
        // V59: Çözülmüş olay satırı EVENT LOG'da kalır; yumuşak yeşil zemin,
        // koyu yeşil çerçeve ve "· RESOLVED" etiketiyle aktif satırdan ayrılır.
        public static readonly Color ResolvedRowSurfaceColor = UiTheme.GreenSoft;
        public static readonly Color ResolvedRowFrameColor = UiTheme.Green700;
        public static readonly Color ResolvedCaptionColor = UiTheme.Ink900;

        // FIX-23 (r10 / VP10-05) + FIX-25 (r11 / BUG-R11-03): anlık olayın
        // mekândaki dünya pini — 46 px, koyu lacivert zemin + altın halka +
        // kırmızı iç disk + krem ünlem, hafif nabız. Canvas kökünde HUD'ın
        // altında (diorama üstünde, modal altında) durur; V59'da tıklanınca
        // olay kartını açar ve pin ancak karttaki eylem onaylanınca kalkar.
        public const string WorldPinsRootName = "WorldPinsRoot";
        public const string CardRootName = InstantEventCard.RootName;
        public const float WorldPinSize = 46f;
        public const float WorldPinSizeMin = 44f;
        public const float WorldPinSizeMax = 48f;
        public const float WorldPinPulseAmplitude = 0.035f;
        public const float WorldPinPulseSpeed = 3.2f;
        public const float WorldPinHeightOffset = 0.85f;
        public const float WorldPinFocusSeconds = 1.8f;
        public const int WorldPinTextureSize = 96;
        public const float WorldPinNavyOuterRatio = 0.46f;
        public const float WorldPinGoldRingOuterRatio = 0.45f;
        public const float WorldPinGoldRingInnerRatio = 0.385f;
        public const float WorldPinRedDiscRatio = 0.31f;
        public static readonly Color PinRingColor = UiTheme.Gold400;
        public static readonly Color PinFillColor = UiTheme.Red600;
        public static readonly Color PinNavyColor = UiTheme.Navy900;
        public static readonly Color PinGlyphColor = UiTheme.Cream100;
        public static readonly Color PinHoverTint = new Color(1.12f, 1.12f, 1.12f, 1f);

        private GameSession _session;
        private EventManager _eventManager;
        private Transform _iconsRoot;
        private GameObject _cardObject;
        private Transform _pinsRoot;
        private RectTransform _canvasRect;
        private Transform _itemsRoot;
        private Camera _pinCamera;
        private string _focusedInstanceId = "";
        private float _focusUntilUnscaled = -1f;
        private InstantEventCard _eventCard;
        // ART18-12: olay kartı madalyon/çerçeve sprite referansları (SceneBuilder bağlar;
        // eski prefab'da boşsa kart prosedürel fallback ve Resources halesiyle çizilir).
        public List<InstantEventCard.EventArtSpriteEntry> cardArtSprites =
            new List<InstantEventCard.EventArtSpriteEntry>();
        private int _resolvedKeyCounter;
        private readonly List<ResolvedLogEntry> _resolvedLog = new List<ResolvedLogEntry>();
        private readonly Dictionary<string, EventsResolutionResult> _lastResolutionByInstance =
            new Dictionary<string, EventsResolutionResult>();
        private readonly Dictionary<string, GameObject> _iconByInstance = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, GameObject> _hoverRingByInstance = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, RectTransform> _pinRects = new Dictionary<string, RectTransform>();
        private readonly Dictionary<string, Image> _pinImages = new Dictionary<string, Image>();
        private readonly HashSet<string> _loggedPins = new HashSet<string>();
        private bool _pinsHiddenLogged;
        private static Sprite _pinSprite;

        private sealed class ResolvedLogEntry
        {
            public string Key = "";
            public string InstanceId = "";
            public EventInstanceState Snapshot;
            public InstantEventCardView View;
            public int NightNumber;
        }

        public int VisibleIconCount { get { return _iconByInstance.Count; } }
        public int VisiblePinCount { get { return _pinRects.Count; } }

        /// <summary>Kart yuksekligi (HudLayout ile tek kaynak).</summary>
        public static float CardHeightForRows(int rows)
        {
            return HudLayout.EventLogCardRect(rows).height;
        }

        /// <summary>
        /// Anlik olay iconId -> Generated art dosya adi. ContentAssetGenerator'daki
        /// EventIconStems tablosuyla birebir ayni; testler tum anlik olaylarin
        /// ikon dosyasina ve EventCard.IconSprite guid'ine cozuldugunu dogrular.
        /// </summary>
        public static string IconSpriteNameFor(string iconId)
        {
            switch (iconId)
            {
                case "wrench_red": return "icon_ai_event_wrench_a";
                case "warning_yellow": return "icon_ai_event_roulette_a";
                case "power_dark": return "icon_ai_event_power_a";
                case "water_drop": return "icon_ai_event_pipe_a";
                case "trash_pile": return "icon_ai_event_trash_a";
                case "crowd_bubble": return "icon_ai_event_queue_a";
                case "bottle": return "icon_ai_event_bottle_a";
                case "fist": return "icon_ai_event_glove_a";
                case "eye": return "icon_ai_event_eye_a";
                case "badge": return "icon_ai_event_badge_a";
                case "star": return "icon_ai_event_vipstar_a";
                case "jackpot_burst": return "icon_ai_event_trophy_a";
                case "alarm": return "icon_ai_event_alarm_a";
                default: return "";
            }
        }

        public void Bind(GameSession session, EventManager eventManager)
        {
            Unsubscribe();
            _session = session;
            _eventManager = eventManager;
            _resolvedLog.Clear();
            _lastResolutionByInstance.Clear();
            if (_eventCard != null) _eventCard.Hide();
            Subscribe();
            Refresh();
        }

        private void Awake()
        {
            ResolveRoots();
            if (_session == null) _session = GameSession.Instance;
            Subscribe();
        }

        private void ResolveRoots()
        {
            if (_iconsRoot == null) _iconsRoot = UiLookup.FindChild(transform, "IconsRoot");
            if (_cardObject == null)
            {
                Transform card = UiLookup.FindChild(transform, "EventLogCard");
                if (card == null && _iconsRoot != null) card = _iconsRoot.parent;
                _cardObject = card != null ? card.gameObject : null;
            }
            if (_canvasRect == null)
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                if (canvas != null) _canvasRect = canvas.transform as RectTransform;
            }
            EnsureWorldPinsRoot();
        }

        /// <summary>
        /// FIX-25 (BUG-R11-03): pin kökü InstantEventBar sarmalayıcısının çocuğu
        /// olarak kalmak yerine doğrudan Canvas köküne taşınır (tam ekran gergin,
        /// HUD'ın hemen altı sibling sırasında): diorama dünyasının üstünde,
        /// HUD/PLAN/modal/toast katmanlarının altında kalır ve prefab sarmalayıcı
        /// boyutundan bağımsız konumlanır.
        /// </summary>
        private void EnsureWorldPinsRoot()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            Transform canvasRoot = canvas != null ? canvas.transform : transform;
            if (canvasRoot is RectTransform && _canvasRect == null)
                _canvasRect = canvasRoot as RectTransform;
            if (_pinsRoot == null)
            {
                _pinsRoot = UiLookup.FindChild(transform, WorldPinsRootName);
                if (_pinsRoot == null) _pinsRoot = UiLookup.FindChild(canvasRoot, WorldPinsRootName);
                if (_pinsRoot == null)
                {
                    var pinsObj = new GameObject(WorldPinsRootName, typeof(RectTransform));
                    pinsObj.transform.SetParent(canvasRoot, false);
                    _pinsRoot = pinsObj.transform;
                }
            }
            if (_pinsRoot.parent != canvasRoot)
                _pinsRoot.SetParent(canvasRoot, false);
            var rect = _pinsRoot as RectTransform;
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            // HUD'ın altında kalsın: HudPanel varsa onun sibling indeksine yerleş.
            int hudIndex = -1;
            for (int i = 0; i < canvasRoot.childCount; i++)
            {
                Transform child = canvasRoot.GetChild(i);
                if (child != null && child != _pinsRoot && child.name == "HudPanel")
                {
                    hudIndex = child.GetSiblingIndex();
                    break;
                }
            }
            int currentIndex = _pinsRoot.GetSiblingIndex();
            int targetIndex = hudIndex >= 0 ? (currentIndex < hudIndex ? hudIndex - 1 : hudIndex) : 0;
            if (currentIndex != targetIndex)
                _pinsRoot.SetSiblingIndex(targetIndex);
            if (_pinsRoot.gameObject.activeSelf) _pinsRoot.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (_eventManager == null) return;
            _eventManager.InstantSpawned -= OnSpawned;
            _eventManager.InstantSpawned += OnSpawned;
            _eventManager.InstantResolved -= OnResolved;
            _eventManager.InstantResolved += OnResolved;
            _eventManager.InstantEscalated -= OnEscalated;
            _eventManager.InstantEscalated += OnEscalated;
            _eventManager.ResolutionApplied -= OnResolutionApplied;
            _eventManager.ResolutionApplied += OnResolutionApplied;
        }

        private void Unsubscribe()
        {
            if (_eventManager == null) return;
            _eventManager.InstantSpawned -= OnSpawned;
            _eventManager.InstantResolved -= OnResolved;
            _eventManager.InstantEscalated -= OnEscalated;
            _eventManager.ResolutionApplied -= OnResolutionApplied;
        }

        private void OnResolutionApplied(EventsResolutionResult result)
        {
            if (result == null || result.Instance == null || string.IsNullOrEmpty(result.Instance.InstanceId)) return;
            _lastResolutionByInstance[result.Instance.InstanceId] = result;
        }

        private void OnSpawned(EventInstanceState instance)
        {
            Refresh();
        }

        private void OnResolved(EventInstanceState instance)
        {
            RecordResolvedEntry(instance);
            // FIX-28: gece bittiğinde (rapor/plan fazı) açık olay kartı artık
            // gece-içi bir önizleme değildir; kapanır ki rapor/karar modalı
            // kuyrukta beklemeden görünsün. Açık fazda (Open/DecisionEvent)
            // sonuç görünümüne geçme davranışı (V59) korunur.
            GameState state = _session != null ? _session.State : null;
            if (state != null && _eventCard != null && _eventCard.IsShowing
                && ShouldAutoCloseCardForPhase(state.CurrentPhase))
            {
                _eventCard.Hide();
                Refresh();
                return;
            }
            Refresh();
            if (instance != null && _eventCard != null && _eventCard.IsShowing
                && _eventCard.IsPreview && _eventCard.CurrentInstanceId == instance.InstanceId)
            {
                ResolvedLogEntry entry = FindResolvedEntry(instance.InstanceId);
                if (entry != null)
                {
                    _eventCard.ShowView(entry.InstanceId, entry.View, false, OnCardActionClicked, OnCardCloseClicked);
                }
            }
        }

        private void OnEscalated(EventsTickResult result)
        {
            Refresh();
        }

        /// <summary>
        /// State.ActiveInstantEvents (aktif) + bu gece çözülmüş olay günlüğünü
        /// EVENT LOG satırlarıyla eşitler. V59: çözülen olay satırı silinmez,
        /// "· RESOLVED" durumuyla kalır; pin yalnız aktif (çözülmemiş) olay
        /// için çizilir.
        /// </summary>
        public void Refresh()
        {
            ResolveRoots();
            GameState state = _session != null ? _session.State : null;
            if (state == null || _iconsRoot == null) return;

            // Önceki geceye ait çözülmüş satırları düşür.
            for (int i = _resolvedLog.Count - 1; i >= 0; i--)
            {
                ResolvedLogEntry entry = _resolvedLog[i];
                if (entry == null || entry.NightNumber != state.NightNumber) _resolvedLog.RemoveAt(i);
            }

            var active = new List<EventInstanceState>();
            if (state.ActiveInstantEvents != null)
            {
                for (int i = 0; i < state.ActiveInstantEvents.Count; i++)
                {
                    EventInstanceState instance = state.ActiveInstantEvents[i];
                    if (instance != null && !instance.IsResolved) active.Add(instance);
                }
            }

            var wanted = new HashSet<string>();
            int shown = 0;
            for (int i = 0; i < active.Count && shown < MaxVisibleRows; i++)
            {
                EventInstanceState instance = active[i];
                string key = instance.InstanceId;
                wanted.Add(key);
                if (!_iconByInstance.ContainsKey(key))
                {
                    CreateIcon(instance, key, null);
                }
                else
                {
                    // Kalan süre etiketi her yenilemede güncellenir.
                    UpdateCaption(_iconByInstance[key], instance);
                }
                if (_iconByInstance[key] != null) _iconByInstance[key].transform.SetSiblingIndex(shown);
                shown++;
            }

            int remaining = MaxVisibleRows - shown;
            if (remaining > 0 && _resolvedLog.Count > 0)
            {
                int start = Mathf.Max(0, _resolvedLog.Count - remaining);
                for (int i = start; i < _resolvedLog.Count; i++)
                {
                    ResolvedLogEntry entry = _resolvedLog[i];
                    if (entry == null || entry.Snapshot == null) continue;
                    string key = entry.Key;
                    if (wanted.Contains(key)) continue;
                    wanted.Add(key);
                    if (!_iconByInstance.ContainsKey(key))
                    {
                        CreateIcon(entry.Snapshot, key, entry);
                    }
                    if (_iconByInstance[key] != null) _iconByInstance[key].transform.SetSiblingIndex(shown);
                    shown++;
                }
            }

            var stale = new List<string>();
            foreach (var pair in _iconByInstance)
            {
                if (!wanted.Contains(pair.Key)) stale.Add(pair.Key);
            }
            for (int i = 0; i < stale.Count; i++)
            {
                GameObject staleRing;
                if (_hoverRingByInstance.TryGetValue(stale[i], out staleRing) && staleRing != null)
                {
                    Destroy(staleRing);
                }
                _hoverRingByInstance.Remove(stale[i]);
                if (_iconByInstance[stale[i]] != null) Destroy(_iconByInstance[stale[i]]);
                _iconByInstance.Remove(stale[i]);
            }

            if (_cardObject != null)
            {
                bool any = _iconByInstance.Count > 0;
                if (_cardObject.activeSelf != any) _cardObject.SetActive(any);
                if (any)
                {
                    int rows = Mathf.Min(_iconByInstance.Count, MaxVisibleRows);
                    var rect = _cardObject.GetComponent<RectTransform>();
                    if (rect != null)
                    {
                        rect.sizeDelta = new Vector2(HudLayout.EventLogWidth, CardHeightForRows(rows));
                    }
                }
            }

            // Kart önizlemedeyken olay dışarıdan çözülmüş/kaldırılmışsa sonuç
            // görünümüne geç; aksi halde bayat kart kalmasın.
            if (_eventCard != null && _eventCard.IsShowing && _eventCard.IsPreview)
            {
                bool stillActive = false;
                for (int i = 0; i < active.Count; i++)
                {
                    if (active[i].InstanceId == _eventCard.CurrentInstanceId)
                    {
                        stillActive = true;
                        break;
                    }
                }
                if (!stillActive)
                {
                    ResolvedLogEntry entry = FindResolvedEntry(_eventCard.CurrentInstanceId);
                    if (entry != null)
                    {
                        _eventCard.ShowView(entry.InstanceId, entry.View, false, OnCardActionClicked, OnCardCloseClicked);
                    }
                    else
                    {
                        _eventCard.Hide();
                    }
                }
            }

            RefreshWorldPins(state);
        }

        private void RecordResolvedEntry(EventInstanceState instance)
        {
            if (instance == null) return;
            for (int i = 0; i < _resolvedLog.Count; i++)
            {
                ResolvedLogEntry existing = _resolvedLog[i];
                if (existing != null && ReferenceEquals(existing.Snapshot, instance)) return;
            }
            GameState state = _session != null ? _session.State : null;
            EventsResolutionResult result;
            _lastResolutionByInstance.TryGetValue(instance.InstanceId, out result);
            _lastResolutionByInstance.Remove(instance.InstanceId);
            ExtendedEventDefinitionData definition = _eventManager != null
                ? _eventManager.GetDefinition(instance.EventDefinitionId)
                : null;
            bool autoHandled = !string.IsNullOrEmpty(instance.AutoHandledBy);
            InstantEventCardView view = InstantEventCard.BuildResolved(instance, definition, result, autoHandled);
            int night = instance.SpawnedNight;
            if (state != null && state.NightNumber != 0 && night == 0) night = state.NightNumber;
            var entry = new ResolvedLogEntry();
            entry.Key = "resolved:" + (++_resolvedKeyCounter) + ":" + instance.InstanceId;
            entry.InstanceId = instance.InstanceId;
            entry.Snapshot = instance;
            entry.View = view;
            entry.NightNumber = night;
            _resolvedLog.Add(entry);
        }

        private ResolvedLogEntry FindResolvedEntry(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId)) return null;
            for (int i = _resolvedLog.Count - 1; i >= 0; i--)
            {
                ResolvedLogEntry entry = _resolvedLog[i];
                if (entry != null && entry.InstanceId == instanceId) return entry;
            }
            return null;
        }

        private static EventInstanceState FindActiveInstance(GameState state, string instanceId)
        {
            if (state == null || state.ActiveInstantEvents == null || string.IsNullOrEmpty(instanceId)) return null;
            for (int i = 0; i < state.ActiveInstantEvents.Count; i++)
            {
                EventInstanceState instance = state.ActiveInstantEvents[i];
                if (instance != null && !instance.IsResolved && instance.InstanceId == instanceId) return instance;
            }
            return null;
        }

        /// <summary>
        /// V59: pin veya EVENT LOG satırı tıklaması. Olayı çözmez; başlık,
        /// açıklama, eylem seçeneği ve etki özetini içeren kartı açar. Olay
        /// ancak karttaki eylem onaylanınca çözülür ve pin o zaman kalkar.
        /// </summary>
        public void OpenEventCard(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId) || _session == null) return;
            GameState state = _session.State;
            EventInstanceState instance = FindActiveInstance(state, instanceId);
            if (instance == null) return;
            ExtendedEventDefinitionData definition = _eventManager != null
                ? _eventManager.GetDefinition(instance.EventDefinitionId)
                : null;
            EnsureEventCard();
            if (_eventCard == null) return;
            InstantEventCardView view = InstantEventCard.BuildPreview(instance, definition);
            _eventCard.ShowView(instanceId, view, true, OnCardActionClicked, OnCardCloseClicked);
        }

        private void OnCardActionClicked()
        {
            if (_eventCard == null) return;
            if (_eventCard.IsPreview) ConfirmEventCardAction();
            else HideEventCard();
        }

        private void OnCardCloseClicked()
        {
            HideEventCard();
        }

        private void ConfirmEventCardAction()
        {
            if (_eventCard == null || !_eventCard.IsPreview) return;
            string instanceId = _eventCard.CurrentInstanceId;
            if (string.IsNullOrEmpty(instanceId))
            {
                HideEventCard();
                return;
            }
            EventsResolutionResult result = null;
            if (_eventManager != null) result = _eventManager.ResolveInstantAction(instanceId);
            ResolvedLogEntry entry = FindResolvedEntry(instanceId);
            EventInstanceState snapshot = entry != null
                ? entry.Snapshot
                : FindActiveInstance(_session != null ? _session.State : null, instanceId);
            ExtendedEventDefinitionData definition = _eventManager != null && snapshot != null
                ? _eventManager.GetDefinition(snapshot.EventDefinitionId)
                : null;
            InstantEventCardView view = entry != null
                ? entry.View
                : InstantEventCard.BuildResolved(snapshot, definition, result,
                    snapshot != null && !string.IsNullOrEmpty(snapshot.AutoHandledBy));
            _eventCard.ShowView(instanceId, view, false, OnCardActionClicked, OnCardCloseClicked);
            if (_session != null) _session.RaiseStateChanged();
            Refresh();
        }

        private void HideEventCard()
        {
            if (_eventCard != null) _eventCard.Hide();
        }

        private void EnsureEventCard()
        {
            if (_eventCard != null) return;
            Canvas canvas = GetComponentInParent<Canvas>();
            Transform canvasRoot = canvas != null ? canvas.transform : transform;
            Transform existing = UiLookup.FindChild(canvasRoot, InstantEventCard.RootName);
            if (existing != null)
            {
                _eventCard = existing.GetComponent<InstantEventCard>();
                if (_eventCard != null)
                {
                    _eventCard.SetArtSprites(cardArtSprites);
                    return;
                }
            }
            var obj = new GameObject(InstantEventCard.RootName, typeof(RectTransform));
            obj.SetActive(false);
            obj.transform.SetParent(canvasRoot, false);
            var rect = obj.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            _eventCard = obj.AddComponent<InstantEventCard>();
            _eventCard.SetArtSprites(cardArtSprites);
        }

        /// <summary>
        /// FIX-25b (r14): tek olay için pin görünürlük kuralı. Olay çözülünce
        /// veya faz pin dışıysa (Plan/Report) pin çizilmez/aktif kalmaz.
        /// </summary>
        public static bool ShouldShowWorldPin(EventInstanceState instance, NightPhase phase)
        {
            return instance != null && !instance.IsResolved && IsWorldPinPhase(phase);
        }

        /// <summary>
        /// FIX-28: gece raporu/plan fazına geçilince gece-içi olay kartı kapanır;
        /// rapor ve karar modalları açık kartın arkasında kuyruğa takılmaz.
        /// Open/DecisionEvent fazlarında V59 kart davranışı (önizleme → sonuç → devam)
        /// aynen korunur.
        /// </summary>
        public static bool ShouldAutoCloseCardForPhase(NightPhase phase)
        {
            return phase == NightPhase.Report || phase == NightPhase.Plan;
        }

        /// <summary>Aktif olay yoksa veya faz pin dışıysa pin katmanı tamamen kapalıdır.</summary>
        public static bool ShouldShowWorldPinPanel(NightPhase phase, int activeInstantEventCount)
        {
            return activeInstantEventCount > 0 && IsWorldPinPhase(phase);
        }

        /// <summary>V59: pin katmanı yalnız çözülmemiş aktif olayları sayar.</summary>
        public static int CountActiveInstantEvents(GameState state)
        {
            if (state == null || state.ActiveInstantEvents == null) return 0;
            int count = 0;
            for (int i = 0; i < state.ActiveInstantEvents.Count; i++)
            {
                EventInstanceState instance = state.ActiveInstantEvents[i];
                if (instance != null && !instance.IsResolved) count++;
            }
            return count;
        }

        /// <summary>
        /// FIX-23 (VP10-05) + FIX-25b (r14): aktif anlık olaylar için mekânda dünya
        /// pini üretir/kaldırır. Olay çözülünce veya listeden düşünce pin yok edilir.
        /// </summary>
        private void RefreshWorldPins(GameState state)
        {
            EnsureWorldPinsRoot();
            if (state == null || state.ActiveInstantEvents == null || _pinsRoot == null) return;
            var wanted = new HashSet<string>();
            for (int i = 0; i < state.ActiveInstantEvents.Count; i++)
            {
                EventInstanceState instance = state.ActiveInstantEvents[i];
                if (!ShouldShowWorldPin(instance, state.CurrentPhase)) continue;
                wanted.Add(instance.InstanceId);
                if (!_pinRects.ContainsKey(instance.InstanceId))
                {
                    CreateWorldPin(instance);
                }
            }
            var stale = new List<string>();
            foreach (var pair in _pinRects)
            {
                if (!wanted.Contains(pair.Key)) stale.Add(pair.Key);
            }
            for (int i = 0; i < stale.Count; i++)
            {
                RectTransform rect;
                if (_pinRects.TryGetValue(stale[i], out rect) && rect != null) Destroy(rect.gameObject);
                _pinRects.Remove(stale[i]);
                _pinImages.Remove(stale[i]);
                _loggedPins.Remove(stale[i]);
            }
            bool anyPin = _pinsRoot != null && _pinRects.Count > 0;
            if (_pinsRoot != null && _pinsRoot.gameObject.activeSelf != anyPin)
                _pinsRoot.gameObject.SetActive(anyPin);
            if (anyPin) _pinsHiddenLogged = false;
        }

        private void CreateWorldPin(EventInstanceState instance)
        {
            string instanceId = instance.InstanceId;
            var pinObj = new GameObject("InstantWorldPin", typeof(RectTransform), typeof(Image), typeof(Button));
            pinObj.transform.SetParent(_pinsRoot, false);
            var rect = pinObj.GetComponent<RectTransform>();
            // FIX-25b (r14 / BUG-R14-03): pin kökü tam ekran Canvas alanına
            // gergin; çapa sol-alt (0,0). Konum ScreenPointToLocalPoint yerine
            // kök rect boyutundan doğrudan referans-piksel eşlemesiyle verilir
            // (Canvas kök pivotu (0,0) olduğu için eski merkez çapası pini ekran
            // dışına taşırıyordu).
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(WorldPinSize, WorldPinSize);
            var image = pinObj.GetComponent<Image>();
            image.sprite = GetPinSprite();
            image.color = Color.white;
            image.enabled = true;
            image.preserveAspect = true;
            image.raycastTarget = true;
            var button = pinObj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = PinHoverTint,
                pressedColor = new Color(0.92f, 0.92f, 0.92f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.8f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            button.onClick.AddListener(delegate
            {
                AudioManager.Click();
                OpenEventCard(instanceId);
            });
            _pinRects[instanceId] = rect;
            _pinImages[instanceId] = image;
            if (_pinsRoot != null && !_pinsRoot.gameObject.activeSelf) _pinsRoot.gameObject.SetActive(true);
        }

        /// <summary>
        /// Pin tıklaması odak geri bildirimi: ilgili EVENT LOG satırının altın
        /// halkasını vurgular ve kısa olay özeti gösterir. Olayı çözmez; V59'da
        /// pin/olay satırı tıklaması olay kartını açar (OpenEventCard).
        /// </summary>
        public void FocusPin(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId)) return;
            _focusedInstanceId = instanceId;
            _focusUntilUnscaled = Time.unscaledTime + WorldPinFocusSeconds;
            GameObject ring;
            if (_hoverRingByInstance.TryGetValue(instanceId, out ring) && ring != null)
            {
                ring.SetActive(true);
            }
            if (_session != null)
            {
                string summary = InlineSummaryFor(instanceId);
                if (!string.IsNullOrEmpty(summary)) _session.ShowToast(summary);
            }
        }

        private string InlineSummaryFor(string instanceId)
        {
            GameState state = _session != null ? _session.State : null;
            if (state == null || state.ActiveInstantEvents == null) return "";
            for (int i = 0; i < state.ActiveInstantEvents.Count; i++)
            {
                EventInstanceState instance = state.ActiveInstantEvents[i];
                if (instance == null || instance.InstanceId != instanceId) continue;
                int seconds = instance.SecondsToEscalate > 0f
                    ? Mathf.CeilToInt(instance.SecondsToEscalate) : 0;
                return PinSummaryText(TitleFor(instance), seconds);
            }
            return "";
        }

        public static bool IsWorldPinPhase(NightPhase phase)
        {
            return phase == NightPhase.Open || phase == NightPhase.DecisionEvent;
        }

        public static string PinSummaryText(string title, int seconds)
        {
            string clean = string.IsNullOrEmpty(title) ? "Active event" : title;
            if (seconds > 0) clean += " · " + seconds + "s left";
            return clean + " — see EVENT LOG";
        }

        private string TitleFor(EventInstanceState instance)
        {
            string title = instance.Incident.ToString();
            if (_eventManager != null)
            {
                ExtendedEventDefinitionData def = _eventManager.GetDefinition(instance.EventDefinitionId);
                if (def != null && !string.IsNullOrEmpty(def.TitleEn)) title = def.TitleEn;
            }
            return title;
        }

        /// <summary>
        /// Dünya pini konumu: olayın hedef eşyası varsa onun üstünde, yoksa ana
        /// odanın merkezinde (ItemsRoot orijinine göre dünya koordinatı).
        /// </summary>
        public static Vector3 PinWorldPosition(EventInstanceState instance, VenueInstanceState venue,
            Vector3 itemsOrigin)
        {
            if (venue == null || venue.Rooms == null || venue.Rooms.Count == 0)
            {
                return itemsOrigin + new Vector3(0f, WorldPinHeightOffset, 0f);
            }
            VenueTier tier = VenueLayoutDefaults.NormalizeTier(venue.Tier);
            if (instance != null && !string.IsNullOrEmpty(instance.TargetPlacementId))
            {
                for (int r = 0; r < venue.Rooms.Count; r++)
                {
                    RoomInstanceState room = venue.Rooms[r];
                    if (room == null || room.Placements == null) continue;
                    for (int p = 0; p < room.Placements.Count; p++)
                    {
                        ItemPlacementState placement = room.Placements[p];
                        if (placement == null || placement.PlacementId != instance.TargetPlacementId) continue;
                        int roomGridX, roomGridY;
                        RoomGridOrigin(venue, tier, room, out roomGridX, out roomGridY);
                        IsoWorldPosition center = IsometricGridMath.RoomFootprintCenterToWorld(
                            roomGridX, roomGridY, placement.GridX, placement.GridY,
                            Mathf.Max(1, placement.WidthCells), Mathf.Max(1, placement.HeightCells));
                        return itemsOrigin + new Vector3(center.X, center.Y + WorldPinHeightOffset, 0f);
                    }
                }
            }
            RoomInstanceState chosen = null;
            if (!string.IsNullOrEmpty(instance != null ? instance.TargetRoomInstanceId : ""))
            {
                for (int r = 0; r < venue.Rooms.Count; r++)
                {
                    RoomInstanceState room = venue.Rooms[r];
                    if (room != null && room.RoomInstanceId == instance.TargetRoomInstanceId) { chosen = room; break; }
                }
            }
            if (chosen == null)
            {
                for (int r = 0; r < venue.Rooms.Count; r++)
                {
                    RoomInstanceState room = venue.Rooms[r];
                    if (room != null && VenueLayoutDefaults.ResolveRoomKind(room) == RoomKind.MainHall)
                    {
                        chosen = room;
                        break;
                    }
                }
            }
            if (chosen == null)
            {
                for (int r = 0; r < venue.Rooms.Count; r++)
                {
                    if (venue.Rooms[r] != null) { chosen = venue.Rooms[r]; break; }
                }
            }
            if (chosen == null) return itemsOrigin + new Vector3(0f, WorldPinHeightOffset, 0f);
            int chosenGridX, chosenGridY;
            RoomGridOrigin(venue, tier, chosen, out chosenGridX, out chosenGridY);
            IsoWorldPosition roomCenter = IsometricGridMath.RoomFootprintCenterToWorld(
                chosenGridX, chosenGridY, 0, 0,
                Mathf.Max(1, chosen.GridWidth), Mathf.Max(1, chosen.GridHeight));
            return itemsOrigin + new Vector3(roomCenter.X, roomCenter.Y + WorldPinHeightOffset + 0.15f, 0f);
        }

        private static void RoomGridOrigin(VenueInstanceState venue, VenueTier tier, RoomInstanceState room,
            out int gridX, out int gridY)
        {
            gridX = 0;
            gridY = 0;
            if (venue == null || room == null) return;
            RoomKind kind = VenueLayoutDefaults.ResolveRoomKind(room);
            if (kind == RoomKind.None) return;
            RoomLayout layout;
            if (VenueLayoutDefaults.TryGetRoomLayout(tier, kind, out layout))
            {
                gridX = layout.GridX;
                gridY = layout.GridY;
            }
        }

        private static Sprite GetPinSprite()
        {
            if (_pinSprite != null) return _pinSprite;
            const int size = WorldPinTextureSize;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            float cx = size * 0.5f - 0.5f;
            float cy = size * 0.5f - 0.5f;
            float outer = size * WorldPinNavyOuterRatio;
            float ringOuter = size * WorldPinGoldRingOuterRatio;
            float ringInner = size * WorldPinGoldRingInnerRatio;
            float redRadius = size * WorldPinRedDiscRatio;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > outer + 1f) { pixels[y * size + x] = new Color(0f, 0f, 0f, 0f); continue; }
                    float alpha = Mathf.Clamp01(outer + 0.5f - dist);
                    Color color = PinNavyColor;
                    if (dist > ringOuter)
                        color = PinNavyColor;
                    else if (dist >= ringInner)
                        color = PinRingColor;
                    else if (dist <= redRadius)
                        color = PinFillColor;
                    else
                        color = PinNavyColor;
                    // Ünlem işareti: dikey çubuk + nokta (krem, kırmızı üstünde ≥4.5:1).
                    bool bar = Mathf.Abs(dx) <= 4.8f && dy >= -6f && dy <= 18f;
                    float dotDy = dy + 14.5f;
                    bool dot = (dx * dx + dotDy * dotDy) <= 6.6f * 6.6f;
                    if (bar || dot) color = PinGlyphColor;
                    color.a = alpha;
                    pixels[y * size + x] = color;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _pinSprite = Sprite.Create(texture, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), 64f);
            _pinSprite.name = "InstantEventWorldPin";
            return _pinSprite;
        }

        private void LateUpdate()
        {
            CloseCardIfNightPhaseEnded();
            UpdateWorldPins();
            UpdatePinFocus();
        }

        private void CloseCardIfNightPhaseEnded()
        {
            if (_eventCard == null || !_eventCard.IsShowing) return;
            GameState state = _session != null ? _session.State : null;
            if (state != null && ShouldAutoCloseCardForPhase(state.CurrentPhase))
            {
                _eventCard.Hide();
            }
        }

        private void UpdateWorldPins()
        {
            if (_pinsRoot == null || _pinRects.Count == 0) return;
            GameState state = _session != null ? _session.State : null;
            bool show = state != null && state.ActiveInstantEvents != null
                && ShouldShowWorldPinPanel(state.CurrentPhase, CountActiveInstantEvents(state));
            if (!show)
            {
                if (_pinsRoot.gameObject.activeSelf) _pinsRoot.gameObject.SetActive(false);
                if (!_pinsHiddenLogged)
                {
                    _pinsHiddenLogged = true;
                    Debug.Log("[InstantEventBar] WorldPin hidden (no active event or phase)");
                }
                return;
            }
            if (_pinCamera == null) _pinCamera = Camera.main;
            bool canProject = _pinCamera != null && Screen.width > 0 && Screen.height > 0;
            if (_itemsRoot == null)
            {
                GameObject root = GameObject.Find("ItemsRoot");
                _itemsRoot = root != null ? root.transform : null;
            }
            Vector3 origin = _itemsRoot != null ? _itemsRoot.position : Vector3.zero;
            VenueInstanceState venue = _session != null ? _session.GetActiveVenue() : null;
            float cameraZ = _pinCamera != null ? Mathf.Abs(_pinCamera.transform.position.z) : 10f;
            // FIX-25c (r15): WorldToScreenPoint, kameranın hedef dokusuna/RenderTexture'a
            // (ör. 1920x1080 yakalama) veya ekrana (ör. 1024x576 Game view) göre piksel
            // döndürür. Referans 1920x1080'e çevirirken Screen.width/height yerine
            // kameranın gerçek piksel dikdörtgeni kullanılmalı; aksi halde hedef
            // (729,443) iken pin (1367,-114)'e kayıp PLAN paneli soluna itiliyordu.
            Rect camPixelRect = new Rect(0f, 0f, Screen.width, Screen.height);
            if (_pinCamera != null)
            {
                if (_pinCamera.targetTexture != null)
                {
                    camPixelRect = new Rect(0f, 0f, _pinCamera.targetTexture.width,
                        _pinCamera.targetTexture.height);
                }
                else
                {
                    Rect pr = _pinCamera.pixelRect;
                    camPixelRect = pr.width > 0.5f && pr.height > 0.5f
                        ? pr
                        : new Rect(0f, 0f, Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
                }
            }
            RectTransform pinRootRect = _pinsRoot as RectTransform;
            Rect rootRect = pinRootRect != null ? pinRootRect.rect : new Rect(0f, 0f,
                HudLayout.ReferenceWidth, HudLayout.ReferenceHeight);
            if (rootRect.width <= 0.5f || rootRect.height <= 0.5f)
                rootRect = new Rect(0f, 0f, HudLayout.ReferenceWidth, HudLayout.ReferenceHeight);
            foreach (var pair in _pinRects)
            {
                if (pair.Value != null && pair.Value.gameObject.activeSelf)
                {
                    pair.Value.gameObject.SetActive(false);
                }
            }
            bool anyVisible = false;
            int index = 0;
            for (int i = 0; i < state.ActiveInstantEvents.Count; i++)
            {
                EventInstanceState instance = state.ActiveInstantEvents[i];
                if (!ShouldShowWorldPin(instance, state.CurrentPhase)) continue;
                RectTransform pinRect;
                if (!_pinRects.TryGetValue(instance.InstanceId, out pinRect) || pinRect == null) continue;
                index++;
                anyVisible = true;
                if (!pinRect.gameObject.activeSelf) pinRect.gameObject.SetActive(true);
                float sx = HudLayout.ReferenceWidth * 0.5f;
                float sy = HudLayout.ReferenceHeight * 0.42f;
                Vector3 rawScreen = Vector3.zero;
                bool haveProjection = false;
                if (canProject)
                {
                    Vector3 world = PinWorldPosition(instance, venue, origin);
                    Vector3 screen = _pinCamera.WorldToScreenPoint(new Vector3(world.x, world.y, cameraZ));
                    if (!float.IsNaN(screen.x) && !float.IsNaN(screen.y))
                    {
                        rawScreen = screen;
                        haveProjection = true;
                        Vector2 refPoint = InstantEventPinLayout.CameraScreenToReference(
                            new Vector2(screen.x, screen.y), camPixelRect);
                        sx = refPoint.x;
                        sy = refPoint.y;
                    }
                }
                Rect rect = InstantEventPinLayout.ResolveRect(sx, sy);
                Vector2 local = InstantEventPinLayout.RootLocalPosition(rootRect, rect, WorldPinSize);
                pinRect.anchoredPosition = local;
                float pulse = 1f + WorldPinPulseAmplitude
                    * Mathf.Sin(Time.unscaledTime * WorldPinPulseSpeed + index * 0.9f);
                pinRect.localScale = new Vector3(pulse, pulse, 1f);
                if (_loggedPins.Add(instance.InstanceId))
                {
                    Image pinImage = pinRect.GetComponent<Image>();
                    Debug.Log("[InstantEventBar] WorldPin placed " + instance.InstanceId
                        + " active=" + pinRect.gameObject.activeInHierarchy
                        + " rootActive=" + _pinsRoot.gameObject.activeInHierarchy
                        + " anchored=" + local.x.ToString("0") + "," + local.y.ToString("0")
                        + " targetRef=" + sx.ToString("0") + "," + sy.ToString("0")
                        + " finalRef=" + (rect.x + rect.width * 0.5f).ToString("0") + ","
                        + (rect.y + rect.height * 0.5f).ToString("0")
                        + " camPixels=" + camPixelRect.width.ToString("0") + "x"
                        + camPixelRect.height.ToString("0")
                        + " rawScreen=" + (haveProjection
                            ? rawScreen.x.ToString("0") + "," + rawScreen.y.ToString("0") : "none")
                        + " size=" + WorldPinSize + " rootRect=" + rootRect.width.ToString("0") + "x"
                        + rootRect.height.ToString("0")
                        + " sprite=" + (pinImage != null && pinImage.sprite != null)
                        + " alpha=" + (pinImage != null ? pinImage.color.a.ToString("0.00") : "null"));
                }
            }
            if (_pinsRoot.gameObject.activeSelf != anyVisible)
            {
                _pinsRoot.gameObject.SetActive(anyVisible);
            }
            if (anyVisible) _pinsHiddenLogged = false;
        }

        private void UpdatePinFocus()
        {
            if (string.IsNullOrEmpty(_focusedInstanceId)) return;
            if (Time.unscaledTime < _focusUntilUnscaled) return;
            GameObject ring;
            if (_hoverRingByInstance.TryGetValue(_focusedInstanceId, out ring) && ring != null)
            {
                ring.SetActive(false);
            }
            _focusedInstanceId = "";
            _focusUntilUnscaled = -1f;
        }

        private void CreateIcon(EventInstanceState instance, string rowKey, ResolvedLogEntry resolvedEntry)
        {
            string instanceId = instance.InstanceId;
            bool resolved = resolvedEntry != null;
            string label = resolved
                ? InstantEventCard.ResolvedCaption(resolvedEntry.View != null
                    ? resolvedEntry.View.Title
                    : TitleFor(instance))
                : LabelFor(instance);

            // Satir: altin cerceveli krem kapsul + lacivert/altin ikon plakasi
            // + kisa olay metni; tamami tiklanabilir, hover'da altin halka yanar.
            // V59: çözülmüş satır yeşil zemin/çerçeve ve "· RESOLVED" etiketiyle
            // kalır, tıklanamaz (salt günlük kaydı).
            var rowObj = new GameObject("InstantIcon", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            rowObj.transform.SetParent(_iconsRoot, false);
            var rowRect = rowObj.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.sizeDelta = new Vector2(RowWidth, RowHeight);
            var element = rowObj.GetComponent<LayoutElement>();
            element.preferredWidth = RowWidth;
            element.minWidth = RowWidth;
            element.preferredHeight = RowHeight;
            element.minHeight = RowHeight;
            element.flexibleWidth = 0f;
            element.flexibleHeight = 0f;

            var image = rowObj.GetComponent<Image>();
            image.color = resolved ? ResolvedRowSurfaceColor : RowSurfaceColor;
            var frame = rowObj.AddComponent<Outline>();
            frame.effectColor = resolved ? ResolvedRowFrameColor : RowFrameColor;
            frame.effectDistance = new Vector2(RowFrameThickness, -RowFrameThickness);
            frame.useGraphicAlpha = false;
            var button = rowObj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1f, 0.95f, 0.86f, 1f),
                pressedColor = new Color(0.90f, 0.84f, 0.72f, 1f),
                selectedColor = new Color(1f, 0.95f, 0.86f, 1f),
                disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.8f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            if (resolved)
            {
                button.interactable = false;
            }
            else
            {
                button.onClick.AddListener(delegate
                {
                    AudioManager.Click();
                    OpenEventCard(instanceId);
                });
                rowObj.AddComponent<UiButtonHover>();
            }

            // Ikon plakasi: 44 px lacivert kare + 2 px altin cerceve; icinde 40 px
            // ikon (veya sprite yoksa altin "!" yedegi). EVENT LOG basligiyla sol
            // kenar hizali: kart 26 + ic bosluk 12 + plaka 2 = baslik 26 + 14 = 40.
            Sprite iconSprite = ResolveIconSprite(instance);
            var plateObj = new GameObject("IconPlate", typeof(RectTransform), typeof(Image));
            plateObj.transform.SetParent(rowObj.transform, false);
            var plateRect = plateObj.GetComponent<RectTransform>();
            plateRect.anchorMin = new Vector2(0f, 0.5f);
            plateRect.anchorMax = new Vector2(0f, 0.5f);
            plateRect.pivot = new Vector2(0f, 0.5f);
            plateRect.anchoredPosition = new Vector2(IconPlateX, 0f);
            plateRect.sizeDelta = new Vector2(IconPlateSize, IconPlateSize);
            var plateImage = plateObj.GetComponent<Image>();
            plateImage.color = IconPlateColor;
            plateImage.raycastTarget = false;
            var plateFrame = plateObj.AddComponent<Outline>();
            plateFrame.effectColor = IconFrameColor;
            plateFrame.effectDistance = new Vector2(RowFrameThickness, -RowFrameThickness);
            plateFrame.useGraphicAlpha = false;

            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(plateObj.transform, false);
            var iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(IconSize, IconSize);
            var iconImage = iconObj.GetComponent<Image>();
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            if (iconSprite != null)
            {
                iconImage.sprite = iconSprite;
                iconImage.color = Color.white;
            }
            else
            {
                iconImage.color = new Color(1f, 1f, 1f, 0f);
                var markObj = new GameObject("Mark", typeof(RectTransform));
                markObj.transform.SetParent(plateObj.transform, false);
                var markRect = markObj.GetComponent<RectTransform>();
                markRect.anchorMin = Vector2.zero;
                markRect.anchorMax = Vector2.one;
                markRect.offsetMin = Vector2.zero;
                markRect.offsetMax = Vector2.zero;
                var mark = markObj.AddComponent<TextMeshProUGUI>();
                mark.text = FallbackGlyphText;
                mark.fontSize = 30f;
                mark.alignment = TextAlignmentOptions.Center;
                mark.verticalAlignment = VerticalAlignmentOptions.Middle;
                mark.color = FallbackGlyphColor;
                mark.raycastTarget = false;
                UiFontRegistry.ApplyBold(mark);
            }

            var captionObj = new GameObject("Caption", typeof(RectTransform));
            captionObj.transform.SetParent(rowObj.transform, false);
            var captionRect = captionObj.GetComponent<RectTransform>();
            captionRect.anchorMin = Vector2.zero;
            captionRect.anchorMax = Vector2.one;
            captionRect.offsetMin = new Vector2(CaptionLeft, 0f);
            captionRect.offsetMax = new Vector2(-8f, 0f);
            var caption = captionObj.AddComponent<TextMeshProUGUI>();
            caption.text = label;
            // BUG-R7: olay etiketi okunur ve kesilmez — 20 px SemiBold koyu
            // mürekkep, gerekirse 13 px'e kadar tek satırda kucultur.
            caption.fontSize = 20f;
            caption.fontSizeMax = 20f;
            caption.fontSizeMin = 13f;
            caption.enableAutoSizing = true;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.overflowMode = TextOverflowModes.Ellipsis;
            caption.alignment = TextAlignmentOptions.Left;
            caption.verticalAlignment = VerticalAlignmentOptions.Middle;
            caption.color = resolved ? ResolvedCaptionColor : CaptionColor;
            caption.raycastTarget = false;
            UiFontRegistry.ApplySemiBold(caption);

            // Hover altin halkasi: 3 px parlak altin kenarlar; varsayilan gizli,
            // satira gelince gorunur (tiklanabilirlik affordu).
            var hoverRing = new GameObject("HoverRing", typeof(RectTransform));
            hoverRing.transform.SetParent(rowObj.transform, false);
            var ringRect = hoverRing.GetComponent<RectTransform>();
            ringRect.anchorMin = Vector2.zero;
            ringRect.anchorMax = Vector2.one;
            ringRect.offsetMin = Vector2.zero;
            ringRect.offsetMax = Vector2.zero;
            CreateRingBar(hoverRing.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, HoverRingThickness));
            CreateRingBar(hoverRing.transform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, HoverRingThickness));
            CreateRingBar(hoverRing.transform, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 0.5f), new Vector2(HoverRingThickness, 0f));
            CreateRingBar(hoverRing.transform, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(1f, 0.5f), new Vector2(HoverRingThickness, 0f));
            hoverRing.SetActive(false);
            _hoverRingByInstance[rowKey] = hoverRing;

            if (!resolved)
            {
                var trigger = rowObj.AddComponent<EventTrigger>();
                var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enter.callback.AddListener(delegate { if (hoverRing != null) hoverRing.SetActive(true); });
                trigger.triggers.Add(enter);
                var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exit.callback.AddListener(delegate { if (hoverRing != null) hoverRing.SetActive(false); });
                trigger.triggers.Add(exit);
            }

            _iconByInstance[rowKey] = rowObj;
        }

        private static void CreateRingBar(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 sizeDelta)
        {
            var bar = new GameObject(name, typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(parent, false);
            var rect = bar.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = sizeDelta;
            var img = bar.GetComponent<Image>();
            img.color = RowHoverRingColor;
            img.raycastTarget = false;
        }

        private void UpdateCaption(GameObject row, EventInstanceState instance)
        {
            if (row == null) return;
            Transform captionTransform = row.transform.Find("Caption");
            TextMeshProUGUI caption = captionTransform != null
                ? captionTransform.GetComponent<TextMeshProUGUI>()
                : row.GetComponentInChildren<TextMeshProUGUI>(true);
            if (caption != null) caption.text = LabelFor(instance);
        }

        // EventManager.EventCards SO listesinde olay kartini bulup baglanmis
        // ikonu doner: once kart Id eslesmesi, sonra tanim IconId eslesmesi.
        // Kart listesi yoksa / ikon baglanmamissa null (metin yedegi).
        private Sprite ResolveIconSprite(EventInstanceState instance)
        {
            if (_eventManager == null || _eventManager.EventCards == null || instance == null) return null;
            var cards = _eventManager.EventCards;
            for (int i = 0; i < cards.Count; i++)
            {
                EventCard card = cards[i];
                if (card != null && card.IconSprite != null && card.Id == instance.EventDefinitionId)
                {
                    return card.IconSprite;
                }
            }
            ExtendedEventDefinitionData def = _eventManager.GetDefinition(instance.EventDefinitionId);
            if (def != null && !string.IsNullOrEmpty(def.IconId))
            {
                for (int i = 0; i < cards.Count; i++)
                {
                    EventCard card = cards[i];
                    if (card != null && card.IconSprite != null && card.IconId == def.IconId)
                    {
                        return card.IconSprite;
                    }
                }
            }
            return null;
        }

        private string LabelFor(EventInstanceState instance)
        {
            string title = TitleFor(instance);
            if (instance.SecondsToEscalate > 0f)
            {
                return title + " (" + Mathf.CeilToInt(instance.SecondsToEscalate) + "s)";
            }
            return title;
        }
    }

    /// <summary>
    /// FIX-23 (r10 / VP10-05) + FIX-25b (r14): dünya olay pini için 1920×1080
    /// sınır kutusu. Pin 46×46 px (44–48 nabız aralığı), HUD/panel
    /// dikdörtgenleriyle çakışmaz. Koordinatlar sol-üst orijinli (x sağa, y aşağı).
    /// </summary>
    public static class InstantEventPinLayout
    {
        public const float PinSize = InstantEventBar.WorldPinSize;
        public const float SafeMargin = 24f;
        public const float TopSafe = 112f;
        public const float BottomSafe = 988f;
        public const float Gap = 10f;

        private static Rect[] _blockers;

        // Domain Reload kapalıyken önbellek bir sonraki Play'e taşınmasın.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _blockers = null;
        }

        public static Rect[] Blockers()
        {
            if (_blockers != null) return _blockers;
            _blockers = new Rect[]
            {
                HudLayout.CapsuleGroupRect(),
                HudLayout.LicensedBadgeRect(),
                HudLayout.CityRankBadgeRect(),
                HudLayout.ObjectivesCardRect(),
                HudLayout.EventLogCardRect(HudLayout.EventLogVisibleRows),
                HudLayout.PlanPanelRect(),
                HudLayout.BuildActionBarRect(),
                HudLayout.TutorialVenueBubbleRectFor(HudLayout.TutorialVenueBubbleMaxHeight),
                HudLayout.SideChromeButtonRect(0),
                HudLayout.SideChromeButtonRect(1),
                HudLayout.ToolbarRect(),
                HudLayout.SpeedBarRect()
            };
            return _blockers;
        }

        /// <summary>Pin merkezine göre 40×40 kareyi güvenli alana/engellere çeker.</summary>
        public static Rect ResolveRect(float anchorScreenX, float anchorScreenY)
        {
            return ResolveRect(anchorScreenX, anchorScreenY, Blockers());
        }

        public static Rect ResolveRect(float anchorScreenX, float anchorScreenY, Rect[] blockers)
        {
            var desired = new Rect(anchorScreenX - PinSize * 0.5f, anchorScreenY - PinSize * 0.5f,
                PinSize, PinSize);
            return Resolve(desired, blockers);
        }

        /// <summary>
        /// FIX-25b (r14 / BUG-R14-03): sol-alt çapalı pin için WorldPinsRoot
        /// yerel anchoredPosition değeri. screenRefRect 1920x1080 referans
        /// uzayında sol-üst orijinli pin dikdörtgenidir; kök dikdörtgeni hangi
        /// Canvas ölçeğinde olursa olsun oranla eşlenir ve pin yarım boyu kadar
        /// içeride kalacak şekilde kırpılır (ekran dışına taşmaz).
        /// </summary>
        public static Vector2 RootLocalPosition(Rect rootRect, Rect screenRefRect, float pinSize)
        {
            float rootWidth = rootRect.width > 0.5f ? rootRect.width : HudLayout.ReferenceWidth;
            float rootHeight = rootRect.height > 0.5f ? rootRect.height : HudLayout.ReferenceHeight;
            float refW = HudLayout.ReferenceWidth;
            float refH = HudLayout.ReferenceHeight;
            float centerRefX = screenRefRect.x + screenRefRect.width * 0.5f;
            float centerRefY = screenRefRect.y + screenRefRect.height * 0.5f;
            float half = Mathf.Max(1f, pinSize) * 0.5f;
            float x = Mathf.Clamp(centerRefX / refW * rootWidth, half, Mathf.Max(half, rootWidth - half));
            float y = Mathf.Clamp((1f - centerRefY / refH) * rootHeight, half,
                Mathf.Max(half, rootHeight - half));
            return new Vector2(x, y);
        }

        /// <summary>
        /// FIX-25c (r15): Kameranın WorldToScreenPoint çıktısını (piksel, sol-alt
        /// orijinli) 1920x1080 referans ekranına (sol-üst orijinli) çevirir.
        /// Ölçek için Screen.width/height değil kameranın gerçek piksel dikdörtgeni
        /// (RenderTexture hedefi veya pixelRect) kullanılır; böylece yakalama
        /// RenderTexture'ı ile Game view çözünürlüğü farklıyken de hedef nokta
        /// aynı referans koordinata düşer.
        /// </summary>
        public static Vector2 CameraScreenToReference(Vector2 cameraScreenPoint, Rect cameraPixelRect)
        {
            float w = cameraPixelRect.width > 0.5f ? cameraPixelRect.width : HudLayout.ReferenceWidth;
            float h = cameraPixelRect.height > 0.5f ? cameraPixelRect.height : HudLayout.ReferenceHeight;
            float nx = (cameraScreenPoint.x - cameraPixelRect.x) / w;
            float ny = (cameraScreenPoint.y - cameraPixelRect.y) / h;
            return new Vector2(nx * HudLayout.ReferenceWidth, (1f - ny) * HudLayout.ReferenceHeight);
        }

        /// <summary>
        /// FIX-25c (r15): RootLocalPosition'ın tersi — pin anchoredPosition
        /// değerinden 1920x1080 referans ekranında pin dikdörtgenini geri üretir.
        /// Birim testte ekran koordinatı = hedef koordinatı kanıtı için kullanılır.
        /// </summary>
        public static Rect ReferenceRectFromRootLocal(Rect rootRect, Vector2 anchoredPosition, float pinSize)
        {
            float rootWidth = rootRect.width > 0.5f ? rootRect.width : HudLayout.ReferenceWidth;
            float rootHeight = rootRect.height > 0.5f ? rootRect.height : HudLayout.ReferenceHeight;
            float cx = anchoredPosition.x / rootWidth * HudLayout.ReferenceWidth;
            float cyTop = (1f - anchoredPosition.y / rootHeight) * HudLayout.ReferenceHeight;
            return new Rect(cx - pinSize * 0.5f, cyTop - pinSize * 0.5f, pinSize, pinSize);
        }

        /// <summary>
        /// Ortografik kamera için dünya noktasını 1920x1080 referans ekranına
        /// (sol-üst orijinli) yansıtır; kamera dikdörtgeni piksel çözünürlüğünden
        /// bağımsızdır. Birim testlerde gerçek kamera ayarlarıyla hedef doğrulaması.
        /// </summary>
        public static Vector2 OrthographicWorldToReference(Vector3 world, Vector3 cameraPosition,
            float orthographicSize, float aspect)
        {
            float halfHeight = Mathf.Max(0.001f, orthographicSize);
            float halfWidth = halfHeight * Mathf.Max(0.001f, aspect);
            float nx = (world.x - cameraPosition.x) / (halfWidth * 2f) + 0.5f;
            float ny = (world.y - cameraPosition.y) / (halfHeight * 2f) + 0.5f;
            return new Vector2(nx * HudLayout.ReferenceWidth, (1f - ny) * HudLayout.ReferenceHeight);
        }

        public static Rect Resolve(Rect desired, Rect[] blockers)
        {
            float minX = SafeMargin;
            float maxX = HudLayout.ReferenceWidth - SafeMargin - PinSize;
            float minY = TopSafe;
            float maxY = BottomSafe - PinSize;
            var clamped = new Rect(
                Mathf.Clamp(desired.x, minX, maxX),
                Mathf.Clamp(desired.y, minY, maxY),
                PinSize, PinSize);
            if (blockers == null || blockers.Length == 0) return clamped;
            if (!OverlapsAny(clamped, blockers)) return clamped;
            float desiredCx = desired.x + PinSize * 0.5f;
            float desiredCy = desired.y + PinSize * 0.5f;
            bool found = false;
            Rect best = clamped;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < blockers.Length; i++)
            {
                Rect b = blockers[i];
                float aboveY = b.y - Gap - PinSize;
                float belowY = b.y + b.height + Gap;
                float leftX = b.x - Gap - PinSize;
                float rightX = b.x + b.width + Gap;
                float[] xs = { clamped.x, b.x, b.x + b.width - PinSize };
                float[] ys = { clamped.y, b.y, b.y + b.height - PinSize };
                for (int k = 0; k < xs.Length; k++)
                {
                    ConsiderCandidate(xs[k], aboveY, minX, maxX, minY, maxY, blockers,
                        desiredCx, desiredCy, ref found, ref best, ref bestDistance);
                    ConsiderCandidate(xs[k], belowY, minX, maxX, minY, maxY, blockers,
                        desiredCx, desiredCy, ref found, ref best, ref bestDistance);
                }
                for (int k = 0; k < ys.Length; k++)
                {
                    ConsiderCandidate(leftX, ys[k], minX, maxX, minY, maxY, blockers,
                        desiredCx, desiredCy, ref found, ref best, ref bestDistance);
                    ConsiderCandidate(rightX, ys[k], minX, maxX, minY, maxY, blockers,
                        desiredCx, desiredCy, ref found, ref best, ref bestDistance);
                }
                ConsiderCandidate(leftX, aboveY, minX, maxX, minY, maxY, blockers,
                    desiredCx, desiredCy, ref found, ref best, ref bestDistance);
                ConsiderCandidate(rightX, aboveY, minX, maxX, minY, maxY, blockers,
                    desiredCx, desiredCy, ref found, ref best, ref bestDistance);
                ConsiderCandidate(leftX, belowY, minX, maxX, minY, maxY, blockers,
                    desiredCx, desiredCy, ref found, ref best, ref bestDistance);
                ConsiderCandidate(rightX, belowY, minX, maxX, minY, maxY, blockers,
                    desiredCx, desiredCy, ref found, ref best, ref bestDistance);
            }
            return found ? best : clamped;
        }

        private static void ConsiderCandidate(float x, float y, float minX, float maxX,
            float minY, float maxY, Rect[] blockers, float desiredCx, float desiredCy,
            ref bool found, ref Rect best, ref float bestDistance)
        {
            var candidate = new Rect(Mathf.Clamp(x, minX, maxX), Mathf.Clamp(y, minY, maxY), PinSize, PinSize);
            if (OverlapsAny(candidate, blockers)) return;
            float cx = candidate.x + PinSize * 0.5f;
            float cy = candidate.y + PinSize * 0.5f;
            float dx = cx - desiredCx;
            float dy = cy - desiredCy;
            float distance = dx * dx + dy * dy;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = candidate;
                found = true;
            }
        }

        public static bool OverlapsAny(Rect rect, Rect[] blockers)
        {
            for (int i = 0; i < blockers.Length; i++)
            {
                if (rect.x < blockers[i].x + blockers[i].width
                    && rect.x + rect.width > blockers[i].x
                    && rect.y < blockers[i].y + blockers[i].height
                    && rect.y + rect.height > blockers[i].y)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
