using System;
using System.Collections.Generic;
using System.Text;
using HouseEdge.Core;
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

        /// <summary>
        /// FIX-11 (r10) + FIX-25 (r11): tek mesaj kuralı — kuyruktaki ve görünür tüm
        /// toast'ları atıp yalnız verilen mesajı gösterir (yerleştirme geri bildirimi
        /// üst üste birikmez, son mesaj öncekini değiştirir). Aynı normalize mesaj
        /// tekrar gelirse kart yine tek kalır ve süre baştan başlar.
        /// </summary>
        public void EnqueueReplacement(string message, ToastKind kind, float now, float durationSeconds = DisplaySeconds)
        {
            if (string.IsNullOrEmpty(message)) return;
            // Ayni normalize metin (buyuk/kucuk harf, bosluk farkiyla) tek satir
            // olarak kalir; sure her cagrida bastan baslar.
            _entries.Clear();
            float duration = durationSeconds > 0f ? durationSeconds : DisplaySeconds;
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
        private GameObject _panel;
        private RectTransform _panelRect;
        private GameSession _session;
        private bool _subscribed;
        private bool _hasLayout;
        private HudLayout.ToastPlacement _lastPlacement;
        // FIX-11 (r10): yerleştirme geri bildirimi tek mesajlık kart modu.
        private bool _singleMode;
        private bool _lastSingleMode;
        private float _lastSingleHeight;
        private string _singleText = "";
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
            bool layoutChanged = UpdateLayout();
            if (_queue.Count != before || layoutChanged || justUnblocked) RefreshView();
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
            UpdateLayout();
            SetPanelVisible(true);
            int shownCount = _singleMode ? 1 : visible.Count;
            for (int i = 0; i < _slots.Count; i++)
            {
                TextMeshProUGUI slot = _slots[i];
                if (slot == null) continue;
                if (i < shownCount)
                {
                    UiLookup.SetText(slot, visible[i].Text);
                    slot.color = _singleMode ? KindColor(ToastKind.Info) : KindColor(visible[i].Kind);
                    if (_singleMode)
                    {
                        slot.enableAutoSizing = false;
                        slot.fontSize = HudLayout.SingleToastFontSize;
                        slot.fontSizeMax = HudLayout.SingleToastFontSize;
                        slot.fontSizeMin = HudLayout.SingleToastFontSize;
                        slot.textWrappingMode = TextWrappingModes.Normal;
                        slot.overflowMode = TextOverflowModes.Ellipsis;
                        slot.alignment = TextAlignmentOptions.Left;
                    }
                    else if (slot.enableAutoSizing == false && slot.fontSizeMax == HudLayout.SingleToastFontSize)
                    {
                        // Tek mesaj modundan normal 3 satırlık kuyruk düzenine dön.
                        slot.enableAutoSizing = true;
                        slot.fontSize = 20f;
                        slot.fontSizeMax = 20f;
                        slot.fontSizeMin = 12f;
                        slot.overflowMode = TextOverflowModes.Ellipsis;
                    }
                    slot.gameObject.SetActive(true);
                }
                else
                {
                    UiLookup.SetText(slot, "");
                    slot.gameObject.SetActive(false);
                }
            }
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

        // Toast panelini seçilen güvenli dikdörtgene oturtur; slotlar 3 satır
        // olarak panelin içine eşit aralıkla yerleşir (BUG-R7-03).
        private bool UpdateLayout()
        {
            HudLayout.ToastPlacement placement = CurrentPlacement();
            float singleHeight = _singleMode ? HudLayout.SingleToastHeight(_singleText) : 0f;
            if (_hasLayout && placement == _lastPlacement && _singleMode == _lastSingleMode
                && Mathf.Abs(singleHeight - _lastSingleHeight) < 0.01f) return false;
            _lastPlacement = placement;
            _lastSingleMode = _singleMode;
            _lastSingleHeight = singleHeight;
            _hasLayout = true;
            ApplyLayout(placement);
            return true;
        }

        private void ApplyLayout(HudLayout.ToastPlacement placement)
        {
            ResolvePanel();
            ApplySiblingOrder(placement);
            if (_panelRect == null) return;
            Rect r = HudLayout.ToastRect(placement);
            _panelRect.anchorMin = new Vector2(0f, 1f);
            _panelRect.anchorMax = new Vector2(0f, 1f);
            _panelRect.pivot = new Vector2(0f, 1f);
            float pad = HudLayout.ToastPadding;
            int count = _slots.Count;
            if (_singleMode)
            {
                // Tek yerleştirme mesajı: kart yüksekliği metne göre, tamamı tek satır
                // alanına; diğer iki yuva kapalı kalır.
                float singleHeight = HudLayout.SingleToastHeight(_singleText);
                _panelRect.anchoredPosition = new Vector2(r.x, -r.y);
                _panelRect.sizeDelta = new Vector2(r.width, singleHeight);
                if (count > 0)
                {
                    RectTransform slotRect = _slots[0].rectTransform;
                    slotRect.anchorMin = new Vector2(0f, 1f);
                    slotRect.anchorMax = new Vector2(1f, 1f);
                    slotRect.pivot = new Vector2(0.5f, 1f);
                    slotRect.offsetMin = new Vector2(pad, -singleHeight + pad);
                    slotRect.offsetMax = new Vector2(-pad, -pad);
                }
                return;
            }
            _panelRect.anchoredPosition = new Vector2(r.x, -r.y);
            _panelRect.sizeDelta = new Vector2(r.width, r.height);

            if (count <= 0) return;
            float spacing = HudLayout.ToastSlotSpacing;
            float slotHeight = (r.height - pad * 2f - spacing * (count - 1)) / count;
            for (int i = 0; i < count; i++)
            {
                RectTransform slotRect = _slots[i].rectTransform;
                slotRect.anchorMin = new Vector2(0f, 1f);
                slotRect.anchorMax = new Vector2(1f, 1f);
                slotRect.pivot = new Vector2(0.5f, 1f);
                float top = pad + i * (slotHeight + spacing);
                slotRect.offsetMin = new Vector2(pad, -(top + slotHeight));
                slotRect.offsetMax = new Vector2(-pad, -top);
            }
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
                if (plan != null && transform.GetSiblingIndex() > plan.GetSiblingIndex())
                {
                    transform.SetSiblingIndex(plan.GetSiblingIndex());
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
            if (ContainsAny(m, "milestone complete", "placed ", "is open", "saved", "unlocked", "you won"))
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
