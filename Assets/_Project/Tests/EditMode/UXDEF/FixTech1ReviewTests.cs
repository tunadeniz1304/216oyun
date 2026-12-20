using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using HouseEdge.Core.Contracts;
using HouseEdge.Editor;
using HouseEdge.SmokeTest;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// QA18 fix T1: reviewer REV-07 (SavePrefab idempotent + bayat override
    /// guard), REV-08 (prefab drift + runtime yama yalniz fallback), REV-10
    /// (CAPTUREMETA rapor gecesi) ve HCI-R12-01 (CONTINUE birincil altin rol).
    /// </summary>
    [TestFixture]
    public class FixTech1ReviewTests
    {
        private const string PrefabFolder = "Assets/_Project/Prefabs/UI";
        private const string SceneFolder = "Assets/_Project/Scenes";
        private const string MainMenuPrefab = PrefabFolder + "/MainMenuPanel.prefab";
        private const string CityMapPrefab = PrefabFolder + "/CityMapPanel.prefab";
        private const string NightReportPrefab = PrefabFolder + "/NightReportPanel.prefab";

        private static Dictionary<string, HashSet<long>> LoadPrefabIdsByGuid()
        {
            var result = new Dictionary<string, HashSet<long>>();
            string[] prefabs = Directory.GetFiles("Assets/_Project/Prefabs", "*.prefab", SearchOption.AllDirectories);
            for (int i = 0; i < prefabs.Length; i++)
            {
                string prefabPath = prefabs[i].Replace('\\', '/');
                string metaPath = prefabPath + ".meta";
                if (!File.Exists(metaPath)) continue;
                string meta = File.ReadAllText(metaPath);
                Match guidMatch = Regex.Match(meta, @"guid: ([0-9a-f]{32})");
                if (!guidMatch.Success) continue;
                string yaml = File.ReadAllText(prefabPath);
                var ids = new HashSet<long>();
                foreach (Match header in Regex.Matches(yaml, @"(?m)^--- !u!\d+ &(-?\d+)"))
                {
                    long id;
                    if (long.TryParse(header.Groups[1].Value, out id)) ids.Add(id);
                }
                result[guidMatch.Groups[1].Value] = ids;
            }
            return result;
        }

        [Test]
        public void AllScenePrefabOverrideTargets_AreDefinedInSourcePrefabs_NoStaleTargets()
        {
            Dictionary<string, HashSet<long>> prefabIds = LoadPrefabIdsByGuid();
            Assert.GreaterOrEqual(prefabIds.Count, 20, "UI prefab haritasi yuklenmeli");
            var stale = new List<string>();
            int checkedTargets = 0;
            string[] scenes = Directory.GetFiles(SceneFolder, "*.unity", SearchOption.TopDirectoryOnly);
            // D-29/M01: Street sahnesi kalkti; beklenen sahne kumesi tam olarak 4.
            var sceneNames = new List<string>();
            for (int n = 0; n < scenes.Length; n++)
            {
                string name = Path.GetFileName(scenes[n]);
                if (name.StartsWith("TempEmpty") || name.StartsWith("__stable_")) continue;
                sceneNames.Add(name);
            }
            foreach (string expected in new[] { "MainMenu.unity", "CityMap.unity", "Venue.unity", "CareerSummary.unity" })
            {
                CollectionAssert.Contains(sceneNames, expected, "temel sahne bulunmali: " + expected);
            }
            CollectionAssert.DoesNotContain(sceneNames, "Street.unity", "Street sahnesi D-29 ile kaldirildi");
            Assert.AreEqual(4, sceneNames.Count, "sahne kumesi: " + string.Join(", ", sceneNames));
            for (int s = 0; s < scenes.Length; s++)
            {
                string scenePath = scenes[s].Replace('\\', '/');
                string sceneName = Path.GetFileName(scenePath);
                if (sceneName.StartsWith("TempEmpty") || sceneName.StartsWith("__stable_")) continue;
                string yaml = File.ReadAllText(scenePath);
                foreach (Match match in Regex.Matches(yaml,
                    @"target: \{fileID: (-?\d+), guid: ([0-9a-f]{32}), type: 3\}"))
                {
                    string guid = match.Groups[2].Value;
                    HashSet<long> ids;
                    if (!prefabIds.TryGetValue(guid, out ids)) continue;
                    long targetId;
                    if (!long.TryParse(match.Groups[1].Value, out targetId)) continue;
                    checkedTargets++;
                    if (!ids.Contains(targetId))
                    {
                        stale.Add(sceneName + " -> guid " + guid + " fileID " + targetId);
                    }
                }
            }
            Assert.Greater(checkedTargets, 500, "sahne prefab override hedefleri taranmali");
            Assert.AreEqual(0, stale.Count,
                "bayat prefab override hedefi kalmamali (" + stale.Count + "):\n" + string.Join("\n", stale));
        }

        [Test]
        public void SavePrefab_TwoConsecutiveSaves_ProduceIdenticalFileIdsAndYaml()
        {
            string prefabName = "__Tech1IdStabilityTest";
            string path = PrefabFolder + "/" + prefabName + ".prefab";
            // Test runner'in aktif (untitled) sahnesi SavePrefab'in gecici kok
            // nesnesini barindirir; ayri additive sahne untitled sahne varken acilamaz.
            Scene workshop = SceneManager.GetActiveScene();
            Assert.IsTrue(workshop.IsValid() && workshop.isLoaded, "aktif sahne gecerli olmali");
            try
            {
                AssetDatabase.DeleteAsset(path);
                var ctx = new SceneBuilder.BuilderContext { WorkshopScene = workshop };
                SceneBuilder.PanelBuilder builder = delegate (Transform root)
                {
                    root.gameObject.AddComponent<Image>();
                    var child = new GameObject("Child", typeof(RectTransform), typeof(CanvasRenderer));
                    child.transform.SetParent(root, false);
                    var second = new GameObject("Child", typeof(RectTransform));
                    second.transform.SetParent(root, false);
                    var grandChild = new GameObject("Leaf", typeof(RectTransform));
                    grandChild.transform.SetParent(child.transform, false);
                    var label = new GameObject("Label", typeof(RectTransform));
                    label.transform.SetParent(root, false);
                    label.AddComponent<TextMeshProUGUI>().text = "SABIT";
                };

                SceneBuilder.SavePrefab(ctx, prefabName, builder);
                Assert.IsTrue(File.Exists(path), "prefab ilk kaydetmede yazilmali");
                string firstYaml = File.ReadAllText(path);
                SceneBuilder.SavePrefab(ctx, prefabName, builder);
                Assert.IsTrue(File.Exists(path), "prefab ikinci kaydetmede yazilmali");
                string secondYaml = File.ReadAllText(path);

                var firstIds = new HashSet<string>();
                foreach (Match m in Regex.Matches(firstYaml, @"(?m)^--- !u!\d+ &(-?\d+)")) firstIds.Add(m.Groups[1].Value);
                var secondIds = new HashSet<string>();
                foreach (Match m in Regex.Matches(secondYaml, @"(?m)^--- !u!\d+ &(-?\d+)")) secondIds.Add(m.Groups[1].Value);
                Assert.GreaterOrEqual(firstIds.Count, 5, "test prefab'i yeterli nesne/bilesen icermeli");
                CollectionAssert.AreEquivalent(firstIds, secondIds, "iki ardisik SavePrefab aynı fileID kumesini uretmeli");
                Assert.AreEqual(firstYaml, secondYaml, "iki ardisik SavePrefab bayt bayt ayni YAML uretmeli");
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".meta")) File.Delete(path + ".meta");
            }
        }

        [Test]
        public void MainMenuPrefab_HasSerializedRoleSpritesAndWarningChip()
        {
            Assert.AreEqual("OVERWRITES SAVE", MainMenuController.NewGameWarningText);
            string yaml = File.ReadAllText(MainMenuPrefab);
            Assert.That(yaml, Does.Contain("goldButtonSprite: {fileID: 21300000, guid: "));
            Assert.That(yaml, Does.Contain("creamButtonSprite: {fileID: 21300000, guid: "));
            Assert.That(yaml, Does.Contain("m_text: " + MainMenuController.NewGameWarningText));

            GameObject root = PrefabUtility.LoadPrefabContents(MainMenuPrefab);
            try
            {
                var controller = root.GetComponent<MainMenuController>();
                Assert.IsNotNull(controller, "MainMenuPanel kokunde MainMenuController olmali");
                var serialized = new SerializedObject(controller);
                SerializedProperty gold = serialized.FindProperty("goldButtonSprite");
                SerializedProperty cream = serialized.FindProperty("creamButtonSprite");
                Assert.IsNotNull(gold);
                Assert.IsNotNull(cream);
                Assert.IsNotNull(gold.objectReferenceValue, "goldButtonSprite prefab'a serialize olmali");
                Assert.IsNotNull(cream.objectReferenceValue, "creamButtonSprite prefab'a serialize olmali");
                Assert.AreEqual("Assets/_Project/Art/Generated/ui_button_ai_a.png",
                    AssetDatabase.GetAssetPath(gold.objectReferenceValue));
                Assert.AreEqual("Assets/_Project/Art/Generated/ui_button_cream_a.png",
                    AssetDatabase.GetAssetPath(cream.objectReferenceValue));
                TextMeshProUGUI warning = UiLookup.FindText(root.transform,
                    "NewGameWarningText/NewGameWarningLabel");
                Assert.IsNotNull(warning, "NewGameWarningText + label prefab'da olmali");
                Assert.AreEqual(MainMenuController.NewGameWarningText, warning.text);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void MainMenu_HasSave_ContinueIsPrimaryGold_NewGameIsSecondaryCream()
        {
            // HCI-R12-01: goldButtonSprite/creamButtonSprite prefab'a serialize
            // oldugu icin kayit varken CONTINUE altin, NEW GAME krem olmali.
            GameObject root = PrefabUtility.LoadPrefabContents(MainMenuPrefab);
            try
            {
                var controller = root.GetComponent<MainMenuController>();
                Assert.IsNotNull(controller);
                var serialized = new SerializedObject(controller);
                Sprite gold = serialized.FindProperty("goldButtonSprite").objectReferenceValue as Sprite;
                Sprite cream = serialized.FindProperty("creamButtonSprite").objectReferenceValue as Sprite;
                Assert.IsNotNull(gold);
                Assert.IsNotNull(cream);
                Assert.AreNotEqual(gold, cream, "altin ve krem rol sprite'lari farkli olmali");

                Button continueButton = UiLookup.FindButton(root.transform, "ContinueButton", null);
                Button newGameButton = UiLookup.FindButton(root.transform, "NewGameButton", null);
                Assert.IsNotNull(continueButton);
                Assert.IsNotNull(newGameButton);
                Image continueImage = continueButton.GetComponent<Image>();
                Image newGameImage = newGameButton.GetComponent<Image>();
                Assert.IsNotNull(continueImage);
                Assert.IsNotNull(newGameImage);
                Sprite continuePrefabDefault = continueImage.sprite;
                Sprite newGamePrefabDefault = newGameImage.sprite;

                MethodInfo apply = typeof(MainMenuController).GetMethod("ApplyMenuButtonRole",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(apply, "ApplyMenuButtonRole bulunmali");
                apply.Invoke(controller, new object[]
                {
                    continueButton, continueImage, null, null, true, continuePrefabDefault
                });
                Assert.AreEqual(gold, continueImage.sprite,
                    "kayit varken CONTINUE birincil altin dolgulu olmali (HCI-R12-01)");
                apply.Invoke(controller, new object[]
                {
                    newGameButton, newGameImage, null, null, false, newGamePrefabDefault
                });
                Assert.AreEqual(cream, newGameImage.sprite,
                    "kayit varken NEW GAME ikincil krem olmali (HCI-R12-01)");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void CityMapPrefab_UsesActionLabels_NotSwitch()
        {
            string yaml = File.ReadAllText(CityMapPrefab);
            Assert.IsFalse(Regex.IsMatch(yaml, @"m_text: SWITCH[ \t]*\r?$", RegexOptions.Multiline));
            Assert.That(yaml, Does.Contain("m_text: " + CityMapPanel.ItemsToggleSellLabel));
            Assert.That(yaml, Does.Contain("m_text: " + CityMapPanel.OldVenueToggleSellLabel));
        }

        [Test]
        public void NightReportPrefab_UsesDeltaMetricsTitle()
        {
            string yaml = File.ReadAllText(NightReportPrefab);
            Assert.IsFalse(Regex.IsMatch(yaml, @"m_text: KEY METRICS[ \t]*\r?$", RegexOptions.Multiline));
            GameObject root = PrefabUtility.LoadPrefabContents(NightReportPrefab);
            try
            {
                TextMeshProUGUI title = UiLookup.FindText(root.transform, "KeyMetricsCard/KeyMetricsTitle");
                Assert.IsNotNull(title, "KeyMetricsTitle prefab'da olmali");
                Assert.AreEqual(NightReportPanel.KeyMetricsTitleText, title.text);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void CaptureMetaNight_ReportVisible_UsesReportNight_NoPlusOne()
        {
            // REV-10: rapor acikken State.NightNumber sonraki geceye ilerlemis
            // olur; CAPTUREMETA oynanan rapor gecesini yazmali.
            Assert.AreEqual(1, AutoPlaySmokeDriver.CaptureNightNumber(2, true, 1));
            Assert.AreEqual(8, AutoPlaySmokeDriver.CaptureNightNumber(9, true, 8));
            Assert.AreEqual(9, AutoPlaySmokeDriver.CaptureNightNumber(10, true, 9));
            Assert.AreEqual(10, AutoPlaySmokeDriver.CaptureNightNumber(11, true, 10));
            Assert.AreEqual(11, AutoPlaySmokeDriver.CaptureNightNumber(12, true, 11));
            Assert.AreEqual(2, AutoPlaySmokeDriver.CaptureNightNumber(2, false, 1),
                "rapor kapaliyken durum gecesi kullanilmali");
            Assert.AreEqual(1, AutoPlaySmokeDriver.CaptureNightNumber(1, true, 0),
                "rapor geceleri yoksa durum gecesi fallback");
            Assert.AreEqual(1, NightReportPanel.ReportNightNumber(1));
            Assert.AreEqual(8, NightReportPanel.ReportNightNumber(8));
        }
    }
}
