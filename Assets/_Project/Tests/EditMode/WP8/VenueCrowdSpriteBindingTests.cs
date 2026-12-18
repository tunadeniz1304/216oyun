using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Content;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HouseEdge.Tests.WP8
{
    /// <summary>
    /// VEN-V-01 (FP-A Kalabalık sprite bağlama): VenueCrowdPlanner'ın üretebildiği
    /// tüm sprite anahtarları (misafir/balina, oturma pozu, arşetip, krupiye/
    /// barmen/sanatçı havuzları, garson/güvenlik varyantları) gerçek sprite'a
    /// çözülür: Art/Generated'da vardır, build/Play bağlayıcısı (SceneBuilder ile
    /// aynı mantık) hepsini denetleyiciye yazar, Venue.unity dizileri de hepsini
    /// içerir. Bağlı olmayan poz anahtarı yer tutucuya değil rol tabanına düşer.
    /// </summary>
    [TestFixture]
    public class VenueCrowdSpriteBindingTests
    {
        private const string ArtGeneratedFolder = "Assets/_Project/Art/Generated";
        private const string VenueScenePath = "Assets/_Project/Scenes/Venue.unity";
        private const string ControllerScriptPath = "Assets/_Project/Scripts/UI/Build/VenueCrowdController.cs";
        private const string BinderTypeName = "HouseEdge.Editor.VenueCrowdSpriteBinder";

        private static readonly StaffRoleKind[] CrowdStaffRoles =
        {
            StaffRoleKind.Dealer, StaffRoleKind.Bartender, StaffRoleKind.Waiter,
            StaffRoleKind.Security, StaffRoleKind.Artist
        };

        private GameObject _host;

        [TearDown]
        public void TearDown()
        {
            if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
            _host = null;
        }

        // ---------------------------------------------------------------- havuz

        /// <summary>Planlayıcının kamu API'siyle üretebildiği tüm kalabalık sprite anahtarları.</summary>
        private static SortedSet<string> PlannerPoolKeys()
        {
            var keys = new SortedSet<string>(StringComparer.Ordinal);
            keys.UnionWith(VenueCrowdPlanner.SeatedGuestSpriteKeys);
            keys.UnionWith(VenueCrowdPlanner.DealerCrowdSpriteKeys);
            keys.UnionWith(VenueCrowdPlanner.BartenderCrowdSpriteKeys);
            keys.UnionWith(VenueCrowdPlanner.ArtistCrowdSpriteKeys);
            keys.Add(VenueCrowdPlanner.WhaleGuestSpriteKey);
            foreach (CustomerArchetypeKind archetype in Enum.GetValues(typeof(CustomerArchetypeKind)))
            {
                keys.Add(VenueCrowdPlanner.SpriteKeyForArchetype(archetype));
            }
            // Ambient misafir havuzu özel; deterministik seçimle tamamı taranır.
            for (int night = 1; night <= 12; night++)
                for (int tier = 1; tier <= 3; tier++)
                    for (int index = 0; index < 60; index++)
                        keys.Add(VenueCrowdPlanner.PickAmbientGuestSpriteKey(night, (VenueTier)tier, index));
            // Gece personeli (Dealer/Bartender/Waiter) + ambient roller (Bartender/Waiter/Artist/Security).
            for (int r = 0; r < CrowdStaffRoles.Length; r++)
            {
                StaffRoleKind role = CrowdStaffRoles[r];
                for (int variant = 1; variant <= VenueCrowdPlanner.StaffVariantCount(role); variant++)
                    for (int seed = 0; seed < 80; seed++)
                        keys.Add(VenueCrowdPlanner.PickCrowdStaffSpriteKey("staff_" + seed, role, variant));
            }
            return keys;
        }

        private static void AssertNoMissing(List<string> missing, string context)
        {
            Assert.IsEmpty(missing, context + " — eksik " + missing.Count + " anahtar: " + string.Join(", ", missing));
        }

        [Test]
        public void PlannerPool_CoversAllPoseFamilies()
        {
            SortedSet<string> keys = PlannerPoolKeys();
            CollectionAssert.IsSubsetOf(new[]
            {
                "chr_guest_p11_stand_chips_01", "chr_guest_p11_react_win_01", "chr_guest_p11_react_lose_01",
                "chr_guest_p12_lean_01", "chr_guest_p12_cheer_01", "chr_guest_p12_sad_01",
                "chr_staff_p11_bartender_stand_01", "chr_staff_p11_dealer_stand_01",
                "chr_staff_p12_dealer_idle_01", "chr_staff_p11_performer_stand_01",
                "chr_staff_waiter_02", "chr_staff_security_02", VenueCrowdPlanner.WhaleGuestSpriteKey
            }, keys.ToList());
        }

        [Test]
        public void EveryPlannerPoolKey_HasSpriteInArtGenerated()
        {
            var missing = new List<string>();
            foreach (string key in PlannerPoolKeys())
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtGeneratedFolder + "/" + key + ".png");
                if (sprite == null || !string.Equals(sprite.name, key, StringComparison.OrdinalIgnoreCase))
                {
                    missing.Add(key);
                }
            }
            AssertNoMissing(missing, "Art/Generated sprite'ı");
        }

        // ---------------------------------------------------------------- build/Play bağlayıcısı

        [Test]
        public void BuildAndPlayBinder_FillsController_EveryPoolKeyResolvesToItsOwnSprite()
        {
            // Test derlemesi HouseEdge.Editor'e bağlı değil. Gerçek sahne işleme girişini bul.
            Type binderType = TypeCache.GetTypesDerivedFrom<AssetPostprocessor>()
                .FirstOrDefault(t => t.FullName == BinderTypeName);
            Assert.IsNotNull(binderType, BinderTypeName + " (AssetPostprocessor) bulunamadı.");
            MethodInfo processScene = binderType.GetMethod("OnProcessScene",
                new[] { typeof(Scene), typeof(SceneImportContext) });
            Assert.IsNotNull(processScene, BinderTypeName + ".OnProcessScene bulunamadı.");

            // Açık sahnelerdeki denetleyicilere dokunmadan eski ve dolu bir önbellek kur.
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                VenueCrowdController controller = NewController();
                SceneManager.MoveGameObjectToScene(_host, preview);
                const string pose = "chr_staff_p12_dealer_deal_01";
                Sprite dealer = AssetDatabase.LoadAssetAtPath<Sprite>(ArtGeneratedFolder + "/chr_staff_dealer_01.png");
                Assert.IsNotNull(dealer);
                SetSprites(controller, "staffSprites", new List<Sprite> { dealer });
                Assert.AreSame(dealer, controller.ResolveCrowdSprite(pose));

                processScene.Invoke(Activator.CreateInstance(binderType),
                    new object[] { preview, default(SceneImportContext) });
                Assert.AreEqual(pose, controller.ResolveCrowdSprite(pose)?.name, "Eski yedek önbellekte kaldı.");

                var missing = new List<string>();
                foreach (string key in PlannerPoolKeys())
                {
                    Sprite sprite = controller.ResolveCrowdSprite(key);
                    if (sprite == null || !string.Equals(sprite.name, key, StringComparison.OrdinalIgnoreCase))
                    {
                        missing.Add(key + (sprite == null ? "" : " (" + sprite.name + ")"));
                    }
                }
                AssertNoMissing(missing, "Bağlayıcı sonrası tam eşleşme");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        // ---------------------------------------------------------------- Venue.unity

        private const string RefreshHint = "('House Edge/Build/Refresh Venue Crowd Sprites' ile yenileyin)";

        [Test]
        public void VenueScene_CrowdArrays_BindEveryPlannerPoolKey()
        {
            Dictionary<string, List<string>> arrays = ReadVenueSceneCrowdArrays();
            var bound = new HashSet<string>(arrays["customerSprites"], StringComparer.OrdinalIgnoreCase);
            bound.UnionWith(arrays["staffSprites"]);

            var missing = new List<string>();
            foreach (string key in PlannerPoolKeys())
            {
                if (!bound.Contains(key)) missing.Add(key);
            }
            AssertNoMissing(missing, "Venue.unity kalabalık dizileri " + RefreshHint);
        }

        /// <summary>
        /// TECH1-02: diskteki Venue.unity dizileri, SceneBuilder'ın Art/Generated'dan
        /// yazacağı kümeyle birebir aynıdır (müşteri = chr_customer_ + chr_guest_,
        /// personel = chr_staff_). Art eklenip sahne yenilenmezse burada kalır.
        /// </summary>
        [Test]
        public void VenueScene_CrowdArrays_MatchArtGeneratedCrowdSprites()
        {
            Dictionary<string, List<string>> arrays = ReadVenueSceneCrowdArrays();
            AssertSameSet(ArtGeneratedSpriteNames("chr_customer_", "chr_guest_"), arrays["customerSprites"], "customerSprites");
            AssertSameSet(ArtGeneratedSpriteNames("chr_staff_"), arrays["staffSprites"], "staffSprites");
        }

        private static void AssertSameSet(List<string> expected, List<string> actual, string property)
        {
            var actualSet = new HashSet<string>(actual, StringComparer.OrdinalIgnoreCase);
            var expectedSet = new HashSet<string>(expected, StringComparer.OrdinalIgnoreCase);
            List<string> missing = expected.Where(n => !actualSet.Contains(n)).ToList();
            List<string> extra = actual.Where(n => !expectedSet.Contains(n)).ToList();
            Assert.IsTrue(missing.Count == 0 && extra.Count == 0 && expected.Count == actual.Count,
                "Venue.unity " + property + " " + actual.Count + " öğe, Art/Generated " + expected.Count
                + " sprite. Eksik: " + string.Join(", ", missing) + " · fazla/yinelenen: " + string.Join(", ", extra)
                + " " + RefreshHint);
        }

        private static List<string> ArtGeneratedSpriteNames(params string[] prefixes)
        {
            var names = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { ArtGeneratedFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileName(path);
                if (!prefixes.Any(p => file.StartsWith(p, StringComparison.OrdinalIgnoreCase))) continue;
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null && prefixes.Any(p => sprite.name.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
                {
                    names.Add(sprite.name);
                }
            }
            return names;
        }

        /// <summary>Diskteki Venue.unity YAML'ından tek VenueCrowdController'ın sprite dizileri (sprite adları).</summary>
        private static Dictionary<string, List<string>> ReadVenueSceneCrowdArrays()
        {
            string scriptGuid = AssetDatabase.AssetPathToGUID(ControllerScriptPath);
            Assert.IsFalse(string.IsNullOrEmpty(scriptGuid), "VenueCrowdController.cs GUID'i yok.");
            string[] lines = File.ReadAllLines(VenueScenePath);

            var arrays = new Dictionary<string, List<string>>
            {
                { "customerSprites", new List<string>() },
                { "staffSprites", new List<string>() }
            };
            int controllerBlocks = 0;
            var guidPattern = new Regex("guid: ([0-9a-f]{32})");
            for (int i = 0; i < lines.Length; i++)
            {
                if (!lines[i].StartsWith("--- !u!114 ", StringComparison.Ordinal)) continue;
                int end = i + 1;
                while (end < lines.Length && !lines[end].StartsWith("--- ", StringComparison.Ordinal)) end++;
                bool isController = false;
                for (int j = i + 1; j < end; j++)
                {
                    if (lines[j].StartsWith("  m_Script:", StringComparison.Ordinal) && lines[j].Contains(scriptGuid))
                    {
                        isController = true;
                        break;
                    }
                }
                if (!isController) continue;
                controllerBlocks++;
                List<string> current = null;
                for (int j = i + 1; j < end; j++)
                {
                    string line = lines[j];
                    if (line == "  customerSprites:" || line == "  staffSprites:")
                    {
                        current = arrays[line.Trim().TrimEnd(':')];
                        continue;
                    }
                    if (current == null) continue;
                    if (!line.StartsWith("  - ", StringComparison.Ordinal))
                    {
                        current = null;
                        continue;
                    }
                    Match match = guidPattern.Match(line);
                    if (!match.Success) continue;
                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(match.Groups[1].Value));
                    current.Add(sprite != null ? sprite.name : "<eksik:" + match.Groups[1].Value + ">");
                }
            }
            Assert.AreEqual(1, controllerBlocks, "Venue.unity'de tek VenueCrowdController beklenir.");
            return arrays;
        }

        // ---------------------------------------------------------------- yedek zinciri

        [Test]
        public void RoleBaseSpriteKey_MapsPoseKeysToRoleBase_SeatedAndLegacyStayNull()
        {
            Assert.AreEqual("chr_staff_dealer_01", VenueCrowdController.RoleBaseSpriteKey("chr_staff_p12_dealer_idle_01"));
            Assert.AreEqual("chr_staff_dealer_01", VenueCrowdController.RoleBaseSpriteKey("chr_staff_p11_dealer_stand_01"));
            Assert.AreEqual("chr_staff_bartender_01", VenueCrowdController.RoleBaseSpriteKey("chr_staff_p11_bartender_stand_01"));
            Assert.AreEqual("chr_staff_performer_01", VenueCrowdController.RoleBaseSpriteKey("CHR_STAFF_P11_PERFORMER_STAND_01"));
            Assert.AreEqual(VenueCrowdPlanner.SpriteKeyForArchetype(CustomerArchetypeKind.LocalRegular),
                VenueCrowdController.RoleBaseSpriteKey("chr_guest_p12_lean_01"));
            Assert.IsNull(VenueCrowdController.RoleBaseSpriteKey("chr_guest_p11_seated_lady_01"), "oturma pozu yürüyüş sprite'ına kalır");
            Assert.IsNull(VenueCrowdController.RoleBaseSpriteKey("chr_customer_gambler_sit_01"));
            Assert.IsNull(VenueCrowdController.RoleBaseSpriteKey("chr_staff_performer_01"), "taban anahtar poz değildir");
            Assert.IsNull(VenueCrowdController.RoleBaseSpriteKey("chr_staff_dealer_02"));
            Assert.IsNull(VenueCrowdController.RoleBaseSpriteKey(null));
            Assert.IsNull(VenueCrowdController.RoleBaseSpriteKey(""));
        }

        [Test]
        public void StaleSceneWithOnlyLegacySprites_NoStandingPoolKeyFallsToPlaceholder()
        {
            // Eski (3d807d1 öncesi) sahne: yalnız chr_customer_* yürüyüş ve chr_staff_<rol>_0N sprite'ları.
            var customers = new List<Sprite>();
            var staff = new List<Sprite>();
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { ArtGeneratedFolder }))
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
                if (sprite == null) continue;
                string name = sprite.name.ToLowerInvariant();
                if (name.StartsWith("chr_customer_") && !name.Contains("_sit_")) customers.Add(sprite);
                else if (name.StartsWith("chr_staff_") && !name.StartsWith("chr_staff_p1")) staff.Add(sprite);
            }
            VenueCrowdController controller = NewController();
            SetSprites(controller, "customerSprites", customers);
            SetSprites(controller, "staffSprites", staff);

            var placeholder = new List<string>();
            var seatedKeys = new HashSet<string>(VenueCrowdPlanner.SeatedGuestSpriteKeys);
            foreach (string key in PlannerPoolKeys())
            {
                if (seatedKeys.Contains(key)) continue; // oturma pozu yoksa CustomerView yürüyüş sprite'ını korur
                if (controller.ResolveCrowdSprite(key) == null) placeholder.Add(key);
            }
            AssertNoMissing(placeholder, "Rol tabanı yedeği");
            Assert.AreEqual("chr_staff_dealer_01", controller.ResolveCrowdSprite("chr_staff_p12_dealer_deal_01").name);
            Assert.AreEqual("chr_staff_bartender_01", controller.ResolveCrowdSprite("chr_staff_p11_bartender_stand_01").name);
            Assert.AreEqual("chr_customer_shopkeeper_01", controller.ResolveCrowdSprite("chr_guest_p11_react_win_01").name);
            Assert.IsNull(controller.ResolveCrowdSprite("chr_guest_p12_seated_01"));
        }

        // ---------------------------------------------------------------- yardımcılar

        private VenueCrowdController NewController()
        {
            _host = new GameObject("VenueCrowdSpriteBindingTests_Host");
            _host.hideFlags = HideFlags.HideAndDontSave;
            return _host.AddComponent<VenueCrowdController>();
        }

        private static void SetSprites(VenueCrowdController controller, string property, List<Sprite> sprites)
        {
            var serialized = new SerializedObject(controller);
            SerializedProperty array = serialized.FindProperty(property);
            Assert.IsNotNull(array, property + " alanı yok.");
            array.arraySize = sprites.Count;
            for (int i = 0; i < sprites.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
