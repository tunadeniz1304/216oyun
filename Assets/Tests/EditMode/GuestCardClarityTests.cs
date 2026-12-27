using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Misafir kartları (#601): 6.4 sınır nakit eşiği, 6.7 görünür itibar cezası, 6.5 ve 9.2 süreli müşteri etkileri.
    public class GuestCardClarityTests
    {
        class Lucky : JackpotEvent { public override float Chance => 0; }

        Game g; Events events; SpecialGuests special; NightShift shift; Press press; CityNights city;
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
        /// Kartın etkisi: o sabahın gazetesindeki liman haberi (#841) ayrılmış hâli.
        float Demand => g.Value(Mod.Demand) / (g.Find<Press>() is { Tonight: { } news } press && press.Data.tonight.real ? news.guests : 1);

        /// Verilen mekânda slotlu (ve istenirse VIP masalı) bir gece açar.
        void Open(int tier = 2, int cash = 12000, int vip = 0, int seed = 601)
        {
            Game.Close(); Sim.Hold = false;
            events = new Events(new Lucky(), new EmptySafeEvent(), new StarEvent(), new CoachEvent(), new ReporterEvent());
            (special, shift, press, city) = (new SpecialGuests(), new NightShift(), new Press(), new CityNights());
            g = Make.Map(shift, special, events, new Debt(), press, city, new Rooms(), new ReportScreen());
            g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, cash, "test");
            for (int i = 0; i < 12; i++) Add("slot");
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            if (vip == 0) return;
            var d = Add("roulette");
            Night.Plan.tables.Add(new GameTable { id = d.id, type = "roulette", edge = .03f, seats = vip, vip = true });
        }

        ItemData Add(string type)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            return d;
        }

        void Run(float seconds) { for (float t = 0; t < seconds; t += .05f) g.Tick(.05f); }
        Choice Option(string key) => events.Card.choices.Single(c => c.key == key);

        /// Jackpot başlatır ve kasayı verilen tutara getirip ödenmesini ya da 6.4 açılmasını bekler.
        void HitJackpot(int cash)
        {
            Run(14);
            Assert.IsNotNull(events.Start("6.3"));
            foreach (var x in Night.Inside) Night.Keep(x, 10);
            g.Set(Stat.Cash, cash, "test");
            for (int i = 0; i < 200 && events.Card == null && events.Lives.Count > 0; i++) g.Tick(.05f);
        }

        // ---------- 6.4 düşük ve sınır nakit eşiği ----------
        [TestCase(2)] [TestCase(3)]
        public void EmptySafe_triggers_on_low_and_borderline_cash_across_tiers(int tier)
        {
            int amount = SpecialTuning.Jackpot[tier - 1];
            int limit = SpecialTuning.EmptySafeLimit(amount);
            Assert.AreEqual(Mathf.CeilToInt(amount * SpecialTuning.EmptySafeMargin), limit);
            Assert.Greater(limit, amount, "güvenlik payı jackpotun üstünde olmalı");

            // eskiden hiç tetiklenmeyen sınır nakitlerde (tam jackpot ve sınırın 1 dolar altı) 6.4 açılır
            foreach (int cash in new[] { amount, limit - 1 })
            {
                Open(tier: tier);
                HitJackpot(cash);
                Assert.AreEqual("6.4", events.Card?.what.Id, $"mekân {tier}, kasa {cash}");
                StringAssert.Contains(Lang.Money(amount), events.Card.line);
                Assert.IsFalse(g.Core.today.lines.Exists(l => l.why == "Jackpot"));
                CollectionAssert.DoesNotContain(g.Core.today.solved, "Jackpot");
            }

            // sınır ve üstünde jackpot kendiliğinden ödenir
            Open(tier: tier);
            HitJackpot(limit);
            Assert.IsNull(events.Card);
            Assert.AreEqual(-amount, g.Core.today.lines.Single(l => l.why == "Jackpot" && l.stat == Stat.Cash).amount);
            Assert.AreEqual(limit - amount, g.Cash);
            CollectionAssert.Contains(g.Core.today.solved, "Jackpot");
        }

        // ---------- 6.7 görünür ev avantajı ve -6 itibar cezası ----------
        [Test] public void Coach_card_shows_edge_and_reputation_penalty_before_choosing()
        {
            Open();
            Run(10);
            Assert.IsNull(events.Try("6.7"));

            string edgeLabel = Option("edge").note;
            StringAssert.Contains("+2.5 points", edgeLabel);
            StringAssert.Contains("Reputation -6 at closing", edgeLabel);
            Assert.AreEqual(2, Option("discount").effects.Single(c => c.stat == Stat.Reputation).amount);

            float[] before = Night.Plan.tables.Select(t => t.edge).ToArray();
            events.Pick("edge");
            StringAssert.Contains("2.5 points", events.Card.result);
            StringAssert.Contains("-6 reputation", events.Card.result);
            events.Continue();

            for (int i = 0; i < before.Length; i++)
                Assert.AreEqual(before[i] + SpecialTuning.EdgeUp, Night.Plan.tables[i].edge, .001f);

            g.SkipNight();
            Assert.AreEqual(-SpecialTuning.EdgeReputation,
                g.Report.lines.Single(l => l.stat == Stat.Reputation && l.why == "A coach of tourists").amount, .01f);
        }

        // ---------- 6.5 süreli müşteri etkisi ve yan etkiler ----------
        [Test] public void Star_card_shows_duration_percent_and_side_effects_before_and_after_choosing()
        {
            // VIP yolu: +35%, next 3 nights, +2 reputation
            Open(vip: 2);
            Run(1);
            Assert.IsNull(events.Try("6.5"));
            string vipLabel = Option("vip").note;
            StringAssert.Contains("+35%", vipLabel);
            StringAssert.Contains("next 3 nights", vipLabel);
            Assert.AreEqual(2, Option("vip").effects.Single(c => c.stat == Stat.Reputation).amount);
            Assert.IsNull(Option("vip").why);

            events.Pick("vip");
            StringAssert.Contains("+35%", events.Card.result);
            StringAssert.Contains("next 3 nights", events.Card.result);
            events.Continue();

            for (int i = 0; i < SpecialTuning.TreatNights; i++)
            {
                g.SkipNight(); g.NextDay();
                Assert.AreEqual(SpecialTuning.TreatDemand, Demand, .001f);
            }
            g.SkipNight(); g.NextDay();
            Assert.AreEqual(1, Demand, .001f);

            // Sızdırma yolu: +25%, next 2 nights, +12 heat; VIP odası yokken vip kapalı kalır (#549)
            Open(vip: 0);
            Run(1);
            float heatBefore = g.Get(Stat.Heat);
            Assert.IsNull(events.Try("6.5"));
            Assert.AreEqual("Needs a VIP room", Option("vip").why);
            string leakLabel = Option("leak").note;
            StringAssert.Contains("+25%", leakLabel);
            StringAssert.Contains("next 2 nights", leakLabel);
            Assert.AreEqual(12, Option("leak").effects.Single(c => c.stat == Stat.Heat).amount);

            events.Pick("leak");
            StringAssert.Contains("+25%", events.Card.result);
            StringAssert.Contains("next 2 nights", events.Card.result);
            events.Continue();

            Assert.AreEqual(heatBefore + SpecialTuning.LeakHeat, g.Get(Stat.Heat), .01f);
            for (int i = 0; i < SpecialTuning.LeakNights; i++)
            {
                g.SkipNight(); g.NextDay();
                Assert.AreEqual(SpecialTuning.LeakDemand, Demand, .001f);
            }
            g.SkipNight(); g.NextDay();
            Assert.AreEqual(1, Demand, .001f);
        }

        // ---------- 9.2 röportaj süresi, yüzdesi ve ısısı ----------
        [Test] public void Reporter_card_shows_duration_percent_and_heat_before_and_after_choosing()
        {
            Open();
            float heatBefore = g.Get(Stat.Heat);
            Assert.IsNull(events.Try("9.2"));

            string label = Option("interview").note;
            StringAssert.Contains("+25%", label);
            StringAssert.Contains("next 3 nights", label);
            Assert.AreEqual(10, Option("interview").effects.Single(c => c.stat == Stat.Heat).amount);

            events.Pick("interview");
            StringAssert.Contains("+25%", events.Card.result);
            StringAssert.Contains("next 3 nights", events.Card.result);
            events.Continue();

            Assert.AreEqual(heatBefore + CityTuning.InterviewHeat, g.Get(Stat.Heat), .01f);
            for (int i = 0; i < CityTuning.InterviewNights; i++)
            {
                g.SkipNight(); g.NextDay();
                Assert.AreEqual(CityTuning.InterviewDemand, Demand, .001f);
            }
            g.SkipNight(); g.NextDay();
            Assert.AreEqual(1, Demand, .001f);
        }

        // ---------- İngilizce denetimi ----------
        [Test] public void Updated_guest_and_reporter_cards_stay_English()
        {
            foreach (var (id, key) in new[] { ("6.4", "instalments"), ("6.5", "vip"), ("6.5", "leak"), ("6.7", "edge"), ("9.2", "interview") })
            {
                Open(vip: 2);
                Run(10);
                Assert.IsNull(events.Try(id), id);
                Assert.IsFalse(LangCheck.IsTurkish(events.Card.line), $"{id} line: {events.Card.line}");
                foreach (var c in events.Card.choices)
                    Assert.IsFalse(LangCheck.IsTurkish(c.label), $"{id}/{c.key} label: {c.label}");
                events.Pick(key);
                Assert.IsFalse(LangCheck.IsTurkish(events.Card.result), $"{id}/{key} result: {events.Card.result}");
                events.Continue();
            }
        }
    }
}
