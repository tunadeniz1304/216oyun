using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// İtibarı çöken rakibin binası satılığa çıkar, alınır ve müdürle çalışır (#848).
    public class RivalBuildingTests
    {
        static readonly District[] all = { District.Harbor, District.Market, District.Coast };
        Game g; Staff staff; Rivals rivals; OldVenues old; Press press; Events events;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        GameSystem[] Systems() => new GameSystem[]
        {
            staff = new Staff(), old = new OldVenues(), rivals = new Rivals(), press = new Press(),
            events = new Events(new PriceCutEvent(), new CheatRumourEvent(), new WeekBetEvent(), new FreeTeaEvent(), new RivalRaidEvent())
        };

        void Open(int tier = 2, int cash = 200000)
        {
            g = Make.Map(Systems());
            g.Core.seed = 1234;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, cash, "test");
        }

        void Night() { g.SkipNight(); events.Data.waiting.Clear(); g.NextDay(); }
        /// Rakibi n gece dipte tutar.
        void Sink(District d, int nights) { for (int i = 0; i < nights; i++) { rivals.Of(d).reputation = 15; Night(); } }
        void Sell(District d) { rivals.Of(d).sale = true; Assert.IsTrue(rivals.ForSale(d), d.ToString()); }
        VenueData Buy(District d) { Sell(d); Assert.IsTrue(old.BuyBuilding(d), old.WhyNotBuilding(d)); return old.Bought(d); }
        Worker Manage(VenueData v) { var w = staff.ForceHire(Role.Manager); Assert.IsTrue(old.Hire(v, w)); return w; }

        // ---------- satılığa çıkmak ----------
        [Test] public void A_rival_low_for_a_week_goes_on_sale_and_the_paper_says_so()
        {
            Open();
            Sink(District.Harbor, RivalNumbers.LowNights - 1);
            Assert.IsFalse(rivals.ForSale(District.Harbor));
            rivals.Of(District.Harbor).reputation = 15;
            g.SkipNight();
            Assert.IsTrue(rivals.ForSale(District.Harbor));
            Assert.AreEqual(Rivals.Name(District.Harbor), press.Data.heard.Single(h => h.key == NewsTexts.ForSale).rival);
            Assert.IsFalse(rivals.ForSale(District.Market));
        }

        [Test] public void A_good_night_in_between_starts_the_count_again()
        {
            Open();
            Sink(District.Harbor, RivalNumbers.LowNights - 1);
            rivals.Of(District.Harbor).reputation = 40;
            Night();
            Sink(District.Harbor, 1);
            Assert.AreEqual(1, rivals.Of(District.Harbor).low);
            Assert.IsFalse(rivals.ForSale(District.Harbor));
        }

        [Test] public void Nothing_is_sold_in_the_first_venue()
        {
            Open(1);
            Sink(District.Harbor, RivalNumbers.LowNights + 2);
            Assert.IsFalse(rivals.ForSale(District.Harbor));
        }

        [Test] public void The_strongest_rival_always_stays()
        {
            Open(3);
            foreach (var d in all) rivals.Of(d).sale = true;
            Assert.IsFalse(rivals.ForSale(District.Coast));
            Buy(District.Harbor);
            Buy(District.Market);
            Assert.IsFalse(rivals.ForSale(District.Coast));
            Assert.IsFalse(old.BuyBuilding(District.Coast));
            Assert.AreEqual(1, rivals.Active.Count);
            for (int i = 0; i < 8; i++) Night();
            Assert.AreEqual(1, rivals.Active.Count);
        }

        // ---------- almak ----------
        [Test] public void Buying_costs_the_price_once_and_needs_the_cash()
        {
            Open(2, 2499);
            Sell(District.Harbor);
            Assert.AreEqual("$1 short", old.WhyNotBuilding(District.Harbor));
            Assert.IsFalse(old.BuyBuilding(District.Harbor));
            g.Set(Stat.Cash, 2600, "test");
            Assert.IsTrue(old.BuyBuilding(District.Harbor));
            Assert.AreEqual(100, g.Cash);
            Assert.IsFalse(old.BuyBuilding(District.Harbor));
            Assert.AreEqual("Closed", OldVenues.StateOf(old.Bought(District.Harbor)));
            Assert.IsEmpty(g.Core.past, "eski mekân sayılmaz");
        }

        [Test] public void No_guests_come_with_the_building()
        {
            Open();
            float before = g.Value(Mod.Demand);
            Buy(District.Harbor);
            Buy(District.Market);
            Assert.AreEqual(before, g.Value(Mod.Demand), .0001f);
            Night();
            float frozen = rivals.Data.demand;
            Night();
            Assert.AreEqual(frozen, rivals.Data.demand, .0001f);
        }

        // ---------- işletmek ----------
        [Test] public void It_earns_only_with_a_manager()
        {
            Open();
            var v = Buy(District.Harbor);
            g.SkipNight();
            Assert.IsFalse(g.Report.lines.Any(l => l.why == v.name && !l.day));
            Assert.AreEqual(0, old.NightOf(v).cost, "kapalıyken gideri yok");
            g.NextDay();
            var w = Manage(v);
            Assert.IsFalse(staff.Holds(w));
            int net = OldVenues.BuildingEarns(v, w) - OldVenues.WageAt(v, w);
            Assert.Greater(net, 0);
            g.SkipNight();
            Assert.AreEqual(net, g.Report.lines.Single(l => l.why == v.name && !l.day).amount, .01f);
            Assert.AreEqual(net, new ReportSheet(g.Report).venues.Single(x => x.name == v.name).amount);
            Assert.Greater(old.HeatTonight, 0);
            g.NextDay();
            old.Dismiss(v);
            Assert.IsNull(OldVenues.ManagerOf(v));
            Assert.IsFalse(old.Sell(v), "geri satılmaz");
        }

        [Test] public void Any_manager_pays_the_building_back_in_two_or_three_weeks([Values(1, 2)] int tier, [Values(1, 3, 5)] int skill)
        {
            var v = new VenueData { tier = tier };
            var w = new Worker { role = nameof(Role.Manager), skill = skill, loyalty = 3 };
            float nights = OldVenueNumbers.BuildingPrice[tier - 1] / (float)(OldVenues.BuildingEarns(v, w) - OldVenues.WageAt(v, w));
            Assert.That(nights, Is.InRange(9f, 21f));
        }

        [Test] public void An_unpaid_manager_leaves_and_the_building_closes()
        {
            Open();
            var v = Buy(District.Harbor);
            Manage(v).loyalty = 1;
            g.Set(Stat.Cash, -50000, "test");
            g.SkipNight();
            Assert.IsNull(OldVenues.ManagerOf(v));
            Assert.IsTrue(g.Report.notes.Any(n => n.EndsWith("quit. Liman Kahvesi is closed.")), string.Join("|", g.Report.notes));
        }

        // ---------- rakipsiz kalan yerler ----------
        [Test] public void The_ranking_counts_only_the_rivals_left()
        {
            Open(3);
            rivals.Rank();
            Assert.AreEqual(4, rivals.Ranking.Count);
            Buy(District.Harbor);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, rivals.Ranking.Select(r => r.rank));
            Assert.IsFalse(rivals.Ranking.Any(r => r.key == "harbor"));
            rivals.Rank();
            Assert.AreEqual(3, rivals.Ranking.Count);
            Assert.AreEqual(3, rivals.Standing, "en güçlü rakibi geçmeden birinci olunmaz");
        }

        [Test] public void A_rival_that_left_never_calls()
        {
            Open();
            Buy(District.Market);
            foreach (var id in new[] { "8.1", "8.2" }) Assert.IsFalse(events.Find(id).CanHappen(), id);
            Assert.IsTrue(events.Find("8.5").CanHappen());
            Buy(District.Harbor);
            Assert.IsFalse(events.Find("8.5").CanHappen());
            Assert.AreEqual(District.Coast, rivals.Closest());
            foreach (var id in new[] { "8.4", "8.6" }) Assert.IsTrue(events.Find(id).CanHappen(), id);
            Assert.IsNull(events.Try("8.4"));
            Assert.AreEqual(EventTexts.Name(Speaker.PalaceBoss), events.Card.what.SpeakerName);
        }

        [Test] public void The_map_knows_who_is_for_sale_and_who_left()
        {
            Open();
            var map = (IRivalSource)rivals;
            Assert.IsFalse(map.Rivals.Any(r => r.sale || r.gone));
            Sell(District.Harbor);
            Assert.IsTrue(map.Rivals.Single(r => r.district == District.Harbor).sale);
            Buy(District.Harbor);
            var harbor = map.Rivals.Single(r => r.district == District.Harbor);
            Assert.AreEqual((false, true), (harbor.sale, harbor.gone));
            Assert.AreEqual(3, map.Rivals.Count);
        }

        // ---------- kayıt ----------
        [Test] public void The_building_and_the_sale_are_saved()
        {
            Open();
            var v = Buy(District.Harbor);
            string name = Manage(v).name;
            Sell(District.Market);
            var file = g.ToSave();
            Game.Close();
            g = Game.Open(Systems());
            g.Load(file);
            Assert.IsTrue(rivals.Gone(District.Harbor));
            Assert.IsTrue(rivals.ForSale(District.Market));
            Assert.AreEqual(name, OldVenues.ManagerOf(old.Bought(District.Harbor)).name);
        }

        [Test] public void Old_saves_have_no_building_for_sale()
        {
            Open();
            var file = g.ToSave();
            foreach (var s in file.systems)
                s.json = Regex.Replace(s.json, @",""(low"":\d+|sale"":(true|false)|gone"":(true|false)|bought"":\[\]|boughtNights"":\[\])", "");
            StringAssert.DoesNotContain("bought", string.Concat(file.systems.Select(s => s.json)));
            Game.Close();
            g = Game.Open(Systems());
            g.Load(file);
            Assert.AreEqual(3, rivals.Active.Count);
            Assert.IsFalse(all.Any(rivals.ForSale));
            Assert.IsEmpty(old.Data.bought);
        }
    }
}
