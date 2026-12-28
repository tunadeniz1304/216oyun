using System.Collections.Generic;
using System.Linq;
using System.Text;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Gece vardiyası (#916): son çeyrekte gelen küçük grup. Az oynar, bir içki içer, kapanışa kadar kalır.
    public class LateShiftTests
    {
        const GuestType Late = GuestType.NightShift;

        static NightPlan Plan(int seed, int late, bool tables = true)
        {
            var p = new NightPlan { seed = seed, guests = 14, late = late, tier = 2, trust = 50, bar = true };
            if (tables) for (int i = 1; i <= 4; i++) p.tables.Add(new GameTable { id = i, type = i % 2 == 0 ? "blackjack" : "roulette", edge = .03f, seats = 6 });
            return p;
        }
        static NightSim Play(NightPlan p, System.Action<NightSim> setup = null)
        {
            var s = new NightSim(p);
            setup?.Invoke(s);
            for (float t = 0; t < 80; t += .25f) s.Run(.25f);
            s.Close();
            return s;
        }

        [Test] public void They_come_in_the_last_quarter_and_stay_until_closing()
        {
            int played = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                var came = new List<float>(); int drinks = 0;
                var sim = Play(Plan(seed, 4), s => { s.Arrived += g => { if (g.kind == Late) came.Add(s.Time); }; s.Drank += (g, _) => { if (g.kind == Late) drinks++; }; });
                var group = sim.Guests.Where(g => g.kind == Late).ToList();
                Assert.AreEqual(4, came.Count);
                Assert.GreaterOrEqual(came.Min(), Tuning.NightLength * .75f - .01f);
                Assert.Less(came.Max() - came.Min(), 4);
                Assert.LessOrEqual(drinks, 4, "herkese en çok bir içki");
                Assert.IsTrue(group.All(g => g.why is Leave.Closing or Leave.Broke or Leave.NotPaid), "erken kalkmaz");
                Assert.IsTrue(group.All(g => g.nature != null && !g.vip));
                played += group.Count(g => g.hands > 0);
            }
            Assert.Greater(played, 40);
        }

        [Test] public void A_full_hall_does_not_upset_them()
        {
            var sim = Play(Plan(3, 4, tables: false));
            Assert.IsTrue(sim.Guests.Where(g => g.kind == Late).All(g => g.why == Leave.Closing));
        }

        [Test] public void They_bet_less_than_everyone_else()
        {
            var guests = Enumerable.Range(0, 40).SelectMany(s => Play(Plan(s, 4)).Guests).Where(g => g.hands > 0).ToList();
            float Mean(System.Func<Guest, bool> who) => (float)guests.Where(who).Average(g => g.bet);
            float late = Mean(g => g.kind == Late);
            foreach (var t in new[] { GuestType.Local, GuestType.Tourist, GuestType.Gambler }) Assert.Less(late, Mean(g => g.kind == t), t.ToString());
        }

        [Test] public void Everyone_before_them_is_unchanged()
        {
            string Who(NightPlan p) { var b = new StringBuilder(); Play(p, s => s.Arrived += g => { if (g.kind != Late) b.Append($"{g.no}:{g.kind}:{g.budget}:{s.Time} "); }); return b.ToString(); }
            Assert.AreEqual(Who(Plan(9, 0)), Who(Plan(9, 4)));
        }

        [Test] public void Only_the_second_and_third_venue_have_them()
        {
            var (oldWorld, oldCrowd) = (World.I, Crowd.I); World.I = null; Crowd.I = null;
            try
            {
                var sizes = new HashSet<int>();
                for (int tier = 1; tier <= 3; tier++)
                    for (int seed = 0; seed < 20; seed++)
                    {
                        var g = Make.Map(new GameSystem[] { new NightShift() });
                        g.Core.seed = seed;
                        g.MoveIn(Make.Room(tier), 0);
                        Assert.AreEqual(0, g.Find<NightShift>().Plan().late, "kimsenin gelmediği salona uğramazlar");
                        for (int i = 0; i < 3; i++) { var d = Catalog.Get("hilo").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); }
                        int late = g.Find<NightShift>().Plan().late;
                        if (tier == 1) Assert.AreEqual(0, late); else sizes.Add(late);
                    }
                CollectionAssert.AreEquivalent(new[] { 3, 4 }, sizes);
                foreach (var tier in new[] { 1, 2, 3 }) Assert.AreEqual(0, NightNumbers.Share(NightNumbers.Of(Late), tier), "karışımdan gelmez");
            }
            finally { Game.Close(); (World.I, Crowd.I) = (oldWorld, oldCrowd); }
        }

        [Test] public void The_card_says_night_shift_and_the_clothes_are_plain()
        {
            Assert.AreEqual("Night shift", GuestPanel.TitleOf(new Guest { kind = Late }));
            CollectionAssert.Contains(PersonCast.Pool("nightshift"), PersonCast.Of(Look.For(Late)));
        }

        [Test] public void The_test_menu_can_call_them_early()
        {
            var sim = new NightSim(Plan(5, 3));
            sim.Run(2); sim.Hurry(Late); sim.Run(3);
            Assert.AreEqual(3, sim.Inside.Count(g => g.kind == Late));
        }
    }
}
