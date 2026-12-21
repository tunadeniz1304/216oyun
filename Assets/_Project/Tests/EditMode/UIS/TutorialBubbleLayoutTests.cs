using System.Reflection;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.Tests
{
    public class TutorialBubbleLayoutTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        public void AllSteps_ShowFullTextClearOfVisibleButtons(int width, int height)
        {
            var root = new GameObject("TutorialBubbleLayoutTest");
            var oldBody = UiFontRegistry.BodyFont;
            var oldBold = UiFontRegistry.BoldFont;
            try
            {
                UiFontRegistry.BodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                    "Assets/_Project/Art/Fonts/Barlow-Regular SDF.asset");
                UiFontRegistry.BoldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                    "Assets/_Project/Art/Fonts/Barlow-Bold SDF.asset");
                Assert.IsNotNull(UiFontRegistry.BodyFont);
                Assert.IsNotNull(UiFontRegistry.BoldFont);

                var controller = root.AddComponent<TutorialController>();
                typeof(TutorialController).GetMethod("BuildOverlay", PrivateInstance).Invoke(controller, null);
                var canvas = root.GetComponentInChildren<Canvas>();
                var scaler = canvas.GetComponent<CanvasScaler>();
                // İki hedef de 16:9. Game View'u değiştirmeden aynı ölçeği uygula.
                float scale = width / scaler.referenceResolution.x;
                Assert.AreEqual(scale, height / scaler.referenceResolution.y, 0.001f);
                scaler.enabled = false;
                canvas.scaleFactor = scale;
                var bubble = (RectTransform)canvas.transform.Find("NecmiBubble");
                bubble.gameObject.SetActive(true);
                var apply = typeof(TutorialController).GetMethod("ApplyBubbleContent", PrivateInstance);

                foreach (var step in NecmiDialogueCatalog.CreateDefaultSteps())
                {
                    apply.Invoke(controller, new object[] { step, false, step.TextEn, step.HintEn });
                    CheckLayout(bubble, step, false, step.TextEn, step.Id + "/CityMap");

                    CheckVenue(NightPhase.Plan, false, false);
                    CheckVenue(NightPhase.Plan, true, false);
                    CheckVenue(NightPhase.Plan, true, true);
                    CheckVenue(NightPhase.Open, true, true);
                    CheckVenue(NightPhase.DecisionEvent, true, true);
                    CheckVenue(NightPhase.Report, true, true);

                    void CheckVenue(NightPhase phase, bool placed, bool dealer)
                    {
                        string body = TutorialController.ResolveVenueHintBody(step.Id, phase, placed, dealer, step.TextEn);
                        apply.Invoke(controller, new object[] { step, true, TutorialController.FitVenueBody(body), "" });
                        CheckLayout(bubble, step, true, body, $"{step.Id}/{phase}/{placed}/{dealer}");
                    }
                }
            }
            finally
            {
                UiFontRegistry.BodyFont = oldBody;
                UiFontRegistry.BoldFont = oldBold;
                Object.DestroyImmediate(root);
            }
        }

        private static void CheckLayout(RectTransform bubble, NecmiTutorialStep step, bool compact,
            string body, string context)
        {
            var next = (RectTransform)bubble.Find("NextButton");
            var skip = (RectTransform)bubble.Find("SkipButton");
            Assert.AreEqual(step.AllowManualNext, next.gameObject.activeSelf, context);
            Assert.AreEqual(!compact || !step.AllowManualNext, skip.gameObject.activeSelf, context);
            CheckText("NameText", "Kara Necmi");
            CheckText("BodyText", body);
            if (!compact) CheckText("HintText", step.HintEn);

            void CheckText(string name, string expected)
            {
                var text = bubble.Find(name).GetComponent<TextMeshProUGUI>();
                string message = context + "/" + name;
                Assert.IsTrue(text.isActiveAndEnabled, message);
                Assert.AreEqual(expected, text.text, message);
                text.ForceMeshUpdate();
                Assert.IsFalse(text.isTextTruncated, message);
                Assert.AreEqual(expected.Length, text.textInfo.characterCount, message);
                Assert.IsTrue(text.textInfo.characterInfo[expected.Length - 1].isVisible, message);
                Assert.LessOrEqual(text.renderedWidth, text.rectTransform.rect.width + 0.1f, message);
                Assert.LessOrEqual(text.renderedHeight, text.rectTransform.rect.height + 0.1f, message);

                Rect area = ScreenRect(text.rectTransform);
                if (next.gameObject.activeSelf) Assert.IsFalse(area.Overlaps(ScreenRect(next)), message + "/GOT IT");
                if (skip.gameObject.activeSelf) Assert.IsFalse(area.Overlaps(ScreenRect(skip)), message + "/SKIP");
            }
        }

        private static Rect ScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
    }
}
