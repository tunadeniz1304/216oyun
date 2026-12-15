using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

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
