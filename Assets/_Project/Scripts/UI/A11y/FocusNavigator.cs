using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HouseEdge.UI.Theme;

namespace HouseEdge.UI
{
    /// <summary>
    /// A11Y18-01: secili (klavye odakli) kontrolun cevresinde 3 px altin odak
    /// halkasi cizer. Mevcut Outline'i (or. cozunurluk karti) gecici olarak
    /// ezer, deselect'te taban degerine dondurur. Hem ISelectHandler hem
    /// IDeselectHandler uygular; EventSystem Submit (Enter/Space) zaten
    /// Selectable tarafindan islenir.
    /// </summary>
    public class UiFocusRing : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        public const float RingThickness = 3f;
        public static readonly Color RingColor = UiTheme.Gold400;

        private Outline _outline;
        private Selectable _selectable;
        private bool _captured;
        private bool _selected;
        private bool _baseEnabled;
        private Color _baseColor = Color.clear;
        private Vector2 _baseDistance = new Vector2(RingThickness, -RingThickness);

        public bool IsSelected { get { return _selected; } }
        public bool HasOutline { get { return _outline != null; } }
        public float Thickness { get { return RingThickness; } }

        private void Awake()
        {
            Capture();
        }

        private void Capture()
        {
            if (_captured) return;
            _captured = true;
            _selectable = GetComponent<Selectable>();
            Graphic host = GetComponent<Graphic>();
            Graphic target = _selectable != null ? _selectable.targetGraphic as Graphic : null;
            // Saydam tiklama yuzeyi (or. slider satir yuzeyi) varsa halka hedef
            // grafige (gorunur tutamac/ray) cizilir; saydam goruntu uzerinde gorunmez.
            if (host == null || (host.color.a <= 0.01f && target != null)) host = target;
            if (host == null) return;
            _outline = host.GetComponent<Outline>();
            if (_outline == null)
            {
                _outline = host.gameObject.AddComponent<Outline>();
                _outline.effectColor = new Color(0f, 0f, 0f, 0f);
                _outline.effectDistance = new Vector2(RingThickness, -RingThickness);
                _outline.enabled = false;
            }
            _baseEnabled = _outline.enabled;
            _baseColor = _outline.effectColor;
            _baseDistance = _outline.effectDistance;
        }

        public void OnSelect(BaseEventData eventData)
        {
            Capture();
            if (_outline == null) return;
            if (_selectable != null && !_selectable.interactable) return;
            _selected = true;
            _outline.enabled = true;
            _outline.effectColor = RingColor;
            _outline.effectDistance = new Vector2(RingThickness, -RingThickness);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _selected = false;
            RestoreBase();
        }

        private void OnDisable()
        {
            if (!_selected) return;
            _selected = false;
            RestoreBase();
        }

        private void RestoreBase()
        {
            if (!_captured || _outline == null) return;
            _outline.enabled = _baseEnabled;
            _outline.effectColor = _baseColor;
            _outline.effectDistance = _baseDistance;
        }

