using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// M01-QA-02 koruma testi: D-29 (sokak sahnesi + oyuncu mini oyunlari + hile/refleks
    /// yardimi kaldirildi) sonrasi uretilmis prefab/sahne/ScriptableObject asset'lerinde
    /// kaldirilan tanimlayicilarin KALMADIGINI dogrular. Ajanlar Unity calistiramadigi icin
    /// Rebuild All Scenes / Generate All ciktisi kaynak koddan geri kalabilir; bu test
    /// bayat asset'i commit asamasinda yakalar.
    ///
    /// Yalniz metin (YAML) dosyalari taranir; Unity API'si gerektirmez (UnityEditor yok),
    /// bu yuzden Unity disi harness'ta da kosar. Repo koku: HOUSE_EDGE_REPO_ROOT ya da
    /// calisma dizini (Unity'de proje koku).
    /// </summary>
    [TestFixture]
    public class StaleGeneratedAssetGuardTests
    {
        private static readonly string[] ScanFolders =
        {
            "Assets/_Project/Prefabs",
            "Assets/_Project/Scenes",
            "Assets/_Project/ScriptableObjects",
        };

        private static readonly string[] ScanExtensions = { ".prefab", ".unity", ".asset" };

        /// <summary>
        /// (regex, gerekce). Liste bilincli olarak dar tutulur; mesru kalan adlar
        /// (street_craps_table mekan barbutu, StreetSmarts ozniteligi/StreetSmartsDelta,
        /// "Street Hustler" koken, STREET NICKNAME etiketi, streetRainClip/streetSmarts
        /// alanlari) hicbir kalip tarafindan eslesmemelidir.
        /// </summary>
        private static readonly string[][] ForbiddenPatterns =
        {
            // HUD "Tables" mini oyun dugmesi ve oyuncu mini oyun paneli.
            new[] { @"MiniGameButton", "HUD mini oyun dugmesi kaldirildi (M01-2)" },
            new[] { @"MiniGameHostPanel", "oyuncu mini oyun paneli prefab'i silindi" },
            new[] { @"MiniGamePlayerHost", "MiniGamePlayerHost bileseni silindi" },
            // Sokak sahnesi ve paneli.
            new[] { @"StreetPlayPanel", "sokak oyun paneli prefab'i silindi" },
            new[] { @"Street\.unity", "Street sahnesi silindi (sahne listesi/yol referansi)" },
            new[] { @"StreetNight", "StreetNightController/StreetNightPanel silindi" },
            new[] { @"StreetScene", "StreetSceneController silindi" },
            new[] { @"StreetSpot", "StreetSpotView silindi" },
            new[] { @"StreetMiniTable", "StreetMiniTableView silindi" },
            new[] { @"StreetTimingBar", "StreetTimingBarView silindi" },
            // Venue.unity icindeki GameManager/UiButtonSound alani.
            new[] { @"streetController", "streetController alani silindi; Venue.unity'de kalirsa bayat" },
            // Hile becerisi (CheatSkill, HasCheatSkillDelta, CheatSkillDelta ...).
            new[] { @"CheatSkill", "CheatSkill stati ve olay etkisi alanlari kaldirildi (D-29)" },
            // Refleks/hile yardimi ve klavye refleks gorunumu.
            new[] { @"ReflexKeyboard", "ReflexKeyboardView silindi (refleks mini oyunu yok)" },
            // Sokak oyunlari/kilometre taslari (SO adlari).
            new[] { @"high_card", "high_card sokak oyunu SO'su silindi" },
            new[] { @"shell_game", "shell_game sokak oyunu SO'su silindi" },
            new[] { @"street_craps(?!_table)", "sokak barbutu SO'su silindi; mekan barbutu street_craps_table MESRU kalir" },
            new[] { @"cash_500_street", "$500 sokak kilometre tasi silindi" },
            new[] { @"street_cheats_3", "sokak hile kilometre tasi silindi" },
            // Oyuncuya gorunen eski metinler (CharacterCreationPanel).
            new[] { @"raises your street bet limit", "Cool aciklamasi: sokak bahis limiti metni kaldirildi" },
            new[] { @"hot corners", "Street Smarts aciklamasi: 'hot corners' sokak metni kaldirildi" },
            // Kumarla ilgili perk (PT19-01): mini oyun bahis limiti artik yok.
            new[] { @"perk_daredevil", "perk_daredevil kaldirildi (ContentCatalog/Perks asset'i bayat)" },
        };

        /// <summary>
        /// Silinen script/sahne/prefab/SO asset'lerinin GUID'leri (D-29 oncesi .meta dosyalarindan).
        /// Bir prefab/sahne/SO bu GUID'lerden birine referans veriyorsa bozuk (Missing) referanstir.
        /// </summary>
        private static readonly string[] DeletedGuids =
        {
            "35bd93946b4ce564ab28f93768629a00", // MiniGameHostPanel.prefab
            "f1d51b21853c6b248bd470fcf0217a7a", // StreetPlayPanel.prefab
            "969d845ca3f5df940b89523985cdcb93", // Street.unity
            "9a6415171b1a6224dbea42740e7f48ab", // high_card.asset
            "298283133b8633543afb797a9429c0d8", // shell_game.asset
            "b9ccd13921c336e4ba1143a5e1ee629c", // street_craps.asset
            "1bfdd37a300b9154cbb7b92ee0cc7720", // cash_500_street.asset
            "12914734487978049b63f854c6c1d5c2", // street_cheats_3.asset
            "25fc0be50f170ab6c3e7bf787ba3e52e", // SceneBuilder.MiniGames.cs
            "d9590f6d9fc1ba238ae9944349f00dcc", // SceneBuilder.Street.cs
            "d8949b8da0435594dad4b3e9e986f987", // StreetNightController.cs
            "a31b2cdb0b264edeb6c99bfe994bc481", // MiniGameVisualPlanner.cs
            "382c73ec88abfab41ace3e005c4455c5", // ReflexChallengeSession.cs
            "f55451c327e895f4e8bb9f125bed6172", // HighCardSession.cs
            "72612b62aff71cb45992f9ae37cd7809", // ShellGameSession.cs
            "64c82e73028a454ba6d4f24e6be10d22", // StreetCheatEffects.cs
            "8024abf1e3c537f46b815fd2c83e6b67", // StreetCrapsSession.cs
            "739856167fb7b534a91759cfa60153b3", // StreetGameOddsModels.cs
            "9c81d5be22c52fa4d89eb22bfdbdb8ec", // StreetHiLoSession.cs
            "253db3db999715d4d973d1c209030c47", // StreetMiniGameFactory.cs
            "28e44536aa82c334382269efa66e10c9", // BlackjackView.cs
            "e3f61eb487b79fa4a9877cb8b9172866", // CrapsTableView.cs
            "f60a3c35fbef495448f5eb3fb32570b3", // CrashView.cs
            "71d1b38bd1b63ad4b99cf661d04048b5", // HiLoView.cs
            "29351055f93f3334f83917900291484d", // MinesView.cs
            "d9c92529d18bf684da1d6832a5dfd6ea", // RouletteView.cs
            "c3e9e5c9ab70b264c8c9f9a4af15d208", // SlotView.cs
            "aaca231ebdfe7da47961036f76329c05", // VideoPokerView.cs
            "c6252ccf4a174a94da1249f7edd1ae16", // WheelView.cs
            "76cd54cb49c346ceb6d61a4dc8057348", // StreetBetChips.cs
            "2244312a3df4adf4bb31954f4771e79a", // StreetCheatTiming.cs
            "82920f2c18277a54292d07d8627479f5", // StreetGameRules.cs
            "8aae1ae89ddb9644684cd4d25c654eb6", // StreetNightCalculator.cs
            "4e67c066c5c1df042a733bfe095abe8c", // StreetNightFlow.cs
            "abf041970f5947b2abdfdef4b5921222", // StreetSequenceDisplay.cs
            "7a87de7b921941b0bb153496b3e3326c", // StreetTimingBarModel.cs
            "da375a1469fb84a44a2347ae146d3d55", // MiniGamePlayerHost.cs
            "40825ab3e52fa64449cffa1843579f0f", // IKeyboardReflexInputSource.cs
            "38cd422bb1d952e4cb741bfb6d9d2ce6", // KeyboardReflexInputAdapter.cs
            "f6e01aba86d3f6042bbd37ab9ddabb24", // ReflexKeyboardView.cs
            "a2720087834ad3b4dbd4793e3a0c6c69", // StreetNightPanel.cs
            "3379c8c86c464370bc20d4cc1d9a4738", // VisualMiniGameViews.cs
            "79668929a031c0f44b571973a9834dbf", // MiniTableTheme.cs
            "7a1e5c9d2b4f46a8b3d0e6f1c8a97b52", // StreetDecorLayout.cs
            "b02f1938efc2408394c50fbe24ccfbb5", // StreetMiniTableView.cs
            "e7dc2f7b19e2f754a921e4744c869813", // StreetPlayPanel.cs
            "256ad5cd9f6249449de02a1608c07e96", // StreetSceneController.cs
            "5c7c4f1380f94d6d901fdceb656a7127", // StreetSpotView.cs
            "2d41d11c39e1474388df3393db2735a7", // StreetTimingBarView.cs
            "f2adb4b8b07fd644ead2dcc5492219fe", // perk_daredevil.asset
        };

        private static string RepoRoot()
        {
            string root = Environment.GetEnvironmentVariable("HOUSE_EDGE_REPO_ROOT");
            return string.IsNullOrEmpty(root) ? "." : root;
        }

        private static List<string> CollectFiles()
        {
            string root = RepoRoot();
            var files = new List<string>();
            for (int i = 0; i < ScanFolders.Length; i++)
            {
                string dir = Path.Combine(root, ScanFolders[i]);
                if (!Directory.Exists(dir))
                {
                    Assert.Ignore("Asset klasoru bulunamadi (repo koku yok): " + dir);
                }

                string[] all = Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
                for (int f = 0; f < all.Length; f++)
                {
                    string ext = Path.GetExtension(all[f]).ToLowerInvariant();
                    if (Array.IndexOf(ScanExtensions, ext) >= 0) files.Add(all[f]);
                }
            }

            Assert.Greater(files.Count, 50, "taranacak prefab/sahne/SO dosyasi bulunmali");
            return files;
        }

        [Test]
        public void GeneratedAssets_DoNotContainRemovedStreetOrMiniGameIdentifiers()
        {
            var regexes = new Regex[ForbiddenPatterns.Length];
            for (int i = 0; i < regexes.Length; i++) regexes[i] = new Regex(ForbiddenPatterns[i][0]);

            var hits = new List<string>();
            foreach (string file in CollectFiles())
            {
                string text = File.ReadAllText(file);
                for (int i = 0; i < regexes.Length; i++)
                {
                    Match m = regexes[i].Match(text);
                    if (!m.Success) continue;
                    int line = 1;
                    for (int c = 0; c < m.Index; c++) if (text[c] == '\n') line++;
                    hits.Add(Path.GetFileName(file) + ":" + line + " '" + m.Value + "' -> " + ForbiddenPatterns[i][1]);
                }
            }

            Assert.AreEqual(0, hits.Count,
                "Bayat uretilmis asset: Generate All + Rebuild All Scenes calistirip ciktiyi commit'le (" +
                hits.Count + "):\n" + string.Join("\n", hits));
        }

        [Test]
        public void GeneratedAssets_DoNotReferenceDeletedScriptOrAssetGuids()
        {
            var hits = new List<string>();
            foreach (string file in CollectFiles())
            {
                string text = File.ReadAllText(file);
                for (int i = 0; i < DeletedGuids.Length; i++)
                {
                    if (text.IndexOf("guid: " + DeletedGuids[i], StringComparison.Ordinal) < 0) continue;
                    hits.Add(Path.GetFileName(file) + " -> silinen asset GUID " + DeletedGuids[i]);
                }
            }

            Assert.AreEqual(0, hits.Count,
                "Silinen script/asset GUID'ine referans kalmamali (" + hits.Count + "):\n" + string.Join("\n", hits));
        }

        [Test]
        public void DeletedGuidList_HasNoDuplicatesAndLooksLikeGuids()
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < DeletedGuids.Length; i++)
            {
                Assert.IsTrue(Regex.IsMatch(DeletedGuids[i], "^[0-9a-f]{32}$"), "GUID bicimi: " + DeletedGuids[i]);
                Assert.IsTrue(seen.Add(DeletedGuids[i]), "tekrar eden GUID: " + DeletedGuids[i]);
            }
        }

        [Test]
        public void ScenesAndBuildSettings_HaveNoStreetSceneOrPanels()
        {
            string root = RepoRoot();
            string scenes = Path.Combine(root, "Assets/_Project/Scenes");
            if (!Directory.Exists(scenes)) Assert.Ignore("Sahne klasoru yok (repo koku yok).");
            Assert.IsFalse(File.Exists(Path.Combine(scenes, "Street.unity")), "Street.unity silindi (D-29)");
            Assert.IsFalse(File.Exists(Path.Combine(root, "Assets/_Project/Prefabs/UI/StreetPlayPanel.prefab")),
                "StreetPlayPanel.prefab silindi (D-29)");
            Assert.IsFalse(File.Exists(Path.Combine(root, "Assets/_Project/Prefabs/UI/MiniGameHostPanel.prefab")),
                "MiniGameHostPanel.prefab silindi (D-29)");

            string buildSettings = Path.Combine(root, "ProjectSettings/EditorBuildSettings.asset");
            if (File.Exists(buildSettings))
            {
                StringAssert.DoesNotContain("Street.unity", File.ReadAllText(buildSettings),
                    "Build ayarlarinda Street sahnesi kalmamali");
            }
        }
    }
}
