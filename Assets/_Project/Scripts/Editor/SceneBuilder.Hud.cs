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

        // ------------------------------------------------------------------
        // Panel tanımları (isim sözleşmesi ilgili C# bileşenleriyle bire bir)
        // ------------------------------------------------------------------

        // BUG-14: ust cubuk ana satir + ince satir. Satir 1: esit genislikli
        // yedi kaynak kutusu (Cash/Reputation/Heat/Trust/Last night/
        // Commissioner/Credit).
        // Ince satirda Night/Phase/Location + Tables (asagida kurulur).
        // Satir 2: gece + konum solda, Tables saga dayali. Metinler TopBar'in
        // dogrudan cocuklaridir;
        // HudController'in "TopBar/<Ad>" yolu aynen calismaya devam eder.
        private static void BuildHudPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<HudController>();
            var topBar = StretchTopLeft(root, "TopBar", 0f, HudTotalHeight);
            topBar.gameObject.AddComponent<Image>().color = UiTheme.BarColor;

            // BUG-11/12/R2-04/R3: ana satirda ekran genisligine sigan 7 esit
            // kutucuk (16px kenar, 9px aralik, 262px genislik): Cash,
            // Reputation, Heat, Trust, Satisfaction (Last night),
            // Commissioner, Credit. Ince ikinci satir: Night/Phase/Location
            // + saga dayali Tables dugmesi. Toplam yukseklik HudTotalHeight.
            // UIS: AIH ikon kümesi (game-icons yerine). Trust varsayılanı orta
            // seviye kalkan; düşük/yüksek anahtarları UiTheme'de hazır.
            string[] chipIcons =
            {
                UiTheme.HudCashIconKey, UiTheme.HudReputationIconKey, UiTheme.HudHeatIconKey,
                UiTheme.HudTrustMedIconKey, UiTheme.HudSatisfactionIconKey, UiTheme.HudCommissionerIconKey,
                UiTheme.HudCreditIconKey
            };
            string[] chipNames =
            {
                "CashText", "ReputationText", "HeatText", "TrustText", "SatisfactionText", "CommissionerText", "CreditText"
            };
            string[] chipTexts =
            {
                "$0", "Reputation 20/100", "Heat 0/100", "Trust 50/100", "Satisfaction (last night) 50/100", "Commissioner 20/100", "Credit 50"
            };
            // H-17: ikincil çipler (Commissioner/Credit) ana kaynakların
            // gerisinde, daha küçük puntoyla yarışmaz.
            float[] chipFonts = { 28f, 22f, 22f, 22f, 22f, 18f, 18f };
            const float chipWidth = 262f;
            const float chipGap = 9f;
            for (int i = 0; i < chipNames.Length; i++)
            {
                float x = 16f + i * (chipWidth + chipGap);
                MakeHudChip(ctx, topBar, chipIcons[i], chipNames[i], chipTexts[i], x, 24f, chipWidth, 40f, chipFonts[i]);
            }

            MakeHudIcon(ctx, topBar, "NightIcon", "moon", 16f, 66f, 24f);
            MakeText(ctx, topBar, "NightText", "Night 1 / 60", 20f, TextAlignmentOptions.Left, false);
            PlaceInTopBar(FindTextObj(topBar, "NightText"), 44f, 280f, 66f);
            FindTextObj(topBar, "NightText").GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 28f);
            MakeText(ctx, topBar, "TierText", "Street", 20f, TextAlignmentOptions.Left, false);
            PlaceInTopBar(FindTextObj(topBar, "TierText"), 332f, 1404f, 66f);
            FindTextObj(topBar, "TierText").GetComponent<RectTransform>().sizeDelta = new Vector2(1404f, 28f);

            var miniGameButton = MakeButton(ctx, topBar, "MiniGameButton", "Tables", 18f);
            PlaceHudRect(miniGameButton.gameObject, 1744f, 66f, 160f, 28f);

            var goals = StretchTopLeft(root, "GoalsPanel", HudBottomOffset, 152f, 760f);
            goals.gameObject.AddComponent<Image>().color = UiTheme.BarColor;
            MakeText(ctx, goals, "Goal1Text", "", 24f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(goals.transform.Find("Goal1Text").gameObject, 16f, 4f, 720f, 36f);
            MakeText(ctx, goals, "Goal2Text", "", 24f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(goals.transform.Find("Goal2Text").gameObject, 16f, 44f, 720f, 36f);
            MakeText(ctx, goals, "Goal3Text", "", 24f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(goals.transform.Find("Goal3Text").gameObject, 16f, 84f, 720f, 36f);
            // H-01 ilerleme çubuğu: $500 harita eşiğine dolum (HudController doldurur).
            var goalBarBg = Child(goals, "GoalProgressBarBg", typeof(RectTransform), typeof(Image));
            goalBarBg.GetComponent<Image>().color = UiTheme.BarTrackColor;
            PlaceFixed(goalBarBg, 16f, 126f, 720f, 14f);
            var goalBarFill = Child(goals, "GoalProgressFill", typeof(RectTransform), typeof(Image));
            var goalBarFillImage = goalBarFill.GetComponent<Image>();
            goalBarFillImage.type = Image.Type.Filled;
            goalBarFillImage.fillMethod = Image.FillMethod.Horizontal;
            goalBarFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            goalBarFillImage.color = UiTheme.BarFillColor;
            goalBarFillImage.fillAmount = 0f;
            PlaceFixed(goalBarFill, 16f, 126f, 720f, 14f);

            var speedObj = Child(root, "SpeedControls", typeof(RectTransform));
            var speed = speedObj.GetComponent<RectTransform>();
            speed.anchorMin = new Vector2(1f, 0f);
            speed.anchorMax = new Vector2(1f, 0f);
            speed.pivot = new Vector2(1f, 0f);
            speed.sizeDelta = new Vector2(560f, 64f);
            speed.anchoredPosition = new Vector2(-16f, 16f);
            speedObj.AddComponent<Image>().color = UiTheme.BarColor;

            MakeButton(ctx, speed, "PauseButton", "II", 24f);
            PlaceFixed(speed.transform.Find("PauseButton").gameObject, 36f, 10f, 64f, 44f);
            MakeButton(ctx, speed, "Speed1Button", "1x", 24f);
            PlaceFixed(speed.transform.Find("Speed1Button").gameObject, 104f, 10f, 60f, 44f);
            MakeButton(ctx, speed, "Speed2Button", "2x", 24f);
            PlaceFixed(speed.transform.Find("Speed2Button").gameObject, 168f, 10f, 60f, 44f);
            MakeButton(ctx, speed, "Speed3Button", "3x", 24f);
            PlaceFixed(speed.transform.Find("Speed3Button").gameObject, 232f, 10f, 60f, 44f);
            MakeText(ctx, speed, "SpeedStateText", "", 24f, TextAlignmentOptions.Left, false);
            PlaceFixed(speed.transform.Find("SpeedStateText").gameObject, 300f, 10f, 120f, 44f);
            MakeText(ctx, speed, "TimeLeftText", "", 24f, TextAlignmentOptions.Left, false);
            PlaceFixed(speed.transform.Find("TimeLeftText").gameObject, 424f, 10f, 120f, 44f);
        }

        private static Transform FindTextObj(Transform parent, string name)
        {
            return parent.Find(name);
        }

        // centreY: cubugun ust kenarindan asagi merkez uzakligi.
        private static void PlaceInTopBar(Transform child, float x, float width, float centreY)
        {
            var rect = child.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, -centreY);
            rect.sizeDelta = new Vector2(width, 40f);
        }

        private static void PlaceHudRect(GameObject obj, float x, float centreY, float width, float height)
        {
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, -centreY);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void MakeHudIcon(BuilderContext ctx, Transform topBar, string iconName, string spriteKey,
            float x, float centreY, float size)
        {
            var obj = Child(topBar, iconName, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            Sprite sprite = FindSprite(ctx, spriteKey);
            if (sprite == null)
            {
                // AI ikon bulunamazsa eski game-icons karşılığına düş.
                string legacy = LegacyHudIconKey(spriteKey);
                if (legacy != null) sprite = FindSprite(ctx, legacy);
            }
            if (sprite != null) image.sprite = sprite;
            PlaceHudRect(obj, x, centreY, size, size);
        }

        // AIH ikonu eksikse eski game-icons dosya adı (yedek zinciri).
        private static string LegacyHudIconKey(string spriteKey)
        {
            switch (spriteKey)
            {
                case UiTheme.HudCashIconKey: return "cash";
                case UiTheme.HudReputationIconKey: return "star-medal";
                case UiTheme.HudHeatIconKey: return "flame";
                case UiTheme.HudTrustLowIconKey:
                case UiTheme.HudTrustMedIconKey:
                case UiTheme.HudTrustHighIconKey: return "thumb-up";
                case UiTheme.HudSatisfactionIconKey: return "meeple-group";
                case UiTheme.HudCommissionerIconKey: return "police-badge";
                case UiTheme.HudCreditIconKey: return "credits-currency";
                default: return null;
            }
        }

        // Esit aralıklı kaynak kutucugu: arka plan + ikon (Art/Icons) + deger
        // metni. Metin TopBar cocugu kalir (HudController yolu bozulmaz).
        private static void MakeHudChip(BuilderContext ctx, Transform topBar, string iconSpriteKey, string textName,
            string text, float x, float centreY, float width, float height, float fontSize)
        {
            var chip = Child(topBar, textName + "Chip", typeof(RectTransform), typeof(Image));
            chip.GetComponent<Image>().color = UiTheme.ChipColor;
            PlaceHudRect(chip, x, centreY, width, height);

            MakeHudIcon(ctx, topBar, textName + "Icon", iconSpriteKey, x + 8f, centreY, height - 8f);

            var label = MakeText(ctx, topBar, textName, text, fontSize, TextAlignmentOptions.Left, false);
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            // Esit kutucukta uzun etiketler (Commissioner/Credit) tasmasin:
            // TMP otomatik kucultur, tek satirda kirpar.
            label.fontSizeMax = fontSize;
            label.fontSizeMin = 14f;
            label.enableAutoSizing = true;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            PlaceInTopBar(label.transform, x + 52f, width - 60f, centreY);
            label.rectTransform.sizeDelta = new Vector2(width - 60f, height - 4f);
        }
    }
}
#endif
