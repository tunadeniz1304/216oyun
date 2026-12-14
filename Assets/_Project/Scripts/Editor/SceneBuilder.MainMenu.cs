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
            var bgObj = Child(root, "BackgroundImage", typeof(RectTransform), typeof(Image));
            var bgImage = bgObj.GetComponent<Image>();
            Sprite bgSprite = FindSprite(ctx, UiTheme.MenuBackgroundKey);
            if (bgSprite != null) bgImage.sprite = bgSprite;
            else bgImage.color = UiTheme.SceneSlate;
            bgImage.preserveAspect = false;
            bgImage.raycastTarget = false;
            AddRect(bgObj, root, "BackgroundImage", Vector2.zero, Vector2.one,
                new Vector2(-60f, -34f), new Vector2(60f, 34f));

            var dimObj = Child(root, "MenuDim", typeof(RectTransform), typeof(Image));
            var dimImage = dimObj.GetComponent<Image>();
            dimImage.color = UiTheme.MenuDimColor;
            dimImage.raycastTarget = false;
            AddRect(dimObj, root, "MenuDim", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Sol sütunu krem butonlar için sakinleştiren slate gölge + altın ayraç.
            var shadeObj = Child(root, "LeftShade", typeof(RectTransform), typeof(Image));
            var shadeImage = shadeObj.GetComponent<Image>();
            shadeImage.color = UiTheme.MenuSideShadeColor;
            shadeImage.raycastTarget = false;
            AddRect(shadeObj, root, "LeftShade", new Vector2(0f, 0f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(700f, 0f));

            var dividerObj = Child(root, "LeftDivider", typeof(RectTransform), typeof(Image));
            var dividerImage = dividerObj.GetComponent<Image>();
            Color dividerColor = UiTheme.GoldBorder;
            dividerColor.a = 0.85f;
            dividerImage.color = dividerColor;
            dividerImage.raycastTarget = false;
            AddRect(dividerObj, root, "LeftDivider", new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(697f, 0f), new Vector2(700f, 0f));

            // Fade-in grubu: logo + butonlar.
            var columnObj = Child(root, "MenuColumn", typeof(RectTransform));
            AddRect(columnObj, root, "MenuColumn", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            columnObj.AddComponent<CanvasGroup>();
            Transform column = columnObj.transform;

            // Üst krem kapsül başlık (referans R-11 "CREATE YOUR BOSS" dili).
            var captionPill = MakePill(ctx, column, "TitlePill", UiTheme.Cream100);
            var captionImage = captionPill.GetComponent<Image>();
            captionImage.color = Color.white;
            var captionRect = captionPill.rectTransform;
            captionRect.anchorMin = new Vector2(0.5f, 0.5f);
            captionRect.anchorMax = new Vector2(0.5f, 0.5f);
            captionRect.pivot = new Vector2(0.5f, 0.5f);
            captionRect.anchoredPosition = new Vector2(-640f, 500f);
            captionRect.sizeDelta = new Vector2(420f, 56f);
            var captionText = MakeTextRole(ctx, captionPill.transform, "TitleCaptionText", "HOUSE EDGE", TextRole.H3,
                TextAlignmentOptions.Center, PanelVariant.Cream, UiTheme.Ink900);
            captionText.characterSpacing = 6f;
            captionText.verticalAlignment = VerticalAlignmentOptions.Middle;
            var captionTextRect = captionText.rectTransform;
            captionTextRect.anchorMin = Vector2.zero;
            captionTextRect.anchorMax = Vector2.one;
            captionTextRect.offsetMin = new Vector2(12f, 2f);
            captionTextRect.offsetMax = new Vector2(-12f, -2f);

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

            string[] buttons = { "NewGameButton", "ContinueButton", "LoadButton", "SettingsButton", "CreditsButton", "QuitButton" };
            string[] labels = { "NEW GAME", "CONTINUE", "LOAD GAME", "SETTINGS", "CREDITS", "QUIT" };
            ButtonVariant[] variants =
            {
                ButtonVariant.Primary, ButtonVariant.Secondary, ButtonVariant.Secondary,
                ButtonVariant.Secondary, ButtonVariant.Secondary, ButtonVariant.Secondary
            };
            float topY = 40f;
            float step = UiTheme.MenuButtonHeight + UiTheme.ButtonSpacing;
            for (int i = 0; i < buttons.Length; i++)
            {
                MakeButton(ctx, column, buttons[i], labels[i], 24f, variants[i]);
                float y = topY - i * step;
                StretchCenter(column.Find(buttons[i]), -640f, y, UiTheme.MenuButtonWidth, UiTheme.MenuButtonHeight);
            }
            // Continue pasifken ayırt edilebilir ipucu (BUG-09).
            var continueHint = MakeText(ctx, column, "ContinueHintText", "No save yet", 18f,
                TextAlignmentOptions.Center, false, UiTheme.WithAlpha(UiTheme.Cream100, 0.78f));
            StretchCenter(continueHint.transform, -640f,
                topY - (UiTheme.MenuButtonHeight + UiTheme.ButtonSpacing) - 38f, 360f, 24f);

            // Sağ alt: krem bilgi kapsülü (sorumluluk notu + sürüm).
            var infoPill = MakePill(ctx, column, "InfoPill", UiTheme.Cream100);
            var infoRect = infoPill.rectTransform;
            infoRect.anchorMin = new Vector2(1f, 0f);
            infoRect.anchorMax = new Vector2(1f, 0f);
            infoRect.pivot = new Vector2(1f, 0f);
            infoRect.anchoredPosition = new Vector2(-24f, 22f);
            infoRect.sizeDelta = new Vector2(660f, 52f);
            MakeText(ctx, infoPill.transform, "ResponsibilityText", MainMenuController.ResponsibilityNote, 17f,
                TextAlignmentOptions.Left, false, UiTheme.Ink600);
            var noteRect = infoPill.transform.Find("ResponsibilityText").GetComponent<RectTransform>();
            noteRect.anchorMin = new Vector2(0f, 0f);
            noteRect.anchorMax = new Vector2(1f, 1f);
            noteRect.offsetMin = new Vector2(20f, 4f);
            noteRect.offsetMax = new Vector2(-120f, -4f);
            MakeText(ctx, infoPill.transform, "VersionText", "v" + Application.version, 18f,
                TextAlignmentOptions.Right, false, UiTheme.Ink900);
            var versionRect = infoPill.transform.Find("VersionText").GetComponent<RectTransform>();
            versionRect.anchorMin = new Vector2(1f, 0f);
            versionRect.anchorMax = new Vector2(1f, 1f);
            versionRect.pivot = new Vector2(1f, 0.5f);
            versionRect.sizeDelta = new Vector2(100f, 40f);
            versionRect.anchoredPosition = new Vector2(-16f, 0f);

            BuildMenuCreditsPanel(ctx, root);

            var fadeObj = Child(root, "FadeOverlay", typeof(RectTransform), typeof(Image));
            fadeObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            fadeObj.GetComponent<Image>().raycastTarget = false;
            AddRect(fadeObj, root, "FadeOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fadeObj.SetActive(false);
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
            AddModalHeader(ctx, card, "CREDITS", UiTheme.HudCreditIconKey, true);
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
