using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Şehir olayları: 9.1 derbi, 9.3 Necmi'nin dersi, 9.4 bayram, 9.6 yeni otel.
    public class CityEventsTests
    {
        Game g; Events events; Staff staff; CityNights city;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Open(int tier = 1, int cash = 5000)
        {
            events = new Events(new DerbyEvent(), new LessonEvent(), new HolidayEvent());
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
                if (events.Card != null) // ders gibi rastgele bir kart gelebilir, derbi gelemez
                {
                    Assert.AreNotEqual("9.1", events.Card.what.Id, "gece " + g.Night);
                    Answer("refuse");
                }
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

        [TestCase(1, 60)] [TestCase(2, 270)] [TestCase(3, 1200)]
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

        // ---------- 9.3 Necmi'nin dersi ----------
        string[] Offered => events.Card.choices.Select(c => c.key).ToArray();
        static string Key(Worker w) => w.id.ToString();

        /// Çırak ve yeteneği verilen bir fedai; ders sorulmuş.
        Worker Lesson(int tier = 1, int skill = 2, int cash = 5000)
        {
            Open(tier, cash);
            var guard = staff.ForceHire(Role.Guard);
            guard.skill = skill;
            Assert.IsNull(events.Try("9.3"));
            return guard;
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void The_lesson_raises_the_chosen_worker(int tier)
        {
            var guard = Lesson(tier);
            int price = LessonEvent.Price(guard);
            StringAssert.Contains(Lang.Money(price), events.Card.line);
            int cash = g.Cash, other = staff.All[0].skill, before = guard.wage;
            int after = StaffTuning.Wage(Role.Guard, 3, tier);
            events.Pick("pay");
            Assert.AreEqual($"{guard.name}, Bouncer", events.Card.choices.Single(c => c.key == Key(guard)).label);
            Assert.AreEqual($"Skill 2 to 3, wage {Lang.Money(before)} to {Lang.Money(after)}, no loyalty gain", events.Card.choices.Single(c => c.key == Key(guard)).note);
            Assert.AreEqual(price, events.Card.choices.Single(c => c.key == Key(guard)).cost);
            events.Pick(Key(guard));
            Assert.AreEqual(3, guard.skill);
            Assert.AreEqual(StaffTuning.Wage(Role.Guard, 3, tier), guard.wage);
            Assert.AreEqual(other, staff.All[0].skill);
            Assert.AreEqual(cash - price, g.Cash);
            Assert.AreEqual(events.Find("9.3").Text.Option("pay").result, events.Card.result);
        }

        [Test] public void Masters_are_not_offered()
        {
            var guard = Lesson(skill: 5);
            events.Pick("pay");
            CollectionAssert.AreEqual(new[] { Key(staff.All[0]), "back" }, Offered);
            CollectionAssert.DoesNotContain(Offered, Key(guard));
        }

        [Test] public void No_lesson_when_everyone_is_a_master()
        {
            Open();
            staff.All[0].skill = 5;
            Assert.IsFalse(events.Find("9.3").CanHappen());
            Assert.AreEqual("This cannot happen now", events.Try("9.3"));
            staff.Fire(staff.All[0]);
            Assert.IsFalse(events.Find("9.3").CanHappen(), "personel yok");
        }

        [Test] public void Money_leaves_only_when_someone_is_chosen()
        {
            var guard = Lesson();
            int cash = g.Cash;
            events.Pick("pay");
            events.Continue(); // yarım kalan seçim kartı kapatmaz
            Assert.IsNotNull(events.Card);
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(2, guard.skill);
        }

        [Test] public void Back_returns_to_the_first_question()
        {
            Lesson();
            string line = events.Card.line;
            events.Pick("pay");
            Assert.AreEqual(line, events.Card.line);
            Assert.AreEqual(0, events.Card.choices.Single(c => c.key == "back").cost);
            events.Pick("back");
            CollectionAssert.AreEqual(new[] { "pay", "refuse" }, Offered);
            int cash = g.Cash;
            events.Pick("refuse");
            Assert.AreEqual(cash, g.Cash);
            Assert.IsNotNull(events.Card.result);
        }

        [Test] public void Not_enough_cash_closes_the_lesson()
        {
            Open();
            g.Set(Stat.Cash, LessonEvent.Price(staff.All[0]) - 1, "test");
            Assert.IsNull(events.Try("9.3"));
            Assert.AreEqual("Not enough cash", events.Card.choices.Single(c => c.key == "pay").why);
            events.Pick("pay");
            CollectionAssert.AreEqual(new[] { "pay", "refuse" }, Offered);
        }

        [Test] public void Cards_that_ask_nobody_work_as_before()
        {
            Open();
            events.Try("9.1");
            events.Pick("screen");
            Assert.IsNotNull(events.Card.result);
        }

        // ---------- 9.4 bayram ----------
        [Test] public void The_holiday_comes_on_its_own_nights()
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
            CollectionAssert.AreEqual(new[] { 20, 30, 45, 60 }, came);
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

        [Test] public void Holiday_pay_costs_half_of_the_wages()
        {
            Open();
            staff.ForceHire(Role.Guard);
            events.Try("9.4");
            int cash = g.Cash, wages = (int)System.Math.Round(staff.Wages * CityTuning.HolidayShare);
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

        [Test] public void A_holiday_without_staff_asks_nothing()
        {
            Open(cash: 0);
            staff.Fire(staff.All[0]);
            Assert.IsNotNull(events.Try("9.4"), "fazla maaşı isteyecek kimse yok");
            Assert.IsNull(events.Card);
        }

        // ---------- 9.6 yeni otel ----------
        /// Masası, çalışanı ve hesabı olan bir kumarhane; yalnız otelin kartı gelebilir.
        void Casino()
        {
            events = new Events(new HotelEvent());
            city = new CityNights();
            g = Make.Map(events, city, new NightShift());
            g.Core.seed = 389;
            g.MoveIn(Make.Room(3), 0);
            g.Set(Stat.Cash, 50000, "test");
            g.Set(Stat.Reputation, 70, "test");
            for (int id = 1; id <= 12; id++)
            {
                var d = Catalog.Get("slot").NewData();
                d.id = id;
                g.Venue.hall.items.Add(d);
            }
        }
        NightSim Shift => g.Find<NightShift>().Sim;
        static float Paid(NightReport r, string why) => -r.lines.Where(l => l.stat == Stat.Cash && l.why == why).Sum(l => l.amount);

        [Test] public void The_hotel_calls_once_and_only_on_a_casino()
        {
            foreach (int tier in new[] { 2, 3 })
            {
                Casino();
                g.Venue.tier = tier;
                int came = 0;
                for (; g.Night <= 40; g.NextDay())
                {
                    events.Step();
                    if (events.Card != null) { came++; Assert.AreEqual("9.6", events.Card.what.Id); Answer("deal"); }
                    g.SkipNight();
                }
                Assert.AreEqual(tier == 3 ? 1 : 0, came, tier + ". mekân");
                Game.Close();
            }
        }

        [TestCase("deal", CityTuning.DealTourists)] [TestCase("shuttle", CityTuning.ShuttleTourists)]
        public void Hotel_guests_come_on_top_of_the_others(string way, float times)
        {
            Casino();
            var pull = Guests.PullOf(GuestType.Tourist);
            float share = NightNumbers.Share(NightNumbers.Of(GuestType.Tourist), 3), others = 1 - share;
            Assert.AreEqual(1, g.Value(pull));
            Assert.IsNull(events.Try("9.6"));
            int cash = g.Cash;
            Answer(way);
            Assert.AreEqual(cash, g.Cash, "gündüz para çıkmaz");
            Assert.AreEqual(times, g.Value(pull), .001f);
            float all = g.Value(Mod.Demand);
            Assert.AreEqual(others + share * times, all, .001f);
            Assert.AreEqual(others, all * others / (others + share * times), .001f, "öteki müşteriler azalmaz");
            g.SkipNight(); g.NextDay();
            Assert.AreEqual(times, g.Value(pull), .001f, "anlaşma ertesi gün de sürer");
        }

        [Test] public void The_shuttle_costs_a_base_and_a_fare_for_each_guest_it_brings()
        {
            Casino();
            events.Try("9.6");
            StringAssert.Contains(Lang.Money(CityTuning.Shuttle), events.Card.choices.Single(c => c.key == "shuttle").note);
            Answer("shuttle");
            for (int i = 0; i < 3; i++)
            {
                g.SkipNight();
                int tourists = g.Find<NightShift>().Sim.Guests.Count(x => x.kind == GuestType.Tourist);
                Assert.AreEqual(CityNights.ShuttleBill(tourists), Paid(g.Report, CityNights.HotelVan));
                Assert.AreEqual(0, Paid(g.Report, CityNights.HotelCut));
                g.NextDay();
            }
        }

        [Test] public void The_hotel_takes_its_share_only_from_what_tourists_left()
        {
            Casino();
            events.Try("9.6");
            Answer("deal");
            int paid = 0, free = 0;
            for (int i = 0; i < 30; i++)
            {
                g.SkipNight();
                int left = -Shift.Guests.Where(x => x.kind == GuestType.Tourist).Sum(x => x.Net);
                float cut = Paid(g.Report, CityNights.HotelCut);
                Assert.AreEqual(UnityEngine.Mathf.Max(0, left) * CityTuning.HotelShare / 2, cut, .51f, "gece " + g.Night);
                if (left > 5) paid++;
                if (left <= 0) free++;
                Assert.AreEqual(-cut, new ReportSheet(g.Report).costs.Single(c => c.name == ReportSheet.Deals).amount, .01f, "raporda Deals satırında");
                g.NextDay();
            }
            Assert.Greater(paid, 0);
            TestContext.WriteLine($"paylı {paid}, paysız {free} gece");
        }

        [Test] public void The_hotel_deal_is_saved_and_stays_with_the_casino()
        {
            Casino();
            events.Try("9.6");
            Answer("shuttle");
            var file = g.ToSave();
            var other = new CityNights();
            var loaded = Game.Open(new Events(new HotelEvent()), other);
            loaded.Load(file);
            Assert.AreEqual(CityNights.Shuttle, other.Data.hotel);
            Assert.IsFalse(loaded.Find<Events>().Find("9.6").CanHappen(), "kart bir daha gelmez");
            loaded.OpenMap();
            Assert.IsTrue(loaded.MoveIn(Make.Room(3), 0));
            Assert.AreEqual(1, other.HotelTourists);
        }
    }
}
