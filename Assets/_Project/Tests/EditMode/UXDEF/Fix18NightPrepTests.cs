using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.SmokeTest;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// QA18 D2: OPEN NIGHT oncesi hazirlik yardimcisinin saf karar mantigi.
    /// C2 kilit kurallari (PlanReadinessChecker) degismez; smoke yalnizca hangi
    /// gercek UI aksiyonuyla (cop temizle, dealer ise al/ata, guc al) eksigi
    /// kapatacagini bu saf fonksiyondan alir.
    /// </summary>
    [TestFixture]
    public class Fix18NightPrepTests
    {
        private static PlanReadinessResult MakeReadiness(int missingDealers, int trashPiles, bool powerOk)
        {
            var result = new PlanReadinessResult
            {
                HasVenue = true,
                PlacedGameTableCount = 1,
                ActiveTableCount = missingDealers == 0 ? 1 : 0,
                DealerRequiredCount = 1,
                MissingDealerCount = missingDealers,
                TrashPileCount = trashPiles,
            };
            result.Items.Add(new PlanReadinessItem
            {
                Id = "venue", IsOk = true, IsBlocking = true, Detail = "Back Room · Tier 1"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "tables", IsOk = true, IsBlocking = true,
                Detail = missingDealers == 0 ? "1 active table(s) ready" : "Table placed but closed tonight (see dealer line below)"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "dealers", IsOk = missingDealers == 0, IsBlocking = true,
                Detail = missingDealers == 0
                    ? "All dealer tables staffed"
                    : missingDealers + " table(s) closed tonight — assign a dealer"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "trash", IsOk = trashPiles == 0, IsBlocking = true,
                Detail = trashPiles == 0
                    ? "No trash piles"
                    : trashPiles + " pile(s) block cells — use Clean trash"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "renovation", IsOk = powerOk, IsBlocking = true,
                Detail = powerOk ? "No renovations yet (optional)" : "Electrical needed"
            });
            return result;
        }

        [Test]
        public void ReadyReadiness_MapsToNone()
        {
            PlanReadinessResult ready = MakeReadiness(0, 0, true);
            Assert.IsTrue(ready.CanOpenNight);
            Assert.AreEqual(AutoPlaySmokeDriver.SmokeNightPrepAction.None,
                AutoPlaySmokeDriver.NextNightPrepAction(ready, 0, 0));
        }

        [Test]
        public void TrashPile_MapsToCleanTrash()
        {
            PlanReadinessResult blocked = MakeReadiness(0, 2, true);
            Assert.IsFalse(blocked.CanOpenNight);
            Assert.AreEqual(AutoPlaySmokeDriver.SmokeNightPrepAction.CleanTrash,
                AutoPlaySmokeDriver.NextNightPrepAction(blocked, 0, 0));
        }

        [Test]
        public void MissingDealer_PrefersIdleAssignThenHireThenRefresh()
        {
            PlanReadinessResult blocked = MakeReadiness(1, 1, true);
            Assert.AreEqual(AutoPlaySmokeDriver.SmokeNightPrepAction.AssignDealer,
                AutoPlaySmokeDriver.NextNightPrepAction(blocked, 0, 1));
            Assert.AreEqual(AutoPlaySmokeDriver.SmokeNightPrepAction.HireDealer,
                AutoPlaySmokeDriver.NextNightPrepAction(blocked, 2, 0));
            Assert.AreEqual(AutoPlaySmokeDriver.SmokeNightPrepAction.RefreshCandidates,
                AutoPlaySmokeDriver.NextNightPrepAction(blocked, 0, 0));
            // Bir idle dealer varken taze aday olsa bile once mevcut kadro atanir.
            Assert.AreEqual(AutoPlaySmokeDriver.SmokeNightPrepAction.AssignDealer,
                AutoPlaySmokeDriver.NextNightPrepAction(blocked, 3, 1));
        }

        [Test]
        public void PowerWarning_MapsToBuyPower()
        {
            PlanReadinessResult blocked = MakeReadiness(0, 0, false);
            Assert.IsFalse(blocked.CanOpenNight);
            Assert.AreEqual(AutoPlaySmokeDriver.SmokeNightPrepAction.BuyPower,
                AutoPlaySmokeDriver.NextNightPrepAction(blocked, 5, 5));
        }

        [Test]
        public void VenueOrTableMissing_MapsToBlocked()
        {
            var noVenue = new PlanReadinessResult();
            Assert.AreEqual(AutoPlaySmokeDriver.SmokeNightPrepAction.Blocked,
                AutoPlaySmokeDriver.NextNightPrepAction(noVenue, 1, 1));

            PlanReadinessResult noTable = MakeReadiness(0, 0, true);
            noTable.PlacedGameTableCount = 0;
            noTable.ActiveTableCount = 0;
            Assert.IsFalse(noTable.CanOpenNight);
            Assert.AreEqual(AutoPlaySmokeDriver.SmokeNightPrepAction.Blocked,
                AutoPlaySmokeDriver.NextNightPrepAction(noTable, 1, 1));
            Assert.AreEqual(AutoPlaySmokeDriver.SmokeNightPrepAction.Blocked,
                AutoPlaySmokeDriver.NextNightPrepAction(null, 1, 1));
        }

        [Test]
        public void FreshDealerCandidates_ExcludeAlreadyHiredAndNonDealers()
        {
            var state = new GameState();
            state.Staff.Add(new StaffMemberState
            {
                StaffId = "staff_cand_n8_dealer_0_stale",
                RoleKind = StaffRoleKind.Dealer,
                DisplayName = "Old Dealer"
            });
            state.PendingCandidates.Add(new StaffCandidateState
            {
                CandidateId = "cand_n8_dealer_0_stale", RoleKind = StaffRoleKind.Dealer, DisplayName = "Old Dealer"
            });
            state.PendingCandidates.Add(new StaffCandidateState
            {
                CandidateId = "cand_n11_dealer_1_fresh", RoleKind = StaffRoleKind.Dealer, DisplayName = "New Dealer"
            });
            state.PendingCandidates.Add(new StaffCandidateState
            {
                CandidateId = "cand_n11_waiter_2", RoleKind = StaffRoleKind.Waiter, DisplayName = "Waiter"
            });

            Assert.IsFalse(AutoPlaySmokeDriver.IsFreshDealerCandidate(state, state.PendingCandidates[0]),
                "ayni StaffId kadroda olan aday tekrar ise alinmamali");
            Assert.IsTrue(AutoPlaySmokeDriver.IsFreshDealerCandidate(state, state.PendingCandidates[1]));
            Assert.IsFalse(AutoPlaySmokeDriver.IsFreshDealerCandidate(state, state.PendingCandidates[2]),
                "dealer olmayan aday krupiye ihtiyacini kapatmaz");
            Assert.AreEqual(1, AutoPlaySmokeDriver.CountFreshDealerCandidates(state));
        }

        [Test]
        public void IdleDealers_CountsOnlyAvailableUnassignedUniqueDealers()
        {
            var state = new GameState();
            state.Staff.Add(new StaffMemberState
            {
                StaffId = "d_idle", RoleKind = StaffRoleKind.Dealer, AssignedPlacementId = ""
            });
            state.Staff.Add(new StaffMemberState
            {
                StaffId = "d_assigned", RoleKind = StaffRoleKind.Dealer, AssignedPlacementId = "pl_1"
            });
            state.Staff.Add(new StaffMemberState
            {
                StaffId = "d_leave", RoleKind = StaffRoleKind.Dealer, AssignedPlacementId = "", IsOnLeaveTonight = true
            });
            state.Staff.Add(new StaffMemberState
            {
                StaffId = "w_idle", RoleKind = StaffRoleKind.Waiter, AssignedPlacementId = ""
            });
            state.Staff.Add(new StaffMemberState
            {
                StaffId = "d_idle", RoleKind = StaffRoleKind.Dealer, AssignedPlacementId = ""
            });

            List<StaffMemberState> idle = AutoPlaySmokeDriver.IdleDealers(state);
            Assert.AreEqual(1, idle.Count, "izinli/atanmis/cift kayitli olmayan tek bos dealer");
            Assert.AreEqual("d_idle", idle[0].StaffId);
            Assert.AreEqual(1, AutoPlaySmokeDriver.CountIdleDealers(state));
        }

        [Test]
        public void ReadinessLog_ListsBlockersForFailureDetail()
        {
            PlanReadinessResult blocked = MakeReadiness(1, 2, true);
            string line = AutoPlaySmokeDriver.FormatNightPrepReadiness(blocked, 0, 0);
            StringAssert.Contains("canOpen=False", line);
            StringAssert.Contains("missingDealers=1", line);
            StringAssert.Contains("trash=2", line);
            StringAssert.Contains("blockers=[dealers:", line);
            StringAssert.Contains("trash: 2 pile(s) block cells", line);

            PlanReadinessResult ready = MakeReadiness(0, 0, true);
            StringAssert.Contains("canOpen=True", AutoPlaySmokeDriver.FormatNightPrepReadiness(ready, 0, 0));
            Assert.AreEqual("", AutoPlaySmokeDriver.DescribeNightPrepBlockers(ready));
        }
    }
}
