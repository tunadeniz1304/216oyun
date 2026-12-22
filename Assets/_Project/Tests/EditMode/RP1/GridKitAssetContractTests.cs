using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.RP1
{
    /// <summary>
    /// M13 B paketi: grid kit asset sözleşmesi, DOSYA TABANLI (Unity'siz çalışır). Her stil için 8 PNG var mı,
    /// boyutlar pivots.json ve VenueGridKitMetrics ile aynı mı, .meta import ayarları/pivotları sözleşmeyle
    /// uyumlu mu, SurfaceStyleSet asset'leri doğru PNG GUID'lerine bağlı mı. Gerçek sprite import'u Unity'de
    /// ayrıca doğrulanır (Generate All + Reimport Grid Kit Sprites).
    /// </summary>
    public class GridKitAssetContractTests
    {
        private const string ArtFolder = "Assets/_Project/Art/GridKit";
        private const string SetFolder = "Assets/_Project/ScriptableObjects/SurfaceStyles";
        private const string SetScriptMeta = "Assets/_Project/Scripts/Data/SurfaceStyleSet.cs.meta";
        private const float PivotTolerance = 1e-5f;

        private static readonly VenueGridKitPieceKind[] Kinds =
        {
            VenueGridKitPieceKind.Floor, VenueGridKitPieceKind.WallLeft, VenueGridKitPieceKind.WallRight,
            VenueGridKitPieceKind.WallLeftEnd, VenueGridKitPieceKind.WallRightEnd, VenueGridKitPieceKind.CornerInner,
            VenueGridKitPieceKind.WallLeftDoor, VenueGridKitPieceKind.WallRightDoor,
        };

        // sprite alanı adı (SurfaceStyleSet) <- parça türü
        private static string FieldFor(VenueGridKitPieceKind kind)
        {
            switch (kind)
            {
                case VenueGridKitPieceKind.Floor: return "FloorTile";
                case VenueGridKitPieceKind.WallLeft: return "WallLeftSeg";
                case VenueGridKitPieceKind.WallRight: return "WallRightSeg";
                case VenueGridKitPieceKind.WallLeftEnd: return "WallLeftEnd";
                case VenueGridKitPieceKind.WallRightEnd: return "WallRightEnd";
                case VenueGridKitPieceKind.CornerInner: return "CornerInner";
                case VenueGridKitPieceKind.WallLeftDoor: return "WallLeftDoor";
                case VenueGridKitPieceKind.WallRightDoor: return "WallRightDoor";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        private static string Root()
        {
            string root = Environment.GetEnvironmentVariable("HOUSE_EDGE_REPO_ROOT");
            return string.IsNullOrEmpty(root) ? "." : root;
        }

        private static string Abs(string rel)
        {
            return Path.Combine(Root(), rel);
        }

        private static string Read(string rel)
        {
            string path = Abs(rel);
            if (!File.Exists(path)) Assert.Fail("Dosya yok: " + rel);
            return File.ReadAllText(path);
        }

        private static float F(string s)
        {
            return float.Parse(s, CultureInfo.InvariantCulture);
        }

        private static string PngPath(string style, VenueGridKitPieceKind kind)
        {
            return ArtFolder + "/" + VenueSurfaceStyles.SpriteKey(style, kind) + ".png";
        }

        private static void PngSize(string rel, out int w, out int h)
        {
            string path = Abs(rel);
            if (!File.Exists(path)) Assert.Fail("PNG yok: " + rel);
            byte[] b = File.ReadAllBytes(path);
            Assert.GreaterOrEqual(b.Length, 24, rel);
            byte[] sig = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            for (int i = 0; i < sig.Length; i++) Assert.AreEqual(sig[i], b[i], "PNG imzası bozuk: " + rel);
            w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
            h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
        }

        /// <summary>pivots.json'daki parça bloğu (iç içe süslü parantez yok).</summary>
        private static string PieceBlock(string pivotsJson, string part)
        {
            Match m = Regex.Match(pivotsJson, "\"" + part + "\"\\s*:\\s*\\{(?<b>[^{}]*)\\}", RegexOptions.Singleline);
            Assert.IsTrue(m.Success, "pivots.json'da parça yok: " + part);
            return m.Groups["b"].Value;
        }

        private static void Pair(string block, string key, out float a, out float b)
        {
            Match m = Regex.Match(block, "\"" + key + "\"\\s*:\\s*\\[\\s*(?<a>[-0-9.eE+]+)\\s*,\\s*(?<b>[-0-9.eE+]+)\\s*\\]", RegexOptions.Singleline);
            Assert.IsTrue(m.Success, "pivots.json anahtarı yok: " + key);
            a = F(m.Groups["a"].Value);
            b = F(m.Groups["b"].Value);
        }

        private static string MetaGuid(string meta)
        {
            Match m = Regex.Match(meta, "^guid: ([0-9a-f]{32})\\s*$", RegexOptions.Multiline);
            Assert.IsTrue(m.Success, "Geçerli guid satırı yok");
            return m.Groups[1].Value;
        }

        [Test]
        public void DoorPieces_UseWallCanvasMidpointPivotAndOwnPartNames()
        {
            var left = VenueGridKitMetrics.WallLeftDoor;
            var right = VenueGridKitMetrics.WallRightDoor;
            Assert.AreEqual(VenueGridKitPieceKind.WallLeftDoor, left.Kind);
            Assert.AreEqual(VenueGridKitPieceKind.WallRightDoor, right.Kind);
            Assert.AreEqual("wall_left_door", left.PartName);
            Assert.AreEqual("wall_right_door", right.PartName);
            foreach (VenueGridKitPieceSpec spec in new[] { left, right })
            {
                Assert.AreEqual((92, 172), (spec.WidthPx, spec.HeightPx), spec.PartName + " tuvali duvar segmentiyle aynı");
                Assert.AreEqual((46, 156), (spec.PivotXPx, spec.PivotYPx), spec.PartName + " pivot px");
                Assert.AreEqual(0.5f, spec.PivotNormX, PivotTolerance, spec.PartName + " pivot x");
                Assert.AreEqual(0.093023f, spec.PivotNormY, 1e-5f, spec.PartName + " pivot y");
                Assert.AreEqual(16f / 172f, spec.PivotNormY, 1e-6f, spec.PartName + " pivot y (172-156)/172");
                Assert.AreEqual(0.125f, spec.OffsetY, 1e-6f, spec.PartName + " ofset y");
            }
            Assert.AreEqual(-0.25f, left.OffsetX, 1e-6f, "sol kapı tabanı sol-üst kenar ortası");
            Assert.AreEqual(0.25f, right.OffsetX, 1e-6f, "sağ kapı tabanı sağ-üst kenar ortası");
            Assert.AreEqual("warm_wood/wall_left_door", VenueSurfaceStyles.SpriteKey("warm_wood", VenueGridKitPieceKind.WallLeftDoor));
            Assert.AreEqual("warm_wood/wall_right_door", VenueSurfaceStyles.SpriteKey("warm_wood", VenueGridKitPieceKind.WallRightDoor));
        }

        [Test]
        public void StyleReadiness_RequiresDoorSprites_ElseLegacyPath()
        {
            // Kapı sprite'ları eksik eski 6 parçalı sette stil "hazır" sayılmaz; renderer eski yola düşer
            // (GridKit kapı hücresini boş bırakmaz, PlaceEdgeOpening kapıyı çizer).
            Assert.IsTrue(VenueGridKitScene.SpritesReady(kind => true));
            Assert.IsFalse(VenueGridKitScene.SpritesReady(kind => kind != VenueGridKitPieceKind.WallLeftDoor));
            Assert.IsFalse(VenueGridKitScene.SpritesReady(kind => kind != VenueGridKitPieceKind.WallRightDoor));
            Assert.IsFalse(VenueGridKitScene.SpritesReady(kind =>
                kind != VenueGridKitPieceKind.WallLeftDoor && kind != VenueGridKitPieceKind.WallRightDoor),
                "6 eski parça hazır + 2 kapı eksik -> stil hazır değil");
        }

        [Test]
        public void PivotsJson_MatchesMetricsConstants()
        {
            string json = Read(ArtFolder + "/pivots.json");
            Assert.IsTrue(Regex.IsMatch(json, "\"ppu\"\\s*:\\s*128\\b"), "PPU 128 olmalı");
            foreach (VenueGridKitPieceKind kind in Kinds)
            {
                VenueGridKitPieceSpec spec = VenueGridKitMetrics.Get(kind);
                string block = PieceBlock(json, spec.PartName);
                float w, h, px, py, nx, ny, ox, oy;
                Pair(block, "size_px", out w, out h);
                Pair(block, "pivot_px_from_top_left", out px, out py);
                Pair(block, "pivot_normalized_unity", out nx, out ny);
                Pair(block, "pivot_offset_from_reference_cell_center_wu", out ox, out oy);
                Assert.AreEqual(spec.WidthPx, (int)w, spec.PartName + " genişlik");
                Assert.AreEqual(spec.HeightPx, (int)h, spec.PartName + " yükseklik");
                Assert.AreEqual(spec.PivotXPx, (int)px, spec.PartName + " pivot x px");
                Assert.AreEqual(spec.PivotYPx, (int)py, spec.PartName + " pivot y px");
                Assert.AreEqual(spec.PivotNormX, nx, 1e-5f, spec.PartName + " norm x");
                Assert.AreEqual(spec.PivotNormY, ny, 1e-5f, spec.PartName + " norm y");
                Assert.AreEqual(spec.OffsetX, ox, 1e-5f, spec.PartName + " ofset x");
                Assert.AreEqual(spec.OffsetY, oy, 1e-5f, spec.PartName + " ofset y");
            }
        }

        [Test]
        public void EveryKnownStyle_HasAllEightPngs_WithContractSizes()
        {
            string json = Read(ArtFolder + "/pivots.json");
            Assert.AreEqual(8, Kinds.Length);
            foreach (string style in VenueSurfaceStyles.KnownStyleIds)
            {
                foreach (VenueGridKitPieceKind kind in Kinds)
                {
                    VenueGridKitPieceSpec spec = VenueGridKitMetrics.Get(kind);
                    string rel = PngPath(style, kind);
                    int w, h;
                    PngSize(rel, out w, out h);
                    Assert.AreEqual(spec.WidthPx, w, rel + " genişlik (metrics)");
                    Assert.AreEqual(spec.HeightPx, h, rel + " yükseklik (metrics)");
                    float jw, jh;
                    Pair(PieceBlock(json, spec.PartName), "size_px", out jw, out jh);
                    Assert.AreEqual((int)jw, w, rel + " genişlik (pivots.json)");
                    Assert.AreEqual((int)jh, h, rel + " yükseklik (pivots.json)");
                }
            }
        }

        [Test]
        public void StylesAreVisuallyDistinct_FloorTileBytesDiffer()
        {
            var seen = new HashSet<string>();
            foreach (string style in VenueSurfaceStyles.KnownStyleIds)
            {
                string key = Convert.ToBase64String(File.ReadAllBytes(Abs(PngPath(style, VenueGridKitPieceKind.Floor))));
                Assert.IsTrue(seen.Add(key), style + " zemin PNG'si başka bir stille özdeş");
            }
        }

        [Test]
        public void PngMeta_ImportSettingsAndPivot_MatchContract()
        {
            string json = Read(ArtFolder + "/pivots.json");
            foreach (string style in VenueSurfaceStyles.KnownStyleIds)
            {
                foreach (VenueGridKitPieceKind kind in Kinds)
                {
                    VenueGridKitPieceSpec spec = VenueGridKitMetrics.Get(kind);
                    string rel = PngPath(style, kind) + ".meta";
                    string meta = Read(rel);
                    StringAssert.Contains("TextureImporter:", meta, rel);
                    StringAssert.Contains("spritePixelsToUnits: 128", meta, rel);
                    StringAssert.Contains("spriteMode: 1", meta, rel + " (Sprite Single)");
                    StringAssert.Contains("textureType: 8", meta, rel + " (Sprite 2D)");
                    StringAssert.Contains("spriteMeshType: 0", meta, rel + " (FullRect)");
                    StringAssert.Contains("alignment: 9", meta, rel + " (özel pivot)");
                    StringAssert.Contains("enableMipMap: 0", meta, rel + " (mipmap yok)");
                    StringAssert.Contains("filterMode: 1", meta, rel + " (Bilinear)");
                    StringAssert.Contains("alphaIsTransparency: 1", meta, rel);
                    // Sıkıştırmasız: varsayılan platform ayarı (textureCompression 0 = None).
                    Assert.IsTrue(Regex.IsMatch(meta, "buildTarget: DefaultTexturePlatform[\\s\\S]*?textureCompression: 0"), rel + " sıkıştırmasız olmalı");

                    Match m = Regex.Match(meta, "spritePivot: \\{x: (?<x>[-0-9.eE+]+), y: (?<y>[-0-9.eE+]+)\\}");
                    Assert.IsTrue(m.Success, rel + " spritePivot yok");
                    float mx = F(m.Groups["x"].Value), my = F(m.Groups["y"].Value);
                    Assert.AreEqual(spec.PivotNormX, mx, PivotTolerance, rel + " pivot x (metrics)");
                    Assert.AreEqual(spec.PivotNormY, my, PivotTolerance, rel + " pivot y (metrics)");
                    float nx, ny;
                    Pair(PieceBlock(json, spec.PartName), "pivot_normalized_unity", out nx, out ny);
                    Assert.AreEqual(nx, mx, 1e-5f, rel + " pivot x (pivots.json)");
                    Assert.AreEqual(ny, my, 1e-5f, rel + " pivot y (pivots.json)");
                }
            }
        }

        [Test]
        public void MetaGuids_AreValidAndUnique_AcrossKitAndSets()
        {
            var seen = new Dictionary<string, string>();
            var metaPaths = new List<string>();
            foreach (string style in VenueSurfaceStyles.KnownStyleIds)
            {
                foreach (VenueGridKitPieceKind kind in Kinds) metaPaths.Add(PngPath(style, kind) + ".meta");
                metaPaths.Add(ArtFolder + "/" + style + ".meta");
                metaPaths.Add(SetFolder + "/" + style + ".asset.meta");
            }
            metaPaths.Add(ArtFolder + ".meta");
            metaPaths.Add(ArtFolder + "/pivots.json.meta");
            metaPaths.Add(SetFolder + ".meta");
            metaPaths.Add(SetScriptMeta);
            foreach (string rel in metaPaths)
            {
                string guid = MetaGuid(Read(rel));
                string other;
                Assert.IsFalse(seen.TryGetValue(guid, out other), "GUID çakışması: " + rel + " = " + other);
                seen.Add(guid, rel);
            }
        }

        [Test]
        public void SurfaceStyleSetAssets_ReferenceTheirOwnPngs_AndTheSetScript()
        {
            string scriptGuid = MetaGuid(Read(SetScriptMeta));
            foreach (string style in VenueSurfaceStyles.KnownStyleIds)
            {
                string assetRel = SetFolder + "/" + style + ".asset";
                string yaml = Read(assetRel);
                StringAssert.Contains("m_Script: {fileID: 11500000, guid: " + scriptGuid + ", type: 3}", yaml, assetRel + " betik GUID'i");
                StringAssert.Contains("m_EditorClassIdentifier: HouseEdge.Runtime::HouseEdge.Data.SurfaceStyleSet", yaml, assetRel);
                Assert.IsTrue(Regex.IsMatch(yaml, "^  Id: " + style + "\\s*$", RegexOptions.Multiline), assetRel + " Id = stil kimliği olmalı");
                Assert.IsTrue(Regex.IsMatch(yaml, "^  m_Name: " + style + "\\s*$", RegexOptions.Multiline), assetRel + " m_Name");
                foreach (VenueGridKitPieceKind kind in Kinds)
                {
                    string pngGuid = MetaGuid(Read(PngPath(style, kind) + ".meta"));
                    string expected = "  " + FieldFor(kind) + ": {fileID: 21300000, guid: " + pngGuid + ", type: 3}";
                    StringAssert.Contains(expected, yaml, assetRel + " " + FieldFor(kind) + " yanlış PNG'ye bağlı");
                }
            }
        }

        [Test]
        public void SetScript_DeclaresOneFieldPerPieceKind()
        {
            string src = Read("Assets/_Project/Scripts/Data/SurfaceStyleSet.cs");
            foreach (VenueGridKitPieceKind kind in Kinds)
            {
                Assert.IsTrue(Regex.IsMatch(src, "public Sprite " + FieldFor(kind) + ";"), "SurfaceStyleSet alanı yok: " + FieldFor(kind));
            }
        }
    }
}
