using System.Collections.Generic;
using NUnit.Framework;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;

namespace HouseEdge.Tests
{
    public class StaffManagerTests
    {
        private static GameState State()
        {
            GameState state = StaffTestStateFactory.MakeVenueState(
                VenueTier.Tier2, RoomKind.MainHall, RoomKind.Bar);
            state.Resources.Cash = 500;
            return state;
        }

        private static StaffCandidateState Candidate(string id, StaffRoleKind role)
        {
            return new StaffCandidateState
            {
                CandidateId = id,
                RoleDefinitionId = role.ToString().ToLowerInvariant(),
                RoleKind = role,
                DisplayName = "Candidate " + id,
                Skill = 4,
                Loyalty = 2,
                WagePerNight = 60,
                HiddenTrait = StaffTrait.LightFingers,
                GeneratedNight = 3,
            };
        }

        private static ItemPlacementState AddTable(GameState state, string placementId)
        {
            ItemPlacementState table = new ItemPlacementState
            {
                PlacementId = placementId,
                GameKind = GameKind.HiLo,
            };
            state.Venues[0].Rooms[0].Placements.Add(table);
            return table;
        }

        [Test]
        public void HireDealer_AssignsTableCopiesTraitAndCountsCareer()
        {
            GameState state = State();
            ItemPlacementState table = AddTable(state, "p1");
            state.PendingCandidates.Add(Candidate("c1", StaffRoleKind.Dealer));

            Assert.IsTrue(StaffManager.HireCandidate(state, "c1", "", "p1"));

            Assert.AreEqual(1, state.Staff.Count);
            Assert.AreEqual(0, state.PendingCandidates.Count);
            Assert.AreEqual(1, state.Career.StaffHiredTotal);
            StaffMemberState member = state.Staff[0];
            Assert.AreEqual(StaffRoleKind.Dealer, member.RoleKind);
            Assert.AreEqual(70, member.Morale);
            Assert.AreEqual(0, member.Fatigue);
            Assert.AreEqual(StaffTrait.LightFingers, member.HiddenTrait);
            Assert.IsFalse(member.TraitRevealed);
            Assert.AreEqual("p1", member.AssignedPlacementId);
            Assert.AreEqual(member.StaffId, table.AssignedDealerStaffId);
            Assert.AreEqual("venue1", member.AssignedVenueInstanceId);
        }

        // BUG-R3-01 (a): masa önce yerleştirilmiş, krupiye sonra işe alınıyor;
        // yerleştirme kimliği verilmeden de masaya otomatik atanmalı.
        [Test]
        public void HireDealer_WithoutPlacement_AutoAssignsToEmptyDealerlessTable()
        {
            GameState state = State();
            ItemPlacementState table = AddTable(state, "p1");
            state.PendingCandidates.Add(Candidate("c1", StaffRoleKind.Dealer));

            Assert.IsTrue(StaffManager.HireCandidate(state, "c1", "", ""));

            StaffMemberState member = state.Staff[0];
            Assert.AreEqual("p1", member.AssignedPlacementId);
            Assert.AreEqual(member.StaffId, table.AssignedDealerStaffId);
        }

        [Test]
        public void HireDealer_NoDealerlessTable_StaysUnassigned()
        {
            GameState state = State();
            state.PendingCandidates.Add(Candidate("c1", StaffRoleKind.Dealer));

            Assert.IsTrue(StaffManager.HireCandidate(state, "c1", "", ""));
            Assert.AreEqual("", state.Staff[0].AssignedPlacementId);
        }

        // BUG-R3-01 (c): Plan paneli döngüsü. İki krupiyeden biri masadaysa
        // sıradaki boşta krupiyeye geçer; boşta yoksa mevcut korunur.
        [Test]
        public void CycleDealerAssignment_RotatesAmongIdleDealers()
        {
            GameState state = State();
            ItemPlacementState table = AddTable(state, "p1");
            StaffMemberState first = StaffTestStateFactory.MakeStaff("d1", StaffRoleKind.Dealer, StaffTrait.Honest);
            StaffMemberState second = StaffTestStateFactory.MakeStaff("d2", StaffRoleKind.Dealer, StaffTrait.Honest);
            state.Staff.Add(first);
            state.Staff.Add(second);

            Assert.IsTrue(StaffManager.CycleDealerAssignment(state, "p1"));
            Assert.AreEqual("d1", table.AssignedDealerStaffId);

            Assert.IsTrue(StaffManager.CycleDealerAssignment(state, "p1"));
            Assert.AreEqual("d2", table.AssignedDealerStaffId);
            Assert.AreEqual("", first.AssignedPlacementId);
            Assert.AreEqual("p1", second.AssignedPlacementId);

            Assert.IsTrue(StaffManager.CycleDealerAssignment(state, "p1"));
            Assert.AreEqual("d1", table.AssignedDealerStaffId);
            Assert.AreEqual("", second.AssignedPlacementId);
        }

