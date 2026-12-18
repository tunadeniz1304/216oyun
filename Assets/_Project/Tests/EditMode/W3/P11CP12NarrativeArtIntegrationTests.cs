using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.W3
{
    /// <summary>
    /// INT-NEWS (P11C + P12) gazete sablonlari, ara sahne 2/3-3/3 illüstrasyonlari
    /// ve gazete halftone haber fotograflari entegrasyon testleri:
    /// - 1152x1536 RGBA sablon A/B (2% kagit kenar payi, B bos foto alani), 3:4 sayfa.
    /// - 1920x1080 opak ara sahne 2/3 ve 3/3, sayfa sirasi 1/3 -> 2/3 -> 3/3.
    /// - 1200x800 3:2 opak P12 haber fotograflari ve olay -> foto eslemesi.
    /// </summary>
    public class P11CP12NarrativeArtIntegrationTests
    {
        private static readonly string[] TemplateKeys =
        {
            "ui_newspaper_blank_a",
            "ui_newspaper_blank_b"
        };

        private static readonly string[] CutscenePageKeys =
        {
            CutscenePlayer.OpeningTier1Page2Key,
            CutscenePlayer.OpeningTier1Page3Key
        };

        private static readonly string[] PhotoKeys =
        {
            NewspaperPanel.PhotoHarborSpriteKey,
            NewspaperPanel.PhotoRivalSpriteKey,
            NewspaperPanel.PhotoRaidSpriteKey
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
            var starts = new List<string> { Directory.GetCurrentDirectory(), AppContext.BaseDirectory };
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

        private static void AssertSpriteMeta(string key, HashSet<string> guids)
        {
            string metaPath = Path.Combine(GeneratedDir, key + ".png.meta");
            Assert.IsTrue(File.Exists(metaPath), key + " .meta yok");
            string meta = File.ReadAllText(metaPath);
            Assert.That(meta, Does.Contain("textureType: 8"), key + " sprite import");
            Assert.That(meta, Does.Contain("spriteMode: 1"), key + " Single sprite");
            Assert.That(meta, Does.Contain("alphaIsTransparency: 1"), key + " alfa");
            Assert.That(meta, Does.Contain("enableMipMap: 0"), key + " mipmap kapali");
            AssertNoForeignImporterScript(meta, key);
            string guid = MetaGuid(metaPath);
            Assert.AreEqual(32, guid.Length, key + " GUID uzunlugu");
            Assert.IsTrue(guids.Add(guid), key + " GUID benzersiz olmali");
        }

        private static double MeanLuma(PngImage image, int x0, int y0, int x1, int y1)
        {
            double sum = 0.0;
            long count = 0;
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    int idx = (y * image.Width + x) * 4;
                    sum += 0.299 * image.Rgba[idx]
                        + 0.587 * image.Rgba[idx + 1]
                        + 0.114 * image.Rgba[idx + 2];
                    count++;
                }
            }
            return sum / count;
        }

        [Test]
        public void TemplateSelection_UsesP11CBlankKeysAndKeepsLegacyRejection()
        {
            Assert.AreEqual("ui_newspaper_blank_a", NewspaperPanel.TemplateSpriteKey);
            Assert.AreEqual("ui_newspaper_blank_b", NewspaperPanel.TemplateVariantSpriteKey);
            Assert.AreEqual("ui_newspaper_blank_a", NewspaperPanel.ResolveTemplateKey(false));
            Assert.AreEqual("ui_newspaper_blank_b", NewspaperPanel.ResolveTemplateKey(true));

            Assert.IsTrue(NewspaperPanel.IsUsableTemplateSpriteName("ui_newspaper_blank_a", "ui_newspaper_blank_a"));
            Assert.IsTrue(NewspaperPanel.IsUsableTemplateSpriteName("ui_newspaper_blank_b", "ui_newspaper_blank_b"));
            Assert.IsTrue(NewspaperPanel.IsUsableTemplateSpriteName("ui_newspaper_blank_a_0", null));
            Assert.IsTrue(NewspaperPanel.IsUsableTemplateSpriteName(null, "ui_newspaper_template_a"));
            Assert.IsTrue(NewspaperPanel.IsUsableTemplateSpriteName("ui_newspaper_template_a", null));

            Assert.IsFalse(NewspaperPanel.IsUsableTemplateSpriteName("ui_newspaper_template", "ui_newspaper_template"));
            Assert.IsFalse(NewspaperPanel.IsUsableTemplateSpriteName("ui_newspaper_template_0", "ui_newspaper_template"));
            Assert.IsFalse(NewspaperPanel.IsUsableTemplateSpriteName("ui_newspaper_blank_c", "ui_newspaper_blank_c"));
            Assert.IsFalse(NewspaperPanel.IsUsableTemplateSpriteName(null, null));

            Assert.AreEqual(3f / 4f, NewspaperPanel.SheetWidth / NewspaperPanel.SheetHeight, 0.0005f);
            Assert.AreEqual(1.5f, NewspaperPanel.PhotoAspect, 0.0001f);
        }

        [Test]
        public void P11CTemplates_Are1152x1536RgbaWithSafeMarginsAndBHasBlankPhotoArea()
        {
            var guids = new HashSet<string>();
            for (int i = 0; i < TemplateKeys.Length; i++)
            {
                string key = TemplateKeys[i];
                string path = Path.Combine(GeneratedDir, key + ".png");
                Assert.IsTrue(File.Exists(path), "PNG yok: " + path);
                Assert.Greater(new FileInfo(path).Length, 200 * 1024, key + " placeholder degil");
                PngImage image = DecodePngRgba(path);
                Assert.AreEqual(1152, image.Width, key + " genislik");
                Assert.AreEqual(1536, image.Height, key + " yukseklik");
                AssertSpriteMeta(key, guids);

                // Dis kenar/kenar payi transparan, kagit opak ve ~%96 alani dolduruyor.
                Assert.AreEqual(0, image.AlphaAt(0, 0), key + " sol-ust kose transparan olmali");
                Assert.AreEqual(0, image.AlphaAt(image.Width - 1, image.Height - 1), key + " sag-alt kose transparan");
                Assert.AreEqual(255, image.AlphaAt(image.Width / 2, image.Height / 2), key + " kagit opak");
                int minX = image.Width;
                int minY = image.Height;
                int maxX = -1;
                int maxY = -1;
                int opaque = 0;
                int samples = 0;
                for (int y = 0; y < image.Height; y += 2)
                {
                    for (int x = 0; x < image.Width; x += 2)
                    {
                        if (image.AlphaAt(x, y) >= 128)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                        if (image.AlphaAt(x, y) >= 250) opaque++;
                        samples++;
                    }
                }
                Assert.GreaterOrEqual(minX, (int)(image.Width * 0.015f), key + " sol kenar payi ~%2");
                Assert.LessOrEqual(maxX, (int)(image.Width * 0.985f), key + " sag kenar payi ~%2");
                Assert.GreaterOrEqual(minY, (int)(image.Height * 0.015f), key + " ust kenar payi ~%2");
                Assert.LessOrEqual(maxY, (int)(image.Height * 0.985f), key + " alt kenar payi ~%2");
                double opaqueRatio = opaque / (double)samples;
                Assert.That(opaqueRatio, Is.GreaterThan(0.85), key + " kagit tuvali ~%96 dolduracak kadar buyuk olmali");
            }

            // B sablonunun eski koyu sepya halftone foto alani bos krem kagida cevrildi.
            PngImage b = DecodePngRgba(Path.Combine(GeneratedDir, "ui_newspaper_blank_b.png"));
            double photoLuma = MeanLuma(b, 400, 680, 520, 840);
            Assert.Greater(photoLuma, 205.0, "B sablonu genis foto alani bos krem kagit olmali (koyu doku kalmamali).");
            Assert.Less(photoLuma, 250.0, "B foto alani kagit tonunda kalmali.");
        }

        [Test]
        public void P11CCutsceneFrames_Are1920x1080OpaqueAndMapToOpeningNightPages()
        {
            Assert.AreEqual("cut_opening_night_tier1", CutscenePlayer.OpeningTier1FrameKeyForPage(0));
            Assert.AreEqual("cut_opening_night_tier1_2", CutscenePlayer.OpeningTier1FrameKeyForPage(1));
            Assert.AreEqual("cut_opening_night_tier1_3", CutscenePlayer.OpeningTier1FrameKeyForPage(2));
            Assert.AreEqual("", CutscenePlayer.OpeningTier1FrameKeyForPage(-1));
            Assert.AreEqual("", CutscenePlayer.OpeningTier1FrameKeyForPage(3));

            CutsceneEntry entry = NarrativeCatalog.CreateDefaults().FindCutscene("first_opening");
            Assert.IsNotNull(entry);
            Assert.AreEqual(3, entry.Frames.Count, "Opening Night 3 kare olmali.");
            for (int i = 0; i < entry.Frames.Count; i++)
            {
                Assert.AreEqual(CutscenePlayer.OpeningTier1FrameKeyForPage(i), entry.Frames[i].ImageId,
                    "Opening Night kare " + (i + 1) + " illüstrasyon anahtari.");
            }

            var session = new CutsceneSession();
            session.Play(entry);
            Assert.AreEqual("1 / 3", session.ProgressText);
            Assert.AreEqual("cut_opening_night_tier1", session.CurrentFrame.ImageId);
            Assert.IsTrue(session.Advance());
            Assert.AreEqual("2 / 3", session.ProgressText);
            Assert.AreEqual("cut_opening_night_tier1_2", session.CurrentFrame.ImageId);
            Assert.IsTrue(session.Advance());
            Assert.AreEqual("3 / 3", session.ProgressText);
            Assert.AreEqual("cut_opening_night_tier1_3", session.CurrentFrame.ImageId);
            Assert.IsTrue(session.Advance());
            Assert.IsTrue(session.IsFinished);

            var guids = new HashSet<string>();
            for (int i = 0; i < CutscenePageKeys.Length; i++)
            {
                string key = CutscenePageKeys[i];
                string path = Path.Combine(GeneratedDir, key + ".png");
                Assert.IsTrue(File.Exists(path), "PNG yok: " + path);
                Assert.Greater(new FileInfo(path).Length, 1024 * 1024, key + " placeholder degil");
                PngImage image = DecodePngRgba(path);
                Assert.AreEqual(1920, image.Width, key + " genislik");
                Assert.AreEqual(1080, image.Height, key + " yukseklik");
                Assert.IsTrue(image.IsOpaque(), key + " tam kanama opak olmali");
                AssertSpriteMeta(key, guids);
            }
        }

        [Test]
        public void P12NewspaperPhotos_Are1200x800ThreeByTwoOpaqueAndMappedToEntries()
        {
            Assert.AreEqual(NewspaperPanel.PhotoHarborSpriteKey, NewspaperPanel.PhotoKeyForEntry("first_venue"));
            Assert.AreEqual(NewspaperPanel.PhotoHarborSpriteKey, NewspaperPanel.PhotoKeyForEntry("rank_one"));
            Assert.AreEqual(NewspaperPanel.PhotoHarborSpriteKey, NewspaperPanel.PhotoKeyForEntry("foreclosure"));
            Assert.AreEqual(NewspaperPanel.PhotoRivalSpriteKey, NewspaperPanel.PhotoKeyForEntry("rank_changed"));
            Assert.AreEqual(NewspaperPanel.PhotoRivalSpriteKey, NewspaperPanel.PhotoKeyForEntry("big_jackpot"));
            Assert.AreEqual(NewspaperPanel.PhotoRaidSpriteKey, NewspaperPanel.PhotoKeyForEntry("raid"));
            Assert.AreEqual(NewspaperPanel.PhotoHarborSpriteKey, NewspaperPanel.PhotoKeyForEntry(""));
            Assert.AreEqual(NewspaperPanel.PhotoHarborSpriteKey, NewspaperPanel.PhotoKeyForEntry(null));

            var keysByEntry = new HashSet<string>();
            foreach (string id in new[] { "first_venue", "rank_changed", "rank_one", "raid", "big_jackpot", "foreclosure" })
            {
                keysByEntry.Add(NewspaperPanel.PhotoKeyForEntry(id));
            }
            CollectionAssert.AreEquivalent(PhotoKeys, keysByEntry, "Uc P12 haber fotografi da en az bir olayda kullanilmali.");

            var guids = new HashSet<string>();
            for (int i = 0; i < PhotoKeys.Length; i++)
            {
                string key = PhotoKeys[i];
                string path = Path.Combine(GeneratedDir, key + ".png");
                Assert.IsTrue(File.Exists(path), "PNG yok: " + path);
                Assert.Greater(new FileInfo(path).Length, 200 * 1024, key + " placeholder degil");
                PngImage image = DecodePngRgba(path);
                Assert.AreEqual(1200, image.Width, key + " genislik");
                Assert.AreEqual(800, image.Height, key + " yukseklik");
                Assert.IsTrue(image.IsOpaque(), key + " halftone foto opak olmali");
                AssertSpriteMeta(key, guids);
            }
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

            public bool IsOpaque()
            {
                for (int i = 3; i < Rgba.Length; i += 4)
                {
                    if (Rgba[i] != 255) return false;
                }
                return true;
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
    }
}
