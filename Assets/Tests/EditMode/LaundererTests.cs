using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// 2. mekâna özel paravan çamaşırcı sistemi (#1266).
    public class LaundererTests
    {
        [TearDown] public void Down() => Game.Close();

        [Test] public void Launderer_is_exclusive_to_venue_2_and_cools_heat_at_night_end()
        {
            var launderer = new Launderer();
            var g = Make.Day(launderer);
            g.Set(Stat.Heat, 20, "Test");
            Assert.IsFalse(launderer.Available, "1. mekânda çamaşırcı olmaz");
            Make.PlayNight(g);
            Assert.AreEqual(20, g.Get(Stat.Heat), 0.01f);
            Assert.AreEqual(1500, g.Cash);

            g.NextDay();
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(new VenueData { tier = 2, name = "Night club", hall = VenueDefs.Of(2).hall() }, 0));
            Assert.IsTrue(launderer.Available, "2. mekânda çamaşırcı aktif");
            g.Set(Stat.Heat, 20, "Test");
            int cashBefore = g.Cash;
            Make.PlayNight(g);
            Assert.AreEqual(20 - Launderer.HeatDrop, g.Get(Stat.Heat), 0.01f);
            Assert.AreEqual(cashBefore - Launderer.NightlyFee, g.Cash);

            g.NextDay();
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(new VenueData { tier = 3, name = "Casino", hall = VenueDefs.Of(3).hall() }, 0));
            Assert.IsFalse(launderer.Available, "3. mekânda çamaşırcı olmaz");
        }

        [Test] public void Launderer_runs_after_debt_so_it_does_not_steal_loan_instalment()
        {
            var launderer = new Launderer();
            var debt = new Debt();
            var g = Make.Map(launderer, debt);
            Assert.IsTrue(g.MoveIn(new VenueData { tier = 2, name = "Night club", hall = VenueDefs.Of(2).hall() }, 0));
            Assert.IsTrue(debt.Borrow(Lender.Shark, 1500));
            int instalment = debt.Of(Lender.Shark).Instalment;
            g.Set(Stat.Heat, 20, "Test");
            g.Set(Stat.Cash, instalment, "Exact instalment");

            Make.PlayNight(g);

            Assert.AreEqual(0, debt.Of(Lender.Shark).misses, "Çamaşırcı borç taksidini kaçırtmamalı");
            Assert.AreEqual(20, g.Get(Stat.Heat), 0.01f, "Taksit ödendikten sonra para kalmayınca çamaşırcı çalışmamalı");
            Assert.Greater(launderer.Order, debt.Order);
            Assert.Greater(launderer.Order, new Costs().Order);
        }
    }
}
