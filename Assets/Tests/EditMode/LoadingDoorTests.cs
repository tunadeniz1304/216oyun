using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Casino.Tests
{
    /// Yükleme kapısı (#1007): satışı, kaydı, gizliliği ve sabah gelen kamyonet.
    public class LoadingDoorTests
    {
        World oldWorld, world;
        GameObject root;
        Game g;

        static RoomDef Room => RoomDefs.Of(RoomKind.LoadingDoor);
        Rooms Shop => g.Find<Rooms>();

        [SetUp] public void Up() { Game.Close(); oldWorld = World.I; }
        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close();
            LoadingShutter.Wanted = false;
            LoadingShutter.Stock = LoadingDoor.Load;
            if (root) Object.DestroyImmediate(root);
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld;
        }

        void Open(int tier)
        {
            Game.Close();
            g = Game.Open(new GameSystem[] { new Rooms(), new LoadingDoor(), new VenueStats() });
            g.NewGame();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, 90000, "test");
        }

        [Test] public void It_is_sold_from_the_second_venue_on()
        {
            Open(1);
            Assert.IsFalse(Rooms.OnSale.Contains(Room));
            foreach (var (tier, price, rent) in new[] { (2, 1200, 20), (3, 3000, 60) })
            {
                Open(tier);
                Assert.IsTrue(Shop.Buy(Room));
                Assert.AreEqual((90000 - price, rent), (g.Cash, Rooms.Rent));
            }
        }

        [TestCase(2)] [TestCase(3)] public void It_only_takes_space_the_other_rooms_leave(int tier)
        {
            Open(tier);
            foreach (var lot in RoomDefs.Lots(tier)) if (!RoomDefs.Extra(lot.room)) Assert.IsTrue(lot.room == RoomKind.SlotHall ? Shop.OpenOldSlotHall(lot.width) : Shop.Buy(RoomDefs.Of(lot.room), lot.width), lot.room.ToString());
            Assert.AreEqual(RoomOrder.NoSpace, Shop.WhyNot(Room));
        }

        [Test] public void It_adds_a_little_privacy_and_is_saved()
        {
            Open(2);
            float before = g.Value(Mod.Privacy);
            Assert.IsTrue(Shop.Buy(Room));
            Assert.AreEqual(before + 3, g.Value(Mod.Privacy), .01f);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(new GameSystem[] { new Rooms(), new LoadingDoor(), new VenueStats() });
            g.Load(file);
            Assert.IsNotNull(LoadingDoor.Zone);
            Assert.AreEqual(before + 3, g.Value(Mod.Privacy), .01f);
        }

        [Test] public void Its_furniture_fits_and_leaves_the_porter_a_way()
        {
            foreach (int tier in new[] { 2, 3 })
            {
                Open(tier);
                Assert.IsTrue(Shop.Buy(Room));
                var z = LoadingDoor.Zone;
                var all = HallPlan.Of(z);
                Rect ramp = RoomFixtures.Ramp(z), pallet = RoomFixtures.Pallet(z), truck = RoomFixtures.HandTruck(z);
                foreach (var r in new[] { ramp, pallet, truck }) Assert.IsTrue(all.Contains(r.min) && all.Contains(r.max));
                Assert.IsFalse(ramp.Overlaps(pallet) || ramp.Overlaps(truck));
                Assert.GreaterOrEqual(truck.xMin - pallet.xMax, .8f);
            }
        }

        // ---------- kamyonet ----------
        StreetLife Street(int tier)
        {
            GameMode.OldMenu = false;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
            Open(tier);
            Assert.IsTrue(Shop.Buy(Room));
            world.Apply(g.Venue.hall, false);
            var site = new Site(world.data.room);
            SurroundingShapes.Build(tier == 2 ? District.Market : District.Coast, site);
            root = new GameObject("Around");
            var m = Resources.Load<Material>("Mats/Backdrop");
            var walls = new Transform[4];
            for (int i = 0; i < 4; i++) { walls[i] = new GameObject("Tall").transform; walls[i].SetParent(root.transform); }
            return StreetLife.Of(root, site, m, m, Resources.Load<Material>("Mats/Glow"), walls);
        }

        [TestCase(2)] [TestCase(3)] public void The_van_backs_up_drops_three_crates_and_leaves(int tier)
        {
            var life = Street(tier);
            Assert.IsNotNull(life);
            Assert.AreEqual(Phase.Day, g.Phase);
            Assert.IsTrue(Until(life, () => life.VanDocked, 30), "yanaşmadı");
            Assert.AreEqual(HallPlan.Of(LoadingDoor.Zone).center.x, life.VanAt.x, .05f);
            Assert.IsTrue(LoadingShutter.Wanted);
            Assert.AreEqual(0, LoadingShutter.Stock);
            Assert.IsFalse(life.CallVan(), "ikinci kamyonet gelmez");
            Assert.IsTrue(Until(life, () => !life.VanHere, 90), "gitmedi");
            Assert.AreEqual((LoadingDoor.Load, false), (LoadingShutter.Stock, LoadingShutter.Wanted));
            Assert.IsFalse(Until(life, () => life.VanHere, 10), "aynı gün bir daha gelmez");
        }
        static bool Until(StreetLife life, System.Func<bool> done, float seconds)
        {
            for (float t = 0; t < seconds && !done(); t += .05f) life.Step(.05f);
            return done();
        }
    }
}
