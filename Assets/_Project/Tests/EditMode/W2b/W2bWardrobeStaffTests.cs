using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.Tests.WP10;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.W2b
{
    /// <summary>W2b: kiyafet magazasi sorgulari, prestij etkisi ve personel paneli API'leri.</summary>
    [TestFixture]
    public class W2bWardrobeStaffTests
    {
        // ---------- Kiyafet magazasi (D-11: 6 parca x 2 varyant) ----------

        [Test]
        public void ShopEntries_TwelveItems_SixPiecesTimesTwoVariants()
        {
            var catalog = WP10TestData.CreateCatalog();
            GameState state = WP10TestData.CreateState(50000);

            List<WardrobeShopEntry> entries = WardrobeShopQuery.GetEntries(state, catalog);

            Assert.AreEqual(12, entries.Count);
            var pieces = new Dictionary<string, int>();
            foreach (WardrobeShopEntry entry in entries)
            {
                Assert.IsFalse(entry.Definition.IsStarter);
                Assert.AreNotEqual(OutfitSlot.Hair, entry.Definition.Slot);
                string id = entry.Definition.Id;
                string piece = id.EndsWith("_01") || id.EndsWith("_02") ? id.Substring(0, id.Length - 3) : id;
                pieces.TryGetValue(piece, out int count);
                pieces[piece] = count + 1;
            }
            Assert.AreEqual(6, pieces.Count);
            foreach (var pair in pieces) Assert.AreEqual(2, pair.Value, pair.Key);
        }

        [Test]
        public void ShopEntries_TitleLockReasonNamesTheTitle()
        {
            var catalog = WP10TestData.CreateCatalog();
            GameState state = WP10TestData.CreateState(50000);

            WardrobeShopEntry suit02 = FindEntry(state, catalog, "shop_suit_02");
            Assert.IsNotNull(suit02);
            Assert.IsFalse(suit02.IsTitleUnlocked);
            Assert.That(suit02.LockReason, Does.Contain("Club Boss"));

            state.Player.TitleIds.Add("title_club_boss");
            WardrobeShopEntry unlocked = FindEntry(state, catalog, "shop_suit_02");
            Assert.IsTrue(unlocked.IsTitleUnlocked);
            Assert.AreEqual("", unlocked.LockReason);
        }

        [Test]
        public void ShopEntries_OwnedEquippedFlagsAndEffectivePrice()
        {
            var catalog = WP10TestData.CreateCatalog();
            GameState state = WP10TestData.CreateState(50000);
            state.Player.PerkIds.Add("perk_bargain_hunter");
            CharacterWardrobe.GrantOutfit(state, catalog, "shop_hat_02", out _);
            CharacterWardrobe.TryEquip(state, catalog, "shop_hat_02", out _);

            WardrobeShopEntry hat = FindEntry(state, catalog, "shop_hat_02");
            Assert.IsTrue(hat.IsOwned);
            Assert.IsTrue(hat.IsEquipped);

            WardrobeShopEntry suit = FindEntry(state, catalog, "shop_suit_01");
            Assert.AreEqual(540, suit.EffectivePrice); // bargain_hunter: $600 - %10
        }

        [Test]
        public void PreviewEquipped_ReplacesSameSlotKeepsOthers()
        {
            var catalog = WP10TestData.CreateCatalog();
            GameState state = WP10TestData.CreateState(50000);
            CharacterWardrobe.GrantOutfit(state, catalog, "shop_hat_02", out _);
            CharacterWardrobe.GrantOutfit(state, catalog, "shop_glasses_01", out _);
            CharacterWardrobe.TryEquip(state, catalog, "shop_hat_02", out _);
            CharacterWardrobe.TryEquip(state, catalog, "shop_glasses_01", out _);

            List<string> preview = WardrobeShopQuery.BuildPreviewEquippedIds(state, catalog, "shop_hat_01");

            Assert.IsTrue(preview.Contains("shop_hat_01"));
            Assert.IsFalse(preview.Contains("shop_hat_02"));
            Assert.IsTrue(preview.Contains("shop_glasses_01"));
            // Gercek giyim prova yuzunden degismez.
            Assert.IsTrue(state.Player.EquippedOutfitIds.Contains("shop_hat_02"));
        }

        [Test]
        public void PrestigeBreakdown_EquippedPlusTitles()
        {
            var catalog = WP10TestData.CreateCatalog();
            GameState state = WP10TestData.CreateState(50000);
            CharacterWardrobe.GrantOutfit(state, catalog, "shop_suit_01", out _);
            CharacterWardrobe.GrantOutfit(state, catalog, "shop_hat_02", out _);
            CharacterWardrobe.TryEquip(state, catalog, "shop_suit_01", out _);
            CharacterWardrobe.TryEquip(state, catalog, "shop_hat_02", out _);
            state.Player.TitleIds.Add("title_back_room_owner");

            Assert.AreEqual(100, WardrobeShopQuery.GetEquippedPrestige(state, catalog)); // 80 + 20
            Assert.AreEqual(25, WardrobeShopQuery.GetTitlePrestige(state));
        }

        [Test]
        public void SlotDisplayNames_ArePanelFriendly()
        {
            Assert.AreEqual("Suit / Jacket", WardrobeShopPanel.SlotDisplayName(OutfitSlot.FullBody));
            Assert.AreEqual("Glasses", WardrobeShopPanel.SlotDisplayName(OutfitSlot.Eyewear));
            Assert.AreEqual("Hat", WardrobeShopPanel.SlotDisplayName(OutfitSlot.Hat));
        }

        // ---------- Prestij etkisi (aday kalitesi + balina agirligi) ----------

        [Test]
        public void PrestigeEffects_CandidateTierThresholdsMatchStaffGenerator()
        {
            Assert.AreEqual(0, PrestigeEffects.GetCandidateQualityTier(0));
            Assert.AreEqual(0, PrestigeEffects.GetCandidateQualityTier(99));
            Assert.AreEqual(1, PrestigeEffects.GetCandidateQualityTier(100));
            Assert.AreEqual(1, PrestigeEffects.GetCandidateQualityTier(299));
            Assert.AreEqual(2, PrestigeEffects.GetCandidateQualityTier(300));
            Assert.AreEqual(2, PrestigeEffects.GetCandidateQualityTier(999));
        }

        [Test]
        public void PrestigeWhaleMultiplier_RisesToDoubleAt300()
        {
            Assert.AreEqual(1f, EconomyBalanceDefaults.PrestigeWhaleWeightMultiplier(0), 0.001f);
            Assert.AreEqual(1.5f, EconomyBalanceDefaults.PrestigeWhaleWeightMultiplier(150), 0.001f);
            Assert.AreEqual(2f, EconomyBalanceDefaults.PrestigeWhaleWeightMultiplier(300), 0.001f);
            Assert.AreEqual(2f, EconomyBalanceDefaults.PrestigeWhaleWeightMultiplier(999), 0.001f);
            Assert.AreEqual(1f, EconomyBalanceDefaults.PrestigeWhaleWeightMultiplier(-10), 0.001f);
            Assert.AreEqual(1.5f, PrestigeEffects.GetWhaleWeightMultiplier(150), 0.001f);
        }

        [Test]
        public void PrestigeSummary_MentionsBothEffects()
        {
            GameState state = WP10TestData.CreateState(0);
            state.Secondary.Prestige = 120;
            string summary = PrestigeEffects.BuildSummary(state);
            Assert.That(summary, Does.Contain("Candidate quality"));
            Assert.That(summary, Does.Contain("Whale"));
        }

        // ---------- Personel paneli API'leri ----------

        [Test]
        public void BonusAmount_HalfWageClamped25To100()
        {
            Assert.AreEqual(25, StaffManager.GetBonusAmount(MakeMember("m1", 30)));
            Assert.AreEqual(50, StaffManager.GetBonusAmount(MakeMember("m2", 100)));
            Assert.AreEqual(100, StaffManager.GetBonusAmount(MakeMember("m3", 400)));
            Assert.AreEqual(25, StaffManager.GetBonusAmount(MakeMember("m4", 16)));
            Assert.AreEqual(25, StaffManager.GetBonusAmount(null));
        }

        [Test]
        public void SuggestRaise_TenPercentCappedAtRoleCeiling()
        {
            var catalog = new StaffTestCatalog();
            StaffMemberState dealer = MakeMember("d1", 65);
            dealer.RoleKind = StaffRoleKind.Dealer;
            Assert.AreEqual(71, StaffManager.SuggestRaiseWage(catalog, dealer));

            StaffMemberState maxed = MakeMember("d2", 97); // dealer tavani 65*1.5 = 97
            maxed.RoleKind = StaffRoleKind.Dealer;
            Assert.AreEqual(0, StaffManager.SuggestRaiseWage(catalog, maxed));

            Assert.AreEqual(0, StaffManager.SuggestRaiseWage(catalog, null));
        }

        [Test]
        public void CycleManagerAssignment_RotatesManagersAndMirrors()
        {
            GameState state = StaffTestStateFactory.MakeVenueState(VenueTier.Tier3, RoomKind.MainHall);
            StaffMemberState m1 = MakeMember("mgr1", 150);
            m1.RoleKind = StaffRoleKind.Manager;
            StaffMemberState m2 = MakeMember("mgr2", 150);
            m2.RoleKind = StaffRoleKind.Manager;
            state.Staff.Add(m1);
            state.Staff.Add(m2);
            VenueInstanceState venue = state.Venues[0];

            Assert.IsTrue(StaffManager.CycleManagerAssignment(state, venue.InstanceId));
            Assert.AreEqual(m1.StaffId, venue.ManagerStaffId);
            Assert.AreEqual(venue.InstanceId, m1.AssignedVenueInstanceId);

            Assert.IsTrue(StaffManager.CycleManagerAssignment(state, venue.InstanceId));
            Assert.AreEqual(m2.StaffId, venue.ManagerStaffId);
            Assert.AreEqual("", m1.AssignedVenueInstanceId);
            Assert.AreEqual(venue.InstanceId, m2.AssignedVenueInstanceId);
        }

        [Test]
        public void RoleGates_TierRoomAndWaveReasons()
        {
            var catalog = new StaffTestCatalog();
            GameState tier1 = StaffTestStateFactory.MakeVenueState(VenueTier.Tier1, RoomKind.MainHall);
            Assert.AreEqual("", StaffManager.GetRoleGateReason(tier1, catalog, Role(StaffRoleKind.Dealer)));
            Assert.That(StaffManager.GetRoleGateReason(tier1, catalog, Role(StaffRoleKind.Bartender)), Does.Contain("Bar"));
            Assert.AreEqual("Tier 2 venue", StaffManager.GetRoleGateReason(tier1, catalog, Role(StaffRoleKind.Doorman)));
            // BAL18-06: Manager MinTier 3 -> 2; Tier 1'de kilitli, Tier 2'de acik.
            Assert.AreEqual("Tier 2 venue", StaffManager.GetRoleGateReason(tier1, catalog, Role(StaffRoleKind.Manager)));
            Assert.AreEqual("Tier 3 venue", StaffManager.GetRoleGateReason(tier1, catalog, Role(StaffRoleKind.Artist)));

            GameState tier2 = StaffTestStateFactory.MakeVenueState(
                VenueTier.Tier2, RoomKind.MainHall, RoomKind.Bar, RoomKind.CashOffice);
            Assert.AreEqual("", StaffManager.GetRoleGateReason(tier2, catalog, Role(StaffRoleKind.Bartender)));
            Assert.AreEqual("", StaffManager.GetRoleGateReason(tier2, catalog, Role(StaffRoleKind.Accountant)));
            Assert.AreEqual("", StaffManager.GetRoleGateReason(tier2, catalog, Role(StaffRoleKind.Doorman)));
            Assert.AreEqual("", StaffManager.GetRoleGateReason(tier2, catalog, Role(StaffRoleKind.Manager)),
                "Tier 2'de mudur alinabilmeli (BAL18-06)");
            Assert.AreEqual("Tier 3 venue", StaffManager.GetRoleGateReason(tier2, catalog, Role(StaffRoleKind.Artist)));

            GameState tier3 = StaffTestStateFactory.MakeVenueState(
                VenueTier.Tier3, RoomKind.MainHall, RoomKind.Bar, RoomKind.CashOffice, RoomKind.Stage);
            Assert.AreEqual(0, StaffManager.DescribeLockedRoles(tier3, catalog).Count);
        }

        [Test]
        public void AllTenRolesAppearAtTier3WithRequiredRooms()
        {
            var catalog = new StaffTestCatalog();
            GameState state = StaffTestStateFactory.MakeVenueState(
                VenueTier.Tier3, RoomKind.MainHall, RoomKind.Bar, RoomKind.CashOffice, RoomKind.Stage);
            IReadOnlyList<StaffCandidateState> candidates =
                new StaffGenerator().GenerateCandidates(state, catalog, new StaffTestRandom(2024), 400);

            var kinds = new HashSet<StaffRoleKind>();
            foreach (StaffCandidateState c in candidates) kinds.Add(c.RoleKind);
            Assert.AreEqual(10, kinds.Count);
            foreach (StaffRoleKind kind in System.Enum.GetValues(typeof(StaffRoleKind)))
            {
                Assert.IsTrue(kinds.Contains(kind), "Missing role at Tier3: " + kind);
            }
        }

        [Test]
        public void TraitDisplayName_OnlyWhenRevealed()
        {
            Assert.That(StaffManager.GetTraitDisplayName(StaffTrait.LightFingers, true), Does.Contain("Light fingers"));
            Assert.AreEqual("Unknown trait", StaffManager.GetTraitDisplayName(StaffTrait.LightFingers, false));
            Assert.AreEqual("Unknown trait", StaffManager.GetTraitDisplayName(StaffTrait.Unknown, true));
        }

        [Test]
        public void FormatMeter_Blocks()
        {
            Assert.AreEqual("----------", StaffManager.FormatMeter(0, 10));
            Assert.AreEqual("##########", StaffManager.FormatMeter(100, 10));
            Assert.AreEqual("#####-----", StaffManager.FormatMeter(50, 10));
            Assert.AreEqual("#######---", StaffManager.FormatMeter(70, 10));
            Assert.AreEqual("##########", StaffManager.FormatMeter(150, 10));
        }

        [Test]
        public void PortraitSeed_CandidateAndHiredShareVariant()
        {
            string candidateKey = StaffPanel.PortraitKey("cand_n3_dealer_0_12345678", StaffRoleKind.Dealer);
            string hiredKey = StaffPanel.PortraitKey("staff_cand_n3_dealer_0_12345678", StaffRoleKind.Dealer);
            Assert.AreEqual(candidateKey, hiredKey);
            Assert.That(candidateKey, Does.StartWith("chr_staff_dealer_0"));
            Assert.AreEqual("chr_staff_doorkeeper_01", StaffPanel.PortraitKey("anyone", StaffRoleKind.Doorman));
            Assert.AreEqual("chr_staff_performer_01", StaffPanel.PortraitKey("anyone", StaffRoleKind.Artist));
        }

        // ---------- Yardimcilar ----------

        private static WardrobeShopEntry FindEntry(GameState state, WP10StubCatalog catalog, string outfitId)
        {
            foreach (WardrobeShopEntry entry in WardrobeShopQuery.GetEntries(state, catalog))
            {
                if (entry.Definition.Id == outfitId) return entry;
            }
            return null;
        }

        private static StaffRoleData Role(StaffRoleKind kind)
        {
            return StaffRoleDefaults.GetByKind(kind);
        }

        private static StaffMemberState MakeMember(string staffId, int wage)
        {
            StaffMemberState member = StaffTestStateFactory.MakeStaff(staffId, StaffRoleKind.Dealer, StaffTrait.Honest);
            member.WagePerNight = wage;
            return member;
        }
    }
}
