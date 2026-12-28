using System.Collections.Generic;
using System.Linq;
using System.Text;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Karaya çıkan tayfa (#915): birlikte girer, dağılıp az oynar, barda birer içki içer, 23:00'te birlikte çıkar.
    public class SailorCrewTests
    {
        static NightPlan Plan(int seed, int crew, bool bar = true, int tier = 1, int guests = 8)
        {
            var p = new NightPlan { seed = seed, guests = guests, crew = crew, tier = tier, trust = 50, bar = bar };
            p.tables.Add(new GameTable { id = 1, type = "hilo", edge = .05f, seats = 5 });
            p.tables.Add(new GameTable { id = 2, type = "barbut", edge = .083f, seats = 6 });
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

        [Test] public void The_crew_comes_together_and_leaves_together_at_eleven([Values(1, 2, 3)] int tier)
        {
            var came = new List<float>(); var left = new List<(float at, Leave why)>();
            var sim = Play(Plan(4, 7, tier: tier), s => { s.Arrived += g => { if (g.crew) came.Add(s.Time); }; s.Left += g => { if (g.crew) left.Add((s.Time, g.why)); }; });
            Assert.AreEqual(7, came.Count);
            Assert.Less(came.Max(), 7);
            var last = left.Where(l => l.why == Leave.Closing).ToList();
            Assert.GreaterOrEqual(last.Count, 5, "çoğu sona kadar kalır");
            Assert.IsTrue(last.All(l => l.at == last[0].at));
            Assert.AreEqual(23 * 60, Tuning.Opens + last[0].at / Tuning.NightLength * Tuning.MinutesOpen(tier), 2);
            Assert.IsTrue(sim.Guests.Where(g => g.crew).All(g => g.kind == GuestType.Gambler && g.nature != null && g.lineShare == 0));
        }

        [Test] public void They_spread_over_the_tables_and_nobody_sulks_for_a_seat()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var sim = Play(Plan(seed, 8), s => s.Seated += _ => { foreach (var t in s.Plan.tables) Assert.LessOrEqual(t.players.Count(g => g.crew), t.seats / 2); });
                Assert.IsFalse(sim.Guests.Any(g => g.crew && g.why == Leave.NoSeat));
                Assert.Greater(sim.Guests.Count(g => g.crew && g.hands > 0), 2);
            }
        }

        [Test] public void They_bet_half_of_what_a_gambler_bets()
        {
            float Share(bool crew) => Enumerable.Range(0, 60).SelectMany(s => Play(Plan(s, 8, guests: 12)).Guests)
                .Where(g => g.crew == crew && g.kind == GuestType.Gambler && g.hands > 0 && g.bet > 4).Average(g => g.bet / (float)g.budget);
            Assert.AreEqual(NightNumbers.CrewStake, Share(true) / Share(false), .12f);
        }

        [Test] public void One_round_is_paid_at_the_bar_and_only_there()
        {
            var when = new List<float>();
            Play(Plan(3, 6), s => s.Drank += (g, pay) => { if (g.crew) { when.Add(s.Time); Assert.Greater(pay, 0); } });
            Assert.That(when.Count, Is.InRange(5, 6));
            Assert.AreEqual(1, when.Distinct().Count());
            Play(Plan(3, 6, bar: false), s => s.Drank += (_, _) => Assert.Fail("bar kapalı"));
        }

        [Test] public void Without_a_crew_the_night_is_unchanged_and_nobody_else_changes_with_one()
        {
            string Who(NightPlan p) { var b = new StringBuilder(); Play(p, s => s.Arrived += g => { if (!g.crew) b.Append($"{g.no}:{g.kind}:{g.budget}:{s.Time} "); }); return b.ToString(); }
            Assert.AreEqual(Who(Plan(9, 0)), Who(Plan(9, 8)));
        }

        // ---------- gazete ----------
        World oldWorld; Crowd oldCrowd; Game g; Press press;
        [SetUp] public void Up() { (oldWorld, oldCrowd) = (World.I, Crowd.I); World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); (World.I, Crowd.I) = (oldWorld, oldCrowd); }

        void Open(int seed, bool real)
        {
            g = Make.Map(new GameSystem[] { new NightShift(), press = new Press() });
            g.Core.seed = seed;
            g.MoveIn(Make.Room(), 0);
            press.Data.tonight = new Press.Tip { key = "sailors", night = g.Night, real = real };
        }

        [Test] public void The_crew_comes_only_when_the_paper_is_right()
        {
            var sizes = new HashSet<int>();
            for (int seed = 0; seed < 40; seed++)
            {
                Open(seed, true);
                int crew = g.Find<NightShift>().Plan().crew;
                Assert.AreEqual(crew, g.Find<NightShift>().Plan().crew, "aynı gece aynı sayı");
                sizes.Add(crew);
            }
            CollectionAssert.AreEquivalent(new[] { 6, 7, 8 }, sizes);
            Open(1, false);
            Assert.AreEqual(0, g.Find<NightShift>().Plan().crew);
            Open(1, true);
            g.Core.night++;
            Assert.AreEqual(0, g.Find<NightShift>().Plan().crew, "yalnız o gece");
        }

        [Test] public void The_old_multipliers_are_gone()
        {
            Open(1, false);
            float drinks = g.Value(Mod.DrinkIncome), pull = g.Value(Guests.PullOf(GuestType.Gambler)), demand = g.Value(Mod.Demand);
            Open(1, true);
            Assert.AreEqual((drinks, pull, demand), (g.Value(Mod.DrinkIncome), g.Value(Guests.PullOf(GuestType.Gambler)), g.Value(Mod.Demand)));
        }

        // ---------- görünüş ----------
        [Test] public void Every_sailor_wears_the_same_uniform()
        {
            bool old = GameMode.OldMenu;
            GameMode.OldMenu = false;
            try
            {
                Assert.AreEqual("Sailor", GuestPanel.TitleOf(new Guest { crew = true, kind = GuestType.Gambler }));
                var look = Guests.Dress(new Guest { crew = true, kind = GuestType.Gambler });
                StringAssert.StartsWith("sailor_", PersonCast.Of(look));
                foreach (var who in PersonCast.Pool("sailor"))
                {
                    var navy = PersonFigure.Get(who);
                    Assert.IsNotNull(navy, who);
                    Assert.AreEqual(PersonFigure.Get(PersonCast.FileOf(who)).joints, navy.joints, who);
                }
                for (int i = 0; i < 40; i++) { Random.InitState(i); StringAssert.StartsWith("gambler_", PersonCast.Of(Look.For(GuestType.Gambler)).Replace("regular", "gambler_")); }
            }
            finally { GameMode.OldMenu = old; }
        }
    }
}
