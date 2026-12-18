using System.Collections.Generic;
using NUnit.Framework;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.Tests
{
    public class StaffGeneratorTests
    {
        [Test]
        public void SameSeedSameState_ProducesIdenticalCandidates()
        {
            StaffGenerator generator = new StaffGenerator();
            StaffTestCatalog catalog = new StaffTestCatalog();

            GameState stateA = StaffTestStateFactory.MakeVenueState(VenueTier.Tier1, RoomKind.MainHall, RoomKind.Bar);
            GameState stateB = StaffTestStateFactory.MakeVenueState(VenueTier.Tier1, RoomKind.MainHall, RoomKind.Bar);

            IReadOnlyList<StaffCandidateState> a = generator.GenerateCandidates(stateA, catalog, new StaffTestRandom(777), 3);
            IReadOnlyList<StaffCandidateState> b = generator.GenerateCandidates(stateB, catalog, new StaffTestRandom(777), 3);

            Assert.AreEqual(3, a.Count);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].CandidateId, b[i].CandidateId);
                Assert.AreEqual(a[i].RoleDefinitionId, b[i].RoleDefinitionId);
                Assert.AreEqual(a[i].RoleKind, b[i].RoleKind);
                Assert.AreEqual(a[i].DisplayName, b[i].DisplayName);
                Assert.AreEqual(a[i].Skill, b[i].Skill);
                Assert.AreEqual(a[i].Loyalty, b[i].Loyalty);
                Assert.AreEqual(a[i].WagePerNight, b[i].WagePerNight);
                Assert.AreEqual(a[i].HiddenTrait, b[i].HiddenTrait);
                Assert.AreEqual(a[i].GeneratedNight, b[i].GeneratedNight);
            }
        }

        [Test]
        public void DefaultCount_IsThree_AndNamesAreUniqueWithinBatch()
        {
            StaffGenerator generator = new StaffGenerator();
            GameState state = StaffTestStateFactory.MakeVenueState(VenueTier.Tier1, RoomKind.MainHall, RoomKind.Bar);

            IReadOnlyList<StaffCandidateState> candidates =
                generator.GenerateCandidates(state, new StaffTestCatalog(), new StaffTestRandom(11), 0);

            Assert.AreEqual(3, candidates.Count);
            HashSet<string> names = new HashSet<string>();
            foreach (StaffCandidateState c in candidates)
            {
                Assert.IsTrue(names.Add(c.DisplayName), "Duplicate name in batch: " + c.DisplayName);
            }
        }

        [Test]
        public void FirstTable_OffersDealerWithoutRerollingOtherRoles()
        {
            var state = StaffTestStateFactory.MakeVenueState(VenueTier.Tier1, RoomKind.MainHall);
            state.Venues[0].Rooms[0].Placements.Add(new ItemPlacementState
                { PlacementId = "table", ItemDefinitionId = "hilo_table", GameKind = GameKind.HiLo });
            var generator = new StaffGenerator();
            var catalog = new StaffTestCatalog();
            for (int seed = 0; seed < 20; seed++)
            {
                var candidates = generator.GenerateCandidates(state, catalog, new StaffTestRandom(seed), 3);
                Assert.AreEqual(3, candidates.Count);
                Assert.AreEqual(StaffRoleKind.Dealer, candidates[0].RoleKind);
            }
        }

        [Test]
        public void StreetMode_GeneratesNoCandidates()
        {
            GameState state = StaffTestStateFactory.MakeVenueState(VenueTier.Tier1, RoomKind.MainHall);
            state.CurrentMode = NightMode.Street;

            IReadOnlyList<StaffCandidateState> candidates =
                new StaffGenerator().GenerateCandidates(state, new StaffTestCatalog(), new StaffTestRandom(5), 3);

            Assert.AreEqual(0, candidates.Count);
        }

        [Test]
        public void Tier1_OnlyWave1RolesWithoutBarRoom()
        {
            GameState state = StaffTestStateFactory.MakeVenueState(VenueTier.Tier1, RoomKind.MainHall);
            IReadOnlyList<StaffCandidateState> candidates =
                new StaffGenerator().GenerateCandidates(state, new StaffTestCatalog(), new StaffTestRandom(99), 60);

            Assert.AreEqual(60, candidates.Count);
            HashSet<StaffRoleKind> allowed = new HashSet<StaffRoleKind>
            {
                StaffRoleKind.Dealer, StaffRoleKind.Security, StaffRoleKind.Waiter,
                StaffRoleKind.Technician, StaffRoleKind.Cleaner,
            };
            foreach (StaffCandidateState c in candidates)
            {
                Assert.IsTrue(allowed.Contains(c.RoleKind),
                    "Tier1/MainHall-only venue must not offer: " + c.RoleKind);
                Assert.AreNotEqual(StaffTrait.Unknown, c.HiddenTrait);
            }
        }

        [Test]
        public void EmptyRoomList_NoRoleRequiringRoomIsOffered()
        {
            // Mekanda hic oda yoksa gerekli odali roller (barmen vb.) gelmez (ARCH §3.5-1).
            GameState state = StaffTestStateFactory.MakeVenueState(VenueTier.Tier1);
            IReadOnlyList<StaffCandidateState> candidates =
                new StaffGenerator().GenerateCandidates(state, new StaffTestCatalog(), new StaffTestRandom(31), 60);

            Assert.AreEqual(60, candidates.Count);
            foreach (StaffCandidateState c in candidates)
            {
                Assert.AreNotEqual(StaffRoleKind.Bartender, c.RoleKind);
            }
        }

        [Test]
        public void WagesAndStats_AreWithinRoleRanges()
        {
            GameState state = StaffTestStateFactory.MakeVenueState(
                VenueTier.Tier3, RoomKind.MainHall, RoomKind.Bar, RoomKind.CashOffice, RoomKind.Stage);
            IReadOnlyList<StaffCandidateState> candidates =
                new StaffGenerator().GenerateCandidates(state, new StaffTestCatalog(), new StaffTestRandom(2024), 80);

            foreach (StaffCandidateState c in candidates)
            {
                Assert.That(c.Skill, Is.InRange(1, 5));
                Assert.That(c.Loyalty, Is.InRange(1, 5));
                StaffRoleData role = StaffRoleDefaults.GetByKind(c.RoleKind);
                Assert.IsNotNull(role);
                Assert.That(c.WagePerNight, Is.InRange(role.WageMin, role.WageMax),
                    c.RoleKind + " wage out of range");
                Assert.AreEqual(StaffGenerator.CalculateWage(role, c.Skill, c.Loyalty), c.WagePerNight);
                Assert.IsTrue(ContainsTrait(StaffGenerator.GetTraitPool(c.RoleKind), c.HiddenTrait),
                    "Trait " + c.HiddenTrait + " not in pool for " + c.RoleKind);
            }
        }

        [Test]
        public void CalculateWage_FollowsArchFormula()
        {
            StaffRoleData dealer = StaffRoleDefaults.GetByKind(StaffRoleKind.Dealer);
            Assert.AreEqual(30, StaffGenerator.CalculateWage(dealer, 1, 1));
            Assert.AreEqual(65, StaffGenerator.CalculateWage(dealer, 5, 5));
            Assert.AreEqual(48, StaffGenerator.CalculateWage(dealer, 3, 3));
            Assert.Less(StaffGenerator.CalculateWage(dealer, 1, 1), StaffGenerator.CalculateWage(dealer, 5, 1));
            Assert.Less(StaffGenerator.CalculateWage(dealer, 5, 1), StaffGenerator.CalculateWage(dealer, 5, 5));
        }

        [Test]
        public void Tier2CandidatePool_CanOfferManager_D12PassivePathOpen()
        {
            GameState state = StaffTestStateFactory.MakeVenueState(VenueTier.Tier2, RoomKind.MainHall);
            IReadOnlyList<StaffCandidateState> candidates =
                new StaffGenerator().GenerateCandidates(state, new StaffTestCatalog(), new StaffTestRandom(17), 200);

            bool hasManager = false;
            foreach (StaffCandidateState c in candidates)
                if (c.RoleKind == StaffRoleKind.Manager) { hasManager = true; break; }
            Assert.IsTrue(hasManager, "Tier 2 aday havuzu Manager rolü üretebilmeli (BAL18-06)");
        }

        [Test]
        public void HigherTier_RaisesAverageSkill()
        {
            StaffGenerator generator = new StaffGenerator();
            StaffTestCatalog catalog = new StaffTestCatalog();

            GameState tier1 = StaffTestStateFactory.MakeVenueState(VenueTier.Tier1, RoomKind.MainHall);
            GameState tier3 = StaffTestStateFactory.MakeVenueState(
                VenueTier.Tier3, RoomKind.MainHall, RoomKind.Bar, RoomKind.CashOffice, RoomKind.Stage);

            double avg1 = AverageSkill(generator.GenerateCandidates(tier1, catalog, new StaffTestRandom(4242), 200));
            double avg3 = AverageSkill(generator.GenerateCandidates(tier3, catalog, new StaffTestRandom(4242), 200));

            Assert.Greater(avg3, avg1, "Tier3 average skill must exceed Tier1 (avg1=" + avg1 + ", avg3=" + avg3 + ")");
        }

        [Test]
        public void RoleDefaults_MatchMasterWagesAndD05()
        {
            AssertRole(StaffRoleKind.Dealer, 30, 65, 1, 1);
            AssertRole(StaffRoleKind.Security, 40, 90, 1, 1);
            AssertRole(StaffRoleKind.Waiter, 20, 45, 1, 1);
            AssertRole(StaffRoleKind.Bartender, 25, 60, 1, 1);
            AssertRole(StaffRoleKind.Technician, 35, 70, 1, 1);
            AssertRole(StaffRoleKind.Cleaner, 15, 30, 1, 1);
            AssertRole(StaffRoleKind.Doorman, 30, 60, 2, 2);
            AssertRole(StaffRoleKind.Accountant, 60, 120, 2, 2);
            // BAL18-06: BALANCE §6/§9 ve D-12 uyumu için Manager MinTier 3 -> 2.
            AssertRole(StaffRoleKind.Manager, 100, 200, 2, 2);
            AssertRole(StaffRoleKind.Artist, 150, 400, 3, 2);

            StaffRoleData bartender = StaffRoleDefaults.GetByKind(StaffRoleKind.Bartender);
            Assert.IsTrue(bartender.HasRequiredRoom);
            Assert.AreEqual(RoomKind.Bar, bartender.RequiredRoomKind);
            Assert.IsTrue(StaffRoleDefaults.GetByKind(StaffRoleKind.Technician).IsAvailableAtStart);
        }

        private static void AssertRole(StaffRoleKind kind, int wageMin, int wageMax, int minTier, int wave)
        {
            StaffRoleData role = StaffRoleDefaults.GetByKind(kind);
            Assert.IsNotNull(role, kind.ToString());
            Assert.AreEqual(wageMin, role.WageMin, kind + " WageMin");
            Assert.AreEqual(wageMax, role.WageMax, kind + " WageMax");
            Assert.AreEqual(minTier, role.MinTier, kind + " MinTier");
            Assert.AreEqual(wave, role.Wave, kind + " Wave");
        }

        private static bool ContainsTrait(IReadOnlyList<StaffTrait> pool, StaffTrait trait)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i] == trait) return true;
            }
            return false;
        }

        private static double AverageSkill(IReadOnlyList<StaffCandidateState> candidates)
        {
            double sum = 0;
            for (int i = 0; i < candidates.Count; i++) sum += candidates[i].Skill;
            return candidates.Count == 0 ? 0 : sum / candidates.Count;
        }
    }
}
