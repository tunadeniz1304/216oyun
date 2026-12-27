using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Masa kaplama kutuları, çakışan koltuk koruması, müzik kutusu ve kasa bankosu (#782).
    public class TableSpaceTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        StoryUI oldUI;

        [SetUp]
        public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            world.data.room.w = 16;
            world.data.room.d = 12;
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
        }

        [TearDown]
        public void Down()
        {
            Game.Close();
            GameMode.OldMenu = false;
            Sim.Hold = false;
            Litter.Clear();
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        // ---------- blackjack ve poker kutuları ----------

        [Test]
        public void Blackjack_box_contains_every_chair_for_all_allowed_sizes_and_variants()
        {
            var g = Game.Open(Game.FindSystems());
            g.NewGame();
            var def = Catalog.Get("blackjack");
            int steps = Mathf.RoundToInt((def.len.max - def.len.min) / def.len.step);
            for (int li = 0; li <= steps; li++)
            {
                float len = def.len.min + li * def.len.step;
                foreach (float wid in new[] { def.wid.min, def.wid.def, def.wid.max })
                    foreach (int variant in new[] { 0, 1 })
                        foreach (int seats in new[] { 1, 2, FixedSize.AllSeats })
                            for (int id = 1; id <= Shapes.Looks; id++)
                            {
                                var d = def.NewData();
                                (d.id, d.len, d.wid, d.variant, d.seats) = (id, len, wid, variant, seats);
                                var b = Catalog.Build(d);
                                var m = b.mesh.bounds;
                                float minX = b.footC.x - b.footS.x / 2f, maxX = b.footC.x + b.footS.x / 2f;
                                float minZ = b.footC.y - b.footS.y / 2f, maxZ = b.footC.y + b.footS.y / 2f;
                                string at = $"L={len:0.0} W={wid:0.0} v={variant} s={seats} id={id}";

                                Assert.GreaterOrEqual(m.min.x, minX - .005f, "sol taşma " + at);
                                Assert.LessOrEqual(m.max.x, maxX + .005f, "sağ taşma " + at);
                                Assert.GreaterOrEqual(m.min.z, minZ - .005f, "ön taşma " + at);
                                Assert.LessOrEqual(m.max.z, maxZ + .005f, "arka taşma " + at);

                                foreach (var seat in b.seats)
                                {
                                    if (seat.kind != SeatKind.Table) continue;
                                    Assert.That(seat.pos.x, Is.InRange(minX + .19f, maxX - .19f), "koltuk x " + at);
                                    Assert.That(seat.pos.z, Is.InRange(minZ + .19f, maxZ - .19f), "koltuk z " + at);
                                }

                                Assert.IsNotNull(b.nav, "yürüme engeli yalnız masa gövdesi olmalı " + at);
                                Assert.AreEqual(1, b.nav.Count, at);
                                Assert.AreEqual(len, b.nav[0].width, .001f, at);
                                Assert.AreEqual(wid, b.nav[0].height, .001f, at);
                            }
            }
        }

        [Test]
        public void Poker_box_contains_every_chair_for_all_allowed_sizes_and_variants()
        {
            var def = Catalog.Get("poker");
            foreach (float len in new[] { def.len.min, def.len.def, def.len.max })
                foreach (float wid in new[] { def.wid.min, def.wid.def, def.wid.max })
                    foreach (int variant in new[] { 0, 1 })
                    {
                        var d = def.NewData();
                        (d.len, d.wid, d.variant, d.seats) = (len, wid, variant, FixedSize.AllSeats);
                        var b = Catalog.Build(d);
                        var m = b.mesh.bounds;
                        float minX = b.footC.x - b.footS.x / 2f, maxX = b.footC.x + b.footS.x / 2f;
                        float minZ = b.footC.y - b.footS.y / 2f, maxZ = b.footC.y + b.footS.y / 2f;
                        string at = $"poker L={len:0.0} W={wid:0.0} v={variant}";

                        Assert.GreaterOrEqual(m.min.x, minX - .005f, at);
                        Assert.LessOrEqual(m.max.x, maxX + .005f, at);
                        Assert.GreaterOrEqual(m.min.z, minZ - .005f, at);
                        Assert.LessOrEqual(m.max.z, maxZ + .005f, at);
                        Assert.IsNotNull(b.nav, at);
                        Assert.AreEqual(len, b.nav[0].width, .001f, at);
                        Assert.AreEqual(wid, b.nav[0].height, .001f, at);
                    }
        }

        [Test]
        public void Two_blackjack_tables_cannot_be_placed_so_chairs_overlap([Values(0f, 45f, 90f)] float rot)
        {
            var first = Catalog.Get("blackjack").NewData();
            (first.x, first.z, first.rot, first.variant, first.seats) = (-2f, 0f, 0f, 1, FixedSize.AllSeats);
            var p1 = world.Add(first);
            var seats1 = p1.seats.Where(s => s.spec.kind == SeatKind.Table).Select(s => new Vector2(s.Pos.x, s.Pos.z)).ToList();
            var body1 = p1.NavBlocks().ToList();

            var second = Catalog.Get("blackjack").NewData();
            (second.rot, second.variant, second.seats) = (rot, 1, FixedSize.AllSeats);
            var b2 = Catalog.Build(second);

            // Önceki dar kutunun izin verdiği yakın mesafede çakışan hiçbir konum geçmemeli.
            for (float x = -2f; x <= 3f; x += .25f)
                for (float z = -2.5f; z <= 2.5f; z += .25f)
                {
                    (second.x, second.z) = (x, z);
                    if (!world.CanPlace(second, out _)) continue;
                    var q = Quaternion.Euler(0, rot, 0);
                    var body2 = PlacedItem.NavBlocksOf(second, b2).ToList();
                    foreach (var s in b2.seats)
                    {
                        if (s.kind != SeatKind.Table) continue;
                        var wp = new Vector3(x, 0, z) + q * s.pos;
                        var sp = new Vector2(wp.x, wp.z);
                        foreach (var a in seats1)
                            Assert.Greater((a - sp).magnitude, .42f, $"koltuklar çakıştı rot={rot} ({x:0.00},{z:0.00})");
                        foreach (var box in body1)
                            Assert.IsFalse(box.Contains(sp, .15f), $"koltuk ilk masanın içinde rot={rot} ({x:0.00},{z:0.00})");
                    }
                    foreach (var a in seats1)
                        foreach (var box in body2)
                            Assert.IsFalse(box.Contains(a, .15f), $"ilk koltuk ikinci masanın içinde rot={rot} ({x:0.00},{z:0.00})");
                }

            // İzin verilen en yakın konumda iki masanın bütün koltukları ulaşılabilir olmalı.
            second.z = 0f;
            bool found = false;
            for (float x = -1f; x <= 6f; x += .05f)
            {
                second.x = x;
                if (world.CanPlace(second, out _)) { found = true; break; }
            }
            Assert.IsTrue(found, "ikinci blackjack için yer bulunamadı");
            var p2 = world.Add(second);
            foreach (var p in new[] { p1, p2 })
                foreach (var s in p.seats)
                    Assert.IsTrue(Agent.Reachable(s), $"koltuğa ulaşılamıyor rot={rot} {s.spec.kind}");
        }

        // ---------- çakışan koltuk koruması ----------

        [Test]
        public void Overlapping_seats_and_seats_inside_another_table_are_blocked_and_old_saves_stay()
        {
            // Eski kayıttaki gibi iki blackjack birbirine çok yakın: ikisi de silinmez ama çakışan koltuk kapanır.
            var layout = new LayoutData { nextId = 3 };
            layout.room.w = 16;
            layout.room.d = 12;
            var a = Catalog.Get("blackjack").NewData();
            (a.id, a.x, a.z, a.rot, a.seats) = (1, -1.2f, 0f, 0f, FixedSize.AllSeats);
            var b = Catalog.Get("blackjack").NewData();
            (b.id, b.x, b.z, b.rot, b.seats) = (2, 1.2f, 0f, 0f, FixedSize.AllSeats);
            layout.items.Add(a);
            layout.items.Add(b);
            world.Apply(layout, false);

            Assert.AreEqual(2, world.items.Count, "eski kayıttaki masalar kaybolmamalı");
            var p1 = world.items[1];
            var p2 = world.items[2];
            int blockedPairs = 0;
            foreach (var s1 in p1.seats.Where(s => !s.IsStaff))
                foreach (var s2 in p2.seats.Where(s => !s.IsStaff))
                {
                    if ((s1.Pos - s2.Pos).magnitude >= .35f) continue;
                    blockedPairs++;
                    Assert.IsFalse(Agent.Reachable(s1) && Agent.Reachable(s2), "aynı yerdeki iki koltuk birden açık olmamalı");
                }
            Assert.Greater(blockedPairs, 0, "yakın masalarda çakışan koltuk olmalı");

            // İkinci masa birincinin sandalyesini kendi gövdesinin içine alsın.
            var moved = b.Clone();
            (moved.x, moved.z, moved.rot) = (.55f, -.45f, 90f);
            world.Replace(moved, false);
            var body2 = p2.NavBlocks().ToList();
            int inside = 0;
            foreach (var s1 in p1.seats.Where(s => !s.IsStaff))
            {
                var pt = new Vector2(s1.Pos.x, s1.Pos.z);
                if (!body2.Exists(box => box.Contains(pt, .05f))) continue;
                inside++;
                Assert.IsTrue(s1.blocked, "başka masanın gövdesindeki koltuk kapalı olmalı");
                Assert.IsFalse(Agent.Reachable(s1));
            }
            Assert.Greater(inside, 0, "test en az bir koltuğu masanın gövdesine düşürmeli");

            // Engel kalkınca koltuklar yeniden açılır.
            world.Remove(2);
            foreach (var s1 in p1.seats)
            {
                Assert.IsFalse(s1.blocked);
                Assert.IsTrue(Agent.Reachable(s1));
            }
        }

        // ---------- hazır salonlar ----------

        [Test]
        public void Ready_made_halls_still_furnish_completely()
        {
            // Kulüp ve kumarhane ana salonları (Crowded) yeni blackjack kutusuyla tamamen sığar.
            foreach (int tier in new[] { 2, 3 })
            {
                var g = Game.Open(Game.FindSystems());
                g.NewGame();
                Assert.IsNull(g.Find<Moving>().Jump(tier));
                g.Core.seed = 782;
                g.Set(Stat.Cash, 80000, "test");
                world.Apply(g.Venue.hall, false);
                world.ClearUndo();
                world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };

                int left = tier == 2 ? ClubVenue.Furnish(g, false) : CasinoVenue.Furnish(g, false);
                Assert.AreEqual(0, left, $"tier {tier} ana salonu tam sığmadı");
                foreach (var p in world.items.Values)
                    foreach (var s in p.seats)
                        Assert.IsTrue(Agent.Reachable(s), $"tier {tier} {p.data.type} ({p.data.x}, {p.data.z}) {s.spec.kind}");
                Game.Close();
            }

            // Eski mod salonları eksiksiz açılır.
            GameMode.OldMenu = true;
            foreach (var l in new[] { SampleHall.Make(), StoryHall.Make(), StoryHall.BackRoom() })
            {
                int n = l.items.Count;
                world.Apply(l, false);
                Assert.AreEqual(n, world.items.Count);
            }
        }

        // ---------- müzik kutusu ----------

        [Test]
        public void Jukebox_back_and_bottom_are_closed()
        {
            var b = Catalog.Build(Catalog.Get("jukebox").NewData());
            var mesh = b.mesh;
            var verts = mesh.vertices;
            var edges = new Dictionary<(Vector3Int, Vector3Int), int>();
            float backArea = 0f, bottomArea = 0f;

            for (int sm = 0; sm < mesh.subMeshCount; sm++)
            {
                var tris = mesh.GetTriangles(sm);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    Vector3 v0 = verts[tris[i]], v1 = verts[tris[i + 1]], v2 = verts[tris[i + 2]];
                    var cross = Vector3.Cross(v1 - v0, v2 - v0);
                    float area = cross.magnitude * .5f;
                    if (area < 1e-8f) continue;
                    var n = cross / (area * 2f);
                    float midZ = (v0.z + v1.z + v2.z) / 3f, midY = (v0.y + v1.y + v2.y) / 3f;
                    if (n.z > .9f && midZ > .27f) backArea += area;
                    if (n.y < -.9f && midY < .09f) bottomArea += area;

                    var q = new[] { Key(v0), Key(v1), Key(v2) };
                    var p = new[] { v0, v1, v2 };
                    for (int e = 0; e < 3; e++)
                    {
                        int next = (e + 1) % 3;
                        if (p[e].z <= .05f || p[next].z <= .05f) continue;
                        var k = Compare(q[e], q[next]) <= 0 ? (q[e], q[next]) : (q[next], q[e]);
                        edges[k] = edges.GetValueOrDefault(k) + 1;
                    }
                }
            }

            Assert.Greater(backArea, .5f, "müzik kutusunun arka yüzü kapalı olmalı");
            Assert.Greater(bottomArea, .3f, "müzik kutusunun alt yüzü kapalı olmalı");
            int open = edges.Values.Count(c => c < 2);
            Assert.AreEqual(0, open, $"müzik kutusunun arka/alt gövdesinde {open} açık kenar var");
        }

        static Vector3Int Key(Vector3 v) => Vector3Int.RoundToInt(v * 5000f);
        static int Compare(Vector3Int a, Vector3Int b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y != b.y ? a.y.CompareTo(b.y) : a.z.CompareTo(b.z);

        // ---------- kasa bankosu ----------

        [Test]
        public void Cashier_has_side_panels_at_both_ends_inside_box()
        {
            var def = Catalog.Get("cashier");
            foreach (float len in new[] { def.len.min, 2.4f, def.len.def, 4.8f, def.len.max })
                foreach (int wood in new[] { 0, 3, 4 })
                {
                    var d = def.NewData();
                    (d.len, d.colB) = (len, wood);
                    var b = Catalog.Build(d);
                    var m = b.mesh.bounds;
                    string at = $"cashier L={len:0.0} wood={wood}";

                    Assert.GreaterOrEqual(m.min.x, b.footC.x - b.footS.x / 2f - .01f, at);
                    Assert.LessOrEqual(m.max.x, b.footC.x + b.footS.x / 2f + .01f, at);
                    Assert.GreaterOrEqual(m.min.z, b.footC.y - b.footS.y / 2f - .01f, at);
                    Assert.LessOrEqual(m.max.z, b.footC.y + b.footS.y / 2f + .01f, at);
                    Assert.LessOrEqual(m.max.y, b.height + .02f, at);

                    var verts = b.mesh.vertices;
                    bool leftLow = false, rightLow = false, leftHigh = false, rightHigh = false;
                    var clerks = b.seats.Where(s => s.kind == SeatKind.Cashier).ToList();
                    foreach (var v in verts)
                    {
                        if (v.z > .25f)
                        {
                            if (v.x < -len / 2f + .08f) { if (v.y is > .15f and < .8f) leftLow = true; if (v.y is > .95f and < 1.5f) leftHigh = true; }
                            if (v.x > len / 2f - .08f) { if (v.y is > .15f and < .8f) rightLow = true; if (v.y is > .95f and < 1.5f) rightHigh = true; }
                            foreach (var c in clerks)
                                Assert.Greater(Mathf.Abs(v.x - c.pos.x), .35f, "yan panel kasiyerin içinden geçmemeli " + at);
                        }
                        if (Mathf.Abs(v.x) > len / 2f - .06f && v.y > .92f)
                            Assert.GreaterOrEqual(v.z, -.04f, "yan kabin misafir tarafına taşmamalı " + at);
                    }
                    Assert.IsTrue(leftLow && leftHigh, "sol yan panel eksik " + at);
                    Assert.IsTrue(rightLow && rightHigh, "sağ yan panel eksik " + at);
                }
        }
    }
}
