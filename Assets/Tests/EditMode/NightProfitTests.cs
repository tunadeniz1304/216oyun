using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Gece için gündüz ödenen gala, reklam ve sabah kartı kârdan düşer; tutmayan cevaptan sonra yüklenen oyunda kart kilitlenmez (#596).
    public class NightProfitTests
    {
        World oldWorld; Crowd oldCrowd;
        Game g;
        Rivals Rivals => g.Find<Rivals>();
        LateGoals Late => g.Find<LateGoals>();
        Events Events => g.Find<Events>();

        [SetUp] public void Up() { (oldWorld, oldCrowd) = (World.I, Crowd.I); World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; (World.I, Crowd.I) = (oldWorld, oldCrowd); }

        // ---------- defter ----------
        static NightReport Page(params (string why, float amount, bool day)[] lines) =>
            new() { night = 5, lines = lines.Select(l => new ReportLine { stat = Stat.Cash, why = l.why, amount = l.amount, day = l.day }).ToList() };
        static string Title(string id) => EventTexts.Get(id).title;

        [Test] public void What_the_day_pays_for_the_night_is_a_cost_of_the_night()
        {
            Assert.AreEqual(4800 - 30000, Page((LateGoals.GalaName, -30000, true), (LateGoals.GalaCoverName, 4800, false)).Profit);
            Assert.AreEqual(1000 - 150, Page((NightReport.Adverts, -150, true), ("Drinks", 1000, false)).Profit);
            foreach (var id in new[] { "5.5", "8.1", "8.2", "8.5", "8.7", "9.1", "9.2", "9.3", "9.4", "6.5", "6.7" })
                Assert.AreEqual(1000 - 80, Page((Title(id), -80, true), ("Drinks", 1000, false)).Profit, id);
        }
        [Test] public void Shopping_gifts_and_loans_stay_out()
        {
            var page = Page(("Bar", -1200, true), ("The building", -9000, true), ("Repairs", -140, true), ("Hiring fee", -60, true), (Title("6.1"), 300, true),
                ("Opening advance", 120, true), (Debt.BankLoan, 750, true), ("Dev menu", 5000, true), ("Drinks", 90, false));
            Assert.AreEqual(90, page.Profit);
        }
        [Test] public void The_report_page_agrees_with_the_profit()
        {
            var page = Page((LateGoals.GalaName, -30000, true), (NightReport.Adverts, -350, true), (Title("9.1"), -200, true), ("Bar", -1200, true), ("Drinks", 7000, false));
            var sheet = new ReportSheet(page);
            Assert.AreEqual(page.Profit, sheet.Night); Assert.AreEqual(-1200, sheet.shopping);
            Assert.AreEqual(-30000, sheet.costs.Single(c => c.name == LateGoals.GalaName).amount); Assert.AreEqual(-350, sheet.costs.Single(c => c.name == NightReport.Adverts).amount);
            CollectionAssert.Contains(Necmi.Topics(page, 3), "crowd", "Necmi galanın parasını söyler");
        }
        [Test] public void Only_the_gala_fee_is_kept_out_of_the_goal()
        {
            var page = Page((LateGoals.GalaName, -30000, true), (NightReport.Adverts, -350, true), ("Drinks", 7000, false));
            Assert.AreEqual(-23350, page.Profit); Assert.AreEqual(6650, page.GoalProfit);
            Assert.AreEqual(500, Page(("Drinks", 500, false)).GoalProfit);
        }

        // ---------- oyunun içinde ----------
        void Casino()
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(596); Assert.IsNull(g.Find<Moving>().Jump(3));
            var staff = g.Find<Staff>();
            for (int i = 0; i < 6; i++) { var d = Catalog.Get("roulette").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); staff.Assign(staff.ForceHire(Role.Dealer), d.id); }
            g.Find<Shop>().Settle(); g.Set(Stat.Cash, 300000, "test"); g.Set(Stat.Reputation, 30, "test"); g.Core.night = LateGoalNumbers.OpenNight;
        }
        void Answer() { for (int i = 0; i < 20 && Events.Card != null; i++) { if (Events.Card.result == null && Events.Card.choices.Find(c => c.why == null) is { } c) Events.Pick(c.key); Events.Continue(); } }
        void Night() { Answer(); Assert.IsNull(g.WhyClosed()); for (int i = 0; i < 50 && !g.SkipNight(); i++) Answer(); Assert.AreEqual(Phase.Report, g.Phase); }
        float Line(string why) => g.Report.lines.Where(l => l.stat == Stat.Cash && l.why == why).Sum(l => l.amount);
        float AtNight => g.Report.lines.Where(l => l.stat == Stat.Cash && !l.day && l.why != Debt.BankLoan && l.why != Debt.SharkLoan).Sum(l => l.amount);

        [Test] public void The_gala_and_the_adverts_lower_the_week_and_the_ranking()
        {
            Casino(); Answer(); g.Core.today.lines.Clear();
            Assert.IsTrue(Rivals.Campaign(), Rivals.WhyNoCampaign()); Assert.IsTrue(Late.BookGala(), Late.WhyNotGala()); // önce reklam: gala boş yer bırakmıyor
            Night();
            float paid = Line(LateGoals.GalaName) + Line(NightReport.Adverts); Assert.Less(paid, -LateGoalNumbers.GalaFee);
            Assert.AreEqual(AtNight + paid, g.Report.Profit, .01f);
            Assert.AreEqual(g.Report.Profit, g.Core.week.Last()); Assert.AreEqual(g.Report.Profit, Rivals.Data.ourDays.Last());
        }
        [Test] public void The_weekly_bet_pays_for_the_gala_too()
        {
            Casino(); Answer(); g.Core.today.lines.Clear(); Assert.IsTrue(Late.BookGala(), Late.WhyNotGala());
            Rivals.TakeBet(District.Coast, 1500); Rivals.Data.bet.last = g.Night; Night();
            Assert.AreEqual(AtNight - Line(Title("8.4")) - LateGoalNumbers.GalaFee, Rivals.Data.bet.ours, .01f);
        }
        [Test] public void A_cancelled_gala_costs_nothing()
        {
            Casino(); Answer(); g.Core.today.lines.Clear(); Assert.IsTrue(Late.BookGala()); Assert.IsTrue(Late.CancelGala()); Night();
            Assert.AreEqual(AtNight, g.Report.Profit, .01f);
        }

        // ---------- kart ve kayıt ----------
        SaveFile last; Police police; Events events;
        GameSystem[] Systems() { events = new Events(new RaidEvent(), new GangEvent()); police = new Police { TestDoor = true }; return new GameSystem[] { new Staff(), events, new Debt(), police }; }
        void Watch() => g.OnSave = f => last = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(f));
        void Begin(string card, int seed, int cash)
        {
            g = Make.Map(Systems()); g.Core.seed = seed; g.MoveIn(Make.Room(2), 0); g.Core.night = 6;
            g.Set(Stat.Cash, cash, "test"); g.Set(Stat.Heat, 90, "test"); Watch(); Ask(card);
        }
        void Ask(string card) { Assert.IsTrue(g.OpenNight(), g.WhyClosed()); Assert.IsTrue(events.Open(card)); Healthy(); }
        void Reload(string card) { Game.Close(); Sim.Hold = false; g = Game.Open(Systems()); g.Load(last); Watch(); Ask(card); }
        /// Soran kartta ya açık seçenek ya da "Let it go" vardır.
        void Healthy()
        {
            if (events.Card is not { result: null } card) return;
            Assert.AreEqual(card.choices.All(c => c.why != null), card.stuck, string.Join(", ", card.choices.Select(c => $"{c.key}: {c.why ?? "açık"}")));
        }

        [Test] public void A_bribe_that_failed_does_not_lock_the_raid_after_loading()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                Begin("5.4", seed, 50000); events.Pick("bribe");
                if (events.Card is not { result: null }) { Game.Close(); continue; }
                Reload("5.4"); Assert.AreEqual("bribe", events.Card.choices.Single(c => c.why == null).key, "önce verilen cevap yinelenir");
                events.Pick("bribe"); Assert.IsNull(events.Card.result, "zar aynı");
                Assert.IsNull(events.Card.choices.Single(c => c.key == "backdoor").why); Assert.IsNull(events.Card.choices.Single(c => c.key == "lawyer").why);
                events.Pick("lawyer"); Assert.IsNotNull(events.Card.result); return;
            }
            Assert.Fail("rüşvetin tutmadığı tohum yok");
        }

        /// Rastgele cevap, rastgele yerde kapat ve aç: kart hiçbir yolda kilitlenmez ve sonunda kapanır.
        [TestCase("5.4", 50000)] [TestCase("5.4", 900)] [TestCase("5.4", 0)] [TestCase("7.1", 5000)] [TestCase("7.1", 100)]
        public void No_order_of_answers_and_loads_locks_the_card(string card, int cash)
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var dice = new System.Random(seed); Begin(card, seed, cash); int loads = 0;
                for (int step = 0; ; step++)
                {
                    Assert.Less(step, 40, $"tohum {seed}: kart bitmedi");
                    if (events.Card == null) break;
                    if (events.Card.result != null || events.Card.stuck) { events.Continue(); continue; }
                    if (loads < 4 && dice.Next(3) == 0) { loads++; Reload(card); if (dice.Next(4) == 0) g.Set(Stat.Cash, dice.Next(cash + 1), "test"); continue; }
                    var open = events.Card.choices.Where(c => c.why == null).ToList(); events.Pick(open[dice.Next(open.Count)].key); Healthy();
                }
                Game.Close(); Sim.Hold = false;
            }
        }
    }
}
