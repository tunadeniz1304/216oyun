using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Kartlar doğruyu söylüyor mu (#551): 2.1 başlığı, 2.6 ve 3.5'in süresi, 3.2 ve 3.3'te çalınan para, 6.1'deki iş.
    public class CardFactsTests
    {
        Game g; Events events; Staff staff; StaffTrouble trouble; Building building; NightShift shift;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        /// Masasında sadakatsiz bir krupiyesi olan salon.
        Worker Open(int tier = 2, int cash = 5000)
        {
            events = new Events(new TillEvent(), new PartnerEvent(), new PartsEvent(), new NoiseEvent(), new BreakdownEvent(), new HasanEvent(), new BrawlCard());
            (staff, trouble, building, shift) = (new Staff(), new StaffTrouble(), new Building(), new NightShift());
            g = Make.Map(staff, trouble, building, shift, new Wear(), new HasanMemory(), events);
            g.Core.seed = 1234;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, cash, "test");
            Put("roulette");
            staff.Fire(staff.All[0]);
            var w = staff.ForceHire(Role.Dealer);
            w.loyalty = 1;
            staff.Assign(w, g.Venue.hall.items[0].id);
            return w;
        }
        ItemData Put(string type, int variant = 0)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            d.variant = variant;
            g.Venue.hall.items.Add(d);
            return d;
        }
        void Night() { Make.StayAshore(g); Assert.IsTrue(g.OpenNight(), g.WhyClosed()); }
        void NextDay() { g.SkipNight(); g.NextDay(); }
        void Pass(int nights) { for (int i = 0; i < nights; i++) NextDay(); }
        Guest Seat(Worker w)
        {
            for (int i = 0; i < 700 && !At(w); i++) g.Tick(.1f);
            return shift.Sim.Inside.Find(x => x.table?.id == w.table);
            bool At(Worker d) => shift.Sim.Inside.Exists(x => x.table?.id == d.table);
        }
        Choice Option(string key) => events.Card.choices.Single(c => c.key == key);
        /// Açık kartın cümlesindeki tutar kasadan eksilenle aynı mı?
        void SaysTheLoss(int before)
        {
            Assert.Less(g.Cash, before);
            StringAssert.Contains(Lang.Money(before - g.Cash), events.Card.line);
        }

        // ---------- 3.3 ----------
        [Test] public void The_partner_needs_a_guest_at_the_table()
        {
            var w = Open();
            Pass(2);
            w.loyalty = 1;
            Assert.IsTrue(trouble.CanSteal(w));
            Assert.IsFalse(events.Find("3.3").CanHappen(), "gündüz, salon boş");
            Assert.IsNotNull(events.Try("3.3"), "F1'den de açılmaz");
            Night();
            Assert.IsFalse(events.Find("3.3").CanHappen(), "daha kimse oturmadı");
            Assert.IsNotNull(Seat(w));
            Assert.IsTrue(events.Find("3.3").CanHappen());
            w.loyalty = StaffEventTuning.ThiefLoyalty + 1;
            Assert.IsTrue(trouble.CanSteal(w));
            Assert.IsFalse(events.Find("3.3").CanHappen());
        }

        [Test] public void The_guest_who_is_sent_away_sat_at_that_table()
        {
            var w = Open();
            Night();
            Seat(w);
            var there = shift.Sim.Inside.Where(x => x.table?.id == w.table).ToList();
            Assert.IsNull(events.Try("3.3"));
            events.Pick("warn");
            Assert.AreEqual(1, there.Count(x => x.why == Leave.SentAway));
        }

        [Test] public void The_partner_card_says_how_much_is_gone()
        {
            for (int times = 0; times < 3; times++) // üç cümlenin üçü de
            {
                var w = Open();
                events.Data.seen.Add(new Events.Seen { id = "3.3", times = times, night = -20 });
                Night();
                Seat(w);
                int cash = g.Cash;
                Assert.IsNull(events.Try("3.3"));
                SaysTheLoss(cash);
            }
        }

        // ---------- 3.2 ----------
        [Test] public void The_till_card_says_how_much_is_gone()
        {
            for (int times = 0; times < 3; times++)
            {
                Open();
                events.Data.seen.Add(new Events.Seen { id = "3.2", times = times, night = -20 });
                int cash = g.Cash;
                Assert.IsNull(events.Try("3.2"));
                SaysTheLoss(cash);
                Assert.AreEqual(cash - g.Cash, Option("police").effects.Single(c => c.stat == Stat.Cash).amount);
            }
        }

        [Test] public void The_police_result_says_what_came_back()
        {
            Open();
            var camera = Put("camera");
            camera.host = -1; // arka duvarın ortası, masayı görür
            int cash = g.Cash;
            events.Try("3.2");
            int taken = cash - g.Cash;
            events.Pick("police");
            Assert.AreEqual(cash, g.Cash);
            StringAssert.Contains($"You get {Lang.Money(taken)} back", events.Card.result);
        }

        /// Hırsızlık başka bir kartın arkasında bekliyorsa para da bekler.
        [Test] public void The_money_leaves_only_when_the_card_is_on_the_screen()
        {
            var w = Open();
            for (int night = 0; night < 20; night++)
            {
                w.loyalty = 1;
                Night();
                Assert.IsNull(events.Try("1.3"));
                int cash = g.Cash;
                float lost = 0;
                for (int i = 0; i < 700 && trouble.Caught == null; i++) g.Tick(.1f);
                if (trouble.Caught != null)
                {
                    lost = Stolen();
                    Assert.AreEqual(0, lost, "kart daha açılmadı");
                    events.Pick("ban");
                    events.Continue();
                    Assert.AreEqual("3.2", events.Card.what.Id);
                    Assert.Greater(Stolen(), 0);
                    StringAssert.Contains(Lang.Money((int)Stolen()), events.Card.line);
                    return;
                }
                events.Pick("ban");
                events.Continue();
                NextDay();
            }
            Assert.Fail("20 gecede hırsızlık olmadı");
            float Stolen() => -g.Core.today.lines.Where(l => l.why == "Missing cash").Sum(l => l.amount);
        }

        [Test] public void Nothing_is_stolen_from_an_empty_till()
        {
            var w = Open(cash: 0);
            Assert.IsNotNull(events.Try("3.2"));
            Night();
            Seat(w);
            g.Set(Stat.Cash, 0, "test");
            Assert.IsNotNull(events.Try("3.3"));
            Assert.AreEqual(0, g.Cash);
        }

        // ---------- 3.5 ----------
        [TestCase("slot", true)] [TestCase("rocket", true)] [TestCase("mines", true)] [TestCase("videopoker", true)] [TestCase("fortune", true)]
        [TestCase("hilo", false)] [TestCase("blackjack", false)] [TestCase("wc", false)] [TestCase("chair", false)]
        public void Parts_are_for_machines(string type, bool comes)
        {
            Open();
            staff.ForceHire(Role.Technician);
            Assert.IsFalse(events.Find("3.5").CanHappen(), "salonda yalnız rulet var");
            Assert.IsNotNull(events.Try("3.5"));
            Put(type);
            Assert.AreEqual(comes, events.Find("3.5").CanHappen());
            Assert.AreEqual(comes, events.Try("3.5") == null);
            if (comes) StringAssert.Contains("50% fewer breakdowns for 7 nights", Option("give").note);
        }

        /// Kart gece de gündüz de açılsa yedi tam gece sürer.
        [TestCase(true)] [TestCase(false)]
        public void Parts_last_seven_whole_nights(bool night)
        {
            Open();
            Put("slot");
            staff.ForceHire(Role.Technician);
            if (night) Night();
            Assert.IsNull(events.Try("3.5"));
            events.Pick("give");
            events.Continue();
            Assert.AreEqual(7, WholeNights(night, () => trouble.HasParts));
        }

        // ---------- 2.6 ----------
        [TestCase(true)] [TestCase(false)]
        public void The_gift_lasts_seven_whole_nights(bool night)
        {
            Open();
            if (night) Night();
            Assert.IsNull(events.Try("2.6"));
            Assert.AreEqual("No complaints for 7 nights", Option("gift").note);
            events.Pick("gift");
            events.Continue();
            Assert.IsTrue(building.Calm, "hemen başlar");
            Assert.AreEqual(7, WholeNights(night, () => building.Calm));
        }

        /// Etki baştan sona kaç gece açık? Kartın açıldığı gece yarımdır, sayılmaz.
        int WholeNights(bool night, System.Func<bool> on)
        {
            if (night) NextDay();
            int n = 0;
            while (on() && n < 30) { n++; NextDay(); }
            return n;
        }

        // ---------- 2.1 ----------
        [TestCase("wc", 0)] [TestCase("wc", 1)] [TestCase("tv", 0)] [TestCase("slot", 0)]
        public void The_breakdown_title_fits_every_item(string type, int variant)
        {
            Open();
            Put(type, variant);
            Night();
            Assert.IsNull(events.Try("2.1"));
            int cash = g.Cash;
            events.Attend(events.Lives[0]);
            Assert.Less(g.Cash, cash);
            var line = g.Core.today.lines.Last(l => l.stat == Stat.Cash);
            Assert.AreEqual("Equipment breakdown", line.why);
            var page = new NightReport { night = 1 };
            page.lines.Add(line);
            Assert.AreEqual(line.amount, new ReportSheet(page).costs.Single(r => r.name == ReportSheet.Upkeep).amount, "tamir bakım satırında kalır");
        }

        // ---------- 6.1 ----------
        [Test] public void The_job_offer_says_the_role_and_the_wage()
        {
            Open(1);
            Assert.IsNull(events.Try("6.1"));
            string label = Option("job").note;
            events.Pick("job");
            var hasan = staff.All.Single(x => x.who == Worker.Hasan);
            Assert.AreEqual(Role.Waiter, hasan.Role);
            StringAssert.StartsWith($"Waiter, {Lang.Money(hasan.wage)} a night", label);
            Assert.AreEqual("$26", Lang.Money(hasan.wage));
        }
    }
}
