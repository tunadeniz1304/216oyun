using System;
using System.Collections.Generic;
using UnityEngine;

namespace HouseEdge.UI
{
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
    /// FIX-17 (r10): modal köklerinin Canvas katman sırası ve gizleme mantığı
    /// için tek doğruluk kaynağı. Gazete, ara sahne ve karar kartı gibi tam ekran
    /// anlatım modalları açıkken ana Canvas'taki diğer panelleri (HUD, plan, host,
    /// toast, efekt katmanları) ve öğretici balon canvas'ını gizler; modal kapanınca
    /// önceki görünürlüklerini geri getirir. Kuyruk (ModalGate + NarrativeModalPump)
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
                if (_hidden[i] != null) _hidden[i].SetActive(true);
            }
            _hidden.Clear();
            for (int i = 0; i < _hiddenTutorialCanvases.Count; i++)
            {
                if (_hiddenTutorialCanvases[i] != null) _hiddenTutorialCanvases[i].SetActive(true);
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            Listeners.Clear();
            _notifying = false;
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
            Notify();
        }
    }
}
