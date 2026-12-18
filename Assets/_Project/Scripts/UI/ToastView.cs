using System;
using System.Collections.Generic;
using System.Text;
using HouseEdge.Core;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>Toast türü (H-24): her türün kendi rengi vardır.</summary>
    public enum ToastKind
    {
        Info = 0,
        Warning = 1,
        Error = 2,
        Success = 3
    }

    /// <summary>
    /// H-24: ardışık toast'lar birbirini ezmez; FIFO kuyrukta sıralanır,
    /// en çok <see cref="MaxVisible"/> mesaj görünür, her biri ekrana
    /// geldiği andan itibaren <see cref="DisplaySeconds"/> saniye kalır.
    /// Saf C# sınıfı: Unity bağımlılığı yoktur, EditMode testlerinde
    /// sahte zamanla doğrudan sürülür.
    /// </summary>
    public class ToastQueue
    {
        public const int MaxVisible = 3;
        public const float DisplaySeconds = 3.5f;
        public const int MaxQueued = 12;

        private sealed class Entry
        {
            public string Text;
            public ToastKind Kind;
            public float ShownAt = -1f; // -1: henüz görünür değil (kuyrukta)
            public float Duration = DisplaySeconds;
        }

        private readonly List<Entry> _entries = new List<Entry>();

        public int Count { get { return _entries.Count; } }

        /// <summary>Kuyrukta (görünür olmayan) bekleyen mesaj sayısı.</summary>
        public int PendingCount
        {
            get { return Math.Max(0, _entries.Count - VisibleCount); }
        }

        public int VisibleCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _entries.Count; i++)
                {
                    if (_entries[i].ShownAt >= 0f) n++;
                    else break;
                }
                return n;
            }
        }

        /// <summary>
        /// FIX-25 (r11 / BUG-R11-02): iki toast aynı sayılırken büyük/küçük harf,
        /// baştaki/sondaki ve içteki fazla boşluklar yok sayılır. Görünür veya
        /// kuyrukta aynı normalize metin varsa yeni satır açılmaz; süre tazelenir.
        /// </summary>
        public static string NormalizeKey(string message)
        {
            if (string.IsNullOrEmpty(message)) return "";
            var builder = new StringBuilder(message.Length);
            bool pendingSpace = false;
            for (int i = 0; i < message.Length; i++)
            {
                char c = message[i];
                if (char.IsWhiteSpace(c))
                {
                    if (builder.Length > 0) pendingSpace = true;
                    continue;
                }
                if (pendingSpace)
                {
                    builder.Append(' ');
                    pendingSpace = false;
                }
                builder.Append(char.ToLowerInvariant(c));
            }
            return builder.ToString();
        }

        /// <summary>
        /// Mesajı kuyruğa ekler; boş metin yok sayılır. Boşluk varsa hemen görünür olur.
        /// FIX-17 (BUG-R10-02) + FIX-25 (BUG-R11-02): normalize metin kuyrukta/ekranda
        /// varsa yeni satır açılmaz; görünürdeki mesajın süresi baştan başlar.
        /// </summary>
        public void Enqueue(string message, ToastKind kind, float now)
        {
            if (string.IsNullOrEmpty(message)) return;
            Tick(now);
            string key = NormalizeKey(message);
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry existing = _entries[i];
                if (NormalizeKey(existing.Text) != key) continue;
                existing.Text = message;
                existing.Kind = kind;
                existing.Duration = DisplaySeconds;
                if (existing.ShownAt >= 0f) existing.ShownAt = now;
                return;
            }
            _entries.Add(new Entry { Text = message, Kind = kind });
            // Koruma: sınırsız yığılma olmasın; en eski bekleyen mesaj düşer.
            while (_entries.Count > MaxQueued)
            {
                int drop = VisibleCount;
                if (drop >= _entries.Count) break;
                _entries.RemoveAt(drop);
            }
            Promote(now);
        }

        /// <summary>Görünür veya kuyrukta aynı normalize metin var mı?</summary>
        public bool ContainsNormalized(string message)
        {
            if (string.IsNullOrEmpty(message)) return false;
            string key = NormalizeKey(message);
            for (int i = 0; i < _entries.Count; i++)
            {
                if (NormalizeKey(_entries[i].Text) == key) return true;
            }
            return false;
        }

        /// <summary>
        /// FIX-11 (r10) + FIX-25 (r11) + FIX-25b (r14 / BUG-R14-02): tek mesaj
        /// kuralı — kuyruktaki ve görünür tüm toast'ları atıp yalnız verilen mesajı
        /// gösterir (yerleştirme geri bildirimi üst üste birikmez, son mesaj
        /// öncekini değiştirir). Normal kuyrukta/ekranda aynı normalize metin varsa
        /// o kayıt birleştirilir (tek satır kalır) ve süresi baştan başlar.
        /// </summary>
        public void EnqueueReplacement(string message, ToastKind kind, float now, float durationSeconds = DisplaySeconds)
        {
            if (string.IsNullOrEmpty(message)) return;
            float duration = durationSeconds > 0f ? durationSeconds : DisplaySeconds;
            string key = NormalizeKey(message);
            Entry merged = null;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (NormalizeKey(_entries[i].Text) == key)
                {
                    merged = _entries[i];
                    break;
                }
            }
            _entries.Clear();
            if (merged != null)
            {
                merged.Text = message;
                merged.Kind = kind;
                merged.ShownAt = now;
                merged.Duration = duration;
                _entries.Add(merged);
                return;
            }
            _entries.Add(new Entry { Text = message, Kind = kind, ShownAt = now, Duration = duration });
        }

        /// <summary>Süresi dolan görünür mesajları kaldırır, sıradakileri ekrana alır.</summary>
        public void Tick(float now)
        {
            for (int i = 0; i < _entries.Count;)
            {
                Entry e = _entries[i];
                if (e.ShownAt >= 0f && now - e.ShownAt >= e.Duration)
                {
                    _entries.RemoveAt(i);
                }
                else
                {
                    i++;
                }
            }
            Promote(now);
        }

        private void Promote(float now)
        {
            int visible = VisibleCount;
            for (int i = 0; i < _entries.Count && visible < MaxVisible; i++)
            {
                if (_entries[i].ShownAt < 0f)
                {
                    _entries[i].ShownAt = now;
                    visible++;
                }
            }
        }

        /// <summary>Görünür mesajlar (en eski önce). Tick(now) sonrası çağrılır.</summary>
        public List<ToastQueueItem> Visible(float now)
        {
            Tick(now);
            var result = new List<ToastQueueItem>();
            for (int i = 0; i < _entries.Count && _entries[i].ShownAt >= 0f; i++)
            {
                result.Add(new ToastQueueItem(_entries[i].Text, _entries[i].Kind));
            }
            return result;
        }

        public void Clear()
        {
            _entries.Clear();
        }
    }

    /// <summary>Görünür bir toast mesajı (metin + tür).</summary>
    public struct ToastQueueItem
    {
        public readonly string Text;
        public readonly ToastKind Kind;

        public ToastQueueItem(string text, ToastKind kind)
        {
            Text = text;
            Kind = kind;
        }
    }

    /// <summary>
    /// GameSession.ToastRequested metinlerini ekranda gösterir (ARCH §7).
    /// H-24: mesajlar <see cref="ToastQueue"/> ile sıralıdır (en çok 3
    /// görünür); tür rengi metne uygulanır. GameSession yalnız düz metin
    /// yayınladığı için tür metinden sınıflanır (<see cref="Classify"/>);
    /// doğrudan çağıranlar <see cref="Show(string, ToastKind)"/> kullanabilir.
    /// </summary>
    public class ToastView : MonoBehaviour
    {
        // Modal/kart açıkken toast sağdaki güvenli şeride çekilir (BUG-R7-03).
        // Adlar mevcut prefab/scriptlerden doğrulandı:
        //  - FIX-1 host: prefab kökü "MiniGameHostPanel", panel çocuğu "MiniGamePanel"
        //  - FIX-2 cutscene: prefab kökü "CutscenePanel" (CutscenePlayer kökte, panel çocuğu yok)
        //  - FIX-5 gazete/telefon: "NewspaperPanel"/"NewspaperSheet", "PhoneCallPanel"/"PhoneSheet"
        //  - sokak mini masası: "TablePanel"; diğer modallar: ShopPanel, StaffPanel, ReportPanel,
        //    CardPanel, RankingPanelRoot, SlotsPanel, SettingsPanel, SummaryPanel.
        private static readonly string[] ModalRootNames =
        {
            "ShopPanel", "StaffPanel", "ReportPanel", "CardPanel", "RankingPanelRoot",
            "SlotsPanel", "SettingsPanel", "SummaryPanel",
            "MiniGameHostPanel", "MiniGamePanel", "TablePanel",
            "CutscenePanel", "NewspaperPanel", "NewspaperSheet",
            "PhoneCallPanel", "PhoneSheet",
            // FIX-14: sokakta yakalanma kartı tam ekran bir panel; yan düğmeler
            // ve toast bu açıkken de modal kuralına tabidir.
            "CaughtPanel"
        };

        public static bool IsModalRootName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            for (int i = 0; i < ModalRootNames.Length; i++)
            {
                if (ModalRootNames[i] == name) return true;
            }
            // FIX-17: modal kök adları (panel değil, prefab kökü) da engelleyici
            // sayılır; rapor/karar/gardırop/sıralama/duraklatma birleşik kontrol.
            switch (name)
            {
                case "DecisionEventCard":
                case "NightReportPanel":
                case "WardrobeShopPanel":
                case "RankingPanel":
                case "PauseSettingsPanel":
                case "InstantEventCard":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// FIX-17: modal açıkken toast tamamen gizlenir (öğretici balonu gibi);
        /// böylece modal/karartma üstüne binen bildirim veya başlık örtmesi olmaz.
        /// </summary>
        public static bool ShouldShowToastPanel(bool hasVisibleMessages, bool blockingModalOpen)
        {
            return hasVisibleMessages && !blockingModalOpen;
        }

        /// <summary>
        /// FIX-7 (BUG-R8-03 kök nedeni): StaffPanel gibi kendi panelini gizleyip kök
        /// nesnesi aktif kalan sarmalayıcılar eskiden "modal açık" sanılıyor ve toast
        /// Venue'da PLAN panelinin üstündeki sağ şeride kaçıyordu. Bir modal ancak
        /// hiyerarşide aktif VE en az bir etkin grafik çocuğu (görünür panel/dim)
        /// varsa açık sayılır.
        /// </summary>
        public static bool IsModalVisible(Transform candidate)
        {
            if (candidate == null || !candidate.gameObject.activeInHierarchy) return false;
            Graphic[] graphics = candidate.GetComponentsInChildren<Graphic>(false);
            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic graphic = graphics[i];
                if (graphic != null && graphic.enabled && graphic.color.a > 0.01f) return true;
            }
            return false;
        }

        private readonly List<TextMeshProUGUI> _slots = new List<TextMeshProUGUI>();
        private readonly ToastQueue _queue = new ToastQueue();
        // UI-G3 ikonlu bildirim satırları: her toast kendi krem kartında, solda
        // renkli madalyon (tik/i/!/x) ve altın sol çizgi; 150 ms fade + slide.
        private readonly List<GameObject> _rowObjects = new List<GameObject>();
        private readonly List<RectTransform> _rowRects = new List<RectTransform>();
        private readonly List<RectTransform> _rowSlides = new List<RectTransform>();
        private readonly List<CanvasGroup> _rowGroups = new List<CanvasGroup>();
        private readonly List<Image> _rowCards = new List<Image>();
        private readonly List<Image> _rowAccents = new List<Image>();
        private readonly List<Image> _rowMedals = new List<Image>();
        private readonly List<Image> _rowGlyphs = new List<Image>();
        private readonly float[] _rowShownAt = { -1f, -1f, -1f };
        private readonly string[] _rowKeys = { "", "", "" };
        private bool _panelImageCaptured;
        private GameObject _panel;
        private RectTransform _panelRect;
        private GameSession _session;
        private bool _subscribed;
        private bool _hasLayout;
        private HudLayout.ToastPlacement _lastPlacement;
        // FIX-11 (r10): yerleştirme geri bildirimi tek mesajlık kart modu.
        private bool _singleMode;
        private string _singleText = "";
        // R15 (BUG-R15-02): her görünür satırın gerçek satır sayısı (1..2); kart
        // yüksekliği buna göre büyür, metin asla ellipsis ile kesilmez.
        private readonly int[] _lineCounts = { 1, 1, 1 };
        private string _lastLayoutKey = "";
        private bool _modalWasBlocked;

        public ToastQueue Queue { get { return _queue; } }
        public bool IsSingleMode { get { return _singleMode; } }

        private static ToastView _active;

        /// <summary>Sahnedeki etkin ToastView (yerleştirme geri bildirimi yönlendirmesi için).</summary>
        public static ToastView Active { get { return _active; } }

        /// <summary>
        /// FIX-11 (r10): yerleştirme geri bildirimini tek mesajlık karta yönlendirir.
        /// Etkin ToastView yoksa false döner (çağıran normal toast'a düşer).
        /// </summary>
        public static bool RequestPlacementMessage(string message)
        {
            if (_active == null || string.IsNullOrEmpty(message)) return false;
            _active.ShowPlacementMessage(message);
            return true;
        }

        public void Bind(GameSession session)
        {
            Unsubscribe();
            _session = session;
            Subscribe();
        }

        private void Awake()
        {
            ResolveSlots();
            ResolvePanel();
            // Kökü kapatmak OnDisable ile aboneliği de düşürür; yalnız
            // görsel panel gizlenir, kök aktif kalır (Update kuyruğu sürer).
            SetPanelVisible(false);
        }

        private void OnEnable()
        {
            _active = this;
            if (_session == null) _session = GameSession.Instance;
            ResolveSlots();
            Subscribe();
            RefreshView();
        }

        private void OnDisable()
        {
            if (_active == this) _active = null;
            Unsubscribe();
            _queue.Clear();
            _singleMode = false;
            _modalWasBlocked = false;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            int before = _queue.Count;
            _queue.Tick(now);
            // FIX-17: modal açıkken bildirim gizli; süreler yine işler (eski
            // mesajlar modal arkasında birikip sonradan geri gelmez).
            if (_queue.Count == 0)
            {
                _singleMode = false;
                _modalWasBlocked = false;
                SetPanelVisible(false);
                return;
            }
            if (IsBlockingModalOpen())
            {
                _modalWasBlocked = true;
                SetPanelVisible(false);
                return;
            }
            bool justUnblocked = _modalWasBlocked;
            _modalWasBlocked = false;
            // R15: yerleşim anahtarı (konum + mod + satır sayıları) değişince yeniden kur.
            bool layoutChanged = CurrentPlacement() != _lastPlacement;
            if (_queue.Count != before || layoutChanged || justUnblocked) RefreshView();
            UpdateRowAnimations(now);
        }

        /// <summary>Yeni satır 150 ms fade + 8 px slide ile belirir (mevcut desen).</summary>
        private void UpdateRowAnimations(float now)
        {
            for (int i = 0; i < _rowObjects.Count; i++)
            {
                if (_rowObjects[i] == null || !_rowObjects[i].activeSelf) continue;
                float shownAt = _rowShownAt[i];
                if (shownAt < 0f) continue;
                float p = Mathf.Clamp01((now - shownAt) / HudLayout.ToastFadeSeconds);
                float eased = 1f - (1f - p) * (1f - p) * (1f - p);
                if (_rowGroups[i] != null) _rowGroups[i].alpha = eased;
                if (_rowSlides[i] != null)
                {
                    _rowSlides[i].anchoredPosition =
                        new Vector2((1f - eased) * HudLayout.ToastSlideInPixels, 0f);
                }
            }
        }

        private void Subscribe()
        {
            if (_session == null || _subscribed) return;
            _session.ToastRequested += Show;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (_session == null || !_subscribed) return;
            _session.ToastRequested -= Show;
            _subscribed = false;
        }

        public void Show(string message)
        {
            Show(message, Classify(message));
        }

        public void Show(string message, ToastKind kind)
        {
            if (string.IsNullOrEmpty(message)) return;
            ResolveSlots();
            // FIX-25b (r14): aynı mesaj hem tek-mesaj (yerleştirme) yolundan hem
            // normal kuyruktan gelirse tek satır kalır; tek-mesaj modu korunur ve
            // süre tazelenir (kart zıplamaz, ikinci satır oluşmaz).
            if (_singleMode && _queue.ContainsNormalized(message))
            {
                _queue.EnqueueReplacement(message, kind, Time.unscaledTime, ToastQueue.DisplaySeconds);
                RefreshView();
                return;
            }
            _singleMode = false;
            _queue.Enqueue(message, kind, Time.unscaledTime);
            RefreshView();
        }

        /// <summary>
        /// FIX-11 (r10): yerleştirme/taşıma geri bildirimi — önceki mesajı değiştiren
        /// tek krem kart (kuyruk yok, 18 px lacivert metin, 3 sn). Etkileşimi engellemez.
        /// </summary>
        public void ShowPlacementMessage(string message)
        {
            ShowSingle(message, ToastKind.Info, HudLayout.SingleToastDuration);
        }

        /// <summary>Tek mesajlık, öncekini ezen toast (kuyruk biriktirmez).</summary>
        public void ShowSingle(string message, ToastKind kind, float durationSeconds)
        {
            if (string.IsNullOrEmpty(message)) return;
            ResolveSlots();
            _singleMode = true;
            _queue.EnqueueReplacement(message, kind, Time.unscaledTime, durationSeconds);
            RefreshView();
        }

        private void RefreshView()
        {
            List<ToastQueueItem> visible = _queue.Visible(Time.unscaledTime);
            bool show = ShouldShowToastPanel(visible.Count > 0, IsBlockingModalOpen());
            if (!show)
            {
                if (visible.Count == 0) _singleMode = false;
                SetPanelVisible(false);
                return;
            }
            _singleText = _singleMode && visible.Count > 0 ? visible[0].Text : "";
            int shownCount = _singleMode ? 1 : visible.Count;
            float panelWidth = HudLayout.ToastRect(CurrentPlacement()).width;
            // 1) Metinleri ve türleri ata; her satırın gerçek satır sayısını TMP ile ölç.
            for (int i = 0; i < _slots.Count; i++)
            {
                TextMeshProUGUI slot = _slots[i];
                if (slot == null) continue;
                if (i < shownCount)
                {
                    string text = visible[i].Text;
                    UiLookup.SetText(slot, text);
                    slot.color = KindColor(_singleMode ? ToastKind.Info : visible[i].Kind);
                    slot.fontSizeMax = HudLayout.ToastRowFontSize;
                    slot.fontSizeMin = HudLayout.ToastRowFontSizeMin;
                    slot.textWrappingMode = TextWrappingModes.Normal;
                    // Ellipsis YOK: uzun mesaj 2 satıra sarılır, kart yüksekliği büyür;
                    // 2 satıra sığmayan aşırı uzun metin yazı boyutunu küçültür (18→14).
                    slot.overflowMode = TextOverflowModes.Overflow;
                    slot.alignment = TextAlignmentOptions.Left;
                    slot.lineSpacing = 0f;
                    _lineCounts[i] = MeasureLineCount(slot, text, panelWidth);
                    slot.enableAutoSizing = true;
                    slot.fontSize = HudLayout.ToastRowFontSize;
                }
                else
                {
                    UiLookup.SetText(slot, "");
                    _lineCounts[i] = 1;
                }
            }
            // 2) Panel yüksekliği + satır konumları (satır sayısına göre büyür).
            UpdateLayout(shownCount);
            SetPanelVisible(true);
            for (int i = 0; i < _slots.Count; i++)
            {
                TextMeshProUGUI slot = _slots[i];
                if (slot == null) continue;
                SetRowVisible(i, i < shownCount);
                if (i < shownCount)
                {
                    ApplyRowKind(i, _singleMode ? ToastKind.Info : visible[i].Kind, visible[i].Text);
                    slot.gameObject.SetActive(true);
                }
                else
                {
                    slot.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>
        /// Metnin 18 px Barlow SemiBold ile kartın metin alanında kaç satıra sığdığı
        /// (1 veya 2). TMP'nin gerçek tercih edilen yüksekliği ölçülür; satır sayısı
        /// satır kartının yüksekliğini belirler (1 satır 44, 2 satır 50 px).
        /// </summary>
        private int MeasureLineCount(TextMeshProUGUI slot, string text, float panelWidth)
        {
            if (slot == null || string.IsNullOrEmpty(text)) return 1;
            float width = HudLayout.ToastTextWidth(panelWidth);
            slot.enableAutoSizing = false;
            slot.fontSize = HudLayout.ToastRowFontSize;
            slot.textWrappingMode = TextWrappingModes.Normal;
            slot.overflowMode = TextOverflowModes.Overflow;
            Vector2 preferred = slot.GetPreferredValues(text, width, 0f);
            if (preferred.y <= 0.01f) return HudLayout.ToastWrapLineCount(text);
            Vector2 oneLine = slot.GetPreferredValues("Ag", width, 0f);
            if (oneLine.y <= 0.01f) return HudLayout.ToastWrapLineCount(text);
            int lines = preferred.y > oneLine.y * 1.45f ? 2 : 1;
            return Mathf.Clamp(lines, 1, HudLayout.ToastMaxLines);
        }

        /// <summary>Satırı görünür/gizli yapar; gizlenen satırın animasyonu sıfırlanır.</summary>
        private void SetRowVisible(int index, bool visible)
        {
            if (index < 0 || index >= _rowObjects.Count) return;
            GameObject row = _rowObjects[index];
            if (row == null) return;
            if (row.activeSelf != visible) row.SetActive(visible);
            if (!visible)
            {
                _rowShownAt[index] = -1f;
                _rowKeys[index] = "";
            }
        }

        /// <summary>
        /// Madalyon ikonu/rengi (başarı yeşil tik, bilgi altın i, uyarı amber !,
        /// hata kırmızı x), altın sol çizgi ve yeni satır animasyonu.
        /// </summary>
        private void ApplyRowKind(int index, ToastKind kind, string text)
        {
            if (index < 0 || index >= _rowObjects.Count) return;
            Color medalColor = UiGameBits.ToastMedalColor(kind);
            if (_rowMedals[index] != null) _rowMedals[index].color = medalColor;
            if (_rowGlyphs[index] != null)
            {
                _rowGlyphs[index].sprite = UiGameBits.Icon(UiGameBits.ToastIcon(kind));
                _rowGlyphs[index].preserveAspect = true;
                _rowGlyphs[index].color = Color.white;
            }
            if (_rowAccents[index] != null) _rowAccents[index].color = UiTheme.Gold400;
            string key = kind + "|" + ToastQueue.NormalizeKey(text);
            if (_rowKeys[index] == key) return;
            _rowKeys[index] = key;
            _rowShownAt[index] = Time.unscaledTime;
            if (_rowGroups[index] != null) _rowGroups[index].alpha = 0f;
        }

        private void SetPanelVisible(bool visible)
        {
            ResolvePanel();
            if (_panel != null && _panel.activeSelf != visible) _panel.SetActive(visible);
        }

        private void ResolvePanel()
        {
            if (_panel == null)
            {
                Transform panel = UiLookup.FindChild(transform, "ToastPanel");
                _panel = panel != null ? panel.gameObject : gameObject;
            }
            if (_panelRect == null && _panel != null) _panelRect = _panel.GetComponent<RectTransform>();
            EnsureNonInteractive();
        }

        /// <summary>
        /// FIX-17: toast hiçbir ekranda tıklamayı engellemez. Panelin kendi
        /// CanvasGroup'u ışınları geçirir; tüm grafiklerin raycastTarget'ı kapalıdır.
        /// </summary>
        private void EnsureNonInteractive()
        {
            if (_panel == null) return;
            CanvasGroup group = _panel.GetComponent<CanvasGroup>();
            if (group == null) group = _panel.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            Graphic[] graphics = _panel.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                if (graphics[i] != null) graphics[i].raycastTarget = false;
            }
        }

        private HudLayout.ToastPlacement CurrentPlacement()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            // r9 (BUG-R9-01): PLAN paneli gorunurken baska bir kokun "modal" sayilmasi
            // toast'i sag seride (PLAN/OPEN NIGHT uzerine) tasıyordu (09/25/26 kareleri).
            // Plan gorunurken host disinda sag serit secilmez; host aciksa modal korunur.
            Transform scope = transform.parent != null ? transform.parent : transform;
            for (int i = 0; i < scope.childCount; i++)
            {
                Transform child = scope.GetChild(i);
                if (child != null && child.name == "PlanPanel" && child.gameObject.activeInHierarchy)
                {
                    Transform host = scope.Find("MiniGameHostPanel");
                    bool hostOpen = host != null && host.gameObject.activeInHierarchy;
                    return hostOpen ? HudLayout.ToastPlacement.ModalColumn : HudLayout.ToastPlacement.LeftColumn;
                }
            }
            return HudLayout.ToastPlacementFor(sceneName, IsBlockingModalOpen());
        }

        private bool IsBlockingModalOpen()
        {
            Transform scope = transform.parent != null ? transform.parent : transform;
            // Tek doğruluk kaynağı: NarrativeModalChrome aynı taramayı kuyruk ve
            // öğretici görünürlüğü için de kullanır.
            return NarrativeModalChrome.IsAnyBlockingModalOpen(scope);
        }

        // Toast panelini seçilen güvenli dikdörtgene oturtur; satır yükseklikleri
        // satır sayısına göre büyür, panel yüksekliği toplamdan gelir (BUG-R15-02).
        private bool UpdateLayout(int shownCount)
        {
            HudLayout.ToastPlacement placement = CurrentPlacement();
            string key = BuildLayoutKey(placement, shownCount);
            if (_hasLayout && key == _lastLayoutKey) return false;
            _lastLayoutKey = key;
            _lastPlacement = placement;
            _hasLayout = true;
            ApplyLayout(placement, shownCount);
            return true;
        }

        /// <summary>Yerleşim anahtarı: konum + mod + görünür satırların satır sayıları.</summary>
        private string BuildLayoutKey(HudLayout.ToastPlacement placement, int shownCount)
        {
            var builder = new StringBuilder(12);
            builder.Append((int)placement).Append(_singleMode ? 's' : 'q');
            int count = Mathf.Clamp(shownCount, 0, _lineCounts.Length);
            for (int i = 0; i < count; i++) builder.Append(_lineCounts[i]);
            return builder.ToString();
        }

        private void ApplyLayout(HudLayout.ToastPlacement placement, int shownCount)
        {
            ResolvePanel();
            EnsureRowDecor();
            ApplySiblingOrder(placement);
            if (_panelRect == null) return;
            Rect r = HudLayout.ToastRect(placement);
            _panelRect.anchorMin = new Vector2(0f, 1f);
            _panelRect.anchorMax = new Vector2(0f, 1f);
            _panelRect.pivot = new Vector2(0f, 1f);
            _panelRect.anchoredPosition = new Vector2(r.x, -r.y);
            int count = _slots.Count <= 0 ? 0 : (_singleMode ? 1 : Mathf.Clamp(shownCount, 1, _slots.Count));
            float panelHeight = HudLayout.ToastPanelHeight(_lineCounts, count);
            _panelRect.sizeDelta = new Vector2(r.width, panelHeight);
            if (count <= 0) return;
            float top = HudLayout.ToastPaddingY;
            for (int i = 0; i < count; i++)
            {
                float rowHeight = HudLayout.ToastRowHeight(_lineCounts[i]);
                LayoutRow(i, top, rowHeight);
                top += rowHeight + HudLayout.ToastSlotSpacing;
            }
        }

        /// <summary>Satır kartını panel içine oturtur (metin/madalyon çocukları esner).</summary>
        private void LayoutRow(int index, float top, float height)
        {
            if (index < 0 || index >= _rowRects.Count) return;
            RectTransform rect = _rowRects[index];
            if (rect == null) return;
            float inset = HudLayout.ToastRowInset;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(inset, -(top + height - inset));
            rect.offsetMax = new Vector2(-inset, -(top + inset));
            if (_rowShownAt[index] < 0f)
            {
                if (_rowGroups[index] != null) _rowGroups[index].alpha = 1f;
                if (index < _rowSlides.Count && _rowSlides[index] != null)
                    _rowSlides[index].anchoredPosition = Vector2.zero;
            }
        }

        /// <summary>
        /// UI-G3: her toast satırı kendi krem kartı + altın sol çizgi + renkli
        /// madalyon taşır. Mevcut ToastTextN nesnesi satırın içine taşınır; kuyruk,
        /// dedup ve modal davranışı aynen korunur.
        /// </summary>
        private void EnsureRowDecor()
        {
            ResolvePanel();
            if (_panel == null) return;
            if (!_panelImageCaptured)
            {
                var panelImage = _panel.GetComponent<Image>();
                if (panelImage != null)
                {
                    Color c = panelImage.color;
                    panelImage.color = new Color(c.r, c.g, c.b, 0f);
                }
                _panelImageCaptured = true;
            }
            if (_rowObjects.Count >= _slots.Count) return;
            for (int i = _rowObjects.Count; i < _slots.Count; i++) BuildRow(i);
        }

        private void BuildRow(int index)
        {
            var rowObj = new GameObject("ToastRow" + (index + 1), typeof(RectTransform), typeof(CanvasGroup));
            rowObj.transform.SetParent(_panel.transform, false);
            var rect = rowObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            var group = rowObj.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            var slideObj = new GameObject("Slide", typeof(RectTransform));
            slideObj.transform.SetParent(rowObj.transform, false);
            var slideRect = slideObj.GetComponent<RectTransform>();
            slideRect.anchorMin = Vector2.zero;
            slideRect.anchorMax = Vector2.one;
            slideRect.offsetMin = Vector2.zero;
            slideRect.offsetMax = Vector2.zero;

            var cardObj = new GameObject("RowCard", typeof(RectTransform), typeof(Image), typeof(Outline));
            cardObj.transform.SetParent(slideObj.transform, false);
            var cardRect = cardObj.GetComponent<RectTransform>();
            cardRect.anchorMin = Vector2.zero;
            cardRect.anchorMax = Vector2.one;
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;
            var cardImage = cardObj.GetComponent<Image>();
            cardImage.sprite = UiGameBits.Rounded(14);
            cardImage.type = Image.Type.Sliced;
            cardImage.color = new Color32(0xFB, 0xF7, 0xEE, 0xFF);
            cardImage.raycastTarget = false;
            var cardOutline = cardObj.GetComponent<Outline>();
            cardOutline.effectDistance = new Vector2(1f, -1f);
            cardOutline.effectColor = new Color(0.79f, 0.64f, 0.36f, 0.55f);
            var cardShadow = cardObj.AddComponent<Shadow>();
            // ART retest12 (09b-09d): kalabalık sahne konuklarının üstünde net okunan
            // krem kart; gölge biraz güçlendirilir, z-sırası PlanPanel'in hemen altında.
            cardShadow.effectColor = new Color(0.10f, 0.14f, 0.20f, 0.34f);
            cardShadow.effectDistance = new Vector2(0f, -3f);

            var accentObj = new GameObject("RowAccent", typeof(RectTransform), typeof(Image));
            accentObj.transform.SetParent(slideObj.transform, false);
            var accentRect = accentObj.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = new Vector2(2f, 0f);
            accentRect.sizeDelta = new Vector2(HudLayout.ToastAccentWidth, -10f);
            var accentImage = accentObj.GetComponent<Image>();
            accentImage.sprite = UiGameBits.Rounded((int)HudLayout.ToastAccentWidth);
            accentImage.type = Image.Type.Sliced;
            accentImage.color = UiTheme.Gold400;
            accentImage.raycastTarget = false;

            var medalObj = new GameObject("RowMedal", typeof(RectTransform), typeof(Image));
            medalObj.transform.SetParent(slideObj.transform, false);
            var medalRect = medalObj.GetComponent<RectTransform>();
            medalRect.anchorMin = new Vector2(0f, 0.5f);
            medalRect.anchorMax = new Vector2(0f, 0.5f);
            medalRect.pivot = new Vector2(0f, 0.5f);
            medalRect.anchoredPosition = new Vector2(HudLayout.ToastIconLeft, 0f);
            medalRect.sizeDelta = new Vector2(HudLayout.ToastIconSize, HudLayout.ToastIconSize);
            var medalImage = medalObj.GetComponent<Image>();
            medalImage.sprite = UiGameBits.Circle();
            medalImage.color = UiTheme.Navy700;
            medalImage.raycastTarget = false;

            var glyphObj = new GameObject("RowGlyph", typeof(RectTransform), typeof(Image));
            glyphObj.transform.SetParent(medalObj.transform, false);
            var glyphRect = glyphObj.GetComponent<RectTransform>();
            glyphRect.anchorMin = Vector2.zero;
            glyphRect.anchorMax = Vector2.one;
            glyphRect.offsetMin = new Vector2(6f, 6f);
            glyphRect.offsetMax = new Vector2(-6f, -6f);
            var glyphImage = glyphObj.GetComponent<Image>();
            glyphImage.sprite = UiGameBits.Icon(UiGameBits.UiGameIcon.Info);
            glyphImage.preserveAspect = true;
            glyphImage.color = Color.white;
            glyphImage.raycastTarget = false;

            if (index < _slots.Count && _slots[index] != null)
            {
                RectTransform textRect = _slots[index].rectTransform;
                textRect.SetParent(slideObj.transform, false);
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.pivot = new Vector2(0.5f, 0.5f);
                textRect.offsetMin = new Vector2(HudLayout.ToastTextLeft, 0f);
                textRect.offsetMax = new Vector2(-HudLayout.ToastTextRightInset, 0f);
            }

            _rowObjects.Add(rowObj);
            _rowRects.Add(rect);
            _rowSlides.Add(slideRect);
            _rowGroups.Add(group);
            _rowCards.Add(cardImage);
            _rowAccents.Add(accentImage);
            _rowMedals.Add(medalImage);
            _rowGlyphs.Add(glyphImage);
        }

        // FIX-7: Venue/plan görünümünde (LeftColumn) toast PLAN panelinin z-sırası
        // ALTINDA kalır; modal açıkken (ModalColumn) sağ şeritte panellerin üstünde
        // kalır ki modal karartması bildirimi yutmasın.
        private void ApplySiblingOrder(HudLayout.ToastPlacement placement)
        {
            Transform parent = transform.parent;
            if (parent == null) return;
            if (placement == HudLayout.ToastPlacement.LeftColumn)
            {
                Transform plan = null;
                for (int i = 0; i < parent.childCount; i++)
                {
                    Transform child = parent.GetChild(i);
                    if (child != null && child != transform && child.name == "PlanPanel")
                    {
                        plan = child;
                        break;
                    }
                }
                if (plan != null)
                {
                    // Toast PlanPanel'in hemen altında kalır; böylece HUD/yan şerit/
                    // sahne katmanlarının üstünde, PLAN'ın altındadır.
                    int planIndex = plan.GetSiblingIndex();
                    int toastIndex = transform.GetSiblingIndex();
                    if (toastIndex > planIndex)
                        transform.SetSiblingIndex(planIndex);
                    else if (toastIndex < planIndex - 1)
                        transform.SetSiblingIndex(planIndex - 1);
                }
                else if (transform.GetSiblingIndex() != parent.childCount - 1)
                {
                    transform.SetAsLastSibling();
                }
            }
            else if (placement == HudLayout.ToastPlacement.ModalColumn)
            {
                if (transform.GetSiblingIndex() != parent.childCount - 1)
                {
                    transform.SetAsLastSibling();
                }
            }
        }

        private void ResolveSlots()
        {
            if (_slots.Count > 0) return;
            string[] names = { "ToastText", "ToastText2", "ToastText3" };
            for (int i = 0; i < names.Length; i++)
            {
                TextMeshProUGUI text = UiLookup.FindText(transform, names[i]);
                if (text != null)
                {
                    UiFontRegistry.ApplySemiBold(text);
                    _slots.Add(text);
                }
            }
        }

        // --- Tür sınıflama ve renkleri (saf; test edilebilir) ---

        /// <summary>
        /// Düz toast metninden tür çıkarır. Öncelik: açık "Warning:" öneki,
        /// hata kalıpları, uyarı kalıpları, başarı kalıpları, yoksa bilgi.
        /// </summary>
        public static ToastKind Classify(string message)
        {
            if (string.IsNullOrEmpty(message)) return ToastKind.Info;
            string m = message.ToLowerInvariant();
            if (m.StartsWith("warning")) return ToastKind.Warning;
            if (ContainsAny(m, "cannot", "could not", "failed", "error", "caught cheating",
                    "foreclosure", "no tables", "not enough", "invalid", "no free space"))
                return ToastKind.Error;
            if (ContainsAny(m, "warning", "watch out", "careful", "danger", "at risk",
                    "will stay closed", "heads up"))
                return ToastKind.Warning;
            if (ContainsAny(m, "milestone complete", "placed ", "is open", "saved", "unlocked", "you won",
                    "hired", "cleared", "assigned", "room opened", "approved", "bribe paid"))
                return ToastKind.Success;
            return ToastKind.Info;
        }

        private static bool ContainsAny(string text, params string[] needles)
        {
            for (int i = 0; i < needles.Length; i++)
            {
                if (text.IndexOf(needles[i], StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }

        /// <summary>
        /// Türün HTML rengi (test edilebilir saf değer). RP-2: krem kart üstü
        /// okunaklı mürekkep tonları (info koyu mürekkep, uyarı altın-koyu,
        /// hata kırmızı-koyu, başarı yeşil-koyu — hepsi AA üzeri).
        /// </summary>
        public static string KindColorHex(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Warning: return "#8A5E14";
                case ToastKind.Error: return "#8E2A26";
                case ToastKind.Success: return "#1B6E45";
                default: return "#1E2B3A";
            }
        }

        public static Color KindColor(ToastKind kind)
        {
            Color color;
            return ColorUtility.TryParseHtmlString(KindColorHex(kind), out color)
                ? color : Color.white;
        }
    }
}
