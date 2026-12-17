using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using HouseEdge.UI;

namespace HouseEdge.Tests.UXDEF
{
    public class GeneratedPanelTests
    {
        [TestCase("MainMenuPanel", "LoadButton")]
        [TestCase("PauseSettingsPanel", "SaveGameButton")]
        [TestCase("SaveSlotsPanel", "CardsRoot")]
        [TestCase("CharacterCreationPanel", "TitleText")]
        public void GeneratedPanel_HasRequiredControlAndNoMissingScripts(string panel, string control)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/" + panel + ".prefab");
            Assert.IsNotNull(root, panel);
            Assert.IsNotNull(HouseEdge.UI.UiLookup.FindChild(root.transform, control), control);
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject),
                    panel + "/" + child.name);
            }
        }

        // FIX-28: Karakter yaratma prefab kökü kendi başına tam ekran gergin olmalı.
        // Kök 100x100 (merkez) kalıp yalnız sahne override'ına güvenince, prefab
        // yeniden üretilip iç fileID'ler değişince layout bozuluyordu (02_character).
        [Test]
        public void CharacterCreationPanel_PrefabRootIsFullScreenStretch()
        {
            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/UI/CharacterCreationPanel.prefab");
            Assert.IsNotNull(root, "CharacterCreationPanel.prefab");
            var rect = root.transform as RectTransform;
            Assert.IsNotNull(rect);
            Assert.AreEqual(Vector2.zero, rect.anchorMin, "anchorMin 0,0");
            Assert.AreEqual(Vector2.one, rect.anchorMax, "anchorMax 1,1");
            Assert.AreEqual(Vector2.zero, rect.offsetMin, "offsetMin 0,0");
            Assert.AreEqual(Vector2.zero, rect.offsetMax, "offsetMax 0,0");
            Assert.AreEqual(Vector2.zero, rect.sizeDelta, "sizeDelta 0,0");
        }

        /// <summary>
        /// Personel panelinin özet satırı ve kaydırma ipucu, çerçevenin altın çizgisinin
        /// (ui_panel_frame_ai_dark, kenardan 24..29 px) içinde ve içerik kutularıyla aynı
        /// hizada başlamalı. Eskiden 24 px'ten başlayıp çizginin üstüne biniyordu.
        /// </summary>
        // QA18 / HCI18-02: Gazete prefab koku tam ekran gergin olmali ve CONTINUE
        // butonu 1920x1080 referans tuvalinde alt ortadaki ContinueRectOnScreen'e
        // oturmali. Eskiden kok 100x100 merkez anchor'daydi; buton (820,-970)
        // ust-sol anchor'la ekran disina dusuyordu.
        [Test]
        public void NewspaperPanel_PrefabRootIsFullScreenStretch_AndContinueButtonOnScreen()
        {
            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/UI/NewspaperPanel.prefab");
            Assert.IsNotNull(root, "NewspaperPanel.prefab");
            var rect = root.transform as RectTransform;
            Assert.IsNotNull(rect);
            Assert.AreEqual(Vector2.zero, rect.anchorMin, "kok anchorMin 0,0");
            Assert.AreEqual(Vector2.one, rect.anchorMax, "kok anchorMax 1,1");
            Assert.AreEqual(Vector2.zero, rect.offsetMin, "kok offsetMin 0,0");
            Assert.AreEqual(Vector2.zero, rect.offsetMax, "kok offsetMax 0,0");
            Assert.AreEqual(Vector2.zero, rect.sizeDelta, "kok sizeDelta 0,0");

            Transform close = root.transform.Find("CloseButton");
            Assert.IsNotNull(close, "CloseButton");
            var closeRect = close as RectTransform;
            Assert.IsNotNull(closeRect);
            Assert.AreEqual(new Vector2(0f, 1f), closeRect.anchorMin, "CONTINUE ust-sol anchor");
            Assert.AreEqual(new Vector2(0f, 1f), closeRect.anchorMax, "CONTINUE ust-sol anchor");
            Assert.AreEqual(new Vector2(0f, 1f), closeRect.pivot, "CONTINUE pivot ust-sol");
            Rect expected = NewspaperPanel.ContinueRectOnScreen;
            Assert.AreEqual(expected.x, closeRect.anchoredPosition.x, 0.01f, "CONTINUE x");
            Assert.AreEqual(-expected.y, closeRect.anchoredPosition.y, 0.01f, "CONTINUE y");
            Assert.AreEqual(expected.width, closeRect.sizeDelta.x, 0.01f, "CONTINUE genislik");
            Assert.AreEqual(expected.height, closeRect.sizeDelta.y, 0.01f, "CONTINUE yukseklik");
            Assert.IsTrue(closeRect.anchoredPosition.x >= 0f
                && closeRect.anchoredPosition.x + closeRect.sizeDelta.x <= 1920f
                && -closeRect.anchoredPosition.y >= 0f
                && -closeRect.anchoredPosition.y + closeRect.sizeDelta.y <= 1080f,
                "CONTINUE 1920x1080 icinde kalmali");
            var backdrop = root.transform.Find("Backdrop");
            Assert.IsNotNull(backdrop, "Backdrop");
            var backdropImage = backdrop.GetComponent<UnityEngine.UI.Image>();
            Assert.IsNotNull(backdropImage, "Backdrop Image");
            Assert.IsTrue(backdropImage.raycastTarget, "Backdrop arka plan tiklamasini almali");
        }

        [Test]
        public void StaffPanelTexts_StartInsideTheGoldFrameLine()
        {
            const float frameLineInner = 29f;
            Assert.Greater(StaffPanel.PanelTextInsetX, frameLineInner + 4f);
            Assert.AreEqual(StaffPanel.ViewportInsetX + StaffPanel.ContentPaddingX, StaffPanel.PanelTextInsetX, 0.01f,
                "özet satırı içerik kutularıyla hizalı");
            GameObject root = PrefabUtility.LoadPrefabContents("Assets/_Project/Prefabs/UI/StaffPanel.prefab");
            try
            {
                RectTransform panel = null;
                foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
                {
                    if (rect != root.transform && rect.name == "StaffPanel") panel = rect;
                }
                Assert.IsNotNull(panel, "iç StaffPanel");
                var corners = new Vector3[4];
                panel.GetWorldCorners(corners);
                float panelLeft = corners[0].x;
                float panelRight = corners[2].x;
                foreach (string child in new[] { "SummaryText", "ScrollHintText" })
                {
                    var rect = panel.Find(child) as RectTransform;
                    Assert.IsNotNull(rect, child);
                    rect.GetWorldCorners(corners);
                    Assert.GreaterOrEqual(corners[0].x - panelLeft, StaffPanel.PanelTextInsetX - 0.01f,
                        child + " altın çerçeve çizgisine biniyor");
                    Assert.GreaterOrEqual(panelRight - corners[2].x, frameLineInner, child + " sağ çizgi");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Build çubuğundaki yeşil DONE / EXIT BUILD düğmesinde iki satır da yeşil yüzde
        /// kalmalı. ui_button_green_a'nın 52 px dilim kenarının alt 28 px'i koyu çizgi +
        /// bombe; kenar buton yarı yüksekliğine ölçeklenir. Eskiden 48 px butonda EXIT
        /// BUILD koyu bombenin üstünde okunmuyordu.
        /// </summary>
        [Test]
        public void BuildDoneButton_KeepsBothLabelsOnTheGreenFace()
        {
            const float spriteBorder = 52f;
            const float spriteRim = 28f;
            GameObject root = PrefabUtility.LoadPrefabContents("Assets/_Project/Prefabs/UI/PlanPanel.prefab");
            try
            {
                RectTransform button = null;
                foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
                {
                    if (rect.name == "BuildDoneButton") button = rect;
                }
                Assert.IsNotNull(button, "BuildDoneButton");
                float height = button.sizeDelta.y;
                float border = Mathf.Min(spriteBorder, height * 0.5f);
                float faceBottom = height - spriteRim * border / spriteBorder;
                foreach (string child in new[] { "Label", "SubLabel" })
                {
                    var rect = button.Find(child) as RectTransform;
                    Assert.IsNotNull(rect, child);
                    float bottom = -rect.anchoredPosition.y + rect.sizeDelta.y;
                    Assert.LessOrEqual(bottom, faceBottom + 0.01f, child + " koyu bombeye taşıyor");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Plan panelinde eşya seçili değilken durum çipi gizli; ipucu metni çipin yerini
        /// de kullanıp en küçük yazı boyunda bile kesilmeden sığmalı (eskiden 262 px'e
        /// sıkışıp "...click a cell to pl..." oluyordu).
        /// </summary>
        [Test]
        public void PlanContextHint_FitsWhenStatusChipIsHidden()
        {
            GameObject root = PrefabUtility.LoadPrefabContents("Assets/_Project/Prefabs/UI/PlanPanel.prefab");
            try
            {
                TextMeshProUGUI text = null;
                foreach (TextMeshProUGUI tmp in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (tmp.name == "ContextText" && tmp.transform.parent.name == "ContextRow") text = tmp;
                }
                Assert.IsNotNull(text, "ContextRow/ContextText");
                text.enableAutoSizing = false;
                text.fontSize = text.fontSizeMin;
                float needed = text.GetPreferredValues(PlanPanelController.IdleContextHint).x;
                float noChipWidth = PlanPanelSkin.ContextTextWidth(
                    BuildCatalogRules.PanelInnerWidth, 0f, BuildCatalogRules.ContextTextLeft);
                float chipWidth = PlanPanelSkin.ContextTextWidth(
                    BuildCatalogRules.PanelInnerWidth, BuildCatalogRules.ContextChipWidth,
                    BuildCatalogRules.ContextTextLeft);
                Assert.LessOrEqual(needed, noChipWidth,
                    "boş satır ipucu çipsiz genişliğe sığar");
                Assert.AreEqual(chipWidth,
                    text.rectTransform.sizeDelta.x, 0.01f, "prefab çipli genişlikle kurulur");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Şehir haritası kilometre taşı kartlarında (ui_card_cream_a, alt 7 px bombe)
        /// ödül satırı ve ilerleme çubuğu kartın yüzünde kalmalı; eskiden 88 px kartta
        /// 63..88 bandına yerleşip bombeye taşıyordu.
        /// </summary>
        [Test]
        public void CityMilestoneRows_KeepTextAndProgressAboveCardBevel()
        {
            const float bevel = 7f;
            GameObject root = PrefabUtility.LoadPrefabContents("Assets/_Project/Prefabs/UI/CityMapPanel.prefab");
            try
            {
                var rootRect = root.transform as RectTransform;
                if (rootRect != null && rootRect.anchorMin != rootRect.anchorMax)
                {
                    rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
                    rootRect.sizeDelta = new Vector2(1920f, 1080f);
                }
                int rows = 0;
                var corners = new Vector3[4];
                foreach (RectTransform row in root.GetComponentsInChildren<RectTransform>(true))
                {
                    if (!row.name.StartsWith("MilestoneRow")) continue;
                    rows++;
                    row.GetWorldCorners(corners);
                    float rowBottom = corners[0].y;
                    foreach (string child in new[] { "NameText", "DescText", "RewardText", "ProgressBg", "BadgeBg" })
                    {
                        var rect = row.Find(child) as RectTransform;
                        Assert.IsNotNull(rect, row.name + "/" + child);
                        rect.GetWorldCorners(corners);
                        Assert.GreaterOrEqual(corners[0].y - rowBottom, bevel - 0.01f,
                            row.name + "/" + child + " kartın alt bombesine taşıyor");
                    }
                }
                Assert.AreEqual(3, rows, "üç kilometre taşı satırı");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Ellipsis/Truncate kipindeki TMP metni, ilk satırın yüksekliği (ascent - descent)
        /// kutuya sığmazsa hiç çizilmez. Özellik adları, köken açıklamaları ve "Back to menu"
        /// böyle görünmez olmuştu; üretilen tüm UI prefab'larında satır kutuya sığmalı.
        /// </summary>
        [Test]
        public void GeneratedPrefabs_TruncatingLabelsFitTheirLineHeight()
        {
            var failures = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/UI" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    // Tam ekran gerilen kök, ebeveynsiz 0x0 olur; 1920x1080 referans tuvale oturt.
                    var rootRect = root.transform as RectTransform;
                    if (rootRect != null && rootRect.anchorMin != rootRect.anchorMax)
                    {
                        rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
                        rootRect.sizeDelta = new Vector2(1920f, 1080f);
                    }
                    foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                    {
                        if (text.overflowMode != TextOverflowModes.Ellipsis
                            && text.overflowMode != TextOverflowModes.Truncate) continue;
                        if (string.IsNullOrEmpty(text.text) || text.font == null) continue;
                        FaceInfo face = text.font.faceInfo;
                        if (face.pointSize <= 0f) continue;
                        float size = text.enableAutoSizing ? text.fontSizeMin : text.fontSize;
                        float need = (face.ascentLine - face.descentLine) / face.pointSize * size;
                        float available = text.rectTransform.rect.height - text.margin.y - text.margin.w;
                        if (need > available + 0.01f)
                        {
                            failures.Add(path + " :: " + text.name + " '" + text.text + "' "
                                + need.ToString("0.0") + " > " + available.ToString("0.0"));
                        }
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
