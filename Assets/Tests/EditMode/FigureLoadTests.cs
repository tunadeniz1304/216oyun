using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class FigureLoadTests
    {
        static PersonFigure Read(string name, Dictionary<string, PersonFigure.Hands> data)
        {
            var file = Resources.Load<TextAsset>("Models/People/" + name);
            try { return PersonFigure.Read(file, -1, data); }
            finally { Resources.UnloadAsset(file); }
        }

        [Test]
        public void Every_baked_wrist_matches_the_source()
        {
            var baked = PersonFigure.LoadHands();
            var files = Directory.GetFiles("Assets/Resources/Models/People", "*.bytes");
            Assert.AreEqual(files.Length, baked.Count, "Casino/El Ölçülerini Hazırla");
            foreach (var path in files)
            {
                string name = Path.GetFileNameWithoutExtension(path);
                Assert.IsTrue(baked.TryGetValue(name, out var h), name);
                var p = Read(name, null);
                Assert.AreEqual(p.sourceCount, h.vertices, name);
                Assert.AreEqual(p.TriangleCount, h.triangles, name);
                Assert.AreEqual(p.handL, h.left, name); Assert.AreEqual(p.handR, h.right, name);
                CollectionAssert.AreEqual(p.HandRing(false), h.l, name);
                CollectionAssert.AreEqual(p.HandRing(true), h.r, name);
                CollectionAssert.AreEqual(p.marks, h.marks, name);
            }
        }

        [Test]
        public void Missing_or_stale_entry_measures_again()
        {
            const string name = "dealer_kerem";
            var source = Read(name, null);
            var data = new Dictionary<string, PersonFigure.Hands>();
            void Check()
            {
                var p = Read(name, data);
                Assert.AreEqual(source.handL, p.handL); Assert.AreEqual(source.handR, p.handR);
                CollectionAssert.AreEqual(source.marks, p.marks);
            }
            Check();
            data[name] = new PersonFigure.Hands { vertices = source.sourceCount + 1, triangles = source.TriangleCount };
            Check();
            data[name].vertices--; data[name].triangles++;
            Check();
            data[name].triangles--; data[name].marks = source.marks;
            Assert.AreSame(source.marks, Read(name, data).marks);
        }

        [TestCase("dealer_kerem", false, false)]
        [TestCase("waiter_kadir", false, true)]
        [TestCase("who_baron", true, false)]
        public void Cut_matches_clipped_triangles(string name, bool leftFist, bool rightFist)
        {
            var p = PersonFigure.Get(name);
            var full = p.Face(MoodFace.Neutral);
            var cut = p.Face(MoodFace.Neutral, leftFist, rightFist);
            var pos = full.vertices; var tri = full.triangles; var bind = full.bindposes;
            var actual = cut.vertices; var indices = cut.triangles;
            var marks = new int[p.TriangleCount];
            foreach (int mark in p.marks) marks[mark >> 2] = mark & 3;
            var polygon = new List<Vector3>(4);
            int src = 0, dst = 0, clipped = 0;
            for (int i = 0; i < marks.Length; i++)
            {
                if ((p.Visibility(i) & (1 << (int)MoodFace.Neutral)) == 0) continue;
                int mark = marks[i] & ((leftFist ? 0 : 1) | (rightFist ? 0 : 2));
                var matrix = bind[mark == 1 ? 5 : 6];
                float plane = p.Hand(mark == 2).wrist.y;
                float Distance(Vector3 v) => mark == 0 ? 1 : matrix.MultiplyPoint3x4(v).y - plane;
                polygon.Clear();
                for (int j = 0; j < 3; j++)
                {
                    var a = pos[tri[src + j]]; var b = pos[tri[src + (j + 1) % 3]];
                    float da = Distance(a), db = Distance(b);
                    if (da >= 0) polygon.Add(a);
                    if (da * db < 0) polygon.Add(Vector3.Lerp(a, b, da / (da - db)));
                }
                src += 3;
                if (polygon.Count != 3) clipped++;
                for (int j = 1; j + 1 < polygon.Count; j++)
                    for (int k = 0; k < 3; k++)
                    {
                        var v = actual[indices[dst++]];
                        var expected = polygon[k == 0 ? 0 : j + k - 1];
                        if ((expected - v).sqrMagnitude > 1e-12f || Distance(v) < -1e-6f) Assert.Fail($"{name}, üçgen {i}");
                    }
            }
            Assert.Greater(clipped, 0);
            Assert.AreEqual(tri.Length, src);
            Assert.AreEqual(dst, indices.Length);
        }

        [Test]
        public void Palette_row_matches_the_file()
        {
            const string name = "dealer_kerem";
            var p = PersonFigure.Get(name);
            int row = (int)(p.HandUV(false).y * 256);
            using var gzip = new GZipStream(File.OpenRead("Assets/Resources/Models/People/" + name + ".bytes"), CompressionMode.Decompress);
            using var stream = new MemoryStream();
            gzip.CopyTo(stream);
            var source = stream.ToArray();
            var pixels = PersonFigure.Palette.GetPixels32();
            for (int i = 0; i < 256; i++)
            {
                int k = source.Length - 768 + i * 3;
                Assert.AreEqual(new Color32(source[k], source[k + 1], source[k + 2], 255), pixels[row * 256 + i]);
            }
        }

        [Test]
        public void Portrait_reuses_the_first_texture()
        {
            var dice = Random.state;
            const string key = "FigureLoadTests";
            var old = World.I; var world = World.I = new GameObject("TestWorld").AddComponent<World>(); // duruş dünyaya bakar
            try
            {
                var t = Portraits.Of(key, () => Look.Of(Who.Baron));
                Assert.IsTrue(t);
                Assert.AreSame(t, Portraits.Of(key, () => throw new System.Exception()));
                Object.DestroyImmediate(t);
            }
            finally { Random.state = dice; Object.DestroyImmediate(world.gameObject); World.I = old; }
        }
    }
}
