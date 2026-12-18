using System;
using System.Collections.Generic;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// REV-05 (QA18 C5): aynı karede ESC'yi tüketen modal ile Pause/Settings
    /// dinleyicisi çakışmasın. Telefon/gazete/yerleştirme ESC'yi kapatma için
    /// tükettiğinde Pause aynı karede açılmaz; modal açıkken zaten Pause
    /// <see cref="NarrativeModalChrome.IsAnyBlockingModalOpen"/> ile kapalı kalır.
    /// </summary>
    public static class ModalEscapeGuard
    {
        private static int _consumedFrame = -1;

        public static void Consume()
        {
            _consumedFrame = Time.frameCount;
        }

        public static bool ConsumedThisFrame
        {
            get { return _consumedFrame == Time.frameCount; }
        }

        public static void Reset()
        {
            _consumedFrame = -1;
        }
    }

    /// <summary>
    /// FIX-17 (r10): tek-modal kuyruğu. Bir modal (rapor/karar kartı/anlatı)
    /// gösterilmek istendiğinde başka bir modal açıksa istek burada bekletilir;
    /// açık modal kapanınca kuyruğun başındaki istek gösterilir.
    /// Saf C#: EditMode testlerinde doğrudan sürülür.
    /// </summary>
    public sealed class ModalGate<T>
    {
        private readonly Queue<T> _pending = new Queue<T>();

        public int PendingCount { get { return _pending.Count; } }
        public bool HasPending { get { return _pending.Count > 0; } }

        /// <summary>
        /// Başka bir modal açıkken isteği kuyruğa alır ve true döner; açık değilse
        /// kuyruğa almaz (çağıran hemen gösterir) ve false döner.
        /// </summary>
        public bool EnqueueIfBlocked(T item, bool otherModalOpen)
        {
            if (!otherModalOpen) return false;
            _pending.Enqueue(item);
            return true;
        }

        /// <summary>Başka modal yoksa kuyruğun başındaki isteği verir.</summary>
        public bool TryDequeue(bool otherModalOpen, out T item)
        {
            item = default(T);
            if (otherModalOpen || _pending.Count == 0) return false;
            item = _pending.Dequeue();
            return true;
        }

        public bool AnyPending(Predicate<T> match)
        {
            if (match == null) return _pending.Count > 0;
            foreach (T item in _pending)
            {
                if (match(item)) return true;
            }
            return false;
        }

        public void Clear()
        {
            _pending.Clear();
        }
    }

    /// <summary>
    /// FIX-24 / FIX-27 (BUG-R11-01, BUG-R12-01): süreç genelinde TEK modal
    /// sahipliği ve deterministik kuyruk. Sahiplik Canvas'a, parent'a veya
    /// panelin örneğine bağlı değildir: tüm modal kökleri aynı FIFO kuyruğunu
    /// paylaşır. Bir istek kuyruğa girdiği anda ilgili panelin kökü sessizce
    /// pasifleştirilir; bir modal açılırken diğer kayıtlı modal kökleri
    /// sessizce kapatılır ve açık modal en öne alınır. Saf C#'tır; EditMode
    /// testlerinde doğrudan sürülür.
    /// </summary>
    public sealed class NarrativeModalCoordinator
    {
        private sealed class PendingRequest
        {
            public object Owner;
            public string Key;
            public Func<bool> IsBlocked;
            public Func<bool> Show;
        }

        private sealed class ModalRegistration
        {
            public object Owner;
            public Action Deactivate;
            public Action BringToFront;
            public GameObject Root;
        }

        private static readonly NarrativeModalCoordinator SharedInstance = new NarrativeModalCoordinator();
        private static bool _sceneHookInstalled;

        /// <summary>Süreç genelindeki tek koordinatör (Canvas/parent bağımsız).</summary>
        public static NarrativeModalCoordinator Shared { get { return SharedInstance; } }

        /// <summary>Yeni oyun/oturum ve testler için paylaşılan durumu sıfırlar.</summary>
        public static void ResetShared()
        {
            SharedInstance.ResetAll();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            SharedInstance.ResetAll();
            EnsureSceneHook();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureSceneHook()
        {
            if (_sceneHookInstalled) return;
            _sceneHookInstalled = true;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            // Sahne değişiminde bekleyen eski istek/sahiplik taşınmaz; yeni
            // sahnedeki paneller Awake/Start'ta kendilerini yeniden kaydeder.
            SharedInstance.Reset();
        }

        private readonly List<PendingRequest> _pending = new List<PendingRequest>();
        private readonly List<ModalRegistration> _registrations = new List<ModalRegistration>();
        private object _activeOwner;
        private string _activeKey = "";
        private bool _pumping;

        public object ActiveOwner { get { return _activeOwner; } }
        public bool HasActiveModal { get { return _activeOwner != null; } }
        public int PendingCount { get { return _pending.Count; } }
        public string ActiveKey { get { return _activeKey; } }

        public bool IsActive(object owner)
        {
            return owner != null && _activeOwner != null && ReferenceEquals(_activeOwner, owner);
        }

        public int PendingCountFor(object owner)
        {
            if (owner == null) return 0;
            int count = 0;
            for (int i = 0; i < _pending.Count; i++)
            {
                if (_pending[i] != null && ReferenceEquals(_pending[i].Owner, owner)) count++;
            }
            return count;
        }

        /// <summary>
        /// Bir modal kökünü koordinatöre kaydeder. Kuyruğa giren isteklerin kökü
        /// ve yeni modal açılırken diğer modal kökleri bu geri çağrılarla
        /// (panel bayraklarıyla senkron) pasifleştirilir.
        /// </summary>
        public void RegisterModal(object owner, Action deactivate, Action bringToFront = null, GameObject root = null)
        {
            if (owner == null) return;
            for (int i = 0; i < _registrations.Count; i++)
            {
                ModalRegistration r = _registrations[i];
                if (r != null && ReferenceEquals(r.Owner, owner))
                {
                    r.Deactivate = deactivate;
                    r.BringToFront = bringToFront;
                    r.Root = root;
                    return;
                }
            }
            _registrations.Add(new ModalRegistration
            {
                Owner = owner,
                Deactivate = deactivate,
                BringToFront = bringToFront,
                Root = root
            });
        }

        public void UnregisterModal(object owner)
        {
            if (owner == null) return;
            for (int i = _registrations.Count - 1; i >= 0; i--)
            {
                if (_registrations[i] != null && ReferenceEquals(_registrations[i].Owner, owner))
                    _registrations.RemoveAt(i);
            }
        }

        private void DeactivateOwnerQuietly(object owner)
        {
            if (owner == null) return;
            for (int i = 0; i < _registrations.Count; i++)
            {
                ModalRegistration r = _registrations[i];
                if (r != null && ReferenceEquals(r.Owner, owner) && r.Deactivate != null)
                {
                    try { r.Deactivate(); }
                    catch { }
                    return;
                }
            }
        }

        /// <summary>Aktif sahip dışındaki tüm kayıtlı modal köklerini sessizce kapatır.</summary>
        public void DeactivateOtherRoots(object activeOwner)
        {
            for (int i = 0; i < _registrations.Count; i++)
            {
                ModalRegistration r = _registrations[i];
                if (r == null || ReferenceEquals(r.Owner, activeOwner)) continue;
                if (r.Deactivate != null)
                {
                    try { r.Deactivate(); }
                    catch { }
                }
            }
        }

        private void BringOwnerToFront(object owner)
        {
            if (owner == null) return;
            for (int i = 0; i < _registrations.Count; i++)
            {
                ModalRegistration r = _registrations[i];
                if (r != null && ReferenceEquals(r.Owner, owner) && r.BringToFront != null)
                {
                    try { r.BringToFront(); }
                    catch { }
                    return;
                }
            }
        }

        /// <summary>
        /// FIX-27b: Koordinatör dışı bir modal (ör. gazete/ara sahne) açılırken
        /// aktif sahibi sessizce kapatır ve sahipliği bayat bırakmaz; beklemedeki
        /// isteklerin takılı kalmasını engeller.
        /// </summary>
        public bool DeactivateForExternalModal(object owner)
        {
            if (owner == null) return false;
            bool found = false;
            for (int i = 0; i < _registrations.Count; i++)
            {
                ModalRegistration r = _registrations[i];
                if (r != null && ReferenceEquals(r.Owner, owner))
                {
                    found = true;
                    if (r.Deactivate != null)
                    {
                        try { r.Deactivate(); }
                        catch { }
                    }
                    break;
                }
            }
            bool wasActive = ReferenceEquals(_activeOwner, owner);
            if (wasActive)
            {
                _activeOwner = null;
                _activeKey = "";
                Pump();
            }
            return found || wasActive;
        }

        /// <summary>Belirli bir Unity kökü kayıtlıysa koordinatör üzerinden kapatır.</summary>
        public bool TryDeactivateModalRoot(GameObject root)
        {
            if (root == null) return false;
            for (int i = 0; i < _registrations.Count; i++)
            {
                ModalRegistration r = _registrations[i];
                if (r != null && r.Root != null && ReferenceEquals(r.Root, root))
                {
                    DeactivateForExternalModal(r.Owner);
                    if (root.activeSelf) root.SetActive(false);
                    return true;
                }
            }
            return false;
        }

        public bool IsModalRootRegistered(GameObject root)
        {
            if (root == null) return false;
            for (int i = 0; i < _registrations.Count; i++)
            {
                ModalRegistration r = _registrations[i];
                if (r != null && r.Root != null && ReferenceEquals(r.Root, root)) return true;
            }
            return false;
        }

        /// <summary>
        /// İstek hemen açılabilir mi? Sahiplik boşsa ve başka (yönetici olmayan)
        /// modal yoksa sahipliği bu isteğe verir, diğer modal köklerini kapatır
        /// ve <paramref name="show"/> aynı çağrıda çalıştırır (true). Sahiplik
        /// doluysa ya da başka modal varsa isteği kuyruğa alır ve kendi kökünü
        /// senkron pasifleştirir (false). <paramref name="show"/> false dönerse
        /// sahiplik geri bırakılır.
        /// </summary>
        public bool RequestShow(object owner, string key, Func<bool> isBlocked, Func<bool> show)
        {
            if (owner == null || show == null) return false;
            if (_activeOwner != null)
            {
                if (!ReferenceEquals(_activeOwner, owner)) Enqueue(owner, key, isBlocked, show);
                return false;
            }
            if (isBlocked != null && isBlocked())
            {
                Enqueue(owner, key, isBlocked, show);
                return false;
            }
            return ShowAsActive(owner, key, show);
        }

        /// <summary>
        /// İsteği kuyruğa ekler. Aynı sahip + aynı anahtar (null değilse) zaten
        /// kuyruktaysa ikinci kez eklenmez. Anahtarsız istekte aynı sahip için
        /// tek yuva tutulur ve en güncel içerik kullanılır.
        /// </summary>
        public void Enqueue(object owner, string key, Func<bool> isBlocked, Func<bool> show)
        {
            if (owner == null || show == null) return;
            if (key != null)
            {
                for (int i = 0; i < _pending.Count; i++)
                {
                    PendingRequest p = _pending[i];
                    if (p != null && ReferenceEquals(p.Owner, owner) && string.Equals(p.Key ?? "", key, StringComparison.Ordinal))
                        return;
                }
            }
            else
            {
                for (int i = 0; i < _pending.Count; i++)
                {
                    PendingRequest p = _pending[i];
                    if (p != null && ReferenceEquals(p.Owner, owner) && p.Key == null)
                    {
                        p.IsBlocked = isBlocked;
                        p.Show = show;
                        if (!ReferenceEquals(_activeOwner, owner)) DeactivateOwnerQuietly(owner);
                        return;
                    }
                }
            }
            _pending.Add(new PendingRequest
            {
                Owner = owner,
                Key = key,
                IsBlocked = isBlocked,
                Show = show
            });
            if (!ReferenceEquals(_activeOwner, owner)) DeactivateOwnerQuietly(owner);
        }

        private bool ShowAsActive(object owner, string key, Func<bool> show)
        {
            // Aynı anda tek modal: yeni sahip açılmadan önce diğer kayıtlı
            // modal kökleri sessizce kapatılır.
            DeactivateOtherRoots(owner);
            _activeOwner = owner;
            _activeKey = key ?? "";
            bool shown = false;
            try
            {
                shown = show();
            }
            finally
            {
                if (!shown && ReferenceEquals(_activeOwner, owner))
                {
                    _activeOwner = null;
                    _activeKey = "";
                }
            }
            if (shown)
            {
                DeactivateOtherRoots(owner);
                BringOwnerToFront(owner);
            }
            return shown;
        }

        /// <summary>
        /// Aktif modal kapanır: sahiplik hemen boşalır ve kuyruktaki ilk uygun
        /// istek aynı çağrı içinde (aynı karede) açılır. Tekrar girişli çağrılar
        /// <see cref="_pumping"/> ile korunur; kuyruk yalnız bir kez işlenir.
        /// </summary>
        public bool Release(object owner)
        {
            if (owner == null || _activeOwner == null || !ReferenceEquals(_activeOwner, owner)) return false;
            _activeOwner = null;
            _activeKey = "";
            return Pump();
        }

        /// <summary>Kuyruğun başını, başka modal yoksa açar; blocker varsa bekler.</summary>
        public bool Pump()
        {
            if (_pumping) return false;
            bool openedAny = false;
            _pumping = true;
            try
            {
                while (_activeOwner == null && _pending.Count > 0)
                {
                    PendingRequest next = _pending[0];
                    if (next == null)
                    {
                        _pending.RemoveAt(0);
                        continue;
                    }
                    bool blocked = false;
                    if (next.IsBlocked != null)
                    {
                        try { blocked = next.IsBlocked(); }
                        catch { blocked = true; }
                    }
                    if (blocked)
                    {
                        DeactivateOwnerQuietly(next.Owner);
                        break;
                    }
                    _pending.RemoveAt(0);
                    if (ShowAsActive(next.Owner, next.Key, next.Show)) openedAny = true;
                }
            }
            finally
            {
                _pumping = false;
            }
            return openedAny;
        }

        /// <summary>Bu sahibin bekleyen tüm isteklerini kuyruktan düşürür.</summary>
        public int CancelPending(object owner)
        {
            if (owner == null) return 0;
            int removed = 0;
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                if (_pending[i] != null && ReferenceEquals(_pending[i].Owner, owner))
                {
                    _pending.RemoveAt(i);
                    removed++;
                }
            }
            return removed;
        }

        /// <summary>Sahip yok edilirken (pompa çalıştırmadan) aktifliği bırakır.</summary>
        public void Abandon(object owner)
        {
            CancelPending(owner);
            if (owner != null && _activeOwner != null && ReferenceEquals(_activeOwner, owner))
            {
                _activeOwner = null;
                _activeKey = "";
            }
        }

        public void Reset()
        {
            _pending.Clear();
            _activeOwner = null;
            _activeKey = "";
            _pumping = false;
        }

        public void ResetAll()
        {
            Reset();
            _registrations.Clear();
        }
    }

    /// <summary>
    /// FIX-17 (r10) / FIX-24 (r11): modal köklerinin Canvas katman sırası,
    /// gizleme mantığı ve tek modal koordinasyonu için tek doğruluk kaynağı.
    /// Gazete, ara sahne ve karar kartı gibi tam ekran anlatım modalları
    /// açıkken ana Canvas'taki diğer panelleri (HUD, plan, host, toast, efekt
    /// katmanları) ve öğretici balon canvas'ını gizler; modal kapanınca önceki
    /// görünürlüklerini geri getirir. Koordinatör (NarrativeModalCoordinator)
    /// sayesinde aynı anda yalnızca bir modal görünür kalır.
    /// </summary>
    public sealed class NarrativeModalChrome
    {
        public const string PumpObjectName = "NarrativeModalPump";
        public const string DecisionRootName = "DecisionEventCard";
        public const string ReportRootName = "NightReportPanel";

        /// <summary>
        /// Canvas kök sırası (arka → ön). SceneBuilder.Build tüm panelleri kurduktan
        /// sonra bu sırayı uygular; runtime'da Chrome.Apply açık modalı en üste taşır.
        /// Toast tüm modal köklerinin ALTINDA kalır: modal açıkken zaten gizlenir,
        /// bir karelik gecikmede bile modal/dim üstüne çizilmez.
        /// </summary>
        public static readonly string[] CanvasRootOrder =
        {
            "HudPanel",
            "PlanPanel",
            "ToastView",
            "InstantEventBar",
            "WardrobeShopPanel",
            "StaffPanel",
            "RankingPanel",
            "NightReportPanel",
            "NewspaperPanel",
            "PhoneCallPanel",
            "CutscenePanel",
            "MiniGameHostPanel",
            "DecisionEventCard",
            "PauseSettingsPanel",
            "NarrativeDirectorPanel"
        };

        public static int CanvasRootOrderIndex(string rootName)
        {
            if (string.IsNullOrEmpty(rootName)) return -1;
            for (int i = 0; i < CanvasRootOrder.Length; i++)
            {
                if (CanvasRootOrder[i] == rootName) return i;
            }
            return -1;
        }

        /// <summary>
        /// Canvas doğrudan çocuklarını kanonik katman sırasına göre yeniden dizer.
        /// Listede olmayan kökler (atmosfer/FX) dokunulmadan altta kalır.
        /// </summary>
        public static void ApplyCanvasLayerOrder(Transform canvas)
        {
            if (canvas == null) return;
            for (int i = 0; i < CanvasRootOrder.Length; i++)
            {
                Transform child = FindDirectChild(canvas, CanvasRootOrder[i]);
                if (child != null) child.SetAsLastSibling();
            }
        }

        private static Transform FindDirectChild(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child != null && child.name == name) return child;
            }
            return null;
        }

        /// <summary>
        /// Canvas kapsamında görünür herhangi bir engelleyici modal (rapor, karar
        /// kartı, gazete, ara sahne, host, dükkan, personel...) var mı? Toast,
        /// öğretici ve modal kuyruğu aynı taramayı kullanır. ignoreRoot verilirse
        /// o kök ve alt ağacı sayılmaz (bir modal kendi açılma kontrolünü yaparken).
        /// </summary>
        public static bool IsAnyBlockingModalOpen(Transform scope, GameObject ignoreRoot = null)
        {
            if (scope == null) return false;
            Transform ignore = ignoreRoot != null ? ignoreRoot.transform : null;
            Transform[] all = scope.GetComponentsInChildren<Transform>(false);
            for (int i = 0; i < all.Length; i++)
            {
                Transform candidate = all[i];
                if (candidate == null) continue;
                if (ignore != null && (candidate == ignore || candidate.IsChildOf(ignore))) continue;
                if (!ToastView.IsModalRootName(candidate.name)) continue;
                if (ToastView.IsModalVisible(candidate)) return true;
            }
            return false;
        }

        /// <summary>
        /// FIX-17: kuyruk için güvenli pompa. Gizli/yavaşlatılmış modal köklerinin
        /// aksine her zaman aktiftir; modal kapanınca bekleyen istekleri aynı karede
        /// (veya sonraki Update'te) gösterir. Görsel bileşeni yoktur.
        /// </summary>
        public static void EnsurePump(Transform canvas)
        {
            if (canvas == null) return;
            Transform existing = canvas.Find(PumpObjectName);
            if (existing != null)
            {
                if (existing.GetComponent<NarrativeModalPump>() == null)
                    existing.gameObject.AddComponent<NarrativeModalPump>();
                return;
            }
            var obj = new GameObject(PumpObjectName);
            obj.transform.SetParent(canvas, false);
            obj.AddComponent<NarrativeModalPump>();
        }

        /// <summary>
        /// FIX-24 / FIX-27: süreç genelindeki tek modal koordinatörü. Canvas
        /// yalnız kare pompası için kullanılır; sahiplik ve kuyruk Canvas/parent
        /// bağımsız olarak <see cref="NarrativeModalCoordinator.Shared"/>
        /// üzerindedir. Böylece farklı Canvas veya parent altındaki modal kökleri
        /// de aynı kuyruğu paylaşır.
        /// </summary>
        public static NarrativeModalCoordinator GetCoordinator(Transform canvas)
        {
            if (canvas != null) EnsurePump(canvas);
            return NarrativeModalCoordinator.Shared;
        }

        /// <summary>Bir modal kökünü paylaşılan koordinatöre kaydeder.</summary>
        public static void RegisterModalRoot(object owner, GameObject root, Action quietDeactivate)
        {
            if (owner == null) return;
            NarrativeModalCoordinator.Shared.RegisterModal(owner, quietDeactivate, delegate
            {
                if (root != null) root.transform.SetAsLastSibling();
            }, root);
        }

        public static void UnregisterModalRoot(object owner)
        {
            NarrativeModalCoordinator.Shared.UnregisterModal(owner);
        }

        /// <summary>
        /// Aktif modal açıldığında onu en öne alır ve kayıtlı diğer modal
        /// köklerinin görünür kalmamasını garanti eder.
        /// </summary>
        public static void PresentActiveModal(object owner, GameObject root)
        {
            if (root != null) root.transform.SetAsLastSibling();
            NarrativeModalCoordinator.Shared.DeactivateOtherRoots(owner);
        }

        public static void RegisterModalListener(Action tick)
        {
            NarrativeModalPump.Register(tick);
        }

        public static void UnregisterModalListener(Action tick)
        {
            NarrativeModalPump.Unregister(tick);
        }

        /// <summary>Bir modal kapandığında bekleyen modal isteklerini hemen dener.</summary>
        public static void NotifyModalClosed()
        {
            NarrativeModalPump.Notify();
        }

        private readonly List<GameObject> _hidden = new List<GameObject>();
        private readonly List<GameObject> _hiddenTutorialCanvases = new List<GameObject>();

        public void Apply(GameObject ownerRoot)
        {
            Restore();
            if (ownerRoot == null) return;
            Transform owner = ownerRoot.transform;
            // Açık modal her zaman kanonik sıranın en üstünde çizilir.
            owner.SetAsLastSibling();
            Transform canvas = owner.parent;
            if (canvas != null)
            {
                // FIX-27: Başka bir modal kökü koordinatörden habersiz açık
                // kalmışsa burada _hidden'a alınıp Restore ile geri açılmaz;
                // koordinatör kaydı üzerinden sessizce kapatılır.
                for (int i = 0; i < canvas.childCount; i++)
                {
                    Transform sibling = canvas.GetChild(i);
                    if (sibling == null || sibling == owner) continue;
                    if (!sibling.gameObject.activeSelf) continue;
                    if (!ToastView.IsModalRootName(sibling.name)) continue;
                    NarrativeModalCoordinator.Shared.TryDeactivateModalRoot(sibling.gameObject);
                }
                for (int i = 0; i < canvas.childCount; i++)
                {
                    Transform child = canvas.GetChild(i);
                    if (child == null || child == owner) continue;
                    // Yönetici kök görsel değil; gizlenirse olay abonelikleri
                    // düşer ve anlatım kuyruğu ilerlemez. Pompa da her zaman aktif
                    // kalmalıdır; yoksa bekleyen modal kuyruğu işlemez.
                    if (child.GetComponent<NarrativeDirector>() != null) continue;
                    if (child.name == PumpObjectName) continue;
                    MiniGamePlayerHost host = child.GetComponent<MiniGamePlayerHost>();
                    if (host != null)
                    {
                        if (host.IsOpen) host.Close();
                        if (child.gameObject.activeSelf) child.gameObject.SetActive(false);
                        continue;
                    }
                    if (!child.gameObject.activeSelf) continue;
                    // Kayıtlı modal kökleri yukarıdaki ön geçişte koordinatör
                    // üzerinden kapatıldı; buraya yalnız kayıtsız paneller gelir.
                    _hidden.Add(child.gameObject);
                    child.gameObject.SetActive(false);
                }
            }
            HideTutorialOverlays();
        }

        private void HideTutorialOverlays()
        {
            TutorialController[] tutorials = UnityEngine.Object.FindObjectsByType<TutorialController>(
                FindObjectsInactive.Include);
            for (int i = 0; i < tutorials.Length; i++)
            {
                if (tutorials[i] == null) continue;
                Transform overlay = tutorials[i].transform.Find("NecmiTutorialCanvas");
                if (overlay != null && overlay.gameObject.activeSelf)
                {
                    _hiddenTutorialCanvases.Add(overlay.gameObject);
                    overlay.gameObject.SetActive(false);
                }
            }
        }

        public void Restore()
        {
            for (int i = 0; i < _hidden.Count; i++)
            {
                GameObject hidden = _hidden[i];
                if (hidden == null || !hidden.scene.isLoaded) continue;
                // FIX-27: Koordinatöre kayıtlı modal kökleri (rapor/karar)
                // yalnız koordinatör üzerinden açılır; eski bir _hidden
                // listesinden geri açılarak ikinci modal yaratılamaz.
                if (ToastView.IsModalRootName(hidden.name)
                    && NarrativeModalCoordinator.Shared.IsModalRootRegistered(hidden)) continue;
                hidden.SetActive(true);
            }
            _hidden.Clear();
            for (int i = 0; i < _hiddenTutorialCanvases.Count; i++)
            {
                var overlay = _hiddenTutorialCanvases[i];
                if (overlay != null && overlay.scene.isLoaded) overlay.SetActive(true);
            }
            _hiddenTutorialCanvases.Clear();
        }
    }

    /// <summary>
    /// FIX-17: her zaman aktif modal kuyruğu pompası. Canvas altında görünmez bir
    /// nesnede yaşar; kayıtlı geri çağrıları her karede ve bir modal kapandığında
    /// (daha kuyruk gecikmesi olmadan) çağırır.
    /// </summary>
    public sealed class NarrativeModalPump : MonoBehaviour
    {
        private static readonly List<Action> Listeners = new List<Action>();
        private static bool _notifying;

        /// <summary>FIX-24 / FIX-27: süreç genelindeki tek modal koordinatörü.</summary>
        public NarrativeModalCoordinator Coordinator { get { return NarrativeModalCoordinator.Shared; } }

        private void OnDestroy()
        {
            // FIX-27: Canvas pompası yok edilse bile süreç genelindeki kuyruk
            // ve sahiplik diğer Canvas/parent'lardaki modallar için korunur;
            // sıfırlama sahne yüklemesinde tek yerden yapılır.
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            Listeners.Clear();
            _notifying = false;
            NarrativeModalCoordinator.ResetShared();
        }

        public static void Register(Action tick)
        {
            if (tick == null) return;
            if (!Listeners.Contains(tick)) Listeners.Add(tick);
        }

        public static void Unregister(Action tick)
        {
            if (tick == null) return;
            Listeners.Remove(tick);
        }

        public static void ResetListeners()
        {
            Listeners.Clear();
            _notifying = false;
        }

        public static void Notify()
        {
            if (_notifying) return;
            _notifying = true;
            try
            {
                Action[] snapshot = Listeners.ToArray();
                for (int i = 0; i < snapshot.Length; i++)
                {
                    if (snapshot[i] != null) snapshot[i]();
                }
            }
            finally
            {
                _notifying = false;
            }
        }

        private void Update()
        {
            // FIX-24 / FIX-27: paylaşılan koordinatör kuyruğu her karede
            // ilerleyebilir; eski dinleyici API'si geriye uyum için korunur.
            NarrativeModalCoordinator.Shared.Pump();
            Notify();
        }
    }
}
