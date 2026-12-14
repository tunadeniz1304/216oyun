using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP7
{
    public class RivalSimulatorTests
    {
        private Wp7TestCatalog catalog;

        [SetUp]
        public void SetUp() { catalog = new Wp7TestCatalog(); }

        private GameState PlayerStrongState()
        {
            GameState state = Wp7Factory.MakeState(1, 5000);
            VenueInstanceState venue = Wp7Factory.MakeVenue("pv", "venue_tier3", VenueTier.Tier3, Neighborhood.Harbor);
            venue.Metrics.Attraction = 60;
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = "pv";
            state.Resources.Reputation = 80f;
            return state;
        }

        [Test]
        public void WeeklyRankNight_DefaultIntervalSeven()
        {
            Assert.IsTrue(RivalSimulator.IsWeeklyRankNight(7, 7));
            Assert.IsTrue(RivalSimulator.IsWeeklyRankNight(14, 7));
            Assert.IsFalse(RivalSimulator.IsWeeklyRankNight(8, 7));
            Assert.IsFalse(RivalSimulator.IsWeeklyRankNight(0, 7));
            Assert.AreEqual(7, RivalSimulator.GetRankInterval(catalog));

            catalog.Balance.WeeklyRankIntervalNights = 5;
            Assert.AreEqual(5, RivalSimulator.GetRankInterval(catalog));
            Assert.IsTrue(RivalSimulator.IsWeeklyRankNight(10, 5));
        }

        [Test]
        public void SharedMarket_SixtyNights_NoExplosionOrExtinction_PlayerStrong()
        {
            GameState state = PlayerStrongState();
            RivalSimulator sim = RivalSimulator.CreateSharedMarket();
            IRivalGrowthModel model = sim.Model;
            StubRandom rng = new StubRandom(42);
            for (int night = 1; night <= 60; night++)
            {
                state.NightNumber = night;
                sim.SimulateNight(state, catalog, rng);
                foreach (RivalState rival in state.Rivals)
                {
                    Assert.Greater(rival.Attraction, 0f, "night " + night);
                    Assert.LessOrEqual(rival.Attraction, 200f);
                    Assert.GreaterOrEqual(rival.VenueValue, 500);
                    Assert.LessOrEqual(rival.VenueValue, 200000);
                    Assert.GreaterOrEqual(rival.Cash, 0);
                    Assert.GreaterOrEqual(rival.Reputation, 0f);
                    Assert.LessOrEqual(rival.Reputation, 100f);
                    Assert.GreaterOrEqual(rival.Heat, 0);
                    Assert.LessOrEqual(rival.Heat, 100);
                }
            }
            Assert.AreEqual("shared_market", model.ModelId);
            // Büyüme sınırlı: hiçbir rakip başlangıcının 5 katına çıkamaz.
            Assert.LessOrEqual(state.Rivals[0].VenueValue, 15000 * 5);
            Assert.LessOrEqual(state.Rivals[1].VenueValue, 6000 * 5);
            Assert.LessOrEqual(state.Rivals[2].VenueValue, 1500 * 5);
        }

        [Test]
        public void SharedMarket_SixtyNights_NoExplosion_PlayerAbsentStreetPhase()
        {
            GameState state = Wp7Factory.MakeState(1, 100);
            RivalSimulator sim = RivalSimulator.CreateSharedMarket();
            StubRandom rng = new StubRandom(7);
            for (int night = 1; night <= 60; night++)
            {
                state.NightNumber = night;
                sim.SimulateNight(state, catalog, rng);
            }
            foreach (RivalState rival in state.Rivals)
            {
                Assert.Greater(rival.Attraction, 0f);
                Assert.GreaterOrEqual(rival.VenueValue, 500);
                Assert.LessOrEqual(rival.VenueValue, 200000);
                Assert.GreaterOrEqual(rival.Cash, 0);
            }
            Assert.AreEqual(3, state.Rivals.Count);
        }

        [Test]
        public void SharedMarket_WeeklySnapshotsEverySevenNightsOverSixtyNights()
        {
            GameState state = PlayerStrongState();
            RivalSimulator sim = RivalSimulator.CreateSharedMarket();
            StubRandom rng = new StubRandom(99);
            for (int night = 1; night <= 60; night++)
            {
                state.NightNumber = night;
                sim.SimulateNight(state, catalog, rng);
            }
            Assert.AreEqual(8, state.RankHistory.Count); // 7,14,...,56
            Assert.AreEqual(56, state.LatestRankSnapshot.NightNumber);
            WeeklyRankSnapshotState last = state.LatestRankSnapshot;
            Assert.AreEqual(4, last.Entries.Count);
            for (int i = 0; i < last.Entries.Count; i++)
            {
                Assert.AreEqual(i + 1, last.Entries[i].Rank);
                if (i > 0) Assert.LessOrEqual(last.Entries[i].Value, last.Entries[i - 1].Value);
            }
        }

        [Test]
        public void WeeklySnapshot_SameNightIsIdempotent()
        {
            GameState state = PlayerStrongState();
            RivalSimulator sim = RivalSimulator.CreateSharedMarket();
            WeeklyRankSnapshotState first = sim.TakeWeeklySnapshot(state, catalog, 7);
            int count = state.RankHistory.Count;
            WeeklyRankSnapshotState second = sim.TakeWeeklySnapshot(state, catalog, 7);
            Assert.AreSame(first, second);
            Assert.AreEqual(count, state.RankHistory.Count);
        }

        [Test]
        public void Shares_HarborCustomersDoNotExceedPool()
        {
            GameState state = PlayerStrongState();
            RivalDefaults.EnsureDefaultRivals(state);
            List<MarketShareEntry> shares = RivalSharedMarketModel.CalculateShares(state, catalog, new RivalGrowthOptions());
            int harborTotal = 0;
            float harborShare = 0f;
            foreach (MarketShareEntry e in shares)
            {
                if (e.Neighborhood == Neighborhood.Harbor)
                {
                    harborTotal += e.Customers;
                    harborShare += e.Share;
                }
            }
            Assert.LessOrEqual(harborTotal, 30);
            Assert.LessOrEqual(harborShare, 1f);
        }

        [Test]
        public void RubberBandFraction_AheadCautiousBehindAggressive()
        {
            RivalSharedMarketModel model = new RivalSharedMarketModel();
            Assert.AreEqual(0.35f, model.CalculateInvestFraction(10000, 9000), 0.0001f);
            Assert.AreEqual(0.21f, model.CalculateInvestFraction(10000, 20000), 0.0001f);
            Assert.AreEqual(0.525f, model.CalculateInvestFraction(10000, 3000), 0.0001f);
            Assert.AreEqual(0.35f, model.CalculateInvestFraction(0, 9000), 0.0001f);
        }

        [Test]
        public void RubberBand_BehindRivalGainsMoreAttractionThanFarAheadRival()
        {
            GameState state = Wp7Factory.MakeState(1, 0);
            VenueInstanceState venue = Wp7Factory.MakeVenue("pv", "venue_tier3", VenueTier.Tier3, Neighborhood.Harbor);
            venue.Metrics.Attraction = 20;
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = "pv";
            state.Resources.Reputation = 50f;

            RivalState ahead = new RivalState();
            ahead.RivalId = "ahead";
            ahead.DisplayName = "Ahead";
            ahead.Neighborhood = Neighborhood.Harbor;
            ahead.Attraction = 20f;
            ahead.Reputation = 50f;
            ahead.VenueValue = 50000;
            ahead.Cash = 10000;
            RivalState behind = new RivalState();
            behind.RivalId = "behind";
            behind.DisplayName = "Behind";
            behind.Neighborhood = Neighborhood.Harbor;
            behind.Attraction = 20f;
            behind.Reputation = 50f;
            behind.VenueValue = 1000;
            behind.Cash = 10000;
            state.Rivals.Add(ahead);
            state.Rivals.Add(behind);

            new RivalSharedMarketModel().SimulateNight(state, catalog, new StubRandom(3));
            Assert.Greater(behind.Attraction, ahead.Attraction);
        }

        [Test]
        public void HotRival_SuffersRaidSetbackAndReactionHook()
        {
            GameState state = Wp7Factory.MakeState(5, 0);
            RivalState rival = new RivalState();
            rival.RivalId = "hot";
            rival.DisplayName = "Hot";
            rival.Neighborhood = Neighborhood.Harbor;
            rival.Attraction = 20f;
            rival.Reputation = 60f;
            rival.VenueValue = 6000;
            rival.Cash = 1000;
            rival.Heat = 98;
            state.Rivals.Add(rival);

            RivalSharedMarketModel model = new RivalSharedMarketModel();
            model.SimulateNight(state, catalog, new StubRandom(11));
            Assert.AreEqual(40, rival.Heat);
            Assert.Less(rival.Reputation, 60f);
            bool found = false;
            foreach (RivalReaction r in model.LastReactions) if (r.ReactionCode == "rival_raid_setback") found = true;
            Assert.IsTrue(found);
        }

        [Test]
        public void DefaultRivals_ThreeNamedVenuesSeededOnce()
        {
            GameState state = Wp7Factory.MakeState(1, 0);
            RivalDefaults.EnsureDefaultRivals(state);
            RivalDefaults.EnsureDefaultRivals(state);
            Assert.AreEqual(3, state.Rivals.Count);
            Assert.AreEqual("Golden Palace", state.Rivals[0].DisplayName);
            Assert.AreEqual("Velvet Club", state.Rivals[1].DisplayName);
            Assert.AreEqual("Harbor Coffee", state.Rivals[2].DisplayName);
        }

        [Test]
        public void SimpleModel_IsPluggableAndBounded()
        {
            GameState state = PlayerStrongState();
            RivalSimulator sim = RivalSimulator.CreateSimple();
            Assert.AreEqual("simple", sim.Model.ModelId);
            StubRandom rng = new StubRandom(5);
            for (int night = 1; night <= 60; night++)
            {
                state.NightNumber = night;
                sim.SimulateNight(state, catalog, rng);
            }
            foreach (RivalState rival in state.Rivals)
            {
                Assert.Greater(rival.Attraction, 0f);
                Assert.LessOrEqual(rival.VenueValue, 200000);
                Assert.GreaterOrEqual(rival.Cash, 0);
            }
        }

        [Test]
        public void LivePlayerRank_CountsRivalsAhead_AndSnapshotTakesPriority()
        {
            GameState state = PlayerStrongState();
            state.Venues.Clear();
            VenueInstanceState venue = Wp7Factory.MakeVenue("pv", "venue_tier1", VenueTier.Tier1, Neighborhood.Harbor);
            venue.Rooms[0].Placements.Add(Wp7Factory.MakePlacement("p1", "item_table", ItemQuality.Standard, GameKind.HiLo));
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = "pv";
            RivalDefaults.EnsureDefaultRivals(state);
            // oyuncu 1900; önünde 15000 ve 6000 var -> #3
            Assert.AreEqual(3, RivalSimulator.CalculateLivePlayerRank(state, catalog));

            WeeklyRankSnapshotState snap = new WeeklyRankSnapshotState();
            snap.NightNumber = 7;
            RankEntryState p = new RankEntryState();
            p.Name = "Tester";
            p.IsPlayer = true;
            p.Rank = 1;
            snap.Entries.Add(p);
            state.LatestRankSnapshot = snap;
            Assert.AreEqual(1, RivalSimulator.CalculateLivePlayerRank(state, catalog));
        }
    }
}
