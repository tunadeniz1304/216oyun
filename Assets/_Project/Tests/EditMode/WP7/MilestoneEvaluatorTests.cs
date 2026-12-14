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
        public void Wave1Definitions_FourteenUniqueMilestonesWithMasterThresholds()
        {
            List<MilestoneDefinitionData> defs = MilestoneDefinitions.CreateWave1Milestones();
            Assert.AreEqual(14, defs.Count);
            HashSet<string> ids = new HashSet<string>();
            foreach (MilestoneDefinitionData def in defs) Assert.IsTrue(ids.Add(def.Id), def.Id);
            Assert.AreEqual(MilestoneMetric.CashOnHand, defs[0].Metric);
            Assert.AreEqual(500f, defs[0].Threshold);
            Assert.AreEqual(MilestoneMetric.CityRankNumber, defs[13].Metric);
            Assert.IsTrue(defs[13].LowerIsBetter);
            Assert.AreEqual(1f, defs[13].Threshold);
            Assert.AreEqual(MilestoneDefinitions.TitleKingOfTheHarbor, defs[13].RewardTitleId);
            // #3 unvanı MASTER'daki "Arka Oda Sahibi"nin İngilizce karşılığıdır (D-18).
            Assert.AreEqual("Back Room Owner", defs[2].DisplayNameEn);
            Assert.AreEqual(MilestoneDefinitions.TitleBackRoomOwner, defs[2].RewardTitleId);
            Assert.AreEqual(MilestoneRewardKind.Title, defs[2].RewardKind);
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
        public void Evaluate_StreetGoalsCompleteInOrderAndGrantRewards()
        {
            GameState state = Wp7Factory.MakeState(2, 500);
            state.Career.SuccessfulStreetCheats = 3;
            state.Player.CheatSkill = 1;
            IReadOnlyList<MilestoneCompletionInfo> done = evaluator.Evaluate(state, catalog);
            Assert.AreEqual(2, done.Count);
            Assert.AreEqual(MilestoneDefinitions.IdCash500, done[0].MilestoneId);
            Assert.AreEqual(MilestoneDefinitions.IdStreetCheats3, done[1].MilestoneId);
            Assert.IsTrue(state.Street.IsCityMapUnlocked);
            CollectionAssert.Contains(state.UnlockedFeatureIds, MilestoneDefinitions.FeatureCityMap);
            Assert.AreEqual(2, state.Player.CheatSkill);
        }

        [Test]
        public void Evaluate_RewardsAreNotGrantedTwice()
        {
            GameState state = Wp7Factory.MakeState(2, 500);
            state.Career.SuccessfulStreetCheats = 3;
            evaluator.Evaluate(state, catalog);
            IReadOnlyList<MilestoneCompletionInfo> second = evaluator.Evaluate(state, catalog);
            Assert.AreEqual(0, second.Count);
            Assert.AreEqual(2, state.Player.CheatSkill);
        }

        [Test]
        public void CheatSkillReward_ClampedAtFive()
        {
            GameState state = Wp7Factory.MakeState(2, 500);
            state.Career.SuccessfulStreetCheats = 3;
            state.Player.CheatSkill = 5;
            evaluator.Evaluate(state, catalog);
            Assert.AreEqual(5, state.Player.CheatSkill);
        }

        [Test]
        public void SequentialWindow_FourthMilestoneLockedUntilThirdCompletes()
        {
            GameState state = Wp7Factory.MakeState(3, 500);
            state.Career.SuccessfulStreetCheats = 3;
            state.Career.TotalRenovationsDone = 1; // metrik dolu ama mekân yok: #3 bitmeden #4 kilitli

            IReadOnlyList<MilestoneCompletionInfo> done = evaluator.Evaluate(state, catalog);
            Assert.AreEqual(2, done.Count); // #1 ve #2
            MilestoneProgressState renovation = MilestoneEvaluator.FindProgress(state, MilestoneDefinitions.IdFirstRenovation);
            Assert.IsFalse(renovation.IsCompleted);
            Assert.AreEqual(1f, renovation.CurrentValue);

            VenueInstanceState venue = Wp7Factory.MakeVenue("v1", "venue_tier1", VenueTier.Tier1, Neighborhood.Harbor);
            venue.CompletedRenovationIds.Add("wall_repair");
            state.Venues.Add(venue);
            // Aynı turda zincir: #3 biter, #4 açılır ve biter.
            evaluator.Evaluate(state, catalog);
            Assert.IsTrue(renovation.IsCompleted);
            CollectionAssert.Contains(state.Player.TitleIds, MilestoneDefinitions.TitleBackRoomOwner);
            CollectionAssert.Contains(state.UnlockedFeatureIds, MilestoneDefinitions.FeatureFullGrid);
            Assert.IsTrue(venue.FullGridUnlocked);
        }

        [Test]
        public void ActiveGoals_WindowOfThreeSlidesForward()
        {
            GameState state = Wp7Factory.MakeState(1, 0);
            IReadOnlyList<MilestoneDefinitionData> goals = evaluator.SelectActiveGoals(state, catalog);
            Assert.AreEqual(3, goals.Count);
            Assert.AreEqual(MilestoneDefinitions.IdCash500, goals[0].Id);
            Assert.AreEqual(MilestoneDefinitions.IdStreetCheats3, goals[1].Id);
            Assert.AreEqual(MilestoneDefinitions.IdFirstVenue, goals[2].Id);

            state.Resources.Cash = 500;
            evaluator.Evaluate(state, catalog);
            goals = evaluator.SelectActiveGoals(state, catalog);
            // #1 bitti; kilidi açık aktif hedefler #2 ve #3 (#4, #3 bitene dek kilitli).
            Assert.AreEqual(2, goals.Count);
            Assert.AreEqual(MilestoneDefinitions.IdStreetCheats3, goals[0].Id);
            Assert.AreEqual(MilestoneDefinitions.IdFirstVenue, goals[1].Id);

            state.Venues.Add(Wp7Factory.MakeVenue("v1", "venue_tier1", VenueTier.Tier1, Neighborhood.Harbor));
            evaluator.Evaluate(state, catalog);
            goals = evaluator.SelectActiveGoals(state, catalog);
            Assert.AreEqual(MilestoneDefinitions.IdFirstRenovation, goals[1].Id);
        }

        [Test]
        public void TierTitles_GrantedAtTier2AndTier3()
        {
            GameState state = Wp7Factory.MakeState(10, 0);
            CompleteFirst(state, 8);
            state.Venues.Add(Wp7Factory.MakeVenue("v2", "venue_tier2", VenueTier.Tier2, Neighborhood.Market));
            IReadOnlyList<MilestoneCompletionInfo> done = evaluator.Evaluate(state, catalog);
            Assert.AreEqual(1, done.Count);
            Assert.AreEqual(MilestoneDefinitions.IdMoveTier2, done[0].MilestoneId);
            CollectionAssert.Contains(state.Player.TitleIds, MilestoneDefinitions.TitleClubBoss);

            CompleteFirst(state, 12);
            // #14'ün aynı turda zincirlenmesini engellemek için önde bir rakip bırak.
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
            CompleteFirst(state, 9);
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
            CompleteFirst(state, 5);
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
            CompleteFirst(state, 13);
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
        public void ProgressCalculation_AndThresholdChecks()
        {
            MilestoneDefinitionData cash;
            catalog.TryGetMilestone(MilestoneDefinitions.IdCash500, out cash);
            Assert.AreEqual(0.5f, MilestoneEvaluator.CalculateProgress(cash, 250f), 0.001f);
            Assert.AreEqual(1f, MilestoneEvaluator.CalculateProgress(cash, 999f), 0.001f);
            Assert.IsTrue(MilestoneEvaluator.IsThresholdMet(cash, 500f));
            Assert.IsFalse(MilestoneEvaluator.IsThresholdMet(cash, 499f));

            MilestoneDefinitionData rank;
            catalog.TryGetMilestone(MilestoneDefinitions.IdCityRank1, out rank);
            Assert.AreEqual(0.5f, MilestoneEvaluator.CalculateProgress(rank, 2f), 0.001f);
            Assert.IsTrue(MilestoneEvaluator.IsThresholdMet(rank, 1f));
            Assert.IsFalse(MilestoneEvaluator.IsThresholdMet(rank, 2f));
        }
    }
}
