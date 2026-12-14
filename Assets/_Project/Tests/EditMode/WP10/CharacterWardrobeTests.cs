using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP10
{
    [TestFixture]
    public class CharacterWardrobeTests
    {
        private WP10StubCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = WP10TestData.CreateCatalog();
        }

        [Test]
        public void Purchase_SuccessDeductsCashAndOwnsButDoesNotEquip()
        {
            GameState state = WP10TestData.CreateState(1000);

            bool ok = CharacterWardrobe.TryPurchase(state, _catalog, "shop_suit_01", out string error);

            Assert.That(ok, Is.True, error);
            Assert.That(state.Resources.Cash, Is.EqualTo(400));
            Assert.That(CharacterWardrobe.IsOwned(state.Player, "shop_suit_01"), Is.True);
            Assert.That(CharacterWardrobe.IsEquipped(state.Player, "shop_suit_01"), Is.False);
        }

        [Test]
        public void Purchase_TitleLockedOutfitFailsWithoutSpending()
        {
            GameState state = WP10TestData.CreateState(5000);

            bool ok = CharacterWardrobe.TryPurchase(state, _catalog, "shop_suit_02", out string error);

            Assert.That(ok, Is.False);
            Assert.That(error, Is.EqualTo(WardrobeErrorCodes.TitleLocked));
            Assert.That(state.Resources.Cash, Is.EqualTo(5000));
            Assert.That(CharacterWardrobe.IsOwned(state.Player, "shop_suit_02"), Is.False);
        }

        [Test]
        public void Purchase_WithRequiredTitleSucceeds()
        {
            GameState state = WP10TestData.CreateState(5000);
            state.Player.TitleIds.Add("title_club_boss");

            bool ok = CharacterWardrobe.TryPurchase(state, _catalog, "shop_suit_02", out string error);

            Assert.That(ok, Is.True, error);
            Assert.That(state.Resources.Cash, Is.EqualTo(4100));
        }

        [Test]
        public void Purchase_BargainHunterPerkDiscountsPrice()
        {
            GameState state = WP10TestData.CreateState(1000);
            state.Player.PerkIds.Add("perk_bargain_hunter");

            OutfitDefinitionData suit;
            Assert.That(_catalog.TryGetOutfit("shop_suit_01", out suit), Is.True);
            Assert.That(CharacterWardrobe.GetEffectivePrice(state, _catalog, suit), Is.EqualTo(540));

            bool ok = CharacterWardrobe.TryPurchase(state, _catalog, "shop_suit_01", out string error);

            Assert.That(ok, Is.True, error);
            Assert.That(state.Resources.Cash, Is.EqualTo(460));
        }

        [Test]
        public void Purchase_InsufficientCashFails()
        {
            GameState state = WP10TestData.CreateState(100);

            bool ok = CharacterWardrobe.TryPurchase(state, _catalog, "shop_suit_01", out string error);

            Assert.That(ok, Is.False);
            Assert.That(error, Is.EqualTo(WardrobeErrorCodes.InsufficientCash));
            Assert.That(state.Resources.Cash, Is.EqualTo(100));
        }

        [Test]
        public void Purchase_AlreadyOwnedAndUnknownFail()
        {
            GameState state = WP10TestData.CreateState(5000);
            CharacterWardrobe.TryPurchase(state, _catalog, "shop_hat_02", out _);

            Assert.That(CharacterWardrobe.TryPurchase(state, _catalog, "shop_hat_02", out string again), Is.False);
            Assert.That(again, Is.EqualTo(WardrobeErrorCodes.AlreadyOwned));

            Assert.That(CharacterWardrobe.TryPurchase(state, _catalog, "missing_item", out string missing), Is.False);
            Assert.That(missing, Is.EqualTo(WardrobeErrorCodes.OutfitNotFound));
        }

        [Test]
        public void Purchase_GenderMismatchFails()
        {
            GameState state = WP10TestData.CreateState(5000);
            state.Player.Gender = CharacterGender.Male;

            bool ok = CharacterWardrobe.TryPurchase(state, _catalog, "starter_outfit_f_01", out string error);

            Assert.That(ok, Is.False);
            Assert.That(error, Is.EqualTo(WardrobeErrorCodes.GenderMismatch));
        }

        [Test]
        public void Equip_NotOwnedFails()
        {
            GameState state = WP10TestData.CreateState(5000);

            bool ok = CharacterWardrobe.TryEquip(state, _catalog, "shop_suit_01", out string error);

            Assert.That(ok, Is.False);
            Assert.That(error, Is.EqualTo(WardrobeErrorCodes.NotOwned));
        }

        [Test]
        public void Equip_SameSlotReplacesPrevious()
        {
            GameState state = WP10TestData.CreateState(5000);
            CharacterWardrobe.GrantOutfit(state, _catalog, "shop_suit_01", out _);
            CharacterWardrobe.GrantOutfit(state, _catalog, "shop_leather_jacket_01", out _);

            Assert.That(CharacterWardrobe.TryEquip(state, _catalog, "shop_suit_01", out string e1), Is.True, e1);
            Assert.That(CharacterWardrobe.TryEquip(state, _catalog, "shop_leather_jacket_01", out string e2), Is.True, e2);

            Assert.That(CharacterWardrobe.IsEquipped(state.Player, "shop_suit_01"), Is.False);
            Assert.That(CharacterWardrobe.IsEquipped(state.Player, "shop_leather_jacket_01"), Is.True);
        }

        [Test]
        public void Equip_DifferentSlotsCoexist()
        {
            GameState state = WP10TestData.CreateState(5000);
            CharacterWardrobe.GrantOutfit(state, _catalog, "shop_hat_02", out _);
            CharacterWardrobe.GrantOutfit(state, _catalog, "shop_glasses_01", out _);

            Assert.That(CharacterWardrobe.TryEquip(state, _catalog, "shop_hat_02", out string e1), Is.True, e1);
            Assert.That(CharacterWardrobe.TryEquip(state, _catalog, "shop_glasses_01", out string e2), Is.True, e2);

            Assert.That(CharacterWardrobe.IsEquipped(state.Player, "shop_hat_02"), Is.True);
            Assert.That(CharacterWardrobe.IsEquipped(state.Player, "shop_glasses_01"), Is.True);
        }

        [Test]
        public void Equip_TitleLockedEvenIfGrantedFails()
        {
            GameState state = WP10TestData.CreateState(5000);
            CharacterWardrobe.GrantOutfit(state, _catalog, "shop_suit_02", out _);

            bool ok = CharacterWardrobe.TryEquip(state, _catalog, "shop_suit_02", out string error);

            Assert.That(ok, Is.False);
            Assert.That(error, Is.EqualTo(WardrobeErrorCodes.TitleLocked));
        }

        [Test]
        public void Unequip_WorksAndFailsWhenNotEquipped()
        {
            GameState state = WP10TestData.CreateState(5000);
            CharacterWardrobe.GrantOutfit(state, _catalog, "shop_hat_02", out _);
            CharacterWardrobe.TryEquip(state, _catalog, "shop_hat_02", out _);

            Assert.That(CharacterWardrobe.TryUnequip(state, _catalog, "shop_hat_02", out string e1), Is.True, e1);
            Assert.That(CharacterWardrobe.IsEquipped(state.Player, "shop_hat_02"), Is.False);

            Assert.That(CharacterWardrobe.TryUnequip(state, _catalog, "shop_hat_02", out string e2), Is.False);
            Assert.That(e2, Is.EqualTo(WardrobeErrorCodes.NotEquipped));
        }

        [Test]
        public void PurchaseAndEquip_UpdatesPrestigeViaCalculator()
        {
            GameState state = WP10TestData.CreateState(1000);

            bool ok = CharacterWardrobe.TryPurchaseAndEquip(state, _catalog, "shop_suit_01", out string error);
            Assert.That(ok, Is.True, error);

            var calculator = new CharacterPrestigeCalculator();
            int prestige = calculator.RecalculateAndStore(state, _catalog);

            Assert.That(prestige, Is.EqualTo(80));
            Assert.That(state.Secondary.Prestige, Is.EqualTo(80));
        }

        [Test]
        public void GrantStarterOutfits_FemalePlayerGetsFemaleStarters()
        {
            GameState state = WP10TestData.CreateState(0);
            state.Player.Gender = CharacterGender.Female;

            int granted = CharacterWardrobe.GrantStarterOutfits(state, _catalog);

            Assert.That(granted, Is.EqualTo(2));
            Assert.That(CharacterWardrobe.IsOwned(state.Player, "starter_outfit_f_01"), Is.True);
            Assert.That(CharacterWardrobe.IsOwned(state.Player, "starter_outfit_f_02"), Is.True);
            Assert.That(CharacterWardrobe.IsOwned(state.Player, "starter_outfit_m_01"), Is.False);
            Assert.That(CharacterWardrobe.IsEquipped(state.Player, "starter_outfit_f_01"), Is.True);

            // Ikinci cagri yeni sahiplik vermez.
            Assert.That(CharacterWardrobe.GrantStarterOutfits(state, _catalog), Is.EqualTo(0));
        }

        [Test]
        public void EquipHair_StarterHairSetsHairId()
        {
            GameState state = WP10TestData.CreateState(1000);
            state.Player.Gender = CharacterGender.Female;

            bool ok = CharacterWardrobe.TryEquipHair(state, _catalog, "hair_f_03", out string error);

            Assert.That(ok, Is.True, error);
            Assert.That(state.Player.HairId, Is.EqualTo("hair_f_03"));
        }

        [Test]
        public void EquipHair_NonHairAndWrongGenderFail()
        {
            GameState state = WP10TestData.CreateState(1000);

            Assert.That(CharacterWardrobe.TryEquipHair(state, _catalog, "shop_hat_02", out string slotError), Is.False);
            Assert.That(slotError, Is.EqualTo(WardrobeErrorCodes.InvalidOutfitSlot));

            Assert.That(CharacterWardrobe.TryEquipHair(state, _catalog, "hair_f_01", out string genderError), Is.False);
            Assert.That(genderError, Is.EqualTo(WardrobeErrorCodes.GenderMismatch));
        }

        [Test]
        public void ShopListing_ExcludesOwnedAndLocked()
        {
            GameState state = WP10TestData.CreateState(5000);
            CharacterWardrobe.GrantOutfit(state, _catalog, "shop_hat_02", out _);

            var shop = CharacterWardrobe.GetAvailableShopOutfits(state, _catalog);

            Assert.That(shop.Exists(o => o.Id == "shop_hat_02"), Is.False); // sahip olunan
            Assert.That(shop.Exists(o => o.Id == "shop_suit_02"), Is.False); // unvan kilitli
            Assert.That(shop.Exists(o => o.Id == "shop_suit_01"), Is.True);
        }
    }
}
