using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Eşya ayrıntıları (#553): yan yana masalar farklı görünür ama ölçüsü aynıdır; kasa, basamak ve hoparlör yere ve yerine oturur.
    public class FurnitureLookTests
    {
        [SetUp] public void Up() { Game.Close(); Game.Open(new Shop()).NewGame(); }
        [TearDown] public void Down() => Game.Close();

        static ItemData D(string type, int id = 0, System.Action<ItemData> set = null)
        {
            var d = Catalog.Get(type).NewData();
            d.id = id;
            set?.Invoke(d);
            return d;
        }
        static Built Model(string type, int id = 0, System.Action<ItemData> set = null) => Catalog.Build(D(type, id, set));

        static readonly string[] Varied = { "roulette", "blackjack", "hilo", "fortune", "round", "stool", "chair" };

        // ---------- çeşit ----------
        [Test] public void Three_in_a_row_look_different([ValueSource(nameof(Varied))] string type)
        {
            var three = new[] { 4, 5, 6 }.Select(id => Model(type, id)).ToArray();
            Assert.AreEqual(3, three.Select(b => b.mesh).Distinct().Count());
            for (int i = 1; i < 3; i++) CollectionAssert.AreNotEqual(three[0].mesh.vertices, three[i].mesh.vertices, type);
            Assert.AreSame(three[0].mesh, Model(type, 7).mesh, "aynı numara kalanı aynı model");
        }

        /// Kayıttaki masanın ölçüsü, oturma yeri, çarpışması ve fiş yerleri değişmez.
        [Test] public void Every_look_takes_the_same_place([ValueSource(nameof(Varied))] string type, [Values(0, 1)] int variant)
        {
            if (variant > 0 && Catalog.Get(type).variants == null) return;
            var plain = Model(type, 0, d => d.variant = variant);
            for (int id = 1; id <= 3; id++)
            {
                var b = Model(type, id, d => d.variant = variant);
                Assert.AreEqual((plain.footC, plain.footS, plain.height), (b.footC, b.footS, b.height));
                CollectionAssert.AreEqual(plain.seats.Select(s => (s.pos, s.yaw, s.height, s.kind)), b.seats.Select(s => (s.pos, s.yaw, s.height, s.kind)));
                CollectionAssert.AreEqual(plain.partMeshes.Select(p => (p.kind, p.pos)), b.partMeshes.Select(p => (p.kind, p.pos)));
                CollectionAssert.AreEqual(plain.nav ?? new(), b.nav ?? new());
                Assert.AreEqual((plain.bank, plain.shoe, plain.layout), (b.bank, b.shoe, b.layout));
                Assert.Less((plain.mesh.bounds.size - b.mesh.bounds.size).magnitude, .08f, "gövde büyümedi");
                Assert.Less(b.mesh.triangles.Length / 3, type switch { "stool" => 900, "chair" => 650, _ => 9500 }, "model ağırlaşmadı");
            }
        }

        [Test] public void The_look_comes_from_the_number_and_nothing_else()
        {
            var d = D("roulette", 8);
            int look = Shapes.Look(d);
            (d.x, d.z, d.rot, d.colA, d.wear) = (3, 2, 90, 2, 40);
            Assert.AreEqual(look, Shapes.Look(JsonUtility.FromJson<ItemData>(JsonUtility.ToJson(d))), "taşıma, boya ve kayıt değiştirmez");
            Assert.AreEqual(0, Shapes.Look(D("roulette")), "dükkân resmi ilk çeşittir");
            Assert.AreEqual(0, Shapes.Look(D("slot", 5)));
        }

        [Test] public void Old_modes_keep_their_furniture()
        {
            Game.Close();
            Assert.IsFalse(GameMode.HouseEdge);
            foreach (var type in Varied)
            {
                Assert.AreEqual("", Shapes.Local(D(type, 5)));
                Assert.AreSame(Model(type, 4).mesh, Model(type, 5).mesh, type);
            }
        }

        // ---------- yere ve yerine oturma ----------
        static Bounds Box(Built b) => b.mesh.bounds;

        [Test] public void The_safe_stands_on_the_floor_inside_its_place([Values(0, 1, 2, 3, 4)] int colour)
        {
            var b = Model("safe", 0, d => d.colA = colour);
            Assert.AreEqual((new Vector2(0, -.02f), new Vector2(.84f, .78f)), (b.footC, b.footS), "eski kayıttaki yeri aynı");
            Assert.AreEqual(0, Box(b).min.y, .005f, "havada durmaz");
            Assert.LessOrEqual(Box(b).max.x, .425f); Assert.GreaterOrEqual(Box(b).min.x, -.425f);
            Assert.LessOrEqual(Box(b).max.z, .39f); Assert.GreaterOrEqual(Box(b).min.z, -.48f, "yalnız kol biraz taşar, eskisi gibi");
            Assert.Less(b.mesh.triangles.Length / 3, 9000);
        }

        [Test] public void The_stage_steps_fill_the_cut_corners([Values(2.5f, 3.2f, 5f, 9f)] float len, [Values(1.5f, 2.4f, 6f)] float wid)
        {
            var b = Model("stage", 0, d => (d.len, d.wid) = (len, wid));
            Assert.Less(Vector2.Distance(new Vector2(len, wid), b.footS), .001f); // önbellekteki model oda boyundan hesaplanmış olabilir
            Assert.AreEqual(0, Box(b).min.y, .001f);
            Assert.LessOrEqual(Box(b).max.x, len / 2 + .035f); Assert.LessOrEqual(-Box(b).min.z, wid / 2 + .035f);
            float cut = Mathf.Min(len * .22f, wid * .4f);
            foreach (int e in new[] { -1, 1 })
            {
                // köşenin boşluğunda, platformdan alçak iki ayrı basamak yüksekliği
                var tops = b.mesh.vertices.Where(v => e * v.x + -v.z > len / 2 + wid / 2 - cut + .05f && v.y > .02f).Select(v => Mathf.Round(v.y * 100)).Distinct().ToList();
                Assert.IsTrue(tops.Any(y => y is > 7 and < 11) && tops.Any(y => y is > 16 and < 20), $"basamak yok: {string.Join(", ", tops)}");
                Assert.IsTrue(tops.All(y => y < 25), "köşede platformdan yüksek bir şey yok");
            }
        }

        [Test] public void The_speakers_hang_above_everyone_on_both_sides([Values(2.5f, 3.2f, 9f)] float len)
        {
            var b = Model("curtain", 0, d => d.len = len);
            Assert.AreEqual(new Vector2(len, .4f), b.footS);
            var front = b.mesh.vertices.Where(v => v.z < -.24f).ToList();
            Assert.IsNotEmpty(front);
            Assert.Greater(front.Min(v => v.y), 1.7f, "başa çarpmaz");
            Assert.IsTrue(front.Any(v => v.x < -len / 2 + .3f) && front.Any(v => v.x > len / 2 - .3f), "iki yanda da var");
            Assert.IsFalse(front.Any(v => Mathf.Abs(v.x) < len / 2 - .4f), "ortada perdeyi örtmez");
        }
    }
}
