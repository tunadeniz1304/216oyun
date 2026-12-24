using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Muhasebeci rüşveti gizler (#403): Haydar'a ödenen ısıyı daha çok düşürür, tutan vergi rüşveti ısı getirmez.
    public class AccountantBribeTests
    {
        World oldWorld; Crowd oldCrowd; Game g; Events events; Staff staff; Goals goals;

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; World.I = oldWorld; Crowd.I = oldCrowd; }

        void Open(int tier, bool accountant, int seed = 7)
        {
            g = Make.Map(events = new Events(new RumourEvent(), new TaxEvent(), new CommissionerEvent()), new Police(), staff = new Staff(), goals = new Goals());
            g.Core.seed = seed; g.MoveIn(Make.Room(tier), 0); g.Core.night = 10;
            g.Set(Stat.Cash, 20000, "test"); g.Set(Stat.Heat, 80, "test");
            if (accountant) staff.ForceHire(Role.Accountant);
        }
        /// Kartta key seçilince ısının değişimi.
        float Change(string id, string key) { Assert.IsNull(events.Try(id)); float heat = g.Get(Stat.Heat); events.Pick(key); return g.Get(Stat.Heat) - heat; }

        [TestCase(2, false, -10)] [TestCase(2, true, -12)] [TestCase(3, false, -20)] [TestCase(3, true, -24)]
        public void Paying_Haydar_lowers_more_heat_with_an_accountant(int tier, bool accountant, float change)
        {
            Open(tier, accountant); int cash = g.Cash;
            Assert.AreEqual(change, Change("5.1", "pay"), .01f);
            Assert.AreEqual(cash - PoliceNumbers.Haydar[tier - 1], g.Cash, "bedeli aynı");
        }
        [Test] public void It_also_works_when_a_raid_is_rumoured()
        {
            Open(2, true); Assert.IsTrue(g.OpenNight(), g.WhyClosed()); g.Tick(1);
            Assert.AreEqual(-12, Change("5.3", "pay"), .01f);
        }
        [Test] public void It_adds_to_the_reward_of_the_quiet_nights()
        {
            Open(2, true); Assert.IsTrue(goals.Reach(VenueDefs.FiveQuietNights));
            Assert.AreEqual(-14 * 1.2f, Change("5.1", "pay"), .01f);
        }
        [Test] public void Refusing_costs_the_same() { Open(2, true); Assert.AreEqual(PoliceNumbers.RefuseHeat, Change("5.1", "refuse"), .01f); }

        [Test] public void A_bribe_the_inspector_takes_leaves_no_heat()
        {
            int took = 0, refused = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                Open(2, true, seed * 31); float change = Change("5.5", "bribe");
                bool ok = events.Card.result == EventTexts.Get("5.5").Option("bribe").result;
                if (ok) took++; else refused++;
                Assert.AreEqual(ok ? 0 : PoliceNumbers.TaxRefusedHeat, change, .01f, "geri çevireni gizleyemez");
                Sim.Hold = false;
            }
            Assert.Greater(took, 0); Assert.Greater(refused, 0);
        }

        [Test] public void The_hire_screen_says_it() { StringAssert.Contains("Haydar", StaffTuning.About(Role.Accountant)); StringAssert.Contains("20%", StaffTuning.About(Role.Accountant)); }
    }
}
