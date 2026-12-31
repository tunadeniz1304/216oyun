using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Gece kartının sonucunu görüp oyunu kapatmak bedava ikinci şans vermez; gündüz kapatılan borcun faizi kârdan düşer (#544).
    public class NightCardSaveTests
    {
        Game g; Events events; Debt debt;
        SaveFile last;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        GameSystem[] Systems()
        {
            events = new Events(new GangEvent(), new RizaEvent(), new DirtyMoneyEvent());
            debt = new Debt();
            return new GameSystem[] { new Staff(), events, debt };
        }
        void Watch() => g.OnSave = f => last = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(f));

        /// 6. gece, pazarlığın tutmadığı bir oyun.
        void GangNight(bool lucky = false)
        {
            for (int seed = 0; seed < 200; seed++)
            {
                g = Make.Map(Systems());
                g.Core.seed = seed;
                g.MoveIn(Make.Room(1), 0);
                g.Core.night = 6;
                g.Set(Stat.Cash, 5000, "test");
                if (g.Dice("haggle").NextDouble() < GangEvent.HaggleChance(g.Get(Stat.Reputation)) != lucky) { Game.Close(); continue; }
                Watch();
                Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                Assert.IsTrue(events.Open("7.1"));
                return;
            }
            Assert.Fail("uygun tohum yok");
        }
        /// Oyun kapanır, son kayıttan açılır ve aynı gece yeniden başlar.
        void Reopen()
        {
            Game.Close(); Sim.Hold = false;
            g = Game.Open(Systems()); g.Load(last); Watch();
            Assert.AreEqual(Phase.Day, g.Phase, "oyun yine o akşamdan sürer");
        }
        void NightAgain() { Assert.IsTrue(g.OpenNight(), g.WhyClosed()); Assert.IsTrue(events.Open("7.1")); }
        Choice Choice(string key) => events.Card.choices.Find(c => c.key == key);

        // ---------- 7.1 ----------
        [Test] public void A_failed_bargain_cannot_be_undone_by_quitting()
        {
            GangNight();
            events.Pick("haggle");
            Assert.IsNull(events.Card.result, "pazarlık tutmadı");
            int fine = Choice("pay").cost;
            Assert.Greater(fine, DebtNumbers.Protection[0]);

            Reopen();
            Assert.AreEqual(5000, g.Cash);
            NightAgain();
            Assert.AreEqual("You gave another answer tonight", Choice("pay").why);
            Assert.IsFalse(events.Card.stuck);
            events.Pick("pay"); Assert.AreEqual(5000, g.Cash, "kapalı seçenek");
            events.Pick("haggle");
            Assert.AreEqual(fine, Choice("pay").cost, "ceza yine geldi");
            events.Pick("pay");
            Assert.AreEqual(5000 - fine, g.Cash);
        }

        [Test] public void Quitting_twice_does_not_help_either()
        {
            GangNight(); events.Pick("haggle");
            Reopen(); Assert.IsTrue(g.OpenNight()); // kart gelmeden bir daha kapatıldı
            Reopen(); NightAgain();
            Assert.IsNotNull(Choice("pay").why);
            events.Pick("haggle"); events.Pick("pay"); events.Continue();
            Assert.AreEqual(2, events.Data.tonight.Count);
            Reopen(); NightAgain();
            events.Pick("haggle"); events.Pick("pay");
            Assert.AreEqual(2, events.Data.tonight.Count, "aynı cevaplar ikinci kez yazılmaz");
        }

        [Test] public void A_paid_card_stays_paid()
        {
            GangNight(lucky: true); events.Pick("pay"); events.Continue();
            Reopen(); NightAgain();
            Assert.IsNull(Choice("pay").why); Assert.IsNotNull(Choice("haggle").why);
        }

        /// Akşam parasını harcayan oyuncu takılmaz: eski cevap verilemiyorsa ötekiler açılır ve yeni cevap yazılır.
        [Test] public void An_answer_that_is_no_longer_possible_frees_the_card()
        {
            GangNight(lucky: true); events.Pick("pay"); events.Continue();
            Reopen(); g.Set(Stat.Cash, 100, "test"); // harç 150, pazarlık 75
            NightAgain();
            Assert.AreEqual("Not enough cash", Choice("pay").why); Assert.IsNull(Choice("haggle").why);
            events.Pick("haggle");
            Assert.AreEqual("haggle", events.Data.tonight.Single().key);
        }

        [Test] public void The_next_night_is_free_again()
        {
            GangNight(); events.Pick("haggle"); events.Pick("pay"); events.Continue();
            g.SkipNight(); Assert.AreEqual(Phase.Report, g.Phase);
            Assert.AreEqual(0, events.Data.tonight.Count);
            g.NextDay(); Reopen(); NightAgain();
            Assert.IsNull(Choice("pay").why); Assert.IsNull(Choice("haggle").why);
        }

        /// Yalnız cevap yazılır: gece kazanılan para ve değişen göstergeler akşamın kaydına girmez.
        [Test] public void Nothing_else_of_the_night_is_saved()
        {
            GangNight(); g.Add(Stat.Cash, 777, "test"); g.Add(Stat.Heat, 20, "test");
            float heat = last.core.stats[(int)Stat.Heat];
            events.Pick("haggle");
            Assert.AreEqual(5000, last.core.stats[(int)Stat.Cash]); Assert.AreEqual(heat, last.core.stats[(int)Stat.Heat]);
            Assert.AreEqual("Day", last.core.phase);
        }

        [Test] public void Old_saves_without_the_list_still_open()
        {
            GangNight(); Reopen();
            var s = last.systems.Find(x => x.id == events.Id);
            s.json = "{\"seen\":[],\"waiting\":[],\"nightCards\":1}";
            Reopen(); NightAgain();
            Assert.IsTrue(events.Card.choices.Where(c => c.key != "resist").All(c => c.why == null));
        }

        // ---------- faiz ----------
        [TestCase(true)] [TestCase(false)]
        public void Interest_lowers_the_profit_by_day_and_by_night(bool byDay)
        {
            g = Make.Map(Systems()); g.MoveIn(Make.Room(1), 0); g.Set(Stat.Cash, 5000, "test");
            Assert.IsTrue(debt.Borrow(Lender.Shark, 1000)); debt.Wait(DebtNumbers.FreeSeconds + 1);
            g.SkipNight(); g.NextDay();
            int owed = debt.Data.shark.owed, left = debt.Data.shark.principal, interest = owed - left;
            Assert.Greater(interest, 0);
            if (byDay) Assert.IsTrue(debt.PayOff(Lender.Shark)); else { debt.Data.shark.left = 1; Assert.AreEqual(owed, debt.Data.shark.Instalment); }
            g.SkipNight();
            Assert.AreEqual(0, debt.Data.shark.left);
            Assert.AreEqual(-interest, g.Report.lines.Where(l => l.why == Debt.Interest).Sum(l => l.amount), .01f);
            Assert.AreEqual(-interest, g.Report.Profit, "anapara gider değil, faiz gider");
            Assert.AreEqual(g.Report.Profit, new ReportSheet(g.Report).Night);
        }

        [Test] public void Paid_back_within_a_minute_the_profit_does_not_change()
        {
            g = Make.Map(Systems()); g.MoveIn(Make.Room(1), 0); g.Set(Stat.Cash, 5000, "test");
            Assert.IsTrue(debt.Borrow(Lender.Shark, 1000)); Assert.IsTrue(debt.PayOff(Lender.Shark));
            g.SkipNight();
            Assert.AreEqual(0, g.Report.Profit);
        }

        [Test] public void Failed_evening_write_on_night_card_pick_sets_last_save_error()
        {
            GangNight();
            g.OnSaveCheck = _ => "Simulated disk write failure";
            events.Pick("haggle");
            Assert.AreEqual("Simulated disk write failure", g.LastSaveError);
        }
    }
}
