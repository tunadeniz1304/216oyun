using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// FIX-19 (VP8-20 / VP9-19): karakter yaratmada gercek isim girisi,
    /// 3 secilebilir koken (origin) karti, +1 bonus dengesi, kayit uyumu ve
    /// 1920x1080 sinir kutusu kontrolleri. Saf C#, GameObject gerektirmez.
    /// </summary>
    [TestFixture]
    public class Fix19CharacterNameOriginTests
    {
        // ------------------------------------------------------------------
        // 1. Isim girisi: temizleme, sinir, varsayilan
        // ------------------------------------------------------------------

        [Test]
        public void NameSanitizer_AllowsOnlyLettersSpacesAndHyphen_UpTo16Characters()
        {
            Assert.That(CharacterCreationPanel.SanitizeNameInput("Lucky Tony"), Is.EqualTo("Lucky Tony"));
            Assert.That(CharacterCreationPanel.SanitizeNameInput("Mary-Jane"), Is.EqualTo("Mary-Jane"));
            Assert.That(CharacterCreationPanel.SanitizeNameInput("O'Brien 3"), Is.EqualTo("OBrien "));
            Assert.That(CharacterCreationPanel.SanitizeNameInput("12345"), Is.EqualTo(""));
            Assert.That(CharacterCreationPanel.SanitizeNameInput("  --Tony  Smith  "), Is.EqualTo("Tony Smith "));
            Assert.That(CharacterCreationPanel.SanitizeNameInput("Şahin"), Is.EqualTo("ahin"));
            Assert.That(CharacterCreationPanel.SanitizeNameInput("Abcdefghijklmnopqrstuvwxyz").Length,
                Is.EqualTo(CharacterCreationPanel.MaxPlayerNameLength));
            Assert.That(CharacterCreationPanel.MaxPlayerNameLength, Is.GreaterThanOrEqualTo(16));
            Assert.That(CharacterCreationPanel.MaxPlayerNameLength, Is.LessThanOrEqualTo(18));
            Assert.That(CharacterCreationPanel.SanitizeNameInput(null), Is.EqualTo(""));
        }

        [Test]
        public void NameCommit_TrimsTrailingSpaceHyphen_AndFallsBackToTony()
        {
            Assert.That(CharacterCreationPanel.NormalizeNameForCommit("Lucky Tony "), Is.EqualTo("Lucky Tony"));
            Assert.That(CharacterCreationPanel.NormalizeNameForCommit("Tony- "), Is.EqualTo("Tony"));
            Assert.That(CharacterCreationPanel.NormalizeNameForCommit(""), Is.EqualTo("Tony"));
            Assert.That(CharacterCreationPanel.NormalizeNameForCommit("   -- "), Is.EqualTo("Tony"));
            Assert.That(CharacterCreationPanel.NormalizeNameForCommit("Mary-Jane"), Is.EqualTo("Mary-Jane"));
            Assert.That(CharacterCreationPanel.DefaultPlayerName, Is.EqualTo("Tony"));
            Assert.That(CharacterCreationPanel.NamePlaceholder, Is.EqualTo("Enter your name"));
        }

        [Test]
        public void SummaryLine_ShowsEnteredNameImmediately_AndNeverNoNameYet()
        {
            var draft = CharacterCreationDraftFromDefault();
            string fallback = CharacterCreationPanel.FormatSummaryLine(draft);
            Assert.That(fallback, Does.StartWith("Tony · "));
            Assert.That(fallback, Does.Not.Contain("No name yet"));

            draft.DisplayName = "Lucky Tony";
            string entered = CharacterCreationPanel.FormatSummaryLine(draft);
            Assert.That(entered, Does.StartWith("Lucky Tony · "));
            Assert.That(CharacterCreationPanel.FormatDisplayName(draft), Is.EqualTo("Lucky Tony"));

            draft.DisplayName = "";
            Assert.That(CharacterCreationPanel.FormatDisplayName(draft), Is.EqualTo("Tony"));
            string confirm = CharacterCreationPanel.FormatConfirmSummary(draft);
            Assert.That(confirm, Does.Contain("Name: Tony"));
            Assert.That(confirm, Does.Not.Contain("No name yet"));
        }

        [Test]
        public void ConfirmedPlayer_UsesEnteredNameAndOriginInGameState()
        {
            var session = new CharacterCreationSession();
            Assert.That(session.SelectOrigin(CharacterOriginCatalog.DockRatId), Is.True);
            session.Draft.DisplayName = CharacterCreationPanel.NormalizeNameForCommit("Lucky Tony");
            session.Draft.Nickname = "Tony";
            session.Draft.VenueName = "Harbor Lounge";
            Assert.That(session.TrySpendPoint(PlayerAttributeKind.Charisma), Is.True);
            Assert.That(session.TrySpendPoint(PlayerAttributeKind.Charisma), Is.True);

            var options = new NewGameOptions
            {
                PlayerDisplayName = session.Draft.DisplayName,
                PlayerNickname = session.Draft.Nickname,
                OriginId = session.Draft.OriginId,
                Charisma = session.Draft.Charisma,
                StreetSmarts = session.Draft.StreetSmarts,
                Cool = session.Draft.Cool
            };
            GameState state = GameStateFactory.CreateNewGame(options, new BalanceConfigData());
            Assert.That(state.Player.DisplayName, Is.EqualTo("Lucky Tony"));
            Assert.That(state.Player.OriginId, Is.EqualTo(CharacterOriginCatalog.DockRatId));

            Assert.That(session.TryConfirm(state, out CharacterValidationResult result), Is.True,
                string.Join(",", result.Errors));
            Assert.That(state.Player.DisplayName, Is.EqualTo("Lucky Tony"));
            Assert.That(state.Player.OriginId, Is.EqualTo(CharacterOriginCatalog.DockRatId));
            Assert.That(state.Player.Attributes.Charisma, Is.EqualTo(3));
            Assert.That(state.Player.Attributes.StreetSmarts, Is.EqualTo(2));
            Assert.That(state.Player.Attributes.Cool, Is.EqualTo(1));
            Assert.That(state.Player.Attributes.UnspentPoints, Is.EqualTo(0));
        }

        // ------------------------------------------------------------------
        // 2. Koken katalogu
        // ------------------------------------------------------------------

        [Test]
        public void OriginCatalog_HasThreeDistinctOriginsWithAttributeBonusesAndIcons()
        {
            Assert.That(CharacterOriginCatalog.Count, Is.EqualTo(3));
            Assert.That(CharacterOriginCatalog.All.Count, Is.EqualTo(3));
            Assert.That(CharacterOriginCatalog.DefaultOriginId, Is.EqualTo(CharacterOriginCatalog.DockRatId));
            Assert.That(CharacterOriginCatalog.Get(0).Id, Is.EqualTo(CharacterOriginCatalog.DefaultOriginId));

            var ids = new HashSet<string>();
            var attributes = new HashSet<PlayerAttributeKind>();
            var titles = new HashSet<string>();
            for (int i = 0; i < CharacterOriginCatalog.Count; i++)
            {
                CharacterOriginOption option = CharacterOriginCatalog.Get(i);
                Assert.That(option, Is.Not.Null);
                Assert.That(ids.Add(option.Id), Is.True, "duplicate origin id " + option.Id);
                Assert.That(attributes.Add(option.BonusAttribute), Is.True, "duplicate bonus attribute");
                Assert.That(titles.Add(option.Title), Is.True, "duplicate title " + option.Title);
                Assert.That(option.Title, Is.Not.Empty);
                Assert.That(option.Description, Is.Not.Empty);
                Assert.That(option.Description, Does.Not.Contain("\n"));
                Assert.That(option.IconKey, Is.Not.Empty);
                Assert.That(CharacterOriginCatalog.FormatBonusEn(option.Id), Does.StartWith("+1 "));
                Assert.That(CharacterOriginCatalog.FormatBonusEn(option.Id), Does.Contain(
                    CharacterOriginCatalog.GetAttributeDisplayName(option.BonusAttribute)));
            }
            Assert.That(attributes.Contains(PlayerAttributeKind.Charisma), Is.True);
            Assert.That(attributes.Contains(PlayerAttributeKind.StreetSmarts), Is.True);
            Assert.That(attributes.Contains(PlayerAttributeKind.Cool), Is.True);

            CharacterOriginOption dock = CharacterOriginCatalog.Find(CharacterOriginCatalog.DockRatId);
            CharacterOriginOption book = CharacterOriginCatalog.Find(CharacterOriginCatalog.ExBookkeeperId);
            CharacterOriginOption hustler = CharacterOriginCatalog.Find(CharacterOriginCatalog.StreetHustlerId);
            Assert.That(dock.Title, Is.EqualTo("Dock Rat"));
            Assert.That(dock.BonusAttribute, Is.EqualTo(PlayerAttributeKind.StreetSmarts));
            Assert.That(book.Title, Is.EqualTo("Ex-Bookkeeper"));
            Assert.That(book.BonusAttribute, Is.EqualTo(PlayerAttributeKind.Charisma));
            Assert.That(hustler.Title, Is.EqualTo("Street Hustler"));
            Assert.That(hustler.BonusAttribute, Is.EqualTo(PlayerAttributeKind.Cool));
        }

        [Test]
        public void OriginCatalog_NormalizesMissingOrUnknownIdToDefault()
        {
            Assert.That(CharacterOriginCatalog.NormalizeId(null), Is.EqualTo(CharacterOriginCatalog.DefaultOriginId));
            Assert.That(CharacterOriginCatalog.NormalizeId(""), Is.EqualTo(CharacterOriginCatalog.DefaultOriginId));
            Assert.That(CharacterOriginCatalog.NormalizeId("bogus"), Is.EqualTo(CharacterOriginCatalog.DefaultOriginId));
            Assert.That(CharacterOriginCatalog.NormalizeId(CharacterOriginCatalog.StreetHustlerId),
                Is.EqualTo(CharacterOriginCatalog.StreetHustlerId));
            Assert.That(CharacterOriginCatalog.Find("bogus"), Is.Null);
            Assert.That(CharacterOriginCatalog.Get(-1), Is.Null);
            Assert.That(CharacterOriginCatalog.Get(3), Is.Null);
        }

        // ------------------------------------------------------------------
        // 3. Koken bonusu, puan dengesi, gecis ve iade
        // ------------------------------------------------------------------

        [Test]
        public void OriginDefault_AddsPlusOne_WithoutChangingUnspentPointsOrBreakingValidation()
        {
            var session = new CharacterCreationSession();
            Assert.That(session.SelectOrigin(CharacterOriginCatalog.DefaultOriginId), Is.True);

            Assert.That(session.Draft.OriginId, Is.EqualTo(CharacterOriginCatalog.DockRatId));
            Assert.That(session.Draft.StreetSmarts, Is.EqualTo(2)); // 1 + koken bonusu
            Assert.That(session.Draft.Charisma, Is.EqualTo(1));
            Assert.That(session.Draft.Cool, Is.EqualTo(1));
            Assert.That(session.Draft.UnspentPoints, Is.EqualTo(2));
            Assert.That(session.OriginBonusPoints, Is.EqualTo(1));
            Assert.That(session.TotalGrantedPoints, Is.EqualTo(3));

            Assert.That(session.TrySpendPoint(PlayerAttributeKind.Charisma), Is.True);
            Assert.That(session.TrySpendPoint(PlayerAttributeKind.Charisma), Is.True);
            Assert.That(session.Draft.UnspentPoints, Is.EqualTo(0));
            Assert.That(session.Draft.Charisma, Is.EqualTo(3));
            Assert.That(session.ValidateStep(CharacterCreationStep.Attributes).IsValid, Is.True,
                string.Join(",", session.ValidateStep(CharacterCreationStep.Attributes).Errors));
        }

        [Test]
        public void OriginBonus_CannotBeRefunded_ButSpentPointsCan()
        {
            var session = new CharacterCreationSession();
            session.SelectOrigin(CharacterOriginCatalog.DockRatId);
            // StreetSmarts 2 tamamen koken bonusu: - ile geri alinamaz.
            Assert.That(session.TryRefundPoint(PlayerAttributeKind.StreetSmarts), Is.False);
            Assert.That(session.Draft.StreetSmarts, Is.EqualTo(2));
            Assert.That(session.Draft.UnspentPoints, Is.EqualTo(2));

            // Charisma'ya harcanan puan geri alinabilir.
            Assert.That(session.TrySpendPoint(PlayerAttributeKind.Charisma), Is.True);
            Assert.That(session.Draft.Charisma, Is.EqualTo(2));
            Assert.That(session.Draft.UnspentPoints, Is.EqualTo(1));
            Assert.That(session.TryRefundPoint(PlayerAttributeKind.Charisma), Is.True);
            Assert.That(session.Draft.Charisma, Is.EqualTo(1));
            Assert.That(session.Draft.UnspentPoints, Is.EqualTo(2));
            Assert.That(session.TryRefundPoint(PlayerAttributeKind.Charisma), Is.False);
        }

        [Test]
        public void SwitchingOrigin_MovesBonus_KeepsSpentPointsAndValidationConsistent()
        {
            var session = new CharacterCreationSession();
            session.SelectOrigin(CharacterOriginCatalog.DockRatId); // StreetSmarts 2
            session.TrySpendPoint(PlayerAttributeKind.Charisma);
            session.TrySpendPoint(PlayerAttributeKind.Charisma); // Charisma 3, StreetSmarts 2, Cool 1

            Assert.That(session.SelectOrigin(CharacterOriginCatalog.StreetHustlerId), Is.True);
            Assert.That(session.Draft.OriginId, Is.EqualTo(CharacterOriginCatalog.StreetHustlerId));
            Assert.That(session.Draft.Charisma, Is.EqualTo(3));
            Assert.That(session.Draft.StreetSmarts, Is.EqualTo(1));
            Assert.That(session.Draft.Cool, Is.EqualTo(2));
            Assert.That(session.Draft.UnspentPoints, Is.EqualTo(0));
            Assert.That(session.ValidateStep(CharacterCreationStep.Attributes).IsValid, Is.True);
            Assert.That(session.TryRefundPoint(PlayerAttributeKind.Cool), Is.False);
            Assert.That(session.TryRefundPoint(PlayerAttributeKind.StreetSmarts), Is.False);
            Assert.That(session.TryRefundPoint(PlayerAttributeKind.Charisma), Is.True);
            Assert.That(session.Draft.Charisma, Is.EqualTo(2));
            Assert.That(session.Draft.UnspentPoints, Is.EqualTo(1));

            Assert.That(session.SelectOrigin(CharacterOriginCatalog.ExBookkeeperId), Is.True);
            Assert.That(session.Draft.OriginId, Is.EqualTo(CharacterOriginCatalog.ExBookkeeperId));
            Assert.That(session.Draft.Cool, Is.EqualTo(1));
            Assert.That(session.Draft.Charisma, Is.EqualTo(3));
            Assert.That(session.Draft.StreetSmarts, Is.EqualTo(1));
            Assert.That(session.Draft.UnspentPoints, Is.EqualTo(1));
            session.TrySpendPoint(PlayerAttributeKind.Charisma);
            Assert.That(session.ValidateStep(CharacterCreationStep.Attributes).IsValid, Is.True,
                string.Join(",", session.ValidateStep(CharacterCreationStep.Attributes).Errors));

            Assert.That(session.SelectOrigin("bogus"), Is.False);
            Assert.That(session.Draft.OriginId, Is.EqualTo(CharacterOriginCatalog.ExBookkeeperId));
        }

        [Test]
        public void Randomize_PreservesOriginBonus_SeparateFromSpendablePoints()
        {
            var draft = CharacterCreationDraftFromDefault();
            draft.OriginId = CharacterOriginCatalog.DockRatId;
            draft.StreetSmarts = 2;
            draft.UnspentPoints = 2;
            draft.Charisma = 1;
            draft.Cool = 1;

            CharacterRandomizer.RandomizeDraft(draft, new SystemRandomSource(21), 2);

            Assert.That(draft.OriginId, Is.EqualTo(CharacterOriginCatalog.DockRatId));
            Assert.That(draft.StreetSmarts, Is.GreaterThanOrEqualTo(2));
            Assert.That(draft.UnspentPoints, Is.EqualTo(0));
            Assert.That(draft.SpentAttributePoints, Is.EqualTo(3)); // 2 dagitim + 1 koken
            Assert.That(CharacterValidator.ValidateAttributes(draft.Charisma, draft.StreetSmarts,
                draft.Cool, draft.UnspentPoints, 3, true).IsValid, Is.True);
        }

        // ------------------------------------------------------------------
        // 4. Kayit uyumu
        // ------------------------------------------------------------------

        [Test]
        public void LegacySaveWithoutOriginId_NormalizesToDefaultOrigin_AndStaysValid()
        {
            GameState state = GameStateFactory.CreateNewGame();
            state.Player.OriginId = null; // eski JSON'daki eksik alan
            state.Player.DisplayName = "Old Timer";
            state.Player.Attributes.Charisma = 2;
            state.Player.Attributes.Cool = 2;
            state.Player.Attributes.UnspentPoints = 0;

            GameStateValidator.Normalize(state);

            Assert.That(state.Player.OriginId, Is.EqualTo(CharacterOriginCatalog.DefaultOriginId));
            Assert.That(state.Player.DisplayName, Is.EqualTo("Old Timer"));
            Assert.That(state.Player.Attributes.Charisma, Is.EqualTo(2));
            Assert.That(state.Player.Attributes.Cool, Is.EqualTo(2));
            Assert.That(GameStateValidator.Validate(state).IsValid, Is.True);

            state.Player.OriginId = "";
            GameStateValidator.Normalize(state);
            Assert.That(state.Player.OriginId, Is.EqualTo(CharacterOriginCatalog.DefaultOriginId));

            state.Player.OriginId = "legacy_unknown_origin";
            GameStateValidator.Normalize(state);
            Assert.That(state.Player.OriginId, Is.EqualTo(CharacterOriginCatalog.DefaultOriginId));
        }

        [Test]
        public void NewGameOptions_StoresSelectedOrigin_AndDefaultsWhenMissing()
        {
            GameState withOrigin = GameStateFactory.CreateNewGame(new NewGameOptions
            {
                PlayerDisplayName = "Lucky Tony",
                OriginId = CharacterOriginCatalog.StreetHustlerId
            }, new BalanceConfigData());
            Assert.That(withOrigin.Player.OriginId, Is.EqualTo(CharacterOriginCatalog.StreetHustlerId));
            Assert.That(withOrigin.Player.DisplayName, Is.EqualTo("Lucky Tony"));

            GameState legacy = GameStateFactory.CreateNewGame(new NewGameOptions(), new BalanceConfigData());
            Assert.That(legacy.Player.OriginId, Is.EqualTo(CharacterOriginCatalog.DefaultOriginId));
        }

        [Test]
        public void DraftApplyToPlayer_WritesOriginId()
        {
            var draft = CharacterCreationDraftFromDefault();
            draft.OriginId = CharacterOriginCatalog.ExBookkeeperId;
            draft.DisplayName = "Lucky Tony";
            var player = new PlayerState();
            draft.ApplyToPlayer(player);
            Assert.That(player.OriginId, Is.EqualTo(CharacterOriginCatalog.ExBookkeeperId));
            Assert.That(player.DisplayName, Is.EqualTo("Lucky Tony"));

            draft.OriginId = "";
            draft.ApplyToPlayer(player);
            Assert.That(player.OriginId, Is.EqualTo(CharacterOriginCatalog.DefaultOriginId));
        }

        // ------------------------------------------------------------------
        // 5. Duzen, sinir kutusu, tipografi ve kontrast
        // ------------------------------------------------------------------

        [Test]
        public void Layout_TopNameAndOriginCards_Fit1920x1080WithoutBreakingColumns()
        {
            Assert.That(CharacterCreationPanel.TopNameRectFits(), Is.True);
            Assert.That(CharacterCreationPanel.TopNameX, Is.GreaterThanOrEqualTo(
                CharacterCreationPanel.PreviewX - 40f));
            Assert.That(CharacterCreationPanel.TopNameX + CharacterCreationPanel.TopNameWidth,
                Is.LessThanOrEqualTo(CharacterCreationPanel.PreviewX + CharacterCreationPanel.PreviewWidth + 40f));
            Assert.That(CharacterCreationPanel.TopNameY, Is.GreaterThanOrEqualTo(0f));
            Assert.That(CharacterCreationPanel.TopNameY + CharacterCreationPanel.TopNameHeight,
                Is.LessThanOrEqualTo(CharacterCreationPanel.CardTop));
            Assert.That(CharacterCreationPanel.PreviewNamePlateFits(), Is.True);

            // Uc sutun ayni ust hizada; kokon kartlari sag kart icinde ve ust uste binmez.
            Assert.That(CharacterCreationPanel.CardTop, Is.EqualTo(184f).Within(0.01f));
            Assert.That(CharacterCreationPanel.CardHeight, Is.EqualTo(716f).Within(0.01f));
            for (int o = 0; o < CharacterOriginCatalog.Count; o++)
            {
                Assert.That(CharacterCreationPanel.OriginCardRectFits(o), Is.True, "origin fits " + o);
                if (o > 0)
                {
                    Assert.That(CharacterCreationPanel.OriginCardY(o), Is.GreaterThan(
                        CharacterCreationPanel.OriginCardY(o - 1) + CharacterCreationPanel.OriginCardHeight));
                }
            }
            Assert.That(CharacterCreationPanel.OriginTitleTopY + CharacterCreationPanel.OriginTitleHeight,
                Is.LessThanOrEqualTo(CharacterCreationPanel.OriginCardY(0)));
        }

        [Test]
        public void Typography_AllCreationTextIsAtLeast16px()
        {
            Assert.That(CharacterCreationPanel.TopNameFontSize, Is.GreaterThanOrEqualTo(18f));
            Assert.That(CharacterCreationPanel.TopNamePrefixFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(CharacterCreationPanel.TopNamePlaceholderFontSize, Is.GreaterThanOrEqualTo(18f));
            Assert.That(CharacterCreationPanel.PreviewNameFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(CharacterCreationPanel.OriginTitleFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(CharacterCreationPanel.OriginCardTitleFontSize, Is.GreaterThanOrEqualTo(18f));
            Assert.That(CharacterCreationPanel.OriginCardDescFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(CharacterCreationPanel.OriginCardBonusFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(CharacterCreationPanel.ConfirmSummaryFontSize, Is.GreaterThanOrEqualTo(16f));
        }

        [Test]
        public void Contrast_NameAndOriginColorsMeetFourPointFiveOnTheirSurfaces()
        {
            Color cream = UiTheme.Cream100;
            Color white = Color.white;
            Assert.That(UiTheme.ContrastRatio(UiTheme.Ink900, cream), Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(UiTheme.ContrastRatio(UiTheme.Ink600, cream), Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(UiTheme.ContrastRatio(CharacterCreationPanel.NamePlaceholderColor, cream),
                Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(UiTheme.ContrastRatio(UiTheme.Hex("2D3E50"), cream), Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(UiTheme.ContrastRatio(CharacterCreationPanel.OriginBonusColor, cream),
                Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(UiTheme.ContrastRatio(CharacterCreationPanel.OriginBonusColor,
                CharacterCreationPanel.OriginUnselectedSurfaceColor), Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(UiTheme.ContrastRatio(UiTheme.Ink900, white), Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(UiTheme.ContrastRatio(CharacterCreationPanel.OriginCheckmarkColor,
                CharacterCreationPanel.OriginCheckBadgeColor), Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(UiTheme.ContrastRatio(UiTheme.Light100, UiTheme.Navy900), Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(UiTheme.ContrastRatio(UiTheme.InkGold, cream), Is.GreaterThanOrEqualTo(4.5f));
        }

        // ------------------------------------------------------------------
        // 6. WP-8 (V39/V40): kimlik binding'i ve nitelik dugmesi durumlari
        // ------------------------------------------------------------------

        [Test]
        public void IdentityPlate_MatchesSummaryFromSameDraft_AfterRandomize()
        {
            var draft = CharacterCreationDraftFromDefault();
            draft.DisplayName = "Lucky Tony";
            draft.Nickname = "";
            draft.VenueName = "";
            CharacterRandomizer.FillMissingNames(draft, new SystemRandomSource(7));

            string plateName = CharacterCreationPanel.FormatIdentityPlateName(draft);
            string plateVenue = CharacterCreationPanel.FormatIdentityPlateVenue(draft);
            string summary = CharacterCreationPanel.FormatSummaryLine(draft);
            Assert.That(draft.Nickname, Is.Not.Empty);
            Assert.That(draft.VenueName, Is.Not.Empty);
            string expectedNick = CharacterCreationPanel.SanitizeVisibleName(
                draft.Nickname, CharacterCreationPanel.DefaultPlayerName, false);
            string expectedVenue = CharacterCreationPanel.SanitizeVisibleName(draft.VenueName, "Back Room", true);
            Assert.That(plateName, Is.EqualTo(expectedNick == "Tony" ? "Lucky Tony" : "Lucky Tony \"" + expectedNick + "\""));
            Assert.That(plateVenue, Is.EqualTo(expectedVenue));
            Assert.That(summary, Does.StartWith(plateName + " · "));
            Assert.That(summary, Does.Contain("Venue: " + plateVenue));

            // Ornek vakalar: Fingers / Tin Roof Casino celiskisiz.
            draft.DisplayName = "Lucky Tony";
            draft.Nickname = "Fingers";
            draft.VenueName = "Tin Roof Casino";
            Assert.That(CharacterCreationPanel.FormatIdentityPlateName(draft),
                Is.EqualTo("Lucky Tony \"Fingers\""));
            Assert.That(CharacterCreationPanel.FormatIdentityPlateVenue(draft),
                Is.EqualTo("Tin Roof Casino"));
            StringAssert.StartsWith("Lucky Tony \"Fingers\" · ", CharacterCreationPanel.FormatSummaryLine(draft));
            StringAssert.Contains("Venue: Tin Roof Casino", CharacterCreationPanel.FormatSummaryLine(draft));

            // QA/test adlari levhada da temizlenir; bos mekan bos kalir.
            draft.DisplayName = "Smoke Tester";
            draft.Nickname = "Smoke";
            draft.VenueName = "Smoke Club";
            Assert.That(CharacterCreationPanel.FormatIdentityPlateName(draft),
                Is.EqualTo("Lucky Tony"), "takma ad adin icinde tekrar etmez (R4-04)");
            Assert.That(CharacterCreationPanel.FormatIdentityPlateVenue(draft), Is.EqualTo("Back Room"));
            draft.Nickname = "";
            draft.VenueName = "";
            Assert.That(CharacterCreationPanel.FormatIdentityPlateName(draft), Is.EqualTo("Lucky Tony"));
            Assert.That(CharacterCreationPanel.FormatIdentityPlateVenue(draft), Is.EqualTo(""));
            Assert.That(CharacterCreationPanel.FormatSummaryLine(draft), Does.Not.Contain("Venue:"));
        }

        [Test]
        public void AttributeButtons_DisabledAtBaseCapAndWhenNoPointsLeft()
        {
            var draft = CharacterCreationDraftFromDefault();
            draft.OriginId = CharacterOriginCatalog.DockRatId;
            draft.Charisma = 1;
            draft.StreetSmarts = 2; // koken bonusu
            draft.Cool = 1;
            draft.UnspentPoints = 2;

            // Taban: iki eksi de pasif; + acik (puan var, tavanin alti).
            Assert.That(CharacterCreationPanel.CanRefundPoint(draft, PlayerAttributeKind.Charisma), Is.False);
            Assert.That(CharacterCreationPanel.CanRefundPoint(draft, PlayerAttributeKind.StreetSmarts), Is.False,
                "koken bonusu geri alinamaz");
            Assert.That(CharacterCreationPanel.CanRefundPoint(draft, PlayerAttributeKind.Cool), Is.False);
            Assert.That(CharacterCreationPanel.CanSpendPoint(draft, PlayerAttributeKind.Charisma), Is.True);
            Assert.That(CharacterCreationPanel.CanSpendPoint(draft, PlayerAttributeKind.StreetSmarts), Is.True);
            Assert.That(CharacterCreationPanel.FormatUnspentCounter(draft), Is.EqualTo("UNSPENT POINTS: 2"));

            // Iki puan harcaninca sayac 0 ve tum + pasif; harcanan - acik.
            draft.Charisma = 3;
            draft.UnspentPoints = 0;
            Assert.That(CharacterCreationPanel.FormatUnspentCounter(draft), Is.EqualTo("UNSPENT POINTS: 0"));
            foreach (PlayerAttributeKind kind in new[]
            {
                PlayerAttributeKind.Charisma, PlayerAttributeKind.StreetSmarts, PlayerAttributeKind.Cool
            })
            {
                Assert.That(CharacterCreationPanel.CanSpendPoint(draft, kind), Is.False, "+ pasif: " + kind);
            }
            Assert.That(CharacterCreationPanel.CanRefundPoint(draft, PlayerAttributeKind.Charisma), Is.True);
            Assert.That(CharacterCreationPanel.CanRefundPoint(draft, PlayerAttributeKind.StreetSmarts), Is.False);
            Assert.That(CharacterCreationPanel.CanRefundPoint(draft, PlayerAttributeKind.Cool), Is.False);

            // Tavanda (5) puan olsa bile + pasif.
            draft.UnspentPoints = 1;
            draft.Charisma = CharacterValidator.MaxAttributeValue;
            Assert.That(CharacterCreationPanel.CanSpendPoint(draft, PlayerAttributeKind.Charisma), Is.False);
            Assert.That(CharacterCreationPanel.CanSpendPoint(draft, PlayerAttributeKind.Cool), Is.True);
            Assert.That(CharacterCreationPanel.CanRefundPoint(draft, PlayerAttributeKind.Charisma), Is.True);

            // Pasif gorunum aktiften ayrisir ve sayac sutunu kart icindedir.
            Assert.That(CharacterCreationPanel.AttributeButtonDisabledAlpha, Is.LessThan(0.5f));
            Assert.That(CharacterCreationPanel.AttributeButtonDisabledTextColor.a,
                Is.LessThan(CharacterCreationPanel.AttributeButtonTextColor.a));
            Assert.That(CharacterCreationPanel.RightCardRectFits(
                CharacterCreationPanel.RightContentLeft, CharacterCreationPanel.AttributePointsTopY,
                CharacterCreationPanel.ContentWidth, CharacterCreationPanel.AttributePointsHeight), Is.True);
        }

        private static CharacterCreationDraft CharacterCreationDraftFromDefault()
        {
            return CharacterOptionCatalog.CreateDefaultDraft();
        }
    }
}
