using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using HouseEdge.Tests.WP4;

namespace HouseEdge.Tests.W2C
{
    [TestFixture]
    public class ThemeBadgeAndPassiveTests
    {
        [Test]
        public void BestThemeProgress_CountsPerRoomAndRequiresPaintForActiveSet()
        {
            var catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 10000);
            VenueInstanceState venue = state.Venues[0];
            RoomInstanceState room = venue.Rooms[0];
            for (int i = 0; i < 3; i++)
                room.Placements.Add(Wp4TestData.MakePlacement("neon_sign", i, 0, 0, 1, 1));

            ThemeSetProgress progress = BuildMetricsCalculator.GetBestThemeProgress(venue, catalog);
            Assert.IsNotNull(progress);
            Assert.AreEqual(ThemeKind.NeonClub, progress.Theme);
            Assert.AreEqual(3, progress.DecorCount);
            Assert.AreEqual(5, progress.RequiredCount);
            Assert.IsFalse(progress.IsActive);
            Assert.AreEqual("Neon Club set 3/5", ThemeSetBadgeView.FormatBadge(progress));

            room.CompletedRenovationIds.Add("paint_and_signage");
            room.Placements.Add(Wp4TestData.MakePlacement("neon_sign", 3, 0, 0, 1, 1));
            room.Placements.Add(Wp4TestData.MakePlacement("neon_sign", 4, 0, 0, 1, 1));

            progress = BuildMetricsCalculator.GetBestThemeProgress(venue, catalog);
            Assert.AreEqual(5, progress.DecorCount);
            Assert.IsTrue(progress.IsActive);
            StringAssert.Contains("set bonus!", ThemeSetBadgeView.FormatBadge(progress));
        }

        [Test]
        public void BestThemeProgress_NoThemedDecorReturnsNull()
        {
            var catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 10000);
            Assert.IsNull(BuildMetricsCalculator.GetBestThemeProgress(state.Venues[0], catalog));
        }

        [Test]
        public void VenueBackgroundKeys_MapTierAndRenovation()
        {
            Assert.AreEqual("bgd_tier1_room_ruined", VenueBackgroundKeys.GetSpriteKey(VenueTier.Tier1, false));
            Assert.AreEqual("bgd_tier1_room_renovated", VenueBackgroundKeys.GetSpriteKey(VenueTier.Tier1, true));
            Assert.AreEqual("bgd_tier2_room_worn", VenueBackgroundKeys.GetSpriteKey(VenueTier.Tier2, false));
            Assert.AreEqual("bgd_tier2_room_renovated", VenueBackgroundKeys.GetSpriteKey(VenueTier.Tier2, true));
            Assert.AreEqual("bgd_tier3_room_luxury", VenueBackgroundKeys.GetSpriteKey(VenueTier.Tier3, false));
            Assert.AreEqual("bgd_tier3_room_luxury", VenueBackgroundKeys.GetSpriteKey(VenueTier.Tier3, true));
        }

        private static VenueInstanceState MakeVenue(string instanceId, VenueStatus status, string name)
        {
            return new VenueInstanceState
            {
                InstanceId = instanceId,
                VenueDefinitionId = "venue_tier2_market",
                Tier = VenueTier.Tier2,
                Status = status,
                DisplayName = name
            };
        }

        [Test]
        public void PassiveVenueReportLines_OnlyPassiveVenuesWithStoredNightValues()
        {
            var state = new GameState();
            VenueInstanceState passive = MakeVenue("passive_1", VenueStatus.Passive, "Old Depot");
            passive.LastPassiveNetCash = 120;
            passive.LastPassiveHeatDelta = 2;
            state.Venues.Add(passive);
            state.Venues.Add(MakeVenue("active_1", VenueStatus.Active, "Main Venue"));
            VenueInstanceState sold = MakeVenue("sold_1", VenueStatus.Sold, "Gone");
            sold.LastPassiveNetCash = 999;
            state.Venues.Add(sold);

            List<PassiveVenueReportLine> lines = PassiveVenueReportLines.Build(state);

            Assert.AreEqual(1, lines.Count);
            Assert.AreEqual("passive_1", lines[0].VenueInstanceId);
            Assert.AreEqual(120, lines[0].NetCash);
            Assert.AreEqual(2, lines[0].HeatDelta);
            StringAssert.Contains("Old Depot", lines[0].LineTextEn);
            StringAssert.Contains("+$120", lines[0].LineTextEn);
            StringAssert.Contains("+2 heat", lines[0].LineTextEn);
        }

        [Test]
        public void PassiveVenueReportLines_ReportListOverridesStoredValuesForSameNight()
        {
            var state = new GameState();
            VenueInstanceState passive = MakeVenue("passive_1", VenueStatus.Passive, "Old Depot");
            passive.LastPassiveNetCash = 120;
            passive.LastPassiveHeatDelta = 2;
            state.Venues.Add(passive);

            var report = new NightReport();
            report.PassiveNetTotal = -50;
            report.PassiveVenues.Add(new PassiveVenueResult
            {
                VenueInstanceId = "passive_1",
                NetCash = -50,
                HeatDelta = 3f
            });

            List<PassiveVenueReportLine> lines = PassiveVenueReportLines.Build(state, report);

            Assert.AreEqual(1, lines.Count);
            Assert.AreEqual(-50, lines[0].NetCash);
            Assert.AreEqual(3, lines[0].HeatDelta);
            StringAssert.Contains("-$50", lines[0].LineTextEn);
        }

        [Test]
        public void PassiveVenueReportLines_NoStateReturnsEmpty()
        {
            Assert.AreEqual(0, PassiveVenueReportLines.Build(null).Count);
            Assert.AreEqual(0, PassiveVenueReportLines.Build(new GameState()).Count);
        }
    }
}
