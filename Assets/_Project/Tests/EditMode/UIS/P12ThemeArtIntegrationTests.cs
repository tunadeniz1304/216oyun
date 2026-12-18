using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;
using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests
{
    /// <summary>
    /// INT-THEME (P12) PLAN v3 Theme/dekor kartı sanat entegrasyonu:
    /// ThemeKind → P12 tema kartı sprite eşlemesi (Tier 1 Coffeehouse,
    /// Tier 2 Neon Club, Tier 3 Palace Luxury), Retro Las Vegas / Automatic
    /// için fallback, normalize edilmiş 1024x768 opak RGBA PNG'ler ve
    /// alt %22 bilgi bandının sakinliği.
    /// </summary>
    public class P12ThemeArtIntegrationTests
    {
        private static readonly string[] ThemeKeys =
        {
            PlanPanelSkin.ThemeArtCoffeehouseKey,
            PlanPanelSkin.ThemeArtNeonClubKey,
            PlanPanelSkin.ThemeArtPalaceKey
        };

        private static string FindProjectRoot([CallerFilePath] string sourceFile = "")
        {
            string envRoot = Environment.GetEnvironmentVariable("HOUSE_EDGE_REPO_ROOT");
            if (!string.IsNullOrEmpty(envRoot)
                && File.Exists(Path.Combine(envRoot, "Assets", "_Project", "Art", "Generated",
                    "ui_plan_theme_card_coffeehouse_a.png")))
            {
                return envRoot;
            }
            var starts = new List<string>
            {
                Directory.GetCurrentDirectory(),
                AppContext.BaseDirectory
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
                    if (File.Exists(Path.Combine(candidate, "ui_plan_theme_card_coffeehouse_a.png")))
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
                int idx = lines[i].IndexOf("script:", StringComparison.Ordinal);
                if (idx < 0) continue;
                string value = lines[i].Substring(idx + "script:".Length).Trim();
                Assert.AreEqual(BuiltInTextureImporterScript, value,
                    key + " yalnız yerleşik TextureImporter script referansına izin verir: " + lines[i].Trim());
            }
        }

        private static string MetaGuid(string metaPath)
        {
            string[] lines = File.ReadAllLines(metaPath);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("guid: ", StringComparison.Ordinal))
                {
                    return lines[i].Substring(6).Trim();
                }
            }
            return "";
        }

        [Test]
        public void P12ThemeSpriteKeys_MapThemesToTierArtAndKeepFallback()
        {
            Assert.AreEqual("ui_plan_theme_card_coffeehouse_a", PlanPanelSkin.ThemeArtCoffeehouseKey);
            Assert.AreEqual("ui_plan_theme_card_neonclub_a", PlanPanelSkin.ThemeArtNeonClubKey);
            Assert.AreEqual("ui_plan_theme_card_palace_a", PlanPanelSkin.ThemeArtPalaceKey);
            Assert.AreEqual(4f / 3f, PlanPanelSkin.ThemeArtAspect, 0.0001f);

            // Tier 1-3 eşlemesi (ThemeKind).
            Assert.AreEqual(PlanPanelSkin.ThemeArtCoffeehouseKey,
                PlanPanelSkin.ThemeArtSpriteKey(ThemeKind.Coffeehouse));
            Assert.AreEqual(PlanPanelSkin.ThemeArtNeonClubKey,
                PlanPanelSkin.ThemeArtSpriteKey(ThemeKind.NeonClub));
            Assert.AreEqual(PlanPanelSkin.ThemeArtPalaceKey,
                PlanPanelSkin.ThemeArtSpriteKey(ThemeKind.PalaceLuxury));

            // ART18-06: Automatic/Retro Las Vegas anahtarları P13 kartları için
            // bağlıdır; dosya/bağlama yoksa ResolveThemeArtSprite null döner ve
            // prosedürel önizleme fallback'i korunur. Bilinmeyen tema hâlâ "".
            Assert.AreEqual(PlanPanelSkin.ThemeArtAutomaticKey,
                PlanPanelSkin.ThemeArtSpriteKey(ThemeKind.None));
            Assert.AreEqual(PlanPanelSkin.ThemeArtVegasKey,
                PlanPanelSkin.ThemeArtSpriteKey(ThemeKind.RetroLasVegas));
            Assert.AreEqual("", PlanPanelSkin.ThemeArtSpriteKey((ThemeKind)99));
            StringAssert.Contains("automatic", PlanPanelSkin.ThemeArtAutomaticKey);
            StringAssert.Contains("vegas", PlanPanelSkin.ThemeArtVegasKey);

            // Kart başlığından aynı eşleme (View/Controller başlık yolu).
            Assert.AreEqual(PlanPanelSkin.ThemeArtCoffeehouseKey,
                PlanPanelSkin.ThemeArtSpriteKeyForTitle("Theme: Coffeehouse"));
            Assert.AreEqual(PlanPanelSkin.ThemeArtNeonClubKey,
                PlanPanelSkin.ThemeArtSpriteKeyForTitle("Theme: Neon Club"));
            Assert.AreEqual(PlanPanelSkin.ThemeArtPalaceKey,
                PlanPanelSkin.ThemeArtSpriteKeyForTitle("Theme: Palace Luxury"));
            Assert.AreEqual(PlanPanelSkin.ThemeArtAutomaticKey,
                PlanPanelSkin.ThemeArtSpriteKeyForTitle("Theme: Automatic"));
            Assert.AreEqual(PlanPanelSkin.ThemeArtVegasKey,
                PlanPanelSkin.ThemeArtSpriteKeyForTitle("Theme: Retro Las Vegas"));
            Assert.AreEqual("", PlanPanelSkin.ThemeArtSpriteKeyForTitle(null));

            // Mevcut prosedürel fallback anahtarları ve paletleri korunur.
            Assert.AreEqual("coffeehouse", BuildCatalogRules.ThemePreviewKey("Theme: Coffeehouse"));
            Assert.AreEqual("neonclub", BuildCatalogRules.ThemePreviewKey("Theme: Neon Club"));
            Assert.AreEqual("palace", BuildCatalogRules.ThemePreviewKey("Theme: Palace Luxury"));
            Assert.AreEqual("vegas", BuildCatalogRules.ThemePreviewKey("Theme: Retro Las Vegas"));
            Assert.AreEqual("automatic", BuildCatalogRules.ThemePreviewKey("Theme: Automatic"));
            Assert.AreEqual(PlanPanelSkin.ThemeArtVegasKey, PlanPanelSkin.ThemeArtSpriteKeyForPreviewKey("vegas"));
            Assert.AreEqual(PlanPanelSkin.ThemeArtAutomaticKey,
                PlanPanelSkin.ThemeArtSpriteKeyForPreviewKey("automatic"));
        }

        [Test]
        public void P12ThemeCards_AreNormalizedTo1024x768OpaqueRgbaPng()
        {
            var guids = new HashSet<string>();
            for (int i = 0; i < ThemeKeys.Length; i++)
            {
                string key = ThemeKeys[i];
                string path = Path.Combine(GeneratedDir, key + ".png");
                Assert.IsTrue(File.Exists(path), "PNG yok: " + path);
                Assert.Greater(new FileInfo(path).Length, 200 * 1024, key + " placeholder değil");
                byte[] header = ReadPngHeader(path);
                Assert.AreEqual(1024, PngWidth(header), key + " genişlik");
                Assert.AreEqual(768, PngHeight(header), key + " yükseklik");
                Assert.AreEqual(6, header[25], key + " RGBA olmalı");

                string metaPath = path + ".meta";
                Assert.IsTrue(File.Exists(metaPath), key + " .meta yok");
                string meta = File.ReadAllText(metaPath);
                Assert.That(meta, Does.Contain("textureType: 8"), key + " sprite import");
                Assert.That(meta, Does.Contain("spriteMode: 1"), key + " Single sprite");
                Assert.That(meta, Does.Contain("alphaIsTransparency: 1"), key + " alfa");
                Assert.That(meta, Does.Contain("enableMipMap: 0"), key + " mipmap kapalı");
                AssertNoForeignImporterScript(meta, key);
                string guid = MetaGuid(metaPath);
                Assert.AreEqual(32, guid.Length, key + " GUID uzunluğu");
                Assert.IsTrue(guids.Add(guid), key + " GUID benzersiz olmalı");
            }
        }

        [Test]
        public void P12ThemeCards_HaveCalmBottomInfoBandForOverlayText()
        {
            for (int i = 0; i < ThemeKeys.Length; i++)
            {
                string key = ThemeKeys[i];
                PngImage image = DecodePngRgba(Path.Combine(GeneratedDir, key + ".png"));
                Assert.AreEqual(1024, image.Width, key + " genişlik");
                Assert.AreEqual(768, image.Height, key + " yükseklik");

                bool opaque = true;
                for (int p = 3; p < image.Rgba.Length; p += 4)
                {
                    if (image.Rgba[p] != 255)
                    {
                        opaque = false;
                        break;
                    }
                }
                Assert.IsTrue(opaque, key + " tamamen opak (alfa 255) olmalı");

                double bandMean, bandStd;
                ComputeBand(image, 0.78f, out bandMean, out bandStd);
                double textMean, textStd;
                ComputeBand(image, 0.84f, out textMean, out textStd);
                Assert.That(bandMean, Is.InRange(15.0, 60.0), key + " alt %22 bant koyu/okunur");
                Assert.LessOrEqual(bandStd, 10.0, key + " alt %22 bant sakin (düşük kontrast)");
                Assert.That(textMean, Is.InRange(15.0, 55.0), key + " alt %16 metin alanı koyu");
                Assert.LessOrEqual(textStd, 2.0, key + " alt %16 metin alanı tek düze");
            }
        }

        private class PngImage
        {
            public int Width;
            public int Height;
            public byte[] Rgba;
        }

        private static void ComputeBand(PngImage img, float startFraction, out double mean, out double std)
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

        /// <summary>8-bit RGBA, aralıksız PNG çözücü (harici görüntü kütüphanesi yok).</summary>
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
            Assert.AreEqual(8, bitDepth, "PNG bit derinliği");
            Assert.AreEqual(6, colorType, "PNG renk tipi RGBA");
            Assert.AreEqual(0, interlace, "PNG aralıksız");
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
    }
}
