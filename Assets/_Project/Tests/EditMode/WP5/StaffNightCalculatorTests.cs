using System.Collections.Generic;
using NUnit.Framework;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.Managers;

namespace HouseEdge.Tests
{
    public class StaffNightCalculatorTests
    {
        private static GameState StateWith(int cash)
        {
            GameState state = StaffTestStateFactory.MakeVenueState(VenueTier.Tier1, RoomKind.MainHall, RoomKind.Bar);
            state.Resources.Cash = cash;
            state.Resources.TonightSatisfaction = 50f;
            return state;
        }

        [Test]
        public void PaidNight_ReturnsWagesWithoutTouchingCash_RaisesMorale_AddsFatigue()
        {
            // Maas sorumlulugu (ARCH §2.5/§4.2): hesap nakdi DUSMEZ ve
            // Career.TotalWagesPaid'i artirmaz; tutarlari dondurur, tek dusum
            // NightSimulator.CompleteNight tarafindan yapilir.
            GameState state = StateWith(1000);
            StaffMemberState dealer = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.Honest);
            state.Staff.Add(dealer);

            StaffNightResult result = new StaffNightCalculator().ApplyNight(state, new StaffTestCatalog(), new StaffTestRandom(1));

            Assert.AreEqual(50, result.WagesDue);
            Assert.AreEqual(50, result.WagesPaid);
            Assert.AreEqual(0, result.UnpaidStaffIds.Count);
            Assert.AreEqual(1000, state.Resources.Cash);
            Assert.AreEqual(0, state.Career.TotalWagesPaid);
            Assert.AreEqual(74, dealer.Morale);
            Assert.AreEqual(18, dealer.Fatigue);
            Assert.AreEqual(1, dealer.ConsecutiveNightsWorked);
            Assert.AreEqual(1, dealer.NightsEmployed);
            Assert.AreEqual(3, dealer.Loyalty);
        }

        [Test]
        public void UnpaidNight_MoraleAndLoyaltyFall_CashUntouched()
        {
            GameState state = StateWith(10);
            StaffMemberState dealer = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.Honest);
            state.Staff.Add(dealer);

            StaffNightResult result = new StaffNightCalculator().ApplyNight(state, new StaffTestCatalog(), new StaffTestRandom(2));

