using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Müşterinin isteği, korkusu, alışkanlığı ve balinanın üç huyu (#834).
    public class GuestTraitsTests
    {
        World oldWorld; Crowd oldCrowd;
        [SetUp] public void Up() { (oldWorld, oldCrowd) = (World.I, Crowd.I); World.I = null; Crowd.I = null; rich = false; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; (World.I, Crowd.I) = (oldWorld, oldCrowd); }

        // ---------- müşteri ----------
        static GameTable Table(string type, int id = 1, int seats = 6, bool loud = false) => new() { id = id, type = type, edge = .03f, seats = seats, loud = loud };
        static NightPlan Plan(int seed = 1, int tier = 3, int guards = 0, params GameTable[] tables) =>
            new() { seed = seed, guests = 20, tier = tier, bar = true, guards = guards, tables = (tables.Length > 0 ? tables : new[] { Table("roulette"), Table("slot", 2, 1), Table("barbut", 3) }).ToList() };
        static List<Guest> Night(NightPlan p) { var s = new NightSim(p); for (float t = 0; t < 80; t += .25f) s.Run(.25f); s.Close(); return s.Guests; }
        static Guest With(string want, Fear fear, GameTable at = null) => new() { no = 1, kind = want == "poker" ? GuestType.Gambler : GuestType.Tourist, table = at, nature = new Nature { want = want, fear = fear, habit = Habit.Door } };

        [Test] public void Every_guest_has_a_want_a_fear_and_a_habit()
        {
            var all = Enumerable.Range(0, 20).SelectMany(s => Night(Plan(s))).ToList();
            Assert.IsTrue(all.All(g => HouseEdge.Of(g.nature.want) != null && g.nature.fear != Fear.None && g.nature.habit != Habit.None && g.nature.quirk == Quirk.None));
            Assert.AreEqual(3, all.Select(g => g.nature.fear).Distinct().Count());
            Assert.AreEqual(4, all.Select(g => g.nature.habit).Distinct().Count());
            foreach (var g in all) Assert.AreEqual(3, GuestPanel.Traits(g).Count());
        }

        [Test] public void The_same_night_brings_the_same_people()
        {
            string Diary() => string.Join(" ", Night(Plan(5)).Select(g => $"{g.nature.want}{g.nature.fear}{g.nature.habit}{g.Net}"));
            Assert.AreEqual(Diary(), Diary());
        }

        [Test] public void A_guest_wants_a_game_that_is_in_the_hall()
        {
            foreach (var g in Night(Plan(3, 1)).Where(g => g.kind == GuestType.Gambler)) Assert.AreEqual("barbut", g.nature.want, "poker yok, barbut var");
        }

        [Test] public void Without_a_bar_nobody_waits_for_tea()
        {
            for (int seed = 0; seed < 10; seed++) { var p = Plan(seed); p.bar = false; Assert.IsFalse(Night(p).Any(g => g.nature.habit == Habit.Tea)); }
        }

        /// Ne hileci ne polis isteğinden tanınır: ikisi de aynı oyunları ister.
        [Test] public void A_want_does_not_give_away_a_cheat_or_an_officer()
        {
            var tables = new[] { Table("roulette"), Table("blackjack", 2), Table("poker", 3), Table("slot", 4) };
            HashSet<string> Wants(GuestType k) => Enumerable.Range(0, 200).Select(i => GuestMind.Born(new Guest { no = i, kind = k }, Plan(9, 3, 0, tables)).want).ToHashSet();
            CollectionAssert.AreEquivalent(Wants(GuestType.Cheat), Wants(GuestType.Undercover));
        }

        [Test] public void Wants_pull_and_fears_push_only_a_little()
        {
            GameTable quiet = Table("roulette"), loud = Table("roulette", 2, 6, true);
            Assert.Less(GuestMind.Pull(With("blackjack", Fear.Noise), quiet), GuestMind.Pull(With("roulette", Fear.Noise), quiet), "turist ikisini de sever, bu gece birini istiyor");
            Assert.Less(GuestMind.Pull(With("poker", Fear.Noise), loud), 1);
            Assert.AreEqual(1, GuestMind.Pull(With("poker", Fear.Noise), quiet));
            for (int i = 0; i < 3; i++) quiet.players.Add(new Guest());
            Assert.Less(GuestMind.Pull(With("poker", Fear.Crowds), quiet), 1, "yarısı dolu masa kalabalıktır");
            Assert.AreEqual(1, GuestMind.Pull(new Guest { kind = GuestType.Tourist }, loud), "huyu olmayan müşteri eskisi gibidir");
        }

        [Test] public void Wants_and_fears_change_how_long_a_guest_stays()
        {
            var table = Table("roulette");
            float Stay(string want, Fear fear, int guards = 0) => GuestMind.Stay(With(want, fear, table), Plan(1, 3, guards));
            Assert.AreEqual(1, Stay("poker", Fear.Bouncers));
            Assert.AreEqual(NatureNumbers.WantStay, Stay("roulette", Fear.Bouncers), .001f);
            Assert.AreEqual(NatureNumbers.FearStay, Stay("poker", Fear.Bouncers, 1), .001f);
            Assert.That(Stay("roulette", Fear.Bouncers, 1), Is.InRange(.95f, 1.05f), "ikisi birbirini götürür");
        }

        /// Makinelerin hepsi gürültülüdür; masa yalnız müziğin yakınındaysa.
        [Test] public void Music_and_machines_are_loud()
        {
            var hall = Make.Room(3).hall;
            ItemData Put(string type, float x) { var d = Catalog.Get(type).NewData(); (d.id, d.x, d.z) = (hall.nextId++, x, 0); hall.items.Add(d); return d; }
            ItemData near = Put("roulette", 0), far = Put("roulette", -7), slot = Put("slot", -7);
            Assert.IsFalse(GuestMind.Loud(hall, near));
            Put("jukebox", 2);
            Assert.IsTrue(GuestMind.Loud(hall, near)); Assert.IsFalse(GuestMind.Loud(hall, far)); Assert.IsTrue(GuestMind.Loud(hall, slot));
        }

        /// Huylar gecenin ortalamasını bozmaz: toplam oynama süresi eskisinin yüzde beşi içinde kalır.
        [Test] public void Nights_stay_about_as_long([Values(1, 2, 3)] int tier, [Values(0, 2)] int guards)
        {
            float with = 0, plain = 0;
            for (int seed = 0; seed < 150; seed++) foreach (var g in Night(Plan(seed, tier, guards)))
                foreach (var (type, taken) in new[] { ("roulette", 0), ("roulette", 4), ("slot", 0), ("barbut", 2) })
                {
                    var t = Table(type, 1, type == "slot" ? 1 : 6, type == "slot");
                    for (int i = 0; i < taken; i++) t.players.Add(new Guest());
                    float pull = (g.Type.Likes(type) ? NightNumbers.LikedWeight : 1) * GuestMind.Pull(g, t);
                    g.table = t;
                    with += pull * GuestMind.Stay(g, Plan(seed, tier, guards)); plain += pull;
                }
            Debug.Log($"HUY mekân {tier}, {guards} fedai: kalma {with / plain:0.000}");
            Assert.That(with / plain, Is.InRange(.95f, 1.05f));
        }

        // ---------- balina ----------
        Game g; Whales whales; NightShift shift;
        NightSim Sim_ => shift.Sim;
        bool rich;
        void Open(int seed = 7, params GameTable[] tables)
        {
            Game.Close(); Sim.Hold = false;
            (shift, whales) = (new NightShift(), new Whales());
            g = Make.Map(shift, whales, new Probe { mods = m => m.Times(Mod.Demand, 0, "test") });
            g.Core.seed = seed;
            g.MoveIn(Make.Room(3), 0);
            g.Set(Stat.Cash, 9000000, "test"); g.Set(Stat.Trust, 20, "test"); // kendiliğinden gelmesin
            foreach (int id in new[] { 500, 501 }) { var d = Catalog.Get("roulette").NewData(); d.id = id; g.Venue.hall.items.Add(d); }
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            Sim_.Plan.tables.Clear();
            Sim_.Plan.tables.AddRange(tables);
            if (rich) Sim_.Seated += x => x.wallet = 100000000; // bahsi belli olduktan sonra: parası bitmesin
        }
        static GameTable Vip(string type, int id = 500) => new() { id = id, type = type, edge = .005f, seats = 6, vip = true };
        void Run(float seconds) { for (float t = 0; t < seconds && g.Phase == Phase.Night; t += .05f) g.Tick(.05f); }
        Quirk QuirkOf(int seed, float at, params GameTable[] tables) { Open(seed, tables); Run(at); return whales.Enter().nature.quirk; }

        [Test] public void Each_whale_has_one_of_three_habits()
        {
            var seen = Enumerable.Range(1, 40).Select(s => QuirkOf(s, 5, Vip("roulette"))).ToList();
            CollectionAssert.AreEquivalent(new[] { Quirk.Roulette, Quirk.Raises, Quirk.Early }, seen.Distinct());
            Assert.AreEqual(1, GuestPanel.Traits(whales.Here).Count(), "balinada tek satır");
        }

        [Test] public void Habits_fit_the_hall_and_the_hour()
        {
            for (int s = 1; s <= 25; s++)
            {
                Assert.AreNotEqual(Quirk.Roulette, QuirkOf(s, 5, Vip("blackjack")), "rulet yokken yalnız rulet oynayan gelmez");
                Assert.AreNotEqual(Quirk.Early, QuirkOf(s, 30, Vip("roulette")), "gece yarısına yakın gelen erken kalkmaz");
            }
        }

        [Test] public void A_roulette_whale_never_sits_at_blackjack()
        {
            for (int s = 1; s <= 15; s++)
            {
                Open(s, Vip("blackjack"), Vip("roulette", 501));
                Run(3);
                var who = whales.Enter(); who.nature.quirk = Quirk.Roulette;
                Sim_.Played += (x, t, _) => { if (x == who) Assert.AreEqual("roulette", t.type); };
                Run(25);
                Assert.Greater(who.hands, 0);
            }
        }

        /// Kendiliğinden gelen erken kalkıcı, oynayacak vakti olsun diye gecenin başında gelir.
        [Test] public void An_early_whale_comes_early()
        {
            int early = 0;
            for (int s = 1; s <= 80; s++)
            {
                Open(s, Vip("roulette"), Vip("roulette", 501));
                g.Set(Stat.Trust, 90, "test"); whales.NightStart();
                Run(45);
                if (Sim_.Guests.Find(x => x.kind == GuestType.Whale) is not { nature: { quirk: Quirk.Early } } who) continue;
                early++;
                Assert.Greater(who.hands, 0, $"tohum {s}");
                Assert.AreNotEqual(Leave.None, who.why);
            }
            Assert.Greater(early, 5);
        }

        [Test] public void Losses_raise_the_bet_and_a_win_resets_it()
        {
            rich = true;
            Open(7, Vip("roulette"));
            Run(3);
            var who = whales.Enter(); who.nature.quirk = Quirk.Raises;
            int first = 0, before = 0, up = 0, back = 0;
            Sim_.Seated += x => { if (x == who) before = first = x.bet; };
            Sim_.Played += (x, _, gain) =>
            {
                if (x != who) return;
                if (gain > 0) { Assert.GreaterOrEqual(x.bet, before); Assert.LessOrEqual(x.bet, first * WhaleNumbers.RaiseMost + 1); if (x.bet > before) up++; }
                else if (gain < 0) { Assert.AreEqual(first, x.bet); back++; }
                before = x.bet;
            };
            Run(40);
            Assert.Greater(up, 0); Assert.Greater(back, 0);
        }

        [Test] public void An_early_whale_is_gone_before_midnight()
        {
            rich = true;
            Open(7, Vip("roulette"));
            Run(3);
            var who = whales.Enter(); who.nature.quirk = Quirk.Early;
            int left = 0;
            Sim_.Left += x => { if (x == who) left = g.Minutes; };
            Run(60);
            Assert.AreEqual(Leave.Done, who.why);
            Assert.That(left, Is.InRange(22 * 60, 24 * 60 - 1));
        }

        /// Hiçbir huy balinayı öbürlerinden çok daha kârlı ya da pahalı yapmaz.
        [Test] public void Habits_do_not_change_what_a_whale_is_worth()
        {
            foreach (Quirk q in Enum.GetValues(typeof(Quirk)))
            {
                float take = 0, hands = 0, budget = 0, broke = 0, bets = 0; const int n = 400;
                for (int s = 1; s <= n; s++)
                {
                    var t = Vip("roulette"); t.edge = 1 / 37f;
                    Open(s, t);
                    Run(10);
                    var who = whales.Enter(); who.nature.quirk = q;
                    Run(60);
                    take -= who.Net; hands += who.hands; budget += who.budget; bets += t.bets; if (who.why == Leave.Broke) broke++;
                }
                Debug.Log($"HUY balina {q}: kasaya {take / budget:0.000} cep, {hands / n:0.0} el, bahis {bets / budget:0.00} cep, batan {broke / n:0.00}");
                Assert.That(take / budget, Is.InRange(-.1f, .4f), q.ToString());
            }
        }

        [Test] public void Texts_are_short_and_plain()
        {
            foreach (Quirk q in Enum.GetValues(typeof(Quirk))) Assert.LessOrEqual(Whales.Say(q).Length, 24);
            foreach (Habit h in Enum.GetValues(typeof(Habit))) Assert.LessOrEqual(GuestMind.Say(h).Length, 24);
        }
    }
}
