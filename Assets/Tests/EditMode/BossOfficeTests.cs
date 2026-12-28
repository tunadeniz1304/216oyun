using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Müdür odasının ekransız kuralları (#845).
    public class BossOfficeTests
    {
        Game g;
        Rooms Shop => g.Find<Rooms>();
        Events Cards => g.Find<Events>();
        static RoomDef Office => Rooms.Def(RoomKind.Office);

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Open(int tier = 2, int cash = 90000)
        {
            g = Game.Open(new GameSystem[] { new Rooms(), new Events(new NoiseEvent()) });
            g.NewGame();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, cash, "test");
        }
        float Timer() { Assert.IsTrue(Cards.Open("2.6")); Assert.AreEqual(Cards.QuestionSeconds, Cards.Remaining); return Cards.QuestionSeconds; }

        [Test] public void The_office_is_sold_from_the_second_venue_on()
        {
            Open(1);
            Assert.IsFalse(Rooms.OnSale.Any(r => r.kind == RoomKind.Office));
            Assert.AreEqual("Opens at venue 2", Shop.WhyNot(Office)); Assert.IsFalse(Shop.OpenOffice());
            foreach (int tier in new[] { 2, 3 }) { Game.Close(); Open(tier); Assert.IsTrue(Rooms.OnSale.Any(r => r.kind == RoomKind.Office)); Assert.IsNull(Shop.WhyNot(Office)); }
        }

        [TestCase(2, 1500, 20)] [TestCase(3, 3750, 60)]
        public void It_is_bought_like_the_other_rooms(int tier, int price, int rent)
        {
            Open(tier);
            Assert.IsFalse(Shop.Press(Office)); Assert.IsTrue(Shop.Press(Office));
            Assert.AreEqual(90000 - price, g.Cash); Assert.AreEqual(rent, Rooms.Rent);
            Assert.IsTrue(Rooms.Has(RoomKind.Office)); Assert.IsTrue(Office.shut); Assert.AreEqual(1, Rooms.LevelOf(RoomKind.Office));
        }

        /// Eski kayıtta slot salonu da vardır (#960).
        bool Take(RoomKind k, float width) => k == RoomKind.SlotHall ? Shop.OpenOldSlotHall(width) : Shop.Buy(Rooms.Def(k), width);

        [Test] public void Small_rooms_leave_space_for_the_office_and_full_size_rooms_do_not()
        {
            Open();
            foreach (var lot in RoomDefs.Lots(2)) if (!RoomDefs.Extra(lot.room)) Assert.IsTrue(Take(lot.room, lot.width), lot.room.ToString());
            int cash = g.Cash;
            Assert.AreEqual(RoomOrder.NoSpace, Shop.WhyNot(Office)); Assert.IsFalse(Shop.Buy(Office)); Assert.AreEqual(cash, g.Cash);

            Game.Close(); Open();
            foreach (var lot in RoomDefs.Lots(2)) if (lot.room is not (RoomKind.Security or RoomKind.CountRoom or RoomKind.LoadingDoor or RoomKind.Terrace)) Assert.IsTrue(Take(lot.room, lot.small), lot.room.ToString());
            Assert.AreEqual(7, Rooms.Owned.Count);
        }

        [Test] public void Cards_wait_fifteen_seconds_longer_only_with_the_office()
        {
            Open(); Assert.AreEqual(Events.QuestionTime, Timer());
            Game.Close(); Open(); Assert.IsTrue(Shop.Buy(Office));
            Assert.AreEqual(Events.QuestionTime + 15, Timer()); Assert.AreEqual(15, RoomDefs.OfficeSeconds);
            StringAssert.Contains("15 more seconds", Office.about);
        }

        [Test] public void The_steps_are_only_for_show()
        {
            Open(); Assert.IsTrue(Shop.Buy(Office));
            var before = VenueStats.Five.Where(v => v.mod != null).Select(v => g.Value(v.mod)).ToArray();
            for (int to = 2; to <= Rooms.TopLevel; to++) { Assert.IsEmpty(Rooms.NextStep(RoomKind.Office).gives); Assert.IsTrue(Shop.BuyStep(RoomKind.Office)); }
            CollectionAssert.AreEqual(before, VenueStats.Five.Where(v => v.mod != null).Select(v => g.Value(v.mod)).ToArray());
            Assert.AreEqual(15, g.Value(Rooms.CardTime));
            int Size(int level) { var k = new MeshKit(); Shapes.RoomLevel(k, new RoomZone { room = "Office", x = 0, z = -9, w = 2.2f, d = 4, door = 0 }, RoomKind.Office, level); if (k.Empty) return 0; var m = k.ToMesh("x", out _); int n = m.vertexCount; Object.DestroyImmediate(m); return n; }
            Assert.AreEqual(0, Size(1)); Assert.Greater(Size(2), 0); Assert.Greater(Size(3), Size(2));
        }

        [Test] public void The_office_is_saved_with_the_hall()
        {
            Open(); Assert.IsTrue(Shop.Buy(Office));
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(new GameSystem[] { new Rooms() }); g.Load(file);
            Assert.IsTrue(Rooms.Has(RoomKind.Office)); Assert.AreEqual(20, Rooms.Rent); Assert.AreEqual(15, g.Value(Rooms.CardTime));
        }

        [Test] public void A_save_without_the_office_opens_as_before()
        {
            Open(); foreach (var lot in RoomDefs.Lots(2)) if (!RoomDefs.Extra(lot.room)) Assert.IsTrue(Take(lot.room, lot.width));
            string hall = JsonUtility.ToJson(g.Venue.hall); int rent = Rooms.Rent;
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(new GameSystem[] { new Rooms() }); g.Load(file);
            Assert.AreEqual(hall, JsonUtility.ToJson(g.Venue.hall)); Assert.AreEqual(rent, Rooms.Rent);
            Assert.IsFalse(Rooms.Has(RoomKind.Office)); Assert.AreEqual(0, g.Value(Rooms.CardTime));
        }
    }

    /// Müdür odası gerçek kulüpte: eşyası, kapısı ve müdürün koltuğu.
    public class BossOfficeHallTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        StoryUI oldUI;
        Game g;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            Random.InitState(845);
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(2));
            g.Set(Stat.Cash, 40000, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); }; // GameRunner.HallChanged
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        void Run(float seconds) { for (float t = 0; t < seconds; t += .05f) foreach (var a in crowd.all.ToArray()) a.Step(.05f); }
        Agent Body(Worker w) => crowd.all.Single(a => a.worker == w && !a.wantsOut);
        void Buy() => Assert.IsTrue(g.Find<Rooms>().Buy(Rooms.Def(RoomKind.Office)), g.Find<Rooms>().WhyNot(Rooms.Def(RoomKind.Office)));
        static bool AtDesk(Agent a) => a.Using && a.seat != null && !a.seat.item && a.seat.spec.kind == SeatKind.Lounge;

        [Test] public void The_room_can_be_walked_and_its_furniture_stays_clear()
        {
            Buy();
            var z = world.data.rooms.Single(r => r.Is(RoomKind.Office));
            foreach (var (area, _) in RoomFixtures.Of(z))
            {
                Assert.IsTrue(HallPlan.Of(z).Contains(area.center), area.ToString());
                var d = Catalog.Get("plant").NewData(); (d.x, d.z) = (area.center.x, area.center.y);
                Assert.IsFalse(world.CanPlace(d, out _), area.ToString());
            }
            var door = new Vector2(z.door, HallPlan.Of(z).yMax + HallPlan.Wall / 2);
            Assert.IsTrue(world.nav.IsFree(door)); Assert.AreEqual(world.nav.Region(crowd.DoorInside), world.nav.Region(door));
        }

        [Test] public void A_hired_manager_walks_to_the_desk_and_sits_there()
        {
            var w = g.Find<Staff>().ForceHire(Role.Manager);
            StaffFloor.Sync(true);
            Assert.IsFalse(AtDesk(Body(w)));
            Buy(); StaffFloor.Sync(true);
            Run(60);
            Assert.IsTrue(AtDesk(Body(w)));
            var z = world.data.rooms.Single(r => r.Is(RoomKind.Office));
            Assert.IsTrue(HallPlan.Of(z).Contains(Body(w).Pos2));
        }

        [Test] public void The_second_manager_leaves_the_chair_to_the_first_and_a_fired_one_frees_it()
        {
            Buy();
            var first = g.Find<Staff>().ForceHire(Role.Manager); StaffFloor.Sync(true); Run(60);
            var second = g.Find<Staff>().ForceHire(Role.Manager); StaffFloor.Sync(true); Run(20);
            Assert.IsTrue(AtDesk(Body(first))); Assert.IsFalse(AtDesk(Body(second)));
            g.Find<Staff>().Fire(first); StaffFloor.Sync(true);
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; // çıkan kişi düzenleme modunda Destroy ile silinir
            try { Run(60); } finally { UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false; }
            Assert.IsTrue(AtDesk(Body(second)));
        }

        [Test] public void Without_a_manager_the_office_stays_empty()
        {
            Buy(); StaffFloor.Sync(true); Run(10);
            var z = world.data.rooms.Single(r => r.Is(RoomKind.Office));
            Assert.IsFalse(crowd.all.Any(a => AtDesk(a) || a.worker != null && a.worker.Role == Role.Manager));
            Assert.AreEqual(0, crowd.all.Count(a => a.Using && HallPlan.Of(z).Contains(a.Pos2)));
        }
    }
}
