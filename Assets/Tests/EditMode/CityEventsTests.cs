using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Şehir olayları: 9.1 derbi, 9.4 bayram.
    public class CityEventsTests
    {
        Game g; Events events; Staff staff; CityNights city;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Open(int tier = 1, int cash = 5000)
        {
            events = new Events(new DerbyEvent(), new HolidayEvent());
            staff = new Staff();
            city = new CityNights();
            g = Make.Map(staff, events, city, new Wear());
            g.Core.seed = 1234;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, cash, "test");
            g.Venue.hall.items.Add(new ItemData { id = 1, type = "slot" }); // gece açılabilsin
        }

        /// Kartlar cevaplanmadan geceleri ekransız geçirir.
        void PassTo(int night)
        {
            while (g.Night < night) { g.SkipNight(); g.NextDay(); }
        }

        void Answer(string key) { events.Pick(key); events.Continue(); }

        ItemData Tv()
        {
            var tv = Catalog.Get("tv").NewData();
            tv.id = 2;
            g.Venue.hall.items.Add(tv);
            return tv;
        }

        // ---------- 9.1 derbi ----------
        [Test] public void The_derby_comes_on_the_fifth_night()
        {
            Open();
            for (; g.Night < 5;)
            {
                events.Step();
                Assert.IsNull(events.Card, "gece " + g.Night);
                g.SkipNight();
                g.NextDay();
            }
            events.Step();
            Assert.AreEqual("9.1", events.Card.what.Id);
        }

        [Test] public void A_quiet_derby_brings_fewer_guests()
        {
            Open();
            Assert.IsNull(events.Try("9.1"));
            int cash = g.Cash;
            Answer("accept");
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(.6f, g.Value(Mod.Demand), .001f);
            Assert.AreEqual("Derby night", g.Explain(Mod.Demand).Single().why);
        }

        [TestCase(1, 50)] [TestCase(2, 120)] [TestCase(3, 250)]
        public void A_rented_screen_brings_them_back(int tier, int price)
        {
            Open(tier);
            events.Try("9.1");
            int cash = g.Cash;
            Answer("screen");
            Assert.AreEqual(cash - price, g.Cash);
            Assert.AreEqual(1, g.Value(Mod.Demand));
        }

        [Test] public void A_working_tv_means_no_derby_card()
        {
            Open();
            var tv = Tv();
            Assert.IsTrue(city.HasTv);
            Assert.IsFalse(events.Find("9.1").CanHappen());
            Assert.AreEqual("This cannot happen now", events.Try("9.1"));
            Assert.AreEqual(1, g.Value(Mod.Demand));

            tv.broken = true;
            Assert.IsFalse(city.HasTv, "bozuk televizyon sayılmaz");
            Assert.IsNull(events.Try("9.1"));
        }

        [Test] public void A_tv_bought_after_the_card_saves_the_night()
        {
            Open();
            events.Try("9.1");
            Answer("accept");
            Tv();
            Assert.AreEqual(1, g.Value(Mod.Demand));
        }

        [Test] public void The_derby_lasts_one_night()
        {
            Open();
            events.Try("9.1");
            Answer("accept");
            PassTo(g.Night + 1);
            Assert.AreEqual(1, g.Value(Mod.Demand));
        }

        [Test] public void A_saved_derby_is_still_a_derby()
        {
            Open();
            events.Try("9.1");
            Answer("accept");
            var file = g.ToSave();
            var other = new CityNights();
            var loaded = Game.Open(new Staff(), other);
            loaded.Load(file);
            Assert.AreEqual(.6f, loaded.Value(Mod.Demand), .001f);
        }

        [Test] public void The_city_nights_are_left_behind_when_moving()
        {
            Open();
            events.Try("9.1");
            Answer("accept");
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            Assert.AreEqual(1, g.Value(Mod.Demand));
        }

        // ---------- 9.4 bayram ----------
        [Test] public void The_holiday_comes_on_nights_30_and_60()
        {
            Open();
            var came = new System.Collections.Generic.List<int>();
            while (g.Night <= 60)
            {
                events.Step();
                if (events.Card?.what.Id == "9.4") { came.Add(g.Night); Answer("refuse"); }
                else if (events.Card != null) Answer(events.Card.choices.First(c => c.why == null).key);
                g.SkipNight();
                if (g.Night == 60) break;
                g.NextDay();
            }
            CollectionAssert.AreEqual(new[] { 30, 60 }, came);
        }

        [Test] public void A_holiday_doubles_demand()
        {
            Open();
            Assert.IsNull(events.Try("9.4"));
            Assert.AreEqual(2, g.Value(Mod.Demand));
            Assert.AreEqual("Holiday", g.Explain(Mod.Demand).Single().why);
            Answer("refuse");
            PassTo(g.Night + 1);
            Assert.AreEqual(1, g.Value(Mod.Demand));
        }

        [Test] public void Holiday_pay_costs_one_more_wage()
        {
            Open();
            staff.ForceHire(Role.Guard);
            events.Try("9.4");
            int cash = g.Cash, wages = staff.Wages;
            Assert.Greater(wages, 0);
            Assert.AreEqual(wages, events.Card.choices.Single(c => c.key == "pay").cost);
            var loyalty = staff.All.Select(w => w.loyalty).ToArray();
            Answer("pay");
            Assert.AreEqual(cash - wages, g.Cash);
            CollectionAssert.AreEqual(loyalty, staff.All.Select(w => w.loyalty).ToArray());
        }

        [Test] public void Refusing_holiday_pay_hurts_loyalty()
        {
            Open();
            staff.ForceHire(Role.Guard).loyalty = 3;
            var before = staff.All.Select(w => w.loyalty).ToArray();
            events.Try("9.4");
            int cash = g.Cash;
            Answer("refuse");
            Assert.AreEqual(cash, g.Cash);
            CollectionAssert.AreEqual(before.Select(l => l - 1), staff.All.Select(w => w.loyalty).ToArray());
        }

        [Test] public void A_holiday_without_staff_costs_nothing()
        {
            Open(cash: 0);
            staff.Fire(staff.All[0]);
            Assert.IsNull(events.Try("9.4"));
            Assert.AreEqual(0, events.Card.choices.Single(c => c.key == "pay").cost);
            Answer("pay");
            Assert.AreEqual(0, g.Cash);
        }
    }
}
