using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class NightSimTests
    {
        static GameTable Table(string type = "hilo", float edge = .05f, int seats = 4, int id = 1) => new() { id = id, type = type, edge = edge, seats = seats, skill = 3 };
        static NightPlan Plan(int seed = 1, int guests = 6, params GameTable[] tables) => new() { seed = seed, guests = guests, tier = 1, trust = 50, tables = (tables.Length > 0 ? tables : new[] { Table() }).ToList() };
        static NightSim Play(NightPlan p, float dt = .05f, Action<NightSim> setup = null) { var s = new NightSim(p); setup?.Invoke(s); for (float t = 0; t < 80; t += dt) s.Run(dt); s.Close(); return s; }
        static string Diary(NightPlan p, float dt = .05f) { var b = new StringBuilder(); var s = Play(p, dt, x => { x.Played += (g, t, gain) => b.Append($"{g.no}:{t.id}:{gain} "); x.Left += g => b.Append($"[{g.no} {g.why} {g.mood:0.0}] "); }); return b + s.Mood.ToString("0.000"); }

        [Test] public void The_same_seed_gives_the_same_night() { string a = Diary(Plan(5)); Assert.AreEqual(a, Diary(Plan(5))); Assert.AreNotEqual(a, Diary(Plan(6))); Assert.Greater(a.Length, 200); }
        [Test] public void Speed_and_frame_rate_do_not_change_the_result() { string a = Diary(Plan(5), .016f); Assert.AreEqual(a, Diary(Plan(5), .1f)); Assert.AreEqual(a, Diary(Plan(5), .31f)); }

        [Test] public void More_reputation_and_appeal_bring_more_guests()
        {
            int D(int tier, float rep, float appeal = 0, float times = 1, int seats = 99) => NightNumbers.Demand(tier, rep, appeal, times, seats);
            Assert.AreEqual(11, D(1, 50)); Assert.AreEqual(14, D(2, 50)); Assert.AreEqual(15, D(3, 50)); Assert.AreEqual(17, D(1, 100)); Assert.Less(D(1, 20), D(1, 50)); Assert.Greater(D(1, 50, 5), D(1, 50)); Assert.AreEqual(6, D(1, 50, 0, .5f));
            Assert.AreEqual(D(1, 50, 1000), D(1, 50, 5000)); Assert.AreEqual(0, D(1, 100, 10, 2, 0)); Assert.LessOrEqual(D(1, 100, 10, 2, 4), 6);
        }

        [Test] public void Nobody_plays_without_a_free_seat()
        {
            int most = 0; var s = Play(Plan(3, 14), .05f, x => x.Played += (_, t, _) => most = Math.Max(most, t.players.Count)); Assert.AreEqual(4, most); Assert.IsTrue(s.Guests.Any(g => g.why == Leave.NoSeat));
            foreach (var g in s.Guests.Where(g => g.why == Leave.NoSeat)) { Assert.AreEqual(0, g.hands); Assert.Less(g.mood, 50); }
        }
        [Test] public void An_empty_hall_has_a_quiet_night() { var p = Plan(1, 0); p.tables.Clear(); var s = Play(p); Assert.AreEqual(0, s.Guests.Count); Assert.AreEqual(0, s.Take); }
        [Test] public void Every_guest_gets_time_to_play() { for (int seed = 0; seed < 30; seed++) foreach (var g in Play(Plan(seed)).Guests) Assert.Greater(g.hands, 0, $"tohum {seed}, müşteri {g.no}"); }

        [Test] public void The_table_shows_exactly_what_the_hands_paid() { int sum = 0; var s = Play(Plan(4, 9, Table(), Table("barbut", .083f, 6, 2)), .05f, x => x.Played += (_, _, gain) => sum += gain); Assert.AreEqual(sum, s.Plan.tables.Sum(t => t.take)); Assert.AreEqual(sum, s.Guests.Sum(g => -g.Net)); Assert.AreEqual(sum, s.Take); }
        [Test] public void Nobody_bets_more_than_their_pocket() { for (int seed = 0; seed < 40; seed++) foreach (var g in Play(Plan(seed, 8, Table("barbut", .167f, 6))).Guests) Assert.GreaterOrEqual(g.wallet, 0); }

        static float MoodOf(GuestType k, float edge) { float sum = 0; int n = 0; for (int seed = 0; seed < 40; seed++) foreach (var g in Play(Plan(seed, 6, Table("barbut", edge, 6))).Guests) if (g.kind == k) { sum += g.mood; n++; } return sum / n; }
        [Test] public void Mood_falls_fast_above_the_tolerance_of_each_guest()
        {
            foreach (var k in new[] { GuestType.Local, GuestType.Tourist, GuestType.Gambler }) { float tol = NightNumbers.Of(k).tolerance / 100f, ok = MoodOf(k, tol), over = MoodOf(k, tol + .04f); Assert.Greater(ok, 60, k.ToString()); Assert.Less(over, ok - 7, k.ToString()); }
            Assert.Less(MoodOf(GuestType.Tourist, .10f), MoodOf(GuestType.Gambler, .10f) - 15);
        }
        [Test] public void Comfort_makes_guests_happier() { var a = Plan(2); var b = Plan(2); b.comfort = 20; Assert.Greater(Play(b).Mood, Play(a).Mood + 2); b = Plan(2); b.comfort = 9999; Assert.LessOrEqual(Play(b).Mood, 100); }

        [Test] public void The_first_venue_has_only_three_kinds_of_guests()
        {
            var seen = new HashSet<GuestType>(); for (int seed = 0; seed < 60; seed++) foreach (var g in Play(Plan(seed, 8)).Guests) seen.Add(g.kind); CollectionAssert.AreEquivalent(new[] { GuestType.Local, GuestType.Tourist, GuestType.Gambler }, seen);
        }
        [Test] public void Budgets_come_from_the_design() { void Is(GuestType k, int min, int max, float risk, float tol) { var t = NightNumbers.Of(k); Assert.AreEqual((min, max, risk, tol), (t.minBudget, t.maxBudget, t.risk, t.tolerance), k.ToString()); } Is(GuestType.Local, 50, 150, 1, 8); Is(GuestType.Tourist, 100, 300, 1.5f, 6); Is(GuestType.Gambler, 100, 400, 2, 12); Is(GuestType.Cheat, 200, 400, 1, 8); Is(GuestType.Undercover, 100, 200, .5f, 6); Is(GuestType.Whale, 2000, 6000, 1.5f, 5); }

        // ---------- kazananın turu (#931) ----------
        static NightPlan Rich(int seed, bool bar = true, string type = "roulette") => new() { seed = seed, guests = 20, tier = 3, trust = 60, bar = bar, tables = new List<GameTable> { Table(type, .027f, 8), Table("slot", .1f, 6, 2) } };

        [Test] public void Only_a_really_big_win_buys_a_round()
        {
            Assert.IsTrue(NightNumbers.BuysRound(1, 20, 200)); Assert.IsFalse(NightNumbers.BuysRound(1, 20, 199), "az para"); Assert.IsFalse(NightNumbers.BuysRound(1, 100, 700), "bahsin katı az");
            for (int tier = 2; tier <= 3; tier++) Assert.Greater(NightNumbers.RoundLeast(tier), NightNumbers.RoundLeast(tier - 1));
        }

        [Test] public void The_winner_pays_the_round_from_their_own_pocket_once_a_night()
        {
            int rounds = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                int paid = 0, times = 0, won = 0, drunk = 0; Guest by = null;
                var s = Play(Rich(seed), .25f, x =>
                {
                    x.Arrived += g => g.budget = g.wallet = 40000; // cebi dolu gece: tur görülsün
                    x.Drank += (_, pay) => drunk += pay;
                    x.Rounded += (g, pay) => { times++; (by, paid) = (g, pay); Assert.GreaterOrEqual(g.wallet, 0); };
                    x.Played += (g, _, gain) => { if (g == by && won == 0) won = -gain; };
                });
                Assert.LessOrEqual(times, 1); Assert.AreEqual(drunk + paid, s.Drinks); Assert.IsTrue(s.Guests.All(g => g.wallet >= 0));
                if (times == 0) { Assert.AreEqual(0, s.Toke); continue; }
                rounds++; Assert.AreSame(by, s.RoundBy); Assert.GreaterOrEqual(won, NightNumbers.RoundLeast(3)); Assert.LessOrEqual(paid, won * NightNumbers.RoundShare); Assert.LessOrEqual(s.Toke, won * NightNumbers.TokeShare);
            }
            Assert.Greater(rounds, 0);
        }

        [Test] public void Without_a_bar_there_is_no_round() { for (int seed = 0; seed < 40; seed++) { var s = Play(Rich(seed, false), .25f); Assert.IsNull(s.RoundBy); Assert.AreEqual(0, s.Drinks); } }

        // ---------- krupiyenin yeteneği (#433) ----------
        static (float take, float hands) Average(string type, int skill)
        {
            var game = HouseEdge.Of(type); float edge = game.machine ? (100 - game.start) / 100f : game.rules[game.start].edge; int take = 0, hands = 0; const int nights = 1500;
            for (int seed = 0; seed < nights; seed++) { var t = Table(type, edge, 5); t.skill = skill; Play(Plan(seed, 8, t), 1); take += t.take; hands += t.hands; }
            return ((float)take / nights, (float)hands / nights);
        }
        [Test] public void The_best_dealer_is_worth_the_wage([Values("hilo", "barbut", "blackjack", "roulette")] string type)
        {
            var low = Average(type, 1); var best = Average(type, StaffTuning.MaxLevel);
            Assert.Greater(best.hands, low.hands * 1.08f); Assert.Greater(best.take - low.take, StaffTuning.Wage(Role.Dealer, StaffTuning.MaxLevel) - StaffTuning.Wage(Role.Dealer, 1));
        }
        [TestCase(1, 1)] [TestCase(3, 1)] [TestCase(4, 1.08f)] [TestCase(5, 1.16f)] public void Only_a_good_dealer_is_faster(int skill, float speed) => Assert.AreEqual(speed, NightNumbers.Speed(skill), .001f);
        [Test] public void Machines_do_not_care_about_dealers([Values("slot", "fortune")] string type) => Assert.AreEqual(Average(type, 1), Average(type, 5));

        [Test] public void Drinks_are_sold_only_when_the_bar_works()
        {
            var dry = Play(Plan(8)); Assert.AreEqual(0, dry.Drinks); var p = Plan(8); p.bar = true; int sum = 0; var wet = Play(p, .05f, x => x.Drank += (_, pay) => sum += pay); Assert.Greater(wet.Drinks, 0); Assert.AreEqual(sum, wet.Drinks);
            var q = Plan(8); q.bar = true; q.drinkTimes = 1.5f; Assert.Greater(Play(q).Drinks, wet.Drinks);
        }

        [Test] public void A_closed_table_is_left_alone() { var a = Table(); var b = Table("barbut", .083f, 6, 2); b.open = false; Play(Plan(3, 5, a, b)); Assert.AreEqual(0, b.hands); Assert.Greater(a.hands, 0); }
        [Test] public void When_a_table_closes_its_players_look_for_another() { var a = Table(); var b = Table("barbut", .083f, 6, 2); var s = new NightSim(Plan(3, 5, a, b)); for (float t = 0; t < 25; t += .05f) s.Run(.05f); int hands = b.hands; Assert.Greater(b.players.Count, 0); b.open = false; for (float t = 0; t < 50; t += .05f) s.Run(.05f); s.Close(); Assert.AreEqual(hands, b.hands); Assert.AreEqual(0, b.players.Count); }
        [Test] public void A_guest_can_be_sent_away() { var s = new NightSim(Plan(3, 5)); for (float t = 0; t < 20; t += .05f) s.Run(.05f); var g = s.Inside[0]; s.SendAway(g); int hands = g.hands; Assert.AreEqual(Leave.SentAway, g.why); CollectionAssert.DoesNotContain(s.Inside, g); for (float t = 0; t < 55; t += .05f) s.Run(.05f); Assert.AreEqual(hands, g.hands); }

        [Test] public void A_cancelled_hand_leaves_no_trace_on_the_table()
        {
            var a = Table(); var b = Table(); var dice = new Random(3); for (int i = 0; i < 300; i++) a.Cancel(20, a.Hand(20, dice)); Assert.AreEqual((0, 0, 0), (a.take, a.bets, a.hands));
            var one = new Random(9); var two = new Random(9); for (int i = 0; i < 500; i++) Assert.AreEqual(b.Hand(20, two), a.Hand(20, one), "el " + i);
        }
        [Test] public void A_win_the_till_cannot_cover_stays_unpaid()
        {
            var p = Plan(4); int unpaid = 0; var s = Play(p, .05f, x => { x.Till = () => 0; x.Played += (_, _, gain) => Assert.GreaterOrEqual(gain, 0); x.NotPaid += (g, _) => { unpaid++; Assert.Less(g.mood, 30); }; }); Assert.Greater(unpaid, 0); Assert.AreEqual(unpaid, s.Unpaid);
        }
    }
}
