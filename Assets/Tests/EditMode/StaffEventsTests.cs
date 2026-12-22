using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Personel olayları: 3.2 kasadan çekme, 3.3 ortak krupiye, 3.4 hırpalayan fedai, 3.5 avans.
    public class StaffEventsTests
    {
        Game g; Events events; Staff staff; StaffTrouble trouble; Probe probe; Worker w;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        /// Masasında tek krupiyesi olan salon. Hediye çırak gönderilir.
        void Open(int loyalty = 1, int cash = 5000, int tier = 1)
        {
            events = new Events(new TillEvent(), new BrawlCard());
            staff = new Staff();
            trouble = new StaffTrouble();
            probe = new Probe();
            g = Make.Map(staff, events, trouble, probe);
            g.Core.seed = 1234;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, cash, "test");
            var table = Catalog.Get("roulette").NewData();
            table.id = 1;
            g.Venue.hall.items.Add(table);
            staff.Fire(staff.All[0]);
            w = staff.ForceHire(Role.Dealer);
            w.loyalty = loyalty;
            staff.Assign(w, 1);
        }

        /// Geceleri ekransız geçirir.
        void Pass(int nights)
        {
            for (int i = 0; i < nights; i++) { g.SkipNight(); g.NextDay(); }
        }

        /// Kart çıkana kadar geceleri oynar; kart açık, gece sürüyor olarak döner.
        void PlayUntilCard()
        {
            for (int night = 0; night < 20; night++)
            {
                Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                for (int i = 0; i < 700 && g.Phase == Phase.Night; i++)
                {
                    g.Tick(.1f);
                    if (events.Card != null) return;
                }
                while (g.Phase is Phase.Night or Phase.Closing) g.Tick(1);
                g.NextDay();
            }
            Assert.Fail("20 gecede hırsızlık olmadı");
        }

        // ---------- hırsızlık ----------
        [Test] public void A_disloyal_dealer_steals_within_a_few_nights()
        {
            Open();
            int cash = g.Cash;
            Pass(10);
            Assert.Less(g.Cash, cash);
        }

        [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void A_loyal_dealer_never_steals(int loyalty)
        {
            Open(loyalty);
            int cash = g.Cash;
            Pass(40);
            Assert.AreEqual(cash, g.Cash);
        }

        [Test] public void Nobody_steals_in_the_first_two_nights()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                Open();
                g.Core.seed = seed;
                int cash = g.Cash;
                Pass(2);
                Assert.AreEqual(cash, g.Cash, "tohum " + seed);
            }
        }

        [Test] public void A_dealer_without_a_table_cannot_steal()
        {
            Open();
            staff.Assign(w, 0);
            int cash = g.Cash;
            g.Venue.hall.items.Add(new ItemData { id = 2, type = "slot" }); // gece açılabilsin
            Pass(20);
            Assert.AreEqual(cash, g.Cash);
        }

        [Test] public void The_money_is_really_gone_and_in_the_report()
        {
            Open();
            for (int i = 0; i < 20; i++)
            {
                int cash = g.Cash;
                g.SkipNight();
                if (g.Cash < cash)
                {
                    int got = cash - g.Cash;
                    Assert.That(got, Is.InRange(w.wage / 2, w.wage));
                    Assert.AreEqual("Missing cash", g.Report.lines.Single(l => l.stat == Stat.Cash).why);
                    Assert.AreEqual(-got, g.Report.Total(Stat.Cash));
                    return;
                }
                g.NextDay();
            }
            Assert.Fail("20 gecede hırsızlık olmadı");
        }

        [TestCase(0)] [TestCase(-200)]
        public void An_empty_till_is_not_robbed(int cash)
        {
            Open(cash: cash);
            Pass(15);
            Assert.AreEqual(cash, g.Cash);
        }

        // ---------- 3.2 ----------
        [Test] public void The_theft_opens_the_card_with_the_thief()
        {
            Open();
            int cash = g.Cash;
            PlayUntilCard();
            Assert.AreEqual("3.2", events.Card.what.Id);
            StringAssert.Contains(w.name, events.Card.line);
            int after = g.Cash;
            Assert.Less(after, cash);
            events.Pick("ignore");
            Assert.AreEqual(after, g.Cash, "para bir kere eksilir");
        }

        [Test] public void The_card_waits_three_nights()
        {
            Open();
            PlayUntilCard();
            int first = g.Night;
            events.Pick("raise");
            w.loyalty = 1;
            events.Continue();
            while (g.Phase is Phase.Night or Phase.Closing) g.Tick(1);
            g.NextDay();
            PlayUntilCard();
            Assert.GreaterOrEqual(g.Night - first, 3);
        }

        [Test] public void A_thief_fired_while_the_card_waits_costs_nothing_more()
        {
            Open();
            for (int night = 0; night < 20; night++)
            {
                g.OpenNight();
                events.Open("1.3"); // önde başka bir kart dursun, 3.2 sıraya girsin
                int cash = g.Cash;
                for (int i = 0; i < 700 && g.Cash == cash; i++) g.Tick(.1f);
                if (g.Cash < cash)
                {
                    staff.Fire(w);
                    cash = g.Cash;
                    events.Pick("ban");
                    events.Continue();
                    Assert.IsNull(events.Card);
                    Assert.AreEqual(cash, g.Cash);
                    return;
                }
                while (g.Phase is Phase.Night or Phase.Closing) g.Tick(1);
                g.NextDay();
            }
            Assert.Fail("20 gecede hırsızlık olmadı");
        }

        [Test] public void F1_card_also_takes_the_money()
        {
            Open();
            int cash = g.Cash;
            Assert.IsNull(events.Try("3.2"));
            Assert.Less(g.Cash, cash);
            StringAssert.Contains(w.name, events.Card.line);
        }

        [TestCase("fire")] [TestCase("raise")] [TestCase("ignore")]
        public void Each_answer_does_its_job(string key)
        {
            Open(loyalty: 2);
            events.Try("3.2");
            int wage = w.wage, cash = g.Cash;
            events.Pick(key);
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(key != "fire", staff.All.Contains(w));
            Assert.AreEqual(wage + (key == "raise" ? RaiseEvent.RaiseOf(wage) : 0), w.wage);
            Assert.AreEqual(key == "raise" ? 4 : key == "ignore" ? 1 : 2, w.loyalty);
        }

        [Test] public void Police_needs_a_camera()
        {
            Open();
            int cash = g.Cash;
            events.Try("3.2");
            var police = events.Card.choices.Single(c => c.key == "police");
            Assert.AreEqual("You need a camera to prove it.", police.why);
            events.Pick("ignore");
            events.Continue();

            probe.mods = m => m.Add(StaffTrouble.Camera, 1, "Camera");
            w.loyalty = 1;
            cash = g.Cash;
            events.Try("3.2");
            events.Pick("police");
            Assert.AreEqual(cash, g.Cash, "çalınan geri gelir");
            Assert.IsFalse(staff.All.Contains(w));
        }

        [Test] public void Firing_the_only_dealer_does_not_lock_the_next_night()
        {
            Open();
            events.Try("3.2");
            events.Pick("fire");
            events.Continue();
            g.Set(Stat.Cash, -100, "test");
            Assert.IsNotNull(g.WhyClosed());
            var next = staff.Hire(Role.Dealer, 0);
            staff.Assign(next, 1);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
        }
    }
}
