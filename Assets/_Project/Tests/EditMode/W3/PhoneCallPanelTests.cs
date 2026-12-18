using System.Collections.Generic;
using System.Reflection;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.Tests.W3
{
    /// <summary>
    /// QA18 / HCI18-16 + TECH18-03: telefon paneli portre eslemesi, gorsel
    /// yerlesim/cakismama, alt satir kontrasti, teklif/IOU metni, ESC/kapatma.
    /// </summary>
    public class PhoneCallPanelTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/UI/PhoneCallPanel.prefab";
        private const float PanelWidth = 1120f;
        private const float PanelHeight = 680f;

        [SetUp]
        public void SetUp()
        {
            // A11Y18-01 oncesi testlerden ayni karede kalan Esc tuketimini temizle.
            ModalEscapeGuard.Reset();
        }

        private static bool Overlaps(Rect a, Rect b)
        {
            return a.x + a.width > b.x + 0.01f && b.x + b.width > a.x + 0.01f
                && a.y + a.height > b.y + 0.01f && b.y + b.height > a.y + 0.01f;
        }

        private static bool Inside(Rect r, float width, float height)
        {
            return r.x >= -0.01f && r.y >= -0.01f
                && r.x + r.width <= width + 0.01f
                && r.y + r.height <= height + 0.01f;
        }

        private static Rect TopLeftRect(Transform root, string name)
        {
            Transform t = UiLookup.FindChild(root, name);
            Assert.IsNotNull(t, name + " prefab'ta bulunmali");
            var r = t as RectTransform;
            Assert.IsNotNull(r, name + " RectTransform");
            Assert.AreEqual(new Vector2(0f, 1f), r.anchorMin, name + " anchorMin");
            Assert.AreEqual(new Vector2(0f, 1f), r.anchorMax, name + " anchorMax");
            Assert.AreEqual(new Vector2(0f, 1f), r.pivot, name + " pivot");
            return new Rect(r.anchoredPosition.x, -r.anchoredPosition.y, r.sizeDelta.x, r.sizeDelta.y);
        }

        [Test]
        public void PortraitMap_CoversEveryPhoneCallPortraitId_AndCallerFallback()
        {
            NarrativeContent content = NarrativeCatalog.CreateDefaults();
            Assert.AreEqual(3, content.PhoneCalls.Count);
            for (int i = 0; i < content.PhoneCalls.Count; i++)
            {
                PhoneCallEntry entry = content.PhoneCalls[i];
                PhoneCallPanel.CallerPortrait key = PhoneCallPanel.ResolvePortraitKey(entry.PortraitId, entry.CallerEn);
                Assert.AreNotEqual(PhoneCallPanel.CallerPortrait.None, key, entry.Id + " portresi cozulmeli");
                string expected = PhoneCallPanel.ExpectedSpriteName(key);
                Assert.IsNotEmpty(expected);
                if (entry.Id == "necmi_street")
                {
                    Assert.AreEqual(PhoneCallPanel.CallerPortrait.KaraNecmi, key, "Kara Necmi aramasi Necmi portresi");
                    StringAssert.Contains("necmi", expected);
                    Assert.AreNotEqual(PhoneCallPanel.CallerPortrait.CommissionerHaydar, key);
                }
                else if (entry.Id == "commissioner_heat")
                {
                    Assert.AreEqual(PhoneCallPanel.CallerPortrait.CommissionerHaydar, key);
                    StringAssert.Contains("haydar", expected);
                }
                else if (entry.Id == "riza_due")
                {
                    Assert.AreEqual(PhoneCallPanel.CallerPortrait.Riza, key);
                    StringAssert.Contains("riza", expected);
                }
            }

            Assert.AreEqual(PhoneCallPanel.CallerPortrait.KaraNecmi,
                PhoneCallPanel.ResolvePortraitKey("", "Kara Necmi"), "bos portrait_id arayan adina duser");
            Assert.AreEqual(PhoneCallPanel.CallerPortrait.Riza,
                PhoneCallPanel.ResolvePortraitKey("unknown", "Riza"), "bilinmeyen id arayan adina duser");
            Assert.AreEqual(PhoneCallPanel.CallerPortrait.None,
                PhoneCallPanel.ResolvePortraitKey("unknown_portrait", "Mystery Caller"), "bilinmeyen portre None");
        }

        [Test]
        public void Prefab_WiresAllPortraitSprites_AndHasNoCommissionerDefault()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath);
            var panel = prefab.GetComponent<PhoneCallPanel>();
            Assert.IsNotNull(panel, "PhoneCallPanel bileseni");
            BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            Sprite commissioner = (Sprite)typeof(PhoneCallPanel).GetField("portraitCommissioner", flags).GetValue(panel);
            Sprite riza = (Sprite)typeof(PhoneCallPanel).GetField("portraitRiza", flags).GetValue(panel);
            Sprite necmi = (Sprite)typeof(PhoneCallPanel).GetField("portraitNecmi", flags).GetValue(panel);
            Assert.IsNotNull(commissioner, "portraitCommissioner seri alani");
            Assert.IsNotNull(riza, "portraitRiza seri alani");
            Assert.IsNotNull(necmi, "portraitNecmi seri alani");
            StringAssert.Contains("haydar", commissioner.name.ToLowerInvariant());
            StringAssert.Contains("riza", riza.name.ToLowerInvariant());
            StringAssert.Contains("necmi", necmi.name.ToLowerInvariant());
            Assert.AreNotEqual(commissioner, necmi, "Necmi portresi komiser portresi olmamali");

            Image portrait = UiLookup.FindImage(prefab.transform, "PortraitImage");
            Assert.IsNotNull(portrait, "PortraitImage");
            Assert.IsNull(portrait.sprite, "Prefab varsayilan portresi kaldirilmali (yanlis kisi gostermesin)");
        }

        [Test]
        public void Prefab_Layout_TextDoesNotOverlapPhone_AndSublineContrastMeets45()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath);
            Transform sheet = UiLookup.FindChild(prefab.transform, "PhoneSheet");
            Assert.IsNotNull(sheet, "PhoneSheet");
            Assert.AreEqual(PanelWidth, ((RectTransform)sheet).sizeDelta.x, 0.01f);
            Assert.AreEqual(PanelHeight, ((RectTransform)sheet).sizeDelta.y, 0.01f);

            Rect template = TopLeftRect(sheet, "TemplateImage");
            Rect portrait = TopLeftRect(sheet, "PortraitImage");
            Rect caller = TopLeftRect(sheet, "CallerText");
            Rect line = TopLeftRect(sheet, "LineText");
            Rect subline = TopLeftRect(sheet, "SubLineText");
            Rect close = TopLeftRect(sheet, "CloseButton");

            Rect[] all = { template, portrait, caller, line, subline, close };
            for (int i = 0; i < all.Length; i++)
            {
                Assert.IsTrue(Inside(all[i], PanelWidth, PanelHeight),
                    "telefon elemani panel siniri icinde olmali: " + all[i]);
            }
            Assert.IsFalse(Overlaps(template, portrait), "portre telefon gorselinin ustune binmemeli");
            Assert.IsFalse(Overlaps(template, caller), "arayan adi telefon gorselinin ustune binmemeli");
            Assert.IsFalse(Overlaps(template, line), "replik telefon gorselinin ustune binmemeli");
            Assert.IsFalse(Overlaps(template, subline), "alt satir telefon gorselinin ustune binmemeli");
            Assert.IsFalse(Overlaps(template, close), "buton telefon gorselinin ustune binmemeli");
            Assert.IsFalse(Overlaps(portrait, caller), "portre ile arayan adi cakismamali");
            Assert.IsFalse(Overlaps(portrait, line), "portre ile replik cakismamali");
            Assert.IsFalse(Overlaps(line, subline), "replik ile alt satir cakismamali");
            Assert.IsFalse(Overlaps(subline, close), "alt satir ile buton cakismamali");
            Assert.LessOrEqual(template.y + template.height, PanelHeight, "telefon gorseli panelden tasmamali");

            TextMeshProUGUI sublineTmp = UiLookup.FindText(prefab.transform, "SubLineText");
            TextMeshProUGUI lineTmp = UiLookup.FindText(prefab.transform, "LineText");
            TextMeshProUGUI callerTmp = UiLookup.FindText(prefab.transform, "CallerText");
            Assert.IsNotNull(sublineTmp);
            Assert.IsNotNull(lineTmp);
            Assert.IsNotNull(callerTmp);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(sublineTmp.color, UiTheme.ModalPanelColor), 4.5f,
                "alt satir kontrasti >= 4.5:1");
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(lineTmp.color, UiTheme.ModalPanelColor), 4.5f,
                "replik kontrasti >= 4.5:1");
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(callerTmp.color, UiTheme.ModalPanelColor), 4.5f,
                "arayan adi kontrasti >= 4.5:1");
            Assert.GreaterOrEqual(sublineTmp.fontSizeMax, 20f, "alt satir okunur punto");
            Assert.AreEqual(TextWrappingModes.Normal, sublineTmp.textWrappingMode);
            Assert.AreEqual(TextOverflowModes.Truncate, sublineTmp.overflowMode);
            Assert.IsTrue(UiLookup.FindChild(sheet, "CloseButton") != null);
            TextMeshProUGUI closeLabel = UiLookup.FindText(sheet, "Label");
            Assert.IsNotNull(closeLabel);
            Assert.AreEqual("GOT IT", closeLabel.text, "tek buton teklifi kabul/tesekkur anlaminda");
        }

        [Test]
        public void Runtime_Show_MapsPortraitPerCaller_HidesUnknown_ClosesWithClosedEvent()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath);
            GameObject instance = null;
            try
            {
                instance = Object.Instantiate(prefab);
                var panel = instance.GetComponent<PhoneCallPanel>();
                Assert.IsNotNull(panel);
                var portrait = UiLookup.FindImage(instance.transform, "PortraitImage");
                Assert.IsNotNull(portrait);
                NarrativeContent content = NarrativeCatalog.CreateDefaults();
                int closed = 0;
                panel.Closed += delegate { closed++; };

                for (int i = 0; i < content.PhoneCalls.Count; i++)
                {
                    PhoneCallEntry entry = content.PhoneCalls[i];
                    panel.Show(entry);
                    Assert.IsTrue(panel.IsOpen, entry.Id + " acik olmali");
                    Assert.IsTrue(portrait.enabled, entry.Id + " portre gorunur olmali");
                    Assert.IsNotNull(portrait.sprite, entry.Id + " portre sprite");
                    PhoneCallPanel.CallerPortrait key = PhoneCallPanel.ResolvePortraitKey(entry.PortraitId, entry.CallerEn);
                    string expected = PhoneCallPanel.ExpectedSpriteName(key);
                    StringAssert.Contains(expected.ToLowerInvariant(), portrait.sprite.name.ToLowerInvariant(),
                        entry.Id + " dogru portre spriti");
                    Assert.AreEqual(entry.CallerEn, UiLookup.FindText(instance.transform, "CallerText").text);
                    Assert.AreEqual(entry.LineEn, UiLookup.FindText(instance.transform, "LineText").text);
                    Assert.AreEqual(entry.SubLineEn, UiLookup.FindText(instance.transform, "SubLineText").text);
                }

                panel.Show(new PhoneCallEntry
                {
                    Id = "unknown", CallerEn = "Mystery Caller", PortraitId = "unknown_portrait",
                    LineEn = "Static on the line.", SubLineEn = "Nobody home."
                });
                Assert.IsFalse(portrait.enabled, "eslesmeyen portre gizlenmeli");
                Assert.IsNull(portrait.sprite, "eslesmeyen portrede yanlis portre kalmamali");

                panel.Show(content.FindPhone("necmi_street"));
                Assert.IsTrue(panel.HandleDismissInput(true), "ESC kapatmali");
                Assert.IsFalse(panel.IsOpen);
                Assert.AreEqual(1, closed, "ESC Closed firlatmali");
                Assert.IsFalse(panel.HandleDismissInput(true), "kapaliyken tekrar kapatmamali");

                panel.Show(content.FindPhone("riza_due"));
                Transform closeTransform = UiLookup.FindChild(instance.transform, "CloseButton");
                Assert.IsNotNull(closeTransform);
                Button closeButton = closeTransform.GetComponent<Button>();
                Assert.IsNotNull(closeButton);
                closeButton.onClick.Invoke();
                Assert.IsFalse(panel.IsOpen);
                Assert.AreEqual(2, closed, "GOT IT Closed firlatmali");
            }
            finally
            {
                if (instance != null) Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void NecmiCopy_StatesDollar100OfferAndUnder10IouCondition()
        {
            NarrativeContent content = NarrativeCatalog.CreateDefaults();
            PhoneCallEntry necmi = content.FindPhone("necmi_street");
            Assert.IsNotNull(necmi);
            StringAssert.Contains("$100", necmi.SubLineEn);
            StringAssert.Contains("under $10", necmi.SubLineEn);
            StringAssert.Contains("owe me", necmi.SubLineEn);
            StringAssert.DoesNotContain("Do not spend it twice", necmi.SubLineEn);
            StringAssert.Contains("Sunday dock", necmi.LineEn);
        }
    }
}
