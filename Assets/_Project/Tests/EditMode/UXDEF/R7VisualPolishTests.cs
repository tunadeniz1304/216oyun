using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.Tests.WP4;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// R7 gorsel rotus regresyon testleri: sehr haritasi detay/milestone
    /// kontrasti, pin/etiket/YOU balonu cakisma yerlesimi, karakter yaratma
    /// ozet satiri + adim sayaci + kontrastlar, ana menu pasif CONTINUE.
    /// </summary>
    [TestFixture]
    public class R7VisualPolishTests
    {
        private static CityMapPin SyntheticVenuePin(CityMapPinKind kind, string title, string lockReason, bool canBuy)
        {
            return new CityMapPin
            {
                Kind = kind,
                Neighborhood = Neighborhood.Harbor,
                Tier = VenueTier.Tier1,
                TitleEn = title,
                Price = 1500,
                CanBuy = canBuy,
                LockReasonEn = lockReason,
                NormalizedX = 0.26f,
                NormalizedY = 0.57f,
                Venue = new VenueDefinitionData
                {
                    DisplayNameEn = "Back Room",
                    Neighborhood = Neighborhood.Harbor,
                    Tier = VenueTier.Tier1,
                    PurchasePrice = 1500,
                    BaseRentPerNight = 20,
                    ParavanNameEn = "Coffeehouse"
                }
            };
        }

        private static GameState EmptyState(int cash)
        {
            return new GameState
            {
                Resources = new ResourceState { Cash = cash },
                Venues = new List<VenueInstanceState>()
            };
        }

        [Test]
        public void CityMap_DetailBody_NoDuplicateTitleAndStatusSplitOut()
        {
            GameState state = EmptyState(3000);
            CityMapPin pin = SyntheticVenuePin(CityMapPinKind.ForSale, "Harbor · Tier 1 · Back Room", "", true);

            string body = CityMapPanel.FormatDetailBodyEn(pin, state);
            string status = CityMapPanel.FormatDetailStatusEn(pin, state);

            Assert.That(body, Does.Not.Contain("Harbor · Tier 1 · Back Room"),
                "Title must not be repeated in the detail body.");
            Assert.That(body, Does.Not.Contain("Ready to buy."));
            Assert.That(body, Does.Contain("Price $1,500"));
            Assert.That(body, Does.Contain("Rent $20/night"));
            Assert.That(body, Does.Contain("Harbor — cheap rooms"));
            Assert.That(status, Is.EqualTo("Ready to buy."));
        }

        [Test]
        public void CityMap_DetailBody_LockedOwnedRivalKeepLockInlineStatus()
        {
            GameState state = EmptyState(3000);
            string lockReason = "Tier locked — own a Tier 1 venue first.";
            CityMapPin locked = SyntheticVenuePin(CityMapPinKind.LockedTier, "Harbor · Tier 2 · Harbor Club", lockReason, false);
            string lockedBody = CityMapPanel.FormatDetailBodyEn(locked, state);
            Assert.That(lockedBody, Does.Not.Contain(lockReason));
            Assert.That(CityMapPanel.FormatDetailStatusEn(locked, state), Is.EqualTo(lockReason));

            CityMapPin owned = SyntheticVenuePin(CityMapPinKind.Owned, "Harbor · Tier 1 · Back Room", "", false);
            string ownedBody = CityMapPanel.FormatDetailBodyEn(owned, state);
            Assert.That(ownedBody, Does.Not.Contain("This is your current venue."));
            Assert.That(CityMapPanel.FormatDetailStatusEn(owned, state), Is.EqualTo("This is your current venue."));

            CityMapPin rival = new CityMapPin
            {
                Kind = CityMapPinKind.Rival,
                Neighborhood = Neighborhood.Harbor,
                Tier = VenueTier.Tier1,
                TitleEn = "Harbor Coffee",
                Price = 1500,
                CanBuy = false,
                LockReasonEn = "Rival venue — not for sale.",
                Rival = new RivalState { RivalId = "harbor_coffee", DisplayName = "Harbor Coffee", Attraction = 2f, Reputation = 1.8f }
            };
            string rivalBody = CityMapPanel.FormatDetailBodyEn(rival, state);
            Assert.That(rivalBody, Does.Not.Contain("Harbor Coffee"));
            Assert.That(rivalBody, Does.Contain("Attraction"));
            Assert.That(CityMapPanel.FormatDetailStatusEn(rival, state), Is.EqualTo("Rival venue — not for sale."));
        }

        [Test]
        public void CityMap_SmallTextColors_MeetContrastOnCreamAndNavy()
        {
            Assert.That(UiTheme.ContrastRatio(CityMapPanel.CreamBodyInk, UiTheme.Cream100), Is.GreaterThanOrEqualTo(7f));
            Assert.That(UiTheme.ContrastRatio(CityMapPanel.CreamMutedInk, UiTheme.Cream100), Is.GreaterThanOrEqualTo(7f));
            Assert.That(UiTheme.ContrastRatio(UiTheme.SuccessTextOnCream, UiTheme.Cream100), Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(UiTheme.ContrastRatio(UiTheme.DangerTextOnCream, UiTheme.Cream100), Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(UiTheme.ContrastRatio(UiTheme.InkGold, UiTheme.Cream100), Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(UiTheme.ContrastRatio(UiTheme.Light100, UiTheme.Navy800), Is.GreaterThanOrEqualTo(7f));
            Assert.That(UiTheme.ContrastRatio(UiTheme.Light100, UiTheme.Hex("191D28")), Is.GreaterThanOrEqualTo(7f));
        }

        private static bool RectsOverlap(CityMapPinRect a, CityMapPinRect b)
        {
            return a.X + a.Width > b.X + 0.01f && b.X + b.Width > a.X + 0.01f
                && a.Y + a.Height > b.Y + 0.01f && b.Y + b.Height > a.Y + 0.01f;
        }

        private static void AssertLayoutClear(IReadOnlyList<CityMapPin> pins, int youIndex)
        {
            List<CityMapPinRect> avoid = new List<CityMapPinRect>
            {
                new CityMapPinRect { X = 20f, Y = 484f, Width = 520f, Height = 268f }
            };
            IReadOnlyList<CityMapPinMarker> markers = CityMapPinLayout.Compute(
                pins, CityMapPanel.MapWidth, CityMapPanel.MapHeight,
                CityMapPinLayout.DefaultPinWidth, CityMapPinLayout.DefaultPinHeight,
                CityMapPinLayout.DefaultLabelHeight, avoid, youIndex);
            Assert.That(markers.Count, Is.EqualTo(pins.Count));

            CityMapPinRect bubble = CityMapPinLayout.YouBubbleRect(markers[youIndex].PinCenterX, markers[youIndex].PinCenterY);
            for (int i = 0; i < markers.Count; i++)
            {
                CityMapPinRect labelA = CityMapPinLayout.LabelRect(markers[i]);
                CityMapPinRect pinA = CityMapPinLayout.PinRect(markers[i].PinCenterX, markers[i].PinCenterY);
                Assert.That(labelA.X, Is.GreaterThanOrEqualTo(-0.01f));
                Assert.That(labelA.Y, Is.GreaterThanOrEqualTo(-0.01f));
                Assert.That(labelA.X + labelA.Width, Is.LessThanOrEqualTo(CityMapPanel.MapWidth + 0.01f));
                Assert.That(labelA.Y + labelA.Height, Is.LessThanOrEqualTo(CityMapPanel.MapHeight + 0.01f));
                Assert.IsFalse(RectsOverlap(labelA, avoid[0]), "Label " + i + " under detail card.");
                Assert.IsFalse(RectsOverlap(pinA, avoid[0]), "Pin " + i + " under detail card.");
                Assert.IsFalse(RectsOverlap(labelA, bubble), "Label " + i + " overlaps YOU bubble.");
                Assert.IsFalse(RectsOverlap(pinA, bubble), "Pin " + i + " overlaps YOU bubble.");
                for (int j = i + 1; j < markers.Count; j++)
                {
                    CityMapPinRect labelB = CityMapPinLayout.LabelRect(markers[j]);
                    CityMapPinRect pinB = CityMapPinLayout.PinRect(markers[j].PinCenterX, markers[j].PinCenterY);
                    Assert.IsFalse(RectsOverlap(labelA, labelB), "Labels overlap: " + i + " / " + j);
                    Assert.IsFalse(RectsOverlap(labelA, pinB), "Label " + i + " overlaps pin " + j);
                    Assert.IsFalse(RectsOverlap(pinA, labelB), "Pin " + i + " overlaps label " + j);
                    Assert.IsFalse(RectsOverlap(pinA, pinB), "Pins overlap: " + i + " / " + j);
                }
            }
        }

        [Test]
        public void CityMap_RealPins_LabelsClearOfPinsLabelsAndYouBubble()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 10000);
            IReadOnlyList<CityMapPin> pins = CityMapPinCatalog.GetPins(state, catalog);
            Assert.That(pins.Count, Is.GreaterThanOrEqualTo(6));
            int you = -1;
            for (int i = 0; i < pins.Count; i++)
            {
                if (pins[i].Kind == CityMapPinKind.Owned) { you = i; break; }
            }
            Assert.That(you, Is.GreaterThanOrEqualTo(0));
            AssertLayoutClear(pins, you);
        }

        [Test]
        public void CityMap_ForSaleYouPin_StillClearOfBubbleAndPins()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStreetState(3000, false);
            IReadOnlyList<CityMapPin> pins = CityMapPinCatalog.GetPins(state, catalog);
            Assert.That(pins.Count, Is.GreaterThanOrEqualTo(4));
            int you = 0;
            for (int i = 0; i < pins.Count; i++)
            {
                if (pins[i].Kind == CityMapPinKind.ForSale && pins[i].Neighborhood == Neighborhood.Harbor) { you = i; break; }
            }
            AssertLayoutClear(pins, you);
        }

        [Test]
        public void CharacterCreation_SummaryLine_HasNoDeveloperArtifacts()
        {
            CharacterCreationDraft draft = CharacterOptionCatalog.CreateDefaultDraft();
            string empty = CharacterCreationPanel.FormatSummaryLine(draft);
            Assert.That(empty, Does.StartWith("No name yet · "));
            Assert.That(empty, Does.Not.Contain("Unnamed"));
            Assert.That(empty, Does.Not.Contain("?"));
            Assert.That(empty, Does.Contain("Hair 1/4"));
            Assert.That(empty, Does.Contain("Skin 2/3"));

            draft.DisplayName = "  ";
            draft.Nickname = "  ";
            Assert.That(CharacterCreationPanel.FormatSummaryLine(draft), Does.StartWith("No name yet · "));

            // QA/test profil adlari gorunmez (VP7-49).
            draft.DisplayName = "Smoke Tester";
            draft.Nickname = "Smoke";
            draft.VenueName = "Smoke Club";
            string sanitized = CharacterCreationPanel.FormatSummaryLine(draft);
            Assert.That(sanitized, Does.Not.Contain("Smoke"));
            Assert.That(sanitized, Does.Not.Contain("Unnamed"));
            Assert.That(sanitized, Does.StartWith("Lucky Tony \"Tony\" · "));
            Assert.That(sanitized, Does.Contain("Venue: Back Room"));
            Assert.That(CityMapPanel.SanitizePlayerDisplayName("Smoke Tester"), Is.EqualTo("Lucky Tony"));
            Assert.That(CityMapPanel.SanitizePlayerDisplayName("Rival Boss"), Is.EqualTo("Rival Boss"));

            draft.DisplayName = "Mara Quinn";
            draft.Nickname = "Joker";
            draft.VenueName = "Golden Anchor";
            string filled = CharacterCreationPanel.FormatSummaryLine(draft);
            Assert.That(filled, Does.StartWith("Mara Quinn \"Joker\" · "));
            Assert.That(filled, Does.Contain("Venue: Golden Anchor"));

            string confirm = CharacterCreationPanel.FormatConfirmSummary(draft);
            Assert.That(confirm, Does.Contain("Name: Mara Quinn"));
            Assert.That(confirm, Does.Contain("Nickname: \"Joker\""));
            Assert.That(confirm, Does.Contain("Charisma "));
            Assert.That(CharacterCreationPanel.FormatConfirmSummary(CharacterOptionCatalog.CreateDefaultDraft()),
                Does.Contain("Name: No name yet"));
        }

        [Test]
        public void CharacterCreation_StepCounterAndPips_ReplacedGlyphRow()
        {
            Assert.That(CharacterCreationPanel.FormatStepCounter(CharacterCreationStep.Gender), Is.EqualTo("1 / 5"));
            Assert.That(CharacterCreationPanel.FormatStepCounter(CharacterCreationStep.Appearance), Is.EqualTo("2 / 5"));
            Assert.That(CharacterCreationPanel.FormatStepCounter(CharacterCreationStep.Attributes), Is.EqualTo("4 / 5"));
            Assert.That(CharacterCreationPanel.FormatStepCounter(CharacterCreationStep.Confirm), Is.EqualTo("5 / 5"));
            Assert.That(CharacterCreationPanel.FormatStepCounter(CharacterCreationStep.Confirm), Does.Not.Contain("["));
            Assert.That(CharacterCreationPanel.StepPipCurrentWidth, Is.GreaterThan(CharacterCreationPanel.StepPipDoneWidth));
            Assert.That(CharacterCreationPanel.StepPipDoneWidth, Is.GreaterThan(CharacterCreationPanel.StepPipUpcomingWidth));
            Assert.That(CharacterCreationPanel.StepPipSlot, Is.GreaterThan(CharacterCreationPanel.StepPipCurrentWidth));
            Assert.That(UiTheme.ContrastRatio(CharacterCreationPanel.StepPipUpcomingColor, UiTheme.Hex("191D28")), Is.GreaterThanOrEqualTo(1.8f));
        }

        [Test]
        public void MainMenu_ButtonsAndContinueHint_StayInBoundsAndDoNotOverlap()
        {
            // 1920x1080 sinir kutusu: 6 buton + "NO SAVE YET" kapsulu.
            for (int i = 0; i < 6; i++)
            {
                Rect r = MainMenuController.MenuButtonRect(i);
                Assert.That(r.xMin + 960f, Is.GreaterThanOrEqualTo(16f));
                Assert.That(r.xMax + 960f, Is.LessThanOrEqualTo(1920f - 16f));
                Assert.That(r.yMin + 540f, Is.GreaterThanOrEqualTo(16f));
                Assert.That(r.yMax + 540f, Is.LessThanOrEqualTo(1080f - 16f));
                if (i > 0)
                {
                    Rect prev = MainMenuController.MenuButtonRect(i - 1);
                    Assert.That(prev.yMin - r.yMax, Is.EqualTo(UiTheme.ButtonSpacing).Within(0.01f));
                    Assert.That(r.x, Is.EqualTo(prev.x).Within(0.01f));
                }
            }
            Rect hint = MainMenuController.ContinueHintRect();
            Rect continueRect = MainMenuController.MenuButtonRect(1);
            Assert.That(hint.xMin - continueRect.xMax, Is.GreaterThanOrEqualTo(8f));
            Assert.That(hint.xMin + 960f, Is.GreaterThanOrEqualTo(16f));
            Assert.That(hint.yMin + 540f, Is.GreaterThanOrEqualTo(16f));
            for (int i = 0; i < 6; i++)
            {
                Rect r = MainMenuController.MenuButtonRect(i);
                bool overlap = hint.xMax > r.xMin && r.xMax > hint.xMin
                    && hint.yMax > r.yMin && r.yMax > hint.yMin;
                Assert.IsFalse(overlap, "Continue hint overlaps menu button " + i);
            }
        }

        [Test]
        public void MainMenu_ContinueDisabledText_MeetsContrastOnDimmedTint()
        {
            Color tint = MainMenuController.ContinueDisabledTint;
            Color sprite = UiTheme.Cream100;
            Color tinted = new Color(sprite.r * tint.r, sprite.g * tint.g, sprite.b * tint.b, 1f);
            Color bg = UiTheme.Navy800;
            Color surface = new Color(
                tinted.r * tint.a + bg.r * (1f - tint.a),
                tinted.g * tint.a + bg.g * (1f - tint.a),
                tinted.b * tint.a + bg.b * (1f - tint.a), 1f);
            Assert.That(UiTheme.ContrastRatio(MainMenuController.ContinueDisabledTextColor, surface),
                Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(UiTheme.ContrastRatio(UiTheme.Cream100, UiTheme.Navy800), Is.GreaterThanOrEqualTo(7f));
            Assert.That(UiTheme.ContrastRatio(UiTheme.Hex("2E3D4C"), UiTheme.Cream100), Is.GreaterThanOrEqualTo(7f));
        }
    }
}