        /// <summary>Hedefe (yoksa ekler) odak halkasi bileseni ekler.</summary>
        public static UiFocusRing Ensure(GameObject target)
        {
            if (target == null) return null;
            UiFocusRing ring = target.GetComponent<UiFocusRing>();
            if (ring == null) ring = target.AddComponent<UiFocusRing>();
            return ring;
        }
    }

    /// <summary>Acik bir modal/panel odak kapsami (FocusNavigator yigiti).</summary>
    public sealed class ModalFocusScope
    {
        public object Owner;
        public GameObject Root;
        public Action EscapeAction;
        public GameObject PreviousFocus;
        public GameObject LastSelected;
        public bool Closed;
        public readonly List<Selectable> Focusables = new List<Selectable>();
        public readonly List<Selectable> Trapped = new List<Selectable>();
        public readonly List<bool> TrappedOriginal = new List<bool>();
    }

    /// <summary>
    /// A11Y18-01: klavye/odak altyapisinin tek kaynagi (runtime, UI disi).
    /// Panel acilirken ilk odaga odaklanir, arka plan Selectable'larini
    /// interactable=false yapar, acik modda Explicit Navigation kurar,
    /// Tab/Shift+Tab dongusunu ve Esc kapatma yiginini yonetir; kapanista
    /// onceki odaga doner. Testler dogrudan cagirabilir.
    /// </summary>
    public static class FocusNavigator
    {
        private static readonly List<ModalFocusScope> Scopes = new List<ModalFocusScope>();
        private static int _escapeFrame = -1;
        // EventSystem.current yoksa (EditMode testleri / gecis kareleri) secili
        // ogeyi yine de takip etmek icin yedek kayit.
        private static GameObject _fallbackSelected;

        // Domain Reload kapalıyken önceki Play oturumunun kapsamları, Esc karesi
        // ve yedek seçimi taşınmasın. Eski sahnenin nesneleri yok olduğundan
        // kilit geri açma (RestoreTrapped) burada gerekmez.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Scopes.Clear();
            _escapeFrame = -1;
            _fallbackSelected = null;
        }

        public static int OpenScopeCount
        {
            get
            {
                PruneInactiveScopes();
                return Scopes.Count;
            }
        }

        public static bool HasAnyScope
        {
            get
            {
                PruneInactiveScopes();
                return Scopes.Count > 0;
            }
        }

        public static bool EscapeHandledThisFrame
        {
            get { return _escapeFrame == Time.frameCount; }
        }

        public static ModalFocusScope TopScope
        {
            get
            {
                PruneInactiveScopes();
                return Scopes.Count > 0 ? Scopes[Scopes.Count - 1] : null;
            }
        }

        public static ModalFocusScope FindScope(object owner)
        {
            if (owner == null) return null;
            PruneInactiveScopes();
            for (int i = Scopes.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(Scopes[i].Owner, owner)) return Scopes[i];
            }
            return null;
        }

        /// <summary>
        /// Baska bir modal (or. NarrativeModalChrome) panel kokunu dogrudan
        /// pasiflestirdiyse eski kapsam yigitini temizler; boylece stale kapsam
        /// Esc/Tab'i ele gecirmez.
        /// </summary>
        private static void PruneInactiveScopes()
        {
            for (int i = Scopes.Count - 1; i >= 0; i--)
            {
                ModalFocusScope scope = Scopes[i];
                if (scope.Root == null || !scope.Root.activeInHierarchy)
                {
                    RemoveScope(scope, false);
                }
            }
        }

        public static bool IsOpen(object owner)
        {
            return FindScope(owner) != null;
        }

        public static bool HasOpenScopeOtherThan(object owner)
        {
            PruneInactiveScopes();
            for (int i = 0; i < Scopes.Count; i++)
            {
                if (!ReferenceEquals(Scopes[i].Owner, owner)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Kapsam acma / kapatma
        // ------------------------------------------------------------------

        public static ModalFocusScope OpenScope(object owner, GameObject root, GameObject firstSelected,
            Action escapeAction, bool trapBackground = true)
        {
            if (owner == null || root == null) return null;
            CloseScope(owner);
            GameObject previous = CurrentSelected();
            if (previous != null && IsUnder(previous.transform, root.transform)) previous = null;

            var scope = new ModalFocusScope
            {
                Owner = owner,
                Root = root,
                EscapeAction = escapeAction,
                PreviousFocus = previous
            };
            CollectFocusables(root, scope.Focusables);
            for (int i = 0; i < scope.Focusables.Count; i++)
            {
                if (scope.Focusables[i] != null) UiFocusRing.Ensure(scope.Focusables[i].gameObject);
            }
            ConfigureExplicitNavigation(scope.Focusables);
            if (trapBackground) TrapBackground(scope);
            Scopes.Add(scope);

            GameObject target = ResolveInitialFocus(scope, firstSelected);
            SetSelected(target);
            scope.LastSelected = target;
            return scope;
        }

        /// <summary>Tercih edilen cocuk adlarina gore ilk odagi bulup kapsam acar.</summary>
        public static ModalFocusScope OpenPanel(object owner, GameObject root, string[] preferredNames = null,
            Action escapeAction = null)
        {
            if (root == null) return null;
            GameObject first = FindPreferred(root.transform, preferredNames);
            return OpenScope(owner, root, first, escapeAction);
        }

        public static ModalFocusScope CloseScope(object owner)
        {
            ModalFocusScope scope = FindScope(owner);
            if (scope == null) return null;
            return RemoveScope(scope, true);
        }

        private static ModalFocusScope RemoveScope(ModalFocusScope scope, bool restoreFocus)
        {
            if (scope == null || scope.Closed) return scope;
            scope.Closed = true;
            Scopes.Remove(scope);
            RestoreTrapped(scope);
            if (restoreFocus) RestoreFocus(scope);
            return scope;
        }

        private static void TrapBackground(ModalFocusScope scope)
        {
            // Sahnesi henuz yuklenmemis kapsamda (Awake/Bind sirasi) kilitleme:
            // kapsam sceneLoaded'da siliniyor; kilidi geri acmak panellerin yazdigi
            // mesru interactable degerlerini ezerdi. Root yoksa da kilitlenecek sey yok.
            if (scope == null || scope.Root == null || !scope.Root.scene.isLoaded) return;
            Selectable[] all = UnityEngine.Object.FindObjectsByType<Selectable>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                Selectable selectable = all[i];
                if (selectable == null) continue;
                if (IsUnder(selectable.transform, scope.Root.transform)) continue;
                if (!selectable.interactable) continue;
                scope.Trapped.Add(selectable);
                scope.TrappedOriginal.Add(true);
                selectable.interactable = false;
            }
        }

        private static void RestoreTrapped(ModalFocusScope scope)
        {
            for (int i = 0; i < scope.Trapped.Count; i++)
            {
                Selectable selectable = scope.Trapped[i];
                if (selectable == null) continue;
                selectable.interactable = scope.TrappedOriginal[i];
            }
            scope.Trapped.Clear();
            scope.TrappedOriginal.Clear();
        }

        private static void RestoreFocus(ModalFocusScope scope)
        {
            if (Scopes.Count > 0)
            {
                ModalFocusScope outer = Scopes[Scopes.Count - 1];
                GameObject outerTarget = outer.LastSelected;
                if (!IsSelectableTarget(outerTarget, outer.Root)) outerTarget = FirstFocusable(outer);
                SetSelected(outerTarget);
                return;
            }
            GameObject previous = scope.PreviousFocus;
            if (previous != null && previous.activeInHierarchy)
            {
                Selectable selectable = previous.GetComponent<Selectable>();
                if (selectable == null || selectable.interactable) SetSelected(previous);
                else SetSelected(null);
            }
            else
            {
                SetSelected(null);
            }
        }

        // ------------------------------------------------------------------
        // Tab / Shift+Tab / Esc
        // ------------------------------------------------------------------

        /// <summary>Acik kapsamda (yoksa sahne genelinde) Tab/Shift+Tab ile odak dongusu.</summary>
        public static bool HandleTab(bool shift)
        {
            PruneInactiveScopes();
            List<Selectable> focusables = null;
            if (Scopes.Count > 0)
            {
                ModalFocusScope scope = Scopes[Scopes.Count - 1];
                focusables = new List<Selectable>();
                for (int i = 0; i < scope.Focusables.Count; i++)
                {
                    Selectable s = scope.Focusables[i];
                    if (IsFocusable(s)) focusables.Add(s);
                }
            }
            else
            {
                var all = new List<Selectable>();
                CollectSceneFocusables(all);
                focusables = all;
                for (int i = 0; i < focusables.Count; i++) UiFocusRing.Ensure(focusables[i].gameObject);
            }
            if (focusables.Count == 0) return false;
            GameObject current = CurrentSelected();
            int index = -1;
            for (int i = 0; i < focusables.Count; i++)
            {
                if (focusables[i] != null && focusables[i].gameObject == current) { index = i; break; }
            }
            int next;
            if (index < 0) next = shift ? focusables.Count - 1 : 0;
            else next = (index + (shift ? -1 : 1) + focusables.Count) % focusables.Count;
            GameObject target = focusables[next].gameObject;
            SetSelected(target);
            if (Scopes.Count > 0) Scopes[Scopes.Count - 1].LastSelected = target;
            return true;
        }

        /// <summary>
        /// Esc: en ustteki kapsamin kapatma eylemini calistirir ve ayni karede
        /// ModalEscapeGuard'i tuketir. Acik kapsam yoksa false (Pause/Settings
        /// acma yolu serbest kalir).
        /// </summary>
        public static bool HandleEscape()
        {
            PruneInactiveScopes();
            if (Scopes.Count == 0) return false;
            ModalFocusScope top = Scopes[Scopes.Count - 1];
            _escapeFrame = Time.frameCount;
            Action action = top.EscapeAction;
            if (action != null) action();
            else CloseScope(top.Owner);
            ModalEscapeGuard.Consume();
            return true;
        }

        // ------------------------------------------------------------------
        // Gezinme / secim yardimcilari
        // ------------------------------------------------------------------

        public static void ConfigureExplicitNavigation(IList<Selectable> list)
        {
            if (list == null) return;
            int count = list.Count;
            for (int i = 0; i < count; i++)
            {
                Selectable selectable = list[i];
                if (selectable == null) continue;
                Navigation nav = new Navigation { mode = Navigation.Mode.Explicit };
                if (count > 1)
                {
                    int prev = (i - 1 + count) % count;
                    int next = (i + 1) % count;
                    nav.selectOnUp = list[prev];
                    nav.selectOnLeft = list[prev];
                    nav.selectOnDown = list[next];
                    nav.selectOnRight = list[next];
                }
                selectable.navigation = nav;
            }
        }

        public static List<Selectable> CollectFocusables(GameObject root)
        {
            var list = new List<Selectable>();
            CollectFocusables(root, list);
            return list;
        }

        private static void CollectFocusables(GameObject root, List<Selectable> list)
        {
            if (root == null || list == null) return;
            Selectable[] found = root.GetComponentsInChildren<Selectable>(false);
            for (int i = 0; i < found.Length; i++)
            {
                if (IsFocusable(found[i])) list.Add(found[i]);
            }
        }

        private static void CollectSceneFocusables(List<Selectable> list)
        {
            Selectable[] all = UnityEngine.Object.FindObjectsByType<Selectable>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (IsFocusable(all[i])) list.Add(all[i]);
            }
        }

        public static bool IsFocusable(Selectable selectable)
        {
            if (selectable == null) return false;
            if (!selectable.gameObject.activeInHierarchy) return false;
            if (!selectable.interactable) return false;
            if (selectable.navigation.mode == Navigation.Mode.None) return false;
            // Ust CanvasGroup'lardan biri etkilesimi/gorunurlugu kapatmissa atla.
            // C5 panel acilis tween'i sirasinda alfa gorsel olarak 0'dan baslar; bu
            // odagi engellemez, kapsam animasyondan bagimsiz hemen kurulur.
            Transform node = selectable.transform;
            while (node != null)
            {
                CanvasGroup group = node.GetComponent<CanvasGroup>();
                if (group != null)
                {
                    UiPanelTween openingTween = group.GetComponent<UiPanelTween>();
                    bool isOpening = openingTween != null && openingTween.IsOpening;
                    if (PanelTweenMath.IsFocusBlockedByCanvasGroup(
                            group.alpha, group.interactable, group.blocksRaycasts, isOpening))
                        return false;
                }
                node = node.parent;
            }
            return true;
        }

        private static GameObject ResolveInitialFocus(ModalFocusScope scope, GameObject firstSelected)
        {
            if (firstSelected != null && firstSelected.activeInHierarchy)
            {
                Selectable sel = firstSelected.GetComponent<Selectable>();
                if (sel == null || (sel.interactable && sel.navigation.mode != Navigation.Mode.None)) return firstSelected;
            }
            return FirstFocusable(scope);
        }

        private static GameObject FirstFocusable(ModalFocusScope scope)
        {
            if (scope == null) return null;
            for (int i = 0; i < scope.Focusables.Count; i++)
            {
                if (IsFocusable(scope.Focusables[i])) return scope.Focusables[i].gameObject;
            }
            return null;
        }

        private static bool IsSelectableTarget(GameObject target, GameObject root)
        {
            if (target == null || !target.activeInHierarchy) return false;
            if (root != null && !IsUnder(target.transform, root.transform)) return false;
            Selectable selectable = target.GetComponent<Selectable>();
            return selectable == null || (selectable.interactable && selectable.navigation.mode != Navigation.Mode.None);
        }

        private static GameObject FindPreferred(Transform root, string[] preferredNames)
        {
            if (root == null) return null;
            if (preferredNames != null)
            {
                for (int i = 0; i < preferredNames.Length; i++)
                {
                    Transform found = FindDeepChild(root, preferredNames[i]);
                    if (found == null) continue;
                    Selectable selectable = found.GetComponent<Selectable>();
                    if (selectable != null && IsFocusable(selectable)) return found.gameObject;
                }
            }
            return null;
        }

        public static Transform FindDeepChild(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == name) return child;
                Transform deep = FindDeepChild(child, name);
                if (deep != null) return deep;
            }
            return null;
        }

        public static void SetSelected(GameObject target)
        {
            _fallbackSelected = target;
            EventSystem es = EventSystem.current;
            if (es != null) es.SetSelectedGameObject(target);
        }

        public static GameObject CurrentSelected()
        {
            EventSystem es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null) return es.currentSelectedGameObject;
            return _fallbackSelected;
        }

        /// <summary>
        /// Acik modal yokken ve hicbir sey secili degilken ilk odagi secer
        /// (ana menu, karakter olusturma, sokak noktalari). Tercih sirasi:
        /// bilinen baslangic dugmeleri, sonra ilk etkin Button/Toggle, sonra
        /// herhangi bir Selectable.
        /// </summary>
        public static bool EnsureDefaultSelection()
        {
            if (Scopes.Count > 0) return false;
            GameObject current = CurrentSelected();
            if (current != null && current.activeInHierarchy) return false;

            string[] preferred =
            {
                "NewGameButton", "ContinueButton", "ResumeButton", "StartButton", "NextButton", "Continue"
            };
            var all = new List<Selectable>();
            Selectable[] found = UnityEngine.Object.FindObjectsByType<Selectable>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
            {
                if (IsFocusable(found[i])) all.Add(found[i]);
            }
            if (all.Count == 0) return false;
            for (int p = 0; p < preferred.Length; p++)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i].name == preferred[p])
                    {
                        UiFocusRing.Ensure(all[i].gameObject);
                        SetSelected(all[i].gameObject);
                        return true;
                    }
                }
            }
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] is Button || all[i] is Toggle)
                {
                    UiFocusRing.Ensure(all[i].gameObject);
                    SetSelected(all[i].gameObject);
                    return true;
                }
            }
            UiFocusRing.Ensure(all[0].gameObject);
            SetSelected(all[0].gameObject);
            return true;
        }

        private static bool IsUnder(Transform child, Transform root)
        {
            if (child == null || root == null) return false;
            Transform t = child;
            while (t != null)
            {
                if (t == root) return true;
                t = t.parent;
            }
            return false;
        }

        /// <summary>Sahne degisiminde (yeni sahne yuklenirken) kilitleri geri acar ve yigini temizler.</summary>
        public static void ResetScopesForSceneChange()
        {
            for (int i = Scopes.Count - 1; i >= 0; i--)
            {
                ModalFocusScope scope = Scopes[i];
                scope.Closed = true;
                RestoreTrapped(scope);
            }
            Scopes.Clear();
            _escapeFrame = -1;
            _fallbackSelected = null;
        }

        /// <summary>Testler icin: kapsamlari geri yukleyip yigiti sifirlar.</summary>
        public static void ResetForTests()
        {
            for (int i = Scopes.Count - 1; i >= 0; i--)
            {
                RestoreTrapped(Scopes[i]);
                Scopes[i].Closed = true;
            }
            Scopes.Clear();
            _escapeFrame = -1;
            _fallbackSelected = null;
        }
    }

    /// <summary>
    /// A11Y18-01: Tab/Shift+Tab, Esc ve ilk odak girislerini her karede isleyen
    /// kalici runtime bileseni (otomatik olusturulur).
    /// </summary>
    public class FocusNavigatorHost : MonoBehaviour
    {
        private bool _pendingInitialFocus = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (UnityEngine.Object.FindAnyObjectByType<FocusNavigatorHost>(FindObjectsInactive.Include) != null) return;
            var obj = new GameObject("FocusNavigatorHost");
            UnityEngine.Object.DontDestroyOnLoad(obj);
            obj.AddComponent<FocusNavigatorHost>();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            FocusNavigator.ResetScopesForSceneChange();
            _pendingInitialFocus = true;
        }

        private void Update()
        {
            if (_pendingInitialFocus)
            {
                _pendingInitialFocus = false;
                FocusNavigator.EnsureDefaultSelection();
            }
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame && !ModalEscapeGuard.ConsumedThisFrame)
            {
                FocusNavigator.HandleEscape();
            }
            if (keyboard.tabKey.wasPressedThisFrame)
            {
                bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                FocusNavigator.HandleTab(shift);
            }
            if (FocusNavigator.CurrentSelected() == null
                && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame
                    || keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame
                    || keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame))
            {
                FocusNavigator.EnsureDefaultSelection();
            }
        }
    }
}
