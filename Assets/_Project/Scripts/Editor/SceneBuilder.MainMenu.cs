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
    /// House Edge/Build/Rebuild All Scenes). Bilinen kökler (Canvas,
    /// EventSystem, Systems, Main Camera, Global Light 2D) her koşuda
    /// silinip yeniden kurulur; UI prefab'ları Assets/_Project/Prefabs/UI/
    /// altında aynı isimlerle yenilenir. Katalog, fontlar, sprite ve ses
    /// klipleri AssetDatabase yolundan bulunur; bulunamazsa uyarı verilir
    /// ama kurulum çökmeden tamamlanır.
    ///
    /// Canvas: 1920×1080 referans, ScaleWithScreenSize, match 0.5 (D-17).
    /// EventSystem: InputSystemUIInputModule (yeni Input System).
    /// Venue ızgarası: Grid cellSize (1, 0.5) izometrik taban.
    /// </summary>
    public static partial class SceneBuilder
    {

        // UIS ana menu: tam ekran illüstrasyon + hafif karartma, solda logo
        // ve dikey buton sütunu, sağ altta sürüm/sorumluluk, açılış fade'i
        // (MainMenuController) ve kaydırılabilir Credits paneli. Load
        // düğmesi W3 slot panelini arar, yoksa Continue'a düşer (denetleyici).
        private static void BuildMainMenuPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<MainMenuController>();

            // Arka plan illüstrasyonu (paralaks için küçük taşma payı).
            var bgObj = Child(root, "BackgroundImage", typeof(RectTransform), typeof(Image));
            var bgImage = bgObj.GetComponent<Image>();
            Sprite bgSprite = FindSprite(ctx, UiTheme.MenuBackgroundKey);
            if (bgSprite != null) bgImage.sprite = bgSprite;
            else bgImage.color = UiTheme.PanelColor;
            bgImage.preserveAspect = false;
            bgImage.raycastTarget = false;
            AddRect(bgObj, root, "BackgroundImage", Vector2.zero, Vector2.one,
                new Vector2(-60f, -34f), new Vector2(60f, 34f));

            var dimObj = Child(root, "MenuDim", typeof(RectTransform), typeof(Image));
            var dimImage = dimObj.GetComponent<Image>();
            dimImage.color = UiTheme.MenuDimColor;
            dimImage.raycastTarget = false;
            AddRect(dimObj, root, "MenuDim", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Sol sütunu sakinleştiren gölge + altın ayraç çizgisi.
            var shadeObj = Child(root, "LeftShade", typeof(RectTransform), typeof(Image));
            var shadeImage = shadeObj.GetComponent<Image>();
            shadeImage.color = UiTheme.MenuSideShadeColor;
            shadeImage.raycastTarget = false;
            AddRect(shadeObj, root, "LeftShade", new Vector2(0f, 0f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(640f, 0f));

            var dividerObj = Child(root, "LeftDivider", typeof(RectTransform), typeof(Image));
            var dividerImage = dividerObj.GetComponent<Image>();
            Color dividerColor = UiTheme.AccentGold;
            dividerColor.a = 0.45f;
            dividerImage.color = dividerColor;
            dividerImage.raycastTarget = false;
            AddRect(dividerObj, root, "LeftDivider", new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(637f, 0f), new Vector2(640f, 0f));

            // Fade-in grubu: logo + butonlar.
            var columnObj = Child(root, "MenuColumn", typeof(RectTransform));
            AddRect(columnObj, root, "MenuColumn", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            columnObj.AddComponent<CanvasGroup>();
            Transform column = columnObj.transform;

            var logoObj = Child(column, "LogoImage", typeof(RectTransform), typeof(Image));
            var logoImage = logoObj.GetComponent<Image>();
            Sprite logoSprite = FindSprite(ctx, UiTheme.LogoSpriteKey);
            if (logoSprite != null) logoImage.sprite = logoSprite;
            logoImage.preserveAspect = true;
            logoImage.raycastTarget = false;
            StretchCenter(logoObj.transform, -640f, 285f, 780f, 439f);

            // Logo sprite'ı yoksa TMP başlığı aynı noktada yedek durur.
            MakeText(ctx, column, "TitleText", "HOUSE EDGE", UiTheme.TitleLargeFontSize, TextAlignmentOptions.Center, true);
            StretchCenter(column.Find("TitleText"), -640f, 285f, 640f, 110f);
            if (logoSprite != null) column.Find("TitleText").gameObject.SetActive(false);

            string[] buttons = { "NewGameButton", "ContinueButton", "LoadButton", "SettingsButton", "CreditsButton", "QuitButton" };
            string[] labels = { "New Game", "Continue", "Load Game", "Settings", "Credits", "Quit" };
            for (int i = 0; i < buttons.Length; i++)
            {
                MakeButton(ctx, column, buttons[i], labels[i], 26f);
                float y = 95f - i * (UiTheme.MenuButtonHeight + UiTheme.ButtonSpacing);
                StretchCenter(column.Find(buttons[i]), -640f, y, UiTheme.MenuButtonWidth, UiTheme.MenuButtonHeight);
            }

            MakeText(ctx, root, "ResponsibilityText", MainMenuController.ResponsibilityNote, 17f, TextAlignmentOptions.Right, false, UiTheme.DimTextColor);
            PlaceBottomRight(root.transform.Find("ResponsibilityText"), 760f, 28f, -24f, 58f);
            MakeText(ctx, root, "VersionText", "v" + Application.version, 18f, TextAlignmentOptions.Right, false, UiTheme.TextColor);
            PlaceBottomRight(root.transform.Find("VersionText"), 320f, 26f, -24f, 24f);

            BuildMenuCreditsPanel(ctx, root);

            var fadeObj = Child(root, "FadeOverlay", typeof(RectTransform), typeof(Image));
            fadeObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            fadeObj.GetComponent<Image>().raycastTarget = false;
            AddRect(fadeObj, root, "FadeOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fadeObj.SetActive(false);
        }

        private static void PlaceBottomRight(Transform child, float width, float height, float offsetX, float offsetY)
        {
            var rect = child.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(offsetX, offsetY);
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
                new Vector2(-460f, -330f), new Vector2(460f, 330f));

            MakeText(ctx, card, "TitleText", "CREDITS", 40f, TextAlignmentOptions.Center, true);
            StretchTop(card.transform.Find("TitleText"), 16f, 52f);

            var viewportObj = Child(card, "CreditsViewport", typeof(RectTransform), typeof(Image));
            var viewportImage = viewportObj.GetComponent<Image>();
            viewportImage.color = new Color(0.05f, 0.05f, 0.10f, 0.55f);
            viewportObj.AddComponent<RectMask2D>();
            var viewportRect = AddRect(viewportObj, card, "CreditsViewport",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -548f), new Vector2(-24f, -84f));

            var contentObj = Child(viewportObj.transform, "Content", typeof(RectTransform));
            var contentRect = contentObj.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0f, 1f);
            contentRect.offsetMin = new Vector2(0f, -1500f);
            contentRect.offsetMax = new Vector2(0f, 0f);

            string creditsText = ReadCreditsSourceText()
                ?? "House Edge includes third-party assets listed in CREDITS.md.";
            MakeText(ctx, contentObj.transform, "CreditsText", creditsText, 19f, TextAlignmentOptions.TopLeft, false, UiTheme.TextColor);
            var creditsRect = contentObj.transform.Find("CreditsText").GetComponent<RectTransform>();
            creditsRect.anchorMin = Vector2.zero;
            creditsRect.anchorMax = Vector2.one;
            creditsRect.offsetMin = new Vector2(10f, -10f);
            creditsRect.offsetMax = new Vector2(-10f, 10f);

            var scrollRect = viewportObj.AddComponent<ScrollRect>();
            scrollRect.content = contentRect;
            scrollRect.viewport = viewportRect;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 28f;

            MakeButton(ctx, card, "CreditsCloseButton", "Close", 24f);
            PlaceFixed(card.transform.Find("CreditsCloseButton").gameObject, 330f, 572f, 260f, 56f);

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
