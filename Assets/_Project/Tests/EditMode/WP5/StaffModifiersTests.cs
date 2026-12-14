using NUnit.Framework;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.Tests
{
    public class StaffModifiersTests
    {
        private static GameState State()
        {
            return StaffTestStateFactory.MakeVenueState(VenueTier.Tier2, RoomKind.MainHall, RoomKind.Bar);
        }

        [Test]
        public void DealerLossRatio_FollowsSkillFatigueMoraleTraits()
        {
            StaffMemberState m = StaffTestStateFactory.MakeStaff("d", StaffRoleKind.Dealer, StaffTrait.Honest);

            m.Skill = 5;
            Assert.AreEqual(0f, StaffNightModifiers.GetDealerLossRatio(m), 0.0001f);
            m.Skill = 3;
            Assert.AreEqual(0.04f, StaffNightModifiers.GetDealerLossRatio(m), 0.0001f);
            m.Skill = 1;
            Assert.AreEqual(0.08f, StaffNightModifiers.GetDealerLossRatio(m), 0.0001f);

            m.HiddenTrait = StaffTrait.Lazy;
            m.Fatigue = 85;
            m.Morale = 20;
            Assert.AreEqual(0.17f, StaffNightModifiers.GetDealerLossRatio(m), 0.0001f);

            m.Skill = 5;
            m.HiddenTrait = StaffTrait.Eager;
            m.Fatigue = 0;
            m.Morale = 70;
            Assert.AreEqual(0f, StaffNightModifiers.GetDealerLossRatio(m), 0.0001f);
        }

        [Test]
        public void SecurityAndDoorman_SuppressFightsAndRobbery()
        {
            GameState none = State();
            StaffMemberState security = StaffTestStateFactory.MakeStaff("sec", StaffRoleKind.Security, StaffTrait.Honest);
            security.Skill = 5;
            StaffMemberState doorman = StaffTestStateFactory.MakeStaff("door", StaffRoleKind.Doorman, StaffTrait.Honest);

            StaffNightModifiers empty = StaffNightModifiers.Compute(none);
            Assert.AreEqual(0f, empty.SecuritySuppressionRatio, 0.0001f);

            none.Staff.Add(security);
            StaffNightModifiers withSecurity = StaffNightModifiers.Compute(none);
            Assert.AreEqual(0.25f, withSecurity.SecuritySuppressionRatio, 0.0001f); // 5*0.05
            Assert.AreEqual(0.20f, withSecurity.RobberySuppressionRatio, 0.0001f);

            none.Staff.Add(doorman);
            StaffNightModifiers withBoth = StaffNightModifiers.Compute(none);
            Assert.Greater(withBoth.SecuritySuppressionRatio, withSecurity.SecuritySuppressionRatio);
            Assert.Greater(withBoth.RobberySuppressionRatio, withSecurity.RobberySuppressionRatio);
        }

        [Test]
        public void Bruiser_SuppressesMoreButLowersSatisfaction()
        {
            GameState honestState = State();
            StaffMemberState honest = StaffTestStateFactory.MakeStaff("sec", StaffRoleKind.Security, StaffTrait.Honest);
            honestState.Staff.Add(honest);

            GameState bruiserState = State();
            StaffMemberState bruiser = StaffTestStateFactory.MakeStaff("sec", StaffRoleKind.Security, StaffTrait.Bruiser);
            bruiserState.Staff.Add(bruiser);

            StaffNightModifiers honestMods = StaffNightModifiers.Compute(honestState);
            StaffNightModifiers bruiserMods = StaffNightModifiers.Compute(bruiserState);

            Assert.Greater(bruiserMods.SecuritySuppressionRatio, honestMods.SecuritySuppressionRatio);
            Assert.AreEqual(honestMods.SatisfactionBonusPoints - 2, bruiserMods.SatisfactionBonusPoints);
        }

        [Test]
        public void Technician_ReducesBreakdownRisk()
        {
            GameState state = State();
            StaffMemberState tech = StaffTestStateFactory.MakeStaff("t", StaffRoleKind.Technician, StaffTrait.Honest);
            tech.Skill = 3;
            state.Staff.Add(tech);

            StaffNightModifiers mods = StaffNightModifiers.Compute(state);
            Assert.AreEqual(0.105f, mods.BreakdownReductionRatio, 0.0001f);
            Assert.IsTrue(mods.HasWorkingTechnician);

            GameState many = State();
            for (int i = 0; i < 10; i++)
            {
                StaffMemberState t = StaffTestStateFactory.MakeStaff("t" + i, StaffRoleKind.Technician, StaffTrait.Honest);
                t.Skill = 5;
                many.Staff.Add(t);
            }
            Assert.AreEqual(0.6f, StaffNightModifiers.Compute(many).BreakdownReductionRatio, 0.0001f);
        }

        [Test]
        public void BartenderAndWaiter_RaiseDrinkRevenueAndSatisfaction()
        {
            GameState state = State();
            StaffMemberState bartender = StaffTestStateFactory.MakeStaff("b", StaffRoleKind.Bartender, StaffTrait.Honest);
            bartender.Skill = 5;
            state.Staff.Add(bartender);

            StaffNightModifiers mods = StaffNightModifiers.Compute(state);
            Assert.AreEqual(1.18f, mods.DrinkRevenueMultiplier, 0.0001f);
            Assert.AreEqual(4, mods.SatisfactionBonusPoints); // skill-1

            StaffMemberState waiter = StaffTestStateFactory.MakeStaff("w", StaffRoleKind.Waiter, StaffTrait.Honest);
            waiter.Skill = 3;
            state.Staff.Add(waiter);
            mods = StaffNightModifiers.Compute(state);
            Assert.AreEqual(1.21f, mods.DrinkRevenueMultiplier, 0.0001f);
            Assert.AreEqual(7, mods.SatisfactionBonusPoints);
        }

        [Test]
        public void ArtistAccountantInformant_ContributeAttractionExpenseHeat()
        {
            GameState state = State();
            StaffMemberState artist = StaffTestStateFactory.MakeStaff("a", StaffRoleKind.Artist, StaffTrait.Eager);
            artist.Skill = 4;
            StaffMemberState accountant = StaffTestStateFactory.MakeStaff("ac", StaffRoleKind.Accountant, StaffTrait.Informant);
            accountant.Skill = 5;
            StaffMemberState waiter = StaffTestStateFactory.MakeStaff("w", StaffRoleKind.Waiter, StaffTrait.Informant);
            state.Staff.Add(artist);
            state.Staff.Add(accountant);
            state.Staff.Add(waiter);

            StaffNightModifiers mods = StaffNightModifiers.Compute(state);
            Assert.AreEqual(8, mods.AttractionBonusPoints);
            Assert.AreEqual(0.10f, mods.ExpenseReductionRatio, 0.0001f);
            Assert.AreEqual(5, mods.ConcealmentBonusPoints);
            Assert.AreEqual(6f, mods.InformantHeatPerNight, 0.0001f);
            Assert.IsTrue(mods.HasWorkingAccountant);
        }

        [Test]
        public void OnLeaveStaff_ExcludedFromModifiers()
        {
            GameState state = State();
            StaffMemberState security = StaffTestStateFactory.MakeStaff("sec", StaffRoleKind.Security, StaffTrait.Honest);
            security.Skill = 5;
            state.Staff.Add(security);
            state.TonightPlan.StaffOnLeaveIds.Add("sec");

            StaffNightModifiers mods = StaffNightModifiers.Compute(state);
            Assert.AreEqual(0, mods.SecurityCount);
            Assert.AreEqual(0f, mods.SecuritySuppressionRatio, 0.0001f);
            Assert.AreEqual(50, StaffNightModifiers.CalculateWagesDue(state)); // izinli maasi yine due
        }

        [Test]
        public void ManagerAssignment_D12Checks()
        {
            GameState state = State();
            state.Venues.Add(StaffTestStateFactory.MakeVenue("venue2", VenueTier.Tier1, RoomKind.MainHall));
            StaffMemberState manager = StaffTestStateFactory.MakeStaff("m1", StaffRoleKind.Manager, StaffTrait.Honest);
            manager.AssignedVenueInstanceId = "venue2";
            state.Staff.Add(manager);

            Assert.IsTrue(StaffNightModifiers.HasAssignedManager(state, "venue2"));
            Assert.IsFalse(StaffNightModifiers.HasAssignedManager(state, "venue1"));

            // Kaynak alan: Venue.ManagerStaffId (uye aynasi bosken bile)
            manager.AssignedVenueInstanceId = "";
            state.Venues[1].ManagerStaffId = "m1";
            Assert.IsTrue(StaffNightModifiers.HasAssignedManager(state, "venue2"));

            StaffNightModifiers mods = StaffNightModifiers.Compute(state);
            Assert.IsTrue(mods.HasWorkingManager);
            Assert.AreEqual(0.5f, mods.ManagerMoraleDropScale, 0.0001f);
        }

        [Test]
        public void EmptyState_SafeDefaults()
        {
            StaffNightModifiers mods = StaffNightModifiers.Compute(null);
            Assert.AreEqual(1f, mods.DrinkRevenueMultiplier, 0.0001f);
            Assert.AreEqual(1f, mods.ManagerMoraleDropScale, 0.0001f);
            Assert.AreEqual(0, StaffNightModifiers.CalculateWagesDue(null));
        }
    }
}
