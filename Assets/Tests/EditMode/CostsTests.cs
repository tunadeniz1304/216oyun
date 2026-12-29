using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Gece sonu giderleri, ödenmeyen maaş ve eksiye düşen kasa.
    public class CostsTests
    {
        Game g; Staff staff; Costs costs;
        [TearDown] public void Down() => Game.Close();

        void Day(int tier = 1, params GameSystem[] more)
        {
            staff = new Staff(); costs = new Costs(); g = Make.Map(more.Concat(new GameSystem[] { staff, costs, new Shop(), new ItemShop() }).ToArray()); g.MoveIn(Make.Room(tier), 0);
        }
        ItemData Put(string type) { var d = Catalog.Get(type).NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); g.Find<Shop>().Settle(); return d; }
        static float Line(NightReport r, string why) => r.lines.Where(l => l.stat == Stat.Cash && !l.day && l.why == why).Sum(l => l.amount);
        void Night() { g.SkipNight(); Assert.AreEqual(Phase.Report, g.Phase); }
        /// Bir gece geçmiş, eşyalar yarı fiyatına düşmüş, kasa istenen yerde.
        void Morning(int cash) { Night(); g.NextDay(); g.Set(Stat.Cash, cash, "test"); }

        // ---------- kira, maaş, elektrik ----------
        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void Every_venue_has_its_own_rent(int tier) { Day(tier); Night(); Assert.AreEqual(-CostNumbers.Rent[tier - 1], Line(g.Report, "Rent")); }

        /// #1162: kira, dengeli botun ölçülen gecelik kârının (docs/DENGE.md #1010) yanında erimesin.
        [TestCase(1, 110)] [TestCase(2, 300)] [TestCase(3, 1700)]
        public void Rent_stays_a_measured_share_of_the_nightly_profit(int tier, int expected)
        {
            float[] profit = { 850f, 4122f, 18918f };
            Assert.AreEqual(expected, CostNumbers.Rent[tier - 1]);
            Assert.That(CostNumbers.Rent[tier - 1] / profit[tier - 1], Is.InRange(.07f, .15f), $"{tier}. mekân kirası / kâr");
        }

        [Test] public void Rooms_and_the_venue_share_one_rent_line()
        {
            Day(1, new Rooms()); g.Venue.hall.rooms.Add(new RoomZone { room = "Bar" }); g.Venue.hall.rooms.Add(new RoomZone { room = "Toilet" }); Assert.AreEqual(55, Rooms.Rent); Night();
            Assert.AreEqual(1, g.Report.lines.Count(l => l.why == "Rent")); Assert.AreEqual(-(CostNumbers.Rent[0] + 55), Line(g.Report, "Rent"));
        }
        [TestCase(1.2f)] [TestCase(0f)]
        public void The_landlord_and_buying_the_building_change_the_whole_rent(float times)
        {
            Day(1, new Rooms(), new Probe { mods = m => m.Times(Building.RentTimes, times, "test") }); g.Venue.hall.rooms.Add(new RoomZone { room = "Bar" }); g.Venue.hall.rooms.Add(new RoomZone { room = "Toilet" }); Night();
            Assert.AreEqual(-Mathf.RoundToInt((CostNumbers.Rent[0] + 55) * times), Line(g.Report, "Rent"));
        }

        [Test] public void Wages_come_from_the_people_you_hired() { Day(); staff.ForceHire(Role.Guard); staff.ForceHire(Role.Waiter); int due = staff.Wages; Assert.Greater(due, 60); Night(); Assert.AreEqual(-due, Line(g.Report, "Wages")); Assert.IsEmpty(g.Report.notes); }

        [Test] public void Electricity_counts_only_what_runs()
        {
            Day(); g.Set(Stat.Cash, 9000, "test"); var a = Put("aircon"); var j = Put("jukebox"); Put("chair"); int both = ItemStats.Nightly(a) + ItemStats.Nightly(j); Assert.AreEqual(35, both); Assert.AreEqual(both, costs.PowerDue);
            Night(); Assert.AreEqual(-both, Line(g.Report, "Electricity"));
            Game.Close(); Day(1, new Wear()); g.Set(Stat.Cash, 9000, "test"); Put("aircon").broken = true; Put("jukebox"); Assert.AreEqual(10, costs.PowerDue);
        }

        // ---------- #434: alırken görünen gider ----------
        static List<string> Panel(Game g, ItemData d) { var p = new VisualElement(); foreach (var s in g.Systems) s.ItemPanel(d, p); return p.Query<Label>().ToList().Select(l => l.text).ToList(); }

        [TestCase("aircon")] [TestCase("neon")] [TestCase("slot")]
        public void The_panel_and_the_report_say_the_same_cost(string type)
        {
            foreach (float times in new[] { 1f, .8f })
            {
                Day(3, new VenueStats(), new Probe { mods = m => m.Times(Mod.Costs, times, "test") }); g.Set(Stat.Cash, 9000, "test"); var d = Put(type); int due = Mathf.RoundToInt(ItemStats.Nightly(d) * times);
                CollectionAssert.Contains(Panel(g, d), $"Running cost: {Lang.Money(due)} a night"); Night(); Assert.AreEqual(-due, Line(g.Report, "Electricity")); Game.Close();
            }
        }
        [Test] public void An_item_without_a_cost_has_no_line() { Day(1, new VenueStats()); foreach (var t in new[] { "chair", "hilo", "plant" }) Assert.IsFalse(Panel(g, Catalog.Get(t).NewData()).Exists(x => x.StartsWith("Running cost")), t); }
        [Test] public void The_report_keeps_who_used_the_most_power()
        {
            Day(); g.Set(Stat.Cash, 9000, "test"); foreach (var t in new[] { "radio", "jukebox", "aircon", "aircon", "neon", "chair" }) Put(t); Night();
            CollectionAssert.AreEqual(new[] { "aircon", "jukebox", "neon", "radio" }, g.Report.power.Select(x => x.type)); Assert.AreEqual(2, g.Report.power[0].count); Assert.AreEqual(50, g.Report.power[0].amount);
            Assert.AreEqual(-g.Report.power.Sum(x => x.amount), Line(g.Report, "Electricity"));
            string N(string t) => Lang.T(Catalog.Get(t).name); Assert.AreEqual($"{N("aircon")} x2 $50, {N("jukebox")} $10, {N("neon")} $10 and 1 more", ReportScreen.PowerNote(g.Report));
            Assert.AreEqual(4, JsonUtility.FromJson<NightReport>(JsonUtility.ToJson(g.Report)).power.Count); Assert.AreEqual(0, JsonUtility.FromJson<NightReport>("{}").power.Count, "eski kayıt");
        }
        [Test] public void Shop_cards_say_what_an_item_brings()
        {
            Day(1, new VenueStats()); Assert.AreEqual("Comfort +6", VenueStats.Effects(Catalog.Get("aircon").NewData())); Assert.AreEqual("Appeal +6, Privacy −4", VenueStats.Effects(Catalog.Get("neon").NewData())); Assert.AreEqual("", VenueStats.Effects(Catalog.Get("crate").NewData()));
            g.Set(Stat.Cash, 9000, "test"); Put("neon"); Assert.AreEqual("Appeal +3, Privacy −4", VenueStats.Effects(Catalog.Get("neon").NewData()), "ikinci neon yarım Appeal verir (#431)");
        }

        [Test] public void An_accountant_lowers_rent_and_electricity_but_not_wages()
        {
            Day(1, new Probe { mods = m => m.Times(Mod.Costs, .8f, "test") }); g.Set(Stat.Cash, 9000, "test"); Put("aircon"); int wages = staff.Wages; Night();
            Assert.AreEqual(-Mathf.RoundToInt(CostNumbers.Rent[0] * .8f), Line(g.Report, "Rent")); Assert.AreEqual(-20, Line(g.Report, "Electricity")); Assert.AreEqual(-wages, Line(g.Report, "Wages"));
        }

        [Test] public void Costs_are_in_the_profit_of_the_night() { Day(); Night(); Assert.AreEqual(-(CostNumbers.Rent[0] + StaffTuning.ApprenticeWage), g.Core.career.profit); }

        // ---------- ödenmeyen maaş ----------
        [Test] public void One_dollar_short_pays_what_is_left_and_loyalty_drops()
        {
            Day(); g.Set(Stat.Cash, CostNumbers.Rent[0] + StaffTuning.ApprenticeWage - 1, "test"); int loyal = staff.All[0].loyalty; Night();
            Assert.AreEqual(1 - StaffTuning.ApprenticeWage, Line(g.Report, "Wages")); Assert.AreEqual(loyal - 1, staff.All[0].loyalty); Assert.AreEqual(0, g.Cash); Assert.AreEqual(1, g.Report.notes.Count); StringAssert.Contains("not paid", g.Report.notes[0]);
        }
        [Test] public void The_last_dollar_still_pays_the_wages() { Day(); g.Set(Stat.Cash, CostNumbers.Rent[0] + StaffTuning.ApprenticeWage, "test"); Night(); Assert.AreEqual(0, g.Cash); Assert.IsEmpty(g.Report.notes); }
        [Test] public void Rent_is_due_even_from_an_empty_till() { Day(); g.Set(Stat.Cash, 5, "test"); Night(); Assert.AreEqual(5 - CostNumbers.Rent[0], g.Cash); }
        [Test] public void Whoever_quits_is_named_in_the_report()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                Day(); g.Core.seed = seed; g.Set(Stat.Cash, 0, "test"); staff.All[0].loyalty = 1; string name = staff.All[0].name; Night();
                if (staff.All.Count > 0) continue; Assert.IsTrue(g.Report.notes.Any(n => n.Contains(name) && n.Contains("quit"))); return;
            }
            Assert.Fail("kimse ayrılmadı");
        }
        [Test] public void With_nobody_to_pay_there_is_nothing_to_say() { Day(); staff.Fire(staff.All[0]); g.Set(Stat.Cash, 0, "test"); Night(); Assert.IsEmpty(g.Report.notes); }

        // ---------- sabah kasa eksideyse ----------
        [Test] public void An_empty_till_asks_for_a_sale_before_the_doors_open()
        {
            Day(); g.Set(Stat.Cash, 9000, "test"); staff.Assign(staff.All[0], Put("hilo").id); Put("jukebox"); Morning(-300);
            Assert.IsTrue(costs.Short); Assert.IsNotNull(g.WhyClosed()); Assert.IsFalse(g.OpenNight());
            Assert.IsTrue(costs.Sell(costs.ForSale[0])); Assert.AreEqual(100, g.Cash); Assert.IsFalse(costs.Short); Assert.IsTrue(g.OpenNight());
        }
        [Test] public void An_item_brings_half_its_price() { Day(); g.Set(Stat.Cash, 9000, "test"); Put("hilo"); var d = Put("jukebox"); Morning(-10); Assert.AreEqual(400, Costs.SalePrice(d)); costs.Sell(d); Assert.AreEqual(390, g.Cash); Assert.IsFalse(g.Venue.hall.items.Contains(d)); }
        [Test] public void The_most_valuable_things_come_first() { Day(); g.Set(Stat.Cash, 9000, "test"); foreach (var t in new[] { "plant", "aircon", "chair", "safe" }) Put(t); Morning(-10); var prices = costs.ForSale.Select(Costs.SalePrice).ToList(); Assert.AreEqual(4, prices.Count); CollectionAssert.AreEqual(prices.OrderByDescending(p => p), prices); }
        [Test] public void Walls_that_are_worth_nothing_are_not_listed() { Day(); Put("wall"); Put("chair"); Morning(-10); Assert.AreEqual("chair", costs.ForSale.Single().type); }

        [Test] public void The_last_game_that_works_is_not_for_sale() { Day(); g.Set(Stat.Cash, 9000, "test"); var a = Put("hilo"); var b = Put("barbut"); Morning(-5000); Assert.AreEqual(2, costs.ForSale.Count); costs.Sell(b); Assert.IsEmpty(costs.ForSale); Assert.IsFalse(costs.Sell(a)); Assert.AreEqual(1, g.Venue.hall.items.Count); }
        [Test] public void With_nothing_left_to_sell_the_doors_still_open() { Day(); g.Set(Stat.Cash, 9000, "test"); staff.Assign(staff.All[0], Put("hilo").id); Morning(-5000); Assert.IsTrue(costs.Short); Assert.IsEmpty(costs.ForSale); Assert.IsNull(g.WhyClosed()); Assert.IsTrue(g.OpenNight()); }
        [Test] public void Nothing_is_sold_from_this_list_while_the_till_is_fine() { Day(); g.Set(Stat.Cash, 9000, "test"); var d = Put("jukebox"); Morning(0); Assert.IsFalse(costs.Short); Assert.IsFalse(costs.Sell(d)); Assert.AreEqual(0, g.Cash); }

        /// Bütün oyunla: kasa dibe vurmuş, eşyalar bozuk, personel yok. Satıp krupiye tutarak kapılar hep açılabilmeli.
        [Test] public void A_broke_owner_can_always_open_again()
        {
            var types = new[] { "hilo", "barbut", "slot", "fortune", "roulette", "blackjack", "rocket", "aircon", "jukebox", "chair", "neon", "bar" };
            for (int seed = 0; seed < 60; seed++)
            {
                var dice = new System.Random(seed); g = Game.Open(Game.FindSystems()); g.NewGame(); g.Core.seed = seed; g.MoveIn(VenueDefs.Of(1).Make(), 0); g.SkipNight(); g.NextDay(); staff = g.Find<Staff>(); costs = g.Find<Costs>(); var events = g.Find<Events>();
                for (int i = dice.Next(1, 7); i > 0; i--) { var d = Catalog.Get(types[dice.Next(types.Length)]).NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); if (ItemStats.Breaks(d.type) && d.type != "roulette" && dice.Next(2) == 0) { d.wear = 90; d.broken = true; } }
                g.Find<Shop>().Settle(); while (staff.All.Count > 0) staff.Fire(staff.All[0]); g.SkipNight(); g.NextDay(); g.Set(Stat.Cash, -20000, "test");
                events.Step(); while (events.Card != null) { var c = events.Card; if (c.result == null && !c.stuck) events.Pick(c.choices.Last(x => x.why == null).key); events.Continue(); events.Step(); } // sabaha birden çok kart düşebilir

                for (int i = 0; costs.ForSale.Count > 0; i++) { Assert.Less(i, 100); Assert.IsTrue(costs.Sell(costs.ForSale[0])); }
                foreach (var d in g.Venue.hall.items) if (Staff.NeedsDealer(d)) staff.Assign(staff.Hire(Role.Dealer, 0), d.id);
                Assert.IsNull(g.WhyClosed(), $"tohum {seed}: {string.Join(", ", g.Venue.hall.items.Select(d => d.type + (d.broken ? " bozuk" : "")))}"); Assert.IsTrue(g.OpenNight());
            }
        }

        [Test] public void Months_of_empty_nights_never_stop_the_game()
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(); g.MoveIn(VenueDefs.Of(1).Make(), 1500); for (int i = 0; i < 30; i++) { g.SkipNight(); Assert.AreEqual(Phase.Report, g.Phase, $"gece {i + 1}"); g.NextDay(); Assert.AreEqual(Phase.Day, g.Phase); }
        }

        /// DECISIONS D-03: ilk geceler $20-60 kârla kapanmalı.
        [Test] public void The_first_night_ends_with_a_small_profit()
        {
            var net = new List<int>();
            for (int seed = 0; seed < 120; seed++)
            {
                g = Game.Open(Game.FindSystems()); g.NewGame(); g.Core.seed = seed; g.MoveIn(VenueDefs.Of(1).Make(), 1500); staff = g.Find<Staff>(); var d = Catalog.Get("hilo").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); g.Find<Shop>().Settle(); staff.Assign(staff.All[0], d.id);
                g.SkipNight(); net.Add(Mathf.RoundToInt(g.Report.Total(Stat.Cash, false)));
            }
            net.Sort(); int median = net[net.Count / 2]; Debug.Log($"ILK GECE ortanca {median}, çeyrekler {net[30]} ve {net[90]}, zararda {net.Count(n => n < 0)}/120"); Assert.That(median, Is.InRange(20, 60));
        }
    }
}
