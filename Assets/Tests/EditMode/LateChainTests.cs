using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Son 15 gecenin hedefleri (#543): ne zaman açılır, galanın ücreti hedefe nasıl yansır, galanın getirisi ne yazar.
    public class LateChainTests
    {
        World oldWorld; Crowd oldCrowd; UnityEngine.Random.State oldRandom;
        Game g;
        Goals Goals => g.Find<Goals>();
        LateGoals Late => g.Find<LateGoals>();

        [SetUp] public void Up() { (oldWorld, oldCrowd) = (World.I, Crowd.I); oldRandom = UnityEngine.Random.state; World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; (World.I, Crowd.I) = (oldWorld, oldCrowd); UnityEngine.Random.state = oldRandom; }

        void Casino()
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(543);
            Assert.IsNull(g.Find<Moving>().Jump(3));
            var staff = g.Find<Staff>();
            for (int i = 0; i < 6; i++)
            {
                var d = Catalog.Get("roulette").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d);
                staff.Assign(staff.ForceHire(Role.Dealer), d.id);
            }
            g.Find<Shop>().Settle();
            g.Set(Stat.Cash, 300000, "test"); g.Set(Stat.Reputation, 80, "test");
        }

        void Night()
        {
            var e = g.Find<Events>();
            void Answer() { for (int i = 0; i < 20 && e.Card != null; i++) { if (e.Card.result == null && e.Card.choices.Find(c => c.why == null) is { } c) e.Pick(c.key); e.Continue(); } }
            Answer();
            Assert.IsNull(g.WhyClosed());
            for (int i = 0; i < 50 && !g.SkipNight(); i++) Answer();
            Assert.AreEqual(Phase.Report, g.Phase);
        }

        // ---------- ne zaman açılır ----------
        [Test] public void Number_one_opens_the_chain_while_other_goals_are_still_open()
        {
            Casino();
            Assert.IsFalse(Late.Active);
            Assert.IsTrue(Goals.Reach(Goals.NumberOne));
            Assert.Greater(Goals.Open.Count, 0);
            Assert.IsTrue(Late.Active);
        }

        [Test] public void The_last_fifteen_nights_open_the_chain_for_everyone()
        {
            Casino();
            g.Venue.moved = LateGoalNumbers.OpenNight - 1; // yeni taşınmış: kumarhanede geçen geceler açmasın (#650)
            g.Core.night = LateGoalNumbers.OpenNight - 1; Assert.IsFalse(Late.Active);
            g.Core.night = LateGoalNumbers.OpenNight; Assert.IsTrue(Late.Active);
            Assert.AreEqual(Tuning.Nights - 15, LateGoalNumbers.OpenNight);
        }

        [Test] public void Smaller_venues_never_see_it()
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(1); g.MoveIn(VenueDefs.Of(1).Make(), 0);
            g.Core.night = Tuning.Nights;
            Assert.IsFalse(Late.Active, "1. mekân 60. gecede bile geç hedef açmaz");

            g.OpenMap(); g.MoveIn(VenueDefs.Of(2).Make(), 0);
            g.Core.night = LateGoalNumbers.ClubOpenNight - 1;
            Assert.IsFalse(Late.Active, "2. mekân 5 sessiz gece ve orta oyun öncesi açılmaz");
            g.Core.night = LateGoalNumbers.OpenNight;
            Assert.IsTrue(Late.Active, "2. mekân son 15 gecede geç hedef zincirini açar");
        }

        /// Kumarhanede gecelik kâr ortancası 11.636 dolar (docs/DENGE.md): son 15 gecede en az dört ödül, iki ödül arası en çok dört gece.
        [Test] public void A_usual_casino_gets_a_reward_every_few_nights()
        {
            const int usual = 11636;
            int step = 0, earned = 0, quiet = 0;
            for (int night = LateGoalNumbers.OpenNight; night <= Tuning.Nights; night++)
            {
                earned += usual; quiet++;
                if (earned < LateGoalNumbers.Target(step)) continue;
                Assert.LessOrEqual(quiet, 4, $"{step + 1}. hedef");
                step++; earned = quiet = 0;
            }
            Assert.GreaterOrEqual(step, 4);
        }

        // ---------- gala ve hedef ----------
        /// Ücret kasadan ve gecenin kârından bir kez çıkar, hedeften düşülmez.
        [Test] public void The_gala_fee_is_paid_once_and_not_taken_from_the_goal()
        {
            Casino();
            g.Core.night = LateGoalNumbers.OpenNight;
            for (int i = 0; i < 6; i++) Assert.IsTrue(Late.ForceStep()); // bir gecede bitmeyecek kadar büyük hedef
            Late.Data.galaHalf = false; // tam ücretli gala (#650)
            int step = Late.Step;
            Assert.IsTrue(Late.BookGala());
            Night();
            Assert.AreEqual(step, Late.Step);
            Assert.AreEqual(-LateGoalNumbers.GalaFee, g.Report.lines.Where(l => l.why == LateGoals.GalaName && l.stat == Stat.Cash).Sum(l => l.amount), .01f);
            Assert.Greater(Late.Earned, 0, "ücret düşülseydi ilerleme sıfırdı");
            Assert.Less(Late.Earned, LateGoalNumbers.GalaFee);
            Assert.AreEqual(g.Report.Profit + LateGoalNumbers.GalaFee, Late.Earned, "ücret gecenin kârından bir kez düşer (#596)");
        }

        [Test] public void The_gala_text_says_every_number()
        {
            foreach (var part in new[] { "$120", "35% more guests", "VIPs need a VIP room", "50% more", "Appeal +10", "Reputation +6", "heat -8", "heat gain x0.7", "Whale", "VIP table", "5% edge or less" })
                StringAssert.Contains(part, LateGoals.GalaAbout);
            Assert.IsFalse(LangCheck.IsTurkish(LateGoals.GalaAbout));
        }
    }
}
