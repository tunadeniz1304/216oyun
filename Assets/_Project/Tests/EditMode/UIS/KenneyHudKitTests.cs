using System.IO;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// UI-2 Kenney UI Pack (CC0) HUD kiti testleri: tek anahtar (UseKenneyKit)
    /// eski ↔ yeni stil anahtarlarini degistirir; sprite'lar, lisans dosyasi ve
    /// 9-slice import ayarlari (mipmap kapali, bilinear, sikistirmasiz, border 24)
    /// yerindedir.
    /// </summary>
    public class KenneyHudKitTests
    {
        private bool _previousUseKenneyKit;

        private static readonly string[] AllKeys =
        {
            HudLayout.KenneyPanelSpriteKey,
            HudLayout.KenneyButtonSpriteKey,
            HudLayout.KenneyGoldSpriteKey,
            HudLayout.KenneyDangerSpriteKey,
            HudLayout.KenneyChipSpriteKey,
            HudLayout.KenneyFlatSpriteKey,
            HudLayout.KenneyStarSpriteKey
        };

        private static readonly string[] SlicedKeys =
        {
            HudLayout.KenneyPanelSpriteKey,
            HudLayout.KenneyButtonSpriteKey,
            HudLayout.KenneyGoldSpriteKey,
            HudLayout.KenneyDangerSpriteKey,
            HudLayout.KenneyFlatSpriteKey
        };

        [SetUp]
        public void SetUp()
        {
            _previousUseKenneyKit = HudLayout.UseKenneyKit;
        }

        [TearDown]
        public void TearDown()
        {
            HudLayout.UseKenneyKit = _previousUseKenneyKit;
        }

        [Test]
        public void ToggleSwitchesStyleKeysBetweenKenneyAndLegacy()
        {
            HudLayout.UseKenneyKit = true;
            Assert.AreEqual(HudLayout.KenneyPanelSpriteKey, HudLayout.PanelSpriteKeyFor(HudLayout.UseKenneyKit));
            Assert.AreEqual(HudLayout.KenneyPanelSpriteKey, HudLayout.CardSpriteKeyFor(HudLayout.UseKenneyKit));
            Assert.AreEqual(HudLayout.KenneyButtonSpriteKey, HudLayout.ButtonSpriteKeyFor(HudLayout.UseKenneyKit));
            Assert.AreEqual(HudLayout.KenneyDangerSpriteKey, HudLayout.PausedSpriteKeyFor(HudLayout.UseKenneyKit));
            Assert.AreEqual(HudLayout.KenneyFlatSpriteKey, HudLayout.BarSpriteKeyFor(HudLayout.UseKenneyKit));
            Assert.AreEqual(HudLayout.KenneyStarSpriteKey, HudLayout.ReputationStarSpriteKeyFor(HudLayout.UseKenneyKit));
            Assert.AreEqual("Assets/_Project/Art/KenneyUI/kenney_hud_panel.png",
                HudLayout.KenneySpritePath(HudLayout.KenneyPanelSpriteKey));

            HudLayout.UseKenneyKit = false;
            Assert.AreEqual(UiTheme.PillSpriteKey, HudLayout.PanelSpriteKeyFor(HudLayout.UseKenneyKit));
            Assert.AreEqual(UiTheme.CardSpriteKey, HudLayout.CardSpriteKeyFor(HudLayout.UseKenneyKit));
            Assert.IsNull(HudLayout.ButtonSpriteKeyFor(HudLayout.UseKenneyKit));
            Assert.AreEqual(UiTheme.PillSpriteKey, HudLayout.PausedSpriteKeyFor(HudLayout.UseKenneyKit));
            Assert.AreEqual(UiTheme.PillSpriteKey, HudLayout.BarSpriteKeyFor(HudLayout.UseKenneyKit));
            Assert.AreEqual(UiTheme.HudReputationIconKey, HudLayout.ReputationStarSpriteKeyFor(HudLayout.UseKenneyKit));
        }

        [Test]
        public void KenneySpritesAndLicenseExist()
        {
            Assert.IsTrue(File.Exists(HudLayout.KenneyHudFolder + "/License.txt"), "Kenney CC0 lisans dosyasi");
            for (int i = 0; i < AllKeys.Length; i++)
            {
                string path = HudLayout.KenneySpritePath(AllKeys[i]);
                Assert.IsTrue(File.Exists(path), "Sprite dosyasi yok: " + path);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.IsNotNull(sprite, "Sprite olarak import edilmemis: " + path);
            }
        }

        [Test]
        public void KenneySlicedSpritesUseBorderAndCrispImportSettings()
        {
            for (int i = 0; i < AllKeys.Length; i++)
            {
                string path = HudLayout.KenneySpritePath(AllKeys[i]);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, "TextureImporter yok: " + path);
                Assert.AreEqual(FilterMode.Bilinear, importer.filterMode, "bilinear: " + path);
                Assert.IsFalse(importer.mipmapEnabled, "mipmap kapali: " + path);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, "sikistirmasiz: " + path);
                Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode, "single sprite: " + path);
                Assert.AreEqual(HudLayout.KenneyPixelsPerUnit, importer.spritePixelsPerUnit, 0.01f, "PPU 200: " + path);

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                bool sliced = System.Array.IndexOf(SlicedKeys, AllKeys[i]) >= 0;
                float expected = sliced ? HudLayout.KenneySliceBorderPixels : 0f;
                Assert.AreEqual(expected, settings.spriteBorder.x, 0.01f, "spriteBorder.x: " + path);
                Assert.AreEqual(expected, settings.spriteBorder.y, 0.01f, "spriteBorder.y: " + path);
                Assert.AreEqual(expected, settings.spriteBorder.z, 0.01f, "spriteBorder.z: " + path);
                Assert.AreEqual(expected, settings.spriteBorder.w, 0.01f, "spriteBorder.w: " + path);
            }
        }

        [Test]
        public void KenneyMetaFilesAreUncompressedWithoutMipmaps()
        {
            for (int i = 0; i < AllKeys.Length; i++)
            {
                string path = HudLayout.KenneySpritePath(AllKeys[i]);
                string meta = File.ReadAllText(path + ".meta");
                StringAssert.Contains("enableMipMap: 0", meta, "mipmap: " + path);
                StringAssert.Contains("filterMode: 1", meta, "bilinear: " + path);
                StringAssert.Contains("textureCompression: 0", meta, "sikistirmasiz: " + path);
                StringAssert.Contains("spritePixelsToUnits: 200", meta, "PPU: " + path);
                if (System.Array.IndexOf(SlicedKeys, AllKeys[i]) >= 0)
                {
                    StringAssert.Contains("spriteBorder: {x: 24, y: 24, z: 24, w: 24}", meta, "border: " + path);
                }
            }
        }
    }
}