            Assert.AreEqual(50, result.WagesDue);
            Assert.AreEqual(0, result.WagesPaid);
            Assert.AreEqual(1, result.UnpaidStaffIds.Count);
            Assert.AreEqual("s1", result.UnpaidStaffIds[0]);
            Assert.AreEqual(10, state.Resources.Cash);
            Assert.AreEqual(62, dealer.Morale); // Honest: -8
            Assert.AreEqual(2, dealer.Loyalty);
        }

        [Test]
        public void PartialCash_PaysInOrder_LeavesRestUnpaid_AndCallerDeductsOnce()
        {
            // Nakitte 75 var, iki kisi 50'ser istiyor: ilki odenir, ikincisi odenemez.
            // Hesap nakde dokunmaz; cagiran (NightSimulator) WagesPaid'i tek seferde duser.
            GameState state = StateWith(75);
            StaffMemberState first = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.Honest);
            StaffMemberState second = StaffTestStateFactory.MakeStaff("s2", StaffRoleKind.Dealer, StaffTrait.Honest);
            state.Staff.Add(first);
            state.Staff.Add(second);

            StaffNightResult result = new StaffNightCalculator().ApplyNight(state, new StaffTestCatalog(), new StaffTestRandom(21));

            Assert.AreEqual(100, result.WagesDue);
            Assert.AreEqual(50, result.WagesPaid);
            Assert.AreEqual(1, result.UnpaidStaffIds.Count);
            Assert.AreEqual("s2", result.UnpaidStaffIds[0]);
            Assert.AreEqual(75, state.Resources.Cash);
            Assert.AreEqual(0, state.Career.TotalWagesPaid);

            // Cagiranin tek dusumu:
            state.Resources.Cash -= result.WagesPaid + result.TheftAmount;
            state.Career.TotalWagesPaid += result.WagesPaid;
            Assert.AreEqual(25, state.Resources.Cash);
            Assert.AreEqual(50, state.Career.TotalWagesPaid);
        }

        [Test]
        public void MoraleAndFatigue_StayInBoundsOverManyNights()
        {
            GameState state = StateWith(100000);
            StaffMemberState dealer = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.Honest);
            dealer.Morale = 99;
            dealer.Fatigue = 99;
            state.Staff.Add(dealer);
            StaffNightCalculator calc = new StaffNightCalculator();
            StaffTestCatalog catalog = new StaffTestCatalog();

            for (int night = 0; night < 25; night++)
            {
                calc.ApplyNight(state, catalog, new StaffTestRandom(night + 1));
                Assert.That(dealer.Morale, Is.InRange(0, 100), "Morale out of range");
                Assert.That(dealer.Fatigue, Is.InRange(0, 100), "Fatigue out of range");
                if (state.Staff.Count == 0) break; // istifa ettiyse sinirlar zaten korunmustur
            }

            state.Resources.Cash = 0;
            StaffMemberState broke = StaffTestStateFactory.MakeStaff("s2", StaffRoleKind.Dealer, StaffTrait.Honest);
            broke.Morale = 2;
            state.Staff.Add(broke);
            for (int night = 0; night < 10 && state.Staff.Contains(broke); night++)
            {
                calc.ApplyNight(state, catalog, new StaffTestRandom(100 + night));
                Assert.That(broke.Morale, Is.InRange(0, 100));
                Assert.That(broke.Fatigue, Is.InRange(0, 100));
                Assert.That(broke.Loyalty, Is.InRange(1, 5));
            }
        }

        [Test]
        public void OnLeave_ResetsFatigueAndIsConsumed()
        {
            GameState state = StateWith(1000);
            StaffMemberState waiter = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Waiter, StaffTrait.Honest);
            waiter.Fatigue = 90;
            waiter.ConsecutiveNightsWorked = 6;
            state.Staff.Add(waiter);
            Assert.IsTrue(StaffManager.SetOnLeave(state, "s1", true));

            StaffNightResult result = new StaffNightCalculator().ApplyNight(state, new StaffTestCatalog(), new StaffTestRandom(3));

            Assert.AreEqual(0, waiter.Fatigue);
            Assert.AreEqual(0, waiter.ConsecutiveNightsWorked);
            Assert.AreEqual(72, waiter.Morale);
            Assert.IsFalse(waiter.IsOnLeaveTonight);
            Assert.AreEqual(50, result.WagesPaid); // ucretli izin
            Assert.AreEqual(0, state.TonightPlan.StaffOnLeaveIds.Count);
        }

        [Test]
        public void WorkingLongEnough_LeaveIsRequested()
        {
            GameState state = StateWith(1000);
            StaffMemberState dealer = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.Honest);
            dealer.ConsecutiveNightsWorked = 10;
            state.Staff.Add(dealer);

            StaffNightResult result = new StaffNightCalculator().ApplyNight(state, new StaffTestCatalog(), new StaffTestRandom(4));

            Assert.IsTrue(dealer.LeaveRequested);
            Assert.AreEqual(1, result.LeaveRequestedStaffIds.Count);
            Assert.AreEqual("s1", result.LeaveRequestedStaffIds[0]);
            int interval = StaffNightCalculator.GetLeaveInterval("s1", 4, 5);
            Assert.That(interval, Is.InRange(4, 5));
        }

        [Test]
        public void IgnoredLeaveRequest_LowersMorale()
        {
            GameState state = StateWith(1000);
            StaffMemberState dealer = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.Honest);
            dealer.LeaveRequested = true;
            state.Staff.Add(dealer);

            new StaffNightCalculator().ApplyNight(state, new StaffTestCatalog(), new StaffTestRandom(5));

            Assert.AreEqual(66, dealer.Morale); // +4 maas, -8 yok sayilan izin
            Assert.IsTrue(dealer.LeaveRequested);
        }

        [Test]
        public void Trait_IsRevealedAfterEmployedNights()
        {
            GameState state = StateWith(1000);
            StaffMemberState dealer = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.Honest);
            dealer.TraitRevealed = false;
            dealer.NightsEmployed = 10;
            state.Staff.Add(dealer);

            StaffNightResult result = new StaffNightCalculator().ApplyNight(state, new StaffTestCatalog(), new StaffTestRandom(6));

            Assert.IsTrue(dealer.TraitRevealed);
            Assert.AreEqual(1, result.TraitRevealedStaffIds.Count);
        }

        [Test]
        public void HonestNeverSteals()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                GameState state = StateWith(10000);
                StaffMemberState dealer = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.Honest);
                dealer.Loyalty = 1;
                dealer.Morale = 5;
                dealer.WagePerNight = 100;
                state.Staff.Add(dealer);

                StaffNightResult result = new StaffNightCalculator().ApplyNight(state, new StaffTestCatalog(), new StaffTestRandom(seed));

                Assert.AreEqual(0, result.TheftAmount, "Honest stole with seed " + seed);
                // Hesap nakde dokunmaz (maas dusumu de cagiranindir): bakiye oldugu gibi kalir.
                Assert.AreEqual(10000, state.Resources.Cash);
            }
        }

        [Test]
        public void LightFingersSometimesSteals_BoundedByWageFraction()
        {
            bool sawTheft = false;
            for (int seed = 1; seed <= 40; seed++)
            {
                GameState state = StateWith(10000);
                StaffMemberState dealer = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.LightFingers);
                dealer.Loyalty = 1;
                dealer.Morale = 10;
                dealer.WagePerNight = 100;
                // D-27: ilk 2 çalışma gecesi muaf; muafiyet sonrası geceyi dene
                // (ApplyNight NightsEmployed'ı artırır: 2 -> bu gece 3. gece).
                dealer.NightsEmployed = 2;
                state.Staff.Add(dealer);

                StaffNightResult result = new StaffNightCalculator().ApplyNight(state, new StaffTestCatalog(), new StaffTestRandom(seed));

                if (result.TheftAmount > 0)
                {
                    sawTheft = true;
                    Assert.That(result.TheftAmount, Is.InRange(15, 35));
                }
                // Hirsizlik ve maas nakitten hesap tarafindan DUSULMEZ; tutarlar
                // sonuc ile doner (WagesPaid 100, TheftAmount yukarida), dusum
                // NightSimulator'da tek seferde yapilir.
                Assert.AreEqual(10000, state.Resources.Cash);
                Assert.AreEqual(100, result.WagesPaid);
            }
            Assert.IsTrue(sawTheft, "LightFingers never stole in 40 seeded nights");
        }

        // D-27: yeni personelin ilk 2 çalışma gecesi hırsızlık muafiyeti.
        [Test]
        public void LightFingers_NewHireExemptForFirstTwoNights()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                GameState state = StateWith(10000);
                StaffMemberState dealer = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.LightFingers);
                dealer.Loyalty = 1;
                dealer.Morale = 10;
                dealer.WagePerNight = 100;
                state.Staff.Add(dealer);
                var calculator = new StaffNightCalculator();
                Assert.AreEqual(0, calculator.ApplyNight(state, new StaffTestCatalog(), new StaffTestRandom(seed)).TheftAmount,
                    "ilk çalışma gecesi çaldı, seed " + seed);
                Assert.AreEqual(0, calculator.ApplyNight(state, new StaffTestCatalog(), new StaffTestRandom(seed)).TheftAmount,
                    "ikinci çalışma gecesi çaldı, seed " + seed);
            }
        }

        [Test]
        public void EagerSometimesGainsSkill_NeverAboveFive()
        {
            bool sawGrowth = false;
            for (int seed = 1; seed <= 40; seed++)
            {
                GameState state = StateWith(10000);
                StaffMemberState dealer = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.Eager);
                dealer.Skill = 2;
                dealer.WagePerNight = 10;
                state.Staff.Add(dealer);

                new StaffNightCalculator().ApplyNight(state, new StaffTestCatalog(), new StaffTestRandom(seed));

                Assert.That(dealer.Skill, Is.InRange(2, 5));
                if (dealer.Skill == 3) sawGrowth = true;
            }
            Assert.IsTrue(sawGrowth, "Eager never gained skill in 40 seeded nights");
        }

        [Test]
        public void LowMoraleUnpaid_EventuallyResignsAndAssignmentsCleared()
        {
            GameState state = StateWith(0);
            StaffMemberState dealer = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.Honest);
            dealer.Morale = 20;
            dealer.Loyalty = 1;
            ItemPlacementState table = new ItemPlacementState { PlacementId = "p1", AssignedDealerStaffId = "s1" };
            state.Venues[0].Rooms.Add(new RoomInstanceState
            {
                RoomInstanceId = "r_extra",
                Kind = RoomKind.MainHall,
                Placements = new List<ItemPlacementState> { table },
            });
            state.Staff.Add(dealer);

            StaffNightCalculator calc = new StaffNightCalculator();
            StaffTestCatalog catalog = new StaffTestCatalog();
            bool resigned = false;
            for (int night = 0; night < 12 && state.Staff.Count > 0; night++)
            {
                StaffNightResult result = calc.ApplyNight(state, catalog, new StaffTestRandom(500 + night));
                if (result.ResignedStaffIds.Contains("s1")) resigned = true;
            }

            Assert.IsTrue(resigned, "Repeatedly unpaid low-morale staff should eventually resign");
            Assert.AreEqual(0, state.Staff.Count);
            Assert.AreEqual("", table.AssignedDealerStaffId);
        }

        [Test]
        public void WorkingManager_HalvesUnpaidMoraleDrop()
        {
            // Mudursuz
            GameState without = StateWith(0);
            StaffMemberState dealerA = StaffTestStateFactory.MakeStaff("d1", StaffRoleKind.Dealer, StaffTrait.Honest);
            without.Staff.Add(dealerA);
            new StaffNightCalculator().ApplyNight(without, new StaffTestCatalog(), new StaffTestRandom(7));

            // Mudurlu (mudurun de maasi odenemez; krupiyenin dususu yariya iner)
            GameState with = StateWith(0);
            StaffMemberState dealerB = StaffTestStateFactory.MakeStaff("d1", StaffRoleKind.Dealer, StaffTrait.Honest);
            StaffMemberState manager = StaffTestStateFactory.MakeStaff("m1", StaffRoleKind.Manager, StaffTrait.Honest);
            with.Staff.Add(dealerB);
            with.Staff.Add(manager);
            new StaffNightCalculator().ApplyNight(with, new StaffTestCatalog(), new StaffTestRandom(7));

            Assert.AreEqual(62, dealerA.Morale);
            Assert.AreEqual(66, dealerB.Morale);
            Assert.Greater(dealerB.Morale, dealerA.Morale);
        }
    }
}
