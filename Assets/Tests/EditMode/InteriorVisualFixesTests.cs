using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Issue #733: tavan avize/lambalarının kaldırılması, blackjack çuhası kural uyumu, tuvalet/bar mahremiyeti,
    /// kasa odası güvenliği, oda kapı kemerleri, rulet koltuk aralığı, makine çeşitliliği ve bar tezgâhı detayları.
    public class InteriorVisualFixesTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        StoryUI oldUI;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
        }

        [TearDown] public void Down()
        {
            Game.Close();
            GameMode.OldMenu = false;
            Sim.Hold = false;
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        static ItemData D(string type, int id = 0) { var d = Catalog.Get(type).NewData(); d.id = id; return d; }

        static (Mesh mesh, int[] subs) BuildMesh(Action<MeshKit> draw)
        {
            var k = new MeshKit();
            draw(k);
            Assert.IsFalse(k.Empty);
            return (k.ToMesh("test", out var subs), subs);
        }

        static HashSet<string> PaletteKeys(Action<MeshKit> draw)
        {
            var (m, subs) = BuildMesh(draw);
            int pi = Array.IndexOf(subs, (int)Sub.Palette);
            Assert.GreaterOrEqual(pi, 0);
            var uvs = m.uv;
            var set = new HashSet<string>();
            foreach (var idx in m.GetTriangles(pi)) set.Add($"{uvs[idx].x:F3},{uvs[idx].y:F3}");
            Object.DestroyImmediate(m);
            return set;
        }

        static bool HasPrintRegion(Built b, string regionKey)
        {
            int pi = Array.IndexOf(b.subs, (int)Sub.Print);
            if (pi < 0) return false;
            var r = PrintAtlas.Get(regionKey);
            var uvs = b.mesh.uv;
            foreach (var idx in b.mesh.GetTriangles(pi))
            {
                var u = uvs[idx];
                if (u.x >= r.xMin - 1e-4f && u.x <= r.xMax + 1e-4f && u.y >= r.yMin - 1e-4f && u.y <= r.yMax + 1e-4f) return true;
            }
            return false;
        }

        // ---------- 1. Avize ve tavan lambaları tamamen kaldırıldı; sütun alçaldı ----------
        [Test] public void Ceiling_lamps_are_removed_in_house_edge_and_kept_in_old_modes()
        {
            Make.Day(new ItemShop());
            foreach (var key in new[] { "chandelier", "pendant" })
            {
                Assert.IsFalse(GameMode.InShop(Catalog.Get(key)), key + " dükkânda olmamalı");
                var b = Catalog.Build(D(key));
                Assert.AreEqual(0, b.mesh.vertexCount, key + " modeli çizilmemeli");
                Assert.IsEmpty(b.lights, key + " ışığı olmamalı");
            }

            Game.Close();
            GameMode.OldMenu = true;
            Assert.IsTrue(GameMode.InShop(Catalog.Get("pendant")), "eski modlarda sarkıt lamba kalır");
            Assert.Greater(Catalog.Build(D("pendant")).mesh.vertexCount, 0);
            Assert.Greater(Catalog.Build(D("chandelier")).mesh.vertexCount, 0);
        }

        [Test] public void Column_is_sleeker_in_house_edge_and_keeps_old_height_in_old_modes()
        {
            var oldCol = Catalog.Build(D("column"));
            Assert.Greater(oldCol.mesh.bounds.max.y, 2.5f);

            Make.Day();
            var heCol = Catalog.Build(D("column"));
            Assert.Less(heCol.mesh.bounds.max.y, 2.0f, "House Edge sütunu görüşü kapatmamalı");
            Assert.AreEqual(oldCol.footS, heCol.footS);
        }

        // ---------- 2. Blackjack çuhası seçilen kurala uyar ----------
        [Test] public void Blackjack_felt_matches_selected_house_rule()
        {
            Make.Day();
            var d65 = D("blackjack", 4); // varsayılan: 6'ya 5
            Assert.AreEqual(1, HouseEdge.RuleOf(d65));
            var b65 = Catalog.Build(d65);
            Assert.IsTrue(HasPrintRegion(b65, "blackjack65"), "varsayılan 6'ya 5 masada 6 TO 5 çuhası olmalı");
            Assert.IsFalse(HasPrintRegion(b65, "blackjack"), "6'ya 5 masada 3 TO 2 yazmamalı");

            var d32 = d65.Clone();
            HouseEdge.SetRule(d32, 0); // 3'e 2
            Assert.AreNotEqual(Shapes.Local(d65), Shapes.Local(d32), "kural değişince model anahtarı değişmeli");
            var b32 = Catalog.Build(d32);
            Assert.IsTrue(HasPrintRegion(b32, "blackjack"), "3'e 2 masada 3 TO 2 çuhası olmalı");
            Assert.IsFalse(HasPrintRegion(b32, "blackjack65"), "3'e 2 masada 6 TO 5 yazmamalı");

            Game.Close();
            var oldBj = Catalog.Build(D("blackjack", 4));
            Assert.IsTrue(HasPrintRegion(oldBj, "blackjack"), "eski modlarda 3 TO 2 korunur");
        }

        // ---------- 3 & 4. Rulet koltuk aralığı ----------
        [Test] public void Roulette_seats_have_wider_spacing_in_house_edge()
        {
            Make.Day();
            foreach (var (len, minGap) in new[] { (2.8f, .65f), (4.0f, .54f) })
            {
                var d = D("roulette");
                d.len = len;
                var b = Catalog.Build(d);
                var xs = b.seats.Where(s => s.kind == SeatKind.Table).Select(s => s.pos.x).OrderBy(x => x).ToList();
                Assert.GreaterOrEqual(xs.Count, 4);
                for (int i = 1; i < xs.Count; i++)
                    Assert.GreaterOrEqual(xs[i] - xs[i - 1], minGap, $"L={len}: koltuk aralığı dar");
            }
        }

        // ---------- 4 & 5. Kasa odası güvenliği: dolap üstü boş, külçeler sayım tepsisinde, kameralar duvara sabit ----------
        [Test] public void Vault_deposit_boxes_have_no_exposed_valuables_and_cameras_are_wall_anchored()
        {
            var z = new RoomZone { room = nameof(RoomKind.Vault), x = 0, z = -10, w = 2.2f, d = HallPlan.Depth, door = 0 };
            var r = HallPlan.Of(z);

            var (boxesMesh, _) = BuildMesh(k => Shapes.DepositBoxes(k, RoomFixtures.Boxes(z)));
            Assert.LessOrEqual(boxesMesh.bounds.max.y, 1.38f, "kiralık kasaların üstünde açıkta nakit/külçe olmamalı");
            Object.DestroyImmediate(boxesMesh);

            var table = RoomFixtures.CountingTable(z).Value;
            var (tableMesh, tableSubs) = BuildMesh(k => Shapes.CountingTable(k, table));
            CollectionAssert.Contains(tableSubs, (int)Sub.Glass, "cam tabla korunmalı");
            var goldUv = Palette.UV(Pal.Gold);
            Assert.IsTrue(tableMesh.uv.Any(u => (u - goldUv).sqrMagnitude < 1e-6f), "altın külçeleri sayım masasında olmalı");
            Object.DestroyImmediate(tableMesh);

            var camAt = RoomFixtures.Camera(z);
            Assert.LessOrEqual(camAt.x - r.xMin, .08f, "kamera köşe duvarına yaslı olmalı");
            Assert.LessOrEqual(r.yMax - camAt.y, .08f, "kamera ön duvar köşesine yaslı olmalı");

            var (secMesh, secSubs) = BuildMesh(k => Shapes.SecurityCamera(k, camAt, r.center));
            CollectionAssert.Contains(secSubs, (int)Sub.Glow);
            Assert.Greater(secMesh.bounds.max.y, 1.9f);
            Object.DestroyImmediate(secMesh);

            var (overMesh, overSubs) = BuildMesh(k => Shapes.OverheadCamera(k, table));
            CollectionAssert.Contains(overSubs, (int)Sub.Glow);
            Assert.Greater(overMesh.bounds.max.y, 1.9f);
            Object.DestroyImmediate(overMesh);
        }

        // ---------- 3 & 6. Oda kapı kemerleri, yıldız plakaları ve tuvalet/bar mahremiyeti ----------
        [Test] public void Room_doors_and_star_boards_differentiate_materials_and_toilet_has_privacy_screen()
        {
            var (toiletMesh, toiletSubs) = BuildMesh(k => Shapes.RoomDoor(k, HallPlan.Doorway, HallPlan.Wall, Pal.SteelDark, RoomKind.Toilet));
            CollectionAssert.Contains(toiletSubs, (int)Sub.Glass, "tuvalet girişinde buzlu camlı paravan/kapı olmalı");
            Assert.Less(toiletMesh.bounds.min.z, -.4f, "paravan tuvalet içine uzanmalı");
            Object.DestroyImmediate(toiletMesh);

            var vipPal = PaletteKeys(k => Shapes.RoomDoor(k, HallPlan.Doorway, HallPlan.Wall, Pal.Gold, RoomKind.Vip));
            var barPal = PaletteKeys(k => Shapes.RoomDoor(k, HallPlan.Doorway, HallPlan.Wall, Pal.WoodDark, RoomKind.Bar));
            var vaultPal = PaletteKeys(k => Shapes.RoomDoor(k, HallPlan.Doorway, HallPlan.Wall, Pal.Steel, RoomKind.Vault));
            Assert.IsFalse(vipPal.SetEquals(barPal), "bar kemeri VIP ile aynı olmamalı");
            Assert.IsFalse(vipPal.SetEquals(vaultPal), "kasa kemeri VIP ile aynı olmamalı");

            var vipStar = PaletteKeys(k => Shapes.RoomStarBoard(k, 5, 5, RoomKind.Vip));
            var vaultStar = PaletteKeys(k => Shapes.RoomStarBoard(k, 5, 5, RoomKind.Vault));
            var barStar = PaletteKeys(k => Shapes.RoomStarBoard(k, 5, 5, RoomKind.Bar));
            Assert.IsFalse(vipStar.SetEquals(vaultStar), "kasa yıldız plakası altın olmamalı");
            Assert.IsFalse(vipStar.SetEquals(barStar), "bar yıldız plakası VIP ile aynı olmamalı");
        }

        [Test] public void Toilet_and_bar_shared_wall_is_raised_for_privacy_without_blocking_paths()
        {
            var g = Game.Open(Game.FindSystems());
            g.NewGame(733);
            Assert.IsNull(g.Find<Moving>().Jump(3));
            g.Set(Stat.Cash, 200000, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            world.Changed += () => { if (Game.I == g) { g.Venue.hall = world.data; g.Find<Shop>().Settle(); } };

            Assert.AreEqual(0, CasinoVenue.Furnish(g));
            var bar = Rooms.Area(RoomKind.Bar).Value;
            var toilet = Rooms.Area(RoomKind.Toilet).Value;
            float sharedX = bar.xMax < toilet.xMin ? (bar.xMax + toilet.xMin) / 2f : (toilet.xMax + bar.xMin) / 2f;

            var roomsObj = world.room.GetComponentsInChildren<Transform>(true).First(t => t.name == "Rooms");
            var roomsMesh = roomsObj.GetComponent<MeshFilter>().sharedMesh;
            float maxWallY = roomsMesh.vertices
                .Where(v => Mathf.Abs(v.x - sharedX) < .16f && v.z >= toilet.yMin - .05f && v.z <= toilet.yMax + .05f)
                .Max(v => v.y);
            Assert.GreaterOrEqual(maxWallY, 1.85f, "bar ile tuvalet arasındaki iç duvar tam perdelenmeli");
            Assert.IsEmpty(world.room.GetComponentsInChildren<Collider>(true), "iç duvarlarda çarpıştırıcı olmamalı");

            var cabins = world.items.Values.Where(p => p.data.type == "wc" && p.data.variant == 1).ToList();
            Assert.AreEqual(2, cabins.Count);
            foreach (var c in cabins) Assert.IsTrue(Agent.Reachable(c.seats[0]), "tuvalet kabini erişilebilir kalmalı");
        }

        // ---------- 7 & 9. Video poker / slot çeşitliliği ve makine arka panelleri ----------
        [Test] public void Video_poker_and_machines_have_varied_silhouettes_stools_and_back_panels()
        {
            Make.Day();
            var vp = new[] { 1, 2, 3 }.Select(id => Catalog.Build(D("videopoker", id))).ToArray();
            Assert.AreEqual(3, vp.Select(b => b.mesh).Distinct().Count(), "üç video poker farklı kabin/tabure olmalı");
            var heights = vp.Select(b => b.mesh.bounds.max.y).OrderBy(y => y).ToArray();
            Assert.GreaterOrEqual(heights[^1] - heights[0], .15f, "video poker kabin yükseklikleri farklı olmalı");
            foreach (var b in vp)
            {
                Assert.LessOrEqual(b.mesh.bounds.max.y, b.height + .03f);
                Assert.That(b.mesh.bounds.min.y, Is.InRange(-.002f, .01f));
                Assert.IsTrue(b.mesh.vertices.Any(v => v.z > .54f && v.y is > .15f and < 1.2f), "video poker arka paneli olmalı");
            }

            foreach (var key in new[] { "rocket", "mines" })
            {
                var b = Catalog.Build(D(key, 1));
                Assert.IsTrue(b.mesh.vertices.Any(v => v.z > .53f && v.y is > .15f and < 1.2f), key + " arka paneli olmalı");
            }

            var slots = Catalog.Build(D("slot", 1));
            Assert.IsTrue(slots.mesh.vertices.Any(v => v.z > .55f && v.y is > .15f and < .55f), "slot arka paneli olmalı");
        }

        // ---------- 8. Bar tezgâhı üstü detayları ----------
        [Test] public void Bar_countertop_has_drip_mat_coasters_and_prep_details()
        {
            Make.Day();
            var d = D("bar");
            d.len = 2.8f;
            var b = Catalog.Build(d);
            int topVerts = b.mesh.vertices.Count(v => v.y > Shapes.BarTop + .002f && v.y < Shapes.BarTop + .22f && v.z > -.22f && v.z < .32f);
            Assert.Greater(topVerts, 300, "bar tezgâhı üstünde damlama matı, altlıklar ve servis gereçleri olmalı");
            Assert.Less(b.mesh.triangles.Length / 3, 16000, "bar modeli hafif kalmalı");
        }
    }
}
