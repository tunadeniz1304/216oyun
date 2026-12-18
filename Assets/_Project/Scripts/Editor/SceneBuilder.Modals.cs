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

        // RP-2 / R-11 (AD-14): üç sütunlu "podyum + kart" kompozisyonu.
        //  - Üst ortada krem kapsül "CREATE YOUR BOSS"; altında tek adım adı
        //    (StepText) ve [x][>] adım noktaları (StepIndicatorText) — BUG-R5-04.
        //  - Sol krem APPEARANCE kartı: cinsiyet + saç/yüz/ten/kiyafet satırları
        //    (44 px < > düğmeleri) + tam etiketli ten tonu swatch'ları (BUG-R5-05).
        //  - Merkez lacivert+altın pano: sıcak spot, altın podium, katmanlı chibi.
        //  - Sağ krem PROFILES kartı: adım içeriği (kimlik / nitelikler / onay).
        //  - Alt bar: BACK (krem), RANDOMIZE (krem), CANCEL (hayalet),
        //    NEXT / START GAME (altın birincil).
        private static void BuildCharacterCreationPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<CharacterCreationController>();
            root.gameObject.AddComponent<CharacterCreationPanel>();

            // Koyu slate zemin (referans R-11 #191D28). INT-MENU: P12 koyu
            // hazırlık odası (backstage) 16:9 arka planı öncelikli; yoksa düz zemin.
            var bg = Child(root, "Background", typeof(RectTransform), typeof(Image));
            var bgImage = bg.GetComponent<Image>();
            Sprite backstageSprite = FindSprite(ctx, UiTheme.CharacterBackstageKey);
            if (backstageSprite != null)
            {
                bgImage.sprite = backstageSprite;
                bgImage.type = Image.Type.Simple;
                bgImage.color = Color.white;
                bgImage.preserveAspect = false;
            }
            else
            {
                bgImage.color = UiTheme.Hex("191D28");
            }
            bgImage.raycastTarget = false;
            AddRect(bg, root, "Background", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Podyum arkasında sıcak spot ışığı.
            var spot = Child(root, "Spotlight", typeof(RectTransform), typeof(Image));
            var spotImage = spot.GetComponent<Image>();
            Sprite spotSprite = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
            if (spotSprite != null)
            {
                spotImage.sprite = spotSprite;
                spotImage.type = Image.Type.Sliced;
            }
            spotImage.color = UiTheme.WithAlpha(UiTheme.Gold400, 0.10f);
            spotImage.raycastTarget = false;
            PlaceFixed(spot, 708f, 220f, 500f, 600f);

            // Üst ortada krem kapsül başlık.
            var titlePill = MakePill(ctx, root, "TitlePill");
            PlaceFixed(titlePill.gameObject, 690f, 4f, 540f, 46f);
            var titleText = MakeTextRole(ctx, titlePill.transform, "TitleText", "CREATE YOUR BOSS", TextRole.H2,
                TextAlignmentOptions.Center, PanelVariant.Cream, UiTheme.Ink900);
            titleText.fontSize = 26f;
            titleText.characterSpacing = 3f;
            titleText.verticalAlignment = VerticalAlignmentOptions.Middle;
            StretchFull(titleText.rectTransform, 12f, 2f, -12f, -2f);

            // FIX-19 (VP8-20 / VP9-19): R-11 referansindaki gibi baslik altinda
            // gercek isim girisi (TMP_InputField, 420x44, krem kapsul + "NAME" oneki).
            BuildTopNameField(ctx, root);

            // UI-G2: adim gostergesi artik nokta degil ikon+etiketli rozet
            // serididir (GENDER / LOOK / IDENTITY / ATTRIBUTES / CONFIRM).
            // StepText eski sozlesme icin korunur ama gizlidir; sayac
            // (StepIndicatorText "2 / 5") rozet seridinin sag ucundadir.
            var stepText = MakeTextRole(ctx, root, "StepText", "GENDER", TextRole.H3,
                TextAlignmentOptions.Center, PanelVariant.Navy, UiTheme.Gold400);
            stepText.fontSize = 22f;
            stepText.characterSpacing = 4f;
            PlaceFixed(stepText.gameObject, 660f, 98f, 600f, 26f);
            stepText.gameObject.SetActive(false);

            BuildStepBadgeStrip(ctx, root);
            var stepIndicator = MakeTextRole(ctx, root, "StepIndicatorText", "1 / 5", TextRole.Body,
                TextAlignmentOptions.Center, PanelVariant.Navy, UiTheme.Gold400);
            stepIndicator.fontSize = 18f;
            stepIndicator.characterSpacing = 2f;
            stepIndicator.fontStyle = FontStyles.Bold;
            stepIndicator.verticalAlignment = VerticalAlignmentOptions.Middle;
            Rect stepCounterRect = CharacterCreationPanel.StepCounterRect();
            PlaceFixed(stepIndicator.gameObject, stepCounterRect.x, stepCounterRect.y,
                stepCounterRect.width, stepCounterRect.height);

            var summaryText = MakeText(ctx, root, "SummaryText", "", 19f, TextAlignmentOptions.Center, false, CharacterCreationPanel.SummaryTextColor);
            summaryText.textWrappingMode = TextWrappingModes.NoWrap;
            summaryText.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(summaryText.gameObject, 400f, 150f, 1120f, 24f);

            // --- Sol kart: APPEARANCE ---
            var leftCard = PanelRoot(ctx, root, "AppearanceCard", new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero, PanelVariant.Cream);
            ApplyCharacterPaperPanel(ctx, leftCard.GetComponent<Image>());
            PlaceFixed(leftCard.gameObject, CharacterCreationPanel.LeftCardX, CharacterCreationPanel.CardTop,
                CharacterCreationPanel.LeftCardWidth, CharacterCreationPanel.CardHeight);
            MakeCardTab(ctx, leftCard, "AppearanceTab", "APPEARANCE", 230f);

            var gender = Section(leftCard, "GenderSection", 96f, 140f);
            var genderLabel = MakeTextRole(ctx, gender, "GenderLabel", "YOU ARE", TextRole.BodyL,
                TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink600);
            genderLabel.fontSize = 20f;
            genderLabel.characterSpacing = 2f;
            PlaceFixed(genderLabel.gameObject, CharacterCreationPanel.LeftContentLeft, 0f, 180f, 28f);
            var male = MakeButton(ctx, gender, "GenderMaleButton", "MALE", 22f, ButtonVariant.Secondary);
            PlaceFixed(male.gameObject, CharacterCreationPanel.LeftContentLeft, CharacterCreationPanel.GenderButtonY,
                CharacterCreationPanel.GenderButtonWidth, CharacterCreationPanel.GenderButtonHeight);
            var female = MakeButton(ctx, gender, "GenderFemaleButton", "FEMALE", 22f, ButtonVariant.Secondary);
            PlaceFixed(female.gameObject,
                CharacterCreationPanel.LeftContentLeft + CharacterCreationPanel.GenderButtonWidth
                    + CharacterCreationPanel.GenderButtonGap,
                CharacterCreationPanel.GenderButtonY, CharacterCreationPanel.GenderButtonWidth,
                CharacterCreationPanel.GenderButtonHeight);
            var genderHint = MakeText(ctx, gender, "GenderHintText", "Pick a look — you can dress up later.", 16f,
                TextAlignmentOptions.Left, false, UiTheme.Hex("33475B"));
            genderHint.textWrappingMode = TextWrappingModes.NoWrap;
            genderHint.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(genderHint.gameObject, CharacterCreationPanel.LeftContentLeft, CharacterCreationPanel.GenderHintY,
                CharacterCreationPanel.ContentWidth, CharacterCreationPanel.GenderHintHeight);

            var appearance = Section(leftCard, "AppearanceSection", 264f, 420f);
            string[][] rows =
            {
                new[] { "Hair", "HairPrevButton", "HairNextButton" },
                new[] { "Face", "FacePrevButton", "FaceNextButton" },
                new[] { "Skin tone", "SkinPrevButton", "SkinNextButton" },
                new[] { "Starter outfit", "OutfitPrevButton", "OutfitNextButton" }
            };
            string[] valueNames = { "HairValueText", "FaceValueText", "SkinValueText", "OutfitValueText" };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = CharacterCreationPanel.AppearanceRowStartY + i * CharacterCreationPanel.AppearanceRowStepY;
                var rowLabel = MakeTextRole(ctx, appearance, rows[i][0] + "Label", rows[i][0], TextRole.BodyL,
                    TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink900);
                rowLabel.fontSize = 20f;
                rowLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
                rowLabel.textWrappingMode = TextWrappingModes.NoWrap;
                rowLabel.overflowMode = TextOverflowModes.Ellipsis;
                PlaceFixed(rowLabel.gameObject, CharacterCreationPanel.LeftContentLeft, y + 3f,
                    CharacterCreationPanel.AppearanceLabelWidth, 42f);
                // Secili deger etiketi ("Hair 1/4") her satirda gorunur.
                Rect valueRect = CharacterCreationPanel.AppearanceValueRect(i);
                var valueText = MakeText(ctx, appearance, valueNames[i], "", 18f,
                    TextAlignmentOptions.MidlineLeft, false, CharacterCreationPanel.AppearanceValueColor);
                valueText.fontStyle = FontStyles.Bold;
                valueText.verticalAlignment = VerticalAlignmentOptions.Middle;
                valueText.textWrappingMode = TextWrappingModes.NoWrap;
                valueText.overflowMode = TextOverflowModes.Ellipsis;
                PlaceFixed(valueText.gameObject, valueRect.x, valueRect.y, valueRect.width, valueRect.height);
                Button prev = MakeRoundIconButton(ctx, appearance, rows[i][1], "ui_g_icon_chevron_left");
                PlaceFixed(prev.gameObject, CharacterCreationPanel.AppearancePrevX, y,
                    CharacterCreationPanel.AppearanceButtonWidth, CharacterCreationPanel.AppearanceButtonHeight);
                Button next = MakeRoundIconButton(ctx, appearance, rows[i][2], "ui_g_icon_chevron_right");
                PlaceFixed(next.gameObject, CharacterCreationPanel.AppearanceNextX, y,
                    CharacterCreationPanel.AppearanceButtonWidth, CharacterCreationPanel.AppearanceButtonHeight);
            }
            // Ten tonu swatch'ları: tam etiketler ("Light", "Medium", "Dark") sığar (BUG-R5-05).
            Color[] skinSwatches =
            {
                new Color(0.949f, 0.788f, 0.627f, 1f),
                new Color(0.812f, 0.604f, 0.373f, 1f),
                new Color(0.553f, 0.353f, 0.200f, 1f)
            };
            string[] skinNames = { "Light", "Medium", "Dark" };
            for (int s = 0; s < skinSwatches.Length; s++)
            {
                string swatchName = "SkinToneSwatch" + s;
                Button swatch = MakeButton(ctx, appearance, swatchName, skinNames[s], 18f, ButtonVariant.Secondary);
                var swatchImage = swatch.GetComponent<Image>();
                if (swatchImage != null) swatchImage.pixelsPerUnitMultiplier = 1.6f;
                PlaceFixed(swatch.gameObject, CharacterCreationPanel.SkinSwatchX(s),
                    CharacterCreationPanel.SkinSwatchY, CharacterCreationPanel.SkinSwatchWidth,
                    CharacterCreationPanel.SkinSwatchHeight);
            }

            // --- Merkez önizleme panosu + podium + chibi ---
            BuildCharacterPreview(ctx, root.gameObject.GetComponent<CharacterCreationController>(), root);

            // --- Sağ kart: adım içeriği ---
            var profileCard = PanelRoot(ctx, root, "ProfileCard", new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero, PanelVariant.Cream);
            ApplyCharacterPaperPanel(ctx, profileCard.GetComponent<Image>());
            PlaceFixed(profileCard.gameObject, CharacterCreationPanel.RightCardX, CharacterCreationPanel.CardTop,
                CharacterCreationPanel.RightCardWidth, CharacterCreationPanel.CardHeight);
            MakeCardTab(ctx, profileCard, "ProfileTab", "BOSS PROFILE", 230f);

            // R7/R8 + FIX-19: BOSS PROFILE sag karti bos durmaz — "BUILD YOUR LOOK"
            // altinda kisa yonlendirme ve baslangic nitelikleri (koken bonusu dahil
            // canli); alt bolumde her adimda secilebilir 3 koken karti durur.
            var stepHint = Section(profileCard, "StepHintSection",
                CharacterCreationPanel.CardContentTop, CharacterCreationPanel.SectionHeight);
            var hintTitle = MakeTextRole(ctx, stepHint, "StepHintTitle", "BUILD YOUR LOOK", TextRole.H3,
                TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink900);
            hintTitle.fontSize = 24f;
            PlaceFixed(hintTitle.gameObject, CharacterCreationPanel.RightContentLeft, CharacterCreationPanel.HintTitleTopY,
                CharacterCreationPanel.ContentWidth, CharacterCreationPanel.HintTitleHeight);
            var hintBody = MakeText(ctx, stepHint, "StepHintBody",
                "Use < and > on the left to change your look. The preview updates live.",
                16f, TextAlignmentOptions.TopLeft, false, UiTheme.Hex("2D3E50"));
            hintBody.textWrappingMode = TextWrappingModes.Normal;
            hintBody.lineSpacing = 2f;
            PlaceFixed(hintBody.gameObject, CharacterCreationPanel.RightContentLeft, CharacterCreationPanel.HintBodyTopY,
                CharacterCreationPanel.ContentWidth, CharacterCreationPanel.HintBodyHeight);

            var hintRuleObj = Child(stepHint, "HintRule", typeof(RectTransform), typeof(Image));
            var hintRule = hintRuleObj.GetComponent<Image>();
            hintRule.color = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.7f);
            hintRule.raycastTarget = false;
            PlaceFixed(hintRuleObj, CharacterCreationPanel.RightContentLeft, CharacterCreationPanel.HintRuleTopY,
                CharacterCreationPanel.ContentWidth, 2f);

            var hintStatsTitle = MakeText(ctx, stepHint, "HintStatsTitle",
                CharacterCreationPanel.StartingAttributesTitle, 18f,
                TextAlignmentOptions.MidlineLeft, false, UiTheme.InkGold);
            hintStatsTitle.fontStyle = FontStyles.Bold;
            hintStatsTitle.characterSpacing = 1f;
            hintStatsTitle.textWrappingMode = TextWrappingModes.NoWrap;
            hintStatsTitle.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(hintStatsTitle.gameObject, CharacterCreationPanel.RightContentLeft,
                CharacterCreationPanel.HintStatsTitleTopY, CharacterCreationPanel.HintStatsTitleWidth,
                CharacterCreationPanel.HintStatsTitleHeight);

            // "Unspent: 2" altin cip (ipucu adiminda da ayni dil).
            Image hintPointsChip = MakePill(ctx, stepHint, "HintPointsChip",
                CharacterCreationPanel.UnspentChipColor);
            hintPointsChip.color = CharacterCreationPanel.UnspentChipColor;
            PlaceFixed(hintPointsChip.gameObject, CharacterCreationPanel.HintPointsX,
                CharacterCreationPanel.HintPointsTopY, CharacterCreationPanel.HintPointsWidth,
                CharacterCreationPanel.HintPointsHeight);
            var hintPoints = MakeText(ctx, stepHint, "HintPointsText", "Unspent: 2", 16f,
                TextAlignmentOptions.Center, false, CharacterCreationPanel.UnspentChipTextColor);
            hintPoints.fontStyle = FontStyles.Bold;
            hintPoints.textWrappingMode = TextWrappingModes.NoWrap;
            hintPoints.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(hintPoints.gameObject, CharacterCreationPanel.HintPointsX,
                CharacterCreationPanel.HintPointsTopY, CharacterCreationPanel.HintPointsWidth,
                CharacterCreationPanel.HintPointsHeight);

            string[] hintStatNames = { "Charisma", "StreetSmarts", "Cool" };
            string[] hintStatFields = { "HintCharismaValueText", "HintStreetSmartsValueText", "HintCoolValueText" };
            string[] hintStatDescs = { "HintCharismaDescText", "HintStreetSmartsDescText", "HintCoolDescText" };
            PlayerAttributeKind[] hintKinds =
            {
                PlayerAttributeKind.Charisma, PlayerAttributeKind.StreetSmarts, PlayerAttributeKind.Cool
            };
            for (int h = 0; h < hintStatNames.Length; h++)
            {
                float y = CharacterCreationPanel.HintRowStartY + h * CharacterCreationPanel.HintRowStepY;
                var hintName = MakeText(ctx, stepHint, hintStatNames[h] + "HintLabel",
                    CharacterCreationPanel.AttributeDisplayName(h), 20f,
                    TextAlignmentOptions.MidlineLeft, false, UiTheme.Ink900);
                hintName.fontStyle = FontStyles.Bold;
                hintName.textWrappingMode = TextWrappingModes.NoWrap;
                hintName.overflowMode = TextOverflowModes.Ellipsis;
                PlaceFixed(hintName.gameObject, CharacterCreationPanel.RightContentLeft, y, 156f,
                    CharacterCreationPanel.HintRowNameHeight);
                // Renk cubugu: 5 pip (dolu = altin, bos = soluk murekkep).
                for (int pip = 0; pip < CharacterCreationPanel.HintPipCount; pip++)
                {
                    Rect pipRect = CharacterCreationPanel.HintPipRect(h, pip);
                    Image pipImage = MakePill(ctx, stepHint, "Hint" + hintStatNames[h] + "Pip" + pip,
                        CharacterCreationPanel.AttributePipOffColor);
                    pipImage.color = CharacterCreationPanel.AttributePipOffColor;
                    PlaceFixed(pipImage.gameObject, pipRect.x, pipRect.y, pipRect.width, pipRect.height);
                }
                MakeValueMedallion(ctx, stepHint, hintStatNames[h] + "HintMedallion",
                    CharacterCreationPanel.HintMedallionRect(h));
                var hintValue = MakeText(ctx, stepHint, hintStatFields[h], "1", 20f,
                    TextAlignmentOptions.Center, false, UiTheme.Ink900);
                hintValue.fontStyle = FontStyles.Bold;
                hintValue.textWrappingMode = TextWrappingModes.NoWrap;
                hintValue.overflowMode = TextOverflowModes.Overflow;
                PlaceFixed(hintValue.gameObject, CharacterCreationPanel.HintValueX, y,
                    CharacterCreationPanel.HintValueWidth, CharacterCreationPanel.HintRowNameHeight);
                var hintDesc = MakeText(ctx, stepHint, hintStatDescs[h],
                    CharacterCreationCopy.GetAttributeDescriptionEn(hintKinds[h]), 16f,
                    TextAlignmentOptions.TopLeft, false, UiTheme.Hex("34465A"));
                hintDesc.textWrappingMode = TextWrappingModes.Normal;
                hintDesc.lineSpacing = 0f;
                PlaceFixed(hintDesc.gameObject, CharacterCreationPanel.RightContentLeft,
                    y + CharacterCreationPanel.HintRowDescOffset, CharacterCreationPanel.HintDescWidth,
                    CharacterCreationPanel.HintRowDescHeight);
            }

            var identity = Section(profileCard, "IdentitySection",
                CharacterCreationPanel.CardContentTop, CharacterCreationPanel.SectionHeight);
            string[] identityInputs = { "NameInput", "NicknameInput", "VenueNameInput" };
            string[] identityLabels = { "YOUR NAME", "STREET NICKNAME", "VENUE SIGN" };
            for (int r = 0; r < identityInputs.Length; r++)
            {
                MakeIdentityRow(ctx, identity, identityInputs[r], identityLabels[r],
                    CharacterCreationPanel.IdentityRowStartY + r * CharacterCreationPanel.IdentityRowStepY);
            }
            Image identityTipCard = MakeCard(ctx, identity, "IdentityTipCard");
            identityTipCard.raycastTarget = false;
            PlaceFixed(identityTipCard.gameObject, CharacterCreationPanel.RightContentLeft,
                CharacterCreationPanel.IdentityTipTopY, CharacterCreationPanel.ContentWidth,
                CharacterCreationPanel.IdentityTipHeight);
            var identityTipText = MakeText(ctx, identityTipCard.transform, "IdentityTipText",
                "Name 2-16 letters · Nickname 2-12 · Venue 3-24. RANDOMIZE fills blanks.",
                16f, TextAlignmentOptions.TopLeft, false, UiTheme.Hex("2D3E50"));
            identityTipText.textWrappingMode = TextWrappingModes.Normal;
            identityTipText.lineSpacing = 2f;
            RectTransform identityTipRect = identityTipText.rectTransform;
            identityTipRect.anchorMin = Vector2.zero;
            identityTipRect.anchorMax = Vector2.one;
            identityTipRect.offsetMin = new Vector2(16f, 8f);
            identityTipRect.offsetMax = new Vector2(-16f, -8f);

            var attributes = Section(profileCard, "AttributesSection",
                CharacterCreationPanel.CardContentTop, CharacterCreationPanel.SectionHeight);
            string[] attrNames = { "Charisma", "StreetSmarts", "Cool" };
            string[] attrDescs =
            {
                "Charisma — better deals, easier bribes, happier customers.",
                "Street Smarts — spot cheats, traps and hot corners sooner.",
                "Cool — calm under pressure; raises your street bet limit."
            };
            // WP-8 (V40): adim basligi + aciklama, sonra tam genislikte sayac
            // ve nitelik satirlari (hepsi altin cerceveden >= 24 px icerde).
            var attrTitle = MakeTextRole(ctx, attributes, "AttributesTitle", CharacterCreationPanel.AttributesTitleText,
                TextRole.H3, TextAlignmentOptions.MidlineLeft, PanelVariant.Cream, UiTheme.Ink900);
            // 21 px satır 25.2 px ister; 26 px kutuda Ellipsis ile kesilmeden sığar.
            attrTitle.fontSize = 21f;
            attrTitle.characterSpacing = 1f;
            attrTitle.verticalAlignment = VerticalAlignmentOptions.Middle;
            attrTitle.textWrappingMode = TextWrappingModes.NoWrap;
            attrTitle.overflowMode = TextOverflowModes.Ellipsis;
            attrTitle.raycastTarget = false;
            PlaceFixed(attrTitle.gameObject, CharacterCreationPanel.RightContentLeft,
                CharacterCreationPanel.AttributeTitleTopY, CharacterCreationPanel.ContentWidth,
                CharacterCreationPanel.AttributeTitleHeight);
            var attrBody = MakeText(ctx, attributes, "AttributesBody", CharacterCreationPanel.AttributesBodyText,
                16f, TextAlignmentOptions.MidlineLeft, false, UiTheme.Hex("2D3E50"));
            attrBody.verticalAlignment = VerticalAlignmentOptions.Middle;
            attrBody.textWrappingMode = TextWrappingModes.NoWrap;
            attrBody.overflowMode = TextOverflowModes.Ellipsis;
            attrBody.raycastTarget = false;
            PlaceFixed(attrBody.gameObject, CharacterCreationPanel.RightContentLeft,
                CharacterCreationPanel.AttributeBodyTopY, CharacterCreationPanel.ContentWidth,
                CharacterCreationPanel.AttributeBodyHeight);

            // "Unspent" altin cip: puan varken altin zemin + koyu metin.
            Image pointsChip = MakePill(ctx, attributes, "PointsChip", CharacterCreationPanel.UnspentChipColor);
            pointsChip.color = CharacterCreationPanel.UnspentChipColor;
            PlaceFixed(pointsChip.gameObject, CharacterCreationPanel.RightContentLeft,
                CharacterCreationPanel.AttributePointsTopY, CharacterCreationPanel.ContentWidth,
                CharacterCreationPanel.AttributePointsHeight);
            var pointsText = MakeTextRole(ctx, attributes, "PointsText", "UNSPENT POINTS: 2", TextRole.BodyL,
                TextAlignmentOptions.Center, PanelVariant.Cream, CharacterCreationPanel.UnspentChipTextColor);
            pointsText.fontSize = 18f;
            pointsText.characterSpacing = 2f;
            pointsText.fontStyle = FontStyles.Bold;
            pointsText.verticalAlignment = VerticalAlignmentOptions.Middle;
            pointsText.raycastTarget = false;
            PlaceFixed(pointsText.gameObject, CharacterCreationPanel.RightContentLeft,
                CharacterCreationPanel.AttributePointsTopY, CharacterCreationPanel.ContentWidth,
                CharacterCreationPanel.AttributePointsHeight);
            for (int i = 0; i < attrNames.Length; i++)
            {
                float y = CharacterCreationPanel.AttributeRowStartY + i * CharacterCreationPanel.AttributeRowStepY;
                var attrLabel = MakeTextRole(ctx, attributes, attrNames[i] + "Label",
                    CharacterCreationPanel.AttributeDisplayName(i), TextRole.BodyL,
                    TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink900);
                // 21 px satır 25.2 px ister; 26 px kutuda Ellipsis metni çizer
                // (22 px satır 26.4 px isteyip kutudan taşıyordu).
                attrLabel.fontSize = 21f;
                attrLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
                attrLabel.textWrappingMode = TextWrappingModes.NoWrap;
                attrLabel.overflowMode = TextOverflowModes.Ellipsis;
                attrLabel.raycastTarget = false;
                PlaceFixed(attrLabel.gameObject, CharacterCreationPanel.RightContentLeft,
                    y - CharacterCreationPanel.AttributeLabelLift, CharacterCreationPanel.AttributeLabelWidth,
                    CharacterCreationPanel.AttributeLabelHeight);
                for (int pip = 0; pip < CharacterCreationPanel.AttributePipCount; pip++)
                {
                    Rect pipRect = CharacterCreationPanel.AttributePipRect(i, pip);
                    Image pipImage = MakePill(ctx, attributes, attrNames[i] + "Pip" + pip,
                        CharacterCreationPanel.AttributePipOffColor);
                    pipImage.color = CharacterCreationPanel.AttributePipOffColor;
                    PlaceFixed(pipImage.gameObject, pipRect.x, pipRect.y, pipRect.width, pipRect.height);
                }
                MakeValueMedallion(ctx, attributes, attrNames[i] + "Medallion",
                    CharacterCreationPanel.AttributeMedallionRect(i));
                var minus = MakeButton(ctx, attributes, attrNames[i] + "MinusButton", "-", 24f, ButtonVariant.Secondary);
                DisableChildRaycasts(minus);
                var minusImage = minus.GetComponent<Image>();
                if (minusImage != null) minusImage.pixelsPerUnitMultiplier = 2f;
                PlaceFixed(minus.gameObject, CharacterCreationPanel.AttributeMinusX, y,
                    CharacterCreationPanel.AttributeButtonSize, CharacterCreationPanel.AttributeButtonSize);
                var valueText = MakeTextRole(ctx, attributes, attrNames[i] + "ValueText", "1", TextRole.BodyL,
                    TextAlignmentOptions.Center, PanelVariant.Cream, UiTheme.Ink900);
                valueText.fontSize = 24f;
                valueText.verticalAlignment = VerticalAlignmentOptions.Middle;
                valueText.textWrappingMode = TextWrappingModes.NoWrap;
                valueText.overflowMode = TextOverflowModes.Overflow;
                valueText.raycastTarget = false;
                PlaceFixed(valueText.gameObject, CharacterCreationPanel.AttributeValueX, y,
                    CharacterCreationPanel.AttributeValueWidth, CharacterCreationPanel.AttributeButtonSize);
                var plus = MakeButton(ctx, attributes, attrNames[i] + "PlusButton", "+", 24f, ButtonVariant.Success);
                DisableChildRaycasts(plus);
                var plusImage = plus.GetComponent<Image>();
                if (plusImage != null) plusImage.pixelsPerUnitMultiplier = 2f;
                PlaceFixed(plus.gameObject, CharacterCreationPanel.AttributePlusX, y,
                    CharacterCreationPanel.AttributeButtonSize, CharacterCreationPanel.AttributeButtonSize);
                var desc = MakeText(ctx, attributes, attrNames[i] + "DescText", attrDescs[i], 16f,
                    TextAlignmentOptions.TopLeft, false, UiTheme.Hex("2D3E50"));
                desc.textWrappingMode = TextWrappingModes.Normal;
                desc.lineSpacing = 0f;
                desc.raycastTarget = false;
                PlaceFixed(desc.gameObject, CharacterCreationPanel.RightContentLeft,
                    y + CharacterCreationPanel.AttributeDescTopOffset, CharacterCreationPanel.ContentWidth,
                    CharacterCreationPanel.AttributeDescHeight);
            }

            var confirm = Section(profileCard, "ConfirmSection",
                CharacterCreationPanel.CardContentTop, CharacterCreationPanel.SectionHeight);
            var confirmText = MakeTextRole(ctx, confirm, "ConfirmText", "READY TO HIT THE STREET?", TextRole.H3,
                TextAlignmentOptions.Center, PanelVariant.Cream, UiTheme.Ink900);
            confirmText.fontSize = 24f;
            confirmText.fontSizeMax = 24f;
            confirmText.fontSizeMin = 18f;
            confirmText.enableAutoSizing = true;
            confirmText.characterSpacing = 2f;
            confirmText.textWrappingMode = TextWrappingModes.NoWrap;
            confirmText.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(confirmText.gameObject, CharacterCreationPanel.RightContentLeft,
                CharacterCreationPanel.ConfirmTitleTopY, CharacterCreationPanel.ContentWidth,
                CharacterCreationPanel.ConfirmTitleHeight);
            var confirmSub = MakeText(ctx, confirm, "ConfirmSubText",
                "Check your boss card before you hit the street.", 16f,
                TextAlignmentOptions.Center, false, UiTheme.Ink600);
            confirmSub.textWrappingMode = TextWrappingModes.NoWrap;
            confirmSub.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(confirmSub.gameObject, CharacterCreationPanel.RightContentLeft,
                CharacterCreationPanel.ConfirmSubTopY, CharacterCreationPanel.ContentWidth,
                CharacterCreationPanel.ConfirmSubHeight);
            Image confirmCard = MakeCard(ctx, confirm, "ConfirmSummaryCard");
            confirmCard.raycastTarget = false;
            PlaceFixed(confirmCard.gameObject, CharacterCreationPanel.RightContentLeft,
                CharacterCreationPanel.ConfirmSummaryCardTopY, CharacterCreationPanel.ContentWidth,
                CharacterCreationPanel.ConfirmSummaryCardHeight);
            var confirmSummary = MakeText(ctx, confirm, "ConfirmSummaryText", "",
                CharacterCreationPanel.ConfirmSummaryFontSize,
                TextAlignmentOptions.TopLeft, false, UiTheme.Hex("2D3E50"));
            confirmSummary.textWrappingMode = TextWrappingModes.Normal;
            confirmSummary.lineSpacing = 2f;
            PlaceFixed(confirmSummary.gameObject,
                CharacterCreationPanel.RightContentLeft + CharacterCreationPanel.ConfirmSummaryInnerPadX,
                CharacterCreationPanel.ConfirmSummaryCardTopY + CharacterCreationPanel.ConfirmSummaryInnerPadY,
                CharacterCreationPanel.ContentWidth - 2f * CharacterCreationPanel.ConfirmSummaryInnerPadX,
                CharacterCreationPanel.ConfirmSummaryCardHeight - 2f * CharacterCreationPanel.ConfirmSummaryInnerPadY);
            var confirmNote = MakeText(ctx, confirm, "ConfirmNoteText",
                "You can change outfits later in the Wardrobe.", 16f,
                TextAlignmentOptions.Center, false, UiTheme.Ink600);
            confirmNote.textWrappingMode = TextWrappingModes.NoWrap;
            confirmNote.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(confirmNote.gameObject, CharacterCreationPanel.RightContentLeft,
                CharacterCreationPanel.ConfirmNoteTopY, CharacterCreationPanel.ContentWidth,
                CharacterCreationPanel.ConfirmNoteHeight);

            // FIX-19: sag kartin altinda her adimda gorunen 3 koken karti.
            BuildOriginSection(ctx, profileCard);

            // --- Alt bar ---
            MakeButton(ctx, root, "BackButton", "BACK", 24f, ButtonVariant.Secondary);
            PlaceFixed(root.transform.Find("BackButton").gameObject, 40f, 988f, 240f, 60f);
            MakeButton(ctx, root, "RandomizeButton", "RANDOMIZE", 24f, ButtonVariant.Secondary);
            PlaceFixed(root.transform.Find("RandomizeButton").gameObject, 296f, 988f, 260f, 60f);
            MakeButton(ctx, root, "CancelButton", "CANCEL", 22f, ButtonVariant.GoldGhost);
            PlaceFixed(root.transform.Find("CancelButton").gameObject, 572f, 988f, 200f, 60f);
            MakeButton(ctx, root, "NextButton", "NEXT", 24f, ButtonVariant.Primary);
            PlaceFixed(root.transform.Find("NextButton").gameObject, 1600f, 988f, 284f, 60f);
            MakeButton(ctx, root, "ConfirmButton", "START GAME", 24f, ButtonVariant.Primary);
            PlaceFixed(root.transform.Find("ConfirmButton").gameObject, 1600f, 988f, 284f, 60f);
            var validation = MakeText(ctx, root, "ValidationText", "", 22f, TextAlignmentOptions.Center, false,
                UiTheme.ModalDanger);
            validation.fontStyle = FontStyles.Bold;
            var validationFont = ctx.BodyBoldFont ?? ctx.BodyFont;
            ApplyFont(validation, validationFont);
            PlaceFixed(validation.gameObject, 600f, 932f, 760f, 36f);
        }

        // UI-G2: ikon + etiketli adim rozetleri seridi (5 rozet + sayac).
        private static void BuildStepBadgeStrip(BuilderContext ctx, Transform root)
        {
            var row = Child(root, "StepBadges", typeof(RectTransform));
            AddRect(row, root, "StepBadges", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Sprite pill = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
            for (int b = 0; b < CharacterCreationPanel.StepBadgeCount; b++)
            {
                Rect rect = CharacterCreationPanel.StepBadgeRect(b);
                var badgeObj = Child(row.transform, "StepBadge" + b, typeof(RectTransform), typeof(Image));
                PlaceFixed(badgeObj, rect.x, rect.y, rect.width, rect.height);
                var surface = badgeObj.GetComponent<Image>();
                if (pill != null)
                {
                    surface.sprite = pill;
                    surface.type = Image.Type.Sliced;
                    surface.pixelsPerUnitMultiplier = 2.2f;
                }
                surface.color = b == 0
                    ? CharacterCreationPanel.StepBadgeActiveColor
                    : CharacterCreationPanel.StepBadgeUpcomingColor;
                surface.raycastTarget = false;
                var outline = badgeObj.AddComponent<Outline>();
                outline.effectColor = UiTheme.WithAlpha(UiTheme.Cream100, 0.55f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);

                Sprite icon = FindSprite(ctx, CharacterCreationPanel.StepBadgeIconKey(b));
                if (icon != null)
                {
                    var iconObj = Child(badgeObj.transform, "BadgeIcon", typeof(RectTransform), typeof(Image));
                    var iconImage = iconObj.GetComponent<Image>();
                    iconImage.sprite = icon;
                    iconImage.preserveAspect = true;
                    iconImage.color = b == 0
                        ? CharacterCreationPanel.StepBadgeActiveTextColor
                        : CharacterCreationPanel.StepBadgeUpcomingTextColor;
                    iconImage.raycastTarget = false;
                    var iconRect = iconObj.GetComponent<RectTransform>();
                    iconRect.anchorMin = new Vector2(0f, 0.5f);
                    iconRect.anchorMax = new Vector2(0f, 0.5f);
                    iconRect.pivot = new Vector2(0f, 0.5f);
                    iconRect.anchoredPosition = new Vector2(CharacterCreationPanel.StepBadgeIconX, 0f);
                    iconRect.sizeDelta = new Vector2(CharacterCreationPanel.StepBadgeIconSize,
                        CharacterCreationPanel.StepBadgeIconSize);
                }

                var label = MakeText(ctx, badgeObj.transform, "BadgeLabel",
                    CharacterCreationPanel.StepBadgeLabel(b), CharacterCreationPanel.StepBadgeFontSize,
                    TextAlignmentOptions.MidlineLeft, false,
                    b == 0 ? CharacterCreationPanel.StepBadgeActiveTextColor
                        : CharacterCreationPanel.StepBadgeUpcomingTextColor);
                label.fontStyle = FontStyles.Bold;
                label.characterSpacing = 1f;
                label.verticalAlignment = VerticalAlignmentOptions.Middle;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                // Sağda tamamlandı tikine yer bırakılır; ATTRIBUTES gerekirse 15 px'e iner.
                label.enableAutoSizing = true;
                label.fontSizeMax = CharacterCreationPanel.StepBadgeFontSize;
                label.fontSizeMin = CharacterCreationPanel.StepBadgeFontSizeMin;
                StretchFull(label.rectTransform, CharacterCreationPanel.StepBadgeLabelX, 2f,
                    -CharacterCreationPanel.StepBadgeLabelRightInset, -2f);

                // Tamamlanan adim icin yesil tik rozeti (aktif/siradaki gizli).
                var checkObj = Child(badgeObj.transform, "BadgeCheck", typeof(RectTransform), typeof(Image));
                var checkBadge = checkObj.GetComponent<Image>();
                if (pill != null)
                {
                    checkBadge.sprite = pill;
                    checkBadge.type = Image.Type.Sliced;
                    checkBadge.pixelsPerUnitMultiplier = 4f;
                }
                checkBadge.color = CharacterCreationPanel.StepBadgeCheckColor;
                checkBadge.raycastTarget = false;
                var checkRect = checkObj.GetComponent<RectTransform>();
                checkRect.anchorMin = new Vector2(1f, 0.5f);
                checkRect.anchorMax = new Vector2(1f, 0.5f);
                checkRect.pivot = new Vector2(1f, 0.5f);
                checkRect.anchoredPosition = new Vector2(-CharacterCreationPanel.StepBadgeCheckInset, 0f);
                checkRect.sizeDelta = new Vector2(CharacterCreationPanel.StepBadgeCheckSize,
                    CharacterCreationPanel.StepBadgeCheckSize);
                Sprite tick = FindSprite(ctx, "ui_g_icon_check", "icon_ai_shield_check_a");
                if (tick != null)
                {
                    var tickObj = Child(checkObj.transform, "Tick", typeof(RectTransform), typeof(Image));
                    var tickImage = tickObj.GetComponent<Image>();
                    tickImage.sprite = tick;
                    tickImage.preserveAspect = true;
                    tickImage.color = CharacterCreationPanel.StepBadgeCheckMarkColor;
                    tickImage.raycastTarget = false;
                    StretchFull(tickImage.rectTransform, 3f, 3f, -3f, -3f);
                }
                checkObj.SetActive(false);
            }
        }

        // Krem-altin yuvarlak ikon dugmesi (48 px): krem yuzey, altin ince
        // kenar, koyu ikon; hover'da altin cerceve (UiGoldOutlineHover).
        private static Button MakeRoundIconButton(BuilderContext ctx, Transform parent, string name, string iconKey)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button),
                typeof(UiButtonHover), typeof(UiGoldOutlineHover));
            var image = obj.GetComponent<Image>();
            Sprite pill = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
            if (pill != null)
            {
                image.sprite = pill;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1.6f;
            }
            image.color = UiTheme.Cream100;
            var outline = obj.AddComponent<Outline>();
            outline.effectColor = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            SettingsAddShadow(obj, 0.28f, -2f);

            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.05f, 1.03f, 0.98f, 1f),
                pressedColor = new Color(0.92f, 0.90f, 0.85f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.75f, 0.75f, 0.74f, 0.85f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };

            Sprite icon = FindSprite(ctx, iconKey);
            if (icon != null)
            {
                var iconObj = Child(obj.transform, "Icon", typeof(RectTransform), typeof(Image));
                var iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = icon;
                iconImage.preserveAspect = true;
                iconImage.color = UiTheme.Ink900;
                iconImage.raycastTarget = false;
                var iconRect = iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.anchoredPosition = Vector2.zero;
                iconRect.sizeDelta = new Vector2(20f, 20f);
            }
            return button;
        }

        // Deger madalyonu: altin halka + altin/krem cekirdek (krem kart uzerinde
        // altin zemin + koyu sayi okunur). Sayi metni ustune ayri yazilir.
        private static void MakeValueMedallion(BuilderContext ctx, Transform parent, string name, Rect rect)
        {
            Sprite pill = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
            var ringObj = Child(parent, name, typeof(RectTransform), typeof(Image));
            var ring = ringObj.GetComponent<Image>();
            if (pill != null)
            {
                ring.sprite = pill;
                ring.type = Image.Type.Sliced;
                ring.pixelsPerUnitMultiplier = 1.6f;
            }
            ring.color = CharacterCreationPanel.AttributeMedallionRingColor;
            ring.raycastTarget = false;
            PlaceFixed(ringObj, rect.x, rect.y, rect.width, rect.height);

            var coreObj = Child(ringObj.transform, "Core", typeof(RectTransform), typeof(Image));
            var core = coreObj.GetComponent<Image>();
            if (pill != null)
            {
                core.sprite = pill;
                core.type = Image.Type.Sliced;
                core.pixelsPerUnitMultiplier = 1.6f;
            }
            core.color = CharacterCreationPanel.AttributeMedallionColor;
            core.raycastTarget = false;
            StretchFull(core.rectTransform, 3f, 3f, -3f, -3f);
        }

        // PT263-02: düğmenin altındaki etiket/ikon grafikleri ışın almasın;
        // yalnız düğmenin kendi Image'i hedef kalsın.
        private static void DisableChildRaycasts(Button button)
        {
            if (button == null) return;
            Graphic[] graphics = button.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic graphic = graphics[i];
                if (graphic == null || graphic.gameObject == button.gameObject) continue;
                graphic.raycastTarget = false;
            }
        }

        // FIX-19: ust-orta isim alani — R-11'daki krem isim kutusu. TMP_InputField
        // (yeni Input System UI modulu ile uyumlu), 16 karakter siniri, "NAME"
        // oneki ve "Enter your name" placeholder'i. Metin rengi/kontrasti krem
        // uzerinde yuksek; gercek baglama CharacterCreationPanel'de yapilir.
        private static TMP_InputField BuildTopNameField(BuilderContext ctx, Transform root)
        {
            // Nesne adi "TopNameInput": panel UiLookup.FindInput ve QA smoke
            // SetInputNamedWithNotify ayni adi kullanir.
            var fieldObj = Child(root, "TopNameInput", typeof(RectTransform), typeof(Image));
            PlaceFixed(fieldObj, CharacterCreationPanel.TopNameX, CharacterCreationPanel.TopNameY,
                CharacterCreationPanel.TopNameWidth, CharacterCreationPanel.TopNameHeight);
            var fieldImage = fieldObj.GetComponent<Image>();
            ApplyCardStyle(ctx, fieldImage, UiTheme.Cream100);
            fieldImage.raycastTarget = true;
            var input = fieldObj.AddComponent<TMP_InputField>();
            input.targetGraphic = fieldImage;
            input.transition = Selectable.Transition.ColorTint;
            input.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1f, 0.985f, 0.95f, 1f),
                pressedColor = new Color(0.95f, 0.93f, 0.88f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.75f, 0.75f, 0.74f, 0.8f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            input.caretColor = UiTheme.Ink900;
            input.selectionColor = UiTheme.WithAlpha(UiTheme.Gold400, 0.55f);
            input.characterLimit = CharacterCreationPanel.MaxPlayerNameLength;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.restoreOriginalTextOnEscape = false;
            input.shouldHideMobileInput = false;

            var prefix = MakeText(ctx, fieldObj.transform, "NamePrefixLabel", "NAME",
                CharacterCreationPanel.TopNamePrefixFontSize, TextAlignmentOptions.MidlineLeft, false, UiTheme.Ink600);
            prefix.fontStyle = FontStyles.Bold;
            prefix.characterSpacing = 2f;
            prefix.verticalAlignment = VerticalAlignmentOptions.Middle;
            prefix.textWrappingMode = TextWrappingModes.NoWrap;
            prefix.raycastTarget = false;
            PlaceFixed(prefix.gameObject, 14f, 0f, CharacterCreationPanel.TopNamePrefixWidth,
                CharacterCreationPanel.TopNameHeight);

            var dividerObj = Child(fieldObj.transform, "NameDivider", typeof(RectTransform), typeof(Image));
            var divider = dividerObj.GetComponent<Image>();
            divider.color = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.85f);
            divider.raycastTarget = false;
            PlaceFixed(dividerObj, CharacterCreationPanel.TopNameDividerX, 10f, 2f,
                CharacterCreationPanel.TopNameHeight - 20f);

            float textWidth = CharacterCreationPanel.TopNameWidth - CharacterCreationPanel.TopNameTextX - 18f;
            var textObj = Child(fieldObj.transform, "Text", typeof(RectTransform));
            PlaceFixed(textObj, CharacterCreationPanel.TopNameTextX, 0f, textWidth,
                CharacterCreationPanel.TopNameHeight);
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = "";
            tmp.fontSize = CharacterCreationPanel.TopNameFontSize;
            tmp.color = UiTheme.Ink900;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;
            ApplyFont(tmp, ctx.BodyBoldFont ?? ctx.BodySemiBoldFont ?? ctx.BodyFont);
            input.textComponent = tmp;

            var placeholderObj = Child(fieldObj.transform, "Placeholder", typeof(RectTransform));
            PlaceFixed(placeholderObj, CharacterCreationPanel.TopNameTextX, 0f, textWidth,
                CharacterCreationPanel.TopNameHeight);
            var placeholder = placeholderObj.AddComponent<TextMeshProUGUI>();
            placeholder.text = CharacterCreationPanel.NamePlaceholder;
            placeholder.fontSize = CharacterCreationPanel.TopNamePlaceholderFontSize;
            placeholder.color = CharacterCreationPanel.NamePlaceholderColor;
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            placeholder.verticalAlignment = VerticalAlignmentOptions.Middle;
            placeholder.textWrappingMode = TextWrappingModes.NoWrap;
            placeholder.overflowMode = TextOverflowModes.Ellipsis;
            placeholder.raycastTarget = false;
            ApplyFont(placeholder, ctx.BodySemiBoldFont ?? ctx.BodyFont);
            input.placeholder = placeholder;
            return input;
        }

        // FIX-19: sag kartin alt bolumu — "CHOOSE ORIGIN" + 3 secilebilir kart.
        // Kartlar adim iceriklerinin altinda (y 350..590) her adimda görünür.
        private static void BuildOriginSection(BuilderContext ctx, RectTransform profileCard)
        {
            var originSection = Section(profileCard, "OriginSection",
                CharacterCreationPanel.CardContentTop, CharacterCreationPanel.SectionHeight);
            var title = MakeText(ctx, originSection, "OriginTitle", "CHOOSE ORIGIN",
                CharacterCreationPanel.OriginTitleFontSize, TextAlignmentOptions.MidlineLeft, false, UiTheme.InkGold);
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 1.5f;
            title.verticalAlignment = VerticalAlignmentOptions.Middle;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.raycastTarget = false;
            PlaceFixed(title.gameObject, CharacterCreationPanel.RightContentLeft,
                CharacterCreationPanel.OriginTitleTopY, CharacterCreationPanel.ContentWidth,
                CharacterCreationPanel.OriginTitleHeight);
            for (int i = 0; i < CharacterOriginCatalog.Count; i++)
            {
                MakeOriginCard(ctx, originSection, CharacterOriginCatalog.Get(i), i);
            }
        }

        private static void MakeOriginCard(BuilderContext ctx, Transform parent, CharacterOriginOption option, int index)
        {
            if (option == null) return;
            var root = Child(parent, "OriginCard" + index, typeof(RectTransform), typeof(Image), typeof(Button));
            PlaceFixed(root, CharacterCreationPanel.RightContentLeft, CharacterCreationPanel.OriginCardY(index),
                CharacterCreationPanel.ContentWidth, CharacterCreationPanel.OriginCardHeight);
            var frame = root.GetComponent<Image>();
            frame.color = CharacterCreationPanel.OriginUnselectedFrameColor;
            frame.raycastTarget = true;
            var button = root.GetComponent<Button>();
            button.targetGraphic = frame;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1f, 0.98f, 0.93f, 1f),
                pressedColor = new Color(0.92f, 0.90f, 0.85f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.75f, 0.75f, 0.74f, 0.8f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            root.AddComponent<UiButtonHover>();

            var surfaceObj = Child(root.transform, "Surface", typeof(RectTransform), typeof(Image));
            var surface = surfaceObj.GetComponent<Image>();
            ApplyCardStyle(ctx, surface, CharacterCreationPanel.OriginUnselectedSurfaceColor);
            surface.color = CharacterCreationPanel.OriginUnselectedSurfaceColor;
            surface.raycastTarget = false;
            PlaceFixed(surfaceObj, 3f, 3f, CharacterCreationPanel.ContentWidth - 6f,
                CharacterCreationPanel.OriginCardHeight - 6f);

            // WP-8 (V34): icerik altin cerceveden 24+ px icerde — ikon kuculdu,
            // metin ve onay rozeti daralan kart icerik genisligine gore hizalandi.
            Sprite pill = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
            var iconBackObj = Child(root.transform, "IconBack", typeof(RectTransform), typeof(Image));
            var iconBack = iconBackObj.GetComponent<Image>();
            if (pill != null)
            {
                iconBack.sprite = pill;
                iconBack.type = Image.Type.Sliced;
                iconBack.pixelsPerUnitMultiplier = 2f;
            }
            iconBack.color = UiTheme.Hex("F1E4C6");
            iconBack.raycastTarget = false;
            PlaceFixed(iconBackObj, 10f, 18f, 38f, 38f);

            var iconObj = Child(root.transform, "Icon", typeof(RectTransform), typeof(Image));
            var icon = iconObj.GetComponent<Image>();
            // INT-MENU (P12): renkli origin mini ikonu (64→34 px) öncelikli;
            // yoksa eski tek renk glif yedeği korunur.
            string p12IconKey = CharacterCreationPanel.OriginIconSpriteKey(option.Id);
            Sprite p12Icon = string.IsNullOrEmpty(p12IconKey) ? null : FindSprite(ctx, p12IconKey);
            icon.sprite = p12Icon ?? FindSprite(ctx, option.IconKey, "star-medal");
            icon.preserveAspect = true;
            icon.color = p12Icon != null ? Color.white : UiTheme.Ink900;
            icon.raycastTarget = false;
            if (p12Icon != null)
            {
                PlaceFixed(iconObj, CharacterCreationPanel.OriginIconP12X, CharacterCreationPanel.OriginIconP12Y,
                    CharacterCreationPanel.OriginIconP12Size, CharacterCreationPanel.OriginIconP12Size);
            }
            else
            {
                PlaceFixed(iconObj, CharacterCreationPanel.OriginIconFallbackX, CharacterCreationPanel.OriginIconFallbackY,
                    CharacterCreationPanel.OriginIconFallbackSize, CharacterCreationPanel.OriginIconFallbackSize);
            }

            float textLeft = 52f;
            float badgeLeft = CharacterCreationPanel.ContentWidth - 34f;
            float textWidth = badgeLeft - 4f - textLeft;
            var title = MakeText(ctx, root.transform, "TitleText", option.Title,
                CharacterCreationPanel.OriginCardTitleFontSize, TextAlignmentOptions.MidlineLeft, false, UiTheme.Ink900);
            title.fontStyle = FontStyles.Bold;
            title.verticalAlignment = VerticalAlignmentOptions.Middle;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.raycastTarget = false;
            // Üç satır kartın yüzünde (3..67) kalır; açıklama 16 px için 20 px yükseklik
            // (19 px kutuda Ellipsis metni hiç çizmiyordu).
            PlaceFixed(title.gameObject, textLeft, 3f, textWidth, 24f);

            var desc = MakeText(ctx, root.transform, "DescText", option.Description,
                CharacterCreationPanel.OriginCardDescFontSize, TextAlignmentOptions.MidlineLeft, false, UiTheme.Hex("2D3E50"));
            desc.verticalAlignment = VerticalAlignmentOptions.Middle;
            desc.textWrappingMode = TextWrappingModes.NoWrap;
            desc.overflowMode = TextOverflowModes.Ellipsis;
            desc.raycastTarget = false;
            PlaceFixed(desc.gameObject, textLeft, 27f, textWidth, 20f);

            var bonus = MakeText(ctx, root.transform, "BonusText",
                CharacterOriginCatalog.FormatBonusEn(option.Id), CharacterCreationPanel.OriginCardBonusFontSize,
                TextAlignmentOptions.MidlineLeft, false, CharacterCreationPanel.OriginBonusColor);
            bonus.fontStyle = FontStyles.Bold;
            bonus.verticalAlignment = VerticalAlignmentOptions.Middle;
            bonus.textWrappingMode = TextWrappingModes.NoWrap;
            bonus.overflowMode = TextOverflowModes.Ellipsis;
            bonus.raycastTarget = false;
            PlaceFixed(bonus.gameObject, textLeft, 47f, textWidth, 20f);

            var badgeObj = Child(root.transform, "CheckBadge", typeof(RectTransform), typeof(Image));
            var badge = badgeObj.GetComponent<Image>();
            if (pill != null)
            {
                badge.sprite = pill;
                badge.type = Image.Type.Sliced;
                badge.pixelsPerUnitMultiplier = 2f;
            }
            badge.color = CharacterCreationPanel.OriginCheckBadgeColor;
            badge.raycastTarget = false;
            PlaceFixed(badgeObj, badgeLeft, 2f, 24f, 24f);

            var checkObj = Child(badgeObj.transform, "Checkmark", typeof(RectTransform), typeof(Image));
            var check = checkObj.GetComponent<Image>();
            Sprite checkSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/icon_checkmark.png");
            if (checkSprite == null) checkSprite = FindSprite(ctx, "icon_ai_shield_check_a", "star-medal");
            check.sprite = checkSprite;
            check.preserveAspect = true;
            check.color = CharacterCreationPanel.OriginCheckmarkColor;
            check.raycastTarget = false;
            PlaceFixed(checkObj, 3f, 3f, 18f, 18f);
            badgeObj.SetActive(false);
        }

        // Kart üstüne binen krem sekme kapsülü ("APPEARANCE", "BOSS PROFILE").
        private static void MakeCardTab(BuilderContext ctx, RectTransform card, string name, string label, float width)
        {
            var tab = MakePill(ctx, card, name);
            var rect = tab.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 0f);
            rect.sizeDelta = new Vector2(width, 44f);
            var text = MakeTextRole(ctx, tab.transform, "TabText", label, TextRole.H3,
                TextAlignmentOptions.Center, PanelVariant.Cream, UiTheme.Ink900);
            text.fontSize = 22f;
            text.characterSpacing = 2f;
            text.verticalAlignment = VerticalAlignmentOptions.Middle;
            StretchFull(text.rectTransform, 12f, 2f, -12f, -2f);
        }

        // INT-MENU (P12): krem kâğıt panel dokusu (1024x1024, 9-slice 80 px).
        // pixelsPerUnitMultiplier 2 → dilim 40 UI px; çerçeve çizgisi (kaynak
        // 51-71 px) kart kenarından ~25-35 px'te kalır, içerik (>=46 px) üstüne binmez.
        private static void ApplyCharacterPaperPanel(BuilderContext ctx, Image image)
        {
            if (image == null) return;
            Sprite paper = FindSprite(ctx, UiTheme.CharacterPaperPanelKey);
            if (paper == null) return;
            image.sprite = paper;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2f;
            image.color = Color.white;
        }

        // INT-MENU (P12): koyu lacivert kadife karakter kartı (3:4, 768x1024)
        // sabit doku olarak merkez panonun arkasına gerilir; yoksa Navy panel kalır.
        private static void ApplyCharacterCardPanel(BuilderContext ctx, Image image)
        {
            if (image == null) return;
            Sprite card = FindSprite(ctx, UiTheme.CharacterCardPanelKey);
            if (card == null) return;
            image.sprite = card;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = Color.white;
        }

        // BUG-10 / R-11: merkez pano. Katmanlar (Base ... Accessory) PreviewRoot
        // altında doğrudan Image çocuklarıdır (LayeredCharacterView alanları).
        private static void BuildCharacterPreview(BuilderContext ctx, CharacterCreationController controller, Transform root)
        {
            var previewRect = PanelRoot(ctx, root, "PreviewRoot", new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero, PanelVariant.Navy);
            ApplyCharacterCardPanel(ctx, previewRect.GetComponent<Image>());
            PlaceFixed(previewRect.gameObject, CharacterCreationPanel.PreviewX,
                CharacterCreationPanel.CardTop, CharacterCreationPanel.PreviewWidth,
                CharacterCreationPanel.CardHeight);
            var previewObj = previewRect.gameObject;

            // UI-G2: yumusak sahne vinyeti (kart kenarlari kararir, karakter
            // one cikar) + ustten sicak sahne isigi; illuzyon "studyo" hissi.
            Sprite vignette = FindSprite(ctx, "ui_vignette_a");
            if (vignette != null)
            {
                var vignetteObj = Child(previewRect, "PreviewVignette", typeof(RectTransform), typeof(Image));
                var vignetteImage = vignetteObj.GetComponent<Image>();
                vignetteImage.sprite = vignette;
                vignetteImage.color = CharacterCreationPanel.PreviewVignetteColor;
                vignetteImage.raycastTarget = false;
                AddRect(vignetteObj, previewRect, "PreviewVignette", Vector2.zero, Vector2.one,
                    new Vector2(-6f, -6f), new Vector2(6f, 6f));
            }
            Sprite radial = FindSprite(ctx, "ui_glow_radial_a");
            if (radial != null)
            {
                var stageObj = Child(previewRect, "StageGlow", typeof(RectTransform), typeof(Image));
                var stageImage = stageObj.GetComponent<Image>();
                stageImage.sprite = radial;
                stageImage.color = CharacterCreationPanel.StageGlowColor;
                stageImage.raycastTarget = false;
                PlaceTopLeft(stageObj.transform, 40f, 58f, 380f, 230f);
            }

            // INT-MENU (P12): ışıklı podyum/kaide sprite'ı (2:1). İsim levhası ve
            // karakter katmanları bundan sonra eklendiği için üstte kalır; eski
            // prosedürel podyum sprite yoksa aşağıda aynen kurulur.
            Sprite p12Podium = FindSprite(ctx, UiTheme.CharacterPodiumKey);
            if (p12Podium != null)
            {
                var podiumSpriteObj = Child(previewRect, "CharacterPodium", typeof(RectTransform), typeof(Image));
                var podiumSpriteImage = podiumSpriteObj.GetComponent<Image>();
                podiumSpriteImage.sprite = p12Podium;
                podiumSpriteImage.type = Image.Type.Simple;
                podiumSpriteImage.preserveAspect = false;
                podiumSpriteImage.color = Color.white;
                podiumSpriteImage.raycastTarget = false;
                Rect podiumRect = CharacterCreationPanel.PodiumSpriteRect();
                PlaceTopLeft(podiumSpriteObj.transform, podiumRect.x, podiumRect.y, podiumRect.width, podiumRect.height);
            }

            // FIX-19: podyum kartinin altinda girilen adi gosteren isim levhasi
            // (R-11'deki podyum kompozisyonu; ad aninda burada da gorunur).
            var namePlate = MakePill(ctx, previewRect, "PreviewNamePlate");
            namePlate.color = UiTheme.WithAlpha(UiTheme.Navy900, 0.6f);
            PlaceTopLeft(namePlate.transform, CharacterCreationPanel.PreviewNamePlateX,
                CharacterCreationPanel.PreviewNamePlateY, CharacterCreationPanel.PreviewNamePlateWidth,
                CharacterCreationPanel.PreviewNamePlateHeight);
            // WP-8 (V39): ust satir ad + takma ad, alt satir mekan adi — hepsi
            // Draft alanlarindan gelir (ozet satiriyla ayni bicimlendirici).
            var previewName = MakeText(ctx, previewRect, "PreviewNameText",
                CharacterCreationPanel.DefaultPlayerName, CharacterCreationPanel.PreviewNameFontSize,
                TextAlignmentOptions.Center, false, UiTheme.Light100);
            previewName.fontStyle = FontStyles.Bold;
            previewName.verticalAlignment = VerticalAlignmentOptions.Middle;
            previewName.textWrappingMode = TextWrappingModes.NoWrap;
            previewName.overflowMode = TextOverflowModes.Ellipsis;
            previewName.raycastTarget = false;
            PlaceTopLeft(previewName.transform, CharacterCreationPanel.PreviewNamePlateX,
                CharacterCreationPanel.PreviewNamePlateY + CharacterCreationPanel.PreviewNameTextTop,
                CharacterCreationPanel.PreviewNamePlateWidth, CharacterCreationPanel.PreviewNameTextHeight);
            var previewVenue = MakeText(ctx, previewRect, "PreviewVenueText", "",
                CharacterCreationPanel.PreviewVenueFontSize,
                TextAlignmentOptions.Center, false, CharacterCreationPanel.PreviewVenueTextColor);
            previewVenue.verticalAlignment = VerticalAlignmentOptions.Middle;
            previewVenue.textWrappingMode = TextWrappingModes.NoWrap;
            previewVenue.overflowMode = TextOverflowModes.Ellipsis;
            previewVenue.raycastTarget = false;
            PlaceTopLeft(previewVenue.transform, CharacterCreationPanel.PreviewNamePlateX,
                CharacterCreationPanel.PreviewNamePlateY + CharacterCreationPanel.PreviewVenueTextTop,
                CharacterCreationPanel.PreviewNamePlateWidth, CharacterCreationPanel.PreviewVenueTextHeight);

            if (p12Podium == null)
            {
                // UI-G2: podyum altinda zemin yansimasi — krem isik havuzu ve
                // altin yansima bandi (karakterin ayagi podyuma basar, yansima
                // asagi dogru yumusar).
                var floorSheen = MakePill(ctx, previewRect, "FloorSheen");
                floorSheen.color = CharacterCreationPanel.FloorSheenColor;
                PlaceTopLeft(floorSheen.transform, 34f, 566f, 392f, 40f);
                var reflection = MakePill(ctx, previewRect, "PodiumReflection");
                reflection.color = UiTheme.WithAlpha(UiTheme.Gold400, 0.10f);
                PlaceTopLeft(reflection.transform, 118f, 584f, 224f, 24f);

                // Altın podium (elips) + gölgesi.
                // R7: Podyum — arkada sicak isik halesi + altin halka, ustte parlak
                // altin basamak ve ayaklarin altinda temas golgesi.
                GameObject glowObj = Child(previewRect, "PodiumGlow", typeof(RectTransform), typeof(Image));
                Image glowImage = glowObj.GetComponent<Image>();
                Sprite radialSprite = FindSprite(ctx, "ui_glow_radial_a");
                if (radialSprite != null)
                {
                    glowImage.sprite = radialSprite;
                    glowImage.type = Image.Type.Simple;
                }
                else
                {
                    Sprite pillFallback = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
                    if (pillFallback != null)
                    {
                        glowImage.sprite = pillFallback;
                        glowImage.type = Image.Type.Sliced;
                    }
                }
                glowImage.color = UiTheme.WithAlpha(UiTheme.Gold400, 0.34f);
                glowImage.raycastTarget = false;
                // 716 px yuksek kartta karakter + podyum dikey ortalanir (+64 px).
                PlaceTopLeft(glowObj.transform, 40f, 444f, 380f, 176f);

                var podiumRing = MakePill(ctx, previewRect, "PodiumRing");
                podiumRing.color = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.78f);
                PlaceTopLeft(podiumRing.transform, 56f, 512f, 348f, 74f);
                var podiumShadow = MakePill(ctx, previewRect, "PodiumShadow");
                podiumShadow.color = UiTheme.WithAlpha(UiTheme.Navy900, 0.55f);
                PlaceTopLeft(podiumShadow.transform, 66f, 534f, 328f, 58f);
                var podiumBase = MakePill(ctx, previewRect, "PodiumBase");
                podiumBase.color = UiTheme.Gold500;
                PlaceTopLeft(podiumBase.transform, 72f, 522f, 316f, 58f);
                var podium = MakePill(ctx, previewRect, "Podium");
                podium.color = UiTheme.Gold400;
                PlaceTopLeft(podium.transform, 80f, 516f, 300f, 48f);
                var podiumTop = MakePill(ctx, previewRect, "PodiumHighlight");
                podiumTop.color = UiTheme.WithAlpha(UiTheme.Amber300, 0.9f);
                PlaceTopLeft(podiumTop.transform, 98f, 524f, 264f, 16f);

                var contactShadow = MakePill(ctx, previewRect, "PodiumContactShadow");
                contactShadow.color = UiTheme.WithAlpha(UiTheme.Hex("5A3A0A"), 0.42f);
                PlaceTopLeft(contactShadow.transform, 158f, 538f, 144f, 14f);
            }

            var view = previewObj.AddComponent<LayeredCharacterView>();

            string[] layerNames =
            {
                "Base", "Bottom", "Outfit", "Top", "Shoes",
                "Face", "Hair", "Hat", "Eyewear", "Accessory"
            };
            string[] imageFields =
            {
                "baseImage", "bottomImage", "outfitImage", "topImage", "shoesImage",
                "faceImage", "hairImage", "hatImage", "eyewearImage", "accessoryImage"
            };
            string[] defaultSprites =
            {
                "chr_player_m_body_base", null, "chr_player_m_outfit_01", null, null,
                "chr_player_face_01", "chr_player_m_hair_01", null, null, null
            };
            // UI-G2: karakter katmanlari "CharacterRig" altinda toplanir; kok
            // olcegi hafif nefes animasyonuyla oynar (pivot ayak hizasinda,
            // karakter podyumdan kopmaz). Katman yerlesimi degismez.
            var rigObj = Child(previewObj.transform, "CharacterRig", typeof(RectTransform));
            var rigRect = rigObj.GetComponent<RectTransform>();
            rigRect.anchorMin = Vector2.zero;
            rigRect.anchorMax = Vector2.one;
            rigRect.offsetMin = Vector2.zero;
            rigRect.offsetMax = Vector2.zero;
            rigRect.pivot = new Vector2(0.5f, 0.18f);
            rigObj.AddComponent<UiIdleBreath>();

            var images = new Image[layerNames.Length];
            for (int i = 0; i < layerNames.Length; i++)
            {
                var layerObj = Child(rigObj.transform, layerNames[i], typeof(RectTransform), typeof(Image));
                var rect = layerObj.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                // R7: 716 kart icinde 348x460 (tam 3:4) katman alani: ust 120,
                // alt 136 — ayak tabani podyum ust yuzeyinin (y~540) ortasina
                // basar, havada asili kalmaz.
                rect.offsetMin = new Vector2(56f, 136f);
                rect.offsetMax = new Vector2(-56f, -120f);
                var image = layerObj.GetComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                if (defaultSprites[i] != null)
                {
                    Sprite sprite = FindSprite(ctx, defaultSprites[i]);
                    if (sprite != null) image.sprite = sprite;
                }
                images[i] = image;
            }

            var appearanceSet = AssetDatabase.LoadAssetAtPath<CharacterAppearanceSet>(
                "Assets/_Project/ScriptableObjects/CharacterAppearance/appearance_set_wave1.asset");
            if (appearanceSet == null)
            {
                Debug.LogWarning("[SceneBuilder] CharacterAppearanceSet bulunamadi; onizleme baz/yuz katmansiz kurulur.");
            }
            SetSerializedRef(view, "appearanceSet", appearanceSet);
            for (int i = 0; i < layerNames.Length; i++)
            {
                SetSerializedRef(view, imageFields[i], images[i]);
            }

            if (controller != null)
            {
                SetSerializedRef(controller, "previewView", view);
                Outfit[] outfits = LoadOutfitAssets();
                var serialized = new SerializedObject(controller);
                SerializedProperty property = serialized.FindProperty("outfitAssets");
                if (property != null && property.isArray)
                {
                    property.arraySize = outfits.Length;
                    for (int i = 0; i < outfits.Length; i++)
                    {
                        property.GetArrayElementAtIndex(i).objectReferenceValue = outfits[i];
                    }
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                else
                {
                    Debug.LogWarning("[SceneBuilder] CharacterCreationController.outfitAssets alani bulunamadi.");
                }
            }
        }

        private static Outfit[] LoadOutfitAssets()
        {
            string[] guids = AssetDatabase.FindAssets("t:Outfit", new[] { "Assets/_Project/ScriptableObjects/Outfits" });
            var assets = new List<Outfit>();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var outfit = AssetDatabase.LoadAssetAtPath<Outfit>(path);
                if (outfit != null) assets.Add(outfit);
            }
            assets.Sort(delegate (Outfit a, Outfit b) { return string.Compare(a.name, b.name, StringComparison.Ordinal); });
            return assets.ToArray();
        }

        // Sağ krem kart içinde etiket + krem-beyaz input satırı (FIX-19: 44 px,
        // koken kartlarina yer acmak icin sikistirildi; satir araligi 76 px).
        private static void MakeIdentityRow(BuilderContext ctx, Transform section, string inputName, string label, float y)
        {
            var rowLabel = MakeTextRole(ctx, section, inputName + "Label", label, TextRole.HudLabel,
                TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink600);
            rowLabel.fontSize = 18f;
            rowLabel.characterSpacing = 2f;
            rowLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceFixed(rowLabel.gameObject, CharacterCreationPanel.RightContentLeft, y,
                CharacterCreationPanel.ContentWidth, CharacterCreationPanel.IdentityLabelHeight);
            var inputObj = Child(section, inputName, typeof(RectTransform), typeof(Image));
            PlaceFixed(inputObj, CharacterCreationPanel.RightContentLeft,
                y + CharacterCreationPanel.IdentityInputOffsetY,
                CharacterCreationPanel.ContentWidth, CharacterCreationPanel.IdentityInputHeight);
            var bgImage = inputObj.GetComponent<Image>();
            bgImage.color = UiTheme.Hex("FFFFFF");
            var input = inputObj.AddComponent<TMP_InputField>();
            input.targetGraphic = bgImage;
            input.caretColor = UiTheme.Ink900;
            input.selectionColor = UiTheme.WithAlpha(UiTheme.Gold400, 0.55f);
            var textObj = Child(inputObj.transform, "Text", typeof(RectTransform));
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(14f, 2f);
            textRect.offsetMax = new Vector2(-14f, -2f);
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 21f;
            tmp.color = UiTheme.Ink900;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            ApplyFont(tmp, ctx.BodySemiBoldFont ?? ctx.BodyFont);
            input.textComponent = tmp;
        }

        // W2b: kiyafet magazasi. Kok aktif kalir; ic panel (ShopPanel) +
        // karartma bileşen Awake'inde gizlenir. Sol-alt "Wardrobe" dugmesi
        // Plan panelinin disinda, kokun cocugudur (HA'nin Plan icine koyulan
        // dugmeleriyle cakismaz). Onizleme oyuncunun cinsiyet baz gorunumune
        // katmanli olarak giydirilir (LayeredCharacterView).
        private static void BuildWardrobeShopPanel(BuilderContext ctx, Transform root)
        {
            var panelComponent = root.gameObject.AddComponent<WardrobeShopPanel>();
            AddModalDim(root);
            SetModalDimAlpha(root, 0.72f);
            // FIX-9 (VP8-09): 1280x820 panel (y 130..950). Oranlar
            // WardrobeShopPanel sabitlerinden gelir; 1920x1080 sinir kutusu
            // testi ayni dikdortgenleri dogrular.
            float panelWidth = WardrobeShopPanel.PanelWidth;
            float panelHeight = WardrobeShopPanel.PanelHeight;
            var panel = PanelRoot(ctx, root, "ShopPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-panelWidth * 0.5f, -panelHeight * 0.5f),
                new Vector2(panelWidth * 0.5f, panelHeight * 0.5f), PanelVariant.Navy);
            AddModalHeader(ctx, panel, "WARDROBE", "icon_ai_event_vipstar_a", false);
            TextMeshProUGUI shopTitle = UiLookup.FindText(panel, "TitleText");
            if (shopTitle != null)
            {
                shopTitle.color = UiTheme.Light100;
                shopTitle.fontSize = 30f;
                shopTitle.enableAutoSizing = true;
                shopTitle.fontSizeMax = 30f;
                shopTitle.fontSizeMin = 20f;
                shopTitle.textWrappingMode = TextWrappingModes.NoWrap;
                shopTitle.overflowMode = TextOverflowModes.Ellipsis;
                RectTransform titleRect = shopTitle.rectTransform;
                titleRect.anchorMin = new Vector2(0f, 0f);
                titleRect.anchorMax = new Vector2(1f, 1f);
                // UI-G1: başlık şeridinin sağı kategori sekmelerine ayrılır.
                titleRect.offsetMin = new Vector2(64f, 4f);
                titleRect.offsetMax = new Vector2(-938f, -4f);
            }

            // UI-G1: başlık şeridinde ikonlu kategori sekmeleri (butik vitrini
            // bölümleri). Sekme ikonları ve etiketleri WardrobeShopPanel
            // tarafından çalışma anında çizilir (runtime ikon seti).
            float tabsTotal = WardrobeShopPanel.CategoryTabCount * WardrobeShopPanel.CategoryTabWidth
                + (WardrobeShopPanel.CategoryTabCount - 1) * WardrobeShopPanel.CategoryTabGap;
            float tabsX = WardrobeShopPanel.CloseButtonX - 10f - tabsTotal;
            for (int i = 0; i < WardrobeShopPanel.CategoryTabCount; i++)
            {
                var category = (ShopCategory)i;
                Button tabButton = MakeButton(ctx, panel, WardrobeShopPanel.CategoryTabName(category),
                    WardrobeShopPanel.CategoryLabel(category), WardrobeShopPanel.CategoryTabFontSize);
                PlacePanelRect(tabButton.gameObject, tabsX + i * (WardrobeShopPanel.CategoryTabWidth
                    + WardrobeShopPanel.CategoryTabGap), 20f,
                    WardrobeShopPanel.CategoryTabWidth, WardrobeShopPanel.CategoryTabHeight);
            }

            // Ust satir: Prestige + Cash (sol) · Quality cipi (sag). FIX-22 / VP10-08:
            // sag kenar metinleri ContentRight (panel dışından 52 px, görünür altın
            // çizgiden >=24 px içeride) hizasında biter; "Quality: Standard" kesilmez.
            var prestigeTextObj = MakeText(ctx, panel, "PrestigeText", "", WardrobeShopPanel.PrestigeFontSize,
                TextAlignmentOptions.Left, false, UiTheme.Light100);
            ApplyFont(prestigeTextObj, ctx.BodySemiBoldFont ?? ctx.BodyFont);
            prestigeTextObj.verticalAlignment = VerticalAlignmentOptions.Middle;
            prestigeTextObj.textWrappingMode = TextWrappingModes.NoWrap;
            prestigeTextObj.overflowMode = TextOverflowModes.Ellipsis;
            prestigeTextObj.enableAutoSizing = true;
            prestigeTextObj.fontSizeMax = WardrobeShopPanel.PrestigeFontSize;
            prestigeTextObj.fontSizeMin = WardrobeShopPanel.PrestigeFontSizeMin;
            PlacePanelText(prestigeTextObj.transform, WardrobeShopPanel.PrestigeX, WardrobeShopPanel.SummaryTop,
                WardrobeShopPanel.PrestigeWidth, WardrobeShopPanel.SummaryHeight);

            var qualityTextObj = MakeText(ctx, panel, "QualityText", "Quality: Standard",
                WardrobeShopPanel.QualityFontSize, TextAlignmentOptions.Right, false, UiTheme.Gold400);
            ApplyFont(qualityTextObj, ctx.BodyBoldFont ?? ctx.BodyFont);
            qualityTextObj.verticalAlignment = VerticalAlignmentOptions.Middle;
            qualityTextObj.textWrappingMode = TextWrappingModes.NoWrap;
            qualityTextObj.overflowMode = TextOverflowModes.Ellipsis;
            qualityTextObj.enableAutoSizing = true;
            qualityTextObj.fontSizeMax = WardrobeShopPanel.QualityFontSize;
            qualityTextObj.fontSizeMin = WardrobeShopPanel.QualityFontSizeMin;
            PlacePanelText(qualityTextObj.transform, WardrobeShopPanel.QualityX, WardrobeShopPanel.SummaryTop,
                WardrobeShopPanel.QualityWidth, WardrobeShopPanel.SummaryHeight);

            // Sol: 7 tam satirlik kaydirma alani (RectMask2D viewport + scrollbar).
            var viewportObj = Child(panel, "ListViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportObj.GetComponent<Image>().color = new Color(0.055f, 0.075f, 0.115f, 0.92f);
            PlacePanelRect(viewportObj, WardrobeShopPanel.ViewportX, WardrobeShopPanel.ViewportTop,
                WardrobeShopPanel.ViewportWidth, WardrobeShopPanel.ViewportHeight);
            var contentObj = Child(viewportObj.transform, "ListContent", typeof(RectTransform));
            var contentRect = contentObj.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.offsetMin = new Vector2(0f, -1100f);
            contentRect.offsetMax = Vector2.zero;
            var vlg = contentObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(0, 0, (int)WardrobeShopPanel.ListPadding, (int)WardrobeShopPanel.ListPadding);
            vlg.spacing = WardrobeShopPanel.RowSpacing;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childAlignment = TextAnchor.UpperCenter;
            var listScroll = viewportObj.AddComponent<ScrollRect>();
            listScroll.content = contentRect;
            listScroll.viewport = viewportObj.GetComponent<RectTransform>();
            listScroll.horizontal = false;
            listScroll.vertical = true;
            listScroll.movementType = ScrollRect.MovementType.Clamped;
            listScroll.scrollSensitivity = 28f;
            listScroll.verticalNormalizedPosition = 1f;

            var scrollbarObj = Child(panel, "ListScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            var scrollbarTrack = scrollbarObj.GetComponent<Image>();
            scrollbarTrack.color = new Color(0.11f, 0.16f, 0.23f, 0.85f);
            PlacePanelRect(scrollbarObj, WardrobeShopPanel.ScrollbarX, WardrobeShopPanel.ViewportTop,
                WardrobeShopPanel.ScrollbarWidth, WardrobeShopPanel.ViewportHeight);
            var handleObj = Child(scrollbarObj.transform, "Handle", typeof(RectTransform), typeof(Image));
            var handleImage = handleObj.GetComponent<Image>();
            Sprite pillSprite = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
            if (pillSprite != null)
            {
                handleImage.sprite = pillSprite;
                handleImage.type = Image.Type.Sliced;
            }
            handleImage.color = UiTheme.GoldBorder;
            var handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;
            var scrollbar = scrollbarObj.GetComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handleImage;
            scrollbar.size = 0.58f;
            scrollbar.transition = Selectable.Transition.ColorTint;
            scrollbar.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.12f, 1.10f, 1.04f, 1f),
                pressedColor = new Color(0.90f, 0.86f, 0.78f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            listScroll.verticalScrollbar = scrollbar;
            listScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            var hintObj = MakeText(ctx, panel, "ScrollHintText", "", WardrobeShopPanel.ScrollHintFontSize,
                TextAlignmentOptions.Left, false, UiTheme.Light400);
            hintObj.verticalAlignment = VerticalAlignmentOptions.Middle;
            hintObj.textWrappingMode = TextWrappingModes.NoWrap;
            hintObj.overflowMode = TextOverflowModes.Ellipsis;
            hintObj.enableAutoSizing = true;
            hintObj.fontSizeMax = WardrobeShopPanel.ScrollHintFontSize;
            hintObj.fontSizeMin = WardrobeShopPanel.ScrollHintFontSizeMin;
            PlacePanelText(hintObj.transform, WardrobeShopPanel.ViewportX + 4f, WardrobeShopPanel.ScrollHintTop,
                WardrobeShopPanel.ScrollHintWidth, 24f);

            // Sag: prova sahnesi (ayna + spot + zemin) + secili parca detay karti.
            var previewCard = MakeNavySubCard(ctx, panel, "PreviewRoot", UiTheme.Hex("162132"));
            previewCard.raycastTarget = false;
            PlacePanelRect(previewCard.gameObject, WardrobeShopPanel.PreviewX, WardrobeShopPanel.PreviewTop,
                WardrobeShopPanel.PreviewWidth, WardrobeShopPanel.PreviewHeight);
            BuildWardrobeStage(ctx, previewCard.transform);
            BuildWardrobePreview(ctx, panelComponent, previewCard.transform);

            var previewLabel = MakeText(ctx, previewCard.transform, "PreviewLabel", "FITTING ROOM", 16f,
                TextAlignmentOptions.Center, false, UiTheme.Gold400);
            previewLabel.textWrappingMode = TextWrappingModes.NoWrap;
            previewLabel.overflowMode = TextOverflowModes.Ellipsis;
            previewLabel.enableAutoSizing = true;
            previewLabel.fontSizeMax = 16f;
            previewLabel.fontSizeMin = 14f;
            Rect previewPlate = WardrobeShopPanel.PreviewPlateScreenRect();
            PlacePanelRect(previewLabel.gameObject, previewPlate.x - WardrobeShopPanel.PanelScreenX
                - WardrobeShopPanel.PreviewX, previewPlate.y - WardrobeShopPanel.PanelScreenY
                - WardrobeShopPanel.PreviewTop, previewPlate.width, previewPlate.height);

            var detailCard = MakeNavySubCard(ctx, panel, "DetailCard", UiTheme.Hex("1C2D3F"));
            detailCard.raycastTarget = false;
            PlacePanelRect(detailCard.gameObject, WardrobeShopPanel.DetailX, WardrobeShopPanel.DetailTop,
                WardrobeShopPanel.DetailWidth, WardrobeShopPanel.DetailHeight);
            BuildWardrobeDetailCard(ctx, detailCard.transform);

            float buyX = WardrobeShopPanel.PreviewX;
            var buyButton = MakeButton(ctx, panel, "BuyButton", "Buy", WardrobeShopPanel.ButtonFontSize, ButtonVariant.Success);
            PlacePanelRect(buyButton.gameObject, buyX, WardrobeShopPanel.ButtonTop,
                WardrobeShopPanel.ButtonWidth, WardrobeShopPanel.ButtonHeight);
            AddButtonIcon(ctx, buyButton, UiTheme.HudCashIconKey, UiTheme.Ink900,
                WardrobeShopPanel.ButtonIconSize, WardrobeShopPanel.ButtonIconX,
                WardrobeShopPanel.ButtonTextRightPad);
            var equipButton = MakeButton(ctx, panel, "EquipButton", "Wear", WardrobeShopPanel.ButtonFontSize, ButtonVariant.Secondary);
            PlacePanelRect(equipButton.gameObject, buyX + WardrobeShopPanel.ButtonWidth + WardrobeShopPanel.ButtonGap,
                WardrobeShopPanel.ButtonTop, WardrobeShopPanel.ButtonWidth, WardrobeShopPanel.ButtonHeight);
            AddButtonIcon(ctx, equipButton, UiTheme.HudTrustHighIconKey, UiTheme.Ink900,
                WardrobeShopPanel.ButtonIconSize, WardrobeShopPanel.ButtonIconX,
                WardrobeShopPanel.ButtonTextRightPad);
            var unequipButton = MakeButton(ctx, panel, "UnequipButton", "Remove", WardrobeShopPanel.ButtonFontSize, ButtonVariant.Danger);
            PlacePanelRect(unequipButton.gameObject,
                buyX + 2f * (WardrobeShopPanel.ButtonWidth + WardrobeShopPanel.ButtonGap),
                WardrobeShopPanel.ButtonTop, WardrobeShopPanel.ButtonWidth, WardrobeShopPanel.ButtonHeight);
            AddButtonIcon(ctx, unequipButton, "icon_ai_event_trash_a", UiTheme.Cream100,
                WardrobeShopPanel.ButtonIconSize, WardrobeShopPanel.ButtonIconX,
                WardrobeShopPanel.ButtonTextRightPad);

            var closeButton = MakeButton(ctx, panel, "CloseButton", "Close", 22f, ButtonVariant.Secondary);
            PlacePanelRect(closeButton.gameObject, WardrobeShopPanel.CloseButtonX, WardrobeShopPanel.CloseButtonTop,
                WardrobeShopPanel.CloseButtonWidth, WardrobeShopPanel.CloseButtonHeight);

            // Sol-alt acma dugmesi (panel kapaliyken gorevde; acikken de kapatir).
            // Y=256: Necmi ogretici balonu sol altta 24..844 x, 24..248 y bandini
            // kaplar (TutorialController); dugme balonun ustunde kalir / balon
            // gorunurken de tiklanabilir olur.
            var opener = MakeButton(ctx, root, "WardrobeButton", "Wardrobe", 22f);
            var openerRect = opener.GetComponent<RectTransform>();
            openerRect.anchorMin = Vector2.zero;
            openerRect.anchorMax = Vector2.zero;
            openerRect.pivot = Vector2.zero;
            openerRect.anchoredPosition = new Vector2(16f, 256f);
            openerRect.sizeDelta = new Vector2(170f, 46f);
        }

        // Panel-ici yerlesim: sol ustten (anchor 0,1) x/top olculu dikdortgen.
        private static void PlacePanelText(Transform child, float x, float top, float width, float height)
        {
            PlacePanelRect(child.gameObject, x, top, width, height);
        }

        private static void PlacePanelRect(GameObject obj, float x, float top, float width, float height)
        {
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        // FIX-9: kendi modallerimizin karartmasini biraz daha koyu tutar
        // (arka plan plan paneli/toast sizmasin diye %72).
        private static void SetModalDimAlpha(Transform root, float alpha)
        {
            if (root == null) return;
            Transform dim = root.Find("ModalDim");
            if (dim == null) return;
            Image image = dim.GetComponent<Image>();
            if (image == null) return;
            Color color = image.color;
            color.a = alpha;
            image.color = color;
        }

        // UI-G1: prova sahnesi — ayna çerçevesi, spot ışığı halkası ve
        // karakter zemini. Düz koyu kutu yerine "prova odası" hissi verir.
        private static void BuildWardrobeStage(BuilderContext ctx, Transform card)
        {
            // Geniş altın spot parıltısı (karakterin arkasında).
            var glowObj = Child(card, "StageGlow", typeof(RectTransform), typeof(Image));
            PlacePanelRect(glowObj, 10f, 8f, WardrobeShopPanel.PreviewWidth - 20f, 430f);
            var glow = glowObj.GetComponent<Image>();
            Sprite glowSprite = FindSprite(ctx, "ui_glow_radial_a", "ui_glow_edge_a");
            if (glowSprite != null)
            {
                glow.sprite = glowSprite;
                glow.type = Image.Type.Simple;
            }
            glow.color = new Color(UiTheme.Gold400.r, UiTheme.Gold400.g, UiTheme.Gold400.b, 0.16f);
            glow.raycastTarget = false;

            // Ayna içi: soğuk lacivert cam.
            var mirror = MakeNavySubCard(ctx, card, "MirrorInterior", UiTheme.Hex("0E1B2A"));
            mirror.raycastTarget = false;
            PlacePanelRect(mirror.gameObject, 18f, WardrobeShopPanel.MirrorTop,
                WardrobeShopPanel.MirrorWidth, WardrobeShopPanel.MirrorHeight);

            // Krem-altın ayna çerçevesi (4 ince çubuk).
            float frameTop = WardrobeShopPanel.MirrorTop;
            float frameBottom = WardrobeShopPanel.MirrorTop + WardrobeShopPanel.MirrorHeight + 3f;
            AddStageBar(card, "MirrorTop", 15f, frameTop - 4f, WardrobeShopPanel.MirrorWidth + 6f, 3f);
            AddStageBar(card, "MirrorBottom", 15f, frameBottom, WardrobeShopPanel.MirrorWidth + 6f, 3f);
            AddStageBar(card, "MirrorLeft", 15f, frameTop - 4f, 3f, WardrobeShopPanel.MirrorHeight + 7f);
            AddStageBar(card, "MirrorRight", 18f + WardrobeShopPanel.MirrorWidth, frameTop - 4f, 3f,
                WardrobeShopPanel.MirrorHeight + 7f);

            // Zemin: koyu oval podyum + altın ışık havuzu.
            var floor = Child(card, "StageFloor", typeof(RectTransform), typeof(Image));
            PlacePanelRect(floor, 28f, WardrobeShopPanel.FloorTop, WardrobeShopPanel.FloorWidth,
                WardrobeShopPanel.FloorHeight);
            var floorImage = floor.GetComponent<Image>();
            ApplyPillStyle(ctx, floorImage, UiTheme.Hex("0B1522"));
            floorImage.color = UiTheme.Hex("0B1522");
            floorImage.raycastTarget = false;

            var pool = Child(card, "StagePool", typeof(RectTransform), typeof(Image));
            PlacePanelRect(pool, 62f, WardrobeShopPanel.FloorTop + 8f, 176f, 18f);
            var poolImage = pool.GetComponent<Image>();
            ApplyPillStyle(ctx, poolImage, UiTheme.Gold400);
            poolImage.color = new Color(UiTheme.Gold400.r, UiTheme.Gold400.g, UiTheme.Gold400.b, 0.22f);
            poolImage.raycastTarget = false;
        }

        private static void AddStageBar(Transform card, string name, float x, float top, float width, float height)
        {
            var bar = Child(card, name, typeof(RectTransform), typeof(Image));
            PlacePanelRect(bar, x, top, width, height);
            var image = bar.GetComponent<Image>();
            image.color = UiTheme.GoldBorder;
            image.raycastTarget = false;
        }

        // UI-G1: detay kartı — ad, parça çipi, büyük altın prestij sayısı,
        // coin ikonlu fiyat, sahiplik durumu ve açıklama. Metinler panel
        // tarafından Refresh'te doldurulur (DetailNameText vb.).
        private static void BuildWardrobeDetailCard(BuilderContext ctx, Transform card)
        {
            const float padX = WardrobeShopPanel.DetailPadX;
            float innerWidth = WardrobeShopPanel.DetailInnerWidth;

            var slotChip = Child(card, "DetailSlotChip", typeof(RectTransform), typeof(Image));
            PlacePanelRect(slotChip, padX, WardrobeShopPanel.DetailSlotTop, 84f, 24f);
            ApplyPillStyle(ctx, slotChip.GetComponent<Image>(), UiTheme.Hex("152232"));
            slotChip.GetComponent<Image>().color = UiTheme.Hex("152232");
            slotChip.GetComponent<Image>().raycastTarget = false;
            var slotText = MakeText(ctx, slotChip.transform, "DetailSlotText", "SUIT", 16f,
                TextAlignmentOptions.Center, false, UiTheme.Gold400);
            ApplyFont(slotText, ctx.BodyBoldFont ?? ctx.BodyFont);
            slotText.textWrappingMode = TextWrappingModes.NoWrap;
            slotText.overflowMode = TextOverflowModes.Ellipsis;
            slotText.enableAutoSizing = true;
            slotText.fontSizeMax = 16f;
            slotText.fontSizeMin = 14f;
            PlacePanelRect(slotText.gameObject, 0f, 0f, 84f, 24f);

            var nameText = MakeText(ctx, card, "DetailNameText", "", WardrobeShopPanel.DetailNameFontSize,
                TextAlignmentOptions.TopLeft, true, UiTheme.Light100);
            ApplyFont(nameText, ctx.BodyBoldFont ?? ctx.BodyFont);
            nameText.textWrappingMode = TextWrappingModes.Normal;
            nameText.overflowMode = TextOverflowModes.Ellipsis;
            nameText.enableAutoSizing = true;
            nameText.fontSizeMax = WardrobeShopPanel.DetailNameFontSize;
            nameText.fontSizeMin = 16f;
            nameText.verticalAlignment = VerticalAlignmentOptions.Top;
            nameText.lineSpacing = -6f;
            PlacePanelRect(nameText.gameObject, padX, WardrobeShopPanel.DetailNameTop, innerWidth,
                WardrobeShopPanel.DetailNameHeight);

            AddStageBar(card, "DetailDividerA", padX, WardrobeShopPanel.DetailDividerATop, innerWidth, 1f);

            var prestigeValue = MakeText(ctx, card, "DetailPrestigeValueText", "", 40f,
                TextAlignmentOptions.Left, true, UiTheme.Gold400);
            ApplyFont(prestigeValue, ctx.BodyBoldFont ?? ctx.BodyFont);
            prestigeValue.textWrappingMode = TextWrappingModes.NoWrap;
            prestigeValue.overflowMode = TextOverflowModes.Ellipsis;
            prestigeValue.enableAutoSizing = true;
            prestigeValue.fontSizeMax = WardrobeShopPanel.DetailPrestigeValueFontSize;
            prestigeValue.fontSizeMin = 24f;
            PlacePanelRect(prestigeValue.gameObject, padX, WardrobeShopPanel.DetailPrestigeTop, innerWidth, 48f);

            var prestigeLabel = MakeText(ctx, card, "DetailPrestigeLabelText", "PRESTIGE", 16f,
                TextAlignmentOptions.Left, false, UiTheme.Light400);
            prestigeLabel.textWrappingMode = TextWrappingModes.NoWrap;
            prestigeLabel.overflowMode = TextOverflowModes.Ellipsis;
            prestigeLabel.enableAutoSizing = true;
            prestigeLabel.fontSizeMax = WardrobeShopPanel.DetailPrestigeLabelFontSize;
            prestigeLabel.fontSizeMin = 14f;
            PlacePanelRect(prestigeLabel.gameObject, padX, WardrobeShopPanel.DetailPrestigeLabelTop, innerWidth, 18f);

            var coin = Child(card, "DetailCoinIcon", typeof(RectTransform), typeof(Image));
            PlacePanelRect(coin, padX, WardrobeShopPanel.DetailPriceTop + 4f, 20f, 20f);
            var coinImage = coin.GetComponent<Image>();
            Sprite cashSprite = FindSprite(ctx, UiTheme.HudCashIconKey);
            if (cashSprite != null)
            {
                coinImage.sprite = cashSprite;
                coinImage.preserveAspect = true;
                coinImage.color = Color.white;
            }
            coinImage.raycastTarget = false;

            var priceText = MakeText(ctx, card, "DetailPriceText", "", WardrobeShopPanel.DetailPriceFontSize,
                TextAlignmentOptions.Left, true, UiTheme.Cream100);
            ApplyFont(priceText, ctx.BodyBoldFont ?? ctx.BodyFont);
            priceText.textWrappingMode = TextWrappingModes.NoWrap;
            priceText.overflowMode = TextOverflowModes.Ellipsis;
            priceText.enableAutoSizing = true;
            priceText.fontSizeMax = WardrobeShopPanel.DetailPriceFontSize;
            priceText.fontSizeMin = 16f;
            PlacePanelRect(priceText.gameObject, padX + 26f, WardrobeShopPanel.DetailPriceTop, innerWidth - 26f, 28f);

            var statusText = MakeText(ctx, card, "DetailStatusText", "", 16f,
                TextAlignmentOptions.Left, false, UiTheme.ModalBodyText);
            statusText.textWrappingMode = TextWrappingModes.Normal;
            statusText.overflowMode = TextOverflowModes.Ellipsis;
            statusText.enableAutoSizing = true;
            statusText.fontSizeMax = 16f;
            statusText.fontSizeMin = 14f;
            PlacePanelRect(statusText.gameObject, padX, WardrobeShopPanel.DetailStatusTop, innerWidth,
                WardrobeShopPanel.DetailStatusHeight);

            AddStageBar(card, "DetailDividerB", padX, WardrobeShopPanel.DetailDividerBTop, innerWidth, 1f);

            var descText = MakeText(ctx, card, "DetailDescText", "", WardrobeShopPanel.DetailDescFontSize,
                TextAlignmentOptions.TopLeft, false, UiTheme.Light400);
            descText.textWrappingMode = TextWrappingModes.Normal;
            descText.overflowMode = TextOverflowModes.Ellipsis;
            descText.enableAutoSizing = true;
            descText.fontSizeMax = WardrobeShopPanel.DetailDescFontSize;
            descText.fontSizeMin = 14f;
            descText.verticalAlignment = VerticalAlignmentOptions.Top;
            PlacePanelRect(descText.gameObject, padX, WardrobeShopPanel.DetailDescTop, innerWidth,
                WardrobeShopPanel.DetailListHintTop - WardrobeShopPanel.DetailDescTop - 4f);

            // V46: seçili satır listeden kaydırılınca detay kartında mini etiket.
            var listHintText = MakeText(ctx, card, "DetailListHintText", "",
                WardrobeShopPanel.DetailListHintFontSize, TextAlignmentOptions.TopLeft, false, UiTheme.Gold400);
            listHintText.textWrappingMode = TextWrappingModes.Normal;
            listHintText.overflowMode = TextOverflowModes.Ellipsis;
            listHintText.enableAutoSizing = true;
            listHintText.fontSizeMax = WardrobeShopPanel.DetailListHintFontSize;
            listHintText.fontSizeMin = WardrobeShopPanel.DetailListHintFontSizeMin;
            listHintText.verticalAlignment = VerticalAlignmentOptions.Top;
            PlacePanelRect(listHintText.gameObject, padX, WardrobeShopPanel.DetailListHintTop, innerWidth,
                WardrobeShopPanel.DetailListHintHeight);

            // HCI18-26: Prestige/Quality kısa açıklaması (detay kartı altı; mini etiketin altında).
            var prestigeHelp = MakeText(ctx, card, "DetailPrestigeHelpText",
                WardrobeShopPanel.PrestigeHelpText, WardrobeShopPanel.DetailPrestigeHelpFontSize,
                TextAlignmentOptions.TopLeft, false, UiTheme.Light400);
            prestigeHelp.textWrappingMode = TextWrappingModes.Normal;
            prestigeHelp.overflowMode = TextOverflowModes.Ellipsis;
            prestigeHelp.enableAutoSizing = true;
            prestigeHelp.fontSizeMax = WardrobeShopPanel.DetailPrestigeHelpFontSize;
            prestigeHelp.fontSizeMin = WardrobeShopPanel.DetailPrestigeHelpFontSizeMin;
            prestigeHelp.verticalAlignment = VerticalAlignmentOptions.Top;
            PlacePanelRect(prestigeHelp.gameObject, padX, WardrobeShopPanel.DetailPrestigeHelpTop, innerWidth,
                WardrobeShopPanel.DetailPrestigeHelpHeight);

            // Eski tek metin detayı (sahne eski kurulduysa yedek olarak kalır).
            var legacy = MakeText(ctx, card, "DetailText", "", WardrobeShopPanel.DetailFontSize,
                TextAlignmentOptions.TopLeft, false, UiTheme.Light100);
            legacy.richText = true;
            legacy.textWrappingMode = TextWrappingModes.Normal;
            legacy.overflowMode = TextOverflowModes.Ellipsis;
            PlacePanelRect(legacy.gameObject, padX, WardrobeShopPanel.DetailDescTop, innerWidth, 170f);
            legacy.gameObject.SetActive(false);
        }

        // Butona sol tarafta ikon ekler ve etiketi sağa kaydırır.
        private static void AddButtonIcon(BuilderContext ctx, Button button, string spriteKey, Color color,
            float size, float iconX = 14f, float labelRightPad = 10f)
        {
            if (button == null) return;
            Sprite sprite = FindSprite(ctx, spriteKey);
            if (sprite == null) return;
            var iconObj = Child(button.transform, "Icon", typeof(RectTransform), typeof(Image));
            var iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(iconX, 0f);
            iconRect.sizeDelta = new Vector2(size, size);
            var iconImage = iconObj.GetComponent<Image>();
            iconImage.sprite = sprite;
            iconImage.preserveAspect = true;
            iconImage.color = color;
            iconImage.raycastTarget = false;

            Transform label = button.transform.Find("Label");
            if (label != null)
            {
                var labelRect = label.GetComponent<RectTransform>();
                labelRect.offsetMin = new Vector2(iconX + size + 8f, labelRect.offsetMin.y);
                labelRect.offsetMax = new Vector2(-labelRightPad, labelRect.offsetMax.y);
                var labelText = label.GetComponent<TextMeshProUGUI>();
                if (labelText != null)
                {
                    labelText.characterSpacing = 0.5f;
                    labelText.fontSizeMin = 16f;
                }
            }
        }

        // Magaza prova onizlemesi: CharacterCreation onizlemesiyle ayni katman
        // Image duzeni; panelin outfitAssets + previewView alanlari doldurulur.
        private static void BuildWardrobePreview(BuilderContext ctx, WardrobeShopPanel shopPanel, Transform previewRoot)
        {
            // UI-G1: karakter ayna sahnesinin içinde, kartın ortasında ve
            // öncekinden ~%25 daha büyük durur (şeffaf sprite payı taşar).
            var character = Child(previewRoot, "Character", typeof(RectTransform));
            PlacePanelRect(character, (WardrobeShopPanel.PreviewWidth - WardrobeShopPanel.StageCharacterWidth) * 0.5f,
                WardrobeShopPanel.StageCharacterTop, WardrobeShopPanel.StageCharacterWidth,
                WardrobeShopPanel.StageCharacterHeight);
            var view = character.AddComponent<LayeredCharacterView>();

            string[] layerNames =
            {
                "Base", "Bottom", "Outfit", "Top", "Shoes",
                "Face", "Hair", "Hat", "Eyewear", "Accessory"
            };
            string[] imageFields =
            {
                "baseImage", "bottomImage", "outfitImage", "topImage", "shoesImage",
                "faceImage", "hairImage", "hatImage", "eyewearImage", "accessoryImage"
            };
            string[] defaultSprites =
            {
                "chr_player_m_body_base", null, "chr_player_m_outfit_01", null, null,
                "chr_player_face_01", "chr_player_m_hair_01", null, null, null
            };
            var images = new Image[layerNames.Length];
            for (int i = 0; i < layerNames.Length; i++)
            {
                var layerObj = Child(character.transform, layerNames[i], typeof(RectTransform), typeof(Image));
                var rect = layerObj.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                var image = layerObj.GetComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                if (defaultSprites[i] != null)
                {
                    Sprite sprite = FindSprite(ctx, defaultSprites[i]);
                    if (sprite != null) image.sprite = sprite;
                }
                images[i] = image;
            }

            var appearanceSet = AssetDatabase.LoadAssetAtPath<CharacterAppearanceSet>(
                "Assets/_Project/ScriptableObjects/CharacterAppearance/appearance_set_wave1.asset");
            if (appearanceSet == null)
            {
                Debug.LogWarning("[SceneBuilder] CharacterAppearanceSet bulunamadi; magaza onizlemesi baz/yuz katmansiz kurulur.");
            }
            SetSerializedRef(view, "appearanceSet", appearanceSet);
            for (int i = 0; i < layerNames.Length; i++)
            {
                SetSerializedRef(view, imageFields[i], images[i]);
            }
            SetSerializedRef(shopPanel, "previewView", view);

            Outfit[] outfits = LoadOutfitAssets();
            var serialized = new SerializedObject(shopPanel);
            SerializedProperty property = serialized.FindProperty("outfitAssets");
            if (property != null && property.isArray)
            {
                property.arraySize = outfits.Length;
                for (int i = 0; i < outfits.Length; i++)
                {
                    property.GetArrayElementAtIndex(i).objectReferenceValue = outfits[i];
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning("[SceneBuilder] WardrobeShopPanel.outfitAssets alani bulunamadi.");
            }
        }

        // W2b: personel paneli. Icerik tek kaydirma alaninda bolum bolum
        // dizilir; bolum konumlari StaffPanel.Refresh'te satir sayilarindan
        // yeniden hesaplanir (builder yerlesimleri yalniz prefab ilk durumu).
        private static void BuildStaffPanel(BuilderContext ctx, Transform root)
        {
            var panelComponent = root.gameObject.AddComponent<StaffPanel>();
            AddModalDim(root);
            SetModalDimAlpha(root, 0.72f);
            // FIX-25 (r11): 1280x876 panel (y 106..982; ust HUD 102 alti, alt aksiyon
            // cubugu 992 ustu; yatay merkez + 4 px asagi kaydirma). Oranlar StaffPanel
            // sabitlerinden gelir; 1920x1080 sinir kutusu testi ayni dikdortgenleri
            // dogrular.
            float panelWidth = StaffPanel.PanelWidth;
            float panelHeight = StaffPanel.PanelHeight;
            float panelShiftY = StaffPanel.PanelCenterShiftY;
            var panel = PanelRoot(ctx, root, "StaffPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-panelWidth * 0.5f, -panelHeight * 0.5f - panelShiftY),
                new Vector2(panelWidth * 0.5f, panelHeight * 0.5f - panelShiftY), PanelVariant.Navy);
            AddModalHeader(ctx, panel, "STAFF", UiTheme.HudToolTeamIconKey, false);
            TextMeshProUGUI staffTitle = UiLookup.FindText(panel, "TitleText");
            if (staffTitle != null)
            {
                staffTitle.color = UiTheme.Light100;
                staffTitle.fontSize = 30f;
                staffTitle.enableAutoSizing = true;
                staffTitle.fontSizeMax = 30f;
                staffTitle.fontSizeMin = 20f;
                staffTitle.textWrappingMode = TextWrappingModes.NoWrap;
                staffTitle.overflowMode = TextOverflowModes.Ellipsis;
                RectTransform titleRect = staffTitle.rectTransform;
                titleRect.anchorMin = new Vector2(0f, 0f);
                titleRect.anchorMax = new Vector2(1f, 1f);
                titleRect.offsetMin = new Vector2(64f, 4f);
                titleRect.offsetMax = new Vector2(-150f, -4f);
            }
            var summaryObj = MakeText(ctx, panel, "SummaryText", "", StaffPanel.SummaryFontSize,
                TextAlignmentOptions.Left, false, UiTheme.Light100);
            ApplyFont(summaryObj, ctx.BodySemiBoldFont ?? ctx.BodyFont);
            summaryObj.verticalAlignment = VerticalAlignmentOptions.Middle;
            summaryObj.textWrappingMode = TextWrappingModes.NoWrap;
            summaryObj.overflowMode = TextOverflowModes.Ellipsis;
            summaryObj.enableAutoSizing = true;
            summaryObj.fontSizeMax = StaffPanel.SummaryFontSize;
            summaryObj.fontSizeMin = 15f;
            var summaryRect = summaryObj.GetComponent<RectTransform>();
            summaryRect.anchorMin = new Vector2(0f, 1f);
            summaryRect.anchorMax = new Vector2(1f, 1f);
            summaryRect.offsetMin = new Vector2(StaffPanel.PanelTextInsetX, -(StaffPanel.SummaryTop + StaffPanel.SummaryHeight));
            summaryRect.offsetMax = new Vector2(-StaffPanel.PanelTextInsetX, -StaffPanel.SummaryTop);

            var content = AddPlanScrollContent(panel, 2200f);
            // Kaydirma alani ozet satirinin altindan baslar; alt kenarda ipucu
            // (scroll hint) icin bosluk kalir. RectMask2D viewport'u tam
            // satir sinirinda keser.
            var viewportRect = content.parent as RectTransform;
            if (viewportRect != null)
            {
                float viewportBottomInset = panelHeight - StaffPanel.ViewportTop - StaffPanel.ViewportHeight;
                viewportRect.offsetMin = new Vector2(StaffPanel.ViewportInsetX, viewportBottomInset);
                viewportRect.offsetMax = new Vector2(-StaffPanel.ViewportInsetX, -StaffPanel.ViewportTop);
            }

            var scrollbarObj = Child(panel, "ListScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            var scrollbarTrack = scrollbarObj.GetComponent<Image>();
            scrollbarTrack.color = new Color(0.11f, 0.16f, 0.23f, 0.80f);
            PlacePanelRect(scrollbarObj, StaffPanel.ScrollbarX, StaffPanel.ViewportTop, StaffPanel.ScrollbarWidth,
                StaffPanel.ViewportHeight);
            var handleObj = Child(scrollbarObj.transform, "Handle", typeof(RectTransform), typeof(Image));
            var handleImage = handleObj.GetComponent<Image>();
            Sprite pillSprite = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
            if (pillSprite != null)
            {
                handleImage.sprite = pillSprite;
                handleImage.type = Image.Type.Sliced;
            }
            handleImage.color = UiTheme.GoldBorder;
            var handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;
            var scrollbar = scrollbarObj.GetComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handleImage;
            scrollbar.size = 0.55f;
            scrollbar.transition = Selectable.Transition.ColorTint;
            scrollbar.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.12f, 1.10f, 1.04f, 1f),
                pressedColor = new Color(0.90f, 0.86f, 0.78f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            var panelScroll = panel.GetComponent<ScrollRect>();
            if (panelScroll != null)
            {
                panelScroll.verticalScrollbar = scrollbar;
                panelScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            }

            MakeText(ctx, content, "RosterHeadingText", "On staff", 26f, TextAlignmentOptions.Left, false, UiTheme.Light100);
            StyleSectionHeading(content.transform.Find("RosterHeadingText"), 26f);
            PlaceSectionText(content.transform.Find("RosterHeadingText"), 24f, 8f, 600f, 34f);
            AddVerticalList(content, "RosterListRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -180f), new Vector2(-24f, -52f));

            MakeText(ctx, content, "CandidatesHeadingText", "Candidates", 26f, TextAlignmentOptions.Left, false, UiTheme.Light100);
            StyleSectionHeading(content.transform.Find("CandidatesHeadingText"), 26f);
            PlaceSectionText(content.transform.Find("CandidatesHeadingText"), 24f, 190f, 400f, 34f);
            var refreshButton = MakeButton(ctx, content, "RefreshCandidatesButton", StaffPanel.RefreshCandidatesButtonLabel, 20f);
            PlaceSectionText(refreshButton.transform, 940f, 190f, StaffPanel.RefreshButtonWidth, StaffPanel.RefreshButtonHeight);
            AddButtonIcon(ctx, refreshButton, "icon_ai_tool_hire_a", UiTheme.Ink900, 18f);
            AddVerticalList(content, "CandidateListRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -520f), new Vector2(-24f, -242f));

            MakeText(ctx, content, "AssignmentsHeadingText", "Assignments", 26f, TextAlignmentOptions.Left, false, UiTheme.Light100);
            StyleSectionHeading(content.transform.Find("AssignmentsHeadingText"), 26f);
            PlaceSectionText(content.transform.Find("AssignmentsHeadingText"), 24f, 560f, 600f, 34f);
            AddVerticalList(content, "AssignmentListRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -760f), new Vector2(-24f, -602f));

            var lockedObj = MakeText(ctx, content, "LockedRolesText", "", StaffPanel.LockedRolesFontSize,
                TextAlignmentOptions.TopLeft, false, StaffPanel.LockedRolesColor);
            lockedObj.richText = true;
            lockedObj.lineSpacing = 6f;
            lockedObj.enableAutoSizing = false;
            lockedObj.textWrappingMode = TextWrappingModes.Normal;
            lockedObj.overflowMode = TextOverflowModes.Overflow;
            PlaceSectionText(lockedObj.transform, 24f, 790f, 1196f, 250f);

            var hintObj = MakeText(ctx, panel, "ScrollHintText", "", 16f, TextAlignmentOptions.Left, false, UiTheme.Light400);
            hintObj.verticalAlignment = VerticalAlignmentOptions.Middle;
            hintObj.textWrappingMode = TextWrappingModes.NoWrap;
            hintObj.overflowMode = TextOverflowModes.Ellipsis;
            hintObj.enableAutoSizing = true;
            hintObj.fontSizeMax = 16f;
            hintObj.fontSizeMin = 14f;
            PlacePanelRect(hintObj.gameObject, StaffPanel.PanelTextInsetX, StaffPanel.ScrollHintTop, 900f, StaffPanel.ScrollHintHeight);

            var closeButton = MakeButton(ctx, panel, "CloseButton", "Close", 22f, ButtonVariant.Secondary);
            PlacePanelRect(closeButton.gameObject, 1136f, 14f, 120f, 44f);

            // Sol-alt acma dugmesi (Wardrobe dugmesinin yaninda; ayni balon bandi
            // gerekcesiyle Wardrobe dugmesiyle ayni yuksiklikte, balon ustunde).
            var opener = MakeButton(ctx, root, "StaffButton", "Staff", 22f);
            var openerRect = opener.GetComponent<RectTransform>();
            openerRect.anchorMin = Vector2.zero;
            openerRect.anchorMax = Vector2.zero;
            openerRect.pivot = Vector2.zero;
            openerRect.anchoredPosition = new Vector2(196f, 256f);
            openerRect.sizeDelta = new Vector2(170f, 46f);

            // chr_staff_* portreleri panelin staffSprites dizisine (VenueCrowd ile ayni havuz).
            var staffSprites = new List<UnityEngine.Object>();
            var staffKeys = new List<string>();
            foreach (var pair in ctx.Sprites)
            {
                if (pair.Key.StartsWith("chr_staff_")) staffKeys.Add(pair.Key);
            }
            staffKeys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < staffKeys.Count; i++) staffSprites.Add(ctx.Sprites[staffKeys[i]]);
            SetSerializedSpriteArray(panelComponent, "staffSprites", staffSprites);

            // INT-MODALS (P12-16..19): rol (10), trait (6), stat (4) ikon sayfaları
            // öğe öğe dilimlenmiş sprite'lar; atama kartı düz dokusu (9-slice değil).
            // Diziler StaffPanel.RoleIconKeys/TraitIconKeys/StatIconKeys sırasıyla aynıdır.
            SetSerializedSpriteArray(panelComponent, "roleIconSprites",
                BuildSpriteList(ctx, StaffPanel.RoleIconKeys));
            SetSerializedSpriteArray(panelComponent, "traitIconSprites",
                BuildSpriteList(ctx, StaffPanel.TraitIconKeys));
            SetSerializedSpriteArray(panelComponent, "statIconSprites",
                BuildSpriteList(ctx, StaffPanel.StatIconKeys));
            SetSerializedRef(panelComponent, "assignmentCardSprite",
                FindSprite(ctx, StaffPanel.AssignmentCardKey));
        }

        private static List<UnityEngine.Object> BuildSpriteList(BuilderContext ctx, string[] keys)
        {
            var list = new List<UnityEngine.Object>();
            if (keys == null) return list;
            for (int i = 0; i < keys.Length; i++)
            {
                Sprite sprite = FindSprite(ctx, keys[i]);
                if (sprite == null) Debug.LogWarning("[SceneBuilder] Personel sanat sprite'ı bulunamadı: " + keys[i]);
                list.Add(sprite);
            }
            return list;
        }

        private static void StyleSectionHeading(Transform heading, float fontSize)
        {
            if (heading == null) return;
            TextMeshProUGUI tmp = heading.GetComponent<TextMeshProUGUI>();
            if (tmp == null) return;
            tmp.fontStyle = FontStyles.Bold;
            tmp.fontSize = fontSize;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = 18f;
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.color = UiTheme.Light100;
        }

        // RP-2 / R-09 (AD-08): lacivert+altın üç sütunlu gece raporu.
        // Panel 1200×780; başlık şeridi "END OF NIGHT N REPORT" + ay ikonu;
        // INCOME (5 satır + Total Income), EXPENSES (8 satır + Total Expenses),
        // sağ sütun: yeşil NET PROFIT kartı, KEY METRICS, 7-NIGHT PERFORMANCE
        // bar grafiği, amber LOAN REMINDER şeridi, milestone/hedef notu;
        // altta altın NEXT NIGHT (ContinueButton adı korunur) + Total Cash.
        private static void BuildNightReportPanel(BuilderContext ctx, Transform root)
        {
            var reportPanel = root.gameObject.AddComponent<NightReportPanel>();
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "ReportPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-600f, -390f), new Vector2(600f, 390f), PanelVariant.Navy);
            // INT-MODALS (P10): rapor dekor çerçevesi/arka planı tüm panelin altına
            // gerilir; içerik kartları üstünde kalır (kontrast ve tıklama hedefleri aynı).
            var decorFrameObj = Child(panel, "ReportDecorFrame", typeof(RectTransform), typeof(Image));
            var decorFrameImage = decorFrameObj.GetComponent<Image>();
            decorFrameImage.sprite = FindSprite(ctx, NightReportPanel.DecorFrameKey);
            decorFrameImage.color = decorFrameImage.sprite != null ? Color.white : new Color(0f, 0f, 0f, 0f);
            decorFrameImage.preserveAspect = false;
            decorFrameImage.raycastTarget = false;
            var decorFrameRect = decorFrameObj.GetComponent<RectTransform>();
            decorFrameRect.anchorMin = Vector2.zero;
            decorFrameRect.anchorMax = Vector2.one;
            decorFrameRect.offsetMin = Vector2.zero;
            decorFrameRect.offsetMax = Vector2.zero;
            // HCI-R4-01 / ART18-04: sağ-alt dekor (banknot/altın) notlar ve Total Cash
            // metinlerinin arkasına binmesin — dekor çerçevenin iç rengiyle aynı
            // koyu güvenli zemin dekorun üstüne, içerik kartlarının/metinlerin altına.
            var decorSafeBackdrop = MakeNavySubCard(ctx, panel, "ReportSafeBackdrop",
                NightReportPanel.SafeBackdropColor);
            decorSafeBackdrop.raycastTarget = false;
            PlaceTopLeft(decorSafeBackdrop.transform, NightReportPanel.SafeBackdropLeft,
                NightReportPanel.SafeBackdropTop, NightReportPanel.SafeBackdropWidth,
                NightReportPanel.SafeBackdropHeight);
            AddModalHeader(ctx, panel, "END OF NIGHT REPORT", UiTheme.HudMoonIconKey, true);

            // P13 / ART-REV-01..03: rapor net sonucuna gore degisen Necmi duygu
            // portresi (baslik seridinin sag boslugu). Baslangicta notr; runtime
            // ApplyNecmiEmotion kar -> pleased, zarar -> angry, basabas -> neutral
            // secer. Dosya/alan yoksa image kapali kalir (guvenli fallback).
            var necmiPortraitObj = Child(panel, "NecmiEmotionPortrait", typeof(RectTransform), typeof(Image));
            var necmiPortraitImage = necmiPortraitObj.GetComponent<Image>();
            necmiPortraitImage.sprite = FindSprite(ctx, NightReportPanel.NecmiEmotionNeutralKey);
            necmiPortraitImage.enabled = necmiPortraitImage.sprite != null;
            necmiPortraitImage.color = Color.white;
            necmiPortraitImage.preserveAspect = true;
            necmiPortraitImage.raycastTarget = false;
            var necmiPortraitOutline = necmiPortraitObj.AddComponent<Outline>();
            necmiPortraitOutline.effectColor = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.85f);
            necmiPortraitOutline.effectDistance = new Vector2(1f, -1f);
            PlaceTopLeft(necmiPortraitObj.transform, NightReportPanel.NecmiPortraitLeft,
                NightReportPanel.NecmiPortraitTop, NightReportPanel.NecmiPortraitWidth,
                NightReportPanel.NecmiPortraitHeight);

            // Sol sütun: INCOME
            var income = MakeNavySubCard(ctx, panel, "IncomeColumn", UiTheme.Navy700);
            PlaceTopLeft(income.transform, 28f, 88f, 356f, 588f);
            var incomeTitle = MakeTextRole(ctx, income.transform, "IncomeTitle", "INCOME", TextRole.H3,
                TextAlignmentOptions.Left, PanelVariant.Navy, UiTheme.Light100);
            incomeTitle.fontSize = 24f;
            incomeTitle.characterSpacing = 3f;
            incomeTitle.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(incomeTitle.transform, 20f, 14f, 316f, 32f);
            var incomeAccent = Child(income.transform, "IncomeAccent", typeof(RectTransform), typeof(Image));
            incomeAccent.GetComponent<Image>().color = UiTheme.GoldBorder;
            incomeAccent.GetComponent<Image>().raycastTarget = false;
            PlaceTopLeft(incomeAccent.transform, 20f, 50f, 52f, 3f);
            for (int i = 0; i < 5; i++)
            {
                float y = 74f + i * 46f;
                // VP7-12: satır kökü — boş slotta kök, nokta ve metinler birlikte kapanır.
                var rowObj = Child(income.transform, "IncomeRow" + i, typeof(RectTransform));
                PlaceTopLeft(rowObj.transform, 0f, y, 356f, 36f);
                var dot = Child(rowObj.transform, "IncomeRow" + i + "Dot", typeof(RectTransform), typeof(Image));
                var dotImage = dot.GetComponent<Image>();
                ApplyCardStyle(ctx, dotImage);
                dotImage.color = UiTheme.Gold400;
                dotImage.raycastTarget = false;
                // INT-MODALS (P11B): satır ikonu 24 px (ikon yoksa altın nokta fallback).
                PlaceTopLeft(dot.transform, 12f, 6f, NightReportPanel.RowIconSize, NightReportPanel.RowIconSize);
                var label = MakeText(ctx, rowObj.transform, "IncomeRow" + i + "Label", "", 20f,
                    TextAlignmentOptions.Left, false, UiTheme.Light100);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.enableAutoSizing = true;
                label.fontSizeMax = 20f;
                label.fontSizeMin = 14f;
                label.verticalAlignment = VerticalAlignmentOptions.Middle;
                // Etiket 44..208, tutar 216..336: arada 8 px nefes payi.
                PlaceTopLeft(label.transform, 44f, 0f, 164f, 36f);
                var value = MakeText(ctx, rowObj.transform, "IncomeRow" + i + "Value", "", 20f,
                    TextAlignmentOptions.Right, false, UiTheme.ModalSuccess);
                ApplyFont(value, ctx.BodyBoldFont ?? ctx.BodyFont);
                value.verticalAlignment = VerticalAlignmentOptions.Middle;
                PlaceTopLeft(value.transform, 216f, 0f, 120f, 36f);
            }
            TextMeshProUGUI incomeEmpty = MakeText(ctx, income.transform, "IncomeEmptyText", "No income tonight", 18f,
                TextAlignmentOptions.Left, false, UiTheme.ModalMuted);
            incomeEmpty.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(incomeEmpty.transform, 20f, 78f, 316f, 32f);
            incomeEmpty.gameObject.SetActive(false);
            var incomeSep = Child(income.transform, "IncomeSeparator", typeof(RectTransform), typeof(Image));
            incomeSep.GetComponent<Image>().color = UiTheme.WithAlpha(UiTheme.Light100, 0.16f);
            incomeSep.GetComponent<Image>().raycastTarget = false;
            PlaceTopLeft(incomeSep.transform, 20f, 336f, 316f, 1f);
            var totalIncomeLabel = MakeTextRole(ctx, income.transform, "TotalIncomeLabel", "Total Income", TextRole.BodyL,
                TextAlignmentOptions.Left, PanelVariant.Navy, UiTheme.Light100);
            totalIncomeLabel.fontSize = 22f;
            totalIncomeLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(totalIncomeLabel.transform, 20f, 352f, 190f, 36f);
            var totalIncomeValue = MakeText(ctx, income.transform, "TotalIncomeValue", "$0", 22f,
                TextAlignmentOptions.Right, false, UiTheme.ModalSuccess);
            ApplyFont(totalIncomeValue, ctx.BodyBoldFont ?? ctx.BodyFont);
            totalIncomeValue.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(totalIncomeValue.transform, 190f, 352f, 146f, 36f);
            var customers = MakeText(ctx, income.transform, "CustomersText", "", 18f,
                TextAlignmentOptions.Left, false, UiTheme.ModalMuted);
            customers.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(customers.transform, 20f, 428f, 316f, 32f);
            // INT-MODALS (P11B): boş alt alana rapor dekoru (banknot destesi).
            AddReportDecorImage(ctx, income.transform, "DecorBanknotes", NightReportPanel.DecorBanknotesKey, 224f, 468f, 104f);

            // Orta sütun: EXPENSES
            var expenses = MakeNavySubCard(ctx, panel, "ExpensesColumn", UiTheme.Navy700);
            PlaceTopLeft(expenses.transform, 396f, 88f, 356f, 588f);
            var expenseTitle = MakeTextRole(ctx, expenses.transform, "ExpensesTitle", "EXPENSES", TextRole.H3,
                TextAlignmentOptions.Left, PanelVariant.Navy, UiTheme.Light100);
            expenseTitle.fontSize = 24f;
            expenseTitle.characterSpacing = 3f;
            expenseTitle.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(expenseTitle.transform, 20f, 14f, 316f, 32f);
            var expenseAccent = Child(expenses.transform, "ExpensesAccent", typeof(RectTransform), typeof(Image));
            expenseAccent.GetComponent<Image>().color = UiTheme.GoldBorder;
            expenseAccent.GetComponent<Image>().raycastTarget = false;
            PlaceTopLeft(expenseAccent.transform, 20f, 50f, 52f, 3f);
            for (int i = 0; i < 8; i++)
            {
                float y = 72f + i * 38f;
                var rowObj = Child(expenses.transform, "ExpenseRow" + i, typeof(RectTransform));
                PlaceTopLeft(rowObj.transform, 0f, y, 356f, 32f);
                var dot = Child(rowObj.transform, "ExpenseRow" + i + "Dot", typeof(RectTransform), typeof(Image));
                var dotImage = dot.GetComponent<Image>();
                ApplyCardStyle(ctx, dotImage);
                dotImage.color = UiTheme.ModalDanger;
                dotImage.raycastTarget = false;
                PlaceTopLeft(dot.transform, 12f, 4f, NightReportPanel.RowIconSize, NightReportPanel.RowIconSize);
                var label = MakeText(ctx, rowObj.transform, "ExpenseRow" + i + "Label", "", 20f,
                    TextAlignmentOptions.Left, false, UiTheme.Light100);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.enableAutoSizing = true;
                label.fontSizeMax = 20f;
                label.fontSizeMin = 14f;
                label.verticalAlignment = VerticalAlignmentOptions.Middle;
                PlaceTopLeft(label.transform, 42f, 0f, 166f, 32f);
                var value = MakeText(ctx, rowObj.transform, "ExpenseRow" + i + "Value", "", 20f,
                    TextAlignmentOptions.Right, false, UiTheme.ModalDanger);
                ApplyFont(value, ctx.BodyBoldFont ?? ctx.BodyFont);
                value.verticalAlignment = VerticalAlignmentOptions.Middle;
                PlaceTopLeft(value.transform, 216f, 0f, 120f, 32f);
            }
            TextMeshProUGUI expenseEmpty = MakeText(ctx, expenses.transform, "ExpensesEmptyText", "No expenses tonight", 18f,
                TextAlignmentOptions.Left, false, UiTheme.ModalMuted);
            expenseEmpty.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(expenseEmpty.transform, 20f, 76f, 316f, 32f);
            expenseEmpty.gameObject.SetActive(false);
            var expenseSep = Child(expenses.transform, "ExpensesSeparator", typeof(RectTransform), typeof(Image));
            expenseSep.GetComponent<Image>().color = UiTheme.WithAlpha(UiTheme.Light100, 0.16f);
            expenseSep.GetComponent<Image>().raycastTarget = false;
            PlaceTopLeft(expenseSep.transform, 20f, 394f, 316f, 1f);
            var totalExpenseLabel = MakeTextRole(ctx, expenses.transform, "TotalExpensesLabel", "Total Expenses", TextRole.BodyL,
                TextAlignmentOptions.Left, PanelVariant.Navy, UiTheme.Light100);
            totalExpenseLabel.fontSize = 22f;
            totalExpenseLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(totalExpenseLabel.transform, 20f, 410f, 190f, 36f);
            var totalExpenseValue = MakeText(ctx, expenses.transform, "TotalExpensesValue", "$0", 22f,
                TextAlignmentOptions.Right, false, UiTheme.ModalDanger);
            ApplyFont(totalExpenseValue, ctx.BodyBoldFont ?? ctx.BodyFont);
            totalExpenseValue.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(totalExpenseValue.transform, 190f, 410f, 146f, 36f);
            // INT-MODALS (P11B): gider sütunu altına fiş + altın torbası dekoru.
            AddReportDecorImage(ctx, expenses.transform, "DecorReceipt", NightReportPanel.DecorReceiptKey, 210f, 466f, 108f);
            AddReportDecorImage(ctx, expenses.transform, "DecorGoldBag", NightReportPanel.DecorGoldBagKey, 58f, 472f, 100f);

            // Sağ sütun: NET PROFIT + KEY METRICS + 7-NIGHT PERFORMANCE + LOAN REMINDER
            // x=760, genişlik 400 -> sağ kenar 1160 (iç altın çerçeveden 18 px pay;
            // VP7-14: Total Cash çerçeveye dayanmaz, NET kartıyla sağa hizalanır).
            var netCard = MakeNavySubCard(ctx, panel, "NetProfitCard", UiTheme.NetProfitCard);
            PlaceTopLeft(netCard.transform, 760f, 88f, 400f, 108f);
            var netOutline = netCard.gameObject.AddComponent<Outline>();
            netOutline.effectColor = UiTheme.NetProfitBorder;
            netOutline.effectDistance = new Vector2(1.5f, -1.5f);
            var netLabel = MakeTextRole(ctx, netCard.transform, "NetProfitLabel", "NET PROFIT", TextRole.H3,
                TextAlignmentOptions.Left, PanelVariant.Navy, UiTheme.Light100);
            netLabel.fontSize = 22f;
            netLabel.characterSpacing = 3f;
            netLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(netLabel.transform, 20f, 10f, 240f, 30f);
            var netValue = MakeText(ctx, netCard.transform, "NetProfitText", "+$0", 50f,
                TextAlignmentOptions.Left, false, UiTheme.ModalSuccess);
            ApplyFont(netValue, ctx.BodyBoldFont ?? ctx.BodyFont);
            netValue.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(netValue.transform, 20f, 40f, 310f, 60f);
            var netIconObj = Child(netCard.transform, "NetProfitIcon", typeof(RectTransform), typeof(Image));
            var netIcon = netIconObj.GetComponent<Image>();
            Sprite coinIcon = FindSprite(ctx, UiTheme.HudToolFinanceIconKey, UiTheme.HudCashIconKey);
            if (coinIcon != null) netIcon.sprite = coinIcon;
            netIcon.preserveAspect = true;
            netIcon.raycastTarget = false;
            PlaceTopLeft(netIconObj.transform, 320f, 18f, 64f, 64f);

            // INT-MODALS (P10/P12): NET kartı sağ üstüne binen LOSS/PROFIT damgası;
            // runtime SetNetResult ile kayıp/kâr sprite'ını değiştirir (başabaşta gizler).
            var stampObj = Child(panel, "ResultStamp", typeof(RectTransform), typeof(Image));
            var stampImage = stampObj.GetComponent<Image>();
            stampImage.sprite = FindSprite(ctx, NightReportPanel.StampLossKey);
            stampImage.enabled = stampImage.sprite != null;
            stampImage.color = Color.white;
            stampImage.preserveAspect = true;
            stampImage.raycastTarget = false;
            PlaceTopLeft(stampObj.transform, NightReportPanel.StampLeft, NightReportPanel.StampTop,
                NightReportPanel.StampSize, NightReportPanel.StampSize);
            stampObj.transform.localRotation = Quaternion.Euler(0f, 0f, -6f);

            var metrics = MakeNavySubCard(ctx, panel, "KeyMetricsCard", UiTheme.Navy700);
            PlaceTopLeft(metrics.transform, 760f, 208f, 400f, 132f);
            var metricsTitle = MakeTextRole(ctx, metrics.transform, "KeyMetricsTitle", NightReportPanel.KeyMetricsTitleText, TextRole.Caption,
                TextAlignmentOptions.Left, PanelVariant.Navy, UiTheme.Light100);
            metricsTitle.fontSize = 16f;
            metricsTitle.characterSpacing = 2f;
            metricsTitle.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(metricsTitle.transform, 16f, 10f, 360f, 26f);
            string[] metricNames = { "Reputation", "Heat", "Customer Trust" };
            string[] metricKeys = { "Reputation", "Heat", "Trust" };
            for (int i = 0; i < metricNames.Length; i++)
            {
                float y = 40f + i * 28f;
                var dot = Child(metrics.transform, "Metric" + metricKeys[i] + "Dot", typeof(RectTransform), typeof(Image));
                ApplyCardStyle(ctx, dot.GetComponent<Image>());
                dot.GetComponent<Image>().color = i == 0 ? UiTheme.Gold400 : (i == 1 ? UiTheme.ModalDanger : UiTheme.ModalSuccess);
                dot.GetComponent<Image>().raycastTarget = false;
                PlaceTopLeft(dot.transform, 14f, y + 4f, NightReportPanel.MetricIconSize, NightReportPanel.MetricIconSize);
                var mLabel = MakeText(ctx, metrics.transform, "Metric" + metricKeys[i] + "Label", metricNames[i], 18f,
                    TextAlignmentOptions.Left, false, UiTheme.Light100);
                mLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
                PlaceTopLeft(mLabel.transform, 36f, y, 180f, 26f);
                var mValue = MakeText(ctx, metrics.transform, "Metric" + metricKeys[i] + "Value", "+0.0", 18f,
                    TextAlignmentOptions.Right, false, UiTheme.ModalSuccess);
                ApplyFont(mValue, ctx.BodyBoldFont ?? ctx.BodyFont);
                mValue.verticalAlignment = VerticalAlignmentOptions.Middle;
                PlaceTopLeft(mValue.transform, 216f, y, 168f, 26f);
            }

            var chart = MakeNavySubCard(ctx, panel, "SevenNightChart", UiTheme.Navy700);
            PlaceTopLeft(chart.transform, 760f, 352f, 400f, 150f);
            var chartTitle = MakeTextRole(ctx, chart.transform, "SevenNightTitle", "7-NIGHT PERFORMANCE", TextRole.Caption,
                TextAlignmentOptions.Left, PanelVariant.Navy, UiTheme.Light100);
            chartTitle.fontSize = 18f;
            chartTitle.characterSpacing = 2f;
            chartTitle.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(chartTitle.transform, 16f, 8f, 340f, 26f);
            // 7 çubuk: taban çizgisi y=122 (kart içi), 24 px genişlik, 46 px adım.
            float chartSlotWidth = NightReportPanel.ChartInnerWidth / NightReportPanel.SevenNightCount;
            var chartBase = Child(chart.transform, "ChartBaseLine", typeof(RectTransform), typeof(Image));
            var chartBaseImage = chartBase.GetComponent<Image>();
            chartBaseImage.sprite = null;
            chartBaseImage.color = UiTheme.WithAlpha(UiTheme.Light100, 0.30f);
            chartBaseImage.raycastTarget = false;
            PlaceTopLeft(chartBase.transform, NightReportPanel.ChartInnerLeft, NightReportPanel.ChartBaselineY,
                NightReportPanel.ChartInnerWidth, 1f);
            for (int i = 0; i < 7; i++)
            {
                float slotLeft = NightReportPanel.ChartInnerLeft + i * chartSlotWidth;
                float barLeft = slotLeft + (chartSlotWidth - NightReportPanel.ChartBarWidth) * 0.5f;
                var bar = Child(chart.transform, "ChartBar" + i, typeof(RectTransform), typeof(Image));
                var barImage = bar.GetComponent<Image>();
                // Düz dikdörtgen: krem kart sprite'ı/9-slice yok (yumurta görünümü yok).
                barImage.sprite = null;
                barImage.type = Image.Type.Simple;
                barImage.color = i == 6 ? UiTheme.Gold400 : UiTheme.Green500;
                barImage.raycastTarget = false;
                var barRect = bar.GetComponent<RectTransform>();
                barRect.anchorMin = new Vector2(0f, 1f);
                barRect.anchorMax = new Vector2(0f, 1f);
                barRect.pivot = new Vector2(0f, 0f);
                barRect.anchoredPosition = new Vector2(barLeft, -NightReportPanel.ChartBaselineY);
                barRect.sizeDelta = new Vector2(NightReportPanel.ChartBarWidth, NightReportPanel.ChartMaxBarHeight * 0.6f);

                var valueLbl = MakeText(ctx, chart.transform, "ChartValue" + i, "", 14f,
                    TextAlignmentOptions.Center, false, UiTheme.ModalSuccess);
                ApplyFont(valueLbl, ctx.BodyBoldFont ?? ctx.BodyFont);
                valueLbl.enableAutoSizing = true;
                valueLbl.fontSizeMax = 14f;
                valueLbl.fontSizeMin = 8f;
                valueLbl.textWrappingMode = TextWrappingModes.NoWrap;
                valueLbl.overflowMode = TextOverflowModes.Ellipsis;
                valueLbl.verticalAlignment = VerticalAlignmentOptions.Middle;
                PlaceTopLeft(valueLbl.transform, slotLeft - 6f,
                    NightReportPanel.ChartBaselineY - NightReportPanel.ChartMaxBarHeight * 0.6f
                    - NightReportPanel.ChartValueGap - NightReportPanel.ChartValueLabelHeight,
                    chartSlotWidth + 12f, NightReportPanel.ChartValueLabelHeight);

                var lbl = MakeText(ctx, chart.transform, "ChartLabel" + i, "", 16f,
                    TextAlignmentOptions.Center, false, UiTheme.ModalMuted);
                lbl.verticalAlignment = VerticalAlignmentOptions.Middle;
                PlaceTopLeft(lbl.transform, slotLeft - 6f, NightReportPanel.ChartBaselineY + 2f,
                    chartSlotWidth + 12f, 20f);
            }

            var loanStrip = MakeNavySubCard(ctx, panel, "LoanReminder", UiTheme.Amber300);
            PlaceTopLeft(loanStrip.transform, 760f, 514f, 400f, 36f);
            var loanText = MakeText(ctx, loanStrip.transform, "LoanReminderText", "", 18f,
                TextAlignmentOptions.Left, false, UiTheme.Ink900);
            ApplyFont(loanText, ctx.BodyBoldFont ?? ctx.BodyFont);
            loanText.verticalAlignment = VerticalAlignmentOptions.Middle;
            loanText.textWrappingMode = TextWrappingModes.NoWrap;
            loanText.overflowMode = TextOverflowModes.Ellipsis;
            PlaceTopLeft(loanText.transform, 14f, 0f, 372f, 36f);
            loanStrip.gameObject.SetActive(false);

            var notesText = MakeText(ctx, panel, "ReportNotesText", "", 16f, TextAlignmentOptions.TopLeft, false, UiTheme.ModalMuted);
            notesText.textWrappingMode = TextWrappingModes.Normal;
            notesText.overflowMode = TextOverflowModes.Ellipsis;
            notesText.enableAutoSizing = true;
            notesText.fontSizeMax = 16f;
            notesText.fontSizeMin = 11f;
            notesText.lineSpacing = NightReportPanel.NotesLineSpacing;
            PlaceTopLeft(notesText.transform, 760f, 554f, 400f, 138f);

            // Alt şerit: NEXT NIGHT (x 450..750, dikey merkez 721) ile
            // Total Cash (x 760..1160, dikey merkez 721) aynı hizada; sağ
            // kenar NET PROFIT kartıyla aynı (1160).
            MakeButton(ctx, panel, "ContinueButton", "NEXT NIGHT", 24f, ButtonVariant.Primary);
            PlaceTopLeft(panel.transform.Find("ContinueButton"), 450f, 692f, 300f, 58f);
            var totalCash = MakeText(ctx, panel, "TotalCashText", "Total Cash: $0", 24f,
                TextAlignmentOptions.Right, false, UiTheme.Light100);
            ApplyFont(totalCash, ctx.BodyBoldFont ?? ctx.BodyFont);
            totalCash.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(totalCash.transform, 760f, 702f, 400f, 38f);

            // INT-MODALS: P10/P11B/P12 rapor sprite'ları prefab'a gömülür; eski
            // prefab'da alanlar boş kalır ve nokta/yıldız/damgasız fallback çalışır.
            SetSerializedRef(reportPanel, "stampProfitSprite", FindSprite(ctx, NightReportPanel.StampProfitKey));
            SetSerializedRef(reportPanel, "stampLossSprite", FindSprite(ctx, NightReportPanel.StampLossKey));
            SetSerializedRef(reportPanel, "reportIconIncome",
                FindSprite(ctx, NightReportPanel.RowIconSpriteKey("income")));
            SetSerializedRef(reportPanel, "reportIconExpense",
                FindSprite(ctx, NightReportPanel.RowIconSpriteKey("expense")));
            SetSerializedRef(reportPanel, "reportIconRent",
                FindSprite(ctx, NightReportPanel.RowIconSpriteKey("rent")));
            SetSerializedRef(reportPanel, "reportIconWages",
                FindSprite(ctx, NightReportPanel.RowIconSpriteKey("wages")));
            SetSerializedRef(reportPanel, "reportIconElectric",
                FindSprite(ctx, NightReportPanel.RowIconSpriteKey("electric")));
            SetSerializedRef(reportPanel, "reportIconReputation",
                FindSprite(ctx, NightReportPanel.RowIconSpriteKey("reputation")));
            SetSerializedRef(reportPanel, "reportIconHeat",
                FindSprite(ctx, NightReportPanel.RowIconSpriteKey("heat")));
            SetSerializedRef(reportPanel, "reportIconTrust",
                FindSprite(ctx, NightReportPanel.RowIconSpriteKey("trust")));
            SetSerializedRef(reportPanel, "medalBronzeSprite", FindSprite(ctx, NightReportPanel.MedalBronzeKey));
            SetSerializedRef(reportPanel, "medalSilverSprite", FindSprite(ctx, NightReportPanel.MedalSilverKey));
            SetSerializedRef(reportPanel, "medalGoldSprite", FindSprite(ctx, NightReportPanel.MedalGoldKey));
            SetSerializedRef(reportPanel, "medalStarSprite", FindSprite(ctx, NightReportPanel.MedalStarKey));
            // P13 / ART-REV-01..03: Necmi duygu portreleri (eski chr_kara_necmi_portrait_*
            // kullanimlari degismez; bunlar yalniz rapor paneli duygu secimidir).
            SetSerializedRef(reportPanel, "necmiEmotionPleasedSprite",
                FindSprite(ctx, NightReportPanel.NecmiEmotionPleasedKey));
            SetSerializedRef(reportPanel, "necmiEmotionNeutralSprite",
                FindSprite(ctx, NightReportPanel.NecmiEmotionNeutralKey));
            SetSerializedRef(reportPanel, "necmiEmotionAngrySprite",
                FindSprite(ctx, NightReportPanel.NecmiEmotionAngryKey));
        }

        private static void AddReportDecorImage(BuilderContext ctx, Transform parent, string name, string spriteKey,
            float x, float top, float size)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            image.sprite = FindSprite(ctx, spriteKey);
            image.color = image.sprite != null ? new Color(1f, 1f, 1f, 0.94f) : new Color(0f, 0f, 0f, 0f);
            image.preserveAspect = true;
            image.raycastTarget = false;
            PlaceTopLeft(obj.transform, x, top, size, size);
        }

        // Lacivert modal içi yuvarlak alt kart (krem kart sprite'ı lacivert tonuyla).
        private static Image MakeNavySubCard(BuilderContext ctx, Transform parent, string name, Color color)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            Sprite sprite = FindSprite(ctx, UiTheme.CardSpriteKey, UiTheme.PillSpriteKey);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }
            image.color = color;
            return image;
        }

        // RP-2 (AD-05/AD-15, R-15): sol alttaki kahve kareler yerine krem
        // EVENT LOG kartı (OBJECTIVES altında, sol sütun). Kartta başlık +
        // satırlar (ikon 28 px + olay metni 18 px + kalan süre) bulunur;
        // olay yokken kart gizlenir. Satırlar runtime'da InstantEventBar
        // tarafından IconsRoot altına kurulur (AutoPlay smoke IconsRoot arar).
        private static void BuildInstantEventBar(BuilderContext ctx, Transform root)
        {
            var instantEventBar = root.gameObject.AddComponent<InstantEventBar>();
            // ART18-12: olay kartı madalyon/çerçeve sprite'larını prefab'a göm;
            // runtime InstantEventCard bu tabloyu kullanır (yoksa prosedürel fallback).
            var cardArt = new List<InstantEventCard.EventArtSpriteEntry>();
            for (int i = 0; i < InstantEventCard.ArtSpriteKeys.Length; i++)
            {
                string key = InstantEventCard.ArtSpriteKeys[i];
                Sprite art = FindSprite(ctx, key);
                if (art != null)
                    cardArt.Add(new InstantEventCard.EventArtSpriteEntry { key = key, sprite = art });
            }
            instantEventBar.cardArtSprites = cardArt;
            var card = MakeCard(ctx, root, "EventLogCard").gameObject;
            PlaceTopLeft(card.transform, HudLayout.EventLogLeft, HudLayout.EventLogTop,
                HudLayout.EventLogWidth, InstantEventBar.CardHeightForRows(1));
            var title = MakeTextRole(ctx, card.transform, "EventLogTitle", "EVENT LOG", TextRole.H3,
                TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink900);
            title.fontSize = 22f;
            title.characterSpacing = 2f;
            title.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(title.transform, 14f, 10f, 260f, 28f);
            var accent = Child(card.transform, "EventLogAccent", typeof(RectTransform), typeof(Image));
            accent.GetComponent<Image>().color = UiTheme.Gold400;
            accent.GetComponent<Image>().raycastTarget = false;
            PlaceTopLeft(accent.transform, 14f, 40f, 40f, 3f);

            var iconsObj = Child(card.transform, "IconsRoot", typeof(RectTransform));
            var icons = iconsObj.GetComponent<RectTransform>();
            icons.anchorMin = new Vector2(0f, 1f);
            icons.anchorMax = new Vector2(0f, 1f);
            icons.pivot = new Vector2(0f, 1f);
            icons.anchoredPosition = new Vector2(12f, -48f);
            icons.sizeDelta = new Vector2(HudLayout.EventLogWidth - 24f,
                InstantEventBar.RowHeight * InstantEventBar.MaxVisibleRows
                + HudLayout.EventLogRowSpacing * (InstantEventBar.MaxVisibleRows - 1));
            var layout = iconsObj.AddComponent<VerticalLayoutGroup>();
            layout.spacing = HudLayout.EventLogRowSpacing;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.childAlignment = TextAnchor.UpperLeft;

            // FIX-23 (VP10-05): mekân üzerindeki dünya olay pinleri bu kökte
            // runtime'da üretilir (InstantEventBar.RefreshWorldPins); tam ekran
            // gerilmiş şeffaf katman, olay yokken kapalıdır.
            var worldPinsObj = Child(root, InstantEventBar.WorldPinsRootName, typeof(RectTransform));
            var worldPinsRect = worldPinsObj.GetComponent<RectTransform>();
            worldPinsRect.anchorMin = Vector2.zero;
            worldPinsRect.anchorMax = Vector2.one;
            worldPinsRect.offsetMin = Vector2.zero;
            worldPinsRect.offsetMax = Vector2.zero;
            worldPinsObj.SetActive(false);

            card.SetActive(false);
        }

        // FIX-12 (r9): lacivert+altın karar kartı 1024x680.
        // Solda 360x480 lacivert-altın çerçeveli illüstrasyon paneli (mekân/sokak
        // arka planı kırpımı + kategoriye göre karakter portresi/katmanı + altın
        // vinyet + hafif kenar parlaması), altında "KATEGORİ DECISION" plaketi;
        // sağda başlık 28 Bold, altın ayraç, gövde 19 Regular, altın ayraç,
        // lacivert+altın seçenek satırları ve sağ üstte kapat X. Tek harf
        // monogram yoktur. Sprite referansları DecisionEventCard.ArtSpriteKeys
        // üzerinden prefab'a gömülür; görsel anahtarı yoksa EventCard portresi/
        // ikonu ve nötr dedektif silueti devreye girer.
        private static void BuildDecisionCard(BuilderContext ctx, Transform root)
        {
            var decisionCard = root.gameObject.AddComponent<DecisionEventCard>();
            AddModalDim(root);
            SetModalDimAlpha(root, 0.72f);
            var card = PanelRoot(ctx, root, "CardPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-DecisionEventCard.PanelWidth * 0.5f, -DecisionEventCard.PanelHeight * 0.5f),
                new Vector2(DecisionEventCard.PanelWidth * 0.5f, DecisionEventCard.PanelHeight * 0.5f), PanelVariant.Navy);

            if (decisionCard.artSprites == null)
                decisionCard.artSprites = new List<DecisionEventCard.DecisionArtSpriteEntry>();
            decisionCard.artSprites.Clear();
            for (int i = 0; i < DecisionEventCard.ArtSpriteKeys.Length; i++)
            {
                string key = DecisionEventCard.ArtSpriteKeys[i];
                Sprite art = FindSprite(ctx, key);
                if (art != null)
                {
                    decisionCard.artSprites.Add(new DecisionEventCard.DecisionArtSpriteEntry
                    {
                        key = key,
                        sprite = art
                    });
                }
            }

            // INT-MODALS (P12-23): sağ içerik sütununun altına ince kâğıt dokusu
            // (9-slice 64, koyu lacivert tint); başlık/gövde/seçenekler üstünde kalır.
            Sprite decisionPaper = FindSprite(ctx, DecisionEventCard.PaperTextureKey);
            if (decisionPaper != null)
            {
                var paperObj = Child(card, "PaperBackdrop", typeof(RectTransform), typeof(Image));
                var paperImage = paperObj.GetComponent<Image>();
                paperImage.sprite = decisionPaper;
                paperImage.type = Image.Type.Sliced;
                paperImage.color = DecisionEventCard.PaperBackdropTint;
                paperImage.raycastTarget = false;
                PlaceTopLeft(paperObj.transform, DecisionEventCard.PaperBackdropLeft,
                    DecisionEventCard.PaperBackdropTop,
                    DecisionEventCard.PanelWidth - DecisionEventCard.PaperBackdropLeft
                        - DecisionEventCard.PaperBackdropRight,
                    DecisionEventCard.PanelHeight - DecisionEventCard.PaperBackdropTop
                        - DecisionEventCard.PaperBackdropBottom);
            }

            // Üstte altın çerçeveli sekme: dış altın, iç lacivert.
            var tabOuter = Child(card, "SpeakerTab", typeof(RectTransform), typeof(Image));
            var tabOuterImage = tabOuter.GetComponent<Image>();
            Sprite cardSprite = FindSprite(ctx, UiTheme.CardSpriteKey, UiTheme.PillSpriteKey);
            if (cardSprite != null)
            {
                tabOuterImage.sprite = cardSprite;
                tabOuterImage.type = Image.Type.Sliced;
            }
            tabOuterImage.color = UiTheme.GoldBorder;
            var tabRect = tabOuter.GetComponent<RectTransform>();
            tabRect.anchorMin = new Vector2(0.5f, 1f);
            tabRect.anchorMax = new Vector2(0.5f, 1f);
            tabRect.pivot = new Vector2(0.5f, 0.5f);
            tabRect.anchoredPosition = new Vector2(0f, -2f);
            tabRect.sizeDelta = new Vector2(DecisionEventCard.SpeakerTabWidth, DecisionEventCard.SpeakerTabHeight);
            var tabInner = Child(tabOuter.transform, "SpeakerTabInner", typeof(RectTransform), typeof(Image));
            var tabInnerImage = tabInner.GetComponent<Image>();
            if (cardSprite != null)
            {
                tabInnerImage.sprite = cardSprite;
                tabInnerImage.type = Image.Type.Sliced;
            }
            tabInnerImage.color = UiTheme.Navy800;
            StretchFull(tabInner.GetComponent<RectTransform>(), 3f, 3f, -3f, -3f);
            var speaker = MakeTextRole(ctx, tabInner.transform, "SpeakerText", "", TextRole.H3,
                TextAlignmentOptions.Center, PanelVariant.Navy, UiTheme.Light100);
            speaker.fontSize = DecisionEventCard.SpeakerFontSize;
            speaker.fontSizeMax = DecisionEventCard.SpeakerFontSize;
            speaker.fontSizeMin = DecisionEventCard.SpeakerFontSizeMin;
            speaker.enableAutoSizing = true;
            speaker.characterSpacing = 2f;
            speaker.verticalAlignment = VerticalAlignmentOptions.Middle;
            speaker.textWrappingMode = TextWrappingModes.NoWrap;
            speaker.overflowMode = TextOverflowModes.Ellipsis;
            StretchFull(speaker.rectTransform, 18f, 2f, -18f, -2f);

            // İllüstrasyon: hafif altın kenar parlaması (çerçevenin arkasında).
            var glowObj = Child(card, "IllustrationGlow", typeof(RectTransform), typeof(Image));
            var glowImage = glowObj.GetComponent<Image>();
            glowImage.sprite = FindSprite(ctx, DecisionEventCard.GlowKey);
            glowImage.color = glowImage.sprite != null ? Color.white : new Color(0f, 0f, 0f, 0f);
            glowImage.preserveAspect = false;
            glowImage.raycastTarget = false;
            PlaceTopLeft(glowObj.transform, DecisionEventCard.PortraitLeft - 18f,
                DecisionEventCard.PortraitTop - 18f,
                DecisionEventCard.PortraitWidth + 36f, DecisionEventCard.PortraitHeight + 36f);

            // Solda altın çerçeveli 360x480 illüstrasyon paneli.
            var portraitFrame = Child(card, "PortraitFrame", typeof(RectTransform), typeof(Image));
            var frameImage = portraitFrame.GetComponent<Image>();
            if (cardSprite != null)
            {
                frameImage.sprite = cardSprite;
                frameImage.type = Image.Type.Sliced;
            }
            frameImage.color = UiTheme.GoldBorder;
            frameImage.raycastTarget = false;
            PlaceTopLeft(portraitFrame.transform, DecisionEventCard.PortraitLeft, DecisionEventCard.PortraitTop,
                DecisionEventCard.PortraitWidth, DecisionEventCard.PortraitHeight);
            var portraitBackdrop = Child(portraitFrame.transform, "PortraitBackdrop", typeof(RectTransform), typeof(Image));
            var backdropImage = portraitBackdrop.GetComponent<Image>();
            backdropImage.color = UiTheme.Navy900;
            backdropImage.raycastTarget = false;
            StretchFull(portraitBackdrop.GetComponent<RectTransform>(), 4f, 4f, -4f, -4f);
            portraitBackdrop.AddComponent<RectMask2D>();

            // Arka plan kırpımı (RectMask2D ile 352x472 pencereye kırpılır).
            var bgObj = Child(portraitBackdrop.transform, "IllustrationBG", typeof(RectTransform), typeof(Image));
            var bgImage = bgObj.GetComponent<Image>();
            bgImage.sprite = FindSprite(ctx, "bgd_street_corner");
            bgImage.color = Color.white;
            bgImage.preserveAspect = false;
            bgImage.raycastTarget = false;
            var bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0.5f, 0.5f);
            bgRect.anchorMax = new Vector2(0.5f, 0.5f);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(DecisionEventCard.PortraitHeight * 16f / 9f, DecisionEventCard.PortraitHeight);

            // Karakter arkasında sıcak altın hale.
            var haloObj = Child(portraitBackdrop.transform, "IllustrationHalo", typeof(RectTransform), typeof(Image));
            var haloImage = haloObj.GetComponent<Image>();
            haloImage.sprite = FindSprite(ctx, "ui_glow_radial_a");
            haloImage.color = UiTheme.WithAlpha(UiTheme.Gold400, 0.34f);
            haloImage.preserveAspect = true;
            haloImage.raycastTarget = false;
            var haloRect = haloObj.GetComponent<RectTransform>();
            haloRect.anchorMin = new Vector2(0.5f, 0.5f);
            haloRect.anchorMax = new Vector2(0.5f, 0.5f);
            haloRect.pivot = new Vector2(0.5f, 0.5f);
            haloRect.anchoredPosition = new Vector2(0f, 24f);
            haloRect.sizeDelta = new Vector2(300f, 300f);

            // Karakter portresi/katmanı: alt kenara hizalı 3:4.
            var portrait = Child(portraitBackdrop.transform, "PortraitImage", typeof(RectTransform), typeof(Image));
            var portraitRect = portrait.GetComponent<RectTransform>();
            portraitRect.anchorMin = new Vector2(0.5f, 0f);
            portraitRect.anchorMax = new Vector2(0.5f, 0f);
            portraitRect.pivot = new Vector2(0.5f, 0f);
            portraitRect.anchoredPosition = Vector2.zero;
            portraitRect.sizeDelta = new Vector2(DecisionEventCard.PortraitWidth - 16f, DecisionEventCard.PortraitHeight - 24f);
            var portraitImage = portrait.GetComponent<Image>();
            portraitImage.color = UiTheme.Navy700;
            portraitImage.preserveAspect = true;
            portraitImage.raycastTarget = false;

            // Olay ikonu yedeği (karakter çözülemezse).
            var iconObj = Child(portraitBackdrop.transform, "IllustrationIcon", typeof(RectTransform), typeof(Image));
            var iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(0f, 10f);
            iconRect.sizeDelta = new Vector2(200f, 200f);
            var iconImage = iconObj.GetComponent<Image>();
            iconImage.sprite = FindSprite(ctx, "icon_ai_event_alarm_a");
            iconImage.color = Color.white;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            iconObj.SetActive(false);

            // İnce altın vinyet kaplaması.
            var vignetteObj = Child(portraitBackdrop.transform, "IllustrationVignette", typeof(RectTransform), typeof(Image));
            var vignetteImage = vignetteObj.GetComponent<Image>();
            vignetteImage.sprite = FindSprite(ctx, DecisionEventCard.VignetteKey);
            vignetteImage.color = Color.white;
            vignetteImage.preserveAspect = false;
            vignetteImage.raycastTarget = false;
            StretchFull(vignetteObj.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);

            // İllüstrasyon altı kategori plaketi (boş alt-sol alanı anlamlı doldurur).
            var plateObj = Child(card, "CategoryPlate", typeof(RectTransform), typeof(Image));
            var plateImage = plateObj.GetComponent<Image>();
            plateImage.color = UiTheme.Navy900;
            plateImage.raycastTarget = false;
            var plateOutline = plateObj.AddComponent<Outline>();
            plateOutline.effectColor = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.55f);
            plateOutline.effectDistance = new Vector2(1.2f, -1.2f);
            float plateX = DecisionEventCard.PortraitLeft
                + (DecisionEventCard.PortraitWidth - DecisionEventCard.CategoryPlateWidth) * 0.5f;
            PlaceTopLeft(plateObj.transform, plateX, DecisionEventCard.CategoryPlateTop,
                DecisionEventCard.CategoryPlateWidth, DecisionEventCard.CategoryPlateHeight);
            var categoryText = MakeText(ctx, plateObj.transform, "CategoryText", "DECISION",
                DecisionEventCard.CategoryFontSize, TextAlignmentOptions.Center, true, UiTheme.Gold400);
            categoryText.fontSize = DecisionEventCard.CategoryFontSize;
            categoryText.fontSizeMax = DecisionEventCard.CategoryFontSize;
            categoryText.fontSizeMin = DecisionEventCard.CategoryFontSizeMin;
            categoryText.enableAutoSizing = true;
            categoryText.characterSpacing = 2.5f;
            categoryText.verticalAlignment = VerticalAlignmentOptions.Middle;
            categoryText.textWrappingMode = TextWrappingModes.NoWrap;
            categoryText.overflowMode = TextOverflowModes.Ellipsis;
            categoryText.raycastTarget = false;
            StretchFull(categoryText.rectTransform, 8f, 0f, -8f, 0f);

            // Sağ sütun: başlık 28 Bold + altın ayraç + gövde 19 + ayraç + seçenekler.
            float decisionContentWidth = DecisionEventCard.PanelWidth - DecisionEventCard.ContentLeft
                - DecisionEventCard.ContentRightGap;
            var title = MakeText(ctx, card, "TitleText", "", DecisionEventCard.TitleFontSize,
                TextAlignmentOptions.TopLeft, true, UiTheme.Light100);
            title.fontSize = DecisionEventCard.TitleFontSize;
            title.fontSizeMax = DecisionEventCard.TitleFontSize;
            title.fontSizeMin = DecisionEventCard.TitleFontSizeMin;
            title.enableAutoSizing = true;
            title.characterSpacing = 1f;
            title.lineSpacing = 0f;
            title.textWrappingMode = TextWrappingModes.Normal;
            title.overflowMode = TextOverflowModes.Ellipsis;
            PlaceTopLeft(title.transform, DecisionEventCard.ContentLeft, DecisionEventCard.TitleTop,
                DecisionEventCard.PanelWidth - DecisionEventCard.ContentLeft - DecisionEventCard.TitleRightGap,
                DecisionEventCard.TitleHeight);

            var titleDivider = Child(card, "TitleDivider", typeof(RectTransform), typeof(Image));
            var titleDividerImage = titleDivider.GetComponent<Image>();
            titleDividerImage.color = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.62f);
            titleDividerImage.raycastTarget = false;
            PlaceTopLeft(titleDivider.transform, DecisionEventCard.ContentLeft, DecisionEventCard.DividerOneTop,
                decisionContentWidth, DecisionEventCard.DividerHeight);

            var body = MakeText(ctx, card, "BodyText", "", DecisionEventCard.BodyFontSize,
                TextAlignmentOptions.TopLeft, false, UiTheme.ModalBodyText);
            body.fontSize = DecisionEventCard.BodyFontSize;
            body.fontSizeMax = DecisionEventCard.BodyFontSize;
            body.fontSizeMin = DecisionEventCard.BodyFontSizeMin;
            body.enableAutoSizing = true;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.overflowMode = TextOverflowModes.Ellipsis;
            body.lineSpacing = 4f;
            PlaceTopLeft(body.transform, DecisionEventCard.ContentLeft, DecisionEventCard.BodyTop,
                decisionContentWidth, DecisionEventCard.BodyHeight);

            var bodyDivider = Child(card, "BodyDivider", typeof(RectTransform), typeof(Image));
            var bodyDividerImage = bodyDivider.GetComponent<Image>();
            bodyDividerImage.color = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.62f);
            bodyDividerImage.raycastTarget = false;
            PlaceTopLeft(bodyDivider.transform, DecisionEventCard.ContentLeft, DecisionEventCard.DividerTwoTop,
                decisionContentWidth, DecisionEventCard.DividerHeight);

            var choicesObj = Child(card, "ChoicesRoot", typeof(RectTransform));
            AddRect(choicesObj, card, "ChoicesRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(DecisionEventCard.ContentLeft, -DecisionEventCard.ChoicesBottom),
                new Vector2(-DecisionEventCard.ContentRightGap, -DecisionEventCard.ChoicesTop));
            var choicesLayout = choicesObj.AddComponent<VerticalLayoutGroup>();
            choicesLayout.spacing = DecisionEventCard.ChoiceSpacing;
            choicesLayout.childControlHeight = false;
            choicesLayout.childControlWidth = true;
            choicesLayout.childForceExpandHeight = false;
            choicesLayout.childForceExpandWidth = true;
            choicesLayout.childAlignment = TextAnchor.MiddleLeft;

            // FIX-23 (r10 / VP10-12): sağ üstte 44×44 krem-altın kapsül X düğmesi;
            // kart kenarından 16 px iç pay, koyu lacivert 22 px X, hover'da altın
            // dolgu. Diğer modalların krem/gold X diliyle aynı aile.
            var closeObj = Child(card, "CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            var closeImage = closeObj.GetComponent<Image>();
            Sprite closeSprite = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
            if (closeSprite != null)
            {
                closeImage.sprite = closeSprite;
                closeImage.type = Image.Type.Sliced;
            }
            closeImage.color = DecisionEventCard.CloseSurfaceColor;
            var closeOutline = closeObj.AddComponent<Outline>();
            closeOutline.effectColor = DecisionEventCard.CloseBorderColor;
            closeOutline.effectDistance = new Vector2(2.2f, -2.2f);
            closeOutline.useGraphicAlpha = false;
            var closeRect = closeObj.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-DecisionEventCard.CloseRight, -DecisionEventCard.CloseTop);
            closeRect.sizeDelta = new Vector2(DecisionEventCard.CloseSize, DecisionEventCard.CloseSize);
            var closeLabel = MakeText(ctx, closeObj.transform, "Label", "X", DecisionEventCard.CloseFontSize,
                TextAlignmentOptions.Center, true, DecisionEventCard.CloseLabelColor);
            closeLabel.fontSize = DecisionEventCard.CloseFontSize;
            closeLabel.fontSizeMax = DecisionEventCard.CloseFontSize;
            closeLabel.fontSizeMin = 14f;
            closeLabel.enableAutoSizing = true;
            closeLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            closeLabel.textWrappingMode = TextWrappingModes.NoWrap;
            closeLabel.raycastTarget = false;
            StretchFull(closeLabel.rectTransform, 0f, 0f, 0f, 0f);
            var closeButton = closeObj.GetComponent<Button>();
            closeButton.targetGraphic = closeImage;
            closeButton.transition = Selectable.Transition.ColorTint;
            closeButton.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = DecisionEventCard.CloseHoverTint,
                pressedColor = new Color(0.88f, 0.86f, 0.82f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.78f, 0.78f, 0.82f, 1f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
        }

        // W2c (D-14): haftalık şehir sıralaması paneli. Bileşen Awake'te kendini
        // gizler; Venue sahnesinde yeni snapshot'ta, haritada Rankings düğmesiyle açılır.
        // W2c (D-14): haftalık şehir sıralaması paneli. Lacivert+altın modal.
        private static void BuildRankingPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<RankingPanel>();
            AddModalDim(root);
            SetModalDimAlpha(root, 0.72f);
            float panelWidth = RankingPanel.PanelWidth;
            float panelHeight = RankingPanel.PanelHeight;
            var panel = PanelRoot(ctx, root, "RankingPanelRoot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-panelWidth * 0.5f, -panelHeight * 0.5f),
                new Vector2(panelWidth * 0.5f, panelHeight * 0.5f), PanelVariant.Navy);
            AddModalHeader(ctx, panel, "CITY RANKINGS", UiTheme.HudRankIconKey, false);
            // Govde/empty-state icin koyu lacivert alt kart.
            var bodyCard = MakeNavySubCard(ctx, panel, "BodyCard", UiTheme.Navy700);
            PlaceTopLeft(bodyCard.transform, RankingPanel.BodyCardX, RankingPanel.BodyCardTop,
                RankingPanel.BodyCardWidth, RankingPanel.BodyCardHeight);
            var body = MakeText(ctx, panel, "BodyText", "", 24f, TextAlignmentOptions.TopLeft, false, UiTheme.ModalText);
            body.lineSpacing = 8f;
            body.overflowMode = TextOverflowModes.Ellipsis;
            body.enableAutoSizing = true;
            body.fontSizeMax = 24f;
            body.fontSizeMin = 16f;
            var bodyRect = body.GetComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0f, 1f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.offsetMin = new Vector2(64f, -572f);
            bodyRect.offsetMax = new Vector2(-64f, -108f);

            BuildRankingEmptyState(ctx, panel);

            MakeButton(ctx, panel, "CloseButton", "CLOSE", 24f, ButtonVariant.Primary);
            PlaceFixed(panel.transform.Find("CloseButton").gameObject,
                RankingPanel.CloseX, RankingPanel.CloseTop, RankingPanel.CloseWidth, RankingPanel.CloseHeight);
        }

        // FIX-9 (VP8-23): haftalik tablo henuz yokken panelin bos kalmamasi icin
        // ikon + baslik + alt baslik + 4 satirlik "haftalik tablo" onizleme
        // karti + 3 ipucu + gece 7 rozeti ayni kompozisyonda.
        private static void BuildRankingEmptyState(BuilderContext ctx, RectTransform panel)
        {
            var rootObj = Child(panel, "EmptyStateRoot", typeof(RectTransform));
            var root = rootObj.GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            var iconPlate = MakeNavySubCard(ctx, root, "IconPlate", RankingPanel.EmptyTableSurface);
            PlaceTopLeft(iconPlate.transform, RankingPanel.EmptyIconPlateX, RankingPanel.EmptyIconPlateTop,
                RankingPanel.EmptyIconPlateSize, RankingPanel.EmptyIconPlateSize);
            float iconInset = (RankingPanel.EmptyIconPlateSize - RankingPanel.EmptyIconSize) * 0.5f;

            var iconObj = Child(root, "EmptyIcon", typeof(RectTransform), typeof(Image));
            var iconImage = iconObj.GetComponent<Image>();
            Sprite trophy = FindSprite(ctx, UiTheme.HudRankIconKey, UiTheme.HudReputationIconKey);
            if (trophy != null) iconImage.sprite = trophy;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            iconImage.color = trophy != null ? Color.white : UiTheme.Gold400;
            PlaceTopLeft(iconObj.transform, RankingPanel.EmptyIconPlateX + iconInset,
                RankingPanel.EmptyIconPlateTop + iconInset,
                RankingPanel.EmptyIconSize, RankingPanel.EmptyIconSize);

            var title = MakeText(ctx, root, "EmptyTitle", "NO WEEKLY TABLE YET", RankingPanel.EmptyTitleFontSize,
                TextAlignmentOptions.Center, true, RankingPanel.EmptyTitleColor);
            title.characterSpacing = 2f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.enableAutoSizing = true;
            title.fontSizeMax = RankingPanel.EmptyTitleFontSize;
            title.fontSizeMin = 22f;
            title.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(title.transform, RankingPanel.EmptyTitleLeft, RankingPanel.EmptyTitleTop,
                RankingPanel.EmptyTitleWidth, RankingPanel.EmptyTitleHeight);

            var subtitle = MakeText(ctx, root, "EmptySubtitle", "The first city ranking is posted on night 7.",
                RankingPanel.EmptySubtitleFontSize, TextAlignmentOptions.Center, false, RankingPanel.EmptyBodyColor);
            subtitle.textWrappingMode = TextWrappingModes.NoWrap;
            subtitle.overflowMode = TextOverflowModes.Ellipsis;
            subtitle.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(subtitle.transform, RankingPanel.EmptyTitleLeft, RankingPanel.EmptySubtitleTop,
                RankingPanel.EmptyTitleWidth, RankingPanel.EmptySubtitleHeight);

            // --- Haftalik tablo onizlemesi ---
            var table = MakeNavySubCard(ctx, root, "TablePreview", RankingPanel.EmptyTableSurface);
            PlaceTopLeft(table.transform, RankingPanel.EmptyTableX, RankingPanel.EmptyTableTop,
                RankingPanel.EmptyTableWidth, RankingPanel.EmptyTableHeight);
            Transform tableRoot = table.transform;

            var tableTitle = MakeText(ctx, tableRoot, "TableTitle", RankingPanel.LiveTableTitleText,
                RankingPanel.EmptyTableHeaderFontSize, TextAlignmentOptions.Left, false, UiTheme.Gold400);
            ApplyFont(tableTitle, ctx.BodyBoldFont ?? ctx.BodyFont);
            tableTitle.fontStyle = FontStyles.Bold;
            tableTitle.characterSpacing = 1.2f;
            tableTitle.verticalAlignment = VerticalAlignmentOptions.Middle;
            tableTitle.textWrappingMode = TextWrappingModes.NoWrap;
            tableTitle.overflowMode = TextOverflowModes.Ellipsis;
            tableTitle.enableAutoSizing = true;
            tableTitle.fontSizeMax = RankingPanel.EmptyTableHeaderFontSize;
            tableTitle.fontSizeMin = 14f;
            PlaceFixed(tableTitle.gameObject, 18f, 8f, 500f, 24f);

            var tablePosted = MakeText(ctx, tableRoot, "TablePostedText", "Posts night 7",
                RankingPanel.EmptyTableHeaderFontSize, TextAlignmentOptions.Right, false, UiTheme.Light100);
            ApplyFont(tablePosted, ctx.BodySemiBoldFont ?? ctx.BodyFont);
            tablePosted.verticalAlignment = VerticalAlignmentOptions.Middle;
            tablePosted.textWrappingMode = TextWrappingModes.NoWrap;
            tablePosted.overflowMode = TextOverflowModes.Ellipsis;
            tablePosted.enableAutoSizing = true;
            tablePosted.fontSizeMax = RankingPanel.EmptyTableHeaderFontSize;
            tablePosted.fontSizeMin = 14f;
            PlaceFixed(tablePosted.gameObject, 590f, 7f, 232f, 26f);

            string[] columns = RankingPanel.EmptyColumnHeaders;
            float[] columnX = { 18f, 92f, 420f, 560f };
            float[] columnW = { 70f, 300f, 120f, 130f };
            TextAlignmentOptions[] columnAlign =
            {
                TextAlignmentOptions.Left, TextAlignmentOptions.Left, TextAlignmentOptions.Right,
                TextAlignmentOptions.Right
            };
            for (int c = 0; c < columns.Length; c++)
            {
                var head = MakeText(ctx, tableRoot, "ColumnHeader" + c, columns[c],
                    RankingPanel.EmptyTableColumnFontSize, columnAlign[c], false, UiTheme.Light400);
                ApplyFont(head, ctx.BodySemiBoldFont ?? ctx.BodyFont);
                head.characterSpacing = 0.8f;
                head.verticalAlignment = VerticalAlignmentOptions.Middle;
                head.textWrappingMode = TextWrappingModes.NoWrap;
                head.overflowMode = TextOverflowModes.Ellipsis;
                head.enableAutoSizing = true;
                head.fontSizeMax = RankingPanel.EmptyTableColumnFontSize;
                head.fontSizeMin = 13f;
                PlaceFixed(head.gameObject, columnX[c], 39f, columnW[c], 22f);
            }

            var divider = Child(tableRoot, "TableDivider", typeof(RectTransform), typeof(Image));
            divider.GetComponent<Image>().color = UiTheme.Hex("33455A");
            divider.GetComponent<Image>().raycastTarget = false;
            PlaceFixed(divider, 18f, 63f, 804f, 1f);

            float[] nameBarWidths = { 190f, 150f, 176f, 128f };
            for (int r = 0; r < RankingPanel.EmptyTableRowCount; r++)
            {
                var row = Child(tableRoot, "PreviewRow" + (r + 1), typeof(RectTransform), typeof(Image));
                row.GetComponent<Image>().color = r == 3
                    ? RankingPanel.EmptyTablePlayerRowSurface
                    : RankingPanel.EmptyTableRowSurface;
                row.GetComponent<Image>().raycastTarget = false;
                PlaceFixed(row, RankingPanel.EmptyTableRowX,
                    RankingPanel.EmptyTableRowTop + r * RankingPanel.EmptyTableRowPitch,
                    RankingPanel.EmptyTableRowWidth, RankingPanel.EmptyTableRowHeight);

                var rank = MakeText(ctx, row.transform, "RankText", "#" + (r + 1),
                    RankingPanel.EmptyTableRankFontSize, TextAlignmentOptions.Left, false, UiTheme.Gold400);
                ApplyFont(rank, ctx.BodyBoldFont ?? ctx.BodyFont);
                rank.verticalAlignment = VerticalAlignmentOptions.Middle;
                rank.textWrappingMode = TextWrappingModes.NoWrap;
                rank.overflowMode = TextOverflowModes.Ellipsis;
                PlaceFixed(rank.gameObject, 12f, 0f, 60f, RankingPanel.EmptyTableRowHeight);

                var nameBar = Child(row.transform, "NameBar", typeof(RectTransform), typeof(Image));
                nameBar.GetComponent<Image>().color = RankingPanel.EmptyTableBarColor;
                nameBar.GetComponent<Image>().raycastTarget = false;
                PlaceFixed(nameBar, 82f, 9f, nameBarWidths[r], 12f);

                float[] valueX = { 410f, 550f };
                float[] valueW = { 120f, 130f };
                for (int v = 0; v < valueX.Length; v++)
                {
                    var dash = MakeText(ctx, row.transform, "Value" + v, "—",
                        RankingPanel.EmptyTableValueFontSize, TextAlignmentOptions.Right, false, UiTheme.Light400);
                    dash.verticalAlignment = VerticalAlignmentOptions.Middle;
                    dash.textWrappingMode = TextWrappingModes.NoWrap;
                    dash.overflowMode = TextOverflowModes.Ellipsis;
                    PlaceFixed(dash.gameObject, valueX[v], 0f, valueW[v], RankingPanel.EmptyTableRowHeight);
                }
            }

            // --- 3 ipucu satiri (V64: tek metrik = mekan degeri; formul tek satir) ---
            string[] tips = RankingPanel.EmptyTipTexts;
            for (int i = 0; i < tips.Length; i++)
            {
                float top = RankingPanel.EmptyTipTop + i * RankingPanel.EmptyTipPitch;
                var dot = Child(root, "TipDot" + i, typeof(RectTransform), typeof(Image));
                var dotImage = dot.GetComponent<Image>();
                dotImage.color = UiTheme.Gold400;
                dotImage.raycastTarget = false;
                PlaceTopLeft(dot.transform, RankingPanel.EmptyTipX + 2f, top + 9f, 8f, 8f);
                var tip = MakeText(ctx, root, "TipText" + i, tips[i], RankingPanel.EmptyTipFontSize,
                    TextAlignmentOptions.Left, false, UiTheme.Light100);
                tip.textWrappingMode = TextWrappingModes.NoWrap;
                tip.overflowMode = TextOverflowModes.Ellipsis;
                tip.enableAutoSizing = true;
                tip.fontSizeMax = RankingPanel.EmptyTipFontSize;
                tip.fontSizeMin = 15f;
                tip.verticalAlignment = VerticalAlignmentOptions.Middle;
                PlaceTopLeft(tip.transform, RankingPanel.EmptyTipTextLeft, top,
                    RankingPanel.EmptyTipWidth, RankingPanel.EmptyTipHeight);
            }

            var badge = Child(root, "FirstTableBadge", typeof(RectTransform), typeof(Image));
            ApplyPillStyle(ctx, badge.GetComponent<Image>());
            // HCI18-30: altin buton gorunumu yerine ikincil bilgi cipi.
            badge.GetComponent<Image>().color = RankingPanel.BadgeInfoBackground;
            badge.GetComponent<Image>().raycastTarget = false;
            var badgeOutline = badge.AddComponent<Outline>();
            badgeOutline.effectColor = RankingPanel.BadgeInfoBorder;
            badgeOutline.effectDistance = new Vector2(1.5f, -1.5f);
            PlaceTopLeft(badge.transform, RankingPanel.BadgeX, RankingPanel.BadgeTop,
                RankingPanel.BadgeWidth, RankingPanel.BadgeHeight);
            var badgeText = MakeText(ctx, badge.transform, "FirstTableBadgeText", "FIRST TABLE · NIGHT 7",
                RankingPanel.BadgeFontSize, TextAlignmentOptions.Center, false, RankingPanel.BadgeInfoTextColor);
            ApplyFont(badgeText, ctx.BodyBoldFont ?? ctx.BodyFont);
            badgeText.characterSpacing = 1.5f;
            badgeText.verticalAlignment = VerticalAlignmentOptions.Middle;
            badgeText.textWrappingMode = TextWrappingModes.NoWrap;
            badgeText.overflowMode = TextOverflowModes.Ellipsis;
            StretchFull(badgeText.rectTransform, 12f, 2f, -12f, -2f);
        }

        // W2c: mekân üzerinde tema seti rozeti (Plan panelinden ayrı küçük overlay).
        // W2c: mekân üzerinde tema seti rozeti (küçük krem kapsül).
        private static void BuildThemeSetBadge(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<ThemeSetBadgeView>();
            var badgeRect = StretchTopLeft(root, "BadgeRoot", HudBottomOffset + 8f, 44f, 380f);
            var badge = badgeRect.gameObject;
            ApplyPillStyle(ctx, badge.AddComponent<Image>());
            MakeText(ctx, badge.transform, "BadgeText", "", 18f, TextAlignmentOptions.Left, false, UiTheme.Ink900);
            var text = badge.transform.Find("BadgeText").GetComponent<RectTransform>();
            text.anchorMin = new Vector2(0f, 0f);
            text.anchorMax = new Vector2(1f, 1f);
            text.offsetMin = new Vector2(16f, 4f);
            text.offsetMax = new Vector2(-16f, -4f);
            text.GetComponent<TextMeshProUGUI>().verticalAlignment = VerticalAlignmentOptions.Middle;
        }

        private static void BuildCareerSummaryPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<CareerSummaryPanel>();
            var bgObj = Child(root, "BackgroundImage", typeof(RectTransform), typeof(Image));
            var bgImage = bgObj.GetComponent<Image>();
            Sprite bgSprite = FindSprite(ctx, "bg_career_summary");
            if (bgSprite != null) bgImage.sprite = bgSprite;
            else bgImage.color = UiTheme.SceneSlate;
            bgImage.preserveAspect = false;
            bgImage.raycastTarget = false;
            AddRect(bgObj, root, "BackgroundImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var panel = PanelRoot(ctx, root, "SummaryPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-560f, -420f), new Vector2(560f, 420f), PanelVariant.Navy);
            AddModalHeader(ctx, panel, "CAREER SUMMARY", UiTheme.HudRankIconKey, false);
            var body = MakeText(ctx, panel, "BodyText", "", 24f, TextAlignmentOptions.TopLeft, false, UiTheme.ModalText);
            var bodyRect = body.GetComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0f, 1f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.offsetMin = new Vector2(44f, -700f);
            bodyRect.offsetMax = new Vector2(-44f, -104f);
            MakeButton(ctx, panel, "EndlessButton", "KEEP GOING (ENDLESS)", 22f, ButtonVariant.Primary);
            PlaceFixed(panel.transform.Find("EndlessButton").gameObject, 56f, 760f, 400f, 56f);
            MakeButton(ctx, panel, "MenuButton", "MAIN MENU", 22f, ButtonVariant.Secondary);
            PlaceFixed(panel.transform.Find("MenuButton").gameObject, 472f, 760f, 280f, 56f);
            MakeButton(ctx, panel, "QuitButton", "QUIT", 22f, ButtonVariant.Secondary);
            PlaceFixed(panel.transform.Find("QuitButton").gameObject, 768f, 760f, 280f, 56f);
        }

        // RP-2 (AD-17): ayarlar lacivert+altın modal; slider rayı #33455A,
        // dolgu #F6C34E, 26 px krem tutamaç; toggle açık yeşil #4AB16C;
        // çözünürlük düğmeleri lacivert ikincil, RESUME altın birincil.
        private static void BuildPauseSettingsPanel(BuilderContext ctx, Transform root)
        {
            var settingsPanel = root.gameObject.AddComponent<PauseSettingsPanel>();
            float halfWidth = PauseSettingsPanel.PanelWidth * 0.5f;
            float halfHeight = PauseSettingsPanel.PanelHeight * 0.5f;
            var panel = PanelRoot(ctx, root, "SettingsPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-halfWidth, -halfHeight), new Vector2(halfWidth, halfHeight), PanelVariant.Navy);
            // Modal karartma panelin ilk cocugudur; panel gizlenince kapanir.
            AddModalDimInPanel(panel);
            AddMedallionModalHeader(ctx, panel, "SETTINGS", "ui_g_icon_gear", false, "TitleText",
                PauseSettingsPanel.MenuHeaderKicker);

            BuildSettingsSectionHeader(ctx, panel, 0, "SectionAudio", "AUDIO", "ui_g_icon_audio");
            BuildSettingsSliderRow(ctx, panel, "MasterVolumeSlider", "MasterVolumeValueText", "Master volume", 0);
            BuildSettingsSliderRow(ctx, panel, "SfxVolumeSlider", "SfxVolumeValueText", "Effects volume", 1);

            BuildSettingsSectionHeader(ctx, panel, 1, "SectionDisplay", "DISPLAY", "ui_g_icon_display");
            BuildSettingsSwitchRow(ctx, panel, "FullscreenToggle", "FullscreenLabel", "Fullscreen", 0);
            BuildSettingsResolutionCard(ctx, panel, "Resolution1920Button", "1920 × 1080", "Full HD · 16:9", 0,
                UiTheme.SettingsResolutionMedKey);
            BuildSettingsResolutionCard(ctx, panel, "Resolution720Button", "1280 × 720", "HD · 16:9", 1,
                UiTheme.SettingsResolutionLowKey);

            BuildSettingsSectionHeader(ctx, panel, 2, "SectionGameplay", "GAMEPLAY", "ui_g_icon_gameplay");
            BuildSettingsSwitchRow(ctx, panel, "TutorialToggle", "TutorialLabel", "Kara Necmi's tips", 1);

            Rect resume = PauseSettingsPanel.ResumeRect();
            Button resumeButton = MakeButton(ctx, panel, "ResumeButton", PauseSettingsPanel.MenuPrimaryLabel, 24f, ButtonVariant.Primary);
            PlaceFixed(resumeButton.gameObject, resume.x, resume.y, resume.width, resume.height);
            SettingsAddShadow(resumeButton.gameObject, 0.42f, -5f);

            Button save = MakeButton(ctx, panel, "SaveGameButton", "SAVE GAME", 19f, ButtonVariant.GoldGhost);
            PlaceFixed(save.gameObject, PauseSettingsPanel.ContentLeft, PauseSettingsPanel.ResumeTop, 212f,
                PauseSettingsPanel.ResumeHeight);

            Button back = MakeButton(ctx, panel, "BackToMenuButton", "Back to menu", 18f, ButtonVariant.GoldGhost);
            PlaceFixed(back.gameObject, (PauseSettingsPanel.PanelWidth - 240f) * 0.5f,
                PauseSettingsPanel.BackToMenuTop, 240f, PauseSettingsPanel.BackToMenuHeight);

            // INT-MENU (P12): çözünürlük thumbnail'ları (Düşük / Orta / Yüksek).
            // PauseSettingsPanel tam ekran durumuna göre 1920 kartında Orta ↔
            // Yüksek arasında geçiş yapar; asset yoksa null kalır ve glif korunur.
            SetSerializedRef(settingsPanel, "resolutionLowThumbnail",
                FindSprite(ctx, UiTheme.SettingsResolutionLowKey));
            SetSerializedRef(settingsPanel, "resolutionMedThumbnail",
                FindSprite(ctx, UiTheme.SettingsResolutionMedKey));
            SetSerializedRef(settingsPanel, "resolutionHighThumbnail",
                FindSprite(ctx, UiTheme.SettingsResolutionHighKey));
        }

        /// <summary>
        /// Lacivert modal başlığı + altın ikon madalyonu: 46 px madalyon
        /// (altın halka + lacivert göbek), 24 px altın ikon, 30 px büyük harf
        /// başlık ve sağda küçük ipucu metni. Ayarlar ve krediler aynı dili
        /// kullanır; AddModalHeader dokunulmadan bırakılır (diğer paneller).
        /// </summary>
        private static RectTransform AddMedallionModalHeader(BuilderContext ctx, RectTransform panel, string title,
            string iconKey, bool withCloseButton, string titleName, string kicker)
        {
            var headerObj = Child(panel, "Header", typeof(RectTransform), typeof(Image));
            var headerImage = headerObj.GetComponent<Image>();
            headerImage.color = UiTheme.ModalHeaderColor;
            var header = headerObj.GetComponent<RectTransform>();
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(14f, -14f - PauseSettingsPanel.HeaderHeight);
            header.offsetMax = new Vector2(-14f, -14f);

            const float medallionSize = 46f;
            var medallionObj = Child(header, "HeaderMedallion", typeof(RectTransform), typeof(Image));
            var medallion = medallionObj.GetComponent<Image>();
            medallion.sprite = FindSprite(ctx, "ui_g_medallion_gold", UiTheme.PillSpriteKey);
            medallion.type = Image.Type.Simple;
            medallion.preserveAspect = true;
            medallion.color = Color.white;
            medallion.raycastTarget = false;
            var medallionRect = medallionObj.GetComponent<RectTransform>();
            medallionRect.anchorMin = new Vector2(0f, 0.5f);
            medallionRect.anchorMax = new Vector2(0f, 0.5f);
            medallionRect.pivot = new Vector2(0f, 0.5f);
            medallionRect.anchoredPosition = new Vector2(16f, 0f);
            medallionRect.sizeDelta = new Vector2(medallionSize, medallionSize);

            Sprite icon = FindSprite(ctx, iconKey);
            if (icon != null)
            {
                var iconObj = Child(medallionObj.transform, "HeaderIcon", typeof(RectTransform), typeof(Image));
                var iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = icon;
                iconImage.preserveAspect = true;
                iconImage.color = UiTheme.Gold400;
                iconImage.raycastTarget = false;
                var iconRect = iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.anchoredPosition = Vector2.zero;
                iconRect.sizeDelta = new Vector2(26f, 26f);
            }

            float textLeft = 16f + medallionSize + 14f;
            var titleText = MakeTextRole(ctx, header, titleName, title, TextRole.H2,
                TextAlignmentOptions.Left, PanelVariant.Navy, UiTheme.Light100);
            titleText.verticalAlignment = VerticalAlignmentOptions.Middle;
            titleText.fontSize = 30f;
            titleText.characterSpacing = 4f;
            titleText.overflowMode = TextOverflowModes.Ellipsis;
            var titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(textLeft, 2f);
            titleRect.offsetMax = new Vector2(withCloseButton ? -68f : -200f, -2f);

            if (!string.IsNullOrEmpty(kicker))
            {
                var kickerText = MakeText(ctx, header, "HeaderKicker", kicker, 16f,
                    TextAlignmentOptions.MidlineRight, false, UiTheme.ModalMuted);
                kickerText.fontStyle = FontStyles.Bold;
                kickerText.characterSpacing = 2f;
                kickerText.verticalAlignment = VerticalAlignmentOptions.Middle;
                kickerText.textWrappingMode = TextWrappingModes.NoWrap;
                kickerText.overflowMode = TextOverflowModes.Ellipsis;
                var kickerRect = kickerText.rectTransform;
                kickerRect.anchorMin = new Vector2(0f, 0f);
                kickerRect.anchorMax = new Vector2(1f, 1f);
                kickerRect.offsetMin = new Vector2(textLeft, 2f);
                kickerRect.offsetMax = new Vector2(withCloseButton ? -68f : -20f, -2f);
            }

            var accentObj = Child(header, "HeaderAccent", typeof(RectTransform), typeof(Image));
            accentObj.GetComponent<Image>().color = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.85f);
            accentObj.GetComponent<Image>().raycastTarget = false;
            var accent = accentObj.GetComponent<RectTransform>();
            accent.anchorMin = new Vector2(0f, 0f);
            accent.anchorMax = new Vector2(1f, 0f);
            accent.pivot = new Vector2(0.5f, 0f);
            accent.offsetMin = new Vector2(8f, 0f);
            accent.offsetMax = new Vector2(-8f, 2f);

            if (withCloseButton)
            {
                var close = MakeButton(ctx, header, "HeaderCloseButton", "X", 22f, ButtonVariant.Secondary);
                var closeRect = close.GetComponent<RectTransform>();
                closeRect.anchorMin = new Vector2(1f, 0.5f);
                closeRect.anchorMax = new Vector2(1f, 0.5f);
                closeRect.pivot = new Vector2(1f, 0.5f);
                closeRect.anchoredPosition = new Vector2(-10f, 0f);
                // A11Y18-06: başlık kapatma X'i 44×44 dokunma hedefi.
                closeRect.sizeDelta = new Vector2(44f, 44f);
            }
            return header;
        }

        // Ayarlar bolum basligi: kucuk altin ikon + krem-altin ince cizgi +
        // 19 px altin BUYUK HARF baslik (AUDIO / DISPLAY / GAMEPLAY).
        private static void BuildSettingsSectionHeader(BuilderContext ctx, RectTransform panel, int index,
            string objectName, string label, string iconKey)
        {
            Rect rect = PauseSettingsPanel.SectionTitleRect(index);
            var row = Child(panel, objectName, typeof(RectTransform));
            PlaceFixed(row, rect.x, rect.y, rect.width, rect.height);

            Sprite icon = FindSprite(ctx, iconKey);
            if (icon != null)
            {
                var iconObj = Child(row.transform, "SectionIcon", typeof(RectTransform), typeof(Image));
                var iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = icon;
                iconImage.preserveAspect = true;
                iconImage.color = PauseSettingsPanel.SectionTitleColor;
                iconImage.raycastTarget = false;
                PlaceFixed(iconObj, 0f, 2f, PauseSettingsPanel.SectionIconSize,
                    PauseSettingsPanel.SectionIconSize);
            }
            var title = MakeText(ctx, row.transform, "SectionLabel", label,
                PauseSettingsPanel.SectionTitleFontSize, TextAlignmentOptions.MidlineLeft, false,
                PauseSettingsPanel.SectionTitleColor);
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 3f;
            title.verticalAlignment = VerticalAlignmentOptions.Middle;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(title.gameObject, PauseSettingsPanel.SectionIconSize + 10f, 0f,
                PauseSettingsPanel.SectionRuleX - PauseSettingsPanel.SectionIconSize - 18f,
                PauseSettingsPanel.SectionTitleHeight);

            var ruleObj = Child(row.transform, "SectionRule", typeof(RectTransform), typeof(Image));
            var rule = ruleObj.GetComponent<Image>();
            rule.color = PauseSettingsPanel.SectionRuleColor;
            rule.raycastTarget = false;
            PlaceFixed(ruleObj, PauseSettingsPanel.SectionRuleX, PauseSettingsPanel.SectionTitleHeight * 0.5f - 1f,
                rect.width - PauseSettingsPanel.SectionRuleX, 2f);
        }

        // Ses satiri: 21 px etiket, altin dolgulu yuvarlak ray, krem-altin
        // yuvarlak tutamac (32 px halka + 24 px krem cekirdek) ve sagda
        // yuzde cipi ("70%").
        private static void BuildSettingsSliderRow(BuilderContext ctx, RectTransform panel, string sliderName,
            string valueTextName, string label, int index)
        {
            Rect labelRect = PauseSettingsPanel.SliderLabelRect(index);
            var labelText = MakeText(ctx, panel, sliderName + "Label", label,
                PauseSettingsPanel.RowLabelFontSize, TextAlignmentOptions.MidlineLeft, false,
                PauseSettingsPanel.RowLabelColor);
            ApplyFont(labelText, ctx.BodySemiBoldFont ?? ctx.BodyFont);
            labelText.verticalAlignment = VerticalAlignmentOptions.Middle;
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(labelText.gameObject, labelRect.x, labelRect.y, labelRect.width, labelRect.height);

            Rect rowRect = PauseSettingsPanel.SliderRowRect(index);
            var obj = Child(panel, sliderName, typeof(RectTransform), typeof(Slider));
            PlaceFixed(obj, rowRect.x, rowRect.y, rowRect.width, rowRect.height);
            var slider = obj.GetComponent<Slider>();

            Sprite pill = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
            var bgObj = Child(obj.transform, "Background", typeof(RectTransform), typeof(Image));
            var bgImage = bgObj.GetComponent<Image>();
            if (pill != null)
            {
                bgImage.sprite = pill;
                bgImage.type = Image.Type.Sliced;
                bgImage.pixelsPerUnitMultiplier = 4f;
            }
            bgImage.color = PauseSettingsPanel.SliderTrackColor;
            var bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(1f, 0.5f);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(0f, PauseSettingsPanel.SliderTrackHeight);

            var fillArea = Child(obj.transform, "Fill Area", typeof(RectTransform));
            var fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRect.pivot = new Vector2(0.5f, 0.5f);
            fillAreaRect.offsetMin = new Vector2(0f, -PauseSettingsPanel.SliderTrackHeight * 0.5f);
            fillAreaRect.offsetMax = new Vector2(0f, PauseSettingsPanel.SliderTrackHeight * 0.5f);
            var fillObj = Child(fillArea.transform, "Fill", typeof(RectTransform), typeof(Image));
            var fillImage = fillObj.GetComponent<Image>();
            if (pill != null)
            {
                fillImage.sprite = pill;
                fillImage.type = Image.Type.Sliced;
                fillImage.pixelsPerUnitMultiplier = 4f;
            }
            fillImage.color = PauseSettingsPanel.SliderFillColor;
            var fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            var handleArea = Child(obj.transform, "Handle Slide Area", typeof(RectTransform));
            var handleAreaRect = handleArea.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.pivot = new Vector2(0.5f, 0.5f);
            handleAreaRect.offsetMin = new Vector2(PauseSettingsPanel.SliderKnobOuter * 0.5f, 0f);
            handleAreaRect.offsetMax = new Vector2(-PauseSettingsPanel.SliderKnobOuter * 0.5f, 0f);

            var handleObj = Child(handleArea.transform, "Handle", typeof(RectTransform));
            var handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(PauseSettingsPanel.SliderKnobOuter,
                PauseSettingsPanel.SliderKnobOuter);

            var ringObj = Child(handleObj.transform, "HandleRing", typeof(RectTransform), typeof(Image));
            var ringImage = ringObj.GetComponent<Image>();
            if (pill != null)
            {
                ringImage.sprite = pill;
                ringImage.type = Image.Type.Sliced;
                ringImage.pixelsPerUnitMultiplier = 2f;
            }
            ringImage.color = PauseSettingsPanel.SliderKnobRingColor;
            ringImage.raycastTarget = true;
            var ringRect = ringObj.GetComponent<RectTransform>();
            ringRect.anchorMin = Vector2.zero;
            ringRect.anchorMax = Vector2.one;
            ringRect.offsetMin = Vector2.zero;
            ringRect.offsetMax = Vector2.zero;

            var knobObj = Child(handleObj.transform, "HandleKnob", typeof(RectTransform), typeof(Image));
            var knobImage = knobObj.GetComponent<Image>();
            if (pill != null)
            {
                knobImage.sprite = pill;
                knobImage.type = Image.Type.Sliced;
                knobImage.pixelsPerUnitMultiplier = 2f;
            }
            knobImage.color = PauseSettingsPanel.SliderKnobColor;
            knobImage.raycastTarget = true;
            var knobRect = knobObj.GetComponent<RectTransform>();
            knobRect.anchorMin = new Vector2(0.5f, 0.5f);
            knobRect.anchorMax = new Vector2(0.5f, 0.5f);
            knobRect.pivot = new Vector2(0.5f, 0.5f);
            knobRect.anchoredPosition = Vector2.zero;
            knobRect.sizeDelta = new Vector2(PauseSettingsPanel.SliderKnobInner,
                PauseSettingsPanel.SliderKnobInner);

            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = ringImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.06f, 1.04f, 1f, 1f),
                pressedColor = new Color(0.92f, 0.92f, 0.92f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };

            Rect chipRect = PauseSettingsPanel.ValueChipRect(index);
            var chip = MakePill(ctx, panel, valueTextName + "Chip", PauseSettingsPanel.ValueChipColor);
            chip.color = PauseSettingsPanel.ValueChipColor;
            var chipOutline = chip.gameObject.AddComponent<Outline>();
            chipOutline.effectColor = PauseSettingsPanel.ValueChipBorderColor;
            chipOutline.effectDistance = new Vector2(1.5f, -1.5f);
            PlaceFixed(chip.gameObject, chipRect.x, chipRect.y, chipRect.width, chipRect.height);
            var valueText = MakeText(ctx, chip.transform, valueTextName, "100%",
                PauseSettingsPanel.PercentFontSize, TextAlignmentOptions.Center, false,
                PauseSettingsPanel.PercentColor);
            valueText.fontStyle = FontStyles.Bold;
            valueText.verticalAlignment = VerticalAlignmentOptions.Middle;
            valueText.textWrappingMode = TextWrappingModes.NoWrap;
            valueText.overflowMode = TextOverflowModes.Ellipsis;
            StretchFull(valueText.rectTransform, 10f, 2f, -10f, -2f);
        }

        // Gercek anahtar: 56×32 ray (kapali lacivert / acik yesil), 24 px
        // yuvarlak topuz, 1.5 px krem %55 kenar; 44 px satir PauseSettingsPanel'de
        // tamamen tiklanabilir; durum UiToggleSwitch'te.
        private static void BuildSettingsSwitchRow(BuilderContext ctx, RectTransform panel, string toggleName,
            string labelName, string label, int index)
        {
            Rect row = PauseSettingsPanel.ToggleRowRect(index);
            Rect rect = PauseSettingsPanel.ToggleSwitchRect(index);
            var toggleObj = Child(panel, toggleName, typeof(RectTransform), typeof(Image), typeof(Toggle),
                typeof(UiToggleSwitch));
            PlaceFixed(toggleObj, rect.x, rect.y, rect.width, rect.height);
            var bgImage = toggleObj.GetComponent<Image>();
            Sprite pill = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
            if (pill != null)
            {
                bgImage.sprite = pill;
                bgImage.type = Image.Type.Sliced;
                bgImage.pixelsPerUnitMultiplier = 2.2f;
            }
            bgImage.color = PauseSettingsPanel.ToggleOffColor;
            var outline = toggleObj.AddComponent<Outline>();
            outline.effectColor = UiToggleSwitch.TrackEdgeColor;
            outline.effectDistance = new Vector2(UiToggleSwitch.EdgeWidth, -UiToggleSwitch.EdgeWidth);

            var toggle = toggleObj.GetComponent<Toggle>();
            toggle.targetGraphic = bgImage;
            toggle.transition = Selectable.Transition.ColorTint;
            toggle.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f),
                pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            toggle.isOn = false;
            // Prefabda serilestirilmis durum kapali gorselle tutarli (lacivert
            // ray + solda krem topuz); gercek durum calisma aninda
            // SetIsOnWithoutNotify + UiToggleSwitch.ApplyState ile oturtulur.

            var knobObj = Child(toggleObj.transform, "Knob", typeof(RectTransform), typeof(Image));
            var knobImage = knobObj.GetComponent<Image>();
            if (pill != null)
            {
                knobImage.sprite = pill;
                knobImage.type = Image.Type.Sliced;
                knobImage.pixelsPerUnitMultiplier = 2f;
            }
            knobImage.color = PauseSettingsPanel.ToggleKnobColor;
            knobImage.raycastTarget = false;
            var knobRect = knobObj.GetComponent<RectTransform>();
            knobRect.anchorMin = new Vector2(0f, 0.5f);
            knobRect.anchorMax = new Vector2(0f, 0.5f);
            knobRect.pivot = new Vector2(0.5f, 0.5f);
            knobRect.anchoredPosition = new Vector2(
                UiToggleSwitch.KnobPadding + UiToggleSwitch.KnobSize * 0.5f, 0f);
            knobRect.sizeDelta = new Vector2(UiToggleSwitch.KnobSize, UiToggleSwitch.KnobSize);
            var knobShadow = knobObj.AddComponent<Shadow>();
            knobShadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            knobShadow.effectDistance = new Vector2(0f, -1.5f);
            knobShadow.useGraphicAlpha = true;

            var labelText = MakeText(ctx, panel, labelName, label,
                PauseSettingsPanel.ToggleLabelFontSize, TextAlignmentOptions.MidlineLeft, false,
                PauseSettingsPanel.RowLabelColor);
            ApplyFont(labelText, ctx.BodySemiBoldFont ?? ctx.BodyFont);
            labelText.verticalAlignment = VerticalAlignmentOptions.Middle;
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.overflowMode = TextOverflowModes.Ellipsis;
            labelText.raycastTarget = false;
            PlaceFixed(labelText.gameObject, PauseSettingsPanel.ToggleLabelX, row.y,
                PauseSettingsPanel.ContentWidth - PauseSettingsPanel.ToggleLabelX,
                PauseSettingsPanel.ToggleRowHeight);
        }

        // Cozunurluk segment karti: 16:9 P12 thumbnail (yoksa oran glifi) +
        // cozunurluk + alt bilgi; secili kartta 2.5 px altin cerceve ve onay rozeti.
        private static void BuildSettingsResolutionCard(BuilderContext ctx, RectTransform panel, string buttonName,
            string title, string sub, int index, string thumbnailKey)
        {
            Rect rect = PauseSettingsPanel.ResolutionCardRect(index);
            var obj = Child(panel, buttonName, typeof(RectTransform), typeof(Image), typeof(Button),
                typeof(UiButtonHover), typeof(UiGoldOutlineHover));
            PlaceFixed(obj, rect.x, rect.y, rect.width, rect.height);
            var image = obj.GetComponent<Image>();
            Sprite pill = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
            if (pill != null)
            {
                image.sprite = pill;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1.4f;
            }
            image.color = PauseSettingsPanel.UnselectedResolutionColor;
            var outline = obj.AddComponent<Outline>();
            outline.effectColor = PauseSettingsPanel.ResolutionUnselectedFrameColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            SettingsAddShadow(obj, 0.32f, -3f);

            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f),
                pressedColor = new Color(0.94f, 0.94f, 0.94f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.8f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };

            Sprite thumbnail = FindSprite(ctx, thumbnailKey);
            Sprite glyph = thumbnail ?? FindSprite(ctx, "ui_g_icon_ratio_169");
            if (glyph != null)
            {
                bool hasThumbnail = thumbnail != null;
                var glyphObj = Child(obj.transform, hasThumbnail ? "ResolutionThumbnail" : "RatioGlyph",
                    typeof(RectTransform), typeof(Image));
                var glyphImage = glyphObj.GetComponent<Image>();
                glyphImage.sprite = glyph;
                glyphImage.preserveAspect = !hasThumbnail;
                glyphImage.color = hasThumbnail
                    ? PauseSettingsPanel.ResolutionThumbnailUnselectedTint
                    : PauseSettingsPanel.ResolutionGlyphColor;
                glyphImage.raycastTarget = false;
                PlaceFixed(glyphObj, PauseSettingsPanel.CardGlyphX, PauseSettingsPanel.CardGlyphY,
                    PauseSettingsPanel.CardGlyphWidth, PauseSettingsPanel.CardGlyphHeight);
            }

            var titleText = MakeText(ctx, obj.transform, "TitleText", title,
                PauseSettingsPanel.CardTitleFontSize, TextAlignmentOptions.MidlineLeft, false,
                PauseSettingsPanel.UnselectedResolutionTextColor);
            titleText.fontStyle = FontStyles.Bold;
            titleText.verticalAlignment = VerticalAlignmentOptions.Middle;
            titleText.textWrappingMode = TextWrappingModes.NoWrap;
            titleText.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(titleText.gameObject, PauseSettingsPanel.CardTitleX, PauseSettingsPanel.CardTitleTop,
                rect.width - PauseSettingsPanel.CardTitleX - 52f, PauseSettingsPanel.CardTitleHeight);

            var subText = MakeText(ctx, obj.transform, "SubText", sub,
                PauseSettingsPanel.CardSubFontSize, TextAlignmentOptions.MidlineLeft, false,
                PauseSettingsPanel.ResolutionSubColor);
            subText.characterSpacing = 1f;
            subText.verticalAlignment = VerticalAlignmentOptions.Middle;
            subText.textWrappingMode = TextWrappingModes.NoWrap;
            subText.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(subText.gameObject, PauseSettingsPanel.CardTitleX, PauseSettingsPanel.CardSubTop,
                rect.width - PauseSettingsPanel.CardTitleX - 52f, PauseSettingsPanel.CardSubHeight);

            var badgeObj = Child(obj.transform, "CheckBadge", typeof(RectTransform), typeof(Image));
            var badge = badgeObj.GetComponent<Image>();
            if (pill != null)
            {
                badge.sprite = pill;
                badge.type = Image.Type.Sliced;
                badge.pixelsPerUnitMultiplier = 2f;
            }
            badge.color = PauseSettingsPanel.ResolutionCheckBadgeColor;
            badge.raycastTarget = false;
            PlaceFixed(badgeObj, rect.width - PauseSettingsPanel.CardBadgeSize - 14f,
                (rect.height - PauseSettingsPanel.CardBadgeSize) * 0.5f,
                PauseSettingsPanel.CardBadgeSize, PauseSettingsPanel.CardBadgeSize);

            Sprite check = FindSprite(ctx, "ui_g_icon_check", "icon_ai_shield_check_a");
            if (check != null)
            {
                var checkObj = Child(badgeObj.transform, "Check", typeof(RectTransform), typeof(Image));
                var checkImage = checkObj.GetComponent<Image>();
                checkImage.sprite = check;
                checkImage.preserveAspect = true;
                checkImage.color = PauseSettingsPanel.ResolutionCheckmarkColor;
                checkImage.raycastTarget = false;
                StretchFull(checkImage.rectTransform, 4f, 4f, -4f, -4f);
            }
            badgeObj.SetActive(false);
        }

        private static void SettingsAddShadow(GameObject obj, float alpha, float yOffset)
        {
            if (obj == null) return;
            var shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = new Vector2(0f, yOffset);
            shadow.useGraphicAlpha = true;
        }

        // ------------------------------------------------------------------
        // W3 anlatim + kayit slotlari (D-10/D-18/D-20). Isim sozlesmeleri
        // UI/Saves/SaveSlotsPanel ve UI/Narrative panelleriyle bire bir.
        // ------------------------------------------------------------------

        private static void BuildSaveSlotsPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<SaveSlotsPanel>();
            // BUG-R7-08: AnaMenuController slot panelini acarken menuyu kapatir;
            // bos slate zemin yerine ayni menu illüstrasyonu + yari saydam lacivert
            // karartma kullan (oyun/arka plan gorunur kalir).
            var backdrop = Child(root, "BackdropImage", typeof(RectTransform), typeof(Image));
            var backdropImage = backdrop.GetComponent<Image>();
            Sprite menuBg = FindSprite(ctx, UiTheme.MenuBackgroundKey);
            if (menuBg != null)
            {
                backdropImage.sprite = menuBg;
                backdropImage.color = Color.white;
            }
            else
            {
                backdropImage.color = UiTheme.SceneSlate;
            }
            backdropImage.preserveAspect = false;
            backdropImage.raycastTarget = false;
            AddRect(backdrop, root, "BackdropImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dim = Child(root, "ModalDim", typeof(RectTransform), typeof(Image));
            dim.GetComponent<Image>().color = new Color(10f / 255f, 18f / 255f, 32f / 255f, 0.52f);
            AddRect(dim, root, "ModalDim", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // VP7-16: 1240x720 panel (y 180..900); başlık bandı 14..74, kart
            // alanı 120'den başlar (46 px pay), 4 kart + 12 px aralık + alt buton.
            var panel = PanelRoot(ctx, root, "SlotsPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-620f, -360f), new Vector2(620f, 360f), PanelVariant.Navy);
            AddModalHeader(ctx, panel, "LOAD GAME", UiTheme.HudCreditIconKey, false);
            TextMeshProUGUI slotsTitle = UiLookup.FindText(panel, "TitleText");
            if (slotsTitle != null)
            {
                slotsTitle.color = UiTheme.Light100;
                slotsTitle.fontSize = 30f;
                slotsTitle.enableAutoSizing = true;
                slotsTitle.fontSizeMax = 30f;
                slotsTitle.fontSizeMin = 20f;
                slotsTitle.textWrappingMode = TextWrappingModes.NoWrap;
                slotsTitle.overflowMode = TextOverflowModes.Ellipsis;
                RectTransform titleRect = slotsTitle.rectTransform;
                titleRect.offsetMin = new Vector2(64f, 2f);
                titleRect.offsetMax = new Vector2(-150f, -2f);
            }

            // Baslik seridinin (14..74) altinda 46 px bosluk; kartlar arasi 12 px.
            AddVerticalList(panel, "CardsRoot", new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(32f, 72f), new Vector2(-32f, -120f));
            Transform cardsRoot = panel.Find("CardsRoot");
            if (cardsRoot != null)
            {
                VerticalLayoutGroup cardsLayout = cardsRoot.GetComponent<VerticalLayoutGroup>();
                if (cardsLayout != null)
                {
                    cardsLayout.spacing = 12f;
                    cardsLayout.childAlignment = TextAnchor.UpperCenter;
                    cardsLayout.childControlHeight = false;
                    cardsLayout.childControlWidth = true;
                    cardsLayout.childForceExpandHeight = false;
                    cardsLayout.childForceExpandWidth = true;
                    cardsLayout.padding = new RectOffset(0, 0, 0, 0);
                }
            }

            MakeButton(ctx, panel, "CloseButton", "Back", 26f);
            PlaceFixed(panel.transform.Find("CloseButton").gameObject, 520f, 640f, 200f, 56f);
        }

        private static void BuildNewspaperPanel(BuilderContext ctx, Transform root)
        {
            var newspaper = root.gameObject.AddComponent<NewspaperPanel>();
            // QA18 / HCI18-02: gazete koku kendi basina tam ekran gergin olmali;
            // 100x100 merkez anchor'da CONTINUE (820,-970) ekran disina dusuyordu.
            // SavePrefab da ayni kurali uygular; burada acikca yazilir ki prefab
            // yolu degisse bile gazete koku esnemesini kaybetmesin.
            var rootRect = root as RectTransform;
            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.pivot = new Vector2(0.5f, 0.5f);
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
            }

            // Tam ekran yari saydam lacivert backdrop; arka sahne karartilir.
            var backdrop = Child(root, "Backdrop", typeof(RectTransform), typeof(Image));
            var backdropImage = backdrop.GetComponent<Image>();
            backdropImage.color = new Color(0.043f, 0.078f, 0.125f, 0.88f);
            backdropImage.raycastTarget = true;
            AddRect(backdrop, root, "Backdrop", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            Sprite vignetteSprite = FindSprite(ctx, "ui_vignette_a");
            if (vignetteSprite != null)
            {
                var vig = Child(root, "BackdropVignette", typeof(RectTransform), typeof(Image));
                var vigImage = vig.GetComponent<Image>();
                vigImage.sprite = vignetteSprite;
                // ui_vignette_a beyaz alfa maskesidir; lacivert tonla karartilir.
                vigImage.color = new Color(0.02f, 0.03f, 0.055f, 0.85f);
                vigImage.raycastTarget = false;
                AddRect(vig, root, "BackdropVignette", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            // Kagit yigini: ince golge + hafif donuk arka sayfa + ana krem kagit.
            // (P7 sablonu _a aktifken NewspaperPanel golge/arka sayfa/kagit
            // dolgusunu kapatir; tek zemin sablon olur.)
            var shadow = Child(root, "PaperShadow", typeof(RectTransform), typeof(Image));
            var shadowImage = shadow.GetComponent<Image>();
            ApplyCardStyle(ctx, shadowImage, new Color(0f, 0f, 0f, 0.28f));
            shadowImage.color = shadowImage.sprite != null
                ? new Color(0f, 0f, 0f, 0.34f)
                : new Color(0f, 0f, 0f, 0.28f);
            shadowImage.raycastTarget = false;
            // P11C dikey 3:4 sayfa (660x880): golge/arka sayfa/kagit ayni merkezde.
            Rect sheetOnScreen = NewspaperPanel.SheetRectOnScreen;
            float sheetCenterOffsetY = NewspaperPanel.ReferenceHeight * 0.5f
                - (sheetOnScreen.y + sheetOnScreen.height * 0.5f);
            StretchCenter(shadow.transform, 0f, sheetCenterOffsetY - 14f,
                NewspaperPanel.SheetWidth + 14f, NewspaperPanel.SheetHeight + 14f);

            var backSheet = Child(root, "PaperBackSheet", typeof(RectTransform), typeof(Image));
            var backImage = backSheet.GetComponent<Image>();
            ApplyCardStyle(ctx, backImage, new Color(0.86f, 0.82f, 0.72f, 1f));
            backImage.color = backImage.sprite != null
                ? new Color(0.88f, 0.84f, 0.74f, 1f)
                : new Color(0.86f, 0.82f, 0.72f, 1f);
            backImage.raycastTarget = false;
            StretchCenter(backSheet.transform, 10f, sheetCenterOffsetY - 10f,
                NewspaperPanel.SheetWidth, NewspaperPanel.SheetHeight);
            backSheet.transform.localRotation = Quaternion.Euler(0f, 0f, -1.1f);

            float sheetHalfW = NewspaperPanel.SheetWidth * 0.5f;
            float sheetHalfH = NewspaperPanel.SheetHeight * 0.5f;
            var paper = PanelRoot(ctx, root, "NewspaperSheet", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-sheetHalfW, sheetCenterOffsetY - sheetHalfH),
                new Vector2(sheetHalfW, sheetCenterOffsetY + sheetHalfH), PanelVariant.Paper);
            var paperImage = paper.GetComponent<Image>();
            paperImage.color = paperImage.sprite != null
                ? new Color(0.985f, 0.965f, 0.905f, 1f)
                : new Color(0.937f, 0.902f, 0.808f, 1f);
            paper.gameObject.AddComponent<RectMask2D>();

            // Birincil zemin: P7 seffaf sablonu (ui_newspaper_template_a) geldiginde
            // odur (duz renkli seffaf UI dosyalari 64 KB altinda kalabildigi icin
            // FindPreferredSprite'in placeholder boyut esigi burada kullanilmaz).
            // Sablon sozlesmesi (docs/ART_REQUESTS.md ART-UI-09): seffaf RGBA,
            // bos masthead + cerceve/sutun cizgileri, okunur metin YOK. Bu yuzden
            // sablon modunda kod cizimi cetvel/cerceve dekoru ve arka sayfa
            // kapatilir; okunur TMP masthead/manset tek kaynak olarak kalir.
            // Eski opak ui_newspaper_template (_a'siz) bilerek zincire alinmaz.
            Sprite templateSprite = FindSprite(ctx, NewspaperPanel.TemplateSpriteKey,
                NewspaperPanel.LegacyTransparentTemplateKey);
            bool usableTemplate = NewspaperPanel.IsUsableTemplateSpriteName(
                templateSprite != null ? templateSprite.name : null,
                templateSprite != null && templateSprite.texture != null ? templateSprite.texture.name : null);
            if (!usableTemplate) templateSprite = null;
            var template = Child(paper, "TemplateImage", typeof(RectTransform), typeof(Image));
            var templateImage = template.GetComponent<Image>();
            templateImage.sprite = templateSprite;
            templateImage.type = Image.Type.Simple;
            templateImage.preserveAspect = false;
            templateImage.raycastTarget = false;
            AddRect(template, paper, "TemplateImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            template.SetActive(usableTemplate);

            Color ink = UiTheme.PaperInk;
            // A11Y18-05: gazete ikincil mürekkebi #4A3E3A (kâğıt üzerinde ≥8:1).
            Color inkSoft = UiTheme.PaperSoftInk;
            Color ruleStrong = new Color(ink.r, ink.g, ink.b, 0.85f);
            Color ruleSoft = new Color(ink.r, ink.g, ink.b, 0.35f);

            // --- Kod cizimi gazete dekoru (cetvel, cerceve, ayiricilar) ---
            var decor = Child(paper, "PaperDecor", typeof(RectTransform));
            AddRect(decor, paper, "PaperDecor", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            AddNewspaperRule(decor.transform, "MastheadTopRule", 44f, 46f, 572f, 2f, ruleStrong);
            AddNewspaperRule(decor.transform, "MastheadLeftRule", 48f, 132f, 82f, 1.5f, ruleSoft);
            AddNewspaperRule(decor.transform, "MastheadRightRule", 530f, 132f, 82f, 1.5f, ruleSoft);
            AddNewspaperRule(decor.transform, "MastheadRuleWide", 44f, 166f, 572f, 2f, ruleStrong);
            AddNewspaperRule(decor.transform, "MastheadRuleFine", 44f, 171f, 572f, 1f, ruleSoft);
            AddNewspaperRule(decor.transform, "SectionRule", 44f, 325f, 572f, 2f, ruleStrong);
            AddNewspaperRule(decor.transform, "ColumnDivider", 398f, 330f, 1.5f, 510f, ruleSoft);
            AddNewspaperRule(decor.transform, "SideHeaderRule", 400f, 447f, 212f, 1f, ruleSoft);
            AddNewspaperRule(decor.transform, "SideRule1", 400f, 520f, 212f, 1f, ruleSoft);
            AddNewspaperRule(decor.transform, "SideRule2", 400f, 576f, 212f, 1f, ruleSoft);
            AddNewspaperRule(decor.transform, "SideRule3", 400f, 697f, 212f, 1f, ruleSoft);

            // Foto cercevesi (bos gri kutu degil: gercek gorsel + koyu cerceve).
            AddNewspaperRule(decor.transform, "PhotoFrame", 44f, 330f, 336f, 282f, new Color(0.09f, 0.13f, 0.18f, 1f));
            AddNewspaperRule(decor.transform, "PhotoFrameInner", 48f, 334f, 328f, 274f, new Color(0.18f, 0.22f, 0.27f, 1f));

            // Kose alintisi kutusu (fotografin saginda, pull-quote braket alaninda).
            AddNewspaperRule(decor.transform, "QuoteBoxBorder", 405f, 330f, 205f, 105f, ruleSoft);
            AddNewspaperRule(decor.transform, "QuoteBoxFill", 406.5f, 331.5f, 202f, 102f, new Color(0.91f, 0.87f, 0.78f, 0.62f));
            AddNewspaperRule(decor.transform, "QuoteBoxAccent", 461f, 336f, 64f, 3f, UiTheme.InkGold);

            // Tum gazete metinleri tek tablodan (NewspaperPanel.TextLayouts) kurulur:
            // konum, minimum/maksimum punto ve varsayilan metin ayni sozlesmededir.
            // Masthead ve manset Barlow Bold'dur (Limelight'in kaymis ince cizgileri
            // krem kagitta cift basim hayaleti uretiyordu; r8).
            System.Func<string, string, TextAlignmentOptions, bool, Color, TextMeshProUGUI> makeText =
                delegate (string name, string textOverride, TextAlignmentOptions alignment, bool bold, Color color)
            {
                NewspaperTextLayout spec = NewspaperPanel.TextSpec(name);
                string text = textOverride != null ? textOverride : spec.DefaultText;
                var tmp = MakeText(ctx, paper, spec.Name, text, spec.MaxFont, alignment, bold, color);
                tmp.fontSize = spec.MaxFont;
                tmp.fontSizeMax = spec.MaxFont;
                tmp.fontSizeMin = spec.MinFont;
                tmp.enableAutoSizing = spec.MinFont < spec.MaxFont - 0.01f;
                tmp.overflowMode = TextOverflowModes.Truncate;
                PlaceFixed(tmp.gameObject, spec.Rect.x, spec.Rect.y, spec.Rect.width, spec.Rect.height);
                return tmp;
            };

            // --- Masthead + tarih/fiyat seridi ---
            var masthead = makeText(NewspaperPanel.MastheadNodeName, null, TextAlignmentOptions.Center, true, ink);
            masthead.characterSpacing = 1f;
            masthead.textWrappingMode = TextWrappingModes.NoWrap;
            masthead.verticalAlignment = VerticalAlignmentOptions.Middle;

            var dateLeft = makeText("DateLeftText", null, TextAlignmentOptions.Left, true, inkSoft);
            dateLeft.textWrappingMode = TextWrappingModes.NoWrap;
            var dateCenter = makeText("DateCenterText", null, TextAlignmentOptions.Center, true, inkSoft);
            dateCenter.textWrappingMode = TextWrappingModes.NoWrap;
            var dateRight = makeText("DateRightText", null, TextAlignmentOptions.Right, true, inkSoft);
            dateRight.textWrappingMode = TextWrappingModes.NoWrap;

            // --- Manset + alt baslik ---
            var headline = makeText(NewspaperPanel.HeadlineNodeName, null, TextAlignmentOptions.Center, true, ink);
            headline.lineSpacing = -6f;
            headline.characterSpacing = 0.5f;
            headline.textWrappingMode = TextWrappingModes.Normal;
            headline.verticalAlignment = VerticalAlignmentOptions.Middle;

            var subhead = makeText("SubheadlineText", null, TextAlignmentOptions.Center, false, inkSoft);
            ApplyFont(subhead, ctx.BodySemiBoldFont ?? ctx.BodyFont);
            subhead.textWrappingMode = TextWrappingModes.Normal;
            subhead.verticalAlignment = VerticalAlignmentOptions.Middle;

            // --- Fotograf + alt yazi ---
            var photo = Child(paper, "PhotoImage", typeof(RectTransform), typeof(Image));
            var photoImage = photo.GetComponent<Image>();
            photoImage.sprite = FindSprite(ctx, NewspaperPanel.PhotoHarborSpriteKey, "cut_opening_night_tier1");
            if (photoImage.sprite == null) photoImage.sprite = FindSprite(ctx, "bgd_street_corner");
            photoImage.preserveAspect = true;
            photoImage.raycastTarget = false;
            PlaceFixed(photo, 52f, 338f, 320f, 266f);

            var photoCaption = makeText("PhotoCaptionText", null, TextAlignmentOptions.Left, false, inkSoft);
            photoCaption.fontStyle = FontStyles.Italic;
            photoCaption.textWrappingMode = TextWrappingModes.NoWrap;

            // --- Alinti kutusu metni (sablon modunda da gorunur; kutuyu sablon saglar) ---
            var quote = makeText("QuoteText", null, TextAlignmentOptions.Center, false, ink);
            quote.fontStyle = FontStyles.Italic;
            quote.lineSpacing = 4f;
            quote.textWrappingMode = TextWrappingModes.Normal;
            quote.verticalAlignment = VerticalAlignmentOptions.Middle;
            var quoteBy = makeText("QuoteByText", null, TextAlignmentOptions.Center, false, inkSoft);
            quoteBy.textWrappingMode = TextWrappingModes.NoWrap;

            // --- Govde metni (21 px, rahat satir araligi) ---
            var body = makeText("BodyText", null, TextAlignmentOptions.TopLeft, false, ink);
            body.lineSpacing = 4f;
            body.textWrappingMode = TextWrappingModes.Normal;

            // --- Sag kenar: kisa yan haberler ---
            var sideHeader = makeText("SideHeaderText", null, TextAlignmentOptions.Left, true, UiTheme.InkGold);
            sideHeader.characterSpacing = 2f;
            sideHeader.textWrappingMode = TextWrappingModes.NoWrap;

            AddNewspaperSideItem(ctx, paper, 1, 473f, "Harbor rents climb",
                "Dockland rents rise again.", ink, inkSoft);
            AddNewspaperSideItem(ctx, paper, 2, 521f, "Ferry schedule shifts",
                "Ferry runs move to half-hour.", ink, inkSoft);
            AddNewspaperSideItem(ctx, paper, 3, 577f, "Late fog warning",
                "Beacons kept lit until dawn.", ink, inkSoft);
            AddNewspaperSideItem(ctx, paper, 4, 699f, "Patrols step up",
                "Extra beat on the pier.", ink, inkSoft);

            AddNewspaperRule(decor.transform, "WeatherBox", 518f, 776f, 96f, 52f, new Color(0.91f, 0.87f, 0.78f, 0.62f));
            var weather = makeText("WeatherText", null, TextAlignmentOptions.Center, true, inkSoft);
            weather.textWrappingMode = TextWrappingModes.Normal;
            weather.verticalAlignment = VerticalAlignmentOptions.Middle;

            // ART18-05: şablonun boş drop-cap kutusu ve sağ sütundaki 4 boş mini
            // kutu anlamlı metinle doldurulur (P13 şablon revizyonunda da güvenli).
            for (int i = 0; i < NewspaperPanel.OverlayLayouts.Length; i++)
            {
                NewspaperTextLayout overlay = NewspaperPanel.OverlayLayouts[i];
                bool isDropCap = overlay.Name == "DropCapText";
                var overlayText = MakeText(ctx, paper, overlay.Name, overlay.DefaultText, overlay.MaxFont,
                    TextAlignmentOptions.Center, true, isDropCap ? ink : UiTheme.InkGold);
                overlayText.fontSize = overlay.MaxFont;
                overlayText.fontSizeMax = overlay.MaxFont;
                overlayText.fontSizeMin = overlay.MinFont;
                overlayText.enableAutoSizing = overlay.MinFont < overlay.MaxFont - 0.01f;
                overlayText.textWrappingMode = TextWrappingModes.NoWrap;
                overlayText.overflowMode = isDropCap ? TextOverflowModes.Overflow : TextOverflowModes.Truncate;
                overlayText.verticalAlignment = VerticalAlignmentOptions.Middle;
                overlayText.characterSpacing = isDropCap ? 0f : 1.5f;
                PlaceFixed(overlayText.gameObject, overlay.Rect.x, overlay.Rect.y,
                    overlay.Rect.width, overlay.Rect.height);
            }

            // --- Devam dugmesi kagidin altinda, altin kapsul ---
            // Tam ekran kokte ust-sol (820,970) = 1920x1080 alt orta (ContinueRectOnScreen).
            MakeButton(ctx, root, "CloseButton", "CONTINUE", 24f, ButtonVariant.Primary);
            Rect devam = NewspaperPanel.ContinueRectOnScreen;
            PlaceFixed(root.transform.Find("CloseButton").gameObject, devam.x, devam.y, devam.width, devam.height);

            // Her gazete olayina uygun P12 halftone haber fotografi; yeni sprite yoksa
            // eski cutscene/sokak gorseline duser (fallback korunur).
            SetSerializedRef(newspaper, "photoDefault",
                FindSprite(ctx, NewspaperPanel.PhotoKeyForEntry("first_venue"), "bgd_street_corner"));
            SetSerializedRef(newspaper, "photoFirstVenue",
                FindSprite(ctx, NewspaperPanel.PhotoKeyForEntry("first_venue"), "cut_opening_night_tier1"));
            SetSerializedRef(newspaper, "photoRankChanged",
                FindSprite(ctx, NewspaperPanel.PhotoKeyForEntry("rank_changed"), "bgd_street_corner"));
            SetSerializedRef(newspaper, "photoRankOne",
                FindSprite(ctx, NewspaperPanel.PhotoKeyForEntry("rank_one"), "cut_rank_one"));
            SetSerializedRef(newspaper, "photoRaid",
                FindSprite(ctx, NewspaperPanel.PhotoKeyForEntry("raid"), "cut_first_raid"));
            SetSerializedRef(newspaper, "photoBigJackpot",
                FindSprite(ctx, NewspaperPanel.PhotoKeyForEntry("big_jackpot"), "cut_opening_casino_tier3"));
            SetSerializedRef(newspaper, "photoForeclosure",
                FindSprite(ctx, NewspaperPanel.PhotoKeyForEntry("foreclosure"), "cut_foreclosure"));
        }

        private static void BuildPhoneCallPanel(BuilderContext ctx, Transform root)
        {
            var phone = root.gameObject.AddComponent<PhoneCallPanel>();
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "PhoneSheet", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-560f, -340f), new Vector2(560f, 340f), PanelVariant.Navy);

            // QA18 / HCI18-16: telefon gorseli sol kolonda 3:4 (1152x1536) ve
            // bozulmadan durur; portre/metin/satir/butonlar sag kolonda ayri
            // dark zemin uzerinde kalir, metin gorselin ustune binmez.
            var template = Child(panel, "TemplateImage", typeof(RectTransform), typeof(Image));
            var templateImage = template.GetComponent<Image>();
            Sprite sprite = FindSprite(ctx, "ui_phone_template");
            if (sprite != null) templateImage.sprite = sprite;
            templateImage.preserveAspect = true;
            PlaceFixed(template, 36f, 40f, 450f, 600f);

            var portrait = Child(panel, "PortraitImage", typeof(RectTransform), typeof(Image));
            var portraitImage = portrait.GetComponent<Image>();
            portraitImage.preserveAspect = true;
            // Varsayilan portre yok: SceneBuilder asagida gercek karakter
            // sprite'larini seri alanlara baglar; eslesmeyen aramada panel
            // yanlis kisiyi (komiser) gostermez.
            portraitImage.sprite = null;
            PlaceFixed(portrait, 520f, 56f, 164f, 164f);

            var caller = MakeText(ctx, panel, "CallerText", "", 32f, TextAlignmentOptions.Left, true, UiTheme.Light100);
            caller.enableAutoSizing = true;
            caller.fontSizeMax = 32f;
            caller.fontSizeMin = 22f;
            caller.textWrappingMode = TextWrappingModes.NoWrap;
            caller.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(caller.gameObject, 708f, 76f, 364f, 48f);

            var line = MakeText(ctx, panel, "LineText", "", 24f, TextAlignmentOptions.TopLeft, false, UiTheme.ModalText);
            line.enableAutoSizing = true;
            line.fontSizeMax = 24f;
            line.fontSizeMin = 18f;
            line.lineSpacing = 3f;
            line.textWrappingMode = TextWrappingModes.Normal;
            line.overflowMode = TextOverflowModes.Truncate;
            PlaceFixed(line.gameObject, 520f, 248f, 560f, 160f);

            var subLine = MakeText(ctx, panel, "SubLineText", "", 22f, TextAlignmentOptions.TopLeft, true, UiTheme.Amber300);
            subLine.enableAutoSizing = true;
            subLine.fontSizeMax = 22f;
            subLine.fontSizeMin = 17f;
            subLine.lineSpacing = 2f;
            subLine.textWrappingMode = TextWrappingModes.Normal;
            subLine.overflowMode = TextOverflowModes.Truncate;
            PlaceFixed(subLine.gameObject, 520f, 424f, 560f, 104f);

            MakeButton(ctx, panel, "CloseButton", "GOT IT", 24f, ButtonVariant.Primary);
            PlaceFixed(panel.transform.Find("CloseButton").gameObject, 780f, 584f, 260f, 56f);
            // HCI18-16 + HCI-R11-01: ESC ile kapatma kodda var; görünür ipucu
            // etiketi GOT IT ile altın çerçeve çizgisi arasındaki güvenli iç
            // payda durur (çizgiye binmez).
            var escHint = MakeText(ctx, panel, "EscHintText", PhoneCallPanel.EscHintText,
                PhoneCallPanel.EscHintFontSize, TextAlignmentOptions.Center, false, UiTheme.ModalMuted);
            escHint.verticalAlignment = VerticalAlignmentOptions.Middle;
            escHint.enableAutoSizing = true;
            escHint.fontSizeMax = PhoneCallPanel.EscHintFontSize;
            escHint.fontSizeMin = PhoneCallPanel.EscHintFontSizeMin;
            escHint.textWrappingMode = TextWrappingModes.NoWrap;
            escHint.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(escHint.gameObject, PhoneCallPanel.EscHintX, PhoneCallPanel.EscHintTop,
                PhoneCallPanel.EscHintWidth, PhoneCallPanel.EscHintHeight);

            SetSerializedRef(phone, "portraitCommissioner",
                FindSprite(ctx, "chr_commissioner_haydar_portrait_angry", "chr_commissioner_haydar_portrait_neutral"));
            SetSerializedRef(phone, "portraitRiza",
                FindSprite(ctx, "chr_tefeci_riza_portrait_cold", "chr_tefeci_riza_portrait_friendly"));
            SetSerializedRef(phone, "portraitNecmi",
                FindSprite(ctx, "chr_kara_necmi_portrait_serious", "chr_kara_necmi_portrait_neutral"));
        }

        private static void BuildCutscenePanel(BuilderContext ctx, Transform root)
        {
            var player = root.gameObject.AddComponent<CutscenePlayer>();
            var rootRect = root.GetComponent<RectTransform>();
            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
            }

            // Tam opak gece siyahi: arkadaki sahne/paneller sizamaz.
            var blackout = Child(root, "Blackout", typeof(RectTransform), typeof(Image));
            var blackoutImage = blackout.GetComponent<Image>();
            blackoutImage.color = CutscenePlayer.BlackoutColor;
            blackoutImage.raycastTarget = true;
            AddRect(blackout, root, "Blackout", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Ust baslik bandi (110 px) + alt altyazi bandi (180 px).
            Color bandColor = new Color(0.039f, 0.055f, 0.078f, 1f);
            Color accent = new Color(UiTheme.GoldBorder.r, UiTheme.GoldBorder.g, UiTheme.GoldBorder.b, 0.55f);
            var topBar = Child(root, "TopBar", typeof(RectTransform), typeof(Image));
            topBar.GetComponent<Image>().color = bandColor;
            topBar.GetComponent<Image>().raycastTarget = false;
            AddRect(topBar, root, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -110f), new Vector2(0f, 0f));
            var topAccent = Child(topBar.transform, "TopAccent", typeof(RectTransform), typeof(Image));
            topAccent.GetComponent<Image>().color = accent;
            topAccent.GetComponent<Image>().raycastTarget = false;
            AddRect(topAccent, topBar.transform, "TopAccent", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 2f));

            var bottomBar = Child(root, "BottomBar", typeof(RectTransform), typeof(Image));
            bottomBar.GetComponent<Image>().color = bandColor;
            bottomBar.GetComponent<Image>().raycastTarget = false;
            AddRect(bottomBar, root, "BottomBar", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 180f));
            var bottomAccent = Child(bottomBar.transform, "BottomAccent", typeof(RectTransform), typeof(Image));
            bottomAccent.GetComponent<Image>().color = accent;
            bottomAccent.GetComponent<Image>().raycastTarget = false;
            AddRect(bottomAccent, bottomBar.transform, "BottomAccent", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(0f, 0f));

            // 16:9 kesit gorseli: ince altin cerceve icinde 1344x756.
            var frameBackdrop = Child(root, "FrameBackdrop", typeof(RectTransform), typeof(Image));
            var frameBackdropImage = frameBackdrop.GetComponent<Image>();
            frameBackdropImage.color = accent;
            frameBackdropImage.raycastTarget = false;
            Rect backdropRect = CutscenePlayer.FrameBackdropRect;
            PlaceFixed(frameBackdrop, backdropRect.x, backdropRect.y, backdropRect.width, backdropRect.height);

            var frame = Child(root, "FrameImage", typeof(RectTransform), typeof(Image));
            var frameImage = frame.GetComponent<Image>();
            Sprite sprite = FindSprite(ctx, "cut_opening_night_tier1");
            if (sprite != null) frameImage.sprite = sprite;
            frameImage.preserveAspect = true;
            frameImage.raycastTarget = false;
            Rect frameRect = CutscenePlayer.FrameRect;
            PlaceFixed(frame, frameRect.x, frameRect.y, frameRect.width, frameRect.height);

            // Ust bant: kesit basligi (Limelight 42 px krem, tasmaz).
            var cutTitle = MakeDisplayText(ctx, root, "TitleText", "", CutscenePlayer.TitleMaxFontSize,
                TextAlignmentOptions.Center, UiTheme.Light100);
            cutTitle.enableAutoSizing = true;
            cutTitle.fontSizeMax = CutscenePlayer.TitleMaxFontSize;
            cutTitle.fontSizeMin = CutscenePlayer.TitleMinFontSize;
            cutTitle.textWrappingMode = TextWrappingModes.NoWrap;
            cutTitle.overflowMode = TextOverflowModes.Truncate;
            cutTitle.verticalAlignment = VerticalAlignmentOptions.Middle;
            Rect titleRect = CutscenePlayer.TitleRect;
            PlaceFixed(cutTitle.gameObject, titleRect.x, titleRect.y, titleRect.width, titleRect.height);

            // alt bant: solda konusan karakter portresi (yalniz konusmaci varsa),
            // saginda buyuk harf konusmaci etiketi + 24 px altyazi (2 satir).
            var speaker = MakeText(ctx, root, "SpeakerText", "", CutscenePlayer.SpeakerFontSize,
                TextAlignmentOptions.Left, true, UiTheme.Amber300);
            speaker.enableAutoSizing = false;
            speaker.fontSize = CutscenePlayer.SpeakerFontSize;
            speaker.characterSpacing = 1.5f;
            speaker.textWrappingMode = TextWrappingModes.NoWrap;
            speaker.overflowMode = TextOverflowModes.Truncate;
            speaker.verticalAlignment = VerticalAlignmentOptions.Middle;
            Rect speakerRect = CutscenePlayer.SpeakerRect;
            PlaceFixed(speaker.gameObject, speakerRect.x, speakerRect.y, speakerRect.width, speakerRect.height);

            var caption = MakeText(ctx, root, "CaptionText", "", CutscenePlayer.CaptionMaxFontSize,
                TextAlignmentOptions.Left, false, UiTheme.Light100);
            caption.enableAutoSizing = true;
            caption.fontSizeMax = CutscenePlayer.CaptionMaxFontSize;
            caption.fontSizeMin = CutscenePlayer.CaptionMinFontSize;
            caption.lineSpacing = 4f;
            caption.textWrappingMode = TextWrappingModes.Normal;
            caption.overflowMode = TextOverflowModes.Truncate;
            caption.verticalAlignment = VerticalAlignmentOptions.Middle;
            Rect captionRect = CutscenePlayer.CaptionRect;
            PlaceFixed(caption.gameObject, captionRect.x, captionRect.y, captionRect.width, captionRect.height);

            var progress = MakeText(ctx, root, "ProgressText", "", CutscenePlayer.ProgressFontSize,
                TextAlignmentOptions.Right, false, UiTheme.Light400);
            ApplyFont(progress, ctx.BodySemiBoldFont ?? ctx.BodyFont);
            progress.enableAutoSizing = false;
            progress.fontSize = CutscenePlayer.ProgressFontSize;
            progress.textWrappingMode = TextWrappingModes.NoWrap;
            progress.overflowMode = TextOverflowModes.Ellipsis;
            progress.verticalAlignment = VerticalAlignmentOptions.Middle;
            Rect progressRect = CutscenePlayer.ProgressRect;
            PlaceFixed(progress.gameObject, progressRect.x, progressRect.y, progressRect.width, progressRect.height);

            // Konusmaci portresi: guvenli sol alt kose, krem karta 9-slice zemin +
            // altin cerceve; altyazi x=168'den baslar, portre 56..140 arasinda kalir.
            var portraitRoot = Child(root, "SpeakerPortrait", typeof(RectTransform));
            Rect portraitRect = CutscenePlayer.PortraitRect;
            PlaceFixed(portraitRoot, portraitRect.x, portraitRect.y, portraitRect.width, portraitRect.height);
            var portraitBackdrop = Child(portraitRoot.transform, "SpeakerPortraitBackdrop", typeof(RectTransform), typeof(Image));
            var portraitBackdropImage = portraitBackdrop.GetComponent<Image>();
            Sprite portraitCard = FindSprite(ctx, "ui_card_cream_a");
            if (portraitCard != null)
            {
                portraitBackdropImage.sprite = portraitCard;
                portraitBackdropImage.type = Image.Type.Sliced;
                portraitBackdropImage.color = Color.white;
            }
            else
            {
                portraitBackdropImage.color = UiTheme.Cream100;
            }
            portraitBackdropImage.raycastTarget = false;
            AddRect(portraitBackdrop, portraitRoot.transform, "SpeakerPortraitBackdrop",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var portraitRing = portraitBackdrop.AddComponent<Outline>();
            portraitRing.effectColor = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.95f);
            portraitRing.effectDistance = new Vector2(1.5f, -1.5f);

            var portrait = Child(portraitRoot.transform, "SpeakerPortraitImage", typeof(RectTransform), typeof(Image));
            var portraitImage = portrait.GetComponent<Image>();
            portraitImage.preserveAspect = true;
            portraitImage.raycastTarget = false;
            portraitImage.color = Color.white;
            AddRect(portrait, portraitRoot.transform, "SpeakerPortraitImage",
                Vector2.zero, Vector2.one, new Vector2(7f, 7f), new Vector2(-7f, -7f));
            portraitRoot.SetActive(false);

            MakeButton(ctx, root, "SkipButton", "SKIP >", 20f, ButtonVariant.Secondary);
            Rect skipRect = CutscenePlayer.SkipRect;
            PlaceFixed(root.transform.Find("SkipButton").gameObject, skipRect.x, skipRect.y, skipRect.width, skipRect.height);

            SetSerializedRef(player, "frameOpeningTier1", FindSprite(ctx, "cut_opening_night_tier1"));
            SetSerializedRef(player, "frameOpeningTier1Page2",
                FindSprite(ctx, CutscenePlayer.OpeningTier1Page2Key, CutscenePlayer.OpeningTier1Page1Key));
            SetSerializedRef(player, "frameOpeningTier1Page3",
                FindSprite(ctx, CutscenePlayer.OpeningTier1Page3Key, CutscenePlayer.OpeningTier1Page1Key));
            SetSerializedRef(player, "frameOpeningTier2", FindSprite(ctx, "cut_opening_club_tier2"));
            SetSerializedRef(player, "frameOpeningTier3", FindSprite(ctx, "cut_opening_casino_tier3"));
            SetSerializedRef(player, "frameRaid", FindSprite(ctx, "cut_first_raid"));
            SetSerializedRef(player, "frameForeclosure", FindSprite(ctx, "cut_foreclosure"));
            SetSerializedRef(player, "frameRankOne", FindSprite(ctx, "cut_rank_one"));
            SetSerializedRef(player, "portraitKaraNecmi", FindSprite(ctx, "chr_kara_necmi_portrait_neutral"));
            SetSerializedRef(player, "portraitCommissionerHaydar", FindSprite(ctx, "chr_commissioner_haydar_portrait_angry"));
            SetSerializedRef(player, "portraitRiza", FindSprite(ctx, "chr_tefeci_riza_portrait_cold"));
        }

        private static Image AddNewspaperRule(Transform parent, string name, float x, float y,
            float width, float height, Color color)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            PlaceFixed(obj, x, y, width, height);
            return image;
        }

        private static void AddNewspaperSideItem(BuilderContext ctx, Transform paper, int index,
            float y, string title, string blurb, Color ink, Color inkSoft)
        {
            NewspaperTextLayout titleSpec = NewspaperPanel.TextSpec("SideTitle" + index + "Text");
            var titleText = MakeText(ctx, paper, titleSpec.Name, title, titleSpec.MaxFont,
                TextAlignmentOptions.Left, true, ink);
            titleText.fontSize = titleSpec.MaxFont;
            titleText.fontSizeMax = titleSpec.MaxFont;
            titleText.fontSizeMin = titleSpec.MinFont;
            titleText.enableAutoSizing = false;
            titleText.textWrappingMode = TextWrappingModes.NoWrap;
            titleText.overflowMode = TextOverflowModes.Truncate;
            PlaceFixed(titleText.gameObject, titleSpec.Rect.x, titleSpec.Rect.y,
                titleSpec.Rect.width, titleSpec.Rect.height);

            NewspaperTextLayout bodySpec = NewspaperPanel.TextSpec("SideBody" + index + "Text");
            var bodyText = MakeText(ctx, paper, bodySpec.Name, blurb, bodySpec.MaxFont,
                TextAlignmentOptions.TopLeft, false, inkSoft);
            bodyText.fontSize = bodySpec.MaxFont;
            bodyText.fontSizeMax = bodySpec.MaxFont;
            bodyText.fontSizeMin = bodySpec.MinFont;
            bodyText.enableAutoSizing = false;
            bodyText.textWrappingMode = TextWrappingModes.Normal;
            bodyText.overflowMode = TextOverflowModes.Truncate;
            PlaceFixed(bodyText.gameObject, bodySpec.Rect.x, bodySpec.Rect.y,
                bodySpec.Rect.width, bodySpec.Rect.height);
        }

        private static void BuildNarrativeDirectorPanel(BuilderContext ctx, Transform root)
        {
            // Director gorsel degil; panelleri bulup kuyrugu yonetimden sorumlu.
            root.gameObject.AddComponent<NarrativeDirector>();
        }

        private static void BuildToastView(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<ToastView>();
            var toast = Child(root, "ToastPanel", typeof(RectTransform), typeof(Image));
            var toastImage = toast.GetComponent<Image>();
            ApplyCardStyle(ctx, toastImage);
            // BUG-R7-03: toast artik alt-orta etkilesimli satirlarin uzerine
            // binmez; varsayilan konum ust-sag HUD alti (HudLayout). Tiklama
            // gecirmez; ToastView ekrana/modal durumuna gore guvenli diktortegene oturtur.
            toastImage.raycastTarget = false;
            Rect defaultRect = HudLayout.ToastRect(HudLayout.ToastPlacement.TopRight);
            var rect = toast.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(defaultRect.x, -defaultRect.y);
            // H-24: panel 3 toast satiri tasir; ToastView kuyruktan doldurur.
            rect.sizeDelta = new Vector2(defaultRect.width, defaultRect.height);
            string[] slotNames = { "ToastText", "ToastText2", "ToastText3" };
            float pad = HudLayout.ToastPadding;
            float spacing = HudLayout.ToastSlotSpacing;
            float slotHeight = (defaultRect.height - pad * 2f - spacing * (slotNames.Length - 1)) / slotNames.Length;
            for (int i = 0; i < slotNames.Length; i++)
            {
                var slot = MakeText(ctx, toast.transform, slotNames[i], "", 20f, TextAlignmentOptions.Left, false, UiTheme.Ink900);
                ApplyFont(slot, ctx.BodySemiBoldFont ?? ctx.BodyFont);
                slot.enableAutoSizing = true;
                slot.fontSizeMax = 20f;
                slot.fontSizeMin = 12f;
                slot.textWrappingMode = TextWrappingModes.Normal;
                slot.overflowMode = TextOverflowModes.Ellipsis;
                slot.raycastTarget = false;
                var textRect = slot.rectTransform;
                textRect.anchorMin = new Vector2(0f, 1f);
                textRect.anchorMax = new Vector2(1f, 1f);
                textRect.pivot = new Vector2(0.5f, 1f);
                float top = pad + i * (slotHeight + spacing);
                textRect.offsetMin = new Vector2(pad, -(top + slotHeight));
                textRect.offsetMax = new Vector2(-pad, -top);
                slot.verticalAlignment = VerticalAlignmentOptions.Middle;
            }
        }

        private static void BuildCareerSummaryScene(BuilderContext ctx, Scene scene, Transform canvas)
        {
            CreateSystems(scene, ctx, delegate (GameObject systems)
            {
                systems.AddComponent<MilestoneManager>();
            });
            InstantiatePanel(ctx, "CareerSummaryPanel", canvas);
            InstantiatePanel(ctx, "PauseSettingsPanel", canvas);
            InstantiatePanel(ctx, "ToastView", canvas);
            InstantiateNarrativePanels(ctx, canvas);
        }

        // W3: anlatim panelleri gece sonu / buyuk an sahnelerinde kurulur.
        // Paneller kendi Awake'inde kapanir; director kok aktif kalir.
        private static void InstantiateNarrativePanels(BuilderContext ctx, Transform canvas)
        {
            InstantiatePanel(ctx, "NewspaperPanel", canvas, false);
            InstantiatePanel(ctx, "PhoneCallPanel", canvas, false);
            InstantiatePanel(ctx, "CutscenePanel", canvas, false);
            InstantiatePanel(ctx, "NarrativeDirectorPanel", canvas);
            // FIX-17 (BUG-R10-01): modal köklerinin Canvas sibling sırası tek
            // kaynaktan (NarrativeModalChrome.CanvasRootOrder) uygulanır; toast
            // tüm modal köklerinin altında, karar kartı en üstte kalır.
            NarrativeModalChrome.ApplyCanvasLayerOrder(canvas);
        }
    }
}
#endif
