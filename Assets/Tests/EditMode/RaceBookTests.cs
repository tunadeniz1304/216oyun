using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Casino.Tests
{
    /// Bahis salonu (#1008): odası, gişenin payı, duvardaki yarış, derbi gecesi ve kayıt.
    public class RaceBookTests
    {
        const string Key = RaceBookPack.Id;
        World previous, world;
        bool fewer;
        Game g;

        [SetUp] public void Up() { previous = World.I; fewer = Effects.Fewer; Effects.Fewer = false; Game.Close(); GameMode.OldMenu = false; }
        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close();
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = previous; Effects.Fewer = fewer; GameMode.OldMenu = false;
        }

        Rooms Shop => g.Find<Rooms>();
        CityNights City => g.Find<CityNights>();
        GameSystem[] Systems() => new GameSystem[] { new Rooms(), new NightShift(), new Wear(), new ItemShop(), new Machines(), new Staff(), new CityNights() };

        /// Kumarhane, bahis salonu alınmış ve gişesi konmuş.
        PlacedItem Open(bool place = true)
        {
            g = Game.Open(Systems());
            g.NewGame(1008);
            g.MoveIn(VenueDefs.Of(3).Make(), 0);
            g.Set(Stat.Cash, 90000, "test");
            world = World.I = new GameObject("RaceWorld").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("RaceRoom").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
            if (!place) return null;
            Assert.IsTrue(Shop.Buy(RoomDefs.Of(RoomKind.RaceBook)));
            world.Apply(g.Venue.hall, false);
            var d = Catalog.Get(Key).NewData();
            Assert.IsTrue(ItemShop.FindSpot(world, d), "gişe odasına sığmadı");
            var item = world.Add(d);
            g.Venue.hall = world.data;
            return item;
        }

        // ---------- oda ----------
        [Test] public void The_desk_goes_only_in_its_own_room()
        {
            Open(false);
            var hall = new Vector2(0, 2);
            Assert.AreEqual("Buy the race book room first", Rooms.WhyNotHere(Key, hall));
            Assert.IsTrue(Shop.Buy(RoomDefs.Of(RoomKind.RaceBook)));
            Assert.AreEqual((90000 - 3000, 150), (g.Cash, Rooms.Rent));
            Assert.AreEqual(4500, RoomDefs.Of(RoomKind.RaceBook).price + ItemStats.Price(Catalog.Get(Key).NewData()), "oda ve gişe birlikte");
            var room = Rooms.Area(RoomKind.RaceBook).Value.center;
            Assert.AreEqual("This goes in the race book", Rooms.WhyNotHere(Key, hall));
            Assert.IsNull(Rooms.WhyNotHere(Key, room));
            foreach (var other in new[] { "slot", "roulette" }) Assert.AreEqual("No games in the race book", Rooms.WhyNotHere(other, room));
            CollectionAssert.DoesNotContain(VenueDefs.Of(2).games, Key);
            CollectionAssert.Contains(VenueDefs.Of(3).games, Key);
        }

        /// Ekranlar varsayılan kameraya baksın: sağ duvara da dayanabilmeli.
        [Test] public void The_wall_of_screens_can_face_the_camera()
        {
            var item = Open();
            var area = Rooms.Area(RoomKind.RaceBook).Value;
            world.Remove(item.data.id);
            var d = Catalog.Get(Key).NewData();
            int n = 0; string why = null;
            for (float z = area.yMin; z <= area.yMax; z += .05f)
            {
                (d.x, d.z) = (area.xMax - .9f, z);
                world.ClampToRoom(d);
                if (d.rot != 90) continue;
                if (world.CanPlace(d, out var no)) n++; else why = $"{z:0.00}: {no}";
            }
            TestContext.Out.WriteLine($"{n} yer, {why}");
            Assert.Greater(n, 0, why);
        }

        [Test] public void The_room_only_takes_space_the_others_leave()
        {
            Open(false);
            foreach (var lot in RoomDefs.Lots(3)) if (!RoomDefs.Extra(lot.room)) Assert.IsTrue(lot.room == RoomKind.SlotHall ? Shop.OpenOldSlotHall(lot.width) : Shop.Buy(RoomDefs.Of(lot.room), lot.width), lot.room.ToString());
            Assert.AreEqual(RoomOrder.NoSpace, Shop.WhyNot(RoomDefs.Of(RoomKind.RaceBook)));
        }

        // ---------- kasanın payı ----------
        [Test] public void Every_horse_costs_the_guest_the_same()
        {
            Assert.AreEqual(1, Enumerable.Range(0, 6).Sum(RaceBookPack.Chance), 1e-9);
            for (int i = 0; i < 6; i++) Assert.AreEqual(1 - RaceBookPack.Edge, RaceBookPack.Chance(i) * (RaceBookPack.Odds[i] + 1), 1e-6);
            Assert.That(RaceBookPack.Edge, Is.InRange(.07f, .084f));
            Assert.IsNull(HouseEdge.NextRule(Key, RaceBookPack.Edge), "tek kural");
        }

        [Test] public void The_house_keeps_what_the_card_says_over_a_hundred_thousand_hands()
        {
            var d = Catalog.Get(Key).NewData();
            StringAssert.Contains(EdgePanel.Percent(HouseEdge.Edge(d)), EdgePanel.Say(d, 3));
            var dice = new Random(1008);
            var table = new GameTable { type = Key, edge = RaceBookPack.Edge };
            for (int i = 0; i < 100000; i++) table.Hand(10, dice);
            Assert.AreEqual(RaceBookPack.Edge, (double)table.take / table.bets, .002, "gece hesabı");
            long kept = 0; const int n = 1000000;
            for (int i = 0; i < n; i++) kept += HouseEdge.Deal(HouseEdge.Of(Key), 10, RaceBookPack.Edge, dice);
            Assert.AreEqual(RaceBookPack.Edge, kept / (10.0 * n), .01, "kuralın kendisi");
        }

        // ---------- duvar ----------
        [Test] public void The_horse_the_house_paid_for_wins([Values(false, true)] bool still)
        {
            Effects.Fewer = still;
            var item = Open();
            var visual = item.transform.GetChild(0);
            var round = new RaceBookRound(visual, 3);
            var dice = new Random(5);
            for (int horse = 0; horse < 6; horse++)
            {
                round.Expect(horse);
                round.Begin(new int?[] { 1, -1, null }, dice);
                Assert.AreEqual(horse, round.Winner);
                while (!round.Landed) { Assert.IsFalse(visual.Find(RaceBookRound.Glow(0)).gameObject.activeSelf); round.Step(.05f); }
                for (int i = 0; i < 6; i++) Assert.AreEqual(i == horse, round.Along(i) > 1, $"kazanan {horse}, at {i}");
                Assert.AreEqual(horse, round.Last[0]);
                Assert.IsTrue(visual.Find(RaceBookRound.Glow(0)).gameObject.activeSelf);
                Assert.IsFalse(visual.Find(RaceBookRound.Glow(1)).gameObject.activeSelf);
                while (!round.Ready) round.Step(.05f);
            }
            Assert.Less(round.Time, HouseEdge.Of(Key).pace, "sıradaki yarış beklemez");
            round.Clear();
            Assert.IsFalse(visual.Find(RaceBookRound.Glow(0)).gameObject.activeSelf);
            Assert.AreEqual(5, round.Last[0], "sonuçlar tahtada kalır");
        }

        [Test] public void Three_guests_sit_and_the_model_is_light()
        {
            var built = Catalog.Build(Catalog.Get(Key).NewData());
            Assert.AreEqual(3, built.seats.Count);
            int triangles = built.mesh.triangles.Length / 3 + built.partMeshes.Sum(p => p.mesh.triangles.Length / 3);
            TestContext.Out.WriteLine($"{triangles} üçgen");
            Assert.Less(triangles, 18000);
            Assert.IsTrue(WallBacked.Is(Key));
        }

        // ---------- derbi ----------
        [Test] public void On_derby_night_the_card_offers_bets_on_the_match()
        {
            Open();
            var card = new DerbyEvent();
            var events = new Events(card);
            g = Game.Open(Systems().Append(events).ToArray());
            g.NewGame(1008);
            g.MoveIn(VenueDefs.Of(3).Make(), 0);
            g.Set(Stat.Cash, 90000, "test");
            Assert.IsFalse(card.Hidden("screen")); Assert.IsTrue(card.Hidden("book")); Assert.IsTrue(card.Hidden("watch")); Assert.IsFalse(card.Hidden("accept"));
            Assert.AreEqual("accept", card.Default);
            var desk = Catalog.Get(Key).NewData(); desk.id = 900;
            g.Venue.hall.items.Add(desk);
            Assert.IsTrue(card.Hidden("screen")); Assert.IsFalse(card.Hidden("book")); Assert.IsFalse(card.Hidden("accept"));
            Assert.AreEqual("book", card.Default);
            card.Shown();
            float quiet = g.Value(Mod.Demand);
            card.Choose("book");
            Assert.IsTrue(City.TakesBets);
            Assert.AreEqual(quiet / CityTuning.DerbyDemand, g.Value(Mod.Demand), .01f, "gece sakin geçmez");
            var table = g.Find<NightShift>().Plan().tables.Single(t => t.type == Key);
            Assert.AreEqual(RaceBookPack.DerbyBets, table.betTimes);
            var tv = Catalog.Get("tv").NewData(); tv.id = 901;
            g.Venue.hall.items.Add(tv);
            Assert.IsTrue(card.CanHappen() || card.Unspoken, "televizyon varken de sorulur");
            Assert.IsFalse(card.Hidden("watch")); Assert.IsTrue(card.Hidden("accept"));
            desk.broken = true;
            Assert.IsFalse(City.TakesBets);
            Assert.AreEqual(1, g.Find<NightShift>().Plan().tables.Single(t => t.type == Key).betTimes);
        }

        [Test] public void Derby_night_earns_much_more_than_an_ordinary_one()
        {
            float Night(bool derby)
            {
                long sum = 0; const int nights = 200;
                for (int seed = 0; seed < nights; seed++)
                {
                    var plan = new NightPlan { seed = seed, tier = 3 };
                    plan.tables.Add(new GameTable { type = Key, seats = 3, edge = RaceBookPack.Edge, betTimes = derby ? RaceBookPack.DerbyBets : 1, sight = derby ? RaceBookPack.DerbyPull : 1 });
                    foreach (var other in new[] { "slot", "slot", "slot", "slot", "slot", "slot" }) plan.tables.Add(new GameTable { type = other, seats = 1, edge = .1f });
                    var sim = new NightSim(plan);
                    sim.Bring(GuestType.Tourist, 12, gap: 3);
                    sim.Run(Tuning.NightLength);
                    sum += plan.tables[0].take;
                }
                return sum / (float)nights;
            }
            float usual = Night(false), derby = Night(true);
            TestContext.Out.WriteLine($"gece: sıradan {usual:0}, derbi {derby:0}");
            Assert.Greater(derby, usual * 1.5f);
        }

        // ---------- gece ve kayıt ----------
        [Test] public void A_night_is_reported_by_name_and_saved()
        {
            var item = Open();
            Assert.IsNull(g.OutOfUse(item.data));
            Assert.IsTrue(Machines.Preview(Key));
            int cash = g.Cash;
            for (int i = 0; i < 100; i++) item.Bets.Step(.1f, Array.Empty<bool>());
            Assert.AreEqual(cash, g.Cash, "deneme kasaya yazılmaz");
            Make.PlayNight(g);
            var table = g.Find<NightShift>().Sim.Plan.tables.Single(t => t.type == Key);
            Assert.Greater(table.hands, 0);
            Assert.AreEqual(table.take, g.Report.lines.Single(r => r.why == "Race book" && !r.day && r.stat == Stat.Cash).amount);
            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var loaded = Game.Open(Systems());
            loaded.Load(save);
            Assert.AreEqual(Key, loaded.Venue.hall.items.Single(i => i.type == Key).type);
            Assert.IsTrue(Rooms.Has(RoomKind.RaceBook));
        }

        [Test] public void Old_modes_do_not_have_it()
        {
            GameMode.OldMenu = true;
            Assert.IsFalse(Catalog.All.Exists(c => c.key == Key));
        }
    }
}
