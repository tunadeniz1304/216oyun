using NUnit.Framework;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;

namespace HouseEdge.Tests.WP8
{
    // H-01/H-02/H-14 (D-27): $500 harita eşiği, ilk mekân paketi ve
    // mekândan haritaya yol kapısının saf metin/hesap testleri.
    [TestFixture]
    public class GoalProgressVisibilityTests
    {
        [Test]
        public void ProgressFraction_ClampsBetweenZeroAndOne()
        {
            Assert.AreEqual(0f, GoalProgress.ProgressFraction(0, 500), 0.0001f);
            Assert.AreEqual(0.398f, GoalProgress.ProgressFraction(199, 500), 0.0001f);
            Assert.AreEqual(1f, GoalProgress.ProgressFraction(500, 500), 0.0001f);
            Assert.AreEqual(1f, GoalProgress.ProgressFraction(900, 500), 0.0001f);
            Assert.AreEqual(0f, GoalProgress.ProgressFraction(-50, 500), 0.0001f);
            Assert.AreEqual(301, GoalProgress.CashToGo(199, 500));
            Assert.AreEqual(0, GoalProgress.CashToGo(700, 500));
        }

        [Test]
        public void FormatFirstVenuePackage_ShowsVenuePlusTableThreshold()
        {
            Assert.AreEqual("First venue: $1,500 + table ($1,900) — $1,300 to go",
                GoalProgress.FormatFirstVenuePackage(600, 1500, 400));
            Assert.AreEqual("First venue: $1,500 + table ($1,900) — ready",
                GoalProgress.FormatFirstVenuePackage(1900, 1500, 400));
        }

        [Test]
        public void CityMapPackageLine_HiddenOnceVenueOwned()
        {
            var state = new GameState();
            state.Resources.Cash = 600;
            // D-29: mekan yokken donulecek sokak yok; donus dugmesi gizli.
            Assert.IsFalse(CityMapPanel.ShowReturnButton(state));
            StringAssert.Contains("First venue: $1,500 + table",
                CityMapPanel.FormatFirstVenuePackageLine(state, null));

            var venue = new VenueInstanceState();
            venue.Tier = VenueTier.Tier1;
            venue.Status = VenueStatus.Active;
            state.Venues.Add(venue);
            Assert.AreEqual("RETURN TO CASINO", CityMapPanel.ReturnLabel(state));
            Assert.IsTrue(CityMapPanel.ShowReturnButton(state));
            Assert.AreEqual("", CityMapPanel.FormatFirstVenuePackageLine(state, null));
        }

        [Test]
        public void CanOpenCityMapFromVenue_GatesPlanPhaseAndTier()
        {
            var state = new GameState();
            state.CurrentPhase = NightPhase.Plan;
            string reason;
            Assert.IsFalse(GoalProgress.CanOpenCityMapFromVenue(state, out reason));
            StringAssert.Contains("city map", reason);

            var venue = new VenueInstanceState();
            venue.Tier = VenueTier.Tier1;
            venue.Status = VenueStatus.Active;
            state.Venues.Add(venue);
            Assert.IsTrue(GoalProgress.CanOpenCityMapFromVenue(state, out reason), reason);

            state.CurrentPhase = NightPhase.Open;
            Assert.IsFalse(GoalProgress.CanOpenCityMapFromVenue(state, out reason));

            state.CurrentPhase = NightPhase.Plan;
            venue.Tier = VenueTier.Tier3;
            Assert.IsFalse(GoalProgress.CanOpenCityMapFromVenue(state, out reason));
        }
    }
}
