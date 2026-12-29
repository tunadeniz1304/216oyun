using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Büyük kazananın taksiti kutuda ve raporda, balinanın 6.4 kartı, 6.7'nin puanı ve balina gazetesi (#644).
    public class GuestDebtAndNewsTests
    {
        const int Table = 500;
        class Lucky : JackpotEvent { public override float Chance => 0; }

        Game g; Events events; SpecialGuests special; NightShift shift; Whales whales; Press press;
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

        NightSim Night => shift.Sim;
        static string Title(string id) => EventTexts.Get(id).title;
        Choice Option(string key) => events.Card.choices.Single(c => c.key == key);

        /// Başka müşterisi olmayan bir kumarhane; tek masası VIP odada.
        void Open(int seed = 7, int cash = 60000, float reputation = 50, bool night = true)
        {
            Game.Close(); Sim.Hold = false;
            events = new Events(new Lucky(), new EmptySafeEvent(), new CoachEvent());
            (special, shift, whales, press) = (new SpecialGuests(), new NightShift(), new Whales(), new Press());
            g = Make.Map(shift, whales, new Goals(), new Debt(), special, events, press, new Probe { mods = m => m.Times(Mod.Demand, 0, "test") });
            g.Core.seed = seed;
            g.MoveIn(Make.Room(3), 0);
            g.Set(Stat.Cash, cash, "test");
            g.Set(Stat.Trust, 0, "test"); // balina kendiliğinden gelmesin
            g.Set(Stat.Reputation, reputation, "test");
            var d = Catalog.Get("roulette").NewData();
            d.id = Table;
            g.Venue.hall.items.Add(d);
            if (!night) return;
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            Night.Plan.tables.Clear();
            Night.Plan.tables.Add(new GameTable { id = Table, type = "roulette", edge = .027f, seats = 6, vip = true });
        }

        bool Until(Func<bool> done, float seconds = 60)
        {
            for (float t = 0; t < seconds && !done(); t += .05f) g.Tick(.05f);
            return done();
        }

        // ---------- 6.4 taksitleri ----------
        [Test] public void Instalments_show_what_is_left_and_when_it_is_due()
        {
            Open(night: false);
            Assert.IsEmpty(special.Owing);
            special.PayLater(null, 1500, 375);
            int next = g.Night + 1;
            CollectionAssert.AreEqual(new[] { ($"$375 on night {next}", $"$1,125 left, until night {next + 2}") }, special.Owing);
            Assert.IsEmpty(special.Waiting, "senet değil");
        }

        [Test] public void Each_night_the_box_and_the_report_follow_the_payments()
        {
            Open(night: false);
            special.PayLater(null, 1500, 375);
            int first = g.Night + 1;
            g.SkipNight();
            Assert.IsEmpty(g.Report.good.Where(x => x.Contains("big winner")), "bu gece yalnız ilk parça");
            g.NextDay();

            g.SkipNight();
            CollectionAssert.Contains(g.Report.good, "The big winner got $375. $750 is still owed.");
            CollectionAssert.AreEqual(new[] { ($"$375 on night {first + 1}", $"$750 left, until night {first + 2}") }, special.Owing);
            g.NextDay();

            g.SkipNight(); g.NextDay(); g.SkipNight();
            CollectionAssert.Contains(g.Report.good, "The big winner got the last $375. Nothing more is owed.");
            Assert.IsEmpty(special.Owing);
        }

        [Test] public void A_missed_instalment_says_its_price_in_the_report()
        {
            Open(night: false);
            special.PayLater(null, 1500, 375);
            g.SkipNight(); g.NextDay();
            g.Set(Stat.Cash, 100, "test");
            g.Set(Stat.Trust, 50, "test");
            g.SkipNight();
            CollectionAssert.Contains(g.Report.notes, $"You could not pay the big winner $375 (Customer trust −{SpecialTuning.LateTrust}, reputation −{SpecialTuning.LateReputation}). $1,125 is still owed.");
            CollectionAssert.AreEqual(new[] { ($"$375 on night {g.Night + 1}", $"$1,125 left, until night {g.Night + 3}") }, special.Owing);
        }

        /// Eski kayıtta from ilk taksidin gecesinde kalmıştır: sıradaki taksit bu gecedir.
        [Test] public void Old_saves_show_the_next_payment_tonight()
        {
            Open(night: false);
            for (int i = 0; i < 4; i++) { g.SkipNight(); g.NextDay(); }
            special.Data.owed.Add(new SpecialGuests.Payment { left = 500, part = 375, from = 2 });
            special.Data.notes.Add(new SpecialGuests.Note { amount = 375, due = 9, chance = .7f });
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            special = new SpecialGuests();
            g = Game.Open(new NightShift(), special);
            g.Load(file);
            Assert.AreEqual(5, g.Night);
            CollectionAssert.AreEqual(new[] { ("$375 on night 5", "$500 left, until night 6") }, special.Owing);
            CollectionAssert.AreEqual(new[] { ("$375 on night 9", "70% chance") }, special.Waiting);
        }

        [Test] public void The_last_smaller_part_is_shown_as_it_will_be_paid()
        {
            Open(night: false);
            special.Data.owed.Add(new SpecialGuests.Payment { left = 100, part = 375, from = g.Night });
            CollectionAssert.AreEqual(new[] { ($"$100 on night {g.Night}", $"$100 left, until night {g.Night}") }, special.Owing);
        }

        /// 60. gecede kazananın kalan parası kasadan zorunlu çıkar, kasa boş olsa da (#1159).
        [TestCase(5000)] [TestCase(100)] public void The_final_night_pays_the_big_winner_in_full(int cash)
        {
            Open(night: false);
            g.Core.night = Tuning.Nights;
            special.Data.owed.Add(new SpecialGuests.Payment { left = 1100, part = 375, from = g.Night });
            special.PayLater(null, 1500, 375); // bu gece söz verildi, ilk taksidi yarındı
            g.Set(Stat.Cash, cash, "test");
            float trust = g.Get(Stat.Trust);
            g.SkipNight();
            Assert.IsEmpty(special.Data.owed);
            Assert.AreEqual(-2225, g.Report.lines.Where(l => l.why == EventTexts.Get("6.4").title).Sum(l => l.amount));
            Assert.AreEqual(trust, g.Get(Stat.Trust), .01f, "ödendi, güven düşmez");
            CollectionAssert.Contains(g.Report.notes, "Last night: the big winner got the last $2,225.");
        }

        [Test] public void Several_winners_share_one_line()
        {
            Open(night: false);
            special.Data.owed.Add(new SpecialGuests.Payment { left = 500, part = 250, from = 1 });
            special.Data.owed.Add(new SpecialGuests.Payment { left = 100, part = 375, from = 1 });
            special.PayLater(null, 1500, 375); // ilk taksidi yarın
            CollectionAssert.AreEqual(new[] { ("$350 on night 1", "$1,725 left, until night 4") }, special.Owing);
        }

        // ---------- 6.4 masada ----------
        /// Kasa boşken balinanın kazandığı el kartı açar.
        void WhaleWins()
        {
            for (int seed = 7; seed < 27; seed++)
            {
                Open(seed);
                whales.Enter();
                g.Set(Stat.Cash, 0, "test");
                Night.Played += (_, _, _) => g.Set(Stat.Cash, 0, "test");
                if (Until(() => events.Card != null)) return;
            }
            Assert.Fail("kart açılmadı");
        }

        [TestCase("borrow")] [TestCase("broken")]
        public void At_a_table_nobody_talks_about_a_broken_machine(string key)
        {
            WhaleWins();
            Assert.AreEqual("6.4", events.Card.what.Id);
            Assert.AreEqual("Say the dealer miscounted", Option("broken").label);
            var said = events.Card.choices.Select(c => c.label + " " + c.why).Append(events.Card.line).ToList();
            events.Pick(key);
            said.Add(events.Card.result);
            foreach (var text in said)
                foreach (var word in new[] { "broken", "machine", "bells", "jackpot" })
                    StringAssert.DoesNotContain(word, text.ToLowerInvariant());
        }

        [Test] public void At_the_slots_it_is_still_the_machine()
        {
            Open();
            Assert.IsNull(events.Try("6.4"));
            Assert.AreEqual("Say the machine was broken", Option("broken").label);
        }

        // ---------- 6.7 ----------
        [Test] public void The_coach_card_speaks_of_points_on_every_game()
        {
            Open();
            Night.Plan.tables.Add(new GameTable { id = 9, type = "slot", edge = .1f, seats = 1 });
            Assert.IsNull(events.Try("6.7"));
            string points = (SpecialTuning.EdgeUp * 100).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            StringAssert.Contains($"+{points} points on all games tonight, machines too. Reputation −{SpecialTuning.EdgeReputation} at closing", Option("edge").note);
            var before = Night.Plan.tables.Select(t => t.edge + SpecialTuning.EdgeUp).ToArray();
            events.Pick("edge");
            Assert.AreEqual($"Every game keeps {points} points more tonight, machines too. At closing, tourists take the story home (−{SpecialTuning.EdgeReputation} reputation).", events.Card.result);
            Assert.That(Night.Plan.tables.Select(t => t.edge), Is.EqualTo(before).Within(.0001f), "makine de masa da");
        }

        // ---------- balina gazetesi ----------
        bool Heard => press.Data.heard.Exists(h => h.key == NewsTexts.Whale);

        Guest Playing(float reputation = 50)
        {
            Open(cash: 500000, reputation: reputation);
            var who = whales.Enter();
            Assert.IsTrue(Until(() => who.hands > 0));
            return who;
        }
        void Finish() { g.CloseEarly(); g.SkipNight(); Assert.AreEqual(Phase.Report, g.Phase); }

        [Test] public void The_first_hand_is_not_news_yet()
        {
            Playing();
            Assert.IsTrue(Goals.Has(Goals.FirstWhale), "hedef yine ilk elde biter");
            Assert.IsFalse(Heard);
        }

        [TestCase(80, Leave.Done, 50)] [TestCase(60, Leave.Closing, 50)] [TestCase(80, Leave.Done, 100)]
        public void A_happy_whale_is_in_the_paper(float mood, Leave why, float reputation)
        {
            var who = Playing(reputation);
            who.mood = mood;
            Night.SendAway(who, why);
            Assert.IsFalse(Heard, "gece bitmeden değil");
            Finish();
            Assert.IsTrue(Heard);
            g.NextDay();
            Assert.AreEqual(NewsTexts.Whale, press.Fresh?.key);
        }

        [TestCase(59, Leave.Done)] [TestCase(80, Leave.Broke)] [TestCase(80, Leave.SentAway)] [TestCase(5, Leave.NotPaid)]
        public void An_unhappy_whale_is_not(float mood, Leave why)
        {
            var who = Playing();
            who.mood = mood;
            Night.SendAway(who, why);
            Finish();
            Assert.IsFalse(Heard);
        }

        /// İlk balina küstüyse haber, mutlu ayrılan ilk balinanındır.
        [Test] public void A_later_happy_whale_still_makes_the_paper()
        {
            var who = Playing();
            Night.SendAway(who, Leave.SentAway);
            Finish(); g.NextDay();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            Night.Plan.tables.Clear();
            Night.Plan.tables.Add(new GameTable { id = Table, type = "roulette", edge = .027f, seats = 6, vip = true });
            who = whales.Enter();
            Assert.IsTrue(Until(() => who.hands > 0));
            who.mood = 90;
            Night.SendAway(who, Leave.Done);
            Finish();
            Assert.IsTrue(Heard);
        }

        [Test] public void A_night_without_a_whale_has_no_whale_news()
        {
            Open();
            g.Find<Goals>().Reach(Goals.FirstWhale);
            Finish();
            Assert.IsFalse(Heard);
        }

        [Test] public void The_story_claims_only_what_happened()
        {
            var (head, text) = NewsTexts.Of(NewsTexts.Whale).runs.Single();
            foreach (var claim in new[] { "closing", "doorman", "tip" }) StringAssert.DoesNotContain(claim, (head + " " + text).ToLowerInvariant());
        }

        [Test] public void New_texts_are_English()
        {
            Open(night: false);
            special.PayLater(null, 1500, 375);
            foreach (var (what, left) in special.Owing) Assert.IsFalse(LangCheck.IsTurkish(what + " " + left));
            var (head, text) = NewsTexts.Of(NewsTexts.Whale).runs.Single();
            Assert.IsFalse(LangCheck.IsTurkish(head + " " + text));
        }
    }
}
