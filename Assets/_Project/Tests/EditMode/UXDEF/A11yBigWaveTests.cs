using System.Collections;
using System.Reflection;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// QA18 A11Y buyuk dalga (A11Y18-01/02/07/08 + 720p okunabilirlik):
    /// odak navigatoru/odak halkasi/Esc matrisi, Accessibility ayarlari ve
    /// PlayerPrefs kaliciligi, Reduce Motion efekt kapanmalari, renk korlugu
    /// guvenli palet + semboller, hile/refleks yardimi ve 720p font tabani.
    /// </summary>
    [TestFixture]
    public class A11yBigWaveTests
    {
        private const string PausePrefabPath = "Assets/_Project/Prefabs/UI/PauseSettingsPanel.prefab";

        [SetUp]
        public void SetUp()
        {
            A11ySettings.ResetToDefaults();
            FocusNavigator.ResetForTests();
            ModalEscapeGuard.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            FocusNavigator.ResetForTests();
            A11ySettings.ResetToDefaults();
            ModalEscapeGuard.Reset();
        }

        private static void AssertContrast(Color fg, Color bg, float min, string label)
        {
            float ratio = UiTheme.ContrastRatio(fg, bg);
            Assert.GreaterOrEqual(ratio, min,
                label + " kontrast " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        private static Button MakeButton(Transform parent, string name)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            if (parent != null) obj.transform.SetParent(parent, false);
            return obj.GetComponent<Button>();
        }

        private static void InvokeAwake(MonoBehaviour component)
        {
            MethodInfo awake = component.GetType().GetMethod("Awake",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(awake, component.GetType().Name + ".Awake");
            awake.Invoke(component, null);
        }

        // ==================================================================
        // A11Y18-01: odak halkasi / FocusNavigator / Esc matrisi
        // ==================================================================

        [Test]
        public void FocusRing_Shows3pxGoldOutlineOnSelect_AndRestoresOnDeselect()
        {
            var obj = new GameObject("RingButton", typeof(RectTransform), typeof(Image), typeof(Button));
            try
            {
                Image image = obj.GetComponent<Image>();
                image.color = UiTheme.Navy700;
                UiFocusRing ring = UiFocusRing.Ensure(obj);
                Assert.IsNotNull(ring);
                Assert.AreEqual(3f, UiFocusRing.RingThickness, 0.001f);
                Assert.AreEqual(UiTheme.Gold400, UiFocusRing.RingColor);

                ((ISelectHandler)ring).OnSelect(null);
                Outline outline = obj.GetComponent<Outline>();
                Assert.IsNotNull(outline, "odak halkasi Outline bileseni olusturur");
                Assert.IsTrue(outline.enabled, "seciliyken halka gorunur");
                Assert.AreEqual(UiFocusRing.RingColor, outline.effectColor);
                Assert.AreEqual(3f, outline.effectDistance.x, 0.001f, "3 px altin halka");
                Assert.IsTrue(ring.IsSelected);

                ((IDeselectHandler)ring).OnDeselect(null);
                Assert.IsFalse(outline.enabled, "deselect'te halka kapanir");
                Assert.IsFalse(ring.IsSelected);
            }
            finally
            {
                Object.DestroyImmediate(obj);
            }
        }

        [Test]
        public void FocusRing_PreservesExistingOutlineOnDeselect()
        {
            var obj = new GameObject("CardButton", typeof(RectTransform), typeof(Image), typeof(Button));
            try
            {
                Image image = obj.GetComponent<Image>();
                Outline existing = obj.AddComponent<Outline>();
                existing.effectColor = UiTheme.GoldBorder;
                existing.effectDistance = new Vector2(1.5f, -1.5f);
                existing.enabled = true;

                UiFocusRing ring = UiFocusRing.Ensure(obj);
                ((ISelectHandler)ring).OnSelect(null);
                Outline outline = obj.GetComponent<Outline>();
                Assert.AreEqual(UiTheme.Gold400, outline.effectColor);
                Assert.AreEqual(3f, outline.effectDistance.x, 0.001f);

                ((IDeselectHandler)ring).OnDeselect(null);
                Assert.IsTrue(outline.enabled, "taban Outline etkinligi korunur");
                Assert.AreEqual(UiTheme.GoldBorder, outline.effectColor);
                Assert.AreEqual(1.5f, outline.effectDistance.x, 0.001f);
                Assert.IsNotNull(image);
            }
            finally
            {
                Object.DestroyImmediate(obj);
            }
        }

        [Test]
        public void FocusScope_SetsFirstFocus_TrapsBackground_ExplicitNavigation_TabCycles_AndRestoresFocus()
        {
            var root = new GameObject("FocusRoot");
            var bgObj = new GameObject("BackgroundButton", typeof(RectTransform), typeof(Image), typeof(Button));
            try
            {
                Button b0 = MakeButton(root.transform, "Btn0");
                Button b1 = MakeButton(root.transform, "Btn1");
                Button b2 = MakeButton(root.transform, "Btn2");
                Button bg = bgObj.GetComponent<Button>();
                FocusNavigator.SetSelected(bgObj);

                object owner = new object();
                bool escaped = false;
                ModalFocusScope scope = FocusNavigator.OpenScope(owner, root, b0.gameObject, delegate
                {
                    escaped = true;
                    FocusNavigator.CloseScope(owner);
                });
                Assert.IsNotNull(scope);
                Assert.AreEqual(1, FocusNavigator.OpenScopeCount);
                Assert.AreEqual(b0.gameObject, FocusNavigator.CurrentSelected(), "acilista ilk odak");
                Assert.IsFalse(bg.interactable, "arka plan Selectable etkilesimsiz (odak tuzagi)");

                // Explicit Navigation: liste sirasi ve dongu.
                Assert.AreEqual(Navigation.Mode.Explicit, b0.navigation.mode);
                Assert.AreEqual(b1, b0.navigation.selectOnDown);
                Assert.AreEqual(b0, b2.navigation.selectOnDown, "son oge ilk ogeye sarar");
                Assert.AreEqual(b2, b0.navigation.selectOnUp, "geri yon ilk oge son ogeye sarar");
                Assert.AreEqual(b0, b1.navigation.selectOnLeft);
                Assert.AreEqual(b2, b1.navigation.selectOnRight);

                // Tab / Shift+Tab dongusu.
                Assert.IsTrue(FocusNavigator.HandleTab(false));
                Assert.AreEqual(b1.gameObject, FocusNavigator.CurrentSelected());
                Assert.IsTrue(FocusNavigator.HandleTab(false));
                Assert.AreEqual(b2.gameObject, FocusNavigator.CurrentSelected());
                Assert.IsTrue(FocusNavigator.HandleTab(false));
                Assert.AreEqual(b0.gameObject, FocusNavigator.CurrentSelected(), "Tab basa doner");
                Assert.IsTrue(FocusNavigator.HandleTab(true));
                Assert.AreEqual(b2.gameObject, FocusNavigator.CurrentSelected(), "Shift+Tab geriye doner");

                // Esc kapsam eylemini calistirir ve guard'i tuketir.
                Assert.IsTrue(FocusNavigator.HandleEscape());
                Assert.IsTrue(escaped);
                Assert.IsTrue(ModalEscapeGuard.ConsumedThisFrame, "Esc tuketildi");
                Assert.AreEqual(0, FocusNavigator.OpenScopeCount);
                Assert.IsTrue(bg.interactable, "arka plan etkilesimi geri gelir");
                Assert.AreEqual(bgObj, FocusNavigator.CurrentSelected(), "kapanista onceki odaga donus");
            }
            finally
            {
                FocusNavigator.ResetForTests();
                Object.DestroyImmediate(bgObj);
                Object.DestroyImmediate(root);
            }
        }

        [TestCase("newspaper")]
        [TestCase("phone")]
        [TestCase("decision_event")]
        [TestCase("instant_event")]
        [TestCase("night_report")]
        [TestCase("wardrobe")]
        [TestCase("staff")]
        [TestCase("plan")]
        [TestCase("save_slots")]
        [TestCase("city_map_confirm")]
        [TestCase("ranking")]
        [TestCase("cutscene")]
        [TestCase("pause_settings")]
        public void EscapeMatrix_TopModalOnly_ClosesAndConsumesGuard(string modalName)
        {
            var root = new GameObject("Modal_" + modalName);
            var outerRoot = new GameObject("OuterModal");
            try
            {
                Button first = MakeButton(root.transform, "Primary");
                Button outerFirst = MakeButton(outerRoot.transform, "OuterPrimary");
                object outerOwner = new object();
                object modalOwner = new object();
                bool outerClosed = false;
                bool modalClosed = false;
                FocusNavigator.OpenScope(outerOwner, outerRoot, outerFirst.gameObject, delegate
                {
                    outerClosed = true;
                    FocusNavigator.CloseScope(outerOwner);
                });
                FocusNavigator.OpenScope(modalOwner, root, first.gameObject, delegate
                {
                    modalClosed = true;
                    FocusNavigator.CloseScope(modalOwner);
                });

                // Ayarlar acilma karari: baska modal kapsami varken ESC Pause/Settings acmaz.
                bool otherModalOpen = FocusNavigator.HasOpenScopeOtherThan(new object());
                Assert.IsFalse(PauseSettingsPanel.ShouldOpenOnEscape(false, false, otherModalOpen,
                    ModalEscapeGuard.ConsumedThisFrame), modalName + " acikken Ayarlar acilmaz");
                Assert.IsFalse(PauseSettingsPanel.ShouldOpenOnEscape(false, false, true, true));

                Assert.IsTrue(FocusNavigator.HandleEscape(), modalName + " ESC ile kapanir");
                Assert.IsTrue(modalClosed, modalName + " kapatma eylemi cagrildi");
                Assert.IsTrue(ModalEscapeGuard.ConsumedThisFrame, modalName + " guard'i tuketir");
                Assert.IsFalse(outerClosed, "yalniz en ust modal kapanir");
                Assert.AreEqual(1, FocusNavigator.OpenScopeCount);

                Assert.IsTrue(FocusNavigator.HandleEscape());
                Assert.IsTrue(outerClosed);
                Assert.AreEqual(0, FocusNavigator.OpenScopeCount);
            }
            finally
            {
                FocusNavigator.ResetForTests();
                Object.DestroyImmediate(outerRoot);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void FocusScope_NoScope_HandleEscapeReturnsFalse_SoSettingsCanOpen()
        {
            Assert.IsFalse(FocusNavigator.HandleEscape());
            Assert.IsFalse(ModalEscapeGuard.ConsumedThisFrame);
            Assert.IsTrue(PauseSettingsPanel.ShouldOpenOnEscape(false, false,
                FocusNavigator.HasOpenScopeOtherThan(new object()), ModalEscapeGuard.ConsumedThisFrame),
                "modal yokken ESC Ayarlar'i acar");
            Assert.IsFalse(PauseSettingsPanel.ShouldOpenOnEscape(true, false, false, false),
                "Ayarlar acikken ESC kapatma yoludur");
        }

        // ==================================================================
        // A11Y18-02: ayarlar + PlayerPrefs + panel layout
        // ==================================================================

        [Test]
        public void A11ySettings_RoundTripThroughPlayerPrefs_WithHeKeys()
        {
            Assert.AreEqual(0, A11ySettings.TextScaleOption);
            Assert.AreEqual(1f, A11ySettings.TextScale, 0.0001f);
            Assert.IsFalse(A11ySettings.ReduceMotion);
            Assert.IsFalse(A11ySettings.Colorblind);
            Assert.AreEqual(0, A11ySettings.AssistOption);

            A11ySettings.TextScaleOption = 2;
            A11ySettings.ReduceMotion = true;
            A11ySettings.Colorblind = true;
            A11ySettings.AssistOption = 2;

            Assert.AreEqual(2, PlayerPrefs.GetInt("he_a11y_text_scale", -1));
            Assert.AreEqual(1, PlayerPrefs.GetInt("he_a11y_reduce_motion", -1));
            Assert.AreEqual(1, PlayerPrefs.GetInt("he_a11y_colorblind", -1));
            Assert.AreEqual(2, PlayerPrefs.GetInt("he_a11y_assist", -1));
            Assert.AreEqual(1.30f, A11ySettings.TextScale, 0.0001f);
            Assert.IsTrue(A11ySettings.ReduceMotion);
            Assert.IsTrue(A11ySettings.Colorblind);
            Assert.AreEqual(A11ySettings.AssistMode.Slow, A11ySettings.Assist);
            Assert.AreEqual(1.5f, A11ySettings.AssistBarPeriodMultiplier, 0.0001f);
            Assert.AreEqual(1f, A11ySettings.AssistWindowMultiplier, 0.0001f);

            A11ySettings.AssistOption = 1;
            Assert.AreEqual(1.5f, A11ySettings.AssistWindowMultiplier, 0.0001f);
            Assert.AreEqual(1f, A11ySettings.AssistBarPeriodMultiplier, 0.0001f);

            A11ySettings.TextScaleOption = 99;
            Assert.AreEqual(2, A11ySettings.TextScaleOption, "secenek siniri kirpilir");
            A11ySettings.AssistOption = -5;
            Assert.AreEqual(0, A11ySettings.AssistOption);
        }

        [Test]
        public void A11ySettings_ClampsAndFormatsLabels()
        {
            Assert.AreEqual("100%", A11ySettings.FormatTextScaleOption(0));
            Assert.AreEqual("115%", A11ySettings.FormatTextScaleOption(1));
            Assert.AreEqual("130%", A11ySettings.FormatTextScaleOption(2));
            Assert.AreEqual("Normal", A11ySettings.FormatAssistOption(0));
            Assert.AreEqual("Wide", A11ySettings.FormatAssistOption(1));
            Assert.AreEqual("Slow", A11ySettings.FormatAssistOption(2));
            Assert.AreEqual(1.15f, A11ySettings.TextScaleFactors[1], 0.0001f);
            Assert.AreEqual(1.30f, A11ySettings.TextScaleFactors[2], 0.0001f);
        }

        [Test]
        public void TextScale_AppliesMultiplierToFontAndAutoSizeBounds_Idempotently()
        {
            var obj = new GameObject("ScaledText", typeof(RectTransform));
            try
            {
                TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
                tmp.fontSize = 20f;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMax = 22f;
                tmp.fontSizeMin = 14f;
                UiA11yTextScale scaler = obj.AddComponent<UiA11yTextScale>();

                scaler.Apply(tmp, 1.30f, 1920, 1080);
                Assert.AreEqual(26f, tmp.fontSize, 0.01f);
                Assert.AreEqual(28.6f, tmp.fontSizeMax, 0.02f);
                Assert.AreEqual(18.2f, tmp.fontSizeMin, 0.02f);
                Assert.AreEqual(20f, scaler.BaseFontSize, 0.001f, "temel punto saklanir");

                // Ikinci uygulama taban uzerinden hesaplar (cift carpan yok).
                scaler.Apply(tmp, 1.30f, 1920, 1080);
                Assert.AreEqual(26f, tmp.fontSize, 0.01f);

                scaler.Apply(tmp, 1.15f, 1920, 1080);
                Assert.AreEqual(23f, tmp.fontSize, 0.01f);
                Assert.AreEqual(25.3f, tmp.fontSizeMax, 0.02f);

                scaler.Apply(tmp, 1f, 1920, 1080);
                Assert.AreEqual(20f, tmp.fontSize, 0.01f);
                Assert.AreEqual(22f, tmp.fontSizeMax, 0.01f);
                Assert.AreEqual(14f, tmp.fontSizeMin, 0.01f);
            }
            finally
            {
                Object.DestroyImmediate(obj);
            }
        }

        // ==================================================================
        // 720p okunabilirlik
        // ==================================================================

        [Test]
        public void Canvas720p_ScaleFactorMatchesCanvasScaler_AndCriticalFontsStayReadable()
        {
            Assert.AreEqual(1920f, UiA11y.CanvasReferenceWidth, 0.01f);
            Assert.AreEqual(1080f, UiA11y.CanvasReferenceHeight, 0.01f);
            Assert.AreEqual(0.5f, UiA11y.CanvasMatchWidthOrHeight, 0.001f);

            float factor = UiA11y.ResolveCanvasScaleFactor(1280, 720);
            Assert.AreEqual(2f / 3f, factor, 0.001f, "1280x720 olcek carpani 0.667");
            Assert.AreEqual(1f, UiA11y.ResolveCanvasScaleFactor(1920, 1080), 0.001f);
            Assert.AreEqual(1f, UiA11y.ResolveCanvasScaleFactor(0, 0), 0.001f, "gecersiz ekran icin guvenli 1");

            Assert.IsTrue(UiA11y.Is720pClass(1280, 720));
            Assert.IsFalse(UiA11y.Is720pClass(1920, 1080));
            Assert.AreEqual(12f, UiA11y.EffectiveFontPx(18f, 1280, 720), 0.01f, "18 px -> 12 px");

            // 720p'de 14-16 px metinler 12 px'in altina inmez (18 referans punto tabani).
            float from16 = UiA11y.ResolveScaledFontSize(16f, 1f, 1280, 720);
            Assert.GreaterOrEqual(from16, 18f - 0.01f, "16 -> 18 taban");
            Assert.GreaterOrEqual(UiA11y.EffectiveFontPx(from16, 1280, 720), 12f - 0.01f);
            Assert.AreEqual(18f, UiA11y.ResolveScaledFontSize(18f, 1f, 1280, 720), 0.01f);
            float from14 = UiA11y.ResolveScaledFontSize(14f, 1f, 1280, 720);
            Assert.GreaterOrEqual(UiA11y.EffectiveFontPx(from14, 1280, 720), 12f - 0.01f);
            // 1080p'de taban yukseltmesi yok.
            Assert.AreEqual(16f, UiA11y.ResolveScaledFontSize(16f, 1f, 1920, 1080), 0.01f);
            // Kullanici metin olcegi 720p tabaniyla birlikte calisir.
            float scaled = UiA11y.ResolveScaledFontSize(18f, 1.30f, 1280, 720);
            Assert.AreEqual(23.4f, scaled, 0.01f);
            Assert.GreaterOrEqual(UiA11y.EffectiveFontPx(scaled, 1280, 720), 12f - 0.01f);
            Assert.GreaterOrEqual(UiA11y.MinReadablePxAt720, 12f);
            Assert.GreaterOrEqual(UiA11y.MinCriticalFontSize, 18f);
        }

        [Test]
        public void TextScaleComponent_Applies720pFloor()
        {
            var obj = new GameObject("Small720Text", typeof(RectTransform));
            try
            {
                TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
                tmp.fontSize = 16f;
                tmp.enableAutoSizing = false;
                UiA11yTextScale scaler = obj.AddComponent<UiA11yTextScale>();
                scaler.Apply(tmp, 1f, 1280, 720);
                Assert.GreaterOrEqual(UiA11y.EffectiveFontPx(tmp.fontSize, 1280, 720), 12f - 0.01f,
                    "720p'de 12 px alti kalmaz");
                scaler.Apply(tmp, 1f, 1920, 1080);
                Assert.AreEqual(16f, tmp.fontSize, 0.01f, "1080p'de taban punto korunur");
            }
            finally
            {
                Object.DestroyImmediate(obj);
            }
        }

        // ==================================================================
        // A11Y18-07: Reduce Motion
        // ==================================================================

        [Test]
        public void ReduceMotion_DisablesFlickerVignettePulseAndHeatStrobeOscillation()
        {
            A11ySettings.ReduceMotion = true;
            Assert.AreEqual(1f, FlickerMath.Evaluate(FlickerMode.NeonBurst, 2.35f, 0.42f, 0.06f, true), 0.0001f);
            Assert.AreEqual(1f, FlickerMath.Evaluate(FlickerMode.BulbWarm, 1.1f, 0.2f, 0.06f, true), 0.0001f);
            Assert.AreEqual(0.28f, VignetteMath.StrengthAt(0.28f, 1.234f, true), 0.0001f);
            Assert.AreEqual(HeatStrobe.EdgeIntensity(90f), HeatStrobe.StaticRedEdgeAlpha(90f), 0.0001f);
            Assert.AreEqual(HeatStrobe.EdgeIntensity(90f) * 0.5f, HeatStrobe.StaticBlueEdgeAlpha(90f), 0.0001f);
            Assert.AreEqual(HeatStrobe.EdgeIntensity(75f), HeatStrobe.StaticRedEdgeAlpha(75f), 0.0001f);

            // Kapaliyken eski (animasyonlu) davranis surer.
            float animated = FlickerMath.Evaluate(FlickerMode.BulbWarm, 1.1f, 0.2f, 0.06f, false);
            Assert.Greater(Mathf.Abs(animated - 1f), 0.0001f, "Reduce Motion kapaliyken titreme animasyonlu kalir");
        }

        [Test]
        public void ReduceMotion_CoinBurstAndCountUpsBecomeInstant()
        {
            A11ySettings.ReduceMotion = true;
            var burstObj = new GameObject("Burst", typeof(RectTransform));
            var countObj = new GameObject("Count", typeof(RectTransform));
            var labelObj = new GameObject("Label", typeof(RectTransform));
            try
            {
                CoinBurst burst = burstObj.AddComponent<CoinBurst>();
                burst.Burst(true, 16);
                Assert.AreEqual(0, burst.PooledCount, "Reduce Motion'da altin parcacigi olusmaz");
                Assert.AreEqual(0, burst.ActiveCount);

                TextMeshProUGUI text = labelObj.AddComponent<TextMeshProUGUI>();
                JuiceCountUp count = labelObj.AddComponent<JuiceCountUp>();
                Assert.IsNotNull(count);
                count.Play("$123", 0.5f);
                Assert.IsFalse(count.IsPlaying, "rapor sayaci anlik");
                Assert.AreEqual("$123", count.ShownText);
                Assert.IsFalse(text == null);
            }
            finally
            {
                Object.DestroyImmediate(burstObj);
                Object.DestroyImmediate(countObj);
                Object.DestroyImmediate(labelObj);
            }
        }

        [Test]
        public void ReduceMotion_PopTweenSkipsPulseShakeAndIntroScale()
        {
            A11ySettings.ReduceMotion = true;
            var obj = new GameObject("TweenTarget", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                CanvasGroup group = obj.GetComponent<CanvasGroup>();
                UiPopTween tween = UiPopTween.Ensure(obj);
                Assert.IsNotNull(tween);
                group.alpha = 1f;
                tween.PlayPanelIntro();
                Assert.AreEqual(1f, group.alpha, 0.001f, "panel introsu anlik");
                Assert.AreEqual(Vector3.one, obj.transform.localScale);

                tween.PlayPulse();
                tween.PlayShake(8f);
                Assert.AreEqual(Vector3.one, obj.transform.localScale);
                Assert.AreEqual(Vector3.zero, obj.transform.localPosition);
            }
            finally
            {
                Object.DestroyImmediate(obj);
            }
        }

        // ==================================================================
        // A11Y18-08: renk korlugu guvenli palet + semboller
        // ==================================================================

        [Test]
        public void ColorblindPalette_MapsGreenRedToHighContrastBlueOrange()
        {
            Color positive = UiA11y.MapColor(UiTheme.ModalSuccess);
            Color negative = UiA11y.MapColor(UiTheme.ModalDanger);
            Assert.AreEqual(UiA11y.ColorblindBlue, positive);
            Assert.AreEqual(UiA11y.ColorblindOrange, negative);
            Assert.AreEqual(UiTheme.Hex("5CC8FF"), positive);
            Assert.AreEqual(UiTheme.Hex("FFB020"), negative);
            AssertContrast(positive, UiTheme.Navy700, 4.5f, "pozitif mavi / modal zemin");
            AssertContrast(negative, UiTheme.Navy700, 4.5f, "negatif turuncu / modal zemin");
            AssertContrast(positive, UiTheme.Hex("283442"), 4.5f, "pozitif mavi / rapor zemin");
            AssertContrast(negative, UiTheme.Hex("283442"), 4.5f, "negatif turuncu / rapor zemin");
            Assert.AreNotEqual(positive, negative, "pozitif/negatif ayrimi korunur");

            Color blueOnLight = UiA11y.MapColor(UiTheme.Green700);
            Color amberOnLight = UiA11y.MapColor(UiTheme.Red700);
            Assert.AreEqual(UiTheme.Hex("0B5C8A"), blueOnLight);
            Assert.AreEqual(UiTheme.Hex("8A4B00"), amberOnLight);
            AssertContrast(blueOnLight, UiTheme.Cream100, 4.5f, "mavi metin / krem");
            AssertContrast(amberOnLight, UiTheme.Cream100, 4.5f, "amber metin / krem");
            AssertContrast(UiA11y.ColorblindBlueFill, UiTheme.Ink900, 4.5f, "mavi dolgu / koyu murekkep");
            AssertContrast(UiA11y.ColorblindAmberFill, UiTheme.Cream100, 4.5f, "amber dolgu / krem metin");

            // Bilinmeyen renk degismeden doner; esleme idempotenttir.
            Assert.AreEqual(UiTheme.Gold400, UiA11y.MapColor(UiTheme.Gold400));
            Assert.AreEqual(positive, UiA11y.MapColor(positive));
            Assert.IsFalse(string.IsNullOrEmpty(UiA11y.GlyphWarning));
            Assert.IsFalse(string.IsNullOrEmpty(UiA11y.GlyphCheck));
            Assert.IsFalse(string.IsNullOrEmpty(UiA11y.GlyphCross));
            Assert.IsFalse(string.IsNullOrEmpty(UiA11y.GlyphQuestion));
            Assert.IsFalse(string.IsNullOrEmpty(UiA11y.GlyphPositive));
            Assert.IsFalse(string.IsNullOrEmpty(UiA11y.GlyphNegative));
            Assert.IsFalse(string.IsNullOrEmpty(UiA11y.GlyphUp));
            Assert.IsFalse(string.IsNullOrEmpty(UiA11y.GlyphDown));
        }

        [Test]
        public void ColorblindPalette_AffectsDecisionChips_Actions_SaveSlots_AndKeepsGlyphs()
        {
            var positiveEntry = new DecisionEffectPreviewEntry
            {
                Resource = ResourceKind.Cash, Label = "Cash", SignedText = "+$150",
                IsPositive = true, Amount = 150f
            };
            var negativeEntry = new DecisionEffectPreviewEntry
            {
                Resource = ResourceKind.Cash, Label = "Cash", SignedText = "",
                IsPositive = false, Amount = -150f
            };
            Color originalPositive = new Color32(0x7b, 0xe4, 0x95, 0xff);
            Color originalNegative = new Color32(0xff, 0x8a, 0x7a, 0xff);
            Assert.AreEqual(originalPositive, DecisionEventCard.EffectEntryColor(positiveEntry));
            Assert.AreEqual(originalNegative, DecisionEventCard.EffectEntryColor(negativeEntry));

            A11ySettings.Colorblind = true;
            Assert.AreEqual(UiA11y.ColorblindBlue, DecisionEventCard.EffectEntryColor(positiveEntry));
            Assert.AreEqual(UiA11y.ColorblindOrange, DecisionEventCard.EffectEntryColor(negativeEntry));
            StringAssert.Contains(UiA11y.GlyphNegative, DecisionEventCard.EffectEntryText(negativeEntry),
                "renk korlugu modunda isaret sembolu zorlanir");
            Assert.AreEqual(UiA11y.ColorblindBlueFill, StreetMiniTableView.ActionButtonBackground("Higher"));
            Assert.AreEqual(UiA11y.ColorblindAmberFill, StreetMiniTableView.ActionButtonBackground("Lower"));
            AssertContrast(StreetMiniTableView.ActionButtonForeground("Higher"),
                StreetMiniTableView.ActionButtonBackground("Higher"), 4.5f, "Higher butonu CVD");
            AssertContrast(StreetMiniTableView.ActionButtonForeground("Lower"),
                StreetMiniTableView.ActionButtonBackground("Lower"), 4.5f, "Lower butonu CVD");
            Assert.AreEqual(UiA11y.ColorblindAmberFill, UiGameCards.ChipBackground(ChipTone.Red));
            Assert.AreEqual(UiA11y.ColorblindBlueFill, UiGameCards.ChipBackground(ChipTone.Green));
            Assert.AreEqual(UiA11y.ColorblindBlueOnLight,
                UiA11y.SemanticColor(PlanPanelSkin.ReadinessOkMedal));

            // 23_save_slots: negatif kasa cipi daima uyari tonu + kalici sembol tasir (HCI18-04).
            Assert.AreEqual(ChipTone.Red, SaveSlotsPanel.CashChipTone(-9251));
            Assert.AreEqual(ChipTone.Green, SaveSlotsPanel.CashChipTone(78038));
            Assert.AreEqual("$78,038", SaveSlotsPanel.FormatCashChip(78038));
            StringAssert.StartsWith(SaveSlotsPanel.NegativeCashGlyph, SaveSlotsPanel.FormatCashChip(-9251));
            Assert.IsTrue(StreetMiniTableView.ActionButtonBackground("Lower") != UiTheme.Red600);

            A11ySettings.Colorblind = false;
            Assert.AreEqual(UiTheme.Green500, StreetMiniTableView.ActionButtonBackground("Higher"));
            Assert.AreEqual(UiTheme.Red600, StreetMiniTableView.ActionButtonBackground("Lower"));
            Assert.AreEqual(ChipTone.Red, SaveSlotsPanel.CashChipTone(-1), "sembol/tone ayardan bagimsiz");
        }

        // ==================================================================
        // A11Y18-02: Cheat/Reflex Assist
        // ==================================================================

        [Test]
        public void AssistTiming_NormalWideSlow_ScaleWindowsAndBarPeriod()
        {
            Assert.AreEqual(0, A11ySettings.AssistOption);
            Assert.AreEqual(StreetCheatTiming.GoodBaseSeconds, StreetCheatTiming.GetGoodWindow(1), 0.0001f);
            Assert.AreEqual(StreetCheatTiming.PerfectBaseSeconds, StreetCheatTiming.GetPerfectWindow(1), 0.0001f);
            Assert.AreEqual(StreetCheatTiming.HiLoBarPeriodSeconds, StreetCheatTiming.EffectiveBarPeriodSeconds, 0.0001f);

            // Wide: +%50 zaman penceresi, cubuk periyodu ayni.
            A11ySettings.Assist = A11ySettings.AssistMode.Wide;
            Assert.AreEqual(StreetCheatTiming.GoodBaseSeconds * 1.5f, StreetCheatTiming.GetGoodWindow(1), 0.0001f);
            Assert.AreEqual(StreetCheatTiming.PerfectBaseSeconds * 1.5f, StreetCheatTiming.GetPerfectWindow(1), 0.0001f);
            Assert.AreEqual(StreetCheatTiming.HiLoBarPeriodSeconds, StreetCheatTiming.EffectiveBarPeriodSeconds, 0.0001f);
            ReflexChallengeConfig wideCfg = StreetGameRules.BuildReflexConfig(GameKind.HiLo, 1);
            Assert.AreEqual(StreetCheatTiming.GoodBaseSeconds * 1.5f, wideCfg.GoodWindowSeconds, 0.0001f);

            // Slow: bar periyodu x1.5, pencere normal.
            A11ySettings.Assist = A11ySettings.AssistMode.Slow;
            Assert.AreEqual(StreetCheatTiming.GoodBaseSeconds, StreetCheatTiming.GetGoodWindow(1), 0.0001f);
            Assert.AreEqual(StreetCheatTiming.HiLoBarPeriodSeconds * 1.5f,
                StreetCheatTiming.EffectiveBarPeriodSeconds, 0.0001f);
            ReflexChallengeConfig slowCfg = StreetGameRules.BuildReflexConfig(GameKind.HiLo, 1);
            Assert.AreEqual(StreetCheatTiming.HiLoBarPeriodSeconds * 1.5f * StreetCheatTiming.HiLoBarTargetPosition,
                slowCfg.TargetSeconds, 0.0001f);

            var viewObj = new GameObject("ReflexView", typeof(RectTransform));
            try
            {
                ReflexKeyboardView view = viewObj.AddComponent<ReflexKeyboardView>();
                Assert.AreEqual(3f, view.BarPeriodSeconds, 0.0001f, "Slow cubuk periyodu 3 sn");
                A11ySettings.Assist = A11ySettings.AssistMode.Normal;
                Assert.AreEqual(2f, view.BarPeriodSeconds, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(viewObj);
            }
        }

        // ==================================================================
        // Ayarlar paneli layout + runtime ACCESSIBILITY bolumu
        // ==================================================================

        [Test]
        public void SettingsPanel_AccessibilityLayoutFitsPanel_WithoutOverlap()
        {
            Assert.IsTrue(PauseSettingsPanel.ContentFits(), "tum ayar ogeleri panele sigar");
            Assert.LessOrEqual(PauseSettingsPanel.PanelHeight, 1080f);
            Assert.AreEqual(964f, PauseSettingsPanel.PanelHeight, 0.01f);

            Rect gameplay = PauseSettingsPanel.SectionTitleRect(2);
            Rect a11y = PauseSettingsPanel.SectionTitleRect(3);
            Assert.Greater(a11y.yMin, gameplay.yMax, "ACCESSIBILITY bolumu GAMEPLAY altinda");
            Assert.GreaterOrEqual(PauseSettingsPanel.AccessibilityRowHeight, UiTheme.MinTouchTarget);

            Rect prev = a11y;
            for (int i = 0; i < 4; i++)
            {
                Rect row = PauseSettingsPanel.AccessibilityRowRect(i);
                Assert.GreaterOrEqual(row.yMin, prev.yMax + 4f - 0.01f, "satir " + i + " oncekine binmez");
                Assert.GreaterOrEqual(row.height, 44f);
                Assert.GreaterOrEqual(row.xMin, PauseSettingsPanel.ContentLeft - 0.01f);
                Assert.LessOrEqual(row.xMax, PauseSettingsPanel.PanelWidth - PauseSettingsPanel.ContentLeft + 0.01f);
                prev = row;
            }
            for (int i = 0; i < 3; i++)
            {
                Rect opt = PauseSettingsPanel.AccessibilityOptionRect(0, i);
                Rect optAssist = PauseSettingsPanel.AccessibilityOptionRect(3, i);
                Assert.GreaterOrEqual(opt.height, 44f, "metin olcegi dugmesi 44 px hedef");
                Assert.LessOrEqual(opt.xMax, PauseSettingsPanel.ContentLeft + PauseSettingsPanel.ContentWidth + 0.01f);
                Assert.LessOrEqual(optAssist.xMax, PauseSettingsPanel.ContentLeft + PauseSettingsPanel.ContentWidth + 0.01f);
                if (i > 0)
                {
                    Assert.LessOrEqual(PauseSettingsPanel.AccessibilityOptionRect(0, i - 1).xMax + 8f, opt.xMin + 0.01f,
                        "secenek dugmeleri arasinda bosluk");
                }
            }
            Assert.LessOrEqual(PauseSettingsPanel.AccessibilityRowRect(3).yMax + 12f - 0.01f,
                PauseSettingsPanel.ResumeRect().yMin, "RESUME erisilebilirlik satirlarinin altinda");
            Assert.LessOrEqual(PauseSettingsPanel.ResumeRect().yMax + 8f - 0.01f,
                PauseSettingsPanel.BackToMenuTop);
            Assert.LessOrEqual(PauseSettingsPanel.BackToMenuTop + PauseSettingsPanel.BackToMenuHeight,
                PauseSettingsPanel.PanelHeight);
        }

        [Test]
        public void SettingsPanel_RuntimeCreatesAccessibilityControls_AndOpensFocusScope()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PausePrefabPath);
            Assert.IsNotNull(prefab, PausePrefabPath);
            GameObject instance = null;
            var extra = new GameObject("BackgroundExtra", typeof(RectTransform), typeof(Image), typeof(Button));
            try
            {
                instance = Object.Instantiate(prefab);
                var pause = instance.GetComponent<PauseSettingsPanel>();
                Assert.IsNotNull(pause);
                InvokeAwake(pause);

                Transform panel = UiLookup.FindChild(instance.transform, "SettingsPanel");
                Assert.IsNotNull(panel);
                RectTransform panelRect = panel as RectTransform;
                Assert.IsNotNull(panelRect);
                Assert.GreaterOrEqual(panelRect.sizeDelta.y, PauseSettingsPanel.PanelHeight - 0.5f,
                    "eski prefab paneli yeni yukseklige tasinir");

                Assert.IsNotNull(UiLookup.FindText(panel, "AccessibilitySectionTitle"), "ACCESSIBILITY basligi");
                Assert.IsNotNull(UiLookup.FindChild(panel, "A11yTextSizeLabel"));
                Assert.IsNotNull(UiLookup.FindChild(panel, "A11yAssistLabel"));
                for (int i = 0; i < 3; i++)
                {
                    Assert.IsNotNull(UiLookup.FindComponent<Button>(panel, "A11yTextSizeOption" + i),
                        "metin olcegi secenegi " + i);
                    Assert.IsNotNull(UiLookup.FindComponent<Button>(panel, "A11yAssistOption" + i),
                        "hile yardimi secenegi " + i);
                }
                Toggle reduce = UiLookup.FindComponent<Toggle>(panel, "A11yReduceMotionToggle");
                Toggle colorblind = UiLookup.FindComponent<Toggle>(panel, "A11yColorblindToggle");
                Assert.IsNotNull(reduce);
                Assert.IsNotNull(colorblind);
                Assert.IsNotNull(UiLookup.FindComponent<Button>(panel, "A11yReduceMotionRowHit"));
                Assert.IsNotNull(UiLookup.FindComponent<Button>(panel, "A11yColorblindRowHit"));

                // Secili secenek gorseli ayarla senkron.
                A11ySettings.TextScaleOption = 1;
                A11ySettings.AssistOption = 2;
                A11ySettings.ReduceMotion = true;
                A11ySettings.Colorblind = true;
                pause.SyncAccessibilityControls();
                Assert.IsTrue(reduce.isOn);
                Assert.IsTrue(colorblind.isOn);
                Image selectedText = UiLookup.FindComponent<Image>(panel, "A11yTextSizeOption1");
                Image idleText = UiLookup.FindComponent<Image>(panel, "A11yTextSizeOption0");
                Assert.AreEqual(UiTheme.Gold400, selectedText.color);
                Assert.AreEqual(UiTheme.Navy700, idleText.color);
                Image selectedAssist = UiLookup.FindComponent<Image>(panel, "A11yAssistOption2");
                Assert.AreEqual(UiTheme.Gold400, selectedAssist.color);

                // Acilista ilk odak RESUME, arka plan etkilesimsiz; kapanista geri doner.
                Button bgButton = extra.GetComponent<Button>();
                FocusNavigator.SetSelected(extra);
                pause.Open();
                Assert.IsTrue(pause.IsOpen);
                Assert.AreEqual(1, FocusNavigator.OpenScopeCount);
                Assert.AreEqual(UiLookup.FindChild(panel, "ResumeButton").gameObject,
                    FocusNavigator.CurrentSelected(), "ilk odak RESUME");
                Assert.IsFalse(bgButton.interactable, "arka plan odak tuzaginda");
                pause.Close();
                Assert.IsFalse(pause.IsOpen);
                Assert.AreEqual(0, FocusNavigator.OpenScopeCount);
                Assert.IsTrue(bgButton.interactable);
                Assert.AreEqual(extra, FocusNavigator.CurrentSelected());
            }
            finally
            {
                FocusNavigator.ResetForTests();
                if (instance != null) Object.DestroyImmediate(instance);
                Object.DestroyImmediate(extra);
            }
        }
    }
}
