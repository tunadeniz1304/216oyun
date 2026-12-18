#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace HouseEdge.Editor
{
    /// <summary>
    /// Sahne/prefab kurulumunu kodla yapan idempotent builder (menü:
    /// House Edge/Build/Rebuild All Scenes).
    ///
    /// RP-2 ana menü (referans R-11 dili): bg_menu_main + slate overlay,
    /// solda logo (yoksa Limelight yedek başlık) ve krem/altın buton sütunu:
    /// NEW GAME altın birincil, CONTINUE / LOAD / SETTINGS / CREDITS krem
    /// ikincil, QUIT altın hayalet. Continue pasifken belirgin gri ton +
    /// "No save yet" ipucu (BUG-09). Sağ altta krem bilgi kapsülü
    /// (sorumluluk notu + sürüm). Credits paneli lacivert+altın modaldır.
    /// </summary>
    public static partial class SceneBuilder
    {
        private static void BuildMainMenuPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<MainMenuController>();

            // Arka plan illüstrasyonu (paralaks için küçük taşma payı).
            // INT-MENU: önce P12 dengeli 16:9 kompozisyon; yoksa eski
            // bg_menu_main yedeği (görünüm bozulmaz).
            var bgObj = Child(root, "BackgroundImage", typeof(RectTransform), typeof(Image));
            var bgImage = bgObj.GetComponent<Image>();
            Sprite p12BgSprite = FindSprite(ctx, UiTheme.MenuBackgroundP12Key);
            bool usesP12Background = p12BgSprite != null;
            Sprite bgSprite = FindSprite(ctx, UiTheme.MenuBackgroundP12Key, UiTheme.MenuBackgroundKey);
            if (bgSprite != null) bgImage.sprite = bgSprite;
            else bgImage.color = UiTheme.SceneSlate;
            bgImage.preserveAspect = false;
            bgImage.raycastTarget = false;
            AddRect(bgObj, root, "BackgroundImage", Vector2.zero, Vector2.one,
                new Vector2(-60f, -34f), new Vector2(60f, 34f));

            var dimObj = Child(root, "MenuDim", typeof(RectTransform), typeof(Image));
            var dimImage = dimObj.GetComponent<Image>();
            // P12 arka planı solda zaten sakin/derin; tam ekran karartmayı
            // hafifletip okunabilirliği sol degradeye bırakır.
            dimImage.color = usesP12Background
                ? UiTheme.WithAlpha(UiTheme.MenuDimColor, 0.16f)
                : UiTheme.MenuDimColor;
            dimImage.raycastTarget = false;
            AddRect(dimObj, root, "MenuDim", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // R7: Sol sütunu sakinlestiren slate gölge yumusak degrade ile
            // erimeli; eski tek parca dikdortgen + altin ayrac ekranin
            // ortasinda x~700'de dikey dikis/cizgi gibi gorunuyordu.
            BuildMenuLeftShade(root, usesP12Background
                ? UiTheme.WithAlpha(UiTheme.MenuSideShadeColor, 0.44f)
                : UiTheme.MenuSideShadeColor);

            // UI-G2: sahne isigi — kapi ve sokak lambasi cevresinde sicak altin
            // havuzu + uzakta cok hafif polis nabzi. AnaMenuController alfa
            // nabzini surer (mevcut illustrasyon bozulmaz).
            Sprite menuGlow = FindSprite(ctx, "ui_glow_radial_a");
            if (menuGlow != null)
            {
                BuildMenuGlow(ctx, root, "WarmLampGlow", menuGlow, -258f, -238f, 560f, 0.16f);
                BuildMenuGlow(ctx, root, "WarmLampGlowLeft", menuGlow, -842f, -256f, 380f, 0.10f);
                BuildMenuGlow(ctx, root, "PolicePulse", menuGlow, 862f, 14f, 340f, 0.0f);
            }

            // Fade-in grubu: logo + butonlar.
            var columnObj = Child(root, "MenuColumn", typeof(RectTransform));
            AddRect(columnObj, root, "MenuColumn", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            columnObj.AddComponent<CanvasGroup>();
            Transform column = columnObj.transform;

            // R7: Ustteki tekrar eden "HOUSE EDGE" krem kapsulu kaldirildi;
            // logo zaten buyuk baslik.

            var logoObj = Child(column, "LogoImage", typeof(RectTransform), typeof(Image));
            var logoImage = logoObj.GetComponent<Image>();
            Sprite logoSprite = FindSprite(ctx, UiTheme.LogoSpriteKey);
            if (logoSprite != null) logoImage.sprite = logoSprite;
            logoImage.preserveAspect = true;
            logoImage.raycastTarget = false;
            StretchCenter(logoObj.transform, -640f, 250f, 620f, 349f);

            // Logo sprite'ı yoksa Limelight başlık aynı noktada yedek durur.
            var titleText = MakeDisplayText(ctx, column, "TitleText", "HOUSE EDGE", UiTheme.TitleLargeFontSize,
                TextAlignmentOptions.Center, UiTheme.Cream100);
            StretchCenter(titleText.transform, -640f, 250f, 640f, 120f);
            if (logoSprite != null) column.Find("TitleText").gameObject.SetActive(false);

            // UI-G2: logo altinda ince altin kimlik satiri (EST. 1987 · HARBOR CITY).
            Rect taglineRect = MainMenuController.MenuTaglineRect();
            var taglineRuleLeft = Child(column, "TaglineRuleLeft", typeof(RectTransform), typeof(Image));
            var taglineRuleRight = Child(column, "TaglineRuleRight", typeof(RectTransform), typeof(Image));
            Sprite taglineGlow = FindSprite(ctx, "ui_glow_edge_a");
            if (taglineGlow != null)
            {
                taglineRuleLeft.GetComponent<Image>().sprite = taglineGlow;
                taglineRuleRight.GetComponent<Image>().sprite = taglineGlow;
            }
            taglineRuleLeft.GetComponent<Image>().color = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.55f);
            taglineRuleRight.GetComponent<Image>().color = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.55f);
            taglineRuleLeft.GetComponent<Image>().raycastTarget = false;
            taglineRuleRight.GetComponent<Image>().raycastTarget = false;
            StretchCenter(taglineRuleLeft.transform, taglineRect.x - 44f,
                taglineRect.y + taglineRect.height * 0.5f, 64f, 1.5f);
            StretchCenter(taglineRuleRight.transform, taglineRect.x + taglineRect.width + 44f,
                taglineRect.y + taglineRect.height * 0.5f, 64f, 1.5f);
            var tagline = MakeText(ctx, column, "TaglineText", MainMenuController.MenuTagline,
                MainMenuController.TaglineFontSize, TextAlignmentOptions.Center, false,
                MainMenuController.TaglineColor);
            tagline.fontStyle = FontStyles.Bold;
            tagline.characterSpacing = 4f;
            tagline.verticalAlignment = VerticalAlignmentOptions.Middle;
            tagline.textWrappingMode = TextWrappingModes.NoWrap;
            tagline.overflowMode = TextOverflowModes.Ellipsis;
            MenuAddShadow(tagline.gameObject, 0.55f, -2f);
            StretchCenter(tagline.transform, taglineRect.x + taglineRect.width * 0.5f,
                taglineRect.y + taglineRect.height * 0.5f, taglineRect.width, taglineRect.height);

            string[] buttons = { "NewGameButton", "ContinueButton", "LoadButton", "SettingsButton", "CreditsButton", "QuitButton" };
            string[] labels = { "NEW GAME", "CONTINUE", "LOAD GAME", "SETTINGS", "CREDITS", "QUIT" };
            ButtonVariant[] variants =
            {
                ButtonVariant.Primary, ButtonVariant.Secondary, ButtonVariant.Secondary,
                ButtonVariant.Secondary, ButtonVariant.Secondary, ButtonVariant.Secondary
            };
            for (int i = 0; i < buttons.Length; i++)
            {
                Button menuButton = MakeButton(ctx, column, buttons[i], labels[i], 24f, variants[i]);
                Vector2 center = MainMenuController.MenuButtonCenter(i);
                StretchCenter(column.Find(buttons[i]), center.x, center.y,
                    UiTheme.MenuButtonWidth, UiTheme.MenuButtonHeight);
                // R7: Butonlar zemine otursun; yumusak alt golge "yapistirilmis"
                // hissini kirar ve hover hareketiyle birlikte derinlik verir.
                MenuAddShadow(menuButton.gameObject, 0.42f, -5f);
                // UI-G2: 22 px ikon (oynat / saat / klasor / disli / yildiz / cikis)
                // ve etiketi ikonun sagina kaydir; hover'da altin cerceve.
                MenuAddIcon(ctx, menuButton, MainMenuController.MenuIconKey(i));
                menuButton.gameObject.AddComponent<UiGoldOutlineHover>();
            }
            MainMenuController menuRoleController = root.GetComponent<MainMenuController>();
            SetSerializedRef(menuRoleController, "goldButtonSprite",
                FindSprite(ctx, UiTheme.ButtonSpriteKey, UiTheme.ButtonSpriteFallbackKey));
            SetSerializedRef(menuRoleController, "creamButtonSprite",
                FindSprite(ctx, UiTheme.ButtonCreamSpriteKey, UiTheme.ButtonCreamFallbackKey));
            // R7/R8: CONTINUE pasifken (kayit yokken) diger krem butonlardan belirgin
            // sekilde gri/pasif gorunsun: gri tint + koyu-gri etiket + krem
            // "NO SAVE YET" kapsulu; kayit varken altin cerceve (MainMenuController).
            Button continueMenuButton = column.Find("ContinueButton") != null
                ? column.Find("ContinueButton").GetComponent<Button>() : null;
            if (continueMenuButton != null)
            {
                ColorBlock continueColors = continueMenuButton.colors;
                continueColors.disabledColor = MainMenuController.ContinueDisabledTint;
                continueMenuButton.colors = continueColors;
            }
            // Continue pasifken ayirt edilebilir ipucu (BUG-09/R8): butonla ayni
            // hizada, saginda krem kapsul + koyu metin; "Load Game" satirina binmez.
            Rect continueHintRect = MainMenuController.ContinueHintRect();
            Image continueHintPill = MakePill(ctx, column, "ContinueHintText", MainMenuController.ContinueHintBackgroundColor);
            continueHintPill.color = MainMenuController.ContinueHintBackgroundColor;
            MenuAddShadow(continueHintPill.gameObject, 0.45f, -4f);
            StretchCenter(continueHintPill.transform,
                continueHintRect.x + continueHintRect.width * 0.5f,
                continueHintRect.y + continueHintRect.height * 0.5f,
                continueHintRect.width, continueHintRect.height);
            TextMeshProUGUI continueHintLabel = MakeText(ctx, continueHintPill.transform, "ContinueHintLabel",
                "NO SAVE YET", 16f, TextAlignmentOptions.Center, false, MainMenuController.ContinueHintTextColor);
            continueHintLabel.characterSpacing = 1.5f;
            continueHintLabel.fontStyle = FontStyles.Bold;
            continueHintLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            StretchFull(continueHintLabel.rectTransform, 8f, 1f, -8f, -1f);

            // HCI18-05: kayit varken NEW GAME ikincil olur ve yaninda "OVERWRITES SAVE" uyari cipi cikar.
            Rect warningRect = MainMenuController.NewGameWarningRect();
            Image warningPill = MakePill(ctx, column, "NewGameWarningText", UiTheme.Amber300);
            warningPill.color = UiTheme.Amber300;
            MenuAddShadow(warningPill.gameObject, 0.45f, -4f);
            StretchCenter(warningPill.transform,
                warningRect.x + warningRect.width * 0.5f,
                warningRect.y + warningRect.height * 0.5f,
                warningRect.width, warningRect.height);
            TextMeshProUGUI warningLabel = MakeText(ctx, warningPill.transform, "NewGameWarningLabel",
                MainMenuController.NewGameWarningText, 16f, TextAlignmentOptions.Center, false, UiTheme.Ink900);
            warningLabel.characterSpacing = 1.2f;
            warningLabel.fontStyle = FontStyles.Bold;
            warningLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            StretchFull(warningLabel.rectTransform, 8f, 1f, -8f, -1f);
            warningPill.gameObject.SetActive(false);

            // Sag alt: krem bilgi kapsulu (sorumluluk notu + surum).
            var infoPill = MakePill(ctx, column, "InfoPill", UiTheme.Cream100);
            var infoRect = infoPill.rectTransform;
            infoRect.anchorMin = new Vector2(1f, 0f);
            infoRect.anchorMax = new Vector2(1f, 0f);
            infoRect.pivot = new Vector2(1f, 0f);
            infoRect.anchoredPosition = new Vector2(-24f, 20f);
            infoRect.sizeDelta = new Vector2(660f, 56f);
            MenuAddShadow(infoPill.gameObject, 0.36f, -4f);
            // A11Y18-05: ayar/menü footer metni Ink900 + açık krem zemin (≥12:1).
            TextMeshProUGUI responsibility = MakeText(ctx, infoPill.transform, "ResponsibilityText",
                MainMenuController.ResponsibilityNote, 18f, TextAlignmentOptions.Left, false,
                UiTheme.Ink900);
            responsibility.verticalAlignment = VerticalAlignmentOptions.Middle;
            var noteRect = responsibility.rectTransform;
            noteRect.anchorMin = new Vector2(0f, 0f);
            noteRect.anchorMax = new Vector2(1f, 1f);
            noteRect.offsetMin = new Vector2(22f, 4f);
            noteRect.offsetMax = new Vector2(-124f, -4f);
            TextMeshProUGUI versionLabel = MakeText(ctx, infoPill.transform, "VersionText",
                "v" + Application.version, 20f, TextAlignmentOptions.Right, false, UiTheme.Ink900);
            versionLabel.fontStyle = FontStyles.Bold;
            versionLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            var versionRect = versionLabel.rectTransform;
            versionRect.anchorMin = new Vector2(1f, 0f);
            versionRect.anchorMax = new Vector2(1f, 1f);
            versionRect.pivot = new Vector2(1f, 0.5f);
            versionRect.sizeDelta = new Vector2(104f, 40f);
            versionRect.anchoredPosition = new Vector2(-18f, 0f);

            BuildMenuCreditsPanel(ctx, root);

            var fadeObj = Child(root, "FadeOverlay", typeof(RectTransform), typeof(Image));
            fadeObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            fadeObj.GetComponent<Image>().raycastTarget = false;
            AddRect(fadeObj, root, "FadeOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fadeObj.SetActive(false);
        }

        // UI-G2: ana menu arka plan isik havuzu (radyal sprite, raycast yok).
        private static void BuildMenuGlow(BuilderContext ctx, Transform root, string name, Sprite sprite,
            float x, float y, float size, float alpha)
        {
            var obj = Child(root, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            image.sprite = sprite;
            image.color = new Color(1f, 1f, 1f, alpha);
            image.raycastTarget = false;
            StretchCenter(obj.transform, x, y, size, size);
        }

        // UI-G2: menu butonu ikonu (22 px, solda) + etiket payi.
        private static void MenuAddIcon(BuilderContext ctx, Button button, string iconKey)
        {
            if (button == null) return;
            Sprite icon = FindSprite(ctx, iconKey);
            if (icon == null) return;
            var iconObj = Child(button.transform, "Icon", typeof(RectTransform), typeof(Image));
            var iconImage = iconObj.GetComponent<Image>();
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.color = UiTheme.Ink900;
            iconImage.raycastTarget = false;
            var iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(MainMenuController.ButtonIconInset, 0f);
            iconRect.sizeDelta = new Vector2(MainMenuController.ButtonIconSize,
                MainMenuController.ButtonIconSize);

            Transform label = button.transform.Find("Label");
            if (label != null)
            {
                var labelRect = label as RectTransform;
                if (labelRect != null)
                {
                    labelRect.offsetMin = new Vector2(
                        MainMenuController.ButtonIconInset + MainMenuController.ButtonIconSize + 10f, 4f);
                    labelRect.offsetMax = new Vector2(-10f, -4f);
                }
            }
        }

        // R7: Sol sutun golgesi yumusak degrade ile sonlanir (x=0..940 tam,
        // 940..1260 smoothstep ile seffaf). Dikis/cizgi yok.
        private static void BuildMenuLeftShade(Transform root, Color baseShade)
        {
            var shadeRoot = Child(root, "LeftShade", typeof(RectTransform));
            AddRect(shadeRoot, root, "LeftShade",
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1260f, 0f));
            const int strips = 30;
            const float totalWidth = 1260f;
            const float solidWidth = 900f;
            float stripWidth = totalWidth / strips;
            for (int i = 0; i < strips; i++)
            {
                float x0 = i * stripWidth;
                float t = Mathf.Clamp01((x0 + stripWidth * 0.5f - solidWidth) / (totalWidth - solidWidth));
                float alpha = baseShade.a * (1f - t * t * (3f - 2f * t));
                var strip = Child(shadeRoot.transform, "ShadeStrip" + i, typeof(RectTransform), typeof(Image));
                Image stripImage = strip.GetComponent<Image>();
                stripImage.color = new Color(baseShade.r, baseShade.g, baseShade.b, alpha);
                stripImage.raycastTarget = false;
                RectTransform stripRect = strip.GetComponent<RectTransform>();
                stripRect.anchorMin = new Vector2(0f, 0f);
                stripRect.anchorMax = new Vector2(0f, 1f);
                stripRect.pivot = new Vector2(0f, 0.5f);
                stripRect.anchoredPosition = new Vector2(x0, 0f);
                // Şeritler üst üste binmez: yarı saydam iki şeridin çakıştığı 0.75 px
                // her 42 px'te koyu dikey dikiş çizgisi bırakıyordu.
                stripRect.sizeDelta = new Vector2(stripWidth, 0f);
            }
        }

        private static void MenuAddShadow(GameObject obj, float alpha, float yOffset)
        {
            if (obj == null) return;
            Shadow shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = new Vector2(0f, yOffset);
            shadow.useGraphicAlpha = true;
        }

        private static void BuildMenuCreditsPanel(BuilderContext ctx, Transform root)
        {
            var containerObj = Child(root, "CreditsPanel", typeof(RectTransform));
            AddRect(containerObj, root, "CreditsPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Transform container = containerObj.transform;

            var dimObj = Child(container, "CreditsDim", typeof(RectTransform), typeof(Image));
            dimObj.GetComponent<Image>().color = UiTheme.ModalDimColor;
            AddRect(dimObj, container, "CreditsDim", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var card = PanelRoot(ctx, container, "CreditsCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-460f, -330f), new Vector2(460f, 330f), PanelVariant.Navy);
            AddMedallionModalHeader(ctx, card, "CREDITS", "ui_g_icon_star", true, "TitleText",
                "THANK YOU");
            UiLookup.FindButton(card, "Header/HeaderCloseButton", delegate
            {
                AudioManager.Click();
                MainMenuController menu = root.GetComponent<MainMenuController>();
                if (menu != null) menu.CloseCredits();
            });

            var viewportObj = Child(card, "CreditsViewport", typeof(RectTransform), typeof(Image));
            var viewportImage = viewportObj.GetComponent<Image>();
            viewportImage.color = UiTheme.Navy900;
            viewportObj.AddComponent<RectMask2D>();
            var viewportRect = AddRect(viewportObj, card, "CreditsViewport",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -584f), new Vector2(-28f, -96f));

            var contentObj = Child(viewportObj.transform, "Content", typeof(RectTransform));
            var contentRect = contentObj.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0f, 1f);
            contentRect.offsetMin = new Vector2(0f, -1500f);
            contentRect.offsetMax = new Vector2(0f, 0f);

            string creditsText = ReadCreditsSourceText()
                ?? "House Edge includes third-party assets listed in CREDITS.md.";
            MakeText(ctx, contentObj.transform, "CreditsText", creditsText, 19f, TextAlignmentOptions.TopLeft, false, UiTheme.ModalText);
            var creditsRect = contentObj.transform.Find("CreditsText").GetComponent<RectTransform>();
            creditsRect.anchorMin = Vector2.zero;
            creditsRect.anchorMax = Vector2.one;
            creditsRect.offsetMin = new Vector2(14f, -14f);
            creditsRect.offsetMax = new Vector2(-14f, 14f);

            var scrollRect = viewportObj.AddComponent<ScrollRect>();
            scrollRect.content = contentRect;
            scrollRect.viewport = viewportRect;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 28f;

            var scrollHint = MakeText(ctx, card, "CreditsScrollHint", "↓  SCROLL FOR MORE", 16f,
                TextAlignmentOptions.MidlineLeft, false, UiTheme.ModalMuted);
            scrollHint.characterSpacing = 2f;
            scrollHint.fontStyle = FontStyles.Bold;
            scrollHint.verticalAlignment = VerticalAlignmentOptions.Middle;
            scrollHint.textWrappingMode = TextWrappingModes.NoWrap;
            scrollHint.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(scrollHint.gameObject, 30f, 600f, 320f, 30f);

            MakeButton(ctx, card, "CreditsCloseButton", "CLOSE", 24f, ButtonVariant.Primary);
            PlaceFixed(card.transform.Find("CreditsCloseButton").gameObject, 636f, 590f, 240f, 48f);

            containerObj.SetActive(false);
        }

        private static void BuildMainMenuScene(BuilderContext ctx, Scene scene, Transform canvas)
        {
            var sessionRoot = new GameObject("GameSession");
            SceneManager.MoveGameObjectToScene(sessionRoot, scene);
            var saveManager = sessionRoot.AddComponent<SaveManager>();
            var session = sessionRoot.AddComponent<GameSession>();
            SetSerializedRef(session, "catalogAsset", ReloadCatalogIfUnloaded(ctx));
            SetSerializedRef(session, "saveManagerBehaviour", saveManager);

            CreateSystems(scene, ctx, null);
            InstantiatePanel(ctx, "MainMenuPanel", canvas);
            InstantiatePanel(ctx, "CharacterCreationPanel", canvas, false);
            InstantiatePanel(ctx, "SaveSlotsPanel", canvas, false);
            InstantiatePanel(ctx, "PauseSettingsPanel", canvas);
            InstantiatePanel(ctx, "ToastView", canvas);
        }
    }
}
#endif
