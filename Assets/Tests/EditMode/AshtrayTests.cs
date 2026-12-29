using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Masalardaki metal kül tablaları (#1171): dört eski masada da var, fişin ve kartın üstüne binmez.
    public class AshtrayTests
    {
        [SetUp] public void Up() => Game.Open(); // yeni masalar yalnız House Edge'de çıkar
        [TearDown] public void Down() => Game.Close();

        /// Masanın üstündeki çelik noktalar, kül tablasına göre öbeklenmiş: ortası ve yarıçapı.
        static List<(Vector2 at, float reach)> Ashtrays(Built b)
        {
            // çuhanın hemen üstündeki çelik: çarkın ve ayağın metali daha aşağıda ya da yukarıdadır
            var steel = Palette.UV(Pal.Steel); var uv = b.mesh.uv; var v = b.mesh.vertices; var groups = new List<List<Vector2>>();
            for (int i = 0; i < v.Length; i++)
            {
                if ((uv[i] - steel).sqrMagnitude > 1e-7f || v[i].y < Shapes.Felt - .01f || v[i].y > Shapes.Felt + .05f) continue;
                var p = new Vector2(v[i].x, v[i].z);
                var near = groups.Find(g => g.Any(q => (q - p).magnitude < Shapes.AshtraySize)); if (near == null) groups.Add(near = new List<Vector2>()); near.Add(p);
            }
            return groups.Where(g => g.Count > 60).Select(g => { var c = new Vector2(g.Average(p => p.x), g.Average(p => p.y)); return (c, g.Max(p => (p - c).magnitude)); }).ToList();
        }

        [Test] public void Old_modes_keep_their_tables() { Game.Close(); Assert.IsEmpty(Ashtrays(Catalog.Build(Catalog.Get("poker").NewData()))); }

        [TestCase("roulette")] [TestCase("blackjack")] [TestCase("poker")] [TestCase("hilo")]
        public void Every_old_table_has_ashtrays_clear_of_chips_and_cards(string key)
        {
            var b = Catalog.Build(Catalog.Get(key).NewData()); var trays = Ashtrays(b);
            Assert.GreaterOrEqual(trays.Count, 1, "kül tablası yok");
            var busy = b.partMeshes.Where(p => p.kind.EndsWith("stack") || p.kind.EndsWith("bet") || p.kind.Contains("cards")).Select(p => new Vector2(p.pos.x, p.pos.z)).ToList();
            foreach (var (at, reach) in trays)
            {
                Assert.LessOrEqual(reach, Shapes.AshtraySize + .012f, "iki tabla üst üste");
                foreach (var p in busy) Assert.Greater((p - at).magnitude, Shapes.AshtraySize + .025f, $"{key}: {at} bahis ya da kart yerinde");
            }
        }
    }
}
