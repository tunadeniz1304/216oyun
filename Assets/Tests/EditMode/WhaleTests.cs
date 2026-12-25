using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Balina (#339): ne zaman gelir, nereye oturur, kazanınca ve kaybedince ne olur.
    public class WhaleTests
    {
        const int Table = 500;
        Game g; Events events; NightShift shift; Whales whales; Goals goals; Debt debt; SpecialGuests special;
        World oldWorld; Crowd oldCrowd;

        [SetUp] public void Up()
        {
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            World.I = null; Crowd.I = null;
        }

        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        class Vip : VipDoorEvent { public override float Chance => 0; public float Usual => base.Chance; }
        class Lucky : JackpotEvent { public override float Chance => 0; }

        NightSim Night => shift.Sim;
        float Trust => g.Get(Stat.Trust);
        float Reputation => g.Get(Stat.Reputation);
        static GuestRow Row => NightNumbers.Of(GuestType.Whale);

        /// Başka müşterisi olmayan bir gece; tek masası VIP odada.
        void Open(int tier = 3, int seed = 7, float trust = 60, int cash = 60000, float edge = .027f, bool night = true)
        {
            Game.Close(); Sim.Hold = false;
            events = new Events(new Vip(), new Lucky(), new EmptySafeEvent(), new StarEvent());
            (shift, whales, goals, debt, special) = (new NightShift(), new Whales(), new Goals(), new Debt(), new SpecialGuests());
            g = Make.Map(shift, whales, goals, debt, special, events, new Press(), new Probe { mods = m => m.Times(Mod.Demand, 0, "test") });
            g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, cash, "test");
            g.Set(Stat.Trust, trust, "test");
            g.Set(Stat.Reputation, 50, "test");
            var d = Catalog.Get("roulette").NewData();
            d.id = Table;
            g.Venue.hall.items.Add(d);
            if (!night) return;
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            Night.Plan.tables.Clear();
            Add(edge);
        }

        GameTable Add(float edge, bool vip = true, string type = "roulette", int id = Table)
        {
            var t = new GameTable { id = id, type = type, edge = edge, seats = 6, vip = vip };
            Night.Plan.tables.Add(t);
            return t;
        }

        void Run(float seconds) { for (float t = 0; t < seconds && g.Phase == Phase.Night; t += .05f) g.Tick(.05f); }
        bool Until(Func<bool> done, float seconds = 70)
        {
            for (float t = 0; t < seconds && !done(); t += .05f) g.Tick(.05f);
            return done();
        }
        void Answer(string key) { events.Pick(key); events.Continue(); }
        int Lines(string why, Stat stat = Stat.Cash) => (int)g.Core.today.lines.Where(l => l.stat == stat && l.why == why).Sum(l => l.amount);

        // ---------- ne zaman gelir ----------
        [Test] public void Only_the_casino_draws_a_whale([Values(1, 2, 3)] int tier)
        {
            Open(tier, night: false);
            Assert.AreEqual(tier == 3, whales.Chance > 0);
        }

        [TestCase(0)] [TestCase(20)] [TestCase(33.9f)]
        public void Low_trust_keeps_whales_away(float trust)
        {
            Open(trust: trust, night: false);
            Assert.AreEqual(TrustLevel.Low, g.Trust);
            Assert.AreEqual(0, whales.Chance);
        }

        [Test] public void More_trust_brings_more_whales()
        {
            float last = 0;
            foreach (float trust in new[] { 34f, 50, 67, 100 })
            {
                Open(trust: trust, night: false);
                Assert.Greater(whales.Chance, last, $"güven {trust}");
                last = whales.Chance;
            }
            Assert.Less(last, 1, "her gece gelmez");
        }

        /// Kendiliğinden gelen balinalar: kaç gecede bir, gecenin kaçıncı saniyesinde.
        List<float> Arrivals(float trust, float edge, int nights = 60)
        {
            var at = new List<float>();
            for (int seed = 1; seed <= nights; seed++)
            {
                Open(seed: seed, trust: trust, edge: edge);
                Night.Arrived += _ => at.Add(Night.Time);
                Run(80);
            }
            return at;
        }

        [Test] public void A_whale_comes_on_some_nights_and_never_twice()
        {
            var at = Arrivals(60, .027f);
            Assert.That(at.Count, Is.InRange(12, 45));
            Assert.That(at, Is.All.InRange(WhaleNumbers.From, WhaleNumbers.Until + 1));
        }

        [Test] public void No_whale_comes_to_a_greedy_table() => CollectionAssert.IsEmpty(Arrivals(100, .053f, 20));

        [Test] public void A_table_in_the_main_hall_is_not_enough()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                Open(seed: seed, trust: 100);
                Night.Plan.tables[0].vip = false;
                Run(80);
                CollectionAssert.IsEmpty(Night.Guests);
            }
        }

        [Test] public void The_same_night_gives_the_same_answer()
        {
            List<int> Who()
            {
                var list = new List<int>();
                for (int seed = 1; seed <= 12; seed++) { Open(seed: seed); Run(80); list.Add(Night.Guests.Sum(x => x.budget)); }
                return list;
            }
            CollectionAssert.AreEqual(Who(), Who());
        }

        // ---------- cebi ve masası ----------
        [Test] public void He_is_the_richest_guest_in_the_house()
        {
            float pocket = NightNumbers.Pocket(3, 60) * WhaleNumbers.Pocket * Row.risk, vip = NightNumbers.Of(GuestType.Gambler).maxBudget * NightNumbers.Of(GuestType.Gambler).risk * NightNumbers.Pocket(3, 60) * NightNumbers.VipPocket;
            float sum = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                Open(seed: seed);
                var who = whales.Enter();
                Assert.AreEqual((GuestType.Whale, true), (who.kind, who.vip));
                Assert.That(who.budget, Is.InRange(Row.minBudget * pocket - 1, Row.maxBudget * pocket + 1));
                sum += who.budget;
            }
            Assert.Greater(sum / 40, vip, "ortalama balina, en zengin VIP'den zengin");
        }

        [Test] public void He_plays_only_at_a_fair_vip_table()
        {
            for (int seed = 1; seed <= 15; seed++)
            {
                Open(seed: seed, edge: .053f);
                Add(.005f, false, "blackjack", 501);
                var fair = Add(0, true, "hilo", 502); // "Ties: house wins" %7 hissedilir, balina ona oturmaz (#641)
                foreach (var t in new[] { "blackjack", "hilo" }) { var d = Catalog.Get(t).NewData(); d.id = t == "hilo" ? 502 : 501; g.Venue.hall.items.Add(d); }
                var who = whales.Enter();
                Run(1);
                Assert.AreSame(fair, who.table);
            }
        }

        [Test] public void When_his_table_closes_he_does_not_move_to_the_main_hall()
        {
            Open();
            Add(.005f, false, "blackjack", 501);
            var who = whales.Enter();
            Run(1);
            Night.Plan.tables[0].open = false;
            g.Venue.hall.items.RemoveAll(d => d.id == Table);
            Run(NightNumbers.Patience + 3);
            Assert.IsNull(who.table);
            Assert.AreEqual(Leave.NoSeat, who.why);
            Assert.AreEqual(50, Reputation, "oynamadan gitti");
        }

        [Test] public void There_is_one_whale_at_a_time()
        {
            Open();
            Assert.IsNotNull(whales.Enter());
            Assert.IsNull(whales.Enter());
            Assert.AreEqual(1, Night.Inside.Count);
        }

        // ---------- ilk balina hedefi ----------
        [Test] public void The_first_hand_finishes_the_goal_and_brings_more_vips()
        {
            Open();
            var door = (Vip)events.Find("6.2");
            float before = door.Usual, star = ((CardEvent)events.Find("6.5")).Weight;
            var who = whales.Enter();
            Assert.IsFalse(Goals.Has(Goals.FirstWhale), "kapıdan girmek yetmez");
            Assert.IsTrue(Until(() => who.hands > 0));
            Assert.IsTrue(Goals.Has(Goals.FirstWhale));
            float same = Reputation / 50; // 6.2'nin ihtimali itibarla da değişir
            Assert.AreEqual(before * SpecialTuning.AfterWhale * same, door.Usual, .01f);
            Assert.Greater(((CardEvent)events.Find("6.5")).Weight, star);
        }

        // ---------- giderken ----------
        [TestCase(80, Leave.Done, 5)] [TestCase(60, Leave.Closing, 5)] [TestCase(59, Leave.Done, 0)]
        [TestCase(80, Leave.Broke, 0)] [TestCase(80, Leave.SentAway, 0)] [TestCase(5, Leave.NotPaid, 0)]
        public void A_pleased_whale_adds_reputation(float mood, Leave why, int gain)
        {
            Open();
            var who = whales.Enter();
            Assert.IsTrue(Until(() => who.hands > 0));
            who.mood = mood;
            Night.SendAway(who, why);
            Assert.AreEqual(gain, Lines(Whales.Pleased, Stat.Reputation));
            Assert.AreEqual(50 + gain, Reputation, .01f);
        }

        [Test] public void Whales_win_and_lose_and_the_report_says_which()
        {
            int won = 0, lost = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                Open(seed: seed, cash: 500000);
                var who = whales.Enter();
                Assert.IsTrue(Until(() => who.why != Leave.None));
                Assert.AreEqual(500000 - who.Net, g.Cash, "kasadan çıkan ona gider");
                Assert.AreEqual(-who.Net, Lines("Roulette"));
                var report = g.Core.today;
                if (who.Net > 0)
                {
                    won++;
                    CollectionAssert.Contains(report.notes, $"The whale walked out with {Lang.Money(who.Net)} of your money.");
                    CollectionAssert.IsEmpty(report.good);
                }
                else if (who.Net < 0)
                {
                    lost++;
                    CollectionAssert.Contains(report.good, $"The whale left {Lang.Money(-who.Net)} at your tables.");
                    CollectionAssert.IsEmpty(report.notes);
                }
            }
            Assert.Greater(won, 5);
            Assert.Greater(lost, 5);
        }

        [Test] public void A_whale_still_playing_at_closing_time_is_counted_once()
        {
            Open(trust: 0); // kendiliğinden gelmesin
            Run(60);
            var who = whales.Enter();
            Run(20);
            Assert.AreEqual(Phase.Report, g.Phase);
            Assert.AreNotEqual(Leave.None, who.why);
            Assert.AreEqual(who.Net == 0 ? 0 : 1, g.Report.good.Count(t => t.Contains("whale")) + g.Report.notes.Count(t => t.Contains("whale")));
            Assert.IsNull(whales.Here);
        }

        // ---------- kasa yetmiyor ----------
        /// Kasada bir bahislik para bile yokken ilk kazancında kart açılır. Hiç kazanamadan parası biten balinada kart olmaz: sıradaki geceye bakılır.
        Guest CannotPay(int seed = 7, bool empty = true)
        {
            Guest who;
            int last = seed + 20;
            do
            {
                Open(seed: seed);
                who = whales.Enter();
                Run(1);
                void Empty() => g.Set(Stat.Cash, empty ? 0 : who.bet - 1, "test");
                Empty();
                Night.Played += (_, _, _) => Empty();
            }
            while (!Until(() => events.Card != null) && ++seed < last);
            Assert.IsNotNull(events.Card, "kart açılmadı");
            Assert.AreEqual("6.4", events.Card.what.Id);
            Assert.AreEqual(Leave.None, who.why, "cevabı bekliyor");
            return who;
        }

        [Test] public void The_card_asks_for_what_the_whale_won()
        {
            var who = CannotPay();
            int bet = Mathf.Min(who.bet, who.wallet), owed = events.Card.what is EmptySafeEvent e ? e.Owed : 0;
            Assert.AreEqual(0, owed % bet);
            Assert.That(owed / bet, Is.InRange(1, 8));
            StringAssert.Contains(Lang.Money(owed), events.Card.line);
            StringAssert.Contains("whale", events.Card.line);
            StringAssert.Contains("dealer", events.Card.choices.Find(c => c.key == "broken").label);
            Assert.AreEqual(0, Night.Unpaid, "daha belli değil");
        }

        [Test] public void Borrowing_pays_him_and_he_leaves_happy()
        {
            var who = CannotPay();
            int owed = ((EmptySafeEvent)events.Card.what).Owed, wallet = who.wallet, hands = who.hands;
            float trust = Trust;
            Answer("borrow");
            Assert.AreEqual(0, g.Cash, "gelen de giden de aynı para");
            Assert.AreEqual(owed, debt.Of(Lender.Shark).principal);
            Assert.AreEqual(wallet + owed, who.wallet);
            Assert.AreEqual(-owed, Lines("Whale"));
            Assert.AreEqual(0, Lines("Jackpot"));
            Assert.Greater(Trust, trust);
            Assert.IsTrue(Until(() => who.why != Leave.None, SpecialTuning.WinnerStay + 2));
            Assert.IsTrue(Goals.Has(Goals.FirstWhale));
            Assert.AreEqual(Leave.Done, who.why);
            Assert.AreEqual(hands, who.hands, "parasını alan bir el daha oynamaz");
            Assert.AreEqual(WhaleNumbers.Reputation, Lines(Whales.Pleased, Stat.Reputation));
        }

        [Test] public void Saying_the_dealer_miscounted_sends_him_away_angry()
        {
            var who = CannotPay();
            float trust = Trust, reputation = Reputation;
            Answer("broken");
            Assert.AreEqual(Leave.NotPaid, who.why);
            Assert.AreEqual(0, g.Cash);
            Assert.AreEqual(trust - SpecialTuning.BrokenTrust, Trust, .01f);
            Assert.AreEqual(reputation - SpecialTuning.BrokenReputation, Reputation, .01f);
        }

        [Test] public void Instalments_are_for_the_whole_sum()
        {
            Choice first = null;
            for (int seed = 1; first?.why != null || first == null; seed++) // ilk parçaya yetecek kadar küçük bir kazanç
            {
                CannotPay(seed, false);
                first = events.Card.choices.Find(c => c.key == "instalments");
            }
            int owed = SpecialTuning.InParts(((EmptySafeEvent)events.Card.what).Owed), part = Mathf.CeilToInt(owed / (float)SpecialTuning.Parts), cash = g.Cash;
            Assert.AreEqual(part, first.cost);
            Answer("instalments");
            Assert.AreEqual(cash - part, g.Cash);
            Assert.AreEqual(owed - part, special.Data.owed.Single().left);
        }

        [Test] public void After_the_whale_the_card_is_a_jackpot_again()
        {
            CannotPay();
            Answer("broken");
            Assert.IsNull(events.Try("6.4"));
            StringAssert.Contains(Lang.Money(SpecialTuning.Jackpot[2]), events.Card.line);
            StringAssert.DoesNotContain("whale", events.Card.line);
            StringAssert.Contains("machine", events.Card.choices.Find(c => c.key == "broken").label);
        }

        [Test] public void A_second_winner_does_not_take_the_place_of_the_first()
        {
            var who = CannotPay();
            var card = (EmptySafeEvent)events.Card.what;
            int owed = card.Owed;
            Assert.IsFalse(card.Ask(new Guest { kind = GuestType.Local, table = Add(.1f, false, "slot", 9) }, 77));
            Assert.AreEqual(owed, card.Owed);
            Answer("borrow");
            Assert.AreEqual(100, who.mood);
        }

        [Test] public void A_hand_the_safe_could_not_pay_is_not_in_the_takings()
        {
            Guest who;
            int sum, seed = 7;
            do
            {
                Open(seed: seed);
                who = whales.Enter();
                sum = 0;
                Night.Played += (_, _, gain) => { sum += gain; g.Set(Stat.Cash, 0, "test"); };
                Run(1);
                g.Set(Stat.Cash, 0, "test");
            }
            while (!Until(() => events.Card != null) && ++seed < 27); // kazanamadan parası biten balinada kart olmaz
            Assert.IsNotNull(events.Card);
            Assert.AreEqual(sum, Night.Take);
            Assert.AreEqual(sum, Night.Plan.tables[0].take);
            Assert.Greater(who.hands, 0);
        }

        /// Hızlı geçilen gecede soracak kimse yok: parasını alamayan müşteri gibi gider.
        [Test] public void In_a_skipped_night_he_leaves_unpaid()
        {
            int unpaid = 0;
            for (int seed = 1; seed <= 30 && unpaid == 0; seed++)
            {
                Open(seed: seed, trust: 100, night: false, cash: 0);
                g.Venue.hall.items[0].rule = 1;
                g.Find<Probe>().onTick = () =>
                {
                    if (Night.Time > 1) return;
                    Night.Plan.tables[0].vip = true;
                };
                g.SkipNight();
                Assert.IsNull(events.Card);
                unpaid += Night.Guests.Count(x => x.kind == GuestType.Whale && x.why == Leave.NotPaid);
            }
            Assert.Greater(unpaid, 0);
        }

        // ---------- görünüş ve kart ----------
        [Test] public void He_wears_the_cream_suit_and_his_card_says_whale()
        {
            var who = new Guest { kind = GuestType.Whale, vip = true };
            Assert.AreEqual(GuestType.Whale, Guests.Dress(who).guest);
            Assert.AreEqual("Whale", GuestPanel.TitleOf(who));
            Assert.AreEqual("VIP guest", GuestPanel.TitleOf(new Guest { kind = GuestType.Gambler, vip = true }));
            Assert.AreEqual("Tourist", GuestPanel.TitleOf(new Guest { kind = GuestType.Tourist }));
        }

        [Test] public void Whales_are_not_mixed_into_the_usual_crowd() => Assert.IsTrue(Row.mix.All(x => x == 0));

        [Test] public void The_game_finds_the_whales() => Assert.AreEqual(1, Game.FindSystems().Count(s => s is Whales));
    }
}
