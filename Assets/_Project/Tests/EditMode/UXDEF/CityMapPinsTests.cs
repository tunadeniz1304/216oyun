using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.Tests.WP4;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    [TestFixture]
    public class CityMapPinsTests
    {
        private static CityMapPin FindPin(IReadOnlyList<CityMapPin> pins, string venueId)
        {
            for (int i = 0; i < pins.Count; i++)
            {
                if (pins[i] != null && pins[i].VenueId == venueId) return pins[i];
            }
            return null;
        }

        private static CityMapPin FindRival(IReadOnlyList<CityMapPin> pins, string rivalId)
        {
            for (int i = 0; i < pins.Count; i++)
            {
                if (pins[i] != null && pins[i].Rival != null && pins[i].Rival.RivalId == rivalId) return pins[i];
            }
            return null;
        }

        [Test]
        public void LockedMap_PinReasonSaysNeed500()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStreetState(400, false);

            IReadOnlyList<CityMapPin> pins = CityMapPinCatalog.GetPins(state, catalog);
            CityMapPin pin = FindPin(pins, "venue_tier1_harbor");

            Assert.That(pin, Is.Not.Null);
            Assert.That(pin.CanBuy, Is.False);
            Assert.That(pin.LockReasonEn, Is.EqualTo("Preview — reach $500 on the street to unlock venue purchases."));
            Assert.That(pin.LockReasonEn, Does.Not.Contain("open the city map"));
            Assert.That(pin.ShortLabelEn, Does.Contain("$1,500"));
        }

        // ------------------------------------------------------------
        // WP-6 (V61): harita onizleme dili, gri/devre disi Locked butonu,
        // milestone metni ve rakip kartindaki itibar olcegi.
        // ------------------------------------------------------------

        [Test]
        public void CityMapPreviewSummary_NeverClaimsMapIsLocked()
        {
            string preview = CityMapController.FormatSummaryText(200, 500, false, false);
            StringAssert.Contains("preview", preview.ToLowerInvariant());
            StringAssert.Contains("$500", preview);
            StringAssert.Contains("$200", preview);
            Assert.That(preview.ToLowerInvariant(), Does.Not.Contain("locked"));
            Assert.That(preview, Does.Not.Contain("open the city map"));

            string unlocked = CityMapController.FormatSummaryText(800, 500, true, false);
            StringAssert.Contains("$800", unlocked);
            StringAssert.Contains("Buy or Relocate", unlocked);
            Assert.AreEqual(unlocked, CityMapController.FormatSummaryText(800, 500, false, true),
                "aktif mekan varken tasinma ozeti de ayni");
        }

        [Test]
        public void LockedBuyButton_IsNeutralGrayWithReadableText()
        {
            Color locked = CityMapPanel.LockedButtonColor;
            Assert.That(locked.g - locked.r, Is.InRange(-0.06f, 0.06f), "notr gri (kirmizi/yesil)");
            Assert.That(locked.b - locked.g, Is.InRange(-0.06f, 0.06f), "notr gri (yesil/mavi)");
            Assert.That(UiTheme.ContrastRatio(CityMapPanel.LockedButtonTextColor, locked),
                Is.GreaterThanOrEqualTo(4.5f), "kilitli buton metni okunur");
            Assert.AreNotEqual(UiTheme.Green500, locked, "yesil CTA rengi olmamali");
        }

        [Test]
        public void First500Milestone_NamesVenueBuyingNotLockedMap()
        {
            MilestoneDefinitionData def = MilestoneDefinitions.FindHumanDefinition(
                MilestoneDefinitions.IdCash500, null);
            Assert.That(def, Is.Not.Null);
            Assert.That(def.DescriptionEn, Does.Not.Contain("unlock the city map"));
            StringAssert.Contains("venue buying", def.DescriptionEn);
            string reward = MilestoneDefinitions.FormatRewardEn(def);
            Assert.That(reward, Does.Not.Contain("City Map Unlock"));
            StringAssert.Contains("Venue Buying", reward);
        }

        [Test]
        public void RivalDetail_UsesHudReputationScale()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStreetState(2000, true);
            state.Rivals = new List<RivalState>
            {
                new RivalState
                {
                    RivalId = "harbor_coffee", DisplayName = "Harbor Coffee",
                    Neighborhood = Neighborhood.Harbor, Tier = VenueTier.Tier1,
                    VenueValue = 1500, Attraction = 14f, Reputation = 35f
                }
            };
            CityMapPin rival = FindRival(CityMapPinCatalog.GetPins(state, catalog), "harbor_coffee");
            string detail = CityMapPinCatalog.DescribePinEn(rival, state);
            StringAssert.Contains("Reputation 1.8", detail);
            Assert.That(detail, Does.Not.Contain("Reputation 35"));
        }

        [Test]
        public void UnlockedButPoor_PinReasonSaysNeedPrice()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStreetState(600, false);

            CityMapPin pin = FindPin(CityMapPinCatalog.GetPins(state, catalog), "venue_tier1_harbor");

            Assert.That(pin, Is.Not.Null);
            Assert.That(pin.CanBuy, Is.False);
            Assert.That(pin.LockReasonEn, Is.EqualTo("Need $1,500."));
            string detail = CityMapPinCatalog.DescribePinEn(pin, state);
            Assert.That(detail, Does.Contain("Need $1,500."));
            Assert.That(detail, Does.Contain("Harbor"));
        }

        [Test]
        public void RichEnough_PinIsBuyableWithoutLockReason()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStreetState(2000, true);

            CityMapPin pin = FindPin(CityMapPinCatalog.GetPins(state, catalog), "venue_tier1_harbor");

            Assert.That(pin, Is.Not.Null);
            Assert.That(pin.CanBuy, Is.True);
            Assert.That(pin.LockReasonEn, Is.Empty);
        }

        [Test]
        public void NoVenueYet_Tier2PreviewSaysTierLocked()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStreetState(2000, true);

            CityMapPin pin = FindPin(CityMapPinCatalog.GetPins(state, catalog), "venue_tier2_market");

            Assert.That(pin, Is.Not.Null);
            Assert.That(pin.Kind, Is.EqualTo(CityMapPinKind.LockedTier));
            Assert.That(pin.CanBuy, Is.False);
            Assert.That(pin.LockReasonEn, Is.EqualTo("Tier locked — own a Tier 1 venue first."));
        }

        [Test]
        public void ActiveTier1_Tier2BuyableTier3LockedAndOwnedPinShown()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 10000);

            IReadOnlyList<CityMapPin> pins = CityMapPinCatalog.GetPins(state, catalog);

            CityMapPin tier2 = FindPin(pins, "venue_tier2_market");
            Assert.That(tier2, Is.Not.Null);
            Assert.That(tier2.Kind, Is.EqualTo(CityMapPinKind.ForSale));
            Assert.That(tier2.CanBuy, Is.True, tier2.LockReasonEn);

            CityMapPin tier3 = FindPin(pins, "venue_tier3_seaside");
            Assert.That(tier3, Is.Not.Null);
            Assert.That(tier3.Kind, Is.EqualTo(CityMapPinKind.LockedTier));
            Assert.That(tier3.LockReasonEn, Is.EqualTo("Tier locked — own a Tier 2 venue first."));

            CityMapPin owned = FindPin(pins, "venue_tier1_harbor");
            Assert.That(owned, Is.Not.Null);
            Assert.That(owned.Kind, Is.EqualTo(CityMapPinKind.Owned));
            Assert.That(owned.ShortLabelEn, Is.EqualTo("Your venue"));
        }

        [Test]
        public void RivalPins_ShowDefaultRivalNamesAndCannotBuy()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStreetState(2000, true);

            IReadOnlyList<CityMapPin> pins = CityMapPinCatalog.GetPins(state, catalog);

            Assert.That(FindRival(pins, "golden_palace").TitleEn, Is.EqualTo("Golden Palace"));
            Assert.That(FindRival(pins, "velvet_club").TitleEn, Is.EqualTo("Velvet Club"));
            Assert.That(FindRival(pins, "harbor_coffee").TitleEn, Is.EqualTo("Harbor Coffee"));
            CityMapPin rival = FindRival(pins, "golden_palace");
            Assert.That(rival.CanBuy, Is.False);
            Assert.That(rival.LockReasonEn, Is.EqualTo("Rival venue — not for sale."));
            Assert.That(rival.ShortLabelEn, Does.Contain("Golden Palace"));
        }

        [Test]
        public void NeighborhoodBlurbs_AreEnglishAndDistinct()
        {
            string harbor = CityMapPinCatalog.GetNeighborhoodBlurbEn(Neighborhood.Harbor);
            string market = CityMapPinCatalog.GetNeighborhoodBlurbEn(Neighborhood.Market);
            string seaside = CityMapPinCatalog.GetNeighborhoodBlurbEn(Neighborhood.Seaside);

            Assert.That(harbor, Does.Contain("Harbor"));
            Assert.That(market, Does.Contain("Market"));
            Assert.That(seaside, Does.Contain("Seaside"));
            Assert.That(harbor, Is.Not.EqualTo(market));
            Assert.That(market, Is.Not.EqualTo(seaside));
        }

        [Test]
        public void FormatCash_UsesCommaGrouping()
        {
            Assert.That(CityMapPinCatalog.FormatCash(0), Is.EqualTo("$0"));
            Assert.That(CityMapPinCatalog.FormatCash(500), Is.EqualTo("$500"));
            Assert.That(CityMapPinCatalog.FormatCash(1500), Is.EqualTo("$1,500"));
            Assert.That(CityMapPinCatalog.FormatCash(15000), Is.EqualTo("$15,000"));
        }

        [Test]
        public void RefreshAvailability_UpdatesStalePinAfterCashChanges()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStreetState(600, false);
            IReadOnlyList<CityMapPin> pins = CityMapPinCatalog.GetPins(state, catalog);
            CityMapPin pin = FindPin(pins, "venue_tier1_harbor");

            Assert.That(pin, Is.Not.Null);
            Assert.That(pin.CanBuy, Is.False);
            Assert.That(pin.LockReasonEn, Is.EqualTo("Need $1,500."));
            Assert.That(CityMapPinCatalog.GetPinLabelEn(pin), Does.Contain("LOCKED"));

            // QA18: harita acikken kasa artarsa (top-up/pasif gelir) eski pin
            // aninda satin alinabilir hale gelmeli; LOCKED etiketi kalkmali.
            state.Resources.Cash = 3000;
            CityMapPinCatalog.RefreshAvailability(pins, state, catalog);

            Assert.That(pin.Kind, Is.EqualTo(CityMapPinKind.ForSale));
            Assert.That(pin.CanBuy, Is.True, "guncel nakit fiyati karsiliyor");
            Assert.That(pin.LockReasonEn, Is.Empty);
            Assert.That(pin.ShortLabelEn, Does.Not.Contain("locked"));
            Assert.That(CityMapPinCatalog.GetPinLabelEn(pin), Does.Not.Contain("LOCKED"));
            Assert.That(pin.TitleEn, Is.EqualTo("Harbor · Tier 1 · Back Room"));

            // Kasa tekrar duserse kilit geri gelir (tek yonlu bayatlik yok).
            state.Resources.Cash = 700;
            CityMapPinCatalog.RefreshAvailability(pins, state, catalog);

            Assert.That(pin.CanBuy, Is.False);
            Assert.That(pin.LockReasonEn, Is.EqualTo("Need $1,500."));
            Assert.That(CityMapPinCatalog.GetPinLabelEn(pin), Does.Contain("LOCKED"));

            // Kilitli ust basamak pinleri satin alinabilir olmaz.
            CityMapPin tier2 = FindPin(pins, "venue_tier2_market");
            Assert.That(tier2, Is.Not.Null);
            Assert.That(tier2.CanBuy, Is.False);
            Assert.That(tier2.LockReasonEn, Is.Not.Empty);
        }

        [Test]
        public void GetLockReason_AlreadyOwned()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 10000);
            VenueDefinitionData def;
            catalog.TryGetVenue("venue_tier1_harbor", out def);

            Assert.That(CityMapPinCatalog.GetLockReasonEn(state, def, catalog), Is.EqualTo("Already yours."));
        }
    }
}
