using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Yeni masa modelleri (#955): rulet, blackjack, poker ve Hi-Lo.
    public class FurnitureTests
    {
        static readonly string[] Models = { "roulette", "roulettewheel", "blackjack", "poker", "hilo" };
        static readonly string[] Tables = { "roulette", "blackjack", "poker", "hilo" };

        [SetUp] public void Up() { Game.Close(); GameMode.OldMenu = false; }
        [TearDown] public void Down() { Game.Close(); GameMode.OldMenu = false; }

        static ItemData Data(string type, float len = 0, float wid = 0, int variant = 0, int id = 0, int colA = -1, int colB = -1)
        {
            var d = Catalog.Get(type).NewData();
            if (len > 0) d.len = len; if (wid > 0) d.wid = wid;
            d.variant = variant; d.id = id; d.seats = FixedSize.AllSeats;
            if (colA >= 0) d.colA = colA; if (colB >= 0) d.colB = colB;
            return d;
        }

        static Built New(ItemData d)
        {
            Game.Close(); GameMode.OldMenu = false;
            Game.Open(new Shop()).NewGame();
            return Catalog.Build(d);
        }

        static Built Old(ItemData d)
        {
            Game.Close(); GameMode.OldMenu = false;
            return Catalog.Build(d);
        }

        static IEnumerable<Rect> PrintRects(Built b)
        {
            for (int s = 0; s < b.subs.Length; s++)
            {
                if (b.subs[s] != (int)Sub.Print) continue;
                foreach (int i in b.mesh.GetTriangles(s)) yield return new Rect(b.mesh.uv[i], Vector2.zero);
            }
        }

        static bool ContainsPrint(Built b, string region)
        {
            var r = PrintAtlas.Get(region);
            return PrintRects(b).Any(p => p.x >= r.xMin - .001f && p.x <= r.xMax + .001f && p.y >= r.yMin - .001f && p.y <= r.yMax + .001f);
        }

        // ---------- model dosyaları ----------

        [Test] public void The_models_are_whole_and_point_outwards([ValueSource(nameof(Models))] string name)
        {
            var m = ModelFile.Get(name);
            Assert.IsNotNull(m, name);
            Assert.AreEqual(m.corners.Length, m.colours.Length * 3);
            Assert.IsTrue(m.corners.All(c => c >= 0 && c < m.points.Length));
            Assert.IsTrue(m.colours.All(c => c < m.slots.Length));
            Assert.IsTrue(m.normals.All(n => Mathf.Abs(n.magnitude - 1) < .01f));
            foreach (var s in m.slots) if (s is not ("A" or "B" or "B2")) Assert.IsTrue(Enum.TryParse<Pal>(s, out _), name + ": " + s + " Palette'te yok");
            Assert.LessOrEqual(m.colours.Length, ModelFile.Get("piano").colours.Length, name + " piyanodan ağır");
            int wrong = 0;
            for (int i = 0; i < m.corners.Length; i += 3)
            {
                Vector3 a = m.points[m.corners[i]], b = m.points[m.corners[i + 1]], c = m.points[m.corners[i + 2]];
                var light = m.normals[m.corners[i]] + m.normals[m.corners[i + 1]] + m.normals[m.corners[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), light) < 0) wrong++;
            }
            Assert.Less(wrong, m.colours.Length / 200f, name + " ters yüz");
        }

        [TestCase("roulette")] [TestCase("blackjack")] [TestCase("poker")] [TestCase("hilo")]
        public void The_tables_wear_the_chosen_cloth_and_wood(string type)
        {
            var def = Catalog.Get(type);
            int clothA = Array.IndexOf(def.a.options, Pal.FeltRed), clothB = Array.IndexOf(def.a.options, Pal.FeltBlue);
            int woodA = Array.IndexOf(def.b.options, Pal.WoodLight), woodB = Array.IndexOf(def.b.options, Pal.WoodDark);
            Assert.GreaterOrEqual(clothA, 0); Assert.GreaterOrEqual(clothB, 0); Assert.GreaterOrEqual(woodA, 0); Assert.GreaterOrEqual(woodB, 0);
            Vector2[] Uv(int a, int b) => New(Data(type, colA: a, colB: b)).mesh.uv;
            var first = Uv(clothA, woodA); var second = Uv(clothB, woodB);
            Assert.IsTrue(first.Contains(Palette.UV(Pal.FeltRed)), type + " kumaş birinci renk");
            Assert.IsTrue(first.Contains(Palette.UV(Pal.WoodLight)), type + " ahşap birinci renk");
            Assert.IsTrue(second.Contains(Palette.UV(Pal.FeltBlue)), type + " kumaş ikinci renk");
            Assert.IsTrue(second.Contains(Palette.UV(Pal.WoodDark)), type + " ahşap ikinci renk");
            Assert.IsFalse(second.Contains(Palette.UV(Pal.FeltRed)), type + " kumaş değişti");
        }

        // ---------- ölçü, koltuk, fiş, kart, krupiye ----------

        /// Rulet koltukları House Edge'de açık aralıkla dizilir; eskiden de öyleydi, bu yüzden x dışındaki yerler kıyaslanır.
        static void SameSeats(string type, Built old, Built now, string at)
        {
            Assert.AreEqual(old.seats.Count, now.seats.Count, at + " koltuk sayısı");
            for (int i = 0; i < old.seats.Count; i++)
            {
                var a = old.seats[i]; var b = now.seats[i];
                Assert.AreEqual((a.yaw, a.height, a.kind), (b.yaw, b.height, b.kind), at + $" koltuk {i}");
                Assert.AreEqual(a.pos.y, b.pos.y, .0001f, at);
                Assert.AreEqual(a.pos.z, b.pos.z, .0001f, at);
                if (type != "roulette" || a.kind != SeatKind.Table) Assert.AreEqual(a.pos.x, b.pos.x, .0001f, at + $" koltuk {i} x");
            }
        }

        static void SameParts(string type, Built old, Built now, string at)
        {
            CollectionAssert.AreEqual(old.partMeshes.Select(p => p.kind), now.partMeshes.Select(p => p.kind), at + " parçalar");
            for (int i = 0; i < old.partMeshes.Count; i++)
            {
                var a = old.partMeshes[i].pos; var b = now.partMeshes[i].pos; string kind = old.partMeshes[i].kind;
                Assert.AreEqual(a.y, b.y, .0001f, at + " " + kind); Assert.AreEqual(a.z, b.z, .0001f, at + " " + kind);
                if (type != "roulette" || !kind.StartsWith("seat")) Assert.AreEqual(a.x, b.x, .0001f, at + " " + kind);
            }
        }

        [TestCase("roulette", 2.8f, 1.3f)] [TestCase("blackjack", 2.2f, 1.3f)] [TestCase("poker", 2.6f, 1.4f)] [TestCase("hilo", 1.8f, 1.1f)]
        public void New_tables_keep_the_old_places(string type, float len, float wid)
        {
            for (int variant = 0; variant <= 1; variant++)
            {
                var old = Old(Data(type, len, wid, variant, id: 1));
                var now = New(Data(type, len, wid, variant, id: 1));
                string at = $"{type} v={variant}";
                Assert.AreEqual((old.footC, old.footS, old.height, old.maxSeats), (now.footC, now.footS, now.height, now.maxSeats), at + " ölçü");
                SameSeats(type, old, now, at);
                SameParts(type, old, now, at);
                CollectionAssert.AreEqual(old.nav ?? new(), now.nav ?? new(), at + " yürüme engeli");
                Assert.AreEqual((old.bank, old.shoe, old.layout), (now.bank, now.shoe, now.layout), at + " fiş/kart yeri");
            }
        }

        [TestCase("roulette", 2.2f, 1.1f)] [TestCase("roulette", 2.2f, 1.8f)] [TestCase("roulette", 4.4f, 1.8f)]
        [TestCase("blackjack", 1.6f, 1.1f)] [TestCase("blackjack", 3.4f, 1.7f)] [TestCase("blackjack", 1.6f, 1.7f)]
        [TestCase("poker", 1.8f, 1.2f)] [TestCase("poker", 4.4f, 1.8f)] [TestCase("poker", 1.8f, 1.8f)]
        [TestCase("hilo", 1.4f, .9f)] [TestCase("hilo", 2.6f, 1.4f)] [TestCase("hilo", 2.6f, .9f)]
        public void New_tables_keep_the_old_places_at_every_size(string type, float len, float wid)
        {
            var old = Old(Data(type, len, wid, 0, id: 2));
            var now = New(Data(type, len, wid, 0, id: 2));
            string at = $"{type} {len}x{wid}";
            Assert.AreEqual((old.footC, old.footS, old.height, old.maxSeats), (now.footC, now.footS, now.height, now.maxSeats), at);
            SameSeats(type, old, now, at);
            SameParts(type, old, now, at);
            Assert.AreEqual((old.bank, old.shoe, old.layout), (now.bank, now.shoe, now.layout), at);
        }

        /// Boy ve en ayarı modeli gerçekten büyütür; en küçükte ve en büyükte masa ayak izinin içinde kalır.
        [TestCase("roulette", 2.2f, 1.1f, 4.4f, 1.8f)] [TestCase("blackjack", 1.6f, 1.1f, 3.4f, 1.7f)]
        [TestCase("poker", 1.8f, 1.2f, 4.4f, 1.8f)] [TestCase("hilo", 1.4f, .9f, 2.6f, 1.4f)]
        public void Model_follows_length_and_width(string type, float minL, float minW, float maxL, float maxW)
        {
            var small = New(Data(type, minL, minW, 0, id: 3));
            var big = New(Data(type, maxL, maxW, 0, id: 3));
            Assert.Greater(big.mesh.bounds.size.x, small.mesh.bounds.size.x + .4f, type + " uzunluk");
            Assert.Greater(big.mesh.bounds.size.z, small.mesh.bounds.size.z + .15f, type + " genişlik");
            foreach (var (b, L, W) in new[] { (small, minL, minW), (big, maxL, maxW) })
            {
                var m = b.mesh.bounds; float x0 = b.footC.x - b.footS.x / 2 - .02f, x1 = b.footC.x + b.footS.x / 2 + .02f, z0 = b.footC.y - b.footS.y / 2 - .02f, z1 = b.footC.y + b.footS.y / 2 + .02f;
                Assert.GreaterOrEqual(m.min.x, x0, type); Assert.LessOrEqual(m.max.x, x1, type);
                Assert.GreaterOrEqual(m.min.z, z0, type); Assert.LessOrEqual(m.max.z, z1, type);
                Assert.AreEqual(0, m.min.y, .005f, type + " yere basar");
                Assert.Less(m.max.y, b.height + .1f, type + " yükseklik");
            }
            Assert.Less(ModelFile.Get(type).colours.Length, 9500, type + " model ağır");
        }

        // ---------- yazılar ve yeni çuha baskısı ----------

        [Test]
        public void The_poker_felt_has_its_own_print()
        {
            var r = PrintAtlas.Get("poker");
            Assert.Greater(r.width, .2f); Assert.Greater(r.height, .1f);
            var b = New(Data("poker"));
            Assert.IsTrue(ContainsPrint(b, "poker"), "poker çuha yazısı");
        }

        [Test]
        public void The_blackjack_print_follows_the_rule()
        {
            var d = Data("blackjack");
            HouseEdge.SetRule(d, 1);
            Assert.IsTrue(ContainsPrint(New(d.Clone()), "blackjack65"), "6'ya 5 yazısı");
            HouseEdge.SetRule(d, 0);
            Assert.IsTrue(ContainsPrint(New(d.Clone()), "blackjack"), "3'e 2 yazısı");
        }

        [Test]
        public void HiLo_uses_the_game_chair_not_a_broken_one()
        {
            var m = ModelFile.Get("hilo");
            CollectionAssert.DoesNotContain(m.slots, "GreenDark");
            var b = New(Data("hilo"));
            Assert.AreEqual(4, b.maxSeats);
            Assert.AreEqual(4, b.seats.Count(s => s.kind == SeatKind.Table));
            Assert.IsTrue(b.mesh.triangles.Length / 3 < 8500);
        }

        // ---------- eski modlar ----------

        [TestCase("roulette")] [TestCase("blackjack")] [TestCase("poker")] [TestCase("hilo")]
        public void Old_modes_keep_the_old_table(string type)
        {
            Game.Close(); GameMode.OldMenu = true;
            Assert.IsFalse(GameMode.HouseEdge);
            var d = Data(type, id: 5);
            var b = Catalog.Build(d);
            Assert.AreEqual("", Shapes.Local(d));
            Assert.IsTrue(b.partMeshes.Exists(p => p.kind == TableBets.Still), type);
            if (type == "roulette") Assert.IsTrue(b.partMeshes.Exists(p => p.kind == "wheel") && b.partMeshes.Exists(p => p.kind == "ball"));
            if (type == "hilo") Assert.IsTrue(b.partMeshes.Exists(p => p.kind == "flip"));
        }
    }

    public class CounterTests
    {
        [TearDown] public void Down() => Game.Close();

        [TestCase("bar", 1.6f, 4.8f, 8f)]
        [TestCase("tea", 1.2f, 1.8f, 2.4f)]
        [TestCase("cashier", 1.6f, 4.4f, 7f)]
        [TestCase("safe", 0f, 0f, 0f)]
        [TestCase("soba", 0f, 0f, 0f)]
        public void Counter_models(string type, float min, float mid, float max)
        {
            var def = Catalog.Get(type);
            foreach (float len in new[] { min, mid, max }.Distinct())
            {
                Game.Close();
                var d = def.NewData();
                d.len = len;
                if (type == "bar") d.seats = Mathf.FloorToInt(len / .5f);
                var old = Catalog.Build(d);
                var g = Make.Map();
                g.MoveIn(VenueDefs.Of(3).Make(), 0);
                var first = Catalog.Build(d);
                Assert.AreNotSame(old.mesh, first.mesh);
                Assert.AreEqual((old.footC, old.footS, old.maxSeats), (first.footC, first.footS, first.maxSeats));
                Assert.AreEqual(old.nav, first.nav);
                CollectionAssert.AreEqual(old.lights, first.lights);
                CollectionAssert.AreEqual(old.partMeshes.Select(p => p.kind), first.partMeshes.Select(p => p.kind));
                // Eski modda bar daha alçak, gişede yalnız çift numaralı pencereler dolu.
                var seats = old.seats.Where(p => p.kind != SeatKind.Cashier).ToArray();
                if (type == "bar")
                    for (int i = 0; i < seats.Length - 1; i++) seats[i].height = Shapes.BarSeat + .01f;
                CollectionAssert.AreEqual(seats, first.seats.Where(p => p.kind != SeatKind.Cashier));
                if (type == "cashier")
                    CollectionAssert.AreEqual(seats.Select(p => new SeatSpec { pos = new Vector3(p.pos.x, 0, .42f), yaw = 180, kind = SeatKind.Cashier }),
                        first.seats.Where(p => p.kind == SeatKind.Cashier));

                var limit = old.mesh.bounds;
                if (type == "bar") limit.Encapsulate(Vector3.up * (Shapes.BarTop + Shapes.BeerTapHandleTopY));
                limit.Expand(.06f);
                for (d.colA = 0; d.colA < (def.a?.options.Length ?? 1); d.colA++)
                    for (d.colB = 0; d.colB < (def.b?.options.Length ?? 1); d.colB++)
                    {
                        var b = Catalog.Build(d);
                        Assert.LessOrEqual((b.mesh.triangles.Length + b.partMeshes.Sum(p => p.mesh.triangles.Length)) / 3, 9210, d.ShapeKey);
                        var box = b.mesh.bounds;
                        foreach (var p in b.partMeshes)
                        {
                            box.Encapsulate(p.pos + p.mesh.bounds.min);
                            box.Encapsulate(p.pos + p.mesh.bounds.max);
                        }
                        Assert.IsTrue(limit.Contains(box.min) && limit.Contains(box.max), d.ShapeKey);
                        Assert.AreEqual(0, box.min.y, .005f);
                        if (def.a != null) CollectionAssert.Contains(b.mesh.uv, Palette.UV(def.a.options[d.colA]));
                        if (def.b != null) CollectionAssert.Contains(b.mesh.uv, Palette.UV(def.b.options[d.colB]));
                    }
                Game.Close();
                d.colA = d.colB = 0;
                Assert.AreSame(old.mesh, Catalog.Build(d).mesh);
            }
        }

        [Test] public void Counter_details()
        {
            Game.Open();
            bool Has(Mesh m, Pal colour, System.Func<Vector3, bool> at)
            {
                var uv = m.uv;
                return m.vertices.Where((p, i) => uv[i] == Palette.UV(colour)).Any(at);
            }
            var safe = Catalog.Build(Catalog.Get("safe").NewData()).mesh;
            Assert.IsTrue(Has(safe, Pal.White, p => p.y > .85f && p.z < -.34f));
            var d = Catalog.Get("tea").NewData();
            d.len = 1.2f;
            var tea = Catalog.Build(d);
            Assert.IsTrue(Has(tea.mesh, Pal.Steel, p => Mathf.Abs(p.x) < .1f && p.y > 1 && p.z < -.25f));
            Assert.IsTrue(Has(tea.mesh, Pal.Zinc, p => p.z > .25f && p.y > 1.3f));
            CollectionAssert.AreEqual(Enumerable.Range(0, TeaService.TrayCapacity).Select(TeaService.CupPart),
                tea.partMeshes.Select(p => p.kind));
        }
    }
}