        [Test]
        public void CycleDealerAssignment_NoOtherIdleDealer_KeepsCurrent()
        {
            GameState state = State();
            ItemPlacementState table = AddTable(state, "p1");
            StaffMemberState only = StaffTestStateFactory.MakeStaff("d1", StaffRoleKind.Dealer, StaffTrait.Honest);
            state.Staff.Add(only);
            Assert.IsTrue(StaffManager.CycleDealerAssignment(state, "p1"));

            Assert.IsFalse(StaffManager.CycleDealerAssignment(state, "p1"));
            Assert.AreEqual("d1", table.AssignedDealerStaffId);
            Assert.AreEqual("p1", only.AssignedPlacementId);
        }

        // İzinli krupiye otomatik/döngüsel atamaya giremez; sıradaki
        // izinli olmayan boşta krupiye seçilir.
        [Test]
        public void CycleDealerAssignment_SkipsOnLeaveDealer()
        {
            GameState state = State();
            ItemPlacementState table = AddTable(state, "p1");
            StaffMemberState first = StaffTestStateFactory.MakeStaff("d1", StaffRoleKind.Dealer, StaffTrait.Honest);
            StaffMemberState onLeave = StaffTestStateFactory.MakeStaff("d2", StaffRoleKind.Dealer, StaffTrait.Honest);
            StaffMemberState third = StaffTestStateFactory.MakeStaff("d3", StaffRoleKind.Dealer, StaffTrait.Honest);
            state.Staff.Add(first);
            state.Staff.Add(onLeave);
            state.Staff.Add(third);
            Assert.IsTrue(StaffManager.CycleDealerAssignment(state, "p1"));
            Assert.AreEqual("d1", table.AssignedDealerStaffId);

            Assert.IsTrue(StaffManager.SetOnLeave(state, "d2", true));
            Assert.IsTrue(StaffManager.CycleDealerAssignment(state, "p1"));
            Assert.AreEqual("d3", table.AssignedDealerStaffId);
            Assert.AreEqual("", onLeave.AssignedPlacementId);
        }

        [Test]
        public void TryAutoAssignDealer_OnLeaveDealer_ReturnsFalse()
        {
            GameState state = State();
            AddTable(state, "p1");
            StaffMemberState dealer = StaffTestStateFactory.MakeStaff("d1", StaffRoleKind.Dealer, StaffTrait.Honest);
            dealer.IsOnLeaveTonight = true;
            state.Staff.Add(dealer);

            Assert.IsFalse(StaffManager.TryAutoAssignDealer(state, dealer, null));
            Assert.AreEqual("", dealer.AssignedPlacementId);
        }

        // Aynı krupiyeyi iki masa aynası da iddia ediyorsa (bayat kayıt)
        // açık atama diğer masadaki aynayı temizler.
        [Test]
        public void AssignDealer_StaleMirrorOnOtherTable_Cleared()
        {
            GameState state = State();
            ItemPlacementState first = AddTable(state, "p1");
            ItemPlacementState second = AddTable(state, "p2");
            StaffMemberState dealer = StaffTestStateFactory.MakeStaff("d1", StaffRoleKind.Dealer, StaffTrait.Honest);
            dealer.AssignedPlacementId = "p1";
            first.AssignedDealerStaffId = "d1";
            second.AssignedDealerStaffId = "d1";
            state.Staff.Add(dealer);

            Assert.IsTrue(StaffManager.AssignDealer(state, "d1", "p2"));
            Assert.AreEqual("", first.AssignedDealerStaffId);
            Assert.AreEqual("d1", second.AssignedDealerStaffId);
            Assert.AreEqual("p2", dealer.AssignedPlacementId);
        }

        [Test]
        public void HireUnknownCandidate_ReturnsFalse()
        {
            Assert.IsFalse(StaffManager.HireCandidate(State(), "missing", "", ""));
        }

