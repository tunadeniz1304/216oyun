using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP10
{
    [TestFixture]
    public class CharacterPrestigeCalculatorTests
    {
        private WP10StubCatalog _catalog;
        private CharacterPrestigeCalculator _calculator;

        [SetUp]
        public void SetUp()
        {
            _catalog = WP10TestData.CreateCatalog();
            _calculator = new CharacterPrestigeCalculator();
        }

        [Test]
        public void NoOutfitNoTitle_PrestigeIsZero()
        {
            GameState state = WP10TestData.CreateState(1000);
            Assert.That(_calculator.CalculatePrestige(state, _catalog), Is.EqualTo(0));
        }

        [Test]
        public void EquippedStarterOutfitPrestige_IsCounted()
        {
            GameState state = WP10TestData.CreateState(1000);
            state.Player.EquippedOutfitIds.Add("starter_outfit_m_01"); // 10
            Assert.That(_calculator.CalculatePrestige(state, _catalog), Is.EqualTo(10));
        }

        [Test]
        public void EquippedShopOutfitPlusTitle_Sums()
        {
            GameState state = WP10TestData.CreateState(1000);
            state.Player.EquippedOutfitIds.Add("shop_suit_01"); // 80
            state.Player.TitleIds.Add("title_back_room_owner"); // 25
            Assert.That(_calculator.CalculatePrestige(state, _catalog), Is.EqualTo(105));
        }

        [Test]
        public void OwnedButNotEquipped_DoesNotCount()
        {
            GameState state = WP10TestData.CreateState(1000);
            state.Player.OwnedOutfitIds.Add("shop_suit_01");
            Assert.That(_calculator.CalculatePrestige(state, _catalog), Is.EqualTo(0));
        }

        [Test]
        public void UnknownOutfitAndTitle_AreIgnored()
        {
            GameState state = WP10TestData.CreateState(1000);
            state.Player.EquippedOutfitIds.Add("does_not_exist");
            state.Player.TitleIds.Add("title_unknown");
            Assert.That(_calculator.CalculatePrestige(state, _catalog), Is.EqualTo(0));
        }

        [Test]
        public void DuplicateIds_AreCountedOnce()
        {
            GameState state = WP10TestData.CreateState(1000);
            state.Player.EquippedOutfitIds.Add("shop_suit_01");
            state.Player.EquippedOutfitIds.Add("shop_suit_01");
            state.Player.TitleIds.Add("title_club_boss");
            state.Player.TitleIds.Add("title_club_boss");
            Assert.That(_calculator.CalculatePrestige(state, _catalog), Is.EqualTo(80 + 75));
        }

        [Test]
        public void RecalculateAndStore_WritesSecondaryPrestige()
        {
            GameState state = WP10TestData.CreateState(1000);
            state.Player.EquippedOutfitIds.Add("shop_hat_02"); // 20

            int prestige = _calculator.RecalculateAndStore(state, _catalog);

            Assert.That(prestige, Is.EqualTo(20));
            Assert.That(state.Secondary.Prestige, Is.EqualTo(20));
        }

        [Test]
        public void CustomTitleBonusTable_OverridesDefault()
        {
            var custom = new Dictionary<string, int> { { "title_custom", 7 } };
            var calculator = new CharacterPrestigeCalculator(custom);
            GameState state = WP10TestData.CreateState(1000);
            state.Player.TitleIds.Add("title_custom");
            state.Player.TitleIds.Add("title_club_boss"); // custom tabloda yok -> 0

            Assert.That(calculator.CalculatePrestige(state, _catalog), Is.EqualTo(7));
        }

        [Test]
        public void NullStateOrPlayer_ReturnsZero()
        {
            Assert.That(_calculator.CalculatePrestige(null, _catalog), Is.EqualTo(0));
            var state = new GameState { Player = null };
            Assert.That(_calculator.CalculatePrestige(state, _catalog), Is.EqualTo(0));
        }
    }
}
