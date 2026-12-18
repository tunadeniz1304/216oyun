using System.Collections.Generic;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.Tests.W3
{
    /// <summary>
    /// FIX-10 gazete + ara sahne gorsel rotus regresyonlari:
    /// - Eski opak ui_newspaper_template(_a'siz) hicbir kosulda kullanilmaz.
    /// - Sablon _a modunda tek zemin; kod dekoru/arka sayfa/golge kapanir.
    /// - Masthead ve manset tek TMP dugumu, Barlow Bold (Limelight cift basim
    ///   hayaleti gazetede yasak), tum metinler >= 16 px ve kagit icinde.
    /// - Gazete/ara sahne 1920x1080 sinir kutulari, 16:9 kesit, altyazi 24 px
    ///   (min 22), konusmaci portresi/altyazi/SKIP cakismazligi.
    /// </summary>
    [TestFixture]
    public class NarrativeVisualPolishTests
    {
        private static bool Overlaps(Rect a, Rect b)
        {
            return a.x + a.width > b.x + 0.01f && b.x + b.width > a.x + 0.01f
                && a.y + a.height > b.y + 0.01f && b.y + b.height > a.y + 0.01f;
        }

        private static bool Inside(Rect r, float width, float height, float margin = 0f)
        {
            return r.x >= margin - 0.01f && r.y >= margin - 0.01f
                && r.x + r.width <= width - margin + 0.01f
                && r.y + r.height <= height - margin + 0.01f;
        }

        // ---------------------------------------------------------------
        // Gazete
        // ---------------------------------------------------------------

        [Test]
        public void Newspaper_LegacyOpaqueTemplate_IsNeverUsable()
        {
            Assert.IsFalse(NewspaperPanel.IsUsableTemplateSpriteName("ui_newspaper_template", "ui_newspaper_template"));
            Assert.IsFalse(NewspaperPanel.IsUsableTemplateSpriteName("ui_newspaper_template_0", "ui_newspaper_template"));
            Assert.IsFalse(NewspaperPanel.IsUsableTemplateSpriteName(null, "ui_newspaper_template"));
            Assert.IsFalse(NewspaperPanel.IsUsableTemplateSpriteName("", "ui_newspaper_template_0"));
            Assert.IsFalse(NewspaperPanel.IsUsableTemplateSpriteName("ui_newspaper_template_extra", ""));
            Assert.IsFalse(NewspaperPanel.IsUsableTemplateSpriteName(null, null));
            Assert.IsFalse(NewspaperPanel.IsUsableTemplateSpriteName("", ""));
            Assert.IsFalse(NewspaperPanel.IsUsableTemplateSpriteName("some_other_sprite", "some_other_sprite"));

            Assert.IsTrue(NewspaperPanel.IsUsableTemplateSpriteName("ui_newspaper_template_a", "ui_newspaper_template_a"));
            Assert.IsTrue(NewspaperPanel.IsUsableTemplateSpriteName("ui_newspaper_template_a_0", "ui_newspaper_template_a"));
            Assert.IsTrue(NewspaperPanel.IsUsableTemplateSpriteName(null, "ui_newspaper_template_a"));
            Assert.IsTrue(NewspaperPanel.IsUsableTemplateSpriteName("UI_NEWSPAPER_TEMPLATE_A_0", null));
        }

        [Test]
        public void Newspaper_TemplateMode_UsesSinglePrimaryGround()
        {
            NewspaperLayerState fallback = NewspaperPanel.ResolveLayers(false);
            Assert.IsFalse(fallback.ShowTemplate);
            Assert.IsTrue(fallback.ShowCodeDecor);
            Assert.IsTrue(fallback.ShowCodePaperStack);

            NewspaperLayerState template = NewspaperPanel.ResolveLayers(true);
            Assert.IsTrue(template.ShowTemplate);
            Assert.IsFalse(template.ShowCodeDecor, "Sablon _a aktifken kod cetvel/cerceve dekoru tekrar basmamali.");
            Assert.IsFalse(template.ShowCodePaperStack, "Sablon _a aktifken kod kagit yigini/golge/arka sayfa katmani tekrar basmamali.");
        }

        [Test]
        public void Newspaper_PaperHeadlines_RejectLimelightDoublePrintFont()
        {
            Assert.IsTrue(NewspaperPanel.IsDoublePrintFontName("Limelight-Regular SDF"));
            Assert.IsTrue(NewspaperPanel.IsDoublePrintFontName("Limelight"));
            Assert.IsTrue(NewspaperPanel.IsDoublePrintFontName("limelight-regular"));
            Assert.IsFalse(NewspaperPanel.IsDoublePrintFontName("Barlow-Bold SDF"));
            Assert.IsFalse(NewspaperPanel.IsDoublePrintFontName("Barlow-Regular SDF"));
            Assert.IsFalse(NewspaperPanel.IsDoublePrintFontName(""));
            Assert.IsFalse(NewspaperPanel.IsDoublePrintFontName(null));
        }

        [Test]
        public void Newspaper_MastheadAndHeadline_AppearExactlyOnce()
        {
            int masthead = 0;
            int headline = 0;
            var seen = new HashSet<string>();
            for (int i = 0; i < NewspaperPanel.TextLayouts.Length; i++)
            {
                NewspaperTextLayout spec = NewspaperPanel.TextLayouts[i];
                Assert.IsTrue(seen.Add(spec.Name), "Gazete metin dugumu iki kez tanimlanmis: " + spec.Name);
                if (spec.Name == NewspaperPanel.MastheadNodeName) masthead++;
                if (spec.Name == NewspaperPanel.HeadlineNodeName) headline++;
            }
            Assert.AreEqual(1, masthead, "Tek masthead TMP dugumu olmali.");
            Assert.AreEqual(1, headline, "Tek manset TMP dugumu olmali.");
            Assert.AreEqual(20, NewspaperPanel.TextLayouts.Length);
        }

        [Test]
        public void Newspaper_AllTexts_AreReadableAndInsideSheetAndCanvas()
        {
            Rect sheet = NewspaperPanel.SheetRectOnScreen;
            Assert.AreEqual(660f, sheet.width, 0.01f, "P11C 3:4 dikey gazete sayfasi genislik.");
            Assert.AreEqual(880f, sheet.height, 0.01f, "P11C 3:4 dikey gazete sayfasi yukseklik.");
            Assert.AreEqual(3f / 4f, sheet.width / sheet.height, 0.0005f, "Gazete sayfasi 3:4 sablon oraninda olmali.");
            Assert.IsTrue(Inside(sheet, 1920f, 1080f, 16f), "Gazete kagidi 1920x1080 icinde guvenli payla olmali.");

            for (int i = 0; i < NewspaperPanel.TextLayouts.Length; i++)
            {
                NewspaperTextLayout spec = NewspaperPanel.TextLayouts[i];
                Assert.GreaterOrEqual(spec.MinFont, 16f, spec.Name + " minimum punto >= 16 olmali.");
                Assert.GreaterOrEqual(spec.MaxFont, spec.MinFont, spec.Name + " max punto min'den kucuk.");
                Assert.GreaterOrEqual(spec.MaxFont, NewspaperPanel.MinReadableFontSize);
                Assert.IsTrue(Inside(spec.Rect, NewspaperPanel.SheetWidth, NewspaperPanel.SheetHeight),
                    spec.Name + " kagit sinirinin disinda.");
                var screenRect = new Rect(sheet.x + spec.Rect.x, sheet.y + spec.Rect.y, spec.Rect.width, spec.Rect.height);
                Assert.IsTrue(Inside(screenRect, 1920f, 1080f, 16f), spec.Name + " 1920x1080 sinir kutusu disinda.");
            }
            Assert.AreEqual(16f, NewspaperPanel.TextSpec("SubheadlineText").MinFont, 0.01f);
            Assert.AreEqual(24f, NewspaperPanel.TextSpec("SubheadlineText").MaxFont, 0.01f);
            Assert.AreEqual(16f, NewspaperPanel.TextSpec("BodyText").MinFont, 0.01f);
            Assert.AreEqual(16f, NewspaperPanel.TextSpec("SideBody1Text").MinFont, 0.01f);
            Assert.AreEqual(16f, NewspaperPanel.TextSpec("WeatherText").MinFont, 0.01f);
            Assert.AreEqual(24f, NewspaperPanel.TextSpec("MastheadText").MinFont, 0.01f);
            Assert.AreEqual(NewspaperPanel.MastheadMaxFontSize, NewspaperPanel.TextSpec("MastheadText").MaxFont, 0.01f);
            Assert.AreEqual(28f, NewspaperPanel.TextSpec("HeadlineText").MinFont, 0.01f);
            Assert.AreEqual(NewspaperPanel.HeadlineMaxFontSize, NewspaperPanel.TextSpec("HeadlineText").MaxFont, 0.01f);
        }

        [Test]
        public void Newspaper_OverlayLayouts_FillDropCapAndSideSlotsInsideSheetWithoutOverlap()
        {
            // ART18-05 / HCI18-02: boş drop-cap kutusu ve 4 boş mini kutu anlamlı
            // metinle dolar; tüm overlay rect'leri sayfa içinde ve mevcut metinlerle
            // çakışmaz (P13 şablon revizyonunda da güvenli alan aynıdır).
            Assert.AreEqual(5, NewspaperPanel.OverlayLayouts.Length,
                "1 drop-cap + 4 yan sütun etiketi");
            for (int i = 0; i < NewspaperPanel.OverlayLayouts.Length; i++)
            {
                NewspaperTextLayout spec = NewspaperPanel.OverlayLayouts[i];
                if (spec.Name != "DropCapText")
                    Assert.IsFalse(string.IsNullOrEmpty(spec.DefaultText),
                        "drop-cap dışındaki yuvalar varsayılan etiket taşır");
                Assert.GreaterOrEqual(spec.MinFont, 16f, spec.Name + " min punto >=16");
                Assert.IsTrue(Inside(spec.Rect, NewspaperPanel.SheetWidth, NewspaperPanel.SheetHeight),
                    spec.Name + " gazete sayfası içinde");
                for (int j = 0; j < NewspaperPanel.TextLayouts.Length; j++)
                {
                    NewspaperTextLayout other = NewspaperPanel.TextLayouts[j];
                    Assert.IsFalse(Overlaps(spec.Rect, other.Rect),
                        spec.Name + " / " + other.Name + " çakışmaz");
                }
                for (int j = i + 1; j < NewspaperPanel.OverlayLayouts.Length; j++)
                {
                    Assert.IsFalse(Overlaps(spec.Rect, NewspaperPanel.OverlayLayouts[j].Rect),
                        spec.Name + " / " + NewspaperPanel.OverlayLayouts[j].Name + " çakışmaz");
                }
            }
            Assert.IsFalse(NewspaperPanel.TextSpec("PhotoCaptionText").DefaultText.Contains("Harbor Bay"),
                "foto altı şehir adı Harbor City olmalı");
            StringAssert.Contains("HARBOR CITY", NewspaperPanel.TextSpec("DateCenterText").DefaultText);
        }

        [Test]
        public void Newspaper_TextLayouts_DoNotOverlapEachOther()
        {
            for (int i = 0; i < NewspaperPanel.TextLayouts.Length; i++)
            {
                for (int j = i + 1; j < NewspaperPanel.TextLayouts.Length; j++)
                {
                    NewspaperTextLayout a = NewspaperPanel.TextLayouts[i];
                    NewspaperTextLayout b = NewspaperPanel.TextLayouts[j];
                    Assert.IsFalse(Overlaps(a.Rect, b.Rect),
                        "Gazete metin kutulari cakisiyor: " + a.Name + " x " + b.Name);
                }
            }
        }

        [Test]
        public void Newspaper_ContinueButton_IsInsideCanvasAndClearOfSheet()
        {
            Rect button = NewspaperPanel.ContinueRectOnScreen;
            Rect sheet = NewspaperPanel.SheetRectOnScreen;
            Assert.IsTrue(Inside(button, 1920f, 1080f, 16f), "CONTINUE 1920x1080 icinde olmali.");
            Assert.IsFalse(Overlaps(button, sheet), "CONTINUE kagitla cakismamali.");
            Assert.GreaterOrEqual(button.y - (sheet.y + sheet.height), 24f, "CONTINUE ile kagit arasi en az 24 px olmali.");
            Assert.AreEqual(960f, button.x + button.width * 0.5f, 0.01f, "CONTINUE yatayda orta olmali.");
        }

        [Test]
        public void Newspaper_InkContrast_OnPaperMeetsThreshold()
        {
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(UiTheme.PaperInk, UiTheme.Cream100), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(UiTheme.PaperMuted, UiTheme.Cream100), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(UiTheme.InkGold, UiTheme.Cream100), 4.5f);
        }

        // QA18 / HCI18-02: Gazete modalı dead-end regresyonu. Prefab örneği açılınca
        // kök tam ekran gergin, CONTINUE görünür/tıklanabilir olmalı; CONTINUE, arka
        // plan ve ESC/Space/Enter kapatma yolları paneli kapatıp Closed fırlatmalı.
        [Test]
        public void Newspaper_RuntimePrefab_ShowAndClosePaths_FireClosedAndRestoreFlow()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/UI/NewspaperPanel.prefab");
            Assert.IsNotNull(prefab, "NewspaperPanel.prefab");
            GameObject instance = null;
            try
            {
                instance = Object.Instantiate(prefab);
                var panel = instance.GetComponent<NewspaperPanel>();
                Assert.IsNotNull(panel, "NewspaperPanel bileşeni");
                int closedCount = 0;
                panel.Closed += delegate { closedCount++; };
                var entry = new NewspaperEntry
                {
                    Id = "first_venue",
                    HeadlineEn = "NEW CLUB LIGHTS UP THE HARBOR!",
                    SubheadlineEn = "Back Room opens its doors on the docks",
                    BodyEn = "A fresh set of lamps burned through the fog last night."
                };

                // 1) CONTINUE butonu
                panel.Show(entry);
                Assert.IsTrue(panel.IsOpen, "Show sonrası gazete açık");
                var rootRect = instance.transform as RectTransform;
                Assert.AreEqual(Vector2.zero, rootRect.anchorMin, "runtime kök gergin anchorMin");
                Assert.AreEqual(Vector2.one, rootRect.anchorMax, "runtime kök gergin anchorMax");
                Transform closeTransform = UiLookup.FindChild(instance.transform, "CloseButton");
                Assert.IsNotNull(closeTransform, "CloseButton");
                var closeButton = closeTransform.GetComponent<Button>();
                Assert.IsNotNull(closeButton, "CONTINUE Button bileşeni");
                Assert.IsTrue(closeButton.interactable, "CONTINUE tıklanabilir");
                Assert.IsTrue(closeButton.gameObject.activeInHierarchy, "CONTINUE görünür");
                var closeRect = closeTransform as RectTransform;
                Assert.IsNotNull(closeRect);
                Rect expected = NewspaperPanel.ContinueRectOnScreen;
                Assert.AreEqual(expected.x, closeRect.anchoredPosition.x, 0.01f, "CONTINUE x");
                Assert.AreEqual(-expected.y, closeRect.anchoredPosition.y, 0.01f, "CONTINUE y");
                Assert.AreEqual(expected.width, closeRect.sizeDelta.x, 0.01f, "CONTINUE genişlik");
                Assert.AreEqual(expected.height, closeRect.sizeDelta.y, 0.01f, "CONTINUE yükseklik");
                closeButton.onClick.Invoke();
                Assert.IsFalse(panel.IsOpen, "CONTINUE kapatmalı");
                Assert.AreEqual(1, closedCount, "CONTINUE Closed fırlatmalı");

                // 2) Arka plan (Backdrop) tıklaması
                panel.Show(entry);
                Transform backdrop = UiLookup.FindChild(instance.transform, "Backdrop");
                Assert.IsNotNull(backdrop, "Backdrop");
                var backdropButton = backdrop.GetComponent<Button>();
                Assert.IsNotNull(backdropButton, "Backdrop tıklama dinleyicisi");
                Assert.AreEqual(Selectable.Transition.None, backdropButton.transition, "Backdrop renk tonu değiştirmemeli");
                backdropButton.onClick.Invoke();
                Assert.IsFalse(panel.IsOpen, "Arka plan tıklaması kapatmalı");
                Assert.AreEqual(2, closedCount, "Arka plan Closed fırlatmalı");

                // 3) ESC ve Space/Enter (Update'in çağırdığı ortak kapatma yolu)
                panel.Show(entry);
                Assert.IsFalse(panel.HandleDismissInput(false, false), "girdi yokken kapanmamalı");
                Assert.IsTrue(panel.IsOpen, "boş girdi paneli açık bırakmalı");
                Assert.IsTrue(panel.HandleDismissInput(true, false), "ESC kapatmalı");
                Assert.IsFalse(panel.IsOpen, "ESC sonrası kapalı");
                Assert.AreEqual(3, closedCount, "ESC Closed fırlatmalı");

                panel.Show(entry);
                Assert.IsTrue(panel.HandleDismissInput(false, true), "Space/Enter kapatmalı");
                Assert.IsFalse(panel.IsOpen, "Space/Enter sonrası kapalı");
                Assert.AreEqual(4, closedCount, "Space/Enter Closed fırlatmalı");
            }
            finally
            {
                if (instance != null) Object.DestroyImmediate(instance);
            }
        }

        // ---------------------------------------------------------------
        // Ara sahne
        // ---------------------------------------------------------------

        [Test]
        public void Cutscene_CaptionStays24Px_AndHierarchyHolds()
        {
            Assert.AreEqual(24f, CutscenePlayer.CaptionMaxFontSize, 0.01f);
            Assert.GreaterOrEqual(CutscenePlayer.CaptionMinFontSize, 22f,
                "Altyazi otomatik kucultme siniri 22 px'in altina inmemeli.");
            Assert.LessOrEqual(CutscenePlayer.CaptionMinFontSize, CutscenePlayer.CaptionMaxFontSize);
            Assert.Greater(CutscenePlayer.TitleMaxFontSize, CutscenePlayer.CaptionMaxFontSize);
            Assert.GreaterOrEqual(CutscenePlayer.CaptionMaxFontSize, 24f);
            Assert.GreaterOrEqual(CutscenePlayer.SpeakerFontSize, 20f);
            Assert.GreaterOrEqual(CutscenePlayer.ProgressFontSize, 16f);
        }

        [Test]
        public void Cutscene_FrameIs16By9_AndSitsBetweenBars()
        {
            Rect frame = CutscenePlayer.FrameRect;
            Assert.AreEqual(16f / 9f, frame.width / frame.height, 0.0005f, "Kesit cercevesi tam 16:9 olmali.");
            Assert.GreaterOrEqual(frame.y, CutscenePlayer.TopBarHeight, "Kesit ust bantla cakismamali.");
            Assert.LessOrEqual(frame.y + frame.height, CutscenePlayer.ReferenceHeight - CutscenePlayer.BottomBarHeight,
                "Kesit alt bantla cakismamali.");
            Assert.AreEqual(frame.x, CutscenePlayer.ReferenceWidth - (frame.x + frame.width), 0.01f,
                "Kesit yatayda ortali olmali.");
            Assert.IsTrue(Inside(frame, 1920f, 1080f, 0f));

            Rect backdrop = CutscenePlayer.FrameBackdropRect;
            Assert.LessOrEqual(backdrop.x, frame.x);
            Assert.LessOrEqual(backdrop.y, frame.y);
            Assert.GreaterOrEqual(backdrop.x + backdrop.width, frame.x + frame.width);
            Assert.GreaterOrEqual(backdrop.y + backdrop.height, frame.y + frame.height);
            Assert.IsTrue(Inside(CutscenePlayer.TitleRect, 1920f, 1080f, 16f));
            Assert.LessOrEqual(CutscenePlayer.TitleRect.y + CutscenePlayer.TitleRect.height, CutscenePlayer.TopBarHeight);
        }

        [Test]
        public void Cutscene_BottomBand_RectsAreInsideCanvasAndDoNotOverlap()
        {
            Rect portrait = CutscenePlayer.PortraitRect;
            Rect speaker = CutscenePlayer.SpeakerRect;
            Rect caption = CutscenePlayer.CaptionRect;
            Rect progress = CutscenePlayer.ProgressRect;
            Rect skip = CutscenePlayer.SkipRect;
            Rect[] rects = { portrait, speaker, caption, progress, skip };

            for (int i = 0; i < rects.Length; i++)
            {
                Assert.IsTrue(Inside(rects[i], 1920f, 1080f, 16f), "Ara sahne alt bant ogesi ekran disinda: " + i);
                Assert.GreaterOrEqual(rects[i].y, CutscenePlayer.ReferenceHeight - CutscenePlayer.BottomBarHeight,
                    "Alt bant ogesi bandin ustune cikmamali: " + i);
            }
            for (int i = 0; i < rects.Length; i++)
            {
                for (int j = i + 1; j < rects.Length; j++)
                {
                    Assert.IsFalse(Overlaps(rects[i], rects[j]),
                        "Ara sahne alt bant ogeleri cakisiyor: " + i + " x " + j);
                }
            }

            // Portre guvenli sol kosede, altyazi onun sagindan baslar.
            Assert.LessOrEqual(portrait.x, 64f);
            Assert.GreaterOrEqual(caption.x, portrait.x + portrait.width + 16f);
            Assert.GreaterOrEqual(speaker.x, portrait.x + portrait.width + 16f);
            // SKIP ve ilerleme sag kenarda ayni hizada.
            Assert.AreEqual(skip.x + skip.width, progress.x + progress.width, 0.01f);
            Assert.LessOrEqual(progress.y + progress.height, skip.y, "Ilerleme SKIP dugmesinin ustudne basmamali.");
            Assert.GreaterOrEqual(skip.height, 44f, "SKIP dokunma hedefi >= 44 px olmali.");
            // Altyazi en az iki satir yuksekligini tasir (24 px * 2 + satir arasi).
            Assert.GreaterOrEqual(caption.height, 70f);
        }

        [Test]
        public void Cutscene_SpeakerPortraitMapping_AndLabelFormatting()
        {
            Assert.AreEqual(CutsceneSpeakerPortrait.None, CutscenePlayer.ResolvePortraitKey(""));
            Assert.AreEqual(CutsceneSpeakerPortrait.None, CutscenePlayer.ResolvePortraitKey(null));
            Assert.AreEqual(CutsceneSpeakerPortrait.None, CutscenePlayer.ResolvePortraitKey("Unknown Caller"));
            Assert.AreEqual(CutsceneSpeakerPortrait.KaraNecmi, CutscenePlayer.ResolvePortraitKey("Kara Necmi"));
            Assert.AreEqual(CutsceneSpeakerPortrait.CommissionerHaydar, CutscenePlayer.ResolvePortraitKey("Commissioner Haydar"));
            Assert.AreEqual(CutsceneSpeakerPortrait.Riza, CutscenePlayer.ResolvePortraitKey("Riza's men"));

            Assert.AreEqual("", CutscenePlayer.FormatSpeakerLabel(""));
            Assert.AreEqual("", CutscenePlayer.FormatSpeakerLabel(null));
            Assert.AreEqual("KARA NECMI", CutscenePlayer.FormatSpeakerLabel("Kara Necmi"));
            Assert.AreEqual("RIZA'S MEN", CutscenePlayer.FormatSpeakerLabel("  Riza's men "));
        }

        [Test]
        public void Cutscene_BlackoutIsFullyOpaque_AndTextContrastHolds()
        {
            Color c = CutscenePlayer.BlackoutColor;
            Assert.AreEqual(1f, c.a, 0.0001f, "Ara sahne arka plani tam opak olmali.");
            Assert.LessOrEqual(c.r, 0.05f);
            Assert.LessOrEqual(c.g, 0.05f);
            Assert.LessOrEqual(c.b, 0.05f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(UiTheme.Light100, c), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(UiTheme.Amber300, c), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(UiTheme.Light400, c), 4.5f);
        }
    }
}
