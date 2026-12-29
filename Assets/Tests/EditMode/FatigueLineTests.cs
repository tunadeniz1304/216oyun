using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Yorgunluk ve kasa sırası (#850).
    public class FatigueLineTests
    {
        Game g;
        bool hold;
        [SetUp] public void Hold() { hold = Sim.Hold; Sim.Hold = false; }
        [TearDown] public void Close() { Game.Close(); Sim.Hold = hold; }

        void Open(int tier = 2, int tellers = 0)
        {
            g = Make.Map(Game.FindSystems().ToArray());
            g.MoveIn(Make.Room(tier), 0);
            g.RoomEmpty = () => false;
            g.Set(Stat.Cash, 50000, "test");
            var table = Catalog.Get("hilo").NewData(); table.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(table);
            g.Find<Staff>().Assign(g.Find<Staff>().ForceHire(Role.Dealer), table.id);
            for (int i = 0; i < tellers; i++)
            {
                if (i % 2 == 0) { var d = Catalog.Get("cashier").NewData(); d.len = 2.8f; d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); }
                g.Find<Staff>().ForceHire(Role.Cashier).skill = 3;
            }
            g.Find<Staff>().FillDesks();
        }

        [Test] public void Only_late_trouble_gets_more_likely()
        {
            Assert.AreEqual(.2f, Fatigue.Odds(.2f, Fatigue.From - 1));
            Assert.AreEqual(.2f * Fatigue.Times, Fatigue.Odds(.2f, Fatigue.From), .0001f);
            Open();
            var tiring = new[] { "1.1", "1.2", "1.4", "1.5", "2.3", "4.1" }.Where(id => g.Find<Events>().Find(id) is InstantEvent { Tiring: true });
            CollectionAssert.AreEqual(new[] { "1.2", "1.5" }, tiring);
        }

        [Test] public void The_staff_is_tired_only_late_at_night()
        {
            Open();
            Assert.IsFalse(Fatigue.On);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            Assert.IsFalse(Fatigue.On);
            while (g.Clock < Fatigue.From && g.Phase == Phase.Night) { g.Tick(.5f); while (g.Find<Events>().Card is { } card) { if (card.result == null && !card.stuck) g.Find<Events>().Pick(g.Find<Events>().TimeoutChoice.key); g.Find<Events>().Continue(); } }
            Assert.IsTrue(Fatigue.On);
            g.SkipNight();
            g.NextDay();
            Assert.IsFalse(Fatigue.On);
        }

        [Test] public void A_short_wait_pleases_and_a_long_one_does_not()
        {
            var line = new PayLine(new[] { 3 });
            Assert.AreEqual(0, line.Join(10));
            Assert.AreEqual(0, line.Join(10), "tek kişi bekletir, sevinci azalmaz");
            float last = 0;
            for (int i = 0; i < 30; i++) { float lost = line.Join(10); Assert.GreaterOrEqual(lost, last); last = lost; }
            Assert.AreEqual(1, last);
            Assert.AreEqual(0, line.Mood(last), "en uzun bekleyen bile keyif kaybetmez");
            Assert.AreEqual(PayLine.Quick, line.Mood(0));
            Assert.AreEqual(0, line.Join(200), "sıra erir");
        }

        [Test] public void More_or_better_cashiers_shorten_the_line()
        {
            float Lost(params int[] skills) { var l = new PayLine(skills); return Enumerable.Range(0, 60).Sum(i => l.Join(i)); }
            Assert.Greater(Lost(1), Lost(5));
            Assert.Greater(Lost(3), Lost(3, 3));
            Assert.AreEqual(0, Lost(3, 3, 3));
        }

        [Test] public void Without_cashiers_there_is_no_line()
        {
            var line = new PayLine(new List<int>());
            for (int i = 0; i < 50; i++) Assert.AreEqual(0, line.Join(1));
            Assert.AreEqual(0, line.Mood(0));
        }

        [Test] public void Only_working_desks_count()
        {
            Open(2, 2);
            Assert.AreEqual(new[] { 3, 3 }, g.Find<NightShift>().Plan().tellers.ToArray());
            foreach (var w in g.Find<Staff>().All.Where(w => w.Role == Role.Cashier)) w.table = 0;
            Assert.IsEmpty(g.Find<NightShift>().Plan().tellers);
        }

        [Test] public void The_long_line_is_heard_at_the_door_and_costs_no_reputation()
        {
            Open(2, 1);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            var sim = g.Find<NightShift>().Sim;
            foreach (var guest in sim.Bring(GuestType.Local, 30, gap: 0)) { guest.hands = 1; sim.SendAway(guest, Leave.Done); }
            float worst = sim.Guests.Min(x => x.mood), best = sim.Guests.Max(x => x.mood);
            Assert.AreEqual(PayLine.Quick, best - worst, .01f);
            Assert.IsTrue(GuestMind.Of(sim.Guests.First(x => x.lineShare > .9f), sim.Plan.FeltComfort).Exists(r => r.text == PayLine.Why));
            Assert.IsFalse(sim.Guests.Exists(x => GuestMind.Of(x, sim.Plan.FeltComfort).Exists(r => r.text == "Upset by a fight")));
            g.SkipNight();
            Assert.Greater(g.Report.heard.Find(h => h.text == "The cash desk line is too long").count, 5);
            Assert.IsFalse(g.Report.lines.Exists(l => l.why == PayLine.Why));
        }

        /// Dolu salonda ortalama keyif. Aynı tohumlar, böylece fark yalnız kasiyerden gelir.
        static float Mood(int tier, float comfort, params int[] skills)
        {
            string[] hall = tier == 2 ? new[] { "hilo", "barbut", "barbut", "roulette", "blackjack", "slot" }
                : new[] { "hilo", "barbut", "barbut", "roulette", "roulette", "blackjack", "blackjack", "slot", "slot", "poker" };
            float sum = 0;
            const int nights = 24;
            for (int s = 0; s < nights; s++)
            {
                // Kasiyerin konforu Staff.Effects ile aynı hesap
                var plan = new NightPlan { seed = 1000 + s * 7919, tier = tier, trust = 60, comfort = comfort + skills.Sum(x => StaffTuning.CashierComfort + StaffTuning.PerSkill * x), tellers = skills.ToList() };
                for (int i = 0; i < hall.Length; i++) plan.tables.Add(new GameTable { id = i + 1, type = hall[i], seats = 5, edge = .04f });
                plan.guests = NightNumbers.Capacity(plan.tables.Sum(t => t.seats));
                var sim = new NightSim(plan);
                while (sim.Time < Tuning.NightLength - .001f) sim.Run(.5f);
                sim.Close();
                sum += sim.Mood;
            }
            return sum / nights;
        }

        /// Kasiyer almak hiçbir salonda kasiyersizden kötü değil, konforu sınırda olanda da; ikincisi yine fark ettirir (#1129).
        [Test] public void Hiring_cashiers_never_makes_the_hall_worse([Values(2, 3)] int tier, [Values(20, 200)] int comfort)
        {
            float none = Mood(tier, comfort), low = Mood(tier, comfort, 1);
            Assert.Greater(low, none, "tek acemi");
            Assert.GreaterOrEqual(Mood(tier, comfort, 5), low, "yetenek");
            float two = Mood(tier, comfort, 3, 3);
            Assert.Greater(two, Mood(tier, comfort, 3) + .3f, "ikinci kasiyer");
            Assert.GreaterOrEqual(Mood(tier, comfort, 3, 3, 3, 3), two, "dört kasiyer");
        }
    }
}
