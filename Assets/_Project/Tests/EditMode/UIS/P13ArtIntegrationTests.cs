using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// QA18 / P13 sanat entegrasyonu: P13 paketindeki 22 PNG (tema kartlari,
    /// duvarlar, bar, gazete, rapor cercevesi, pinler) + 3 keyed Necmi duygu
    /// portresi. Yeni PNG'lerin .meta dosyalari Unity import'unda olusur; bu
    /// testler yalniz PNG sozlesmesini ve kod/builder baglantilarini denetler.
    /// </summary>
    public class P13ArtIntegrationTests
    {
        private static readonly string[] WallKeys =
        {
            "rom_wall_left_t2_damaged_a", "rom_wall_left_t2_painted_a", "rom_wall_left_t2_solid_a",
            "rom_wall_right_t2_damaged_a", "rom_wall_right_t2_painted_a", "rom_wall_right_t2_solid_a",
            "rom_wall_left_t3_damaged_a", "rom_wall_left_t3_painted_a", "rom_wall_left_t3_solid_a",
            "rom_wall_right_t3_damaged_a", "rom_wall_right_t3_painted_a", "rom_wall_right_t3_solid_a"
        };

        private static readonly string[] PinKeys =
        {
            "map_pin_iso_venue_a", "map_pin_iso_rival_a", "map_pin_iso_event_a",
            "map_pin_iso_milestone_a", "map_pin_iso_you_a"
        };

        private static readonly string[] NecmiEmotionKeys =
        {
            NightReportPanel.NecmiEmotionPleasedKey,
            NightReportPanel.NecmiEmotionNeutralKey,
            NightReportPanel.NecmiEmotionAngryKey
        };

        private static string FindProjectRoot([CallerFilePath] string sourceFile = "")
        {
            string envRoot = Environment.GetEnvironmentVariable("HOUSE_EDGE_REPO_ROOT");
            if (!string.IsNullOrEmpty(envRoot)
                && File.Exists(Path.Combine(envRoot, "Assets", "_Project", "Art", "Generated",
                    "ui_newspaper_blank_a.png")))
            {
                return envRoot;
            }
            var starts = new List<string>
            {
                Directory.GetCurrentDirectory(),
                AppContext.BaseDirectory
            };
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
                    if (File.Exists(Path.Combine(candidate, "ui_newspaper_blank_a.png")))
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
            get { return Path.Combine(FindProjectRoot(), "Assets", "_Project", "Art", "Generated"); }
        }

        private static string ItemsDir
        {
            get { return Path.Combine(GeneratedDir, "Items"); }
        }

        private static string GeneratorPath(string file)
        {
            return Path.Combine(FindProjectRoot(), "Assets", "_Project", "Scripts", "Editor", file);
        }

        private struct PngHeaderInfo
        {
            public int Width;
            public int Height;
            public int ColorType;
        }

        private static PngHeaderInfo ReadPngHeader(string path)
        {
            Assert.IsTrue(File.Exists(path), "PNG yok: " + path);
            byte[] header = new byte[26];
            using (FileStream fs = File.OpenRead(path))
            {
                Assert.GreaterOrEqual(fs.Read(header, 0, header.Length), header.Length, "png header: " + path);
            }
            return new PngHeaderInfo
            {
                Width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19],
                Height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23],
                ColorType = header[25]
            };
        }

        private class PngImage
        {
            public int Width;
            public int Height;
            public byte[] Rgba;

            public int AlphaAt(int x, int y)
            {
                return Rgba[(y * Width + x) * 4 + 3];
            }
        }

        private static int ReadInt32Be(byte[] data, int offset)
        {
            return (data[offset] << 24) | (data[offset + 1] << 16)
                | (data[offset + 2] << 8) | data[offset + 3];
        }

        private static int Paeth(int a, int b, int c)
        {
            int p = a + b - c;
            int pa = Math.Abs(p - a);
            int pb = Math.Abs(p - b);
            int pc = Math.Abs(p - c);
            if (pa <= pb && pa <= pc) return a;
            if (pb <= pc) return b;
            return c;
        }

        /// <summary>8-bit RGBA, araliksiz PNG cozucu (harici goruntu kutuphanesi yok).</summary>
        private static PngImage DecodePngRgba(string path)
        {
            byte[] data = File.ReadAllBytes(path);
            Assert.GreaterOrEqual(data.Length, 8, "png imza");
            int width = 0;
            int height = 0;
            int colorType = -1;
            int bitDepth = 0;
            int interlace = 0;
            var idat = new MemoryStream();
            int pos = 8;
            while (pos + 8 <= data.Length)
            {
                int length = ReadInt32Be(data, pos);
                string type = Encoding.ASCII.GetString(data, pos + 4, 4);
                int chunkData = pos + 8;
                if (type == "IHDR")
                {
                    width = ReadInt32Be(data, chunkData);
                    height = ReadInt32Be(data, chunkData + 4);
                    bitDepth = data[chunkData + 8];
                    colorType = data[chunkData + 9];
                    interlace = data[chunkData + 12];
                }
                else if (type == "IDAT")
                {
                    idat.Write(data, chunkData, length);
                }
                else if (type == "IEND")
                {
                    break;
                }
                pos = chunkData + length + 4;
            }
            Assert.AreEqual(8, bitDepth, "PNG bit derinligi");
            Assert.AreEqual(6, colorType, "PNG renk tipi RGBA");
            Assert.AreEqual(0, interlace, "PNG araliksiz");
            byte[] zlib = idat.ToArray();
            Assert.Greater(zlib.Length, 6, "IDAT verisi");
            byte[] scan;
            using (var compressed = new MemoryStream(zlib, 2, zlib.Length - 6))
            using (var deflate = new DeflateStream(compressed, CompressionMode.Decompress))
            using (var inflated = new MemoryStream())
            {
                deflate.CopyTo(inflated);
                scan = inflated.ToArray();
            }
            int stride = width * 4;
            Assert.AreEqual(height * (stride + 1), scan.Length, "PNG tarama boyutu");
            byte[] rgba = new byte[width * height * 4];
            byte[] prev = new byte[stride];
            byte[] cur = new byte[stride];
            int sp = 0;
            for (int y = 0; y < height; y++)
            {
                int filter = scan[sp++];
                for (int x = 0; x < stride; x++)
                {
                    int raw = scan[sp++];
                    int a = x >= 4 ? cur[x - 4] : 0;
                    int b = prev[x];
                    int c = x >= 4 ? prev[x - 4] : 0;
                    int value;
                    switch (filter)
                    {
                        case 0: value = raw; break;
                        case 1: value = raw + a; break;
                        case 2: value = raw + b; break;
                        case 3: value = raw + ((a + b) >> 1); break;
                        case 4: value = raw + Paeth(a, b, c); break;
                        default: throw new InvalidDataException("PNG filtre: " + filter);
                    }
                    cur[x] = (byte)(value & 0xFF);
                }
                Buffer.BlockCopy(cur, 0, rgba, y * stride, stride);
                byte[] swap = prev;
                prev = cur;
                cur = swap;
            }
            return new PngImage { Width = width, Height = height, Rgba = rgba };
        }

        private static void AssertTransparentCorner(PngImage image, int x, int y, string label)
        {
            int idx = (y * image.Width + x) * 4;
            Assert.AreEqual(0, image.Rgba[idx + 3], label + " kose seffaf olmali");
            Assert.AreEqual(0, image.Rgba[idx], label + " seffaf kose R=0");
            Assert.AreEqual(0, image.Rgba[idx + 1], label + " seffaf kose G=0");
            Assert.AreEqual(0, image.Rgba[idx + 2], label + " seffaf kose B=0");
        }

        private static void AssertHasAlphaCoverage(PngImage image, string label)
        {
            int transparent = 0;
            int opaque = 0;
            int total = 0;
            for (int y = 0; y < image.Height; y += 7)
            {
                for (int x = 0; x < image.Width; x += 7)
                {
                    int a = image.AlphaAt(x, y);
                    if (a == 0) transparent++;
                    else if (a == 255) opaque++;
                    total++;
                }
            }
            Assert.Greater(transparent, 0, label + " seffaf alan icermeli");
            Assert.Greater(opaque, 0, label + " opak icerik icermeli");
            Assert.Less(transparent, total, label + " tamamen seffaf olmamali");
        }

        // ------------------------------------------------------------ Necmi duygu portreleri

        [Test]
        public void P13NecmiEmotionPortraits_Are768x1024KeyedRgbaWithTransparentCorners()
        {
            Assert.AreEqual("necmi_emotion_pleased", NightReportPanel.NecmiEmotionPleasedKey);
            Assert.AreEqual("necmi_emotion_neutral", NightReportPanel.NecmiEmotionNeutralKey);
            Assert.AreEqual("necmi_emotion_angry", NightReportPanel.NecmiEmotionAngryKey);
            for (int i = 0; i < NecmiEmotionKeys.Length; i++)
            {
                string key = NecmiEmotionKeys[i];
                string path = Path.Combine(GeneratedDir, key + ".png");
                Assert.IsTrue(File.Exists(path), "P13 Necmi duygu portresi yok: " + path);
                Assert.Greater(new FileInfo(path).Length, 200 * 1024, key + " placeholder degil");
                PngHeaderInfo header = ReadPngHeader(path);
                Assert.AreEqual(768, header.Width, key + " genislik");
                Assert.AreEqual(1024, header.Height, key + " yukseklik");
                Assert.AreEqual(6, header.ColorType, key + " RGBA keyed PNG olmali");

                PngImage image = DecodePngRgba(path);
                AssertTransparentCorner(image, 0, 0, key + " sol-ust");
                AssertTransparentCorner(image, image.Width - 1, image.Height - 1, key + " sag-alt");
                Assert.AreEqual(255, image.AlphaAt(image.Width / 2, image.Height / 2), key + " merkez opak");
                AssertHasAlphaCoverage(image, key);
            }
            // P13 asset'leri ayri adlarla gelir; eski portre ailesi korunur.
            foreach (string legacy in new[]
            {
                "chr_kara_necmi_portrait_neutral", "chr_kara_necmi_portrait_serious",
                "chr_kara_necmi_portrait_teasing"
            })
            {
                Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, legacy + ".png")),
                    "Eski Necmi portresi korunmali: " + legacy);
            }
        }

        [Test]
        public void P13NecmiEmotionMapping_SelectsByNetResult()
        {
            Assert.AreEqual(NightReportPanel.NecmiReportEmotion.Pleased,
                NightReportPanel.NecmiEmotionForAmount(1));
            Assert.AreEqual(NightReportPanel.NecmiReportEmotion.Pleased,
                NightReportPanel.NecmiEmotionForAmount(2500));
            Assert.AreEqual(NightReportPanel.NecmiReportEmotion.Angry,
                NightReportPanel.NecmiEmotionForAmount(-1));
            Assert.AreEqual(NightReportPanel.NecmiReportEmotion.Angry,
                NightReportPanel.NecmiEmotionForAmount(-400));
            Assert.AreEqual(NightReportPanel.NecmiReportEmotion.Neutral,
                NightReportPanel.NecmiEmotionForAmount(0));

            Assert.AreEqual("necmi_emotion_pleased", NightReportPanel.NecmiEmotionSpriteKeyForAmount(120));
            Assert.AreEqual("necmi_emotion_angry", NightReportPanel.NecmiEmotionSpriteKeyForAmount(-120));
            Assert.AreEqual("necmi_emotion_neutral", NightReportPanel.NecmiEmotionSpriteKeyForAmount(0));
            Assert.AreEqual("necmi_emotion_pleased",
                NightReportPanel.NecmiEmotionSpriteKey(NightReportPanel.NecmiReportEmotion.Pleased));
            Assert.AreEqual("necmi_emotion_neutral",
                NightReportPanel.NecmiEmotionSpriteKey(NightReportPanel.NecmiReportEmotion.Neutral));
            Assert.AreEqual("necmi_emotion_angry",
                NightReportPanel.NecmiEmotionSpriteKey(NightReportPanel.NecmiReportEmotion.Angry));
            for (int i = 0; i < NecmiEmotionKeys.Length; i++)
            {
                Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, NecmiEmotionKeys[i] + ".png")),
                    "Necmi duygu portresi yok: " + NecmiEmotionKeys[i]);
            }
        }

        [Test]
        public void P13NecmiEmotion_OldPrefabWithoutPortraitNode_IsNullSafe()
        {
            var go = new GameObject("P13NightReportFallbackTest");
            go.SetActive(false);
            try
            {
                var panel = go.AddComponent<NightReportPanel>();
                MethodInfo apply = typeof(NightReportPanel).GetMethod(
                    "ApplyNecmiEmotion", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(apply, "ApplyNecmiEmotion runtime metodu bulunmali");
                Assert.DoesNotThrow(() => apply.Invoke(panel, new object[] { 50 }),
                    "eski prefabda NecmiEmotionPortrait dugumu yokken kar guvenli");
                Assert.DoesNotThrow(() => apply.Invoke(panel, new object[] { -50 }),
                    "eski prefabda NecmiEmotionPortrait dugumu yokken zarar guvenli");
                Assert.DoesNotThrow(() => apply.Invoke(panel, new object[] { 0 }),
                    "eski prefabda NecmiEmotionPortrait dugumu yokken sifir guvenli");
                Assert.IsNull(typeof(NightReportPanel).GetField("_necmiPortrait",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(panel),
                    "dugum yokken referans null kalir (no-op)");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        // ------------------------------------------------------------ Tema kartlari

        [Test]
        public void P13ThemeCards_AutomaticAndVegas_Are1024x768OpaqueWithCalmBottomBand()
        {
            Assert.AreEqual("ui_plan_theme_card_automatic_a", PlanPanelSkin.ThemeArtAutomaticKey);
            Assert.AreEqual("ui_plan_theme_card_vegas_a", PlanPanelSkin.ThemeArtVegasKey);
            Assert.AreEqual(PlanPanelSkin.ThemeArtAutomaticKey,
                PlanPanelSkin.ThemeArtSpriteKey(ThemeKind.None));
            Assert.AreEqual(PlanPanelSkin.ThemeArtVegasKey,
                PlanPanelSkin.ThemeArtSpriteKey(ThemeKind.RetroLasVegas));
            Assert.AreEqual(PlanPanelSkin.ThemeArtAutomaticKey,
                PlanPanelSkin.ThemeArtSpriteKeyForTitle("Theme: Automatic"));
            Assert.AreEqual(PlanPanelSkin.ThemeArtVegasKey,
                PlanPanelSkin.ThemeArtSpriteKeyForTitle("Theme: Retro Las Vegas"));
            Assert.AreEqual(PlanPanelSkin.ThemeArtAutomaticKey,
                PlanPanelSkin.ThemeArtSpriteKeyForPreviewKey("automatic"));
            Assert.AreEqual(PlanPanelSkin.ThemeArtVegasKey,
                PlanPanelSkin.ThemeArtSpriteKeyForPreviewKey("vegas"));

            string[] keys = { PlanPanelSkin.ThemeArtAutomaticKey, PlanPanelSkin.ThemeArtVegasKey };
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                string path = Path.Combine(GeneratedDir, key + ".png");
                Assert.IsTrue(File.Exists(path), "P13 tema karti yok: " + path);
                Assert.Greater(new FileInfo(path).Length, 200 * 1024, key + " placeholder degil");
                PngHeaderInfo header = ReadPngHeader(path);
                Assert.AreEqual(1024, header.Width, key + " genislik");
                Assert.AreEqual(768, header.Height, key + " yukseklik");
                Assert.AreEqual(6, header.ColorType, key + " RGBA konteyner");

                PngImage image = DecodePngRgba(path);
                for (int p = 3; p < image.Rgba.Length; p += 4)
                {
                    if (image.Rgba[p] != 255)
                    {
                        Assert.Fail(key + " tamamen opak olmali (alfa 255)");
                    }
                }
                // Ust %78 sahne; alt %22 bilgi bandi koyu ve sakin. Gecis
                // seridi (~y 599-624) sahne alt kenarindan gelebilir; bant
                // govdesi (y>=624, %81.25) ve metin alani (y>=645, %84) duz.
                double mean, std;
                ComputeBandLuma(image, 0.78, out mean, out std);
                Assert.That(mean, Is.InRange(15.0, 60.0), key + " alt %22 bant koyu/okunur");
                Assert.LessOrEqual(std, 20.0, key + " alt bant asiri kontrastli olmamali");
                ComputeBandLuma(image, 0.8125, out mean, out std);
                Assert.LessOrEqual(std, 2.0, key + " bant govdesi tek duz");
                ComputeBandLuma(image, 0.84, out mean, out std);
                Assert.That(mean, Is.InRange(15.0, 55.0), key + " alt %16 metin alani koyu");
                Assert.LessOrEqual(std, 2.0, key + " alt %16 metin alani tek duze");
            }
        }

        private static void ComputeBandLuma(PngImage img, double startFraction, out double mean, out double std)
        {
            int startY = (int)(img.Height * startFraction);
            int stride = img.Width * 4;
            double sum = 0.0;
            double sumSq = 0.0;
            long count = 0;
            for (int y = startY; y < img.Height; y++)
            {
                int row = y * stride;
                for (int x = 0; x < img.Width; x++)
                {
                    int idx = row + x * 4;
                    double luma = 0.299 * img.Rgba[idx]
                        + 0.587 * img.Rgba[idx + 1]
                        + 0.114 * img.Rgba[idx + 2];
                    sum += luma;
                    sumSq += luma * luma;
                    count++;
                }
            }
            mean = sum / count;
            double variance = sumSq / count - mean * mean;
            std = Math.Sqrt(Math.Max(0.0, variance));
        }

        // ------------------------------------------------------------ duvarlar / bar / pinler

        [Test]
        public void P13Walls_Are12Transparent1024x1024RgbaPngsWithExistingMeta()
        {
            Assert.AreEqual(12, WallKeys.Length);
            for (int i = 0; i < WallKeys.Length; i++)
            {
                string key = WallKeys[i];
                string path = Path.Combine(ItemsDir, key + ".png");
                Assert.IsTrue(File.Exists(path), "P13 duvar yok: " + path);
                PngHeaderInfo header = ReadPngHeader(path);
                Assert.AreEqual(1024, header.Width, key + " genislik");
                Assert.AreEqual(1024, header.Height, key + " yukseklik");
                Assert.AreEqual(6, header.ColorType, key + " RGBA olmali");

                PngImage image = DecodePngRgba(path);
                AssertTransparentCorner(image, 0, 0, key + " sol-ust");
                AssertTransparentCorner(image, image.Width - 1, image.Height - 1, key + " sag-alt");
                AssertHasAlphaCoverage(image, key);

                // Mevcut .meta korunur (Unity Refresh yeni PNG'yi ayni GUID ile ice alir).
                string metaPath = path + ".meta";
                Assert.IsTrue(File.Exists(metaPath), key + " mevcut .meta korunmali");
                string meta = File.ReadAllText(metaPath);
                Assert.That(meta, Does.Contain("width: 1024"), key + " meta genislik");
                Assert.That(meta, Does.Contain("height: 1024"), key + " meta yukseklik");
                Assert.That(meta, Does.Contain("spriteMode: 1"), key + " Single sprite");
            }
        }

        [Test]
        public void P13Bar_andPins_AreTransparentRgbaAtTargetSizeWithExistingMeta()
        {
            string barPath = Path.Combine(ItemsDir, "itm_bar_counter_palace_a.png");
            PngHeaderInfo barHeader = ReadPngHeader(barPath);
            Assert.AreEqual(512, barHeader.Width, "bar genislik");
            Assert.AreEqual(512, barHeader.Height, "bar yukseklik");
            Assert.AreEqual(6, barHeader.ColorType, "bar RGBA");
            PngImage bar = DecodePngRgba(barPath);
            AssertTransparentCorner(bar, 0, 0, "bar sol-ust");
            AssertHasAlphaCoverage(bar, "bar");
            Assert.That(File.ReadAllText(barPath + ".meta"), Does.Contain("width: 512"));

            for (int i = 0; i < PinKeys.Length; i++)
            {
                string key = PinKeys[i];
                string path = Path.Combine(GeneratedDir, key + ".png");
                PngHeaderInfo header = ReadPngHeader(path);
                Assert.AreEqual(128, header.Width, key + " genislik");
                Assert.AreEqual(128, header.Height, key + " yukseklik");
                Assert.AreEqual(6, header.ColorType, key + " RGBA");
                PngImage image = DecodePngRgba(path);
                AssertTransparentCorner(image, 0, 0, key + " sol-ust");
                AssertHasAlphaCoverage(image, key);
                string meta = File.ReadAllText(path + ".meta");
                Assert.That(meta, Does.Contain("width: 128"), key + " meta genislik");
                Assert.That(meta, Does.Contain("height: 128"), key + " meta yukseklik");
            }
        }

        // ------------------------------------------------------------ rapor cercevesi / gazete

        [Test]
        public void P13ReportDecorFrame_Is1344x756RgbWithExistingMeta()
        {
            Assert.AreEqual("report_decor_frame", NightReportPanel.DecorFrameKey);
            string path = Path.Combine(GeneratedDir, NightReportPanel.DecorFrameKey + ".png");
            Assert.IsTrue(File.Exists(path), "rapor cercevesi yok: " + path);
            Assert.Greater(new FileInfo(path).Length, 500 * 1024, "rapor cercevesi placeholder degil");
            PngHeaderInfo header = ReadPngHeader(path);
            Assert.AreEqual(1344, header.Width, "rapor cercevesi genislik");
            Assert.AreEqual(756, header.Height, "rapor cercevesi yukseklik");
            Assert.AreEqual(2, header.ColorType, "rapor cercevesi RGB opak PNG olmali");
            string meta = File.ReadAllText(path + ".meta");
            Assert.That(meta, Does.Contain("width: 1344"));
            Assert.That(meta, Does.Contain("height: 756"));
        }

        [Test]
        public void P13NewspaperTemplate_Is1152x1536RgbaWithTransparentOuterCorners()
        {
            Assert.AreEqual("ui_newspaper_blank_a", NewspaperPanel.TemplateSpriteKey);
            string path = Path.Combine(GeneratedDir, NewspaperPanel.TemplateSpriteKey + ".png");
            Assert.IsTrue(File.Exists(path), "gazete sablonu yok: " + path);
            Assert.Greater(new FileInfo(path).Length, 200 * 1024, "gazete sablonu placeholder degil");
            PngImage image = DecodePngRgba(path);
            Assert.AreEqual(1152, image.Width, "gazete genislik");
            Assert.AreEqual(1536, image.Height, "gazete yukseklik");
            AssertTransparentCorner(image, 0, 0, "gazete sol-ust");
            AssertTransparentCorner(image, image.Width - 1, image.Height - 1, "gazete sag-alt");
            Assert.AreEqual(255, image.AlphaAt(image.Width / 2, image.Height / 2), "gazete kagit merkezi opak");

            int opaque = 0;
            int samples = 0;
            for (int y = 0; y < image.Height; y += 4)
            {
                for (int x = 0; x < image.Width; x += 4)
                {
                    if (image.AlphaAt(x, y) >= 250) opaque++;
                    samples++;
                }
            }
            Assert.That(opaque / (double)samples, Is.GreaterThan(0.85), "gazete kagit alani tuvali doldurur");
            Assert.IsTrue(File.Exists(path + ".meta"), "gazete mevcut .meta korunmali");
        }

        // ------------------------------------------------------------ builder/kod baglantilari

        [Test]
        public void P13BuilderSource_WiresNewArtAndKeepsLegacyPortraits()
        {
            string modals = File.ReadAllText(GeneratorPath("SceneBuilder.Modals.cs"));
            Assert.That(modals, Does.Contain("NecmiEmotionPortrait"));
            Assert.That(modals, Does.Contain("necmiEmotionPleasedSprite"));
            Assert.That(modals, Does.Contain("necmiEmotionNeutralSprite"));
            Assert.That(modals, Does.Contain("necmiEmotionAngrySprite"));
            Assert.That(modals, Does.Contain("NecmiEmotionPleasedKey"));
            Assert.That(modals, Does.Contain("NecmiEmotionNeutralKey"));
            Assert.That(modals, Does.Contain("NecmiEmotionAngryKey"));
            Assert.That(modals, Does.Contain("ReportDecorFrame"));
            Assert.That(modals, Does.Contain("NightReportPanel.DecorFrameKey"));
            Assert.That(modals, Does.Contain("NewspaperPanel.TemplateSpriteKey"));

            string build = File.ReadAllText(GeneratorPath("SceneBuilder.Build.cs"));
            Assert.That(build, Does.Contain("themeCardArtAutomatic"));
            Assert.That(build, Does.Contain("themeCardArtVegas"));
            Assert.That(build, Does.Contain("ThemeArtAutomaticKey"));
            Assert.That(build, Does.Contain("ThemeArtVegasKey"));

            string cityMap = File.ReadAllText(GeneratorPath("SceneBuilder.CityMap.cs"));
            for (int i = 0; i < PinKeys.Length; i++)
            {
                Assert.That(cityMap, Does.Contain(PinKeys[i]), "pin builder referansi: " + PinKeys[i]);
            }

            string catalogView = File.ReadAllText(Path.Combine(FindProjectRoot(), "Assets", "_Project",
                "Scripts", "UI", "Build", "BuildCatalogView.cs"));
            Assert.That(catalogView, Does.Contain("themeCardArtAutomatic"));
            Assert.That(catalogView, Does.Contain("themeCardArtVegas"));
            Assert.That(catalogView, Does.Contain("ThemeArtAutomaticKey"));
            Assert.That(catalogView, Does.Contain("ThemeArtVegasKey"));

            string sceneBuilder = File.ReadAllText(GeneratorPath("SceneBuilder.cs"));
            Assert.That(sceneBuilder, Does.Contain("chr_kara_necmi_portrait_neutral"));
            Assert.That(sceneBuilder, Does.Contain("chr_kara_necmi_portrait_teasing"));
            Assert.That(sceneBuilder, Does.Contain("chr_kara_necmi_portrait_serious"));
            string street = File.ReadAllText(GeneratorPath("SceneBuilder.Street.cs"));
            Assert.That(street, Does.Contain("chr_kara_necmi_fullbody_teasing_a"));
            Assert.That(modals, Does.Contain("chr_kara_necmi_portrait_serious"));
        }
    }
}
