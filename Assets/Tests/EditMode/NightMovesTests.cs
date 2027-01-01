using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Gece hamleleri, günlük afiş, tek sivil polis ve boş açılan mekân (#689).
    public class NightMovesTests
    {
        Game g; NightMoves moves; NightPoster poster; NightShift shift;
        string dir;

        [SetUp] public void Up() => Sim.Hold = false;
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            Saves.Dir = null;
            if (dir != null && Directory.Exists(dir)) Directory.Delete(dir, true);
            dir = null;
        }

        GameSystem[] Systems() => new GameSystem[] { shift = new NightShift(), moves = new NightMoves(), poster = new NightPoster() };

        void Start(int tier = 1, int night = 2, int tables = 2)
        {
            g = Make.Map(Systems());
            g.MoveIn(Make.Room(tier), 0);
            (g.Core.seed, g.Core.night) = (9, night);
            for (int i = 0; i < tables; i++)
            {
                var d = Catalog.Get("hilo").NewData();
                d.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(d);
            }
            g.Set(Stat.Cash, 5000, "test");
            g.Set(Stat.Heat, 40, "test");
        }

        void Run(float seconds) { for (int i = 0; i < Mathf.RoundToInt(seconds / .1f); i++) g.Tick(.1f); }

        // ---------- hamleler ----------
        // ---------- kısa cümle, sayılar ipucunda ----------
        [Test] public void Moves_write_a_short_sentence_and_keep_the_numbers_in_the_tip()
        {
            Assert.AreEqual("Happier guests, $186", NightMoves.ShortText(NightMove.Round, 186));
            Assert.AreEqual("Bigger bets, bigger risk", NightMoves.ShortText(NightMove.Raise, 0));
            Assert.AreEqual("Smaller bets, calmer police", NightMoves.ShortText(NightMove.Quiet, 0));
            Assert.AreEqual("Mood +12, stay +3 s", NightMoves.HoverText(NightMove.Round, 1));
            Assert.AreEqual("Bets +50% for 15 s, wins too. Heat +1", NightMoves.HoverText(NightMove.Raise, 1));
            Assert.AreEqual("Bets −40% for 15 s, then Heat −4", NightMoves.HoverText(NightMove.Quiet, 1));
            StringAssert.DoesNotContain("x1.5", NightMoves.HoverText(NightMove.Raise, 2));
            StringAssert.DoesNotContain("x0.6", NightMoves.HoverText(NightMove.Quiet, 0));
        }

        [Test] public void The_move_tip_takes_its_heat_from_the_venue()
        {
            Start(tier: 3);
            Assert.AreEqual("Bets +50% for 15 s, wins too. Heat +4", moves.HoverText(NightMove.Raise));
            Assert.AreEqual("Mood +12, stay +3 s", moves.HoverText(NightMove.Round));
            Assert.AreEqual("Bets −40% for 15 s, then Heat −4", moves.HoverText(NightMove.Quiet));
        }

        [Test] public void The_round_costs_per_guest_lifts_the_mood_and_works_once()
        {
            Start();
            Assert.IsNotNull(moves.WhyNot(NightMove.Round), "gündüz olmaz");
            g.OpenNight();
            Assert.AreEqual("No guests inside", moves.WhyNot(NightMove.Round));
            Run(20);
            var inside = shift.Sim.Inside.ToList();
            var before = inside.Select(x => x.mood).ToList();
            int cost = moves.Cost, cash = g.Cash;
            Assert.AreEqual(inside.Count * NightMoveNumbers.Round(1), cost);
            Assert.IsTrue(moves.Use(NightMove.Round));
            Assert.AreEqual(cash - cost, g.Cash);
            for (int i = 0; i < inside.Count; i++) Assert.AreEqual(Mathf.Min(100, before[i] + NightMoveNumbers.Mood), inside[i].mood, .001f);
            Assert.AreEqual("Used tonight", moves.WhyNot(NightMove.Round));
            Assert.IsFalse(moves.Use(NightMove.Round));
            Assert.AreEqual(cash - cost, g.Cash);
        }

        // ---------- iki adımlı onay (#1233) ----------
        [Test] public void The_first_click_only_asks_and_the_second_pays()
        {
            Start(); g.OpenNight(); Run(20);
            int cost = moves.Cost, cash = g.Cash;
            Assert.IsFalse(moves.Press(NightMove.Round, 100)); Assert.AreEqual(cash, g.Cash);
            Assert.IsTrue(moves.Sure(NightMove.Round, 104)); Assert.AreEqual("Sure? " + Lang.Money(cost), moves.SureText(NightMove.Round));
            Assert.IsTrue(moves.Press(NightMove.Round, 104)); Assert.AreEqual(cash - cost, g.Cash);
        }
        [Test] public void The_question_goes_away_after_five_seconds()
        {
            Start(); g.OpenNight(); Run(20);
            int cash = g.Cash;
            moves.Press(NightMove.Round, 100);
            Assert.IsFalse(moves.Sure(NightMove.Round, 105));
            Assert.IsFalse(moves.Press(NightMove.Round, 105)); Assert.AreEqual(cash, g.Cash);
        }
        [Test] public void One_question_at_a_time_and_quiet_hour_never_asks()
        {
            Start(); g.OpenNight(); Run(20);
            float heat = g.Get(Stat.Heat); int cash = g.Cash;
            moves.Press(NightMove.Round, 100);
            Assert.IsFalse(moves.Press(NightMove.Raise, 101)); Assert.AreEqual(heat, g.Get(Stat.Heat)); Assert.AreEqual("Sure? Heat +1", moves.SureText(NightMove.Raise));
            Assert.IsFalse(moves.Press(NightMove.Round, 102)); Assert.AreEqual(cash, g.Cash);
            Assert.IsTrue(moves.Press(NightMove.Quiet, 103));
        }

        [Test] public void The_round_needs_the_cash()
        {
            Start();
            g.OpenNight();
            Run(20);
            g.Set(Stat.Cash, moves.Cost - 1, "test");
            Assert.AreEqual("Not enough cash", moves.WhyNot(NightMove.Round));
        }

        [Test] public void The_first_night_has_no_moves()
        {
            Start(night: 1);
            g.OpenNight();
            Run(20);
            foreach (NightMove m in System.Enum.GetValues(typeof(NightMove))) Assert.AreEqual("Not on the first night", moves.WhyNot(m));
        }

        [Test] public void Only_one_limit_at_a_time_and_it_ends_after_fifteen_seconds()
        {
            Start();
            g.OpenNight();
            Run(10);
            Assert.IsTrue(moves.Use(NightMove.Raise));
            Assert.AreEqual(NightMoveNumbers.Raise, shift.Sim.BetMultiplier, .001f);
            Assert.IsFalse(moves.Use(NightMove.Quiet));
            Run(NightMoveNumbers.Seconds - 1);
            Assert.AreEqual(NightMoveNumbers.Raise, shift.Sim.BetMultiplier, .001f);
            Run(1.2f);
            Assert.AreEqual(1, shift.Sim.BetMultiplier, .001f);
            Assert.AreEqual("Used tonight", moves.WhyNot(NightMove.Raise));
            Assert.IsNull(moves.WhyNot(NightMove.Quiet));
        }

        /// Bedava değildir (#696): basınca ısı gelir, gece raporu nedenini yazar.
        [Test] public void Raising_the_limit_heats_at_once()
        {
            Start();
            g.OpenNight();
            Run(10);
            float heat = g.Get(Stat.Heat);
            Assert.IsTrue(moves.Use(NightMove.Raise));
            Assert.AreEqual(heat + NightMoveNumbers.RaiseHeatOf(1), g.Get(Stat.Heat), .001f);
            Assert.AreEqual(NightMoveNumbers.RaiseHeatOf(1), g.Core.today.lines.Where(l => l.stat == Stat.Heat && l.why == NightMoves.Raised).Sum(l => l.amount), .001f);
        }

        [Test] public void Quiet_hour_cools_the_heat_only_when_it_is_over()
        {
            Start();
            g.OpenNight();
            Run(30);
            float heat = g.Get(Stat.Heat);
            Assert.IsTrue(moves.Use(NightMove.Quiet));
            Run(NightMoveNumbers.Seconds - 1);
            Assert.AreEqual(heat, g.Get(Stat.Heat), .001f);
            for (int i = 0; i < 400 && g.Phase == Phase.Night; i++) g.Tick(.1f);
            Assert.AreEqual(heat + NightMoveNumbers.Heat, g.Get(Stat.Heat), .001f);
        }

        [Test] public void Quiet_hour_is_blocked_inside_the_last_15_seconds()
        {
            Start();
            g.OpenNight();
            Run(70);
            float heat = g.Get(Stat.Heat);
            Assert.AreEqual("Too late for full quiet hour", moves.WhyNot(NightMove.Quiet));
            Assert.IsFalse(moves.Use(NightMove.Quiet));
            Assert.AreEqual(1, shift.Sim.BetMultiplier, .001f);
            for (int i = 0; i < 400 && g.Phase == Phase.Night; i++) g.Tick(.1f);
            Assert.AreEqual(heat, g.Get(Stat.Heat), .001f);
        }

        [Test] public void The_moves_come_back_the_next_night()
        {
            Start();
            g.OpenNight();
            Run(10);
            moves.Use(NightMove.Raise);
            for (int i = 0; i < 2000 && g.Phase is Phase.Night or Phase.Closing; i++) g.Tick(.1f);
            g.NextDay();
            g.OpenNight();
            Assert.AreEqual(1, shift.Sim.BetMultiplier, .001f);
            Assert.IsNull(moves.WhyNot(NightMove.Raise));
        }

        /// Hamle ve afiş yokken gece eskisiyle aynı zarları atar.
        [Test] public void Without_moves_or_a_poster_the_night_is_the_same()
        {
            List<int> Takes(bool with)
            {
                g = Make.Map(with ? Systems() : new GameSystem[] { shift = new NightShift() });
                g.MoveIn(Make.Room(), 0);
                (g.Core.seed, g.Core.night) = (9, 2);
                var d = Catalog.Get("hilo").NewData();
                d.id = 1;
                g.Venue.hall.items.Add(d);
                g.Set(Stat.Cash, 5000, "test");
                var list = new List<int>();
                g.OpenNight();
                shift.Sim.Played += (_, _, gain) => list.Add(gain);
                for (int i = 0; i < 4000 && g.Phase is Phase.Night or Phase.Closing; i++) g.Tick(.05f);
                Game.Close();
                return list;
            }
            var plain = Takes(false);
            Assert.Greater(plain.Count, 5);
            CollectionAssert.AreEqual(plain, Takes(true));
        }

        // ---------- afiş ----------
        [Test] public void No_poster_on_the_first_night_and_none_by_default()
        {
            Start(night: 1);
            Assert.IsFalse(poster.Pick(Poster.High));
            Down();
            Start();
            Assert.AreEqual(Poster.None, poster.Data.tonight);
            float demand = g.Value(Mod.Demand);
            Assert.IsTrue(poster.Pick(Poster.High));
            Assert.AreEqual(demand * .85f, g.Value(Mod.Demand), .001f);
            Assert.AreEqual(1.1f, g.Value(NightPoster.Bets), .001f);
            Assert.AreEqual(1.15f, g.Value(Mod.HeatGain), .001f);
            Assert.IsTrue(poster.Pick(Poster.None));
            Assert.AreEqual(demand, g.Value(Mod.Demand), .001f);
        }

        void Night(Poster p) { Assert.IsTrue(poster.Pick(p)); g.SkipNight(); g.NextDay(); }

        [Test] public void The_same_poster_fades_and_another_one_brings_it_back()
        {
            Start();
            var bar = Catalog.Get("bar").NewData();
            bar.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(bar);
            Assert.AreEqual(1, poster.Strength(Poster.Two));
            Night(Poster.Two);
            Assert.AreEqual(Poster.None, poster.Data.tonight, "her sabah boş başlar");
            Assert.AreEqual(PosterNumbers.Quarter, poster.Strength(Poster.Two));
            Assert.AreEqual(1, poster.Strength(Poster.High));
            float comfort = g.Value(Mod.Comfort);
            Assert.IsTrue(poster.Pick(Poster.Two));
            Assert.AreEqual(comfort, g.Value(Mod.Comfort), .001f, "ikinci gecede kesirli konfor yok");
            Assert.AreEqual(.9f, g.Value(Mod.DrinkIncome), .001f);
            StringAssert.Contains("Drink income −10%", poster.Tags(Poster.Two));
            StringAssert.DoesNotContain("Comfort", poster.Tags(Poster.Two));
            g.SkipNight();
            g.NextDay();
            Assert.AreEqual(0, poster.Strength(Poster.Two));
            Assert.AreEqual("Needs a night off", poster.WhyNot(Poster.Two));
            Assert.IsFalse(poster.Pick(Poster.Two));
            Night(Poster.None);
            Assert.AreEqual(1, poster.Strength(Poster.Two));
            Assert.IsNull(poster.WhyNot(Poster.Two));
        }

        [TestCase(Poster.Neighbours)] [TestCase(Poster.High)] [TestCase(Poster.Two)]
        public void The_forecast_is_the_real_plan_and_changes_nothing(Poster p)
        {
            Start(tier: 2, tables: 12);
            if (p == Poster.Two)
            {
                var bar = Catalog.Get("bar").NewData();
                bar.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(bar);
            }
            int now = shift.Plan().Total;
            string text = poster.Forecast(p);
            Assert.AreEqual(Poster.None, poster.Data.tonight);
            Assert.AreEqual(now, shift.Plan().Total);
            Assert.IsTrue(poster.Pick(p));
            int then = shift.Plan().Total;
            Assert.AreNotEqual(now, then, "boş koltuk varken afiş müşteriyi değiştirir");
            Assert.AreEqual($"About {then} guests instead of {now}", text);
            g.OpenNight();
            Assert.AreEqual(then, shift.Sim.Plan.Total);
        }

        [Test] public void The_moves_multiply_the_poster()
        {
            Start();
            poster.Pick(Poster.High);
            g.OpenNight();
            Assert.AreEqual(1.1f, shift.Sim.BetMultiplier, .001f);
            moves.Use(NightMove.Raise);
            Assert.AreEqual(1.65f, shift.Sim.BetMultiplier, .001f);
            Run(NightMoveNumbers.Seconds + .2f);
            Assert.AreEqual(1.1f, shift.Sim.BetMultiplier, .001f);
        }

        [Test] public void The_poster_is_saved_and_a_new_venue_starts_clean()
        {
            Saves.Dir = dir = Path.Combine(Path.GetTempPath(), "HouseEdgePoster_" + System.Guid.NewGuid().ToString("N"));
            Start();
            Night(Poster.High);
            poster.Pick(Poster.High);
            string json = JsonUtility.ToJson(poster.Data);
            var back = JsonUtility.FromJson<NightPoster.Save>(json);
            Assert.AreEqual((Poster.High, Poster.High, 1), (back.tonight, back.last, back.streak));
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            Assert.AreEqual((Poster.None, Poster.None, 0), (poster.Data.tonight, poster.Data.last, poster.Data.streak));
        }

        // ---------- sivil polis ----------
        [TestCase(2)] [TestCase(3)] public void At_most_one_officer_comes_and_the_others_do_not_change(int tier)
        {
            int nights = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var plan = new NightPlan { seed = seed, tier = tier, guests = 80, trust = 50, comfort = 5, drinkTimes = 1, pull = NightNumbers.Types.ToDictionary(t => t.kind, t => t.kind == GuestType.Undercover ? 3f : 1f) };
                var sim = new NightSim(plan);
                sim.Run(Tuning.NightLength);
                int officers = sim.Guests.Count(x => x.kind == GuestType.Undercover);
                Assert.LessOrEqual(officers, 1, "tohum " + seed);
                nights += officers;
            }
            Assert.Greater(nights, 20);
        }

        [Test] public void Even_the_best_doorman_misses_some_officers()
        {
            Assert.AreEqual(.2f, HiddenNumbers.KnowChance(1), .001f);
            Assert.AreEqual(.7f, HiddenNumbers.KnowChance(5), .001f);
        }

        // ---------- açılış ----------
        [Test] public void The_opening_never_promises_a_queue_that_is_not_there()
        {
            StringAssert.Contains("some tables", Moments.OpeningLine(0, false));
            StringAssert.DoesNotContain("queue", Moments.OpeningLine(0, true));
            StringAssert.DoesNotContain("queue", Moments.OpeningLine(Moments.QueueSize - 1, true));
            StringAssert.Contains("queue", Moments.OpeningLine(Moments.QueueSize, true));
            for (int tier = 1; tier <= 3; tier++)
            {
                Assert.AreEqual(NewsTexts.QuietOpening(tier), NewsTexts.Opening(tier, 0));
                Assert.AreEqual(NewsTexts.Opening(tier), NewsTexts.Opening(tier, 500));
                Assert.IsNotNull(NewsTexts.Of(NewsTexts.QuietOpening(tier)));
                Assert.IsNotNull(NewsTexts.Of("opening-" + tier), "eski kayıttaki haber de basılır");
            }
        }

        [Test] public void Texts_are_english()
        {
            Start();
            foreach (Poster p in System.Enum.GetValues(typeof(Poster)))
            {
                Assert.IsFalse(LangCheck.IsTurkish(poster.Tags(p)), poster.Tags(p));
                Assert.IsFalse(LangCheck.IsTurkish(poster.Forecast(p)), poster.Forecast(p));
            }
            foreach (NightMove m in System.Enum.GetValues(typeof(NightMove)))
            {
                Assert.IsFalse(LangCheck.IsTurkish(NightMoves.ShortText(m, 186)), m.ToString());
                Assert.IsFalse(LangCheck.IsTurkish(NightMoves.HoverText(m, 2)), m.ToString());
            }
            foreach (int tier in new[] { 2, 3 })
                foreach (var id in EventCalendar.Story)
                    foreach (var line in EventTexts.Get(id).intros)
                    {
                        string there = EventTexts.At(tier, line);
                        Assert.IsFalse(LangCheck.IsTurkish(there), there);
                        StringAssert.DoesNotContain("This place was mine", there);
                        StringAssert.DoesNotContain("fell out of the wall", there);
                    }
        }

        [Test]
        public void Poster_forecast_with_baseline_matches_without_baseline()
        {
            var g = Make.Day(new NightPoster(), new NightShift(), new DrinkMenu(), new Service(), new Kitchen(), new Terrace(), new SlotFloor(), new StaffHelp(), new Rivals());
            var poster = g.Find<NightPoster>();
            var shift = g.Find<NightShift>();
            var baseline = shift.Plan();
            foreach (Poster p in System.Enum.GetValues(typeof(Poster)))
                Assert.AreEqual(poster.Forecast(p), poster.Forecast(p, baseline));
        }
    }
}
