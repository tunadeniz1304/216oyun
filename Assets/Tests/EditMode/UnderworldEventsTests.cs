using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Yeraltı kartları: 7.1 harç, 7.2 tefecinin adamları, 7.3 kara para.
    public class UnderworldEventsTests
    {
        Game g; Events events; Staff staff; Debt debt;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Open(int tier = 1, int cash = 5000)
        {
            events = new Events(new GangEvent(), new RizaEvent(), new DirtyMoneyEvent());
            staff = new Staff();
            debt = new Debt();
            g = Make.Map(staff, events, debt);
            g.Core.seed = 1234;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, cash, "test");
        }

        void Answer(string key) { events.Pick(key); events.Continue(); }
        Choice Choice(string key) => events.Card.choices.Find(c => c.key == key);
        /// Geceyi ekransız geçip sabaha çıkar ve bekleyen kartı açar.
        void Night() { g.SkipNight(); g.NextDay(); events.Step(); }
        /// Tefeciden 1000 alınır, ilk taksit kaçar, adamlar sabah kapıdadır.
        void Late(int cash = 5000)
        {
            Open();
            Assert.IsTrue(debt.Borrow(Lender.Shark, 1000));
            g.Set(Stat.Cash, 0, "test");
            g.SkipNight();
            g.NextDay();
            g.Set(Stat.Cash, cash, "test"); // kart açılmadan: seçenekler bu kasaya göre hesaplanır
            events.Step();
        }
        /// Açık kart kalkıp yeniden açılır: kasa ya da fedai değiştikten sonra seçenekler tazelensin.
        void Again(string id) { events.Card.stuck = true; events.Continue(); Assert.IsNull(events.Try(id)); }

        // ---------- 7.1 harç ----------
        [Test] public void Without_a_bouncer_you_cannot_fight_back()
        {
            Open();
            events.Try("7.1");
            Assert.AreEqual("You need a bouncer for this.", Choice("resist").why);
            Answer("pay");
            var guard = staff.ForceHire(Role.Guard);
            int loyalty = guard.loyalty, cash = g.Cash;
            float heat = g.Get(Stat.Heat);
            events.Try("7.1");
            Assert.IsNull(Choice("resist").why);
            Answer("resist");
            Assert.AreEqual(heat + 6, g.Get(Stat.Heat)); Assert.AreEqual(loyalty - 1, guard.loyalty); Assert.AreEqual(cash, g.Cash);

            Game.Close();
            Late();
            Assert.AreEqual("7.2", events.Card.what.Id);
            Assert.AreEqual("You need a bouncer for this.", Choice("bouncer").why);
            staff.ForceHire(Role.Guard);
            Again("7.2");
            heat = g.Get(Stat.Heat); float joy = g.Get(Stat.Satisfaction);
            Answer("bouncer");
            Assert.AreEqual(heat + 8, g.Get(Stat.Heat)); Assert.AreEqual(joy - 8, g.Get(Stat.Satisfaction)); Assert.AreEqual(1, g.CountOf("fights"));
            Assert.IsTrue(debt.Data.shark.grace); Assert.AreEqual(1, debt.Data.shark.misses);
        }

        /// Kameraların başındaki fedai kapıya gönderilemez (#1235); ikinci bir fedai varsa kavgaya o çıkar.
        [Test] public void The_bouncer_on_camera_duty_cannot_fight()
        {
            const string Busy = "Your bouncer is on camera duty";
            Open();
            var desk = Catalog.Get(SecurityRoom.Desk).NewData(); desk.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(desk);
            var watcher = staff.ForceHire(Role.Guard); watcher.table = desk.id;
            Assert.IsTrue(staff.Watching(watcher)); Assert.AreEqual(0, staff.FloorGuards);
            events.Try("7.1"); Assert.AreEqual(Busy, Choice("resist").why); Answer("pay");
            var free = staff.ForceHire(Role.Guard); free.table = 0; int before = watcher.loyalty, own = free.loyalty;
            events.Try("7.1"); Assert.IsNull(Choice("resist").why); Answer("resist");
            Assert.AreEqual(before, watcher.loyalty, "kameradaki yorulmaz"); Assert.AreEqual(own - 1, free.loyalty);

            Game.Close();
            Late();
            desk = Catalog.Get(SecurityRoom.Desk).NewData(); desk.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(desk);
            staff.ForceHire(Role.Guard).table = desk.id; Again("7.2");
            Assert.AreEqual("7.2", events.Card.what.Id); Assert.AreEqual(Busy, Choice("bouncer").why);
        }

        [TestCase(1, 180)] [TestCase(2, 800)] [TestCase(3, 4000)]
        public void The_gang_asks_more_of_a_bigger_house(int tier, int price)
        {
            Open(tier);
            events.Try("7.1");
            Answer("pay");
            Assert.AreEqual(5000 - price, g.Cash);
        }

        /// Kasası az oyuncu kumarhanede tek kartla batmaz (#439): parası yetmeyen ödemez; tutmayan pazarlığın eksisini banka kapatır.
        [Test] public void One_card_does_not_ruin_a_poor_casino()
        {
            Open(3, 1000);
            events.Try("7.1");
            Assert.AreEqual("Not enough cash", Choice("pay").why); Assert.AreEqual("Not enough cash", Choice("haggle").why);
            Assert.IsTrue(events.Card.stuck); events.Continue(); Assert.AreEqual(1000, g.Cash);

            for (int seed = 0; seed < 50; seed++)
            {
                Game.Close(); Sim.Hold = false; Open(3, DebtNumbers.Protection[2] / 2);
                g.Core.seed = seed;
                g.Set(Stat.Reputation, 0, "test");
                events.Try("7.1");
                events.Pick("haggle");
                if (events.Card.result != null) continue;
                Answer("pay");
                Assert.Less(g.Cash, 0);
                Assert.GreaterOrEqual(debt.BankLimit, -g.Cash, "banka eksiyi kapatır");
                g.SkipNight(); g.NextDay();
                Assert.AreEqual(Phase.Day, g.Phase); Assert.IsNull(g.Ending);
                return;
            }
            Assert.Fail("pazarlık hep tuttu");
        }

        [Test] public void A_good_name_bargains_better()
        {
            int Wins(int reputation)
            {
                int wins = 0;
                for (int seed = 0; seed < 200; seed++)
                {
                    Game.Close(); Sim.Hold = false; Open();
                    g.Core.seed = seed;
                    g.Set(Stat.Reputation, reputation, "test");
                    events.Try("7.1");
                    events.Pick("haggle");
                    if (g.Cash == 5000 - 90) wins++;
                    else Assert.AreEqual(5000, g.Cash);
                }
                return wins;
            }
            int low = Wins(0), high = Wins(100);
            Assert.That(low, Is.InRange(20, 60)); Assert.That(high, Is.InRange(160, 195));
        }

        [Test] public void A_failed_bargain_makes_the_gang_ask_for_half_more()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                Game.Close(); Sim.Hold = false; Open();
                g.Core.seed = seed;
                g.Set(Stat.Reputation, 0, "test");
                events.Try("7.1");
                events.Pick("haggle");
                if (events.Card.result != null) continue;
                Assert.AreEqual("Already tried", Choice("haggle").why); Assert.IsNull(Choice("pay").why);
                Assert.AreEqual(270, Choice("pay").cost); StringAssert.Contains("$270", events.Card.line);
                Answer("pay");
                Assert.AreEqual(5000 - 270, g.Cash);
                events.Try("7.1"); Assert.AreEqual(180, Choice("pay").cost, "sonraki sefer baştan başlar");
                return;
            }
            Assert.Fail("pazarlık hiç tutmadı değil");
        }

        [Test] public void After_a_failed_bargain_an_empty_pocket_is_no_way_out()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                Game.Close(); Sim.Hold = false; Open(1, 100);
                g.Core.seed = seed;
                g.Set(Stat.Reputation, 0, "test");
                events.Try("7.1");
                Assert.AreEqual("Bargain", Choice("haggle").label);
                Assert.AreEqual(.2f, Choice("haggle").chance);
                Assert.AreEqual(-90, Choice("haggle").effects[0].amount); Assert.AreEqual("Not enough cash", Choice("pay").why);
                events.Pick("haggle");
                if (events.Card.result != null) continue;
                Assert.IsFalse(events.Card.stuck);
                Answer("pay");
                Assert.AreEqual(100 - 270, g.Cash);
                return;
            }
            Assert.Fail("pazarlık hep tuttu");
        }

        [Test] public void You_cannot_bargain_with_less_than_half()
        {
            Open(1, 59);
            events.Try("7.1");
            Assert.AreEqual("Not enough cash", Choice("haggle").why); Assert.AreEqual("Not enough cash", Choice("pay").why);
        }

        [Test] public void The_gang_comes_on_night_six()
        {
            Open();
            while (g.Night < 6) { g.SkipNight(); g.NextDay(); }
            events.Step();
            Assert.IsNull(events.Card);
            Assert.IsTrue(g.OpenNight());
            for (int i = 0; i < 200 && events.Card == null; i++) g.Tick(.1f);
            Assert.AreEqual("7.1", events.Card.what.Id);
        }

        // ---------- 7.2 tefecinin adamları ----------
        [Test] public void Rizas_men_come_the_morning_after_a_miss()
        {
            Late();
            Assert.AreEqual("7.2", events.Card.what.Id); Assert.AreEqual(260, Choice("pay").cost);
            StringAssert.Contains("$260", events.Card.line); Assert.AreEqual("Answer the card first", g.WhyClosed());
        }

        [Test] public void They_do_not_come_for_bank_debt()
        {
            Open();
            Assert.IsTrue(debt.Borrow(Lender.Bank, 500));
            g.Set(Stat.Cash, 0, "test");
            Night();
            Assert.AreEqual(1, debt.Data.bank.misses); Assert.IsNull(events.Card);
            Assert.AreEqual("This cannot happen now", events.Try("7.2"));
        }

        [Test] public void Paying_them_clears_the_miss_and_costs_one_instalment()
        {
            Late();
            Answer("pay");
            Assert.AreEqual(4740, g.Cash); Assert.AreEqual(0, debt.Data.shark.misses); Assert.AreEqual(4, debt.Data.shark.left); Assert.AreEqual(1040, debt.Data.shark.owed);
            var today = g.Core.today.lines.Where(l => l.stat == Stat.Cash && l.why != "test").ToDictionary(l => l.why, l => l.amount);
            CollectionAssert.AreEquivalent(new[] { Debt.SharkLoan, Debt.Interest }, today.Keys);
            Assert.AreEqual(-200, today[Debt.SharkLoan]); Assert.AreEqual(-60, today[Debt.Interest]);
        }

        [Test] public void More_time_costs_more_and_skips_a_night()
        {
            Late();
            Answer("wait");
            Assert.AreEqual(1430, debt.Data.shark.owed); Assert.AreEqual(5, debt.Data.shark.left); Assert.AreEqual(5000, g.Cash);
            Night();
            Assert.AreEqual(5000, g.Cash); Assert.AreEqual(1, debt.Data.shark.misses); Assert.IsFalse(debt.Data.shark.grace); Assert.IsNull(events.Card);
            Night();
            Assert.AreEqual(5000 - 286, g.Cash); Assert.AreEqual(0, debt.Data.shark.misses);
        }

        [Test] public void Asking_for_time_forever_still_ends_in_seizure()
        {
            Late(0);
            for (int i = 1; i <= 3; i++) g.Venue.hall.items.Add(new ItemData { id = i, type = "safe" });
            g.Venue.hall.items.Add(new ItemData { id = 4, type = "slot", basis = 100000 }); // değersiz sayılır, alınmaz
            int cards = 0;
            for (int night = 0; night < 12 && debt.Data.shark.left > 0; night++)
            {
                if (events.Card != null) { cards++; Answer("wait"); }
                Night();
            }
            Assert.AreEqual(0, debt.Data.shark.left); Assert.AreEqual(2, cards); Assert.IsNull(events.Card); Assert.IsEmpty(events.Data.waiting);
            Assert.Less(g.Venue.hall.items.Count, 4);
        }

        // ---------- 7.3 kara para ----------
        /// Geceleri kartlarıyla oynatır, gelenlerin numaralarını toplar.
        HashSet<string> Cards(int tier)
        {
            var seen = new HashSet<string>();
            Open(tier);
            for (int night = 0; night < 40; night++)
            {
                g.OpenNight();
                for (int i = 0; i < 1000 && g.Phase == Phase.Night; i++)
                {
                    g.Tick(.1f);
                    if (events.Card == null) continue;
                    seen.Add(events.Card.what.Id);
                    Answer(events.Card.choices.Last(c => c.why == null).key);
                }
                if (g.Phase == Phase.Closing) g.Tick(1);
                g.NextDay();
                g.Set(Stat.Cash, 5000, "test");
            }
            return seen;
        }

        [Test] public void Dirty_money_waits_for_the_second_venue()
        {
            CollectionAssert.DoesNotContain(Cards(1), "7.3");
            Game.Close(); Sim.Hold = false;
            CollectionAssert.Contains(Cards(2), "7.3");
        }

        [Test] public void Dirty_money_comes_more_often_with_low_trust()
        {
            Open(2);
            var card = (CardEvent)events.Find("7.3");
            float Weight(int trust) { g.Set(Stat.Trust, trust, "test"); return card.Weight; }
            Assert.AreEqual(2, Weight(10)); Assert.AreEqual(1, Weight(50)); Assert.AreEqual(.5f, Weight(90));
        }

        [TestCase(2, 2200)] [TestCase(3, 10000)]
        public void Taking_it_pays_and_hurts(int tier, int money)
        {
            Open(tier);
            float heat = g.Get(Stat.Heat), trust = g.Get(Stat.Trust);
            events.Try("7.3");
            Answer("refuse");
            Assert.AreEqual(5000, g.Cash); Assert.AreEqual(heat, g.Get(Stat.Heat)); Assert.AreEqual(trust, g.Get(Stat.Trust));
            events.Try("7.3");
            Answer("accept");
            Assert.AreEqual(5000 + money, g.Cash); Assert.AreEqual(heat + 20, g.Get(Stat.Heat)); Assert.AreEqual(trust - 8, g.Get(Stat.Trust));
            var s = new ReportSheet(g.Core.today);
            Assert.AreEqual(money, s.events.Single().amount);
        }
    }
}
