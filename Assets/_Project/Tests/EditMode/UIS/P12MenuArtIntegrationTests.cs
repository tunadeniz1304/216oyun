using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// INT-MENU (P12) ana menü / karakter ekranı / ayarlar sanat entegrasyonu:
    /// normalize edilmiş PNG boyut/oran/alfa kontrolleri, sprite anahtar eşlemesi,
    /// 9-slice krem kâğıt panel sınırı ve çözünürlük thumbnail seçim mantığı.
    /// Necmi portreleri (P12-02..04) bilinçli olarak kullanılmaz.
    /// </summary>
    public class P12MenuArtIntegrationTests
    {
        private static string FindProjectRoot([CallerFilePath] string sourceFile = "")
        {
            string envRoot = System.Environment.GetEnvironmentVariable("HOUSE_EDGE_REPO_ROOT");
            if (!string.IsNullOrEmpty(envRoot)
                && Directory.Exists(Path.Combine(envRoot, "Assets", "_Project", "Art", "Generated")))
            {
                return envRoot;
            }
            var starts = new List<string>
            {
                Directory.GetCurrentDirectory(),
                System.AppContext.BaseDirectory
            };
            // Unity dışı harness'ta test dosyası iş akışı (worktree) yolundan derlenir;
            // proje kökünü kaynak dosya konumundan da bul (cwd temp olabilir).
            if (!string.IsNullOrEmpty(sourceFile))
            {
                string dir = Path.GetDirectoryName(sourceFile);
                if (!string.IsNullOrEmpty(dir)) starts.Add(dir);
            }
            for (int s = 0; s < starts.Count; s++)
            {
                DirectoryInfo dir = new DirectoryInfo(starts[s]);
                for (int depth = 0; depth < 12 && dir != null; depth++)
                {
                    string candidate = Path.Combine(dir.FullName, "Assets", "_Project", "Art", "Generated");
                    if (Directory.Exists(candidate)
                        && File.Exists(Path.Combine(candidate, "bgd_menu_main_balanced_a.png")))
                    {
                        return dir.FullName;
                    }
                    dir = dir.Parent;
                }
            }
            return EventsTestHelpers.FindRepoRoot();
        }

        private static string GeneratedDir
        {
            get
            {
                return Path.Combine(FindProjectRoot(), "Assets", "_Project", "Art", "Generated");
            }
        }

        private static string MetaPath(string file)
        {
            return Path.Combine(GeneratedDir, file + ".meta");
        }

        private static byte[] ReadPngHeader(string path)
        {
            byte[] header = new byte[26];
            using (FileStream fs = File.OpenRead(path))
            {
                Assert.GreaterOrEqual(fs.Read(header, 0, header.Length), header.Length, "png header: " + path);
            }
            return header;
        }

        private static int PngWidth(byte[] h)
        {
            return (h[16] << 24) | (h[17] << 16) | (h[18] << 8) | h[19];
        }

        private static int PngHeight(byte[] h)
        {
            return (h[20] << 24) | (h[21] << 16) | (h[22] << 8) | h[23];
        }

        // Unity 6 TextureImporter .meta dosyalarina bu yerlesik referansi kendisi yazar.
        private const string BuiltInTextureImporterScript =
            "{fileID: 21037, guid: 0000000000000000e000000000000000, type: 0}";

        private static void AssertNoForeignImporterScript(string meta, string key)
        {
            string[] lines = meta.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                int idx = lines[i].IndexOf("script:", System.StringComparison.Ordinal);
                if (idx < 0) continue;
                string value = lines[i].Substring(idx + "script:".Length).Trim();
                Assert.AreEqual(BuiltInTextureImporterScript, value,
                    key + " yalnız yerleşik TextureImporter script referansına izin verir: " + lines[i].Trim());
            }
        }

        private static void AssertPng(string key, int width, int height, int colorType)
        {
            string path = Path.Combine(GeneratedDir, key + ".png");
            Assert.IsTrue(File.Exists(path), "PNG yok: " + path);
            byte[] header = ReadPngHeader(path);
            Assert.AreEqual(width, PngWidth(header), key + " genişlik");
            Assert.AreEqual(height, PngHeight(header), key + " yükseklik");
            Assert.AreEqual(colorType, header[25], key + " renk tipi (2=RGB, 6=RGBA)");
            Assert.IsTrue(File.Exists(MetaPath(key + ".png")), key + " .meta yok");
            string meta = File.ReadAllText(MetaPath(key + ".png"));
            Assert.That(meta, Does.Contain("textureType: 8"), key + " sprite import");
            Assert.That(meta, Does.Contain("spriteMode: 1"), key + " Single sprite");
            Assert.That(meta, Does.Contain("alphaIsTransparency: 1"), key + " alfa");
            Assert.That(meta, Does.Contain("enableMipMap: 0"), key + " mipmap kapalı");
            AssertNoForeignImporterScript(meta, key);
        }

        [Test]
        public void P12MenuSpriteKeys_PointAtIntegratedGeneratedFiles()
        {
            Assert.AreEqual("bgd_menu_main_balanced_a", UiTheme.MenuBackgroundP12Key);
            Assert.AreEqual("bgd_char_backstage_a", UiTheme.CharacterBackstageKey);
            Assert.AreEqual("ui_char_podium_lit_a", UiTheme.CharacterPodiumKey);
            Assert.AreEqual("ui_char_panel_paper_a", UiTheme.CharacterPaperPanelKey);
            Assert.AreEqual("ui_char_panel_card_a", UiTheme.CharacterCardPanelKey);
            Assert.AreEqual("ui_settings_res_low_a", UiTheme.SettingsResolutionLowKey);
            Assert.AreEqual("ui_settings_res_med_a", UiTheme.SettingsResolutionMedKey);
            Assert.AreEqual("ui_settings_res_high_a", UiTheme.SettingsResolutionHighKey);
            // Eski ana menü yedeği korunur.
            Assert.AreEqual("bg_menu_main", UiTheme.MenuBackgroundKey);
            Assert.AreNotEqual(UiTheme.MenuBackgroundKey, UiTheme.MenuBackgroundP12Key);
        }

        [Test]
        public void P12BackgroundsAndPanels_AreNormalizedToTargetSizeAndMode()
        {
            AssertPng("bgd_menu_main_balanced_a", 1920, 1080, 2);
            AssertPng("bgd_char_backstage_a", 1920, 1080, 2);
            AssertPng("ui_char_podium_lit_a", 1024, 512, 6);
            AssertPng("ui_char_panel_paper_a", 1024, 1024, 6);
            AssertPng("ui_char_panel_card_a", 768, 1024, 6);
        }

        [Test]
        public void P12OriginIcons_Are64SquareTransparentSprites()
        {
            for (int i = 0; i < CharacterCreationPanel.OriginIconSpriteKeys.Length; i++)
            {
                AssertPng(CharacterCreationPanel.OriginIconSpriteKeys[i], 64, 64, 6);
            }
        }

        [Test]
        public void P12SettingsResolutionThumbnails_Are480x270RgbOpaque()
        {
            AssertPng(UiTheme.SettingsResolutionLowKey, 480, 270, 2);
            AssertPng(UiTheme.SettingsResolutionMedKey, 480, 270, 2);
            AssertPng(UiTheme.SettingsResolutionHighKey, 480, 270, 2);
        }

        [Test]
        public void P12PaperPanel_UsesSafe80PixelNineSliceBorder()
        {
            Vector4 border;
            Assert.IsTrue(UiTheme.TryGetUiSpriteBorder("ui_char_panel_paper_a.png", out border));
            Assert.AreEqual(new Vector4(80f, 80f, 80f, 80f), border);
            Assert.AreEqual(80, UiTheme.CharacterPaperPanelBorderPixels);
            Assert.IsTrue(UiTheme.IsUiFrameSprite("ui_char_panel_paper_a.png"));
            string meta = File.ReadAllText(MetaPath("ui_char_panel_paper_a.png"));
            Assert.That(meta, Does.Contain("spriteBorder: {x: 80, y: 80, z: 80, w: 80}"));
            // Karakter kartı sabit doku (9-slice değil), podyum/ayar thumb'ları düz sprite.
            Assert.IsFalse(UiTheme.IsUiFrameSprite("ui_char_panel_card_a.png"));
            Assert.IsFalse(UiTheme.IsUiFrameSprite("ui_settings_res_med_a.png"));
        }

        [Test]
        public void P13NecmiEmotionPortraits_AreKeyed768x1024RgbaPngs()
        {
            // P12'nin uyumsuz Necmi portreleri (ART-REV-01..03) P13'te yeniden
            // uretilip keyed seffaf PNG olarak entegre edildi. .meta dosyalari
            // Unity import'unda olusur; burada yalniz PNG sozlesmesi denetlenir.
            string[] keys =
            {
                "necmi_emotion_pleased", "necmi_emotion_neutral", "necmi_emotion_angry"
            };
            for (int i = 0; i < keys.Length; i++)
            {
                string path = Path.Combine(GeneratedDir, keys[i] + ".png");
                Assert.IsTrue(File.Exists(path), "P13 Necmi duygu portresi yok: " + keys[i]);
                Assert.Greater(new FileInfo(path).Length, 200 * 1024, keys[i] + " placeholder degil");
                byte[] header = ReadPngHeader(path);
                Assert.AreEqual(768, PngWidth(header), keys[i] + " genislik");
                Assert.AreEqual(1024, PngHeight(header), keys[i] + " yukseklik");
                Assert.AreEqual(6, header[25], keys[i] + " RGBA keyed olmali");
            }
            // Eski Necmi portreleri (telefon, egitim, karar karti, ara sahne)
            // kendi adlariyla korunur.
            string[] legacy =
            {
                "chr_kara_necmi_portrait_neutral", "chr_kara_necmi_portrait_serious",
                "chr_kara_necmi_portrait_teasing"
            };
            for (int i = 0; i < legacy.Length; i++)
            {
                Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, legacy[i] + ".png")),
                    "Eski Necmi portresi korunmali: " + legacy[i]);
            }
        }

        [Test]
        public void OriginIconKeys_MapEveryOriginIdAndFitInsideBackPlate()
        {
            var keys = new HashSet<string>();
            for (int i = 0; i < CharacterOriginCatalog.Count; i++)
            {
                CharacterOriginOption origin = CharacterOriginCatalog.Get(i);
                string key = CharacterCreationPanel.OriginIconSpriteKey(origin.Id);
                Assert.IsFalse(string.IsNullOrEmpty(key), origin.Id + " P12 ikon anahtarı boş");
                Assert.IsTrue(keys.Add(key), "aynı ikon anahtarı iki kez: " + key);
            }
            Assert.AreEqual("ui_icon_origin_dock_rat_a",
                CharacterCreationPanel.OriginIconSpriteKey(CharacterOriginCatalog.DockRatId));
            Assert.AreEqual("ui_icon_origin_ex_bookkeeper_a",
                CharacterCreationPanel.OriginIconSpriteKey(CharacterOriginCatalog.ExBookkeeperId));
            Assert.AreEqual("ui_icon_origin_street_hustler_a",
                CharacterCreationPanel.OriginIconSpriteKey(CharacterOriginCatalog.StreetHustlerId));
            Assert.AreEqual("", CharacterCreationPanel.OriginIconSpriteKey("origin_unknown"));
            Assert.AreEqual("", CharacterCreationPanel.OriginIconSpriteKey(null));

            // 34 px ikon, 38 px krem zemin içinde 2 px payla ortalanır.
            Assert.Greater(CharacterCreationPanel.OriginIconP12Size, CharacterCreationPanel.OriginIconFallbackSize);
            Assert.GreaterOrEqual(CharacterCreationPanel.OriginIconP12X, 10f);
            Assert.GreaterOrEqual(CharacterCreationPanel.OriginIconP12Y, 18f);
            Assert.LessOrEqual(CharacterCreationPanel.OriginIconP12X + CharacterCreationPanel.OriginIconP12Size, 48f);
            Assert.LessOrEqual(CharacterCreationPanel.OriginIconP12Y + CharacterCreationPanel.OriginIconP12Size, 56f);
        }

        [Test]
        public void PodiumSprite_FitsPreviewCardAt2To1Aspect()
        {
            Assert.IsTrue(CharacterCreationPanel.PodiumSpriteFits());
            Rect rect = CharacterCreationPanel.PodiumSpriteRect();
            Assert.AreEqual(2f, rect.width / rect.height, 0.001f);
            Assert.GreaterOrEqual(rect.xMin, 0f);
            Assert.LessOrEqual(rect.xMax, CharacterCreationPanel.PreviewWidth);
            Assert.LessOrEqual(rect.yMax, CharacterCreationPanel.CardHeight);
            // İsim levhası podyumun alt bandının üstünde kalır (önce çizilir, üstte).
            Assert.Less(CharacterCreationPanel.PreviewNamePlateY + CharacterCreationPanel.PreviewNamePlateHeight,
                CharacterCreationPanel.CardHeight);
        }

        [Test]
        public void SettingsResolutionThumbnailKey_MapsCardsAndFullscreenState()
        {
            Assert.AreEqual(UiTheme.SettingsResolutionMedKey, PauseSettingsPanel.ResolutionThumbnailKey(0, false));
            Assert.AreEqual(UiTheme.SettingsResolutionHighKey, PauseSettingsPanel.ResolutionThumbnailKey(0, true));
            Assert.AreEqual(UiTheme.SettingsResolutionLowKey, PauseSettingsPanel.ResolutionThumbnailKey(1, false));
            Assert.AreEqual(UiTheme.SettingsResolutionLowKey, PauseSettingsPanel.ResolutionThumbnailKey(1, true));
            Assert.AreEqual(UiTheme.SettingsResolutionLowKey, PauseSettingsPanel.ResolutionThumbnailKey(-1, false));
            Assert.AreEqual(UiTheme.SettingsResolutionLowKey, PauseSettingsPanel.ResolutionThumbnailKey(99, true));
        }

        [Test]
        public void SettingsResolutionThumbnailSlot_Is16To9AndSelectedTintDiffers()
        {
            Assert.AreEqual(16f / 9f, PauseSettingsPanel.CardGlyphWidth / PauseSettingsPanel.CardGlyphHeight, 0.001f);
            Assert.AreEqual(Color.white, PauseSettingsPanel.ResolutionThumbnailSelectedTint);
            Assert.AreNotEqual(PauseSettingsPanel.ResolutionThumbnailSelectedTint,
                PauseSettingsPanel.ResolutionThumbnailUnselectedTint);
            // Thumbnail slotu başlıkla çakışmaz.
            Assert.Less(PauseSettingsPanel.CardGlyphX + PauseSettingsPanel.CardGlyphWidth,
                PauseSettingsPanel.CardTitleX - 8f);
        }
    }
}
