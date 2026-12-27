using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class BigPotTests
    {
        [TearDown] public void Down() => Game.Close();

        static void Put(Game g, string type)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
        }

        static Game Hall(int slots = 1)
        {
            var g = Make.Day(new NightShift(), new BigPot(), new Press());
            for (int i = 0; i < slots; i++) Put(g, "slot");
            return g;
        }

        [TestCase(130, -30, 10)]
        [TestCase(30, -30, 0)]
        [TestCase(30, -130, 0)]
        public void Only_positive_net_slot_income_funds_the_pot(int first, int second, int expected)
        {
            var g = Hall(2);
            Put(g, "hilo");
            g.OpenNight();
            var tables = g.Find<NightShift>().Sim.Plan.tables;
            tables[0].take = first;
            tables[1].take = second;
            tables[2].take = 900;
            int before = g.Cash;
            g.CloseEarly();
            Assert.AreEqual(expected, g.Find<BigPot>().Data.amount);
            Assert.AreEqual(expected, before - g.Cash);
            var lines = g.Report.lines.Where(l => l.why == BigPot.Expense).ToList();
            Assert.AreEqual(expected > 0 ? 1 : 0, lines.Count);
            if (expected > 0)
            {
                Assert.AreEqual(-expected, lines.Single().amount);
                Assert.AreEqual(1, lines.Single().times);
            }
        }

        [Test] public void Winner_gets_the_reserve_without_charging_the_till_again()
        {
            var g = Hall();
            var pot = g.Find<BigPot>().Data;
            pot.amount = 4200;
            pot.tonight = true;
            g.OpenNight();
            var sim = g.Find<NightShift>().Sim;
            sim.Plan.tables[0].seats = 1;
            g.Tick(1);
            var winner = sim.Inside.First();
            sim.Keep(winner, Tuning.NightLength);
            int wallet = winner.wallet;
            g.Tick(PotNumbers.Earliest - 1 - NightSim.Step);
            Assert.IsTrue(pot.tonight);
            for (float time = PotNumbers.Earliest; pot.tonight && time <= PotNumbers.Latest; time += NightSim.Step)
            {
                int cash = g.Cash;
                g.Tick(NightSim.Step);
                Assert.AreEqual(cash, g.Cash);
            }
            Assert.AreEqual(wallet + 4200, winner.wallet);
            Assert.AreEqual(g.Night, pot.last);
            Assert.IsFalse(pot.tonight);
            Assert.AreEqual(0, pot.amount);
            Assert.AreEqual(0, pot.nights);
            Assert.That(pot.target, Is.InRange(12, 15));
            g.CloseEarly();
            Assert.IsFalse(g.Report.lines.Exists(l => l.why == BigPot.Expense));
        }

        [Test] public void A_late_arrival_wins_as_soon_as_the_slot_opens()
        {
            var g = Hall();
            var pot = g.Find<BigPot>().Data;
            pot.tonight = true;
            pot.amount = 4200;
            g.OpenNight();
            var sim = g.Find<NightShift>().Sim;
            sim.Plan.tables[0].seats = 0;
            g.Tick(PotNumbers.Latest);
            Assert.IsTrue(pot.tonight);
            sim.Plan.tables[0].seats = 1;
            sim.Bring(GuestType.Local, 1);
            g.Tick(NightSim.Step);
            Assert.IsFalse(pot.tonight);
            Assert.AreEqual(4200, sim.Plan.tables[0].players.Single().Net);
        }

        [Test] public void Full_pot_beats_the_paper_limit_and_other_headlines()
        {
            var g = Hall();
            var pot = g.Find<BigPot>().Data;
            var press = g.Find<Press>();
            Assert.That(pot.target, Is.InRange(12, 15));
            for (int i = 1; i <= pot.target; i++)
            {
                Assert.IsFalse(pot.tonight);
                g.OpenNight();
                g.Find<NightShift>().Sim.Plan.tables[0].take = 100;
                if (i == pot.target)
                {
                    for (int j = 0; j < PressNumbers.Most; j++) press.Data.printed.Add(g.Night - j);
                    press.Tell(NewsTexts.Opening(2));
                }
                g.CloseEarly();
                g.NextDay();
            }
            Assert.IsTrue(pot.tonight);
            Assert.AreEqual("Tonight it must fall.", press.Fresh?.head);
            StringAssert.Contains(Lang.Money(pot.amount), press.Fresh.text);
        }

        [Test] public void The_promise_brings_more_guests_and_skip_pays_once()
        {
            var g = Hall(8);
            var shift = g.Find<NightShift>();
            int ordinary = shift.Plan().guests;
            var pot = g.Find<BigPot>().Data;
            pot.amount = 4200;
            pot.tonight = true;
            Assert.AreEqual(1.25f, g.Value(Mod.Demand));
            Assert.Greater(shift.Plan().guests, ordinary);
            int before = g.Cash;
            g.SkipNight();
            Assert.AreEqual(g.Night, pot.last);
            Assert.IsFalse(pot.tonight);
            Assert.AreEqual(before + shift.Sim.Take - pot.amount, g.Cash);
            g.NextDay();
            Assert.AreEqual("The jackpot fell", g.Find<Press>().Fresh?.head);
        }

        [Test] public void An_empty_night_keeps_the_promise_even_after_selling_the_slot()
        {
            var g = Hall();
            var pot = g.Find<BigPot>().Data;
            pot.amount = 4200;
            pot.tonight = true;
            g.OpenNight();
            g.CloseEarly();
            g.NextDay();
            g.Venue.hall.items.Clear();
            g.SkipNight();
            g.NextDay();
            Assert.IsTrue(pot.tonight);
            Assert.AreEqual(4200, pot.amount);
            Assert.Less(g.Value(Mod.Demand), PotNumbers.Demand); // liman haberi de talebi oynatabilir
            Put(g, "slot");
            g.SkipNight();
            Assert.AreEqual(g.Night, pot.last);
        }

        [Test] public void No_slots_no_pot()
        {
            var g = Hall(0);
            Put(g, "hilo");
            Make.PlayNight(g);
            var pot = g.Find<BigPot>().Data;
            Assert.AreEqual(0, pot.amount);
            Assert.AreEqual(0, pot.nights);
            Assert.IsFalse(g.Report.lines.Exists(l => l.why == BigPot.Expense));
        }

        [Test] public void A_saved_promise_and_an_old_save_both_load()
        {
            var g = Hall();
            var pot = g.Find<BigPot>().Data;
            pot.amount = 4200;
            pot.nights = pot.target;
            pot.tonight = true;
            pot.last = 2;
            var save = g.ToSave();
            var loaded = Game.Open(new BigPot());
            loaded.Load(save);
            var copy = loaded.Find<BigPot>().Data;
            Assert.AreEqual(pot.amount, copy.amount);
            Assert.AreEqual(pot.nights, copy.nights);
            Assert.AreEqual(pot.target, copy.target);
            Assert.AreEqual(pot.last, copy.last);
            Assert.IsTrue(copy.tonight);

            var old = Make.Day(new NightShift()).ToSave();
            loaded = Game.Open(new BigPot());
            loaded.Load(old);
            copy = loaded.Find<BigPot>().Data;
            Assert.AreEqual(0, copy.amount);
            Assert.AreEqual(0, copy.nights);
            Assert.IsFalse(copy.tonight);
            Assert.That(copy.target, Is.InRange(12, 15));
        }

        [Test] public void Same_seed_same_night()
        {
            int Target(int seed)
            {
                var g = Game.Open(new BigPot());
                g.NewGame(seed);
                return g.Find<BigPot>().Data.target;
            }
            for (int seed = 1; seed <= 20; seed++) Assert.AreEqual(Target(seed), Target(seed));
        }
    }
}
