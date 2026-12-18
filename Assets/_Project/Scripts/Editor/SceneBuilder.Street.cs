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

        // UX-B (H-03…H-09): tam ekran sokak üstünde 4 tıklanabilir nokta + NPC'ler;
        // ekranı kaplayan menü paneli yok. Noktaya tıklayınca ortalanmış görsel
        // mini masa (StreetMiniTableView) açılır; bahis fiş rayıyla seçilir (H-08),
        // hile zamanlama çubuğu/dizisi masada çizilir (H-04/H-07). Gece paneli sağ
        // altta (UX-A hedef çubuğuyla çakışmaz). STR-* görselleri Art/Generated
        // altında aynı dosya adlarıyla gelir; bulunamazsa Image renksiz kalır.
        private static void BuildStreetPlayPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<StreetPlayPanel>();

            // P11B sokak dolgusu (tabela + prop + decal): nokta/NPC/HUD'nin arkasında,
            // diorama zemini/cepheleriyle aynı düzlemde; tıklama alanlarını büyütmez.
            BuildStreetDecor(ctx, root);

            // --- Oyun noktaları (H-03) ---
            var spotsRoot = Child(root, "SpotsRoot", typeof(RectTransform));
            AddRect(spotsRoot, root, "SpotsRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            spotsRoot.gameObject.AddComponent<StreetSceneController>();
            // BUG-R7-06/11: tüm konumlar StreetLayout'tan gelir (1920x1080, sol-üst
            // orijin). Arka plan tam ekrana kaplandığı için noktalar dioramanın
            // kaldırım/avlu zeminine oturur; etiket, tooltip, balon ve HUD bantları
            // çakışmayacak şekilde ayrılmıştır (test: StreetLayoutTests).
            MakeStreetSpot(ctx, spotsRoot.transform, "HiLoSpot", GameKind.HiLo,
                "chr_staff_dealer_01");
            MakeStreetSpot(ctx, spotsRoot.transform, "CrapsSpot", GameKind.StreetCraps,
                "chr_operator_craps_01", "chr_staff_dealer_02");
            MakeStreetSpot(ctx, spotsRoot.transform, "ShellSpot", GameKind.ShellGame,
                "chr_operator_shell_01", "chr_customer_cheat_01");
            MakeStreetSpot(ctx, spotsRoot.transform, "HighCardSpot", GameKind.HighCard,
                "chr_customer_gambler_01");

            // Kara Necmi rehber NPC'si: ayak çizgisi avlu zemininde (y=690), iki
            // katmanlı temas gölgesi ve ayak hizasına basan sokak plaketiyle.
            MakeStreetContactShadow(ctx, spotsRoot.transform, "NecmiShadowSoft",
                StreetLayout.NecmiShadowRect, StreetLayout.ReferenceWidth, StreetLayout.ReferenceHeight, 0.42f);
            MakeStreetContactShadow(ctx, spotsRoot.transform, "NecmiShadow",
                StreetLayout.NecmiContactRect, StreetLayout.ReferenceWidth, StreetLayout.ReferenceHeight, 0.58f);
            var necmi = Child(spotsRoot.transform, "NecmiNpc", typeof(RectTransform), typeof(Image));
            var necmiImage = necmi.GetComponent<Image>();
            necmiImage.raycastTarget = false;
            Sprite necmiSprite = FindPreferredSprite(ctx, "chr_kara_necmi_fullbody_teasing_a",
                "chr_kara_necmi_portrait_teasing", "chr_kara_necmi_portrait_neutral");
            if (necmiSprite != null) { necmiImage.sprite = necmiSprite; necmiImage.preserveAspect = true; }
            PlaceAbsolute(necmi.transform, StreetLayout.NecmiNpcRect,
                StreetLayout.ReferenceWidth, StreetLayout.ReferenceHeight);

            var necmiPill = MakePill(ctx, spotsRoot.transform, "NecmiLabelPill");
            // HCI18-08: Necmi tıklanabilir bir oyun noktası değil; altın çerçeve/
            // çivi yerine ayrı, daha soluk NPC plaket stili kullanır.
            ApplyStreetNpcPlaqueStyle(necmiPill);
            PlaceAbsolute(necmiPill.transform, StreetLayout.NecmiLabelRect,
                StreetLayout.ReferenceWidth, StreetLayout.ReferenceHeight);
            var necmiLabel = MakeTextRole(ctx, spotsRoot.transform, "NecmiLabel", "Kara Necmi",
                TextRole.BodyL, TextAlignmentOptions.Center, PanelVariant.Navy, StreetLayout.NpcPlaqueTextColor);
            necmiLabel.fontSize = StreetLayout.SpotLabelFontSize;
            necmiLabel.fontStyle = FontStyles.Normal;
            necmiLabel.textWrappingMode = TextWrappingModes.NoWrap;
            necmiLabel.overflowMode = TextOverflowModes.Ellipsis;
            necmiLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            necmiLabel.raycastTarget = false;
            Rect necmiLabelTextRect = StreetLayout.NecmiLabelRect;
            necmiLabelTextRect.x += 8f;
            necmiLabelTextRect.width -= 16f;
            PlaceAbsolute(necmiLabel.transform, necmiLabelTextRect,
                StreetLayout.ReferenceWidth, StreetLayout.ReferenceHeight);

            // R-18: sade ipucu, OBJECTIVES kartının altında tek satırlık krem kapsül
            // (üst HUD kapsülünü/çatı tepesini kapatmaz; BUG-R7-06/10).
            Rect hintLayout = StreetLayout.HintRect;
            var hintPill = MakePill(ctx, root, "HintPill");
            PlaceTopLeftFixed(hintPill.transform, hintLayout.x, hintLayout.y, hintLayout.width, hintLayout.height);
            var hintText = MakeTextRole(ctx, root, "HintText", TutorialController.StreetHintPillText,
                TextRole.BodyL, TextAlignmentOptions.Center, PanelVariant.Cream, UiTheme.Ink900);
            hintText.fontSize = StreetLayout.HintFontSize;
            hintText.fontStyle = FontStyles.Bold;
            hintText.textWrappingMode = TextWrappingModes.NoWrap;
            hintText.overflowMode = TextOverflowModes.Ellipsis;
            hintText.verticalAlignment = VerticalAlignmentOptions.Middle;
            hintText.raycastTarget = false;
            PlaceTopLeftFixed(hintText.transform, hintLayout.x + 12f, hintLayout.y,
                hintLayout.width - 24f, hintLayout.height);

            // --- Gece paneli: sağ alt krem kart (R-03/R-18) ---
            var nightObj = MakePill(ctx, root, "NightPanel").gameObject;
            var nightRect = nightObj.GetComponent<RectTransform>();
            Rect nightLayout = StreetLayout.NightPanelRect;
            nightRect.anchorMin = new Vector2(1f, 0f);
            nightRect.anchorMax = new Vector2(1f, 0f);
            nightRect.pivot = new Vector2(1f, 0f);
            nightRect.anchoredPosition = new Vector2(
                nightLayout.x + nightLayout.width - StreetLayout.ReferenceWidth,
                StreetLayout.ReferenceHeight - (nightLayout.y + nightLayout.height));
            nightRect.sizeDelta = new Vector2(nightLayout.width, nightLayout.height);
            var nightText = MakeTextRole(ctx, nightObj.transform, "NightText", "", TextRole.BodyL,
                TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink900);
            nightText.fontSize = 22f;
            nightText.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(nightText.transform, 18f, 12f, 324f, 32f);
            var nightCash = MakeText(ctx, nightObj.transform, "NightCashText", "", 18f, TextAlignmentOptions.Left,
                false, UiTheme.Ink600);
            ApplyFont(nightCash, ctx.BodySemiBoldFont ?? ctx.BodyFont);
            nightCash.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(nightCash.transform, 18f, 46f, 324f, 28f);
            var endNight = MakeButton(ctx, nightObj.transform, "EndNightButton", "END NIGHT", 22f, ButtonVariant.Primary);
            var endNightImage = endNight.GetComponent<Image>();
            if (endNightImage != null) endNightImage.pixelsPerUnitMultiplier = 1.8f;
            PlaceTopLeft(endNight.transform, 18f, 78f, 324f, 40f);

            // --- Mini masa (ortalanmış modal) ---
            var tableRootObj = Child(root, "MiniTableRoot", typeof(RectTransform));
            AddRect(tableRootObj, root, "MiniTableRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dimObj = Child(tableRootObj.transform, "DimImage", typeof(RectTransform), typeof(Image));
            dimObj.GetComponent<Image>().color = ModalDimColor;
            AddRect(dimObj, tableRootObj.transform, "DimImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var tablePanel = PanelRoot(ctx, tableRootObj.transform, "TablePanel", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-590f, -400f), new Vector2(590f, 400f), PanelVariant.Navy);
            var tableView = tablePanel.gameObject.AddComponent<StreetMiniTableView>();

            // BUG-R7-04 / VP7-06: başlık şeridi 9-slice altın çerçevenin (36 px) altında;
            // altın üst çizgi "Hi-Lo case" glyph'lerinin üstünden geçmez.
            var streetTitle = MakeTextRole(ctx, tablePanel, "TitleText", "STREET GAME", TextRole.H1,
                TextAlignmentOptions.Center, PanelVariant.Navy, UiTheme.Light100);
            streetTitle.fontSize = 30f;
            streetTitle.characterSpacing = 3f;
            streetTitle.verticalAlignment = VerticalAlignmentOptions.Middle;
            StretchTop(streetTitle.transform, StreetLayout.TableTitleTop, StreetLayout.TableTitleHeight);
            MakeButton(ctx, tablePanel, "CloseButton", "X", 22f, ButtonVariant.Secondary);
            PlaceFixed(tablePanel.transform.Find("CloseButton").gameObject, 1104f, 22f, 56f, 48f);
            MakeText(ctx, tablePanel, "InfoText", "", StreetMiniTableLayout.InfoFontSize, TextAlignmentOptions.Center, false, UiTheme.Light100);
            StretchTop(tablePanel.transform.Find("InfoText"), StreetLayout.TableInfoTop, StreetLayout.TableInfoHeight);

            var visualRoot = Child(tablePanel, "VisualRoot", typeof(RectTransform));
            PlaceFixed(visualRoot, 40f, 106f, 1100f, 292f);
            BuildStreetVisuals(ctx, visualRoot.transform);

            MakeText(ctx, tablePanel, "ResultText", "", 24f, TextAlignmentOptions.TopLeft, false, UiTheme.ModalSuccess);
            ApplyFont(tablePanel.transform.Find("ResultText").GetComponent<TextMeshProUGUI>(), ctx.BodyBoldFont ?? ctx.BodyFont);
            PlaceSectionText(tablePanel.transform.Find("ResultText"), 40f, 406f, 1100f, 38f);

            // Bahis rayı (H-08): fişler + ince adım, tavan gösterimi; sayı kutusu yok.
            MakeButton(ctx, tablePanel, "BetMinusButton", "-", 24f, ButtonVariant.Secondary);
            PlaceFixed(tablePanel.transform.Find("BetMinusButton").gameObject, 40f, 452f, 56f, 56f);
            var betText = MakeText(ctx, tablePanel, "BetText", "Bet $10", 24f, TextAlignmentOptions.Center, false, UiTheme.Light100);
            ApplyFont(betText, ctx.BodyBoldFont ?? ctx.BodyFont);
            betText.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceFixed(betText.gameObject, 104f, 452f, 180f, 56f);
            MakeButton(ctx, tablePanel, "BetPlusButton", "+", 24f, ButtonVariant.Secondary);
            PlaceFixed(tablePanel.transform.Find("BetPlusButton").gameObject, 292f, 452f, 56f, 56f);
            string[] chipNames = { "Chip10Button", "Chip25Button", "Chip50Button", "Chip100Button", "Chip500Button" };
            string[] chipLabels = { "$10", "$25", "$50", "$100", "$500" };
            string[] chipSprites = { "chip_stack_10_a", "chip_stack_25_a", "chip_stack_50_a", "chip_stack_100_a", "chip_stack_500_a" };
            for (int i = 0; i < chipNames.Length; i++)
            {
                Button chipButton = MakeButton(ctx, tablePanel, chipNames[i], chipLabels[i], 16f, ButtonVariant.Secondary);
                Transform chipBtn = chipButton.transform;
                UiLayoutRect chipRect = StreetMiniTableLayout.ChipRect(i);
                PlaceFixed(chipButton.gameObject, chipRect.X, chipRect.Y, chipRect.Width, chipRect.Height);

                // FIX-13 / BUG-R9-03: chip_stack_10_a henüz P7/P8 teslimi değil (9 KB opak
                // placeholder, STR-008). Placeholder/missing iken beyaz oval yerine renkli
                // geçici fiş (mavi #4A6FA5 gövde + beyaz kenar blokları) kurulur; gerçek
                // dosya aynı adla gelip Rebuild All Scenes çalışınca birincil sprite otomatik döner.
                // GAMEART-1: çalışma anında tüm fişler tema sprite'larıyla (yuvarlak kumar
                // fişi 56×56 + değer + altın seçim halkası) yeniden çizilir; burada yalnız
                // eski prefab uyumluluğu için yedek ikon kurulur.
                Sprite chipSprite = FindSprite(ctx, chipSprites[i]);
                bool primaryPlaceholder = chipSprite != null && IsPlaceholderFile(chipSprite);
                bool useFallback = StreetMiniTableView.UseChipFallback(chipSprite != null, primaryPlaceholder);
                bool hasIcon = false;
                if (!useFallback && i < 4)
                {
                    // Cip sprite'i dugme Image'ina degil kucuk cocuk ikona koy:
                    // acik zeminli sprite dugmeyi tamamen kaplarsa yapistirilmis
                    // kart gorunumu olusur (QA r7 kapisi (a)). Ikon solda, deger
                    // etiketi sagda koyu murekkeple okunur kalir.
                    var chipObj = Child(chipBtn, "ChipImage", typeof(RectTransform), typeof(Image));
                    var chipImage = chipObj.GetComponent<Image>();
                    chipImage.sprite = chipSprite;
                    chipImage.preserveAspect = true;
                    chipImage.raycastTarget = false;
                    StretchCenter(chipObj.transform, StreetMiniTableLayout.ChipIconOffsetX, 0f,
                        StreetMiniTableLayout.ChipIconSize, StreetMiniTableLayout.ChipIconSize);
                    chipObj.transform.SetSiblingIndex(0);
                    hasIcon = true;
                }
                else if (i == 0)
                {
                    BuildStreetChipFallback(ctx, chipBtn);
                    hasIcon = true;
                }

                Transform labelTransform = chipBtn.Find("Label");
                TextMeshProUGUI chipLabel = labelTransform != null
                    ? labelTransform.GetComponent<TextMeshProUGUI>() : null;
                if (chipLabel != null)
                {
                    chipLabel.fontSize = StreetMiniTableLayout.ChipLabelFontSize;
                    chipLabel.fontSizeMin = 16f;
                    chipLabel.color = UiTheme.Ink900;
                    var labelRect = chipLabel.rectTransform;
                    labelRect.anchorMin = Vector2.zero;
                    labelRect.anchorMax = Vector2.one;
                    labelRect.offsetMin = new Vector2(hasIcon ? 42f : 4f, 2f);
                    labelRect.offsetMax = new Vector2(-4f, -2f);
                }
            }
            MakeButton(ctx, tablePanel, "StartHandButton", "START HAND", 24f, ButtonVariant.Success);
            PlaceFixed(tablePanel.transform.Find("StartHandButton").gameObject, 830f, 452f, 310f, 56f);

            MakeText(ctx, tablePanel, "MaxBetText", "", 20f, TextAlignmentOptions.Left, false, UiTheme.ModalMuted);
            PlaceFixed(tablePanel.transform.Find("MaxBetText").gameObject, 40f, 516f, 760f, 36f);
            MakeButton(ctx, tablePanel, "CheatButton", "CHEAT (KEYBOARD)", 22f, ButtonVariant.Danger);
            PlaceFixed(tablePanel.transform.Find("CheatButton").gameObject, 830f, 516f, 310f, 56f);
            MakeText(ctx, tablePanel, "CheatHintText", "", 20f, TextAlignmentOptions.Left, false, UiTheme.ModalMuted);
            PlaceFixed(tablePanel.transform.Find("CheatHintText").gameObject, 40f, 556f, 1100f, 34f);

            AddVerticalList(tablePanel, "ActionsRoot", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -724f), new Vector2(1140f, -598f));

            BuildStreetTimingBar(ctx, tablePanel);
            var reflexObj = Child(tablePanel, "ReflexViewRoot", typeof(RectTransform));
            PlaceFixed(reflexObj, 40f, 730f, 1100f, 40f);
            reflexObj.AddComponent<KeyboardReflexInputAdapter>();
            reflexObj.AddComponent<ReflexKeyboardView>();

            FillStreetTableSprites(ctx, tableView);
            tableRootObj.gameObject.SetActive(false);

            // --- Yakalanma kartı (D-20: siyah bantlı, şiddetsiz/mizahi) ---
            var caught = Child(root, "CaughtPanel", typeof(RectTransform));
            AddRect(caught, root, "CaughtPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeBand(caught.transform, "TopBand", true);
            MakeBand(caught.transform, "BottomBand", false);
            var caughtCard = PanelRoot(ctx, caught.transform, "CaughtCard", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-330f, -235f), new Vector2(330f, 195f), PanelVariant.Navy);
            var portraitObj = Child(caughtCard, "CaughtPortrait", typeof(RectTransform), typeof(Image));
            var portraitImage = portraitObj.GetComponent<Image>();
            portraitImage.raycastTarget = false;
            Sprite necmiPortrait = FindSprite(ctx, "chr_kara_necmi_portrait_serious", "chr_kara_necmi_portrait_teasing");
            if (necmiPortrait != null) { portraitImage.sprite = necmiPortrait; portraitImage.preserveAspect = true; }
            StretchCenter(portraitObj.transform, -205f, 45f, 210f, 260f);
            var caughtTitle = MakeTextRole(ctx, caughtCard, "CaughtTitle", "CAUGHT!", TextRole.H1,
                TextAlignmentOptions.Left, PanelVariant.Navy, UiTheme.ModalDanger);
            caughtTitle.fontSize = 46f;
            PlaceFixed(caughtTitle.gameObject, 120f, 24f, 380f, 64f);
            MakeText(ctx, caughtCard, "CaughtText",
                "The operator folds your cards, keeps the stake for the trouble,\nand points at the door.\nNo hard feelings — walk it off.\nThis corner is closed tonight.",
                20f, TextAlignmentOptions.TopLeft, false, UiTheme.ModalText);
            PlaceFixed(caughtCard.transform.Find("CaughtText").gameObject, 120f, 96f, 380f, 200f);
            MakeButton(ctx, caughtCard, "CaughtContinueButton", "WALK IT OFF", 24f, ButtonVariant.Primary);
            PlaceFixed(caughtCard.transform.Find("CaughtContinueButton").gameObject, 140f, 330f, 380f, 56f);
            caught.SetActive(false);
        }

        // FIX-13 / BUG-R9-03: chip_stack_10_a placeholder'i için UI-uyumlu geçici fiş.
        // 36×36 mavi disk (#4A6FA5) + 8 beyaz kenar bloğu; buton etiketi ($10) sağda
        // koyu mürekkeple kalır. Gerçek sprite gelince bu düğüm hiç kurulmaz.
        private static void BuildStreetChipFallback(BuilderContext ctx, Transform chipButton)
        {
            var fallback = Child(chipButton, "ChipFallback", typeof(RectTransform));
            StretchCenter(fallback.transform, StreetMiniTableLayout.ChipIconOffsetX, 0f,
                StreetMiniTableLayout.ChipIconSize, StreetMiniTableLayout.ChipIconSize);
            fallback.transform.SetSiblingIndex(0);

            var discObj = Child(fallback.transform, "Disc", typeof(RectTransform), typeof(Image));
            var disc = discObj.GetComponent<Image>();
            Sprite discSprite = FindSprite(ctx, "ui_rp3_chip_a");
            if (discSprite != null)
            {
                disc.sprite = discSprite;
                disc.preserveAspect = true;
            }
            disc.color = StreetMiniTableView.ChipFallbackBodyColor;
            disc.raycastTarget = false;
            StretchCenter(discObj.transform, 0f, 0f,
                StreetMiniTableLayout.ChipIconSize, StreetMiniTableLayout.ChipIconSize);

            float[] angles = { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f };
            for (int k = 0; k < angles.Length; k++)
            {
                float rad = angles[k] * Mathf.Deg2Rad;
                var blockObj = Child(fallback.transform, "EdgeBlock" + k, typeof(RectTransform), typeof(Image));
                var blockImage = blockObj.GetComponent<Image>();
                blockImage.color = StreetMiniTableView.ChipFallbackEdgeColor;
                blockImage.raycastTarget = false;
                var blockRect = blockObj.GetComponent<RectTransform>();
                blockRect.anchorMin = new Vector2(0.5f, 0.5f);
                blockRect.anchorMax = new Vector2(0.5f, 0.5f);
                blockRect.pivot = new Vector2(0.5f, 0.5f);
                blockRect.sizeDelta = new Vector2(7f, 9f);
                blockRect.anchoredPosition = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * 12.6f;
                blockRect.localRotation = Quaternion.Euler(0f, 0f, angles[k]);
            }
        }

        private static void BuildStreetDecor(BuilderContext ctx, Transform root)
        {
            var decorRoot = Child(root, "StreetDecorRoot", typeof(RectTransform));
            AddRect(decorRoot, root, "StreetDecorRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            decorRoot.transform.SetAsFirstSibling();
            StreetDecorEntry[] entries = StreetDecorLayout.Entries;
            for (int i = 0; i < entries.Length; i++)
            {
                StreetDecorEntry entry = entries[i];
                var decorObj = Child(decorRoot.transform, entry.SpriteKey, typeof(RectTransform), typeof(Image));
                var image = decorObj.GetComponent<Image>();
                image.raycastTarget = false;
                image.color = entry.Tint;
                image.preserveAspect = false;
                Sprite sprite = FindSprite(ctx, entry.SpriteKey);
                if (sprite != null) image.sprite = sprite;
                else Debug.LogWarning("[SceneBuilder] Sokak dekor sprite'ı bulunamadı: " + entry.SpriteKey);
                PlaceAbsolute(decorObj.transform, entry.Rect,
                    StreetLayout.ReferenceWidth, StreetLayout.ReferenceHeight);
            }
        }

        private static void MakeStreetSpot(BuilderContext ctx, Transform parent, string name, GameKind kind,
            string npcSpriteName, string npcFallbackSpriteName = null)
        {
            StreetSpotLayout layout = StreetLayout.For(kind);
            Rect clickRect = layout.ClickRect;
            string label = StreetSceneController.GetDisplayName(kind);
            var spotObj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button));
            var spotRect = spotObj.GetComponent<RectTransform>();
            spotRect.anchorMin = new Vector2(0.5f, 0.5f);
            spotRect.anchorMax = new Vector2(0.5f, 0.5f);
            spotRect.pivot = new Vector2(0.5f, 0.5f);
            spotRect.anchoredPosition = new Vector2(
                clickRect.x + clickRect.width * 0.5f - StreetLayout.ReferenceWidth * 0.5f,
                StreetLayout.ReferenceHeight * 0.5f - (clickRect.y + clickRect.height * 0.5f));
            spotRect.sizeDelta = new Vector2(clickRect.width, clickRect.height);
            var spotImage = spotObj.GetComponent<Image>();
            spotImage.color = new Color(1f, 1f, 1f, 0f);
            spotImage.raycastTarget = true;
            var spotView = spotObj.AddComponent<StreetSpotView>();
            spotView.SpotKind = kind;

            // İki katmanlı temas gölgesi: geniş yumuşak ortam gölgesi + taban
            // altında dar/koyu temas çekirdeği. Tüm gölgeler prop ve karakterden
            // önce çizilir; prop/NPC zemine oturur (BUG-R7-11).
            MakeStreetContactShadowInRoot(ctx, spotObj.transform, "PropShadowSoft",
                layout.PropShadowRect, clickRect, 0.38f);
            MakeStreetContactShadowInRoot(ctx, spotObj.transform, "PropShadow",
                layout.PropContactRect, clickRect, 0.55f);
            MakeStreetContactShadowInRoot(ctx, spotObj.transform, "NpcShadowSoft",
                layout.NpcShadowRect, clickRect, 0.42f);
            MakeStreetContactShadowInRoot(ctx, spotObj.transform, "NpcShadow",
                layout.NpcContactRect, clickRect, 0.58f);

            var propObj = Child(spotObj.transform, "PropImage", typeof(RectTransform), typeof(Image));
            var propImage = propObj.GetComponent<Image>();
            propImage.raycastTarget = false;
            Sprite propSprite = FindSprite(ctx, layout.PropSpriteKey);
            if (propSprite != null) { propImage.sprite = propSprite; propImage.preserveAspect = true; }
            PlaceAbsInRoot(propObj.transform, layout.PropRect, clickRect);

            var npcObj = Child(spotObj.transform, "NpcImage", typeof(RectTransform), typeof(Image));
            var npcImage = npcObj.GetComponent<Image>();
            npcImage.raycastTarget = false;
            Sprite npcSprite = npcFallbackSpriteName != null
                ? FindPreferredSprite(ctx, npcSpriteName, npcFallbackSpriteName)
                : FindSprite(ctx, npcSpriteName);
            if (npcSprite != null) { npcImage.sprite = npcSprite; npcImage.preserveAspect = true; }
            PlaceAbsInRoot(npcObj.transform, layout.NpcRect, clickRect);

            // Görsel düzeltme: havada asılı krem UI çipi yerine zemine bağlanan
            // lacivert-altın sokak plaketi (üstünde prop tabanına uzanan küçük çivi).
            // Genişlikler metne göre StreetLayout'ta ölçülmüştür.
            var namePill = MakePill(ctx, spotObj.transform, "NamePill");
            ApplyStreetPlaqueStyle(namePill, true);
            PlaceAbsInRoot(namePill.transform, layout.LabelRect, clickRect);
            var nameText = MakeTextRole(ctx, spotObj.transform, "NameText", label, TextRole.BodyL,
                TextAlignmentOptions.Center, PanelVariant.Navy, StreetLayout.PlaqueTextColor);
            nameText.fontSize = StreetLayout.SpotLabelFontSize;
            nameText.fontStyle = FontStyles.Bold;
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            nameText.overflowMode = TextOverflowModes.Overflow;
            nameText.verticalAlignment = VerticalAlignmentOptions.Middle;
            nameText.raycastTarget = false;
            Rect labelTextRect = layout.LabelRect;
            labelTextRect.x += 8f;
            labelTextRect.width -= 16f;
            PlaceAbsInRoot(nameText.transform, labelTextRect, clickRect);

            // VP8-26/37 + MR-13: hover/seçimde etiketin hemen üstünde kompakt altın
            // "PLAY" balonu (84×28, 16 px Bold koyu mürekkep) + küçük altın kuyruk.
            // Varsayılan gizli; StreetSpotView hover'da açar, kapanışta gizler.
            var playBalloon = MakePill(ctx, spotObj.transform, "PlayBalloon");
            var playBalloonImage = playBalloon.GetComponent<Image>();
            playBalloonImage.color = UiTheme.Gold400;
            playBalloonImage.raycastTarget = false;
            var playOutline = playBalloon.gameObject.AddComponent<Outline>();
            playOutline.effectDistance = new Vector2(1.5f, -1.5f);
            playOutline.effectColor = new Color(UiTheme.Ink900.r, UiTheme.Ink900.g, UiTheme.Ink900.b, 0.45f);
            PlaceAbsInRoot(playBalloon.transform, layout.PlayBalloonRect, clickRect);

            var tailObj = Child(playBalloon.transform, "Tail", typeof(RectTransform), typeof(Image));
            var tailImage = tailObj.GetComponent<Image>();
            tailImage.color = UiTheme.Gold400;
            tailImage.raycastTarget = false;
            var tailRect = tailObj.GetComponent<RectTransform>();
            tailRect.anchorMin = new Vector2(0.5f, 0f);
            tailRect.anchorMax = new Vector2(0.5f, 0f);
            tailRect.pivot = new Vector2(0.5f, 0.5f);
            tailRect.anchoredPosition = new Vector2(0f, -3f);
            tailRect.sizeDelta = new Vector2(10f, 10f);
            tailRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var playText = MakeTextRole(ctx, playBalloon.transform, "PlayBalloonText", "PLAY",
                TextRole.BodyL, TextAlignmentOptions.Center, PanelVariant.Navy, UiTheme.Ink900);
            playText.fontSize = StreetLayout.PlayBalloonFontSize;
            playText.fontStyle = FontStyles.Bold;
            playText.characterSpacing = 1.5f;
            playText.textWrappingMode = TextWrappingModes.NoWrap;
            playText.overflowMode = TextOverflowModes.Overflow;
            playText.verticalAlignment = VerticalAlignmentOptions.Middle;
            playText.raycastTarget = false;
            var playTextRect = playText.rectTransform;
            playTextRect.anchorMin = Vector2.zero;
            playTextRect.anchorMax = Vector2.one;
            playTextRect.offsetMin = new Vector2(6f, 3f);
            playTextRect.offsetMax = new Vector2(-6f, -3f);
            playBalloon.gameObject.SetActive(false);

            var dimObj = Child(spotObj.transform, "DimImage", typeof(RectTransform), typeof(Image));
            dimObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            dimObj.GetComponent<Image>().raycastTarget = false;
            PlaceAbsInRoot(dimObj.transform, layout.PropRect, clickRect);
            dimObj.SetActive(false);

            var bandObj = Child(spotObj.transform, "ClosedBand", typeof(RectTransform), typeof(Image));
            bandObj.GetComponent<Image>().color = new Color(0.55f, 0.12f, 0.10f, 0.95f);
            bandObj.GetComponent<Image>().raycastTarget = false;
            Rect bandRect = new Rect(layout.PropVisibleRect.center.x - 110f,
                layout.PropVisibleRect.center.y - 24f, 220f, 48f);
            PlaceAbsInRoot(bandObj.transform, bandRect, clickRect);
            var closedText = MakeText(ctx, bandObj.transform, "ClosedText", "Closed tonight", 22f, TextAlignmentOptions.Center, true, UiTheme.Cream100);
            ApplyFont(closedText, ctx.BodyBoldFont ?? ctx.BodyFont);
            var closedTextRect = closedText.rectTransform;
            closedTextRect.anchorMin = Vector2.zero;
            closedTextRect.anchorMax = Vector2.one;
            closedTextRect.offsetMin = new Vector2(8f, 4f);
            closedTextRect.offsetMax = new Vector2(-8f, -4f);
            closedText.verticalAlignment = VerticalAlignmentOptions.Middle;
            closedText.raycastTarget = false;
            bandObj.SetActive(false);

            // VP7-10: 360×132 lacivert-altın tooltip kartı (22 px altın başlık +
            // 18 px üç satır), spot kümesinin üstünde/yanında güvenli alanda.
            var tipPanel = PanelRoot(ctx, spotObj.transform, "TooltipPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, PanelVariant.Navy);
            var tipImage = tipPanel.GetComponent<Image>();
            tipImage.raycastTarget = false;
            // 9-slice lacivert-altın çerçeve 360×132 kartta ince (≈2 px) kalsın:
            // 36 px kaynak kenarlık 2x küçültülür, metin altın çizgiye binmez.
            tipImage.pixelsPerUnitMultiplier = 2f;
            PlaceAbsInRoot(tipPanel, layout.TooltipRect, clickRect);
            // Alt kenar ortasında karta bağlı küçük altın-uçlu kuyruk: ipucu
            // kartı sahnede ilgili noktayı gösteren bir tabela gibi okunur.
            var tipTail = Child(tipPanel, "TooltipTail", typeof(RectTransform), typeof(Image));
            var tipTailImage = tipTail.GetComponent<Image>();
            tipTailImage.color = StreetLayout.PlaqueFillColor;
            tipTailImage.raycastTarget = false;
            var tipTailOutline = tipTail.AddComponent<Outline>();
            tipTailOutline.effectDistance = new Vector2(1f, -1f);
            tipTailOutline.effectColor = StreetLayout.PlaqueBorderColor;
            var tipTailRect = tipTail.GetComponent<RectTransform>();
            tipTailRect.anchorMin = new Vector2(0.5f, 0f);
            tipTailRect.anchorMax = new Vector2(0.5f, 0f);
            tipTailRect.pivot = new Vector2(0.5f, 0.5f);
            tipTailRect.sizeDelta = new Vector2(14f, 14f);
            tipTailRect.anchoredPosition = new Vector2(0f, 0f);
            tipTailRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tipTail.transform.SetAsFirstSibling();
            var tipText = MakeTextRole(ctx, tipPanel, "TooltipText", "", TextRole.BodyL,
                TextAlignmentOptions.TopLeft, PanelVariant.Navy, UiTheme.Light100);
            tipText.fontSize = 18f;
            tipText.characterSpacing = 0f;
            tipText.richText = true;
            tipText.raycastTarget = false;
            tipText.textWrappingMode = TextWrappingModes.NoWrap;
            tipText.overflowMode = TextOverflowModes.Overflow;
            tipText.lineSpacing = 2f;
            var tipTextRect = tipText.rectTransform;
            tipTextRect.anchorMin = Vector2.zero;
            tipTextRect.anchorMax = Vector2.one;
            tipTextRect.offsetMin = new Vector2(18f, 14f);
            tipTextRect.offsetMax = new Vector2(-18f, -14f);
            tipPanel.gameObject.SetActive(false);
        }

        private static void PlaceTopLeftFixed(Transform child, float x, float y, float width, float height)
        {
            var rect = child.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void PlaceAbsolute(Transform child, Rect absRect, float canvasWidth, float canvasHeight)
        {
            StretchCenter(child,
                absRect.x + absRect.width * 0.5f - canvasWidth * 0.5f,
                canvasHeight * 0.5f - (absRect.y + absRect.height * 0.5f),
                absRect.width, absRect.height);
        }

        private static void PlaceAbsInRoot(Transform child, Rect absRect, Rect rootRect)
        {
            float cx = absRect.x + absRect.width * 0.5f;
            float cy = absRect.y + absRect.height * 0.5f;
            float rcx = rootRect.x + rootRect.width * 0.5f;
            float rcy = rootRect.y + rootRect.height * 0.5f;
            StretchCenter(child, cx - rcx, rcy - cy, absRect.width, absRect.height);
        }

        private static void MakeStreetContactShadowInRoot(BuilderContext ctx, Transform parent, string name,
            Rect absRect, Rect rootRect, float alpha)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            ApplyStreetShadowStyle(ctx, obj.GetComponent<Image>(), alpha);
            PlaceAbsInRoot(obj.transform, absRect, rootRect);
        }

        private static void MakeStreetContactShadow(BuilderContext ctx, Transform parent, string name,
            Rect absRect, float canvasWidth, float canvasHeight, float alpha)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            ApplyStreetShadowStyle(ctx, obj.GetComponent<Image>(), alpha);
            PlaceAbsolute(obj.transform, absRect, canvasWidth, canvasHeight);
        }

        private static void ApplyStreetShadowStyle(BuilderContext ctx, Image image, float alpha)
        {
            if (image == null) return;
            Sprite shadowSprite = FindSprite(ctx, "ui_glow_radial_a");
            if (shadowSprite != null) image.sprite = shadowSprite;
            image.color = new Color(0f, 0f, 0f, alpha);
            image.raycastTarget = false;
        }

        /// <summary>
        /// Sokak ad plaketi: lacivert dolgu + altın ince çerçeve; istenirse üst
        /// kenar ortasına prop tabanına uzanan küçük krem/lacivert çivi ekler.
        /// </summary>
        /// <summary>
        /// HCI18-08: tıklanamayan NPC plaketi (soğuk çelik dolgu + soluk ince
        /// çerçeve, altın yok, çivi yok) — oyun noktası plaketlerinden ayrılır.
        /// </summary>
        private static void ApplyStreetNpcPlaqueStyle(Image pill)
        {
            if (pill == null) return;
            pill.color = StreetLayout.NpcPlaqueFillColor;
            var outline = pill.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1f, -1f);
            outline.effectColor = StreetLayout.NpcPlaqueBorderColor;
        }

        private static void ApplyStreetPlaqueStyle(Image pill, bool withPin)
        {
            if (pill == null) return;
            pill.color = StreetLayout.PlaqueFillColor;
            var outline = pill.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.effectColor = StreetLayout.PlaqueBorderColor;
            if (!withPin) return;
            var pinObj = Child(pill.transform, "Pin", typeof(RectTransform), typeof(Image));
            var pin = pinObj.GetComponent<Image>();
            pin.color = StreetLayout.PlaqueFillColor;
            pin.raycastTarget = false;
            var pinOutline = pinObj.AddComponent<Outline>();
            pinOutline.effectDistance = new Vector2(1f, -1f);
            pinOutline.effectColor = StreetLayout.PlaqueBorderColor;
            var pinRect = pin.rectTransform;
            pinRect.anchorMin = new Vector2(0.5f, 1f);
            pinRect.anchorMax = new Vector2(0.5f, 1f);
            pinRect.pivot = new Vector2(0.5f, 0.5f);
            pinRect.sizeDelta = new Vector2(StreetLayout.LabelPinSize, StreetLayout.LabelPinSize);
            pinRect.anchoredPosition = new Vector2(0f, 0f);
            pinRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            pinObj.transform.SetAsFirstSibling();
        }

        private static void BuildStreetVisuals(BuilderContext ctx, Transform visualRoot)
        {
            Sprite cardBack = FindSprite(ctx, "card_back_ai_a", "card_back");

            // Hi-Lo: açık kart + sıradaki kartın arkası (H-09).
            var hiloObj = Child(visualRoot, "HiLoVisual", typeof(RectTransform));
            AddRect(hiloObj, visualRoot, "HiLoVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeStreetCardImage(hiloObj.transform, "OpenCardImage", cardBack, -230f, 12f);
            MakeStreetCardImage(hiloObj.transform, "NextCardImage", cardBack, 230f, 12f);
            var potText = MakeText(ctx, hiloObj.transform, "PotText", "", 26f, TextAlignmentOptions.Center, false, UiTheme.Gold400);
            ApplyFont(potText, ctx.BodyBoldFont ?? ctx.BodyFont);
            StretchCenter(potText.transform, 0f, 128f, 840f, 40f);
            MakeText(ctx, hiloObj.transform, "OpenCardLabel", "", 22f, TextAlignmentOptions.Center, false, UiTheme.ModalMuted);
            StretchCenter(hiloObj.transform.Find("OpenCardLabel"), -230f, -118f, 320f, 36f);
            MakeText(ctx, hiloObj.transform, "NextCardLabel", "", 22f, TextAlignmentOptions.Center, false, UiTheme.ModalMuted);
            StretchCenter(hiloObj.transform.Find("NextCardLabel"), 230f, -118f, 320f, 36f);

            // Barbut: iki zar + tahmin seçimi (H-06).
            var crapsObj = Child(visualRoot, "CrapsVisual", typeof(RectTransform));
            AddRect(crapsObj, visualRoot, "CrapsVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeStreetDiceImage(crapsObj.transform, "Dice1Image", -MiniTableTheme.DieSpacing, MiniTableTheme.DieCenterY);
            MakeStreetDiceImage(crapsObj.transform, "Dice2Image", MiniTableTheme.DieSpacing, MiniTableTheme.DieCenterY);
            var diceSum = MakeText(ctx, crapsObj.transform, "DiceSumText", "", 26f, TextAlignmentOptions.Center, false, UiTheme.Light100);
            ApplyFont(diceSum, ctx.BodyBoldFont ?? ctx.BodyFont);
            StretchCenter(diceSum.transform, 0f, -48f, 840f, 42f);
            MakeButton(ctx, crapsObj.transform, "UnderButton", StreetMiniTableView.CrapsUnderLabel, 24f, ButtonVariant.Secondary);
            StretchCenter(crapsObj.transform.Find("UnderButton"), -175f, -112f, 320f, 60f);
            MakeButton(ctx, crapsObj.transform, "OverButton", StreetMiniTableView.CrapsOverLabel, 24f, ButtonVariant.Secondary);
            StretchCenter(crapsObj.transform.Find("OverButton"), 175f, -112f, 320f, 60f);

            // Üç kâğıt: üç kupa (H-07). FIX-13: üstte tek satırlık "Pick a cup to lift."
            // ipucu (çuha üstünde, kupaların 19 px üstünde); kupalar aşağı alındı ki
            // karıştırma (lift 18 px) sırasında bile ipucu/etiket spriteların üstüne binmesin.
            var shellObj = Child(visualRoot, "ShellVisual", typeof(RectTransform));
            AddRect(shellObj, visualRoot, "ShellVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var shellPrompt = MakeTextRole(ctx, shellObj.transform, "ShellPromptText",
                StreetMiniTableView.ShellIdlePrompt,
                TextRole.BodyL, TextAlignmentOptions.Center, PanelVariant.Navy, UiTheme.Light100);
            shellPrompt.fontSize = StreetMiniTableLayout.ShellPromptFontSize;
            shellPrompt.fontStyle = FontStyles.Bold;
            shellPrompt.textWrappingMode = TextWrappingModes.NoWrap;
            shellPrompt.overflowMode = TextOverflowModes.Overflow;
            shellPrompt.verticalAlignment = VerticalAlignmentOptions.Middle;
            shellPrompt.raycastTarget = false;
            StretchCenter(shellPrompt.transform, 0f, 132f, 560f, 30f);
            // GAMEART-1: P8 gerçek kupa teslimi gelene kadar kendi şık kupa sprite'ımız
            // (ui_tbl_shell_cup_a); gerçek kupa (>64 KB, eski boya kovası olmayan dosya)
            // gelince itm_shell_cup_a otomatik tercih edilir.
            Sprite primaryCup = FindSprite(ctx, "itm_shell_cup_a");
            Sprite cupSprite = MiniTableTheme.PreferPrimaryCupSprite(primaryCup != null, AssetFileBytes(primaryCup))
                ? primaryCup : FindSprite(ctx, "ui_tbl_shell_cup_a");
            if (cupSprite == null) cupSprite = primaryCup;
            for (int i = 0; i < 3; i++)
            {
                float x = MiniTableTheme.CupCenterX[i];
                var cupObj = Child(shellObj.transform, "CupButton" + i, typeof(RectTransform), typeof(Image), typeof(Button));
                var cupImage = cupObj.GetComponent<Image>();
                if (cupSprite != null) { cupImage.sprite = cupSprite; cupImage.preserveAspect = true; }
                cupObj.GetComponent<Button>().targetGraphic = cupImage;
                StretchCenter(cupObj.transform, x, MiniTableTheme.CupCenterOffsetY, MiniTableTheme.CupWidth, MiniTableTheme.CupHeight);
                var markObj = Child(shellObj.transform, "CupMark" + i, typeof(RectTransform), typeof(Image));
                markObj.GetComponent<Image>().color = new Color(0.95f, 0.75f, 0.25f, 1f);
                markObj.GetComponent<Image>().raycastTarget = false;
                StretchCenter(markObj.transform, x, -118f, 34f, 34f);
                markObj.SetActive(false);
            }

            // Yüksek kart: iki kart.
            var highObj = Child(visualRoot, "HighCardVisual", typeof(RectTransform));
            AddRect(highObj, visualRoot, "HighCardVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeStreetCardImage(highObj.transform, "PlayerCardImage", cardBack, -200f, 12f);
            MakeStreetCardImage(highObj.transform, "DrawnCardImage", cardBack, 200f, 12f);
            MakeText(ctx, highObj.transform, "VersusText", "VS", 32f, TextAlignmentOptions.Center, true, UiTheme.ModalMuted);
            StretchCenter(highObj.transform.Find("VersusText"), 0f, 12f, 120f, 60f);
            MakeText(ctx, highObj.transform, "PlayerCardLabel", "", 22f, TextAlignmentOptions.Center, false, UiTheme.ModalMuted);
            StretchCenter(highObj.transform.Find("PlayerCardLabel"), -200f, -118f, 320f, 36f);
            MakeText(ctx, highObj.transform, "DrawnCardLabel", "", 22f, TextAlignmentOptions.Center, false, UiTheme.ModalMuted);
            StretchCenter(highObj.transform.Find("DrawnCardLabel"), 200f, -118f, 320f, 36f);
        }

        private static void MakeStreetCardImage(Transform parent, string name, Sprite sprite, float x, float y)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            if (sprite != null) { image.sprite = sprite; image.preserveAspect = true; }
            image.raycastTarget = false;
            StretchCenter(obj.transform, x, y, 150f, 210f);
        }

        private static void MakeStreetDiceImage(Transform parent, string name, float x, float y)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            image.raycastTarget = false;
            image.enabled = false;
            StretchCenter(obj.transform, x, y, MiniTableTheme.DieSize, MiniTableTheme.DieSize);
        }

        private static void BuildStreetTimingBar(BuilderContext ctx, Transform tablePanel)
        {
            var timingObj = Child(tablePanel, "TimingBarRoot", typeof(RectTransform));
            PlaceFixed(timingObj, 40f, 598f, 1100f, 126f);
            timingObj.AddComponent<StreetTimingBarView>();

            var trackRoot = Child(timingObj.transform, "TimingTrackRoot", typeof(RectTransform));
            AddRect(trackRoot, timingObj.transform, "TimingTrackRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var trackObj = Child(trackRoot.transform, "TrackImage", typeof(RectTransform), typeof(Image));
            // FIX-13: iz lacivert-gri (Navy600) — koyu mor zemin üzerinde çubuk sınırı
            // ve yeşil/altın bölgeler daha okunur; SPACE etiketi amber kalır.
            trackObj.GetComponent<Image>().color = UiTheme.Navy600;
            trackObj.GetComponent<Image>().raycastTarget = false;
            AddRect(trackObj, trackRoot.transform, "TrackImage", new Vector2(0f, 0.30f), new Vector2(1f, 0.68f), Vector2.zero, Vector2.zero);

            var goodObj = Child(trackObj.transform, "GoodZoneImage", typeof(RectTransform), typeof(Image));
            goodObj.GetComponent<Image>().color = new Color(0.25f, 0.65f, 0.35f, 0.95f);
            goodObj.GetComponent<Image>().raycastTarget = false;
            var perfectObj = Child(trackObj.transform, "PerfectZoneImage", typeof(RectTransform), typeof(Image));
            perfectObj.GetComponent<Image>().color = new Color(0.95f, 0.75f, 0.25f, 1f);
            perfectObj.GetComponent<Image>().raycastTarget = false;
            var markerObj = Child(trackObj.transform, "MarkerImage", typeof(RectTransform), typeof(Image));
            markerObj.GetComponent<Image>().color = Color.white;
            markerObj.GetComponent<Image>().raycastTarget = false;

            MakeText(ctx, trackRoot.transform, "SpaceLabel", "SPACE", 22f, TextAlignmentOptions.Center, true, UiTheme.Amber300);
            StretchCenter(trackRoot.transform.Find("SpaceLabel"), 0f, -52f, 320f, 34f);

            var seqObj = Child(timingObj.transform, "SequenceRoot", typeof(RectTransform));
            AddRect(seqObj, timingObj.transform, "SequenceRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeText(ctx, seqObj.transform, "SeqLabel", "Type the sequence:", 24f, TextAlignmentOptions.Left, false, UiTheme.Light100);
            StretchCenter(seqObj.transform.Find("SeqLabel"), -430f, 0f, 340f, 48f);
            for (int i = 0; i < 4; i++)
            {
                var keyObj = Child(seqObj.transform, "SeqKey" + i, typeof(RectTransform), typeof(Image));
                keyObj.GetComponent<Image>().color = new Color(0.20f, 0.20f, 0.28f, 1f);
                keyObj.GetComponent<Image>().raycastTarget = false;
                StretchCenter(keyObj.transform, -150f + i * 112f, 0f, 88f, 88f);
                MakeText(ctx, keyObj.transform, "SeqKeyText", "", 40f, TextAlignmentOptions.Center, true);
                var keyRect = keyObj.transform.Find("SeqKeyText").GetComponent<RectTransform>();
                keyRect.anchorMin = Vector2.zero;
                keyRect.anchorMax = Vector2.one;
                keyRect.offsetMin = Vector2.zero;
                keyRect.offsetMax = Vector2.zero;
            }
            seqObj.SetActive(false);
            timingObj.SetActive(false);
        }

        private static void FillStreetTableSprites(BuilderContext ctx, StreetMiniTableView view)
        {
            if (view == null) return;
            var serialized = new SerializedObject(view);
            string[] suits = { "spades", "hearts", "diamonds", "clubs" };
            SerializedProperty cards = serialized.FindProperty("_cardSprites");
            if (cards != null)
            {
                cards.arraySize = 52;
                int index = 0;
                for (int s = 0; s < suits.Length; s++)
                {
                    for (int rank = 1; rank <= 13; rank++)
                    {
                        string fileName = "card_" + suits[s] + "_" + StreetMiniTableView.CardRankToken(rank);
                        cards.GetArrayElementAtIndex(index).objectReferenceValue = FindSprite(ctx, fileName);
                        index++;
                    }
                }
            }
            SerializedProperty back = serialized.FindProperty("_cardBackSprite");
            if (back != null) back.objectReferenceValue = FindSprite(ctx, "mg_card_back_a", "card_back_ai_a", "card_back");
            SerializedProperty dice = serialized.FindProperty("_diceFaceSprites");
            if (dice != null)
            {
                List<UnityEngine.Object> diceSheet = LoadSheetSprites("mg_barbut_dice_sheet_a",
                    MiniGameVisualPlanner.DiceSheetSliceNames);
                dice.arraySize = 7;
                dice.GetArrayElementAtIndex(0).objectReferenceValue = null;
                for (int face = 1; face <= 6; face++)
                {
                    UnityEngine.Object fallback = FindSprite(ctx, "dice_face_" + face);
                    UnityEngine.Object p11Die = diceSheet.Count >= face ? diceSheet[face - 1] : null;
                    dice.GetArrayElementAtIndex(face).objectReferenceValue = p11Die != null ? p11Die : fallback;
                }
            }
            // GAMEART-1: P8 gerçek kupa (>64 KB, eski boya kovası 115.997 bayt değil)
            // gelene kadar _cupSprite boş kalır; çalışma anı ui_tbl_shell_cup_a kullanır.
            Sprite primaryCup = FindSprite(ctx, "itm_shell_cup_a");
            SerializedProperty cup = serialized.FindProperty("_cupSprite");
            if (cup != null)
                cup.objectReferenceValue = MiniTableTheme.PreferPrimaryCupSprite(primaryCup != null, AssetFileBytes(primaryCup))
                    ? primaryCup : null;

            // Tema sprite'ları (ui_tbl_*): ahşap/çuha/kadife, fişler, kupalar, düğmeler.
            string[,] themeSprites =
            {
                { "_themeSprites.ModalBg", "ui_tbl_modal_bg" },
                { "_themeSprites.HeaderRibbon", "ui_tbl_header_ribbon" },
                { "_themeSprites.WoodPanel", "ui_tbl_wood_panel" },
                { "_themeSprites.FeltPanel", "ui_tbl_felt_panel" },
                { "_themeSprites.SpotGlow", "ui_tbl_spot_glow" },
                { "_themeSprites.RailBand", "ui_tbl_rail_band" },
                { "_themeSprites.Plaque", "ui_tbl_plaque" },
                { "_themeSprites.InfoCard", "ui_tbl_info_card" },
                { "_themeSprites.BtnGreen", "ui_tbl_btn_green" },
                { "_themeSprites.BtnRed", "ui_tbl_btn_red" },
                { "_themeSprites.BtnGold", "ui_tbl_btn_gold" },
                { "_themeSprites.BtnNavy", "ui_tbl_btn_navy" },
                { "_themeSprites.BtnRound", "ui_tbl_btn_round" },
                { "_themeSprites.CloseBtn", "ui_tbl_close_btn" },
                { "_themeSprites.ChipBlue", "ui_tbl_chip_blue" },
                { "_themeSprites.ChipRed", "ui_tbl_chip_red" },
                { "_themeSprites.ChipGreen", "ui_tbl_chip_green" },
                { "_themeSprites.ChipBlack", "ui_tbl_chip_black" },
                { "_themeSprites.ChipGold", "ui_tbl_chip_gold" },
                { "_themeSprites.ChipRing", "ui_tbl_chip_ring" },
                { "_themeSprites.ChipCream", "ui_tbl_chip_cream" },
                { "_themeSprites.ShellCup", "ui_tbl_shell_cup_a" },
                { "_themeSprites.ShellCupEmpty", "ui_shell_cup_empty_a" },
                { "_themeSprites.Pearl", "ui_tbl_shell_pearl" },
                { "_themeSprites.DiceTray", "ui_tbl_dice_tray" },
                { "_themeSprites.HiloTray", "ui_tbl_hilo_tray" },
                { "_themeSprites.IconPlay", "ui_tbl_icon_play" },
                { "_themeSprites.IconKeyboard", "ui_tbl_icon_keyboard" },
                { "_themeSprites.Spark", "ui_tbl_spark" },
                { "_themeSprites.GoldBurst", "ui_tbl_gold_burst" },
                { "_themeSprites.RedVignette", "ui_tbl_vignette_red" },
            };
            for (int i = 0; i < themeSprites.GetLength(0); i++)
            {
                SerializedProperty prop = serialized.FindProperty(themeSprites[i, 0]);
                if (prop != null) prop.objectReferenceValue = FindSprite(ctx, themeSprites[i, 1]);
            }
            // P11A barbut tepsi dilimi varsa eski ui_tbl_dice_tray yerine o kullanılır.
            SerializedProperty diceTray = serialized.FindProperty("_themeSprites.DiceTray");
            if (diceTray != null)
            {
                Sprite p11Tray = FindSprite(ctx, "mg_barbut_dice_tray_a");
                if (p11Tray != null) diceTray.objectReferenceValue = p11Tray;
            }

            // INT-STREET: P12 Shell kupa altı — inci ödülü (256²) eski 64² görselin
            // yerine, boş kupa + 6 kareli kupa FX dizisi ayrı alanlara bağlanır.
            SerializedProperty pearlProp = serialized.FindProperty("_themeSprites.Pearl");
            if (pearlProp != null)
                pearlProp.objectReferenceValue = FindSprite(ctx, "ui_shell_pearl_a", "ui_tbl_shell_pearl");
            SerializedProperty cupFxProp = serialized.FindProperty("_shellCupFxSprites");
            if (cupFxProp != null)
            {
                cupFxProp.arraySize = StreetMiniTableView.ShellRevealFxFrameCount;
                for (int i = 0; i < StreetMiniTableView.ShellRevealFxFrameCount; i++)
                {
                    string fxKey = "ui_shell_cup_fx_0" + (i + 1) + "_a";
                    cupFxProp.GetArrayElementAtIndex(i).objectReferenceValue = FindSprite(ctx, fxKey);
                }
            }

            // INT-STREET: P10 sokak köşeleri — spot seçilince mini masa modalının
            // arka perdesi (DimImage) ilgili köşe sahnesini koyu tonla gösterir.
            SerializedProperty cornerHiLo = serialized.FindProperty("_cornerHiLoSprite");
            if (cornerHiLo != null)
                cornerHiLo.objectReferenceValue = FindSprite(ctx, StreetMiniTableView.CornerBackdropKey(GameKind.HiLo));
            SerializedProperty cornerCraps = serialized.FindProperty("_cornerCrapsSprite");
            if (cornerCraps != null)
                cornerCraps.objectReferenceValue = FindSprite(ctx, StreetMiniTableView.CornerBackdropKey(GameKind.StreetCraps));
            SerializedProperty cornerShell = serialized.FindProperty("_cornerShellSprite");
            if (cornerShell != null)
                cornerShell.objectReferenceValue = FindSprite(ctx, StreetMiniTableView.CornerBackdropKey(GameKind.ShellGame));
            SerializedProperty cornerHighCard = serialized.FindProperty("_cornerHighCardSprite");
            if (cornerHighCard != null)
                cornerHighCard.objectReferenceValue = FindSprite(ctx, StreetMiniTableView.CornerBackdropKey(GameKind.HighCard));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static long AssetFileBytes(Sprite sprite)
        {
            if (sprite == null) return 0L;
            string assetPath = AssetDatabase.GetAssetPath(sprite);
            if (string.IsNullOrEmpty(assetPath)) return 0L;
            string root = Path.GetDirectoryName(Application.dataPath);
            if (string.IsNullOrEmpty(root)) return 0L;
            var info = new FileInfo(Path.Combine(root, assetPath.Replace('/', Path.DirectorySeparatorChar)));
            return info.Exists ? info.Length : 0L;
        }

        private static void MakeBand(Transform parent, string name, bool top)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            obj.GetComponent<Image>().color = Color.black;
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rect.sizeDelta = new Vector2(0f, 140f);
        }

        private static void BuildStreetScene(BuilderContext ctx, Scene scene, Transform canvas)
        {
            CreateSystems(scene, ctx, delegate (GameObject systems)
            {
                systems.AddComponent<StreetNightController>();
                systems.AddComponent<DebtManager>();
                systems.AddComponent<NightController>();
                systems.AddComponent<MilestoneManager>();
                systems.AddComponent<WardrobeManager>();
            });
            Sprite bg = FindSprite(ctx, "bgd_street_corner", "bg_street_night", "street_night", "bg_street");
            if (bg != null)
            {
                var bgObj = new GameObject("StreetBackground", typeof(SpriteRenderer));
                SceneManager.MoveGameObjectToScene(bgObj, scene);
                var bgRenderer = bgObj.GetComponent<SpriteRenderer>();
                bgRenderer.sprite = bg;
                // BUG-R4-01 şeması (UX-C): dünya sprite'ı UI Canvas'ının
                // (UiCanvasOrder) çok altında; nokta/NPC görselleri Canvas
                // altındaki UI Image'larıdır, böylece her zaman üstte çizilir.
                bgRenderer.sortingLayerName = "Default";
                bgRenderer.sortingOrder = VenueSorting.BackgroundOrder;
                // BUG-R7-10 / VP7-07: sokak dioraması tam kanamalı — arka plan
                // sprite'ı kamerayı tamamen kaplar (16:9'da 1920x1080 bire bir),
                // böylece sağ/üst kenarda koyu dikdörtgen çerçeve kalmaz; diorama
                // ekranı doldurur, yağmur tüm ekrana yayılır, kenarlar vinyetle erir.
                Camera streetCamera = Camera.main;
                if (streetCamera != null)
                {
                    streetCamera.orthographic = true;
                    streetCamera.orthographicSize = VenueLayoutDefaults.BaseOrthoSize;
                    streetCamera.transform.position = new Vector3(0f, 0f, -10f);
                    streetCamera.clearFlags = CameraClearFlags.SolidColor;
                    streetCamera.backgroundColor = StreetLayout.BackgroundClearColor;
                }
                bgObj.transform.position = new Vector3(0f, 0f, 5f);
                FitStreetBackgroundToCover(streetCamera, bgObj, bg);
            }
            else
            {
                Debug.LogWarning("[SceneBuilder] Sokak arka plan sprite'ı bulunamadı (bgd_street_corner).");
            }
            InstantiatePanel(ctx, "HudPanel", canvas);
            InstantiatePanel(ctx, "StreetPlayPanel", canvas);
            InstantiatePanel(ctx, "NightReportPanel", canvas);
            // W2b: sokakta yalnizca kiyafet magazasi (personel mekanda); sol-alt dugmesiyle acilir.
            InstantiatePanel(ctx, "WardrobeShopPanel", canvas);
            InstantiatePanel(ctx, "PauseSettingsPanel", canvas);
            InstantiatePanel(ctx, "SaveSlotsPanel", canvas, false);
            InstantiatePanel(ctx, "ToastView", canvas);
            InstantiateNarrativePanels(ctx, canvas);
            BuildStreetAtmosphere(ctx, scene, canvas); // RP-5: sokak lambası, yağmur, vinyet, strobe, HUD pop/coin
        }

        #region RP-5 Sokak atmosferi (ışık/FX kurulum çağrıları)

        private static void BuildStreetAtmosphere(BuilderContext ctx, Scene scene, Transform canvas)
        {
            ConfigureAtmosphereRig(ctx, AtmosphereSceneKind.Street, true);
            // Tam kanamalı diorama kenarları yumuşak vinyetle karartılır (sert çerçeve yok).
            AddAtmosphereCanvasFx(ctx, canvas, 0.30f);
            AttachHudAtmosphereEffects(ctx, canvas);
            AttachButtonSounds(canvas);
        }

        // Arka planı kameranın görünür alanını kaplayacak şekilde ölçekler; en-boy
        // oranı 16:9 dışına çıkarsa boş bant kalmaması için büyük oran seçilir.
        private static void FitStreetBackgroundToCover(Camera cam, GameObject bgObj, Sprite bg)
        {
            if (bg == null || bgObj == null) return;
            float spriteWidth = bg.rect.width / Mathf.Max(1f, bg.pixelsPerUnit);
            float spriteHeight = bg.rect.height / Mathf.Max(1f, bg.pixelsPerUnit);
            if (spriteWidth <= 0f || spriteHeight <= 0f) return;
            float viewHeight = cam != null ? cam.orthographicSize * 2f : VenueLayoutDefaults.BaseOrthoSize * 2f;
            float aspect = cam != null && cam.aspect > 0.01f ? cam.aspect : 16f / 9f;
            float viewWidth = viewHeight * aspect;
            float scale = StreetLayout.CoverScale(spriteWidth, spriteHeight, viewWidth, viewHeight);
            bgObj.transform.localScale = new Vector3(scale, scale, 1f);
            if (cam != null)
                bgObj.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 5f);
        }

        #endregion
    }
}
#endif
