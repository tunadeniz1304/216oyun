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

        private static void BuildCharacterCreationPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<CharacterCreationController>();
            root.gameObject.AddComponent<CharacterCreationPanel>();

            // BUG-09: tam ekran karartma + opak panel (menu hayaleti gider).
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "CreationPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-560f, -420f), new Vector2(560f, 420f));

            MakeText(ctx, panel, "TitleText", "CREATE YOUR CHARACTER", 44f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 18f, 60f);
            MakeText(ctx, panel, "StepText", "", 26f, TextAlignmentOptions.Center, false);
            StretchTop(panel.transform.Find("StepText"), 80f, 34f);
            MakeText(ctx, panel, "StepIndicatorText", "", 22f, TextAlignmentOptions.Center, false, DimColor);
            StretchTop(panel.transform.Find("StepIndicatorText"), 114f, 28f);
            MakeText(ctx, panel, "SummaryText", "", 24f, TextAlignmentOptions.Center, false, DimColor);
            StretchTop(panel.transform.Find("SummaryText"), 142f, 34f);

            var gender = Section(panel, "GenderSection", 180f, 150f);
            MakeText(ctx, gender, "GenderLabel", "You are:", 26f, TextAlignmentOptions.Left, false);
            PlaceFixed(gender.transform.Find("GenderLabel").gameObject, 120f, 20f, 300f, 40f);
            MakeText(ctx, gender, "GenderHintText", "Pick a look — you can dress up later.", 21f, TextAlignmentOptions.Left, false, DimColor);
            PlaceFixed(gender.transform.Find("GenderHintText").gameObject, 120f, 58f, 560f, 32f);
            MakeButton(ctx, gender, "GenderMaleButton", "Male", 28f);
            PlaceFixed(gender.transform.Find("GenderMaleButton").gameObject, 120f, 96f, 280f, 64f);
            MakeButton(ctx, gender, "GenderFemaleButton", "Female", 28f);
            PlaceFixed(gender.transform.Find("GenderFemaleButton").gameObject, 440f, 96f, 280f, 64f);

            var appearance = Section(panel, "AppearanceSection", 180f, 330f);
            string[][] rows =
            {
                new[] { "Hair", "HairPrevButton", "HairNextButton" },
                new[] { "Face", "FacePrevButton", "FaceNextButton" },
                new[] { "Skin tone", "SkinPrevButton", "SkinNextButton" },
                new[] { "Starter outfit", "OutfitPrevButton", "OutfitNextButton" }
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 24f + i * 64f;
                MakeText(ctx, appearance, rows[i][0] + "Label", rows[i][0], 26f, TextAlignmentOptions.Left, false);
                PlaceFixed(appearance.transform.Find(rows[i][0] + "Label").gameObject, 40f, y + 12f, 220f, 36f);
                MakeButton(ctx, appearance, rows[i][1], "<", 28f);
                PlaceFixed(appearance.transform.Find(rows[i][1]).gameObject, 272f, y + 20f, 56f, 44f);
                MakeButton(ctx, appearance, rows[i][2], ">", 28f);
                PlaceFixed(appearance.transform.Find(rows[i][2]).gameObject, 340f, y + 20f, 56f, 44f);
            }
            // UX-F: ten tonu renk ornekleri (D-11 hex degerleri).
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
                MakeButton(ctx, appearance, swatchName, skinNames[s], 16f);
                PlaceFixed(appearance.transform.Find(swatchName).gameObject, 416f + s * 58f, 172f, 52f, 44f);
                appearance.transform.Find(swatchName).GetComponent<Image>().color = skinSwatches[s];
            }

            // BUG-10: gorunum onizlemesi. Satir kontrollerinin sagindaki bos
            // alana katmanli onizleme kutusu; katmanlar LayeredCharacterView
            // sirasinda (Base altta ... Accessory ustte) Image olarak kurulur
            // ve gorsel secimi buradan surulur.
            BuildCharacterPreview(ctx, root.gameObject.GetComponent<CharacterCreationController>(), appearance);

            var identity = Section(panel, "IdentitySection", 180f, 280f);
            MakeIdentityRow(ctx, identity, "NameInput", "Your name", 40f);
            MakeIdentityRow(ctx, identity, "NicknameInput", "Street nickname", 130f);
            MakeIdentityRow(ctx, identity, "VenueNameInput", "Venue sign", 220f);

            var attributes = Section(panel, "AttributesSection", 180f, 330f);
            string[] attrNames = { "Charisma", "StreetSmarts", "Cool" };
            string[] attrDescs =
            {
                "Charisma — better deals, easier bribes, happier customers.",
                "Street Smarts — spot cheats, traps and hot corners sooner.",
                "Cool — calm under pressure; raises your street bet limit."
            };
            for (int i = 0; i < attrNames.Length; i++)
            {
                float y = 30f + i * 84f;
                MakeText(ctx, attributes, attrNames[i] + "Label", attrNames[i], 26f, TextAlignmentOptions.Left, false);
                PlaceFixed(attributes.transform.Find(attrNames[i] + "Label").gameObject, 120f, y + 8f, 320f, 36f);
                MakeText(ctx, attributes, attrNames[i] + "DescText", attrDescs[i], 20f, TextAlignmentOptions.Left, false, DimColor);
                PlaceFixed(attributes.transform.Find(attrNames[i] + "DescText").gameObject, 120f, y + 44f, 640f, 28f);
                MakeButton(ctx, attributes, attrNames[i] + "MinusButton", "-", 28f);
                PlaceFixed(attributes.transform.Find(attrNames[i] + "MinusButton").gameObject, 780f, y + 16f, 56f, 48f);
                MakeText(ctx, attributes, attrNames[i] + "ValueText", "1", 30f, TextAlignmentOptions.Center, false);
                PlaceFixed(attributes.transform.Find(attrNames[i] + "ValueText").gameObject, 844f, y + 16f, 64f, 48f);
                MakeButton(ctx, attributes, attrNames[i] + "PlusButton", "+", 28f);
                PlaceFixed(attributes.transform.Find(attrNames[i] + "PlusButton").gameObject, 916f, y + 16f, 56f, 48f);
            }
            MakeText(ctx, attributes, "PointsText", "Unspent points: 2", 24f, TextAlignmentOptions.Center, false);
            PlaceFixed(attributes.transform.Find("PointsText").gameObject, 0f, 300f, 1120f, 36f);

            var confirm = Section(panel, "ConfirmSection", 180f, 150f);
            MakeText(ctx, confirm, "ConfirmText", "Ready to hit the street?", 28f, TextAlignmentOptions.Center, false);
            StretchTop(confirm.transform.Find("ConfirmText"), 20f, 44f);

            MakeButton(ctx, panel, "BackButton", "Back", 26f);
            PlaceFixed(panel.transform.Find("BackButton").gameObject, 60f, 770f, 220f, 60f);
            MakeButton(ctx, panel, "NextButton", "Next", 26f);
            PlaceFixed(panel.transform.Find("NextButton").gameObject, 840f, 770f, 220f, 60f);
            MakeButton(ctx, panel, "ConfirmButton", "Hit the street", 26f);
            PlaceFixed(panel.transform.Find("ConfirmButton").gameObject, 840f, 770f, 220f, 60f);
            MakeButton(ctx, panel, "CancelButton", "Cancel", 26f);
            PlaceFixed(panel.transform.Find("CancelButton").gameObject, 300f, 770f, 220f, 60f);
            MakeButton(ctx, panel, "RandomizeButton", "Randomize", 26f);
            PlaceFixed(panel.transform.Find("RandomizeButton").gameObject, 540f, 770f, 260f, 60f);
            MakeText(ctx, panel, "ValidationText", "", 24f, TextAlignmentOptions.Center, false, new Color(1f, 0.55f, 0.45f));
            StretchTop(panel.transform.Find("ValidationText"), 700f, 36f);
        }

        // BUG-10: LayeredCharacterView + UI katman Image'lari + asset baglantilari.
        // Baz/yuz sprite'lari mevcut CharacterAppearanceSet asset'indedir
        // (chr_player_*), sac/kiyafet Outfits SO'larindan beslenir; denetleyici
        // onizlemesi secim degistikce RefreshPreview ile bu katmanlari surer.
        private static void BuildCharacterPreview(BuilderContext ctx, CharacterCreationController controller, Transform appearance)
        {
            var previewObj = Child(appearance, "PreviewRoot", typeof(RectTransform), typeof(Image));
            previewObj.GetComponent<Image>().color = new Color(0.13f, 0.13f, 0.20f, 1f);
            // UX-F: buyuk onizleme kutusu (tum katmanlar ayni 3:4 canvas).
            PlaceFixed(previewObj, 600f, 0f, 500f, 330f);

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
            // Prefab'da da dolu gorunsun diye varsayilan erkek katmanlari.
            string[] defaultSprites =
            {
                "chr_player_m_body_base", null, "chr_player_m_outfit_01", null, null,
                "chr_player_face_01", "chr_player_m_hair_01", null, null, null
            };
            var images = new Image[layerNames.Length];
            for (int i = 0; i < layerNames.Length; i++)
            {
                var layerObj = Child(previewObj.transform, layerNames[i], typeof(RectTransform), typeof(Image));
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

        private static void MakeIdentityRow(BuilderContext ctx, Transform section, string inputName, string label, float y)
        {
            MakeText(ctx, section, inputName + "Label", label, 26f, TextAlignmentOptions.Left, false);
            PlaceFixed(section.transform.Find(inputName + "Label").gameObject, 120f, y + 20f, 320f, 36f);
            var inputObj = Child(section, inputName, typeof(RectTransform), typeof(Image));
            PlaceFixed(inputObj, 460f, y + 56f, 520f, 52f);
            inputObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            var input = inputObj.AddComponent<TMP_InputField>();
            var textObj = Child(inputObj.transform, "Text", typeof(RectTransform));
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 4f);
            textRect.offsetMax = new Vector2(-12f, -4f);
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 26f;
            tmp.color = TextColor;
            if (ctx.BodyFont != null) { tmp.font = ctx.BodyFont; if (ctx.BodyFont.material != null) tmp.material = ctx.BodyFont.material; }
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
            var panel = PanelRoot(ctx, root, "ShopPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-640f, -430f), new Vector2(640f, 430f));

            MakeText(ctx, panel, "TitleText", "CLOTHING SHOP", 40f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 14f, 52f);
            var prestigeTextObj = MakeText(ctx, panel, "PrestigeText", "", 24f, TextAlignmentOptions.TopLeft, false);
            PlacePanelText(prestigeTextObj.transform, 24f, 74f, 1232f, 36f);
            var effectsTextObj = MakeText(ctx, panel, "EffectsText", "", 22f, TextAlignmentOptions.TopLeft, false, DimColor);
            PlacePanelText(effectsTextObj.transform, 24f, 112f, 1232f, 62f);

            // Sol: parca listesi (kendi kaydirma alani; 12 satir).
            var viewportObj = Child(panel, "ListViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportObj.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.09f, 0.9f);
            PlacePanelRect(viewportObj, 24f, 188f, 620f, 612f);
            var contentObj = Child(viewportObj.transform, "ListContent", typeof(RectTransform));
            var contentRect = contentObj.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.offsetMin = new Vector2(0f, -1100f);
            contentRect.offsetMax = Vector2.zero;
            var vlg = contentObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = false;
            var listScroll = viewportObj.AddComponent<ScrollRect>();
            listScroll.content = contentRect;
            listScroll.viewport = viewportObj.GetComponent<RectTransform>();
            listScroll.horizontal = false;
            listScroll.vertical = true;
            listScroll.movementType = ScrollRect.MovementType.Clamped;
            listScroll.scrollSensitivity = 24f;
            listScroll.verticalNormalizedPosition = 1f;

            // Sag: prova onizlemesi (oyuncunun cinsiyet bazinda katmanlar).
            var previewObj = Child(panel, "PreviewRoot", typeof(RectTransform), typeof(Image));
            previewObj.GetComponent<Image>().color = new Color(0.13f, 0.13f, 0.20f, 1f);
            PlacePanelRect(previewObj, 664f, 188f, 345f, 460f);
            BuildWardrobePreview(ctx, panelComponent, previewObj.transform);

            var detailObj = MakeText(ctx, panel, "DetailText", "", 23f, TextAlignmentOptions.TopLeft, false);
            PlacePanelRect(detailObj.gameObject, 664f, 660f, 592f, 88f);

            var buyButton = MakeButton(ctx, panel, "BuyButton", "Buy", 22f);
            PlacePanelRect(buyButton.gameObject, 664f, 758f, 180f, 46f);
            var equipButton = MakeButton(ctx, panel, "EquipButton", "Wear", 22f);
            PlacePanelRect(equipButton.gameObject, 856f, 758f, 180f, 46f);
            var unequipButton = MakeButton(ctx, panel, "UnequipButton", "Remove", 22f);
            PlacePanelRect(unequipButton.gameObject, 1048f, 758f, 180f, 46f);

            var closeButton = MakeButton(ctx, panel, "CloseButton", "Close", 22f);
            PlacePanelRect(closeButton.gameObject, 1136f, 14f, 120f, 44f);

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

        // Magaza prova onizlemesi: CharacterCreation onizlemesiyle ayni katman
        // Image duzeni; panelin outfitAssets + previewView alanlari doldurulur.
        private static void BuildWardrobePreview(BuilderContext ctx, WardrobeShopPanel shopPanel, Transform previewRoot)
        {
            var view = previewRoot.gameObject.AddComponent<LayeredCharacterView>();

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
                var layerObj = Child(previewRoot, layerNames[i], typeof(RectTransform), typeof(Image));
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
            var panel = PanelRoot(ctx, root, "StaffPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-720f, -450f), new Vector2(720f, 450f));

            MakeText(ctx, panel, "TitleText", "STAFF", 40f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 14f, 52f);
            var summaryObj = MakeText(ctx, panel, "SummaryText", "", 24f, TextAlignmentOptions.TopLeft, false);
            var summaryRect = summaryObj.GetComponent<RectTransform>();
            summaryRect.anchorMin = new Vector2(0f, 1f);
            summaryRect.anchorMax = new Vector2(1f, 1f);
            summaryRect.offsetMin = new Vector2(24f, -128f);
            summaryRect.offsetMax = new Vector2(-24f, -74f);

            var content = AddPlanScrollContent(panel, 2200f);
            // Kaydirma alani baslik/ozet satirinin altindan baslasin.
            var viewportRect = content.parent as RectTransform;
            if (viewportRect != null)
            {
                viewportRect.offsetMin = new Vector2(18f, 16f);
                viewportRect.offsetMax = new Vector2(-18f, -140f);
            }

            MakeText(ctx, content, "RosterHeadingText", "On staff", 28f, TextAlignmentOptions.TopLeft, false);
            PlaceSectionText(content.transform.Find("RosterHeadingText"), 24f, 16f, 600f, 36f);
            AddVerticalList(content, "RosterListRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -260f), new Vector2(-24f, -60f));

            MakeText(ctx, content, "CandidatesHeadingText", "Candidates", 28f, TextAlignmentOptions.TopLeft, false);
            PlaceSectionText(content.transform.Find("CandidatesHeadingText"), 24f, 300f, 600f, 36f);
            var refreshButton = MakeButton(ctx, content, "RefreshCandidatesButton", "New candidates (3)", 22f);
            PlaceSectionText(refreshButton.transform, 24f, 344f, 320f, 48f);
            AddVerticalList(content, "CandidateListRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -700f), new Vector2(-24f, -400f));

            MakeText(ctx, content, "AssignmentsHeadingText", "Assignments", 28f, TextAlignmentOptions.TopLeft, false);
            PlaceSectionText(content.transform.Find("AssignmentsHeadingText"), 24f, 740f, 600f, 36f);
            AddVerticalList(content, "AssignmentListRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -990f), new Vector2(-24f, -784f));

            var lockedObj = MakeText(ctx, content, "LockedRolesText", "", 22f, TextAlignmentOptions.TopLeft, false, DimColor);
            PlaceSectionText(lockedObj.transform, 24f, 1030f, 1392f, 170f);

            var closeButton = MakeButton(ctx, panel, "CloseButton", "Close", 22f);
            PlacePanelRect(closeButton.gameObject, 1296f, 14f, 120f, 44f);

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
        }

        private static void BuildNightReportPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<NightReportPanel>();
            // BUG-15: modal karartma + opak panel; arkadaki plan yazilari sizmaz.
            AddModalDim(root);
            // BUG-R3-04 satirlari (Events/Other/Debt + Loan): govde en kotu
            // durumda ~20 satir tasir; eski 720px panelin 526px govdesi bunu
            // Continue dugmesinin ustune tasiriyordu. Panel 880px'e cikar,
            // govde 666px olur; NightReportPanel Awake'te autosize ile de
            // sigdirir (eski prefab'da bile).
            var panel = PanelRoot(ctx, root, "ReportPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-480f, -440f), new Vector2(480f, 440f));
            MakeText(ctx, panel, "TitleText", "Night report", 44f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 16f, 56f);
            MakeText(ctx, panel, "BodyText", "", 24f, TextAlignmentOptions.TopLeft, false);
            var body = panel.transform.Find("BodyText").GetComponent<RectTransform>();
            body.anchorMin = new Vector2(0f, 1f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(36f, -750f);
            body.offsetMax = new Vector2(-36f, -84f);
            MakeButton(ctx, panel, "ContinueButton", "Continue", 26f);
            PlaceFixed(panel.transform.Find("ContinueButton").gameObject, 564f, 800f, 360f, 60f);
        }

        private static void BuildInstantEventBar(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<InstantEventBar>();
            // BUG-R3-03: bar artik 96x96 kare ikon + altinda etiketi tasiyacak
            // kadar yuksek (144px). Yatay duzen ikon kapsayicilarini
            // (112x144, InstantEventBar.CreateIcon) yan yana dizer; eski
            // 56px yukseklik + kontrolsuz genislik etiketi dikey eziyordu.
            var bar = Child(root, "InstantBar", typeof(RectTransform));
            var rect = bar.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(16f, 84f);
            rect.sizeDelta = new Vector2(1200f, 144f);
            var iconsObj = Child(bar.transform, "IconsRoot", typeof(RectTransform));
            var icons = iconsObj.GetComponent<RectTransform>();
            icons.anchorMin = Vector2.zero;
            icons.anchorMax = Vector2.one;
            icons.offsetMin = Vector2.zero;
            icons.offsetMax = Vector2.zero;
            var layout = iconsObj.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.LowerLeft;
        }

        private static void BuildDecisionCard(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<DecisionEventCard>();
            AddModalDim(root);
            var card = PanelRoot(ctx, root, "CardPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-420f, -320f), new Vector2(420f, 320f));
            MakeText(ctx, card, "TitleText", "", 40f, TextAlignmentOptions.Center, true);
            StretchTop(card.transform.Find("TitleText"), 16f, 52f);
            MakeText(ctx, card, "SpeakerText", "", 24f, TextAlignmentOptions.Center, false, DimColor);
            StretchTop(card.transform.Find("SpeakerText"), 72f, 32f);
            // Dalga 2a: portre (EventCard.PortraitSprite runtime'da baglanir;
            // sprite yoksa FallbackText kategori monogramini gosterir).
            var portrait = Child(card, "PortraitImage", typeof(RectTransform), typeof(Image));
            PlaceFixed(portrait, 32f, 116f, 120f, 120f);
            var portraitImage = portrait.GetComponent<Image>();
            portraitImage.color = new Color(0.35f, 0.28f, 0.16f, 1f);
            portraitImage.preserveAspect = true;
            MakeText(ctx, portrait.transform, "FallbackText", "?", 44f, TextAlignmentOptions.Center, true);
            var fallback = portrait.transform.Find("FallbackText").GetComponent<RectTransform>();
            fallback.anchorMin = Vector2.zero;
            fallback.anchorMax = Vector2.one;
            fallback.offsetMin = Vector2.zero;
            fallback.offsetMax = Vector2.zero;
            MakeText(ctx, card, "BodyText", "", 24f, TextAlignmentOptions.TopLeft, false);
            var body = card.transform.Find("BodyText").GetComponent<RectTransform>();
            body.anchorMin = new Vector2(0f, 1f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(168f, -330f);
            body.offsetMax = new Vector2(-32f, -116f);
            AddVerticalList(card, "ChoicesRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(32f, -600f), new Vector2(-32f, -340f));
        }

        // W2c (D-14): haftalık şehir sıralaması paneli. Bileşen Awake'te kendini
        // gizler; Venue sahnesinde yeni snapshot'ta, haritada Rankings düğmesiyle açılır.
        private static void BuildRankingPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<RankingPanel>();
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "RankingPanelRoot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-480f, -340f), new Vector2(480f, 340f));
            MakeText(ctx, panel, "TitleText", "City rankings", 40f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 18f, 56f);
            MakeText(ctx, panel, "BodyText", "", 26f, TextAlignmentOptions.TopLeft, false);
            var body = panel.transform.Find("BodyText").GetComponent<RectTransform>();
            body.anchorMin = new Vector2(0f, 1f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(48f, -560f);
            body.offsetMax = new Vector2(-48f, -96f);
            MakeButton(ctx, panel, "CloseButton", "Close", 26f);
            PlaceFixed(panel.transform.Find("CloseButton").gameObject, 340f, 600f, 280f, 60f);
        }

        // W2c: mekân üzerinde tema seti rozeti (Plan panelinden ayrı küçük overlay).
        private static void BuildThemeSetBadge(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<ThemeSetBadgeView>();
            var badgeRect = StretchTopLeft(root, "BadgeRoot", HudBottomOffset + 8f, 44f, 380f);
            var badge = badgeRect.gameObject;
            badge.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.09f, 0.92f);
            MakeText(ctx, badge.transform, "BadgeText", "", 22f, TextAlignmentOptions.Left, false);
            var text = badge.transform.Find("BadgeText").GetComponent<RectTransform>();
            text.anchorMin = new Vector2(0f, 0f);
            text.anchorMax = new Vector2(1f, 1f);
            text.offsetMin = new Vector2(12f, 4f);
            text.offsetMax = new Vector2(-12f, -4f);
        }

        private static void BuildCareerSummaryPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<CareerSummaryPanel>();
            var bgObj = Child(root, "BackgroundImage", typeof(RectTransform), typeof(Image));
            var bgImage = bgObj.GetComponent<Image>();
            Sprite bgSprite = FindSprite(ctx, "bg_career_summary");
            if (bgSprite != null) bgImage.sprite = bgSprite;
            else bgImage.color = UiTheme.PanelColor;
            bgImage.preserveAspect = false;
            bgImage.raycastTarget = false;
            AddRect(bgObj, root, "BackgroundImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var panel = PanelRoot(ctx, root, "SummaryPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-560f, -420f), new Vector2(560f, 420f));
            MakeText(ctx, panel, "TitleText", "CAREER SUMMARY", 48f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 18f, 64f);
            MakeText(ctx, panel, "BodyText", "", 26f, TextAlignmentOptions.TopLeft, false);
            var body = panel.transform.Find("BodyText").GetComponent<RectTransform>();
            body.anchorMin = new Vector2(0f, 1f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(48f, -640f);
            body.offsetMax = new Vector2(-48f, -100f);
            MakeButton(ctx, panel, "EndlessButton", "Keep going (endless)", 26f);
            PlaceFixed(panel.transform.Find("EndlessButton").gameObject, 60f, 770f, 360f, 60f);
            MakeButton(ctx, panel, "MenuButton", "Main menu", 26f);
            PlaceFixed(panel.transform.Find("MenuButton").gameObject, 440f, 770f, 280f, 60f);
            MakeButton(ctx, panel, "QuitButton", "Quit", 26f);
            PlaceFixed(panel.transform.Find("QuitButton").gameObject, 740f, 770f, 280f, 60f);
        }

        private static void BuildPauseSettingsPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<PauseSettingsPanel>();
            var panel = PanelRoot(ctx, root, "SettingsPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-420f, -320f), new Vector2(420f, 320f));
            // Modal karartma panelin ilk cocugudur; panel gizlenince kapanir.
            AddModalDimInPanel(panel);
            MakeText(ctx, panel, "TitleText", "SETTINGS", 40f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 16f, 56f);

            MakeSliderRow(ctx, panel, "MasterVolumeSlider", "Master volume", 120f);
            MakeSliderRow(ctx, panel, "SfxVolumeSlider", "Effects volume", 210f);

            var toggleObj = Child(panel, "FullscreenToggle", typeof(RectTransform), typeof(Image), typeof(Toggle));
            PlaceFixed(toggleObj, 60f, 340f, 48f, 48f);
            toggleObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            MakeText(ctx, panel, "FullscreenLabel", "Fullscreen", 26f, TextAlignmentOptions.Left, false);
            PlaceFixed(panel.transform.Find("FullscreenLabel").gameObject, 130f, 364f, 360f, 44f);

            var tutorialToggleObj = Child(panel, "TutorialToggle", typeof(RectTransform), typeof(Image), typeof(Toggle));
            PlaceFixed(tutorialToggleObj, 60f, 408f, 48f, 48f);
            tutorialToggleObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            var tutorialToggle = tutorialToggleObj.GetComponent<Toggle>();
            tutorialToggle.targetGraphic = tutorialToggleObj.GetComponent<Image>();
            var tutorialCheckObj = Child(tutorialToggleObj.transform, "Checkmark", typeof(RectTransform), typeof(Image));
            tutorialCheckObj.GetComponent<Image>().color = new Color(0.98f, 0.84f, 0.45f, 1f);
            var tutorialCheckRect = tutorialCheckObj.GetComponent<RectTransform>();
            tutorialCheckRect.anchorMin = new Vector2(0.25f, 0.25f);
            tutorialCheckRect.anchorMax = new Vector2(0.75f, 0.75f);
            tutorialCheckRect.offsetMin = Vector2.zero;
            tutorialCheckRect.offsetMax = Vector2.zero;
            tutorialToggle.graphic = tutorialCheckObj.GetComponent<Image>();
            tutorialToggle.isOn = true;
            MakeText(ctx, panel, "TutorialLabel", "Kara Necmi tips", 26f, TextAlignmentOptions.Left, false);
            PlaceFixed(panel.transform.Find("TutorialLabel").gameObject, 130f, 412f, 460f, 44f);

            MakeButton(ctx, panel, "Resolution1920Button", "1920 x 1080", 24f);
            PlaceFixed(panel.transform.Find("Resolution1920Button").gameObject, 60f, 472f, 300f, 56f);
            MakeButton(ctx, panel, "Resolution720Button", "1280 x 720", 24f);
            PlaceFixed(panel.transform.Find("Resolution720Button").gameObject, 380f, 472f, 300f, 56f);
            MakeButton(ctx, panel, "ResumeButton", "Resume", 26f);
            PlaceFixed(panel.transform.Find("ResumeButton").gameObject, 260f, 556f, 320f, 60f);
        }

        private static void MakeSliderRow(BuilderContext ctx, Transform panel, string sliderName, string label, float y)
        {
            MakeText(ctx, panel, sliderName + "Label", label, 24f, TextAlignmentOptions.Left, false);
            PlaceFixed(panel.transform.Find(sliderName + "Label").gameObject, 60f, y + 22f, 320f, 36f);
            var obj = Child(panel, sliderName, typeof(RectTransform), typeof(Slider));
            PlaceFixed(obj, 60f, y + 70f, 720f, 36f);
            var slider = obj.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
        }

        // ------------------------------------------------------------------
        // W3 anlatim + kayit slotlari (D-10/D-18/D-20). Isim sozlesmeleri
        // UI/Saves/SaveSlotsPanel ve UI/Narrative panelleriyle bire bir.
        // ------------------------------------------------------------------

        private static void BuildSaveSlotsPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<SaveSlotsPanel>();
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "SlotsPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-620f, -400f), new Vector2(620f, 400f));

            MakeText(ctx, panel, "TitleText", "LOAD GAME", 44f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 18f, 60f);

            AddVerticalList(panel, "CardsRoot", new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(32f, 104f), new Vector2(-32f, -96f));

            MakeButton(ctx, panel, "CloseButton", "Back", 26f);
            PlaceFixed(panel.transform.Find("CloseButton").gameObject, 520f, 712f, 200f, 56f);
        }

        private static void BuildNewspaperPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<NewspaperPanel>();
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "NewspaperSheet", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-520f, -380f), new Vector2(520f, 380f));

            // ui_newspaper_template sablonu tum sayfayi kaplar; metinler ustune biner.
            var template = Child(panel, "TemplateImage", typeof(RectTransform), typeof(Image));
            var templateImage = template.GetComponent<Image>();
            Sprite sprite = FindSprite(ctx, "ui_newspaper_template");
            if (sprite != null) templateImage.sprite = sprite;
            AddRect(template, panel, "TemplateImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            MakeText(ctx, panel, "HeadlineText", "", 50f, TextAlignmentOptions.Center, true);
            PlaceFixed(panel.transform.Find("HeadlineText").gameObject, 40f, 40f, 960f, 150f);
            MakeText(ctx, panel, "SubheadlineText", "", 26f, TextAlignmentOptions.Center, false);
            PlaceFixed(panel.transform.Find("SubheadlineText").gameObject, 40f, 200f, 960f, 44f);
            MakeText(ctx, panel, "BodyText", "", 24f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(panel.transform.Find("BodyText").gameObject, 64f, 264f, 912f, 320f);

            MakeButton(ctx, panel, "CloseButton", "Continue", 26f);
            PlaceFixed(panel.transform.Find("CloseButton").gameObject, 400f, 656f, 240f, 56f);
        }

        private static void BuildPhoneCallPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<PhoneCallPanel>();
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "PhoneSheet", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-560f, -340f), new Vector2(560f, 340f));

            var template = Child(panel, "TemplateImage", typeof(RectTransform), typeof(Image));
            var templateImage = template.GetComponent<Image>();
            Sprite sprite = FindSprite(ctx, "ui_phone_template");
            if (sprite != null) templateImage.sprite = sprite;
            AddRect(template, panel, "TemplateImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var portrait = Child(panel, "PortraitImage", typeof(RectTransform), typeof(Image));
            var portraitImage = portrait.GetComponent<Image>();
            portraitImage.preserveAspect = true;
            Sprite portraitSprite = FindSprite(ctx, "chr_commissioner_haydar_portrait_neutral");
            if (portraitSprite != null) portraitImage.sprite = portraitSprite;
            PlaceFixed(portrait, 48f, 64f, 300f, 300f);

            MakeText(ctx, panel, "CallerText", "", 34f, TextAlignmentOptions.Left, true);
            PlaceFixed(panel.transform.Find("CallerText").gameObject, 384f, 64f, 680f, 48f);
            MakeText(ctx, panel, "LineText", "", 28f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(panel.transform.Find("LineText").gameObject, 384f, 128f, 680f, 260f);
            MakeText(ctx, panel, "SubLineText", "", 22f, TextAlignmentOptions.TopLeft, false, DimColor);
            PlaceFixed(panel.transform.Find("SubLineText").gameObject, 384f, 404f, 680f, 80f);

            MakeButton(ctx, panel, "CloseButton", "Hang up", 26f);
            PlaceFixed(panel.transform.Find("CloseButton").gameObject, 780f, 584f, 260f, 56f);
        }

        private static void BuildCutscenePanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<CutscenePlayer>();

            var blackout = Child(root, "Blackout", typeof(RectTransform), typeof(Image));
            blackout.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.96f);
            AddRect(blackout, root, "Blackout", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var frame = Child(root, "FrameImage", typeof(RectTransform), typeof(Image));
            var frameImage = frame.GetComponent<Image>();
            Sprite sprite = FindSprite(ctx, "cut_opening_night_tier1");
            if (sprite != null) frameImage.sprite = sprite;
            var frameRect = frame.GetComponent<RectTransform>();
            frameRect.anchorMin = new Vector2(0.5f, 0.5f);
            frameRect.anchorMax = new Vector2(0.5f, 0.5f);
            frameRect.pivot = new Vector2(0.5f, 0.5f);
            frameRect.anchoredPosition = new Vector2(0f, 10f);
            frameRect.sizeDelta = new Vector2(1240f, 660f);

            // Siyah bantlar: ustte baslik, altta konusmacı + altyazi.
            var topBar = Child(root, "TopBar", typeof(RectTransform), typeof(Image));
            topBar.GetComponent<Image>().color = Color.black;
            AddRect(topBar, root, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -150f), new Vector2(0f, 0f));

            var bottomBar = Child(root, "BottomBar", typeof(RectTransform), typeof(Image));
            bottomBar.GetComponent<Image>().color = Color.black;
            AddRect(bottomBar, root, "BottomBar", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 150f));

            MakeText(ctx, root, "TitleText", "", 32f, TextAlignmentOptions.Center, true);
            AddRect(root.transform.Find("TitleText").gameObject, root, "TitleText", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(80f, -92f), new Vector2(-80f, -36f));

            MakeText(ctx, root, "SpeakerText", "", 20f, TextAlignmentOptions.Center, false, DimColor);
            AddRect(root.transform.Find("SpeakerText").gameObject, root, "SpeakerText", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(80f, 104f), new Vector2(-80f, 134f));

            MakeText(ctx, root, "CaptionText", "", 26f, TextAlignmentOptions.Center, false);
            AddRect(root.transform.Find("CaptionText").gameObject, root, "CaptionText", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(120f, 36f), new Vector2(-240f, 100f));

            MakeText(ctx, root, "ProgressText", "", 18f, TextAlignmentOptions.Right, false, DimColor);
            AddRect(root.transform.Find("ProgressText").gameObject, root, "ProgressText", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-320f, 108f), new Vector2(-24f, 134f));

            MakeButton(ctx, root, "SkipButton", "Skip >", 22f);
            var skipRect = root.transform.Find("SkipButton").GetComponent<RectTransform>();
            skipRect.anchorMin = new Vector2(1f, 0f);
            skipRect.anchorMax = new Vector2(1f, 0f);
            skipRect.pivot = new Vector2(1f, 0f);
            skipRect.anchoredPosition = new Vector2(-24f, 20f);
            skipRect.sizeDelta = new Vector2(180f, 48f);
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
            toast.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.09f, 0.94f);
            var rect = toast.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 170f);
            // H-24: panel 3 toast satırı taşır (eski tek satır 64px yerine
            // 3 x 60px + aralıklar); ToastView kuyruktan doldurur.
            rect.sizeDelta = new Vector2(900f, 188f);
            string[] slotNames = { "ToastText", "ToastText2", "ToastText3" };
            for (int i = 0; i < slotNames.Length; i++)
            {
                MakeText(ctx, toast.transform, slotNames[i], "", 26f, TextAlignmentOptions.Center, false);
                var textRect = toast.transform.Find(slotNames[i]).GetComponent<RectTransform>();
                textRect.anchorMin = new Vector2(0f, 1f);
                textRect.anchorMax = new Vector2(1f, 1f);
                textRect.offsetMin = new Vector2(16f, -(i * 64f + 60f));
                textRect.offsetMax = new Vector2(-16f, -(i * 64f));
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
        }
    }
}
#endif
