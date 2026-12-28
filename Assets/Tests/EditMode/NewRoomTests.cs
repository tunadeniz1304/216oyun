using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Sayım odası (#1004): satışı, kaydı, eksik kasaya etkisi ve kapanıştaki sayımı.
    public class NewRoomTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        StoryUI oldUI;
        Game g;

        static RoomDef Room => RoomDefs.Of(RoomKind.CountRoom);
        Rooms Shop => g.Find<Rooms>();
        Staff Staff => g.Find<Staff>();

        [SetUp] public void Up() { Game.Close(); (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I); }
        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close();
            StaffFloor.DropErrands();
            Sim.Hold = false;
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        /// Ekransız, boş mekân.
        void Open(int tier)
        {
            Game.Close();
            g = Game.Open(new GameSystem[] { new Rooms(), new CountRoom(), new Staff(), new StaffTrouble() });
            g.NewGame();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, 90000, "test");
        }

        [Test] public void It_is_sold_from_the_second_venue_on()
        {
            Open(1);
            Assert.IsFalse(Rooms.OnSale.Contains(Room));
            foreach (var (tier, price, rent) in new[] { (2, 1500, 20), (3, 3750, 60) })
            {
                Open(tier);
                Assert.IsNull(Shop.WhyNot(Room));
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

        [Test] public void It_is_saved_with_the_hall()
        {
            Open(2);
            Assert.IsTrue(Shop.Buy(Room));
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(new GameSystem[] { new Rooms(), new CountRoom() });
            g.Load(file);
            Assert.IsTrue(CountRoom.Works);
            Assert.AreEqual(20, Rooms.Rent);
        }

        [Test] public void Its_furniture_leaves_the_door_and_the_middle_free()
        {
            foreach (int tier in new[] { 2, 3 })
            {
                Open(tier);
                Assert.IsTrue(Shop.Buy(Room));
                var z = g.Venue.hall.rooms.Single(r => r.Is(RoomKind.CountRoom));
                Rect desk = RoomFixtures.CountDesk(z), belt = RoomFixtures.CashBelt(z), all = HallPlan.Of(z);
                Assert.GreaterOrEqual(belt.xMin - desk.xMax, .9f);
                Assert.Greater(all.yMax - belt.yMax, 1, "kapının önü");
                foreach (var r in new[] { desk, belt }) Assert.IsTrue(all.Contains(r.min) && all.Contains(r.max));
            }
        }

        // ---------- 3.2 ----------
        /// Aynı tohumlu gecelerin kaçında krupiye çalar?
        int Thefts(bool room)
        {
            Open(2);
            if (room) Assert.IsTrue(Shop.Buy(Room));
            var d = Catalog.Get("blackjack").NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            var w = Staff.ForceHire(Role.Dealer);
            Staff.Assign(w, d.id);
            (w.loyalty, w.hired) = (1, -10);
            int n = 0;
            var trouble = g.Find<StaffTrouble>();
            for (int seed = 0; seed < 300; seed++) { g.Core.seed = seed; trouble.NightStart(); n += trouble.Planned; }
            return n;
        }
        [Test] public void Cash_goes_missing_half_as_often()
        {
            int without = Thefts(false), with = Thefts(true);
            Assert.AreEqual(300 * StaffEventTuning.TheftChance(1), without, 30);
            Assert.AreEqual(without * CountRoom.TheftLeft, with, 25);
        }

        [Test] public void The_report_says_where_the_cash_was_counted()
        {
            var r = new NightReport();
            Assert.IsNull(r.CountLine);
            r.countRoom = true;
            Assert.IsNull(r.CountLine, "eksik yoksa satır yok");
            r.lines.Add(new ReportLine { stat = Stat.Cash, amount = -12, why = StaffTrouble.Missing });
            Assert.AreEqual("Count room: table count is $12 short.", r.CountLine);
            r.countRoom = false;
            Assert.AreEqual("Table count is $12 short.", r.CountLine);
        }

        // ---------- kapanış ----------
        [Test] public void The_boxes_come_and_the_cash_is_counted_in_the_room()
        {
            GameMode.OldMenu = false;
            UnityEngine.Random.InitState(1004);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(3));
            g.Core.seed = 1002;
            world.Apply(g.Venue.hall, false);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
            Assert.IsTrue(Shop.OpenFree(RoomKind.CountRoom)); // öteki odalar büyük alınınca yer kalmaz
            CasinoVenue.Furnish(g);
            Assert.IsTrue(CountRoom.Works, "oda açılmadı");
            if (!Staff.Has(Role.Accountant)) Staff.ForceHire(Role.Accountant);
            g.Set(Stat.Trust, 70, "test");
            g.Find<Events>().Data.waiting.Clear();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            StaffFloor.Sync(true);

            Assert.IsTrue(Until(() => ChipCount.Counting, 100), "saymaya başlamadı");
            Assert.AreEqual(RoomKind.CountRoom, Rooms.At(ChipCount.Who.Pos));
            Assert.IsTrue(Until(() => ChipCount.Money?.Arrived == CashCount.Boxes && ChipCount.Money.Stacked >= 3, 10), "kasalar gelmedi ya da deste dizilmedi");
        }
        bool Until(Func<bool> done, float seconds)
        {
            for (float t = 0; t < seconds; t += .05f)
            {
                if (done()) return true;
                var events = g.Find<Events>();
                while (events.Card is { } card)
                {
                    if (card.result == null && !card.stuck) events.Pick(card.choices.First(c => c.why == null).key);
                    events.Continue();
                }
                g.Tick(.05f);
                foreach (var a in crowd.all.ToArray()) if (a && a.enabled) { a.Step(.05f); a.body.Advance(.05f); }
                foreach (var c in Object.FindObjectsByType<ChipCount>(FindObjectsSortMode.None)) c.Step(.05f);
            }
            return done();
        }
    }
}
