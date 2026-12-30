using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Bina olayları: 2.1 arıza, 2.2 çark, 2.5 tesisat, 2.6 komşu, 2.8 kira.
    public class BuildingEventsTests
    {
        World oldWorld; Crowd oldCrowd;
        Game g; Events events; Building building; NightShift shift;

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; World.I = oldWorld; Crowd.I = oldCrowd; }

        /// Boş bir mekân; odalar yalnız 1. mekânda satılır.
        void Open(int tier = 1, int seed = 7, int cash = 9000)
        {
            events = new Events(new BreakdownEvent(), new DriftEvent(), new PipeEvent(), new NoiseEvent(), new RentEvent());
            building = new Building(); shift = new NightShift();
            g = Make.Map(new Wear(), building, shift, new Rooms(), new Renovation(), new VenueStats(), new Staff(), events);
            g.Core.seed = seed;
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Venue.hall.items.Clear();
            g.Set(Stat.Cash, cash, "test");
        }
        ItemData Put(string type, int left = 100, float x = 0, float z = 0)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++; d.wear = 100 - left; d.x = x; d.z = z;
            g.Venue.hall.items.Add(d);
            return d;
        }
        void Do(RenovationKind k) => g.Venue.hall.works.Add(k.ToString());
        void Rooms(params RoomKind[] kinds) { Do(RenovationKind.Water); foreach (var k in kinds) Assert.IsTrue(g.Find<Rooms>().Buy(RoomDefs.Of(k)), k.ToString()); }
        void Finish() { while (g.Phase == Phase.Night) g.Tick(.5f); }
        void Night() { Assert.IsTrue(g.OpenNight(), g.WhyClosed()); g.Tick(1); }

        // ---------- F1 ----------
        [Test] public void All_five_can_be_called_from_the_dev_menu_when_their_place_exists()
        {
            Open(2);
            var wheel = Put("roulette"); Put("jukebox");
            g.Find<Staff>().Assign(g.Find<Staff>().All[0], wheel.id);
            g.Venue.hall.rooms.Add(new RoomZone { room = nameof(RoomKind.Bar), x = 0, z = -8, w = 4, d = 4, door = 0 }); // 2. mekânda oda daha satılmıyor (#332)
            Night();
            foreach (var id in new[] { "2.1", "2.2", "2.5", "2.6" }) Assert.IsNull(events.Try(id), id);
            Assert.AreEqual(3, events.Lives.Count); events.Pick("ignore"); events.Continue();
            Assert.IsNull(events.Try("2.8"));
        }
        [Test] public void Without_a_place_they_do_not_start()
        {
            Open(); Night();
            foreach (var id in new[] { "2.1", "2.2", "2.5" }) Assert.AreEqual("This cannot happen now", events.Try(id), id);
            Assert.IsEmpty(events.Lives);
        }

        // ---------- 2.1 ----------
        [Test] public void An_ignored_breakdown_costs_nothing_but_stays_shut()
        {
            Open(); var d = Put("jukebox", 15); Night();
            Assert.IsNull(events.Try("2.1")); var before = g.Core.stats.ToArray();
            for (int i = 0; i < 21; i++) g.Tick(1);
            Assert.IsEmpty(events.Lives); CollectionAssert.AreEqual(before, g.Core.stats); Assert.AreEqual("Broken", g.OutOfUse(d));
            Assert.AreEqual("This cannot happen now", events.Try("2.1"), "başka çalışan yok");
            Finish(); Assert.IsTrue(d.broken);
        }
        [Test] public void A_repair_that_costs_too_much_waits() { Open(cash: 100); var d = Put("jukebox"); Night(); events.Try("2.1"); events.Attend(events.Lives[0]); Assert.AreEqual(1, events.Lives.Count); Assert.IsTrue(d.broken); Assert.AreEqual(100, g.Cash); }
        [Test] public void Two_worn_things_break_one_after_the_other()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                Open(1, seed); var a = Put("jukebox", 0); var b = Put("aircon", 0); g.OpenNight(); int most = 0;
                while (g.Phase == Phase.Night) { g.Tick(.5f); most = Mathf.Max(most, events.Lives.Count); }
                Assert.LessOrEqual(most, 1); if (a.broken && b.broken) return;
            }
            Assert.Fail("60 gecede ikisi birden bozulmadı");
        }
        [Test] public void Skipping_in_the_middle_leaves_no_event_behind() { Open(); var d = Put("jukebox"); Night(); events.Try("2.1"); g.SkipNight(); Assert.IsEmpty(events.Lives); Assert.AreEqual(Phase.Report, g.Phase); g.NextDay(); Assert.IsTrue(g.Find<Wear>().Repair(d)); }

        [Test] public void Without_a_screen_a_hired_technician_makes_it_free() { Open(); var d = Put("jukebox", 5); g.Find<Staff>().ForceHire(Role.Technician); Night(); events.Try("2.1"); int cash = g.Cash; events.Attend(events.Lives[0]); Assert.IsFalse(d.broken); Assert.AreEqual(cash, g.Cash); }

        // ---------- 2.2 ----------
        [Test] public void An_ignored_wheel_loses_trust_but_the_table_stays_open()
        {
            Open(2); var wheel = Put("roulette", 10); g.Find<Staff>().Assign(g.Find<Staff>().All[0], wheel.id);
            Night(); Assert.IsNull(events.Try("2.2")); Assert.AreEqual(wheel.id, events.Lives[0].item); float trust = g.Get(Stat.Trust);
            Assert.IsNull(g.OutOfUse(wheel)); Assert.IsTrue(shift.Sim.Plan.tables.Single().open);
            for (int i = 0; i < 21; i++) g.Tick(1);
            Assert.AreEqual(trust - BuildingNumbers.WheelTrust, g.Get(Stat.Trust)); Assert.IsNull(g.OutOfUse(wheel)); Assert.IsFalse(wheel.broken);
        }
        [Test] public void Setting_the_wheel_right_is_free_and_does_not_make_it_new()
        {
            Open(2); var wheel = Put("roulette", 10); g.Find<Staff>().Assign(g.Find<Staff>().All[0], wheel.id);
            Night(); events.Try("2.2"); float trust = g.Get(Stat.Trust); int cash = g.Cash; events.Attend(events.Lives[0]);
            Assert.AreEqual(trust, g.Get(Stat.Trust)); Assert.AreEqual(cash, g.Cash); Assert.AreEqual(10, Wear.Durability(wheel));
        }
        [Test] public void A_worn_wheel_drifts_by_itself_and_never_breaks_down()
        {
            int drifts = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                Open(2, seed); var wheel = Put("roulette", 0); g.Find<Staff>().Assign(g.Find<Staff>().All[0], wheel.id); g.OpenNight();
                while (g.Phase == Phase.Night) { g.Tick(.5f); if (events.Lives.Count > 0) { Assert.AreEqual("2.2", events.Lives[0].what.Id); drifts++; break; } }
                Assert.IsFalse(wheel.broken);
            }
            Assert.That(drifts, Is.InRange(9, 27), "otuz gecede yaklaşık on sekiz");
        }
        [Test] public void A_table_without_a_dealer_does_not_drift() { Open(2); Put("roulette", 0); Put("slot"); for (int i = 0; i < 8; i++) { g.OpenNight(); while (g.Phase == Phase.Night) { g.Tick(.5f); Assert.IsEmpty(events.Lives); } g.NextDay(); } }

        // ---------- 2.5 ----------
        [Test] public void A_flooded_toilet_is_closed_and_gives_nothing()
        {
            Open(); Rooms(RoomKind.Toilet); var area = Casino.Tycoon.Rooms.Area(RoomKind.Toilet).Value; var sink = Put("wc", 100, area.center.x, area.center.y); Put("sofa");
            float all = 4 * (1 + Zones.PlaceBonus) + 4 + 3; /* tuvalet salona yakın (#989) */ Assert.AreEqual(all, g.Value(Mod.Comfort), .001f); Night(); Assert.AreEqual(all, shift.Sim.Plan.comfort, .001f);
            Assert.IsNull(events.Try("2.5")); Assert.AreEqual(RoomKind.Toilet, building.Flooded); Assert.AreEqual("Flooded", g.OutOfUse(sink));
            Assert.AreEqual(3, g.Value(Mod.Comfort)); Assert.AreEqual(3, shift.Sim.Plan.comfort);
            Assert.AreEqual("This cannot happen now", events.Try("2.5"), "aynı anda iki kere patlamaz");
            for (int i = 0; i < 26; i++) g.Tick(1);
            Assert.IsEmpty(events.Lives); Assert.AreEqual("Flooded", g.OutOfUse(sink), "gece boyu kapalı"); Assert.AreEqual(3, shift.Sim.Plan.comfort);
            Finish(); Assert.IsNull(building.Flooded); g.NextDay(); Assert.AreEqual(all, g.Value(Mod.Comfort), .001f, "sabaha kurur");
        }
        [Test] public void The_plumber_opens_the_room_again()
        {
            Open(); Rooms(RoomKind.Toilet); Night(); events.Try("2.5"); int cash = g.Cash; events.Attend(events.Lives[0]);
            Assert.AreEqual(cash - BuildingNumbers.Plumber[0], g.Cash); Assert.IsNull(building.Flooded); Assert.AreEqual(4, g.Value(Mod.Comfort)); Assert.AreEqual(4, shift.Sim.Plan.comfort);
        }
        [Test] public void A_flooded_bar_sells_no_drinks()
        {
            Open(); Rooms(RoomKind.Bar); var area = Casino.Tycoon.Rooms.Area(RoomKind.Bar).Value; Put("bar", 100, area.center.x, area.center.y); g.Find<Staff>().ForceHire(Role.Bartender);
            Night(); Assert.IsTrue(shift.Sim.Plan.bar); events.Try("2.5"); Assert.IsFalse(shift.Sim.Plan.bar); events.Attend(events.Lives[0]); Assert.IsTrue(shift.Sim.Plan.bar);
        }
        [Test] public void Things_on_the_walls_of_the_room_stop_too()
        {
            Open(); Rooms(RoomKind.Bar); var area = Casino.Tycoon.Rooms.Area(RoomKind.Bar).Value; var hall = g.Venue.hall;
            var inside = Put("neon"); inside.host = -2; inside.u = -area.center.y; var side = Put("neon"); side.host = -1; side.u = area.center.x; var outside = Put("neon"); outside.host = -1; outside.u = 0; var other = Put("neon"); other.host = -4; other.u = 3;
            Night(); events.Try("2.5"); Assert.AreEqual("Flooded", g.OutOfUse(inside)); Assert.AreEqual("Flooded", g.OutOfUse(side)); Assert.IsNull(g.OutOfUse(outside)); Assert.IsNull(g.OutOfUse(other));
        }
        [Test] public void Old_pipes_burst_twice_as_often_and_only_in_a_room()
        {
            var pipe = new PipeEvent(); events = new Events(pipe); g = Make.Map(new Renovation(), new Rooms(), new Building(), events); g.MoveIn(VenueDefs.Of(1).Make(), 0); g.Set(Stat.Cash, 9000, "test");
            Assert.IsFalse(pipe.CanHappen(), "oda yok"); Assert.AreEqual(BuildingNumbers.PipeChance * VenueNumbers.BurstsWithOldPipes, pipe.Chance, 1e-5f);
            Assert.IsTrue(g.Find<Rooms>().Buy(RoomDefs.Of(RoomKind.Front))); Assert.IsTrue(pipe.CanHappen());
            Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water))); Assert.AreEqual(BuildingNumbers.PipeChance, pipe.Chance, 1e-5f);
        }

        [Test] public void The_pipe_really_bursts_as_often_as_the_table_says()
        {
            var rooms = new HashSet<RoomKind>();
            int Bursts(bool plumbing)
            {
                int n = 0; events = new Events(new PipeEvent()); building = new Building(); g = Make.Map(new Renovation(), new Rooms(), building, events); g.MoveIn(VenueDefs.Of(1).Make(), 0); g.Set(Stat.Cash, 9000, "test");
                foreach (var k in new[] { RoomKind.Front, RoomKind.Bar }) Assert.IsTrue(g.Find<Rooms>().Buy(RoomDefs.Of(k))); if (plumbing) Do(RenovationKind.Water);
                for (int seed = 0; seed < 1000; seed++) { g.Core.seed = seed * 7919; Assert.IsTrue(g.OpenNight()); for (int t = 0; t < 62; t++) { g.Tick(1); if (building.Flooded is not { } room) continue; n++; rooms.Add(room); break; } g.SkipNight(); g.NextDay(); g.Core.endless = true; }
                return n;
            }
            Assert.That(Bursts(true), Is.InRange(22, 60), "1000 gecede yaklaşık 40"); Assert.That(Bursts(false), Is.InRange(55, 108), "eski borularla yaklaşık 80"); CollectionAssert.AreEquivalent(new[] { RoomKind.Front, RoomKind.Bar }, rooms);
        }

        // ---------- 2.6 ----------
        void Card(string id) { if (g.Phase == Phase.Day) Night(); Assert.IsNull(events.Try(id), id); }
        void Pick(string key) { events.Pick(key); Assert.IsNotNull(events.Card.result, key); events.Continue(); Assert.IsNull(events.Card); }

        [Test] public void The_neighbour_can_be_ignored_calmed_or_silenced()
        {
            Open(); var noise = (NoiseEvent)events.Find("2.6"); Assert.IsFalse(noise.CanHappen()); Night(); shift.Sim.Bring(GuestType.Local, 1); Assert.IsTrue(noise.CanHappen()); Card("2.6"); float heat = g.Get(Stat.Heat); int cash = g.Cash;
            Pick("ignore"); Assert.AreEqual(heat + BuildingNumbers.NoiseHeat, g.Get(Stat.Heat)); Assert.AreEqual(cash, g.Cash); Assert.IsTrue(noise.CanHappen());
            Card("2.6"); Pick("gift"); Assert.AreEqual(cash - BuildingNumbers.Gift[0], g.Cash); Assert.AreEqual(heat + BuildingNumbers.NoiseHeat, g.Get(Stat.Heat)); Assert.IsFalse(noise.CanHappen());
            for (int i = 0; i <= BuildingNumbers.GiftNights; i++) { Assert.IsFalse(noise.CanHappen()); g.SkipNight(); g.NextDay(); } Night(); shift.Sim.Bring(GuestType.Local, 1); Assert.IsTrue(noise.CanHappen(), "hediye unutulur"); // kart gece açıldı: o gece ve yedi gece daha
            cash = g.Cash; Card("2.6"); Pick("soundproof"); Assert.AreEqual(cash - BuildingNumbers.Soundproofing[0], g.Cash); Assert.IsFalse(noise.CanHappen()); for (int i = 0; i < 20; i++) { g.SkipNight(); g.NextDay(); } Assert.IsFalse(noise.CanHappen(), "yalıtım kalıcı");
            Card("2.6"); Assert.AreEqual("Already done", events.Card.choices.Single(c => c.key == "soundproof").why); Pick("ignore");
        }
        [Test] public void Without_money_the_neighbour_can_still_be_ignored() { Open(cash: 0); Card("2.6"); Assert.IsFalse(events.Card.stuck); Assert.AreEqual("ignore", events.Card.choices.Single(c => c.why == null).key); }
        [Test] public void Repaired_walls_halve_the_complaints() { Open(); var noise = events.Find("2.6") as CardEvent; Assert.AreEqual(1, noise.Weight); Do(RenovationKind.Walls); Assert.AreEqual(VenueNumbers.ComplaintsWithNewWalls, noise.Weight); }

        // ---------- 2.8 ----------
        [Test] public void The_landlord_comes_from_the_second_venue_after_a_good_night()
        {
            Open(2); var rent = (RentEvent)events.Find("2.8"); Assert.AreEqual(2, rent.MinTier); Assert.IsFalse(rent.CanHappen(), "daha gece olmadı");
            g.OpenNight(); g.Add(Stat.Cash, BuildingNumbers.GoodNight[1] - 1, "Slots"); g.SkipNight(); g.NextDay(); Assert.IsFalse(rent.CanHappen()); g.OpenNight(); g.Add(Stat.Cash, BuildingNumbers.GoodNight[1], "Slots"); g.SkipNight(); g.NextDay(); Assert.IsTrue(rent.CanHappen());
        }
        [Test] public void Paying_back_a_loan_does_not_hide_a_good_night_from_the_landlord()
        {
            Open(2); var rent = (RentEvent)events.Find("2.8"); g.OpenNight(); g.Add(Stat.Cash, BuildingNumbers.GoodNight[1], "Slots"); g.Add(Stat.Cash, -300, Debt.BankLoan); g.SkipNight(); g.NextDay(); Assert.IsTrue(rent.CanHappen());
        }
        [Test] public void Accepting_raises_the_rent_up_to_a_limit()
        {
            Open(2); int cash = g.Cash; Card("2.8"); StringAssert.EndsWith("I want 20% more.", events.Card.line); events.Pick("accept"); StringAssert.EndsWith("You pay 20% more from now on.", events.Card.result); events.Continue();
            Assert.AreEqual(1.2f, g.Value(Building.RentTimes), 1e-4f); Assert.AreEqual(cash, g.Cash); for (int i = 1; i < BuildingNumbers.MostRaises; i++) { Card("2.8"); Pick("accept"); } Assert.AreEqual(1.6f, g.Value(Building.RentTimes), 1e-4f);
            Assert.AreEqual("This cannot happen now", events.Try("2.8"), "ev sahibi doydu"); Assert.IsFalse(((RentEvent)events.Find("2.8")).CanHappen());
        }
        [Test] public void Bargaining_works_with_a_good_name()
        {
            int Won(int reputation) { int n = 0; for (int seed = 0; seed < 100; seed++) { Open(2, seed); g.Set(Stat.Reputation, reputation, "test"); Card("2.8"); events.Pick("haggle"); bool won = g.Value(Building.RentTimes) == 1; if (won) { n++; Assert.AreEqual(EventTexts.Get("2.8").Option("haggle").result, events.Card.result); } else { Assert.AreEqual(1.3f, g.Value(Building.RentTimes), 1e-4f, "tutmayan pazarlık kabul etmekten pahalı"); StringAssert.StartsWith(EventTexts.Get("2.8").Option("haggle").fail, events.Card.result); StringAssert.EndsWith("You pay 30% more from now on.", events.Card.result); } } return n; }
            int low = Won(10), high = Won(90); Assert.That(low, Is.InRange(2, 22)); Assert.That(high, Is.InRange(78, 98)); Assert.AreEqual(.1f, RentEvent.HaggleChance(0)); Assert.AreEqual(.45f, RentEvent.HaggleChance(45), 1e-5f); Assert.AreEqual(.9f, RentEvent.HaggleChance(100));
        }
        [Test] public void The_buttons_say_the_chance()
        {
            Open(2); g.Set(Stat.Reputation, 60, "test"); Card("2.8"); string Label(string key) => events.Card.choices.Single(c => c.key == key).label;
            Assert.AreEqual("Accept the new rent", Label("accept")); Assert.AreEqual("Bargain", Label("haggle"));
            var bargain = events.Card.choices.Find(c => c.key == "haggle");
            Assert.AreEqual(.6f, bargain.chance);
            Assert.AreEqual("Rent +30%", bargain.failNote);
            var offer = events.Card.choices.Find(c => c.key == "buy");
            Assert.AreEqual(-9000, offer.effects[0].amount);
            Assert.AreEqual(BuildingNumbers.SellChance(60), offer.chance);
            Assert.AreEqual("Rent +20%", offer.failNote);
            Assert.AreEqual("Offer to buy the building", Label("buy"));
        }
        [Test] public void Three_lost_bargains_reach_the_limit_and_stay_in_the_save()
        {
            Open(2); for (int i = 0; i < BuildingNumbers.MostRaises; i++) building.Raise(true); building.Raise(true); Assert.AreEqual(1.9f, g.Value(Building.RentTimes), 1e-4f);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); var again = new Building(); g = Game.Open(again); g.Load(file); Assert.AreEqual(1.9f, again.RentTimesOf(2), 1e-4f);
        }
        [Test] public void Buying_the_building_ends_the_rent_and_a_refusal_costs_nothing()
        {
            int bought = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                Open(2, seed); g.Set(Stat.Reputation, 100, "test"); Card("2.8"); var buy = events.Card.choices.Single(c => c.key == "buy"); Assert.AreEqual(-9000, buy.effects.Single().amount); int cash = g.Cash; events.Pick("buy");
                if (g.Value(Building.RentTimes) == 0) { bought++; Assert.AreEqual(cash - 9000, g.Cash); StringAssert.EndsWith("You pay no rent here any more.", events.Card.result); Assert.AreEqual("This cannot happen now", Next()); }
                else { Assert.AreEqual(cash, g.Cash); Assert.AreEqual(1.2f, g.Value(Building.RentTimes), 1e-4f); Assert.IsFalse(g.Core.today.lines.Exists(l => l.why == "The building")); }
            }
            Assert.That(bought, Is.InRange(15, 33), "itibar 100 iken %60"); string Next() { events.Continue(); return events.Try("2.8"); }
        }
        [Test] public void The_offer_needs_the_money() { Open(2, cash: 8999); Card("2.8"); Assert.AreEqual("Not enough cash", events.Card.choices.Single(c => c.key == "buy").why); Assert.IsFalse(events.Card.stuck); }
        [Test] public void The_raise_reaches_the_rent_that_is_paid_today()
        {
            Open(); Rooms(RoomKind.Bar, RoomKind.Toilet); Assert.AreEqual(55, Casino.Tycoon.Rooms.Rent); var rooms = g.Find<Rooms>(); Assert.AreEqual(55, rooms.DueOf(Casino.Tycoon.Rooms.Rent)); g.SkipNight(); g.NextDay(); // parayı Costs keser: CostsTests (#687)
            Card("2.8"); Pick("accept"); Assert.AreEqual(66, rooms.DueOf(Casino.Tycoon.Rooms.Rent)); Assert.AreEqual(55, Casino.Tycoon.Rooms.Rent, "tablodaki kira değişmez");
        }
        [Test] public void Each_building_keeps_its_own_landlord_and_the_save_too()
        {
            Open(2); Card("2.8"); Pick("accept"); Card("2.6"); Pick("soundproof"); g.SkipNight(); g.NextDay(); g.OpenMap(); g.MoveIn(VenueDefs.Of(3).Make(), 0);
            Assert.AreEqual(1, g.Value(Building.RentTimes)); Assert.IsFalse(building.Soundproof); Assert.AreEqual(1.2f, building.RentTimesOf(2), 1e-4f);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); var again = new Building(); g = Game.Open(again); g.Load(file); Assert.AreEqual(1.2f, again.RentTimesOf(2), 1e-4f); Assert.AreEqual(1, again.RentTimesOf(3));
        }

        // ---------- atlanan gece ----------
        [Test] public void Skipped_nights_bring_none_of_them()
        {
            Open(2); Put("jukebox", 0); g.Venue.hall.rooms.Add(new RoomZone { room = nameof(RoomKind.Bar), x = 0, z = -8, w = 4, d = 4 }); var stats = g.Core.stats.ToArray();
            for (int i = 0; i < 15; i++) { g.SkipNight(); Assert.IsNull(events.Card); Assert.IsEmpty(events.Lives); Assert.IsNull(building.Flooded); g.NextDay(); Assert.IsNull(g.WhyClosed()); }
            Assert.AreEqual(stats[1], g.Get(Stat.Reputation)); Assert.AreEqual(stats[2], g.Get(Stat.Heat)); Assert.AreEqual(stats[4], g.Get(Stat.Trust)); Assert.AreEqual(1, g.Value(Building.RentTimes));
        }

        // ---------- bütün oyunla ----------
        /// Eski, dolu bir mekânda kimsenin bakmadığı geceler: hiçbir kart ya da arıza oyunu kilitlemez.
        [Test] public void Neglected_nights_never_lock_the_game()
        {
            var seen = new HashSet<string>();
            for (int seed = 0; seed < 4; seed++)
            {
                g = Game.Open(Game.FindSystems()); g.NewGame(); g.Core.seed = seed; g.MoveIn(VenueDefs.Of(1).Make(), 0); g.SkipNight(); g.NextDay(); g.Set(Stat.Cash, 9000, "test"); events = g.Find<Events>();
                Put("hilo"); g.Find<Staff>().Assign(g.Find<Staff>().All[0], g.Venue.hall.items[^1].id); foreach (var t in new[] { "aircon", "jukebox", "neon", "camera" }) Put(t, 0); Rooms(RoomKind.Toilet, RoomKind.Bar);
                for (int night = 0; night < 8; night++)
                {
                    while (events.Card != null) { Answer(); events.Step(); } Assert.IsTrue(g.OpenNight(), g.WhyClosed()); float last = 0;
                    for (int i = 0; i < 1000 && g.Phase == Phase.Night; i++) { if (events.Card != null) { seen.Add(events.Card.what.Id); Answer(); } g.Tick(.25f); foreach (var e in events.Lives) seen.Add(e.what.Id); last = g.Clock; }
                    Assert.AreEqual(Phase.Report, g.Phase, $"tohum {seed}, saat {last}"); g.NextDay(); events.Step();
                }
            }
            CollectionAssert.Contains(seen, "2.1");
            void Answer() { var c = events.Card; if (c.result == null && !c.stuck) events.Pick(c.choices.Last(x => x.why == null).key); events.Continue(); }
        }
    }
}
