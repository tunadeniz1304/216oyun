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
            // FIX-19: "No name yet" kaldirildi; bos isim varsayilan "Tony" gosterir.
            Assert.That(empty, Does.StartWith("Tony · "));
            Assert.That(empty, Does.Not.Contain("No name yet"));
            Assert.That(empty, Does.Not.Contain("Unnamed"));
            Assert.That(empty, Does.Not.Contain("?"));
            Assert.That(empty, Does.Contain("Hair 1/4"));
            Assert.That(empty, Does.Contain("Skin 2/3"));

            draft.DisplayName = "  ";
            draft.Nickname = "  ";
            Assert.That(CharacterCreationPanel.FormatSummaryLine(draft), Does.StartWith("Tony · "));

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
                Does.Contain("Name: Tony"));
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

        // ------------------------------------------------------------------
        // R8: karakter yaratma + ana menu + kayit slotlari + ayarlar rotuslari
        // ------------------------------------------------------------------

        private static Color BlendOver(Color top, Color bottom)
        {
            float a = Mathf.Clamp01(top.a);
            return new Color(
                top.r * a + bottom.r * (1f - a),
                top.g * a + bottom.g * (1f - a),
                top.b * a + bottom.b * (1f - a),
                1f);
        }

        private static Color ContinuePassiveSurface()
        {
            Color tint = MainMenuController.ContinueDisabledTint;
            Color tinted = new Color(
                UiTheme.Cream100.r * tint.r,
                UiTheme.Cream100.g * tint.g,
                UiTheme.Cream100.b * tint.b,
                tint.a);
            return BlendOver(tinted, UiTheme.Navy800);
        }

        [Test]
        public void CharacterCreation_ProfileCard_StartingAttributesSpellingAndLayout()
        {
            Assert.That(CharacterCreationPanel.StartingAttributesTitle, Is.EqualTo("STARTING ATTRIBUTES"));
            Assert.That(CharacterCreationPanel.StartingAttributesTitle, Does.Not.Contain("STARING"));

            // Uc sutun ayni ust hizada ve ayni yukseklikte.
            Assert.That(CharacterCreationPanel.CardTop, Is.EqualTo(184f).Within(0.01f));
            Assert.That(CharacterCreationPanel.LeftCardWidth, Is.EqualTo(420f).Within(0.01f));
            Assert.That(CharacterCreationPanel.RightCardWidth, Is.EqualTo(428f).Within(0.01f));
            Assert.That(CharacterCreationPanel.CardHeight, Is.EqualTo(716f).Within(0.01f));
            Assert.That(CharacterCreationPanel.RightContentLeft, Is.GreaterThan(0f));
            Assert.That(CharacterCreationPanel.RightContentRight - CharacterCreationPanel.RightContentLeft,
                Is.EqualTo(CharacterCreationPanel.ContentWidth).Within(0.01f));
            Assert.That(CharacterCreationPanel.LeftContentRight - CharacterCreationPanel.LeftContentLeft,
                Is.EqualTo(CharacterCreationPanel.ContentWidth).Within(0.01f));

            // WP-8 (V34): tum icerik altin ic cizginin >= 24 px icerisindedir.
            float minInset = CharacterCreationPanel.CardFrameInnerInset
                + CharacterCreationPanel.MinCardInnerPadding;
            Assert.That(CharacterCreationPanel.LeftContentLeft, Is.GreaterThanOrEqualTo(minInset),
                "sol kart sol ic bosluk");
            Assert.That(CharacterCreationPanel.LeftCardWidth - CharacterCreationPanel.LeftContentRight,
                Is.GreaterThanOrEqualTo(minInset), "sol kart sag ic bosluk");
            Assert.That(CharacterCreationPanel.RightContentLeft, Is.GreaterThanOrEqualTo(minInset),
                "sag kart sol ic bosluk");
            Assert.That(CharacterCreationPanel.RightCardWidth - CharacterCreationPanel.RightContentRight,
                Is.GreaterThanOrEqualTo(minInset), "sag kart sag ic bosluk");

            // Sag ic bosluk >= 24 px; nitelik deger sutunu ve kontrol dugmeleri kart icinde.
            Assert.That(CharacterCreationPanel.RightInnerPadding,
                Is.GreaterThanOrEqualTo(CharacterCreationPanel.MinCardRightPadding));
            float hintValueRight = CharacterCreationPanel.HintValueX + CharacterCreationPanel.HintValueWidth;
            Assert.That(hintValueRight, Is.EqualTo(CharacterCreationPanel.RightContentRight).Within(0.01f));
            Assert.That(CharacterCreationPanel.RightCardWidth - hintValueRight,
                Is.GreaterThanOrEqualTo(CharacterCreationPanel.MinCardRightPadding));
            float plusRight = CharacterCreationPanel.AttributePlusX + CharacterCreationPanel.AttributeButtonSize;
            Assert.That(plusRight, Is.LessThanOrEqualTo(CharacterCreationPanel.RightContentRight + 0.01f));
            float valueRight = CharacterCreationPanel.AttributeValueX + CharacterCreationPanel.AttributeValueWidth;
            Assert.That(valueRight, Is.LessThanOrEqualTo(CharacterCreationPanel.RightContentRight + 0.01f));
            Assert.That(CharacterCreationPanel.AttributeMinusX, Is.GreaterThanOrEqualTo(
                CharacterCreationPanel.RightContentLeft));
            Assert.That(CharacterCreationPanel.AttributeMinusX + CharacterCreationPanel.AttributeButtonSize,
                Is.LessThan(CharacterCreationPanel.AttributeValueX));
            Assert.That(valueRight, Is.LessThan(CharacterCreationPanel.AttributePlusX));
        }

        [Test]
        public void CharacterCreation_AllSteps_ContentStaysInsideCards()
        {
            const float eps = 0.01f;
            int rightFailures = 0;
            float rx = CharacterCreationPanel.RightContentLeft;
            float rw = CharacterCreationPanel.ContentWidth;
            // StepHint (Gender/Appearance adimlari) — FIX-19: koken kartlarina
            // yer acmak icin ust icerik sikistirildi; WP-8 ic bosluklari korur.
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, CharacterCreationPanel.HintTitleTopY,
                rw, CharacterCreationPanel.HintTitleHeight));
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, CharacterCreationPanel.HintBodyTopY,
                rw, CharacterCreationPanel.HintBodyHeight));
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, CharacterCreationPanel.HintRuleTopY, rw, 2f));
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, CharacterCreationPanel.HintStatsTitleTopY,
                CharacterCreationPanel.HintStatsTitleWidth, CharacterCreationPanel.HintStatsTitleHeight));
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(CharacterCreationPanel.HintPointsX,
                CharacterCreationPanel.HintPointsTopY, CharacterCreationPanel.HintPointsWidth,
                CharacterCreationPanel.HintPointsHeight));
            Assert.That(CharacterCreationPanel.HintStatsTitleWidth, Is.GreaterThanOrEqualTo(190f));
            Assert.That(CharacterCreationPanel.HintPointsX, Is.GreaterThan(CharacterCreationPanel.RightContentLeft));
            Assert.That(CharacterCreationPanel.HintPointsX + CharacterCreationPanel.HintPointsWidth,
                Is.EqualTo(CharacterCreationPanel.RightContentRight).Within(eps));
            for (int h = 0; h < 3; h++)
            {
                float y = CharacterCreationPanel.HintRowStartY + h * CharacterCreationPanel.HintRowStepY;
                Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, y, 156f, CharacterCreationPanel.HintRowNameHeight),
                    "hint name " + h);
                Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(
                    CharacterCreationPanel.HintValueX, y, CharacterCreationPanel.HintValueWidth,
                    CharacterCreationPanel.HintRowNameHeight), "hint value " + h);
                Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, y + CharacterCreationPanel.HintRowDescOffset,
                    CharacterCreationPanel.HintDescWidth, CharacterCreationPanel.HintRowDescHeight), "hint desc " + h);
                if (!CharacterCreationPanel.RightCardRectFits(
                    CharacterCreationPanel.HintValueX, y, CharacterCreationPanel.HintValueWidth,
                    CharacterCreationPanel.HintRowNameHeight)) rightFailures++;
            }
            Assert.That(rightFailures, Is.EqualTo(0));
            Assert.That(CharacterCreationPanel.HintRowStartY + 2f * CharacterCreationPanel.HintRowStepY
                + CharacterCreationPanel.HintRowDescOffset + CharacterCreationPanel.HintRowDescHeight,
                Is.EqualTo(CharacterCreationPanel.HintLastDescBottom).Within(eps));
            Assert.That(CharacterCreationPanel.HintLastDescBottom,
                Is.LessThanOrEqualTo(CharacterCreationPanel.StepContentMaxBottom + eps));

            // Identity adimi.
            float[] identityRows = { 4f, 80f, 156f };
            for (int i = 0; i < identityRows.Length; i++)
            {
                float y = identityRows[i];
                Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, y, rw,
                    CharacterCreationPanel.IdentityLabelHeight), "identity label " + i);
                Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx,
                    y + CharacterCreationPanel.IdentityInputOffsetY, rw,
                    CharacterCreationPanel.IdentityInputHeight), "identity input " + i);
            }
            Assert.That(CharacterCreationPanel.IdentityRowStartY, Is.EqualTo(4f).Within(eps));
            Assert.That(CharacterCreationPanel.IdentityRowStepY, Is.EqualTo(76f).Within(eps));
            Assert.That(CharacterCreationPanel.IdentityRowStartY + 2f * CharacterCreationPanel.IdentityRowStepY
                + CharacterCreationPanel.IdentityInputOffsetY + CharacterCreationPanel.IdentityInputHeight,
                Is.LessThanOrEqualTo(CharacterCreationPanel.IdentityTipTopY + eps));
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, CharacterCreationPanel.IdentityTipTopY,
                rw, CharacterCreationPanel.IdentityTipHeight));
            Assert.That(CharacterCreationPanel.IdentityTipTopY + CharacterCreationPanel.IdentityTipHeight,
                Is.LessThanOrEqualTo(CharacterCreationPanel.StepContentMaxBottom + eps));

            // Attributes adimi (WP-8 / V40): baslik + aciklama + sayac + 3 satir.
            Assert.That(CharacterCreationPanel.AttributesTitleText, Is.Not.Empty);
            Assert.That(CharacterCreationPanel.AttributesBodyText, Is.Not.Empty);
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, CharacterCreationPanel.AttributeTitleTopY,
                rw, CharacterCreationPanel.AttributeTitleHeight));
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, CharacterCreationPanel.AttributeBodyTopY,
                rw, CharacterCreationPanel.AttributeBodyHeight));
            Assert.That(CharacterCreationPanel.AttributeTitleTopY + CharacterCreationPanel.AttributeTitleHeight,
                Is.LessThanOrEqualTo(CharacterCreationPanel.AttributeBodyTopY + eps));
            Assert.That(CharacterCreationPanel.AttributeBodyTopY + CharacterCreationPanel.AttributeBodyHeight,
                Is.LessThanOrEqualTo(CharacterCreationPanel.AttributePointsTopY + eps));
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, CharacterCreationPanel.AttributePointsTopY,
                rw, CharacterCreationPanel.AttributePointsHeight));
            Assert.That(CharacterCreationPanel.AttributePointsTopY + CharacterCreationPanel.AttributePointsHeight,
                Is.LessThanOrEqualTo(CharacterCreationPanel.AttributeRowStartY + eps));
            for (int i = 0; i < 3; i++)
            {
                float y = CharacterCreationPanel.AttributeRowStartY + i * CharacterCreationPanel.AttributeRowStepY;
                Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, y - CharacterCreationPanel.AttributeLabelLift,
                    CharacterCreationPanel.AttributeLabelWidth, CharacterCreationPanel.AttributeLabelHeight),
                    "attr label " + i);
                Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(CharacterCreationPanel.AttributeMinusX, y,
                    CharacterCreationPanel.AttributeButtonSize, CharacterCreationPanel.AttributeButtonSize), "attr minus " + i);
                Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(CharacterCreationPanel.AttributeValueX, y,
                    CharacterCreationPanel.AttributeValueWidth, CharacterCreationPanel.AttributeButtonSize), "attr value " + i);
                Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(CharacterCreationPanel.AttributePlusX, y,
                    CharacterCreationPanel.AttributeButtonSize, CharacterCreationPanel.AttributeButtonSize), "attr plus " + i);
                Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, y + CharacterCreationPanel.AttributeDescTopOffset,
                    rw, CharacterCreationPanel.AttributeDescHeight), "attr desc " + i);
                // Pips etiketin altinda 6-8 px boslukla baslar.
                Rect pip = CharacterCreationPanel.AttributePipRect(i, 0);
                float labelBottom = y + CharacterCreationPanel.AttributeLabelHeight;
                Assert.That(pip.yMin - labelBottom, Is.InRange(6f, 8f), "pip etiketten ayrilir " + i);
            }
            Assert.That(CharacterCreationPanel.AttributeLastDescBottom,
                Is.LessThanOrEqualTo(CharacterCreationPanel.StepContentMaxBottom + eps));
            Assert.That(CharacterCreationPanel.AttributeRowStartY, Is.EqualTo(82f).Within(eps));
            Assert.That(CharacterCreationPanel.AttributeRowStepY, Is.EqualTo(90f).Within(eps));

            // Confirm adimi.
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, CharacterCreationPanel.ConfirmTitleTopY,
                rw, CharacterCreationPanel.ConfirmTitleHeight));
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, CharacterCreationPanel.ConfirmSubTopY,
                rw, CharacterCreationPanel.ConfirmSubHeight));
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, CharacterCreationPanel.ConfirmSummaryCardTopY,
                rw, CharacterCreationPanel.ConfirmSummaryCardHeight));
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(
                rx + CharacterCreationPanel.ConfirmSummaryInnerPadX,
                CharacterCreationPanel.ConfirmSummaryCardTopY
                + CharacterCreationPanel.ConfirmSummaryInnerPadY,
                rw - 2f * CharacterCreationPanel.ConfirmSummaryInnerPadX,
                CharacterCreationPanel.ConfirmSummaryCardHeight
                - 2f * CharacterCreationPanel.ConfirmSummaryInnerPadY));
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, CharacterCreationPanel.ConfirmNoteTopY,
                rw, CharacterCreationPanel.ConfirmNoteHeight));
            Assert.That(CharacterCreationPanel.ConfirmLastBottom,
                Is.LessThanOrEqualTo(CharacterCreationPanel.StepContentMaxBottom + eps));

            // FIX-19: koken bolumu adim icerigiyle cakismaz ve kart siniri icindedir.
            Assert.That(CharacterCreationPanel.StepContentMaxBottom,
                Is.LessThanOrEqualTo(CharacterCreationPanel.OriginTitleTopY));
            Assert.IsTrue(CharacterCreationPanel.RightCardRectFits(rx, CharacterCreationPanel.OriginTitleTopY,
                rw, CharacterCreationPanel.OriginTitleHeight));
            for (int o = 0; o < CharacterOriginCatalog.Count; o++)
            {
                Assert.IsTrue(CharacterCreationPanel.OriginCardRectFits(o), "origin card " + o);
                Assert.That(CharacterCreationPanel.OriginCardY(o), Is.GreaterThanOrEqualTo(
                    CharacterCreationPanel.OriginTitleTopY + CharacterCreationPanel.OriginTitleHeight));
            }
            Assert.That(CharacterCreationPanel.CardContentTop + CharacterCreationPanel.OriginCardY(2)
                + CharacterCreationPanel.OriginCardHeight,
                Is.LessThanOrEqualTo(CharacterCreationPanel.CardHeight - CharacterCreationPanel.CardBottomPadding + eps));
            // FIX-19: ust-orta isim alani ve podyum isim levhasi sinirlar icinde.
            Assert.IsTrue(CharacterCreationPanel.TopNameRectFits());
            Assert.IsTrue(CharacterCreationPanel.PreviewNamePlateFits());

            // Sol APPEARANCE karti: cinsiyet, gorunum satirlari, swatch'lar.
            float lx = CharacterCreationPanel.LeftContentLeft;
            Assert.IsTrue(CharacterCreationPanel.LeftCardRectFits(lx, 0f, 180f, 28f));
            Assert.IsTrue(CharacterCreationPanel.LeftCardRectFits(lx, CharacterCreationPanel.GenderButtonY,
                CharacterCreationPanel.GenderButtonWidth, CharacterCreationPanel.GenderButtonHeight));
            Assert.IsTrue(CharacterCreationPanel.LeftCardRectFits(
                lx + CharacterCreationPanel.GenderButtonWidth + CharacterCreationPanel.GenderButtonGap,
                CharacterCreationPanel.GenderButtonY, CharacterCreationPanel.GenderButtonWidth,
                CharacterCreationPanel.GenderButtonHeight));
            Assert.That(2f * CharacterCreationPanel.GenderButtonWidth + CharacterCreationPanel.GenderButtonGap,
                Is.EqualTo(rw).Within(eps));
            Assert.IsTrue(CharacterCreationPanel.LeftCardRectFits(lx, CharacterCreationPanel.GenderHintY,
                rw, CharacterCreationPanel.GenderHintHeight));
            for (int i = 0; i < 4; i++)
            {
                float y = CharacterCreationPanel.AppearanceRowStartY + i * CharacterCreationPanel.AppearanceRowStepY;
                Assert.IsTrue(CharacterCreationPanel.LeftCardRectFits(lx, y, CharacterCreationPanel.AppearanceLabelWidth,
                    42f), "appearance label " + i);
                Assert.IsTrue(CharacterCreationPanel.LeftCardRectFits(CharacterCreationPanel.AppearancePrevX, y,
                    CharacterCreationPanel.AppearanceButtonWidth, CharacterCreationPanel.AppearanceButtonHeight), "appearance prev " + i);
                Assert.IsTrue(CharacterCreationPanel.LeftCardRectFits(CharacterCreationPanel.AppearanceNextX, y,
                    CharacterCreationPanel.AppearanceButtonWidth, CharacterCreationPanel.AppearanceButtonHeight), "appearance next " + i);
            }
            Assert.That(CharacterCreationPanel.AppearanceNextX + CharacterCreationPanel.AppearanceButtonWidth,
                Is.EqualTo(CharacterCreationPanel.LeftContentRight).Within(eps));
            for (int s = 0; s < 3; s++)
            {
                Assert.IsTrue(CharacterCreationPanel.LeftCardRectFits(CharacterCreationPanel.SkinSwatchX(s),
                    CharacterCreationPanel.SkinSwatchY, CharacterCreationPanel.SkinSwatchWidth,
                    CharacterCreationPanel.SkinSwatchHeight), "swatch " + s);
            }
            Assert.That(CharacterCreationPanel.SkinSwatchX(2) + CharacterCreationPanel.SkinSwatchWidth,
                Is.EqualTo(CharacterCreationPanel.LeftContentRight).Within(eps));
        }

        [Test]
        public void MainMenu_ContinuePassive_IsClearlyDistinctAndHintReadable()
        {
            Color passive = ContinuePassiveSurface();
            Color active = UiTheme.Cream100;
            // Pasif yuzey aktif kremden belirgin sekilde koyu/gri olmali.
            Assert.That(UiTheme.RelativeLuminance(passive),
                Is.LessThan(UiTheme.RelativeLuminance(active) * 0.62f));
            Assert.That(MainMenuController.ContinueDisabledTint.a, Is.LessThan(1f));
            Assert.That(UiTheme.ContrastRatio(MainMenuController.ContinueDisabledTextColor, passive),
                Is.GreaterThanOrEqualTo(4.5f));
            // "NO SAVE YET" kapsulu koyu zeminde okunur.
            Assert.That(UiTheme.ContrastRatio(MainMenuController.ContinueHintTextColor,
                MainMenuController.ContinueHintBackgroundColor), Is.GreaterThanOrEqualTo(7f));
            Assert.That(UiTheme.ContrastRatio(MainMenuController.ContinueHintBackgroundColor, UiTheme.Navy800),
                Is.GreaterThanOrEqualTo(7f));
            // Aktif CONTINUE altin cercevesi krem buton uzerinde gorunur.
            Assert.That(UiTheme.ContrastRatio(UiTheme.GoldBorder, UiTheme.Cream100),
                Is.GreaterThanOrEqualTo(1.8f));
        }

        [Test]
        public void SaveSlots_ButtonsUseThemeColorsWithContrastAndFitCard()
        {
            Assert.That(UiTheme.ContrastRatio(SaveSlotsPanel.LoadButtonTextColor, SaveSlotsPanel.LoadButtonColor),
                Is.GreaterThanOrEqualTo(7f));
            Assert.That(UiTheme.ContrastRatio(SaveSlotsPanel.DeleteButtonTextColor, SaveSlotsPanel.DeleteButtonColor),
                Is.GreaterThanOrEqualTo(4.5f));
            // Eski kahve/olta buton rengi (#523D1A civari) kullanilmiyor.
            Assert.That(SaveSlotsPanel.LoadButtonColor, Is.EqualTo(UiTheme.Cream100));
            Assert.That(SaveSlotsPanel.DeleteButtonColor, Is.EqualTo(UiTheme.Red600));
            // Pasif durum: yari seffaf gri tint + soluk etiket.
            Assert.That(SaveSlotsPanel.DisabledButtonTint.a, Is.LessThan(0.7f));
            Assert.That(UiTheme.RelativeLuminance(SaveSlotsPanel.DisabledButtonTint),
                Is.LessThan(UiTheme.RelativeLuminance(UiTheme.Cream100)));
            Assert.That(SaveSlotsPanel.DisabledButtonLabelColor, Is.Not.EqualTo(SaveSlotsPanel.LoadButtonTextColor));
            // Kart icerigi ve dugmeler tasmiyor.
            Assert.IsTrue(SaveSlotsPanel.CardPiecesFit());
            Assert.That(SaveSlotsPanel.CardButtonRect(false).xMax,
                Is.LessThanOrEqualTo(SaveSlotsPanel.CardButtonRect(true).xMin));
            Assert.That(SaveSlotsPanel.CardButtonRect(true).xMax,
                Is.LessThanOrEqualTo(SaveSlotsPanel.CardContentWidth - 24f + 0.01f));
            // Tarih/meta satiri >= 16 px; kart basligi (oyuncu adi) daha buyuk.
            Assert.That(SaveSlotsPanel.CardDateFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(SaveSlotsPanel.CardChipHeight, Is.GreaterThanOrEqualTo(24f));
            Assert.That(SaveSlotsPanel.CardTitleFontSize, Is.GreaterThan(SaveSlotsPanel.CardDateFontSize));
        }

        [Test]
        public void PauseSettings_ResolutionSelectionAndToggles_AreReadable()
        {
            Assert.That(UiTheme.ContrastRatio(PauseSettingsPanel.SelectedResolutionTextColor,
                PauseSettingsPanel.SelectedResolutionColor), Is.GreaterThanOrEqualTo(7f));
            Assert.That(UiTheme.ContrastRatio(PauseSettingsPanel.UnselectedResolutionTextColor,
                PauseSettingsPanel.UnselectedResolutionColor), Is.GreaterThanOrEqualTo(7f));
            Assert.That(PauseSettingsPanel.SelectedResolutionColor, Is.Not.EqualTo(PauseSettingsPanel.UnselectedResolutionColor));
            Assert.That(UiTheme.ContrastRatio(UiTheme.GoldBorder, UiTheme.Navy800), Is.GreaterThanOrEqualTo(4.5f));
        }
    }
}