        [Test]
        public void FireStaff_ClearsDealerAndManagerAssignments()
        {
            GameState state = State();
            ItemPlacementState table = AddTable(state, "p1");
            StaffMemberState dealer = StaffTestStateFactory.MakeStaff("d1", StaffRoleKind.Dealer, StaffTrait.Honest);
            dealer.AssignedPlacementId = "p1";
            table.AssignedDealerStaffId = "d1";
            StaffMemberState manager = StaffTestStateFactory.MakeStaff("m1", StaffRoleKind.Manager, StaffTrait.Honest);
            manager.AssignedVenueInstanceId = "venue1";
            state.Venues[0].ManagerStaffId = "m1";
            state.Staff.Add(dealer);
            state.Staff.Add(manager);

            Assert.IsTrue(StaffManager.FireStaff(state, "d1"));
            Assert.AreEqual("", table.AssignedDealerStaffId);
            Assert.IsTrue(StaffManager.FireStaff(state, "m1"));
            Assert.AreEqual("", state.Venues[0].ManagerStaffId);
            Assert.AreEqual(0, state.Staff.Count);
            Assert.IsFalse(StaffManager.FireStaff(state, "m1"));
        }

        [Test]
        public void SetOnLeave_SyncsTonightPlan()
        {
            GameState state = State();
            state.Staff.Add(StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Waiter, StaffTrait.Honest));

            Assert.IsTrue(StaffManager.SetOnLeave(state, "s1", true));
            Assert.IsTrue(state.Staff[0].IsOnLeaveTonight);
            Assert.AreEqual(1, state.TonightPlan.StaffOnLeaveIds.Count);

            Assert.IsTrue(StaffManager.SetOnLeave(state, "s1", false));
            Assert.IsFalse(state.Staff[0].IsOnLeaveTonight);
            Assert.AreEqual(0, state.TonightPlan.StaffOnLeaveIds.Count);
        }

        [Test]
        public void GrantBonus_DeductsCashAndRewardsMoraleAndLoyalty()
        {
            GameState state = State();
            StaffMemberState member = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.Honest);
            member.WagePerNight = 100;
            member.Loyalty = 2;
            state.Staff.Add(member);

            Assert.IsTrue(StaffManager.GrantBonus(state, "s1", 10));
            Assert.AreEqual(490, state.Resources.Cash);
            Assert.AreEqual(75, member.Morale);
            Assert.AreEqual(2, member.Loyalty); // yari maasin altinda

