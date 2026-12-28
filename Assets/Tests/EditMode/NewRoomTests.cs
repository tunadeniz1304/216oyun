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
    /// Teras (#1006): satışı, kaydı, hesabı, havası ve müşterinin uğraması.
    public class TerraceTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        StoryUI oldUI;
        Game g;

        static RoomDef Room => RoomDefs.Of(RoomKind.Terrace);
        Rooms Shop => g.Find<Rooms>();
        static RoomZone Zone => Game.I.Venue.hall.rooms.Single(r => r.Is(RoomKind.Terrace));

        [SetUp] public void Up() { Game.Close(); Rain.Force = Sky.Clear; (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I); }
        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Rain.Force = null;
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
            g = Game.Open(new GameSystem[] { new Rooms(), new Terrace() });
            g.NewGame();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, 90000, "test");
        }

        // ---------- oda ----------
        [Test] public void It_is_sold_from_the_second_venue_on()
        {
            Open(1);
            Assert.IsFalse(Rooms.OnSale.Contains(Room));
            foreach (var (tier, price, rent) in new[] { (2, 1300, 25), (3, 3250, 75) })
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

        [Test] public void The_goal_of_all_rooms_does_not_need_it()
        {
            Open(3);
            int left = Rooms.Left, opened = Rooms.Opened;
            Assert.IsTrue(Shop.Buy(Room));
            Assert.AreEqual((left, opened), (Rooms.Left, Rooms.Opened));
        }

        [Test] public void It_is_saved_with_what_stands_in_it()
        {
            Open(2);
            Assert.IsTrue(Shop.Buy(Room));
            var c = HallPlan.Of(Zone).center;
            Assert.IsNull(Rooms.WhyNotHere("plant", c));
            Assert.IsNotNull(Rooms.WhyNotHere("slot", c), "oyun konmaz");
            var d = Catalog.Get("plant").NewData();
            (d.id, d.x, d.z) = (g.Venue.hall.nextId++, c.x, c.y);
            g.Venue.hall.items.Add(d);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(new GameSystem[] { new Rooms(), new Terrace() });
            g.Load(file);
            Assert.IsTrue(Terrace.Works);
            var plant = g.Venue.hall.items.Single(i => i.type == "plant");
            Assert.AreEqual(RoomKind.Terrace, Rooms.At(new Vector2(plant.x, plant.z)));
        }

        [TestCase(2)] [TestCase(3)] public void Its_outer_side_is_a_rail(int tier)
        {
            Open(tier);
            Assert.IsTrue(Shop.Buy(Room));
            var hall = g.Venue.hall; var r = HallPlan.Of(Zone);
            Assert.IsFalse(HallPlan.Spans(hall, 2).Exists(s => s.a < -r.center.x && s.b > -r.center.x), "korkuluğa tablo asılmaz");
            Assert.IsFalse(Decor.Walls(hall).Exists(s => s.room == nameof(RoomKind.Terrace) && !s.Inner), "korkuluk boyanmaz");
            var spots = RoomFixtures.RailSpots(Zone);
            Assert.GreaterOrEqual(spots.Count, 3);
            Assert.IsTrue(spots.All(r.Contains));
            Assert.IsFalse(spots.Exists(RoomFixtures.Viewer(Zone).Contains));
        }

        [TestCase(Sky.Clear, true)] [TestCase(Sky.Rain, false)] [TestCase(Sky.Snow, false)] public void Bad_weather_closes_it(Sky sky, bool open)
        {
            Open(3);
            Assert.AreEqual(0, Terrace.Places(g), "daha alınmadı");
            Assert.IsTrue(Shop.Buy(Room));
            Rain.Force = sky;
            Assert.AreEqual(open ? TerraceNumbers.Most(3) : 0, Terrace.Places(g));
            Assert.AreEqual(!open, Rooms.IsShut(HallPlan.Of(Zone).center));
        }

        // ---------- hesap ----------
        static NightPlan Plan(int seed, int air)
        {
            var p = new NightPlan { seed = seed, guests = 24, tier = 2, trust = 50, air = air };
            p.tables.Add(new GameTable { id = 1, type = "hilo", edge = .12f, seats = 6 });
            p.tables.Add(new GameTable { id = 2, type = "hilo", edge = .12f, seats = 6 });
            return p;
        }
        static NightSim Play(NightPlan p, Action<NightSim> setup = null, float dt = .25f)
        {
            var s = new NightSim(p);
            setup?.Invoke(s);
            for (float t = 0; t < 80; t += dt) s.Run(dt);
            s.Close();
            return s;
        }

        [Test] public void Losing_guests_step_out_once_and_calm_down()
        {
            int all = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                int now = 0;
                var s = Play(Plan(seed, 6), x => x.Aired += who =>
                {
                    now++;
                    Assert.LessOrEqual(who.Net, -who.budget * TerraceNumbers.LostShare, "kaybeden çıkar");
                    Assert.IsNotNull(who.table, "masasına döner");
                    Assert.IsTrue(GuestMind.Of(who, 0).Exists(r => r.text == Terrace.Reason));
                });
                Assert.AreEqual(now, s.Guests.Count(x => x.air > 0), "kimse iki kez çıkmaz");
                Assert.AreEqual(now, s.AirVisits);
                Assert.LessOrEqual(now, 6);
                all += now;
            }
            Assert.Greater(all, 45, "gecede ortalama en az bir buçuk kişi");
        }

        [Test] public void The_night_has_a_limit()
        {
            for (int seed = 0; seed < 20; seed++) Assert.LessOrEqual(Play(Plan(seed, 1)).AirVisits, 1);
            Assert.AreEqual(0, Play(Plan(1, 0)).AirVisits, "teras yok");
        }

        [Test] public void The_mood_rises_a_little_and_speed_changes_nothing()
        {
            float with = 0, without = 0;
            for (int seed = 0; seed < 30; seed++) { with += Play(Plan(seed, 6)).Mood; without += Play(Plan(seed, 0)).Mood; }
            Assert.Greater(with, without);
            Assert.Less(with - without, 30 * TerraceNumbers.Mood, "etkisi küçüktür");
            string Who(float dt) => string.Join(" ", Play(Plan(5, 6), null, dt).Guests.Select(x => $"{x.no}:{x.air}:{x.mood:0.00}"));
            Assert.AreEqual(Who(.05f), Who(.31f));
        }

        // ---------- salon ----------
        [Test] public void A_guest_goes_to_the_rail_and_comes_back_but_not_in_rain()
        {
            GameMode.OldMenu = false;
            UnityEngine.Random.InitState(1006);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(3));
            g.Core.seed = 1006;
            world.Apply(g.Venue.hall, false);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
            Assert.IsTrue(Shop.OpenFree(RoomKind.Terrace)); // öteki odalar büyük alınınca yer kalmaz
            CasinoVenue.Furnish(g);
            g.Find<Events>().Data.waiting.Clear();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            StaffFloor.Sync(true);
            Assert.IsTrue(Terrace.Works);

            var visits = g.Find<RoomVisits>();
            Agent who = null;
            bool There(Agent a) => a && a.StateName == "Think" && Rooms.At(a.Pos2) == RoomKind.Terrace;
            Assert.IsTrue(Until(() => visits.Count(RoomKind.Terrace) > 0, 80), $"kimse çıkmadı: hesapta {g.Find<NightShift>().Sim.AirVisits}, salonda {g.Find<NightShift>().Sim.Inside.Count} kişi, keyif {g.Find<NightShift>().Sim.Mood}, kayıplar {string.Join(" ", g.Find<NightShift>().Sim.Guests.Select(x => $"{-x.Net * 100 / x.budget}%/{x.mood:0}/{x.kind}{(x.vip ? "V" : "")}").Take(30))}");
            Assert.IsTrue(Until(() => who = crowd.all.Find(There), 30), "korkuluğa varan olmadı");
            Assert.Less(who.transform.forward.z, -.5f, "dışarı bakar");
            Assert.IsTrue(Until(() => !who || Rooms.At(who.Pos2) != RoomKind.Terrace, 30), "terasta kaldı");

            Rain.Force = Sky.Rain;
            var idle = crowd.all.Find(a => a && a.enabled);
            Assert.IsFalse(visits.TakeAir(idle, idle.brain), "yağmurda çıkılmaz");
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
            }
            return done();
        }
    }
}
