using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HouseEdge.Core;
using HouseEdge.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HouseEdge.Tests.PlayMode
{
    /// <summary>
    /// PT263 tÄ±klama regresyon testleri iÃ§in ortak PlayMode yardÄ±mcÄ±larÄ±:
    /// sahne yÃ¼kleme, gerÃ§ek UI raycast'i (EventSystem.RaycastAll), pointer
    /// down/up/click daÄŸÄ±tÄ±mÄ±, Input System sanal Escape, gÃ¶rÃ¼nÃ¼rlÃ¼k ve
    /// onClick dinleyici sayÄ±mÄ±. GerÃ§ek fare/klavye/pencere odaÄŸÄ± kullanÄ±lmaz.
    /// </summary>
    internal static class PlayModeTestSupport
    {
        public static void ResetGlobals()
        {
            FocusNavigator.ResetForTests();
            ModalEscapeGuard.Reset();
            NarrativeModalCoordinator.ResetShared();
        }

        public static IEnumerator TearDownSession()
        {
            GameSession[] sessions = Object.FindObjectsByType<GameSession>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < sessions.Length; i++)
            {
                if (sessions[i] != null) Object.Destroy(sessions[i].gameObject);
            }
            if (sessions.Length > 0)
            {
                yield return null;
                yield return null;
            }
            ResetGlobals();
        }

        public static T FindInScene<T>() where T : Object
        {
            return Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        }

        public static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        public static IEnumerator SettlePanel(float seconds = 0.25f)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Canvas.ForceUpdateCanvases();
            yield return null;
            yield return null;
        }

        public static IEnumerator LoadScene(string sceneName)
        {
            ResetGlobals();
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            yield return null;
            yield return null;
            float deadline = Time.realtimeSinceStartup + 15f;
            while (SceneManager.GetActiveScene().name != sceneName && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            DismissTutorialBubbleForTest();
            yield return new WaitForSecondsRealtime(0.15f);
            yield return null;
            Canvas.ForceUpdateCanvases();
        }

        /// <summary>
        /// PT263 testleri kalÄ±cÄ± tÄ±klama kusurlarÄ±nÄ± Ã¶lÃ§er; geÃ§ici Kara Necmi
        /// Ã¶ÄŸretici balonu (alt sol Ã¼stte kendi Canvas'Ä±) bu testlerde kapatÄ±lÄ±r.
        /// </summary>
        public static void DismissTutorialBubbleForTest()
        {
            TutorialController tutorial = FindInScene<TutorialController>();
            if (tutorial == null) return;
            try
            {
                MethodInfo skip = typeof(TutorialController).GetMethod(
                    "OnSkipClicked", BindingFlags.Instance | BindingFlags.NonPublic);
                if (skip != null) skip.Invoke(tutorial, null);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PlayModeTests] Tutorial kapatÄ±lamadÄ±: " + ex.Message);
            }
        }

        public static string HierarchyPath(Transform transform)
        {
            if (transform == null) return "<null>";
            var parts = new List<string>();
            Transform current = transform;
            while (current != null)
            {
                parts.Add(current.name);
                current = current.parent;
            }
            parts.Reverse();
            return string.Join("/", parts);
        }

        public static Vector2 ScreenPointFor(RectTransform rect)
        {
            if (rect == null) return new Vector2(float.NaN, float.NaN);
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            Camera cam = null;
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                cam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
            }
            Vector3 worldCenter = rect.TransformPoint(rect.rect.center);
            return RectTransformUtility.WorldToScreenPoint(cam, worldCenter);
        }

        /// <summary>
        /// Aktif + gÃ¶rÃ¼nÃ¼r (hierarÅŸi aktif, pozitif boyut, CanvasGroup alfa > 0,
        /// ekran iÃ§inde, RectMask2D ile kÄ±rpÄ±lmamÄ±ÅŸ) buton iÃ§in merkez ekran noktasÄ±.
        /// Saydam tÄ±klama yÃ¼zeyleri (Ã¶r. sokak spotlarÄ±) elenmez; yalnÄ±z CanvasGroup
        /// alfa 0 olan gizli butonlar elenir.
        /// </summary>
        public static bool TryGetVisibleScreenPoint(Button button, out Vector2 screenPoint)
        {
            screenPoint = new Vector2(float.NaN, float.NaN);
            if (button == null || button.gameObject == null || !button.gameObject.activeInHierarchy) return false;
            RectTransform rect = button.transform as RectTransform;
            if (rect == null || rect.rect.width <= 0.01f || rect.rect.height <= 0.01f) return false;

            float alpha = 1f;
            Transform node = button.transform;
            while (node != null)
            {
                CanvasGroup group = node.GetComponent<CanvasGroup>();
                if (group != null)
                {
                    alpha *= group.alpha;
                    if (group.ignoreParentGroups) break;
                }
                node = node.parent;
            }
            if (alpha <= 0.01f) return false;

            Canvas canvas = button.GetComponentInParent<Canvas>();
            Camera cam = null;
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                cam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
            }
            Vector3 worldCenter = rect.TransformPoint(rect.rect.center);
            screenPoint = RectTransformUtility.WorldToScreenPoint(cam, worldCenter);
            if (float.IsNaN(screenPoint.x) || float.IsNaN(screenPoint.y)) return false;
            if (screenPoint.x < 0f) return false;
            if (screenPoint.y < 0f) return false;
            if (screenPoint.x > Screen.width || screenPoint.y > Screen.height) return false;

            Transform p = button.transform;
            while (p != null)
            {
                RectMask2D mask = p.GetComponent<RectMask2D>();
                if (mask != null && mask.enabled && mask.rectTransform != null)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(mask.rectTransform, screenPoint, cam))
                        return false;
                }
                p = p.parent;
            }
            return true;
        }

        public static bool TryRaycastTop(Vector2 screenPoint, out RaycastResult top, out List<RaycastResult> results)
        {
            top = default(RaycastResult);
            results = new List<RaycastResult>();
            if (EventSystem.current == null) return false;
            var data = new PointerEventData(EventSystem.current)
            {
                position = screenPoint,
                button = PointerEventData.InputButton.Left,
                pointerId = -1
            };
            EventSystem.current.RaycastAll(data, results);
            if (results.Count == 0) return false;
            top = results[0];
            return true;
        }

        public static RaycastClickResult ClickThroughRaycast(Button button)
        {
            var result = new RaycastClickResult();
            if (EventSystem.current == null)
            {
                result.Failure = "EventSystem.current null";
                return result;
            }
            Vector2 point;
            if (!TryGetVisibleScreenPoint(button, out point))
            {
                result.Failure = "butonun gÃ¶rÃ¼nÃ¼r ekran merkezi hesaplanamadÄ±";
                return result;
            }
            result.ScreenPoint = point;

            var data = new PointerEventData(EventSystem.current)
            {
                position = point,
                button = PointerEventData.InputButton.Left,
                pressPosition = point,
                clickCount = 1,
                pointerId = -1,
                delta = Vector2.zero
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            if (hits.Count == 0)
            {
                result.Failure = "raycast isabeti yok (ekran=" + point.x.ToString("0") + "," + point.y.ToString("0") + ")";
                return result;
            }

            RaycastResult first = hits[0];
            GameObject hit = first.gameObject;
            result.TopHit = hit;
            result.TopHitPath = HierarchyPath(hit.transform);
            result.TopHitIsTargetOrDescendant = hit == button.gameObject
                || hit.transform.IsChildOf(button.transform);

            data.pointerCurrentRaycast = first;
            data.rawPointerPress = hit;
            data.pointerPressRaycast = first;
            data.eligibleForClick = true;

            GameObject downTarget = ExecuteEvents.GetEventHandler<IPointerDownHandler>(hit);
            GameObject upTarget = ExecuteEvents.GetEventHandler<IPointerUpHandler>(hit);
            GameObject clickTarget = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit);
            data.pointerPress = clickTarget;

            if (downTarget != null) ExecuteEvents.Execute(downTarget, data, ExecuteEvents.pointerDownHandler);
            if (upTarget != null) ExecuteEvents.Execute(upTarget, data, ExecuteEvents.pointerUpHandler);
            if (clickTarget != null) ExecuteEvents.Execute(clickTarget, data, ExecuteEvents.pointerClickHandler);

            result.Dispatched = clickTarget != null;
            if (clickTarget == null) result.Failure = "ilk isabette IPointerClickHandler yok";
            return result;
        }

        public static bool HasClickListener(Button button)
        {
            if (button == null || button.onClick == null) return false;
            if (button.onClick.GetPersistentEventCount() > 0) return true;
            return GetRuntimeListenerCount(button.onClick) > 0;
        }

        // UnityEventBase.m_Calls -> InvokableCallList. SÃ¼rÃ¼me gÃ¶re m_Count,
        // m_RuntimeCalls/m_PersistentCalls veya doÄŸrudan ICollection olabilir.
        public static int GetRuntimeListenerCount(UnityEventBase evt)
        {
            if (evt == null) return 0;
            object calls = ReadPrivateField(evt, "m_Calls");
            if (calls == null) return 0;
            object countValue = ReadPrivateField(calls, "m_Count");
            if (countValue is int) return (int)countValue;
            int count = 0;
            count += CountCollectionField(calls, "m_RuntimeCalls");
            count += CountCollectionField(calls, "m_PersistentCalls");
            if (count > 0) return count;
            ICollection direct = calls as ICollection;
            if (direct != null) return direct.Count;
            FieldInfo[] fields = calls.GetType().GetFields(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < fields.Length; i++)
            {
                if (fields[i].Name.IndexOf("Call", StringComparison.OrdinalIgnoreCase) < 0) continue;
                ICollection collection = fields[i].GetValue(calls) as ICollection;
                if (collection != null) count += collection.Count;
            }
            return count;
        }

        private static int CountCollectionField(object target, string fieldName)
        {
            object value = ReadPrivateField(target, fieldName);
            ICollection collection = value as ICollection;
            return collection != null ? collection.Count : 0;
        }

        private static object ReadPrivateField(object target, string fieldName)
        {
            if (target == null || string.IsNullOrEmpty(fieldName)) return null;
            for (Type type = target.GetType(); type != null && type != typeof(object); type = type.BaseType)
            {
                FieldInfo field = type.GetField(fieldName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null) return field.GetValue(target);
            }
            return null;
        }

        public static IEnumerator PressEscapeKey()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();
            if (keyboard == null)
            {
                Debug.LogWarning("[PlayModeTests] Sanal klavye cihazÄ± eklenemedi.");
                yield break;
            }
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }
    }

    internal sealed class RaycastClickResult
    {
        public bool Dispatched;
        public bool TopHitIsTargetOrDescendant;
        public Vector2 ScreenPoint;
        public GameObject TopHit;
        public string TopHitPath = "";
        public string Failure = "";

        public string Describe()
        {
            if (TopHit == null) return Failure;
            return "ilk isabet='" + TopHitPath + "' hedefMi=" + TopHitIsTargetOrDescendant
                + (string.IsNullOrEmpty(Failure) ? "" : " (" + Failure + ")");
        }
    }
}
