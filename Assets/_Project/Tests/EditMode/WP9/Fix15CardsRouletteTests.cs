using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// FIX-15 (r9): yüksek çözünürlüklü kart yüzleri (52 kart 256x360 RGBA + 13x4
    /// atlas), 10 kartının "10" ve 10 pip doğruluğu, rulet seçili bahis etiketi
    /// (RED/BLACK/EVEN...), LAST NUMBERS geçmişinin spin oturumları arasında
    /// korunması ve blackjack kart/etiket yerleşimi.
    /// </summary>
    [TestFixture]
    public class Fix15CardsRouletteTests
    {
        private static readonly string[] SuitWords = { "spades", "hearts", "diamonds", "clubs" };
        private static readonly Suit[] SuitEnums = { Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs };
        private static readonly string[] RankTokens = { "A", "02", "03", "04", "05", "06", "07", "08", "09", "10", "J", "Q", "K" };
        private const int CardW = 256;
        private const int CardH = 360;
        private const int AtlasCols = 13;
        private const int AtlasRows = 4;

        private static string RepoRoot { get { return EventsTestHelpers.FindRepoRoot(); } }
        private static string CardsDir { get { return Path.Combine(RepoRoot, "Assets", "_Project", "Art", "Cards"); } }
        private static string AtlasPath { get { return Path.Combine(RepoRoot, "tools", "art", "cards", "card_faces_atlas_a.png"); } }

        // ------------------------------------------------------------ PNG çözücü (RGBA8, deflate)

        private sealed class PngImage
        {
            public int Width;
            public int Height;
            public byte[] Rgba;

            public int Alpha(int x, int y) { return Rgba[(y * Width + x) * 4 + 3]; }
            public int R(int x, int y) { return Rgba[(y * Width + x) * 4]; }
            public int G(int x, int y) { return Rgba[(y * Width + x) * 4 + 1]; }
            public int B(int x, int y) { return Rgba[(y * Width + x) * 4 + 2]; }

            public bool IsRed(int x, int y)
            {
                return Alpha(x, y) > 200 && R(x, y) > 150 && G(x, y) < 110 && B(x, y) < 110;
            }

            public bool IsInk(int x, int y)
            {
                return Alpha(x, y) > 200 && R(x, y) < 90 && G(x, y) < 90 && B(x, y) < 95;
            }

            /// <summary>Krem zemin/kenar çizgisinden uzak (glif) maskesi; renkten bağımsız.</summary>
            public bool IsGlyph(int x, int y)
            {
                if (Alpha(x, y) <= 128) return false;
                int dr = Math.Abs(R(x, y) - 250);
                int dg = Math.Abs(G(x, y) - 246);
                int db = Math.Abs(B(x, y) - 236);
                int d = Math.Max(dr, Math.Max(dg, db));
                return d > 60;
            }
        }

        private static int ReadIntBE(byte[] data, int offset)
        {
            return (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
        }

        private static PngImage LoadPng(string path)
        {
            byte[] data = File.ReadAllBytes(path);
            Assert.Greater(data.Length, 8, "PNG çok küçük: " + path);
            byte[] sig = { 137, 80, 78, 71, 13, 10, 26, 10 };
            for (int i = 0; i < sig.Length; i++) Assert.AreEqual(sig[i], data[i], "PNG imzası: " + path);

            int width = 0, height = 0, bitDepth = 0, colorType = 0, interlace = 0;
            var idat = new MemoryStream();
            int pos = 8;
            while (pos + 8 <= data.Length)
            {
                int len = ReadIntBE(data, pos);
                string type = Encoding.ASCII.GetString(data, pos + 4, 4);
                int start = pos + 8;
                if (type == "IHDR")
                {
                    width = ReadIntBE(data, start);
                    height = ReadIntBE(data, start + 4);
                    bitDepth = data[start + 8];
                    colorType = data[start + 9];
                    interlace = data[start + 12];
                }
                else if (type == "IDAT")
                {
                    idat.Write(data, start, len);
                }
                else if (type == "IEND")
                {
                    break;
                }
                pos = start + len + 4;
            }
            Assert.AreEqual(8, bitDepth, "PNG bit derinliği 8 olmalı: " + path);
            Assert.AreEqual(6, colorType, "PNG RGBA (colorType 6) olmalı: " + path);
            Assert.AreEqual(0, interlace, "PNG interlaced olmamalı: " + path);

            byte[] z = idat.ToArray();
            Assert.Greater(z.Length, 6, "IDAT boş: " + path);
            byte[] raw;
            // zlib başlığı 2 bayt + adler32 4 bayt; DeflateStream ham deflate akışını açar.
            using (var ms = new MemoryStream(z, 2, z.Length - 6))
            using (var ds = new DeflateStream(ms, CompressionMode.Decompress))
            using (var outMs = new MemoryStream())
            {
                ds.CopyTo(outMs);
                raw = outMs.ToArray();
            }
            const int bpp = 4;
            int stride = width * bpp;
            Assert.GreaterOrEqual(raw.Length, (stride + 1) * height, "PNG veri uzunluğu: " + path);
            byte[] rgba = new byte[stride * height];
            int src = 0;
            for (int y = 0; y < height; y++)
            {
                int filter = raw[src++];
                int row = y * stride;
                int prev = (y - 1) * stride;
                for (int x = 0; x < stride; x++)
                {
                    int cur = raw[src + x];
                    int a = x >= bpp ? rgba[row + x - bpp] : 0;
                    int b = y > 0 ? rgba[prev + x] : 0;
                    int c = (x >= bpp && y > 0) ? rgba[prev + x - bpp] : 0;
                    int val;
                    switch (filter)
                    {
                        case 0: val = cur; break;
                        case 1: val = cur + a; break;
                        case 2: val = cur + b; break;
                        case 3: val = cur + ((a + b) >> 1); break;
                        case 4:
                            int p = a + b - c;
                            int pa = Math.Abs(p - a);
                            int pb = Math.Abs(p - b);
                            int pc = Math.Abs(p - c);
                            int pr = (pa <= pb && pa <= pc) ? a : (pb <= pc ? b : c);
                            val = cur + pr;
                            break;
                        default:
                            Assert.Fail("Bilinmeyen PNG filtresi " + filter + ": " + path);
                            val = 0;
                            break;
                    }
                    rgba[row + x] = (byte)(val & 0xFF);
                }
                src += stride;
            }
            return new PngImage { Width = width, Height = height, Rgba = rgba };
        }

        // ------------------------------------------------------------ maskeler / bileşenler

        private struct MaskResult
        {
            public int Count;
            public int LargestWidth;
            public bool[] Mask;
        }

        private static bool GlyphMask(PngImage p, int x, int y) { return p.IsGlyph(x, y); }
        private static bool SuitColorMask(PngImage p, int x, int y, bool redSuit)
        {
            return redSuit ? p.IsRed(x, y) : p.IsInk(x, y);
        }

        /// <summary>Dikdörtgen bölgede 4-komşulu bileşenleri sayar (minPixels altı gürültü).</summary>
        private static MaskResult AnalyzeRegion(PngImage p, int x0, int y0, int x1, int y1,
            Func<PngImage, int, int, bool> mask)
        {
            int w = x1 - x0;
            int h = y1 - y0;
            bool[] m = new bool[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    m[y * w + x] = mask(p, x0 + x, y0 + y);

            bool[] seen = new bool[w * h];
            int count = 0;
            int largestW = 0;
            var queue = new Queue<int>();
            for (int start = 0; start < m.Length; start++)
            {
                if (!m[start] || seen[start]) continue;
                queue.Clear();
                queue.Enqueue(start);
                seen[start] = true;
                int size = 0, minX = int.MaxValue, maxX = -1;
                while (queue.Count > 0)
                {
                    int idx = queue.Dequeue();
                    int cx = idx % w;
                    int cy = idx / w;
                    size++;
                    if (cx < minX) minX = cx;
                    if (cx > maxX) maxX = cx;
                    if (cx > 0) { int n = idx - 1; if (m[n] && !seen[n]) { seen[n] = true; queue.Enqueue(n); } }
                    if (cx < w - 1) { int n = idx + 1; if (m[n] && !seen[n]) { seen[n] = true; queue.Enqueue(n); } }
                    if (cy > 0) { int n = idx - w; if (m[n] && !seen[n]) { seen[n] = true; queue.Enqueue(n); } }
                    if (cy < h - 1) { int n = idx + w; if (m[n] && !seen[n]) { seen[n] = true; queue.Enqueue(n); } }
                }
                if (size >= 25)
                {
                    count++;
                    int width = maxX - minX + 1;
                    if (width > largestW) largestW = width;
                }
            }
            return new MaskResult { Count = count, LargestWidth = largestW, Mask = m };
        }

        private static int MaskDiff(bool[] a, bool[] b)
        {
            Assert.AreEqual(a.Length, b.Length);
            int diff = 0;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) diff++;
            return diff;
        }

        private static string CardPath(Suit suit, int rank)
        {
            string key = MiniGameVisualPlanner.CardSpriteKey(rank, suit);
            return Path.Combine(CardsDir, key + ".png");
        }

        // ------------------------------------------------------------ 1) 52 kart dosyası + meta

        [Test]
        public void Cards_All52Exist_256x360Rgba_WithCleanImportMeta()
        {
            int checkedCards = 0;
            for (int s = 0; s < SuitEnums.Length; s++)
            {
                for (int rank = 1; rank <= 13; rank++)
                {
                    string path = CardPath(SuitEnums[s], rank);
                    Assert.IsTrue(File.Exists(path), "Kart dosyası yok: " + path);
                    // Planlayıcı adı dosya adıyla birebir: card_<suit>_<token>
                    Assert.AreEqual("card_" + SuitWords[s] + "_" + RankTokens[rank - 1] + ".png",
                        Path.GetFileName(path), "Kart adı/rank eşlemesi");

                    var info = new FileInfo(path);
                    Assert.Greater(info.Length, 6000, "Kart PNG çok küçük (boş/placeholder): " + path);
                    PngImage png = LoadPng(path);
                    Assert.AreEqual(CardW, png.Width, "Kart genişliği: " + Path.GetFileName(path));
                    Assert.AreEqual(CardH, png.Height, "Kart yüksekliği: " + Path.GetFileName(path));
                    // Köşeler şeffaf (yuvarlatılmış kart), gövde opak krem.
                    Assert.AreEqual(0, png.Alpha(0, 0), "Sol üst köşe şeffaf: " + path);
                    Assert.AreEqual(0, png.Alpha(CardW - 1, 0), "Sağ üst köşe şeffaf: " + path);
                    Assert.AreEqual(0, png.Alpha(0, CardH - 1), "Sol alt köşe şeffaf: " + path);
                    Assert.AreEqual(0, png.Alpha(CardW - 1, CardH - 1), "Sağ alt köşe şeffaf: " + path);
                    Assert.AreEqual(255, png.Alpha(CardW / 2, 20), "Kart yüzü opak: " + path);
                    // Koyu #29202B kontur üst kenarda mevcut.
                    Assert.IsTrue(png.IsInk(CardW / 2, 5), "Koyu kontur eksik: " + path);

                    // Meta: GUID korunmuş, rect 256x360, bilinear, mipmap kapalı.
                    string metaPath = path + ".meta";
                    Assert.IsTrue(File.Exists(metaPath), "Meta yok: " + metaPath);
                    string meta = File.ReadAllText(metaPath);
                    StringAssert.Contains("width: " + CardW, meta, "Meta sprite genişliği: " + metaPath);
                    StringAssert.Contains("height: " + CardH, meta, "Meta sprite yüksekliği: " + metaPath);
                    StringAssert.Contains("enableMipMap: 0", meta, "Mipmap kapalı olmalı: " + metaPath);
                    StringAssert.Contains("filterMode: 1", meta, "Bilinear filtre olmalı: " + metaPath);
                    StringAssert.Contains("spriteMeshType: 0", meta, "FullRect mesh olmalı: " + metaPath);
                    StringAssert.Contains("alphaIsTransparency: 1", meta, "Alfa saydamlık: " + metaPath);
                    checkedCards++;
                }
            }
            Assert.AreEqual(52, checkedCards, "52 kartın tamamı doğrulanmalı");
        }

        [Test]
        public void Cards_All52_RankAndSuitGlyphsMatchFileNames()
        {
            var suitSignatures = new Dictionary<string, bool[]>();
            var tokenMasks = new List<KeyValuePair<string, bool[]>>();
            int maxSingleDigitWidth = 0;
            int tenWidth = 0;

            for (int s = 0; s < SuitEnums.Length; s++)
            {
                string suitWord = SuitWords[s];
                bool redSuit = suitWord == "hearts" || suitWord == "diamonds";
                bool[] suitBase = null;

                for (int rank = 1; rank <= 13; rank++)
                {
                    string token = RankTokens[rank - 1];
                    string path = CardPath(SuitEnums[s], rank);
                    PngImage png = LoadPng(path);

                    // --- Suit rengi: kupa/karo kırmızı, maça/sinek koyu; yanlış renk yok.
                    int redPixels = 0, inkPixels = 0;
                    for (int y = 0; y < CardH; y += 2)
                    {
                        for (int x = 0; x < CardW; x += 2)
                        {
                            if (png.IsRed(x, y)) redPixels++;
                            else if (png.IsInk(x, y)) inkPixels++;
                        }
                    }
                    if (redSuit)
                    {
                        Assert.Greater(redPixels, 900, suitWord + " " + token + ": kırmızı suit pikselleri yok");
                    }
                    else
                    {
                        Assert.AreEqual(0, redPixels, suitWord + " " + token + ": siyah suit kartında kırmızı piksel var");
                        Assert.Greater(inkPixels, 900, suitWord + " " + token + ": koyu suit pikselleri yok");
                    }

                    // --- Köşe suit pip şekli (x 20..54, y 74..106) aynı suit için tüm rank'larda aynı.
                    MaskResult cornerSuit = AnalyzeRegion(png, 20, 74, 54, 106, GlyphMask);
                    Assert.Greater(cornerSuit.Count, 0, suitWord + " " + token + ": köşe suit pipsi yok");
                    if (suitBase == null) suitBase = cornerSuit.Mask;
                    else Assert.LessOrEqual(MaskDiff(suitBase, cornerSuit.Mask), 6,
                        suitWord + " " + token + ": köşe suit şekli suit ile tutarsız");

                    // --- Köşe rank glifi (x 14..57, y 22..70): token başına tüm suit'lerde aynı şekil.
                    MaskResult rankGlyph = AnalyzeRegion(png, 14, 22, 57, 70, GlyphMask);
                    Assert.Greater(rankGlyph.Count, 0, suitWord + " " + token + ": köşe rank glifi yok");
                    if (s == 0) tokenMasks.Add(new KeyValuePair<string, bool[]>(token, rankGlyph.Mask));
                    else
                    {
                        bool[] reference = null;
                        for (int t = 0; t < tokenMasks.Count; t++)
                            if (tokenMasks[t].Key == token) { reference = tokenMasks[t].Value; break; }
                        Assert.IsNotNull(reference, "Rank referans maskesi yok: " + token);
                        Assert.LessOrEqual(MaskDiff(reference, rankGlyph.Mask), 8,
                            suitWord + " " + token + ": rank glifi diğer suit'lerle tutarsız");
                    }

                    if (rank == 10)
                    {
                        // "10" iki ayrı glif bileşeni ("1" ve "0"); ikisi de görünür, "0" tek başına değil.
                        Assert.AreEqual(2, rankGlyph.Count, suitWord + " 10: köşede '1' ve '0' iki ayrı glif olmalı");
                        int minX = int.MaxValue, maxX = -1;
                        for (int y = 0; y < 48; y++)
                            for (int x = 0; x < 43; x++)
                                if (rankGlyph.Mask[y * 43 + x]) { if (x < minX) minX = x; if (x > maxX) maxX = x; }
                        tenWidth = maxX - minX + 1;
                        Assert.GreaterOrEqual(tenWidth, 36, suitWord + " 10: '10' glif kutusu iki rakamı da içermeli");
                    }
                    else if (rank == 2 || rank == 5 || rank == 8)
                    {
                        int minX = int.MaxValue, maxX = -1;
                        for (int y = 0; y < 48; y++)
                            for (int x = 0; x < 43; x++)
                                if (rankGlyph.Mask[y * 43 + x]) { if (x < minX) minX = x; if (x > maxX) maxX = x; }
                        int w = maxX - minX + 1;
                        if (w > maxSingleDigitWidth) maxSingleDigitWidth = w;
                    }
                }
                suitSignatures[suitWord] = suitBase;
            }

            Assert.Greater(tenWidth, maxSingleDigitWidth + 8, "10 glifi tek rakamlardan belirgin geniş olmalı");

            // 13 rank birbirinden farklı; 4 suit birbirinden farklı.
            for (int i = 0; i < tokenMasks.Count; i++)
                for (int j = i + 1; j < tokenMasks.Count; j++)
                    Assert.Greater(MaskDiff(tokenMasks[i].Value, tokenMasks[j].Value), 12,
                        "Rank glifleri karışmış: " + tokenMasks[i].Key + " / " + tokenMasks[j].Key);
            for (int i = 0; i < SuitWords.Length; i++)
                for (int j = i + 1; j < SuitWords.Length; j++)
                    Assert.Greater(MaskDiff(suitSignatures[SuitWords[i]], suitSignatures[SuitWords[j]]), 15,
                        "Suit şekilleri karışmış: " + SuitWords[i] + " / " + SuitWords[j]);
        }

        [Test]
        public void Cards_PipCountsMatchRank_AndTenHasTenPips()
        {
            for (int s = 0; s < SuitEnums.Length; s++)
            {
                string suitWord = SuitWords[s];
                bool redSuit = suitWord == "hearts" || suitWord == "diamonds";
                for (int rank = 1; rank <= 10; rank++)
                {
                    PngImage png = LoadPng(CardPath(SuitEnums[s], rank));
                    // Orta PIP bölgesi: köşe indeksleri ve kontur dışarıda (x 56..200, y 72..290).
                    MaskResult region = AnalyzeRegion(png, 56, 72, 200, 290,
                        delegate(PngImage p, int x, int y) { return SuitColorMask(p, x, y, redSuit); });
                    Assert.AreEqual(rank, region.Count,
                        suitWord + " " + RankTokens[rank - 1] + ": pip sayısı " + region.Count + " (beklenen " + rank + ")");
                }

                // J/Q/K: madalyon/monogram — büyük suit renkli madalyon bileşeni.
                for (int rank = 11; rank <= 13; rank++)
                {
                    PngImage png = LoadPng(CardPath(SuitEnums[s], rank));
                    MaskResult region = AnalyzeRegion(png, 56, 72, 200, 290,
                        delegate(PngImage p, int x, int y) { return SuitColorMask(p, x, y, redSuit); });
                    Assert.GreaterOrEqual(region.Count, 3, suitWord + " " + RankTokens[rank - 1] + ": figür/monogram eksik");
                    Assert.GreaterOrEqual(region.LargestWidth, 78,
                        suitWord + " " + RankTokens[rank - 1] + ": madalyon monogramı çok küçük");
                }
            }

            // 10 kartı açıkça: 4 suitte de 10 ayrı pip (4x2 yan sütun + 2 orta).
            for (int s = 0; s < SuitEnums.Length; s++)
            {
                bool redSuit = SuitWords[s] == "hearts" || SuitWords[s] == "diamonds";
                PngImage png = LoadPng(CardPath(SuitEnums[s], 10));
                MaskResult region = AnalyzeRegion(png, 56, 72, 200, 290,
                    delegate(PngImage p, int x, int y) { return SuitColorMask(p, x, y, redSuit); });
                Assert.AreEqual(10, region.Count, SuitWords[s] + " 10: tam 10 pip olmalı");
            }
        }

        [Test]
        public void Cards_Atlas_Is13x4Grid_WithMatchingCells()
        {
            Assert.IsTrue(File.Exists(AtlasPath), "Kart atlası yok: " + AtlasPath);
            PngImage atlas = LoadPng(AtlasPath);
            Assert.AreEqual(AtlasCols * CardW, atlas.Width, "Atlas genişliği 13x256");
            Assert.AreEqual(AtlasRows * CardH, atlas.Height, "Atlas yüksekliği 4x360");

            for (int r = 0; r < AtlasRows; r++)
            {
                for (int c = 0; c < AtlasCols; c++)
                {
                    int rank = c + 1;
                    PngImage card = LoadPng(CardPath(SuitEnums[r], rank));
                    int mismatches = 0;
                    for (int y = 0; y < CardH; y++)
                    {
                        int cardRow = y * CardW * 4;
                        int atlasRow = ((r * CardH + y) * atlas.Width + c * CardW) * 4;
                        for (int x = 0; x < CardW * 4; x++)
                        {
                            if (atlas.Rgba[atlasRow + x] != card.Rgba[cardRow + x]) mismatches++;
                        }
                    }
                    Assert.AreEqual(0, mismatches,
                        "Atlas hücresi (" + r + "," + c + ") " + SuitWords[r] + " " + RankTokens[c] + " ile eşleşmiyor");
                }
            }
        }

        [Test]
        public void Cards_SpriteCandidates_HandleRank10AndUnitySuffix()
        {
            Assert.AreEqual("card_clubs_10", MiniGameVisualPlanner.CardSpriteKey(10, Suit.Clubs));
            Assert.AreEqual("10", MiniGameVisualPlanner.RankToken(10));
            Assert.AreEqual("02", MiniGameVisualPlanner.RankToken(2));
            var candidates = MiniGameVisualPlanner.CardSpriteCandidates(10, Suit.Clubs);
            Assert.AreEqual("card_clubs_10", candidates[0]);
            CollectionAssert.Contains(candidates, "card_clubs_10_0", "Unity '_0' sonek adayı olmalı");
            for (int i = 0; i < candidates.Count; i++)
            {
                Assert.AreEqual(candidates[i].ToLowerInvariant(), candidates[i], "Aday anahtar küçük harf olmalı");
            }
            var heartsTen = MiniGameVisualPlanner.CardSpriteCandidates(10, Suit.Hearts);
            Assert.AreEqual("card_hearts_10", heartsTen[0]);
            CollectionAssert.Contains(heartsTen, "card_hearts_10_0");
        }

        // ------------------------------------------------------------ 2) Rulet seçili bahis etiketi

        private static void AssertContrast(Color fg, Color bg, float min, string label)
        {
            float ratio = UiTheme.ContrastRatio(fg, bg);
            Assert.GreaterOrEqual(ratio, min, label + " kontrastı " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        [Test]
        public void Roulette_SelectedBetLabel_IsReadableDarkTextOnGold()
        {
            Assert.AreEqual("RED", MiniGameVisualPlanner.RouletteCellLabel("red"));
            Assert.AreEqual("BLACK", MiniGameVisualPlanner.RouletteCellLabel("BLACK"));
            Assert.AreEqual("EVEN", MiniGameVisualPlanner.RouletteCellLabel("even"));
            Assert.AreEqual("ODD", MiniGameVisualPlanner.RouletteCellLabel("odd"));
            Assert.AreEqual("1 TO 18", MiniGameVisualPlanner.RouletteCellLabel("low"));
            Assert.AreEqual("19 TO 36", MiniGameVisualPlanner.RouletteCellLabel("high"));
            Assert.AreEqual("1ST 12", MiniGameVisualPlanner.RouletteCellLabel("dozen1"));
            Assert.AreEqual("2ND 12", MiniGameVisualPlanner.RouletteCellLabel("dozen2"));
            Assert.AreEqual("3RD 12", MiniGameVisualPlanner.RouletteCellLabel("dozen3"));
            Assert.AreEqual("2:1", MiniGameVisualPlanner.RouletteCellLabel("column1"));
            Assert.AreEqual("2:1", MiniGameVisualPlanner.RouletteCellLabel("column2"));
            Assert.AreEqual("2:1", MiniGameVisualPlanner.RouletteCellLabel("column3"));
            Assert.AreEqual("0", MiniGameVisualPlanner.RouletteCellLabel("straight:0"));
            Assert.AreEqual("7", MiniGameVisualPlanner.RouletteCellLabel("7"));
            Assert.AreEqual("36", MiniGameVisualPlanner.RouletteCellLabel("straight:36"));
            Assert.AreEqual("", MiniGameVisualPlanner.RouletteCellLabel(""));

            // Çuhadaki tüm bahis kodları (49 hücre) etiketli; hiçbiri boş kalmaz.
            var codes = MiniGameVisualPlanner.AllRouletteBetCodes();
            Assert.AreEqual(49, codes.Count, "Rulet çuhası: 37 düz + 3 sütun + 3 düzine + 6 dış bahis");
            for (int i = 0; i < codes.Count; i++)
            {
                string label = MiniGameVisualPlanner.RouletteCellLabel(codes[i]);
                Assert.IsFalse(string.IsNullOrEmpty(label), "Rulet hücresi etiketsiz: " + codes[i]);
                Assert.LessOrEqual(label.Length, 8, "Etiket çok uzun: " + label);
                Assert.AreEqual(label, label.ToUpperInvariant(), "Etiket büyük harf: " + label);
            }

            // 16-18 px koyu metin; seçili hücre opak altın + amber çerçeve; kontrast >= 4.5.
            Assert.GreaterOrEqual(MiniGameVisualLayout.RouletteCellLabelFontSize, 16f);
            Assert.LessOrEqual(MiniGameVisualLayout.RouletteCellLabelFontSize, 18f);
            Color selectedFill = MiniGameUiStyle.CellHighlightColor(true);
            Assert.AreEqual(1f, selectedFill.a, 0.01f, "Seçili hücre opak altın kapsül olmalı (yazıyı örtmesin/okunsun)");
            Assert.AreEqual(0f, MiniGameUiStyle.CellHighlightColor(false).a, 0.001f);
            Assert.AreEqual(UiTheme.Amber300, MiniGameUiStyle.CellFrameColor(true), "Seçili hücre altın çerçeve");
            Color labelColor = MiniGameUiStyle.CellLabelColor;
            Assert.AreEqual(UiTheme.Ink900, labelColor);
            AssertContrast(labelColor, selectedFill, 4.5f, "seçili bahis etiketi (koyu metin / altın kapsül)");
        }

        [Test]
        public void Roulette_SelectedBetLabels_FitTheirCells()
        {
            // Çuha ızgarası 720x384 ekran px (tasarım 1240x660); hücre ölçüleri bu orandan.
            const float gridW = 720f, gridH = 384f, designW = 1240f, designH = 660f;
            float sx = gridW / designW, sy = gridH / designH;
            float fontSize = MiniGameVisualLayout.RouletteCellLabelFontSize;
            float lineH = fontSize * 1.32f;
            var codes = MiniGameVisualPlanner.AllRouletteBetCodes();
            for (int i = 0; i < codes.Count; i++)
            {
                string code = codes[i];
                string label = MiniGameVisualPlanner.RouletteCellLabel(code);
                float estW = label.Length * fontSize * 0.68f;
                float cellW, cellH;
                bool rotated = false;
                if (code.StartsWith("straight:")) { cellW = 88f * sx; cellH = 122f * sy; }
                else if (code.StartsWith("column")) { cellW = 54f * sx; cellH = 124f * sy; rotated = true; }
                else if (code.StartsWith("dozen")) { cellW = 360f * sx; cellH = 60f * sy; }
                else { cellW = ((1216f - 24f) / 6f) * sx; cellH = 58f * sy; }
                float availLength = rotated ? cellH : cellW;
                float availThickness = rotated ? cellW : cellH;
                Assert.LessOrEqual(estW, availLength - 6f, label + " (" + code + ") hücreye sığmıyor");
                Assert.LessOrEqual(lineH, availThickness, label + " (" + code + ") satır yüksekliği hücreye sığmıyor");
            }
        }

        [Test]
        public void Roulette_LastNumbers_KeepsHistoryAcrossSpinSessions()
        {
            Assert.GreaterOrEqual(MiniGameVisualPlanner.RouletteHistoryLimit, 6, "En az 6 geçmiş sayı");
            Assert.LessOrEqual(MiniGameVisualPlanner.RouletteHistoryLimit, 8, "8 geçmiş sayı üst sınırı");

            var log = new RouletteHistoryLog();
            Assert.AreEqual(0, log.Count, "Başlangıçta geçmiş boş -> 'No spins yet'");
            Assert.IsFalse(log.Observe(""), "Boş cep eklenmez");
            Assert.AreEqual(0, log.Count);

            // Her spin yeni bir oturum nesnesi demek: BeginSession geçmişi korur.
            string[] spins = { "18", "32", "25", "0", "7", "18", "3", "14" };
            for (int i = 0; i < spins.Length; i++)
            {
                log.BeginSession();
                Assert.IsTrue(log.Observe(spins[i]), "Yeni spin sonucu listeye eklenmeli: " + spins[i]);
                Assert.IsFalse(log.Observe(spins[i]), "Aynı oturumdaki tekrar refresh çift kayıt üretmemeli");
            }
            Assert.AreEqual(MiniGameVisualPlanner.RouletteHistoryLimit, log.Count, "Geçmiş limitte tutulur");
            var pockets = log.Pockets;
            Assert.AreEqual("14", pockets[0], "En yeni sayı en üstte");
            Assert.AreEqual("3", pockets[1]);
            Assert.AreEqual("18", pockets[2]);
            Assert.AreEqual("7", pockets[3]);
            Assert.AreEqual("0", pockets[4]);
            Assert.AreEqual("25", pockets[5]);
            Assert.AreEqual("32", pockets[6]);
            Assert.AreEqual(7, pockets.Count, "7 satırlı LAST NUMBERS doldurulmalı");

            // Aynı sayı yeni oturumda tekrar gelirse yine eklenir (eski kod bunu yutuyordu).
            log.BeginSession();
            Assert.IsTrue(log.Observe("14"));
            Assert.AreEqual(MiniGameVisualPlanner.RouletteHistoryLimit, log.Count, "Limit korunur");
            Assert.AreEqual("14", log.Pockets[0], "Yeni oturumdaki aynı sayı başa eklenir");
            Assert.AreEqual("14", log.Pockets[1], "Önceki oturumun 14'ü ikinci sıraya kayar");

            // Host kapanınca / tür değişince temizlenir.
            log.Reset();
            Assert.AreEqual(0, log.Count, "Reset sonrası 'No spins yet'");
        }

        [Test]
        public void Roulette_LastNumbers_EmptyAndRowStylesReadable()
        {
            // Boş durum metni ve satır renkleri (mevcut sözleşme) + 7 satır panel içinde.
            Assert.IsTrue(MiniGameVisualLayout.LastNumbersEmpty.Inside(MiniGameVisualLayout.LastNumbersPanel),
                "Boş durum metni ('No spins yet') panel içinde");
            for (int i = 0; i < MiniGameVisualPlanner.RouletteHistoryLimit; i++)
            {
                UiLayoutRect row = MiniGameVisualLayout.RouletteHistoryRow(i);
                Assert.IsTrue(row.Inside(MiniGameVisualLayout.LastNumbersPanel), "Geçmiş satırı " + i + " panel içinde");
            }
            for (int i = 0; i + 1 < MiniGameVisualPlanner.RouletteHistoryLimit; i++)
            {
                Assert.IsFalse(MiniGameVisualLayout.RouletteHistoryRow(i).Intersects(MiniGameVisualLayout.RouletteHistoryRow(i + 1)),
                    "Geçmiş satırları çakışmamalı: " + i);
            }
            AssertContrast(MiniGameUiStyle.HistoryEmptyTextColor, MiniGameUiStyle.Header, 4.5f, "No spins yet");
            AssertContrast(MiniGameUiStyle.Text, MiniGameUiStyle.RedPocket, 4.5f, "kırmızı cep numarası");
            AssertContrast(MiniGameUiStyle.Text, MiniGameUiStyle.BlackPocket, 4.5f, "siyah cep numarası");
            AssertContrast(MiniGameUiStyle.Text, MiniGameUiStyle.GreenPocket, 4.5f, "yeşil cep numarası");
            AssertContrast(MiniGameUiStyle.DangerText, MiniGameUiStyle.Header, 4.5f, "RED satır etiketi");
            AssertContrast(MiniGameUiStyle.Text, MiniGameUiStyle.Header, 4.5f, "BLACK satır etiketi");
        }

        // ------------------------------------------------------------ 3) Blackjack / Hi-Lo

        [Test]
        public void Blackjack_CardsAreLargeEnough_LabelsAndTotalsReadable()
        {
            Assert.GreaterOrEqual(MiniGameVisualLayout.BlackjackCardWidth, 96f, "Blackjack kartı en az 96 px");
            Assert.GreaterOrEqual(MiniGameVisualLayout.BlackjackCardHeight, 134f, "Blackjack kartı en az 134 px");
            Assert.GreaterOrEqual(MiniGameVisualLayout.BlackjackCardGap, 12f, "Kartlar arası boşluk okunur");
            Assert.GreaterOrEqual(MiniGameVisualLayout.BlackjackLabelFontSize, 20f, "Dealer/You etiketi >= 20 px");
            // Kart sprite oranı (256x360) ile yuva oranı uyumlu: preserveAspect tam doldurur.
            float spriteAspect = (float)CardW / CardH;
            float slotAspect = MiniGameVisualLayout.BlackjackCardWidth / MiniGameVisualLayout.BlackjackCardHeight;
            Assert.LessOrEqual(Math.Abs(slotAspect - spriteAspect) / spriteAspect, 0.03f, "Kart oranı sprite ile uyumlu");

            UiLayoutRect felt = MiniGameVisualLayout.FeltRect;
            for (int count = 1; count <= 7; count++)
            {
                UiLayoutRect dealer = MiniGameVisualLayout.BlackjackRow(count, MiniGameVisualLayout.BlackjackDealerRowTop);
                UiLayoutRect player = MiniGameVisualLayout.BlackjackRow(count, MiniGameVisualLayout.BlackjackPlayerRowTop);
                Assert.IsTrue(dealer.Inside(felt), "Dealer kart sırası çuha içinde (" + count + ")");
                Assert.IsTrue(player.Inside(felt), "Oyuncu kart sırası çuha içinde (" + count + ")");
                Assert.LessOrEqual(MiniGameVisualLayout.BlackjackDealerLabel.Bottom, dealer.Y, "Dealer etiketi kartların üstünde");
                Assert.LessOrEqual(dealer.Bottom, MiniGameVisualLayout.BlackjackPlayerLabel.Y, "Satırlar çakışmıyor");
                Assert.LessOrEqual(MiniGameVisualLayout.BlackjackPlayerLabel.Bottom, player.Y, "You etiketi kartların üstünde");
                Assert.LessOrEqual(player.Bottom, MiniGameVisualLayout.BlackjackRule.Y, "Kural satırı altta");
                Assert.IsTrue(MiniGameVisualLayout.BlackjackRule.Inside(felt), "Kural satırı çuha içinde");
            }

            // Etiket kontrastı (koyu çuha üzerinde açık metin).
            AssertContrast(MiniGameUiStyle.OnFelt, MiniGameUiStyle.Felt, 4.5f, "Dealer/You etiketi / çuha");
            AssertContrast(MiniGameUiStyle.FeltText, MiniGameUiStyle.Felt, 4.5f, "kural satırı / çuha");

            // 10 kartı düzeldiğinde toplamlar: "10" glifi "0" değil, toplam 18 doğru.
            var ten = new CardState(10, Suit.Clubs);
            var eight = new CardState(8, Suit.Diamonds);
            Assert.AreEqual(10, MiniGameVisualPlanner.BlackjackCardValue(ten));
            Assert.AreEqual(8, MiniGameVisualPlanner.BlackjackCardValue(eight));
            Assert.AreEqual("Dealer: 10 + ?", MiniGameVisualPlanner.BlackjackDealerLabel(true, ten, 0));
            Assert.AreEqual("Dealer: 17", MiniGameVisualPlanner.BlackjackDealerLabel(false, ten, 17));
            Assert.AreEqual("You: 18", MiniGameVisualPlanner.BlackjackPlayerLabel(10 + 8));
            Assert.AreEqual("You: 21", MiniGameVisualPlanner.BlackjackPlayerLabel(21));
            Assert.AreEqual(11, MiniGameVisualPlanner.BlackjackCardValue(new CardState(1, Suit.Spades)));
            Assert.AreEqual(10, MiniGameVisualPlanner.BlackjackCardValue(new CardState(13, Suit.Hearts)));
        }

        [Test]
        public void Cards_FaceCardsAndAces_AllSuitsHaveNonBlankArtAndReadableCorners()
        {
            int[] faceRanks = { 1, 11, 12, 13 };
            for (int s = 0; s < SuitEnums.Length; s++)
            {
                for (int r = 0; r < faceRanks.Length; r++)
                {
                    int rank = faceRanks[r];
                    string token = RankTokens[rank - 1];
                    string path = CardPath(SuitEnums[s], rank);
                    PngImage png = LoadPng(path);

                    // Merkez sanat bolgesi (kose indeksleri disarida): bos krem olmamali.
                    int artPixels = 0;
                    for (int y = 72; y < 290; y++)
                    {
                        for (int x = 56; x < 200; x++)
                        {
                            if (png.IsGlyph(x, y)) artPixels++;
                        }
                    }
                    Assert.Greater(artPixels, 1200,
                        SuitWords[s] + " " + token + ": merkez sanat bos krem gorunuyor (glyph=" + artPixels + ")");

                    // Kose rank + suit indeksi gulotu var ve alt-sag 180 derece kopya da bos degil.
                    MaskResult topLeft = AnalyzeRegion(png, 14, 22, 57, 108, GlyphMask);
                    MaskResult bottomRight = AnalyzeRegion(png, CardW - 57, CardH - 108, CardW - 14, CardH - 22, GlyphMask);
                    Assert.GreaterOrEqual(topLeft.Count, 2, SuitWords[s] + " " + token + ": sol ust kose indeksi eksik");
                    Assert.GreaterOrEqual(bottomRight.Count, 2, SuitWords[s] + " " + token + ": sag alt kose indeksi eksik");

                    // Meta sprite adi Unity tek-sprite "_0" sonekini tasir ve kucuk harf
                    // cozumleme anahtari dosya adiyla eslesir.
                    string meta = File.ReadAllText(path + ".meta");
                    StringAssert.Contains("name: " + Path.GetFileNameWithoutExtension(path) + "_0", meta,
                        "Sprite adi dosya adi + _0 olmali: " + path);
                    List<string> lookupKeys = MiniGameVisualPlanner.CardSpriteLookupKeys(
                        Path.GetFileNameWithoutExtension(path) + "_0");
                    Assert.AreEqual(MiniGameVisualPlanner.CardSpriteKey(rank, SuitEnums[s]).ToLowerInvariant(), lookupKeys[1],
                        "Host sozluk anahtari dosya adinin kucuk harfi olmali");
                }
            }
        }

        [Test]
        public void Cards_SpriteCandidates_All52Lowercase_AndResolveFaceCardsInHostDictionary()
        {
            // Host MergeSerializedCardSprites: sprite.name ("card_hearts_K_0") ->
            // kucuk harf tam ad + "_0" kirpilmis dosya adi anahtarlari.
            var hostDictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int s = 0; s < SuitEnums.Length; s++)
            {
                for (int rank = 1; rank <= 13; rank++)
                {
                    string fileBase = MiniGameVisualPlanner.CardSpriteKey(rank, SuitEnums[s]);
                    string unitySpriteName = fileBase + "_0";
                    List<string> keys = MiniGameVisualPlanner.CardSpriteLookupKeys(unitySpriteName);
                    Assert.AreEqual(2, keys.Count, "Iki anahtar beklenir: " + unitySpriteName);
                    foreach (string key in keys) hostDictionary[key] = unitySpriteName;

                    List<string> candidates = MiniGameVisualPlanner.CardSpriteCandidates(rank, SuitEnums[s]);
                    Assert.GreaterOrEqual(candidates.Count, 2);
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        Assert.AreEqual(candidates[i].ToLowerInvariant(), candidates[i],
                            "Tum adaylar kucuk harf olmali: " + fileBase + " -> " + candidates[i]);
                    }
                    Assert.AreEqual(fileBase.ToLowerInvariant(), candidates[0]);
                    string resolved = null;
                    for (int i = 0; i < candidates.Count && resolved == null; i++)
                    {
                        string lookup = MiniGameVisualPlanner.NormalizeCardSpriteKey(candidates[i]);
                        if (hostDictionary.TryGetValue(lookup, out resolved)) break;
                    }
                    Assert.AreEqual(unitySpriteName, resolved,
                        "Kart host sozlugunde cozulmeli: " + fileBase);
                }
            }
            // Ozellikle eski hatanin oldugu face kartlari:
            Assert.AreEqual("card_hearts_k", MiniGameVisualPlanner.CardSpriteCandidates(13, Suit.Hearts)[0]);
            Assert.AreEqual("card_spades_a", MiniGameVisualPlanner.CardSpriteCandidates(1, Suit.Spades)[0]);
            Assert.AreEqual("card_diamonds_q", MiniGameVisualPlanner.CardSpriteCandidates(12, Suit.Diamonds)[0]);
            Assert.AreEqual("card_clubs_j", MiniGameVisualPlanner.CardSpriteCandidates(11, Suit.Clubs)[0]);
        }

        [Test]
        public void Blackjack_DealerUpCardAndTotals_NeverHaveLeadingZero()
        {
            Assert.AreEqual("5", MiniGameVisualPlanner.RankLabel(5));
            Assert.AreEqual("10", MiniGameVisualPlanner.RankLabel(10));
            Assert.AreEqual("A", MiniGameVisualPlanner.RankLabel(1));
            Assert.AreEqual("K", MiniGameVisualPlanner.RankLabel(13));
            for (int rank = 1; rank <= 13; rank++)
            {
                string label = MiniGameVisualPlanner.RankLabel(rank);
                Assert.IsFalse(label.StartsWith("0", StringComparison.Ordinal), "Rank etiketi bastaki sifiri tasimaz: " + rank);
            }
            for (int total = 0; total <= 21; total++)
            {
                string dealer = MiniGameVisualPlanner.BlackjackDealerLabel(false, new CardState(5, Suit.Hearts), total);
                string you = MiniGameVisualPlanner.BlackjackPlayerLabel(total);
                Assert.AreEqual("Dealer: " + total, dealer);
                Assert.AreEqual("You: " + total, you);
                Assert.IsFalse(dealer.Contains(": 0") && total >= 10, "Toplam iki haneli olmali: " + dealer);
            }
            Assert.AreEqual("Dealer: 5 + ?", MiniGameVisualPlanner.BlackjackDealerLabel(true, new CardState(5, Suit.Hearts), 0));
            Assert.AreEqual("Dealer: 10 + ?", MiniGameVisualPlanner.BlackjackDealerLabel(true, new CardState(10, Suit.Hearts), 0));
            Assert.AreEqual("Dealer: A + ?", MiniGameVisualPlanner.BlackjackDealerLabel(true, new CardState(1, Suit.Spades), 0));
            Assert.AreEqual("Dealer: K + ?", MiniGameVisualPlanner.BlackjackDealerLabel(true, new CardState(13, Suit.Hearts), 0));
            Assert.AreEqual("Dealer: 0", MiniGameVisualPlanner.BlackjackDealerLabel(false, new CardState(5, Suit.Hearts), 0));
            Assert.AreEqual("Dealer: 5", MiniGameVisualPlanner.BlackjackDealerLabel(false, new CardState(5, Suit.Hearts), 5));
            Assert.AreEqual("Dealer: 10", MiniGameVisualPlanner.BlackjackDealerLabel(false, new CardState(10, Suit.Hearts), 10));
            // Dealer/You etiket boyu 26 px korunur (>= 18 okunur).
            Assert.AreEqual(26f, MiniGameVisualLayout.BlackjackLabelFontSize, 0.01f);
        }

        [Test]
        public void Host_ResolvedSession_ShowsPlayAgainInActionsBand()
        {
            Assert.IsTrue(MiniGameHostState.ShouldShowPlayAgain(true, true, 0),
                "Çözülmüş oturumda aksiyon yoksa PLAY AGAIN/SPIN AGAIN görünür");
            Assert.IsFalse(MiniGameHostState.ShouldShowPlayAgain(true, true, 1), "Aktif aksiyon varken tekrar butonu yok");
            Assert.IsFalse(MiniGameHostState.ShouldShowPlayAgain(true, false, 0), "Devam eden elde tekrar butonu yok");
            Assert.IsFalse(MiniGameHostState.ShouldShowPlayAgain(false, true, 0), "Oturum yokken tekrar butonu yok");
            Assert.AreEqual("SPIN AGAIN", MiniGameHostState.PlayAgainLabel(GameKind.Roulette));
            Assert.AreEqual("SPIN AGAIN", MiniGameHostState.PlayAgainLabel(GameKind.Slot));
            Assert.AreEqual("PLAY AGAIN", MiniGameHostState.PlayAgainLabel(GameKind.Blackjack));
            Assert.AreEqual("PLAY AGAIN", MiniGameHostState.PlayAgainLabel(GameKind.HiLo));
            UiLayoutRect actions = MiniGameHostLayout.ActionsRoot;
            Assert.GreaterOrEqual(actions.Width, 300f, "Tekrar butonu aksiyon bandına sığar");
            Assert.GreaterOrEqual(actions.Height, MiniGameHostLayout.ActionFontSize * 1.8f, "Buton yazısı 22 px sığar");
            Assert.IsTrue(actions.Inside(MiniGameHostLayout.SafeContent), "Aksiyon bandı güvenli içerikte");
        }
    }
}
