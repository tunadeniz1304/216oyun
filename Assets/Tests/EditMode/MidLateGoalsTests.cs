using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Orta/son oyun temposu, 2. mekân geç hedefleri, kulüp galası, 60. gece kapanış hedefi ve gala açıklamaları (#604).
    public class MidLateGoalsTests
    {
        World oldWorld;
        Crowd oldCrowd;
        UnityEngine.Random.State oldRandom;
        Game g;

        Goals Goals => g.Find<Goals>();
        LateGoals Late => g.Find<LateGoals>();

        [SetUp]
        public void Up()
        {
            oldWorld = World.I;
            oldCrowd = Crowd.I;
            oldRandom = UnityEngine.Random.state;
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
            UnityEngine.Random.state = oldRandom;
        }

        /// 2. veya 3. mekânda oynanabilir salon kurar.
        void OpenVenue(int tier, int seed = 604)
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame(seed);
            Assert.IsNull(g.Find<Moving>().Jump(tier));
            g.Find<Renovation>().DoAll();
            g.Find<Rooms>().OpenAll();
            var staff = g.Find<Staff>();
            string[] tables = tier == 2
                ? new[] { "roulette", "roulette", "blackjack", "blackjack", "hilo", "barbut", "slot" }
                : new[] { "roulette", "roulette", "roulette", "roulette", "blackjack", "blackjack", "hilo", "barbut", "slot" };
            foreach (var type in tables)
            {
                var d = Catalog.Get(type).NewData();
                d.id = g.Venue.hall.nextId++;
                if (HouseEdge.Of(type) is { machine: false } game && game.rules.Length > 1)
                    HouseEdge.SetRule(d, game.rules.Length - 1);
                g.Venue.hall.items.Add(d);
                if (Staff.NeedsDealer(d)) staff.Assign(staff.ForceHire(Role.Dealer), d.id);
            }
            var bar = Catalog.Get("bar").NewData();
            bar.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(bar);
            staff.ForceHire(Role.Bartender);
            g.Find<Shop>().Settle();
            g.Set(Stat.Cash, 120000, "test");
            g.Set(Stat.Reputation, tier == 2 ? 55 : 80, "test");
            g.Set(Stat.Trust, 85, "test");
        }

        void OpenCoffeeHouse(int night)
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame(1);
            g.MoveIn(VenueDefs.Of(1).Make(), 0);
            g.Core.night = night;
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

        static float Line(NightReport r, Stat s, string why) =>
            r.lines.Where(l => l.stat == s && l.why == why).Sum(l => l.amount);

        // ---------- 1. ve 2. mekân açılış kuralları ----------
        [Test]
        public void Coffee_house_opens_profit_goals_after_its_two_goals_but_never_the_final_or_gala()
        {
            OpenCoffeeHouse(Tuning.Nights);
            Goals.Force(VenueDefs.FirstRenovation);
            Assert.IsFalse(Late.Active, "iki sabit hedef bitmeden açılmaz");
            Assert.IsNull(Late.Current);
            Goals.Force(VenueDefs.SecondTable);

            Assert.IsTrue(Goals.AllowsLateGoals(1, Tuning.Nights));
            Assert.IsTrue(Late.Active);
            Assert.AreEqual(1, Late.Current.tier);
            Assert.AreEqual("Opens at venue 2", Late.WhyNotGala());
            Assert.IsFalse(Late.FinalActive);
            Assert.IsNull(Late.FinalGoal);
            Assert.IsFalse(Late.CanShowGala);
            Assert.IsFalse(Late.BookGala());
        }

        [Test]
        public void Club_opens_late_goals_after_five_quiet_nights_and_in_mid_late_game()
        {
            OpenVenue(2);
            g.Core.night = 18;
            Assert.IsFalse(Goals.IsDone(VenueDefs.FiveQuietNights));
            Assert.IsFalse(Late.Active, "5 sessiz gece bitmeden ve 35. gece öncesi açılmaz");
            Assert.IsFalse(Late.CanShowGala);
            Assert.AreEqual("Finish 5 quiet nights first", Late.WhyNotGala());

            // 5 sessiz gece bitince hemen açılır: 24 gecelik boşluk oluşmaz
            Goals.Force(VenueDefs.FiveQuietNights);
            Assert.IsTrue(Goals.TierDone(2));
            Assert.IsTrue(Goals.AllowsLateGoals(2, 18));
            Assert.IsTrue(Late.Active);
            Assert.IsNotNull(Late.Current);
            Assert.AreEqual(LateGoalNumbers.Target(0, 2), Late.Target);
            Assert.IsTrue(Late.CanShowGala);
            Assert.IsNull(Late.WhyNotGala());

            // 5 sessiz gece bitmese bile orta/son oyunda (ClubOpenNight ve son 15 gece) açılır
            Game.Close();
            OpenVenue(2, seed: 605);
            g.Core.night = LateGoalNumbers.ClubOpenNight - 1;
            Assert.IsFalse(Late.Active);
            g.Core.night = LateGoalNumbers.ClubOpenNight;
            Assert.IsTrue(Late.Active);
            Assert.IsTrue(Late.CanShowGala);
            g.Core.night = LateGoalNumbers.OpenNight;
            Assert.IsTrue(Late.Active);
            Assert.IsTrue(Late.FinalActive);
        }

        /// 1. mekân hedefi yalnız kendi ödülünü verir; kumarhanenin ödülü, sayacı ve yarı fiyat galası yerinde kalır (#1377).
        [Test]
        public void Coffee_house_milestone_pays_only_its_own_reward()
        {
            OpenCoffeeHouse(5);
            Goals.Force(VenueDefs.FirstRenovation);
            Goals.Force(VenueDefs.SecondTable);
            var announced = new List<string>();
            Goals.Reached += x => announced.Add(x.key);

            for (int step = 0; step < 4; step++)
            {
                g.Set(Stat.Heat, 50, "test");
                g.Set(Stat.Reputation, 30, "test");
                int cash = g.Cash, lines = g.Core.today.lines.Count;
                var goal = Late.Current;
                StringAssert.Contains(Lang.Money(LateGoalNumbers.Bonus(step, 1)), goal.reward);
                Assert.IsTrue(Late.ForceStep());

                Assert.AreEqual(cash + LateGoalNumbers.Bonus(step, 1), g.Cash, $"{step + 1}. hedef");
                Assert.AreEqual(50 - LateGoalNumbers.CoffeeHeatDrop, g.Get(Stat.Heat), .01f);
                Assert.AreEqual(30 + LateGoalNumbers.CoffeeReputation, g.Get(Stat.Reputation), .01f);
                Assert.IsTrue(g.Core.today.lines.Skip(lines).All(l => l.why == LateGoals.CoffeeMilestoneReason(step)));
                Assert.AreEqual(step + 1, Late.TierStep);
                Assert.AreEqual(step + 1, Late.Step);
                Assert.AreEqual($"coffee-late-{step + 1}", announced.Last());
            }
            Assert.AreEqual(4, announced.Count, "her hedef bir kez duyurulur");
            Assert.AreEqual(0, Late.Data.step);
            Assert.IsFalse(Late.Data.galaHalf);
        }

        /// Hedef kartındaki sayılar o mekânın gerçekten istediği ve ödediği sayılardır (#1377).
        [Test]
        public void Goal_card_shows_the_numbers_of_its_own_venue([Values(1, 2, 3)] int tier)
        {
            for (int step = 0; step < 5; step++)
            {
                var goal = LateGoals.GoalOf(step, tier);
                Assert.AreEqual(tier, goal.tier);
                Assert.AreEqual($"Earn {Lang.Money(LateGoalNumbers.Target(step, tier))} profit", goal.text);
                StringAssert.StartsWith(Lang.Money(LateGoalNumbers.Bonus(step, tier)) + ",", goal.reward);
                StringAssert.EndsWith($"late-{step + 1}", goal.key);
            }
        }

        // ---------- 2. mekân ara hedef temposu ve ödülleri ----------
        [Test]
        public void Club_milestones_complete_every_few_nights_and_reward_cash_reputation_and_heat()
        {
            // Tipik 2. mekân kârıyla ($2,757) 16 gecede en az 5 basamak biter ve her basamak en çok 4 gece sürer
            const int usualClub = 2757;
            int step = 0, earned = 0, quiet = 0;
            for (int night = 22; night < 38; night++)
            {
                earned += usualClub;
                quiet++;
                if (earned < LateGoalNumbers.Target(step, 2)) continue;
                Assert.LessOrEqual(quiet, 4, $"2. mekân {step + 1}. basamak çok uzun sürdü");
                step++;
                earned = quiet = 0;
            }
            Assert.GreaterOrEqual(step, 5, "2. mekânda 16 gecede en az 5 ara hedef bitmeli");

            OpenVenue(2);
            Goals.Force(VenueDefs.FiveQuietNights);
            var announced = new List<string>();
            Goals.Reached += x => announced.Add(x.key);

            int firstTarget = Late.Target;
            int firstBonus = LateGoalNumbers.Bonus(0, 2);
            bool finished = false;
            for (int night = 0; night < 12 && !finished; night++)
            {
                PlayNight(startHeat: 30);
                if (Late.TierStep > 0)
                {
                    finished = true;
                    Assert.AreEqual(1, Late.TierStep);
                    Assert.AreEqual(1, Late.Step);
                    Assert.AreEqual(0, Late.Earned);
                    Assert.Greater(Late.Target, firstTarget);
                    Assert.AreEqual(firstBonus, Line(g.Report, Stat.Cash, LateGoals.ClubMilestoneReason(0)), .01f);
                    Assert.AreEqual(LateGoalNumbers.ClubReputation, Line(g.Report, Stat.Reputation, LateGoals.ClubMilestoneReason(0)), .01f);
                    Assert.AreEqual(-LateGoalNumbers.ClubHeatDrop, Line(g.Report, Stat.Heat, LateGoals.ClubMilestoneReason(0)), .01f);
                    CollectionAssert.Contains(g.Report.solved, "Goal: " + LateGoals.GoalOf(0, 2).text);
                    CollectionAssert.Contains(announced, LateGoals.GoalOf(0, 2).key);
                }
                else
                {
                    g.NextDay();
                }
            }
            Assert.IsTrue(finished, "2. mekânda ilk ara hedef makul sayıda gecede tamamlanmalı");

            g.NextDay();
            Reload();
            Assert.AreEqual(1, Late.TierStep);
            Assert.AreEqual(1, Late.Step);

            // 3. mekâna geçince kumarhane hedefleri sıfırdan ($20,000) başlar, toplam Step geri gitmez
            g.OpenMap();
            g.MoveIn(VenueDefs.Of(3).Make(), 0);
            g.Core.night = LateGoalNumbers.OpenNight;
            Assert.IsTrue(Late.Active);
            Assert.AreEqual(0, Late.TierStep);
            Assert.AreEqual(1, Late.Step);
            Assert.AreEqual(LateGoalNumbers.Target(0, 3), Late.Target);
        }

        // ---------- 2. mekân kulüp galası ----------
        [Test]
        public void Club_gala_scales_to_nightclub_applies_mods_refunds_on_move_and_never_spawns_whale()
        {
            OpenVenue(2);
            Goals.Force(VenueDefs.FiveQuietNights);

            Assert.AreEqual(LateGoalNumbers.ClubGalaFee, Late.GalaFee);
            Assert.AreEqual(LateGoals.ClubNightName, Late.GalaTitle);
            Assert.AreEqual(LateGoals.ClubGalaAbout, Late.GalaAboutText);

            float baseDemand = g.Value(Mod.Demand);
            float baseVips = g.Value(VipRoom.Guests);
            float baseDrinks = g.Value(Mod.DrinkIncome);
            float baseAppeal = g.Value(Mod.Appeal);
            float baseHeatGain = g.Value(Mod.HeatGain);

            int cashBefore = g.Cash;
            Assert.IsTrue(Late.BookGala());
            Assert.AreEqual(cashBefore - LateGoalNumbers.ClubGalaFee, g.Cash);
            Assert.AreEqual(baseDemand * LateGoalNumbers.ClubGalaDemand, g.Value(Mod.Demand), .01f);
            Assert.AreEqual(baseVips + LateGoalNumbers.ClubGalaVips, g.Value(VipRoom.Guests), .01f);
            Assert.AreEqual(baseDrinks * LateGoalNumbers.ClubGalaDrinks, g.Value(Mod.DrinkIncome), .01f);
            Assert.AreEqual(baseAppeal + LateGoalNumbers.ClubGalaAppeal, g.Value(Mod.Appeal), .01f);
            Assert.AreEqual(baseHeatGain * LateGoalNumbers.ClubGalaHeatTimes, g.Value(Mod.HeatGain), .01f);

            // Gündüz iptal edilince $6,000 tam iade edilir ve bekleme başlamaz
            Assert.IsTrue(Late.CancelGala());
            Assert.AreEqual(cashBefore, g.Cash);
            Assert.IsFalse(Late.GalaBooked);
            Assert.AreEqual(0, Late.GalaWait);

            // Taşınınca gündüz ödenen kulüp galası bedeli tam iade edilir (eski mekân satış bedeli hariç)
            Assert.IsTrue(Late.BookGala());
            int sale = g.Find<OldVenues>().SalePrice(g.Venue);
            g.OpenMap();
            g.MoveIn(VenueDefs.Of(3).Make(), 0);
            Assert.AreEqual(cashBefore + sale, g.Cash, "taşınınca $6,000 kulüp galası bedeli tam iade edilmeli");
            Assert.IsFalse(Late.GalaBooked);
            Assert.AreEqual(0, Late.GalaWait);

            // Kulüpte gece boyunca oynat: gelir/itibar/ısı 2. mekân ölçeğinde, balina yok
            Game.Close();
            OpenVenue(2, seed: 606);
            Goals.Force(VenueDefs.FiveQuietNights);
            Assert.IsTrue(Late.BookGala());
            PlayNight(startHeat: 25);

            int guests = g.Find<NightShift>().Sim.Guests.Count;
            Assert.Greater(guests, 0);
            Assert.AreEqual(guests * LateGoalNumbers.ClubGalaCover, Line(g.Report, Stat.Cash, LateGoals.GalaCoverName), .01f);
            Assert.AreEqual(LateGoalNumbers.ClubGalaReputation, Line(g.Report, Stat.Reputation, LateGoals.GalaName), .01f);
            Assert.AreEqual(-LateGoalNumbers.ClubGalaHeatDrop, Line(g.Report, Stat.Heat, LateGoals.GalaName), .01f);
            Assert.IsTrue(g.Report.good.Any(x => x.Contains(LateGoals.ClubNightName)));
            Assert.IsNull(g.Find<Whales>().Here);
            Assert.IsFalse(g.Find<NightShift>().Sim.Guests.Any(x => x.kind == GuestType.Whale), "2. mekânda balina gelmemeli");
        }

        // ---------- 60. gece kapanış hedefi ----------
        [TestCase(2)]
        [TestCase(3)]
        public void Final_stretch_goal_runs_through_night_60_for_club_and_casino(int tier)
        {
            OpenVenue(tier, seed: 604 + tier);
            g.Core.night = LateGoalNumbers.OpenNight - 1;
            Assert.IsFalse(Late.FinalActive);
            Assert.IsNull(Late.FinalGoal);

            g.Core.night = LateGoalNumbers.OpenNight;
            Assert.IsTrue(Late.FinalActive);
            Assert.AreEqual(LateGoals.FinalKey, Late.FinalGoal.key);
            Assert.AreEqual($"{LateGoalNumbers.OpenNight} / {Tuning.Nights}", Late.FinalProgress);

            g.Core.night = 57;
            Assert.IsTrue(Late.FinalActive);
            Assert.AreEqual("57 / 60", Late.FinalProgress);

            var announced = new List<string>();
            Goals.Reached += x => announced.Add(x.key);

            g.Core.night = Tuning.Nights;
            PlayNight(startHeat: 0);

            Assert.IsTrue(Late.Data.finalDone);
            Assert.IsFalse(Late.FinalActive);
            Assert.AreEqual(LateGoalNumbers.FinalBonusFor(tier), Line(g.Report, Stat.Cash, LateGoals.FinalReason), .01f);
            Assert.AreEqual(LateGoalNumbers.FinalReputationFor(tier), Line(g.Report, Stat.Reputation, LateGoals.FinalReason), .01f);
            CollectionAssert.Contains(g.Report.solved, "Goal: " + LateGoals.FinalGoalOf(tier).text);
            CollectionAssert.Contains(announced, LateGoals.FinalKey);

            // 60. geceden sonra sınırsız devamda tekrar açılmaz ve kayıtta korunur
            g.NextDay();
            Assert.AreEqual(Phase.Over, g.Phase);
            g.KeepPlaying();
            Assert.IsFalse(Late.FinalActive);
            Reload();
            Assert.IsTrue(Late.Data.finalDone);
            Assert.IsFalse(Late.FinalActive);

            // Eski kayıtta (LateGoals kaydı yok) sınırsız modda sahte kapanış hedefi açılmaz
            Reload(without: nameof(LateGoals));
            Assert.IsFalse(Late.Data.finalDone);
            Assert.IsFalse(Late.FinalActive);
        }

        // ---------- gala açıklamaları ----------
        [Test]
        public void Gala_and_club_gala_descriptions_list_every_effect_in_English()
        {
            foreach (var part in new[] { "$120", "+35% guests", "VIPs need a VIP room", "+50% drinks", "Appeal +10", "Reputation +6", "Heat −8", "Heat gain −30%", "Whale", "VIP table", "5% edge or less" })
                StringAssert.Contains(part, LateGoals.GalaAbout);
            Assert.IsFalse(LangCheck.IsTurkish(LateGoals.GalaAbout));

            foreach (var part in new[] { "$45", "+35% guests", "VIPs need a VIP room", "+50% drinks", "Appeal +6", "Reputation +4", "Heat −6", "Heat gain −30%" })
                StringAssert.Contains(part, LateGoals.ClubGalaAbout);
            StringAssert.DoesNotContain("Whale", LateGoals.ClubGalaAbout);
            Assert.IsFalse(LangCheck.IsTurkish(LateGoals.ClubGalaAbout));

            for (int i = 0; i < 6; i++)
            {
                var clubGoal = LateGoals.GoalOf(i, 2);
                Assert.IsFalse(LangCheck.IsTurkish(clubGoal.text), clubGoal.text);
                Assert.IsFalse(LangCheck.IsTurkish(clubGoal.reward), clubGoal.reward);
                Assert.Greater(LateGoalNumbers.Target(i + 1, 2), LateGoalNumbers.Target(i, 2));
                Assert.Greater(LateGoalNumbers.Bonus(i + 1, 2), LateGoalNumbers.Bonus(i, 2));
            }

            foreach (int tier in new[] { 2, 3 })
            {
                var finalGoal = LateGoals.FinalGoalOf(tier);
                Assert.IsFalse(LangCheck.IsTurkish(finalGoal.text), finalGoal.text);
                Assert.IsFalse(LangCheck.IsTurkish(finalGoal.reward), finalGoal.reward);
            }
        }
    }
}
