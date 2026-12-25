using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// VIP oda mekân ayrımı ve kasa odası cam sayım masası / tavan kamerası / çift kanatlı kapı (#691).
    public class VipVaultLooksTests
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
            Sim.Hold = false;
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        static HashSet<string> PaletteKeys(Action<MeshKit> draw)
        {
            var k = new MeshKit();
            draw(k);
            Assert.IsFalse(k.Empty);
            var m = k.ToMesh("test", out var subs);
            int pi = Array.IndexOf(subs, (int)Sub.Palette);
            Assert.GreaterOrEqual(pi, 0);
            var uvs = m.uv;
            var set = new HashSet<string>();
            foreach (var idx in m.GetTriangles(pi)) set.Add($"{uvs[idx].x:F3},{uvs[idx].y:F3}");
            Object.DestroyImmediate(m);
            return set;
        }

        static (Mesh mesh, int[] subs) Build(Action<MeshKit> draw)
        {
            var k = new MeshKit();
            draw(k);
            Assert.IsFalse(k.Empty);
            return (k.ToMesh("test", out var subs), subs);
        }

        [Test] public void Vip_room_shell_and_palette_differ_between_club_and_casino()
        {
            var clubDef = RoomFixtures.Dressed(RoomDefs.Of(RoomKind.Vip), ClubVenue.Look);
            var casinoDef = RoomFixtures.Dressed(RoomDefs.Of(RoomKind.Vip), CasinoVenue.Look);
            Assert.AreNotEqual(clubDef.floor, casinoDef.floor);
            Assert.AreNotEqual(clubDef.paint, casinoDef.paint);
            Assert.AreNotEqual(clubDef.wood, casinoDef.wood);
            Assert.AreSame(RoomDefs.Of(RoomKind.Bar), RoomFixtures.Dressed(RoomDefs.Of(RoomKind.Bar), CasinoVenue.Look), "bar aynı kalmalı");

            var clubPal = RoomFixtures.VipLook(ClubVenue.Look);
            var casinoPal = RoomFixtures.VipLook(CasinoVenue.Look);
            Assert.AreNotEqual(clubPal.fabric, casinoPal.fabric);
            Assert.AreNotEqual(clubPal.body, casinoPal.body);
            Assert.AreNotEqual(clubPal.metal, casinoPal.metal);
            Assert.AreNotEqual(clubPal.top, casinoPal.top);
            Assert.AreNotEqual(clubPal.glow, casinoPal.glow);
        }

        [Test] public void Vip_fixtures_draw_different_colors_in_club_and_casino()
        {
            var sofa = new Rect(-2, -10, 1.55f, .5f);
            var drinks = new Rect(1, -10, 1.1f, .42f);
            var post = new Vector2(-.8f, -10);
            var lamp = new Vector2(-2.2f, -13);

            Assert.IsFalse(PaletteKeys(k => Shapes.VipSofa(k, sofa, ClubVenue.Look)).SetEquals(PaletteKeys(k => Shapes.VipSofa(k, sofa, CasinoVenue.Look))));
            Assert.IsFalse(PaletteKeys(k => Shapes.VipDrinks(k, drinks, ClubVenue.Look)).SetEquals(PaletteKeys(k => Shapes.VipDrinks(k, drinks, CasinoVenue.Look))));
            Assert.IsFalse(PaletteKeys(k => Shapes.GoldPost(k, post, Vector2.up * .4f, ClubVenue.Look)).SetEquals(PaletteKeys(k => Shapes.GoldPost(k, post, Vector2.up * .4f, CasinoVenue.Look))));
            Assert.IsFalse(PaletteKeys(k => Shapes.GlobeLamp(k, lamp, ClubVenue.Look)).SetEquals(PaletteKeys(k => Shapes.GlobeLamp(k, lamp, CasinoVenue.Look))));
            Assert.IsFalse(PaletteKeys(k => Shapes.DoorDrapes(k, 1.1f, true, ClubVenue.Look)).SetEquals(PaletteKeys(k => Shapes.DoorDrapes(k, 1.1f, true, CasinoVenue.Look))));
        }

        [Test] public void Vault_counting_table_uses_transparent_glass_and_overhead_camera()
        {
            var z = new RoomZone { room = nameof(RoomKind.Vault), x = 0, z = -10, w = 2.2f, d = HallPlan.Depth, door = 0 };
            var table = RoomFixtures.CountingTable(z).Value;

            var (tableMesh, tableSubs) = Build(k => Shapes.CountingTable(k, table));
            CollectionAssert.Contains(tableSubs, (int)Sub.Glass, "sayım masasının üstü saydam cam olmalı");
            Object.DestroyImmediate(tableMesh);

            var (camMesh, camSubs) = Build(k => Shapes.OverheadCamera(k, table));
            CollectionAssert.Contains(camSubs, (int)Sub.Glow, "tavan kamerasında kayıt LED'i olmalı");
            Assert.Greater(camMesh.bounds.max.y, 1.9f, "tavan kamerası yüksekte olmalı");
            Object.DestroyImmediate(camMesh);

            Assert.AreEqual(table.center, RoomFixtures.OverheadCamera(z));

            var (doorMesh, doorSubs) = Build(k => Shapes.VaultDoor(k, RoomFixtures.DoorLeaf(z, .16f)));
            CollectionAssert.Contains(doorSubs, (int)Sub.Glass, "çift kanatlı kasa kapısında gözetleme camı olmalı");
            CollectionAssert.Contains(doorSubs, (int)Sub.Glow, "kasa kapısında alarm/durum ışığı olmalı");
            Object.DestroyImmediate(doorMesh);
        }

        [TestCase(2)]
        [TestCase(3)]
        public void RoomParts_inner_builds_club_and_casino_vip_and_vault_cleanly(int tier)
        {
            var g = Game.Open(Game.FindSystems());
            g.NewGame(691);
            Assert.IsNull(g.Find<Moving>().Jump(tier));
            g.Set(Stat.Cash, 200000, "test");
            g.Find<Renovation>().DoAll();
            var rooms = g.Find<Rooms>();
            Assert.IsTrue(rooms.Buy(Rooms.Def(RoomKind.Vip)));
            Assert.IsTrue(rooms.Buy(Rooms.Def(RoomKind.Vault)));
            world.Apply(g.Venue.hall, false);

            var names = world.room.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToList();
            CollectionAssert.Contains(names, "Rooms");
            if (tier == ClubVenue.Look) CollectionAssert.Contains(names, "RoomNeon");
        }
    }
}
