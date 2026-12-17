using System;
using System.Collections.Generic;
using System.IO;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.WP9
{
    /// <summary>
    /// INT-MG: P10 kabuk + P11A mini oyun sanatı entegrasyonu. Normalize edilmiş
    /// hedef boyutlar, .meta dilim adları ve plancı anahtar eşlemeleri doğrulanır.
    /// </summary>
    [TestFixture]
    public class MiniGameArtIntegrationTests
    {
        private static string RepoRoot { get { return EventsTestHelpers.FindRepoRoot(); } }

        private static string GeneratedDir
        {
            get { return Path.Combine(RepoRoot, "Assets", "_Project", "Art", "Generated"); }
        }

        private static void ReadPngSize(string path, out int width, out int height)
        {
            byte[] data = File.ReadAllBytes(path);
            Assert.GreaterOrEqual(data.Length, 24, "PNG çok kısa: " + path);
            Assert.AreEqual(0x89, data[0]);
            Assert.AreEqual((byte)'P', data[1]);
            Assert.AreEqual((byte)'N', data[2]);
            Assert.AreEqual((byte)'G', data[3]);
            width = (data[16] << 24) | (data[17] << 16) | (data[18] << 8) | data[19];
            height = (data[20] << 24) | (data[21] << 16) | (data[22] << 8) | data[23];
        }

        private static void AssertAsset(string fileName, int width, int height, int spriteMode)
        {
            string path = Path.Combine(GeneratedDir, fileName);
            Assert.IsTrue(File.Exists(path), "Mini oyun sanatı yok: " + fileName);
            int w, h;
            ReadPngSize(path, out w, out h);
            Assert.AreEqual(width, w, fileName + " genişlik");
            Assert.AreEqual(height, h, fileName + " yükseklik");
            string metaPath = path + ".meta";
            Assert.IsTrue(File.Exists(metaPath), "Meta yok: " + fileName + ".meta");
            string meta = File.ReadAllText(metaPath);
            StringAssert.Contains("guid: ", meta, fileName + " guid");
            StringAssert.Contains("spriteMode: " + spriteMode, meta, fileName + " spriteMode");
            StringAssert.Contains("alphaIsTransparency: 1", meta, fileName + " alpha");
        }

        [Test]
        public void ShellAssets_P10AndP11A_AreNormalizedWithSpriteMetas()
        {
            AssertAsset("casino_shell_bg.png", 1920, 1080, 1);
            AssertAsset("mg_marquee_panel_frame.png", 1344, 756, 1);
            AssertAsset("mg_emblem_hilo.png", 512, 512, 1);
            AssertAsset("mg_emblem_roulette.png", 512, 512, 1);
            AssertAsset("mg_emblem_lucky_slots.png", 512, 512, 1);
            AssertAsset("mg_emblem_blackjack.png", 512, 512, 1);
            AssertAsset("mg_bg_hilo_table_a.png", 1920, 1080, 1);
            AssertAsset("mg_bg_roulette_scene_a.png", 1920, 1080, 1);
            AssertAsset("mg_bg_blackjack_table_a.png", 1920, 1080, 1);
            AssertAsset("mg_bg_barbut_corner_a.png", 1920, 1080, 1);
        }

        [Test]
        public void RouletteAndSlotAssets_AreNormalizedToTargetCanvas()
        {
            AssertAsset("mg_roulette_wheel_base_a.png", 1024, 1024, 1);
            AssertAsset("mg_roulette_ball_a.png", 256, 256, 1);
            AssertAsset("mg_roulette_pointer_a.png", 256, 256, 1);
            AssertAsset("mg_roulette_hub_a.png", 512, 512, 1);
            AssertAsset("mg_roulette_felt_table_a.png", 1240, 660, 1);
            AssertAsset("mg_card_court_sheet_a.png", 1024, 1024, 1);
            AssertAsset("mg_card_back_a.png", 512, 720, 1);
            AssertAsset("mg_slot_cabinet_body_a.png", 1200, 1300, 1);
            AssertAsset("mg_slot_symbols_sheet_a.png", 1344, 756, 2);
            AssertAsset("mg_barbut_dice_sheet_a.png", 1536, 1024, 2);
            AssertAsset("mg_barbut_table_tray_a.png", 1344, 756, 1);
            AssertAsset("mg_barbut_dice_tray_a.png", 440, 150, 1);
        }

        [Test]
        public void VfxAssets_AreNormalizedToTargetCanvas()
        {
            AssertAsset("mg_vfx_win_flash_a.png", 1024, 1024, 1);
            AssertAsset("mg_vfx_loss_flash_a.png", 1024, 1024, 1);
            AssertAsset("mg_vfx_confetti_gold_sheet_a.png", 1344, 756, 2);
            AssertAsset("mg_vfx_coin_burst_sheet_a.png", 1344, 756, 2);
            AssertAsset("mg_vfx_star_sparkle_sheet_a.png", 1344, 756, 2);
            AssertAsset("mg_vfx_chip_scatter_sheet_a.png", 1344, 756, 2);
        }

        [Test]
        public void PlannerKeys_MapToUniqueExistingAssets()
        {
            Assert.AreEqual("casino_shell_bg", MiniGameVisualPlanner.ShellBackgroundSpriteKey);
            Assert.AreEqual("mg_marquee_panel_frame", MiniGameVisualPlanner.MarqueePanelFrameSpriteKey);
            GameKind[] kinds = { GameKind.HiLo, GameKind.Roulette, GameKind.Slot, GameKind.Blackjack };
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < kinds.Length; i++)
            {
                Assert.AreEqual(i, MiniGameVisualPlanner.HostKindIndex(kinds[i]));
                string emblem = MiniGameVisualPlanner.EmblemSpriteKey(kinds[i]);
                Assert.IsTrue(seen.Add(emblem), "Amblem anahtarı tekil olmalı: " + emblem);
                Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, emblem + ".png")), "Amblem yok: " + emblem);
                string backdrop = MiniGameVisualPlanner.KindBackdropSpriteKey(kinds[i]);
                if (kinds[i] == GameKind.Slot)
                {
                    Assert.IsNull(backdrop, "Slot kendi arka planı yerine ortak kabuğu kullanır");
                }
                else
                {
                    Assert.IsFalse(string.IsNullOrEmpty(backdrop), kinds[i] + " arka planı tanımlı olmalı");
                    Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, backdrop + ".png")), "Arka plan yok: " + backdrop);
                }
            }
            Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, MiniGameVisualPlanner.ShellBackgroundSpriteKey + ".png")));
            Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, MiniGameVisualPlanner.MarqueePanelFrameSpriteKey + ".png")));
        }

        [Test]
        public void PlannerKeys_RouletteWheelArtDetectionAndVfxFrames()
        {
            Assert.IsTrue(MiniGameVisualPlanner.IsRouletteWheelArtSpriteName("mg_roulette_wheel_base_a"));
            Assert.IsTrue(MiniGameVisualPlanner.IsRouletteWheelArtSpriteName("mg_roulette_wheel_base_a_0"));
            Assert.IsFalse(MiniGameVisualPlanner.IsRouletteWheelArtSpriteName("ui_roulette_wheel_ai_a"));
            Assert.IsFalse(MiniGameVisualPlanner.IsRouletteWheelArtSpriteName(""));
            Assert.IsFalse(MiniGameVisualPlanner.IsRouletteWheelArtSpriteName(null));

            Assert.AreEqual(8, MiniGameVisualPlanner.VfxFrameCount);
            AssertFrameNames(MiniGameVisualPlanner.VfxConfettiFrameNames, "mg_vfx_confetti_gold_");
            AssertFrameNames(MiniGameVisualPlanner.VfxCoinBurstFrameNames, "mg_vfx_coin_burst_");
            AssertFrameNames(MiniGameVisualPlanner.VfxStarFrameNames, "mg_vfx_star_sparkle_");
            AssertFrameNames(MiniGameVisualPlanner.VfxChipFrameNames, "mg_vfx_chip_scatter_");
        }

        private static void AssertFrameNames(string[] names, string prefix)
        {
            Assert.AreEqual(8, names.Length);
            for (int i = 0; i < names.Length; i++)
                Assert.AreEqual(prefix + (i + 1), names[i]);
        }

        [Test]
        public void SheetMetas_ContainAllExpectedSlices()
        {
            AssertSlices("mg_slot_symbols_sheet_a.png.meta", MiniGameVisualPlanner.SlotSymbolSheetSliceNames);
            AssertSlices("mg_slot_symbols_sheet_a.png.meta", MiniGameVisualPlanner.SlotSymbolAltSheetSliceNames);
            AssertSlices("mg_barbut_dice_sheet_a.png.meta", MiniGameVisualPlanner.DiceSheetSliceNames);
            AssertSlices("mg_vfx_confetti_gold_sheet_a.png.meta", MiniGameVisualPlanner.VfxConfettiFrameNames);
            AssertSlices("mg_vfx_coin_burst_sheet_a.png.meta", MiniGameVisualPlanner.VfxCoinBurstFrameNames);
            AssertSlices("mg_vfx_star_sparkle_sheet_a.png.meta", MiniGameVisualPlanner.VfxStarFrameNames);
            AssertSlices("mg_vfx_chip_scatter_sheet_a.png.meta", MiniGameVisualPlanner.VfxChipFrameNames);
        }

        private static void AssertSlices(string metaFileName, string[] names)
        {
            string meta = File.ReadAllText(Path.Combine(GeneratedDir, metaFileName));
            for (int i = 0; i < names.Length; i++)
            {
                StringAssert.Contains("name: " + names[i], meta, metaFileName + " dilim adı: " + names[i]);
                StringAssert.Contains(names[i] + ":", meta, metaFileName + " nameFileIdTable: " + names[i]);
            }
        }

        [Test]
        public void SlotLayout_ReelsAlignWithP11ACabinetWindows()
        {
            Assert.AreEqual(3, MiniGameVisualLayout.SlotReelCenterXFractions.Length);
            Assert.IsTrue(MiniGameVisualLayout.SlotReelCenterXFractions[0] < MiniGameVisualLayout.SlotReelCenterXFractions[1]);
            Assert.IsTrue(MiniGameVisualLayout.SlotReelCenterXFractions[1] < MiniGameVisualLayout.SlotReelCenterXFractions[2]);
            // P11A kabin pencere merkezleri x=%22 / %46.2 / %70.5; sapma <= 0.002.
            Assert.AreEqual(0.22f, MiniGameVisualLayout.SlotReelCenterXFractions[0], 0.002f);
            Assert.AreEqual(0.462f, MiniGameVisualLayout.SlotReelCenterXFractions[1], 0.002f);
            Assert.AreEqual(0.705f, MiniGameVisualLayout.SlotReelCenterXFractions[2], 0.002f);
            for (int i = 0; i < 3; i++)
            {
                UiLayoutRect reel = MiniGameVisualLayout.SlotReel(i);
                Assert.IsTrue(reel.Inside(MiniGameVisualLayout.SlotReelWindow), "Reel" + i + " pencere içinde");
            }
            float windowCenter = MiniGameVisualLayout.SlotReelWindow.Y
                + MiniGameVisualLayout.SlotReelWindow.Height * 0.5f;
            float paylineCenter = MiniGameVisualLayout.SlotPayline.Y
                + MiniGameVisualLayout.SlotPayline.Height * 0.5f;
            Assert.AreEqual(windowCenter, paylineCenter, 1.5f);
        }
    }
}
