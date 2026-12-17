using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// INT-STREET: P11B harita pinleri + sokak tabela/propları, P10 sokak
    /// köşeleri ve P12 Shell kupa altı varlıklarının hedef boyut/oran,
    /// meta bütünlüğü ve kod bağlantılarını doğrular (saf dosya + kural testi).
    /// </summary>
    public class IntStreetArtIntegrationTests
    {
        private static string SourceFilePath([CallerFilePath] string path = "")
        {
            return path;
        }

        private static string ResolveRepoRoot()
        {
            try
            {
                return EventsTestHelpers.FindRepoRoot();
            }
            catch (DirectoryNotFoundException)
            {
                // Net8 harness'ta ortam değişkeni yoksa derleme zamanı kaynak yolundan kökü bul.
            }
            DirectoryInfo dir = new DirectoryInfo(Path.GetDirectoryName(SourceFilePath()));
            for (int depth = 0; depth < 12 && dir != null; depth++)
            {
                if (File.Exists(Path.Combine(dir.FullName, "content", "events", "instant_events.json")))
                    return dir.FullName;
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException("House Edge repo kökü bulunamadı.");
        }

        private static string GeneratedDir
        {
            get { return Path.Combine(ResolveRepoRoot(), "Assets", "_Project", "Art", "Generated"); }
        }

        private struct PngInfo
        {
            public int Width;
            public int Height;
            public int ColorType;
        }

        private static PngInfo ReadPng(string path)
        {
            Assert.IsTrue(File.Exists(path), "PNG yok: " + path);
            var info = new FileInfo(path);
            Assert.Greater(info.Length, 512, "PNG çok küçük: " + path);
            byte[] header = new byte[26];
            using (FileStream fs = File.OpenRead(path))
            {
                Assert.GreaterOrEqual(fs.Read(header, 0, header.Length), 26, "PNG başlığı eksik: " + path);
            }
            return new PngInfo
            {
                Width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19],
                Height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23],
                ColorType = header[25]
            };
        }

        private static void AssertAsset(string name, int width, int height, bool transparent)
        {
            string png = Path.Combine(GeneratedDir, name + ".png");
            PngInfo info = ReadPng(png);
            Assert.AreEqual(width, info.Width, name + " genişlik");
            Assert.AreEqual(height, info.Height, name + " yükseklik");
            Assert.AreEqual(transparent ? 6 : 2, info.ColorType,
                name + (transparent ? " RGBA şeffaf olmalı" : " RGB opak olmalı"));
            Assert.IsTrue(File.Exists(png + ".meta"), name + ".meta yok");
            string meta = File.ReadAllText(png + ".meta");
            StringAssert.Contains("width: " + width, meta, name + " meta genişlik");
            StringAssert.Contains("height: " + height, meta, name + " meta yükseklik");
            StringAssert.Contains(name + "_0", meta, name + " meta sprite adı");
        }

        [Test]
        public void P11B_PinsAndSheets_AreAtTargetSizeWithMeta()
        {
            string[] pins =
            {
                "map_pin_iso_you_a", "map_pin_iso_rival_a", "map_pin_iso_venue_a",
                "map_pin_iso_event_a", "map_pin_iso_milestone_a"
            };
            for (int i = 0; i < pins.Length; i++) AssertAsset(pins[i], 128, 128, true);

            string[] sheets = { "itm_street_signs_sheet_a", "art_street_props_sheet_a", "art_street_props_sheet_b" };
            for (int i = 0; i < sheets.Length; i++) AssertAsset(sheets[i], 1536, 1024, true);

            string[] cells =
            {
                "itm_street_sign_liquor_a", "itm_street_sign_pawn_a", "itm_street_sign_diner_a",
                "itm_street_sign_motel_a", "itm_street_sign_harbor_coffee_a", "itm_street_sign_bar_a",
                "itm_street_prop_trashcan_a", "itm_street_prop_newsbox_a", "itm_street_prop_hydrant_a",
                "itm_street_prop_bench_a", "itm_street_prop_payphone_a", "itm_street_prop_meter_a",
                "itm_street_prop_poster_a", "itm_street_prop_roof_sign_a", "itm_street_prop_puddle_a",
                "itm_street_prop_boxes_a", "itm_street_prop_crate_a", "itm_street_prop_paper_decal_a"
            };
            for (int i = 0; i < cells.Length; i++) AssertAsset(cells[i], 512, 512, true);
        }

        [Test]
        public void P10_CornerScenes_AreFullHdOpaqueBackdrops()
        {
            string[] corners =
            {
                "bgd_street_corner_highcard_lamp", "bgd_street_corner_hilo_case",
                "bgd_street_corner_shell_box", "bgd_street_corner_barbut_wall"
            };
            for (int i = 0; i < corners.Length; i++) AssertAsset(corners[i], 1920, 1080, false);
        }

        [Test]
        public void P12_ShellArt_HasTargetSizesAndIsWiredToKinds()
        {
            AssertAsset("ui_shell_pearl_a", 256, 256, true);
            AssertAsset("ui_shell_cup_empty_a", 512, 512, true);
            AssertAsset("ui_shell_cup_fx_sheet_a", 1536, 1024, true);
            for (int i = 0; i < StreetMiniTableView.ShellRevealFxFrameCount; i++)
                AssertAsset("ui_shell_cup_fx_0" + (i + 1) + "_a", 512, 512, true);

            Assert.AreEqual("bgd_street_corner_hilo_case", StreetMiniTableView.CornerBackdropKey(GameKind.HiLo));
            Assert.AreEqual("bgd_street_corner_barbut_wall", StreetMiniTableView.CornerBackdropKey(GameKind.StreetCraps));
            Assert.AreEqual("bgd_street_corner_shell_box", StreetMiniTableView.CornerBackdropKey(GameKind.ShellGame));
            Assert.AreEqual("bgd_street_corner_highcard_lamp", StreetMiniTableView.CornerBackdropKey(GameKind.HighCard));

            // Kazanç: kaldırma/eğilme/havada parıltı (1-2-3) — son kare 3 (dizin 2) tutulur.
            Assert.AreEqual(3, StreetMiniTableView.ShellRevealFxStepCount(true));
            Assert.AreEqual(0, StreetMiniTableView.ShellRevealFxFrameAt(true, 0));
            Assert.AreEqual(1, StreetMiniTableView.ShellRevealFxFrameAt(true, 1));
            Assert.AreEqual(2, StreetMiniTableView.ShellRevealFxFrameAt(true, 2));
            Assert.AreEqual(StreetMiniTableView.ShellRevealFxWinHoldFrame,
                StreetMiniTableView.ShellRevealFxFrameAt(true, StreetMiniTableView.ShellRevealFxStepCount(true) - 1));
            // Kayıp: kaldırma/devirme/çatlama/patlama (1-4-5-6), ardından boş kupa sprite'ı.
            Assert.AreEqual(4, StreetMiniTableView.ShellRevealFxStepCount(false));
            Assert.AreEqual(0, StreetMiniTableView.ShellRevealFxFrameAt(false, 0));
            Assert.AreEqual(3, StreetMiniTableView.ShellRevealFxFrameAt(false, 1));
            Assert.AreEqual(4, StreetMiniTableView.ShellRevealFxFrameAt(false, 2));
            Assert.AreEqual(5, StreetMiniTableView.ShellRevealFxFrameAt(false, 3));
            Assert.Less(StreetMiniTableView.ShellRevealFxFrameSeconds, 0.2f);
        }

        [Test]
        public void CityMap_IsoPinRoles_FollowPinKindsWithLegacyFallback()
        {
            Assert.IsNull(CityMapPanel.IsoPinRoleFor(null));
            Assert.AreEqual("you", CityMapPanel.IsoPinRoleFor(new CityMapPin { Kind = CityMapPinKind.Owned }));
            Assert.AreEqual("rival", CityMapPanel.IsoPinRoleFor(new CityMapPin { Kind = CityMapPinKind.Rival }));
            Assert.AreEqual("venue", CityMapPanel.IsoPinRoleFor(new CityMapPin { Kind = CityMapPinKind.ForSale }));
            Assert.AreEqual("event", CityMapPanel.IsoPinRoleFor(new CityMapPin { Kind = CityMapPinKind.LockedTier }));
        }

        [Test]
        public void StreetDecor_FitsScreen_AvoidsHudSpotsAndNecmi()
        {
            var avoid = new List<KeyValuePair<string, Rect>>
            {
                new KeyValuePair<string, Rect>("HUD.Licensed", HudLayout.LicensedBadgeRect()),
                new KeyValuePair<string, Rect>("HUD.Capsule", HudLayout.CapsuleGroupRect()),
                new KeyValuePair<string, Rect>("HUD.CityRank", HudLayout.CityRankBadgeRect()),
                new KeyValuePair<string, Rect>("HUD.Objectives", HudLayout.ObjectivesCardRect()),
                new KeyValuePair<string, Rect>("HUD.Toolbar", HudLayout.ToolbarRect()),
                new KeyValuePair<string, Rect>("HUD.Speed", HudLayout.SpeedBarRect()),
                new KeyValuePair<string, Rect>("HUD.Paused", HudLayout.PausedBadgeTopLeftRect()),
                new KeyValuePair<string, Rect>("Street.Hint", StreetLayout.HintRect),
                new KeyValuePair<string, Rect>("Street.NightPanel", StreetLayout.NightPanelRect),
                new KeyValuePair<string, Rect>("Street.Bubble", StreetLayout.BubbleRect),
                new KeyValuePair<string, Rect>("Necmi.Label", StreetLayout.NecmiLabelRect),
                new KeyValuePair<string, Rect>("Necmi.Npc", StreetLayout.NecmiNpcVisibleRect),
            };
            GameKind[] kinds = { GameKind.HiLo, GameKind.StreetCraps, GameKind.ShellGame, GameKind.HighCard };
            for (int i = 0; i < kinds.Length; i++)
            {
                StreetSpotLayout spot = StreetLayout.For(kinds[i]);
                avoid.Add(new KeyValuePair<string, Rect>(kinds[i] + ".Prop", spot.PropVisibleRect));
                avoid.Add(new KeyValuePair<string, Rect>(kinds[i] + ".Npc", spot.NpcVisibleRect));
                avoid.Add(new KeyValuePair<string, Rect>(kinds[i] + ".Label", spot.LabelRect));
            }

            StreetDecorEntry[] entries = StreetDecorLayout.Entries;
            Assert.AreEqual(18, entries.Length, "6 tabela + 12 prop/decal");
            var seen = new HashSet<string>();
            for (int i = 0; i < entries.Length; i++)
            {
                StreetDecorEntry e = entries[i];
                Assert.IsTrue(seen.Add(e.SpriteKey), "dekor anahtarı tekil: " + e.SpriteKey);
                Assert.IsTrue(e.Rect.xMin >= 0f && e.Rect.yMin >= 0f
                    && e.Rect.xMax <= 1920f && e.Rect.yMax <= 1080f, e.SpriteKey + " ekran dışında");
                Assert.Greater(e.Rect.width, 0f);
                Assert.Greater(e.Rect.height, 0f);
                Assert.That(e.Tint.a, Is.InRange(0.85f, 1f), e.SpriteKey + " gece tonu opak kalmalı");
                for (int j = 0; j < avoid.Count; j++)
                {
                    Assert.IsFalse(Overlaps(e.Rect, avoid[j].Value),
                        e.SpriteKey + " şu alanı örtüyor: " + avoid[j].Key);
                }
                string png = Path.Combine(GeneratedDir, e.SpriteKey + ".png");
                Assert.IsTrue(File.Exists(png), "dekor sprite yok: " + e.SpriteKey);
                Assert.IsTrue(File.Exists(png + ".meta"), "dekor meta yok: " + e.SpriteKey);
            }
        }

        private static bool Overlaps(Rect a, Rect b)
        {
            const float eps = 0.01f;
            return a.xMin < b.xMax - eps && a.xMax > b.xMin + eps
                && a.yMin < b.yMax - eps && a.yMax > b.yMin + eps;
        }
    }
}
