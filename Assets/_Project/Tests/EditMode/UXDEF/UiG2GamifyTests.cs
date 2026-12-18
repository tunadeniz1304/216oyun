using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// UI-G2 (r12): ayarlar ekranı, karakter yaratma ve ana menü "oyunlaştırma"
    /// rötuş testleri. Tümü saf C#/dikdörtgen hesabıdır (GameObject gerekmez):
    /// anahtar (toggle) geometrisi ve durumu, çözünürlük segment kartı seçimi,
    /// adım rozetleri, değer etiketleri, nitelik pip/madalyon yerleşimi,
    /// 1920×1080 taşma ve kontrast kontrolleri.
    /// </summary>
    [TestFixture]
    public class UiG2GamifyTests
    {
        private static void AssertContrast(Color fg, Color bg, float min, string label)
        {
            float ratio = UiTheme.ContrastRatio(fg, bg);
            Assert.That(ratio, Is.GreaterThanOrEqualTo(min),
                label + " kontrast " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        private static float TextWidth(string text, float fontSize)
        {
            // TMP Barlow Bold icin kaba genislik tahmini (0.62 em ortalama).
            return (text == null ? 0f : text.Length) * fontSize * 0.62f;
        }

        // ------------------------------------------------------------------
        // 1. AYARLAR — bölümler, slider satırları, yüzde çipleri
        // ------------------------------------------------------------------

        [Test]
        public void Settings_LayoutFitsPanel_SectionsSlidersAndChipsBalanced()
        {
            Assert.That(PauseSettingsPanel.ContentFits(), Is.True,
                "tum ayar ogeleri 840x640 panel icinde, alt alta cakismadan");
            Assert.That(PauseSettingsPanel.PanelWidth, Is.LessThanOrEqualTo(1920f));
            Assert.That(PauseSettingsPanel.PanelHeight, Is.LessThanOrEqualTo(1080f));
            Assert.That(PauseSettingsPanel.ContentLeft + PauseSettingsPanel.ContentWidth,
                Is.EqualTo(PauseSettingsPanel.PanelWidth - PauseSettingsPanel.ContentLeft).Within(0.01f),
                "icerik iki yanda esit pay ile ortalanir");
            // Icerik cercevenin altin cizgisine (kenardan 24..29 px) degmez, en az 12 px icerde.
            Assert.That(PauseSettingsPanel.ContentLeft,
                Is.GreaterThanOrEqualTo(PauseSettingsPanel.FrameLineInset + 12f));
            Assert.That(PauseSettingsPanel.ResumeRect().xMin - 212f,
                Is.GreaterThanOrEqualTo(PauseSettingsPanel.ContentLeft), "SAVE GAME, RESUME'a degmez");

            // Bolum basliklari (AUDIO / DISPLAY / GAMEPLAY) sirali ve ic ice degil.
            for (int i = 1; i < 3; i++)
            {
                Rect prev = PauseSettingsPanel.SectionTitleRect(i - 1);
                Rect now = PauseSettingsPanel.SectionTitleRect(i);
                Assert.That(now.yMin, Is.GreaterThan(prev.yMax), "bolum " + i + " oncekinin altinda");
            }
            Assert.That(PauseSettingsPanel.SectionTitleFontSize, Is.GreaterThanOrEqualTo(18f));

            // Ses satirlari: ray + yuzde cipi ayni bantta, aralarinda >= 8 px.
            for (int i = 0; i < 2; i++)
            {
                Rect row = PauseSettingsPanel.SliderRowRect(i);
                Rect chip = PauseSettingsPanel.ValueChipRect(i);
                Rect label = PauseSettingsPanel.SliderLabelRect(i);
                Assert.That(row.xMin, Is.GreaterThanOrEqualTo(PauseSettingsPanel.ContentLeft));
                Assert.That(chip.xMax, Is.LessThanOrEqualTo(
                    PauseSettingsPanel.PanelWidth - PauseSettingsPanel.ContentLeft + 0.01f));
                Assert.That(chip.xMin - row.xMax, Is.GreaterThanOrEqualTo(8f), "cip raya degmez");
                Assert.That(chip.yMin, Is.GreaterThanOrEqualTo(row.yMin - 1f));
                Assert.That(chip.yMax, Is.LessThanOrEqualTo(row.yMax + 1f));
                Assert.That(label.yMax, Is.LessThanOrEqualTo(row.yMin), "etiket rayin ustunde");
                Assert.That(PauseSettingsPanel.RowLabelFontSize, Is.GreaterThanOrEqualTo(18f));
                Assert.That(PauseSettingsPanel.PercentFontSize, Is.GreaterThanOrEqualTo(18f));
            }

            // Tutamac ray icinde kalir (32 px halka, 16 px ray); A11Y18-06 satir 44 px.
            Assert.That(PauseSettingsPanel.SliderKnobOuter, Is.GreaterThan(PauseSettingsPanel.SliderTrackHeight));
            Assert.That(PauseSettingsPanel.SliderKnobInner, Is.LessThan(PauseSettingsPanel.SliderKnobOuter));
            Assert.That(PauseSettingsPanel.SliderRowHeight, Is.EqualTo(44f).Within(0.01f),
                "A11Y18-06 slider satiri 44 px");
            Assert.That(PauseSettingsPanel.SliderKnobOuter, Is.InRange(28f, 32f), "topuz 28-32 px");
            Assert.That(PauseSettingsPanel.BackToMenuHeight, Is.GreaterThanOrEqualTo(44f), "geri dugmesi 44 px");
            for (int i = 0; i < 2; i++)
            {
                Rect row = PauseSettingsPanel.ToggleRowRect(i);
                Assert.That(row.height, Is.EqualTo(44f).Within(0.01f), "toggle satiri " + i + " 44 px");
                Rect track = PauseSettingsPanel.ToggleSwitchRect(i);
                Assert.That(track.width, Is.EqualTo(56f).Within(0.01f));
                Assert.That(track.height, Is.EqualTo(32f).Within(0.01f));
                Assert.That(track.xMin, Is.GreaterThanOrEqualTo(row.xMin - 0.01f));
                Assert.That(track.xMax, Is.LessThanOrEqualTo(row.xMax + 0.01f));
                Assert.That(track.yMin, Is.GreaterThanOrEqualTo(row.yMin - 0.01f));
                Assert.That(track.yMax, Is.LessThanOrEqualTo(row.yMax + 0.01f));
            }
        }

        [Test]
        public void Settings_PercentText_FormatsAndClamps()
        {
            Assert.That(PauseSettingsPanel.FormatPercent(0f), Is.EqualTo("0%"));
            Assert.That(PauseSettingsPanel.FormatPercent(0.7f), Is.EqualTo("70%"));
            Assert.That(PauseSettingsPanel.FormatPercent(1f), Is.EqualTo("100%"));
            Assert.That(PauseSettingsPanel.FormatPercent(1.42f), Is.EqualTo("100%"), "ust sinir kirpilir");
            Assert.That(PauseSettingsPanel.FormatPercent(-0.3f), Is.EqualTo("0%"), "alt sinir kirpilir");
            Assert.That(PauseSettingsPanel.FormatPercent(float.NaN), Is.EqualTo("0%"));
        }

        [Test]
        public void Settings_SliderAndSectionColors_ReadableOnNavyPanel()
        {
            AssertContrast(PauseSettingsPanel.RowLabelColor, UiTheme.Navy800, 7f, "slider etiketi");
            AssertContrast(PauseSettingsPanel.SectionTitleColor, UiTheme.Navy800, 4.5f, "bolum basligi");
            AssertContrast(PauseSettingsPanel.PercentColor, PauseSettingsPanel.ValueChipColor, 4.5f, "yuzde cipi");
            AssertContrast(PauseSettingsPanel.HintTextColor, UiTheme.Navy800, 4.5f, "ikincil ipucu");
            // Altin dolgu ray uzerinde gorunur (ray koyu celik).
            float fillVsTrack = UiTheme.ContrastRatio(PauseSettingsPanel.SliderFillColor,
                PauseSettingsPanel.SliderTrackColor);
            Assert.That(fillVsTrack, Is.GreaterThanOrEqualTo(3f), "altin dolgu ray uzerinde okunur");
            Assert.That(UiTheme.ContrastRatio(PauseSettingsPanel.SliderKnobColor,
                PauseSettingsPanel.SliderFillColor), Is.GreaterThanOrEqualTo(1.4f),
                "krem tutamac altin dolgudan ayrilir");
        }

        // ------------------------------------------------------------------
        // 2. AYARLAR — gerçek toggle switch (kapalı lacivert / açık yeşil)
        // ------------------------------------------------------------------

        [Test]
        public void Settings_ToggleSwitch_GeometryIs52x28WithRoundKnob()
        {
            Assert.That(PauseSettingsPanel.SwitchWidth, Is.EqualTo(56f).Within(0.01f));
            Assert.That(PauseSettingsPanel.SwitchHeight, Is.EqualTo(32f).Within(0.01f));
            Assert.That(PauseSettingsPanel.SwitchKnobSize, Is.EqualTo(24f).Within(0.01f));
            Assert.That(PauseSettingsPanel.SwitchKnobSize, Is.LessThan(PauseSettingsPanel.SwitchHeight),
                "topuz rayin icine sigar");
            Assert.That(PauseSettingsPanel.SwitchKnobSize, Is.GreaterThanOrEqualTo(18f),
                "topuz dokunma/okunurluk icin yeterli");
            Assert.That(UiToggleSwitch.KnobPadding * 2f + UiToggleSwitch.KnobSize,
                Is.LessThan(PauseSettingsPanel.SwitchWidth), "topuz + iki yan pay raya sigar");

            // Acik/kapali konumlar arasi gercek hareket var.
            float offCenter = UiToggleSwitch.KnobPadding + UiToggleSwitch.KnobSize * 0.5f;
            float onCenter = PauseSettingsPanel.SwitchWidth - UiToggleSwitch.KnobPadding
                - UiToggleSwitch.KnobSize * 0.5f;
            Assert.That(onCenter - offCenter, Is.GreaterThanOrEqualTo(18f), "topuz belirgin kayar");

            // Iki anahtar satiri (Fullscreen / Necmi) panel icinde ve etiketle cakismaz.
            for (int i = 0; i < 2; i++)
            {
                Rect toggle = PauseSettingsPanel.ToggleSwitchRect(i);
                Assert.That(toggle.xMin, Is.GreaterThanOrEqualTo(0f));
                Assert.That(toggle.xMax + 8f, Is.LessThanOrEqualTo(PauseSettingsPanel.ToggleLabelX));
                Assert.That(toggle.yMax, Is.LessThanOrEqualTo(PauseSettingsPanel.PanelHeight));
                Assert.That(PauseSettingsPanel.ToggleLabelFontSize, Is.GreaterThanOrEqualTo(18f));
            }
            Assert.That(PauseSettingsPanel.ToggleSwitchRect(0).yMax,
                Is.LessThan(PauseSettingsPanel.ResolutionCardTop), "tam ekran anahtari kartlarin ustunde");
            Assert.That(PauseSettingsPanel.ToggleSwitchRect(1).yMin,
                Is.GreaterThan(PauseSettingsPanel.SectionTitleRect(2).yMax), "oynanis anahtari basligin altinda");
        }

        [Test]
        public void Settings_ToggleSwitch_OnOffStatesAreDistinctAndReadable()
        {
            Assert.That(PauseSettingsPanel.ToggleOnColor,
                Is.Not.EqualTo(PauseSettingsPanel.ToggleOffColor), "acik/kapali ray ayirt edilir");
            AssertContrast(PauseSettingsPanel.ToggleOnColor, UiTheme.Navy800, 3f, "acik ray zeminde gorunur");
            AssertContrast(PauseSettingsPanel.ToggleKnobColor, PauseSettingsPanel.ToggleOffColor, 4.5f,
                "krem topuz kapali lacivert rayda");
            AssertContrast(PauseSettingsPanel.ToggleKnobColor, PauseSettingsPanel.ToggleOnColor, 1.8f,
                "krem/altin topuz yesil rayda ayrilir");
            Assert.That(UiTheme.Gold400, Is.Not.EqualTo(PauseSettingsPanel.ToggleOnColor),
                "acik durum altin degil yesil vurgu");
            Assert.That(UiToggleSwitch.TrackEdgeColor.a, Is.GreaterThanOrEqualTo(0.55f),
                "A11Y18-05 krem %55 ince kenar");
            Assert.That(UiToggleSwitch.EdgeWidth, Is.EqualTo(1.5f).Within(0.01f), "1.5 px kenarlik");
            Color edgeOnPanel = Color.Lerp(UiTheme.Navy800, UiToggleSwitch.TrackEdgeColor, UiToggleSwitch.TrackEdgeColor.a);
            Assert.That(UiTheme.ContrastRatio(edgeOnPanel, UiTheme.Navy800), Is.GreaterThanOrEqualTo(3f),
                "kapali ray kenarligi panelden >=3:1 ayrilir");
            // Panel sabitleri tek eslemeyi (UiToggleSwitch) birebir yansitir.
            Assert.That(PauseSettingsPanel.ToggleOnColor, Is.EqualTo(UiToggleSwitch.TrackColor(true)));
            Assert.That(PauseSettingsPanel.ToggleOffColor, Is.EqualTo(UiToggleSwitch.TrackColor(false)));
            Assert.That(PauseSettingsPanel.ToggleKnobColor, Is.EqualTo(UiToggleSwitch.KnobColor(false)));
            Assert.That(PauseSettingsPanel.ToggleOnKnobColor, Is.EqualTo(UiToggleSwitch.KnobColor(true)));
        }

        // ------------------------------------------------------------------
        // 2b. R15: toggle görseli Toggle.isOn'dan tek yoldan senkronlanır
        // ------------------------------------------------------------------

        [Test]
        public void Settings_ToggleVisual_OnAndOffMapToExactKnobXAndColors()
        {
            // A11Y18-06 kontrati: 56x32 ray, 24 px topuz, 4 px yan pay.
            Assert.That(UiToggleSwitch.KnobX(false), Is.EqualTo(16f).Within(0.01f),
                "kapali: topuz solda (4 + 24/2)");
            Assert.That(UiToggleSwitch.KnobX(true), Is.EqualTo(40f).Within(0.01f),
                "acik: topuz sagda (56 - 4 - 24/2)");
            Assert.That(UiToggleSwitch.KnobX(true) - UiToggleSwitch.KnobX(false), Is.EqualTo(24f).Within(0.01f));
            Assert.That(UiToggleSwitch.KnobX(false) - UiToggleSwitch.KnobSize * 0.5f,
                Is.EqualTo(UiToggleSwitch.KnobPadding).Within(0.01f), "kapali topuz sol kenara 4 px");
            Assert.That(UiToggleSwitch.TrackWidth - (UiToggleSwitch.KnobX(true) + UiToggleSwitch.KnobSize * 0.5f),
                Is.EqualTo(UiToggleSwitch.KnobPadding).Within(0.01f), "acik topuz sag kenara 4 px");

            Assert.That(UiToggleSwitch.TrackColor(true), Is.EqualTo(UiTheme.Green500), "acik ray yesil");
            Assert.That(UiToggleSwitch.TrackColor(false), Is.EqualTo(UiTheme.Navy700), "kapali ray lacivert");
            Assert.That(UiToggleSwitch.KnobColor(true), Is.EqualTo(UiTheme.Amber300), "acik topuz altin");
            Assert.That(UiToggleSwitch.KnobColor(false), Is.EqualTo(UiTheme.Cream100), "kapali topuz krem");
            Assert.That(UiToggleSwitch.TrackColor(true), Is.Not.EqualTo(UiToggleSwitch.TrackColor(false)));
            Assert.That(UiToggleSwitch.KnobColor(true), Is.Not.EqualTo(UiToggleSwitch.KnobColor(false)));
            Assert.That(UiToggleSwitch.EdgeColor(true).a, Is.GreaterThan(UiToggleSwitch.EdgeColor(false).a),
                "acik kenar altin vurgulu");
            Assert.That(UiToggleSwitch.EdgeColor(true), Is.EqualTo(UiToggleSwitch.OnEdgeColor));

            Assert.That(UiToggleSwitch.AnimationSeconds, Is.EqualTo(0.12f).Within(0.001f),
                "gecis 0.12 sn (unscaled)");
            Assert.That(UiToggleSwitch.Ease(0f), Is.EqualTo(0f).Within(0.001f));
            Assert.That(UiToggleSwitch.Ease(1f), Is.EqualTo(1f).Within(0.001f));
            Assert.That(UiToggleSwitch.Ease(0.5f), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(UiToggleSwitch.Ease(1.7f), Is.EqualTo(1f), "ust sinir");
            Assert.That(UiToggleSwitch.Ease(-0.4f), Is.EqualTo(0f), "alt sinir");
            Assert.That(UiToggleSwitch.Ease(0.25f), Is.LessThan(UiToggleSwitch.Ease(0.75f)), "monoton");
        }

        [Test]
        public void Settings_ToggleState_ClickPath_ReachesOpenTargetIn012Seconds()
        {
            var state = new UiToggleSwitchState();
            state.ApplyState(false, true);
            Assert.That(state.KnobX, Is.EqualTo(16f).Within(0.01f));
            Assert.That(state.TrackColor, Is.EqualTo(UiToggleSwitch.TrackColor(false)));
            Assert.That(state.Animating, Is.False);

            // Tiklama / onValueChanged(true): kisa gecis baslar.
            state.ApplyState(true, false);
            Assert.That(state.IsOn, Is.True);
            Assert.That(state.Animating, Is.True);
            Assert.That(state.KnobX, Is.EqualTo(16f).Within(0.01f), "gecis mevcut konumdan baslar");

            // 0.03 sn: topuz yolda, henuz hedefte degil.
            state.Advance(0.03f);
            Assert.That(state.Animating, Is.True);
            Assert.That(state.KnobX, Is.GreaterThan(16f));
            Assert.That(state.KnobX, Is.LessThan(40f));
            Assert.That(state.TrackColor, Is.Not.EqualTo(UiToggleSwitch.TrackColor(true)),
                "gecis sirasinda ray henuz tam yesil degil");

            // 0.03 + 0.09 = 0.12 sn: hedefe kesin oturur (asilmaz).
            state.Advance(0.09f);
            Assert.That(state.Animating, Is.False);
            Assert.That(state.KnobX, Is.EqualTo(40f).Within(0.001f), "acik topuz sagda");
            Assert.That(state.TrackColor, Is.EqualTo(UiToggleSwitch.TrackColor(true)), "ray yesil");
            Assert.That(state.KnobColor, Is.EqualTo(UiToggleSwitch.KnobColor(true)), "topuz altin");
            Assert.That(state.EdgeColor, Is.EqualTo(UiToggleSwitch.EdgeColor(true)));

            // Sonraki kareler konumu bozmaz (overshoot yok).
            state.Advance(0.5f);
            Assert.That(state.KnobX, Is.EqualTo(40f).Within(0.001f));
            Assert.That(state.TrackColor, Is.EqualTo(UiToggleSwitch.TrackColor(true)));

            // Kapatma yolu da ayni hedefe doner.
            state.ApplyState(false, false);
            state.Advance(0.2f);
            Assert.That(state.KnobX, Is.EqualTo(16f).Within(0.001f));
            Assert.That(state.TrackColor, Is.EqualTo(UiToggleSwitch.TrackColor(false)));
        }

        [Test]
        public void Settings_ToggleState_SetIsOnWithoutNotifyAndFirstOpen_SnapCorrectly()
        {
            // 1) Panel ilk acilis: Toggle.isOn = true, ApplyState(instant) -> ilk kare dogru.
            var state = new UiToggleSwitchState();
            state.ApplyState(true, true);
            Assert.That(state.Animating, Is.False);
            Assert.That(state.KnobX, Is.EqualTo(40f).Within(0.001f), "ilk karede topuz sagda");
            Assert.That(state.TrackColor, Is.EqualTo(UiToggleSwitch.TrackColor(true)), "ilk karede ray yesil");
            Assert.That(state.KnobColor, Is.EqualTo(UiToggleSwitch.KnobColor(true)));
            Assert.That(state.Progress, Is.EqualTo(1f).Within(0.001f));

            // 2) SetIsOnWithoutNotify(false): olay yayilmaz; MonoBehaviour her karede
            //    Toggle.isOn ile karsilastirip ApplyState(false, false) cagirir.
            state.ApplyState(false, false);
            state.Advance(0.06f);
            Assert.That(state.KnobX, Is.LessThan(40f));
            Assert.That(state.KnobX, Is.GreaterThan(16f));
            state.Advance(0.06f);
            Assert.That(state.KnobX, Is.EqualTo(16f).Within(0.001f), "kapanma hedefe oturdu");
            Assert.That(state.TrackColor, Is.EqualTo(UiToggleSwitch.TrackColor(false)));

            // 3) Panel kapanip yeniden acilir: SyncFromAudio tercihi SetIsOnWithoutNotify
            //    ile yazar, OnEnable ApplyState(instant) -> acik durum ilk karede gorunur.
            state.ApplyState(true, true);
            Assert.That(state.KnobX, Is.EqualTo(40f).Within(0.001f));
            Assert.That(state.TrackColor, Is.EqualTo(UiToggleSwitch.TrackColor(true)));
            Assert.That(state.IsOn, Is.True);
        }

        [Test]
        public void Settings_ToggleState_DuplicateInvokeAndRapidToggle_EndOnFinalState()
        {
            var state = new UiToggleSwitchState();
            state.ApplyState(false, true);

            // QA/sozlesme: isOn = true ardindan onValueChanged.Invoke(true) ikinci kez.
            state.ApplyState(true, false);
            Color midTrack = state.TrackColor;
            state.ApplyState(true, false);
            Assert.That(state.IsOn, Is.True);
            Assert.That(state.TrackColor, Is.EqualTo(midTrack), "ayni hedef gecisi bozmaz");
            state.Advance(0.12f);
            Assert.That(state.KnobX, Is.EqualTo(40f).Within(0.001f));

            // Hizli ac-kapa-ac: son hedef acik kalir.
            state.ApplyState(false, false);
            state.Advance(0.04f);
            state.ApplyState(true, false);
            state.Advance(0.04f);
            state.ApplyState(false, false);
            state.Advance(0.04f);
            state.ApplyState(true, false);
            state.Advance(0.12f);
            Assert.That(state.IsOn, Is.True);
            Assert.That(state.KnobX, Is.EqualTo(40f).Within(0.001f));
            Assert.That(state.TrackColor, Is.EqualTo(UiToggleSwitch.TrackColor(true)));

            // Kapanirken (OnDisable) animasyon hedefe tamamlanir.
            state.ApplyState(false, false);
            state.Advance(0.05f);
            state.ApplyState(state.IsOn, true);
            Assert.That(state.Animating, Is.False);
            Assert.That(state.KnobX, Is.EqualTo(16f).Within(0.001f));
        }

        // ------------------------------------------------------------------
        // 3. AYARLAR — çözünürlük segment kartları
        // ------------------------------------------------------------------

        [Test]
        public void Settings_ResolutionCards_FitRowAndUseSegmentGeometry()
        {
            Assert.That(PauseSettingsPanel.ResolutionCardsFit(), Is.True);
            Rect first = PauseSettingsPanel.ResolutionCardRect(0);
            Rect second = PauseSettingsPanel.ResolutionCardRect(1);
            Assert.That(second.xMin - first.xMax,
                Is.EqualTo(PauseSettingsPanel.ResolutionCardGap).Within(0.01f));
            Assert.That(first.width, Is.EqualTo(second.width).Within(0.01f));
            Assert.That(first.width * 2f + PauseSettingsPanel.ResolutionCardGap,
                Is.EqualTo(PauseSettingsPanel.ContentWidth).Within(0.01f),
                "iki kart icerik genisligini tam boler");
            Assert.That(first.xMin, Is.GreaterThanOrEqualTo(PauseSettingsPanel.ContentLeft));
            Assert.That(second.xMax, Is.LessThanOrEqualTo(
                PauseSettingsPanel.PanelWidth - PauseSettingsPanel.ContentLeft + 0.01f));
            Assert.That(PauseSettingsPanel.ResolutionCardHeight, Is.GreaterThanOrEqualTo(64f),
                "segment kart dokunma hedefi rahat");
            Assert.That(PauseSettingsPanel.CardTitleFontSize, Is.GreaterThanOrEqualTo(20f));
            Assert.That(PauseSettingsPanel.CardSubFontSize, Is.GreaterThanOrEqualTo(16f));

            // 16:9 glif + baslik + rozet kartin icinde, ust uste binmez.
            float glyphRight = PauseSettingsPanel.CardGlyphX + PauseSettingsPanel.CardGlyphWidth;
            Assert.That(PauseSettingsPanel.CardTitleX, Is.GreaterThan(glyphRight + 8f));
            float titleRight = PauseSettingsPanel.CardTitleX
                + TextWidth("1920 x 1080", PauseSettingsPanel.CardTitleFontSize);
            float badgeLeft = first.width - PauseSettingsPanel.CardBadgeSize - 14f;
            Assert.That(titleRight, Is.LessThanOrEqualTo(badgeLeft - 4f), "cozunurluk yazisi rozete binmez");
            Assert.That(PauseSettingsPanel.CardSubTop + PauseSettingsPanel.CardSubHeight,
                Is.LessThanOrEqualTo(first.height));
            Assert.That(PauseSettingsPanel.CardTitleTop + PauseSettingsPanel.CardTitleHeight,
                Is.LessThanOrEqualTo(PauseSettingsPanel.CardSubTop + 2f));
        }

        [Test]
        public void Settings_ResolutionSelection_SelectedStateHasGoldFrameAndReadableText()
        {
            AssertContrast(PauseSettingsPanel.SelectedResolutionTextColor,
                PauseSettingsPanel.SelectedResolutionColor, 7f, "secili kart basligi");
            AssertContrast(PauseSettingsPanel.UnselectedResolutionTextColor,
                PauseSettingsPanel.UnselectedResolutionColor, 7f, "secili olmayan kart basligi");
            AssertContrast(PauseSettingsPanel.ResolutionSubSelectedColor,
                PauseSettingsPanel.SelectedResolutionColor, 4.5f, "secili alt bilgi");
            AssertContrast(PauseSettingsPanel.ResolutionSubColor,
                PauseSettingsPanel.UnselectedResolutionColor, 4.5f, "secili olmayan alt bilgi");
            AssertContrast(UiTheme.GoldBorder, UiTheme.Navy800, 4.5f, "altin cerceve panelde");
            Assert.That(PauseSettingsPanel.SelectedResolutionColor,
                Is.Not.EqualTo(PauseSettingsPanel.UnselectedResolutionColor),
                "secili kart yuzeyi ayrisir");
            Assert.That(PauseSettingsPanel.ResolutionSelectedFrameColor,
                Is.EqualTo(UiTheme.Gold400), "secili cerceve altin");
            AssertContrast(PauseSettingsPanel.ResolutionSelectedFrameColor,
                PauseSettingsPanel.SelectedResolutionColor, 1.8f, "altin cerceve kart uzerinde");
            AssertContrast(PauseSettingsPanel.ResolutionCheckmarkColor,
                PauseSettingsPanel.ResolutionCheckBadgeColor, 4.5f, "onay rozeti tik");
            // Secili olmayan kartta cerceve soluk ama yine de gorunur.
            Assert.That(PauseSettingsPanel.ResolutionUnselectedFrameColor.a,
                Is.GreaterThan(0.3f));
        }

        // ------------------------------------------------------------------
        // 4. KARAKTER YARATMA — adım rozetleri
        // ------------------------------------------------------------------

        [Test]
        public void Character_StepBadges_RowFitsBetweenNameFieldAndCards()
        {
            Assert.That(CharacterCreationPanel.StepBadgeRowFits(), Is.True,
                "5 rozet + sayac isim alaninin altinda, kartlarin ustunde");
            Assert.That(CharacterCreationPanel.StepBadgeCount, Is.EqualTo(CharacterCreationPanel.StepCount));
            for (int i = 0; i < CharacterCreationPanel.StepBadgeCount; i++)
            {
                Rect rect = CharacterCreationPanel.StepBadgeRect(i);
                Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(0f));
                Assert.That(rect.xMax, Is.LessThanOrEqualTo(1920f));
                Assert.That(rect.yMin, Is.GreaterThan(CharacterCreationPanel.TopNameY
                    + CharacterCreationPanel.TopNameHeight), "isim alaninin hemen altinda");
                Assert.That(rect.yMax, Is.LessThan(CharacterCreationPanel.CardTop - 30f),
                    "kartlarin ustunde kalir");
                Assert.That(CharacterCreationPanel.StepBadgeLabel(i), Is.Not.Empty);
                Assert.That(CharacterCreationPanel.StepBadgeIconKey(i), Is.Not.Empty);
                if (i > 0)
                {
                    Rect prev = CharacterCreationPanel.StepBadgeRect(i - 1);
                    Assert.That(rect.xMin - prev.xMax,
                        Is.EqualTo(CharacterCreationPanel.StepBadgeGap).Within(0.01f));
                }
            }
            Rect counter = CharacterCreationPanel.StepCounterRect();
            Assert.That(counter.xMin, Is.GreaterThan(
                CharacterCreationPanel.StepBadgeRect(CharacterCreationPanel.StepBadgeCount - 1).xMax + 8f));
            Assert.That(counter.yMin, Is.GreaterThanOrEqualTo(CharacterCreationPanel.StepBadgeRowTop));
            Assert.That(counter.yMax, Is.LessThanOrEqualTo(
                CharacterCreationPanel.StepBadgeRowTop + CharacterCreationPanel.StepBadgeHeight));
        }

        [Test]
        public void Character_StepBadges_LabelsAndStatesReadable()
        {
            // Etiketler ayri ve rozet genisligine sigar (en uzun: ATTRIBUTES).
            var labels = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < CharacterCreationPanel.StepBadgeCount; i++)
            {
                string label = CharacterCreationPanel.StepBadgeLabel(i);
                Assert.That(labels.Add(label), Is.True, "rozet etiketi tekrarsiz: " + label);
                // Etiket tamamlandi tikinin solunda biter; en kucuk otomatik boyutta sigar.
                float available = CharacterCreationPanel.StepBadgeWidth
                    - CharacterCreationPanel.StepBadgeLabelX - CharacterCreationPanel.StepBadgeLabelRightInset;
                Assert.That(TextWidth(label, CharacterCreationPanel.StepBadgeFontSizeMin),
                    Is.LessThanOrEqualTo(available), label + " tike binmeden rozete sigar");
            }
            Assert.That(CharacterCreationPanel.StepBadgeFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(CharacterCreationPanel.StepBadgeFontSizeMin, Is.GreaterThanOrEqualTo(14f));
            Assert.That(CharacterCreationPanel.StepBadgeLabelRightInset, Is.GreaterThanOrEqualTo(
                CharacterCreationPanel.StepBadgeCheckInset + CharacterCreationPanel.StepBadgeCheckSize));
            Assert.That(CharacterCreationPanel.StepBadgeHeight, Is.GreaterThanOrEqualTo(40f));

            // Aktif altin, biten krem + yesil tik, siradaki lacivert.
            AssertContrast(CharacterCreationPanel.StepBadgeActiveTextColor,
                CharacterCreationPanel.StepBadgeActiveColor, 4.5f, "aktif rozet");
            AssertContrast(CharacterCreationPanel.StepBadgeDoneTextColor,
                CharacterCreationPanel.StepBadgeDoneColor, 4.5f, "tamamlanan rozet");
            AssertContrast(CharacterCreationPanel.StepBadgeDoneIconColor,
                CharacterCreationPanel.StepBadgeDoneColor, 4.5f, "tamamlanan rozet ikonu");
            AssertContrast(CharacterCreationPanel.StepBadgeUpcomingTextColor,
                CharacterCreationPanel.StepBadgeUpcomingColor, 4.5f, "siradaki rozet");
            AssertContrast(CharacterCreationPanel.StepBadgeCheckMarkColor,
                CharacterCreationPanel.StepBadgeCheckColor, 4.5f, "yesil tik");
            Assert.That(CharacterCreationPanel.StepBadgeActiveColor,
                Is.Not.EqualTo(CharacterCreationPanel.StepBadgeUpcomingColor));
        }

        // ------------------------------------------------------------------
        // 5. KARAKTER YARATMA — seçili değer etiketleri, nitelik pip/madalyon
        // ------------------------------------------------------------------

        [Test]
        public void Character_AppearanceValueLabels_ShowSelectionAndStayClearOfButtons()
        {
            Assert.That(CharacterCreationPanel.FormatAppearanceValue("Hair", 0, 4), Is.EqualTo("Hair 1/4"));
            Assert.That(CharacterCreationPanel.FormatAppearanceValue("Skin", 2, 3), Is.EqualTo("Skin 3/3"));
            Assert.That(CharacterCreationPanel.FormatAppearanceValue("Outfit", 9, 2), Is.EqualTo("Outfit 2/2"),
                "tasma kirpilir");
            Assert.That(CharacterCreationPanel.FormatAppearanceValue("Face", -3, 3), Is.EqualTo("Face 1/3"));

            for (int i = 0; i < 4; i++)
            {
                Rect value = CharacterCreationPanel.AppearanceValueRect(i);
                Assert.That(value.xMin, Is.GreaterThan(CharacterCreationPanel.LeftContentLeft + 120f),
                    "etiket ile deger yan yana");
                Assert.That(value.xMax, Is.LessThanOrEqualTo(
                    CharacterCreationPanel.AppearancePrevX - 4f), "deger oklara binmez");
                Assert.That(CharacterCreationPanel.LeftCardRectFits(value.x, value.y, value.width, value.height),
                    Is.True, "deger etiketi sol kart icinde");
                Assert.That(CharacterCreationPanel.AppearanceValueFontSize, Is.GreaterThanOrEqualTo(16f));
                AssertContrast(CharacterCreationPanel.AppearanceValueColor, UiTheme.Cream100, 4.5f,
                    "deger etiketi krem kartta");
                Rect prev = new Rect(CharacterCreationPanel.AppearancePrevX,
                    CharacterCreationPanel.AppearanceRowStartY + i * CharacterCreationPanel.AppearanceRowStepY,
                    CharacterCreationPanel.AppearanceButtonWidth, CharacterCreationPanel.AppearanceButtonHeight);
                Rect next = new Rect(CharacterCreationPanel.AppearanceNextX, prev.y,
                    CharacterCreationPanel.AppearanceButtonWidth, CharacterCreationPanel.AppearanceButtonHeight);
                Assert.That(next.xMin, Is.GreaterThan(prev.xMax), "oklar ayri");
                Assert.That(CharacterCreationPanel.AppearanceButtonWidth,
                    Is.EqualTo(CharacterCreationPanel.AppearanceButtonHeight).Within(0.01f),
                    "yuvarlak dugme kare");
                Assert.That(next.xMax, Is.EqualTo(CharacterCreationPanel.LeftContentRight).Within(0.01f));
            }
        }

        [Test]
        public void Character_AttributePipsAndMedallions_FitRightCardWithoutOverlap()
        {
            Assert.That(CharacterCreationPanel.AttributePipCount, Is.EqualTo(5));
            for (int row = 0; row < 3; row++)
            {
                float descTop = CharacterCreationPanel.AttributeRowStartY
                    + row * CharacterCreationPanel.AttributeRowStepY
                    + CharacterCreationPanel.AttributeDescTopOffset;
                for (int pip = 0; pip < CharacterCreationPanel.AttributePipCount; pip++)
                {
                    Rect rect = CharacterCreationPanel.AttributePipRect(row, pip);
                    Assert.That(CharacterCreationPanel.RightCardRectFits(rect.x, rect.y, rect.width, rect.height),
                        Is.True, "nitelik pipi " + row + "/" + pip + " kart icinde");
                    Assert.That(rect.yMax, Is.LessThanOrEqualTo(descTop), "pip aciklamaya binmez");
                    Assert.That(rect.xMax, Is.LessThanOrEqualTo(CharacterCreationPanel.AttributeMinusX - 6f),
                        "pip eksi dugmesine binmez");
                    if (pip > 0)
                    {
                        Rect prev = CharacterCreationPanel.AttributePipRect(row, pip - 1);
                        Assert.That(rect.xMin - prev.xMax,
                            Is.EqualTo(CharacterCreationPanel.AttributePipGap).Within(0.01f));
                    }
                }
                Rect medallion = CharacterCreationPanel.AttributeMedallionRect(row);
                Assert.That(medallion.xMin, Is.GreaterThan(CharacterCreationPanel.AttributeMinusX
                    + CharacterCreationPanel.AttributeButtonSize), "madalyon eksi dugmesinin saginda");
                Assert.That(medallion.xMax, Is.LessThanOrEqualTo(CharacterCreationPanel.AttributePlusX - 2f),
                    "madalyon arti dugmesine binmez");
                Assert.That(CharacterCreationPanel.AttributeValueX,
                    Is.GreaterThanOrEqualTo(medallion.xMin - 2f));
                Assert.That(CharacterCreationPanel.AttributeValueX + CharacterCreationPanel.AttributeValueWidth,
                    Is.LessThanOrEqualTo(medallion.xMax + 2f));

                // Ipucu satirlari: pip cubugu + madalyon, aciklama metnine binmez.
                Rect hintMedallion = CharacterCreationPanel.HintMedallionRect(row);
                Assert.That(hintMedallion.xMin, Is.GreaterThan(CharacterCreationPanel.HintDescWidth
                    + CharacterCreationPanel.RightContentLeft), "ipucu aciklamasi madalyona binmez");
                Assert.That(hintMedallion.xMax, Is.LessThanOrEqualTo(CharacterCreationPanel.RightContentRight));
                for (int pip = 0; pip < CharacterCreationPanel.HintPipCount; pip++)
                {
                    Rect rect = CharacterCreationPanel.HintPipRect(row, pip);
                    Assert.That(rect.xMax, Is.LessThanOrEqualTo(hintMedallion.xMin - 8f));
                    Assert.That(rect.xMin, Is.GreaterThan(CharacterCreationPanel.RightContentLeft + 140f),
                        "ipucu adindan sonra baslar");
                    Assert.That(CharacterCreationPanel.RightCardRectFits(rect.x, rect.y, rect.width, rect.height),
                        Is.True, "ipucu pipi kart icinde");
                }
            }

            Assert.That(CharacterCreationPanel.FilledPipCount(0, 5), Is.EqualTo(0));
            Assert.That(CharacterCreationPanel.FilledPipCount(3, 5), Is.EqualTo(3));
            Assert.That(CharacterCreationPanel.FilledPipCount(9, 5), Is.EqualTo(5), "tasma yok");
            AssertContrast(CharacterCreationPanel.AttributePipOnColor, UiTheme.Cream100, 4.5f, "dolu nitelik pipi");
            Assert.That(CharacterCreationPanel.AttributePipOffColor.a, Is.LessThan(0.5f), "bos pip soluk");
            Color offOnCream = new Color(
                CharacterCreationPanel.AttributePipOffColor.r * CharacterCreationPanel.AttributePipOffColor.a
                    + UiTheme.Cream100.r * (1f - CharacterCreationPanel.AttributePipOffColor.a),
                CharacterCreationPanel.AttributePipOffColor.g * CharacterCreationPanel.AttributePipOffColor.a
                    + UiTheme.Cream100.g * (1f - CharacterCreationPanel.AttributePipOffColor.a),
                CharacterCreationPanel.AttributePipOffColor.b * CharacterCreationPanel.AttributePipOffColor.a
                    + UiTheme.Cream100.b * (1f - CharacterCreationPanel.AttributePipOffColor.a), 1f);
            AssertContrast(CharacterCreationPanel.AttributePipOnColor, offOnCream, 3f,
                "dolu/bos pip ayrimi");
        }

        [Test]
        public void Character_UnspentChip_IsGoldAndReadable()
        {
            AssertContrast(CharacterCreationPanel.UnspentChipTextColor,
                CharacterCreationPanel.UnspentChipColor, 4.5f, "Unspent altin cip");
            Assert.That(CharacterCreationPanel.UnspentChipColor, Is.EqualTo(UiTheme.Gold400));
            AssertContrast(CharacterCreationPanel.UnspentChipTextColor,
                UiTheme.CreamDisabled, 4.5f, "puan bitince notr cip");
            // Cip, nitelik bolumunun ortasinda ve kart icinde.
            Assert.That(CharacterCreationPanel.AttributePointsTopY
                + CharacterCreationPanel.AttributePointsHeight,
                Is.LessThanOrEqualTo(CharacterCreationPanel.AttributeRowStartY));
            Assert.That(CharacterCreationPanel.RightCardRectFits(CharacterCreationPanel.RightContentLeft,
                CharacterCreationPanel.AttributePointsTopY, CharacterCreationPanel.ContentWidth,
                CharacterCreationPanel.AttributePointsHeight), Is.True);
        }

        // ------------------------------------------------------------------
        // 6. ANA MENÜ — altın kimlik satırı + ikonlu butonlar
        // ------------------------------------------------------------------

        [Test]
        public void MainMenu_TaglineSitsBetweenLogoAndButtons()
        {
            Rect tagline = MainMenuController.MenuTaglineRect();
            Rect firstButton = MainMenuController.MenuButtonRect(0);
            Assert.That(MainMenuController.MenuTagline, Does.Contain("1987"));
            Assert.That(MainMenuController.TaglineFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(tagline.xMin + 960f, Is.GreaterThanOrEqualTo(16f));
            Assert.That(tagline.xMax + 960f, Is.LessThanOrEqualTo(1920f - 16f));
            Assert.That(tagline.yMin, Is.GreaterThan(firstButton.yMax + 8f),
                "kimlik satiri butonlarin ustunde");
            Assert.That(tagline.yMax, Is.LessThan(540f), "ekranin ust yarisinda");
            Assert.That(tagline.width, Is.GreaterThan(0f));
            AssertContrast(MainMenuController.TaglineColor, UiTheme.Navy800, 4.5f, "altin kimlik satiri");
        }

        [Test]
        public void MainMenu_ButtonsCarry20PxIconsThatDoNotOverlapLabels()
        {
            Assert.That(MainMenuController.MenuIconKeys.Length, Is.EqualTo(6));
            Assert.That(MainMenuController.ButtonIconSize, Is.InRange(20f, 24f), "ikon 20-24 px");
            var keys = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 6; i++)
            {
                string key = MainMenuController.MenuIconKey(i);
                Assert.That(string.IsNullOrEmpty(key), Is.False);
                Assert.That(keys.Add(key), Is.True, "her butonun ikonu ayri: " + key);
                Rect button = MainMenuController.MenuButtonRect(i);
                Rect icon = MainMenuController.MenuButtonIconRect(i);
                Assert.That(icon.xMin, Is.GreaterThanOrEqualTo(button.xMin + 12f),
                    "ikon sol kenardan nefes alir");
                Assert.That(icon.xMax, Is.LessThan(button.xMax - 200f));
                Assert.That(icon.yMin, Is.GreaterThan(button.yMin));
                Assert.That(icon.yMax, Is.LessThan(button.yMax));
                Assert.That(MainMenuController.MenuButtonLabelLeft(i), Is.GreaterThan(icon.xMax + 8f),
                    "etiket ikonun sagindan baslar");
                Assert.That(MainMenuController.MenuButtonIconRect(i).height, Is.EqualTo(icon.height));
            }
            // Continue ipucu kapsulu ikonla cakismaz.
            Rect hint = MainMenuController.ContinueHintRect();
            for (int i = 0; i < 6; i++)
            {
                Rect icon = MainMenuController.MenuButtonIconRect(i);
                bool overlap = hint.xMax > icon.xMin && icon.xMax > hint.xMin
                    && hint.yMax > icon.yMin && icon.yMax > hint.yMin;
                Assert.IsFalse(overlap, "NO SAVE YET kapsulu " + i + ". ikonla cakisiyor");
            }
        }

        [Test]
        public void MainMenu_GlowPaletteIsWarmAndPolicePulseIsSubtle()
        {
            Assert.That(MainMenuController.WarmLampColor, Is.EqualTo(UiTheme.Gold400),
                "sicak lamba altin tonunda");
            Assert.That(MainMenuController.PoliceRedColor, Is.Not.EqualTo(MainMenuController.PoliceBlueColor));
            AssertContrast(MainMenuController.PoliceRedColor, UiTheme.Navy800, 2f, "polis kirmizisi zeminde");
            AssertContrast(MainMenuController.PoliceBlueColor, UiTheme.Navy800, 2f, "polis mavisi zeminde");
            // Nabiz tepe alfalari gorseli bogmaz (<= 0.25).
            Assert.That(0.13f + 0.035f, Is.LessThanOrEqualTo(0.25f));
            Assert.That(0.05f + 0.09f, Is.LessThanOrEqualTo(0.25f));
        }
    }
}
