using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kumarhanenin son gecelerindeki hedef zinciri, gala gecesi ve "alınacak bir şey kalmadı" durumu (#498).
    public class LateGoalsTests
    {
        World oldWorld;
        Crowd oldCrowd;
        Game g;

        Goals Goals => g.Find<Goals>();
        LateGoals Late => g.Find<LateGoals>();

        [SetUp]
        public void Up()
        {
            oldWorld = World.I;
            oldCrowd = Crowd.I;
            World.I = null;
            Crowd.I = null;
        }

        [TearDown]
        public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            World.I = oldWorld;
            Crowd.I = oldCrowd;
        }

        /// Döşenmiş kumarhanede gündüz açar.
        void OpenCasino(bool furnish = true)
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame(498);
            Assert.IsNull(g.Find<Moving>().Jump(3));
            if (furnish)
            {
                g.Find<Renovation>().DoAll();
                g.Find<Rooms>().OpenAll();
                var staff = g.Find<Staff>();
                foreach (var type in new[] { "roulette", "roulette", "roulette", "roulette", "roulette", "roulette", "roulette", "roulette", "blackjack", "blackjack", "hilo", "barbut", "slot" })
                {
                    var d = Catalog.Get(type).NewData();
                    d.id = g.Venue.hall.nextId++;
                    if (HouseEdge.Of(type) is { machine: false } game && game.rules.Length > 1) HouseEdge.SetRule(d, game.rules.Length - 1);
                    g.Venue.hall.items.Add(d);
                    if (Staff.NeedsDealer(d)) staff.Assign(staff.ForceHire(Role.Dealer), d.id);
                }
                var bar = Catalog.Get("bar").NewData();
                bar.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(bar);
                staff.ForceHire(Role.Bartender);
                g.Find<Shop>().Settle();
            }
            g.Set(Stat.Cash, 200000, "test");
            g.Set(Stat.Reputation, 80, "test");
            g.Set(Stat.Trust, 85, "test");
        }

        void FinishRegularGoals()
        {
            foreach (var goal in Tycoon.Goals.All) Goals.Force(goal.key);
        }

        void ClearCards()
        {
            var e = g.Find<Events>();
            for (int i = 0; e != null && i < 20; i++)
            {
                if (e.Card == null && g.Phase == Phase.Day) e.Step();
                if (e.Card == null) break;
                if (e.Card.result == null && !e.Card.stuck && e.Card.choices.Find(c => c.why == null) is { } c) e.Pick(c.key);
                if (e.Card != null && (e.Card.result != null || e.Card.stuck)) e.Continue();
            }
        }

        void PlayNight(float startHeat = 0)
        {
            ClearCards();
            g.Set(Stat.Heat, startHeat, "test");
            Assert.IsNull(g.WhyClosed());
            for (int i = 0; i < 50 && !g.SkipNight(); i++)
            {
                var e = g.Find<Events>();
                if (e.Card?.choices.Find(c => c.why == null) is { } c) e.Pick(c.key);
                e.Continue();
            }
            Assert.AreEqual(Phase.Report, g.Phase);
        }

        void Reload(string without = null)
        {
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            if (without != null) file.systems.RemoveAll(s => s.id == without);
            g = Game.Open(Game.FindSystems());
            g.Load(file);
        }

        static float Line(NightReport r, Stat s, string why) => r.lines.Where(l => l.stat == s && l.why == why).Sum(l => l.amount);

        // ---------- ilk balina ödülü ve keşif ----------
        [Test]
        public void First_whale_reward_describes_VIP_events()
        {
            Assert.AreEqual("VIP events come more often", Tycoon.Goals.Of(Tycoon.Goals.FirstWhale).reward);
        }

        [Test]
        public void Game_discovers_late_goals()
        {
            var all = Game.FindSystems();
            Assert.AreEqual(1, all.Count(s => s is LateGoals));
            Assert.AreEqual(nameof(LateGoals), all.Single(s => s is LateGoals).Id);
        }

        // ---------- büyüyen hedef zinciri ----------
        [Test]
        public void Late_goal_targets_and_bonuses_grow_every_step()
        {
            for (int i = 0; i < 10; i++)
            {
                Assert.Greater(LateGoalNumbers.Target(i + 1), LateGoalNumbers.Target(i));
                Assert.Greater(LateGoalNumbers.Bonus(i + 1), LateGoalNumbers.Bonus(i));
                var goal = LateGoals.GoalOf(i);
                Assert.IsNotEmpty(goal.key);
                Assert.IsNotEmpty(goal.text);
                Assert.IsNotEmpty(goal.reward);
                Assert.IsFalse(LangCheck.IsTurkish(goal.text), goal.text);
                Assert.IsFalse(LangCheck.IsTurkish(goal.reward), goal.reward);
            }
        }

        [Test]
        public void Late_goals_wait_until_all_casino_goals_are_done()
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame(1);
            g.MoveIn(VenueDefs.Of(1).Make(), 0);
            Assert.IsFalse(Late.Active);
            Assert.IsNull(Late.Current);

            g.OpenMap();
            g.MoveIn(VenueDefs.Of(2).Make(), 0);
            Assert.IsFalse(Late.Active);

            g.OpenMap();
            g.MoveIn(VenueDefs.Of(3).Make(), 0);
            Assert.IsFalse(Late.Active, "kumarhane hedefleri bitmeden açılmaz");
            Assert.IsNull(Late.Current);

            FinishRegularGoals();
            Assert.IsTrue(Late.Active);
            Assert.IsNotNull(Late.Current);
            Assert.AreEqual(LateGoalNumbers.Target(0), Late.Target);
        }

        [Test]
        public void Escalating_chain_tracks_profit_pays_rewards_and_grows()
        {
            OpenCasino();
            FinishRegularGoals();
            var goalEvents = new List<string>();
            var lateEvents = new List<string>();
            Goals.Reached += x => goalEvents.Add(x.key);
            Late.Reached += x => lateEvents.Add(x.key);

            int firstTarget = Late.Target;
            int firstBonus = LateGoalNumbers.Bonus(0);
            bool finished = false;
            for (int night = 0; night < 15 && !finished; night++)
            {
                PlayNight(startHeat: 40);
                if (Late.Step > 0)
                {
                    finished = true;
                    Assert.AreEqual(1, Late.Step);
                    Assert.AreEqual(0, Late.Earned);
                    Assert.Greater(Late.Target, firstTarget);
                    Assert.AreEqual(firstBonus, Line(g.Report, Stat.Cash, LateGoals.MilestoneReason(0)), .01f);
                    Assert.AreEqual(-LateGoalNumbers.HeatDrop, Line(g.Report, Stat.Heat, LateGoals.MilestoneReason(0)), .01f);
                    CollectionAssert.Contains(g.Report.solved, "Goal: " + LateGoals.GoalOf(0).text);
                    CollectionAssert.Contains(goalEvents, LateGoals.GoalOf(0).key);
                    CollectionAssert.Contains(lateEvents, LateGoals.GoalOf(0).key);
                }
                else
                {
                    Assert.GreaterOrEqual(Late.Earned, 0);
                    g.NextDay();
                }
            }
            Assert.IsTrue(finished, "ilk geç oyun hedefi makul sayıda gecede tamamlanmalı");
        }

        [Test]
        public void Late_goals_survive_reload_and_old_saves_load_cleanly()
        {
            OpenCasino();
            FinishRegularGoals();
            Assert.IsTrue(Late.ForceStep());
            Assert.AreEqual(1, Late.Step);
            Assert.IsTrue(Late.BookGala());
            Assert.IsTrue(Late.GalaBooked);

            Reload();
            Assert.AreEqual(1, Late.Step);
            Assert.AreEqual(0, Late.Earned);
            Assert.IsTrue(Late.GalaBooked);

            Reload(without: nameof(LateGoals));
            Assert.AreEqual(0, Late.Step);
            Assert.AreEqual(0, Late.Earned);
            Assert.IsFalse(Late.GalaBooked);
        }

        // ---------- alınacak bir şey kalmadı ----------
        [Test]
        public void Nothing_left_to_buy_checks_rooms_expansion_and_renovations()
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame(2);
            g.MoveIn(VenueDefs.Of(1).Make(), 0);
            Assert.IsFalse(LateGoals.NothingLeftToBuy(g));

            g.OpenMap();
            g.MoveIn(VenueDefs.Of(2).Make(), 0);
            Assert.IsFalse(LateGoals.NothingLeftToBuy(g));

            OpenCasino(furnish: false);
            g.Set(Stat.Cash, 500000, "test");
            Assert.IsFalse(LateGoals.NothingLeftToBuy(g), "odalar, genişletme ve tadilatlar eksik");

            g.Find<Renovation>().DoAll();
            Assert.IsFalse(LateGoals.NothingLeftToBuy(g), "odalar ve genişletme eksik");

            g.Find<Rooms>().OpenAll();
            Assert.IsFalse(LateGoals.NothingLeftToBuy(g), "salon genişletme eksik");

            Assert.IsTrue(g.Find<Rooms>().BuyWider());
            Assert.IsTrue(Rooms.Has(RoomKind.Office), "slot salonu satılmayınca müdür odası da sığar (#960)");
            Assert.IsTrue(g.Find<Rooms>().Buy(Parcel.Deeper)); Assert.IsTrue(g.Find<Rooms>().Buy(Parcel.Yard));
            g.Find<Rooms>().OpenAll(); // arsalarla sayım odasına da yer açıldı (#1004)
            Assert.IsFalse(LateGoals.NothingLeftToBuy(g), "oda basamakları eksik");
            while (g.Find<Rooms>().RaiseAll()) { }
            Assert.IsTrue(LateGoals.NothingLeftToBuy(g));
        }

        // ---------- gala gecesi ----------
        [Test]
        public void Gala_night_booking_cancellation_and_restrictions()
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame(3);
            g.MoveIn(VenueDefs.Of(2).Make(), 0);
            g.Set(Stat.Cash, 100000, "test");
            Assert.IsFalse(Late.CanShowGala);
            Assert.IsNotNull(Late.WhyNotGala());
            Assert.IsFalse(Late.BookGala());

            OpenCasino();
            g.Set(Stat.Cash, LateGoalNumbers.GalaFee - 1, "test");
            Assert.AreEqual("Not enough cash", Late.WhyNotGala());
            Assert.IsFalse(Late.BookGala());

            g.Set(Stat.Cash, 100000, "test");
            Assert.IsNull(Late.WhyNotGala());
            Assert.IsTrue(Late.BookGala());
            Assert.IsTrue(Late.GalaBooked);
            Assert.AreEqual(100000 - LateGoalNumbers.GalaFee, g.Cash);
            Assert.IsFalse(Late.BookGala(), "aynı gece iki kez alınmaz");

            Assert.IsTrue(Late.CancelGala());
            Assert.IsFalse(Late.GalaBooked);
            Assert.AreEqual(100000, g.Cash);
            Assert.AreEqual(0, Late.GalaWait, "iptal bekleme başlatmaz");

            Assert.IsTrue(g.OpenNight());
            Assert.AreEqual("Only by day", Late.WhyNotGala());
            Assert.IsFalse(Late.BookGala());

            OpenCasino();
            g.Set(Stat.Cash, 100000, "test");
            Assert.IsTrue(Late.BookGala());
            Assert.IsTrue(g.OpenNight());
            Assert.AreEqual("Already booked for tonight", Late.WhyNotGala());
            Assert.IsFalse(Late.CancelGala(), "kapılar açılınca iptal edilmez");
        }

        [Test]
        public void Gala_night_boosts_the_night_and_enforces_cooldown()
        {
            OpenCasino();
            float baseDemand = g.Value(Mod.Demand);
            float baseVips = g.Value(VipRoom.Guests);
            float baseDrinks = g.Value(Mod.DrinkIncome);
            float baseAppeal = g.Value(Mod.Appeal);
            float baseHeatGain = g.Value(Mod.HeatGain);

            Assert.IsTrue(Late.BookGala());
            Assert.AreEqual(baseDemand * LateGoalNumbers.GalaDemand, g.Value(Mod.Demand), .01f);
            Assert.AreEqual(baseVips + LateGoalNumbers.GalaVips * RestaurantNumbers.Guests, g.Value(VipRoom.Guests), .01f); // lokanta da açık (#935)
            Assert.AreEqual(baseDrinks * LateGoalNumbers.GalaDrinks, g.Value(Mod.DrinkIncome), .01f);
            Assert.AreEqual(baseAppeal + LateGoalNumbers.GalaAppeal, g.Value(Mod.Appeal), .01f);
            Assert.AreEqual(baseHeatGain * LateGoalNumbers.GalaHeatTimes, g.Value(Mod.HeatGain), .01f);

            int bookedNight = g.Night;
            PlayNight(startHeat: 30);
            int guests = g.Find<NightShift>().Sim.Guests.Count;
            Assert.Greater(guests, 0);
            Assert.AreEqual(guests * LateGoalNumbers.GalaCover, Line(g.Report, Stat.Cash, LateGoals.GalaCoverName), .01f);
            Assert.AreEqual(LateGoalNumbers.GalaReputation, Line(g.Report, Stat.Reputation, LateGoals.GalaName), .01f);
            Assert.AreEqual(-LateGoalNumbers.GalaHeatDrop, Line(g.Report, Stat.Heat, LateGoals.GalaName), .01f);
            Assert.IsTrue(g.Report.good.Any(x => x.Contains("Gala night")));

            g.NextDay();
            for (int i = 0; i < LateGoalNumbers.GalaRest; i++)
            {
                Assert.AreEqual(LateGoalNumbers.GalaRest - i, Late.GalaWait);
                Assert.IsNotNull(Late.WhyNotGala());
                Assert.IsFalse(Late.BookGala());
                Reload();
                g.Core.night++;
            }
            g.Set(Stat.Cash, 100000, "test");
            Assert.AreEqual(bookedNight + LateGoalNumbers.GalaRest + 1, g.Night);
            Assert.AreEqual(0, Late.GalaWait);
            Assert.IsNull(Late.WhyNotGala());
            Assert.IsTrue(Late.BookGala());
        }

        [Test]
        public void Dev_helpers_finish_late_goal_and_book_gala()
        {
            OpenCasino();
            Assert.IsFalse(Late.ForceStep(), "sabit hedefler bitmeden çalışmaz");
            FinishRegularGoals();
            Assert.IsTrue(Late.ForceStep());
            Assert.AreEqual(1, Late.Step);

            g.Set(Stat.Cash, 100, "test");
            Assert.IsNull(Late.BookGalaNow());
            Assert.IsTrue(Late.GalaBooked);
        }
    }
}
