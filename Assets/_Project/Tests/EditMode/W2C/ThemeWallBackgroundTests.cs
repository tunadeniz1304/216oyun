using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.W2C
{
    [TestFixture]
    public class ThemeWallBackgroundTests
    {
        [Test]
        public void GetThemeSpriteKey_MapsEachTheme()
        {
            Assert.AreEqual("bgd_theme_wall_coffeehouse", VenueBackgroundKeys.GetThemeSpriteKey(ThemeKind.Coffeehouse));
            Assert.AreEqual("bgd_theme_wall_neonclub", VenueBackgroundKeys.GetThemeSpriteKey(ThemeKind.NeonClub));
            Assert.AreEqual("bgd_theme_wall_vegas", VenueBackgroundKeys.GetThemeSpriteKey(ThemeKind.RetroLasVegas));
            Assert.AreEqual("bgd_theme_wall_palace", VenueBackgroundKeys.GetThemeSpriteKey(ThemeKind.PalaceLuxury));
        }

        [Test]
        public void GetThemeSpriteKey_NoneReturnsNull()
        {
            Assert.IsNull(VenueBackgroundKeys.GetThemeSpriteKey(ThemeKind.None));
        }
    }
}
