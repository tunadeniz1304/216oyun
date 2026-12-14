using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP7
{
    public class CareerSummaryTests
    {
        private Wp7TestCatalog catalog;

        [SetUp]
        public void SetUp() { catalog = new Wp7TestCatalog(); }

        private GameState CareerState()
        {
            GameState state = Wp7Factory.MakeState(61, 1234);
            VenueInstanceState venue = Wp7Factory.MakeVenue("v1", "venue_tier1", VenueTier.Tier1, Neighborhood.Harbor);
            venue.Rooms[0].Placements.Add(Wp7Factory.MakePlacement("p1", "item_table", ItemQuality.Standard, GameKind.HiLo));
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = "v1";
            state.Player.TitleIds.Add(MilestoneDefinitions.TitleBackRoomOwner);
            state.Player.TitleIds.Add(MilestoneDefinitions.TitleClubBoss);
            state.Career.TotalProfitLifetime = 12345;
            state.Career.TotalCustomersServed = 777;
            state.Career.BestSingleNightProfit = 1500;
            state.Career.NightsPlayed = 60;
            state.Resources.CustomerTrust = 66f;
            state.Resources.Reputation = 42f;
            return state;
        }

        [Test]
        public void Build_CollectsTitleValueRankProfitTrustAndBiggestMoment()
        {
            GameState state = CareerState();
            RivalDefaults.EnsureDefaultRivals(state);
            CareerSummaryData data = CareerSummaryBuilder.Build(state, catalog);
            Assert.AreEqual(MilestoneDefinitions.TitleClubBoss, data.HighestTitleId);
            Assert.AreEqual(1900, data.VenueValue); // 1500 + 400
            Assert.AreEqual(3, data.PlayerRank); // 15000 ve 6000 önde
            Assert.AreEqual(12345, data.TotalProfitLifetime);
            Assert.AreEqual(66f, data.CustomerTrust);
            Assert.AreEqual(1500, data.BestSingleNightProfit);
            Assert.AreEqual("best_night_1000", data.BiggestMomentCode);
            Assert.IsTrue(data.IsCareerComplete);
        }

        [Test]
        public void Build_CityRankOneIsBiggestMoment_AndForeclosureOverrides()
        {
            GameState state = CareerState();
            state.Rivals.Add(new RivalState { RivalId = "r1", DisplayName = "R1", VenueValue = 500 });
            CareerSummaryData data = CareerSummaryBuilder.Build(state, catalog);
            Assert.AreEqual(1, data.PlayerRank);
            Assert.AreEqual("city_rank_1", data.BiggestMomentCode);

            state.EndReason = GameEndReason.Foreclosed;
            state.IsGameOver = true;
            data = CareerSummaryBuilder.Build(state, catalog);
            Assert.AreEqual("foreclosure", data.BiggestMomentCode);
            Assert.IsTrue(data.IsGameOver);
        }

        [Test]
        public void GameEnd_SixtyNightsComplete_ShownOnce_ThenEndlessAllowed()
        {
            GameState state = CareerState();
            Assert.IsTrue(GameEndChecker.IsCareerTimeComplete(state));
            Assert.IsTrue(GameEndChecker.ShouldShowCareerSummary(state));
            GameEndChecker.MarkCareerSummaryShown(state);
            Assert.IsFalse(GameEndChecker.ShouldShowCareerSummary(state));
            Assert.IsTrue(GameEndChecker.ContinueEndless(state));
            Assert.IsTrue(state.IsEndless);
        }

        [Test]
        public void ContinueEndless_BeforeCareerComplete_IsRejected()
        {
            GameState state = Wp7Factory.MakeState(10, 0);
            state.Career.NightsPlayed = 9;
            Assert.IsFalse(GameEndChecker.ContinueEndless(state));
            Assert.IsFalse(state.IsEndless);
            Assert.IsFalse(state.CareerSummaryShown);
        }

        [Test]
        public void GameEnd_NightNumberBeyondTotalCountsAsComplete()
        {
            GameState state = Wp7Factory.MakeState(61, 0);
            state.Career.NightsPlayed = 0;
            Assert.IsTrue(GameEndChecker.IsCareerTimeComplete(state));
        }

        [Test]
        public void RaidSeal_Heat100Seals_Heat99DoesNot_AndGameOverCannotContinue()
        {
            GameState state = Wp7Factory.MakeState(10, 0);
            state.Resources.Heat = 99f;
            Assert.IsFalse(GameEndChecker.ApplyRaidSealIfNeeded(state));
            Assert.AreEqual(GameEndReason.None, GameEndChecker.CheckLoseConditions(state));

            state.Resources.Heat = 100f;
            Assert.AreEqual(GameEndReason.RaidSealed, GameEndChecker.CheckLoseConditions(state));
            Assert.IsTrue(GameEndChecker.ApplyRaidSealIfNeeded(state));
            Assert.IsTrue(state.IsGameOver);
            Assert.AreEqual(GameEndReason.RaidSealed, state.EndReason);
            Assert.IsTrue(GameEndChecker.ShouldShowCareerSummary(state));
            Assert.IsFalse(GameEndChecker.ContinueEndless(state));
        }
    }
}
