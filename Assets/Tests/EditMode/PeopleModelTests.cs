using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// 179 kişi modelinin hepsi (#772): bozuk üçgen, ters yüzey, kopuk parça ve gömlek deseni. Düzeltme aracı Tools/kisi_modeli.py.
    public class PeopleModelTests
    {
        class Model { public string name; public Vector3[] pos, nor; public int[] tri; public byte[] colour; }

        static IEnumerable<Model> All() => Directory.GetFiles("Assets/Resources/Models/People", "*.bytes").OrderBy(f => f, StringComparer.Ordinal).Select(Read);

        static Model Read(string path)
        {
            using var zip = new GZipStream(File.OpenRead(path), CompressionMode.Decompress); using var all = new MemoryStream(); zip.CopyTo(all);
            var raw = all.ToArray();
            int b = BitConverter.ToInt32(raw, 4), n = BitConverter.ToInt32(raw, 8), t = BitConverter.ToInt32(raw, 12), at = 16 + 12 * b;
            Vector3 V(int o) => new(BitConverter.ToSingle(raw, o), BitConverter.ToSingle(raw, o + 4), BitConverter.ToSingle(raw, o + 8));
            Vector3 low = V(at), size = (V(at + 12) - low) / 65535f; at += 24;
            int normals = at + 6 * n, corners = normals + 11 * n;
            var m = new Model { name = Path.GetFileNameWithoutExtension(path), pos = new Vector3[n], nor = new Vector3[n], tri = new int[t * 3], colour = new byte[t] };
            for (int i = 0; i < n; i++)
            {
                m.pos[i] = low + Vector3.Scale(size, new Vector3(BitConverter.ToUInt16(raw, at + 6 * i), BitConverter.ToUInt16(raw, at + 6 * i + 2), BitConverter.ToUInt16(raw, at + 6 * i + 4)));
                m.nor[i] = new Vector3((sbyte)raw[normals + 3 * i], (sbyte)raw[normals + 3 * i + 1], (sbyte)raw[normals + 3 * i + 2]);
            }
            for (int i = 0; i < t * 3; i++) m.tri[i] = BitConverter.ToUInt16(raw, corners + 2 * i);
            Array.Copy(raw, corners + 6 * t, m.colour, 0, t);
            Assert.AreEqual(raw.Length, corners + 8 * t + 768, m.name);
            return m;
        }

        [Test] public void Nobody_has_broken_or_reversed_faces()
        {
            int people = 0;
            foreach (var m in All())
            {
                people++; float sum = 0, reversed = 0;
                Assert.Less(m.tri.Max(), m.pos.Length, m.name);
                for (int i = 0; i < m.tri.Length; i += 3)
                {
                    int a = m.tri[i], b = m.tri[i + 1], c = m.tri[i + 2];
                    var face = Vector3.Cross(m.pos[b] - m.pos[a], m.pos[c] - m.pos[a]); float area = face.magnitude;
                    Assert.Greater(area, 0, $"{m.name}: {i / 3}. üçgen boş"); sum += area;
                    if (Vector3.Dot(face / area, (m.nor[a] + m.nor[b] + m.nor[c]).normalized) < -.3f) reversed += area;
                }
                Assert.Less(reversed / sum, .002f, m.name + " ters yüzey");
            }
            Assert.AreEqual(179, people);
        }

        /// Gövdeye değmeyen parça yok: her parçanın en az bir noktası başka bir parçaya bir karıştan (4 cm) yakındır.
        [Test] public void No_piece_floats_away_from_the_body()
        {
            const float near = .04f;
            foreach (var m in All())
            {
                var weld = new Dictionary<Vector3, int>(); var id = new int[m.pos.Length];
                for (int i = 0; i < id.Length; i++) { if (!weld.TryGetValue(m.pos[i], out int w)) weld[m.pos[i]] = w = weld.Count; id[i] = w; }
                var up = Enumerable.Range(0, weld.Count).ToArray();
                int Top(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
                for (int i = 0; i < m.tri.Length; i += 3) { up[Top(id[m.tri[i]])] = Top(id[m.tri[i + 1]]); up[Top(id[m.tri[i + 1]])] = Top(id[m.tri[i + 2]]); }
                var cells = new Dictionary<Vector3Int, List<(Vector3 at, int part)>>();
                Vector3Int Cell(Vector3 p) => Vector3Int.FloorToInt(p / near);
                foreach (var (p, w) in weld) { var c = Cell(p); if (!cells.TryGetValue(c, out var l)) cells[c] = l = new(); l.Add((p, Top(w))); }
                var held = new HashSet<int>();
                foreach (var (p, w) in weld)
                {
                    int part = Top(w); if (held.Contains(part)) continue;
                    var c = Cell(p);
                    for (int k = 0; k < 27 && !held.Contains(part); k++)
                        if (cells.TryGetValue(c + new Vector3Int(k % 3 - 1, k / 3 % 3 - 1, k / 9 - 1), out var l) && l.Exists(o => o.part != part && (o.at - p).sqrMagnitude < near * near)) held.Add(part);
                }
                foreach (int w in weld.Values) Assert.IsTrue(held.Contains(Top(w)), m.name + ": kopuk parça");
            }
        }

        /// Desenli gömlek yüzlerce rastgele renk değil, tek zemin ve iki renk çiçektir.
        [TestCase("tourist_hakan")] [TestCase("tourist_lale")] [TestCase("tourist_yusuf")]
        public void A_flowered_shirt_uses_a_few_colours(string who)
        {
            var m = Read($"Assets/Resources/Models/People/{who}.bytes");
            var chest = Enumerable.Range(0, m.colour.Length).Where(i => { float y = m.pos[m.tri[i * 3]].y; return y > .55f && y < .68f; });
            Assert.Less(chest.Select(i => m.colour[i]).Distinct().Count(), 40, "eskiden 200'den fazlaydı");
        }
    }
}
