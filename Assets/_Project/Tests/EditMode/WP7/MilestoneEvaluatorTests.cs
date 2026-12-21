using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP7
{
    public class MilestoneEvaluatorTests
    {
        private Wp7TestCatalog catalog;
        private MilestoneEvaluator evaluator;

        [SetUp]
        public void SetUp()
        {
            catalog = new Wp7TestCatalog();
            evaluator = new MilestoneEvaluator();
        }

        private void CompleteFirst(GameState state, int count)
        {
            evaluator.Evaluate(state, catalog); // ilerleme kayıtlarını üret
            for (int i = 0; i < count && i < state.Milestones.Count; i++)
            {
                state.Milestones[i].IsCompleted = true;
                state.Milestones[i].CompletedNight = 1;
            }
        }

        [Test]
        public void Wave1Definitions_ElevenUniqueMilestonesWithMasterThresholds()
        {
            // D-29: sokak taşları (cash_500_street, street_cheats_3) kalktı. HE-36: first_venue da
            // taş değildir (ödülü satın almada verilir, bkz. WP10/FirstVenueRewardTests).
            List<MilestoneDefinitionData> defs = MilestoneDefinitions.CreateWave1Milestones();
            Assert.AreEqual(11, defs.Count);
            HashSet<string> ids = new HashSet<string>();
            foreach (MilestoneDefinitionData def in defs) Assert.IsTrue(ids.Add(def.Id), def.Id);
            Assert.IsFalse(ids.Contains("cash_500_street"));
            Assert.IsFalse(ids.Contains("street_cheats_3"));
            Assert.IsFalse(ids.Contains(MilestoneDefinitions.IdFirstVenue));
            Assert.AreEqual(MilestoneDefinitions.IdFirstRenovation, defs[0].Id);
            Assert.AreEqual(MilestoneMetric.TotalRenovations, defs[0].Metric);
            Assert.AreEqual(1f, defs[0].Threshold);
            Assert.AreEqual(MilestoneMetric.CityRankNumber, defs[10].Metric);
            Assert.IsTrue(defs[10].LowerIsBetter);
            Assert.AreEqual(1f, defs[10].Threshold);
            Assert.AreEqual(MilestoneDefinitions.TitleKingOfTheHarbor, defs[10].RewardTitleId);
        }

        [Test]
        public void SixthMilestone_HasNoTechnicianReward_D05()
        {
            MilestoneDefinitionData def;
            Assert.IsTrue(catalog.TryGetMilestone(MilestoneDefinitions.IdFirstSlot, out def));
            Assert.AreEqual(MilestoneRewardKind.None, def.RewardKind);
            Assert.IsEmpty(def.RewardFeatureId);
            Assert.IsEmpty(def.RewardTitleId);
        }

        [Test]
        public void TierTitles_GrantedAtTier2AndTier3()
        {
            GameState state = Wp7Factory.MakeState(10, 0);
            CompleteFirst(state, 5);
            state.Venues.Add(Wp7Factory.MakeVenue("v2", "venue_tier2", VenueTier.Tier2, Neighborhood.Market));
            IReadOnlyList<MilestoneCompletionInfo> done = evaluator.Evaluate(state, catalog);
            Assert.AreEqual(1, done.Count);
            Assert.AreEqual(MilestoneDefinitions.IdMoveTier2, done[0].MilestoneId);
            CollectionAssert.Contains(state.Player.TitleIds, MilestoneDefinitions.TitleClubBoss);

            CompleteFirst(state, 9);
            // #11'in aynı turda zincirlenmesini engellemek için önde bir rakip bırak.
            state.Rivals.Add(new RivalState { RivalId = "boss", DisplayName = "Boss", VenueValue = 999999 });
            state.Venues.Clear();
            state.Venues.Add(Wp7Factory.MakeVenue("v3", "venue_tier3", VenueTier.Tier3, Neighborhood.Seaside));
            done = evaluator.Evaluate(state, catalog);
            Assert.AreEqual(1, done.Count);
            Assert.AreEqual(MilestoneDefinitions.IdMoveTier3, done[0].MilestoneId);
            CollectionAssert.Contains(state.Player.TitleIds, MilestoneDefinitions.TitleCasinoBaron);
        }

        [Test]
        public void RaidFree5_ImprovesCommissionerRelation()
        {
            GameState state = Wp7Factory.MakeState(10, 0);
            CompleteFirst(state, 6);
            state.Career.ConsecutiveRaidFreeNights = 5;
            state.Secondary.CommissionerRelation = 20f;
            evaluator.Evaluate(state, catalog);
            Assert.AreEqual(30f, state.Secondary.CommissionerRelation);
            CollectionAssert.Contains(state.UnlockedFeatureIds, MilestoneDefinitions.FeatureCommissionerFavor);
        }

        [Test]
        public void SlotMachineMetric_CompletesSixthMilestone()
        {
            GameState state = Wp7Factory.MakeState(10, 0);
            CompleteFirst(state, 2);
            VenueInstanceState venue = Wp7Factory.MakeVenue("v1", "venue_tier1", VenueTier.Tier1, Neighborhood.Harbor);
            venue.Rooms[0].Placements.Add(Wp7Factory.MakePlacement("slot1", "item_slot", ItemQuality.Standard, GameKind.Slot));
            state.Venues.Add(venue);
            IReadOnlyList<MilestoneCompletionInfo> done = evaluator.Evaluate(state, catalog);
            Assert.AreEqual(1, done.Count);
            Assert.AreEqual(MilestoneDefinitions.IdFirstSlot, done[0].MilestoneId);
        }

        [Test]
        public void CityRank1_LowerIsBetterThreshold()
        {
            GameState state = Wp7Factory.MakeState(14, 0);
            CompleteFirst(state, 10);
            RivalDefaults.EnsureDefaultRivals(state);

            WeeklyRankSnapshotState snapshot = new WeeklyRankSnapshotState();
            snapshot.NightNumber = 14;
            RankEntryState player = new RankEntryState();
            player.Name = "Tester";
            player.IsPlayer = true;
            player.Rank = 2;
            player.Value = 100;
            snapshot.Entries.Add(player);
            state.LatestRankSnapshot = snapshot;

            IReadOnlyList<MilestoneCompletionInfo> done = evaluator.Evaluate(state, catalog);
            Assert.AreEqual(0, done.Count);

            player.Rank = 1;
            done = evaluator.Evaluate(state, catalog);
            Assert.AreEqual(1, done.Count);
            Assert.AreEqual(MilestoneDefinitions.IdCityRank1, done[0].MilestoneId);
            CollectionAssert.Contains(state.Player.TitleIds, MilestoneDefinitions.TitleKingOfTheHarbor);
        }


        [Test]
        public void Evaluate_RewardsAreNotGrantedTwice()
        {
            GameState state = Wp7Factory.MakeState(2, 500);
            CompleteFirst(state, 5);
            state.Venues.Add(Wp7Factory.MakeVenue("v2", "venue_tier2", VenueTier.Tier2, Neighborhood.Market));
            IReadOnlyList<MilestoneCompletionInfo> first = evaluator.Evaluate(state, catalog);
            Assert.AreEqual(1, first.Count);
            Assert.AreEqual(MilestoneDefinitions.IdMoveTier2, first[0].MilestoneId);
            IReadOnlyList<MilestoneCompletionInfo> second = evaluator.Evaluate(state, catalog);
            Assert.AreEqual(0, second.Count);
            int titles = 0;
            foreach (string id in state.Player.TitleIds) if (id == MilestoneDefinitions.TitleClubBoss) titles++;
            Assert.AreEqual(1, titles);
        }

        [Test]
        public void SequentialWindow_FourthMilestoneLockedUntilThirdCompletes()
        {
            // HE-36 sonrası pencere: #1 first_renovation, #2 first_staff, #3 first_slot;
            // #4 best_night_profit_1000, #3 bitmeden kilitli.
            GameState state = Wp7Factory.MakeState(3, 500);
            VenueInstanceState venue = Wp7Factory.MakeVenue("v1", "venue_tier1", VenueTier.Tier1, Neighborhood.Harbor);
            state.Venues.Add(venue);
            state.Career.BestSingleNightProfit = 1000;

            IReadOnlyList<MilestoneCompletionInfo> done = evaluator.Evaluate(state, catalog);
            Assert.AreEqual(0, done.Count);
            MilestoneProgressState bestNight = MilestoneEvaluator.FindProgress(state, MilestoneDefinitions.IdBestNight1000);
            Assert.IsFalse(bestNight.IsCompleted);
            Assert.AreEqual(1000f, bestNight.CurrentValue);

            // Aynı turda zincir: #3 biter, #4 açılır ve biter.
            venue.Rooms[0].Placements.Add(Wp7Factory.MakePlacement("slot1", "item_slot", ItemQuality.Standard, GameKind.Slot));
            evaluator.Evaluate(state, catalog);
            Assert.IsTrue(MilestoneEvaluator.FindProgress(state, MilestoneDefinitions.IdFirstSlot).IsCompleted);
            Assert.IsTrue(bestNight.IsCompleted);
        }

        [Test]
        public void ActiveGoals_WindowOfThreeSlidesForward()
        {
            GameState state = Wp7Factory.MakeState(1, 0);
            IReadOnlyList<MilestoneDefinitionData> goals = evaluator.SelectActiveGoals(state, catalog);
            Assert.AreEqual(3, goals.Count);
            Assert.AreEqual(MilestoneDefinitions.IdFirstRenovation, goals[0].Id);
            Assert.AreEqual(MilestoneDefinitions.IdFirstStaff, goals[1].Id);
            Assert.AreEqual(MilestoneDefinitions.IdFirstSlot, goals[2].Id);

            state.Career.StaffHiredTotal = 1;
            evaluator.Evaluate(state, catalog);
            goals = evaluator.SelectActiveGoals(state, catalog);
            // #2 bitti; kilidi açık aktif hedefler #1 ve #3 (#4, #3 bitene dek kilitli).
            Assert.AreEqual(2, goals.Count);
            Assert.AreEqual(MilestoneDefinitions.IdFirstRenovation, goals[0].Id);
            Assert.AreEqual(MilestoneDefinitions.IdFirstSlot, goals[1].Id);

            VenueInstanceState venue = Wp7Factory.MakeVenue("v1", "venue_tier1", VenueTier.Tier1, Neighborhood.Harbor);
            venue.Rooms[0].Placements.Add(Wp7Factory.MakePlacement("slot1", "item_slot", ItemQuality.Standard, GameKind.Slot));
            state.Venues.Add(venue);
            evaluator.Evaluate(state, catalog);
            goals = evaluator.SelectActiveGoals(state, catalog);
            Assert.AreEqual(MilestoneDefinitions.IdBestNight1000, goals[1].Id);
        }

        [Test]
        public void ProgressCalculation_AndThresholdChecks()
        {
            MilestoneDefinitionData best;
            catalog.TryGetMilestone(MilestoneDefinitions.IdBestNight1000, out best);
            Assert.AreEqual(0.5f, MilestoneEvaluator.CalculateProgress(best, 500f), 0.001f);
            Assert.AreEqual(1f, MilestoneEvaluator.CalculateProgress(best, 9999f), 0.001f);
            Assert.IsTrue(MilestoneEvaluator.IsThresholdMet(best, 1000f));
            Assert.IsFalse(MilestoneEvaluator.IsThresholdMet(best, 999f));

            MilestoneDefinitionData rank;
            catalog.TryGetMilestone(MilestoneDefinitions.IdCityRank1, out rank);
            Assert.AreEqual(0.5f, MilestoneEvaluator.CalculateProgress(rank, 2f), 0.001f);
            Assert.IsTrue(MilestoneEvaluator.IsThresholdMet(rank, 1f));
            Assert.IsFalse(MilestoneEvaluator.IsThresholdMet(rank, 2f));
        }
    }
}