            Assert.IsTrue(StaffManager.GrantBonus(state, "s1", 50));
            Assert.AreEqual(440, state.Resources.Cash);
            Assert.AreEqual(85, member.Morale);
            Assert.AreEqual(3, member.Loyalty);
        }

        [Test]
        public void GrantBonus_WithoutCash_ReturnsFalse()
        {
            GameState state = State();
            state.Resources.Cash = 5;
            state.Staff.Add(StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.Honest));

            Assert.IsFalse(StaffManager.GrantBonus(state, "s1", 10));
            Assert.AreEqual(5, state.Resources.Cash);
            Assert.IsFalse(StaffManager.GrantBonus(state, "s1", 0));
            Assert.IsFalse(StaffManager.GrantBonus(state, "s1", -20));
        }

        [Test]
        public void GiveRaise_OnlyUpwardsAndCapChecked()
        {
            GameState state = State();
            StaffMemberState member = StaffTestStateFactory.MakeStaff("s1", StaffRoleKind.Dealer, StaffTrait.Honest);
            member.WagePerNight = 50;
            member.Loyalty = 2;
            state.Staff.Add(member);
            StaffTestCatalog catalog = new StaffTestCatalog();

            Assert.IsFalse(StaffManager.GiveRaise(state, catalog, "s1", 50));
            Assert.IsFalse(StaffManager.GiveRaise(state, catalog, "s1", 121)); // dealer tavan 80*1.5=120
            Assert.IsTrue(StaffManager.GiveRaise(state, catalog, "s1", 60));
            Assert.AreEqual(60, member.WagePerNight);
            Assert.AreEqual(75, member.Morale);
            Assert.AreEqual(3, member.Loyalty);
        }

        [Test]
        public void AssignManager_MovesPassiveResponsibility()
        {
            GameState state = State();
            state.Venues.Add(StaffTestStateFactory.MakeVenue("venue2", VenueTier.Tier1, RoomKind.MainHall));
            StaffMemberState manager = StaffTestStateFactory.MakeStaff("m1", StaffRoleKind.Manager, StaffTrait.Honest);
            state.Staff.Add(manager);

            Assert.IsTrue(StaffManager.AssignManager(state, "m1", "venue1"));
            Assert.AreEqual("m1", state.Venues[0].ManagerStaffId);

            Assert.IsTrue(StaffManager.AssignManager(state, "m1", "venue2"));
            Assert.AreEqual("", state.Venues[0].ManagerStaffId);
            Assert.AreEqual("m1", state.Venues[1].ManagerStaffId);
            Assert.AreEqual("venue2", manager.AssignedVenueInstanceId);

            StaffMemberState dealer = StaffTestStateFactory.MakeStaff("d1", StaffRoleKind.Dealer, StaffTrait.Honest);
            state.Staff.Add(dealer);
            Assert.IsFalse(StaffManager.AssignManager(state, "d1", "venue2"));
        }

        [Test]
        public void AssignDealer_SwapsPreviousDealer()
        {
            GameState state = State();
            ItemPlacementState table = AddTable(state, "p1");
            StaffMemberState first = StaffTestStateFactory.MakeStaff("d1", StaffRoleKind.Dealer, StaffTrait.Honest);
            StaffMemberState second = StaffTestStateFactory.MakeStaff("d2", StaffRoleKind.Dealer, StaffTrait.Honest);
            state.Staff.Add(first);
            state.Staff.Add(second);

            Assert.IsTrue(StaffManager.AssignDealer(state, "d1", "p1"));
            Assert.IsTrue(StaffManager.AssignDealer(state, "d2", "p1"));
            Assert.AreEqual("", first.AssignedPlacementId);
            Assert.AreEqual("p1", second.AssignedPlacementId);
            Assert.AreEqual("d2", table.AssignedDealerStaffId);
        }

        // BUG-05 zinciri: aktif Tier1 mekanda (yalniz MainHall) uretec
        // "New candidates (3)" adayini vermeli; ise alma personele eklemeli ve
        // aday krupiye ayni akista masaya atanabilmeli.
        [Test]
        public void VenueFlow_GeneratesThreeCandidates_HireAddsStaff_DealerAssignsToTable()
        {
            GameState state = StaffTestStateFactory.MakeVenueState(VenueTier.Tier1, RoomKind.MainHall);
            ItemPlacementState table = AddTable(state, "p1");
            StaffGenerator generator = new StaffGenerator();
            StaffTestCatalog catalog = new StaffTestCatalog();

            IReadOnlyList<StaffCandidateState> batch =
                generator.GenerateCandidates(state, catalog, new StaffTestRandom(2026), 0);
            Assert.AreEqual(3, batch.Count, "CandidateCountDefault kadar aday gelmeli.");
            state.PendingCandidates = new List<StaffCandidateState>(batch);

            StaffCandidateState first = state.PendingCandidates[0];
            Assert.IsTrue(StaffManager.HireCandidate(state, first.CandidateId, "", ""));
            Assert.AreEqual(1, state.Staff.Count);
            Assert.AreEqual(2, state.PendingCandidates.Count);
            Assert.AreEqual(first.CandidateId, state.Staff[0].StaffId.Substring("staff_".Length));

            // Krupiye adayi uret ve ayni işe alma yolundan masaya bagla.
            IReadOnlyList<StaffCandidateState> many =
                generator.GenerateCandidates(state, catalog, new StaffTestRandom(77), 60);
            StaffCandidateState dealerCandidate = null;
            for (int i = 0; i < many.Count; i++)
            {
                if (many[i].RoleKind == StaffRoleKind.Dealer) { dealerCandidate = many[i]; break; }
            }
            Assert.IsNotNull(dealerCandidate, "60 adayda krupiye gelmeli.");
            state.PendingCandidates = new List<StaffCandidateState> { dealerCandidate };

            Assert.IsTrue(StaffManager.HireCandidate(state, dealerCandidate.CandidateId, "", "p1"));
            StaffMemberState dealer = StaffManager.FindStaff(state, "staff_" + dealerCandidate.CandidateId);
            Assert.IsNotNull(dealer);
            Assert.AreEqual("p1", dealer.AssignedPlacementId);
            Assert.AreEqual(dealer.StaffId, table.AssignedDealerStaffId);
        }

        [Test]
        public void HireManager_WithVenue_RegistersAsVenueManager()
        {
            GameState state = State();
            state.PendingCandidates.Add(Candidate("c9", StaffRoleKind.Manager));

            Assert.IsTrue(StaffManager.HireCandidate(state, "c9", "venue1", ""));

            Assert.AreEqual(state.Staff[0].StaffId, state.Venues[0].ManagerStaffId);
            Assert.AreEqual("venue1", state.Staff[0].AssignedVenueInstanceId);
        }
    }
}
