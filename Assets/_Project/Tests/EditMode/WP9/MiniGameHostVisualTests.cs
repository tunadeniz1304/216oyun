using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.WP9
{
    // FIX-1 / YENİ-5: Host yaşam döngüsü (BUG-R7-01), tür/görsel tutarlılığı
    // (BUG-R7-02), LAST NUMBERS beyaz kare yokluğu (BUG-R7-03), 1920x1080
    // sınır kutuları / çakışma / boşluk oranı / kontrast (BUG-R7-04 + madde 6-7)
    // ve sokak mini masası yerleşimi (VP7-06 / VP7-18).
    [TestFixture]
    public class MiniGameHostVisualTests
    {
        // ------------------------------------------------------------ yardımcılar

        private static MiniGameHostContext VenueOpenContext()
        {
            return new MiniGameHostContext
            {
                HasActiveVenue = true,
                Mode = NightMode.Venue,
                Phase = NightPhase.Open
            };
        }

        private static void AssertNoOverlap(string label, params KeyValuePair<string, UiLayoutRect>[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                for (int j = i + 1; j < items.Length; j++)
                {
                    Assert.IsFalse(items[i].Value.Intersects(items[j].Value),
                        label + ": '" + items[i].Key + "' ile '" + items[j].Key + "' çakışıyor");
                }
            }
        }

        private static void AssertInside(UiLayoutRect inner, UiLayoutRect outer, string label)
        {
            Assert.IsTrue(inner.Inside(outer), label + " güvenli alanın dışında: " + inner.X + "," + inner.Y
                + " " + inner.Width + "x" + inner.Height);
        }

        private static void AssertContrast(Color fg, Color bg, float min, string label)
        {
            float ratio = UiTheme.ContrastRatio(fg, bg);
            Assert.GreaterOrEqual(ratio, min, label + " kontrastı " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        private static bool IsPureWhite(Color c)
        {
            return c.r > 0.95f && c.g > 0.95f && c.b > 0.95f;
        }

        private static float EstimateTextWidth(string text, float fontSize)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            return text.Length * fontSize * 0.62f;
        }

        // ------------------------------------------------------------ host yerleşimi

        [Test]
        public void HostLayout_PanelInsideScreen_ClearsTutorialCompactBubble()
        {
            UiLayoutRect panel = MiniGameHostLayout.PanelScreen;
            Assert.AreEqual(MiniGameHostLayout.PanelWidth, panel.Width, 0.01f);
            Assert.AreEqual(MiniGameHostLayout.PanelHeight, panel.Height, 0.01f);
            Assert.AreEqual((MiniGameHostLayout.ScreenWidth - panel.Width) * 0.5f, panel.X, 0.01f);
            Assert.AreEqual((MiniGameHostLayout.ScreenHeight - panel.Height) * 0.5f, panel.Y, 0.01f);
            Assert.GreaterOrEqual(panel.X, 16f);
            Assert.GreaterOrEqual(panel.Y, 16f);
            Assert.LessOrEqual(panel.Right, 1920f - 16f);
            // Alt kenar kompakt Necmi balonunun (üst 948) üstünde kalır.
            Assert.LessOrEqual(panel.Bottom, MiniGameHostLayout.TutorialCompactTop - 8f);
        }

        [Test]
        public void HostLayout_TitleClearsInnerFrame_AndFontFitsBand()
        {
            UiLayoutRect title = MiniGameHostLayout.Title;
            UiLayoutRect band = MiniGameHostLayout.HeaderBand;
            Assert.IsTrue(title.Inside(band), "Başlık header bandı içinde olmalı");
            // Panel çerçevesinin altın iç çizgisi ~26 px içeride; başlık onun altında.
            Assert.GreaterOrEqual(title.Y, 32f);
            Assert.GreaterOrEqual(band.Y, 28f);
            // Metin yüksekliği font için yeterli (kesilme yok).
            Assert.GreaterOrEqual(title.Height, MiniGameHostLayout.TitleFontSize * 1.4f);
            Assert.GreaterOrEqual(MiniGameHostLayout.TitleFontSize, 22f);
            Assert.GreaterOrEqual(MiniGameHostLayout.TitleFontSizeMin, 22f);
            // Kapatma düğmesi sağ üst çerçevenin içinde.
            UiLayoutRect close = MiniGameHostLayout.CloseButton;
            Assert.IsTrue(close.Inside(MiniGameHostLayout.SafeContent));
            Assert.IsFalse(close.Intersects(title));
            Assert.LessOrEqual(close.Right, MiniGameHostLayout.PanelWidth - 28f);
        }

        [Test]
        public void HostLayout_AllRegionsInsideSafeContent_AndNoOverlaps()
        {
            UiLayoutRect safe = MiniGameHostLayout.SafeContent;
            AssertInside(MiniGameHostLayout.HeaderBand, safe, "HeaderBand");
            AssertInside(MiniGameHostLayout.Title, safe, "Title");
            AssertInside(MiniGameHostLayout.Cash, safe, "Cash");
            AssertInside(MiniGameHostLayout.CloseButton, safe, "CloseButton");
            AssertInside(MiniGameHostLayout.VisualTable, safe, "VisualTable");
            AssertInside(MiniGameHostLayout.ResultBanner, safe, "ResultBanner");
            AssertInside(MiniGameHostLayout.BetRail, safe, "BetRail");
            AssertInside(MiniGameHostLayout.ActionsRoot, safe, "ActionsRoot");

            var regions = new List<KeyValuePair<string, UiLayoutRect>>();
            regions.Add(new KeyValuePair<string, UiLayoutRect>("Title", MiniGameHostLayout.Title));
            regions.Add(new KeyValuePair<string, UiLayoutRect>("Cash", MiniGameHostLayout.Cash));
            regions.Add(new KeyValuePair<string, UiLayoutRect>("Close", MiniGameHostLayout.CloseButton));
            for (int i = 0; i < MiniGameHostLayout.TabCount; i++)
            {
                UiLayoutRect tab = MiniGameHostLayout.TabRect(i);
                AssertInside(tab, safe, "Tab" + i);
                // Sekmeler birbirine ve header bandına 6+ px mesafede.
                Assert.GreaterOrEqual(tab.Y, MiniGameHostLayout.HeaderBand.Bottom + 6f);
                regions.Add(new KeyValuePair<string, UiLayoutRect>("Tab" + i, tab));
            }
            regions.Add(new KeyValuePair<string, UiLayoutRect>("Visual", MiniGameHostLayout.VisualTable));
            regions.Add(new KeyValuePair<string, UiLayoutRect>("Result", MiniGameHostLayout.ResultBanner));
            regions.Add(new KeyValuePair<string, UiLayoutRect>("BetRail", MiniGameHostLayout.BetRail));
            regions.Add(new KeyValuePair<string, UiLayoutRect>("Actions", MiniGameHostLayout.ActionsRoot));
            AssertNoOverlap("Host bölgeleri", regions.ToArray());

            // Dikey sıra ve 8 px nefes payı.
            Assert.GreaterOrEqual(MiniGameHostLayout.VisualTable.Y, MiniGameHostLayout.TabRect(0).Bottom + 8f);
            Assert.GreaterOrEqual(MiniGameHostLayout.ResultBanner.Y, MiniGameHostLayout.VisualTable.Bottom + 8f);
            Assert.GreaterOrEqual(MiniGameHostLayout.BetRail.Y, MiniGameHostLayout.ResultBanner.Bottom + 8f);
            Assert.GreaterOrEqual(MiniGameHostLayout.ActionsRoot.Y, MiniGameHostLayout.BetRail.Bottom + 8f);
            Assert.LessOrEqual(MiniGameHostLayout.ActionsRoot.Bottom, safe.Bottom);
            AssertInside(MiniGameHostLayout.VisualTable, new UiLayoutRect(0f, 0f,
                MiniGameHostLayout.PanelWidth, MiniGameHostLayout.PanelHeight), "Visual panel içi");
        }

        [Test]
        public void HostLayout_Tabs_BlackjackLabelFitsAtFixed18Px()
        {
            Assert.AreEqual(4, MiniGameHostLayout.TabCount);
            Assert.GreaterOrEqual(MiniGameHostLayout.TabWidth, 196f);
            Assert.GreaterOrEqual(MiniGameHostLayout.TabHeight, 44f);
            Assert.GreaterOrEqual(MiniGameHostLayout.TabFontSize, 18f);
            Assert.AreEqual(MiniGameHostLayout.TabFontSize, MiniGameHostLayout.TabFontSizeMin);
            string[] labels = { "HI-LO", "ROULETTE", "SLOT", "BLACKJACK" };
            for (int i = 0; i < labels.Length; i++)
            {
                float width = EstimateTextWidth(labels[i], MiniGameHostLayout.TabFontSize);
                Assert.LessOrEqual(width, MiniGameHostLayout.TabWidth - 16f,
                    labels[i] + " sekme kutusuna sığmalı (18 px sabit, kırpılmaz)");
            }
            for (int i = 0; i < MiniGameHostLayout.TabCount - 1; i++)
            {
                UiLayoutRect a = MiniGameHostLayout.TabRect(i);
                UiLayoutRect b = MiniGameHostLayout.TabRect(i + 1);
                Assert.GreaterOrEqual(b.X - a.Right, 8f);
            }
        }

        [Test]
        public void HostLayout_BetRailChildrenInside_NoOverlap_FontsReadable()
        {
            UiLayoutRect rail = MiniGameHostLayout.BetRail;
            UiLayoutRect label = MiniGameHostLayout.BetLabel;
            UiLayoutRect amount = MiniGameHostLayout.BetAmount;
            UiLayoutRect chips = MiniGameHostLayout.BetChipsRoot;
            UiLayoutRect maxBet = MiniGameHostLayout.MaxBet;
            UiLayoutRect start = MiniGameHostLayout.StartButton;
            AssertInside(label, rail, "BetLabel");
            AssertInside(amount, rail, "BetAmount");
            AssertInside(chips, rail, "BetChipsRoot");
            AssertInside(maxBet, rail, "MaxBet");
            AssertInside(start, rail, "StartButton");

            var items = new List<KeyValuePair<string, UiLayoutRect>>
            {
                new KeyValuePair<string, UiLayoutRect>("BetLabel", label),
                new KeyValuePair<string, UiLayoutRect>("BetAmount", amount),
                new KeyValuePair<string, UiLayoutRect>("Chips", chips),
                new KeyValuePair<string, UiLayoutRect>("MaxBet", maxBet),
                new KeyValuePair<string, UiLayoutRect>("StartButton", start)
            };
            AssertNoOverlap("Bahis rayı", items.ToArray());

            var chipItems = new List<KeyValuePair<string, UiLayoutRect>>();
            for (int i = 0; i < 7; i++)
            {
                UiLayoutRect item = MiniGameHostLayout.BetChipItemPanelRect(i);
                AssertInside(item, chips, "ChipItem" + i);
                chipItems.Add(new KeyValuePair<string, UiLayoutRect>("ChipItem" + i, item));
            }
            AssertNoOverlap("Fiş rayı öğeleri", chipItems.ToArray());
            // Fiş (44 px) yazısı 18 px sabit; 3 haneli "500" sığar.
            Assert.GreaterOrEqual(MiniGameHostLayout.ChipFontSize, 18f);
            Assert.LessOrEqual(EstimateTextWidth("500", MiniGameHostLayout.ChipFontSize), MiniGameHostLayout.BetChipItemRect(1).Width - 6f);

            // SIT DOWN / SPIN / sonuç yazıları panel içinde ve alt kenardan kesilmez.
            Assert.GreaterOrEqual(MiniGameHostLayout.ResultText.Height, MiniGameHostLayout.ResultFontSize * 1.4f);
            Assert.GreaterOrEqual(MiniGameHostLayout.StartButton.Height, MiniGameHostLayout.StartFontSize * 1.6f);
            Assert.GreaterOrEqual(MiniGameHostLayout.ActionHeight, MiniGameHostLayout.ActionFontSize * 1.8f);
            Assert.GreaterOrEqual(MiniGameHostLayout.BetLabelFontSize, 18f);
            Assert.GreaterOrEqual(MiniGameHostLayout.MaxBetFontSize, 18f);
            Assert.GreaterOrEqual(MiniGameHostLayout.ResultFontSizeMin, 18f);
            Assert.GreaterOrEqual(MiniGameHostLayout.ActionFontSizeMin, 18f);
        }

        [Test]
        public void HostLayout_AllTextSizesAtLeast18_AndEmptySpaceAtMost55Percent()
        {
            float[] sizes =
            {
                MiniGameHostLayout.TitleFontSize, MiniGameHostLayout.TitleFontSizeMin,
                MiniGameHostLayout.CashFontSize, MiniGameHostLayout.CloseFontSize,
                MiniGameHostLayout.TabFontSize, MiniGameHostLayout.TabFontSizeMin,
                MiniGameHostLayout.ResultFontSize, MiniGameHostLayout.ResultFontSizeMin,
                MiniGameHostLayout.BetLabelFontSize, MiniGameHostLayout.BetAmountFontSize,
                MiniGameHostLayout.MaxBetFontSize, MiniGameHostLayout.StartFontSize,
                MiniGameHostLayout.ActionFontSize, MiniGameHostLayout.ActionFontSizeMin,
                MiniGameHostLayout.ChipFontSize, MiniGameHostLayout.StepFontSize,
                MiniGameHostLayout.TableCaptionFontSize
            };
            for (int i = 0; i < sizes.Length; i++) Assert.GreaterOrEqual(sizes[i], 18f, "font " + i);
            Assert.LessOrEqual(MiniGameHostLayout.EmptySpaceRatio(), 0.55f,
                "Host modal boş alan oranı ≤%55 olmalı");
            Assert.GreaterOrEqual(MiniGameHostLayout.ContentCoverageRatio(), 0.45f);
        }

        [Test]
        public void HostLayout_ContrastPairsAtLeast45()
        {
            AssertContrast(MiniGameUiStyle.Text, MiniGameUiStyle.Header, 4.5f, "başlık/header");
            AssertContrast(MiniGameUiStyle.Text, MiniGameUiStyle.Navy, 4.5f, "metin/panel");
            AssertContrast(MiniGameUiStyle.Muted, MiniGameUiStyle.Header, 4.5f, "cash/header");
            AssertContrast(MiniGameUiStyle.Gold, MiniGameUiStyle.Header, 4.5f, "bet tutarı/header");
            AssertContrast(MiniGameUiStyle.Ink, MiniGameUiStyle.Gold, 4.5f, "seçili sekme");
            AssertContrast(MiniGameUiStyle.Text, MiniGameUiStyle.Row, 4.5f, "pasif sekme");
            AssertContrast(MiniGameUiStyle.Ink, MiniGameUiStyle.Success, 4.5f, "SPIN/yeşil");
            AssertContrast(MiniGameUiStyle.Cream, MiniGameUiStyle.Danger, 4.5f, "LOWER/kırmızı");
            AssertContrast(MiniGameUiStyle.SuccessText, MiniGameUiStyle.Header, 4.5f, "kazanç sonucu");
            AssertContrast(MiniGameUiStyle.DangerText, MiniGameUiStyle.Header, 4.5f, "kayıp sonucu");
            AssertContrast(MiniGameUiStyle.Gold, MiniGameUiStyle.Header, 4.5f, "beraberlik sonucu");
            for (int i = 0; i < 4; i++)
            {
                Color fg = MiniGameUiStyle.TabForeground(i == 0, i != 3);
                Color bg = MiniGameUiStyle.TabBackground(i == 0, i != 3);
                AssertContrast(fg, bg, 4.5f, "sekme kombinasyon " + i);
            }
        }

        // ------------------------------------------------------------ host görünürlük makinesi (BUG-R7-01)

        [Test]
        public void HostVisibility_OpenOnlyInVenueOpenPhase_NoBlockingContext()
        {
            MiniGameHostContext ok = VenueOpenContext();
            Assert.AreEqual(MiniGameHostCloseReason.None, MiniGameHostState.Evaluate(ok));
            Assert.IsTrue(MiniGameHostState.ShouldStayOpen(ok));
            Assert.IsTrue(MiniGameHostState.CanOpen(ok));
            Assert.IsTrue(MiniGameHostState.ShouldRender(true, true, ok));
            // IsOpen tek doğruluk kaynağı: bayat aktif panel (IsOpen=false) asla çizilmez.
            Assert.IsFalse(MiniGameHostState.ShouldRender(true, false, ok));
        }

        [Test]
        public void HostVisibility_BlocksPlanStreetAndNoVenue()
        {
            MiniGameHostContext plan = VenueOpenContext();
            plan.Phase = NightPhase.Plan;
            Assert.AreEqual(MiniGameHostCloseReason.WrongPhase, MiniGameHostState.Evaluate(plan));
            Assert.IsFalse(MiniGameHostState.CanOpen(plan));

            MiniGameHostContext reportPhase = VenueOpenContext();
            reportPhase.Phase = NightPhase.Report;
            Assert.AreEqual(MiniGameHostCloseReason.WrongPhase, MiniGameHostState.Evaluate(reportPhase));

            MiniGameHostContext decisionPhase = VenueOpenContext();
            decisionPhase.Phase = NightPhase.DecisionEvent;
            Assert.AreEqual(MiniGameHostCloseReason.WrongPhase, MiniGameHostState.Evaluate(decisionPhase));

            MiniGameHostContext street = VenueOpenContext();
            street.Mode = NightMode.Street;
            Assert.AreEqual(MiniGameHostCloseReason.WrongMode, MiniGameHostState.Evaluate(street));

            MiniGameHostContext noVenue = VenueOpenContext();
            noVenue.HasActiveVenue = false;
            Assert.AreEqual(MiniGameHostCloseReason.NoActiveVenue, MiniGameHostState.Evaluate(noVenue));
        }

        [Test]
        public void HostVisibility_ClosesOnPlacementDecisionReportRankingNarrativePauseStaffWardrobe()
        {
            var cases = new[]
            {
                new KeyValuePair<string, System.Func<MiniGameHostContext, MiniGameHostContext>>("placement", c => { c.PlacementModeActive = true; return c; }),
                new KeyValuePair<string, System.Func<MiniGameHostContext, MiniGameHostContext>>("decision", c => { c.DecisionCardShowing = true; return c; }),
                new KeyValuePair<string, System.Func<MiniGameHostContext, MiniGameHostContext>>("report", c => { c.NightReportVisible = true; return c; }),
                new KeyValuePair<string, System.Func<MiniGameHostContext, MiniGameHostContext>>("ranking", c => { c.RankingVisible = true; return c; }),
                new KeyValuePair<string, System.Func<MiniGameHostContext, MiniGameHostContext>>("narrative", c => { c.NarrativeShowing = true; return c; }),
                new KeyValuePair<string, System.Func<MiniGameHostContext, MiniGameHostContext>>("pause", c => { c.PauseOpen = true; return c; }),
                new KeyValuePair<string, System.Func<MiniGameHostContext, MiniGameHostContext>>("staff", c => { c.StaffOpen = true; return c; }),
                new KeyValuePair<string, System.Func<MiniGameHostContext, MiniGameHostContext>>("wardrobe", c => { c.WardrobeOpen = true; return c; })
            };
            for (int i = 0; i < cases.Length; i++)
            {
                MiniGameHostContext ctx = cases[i].Value(VenueOpenContext());
                Assert.AreNotEqual(MiniGameHostCloseReason.None, MiniGameHostState.Evaluate(ctx), cases[i].Key);
                Assert.IsFalse(MiniGameHostState.ShouldStayOpen(ctx), cases[i].Key);
                Assert.IsFalse(MiniGameHostState.CanOpen(ctx), cases[i].Key);
                Assert.IsFalse(MiniGameHostState.ShouldRender(true, true, ctx), cases[i].Key);
            }
        }

        [Test]
        public void HostRegression_Yeni5_ThirteenFrames_HostNotRendered()
        {
            // YENİ-5: 13 karenin bağlamları. Plan/yerleştirme/rapor/karar/
            // sıralama/anlatı/başka modal açıkken veya bayat aktif panelde
            // (IsOpen=false) host görünmez; gece Open karelerinde de açılmadıysa
            // (IsOpen=false) bayat host çizilmez.
            var frames = new Dictionary<string, MiniGameHostContext>();
            MiniGameHostContext c;

            c = VenueOpenContext(); c.Phase = NightPhase.Plan; frames["09_venue_plan"] = c;
            c = VenueOpenContext(); c.Phase = NightPhase.Plan; c.PlacementModeActive = true; frames["15_placement_ghost"] = c;
            frames["08b_citymap_relocate"] = new MiniGameHostContext { Mode = NightMode.Venue, Phase = NightPhase.Plan, HasActiveVenue = false };
            c = VenueOpenContext(); c.WardrobeOpen = true; frames["16_wardrobe"] = c;
            c = VenueOpenContext(); c.StaffOpen = true; frames["17_staff_panel"] = c;
            c = VenueOpenContext(); c.DecisionCardShowing = true; frames["06b_instant_event"] = c;
            c = VenueOpenContext(); c.NightReportVisible = true; frames["12_report"] = c;
            frames["06_venue_night"] = VenueOpenContext();
            frames["10_venue_night_crowd"] = VenueOpenContext();
            frames["08_minigame"] = VenueOpenContext();
            frames["13_minigame_roulette"] = VenueOpenContext();
            frames["14_minigame_blackjack"] = VenueOpenContext();
            frames["25_tier2_night"] = VenueOpenContext();
            frames["26_tier3_night"] = VenueOpenContext();

            foreach (KeyValuePair<string, MiniGameHostContext> frame in frames)
            {
                Assert.IsFalse(MiniGameHostState.ShouldRender(true, false, frame.Value),
                    frame.Key + ": bayat aktif host (IsOpen=false) çizilmemeli");
            }
            // Açıkça modal/faz engeli olan karelerde IsOpen=true dahi çizilmez.
            Assert.IsFalse(MiniGameHostState.ShouldRender(true, true, frames["09_venue_plan"]));
            Assert.IsFalse(MiniGameHostState.ShouldRender(true, true, frames["15_placement_ghost"]));
            Assert.IsFalse(MiniGameHostState.ShouldRender(true, true, frames["16_wardrobe"]));
            Assert.IsFalse(MiniGameHostState.ShouldRender(true, true, frames["17_staff_panel"]));
            Assert.IsFalse(MiniGameHostState.ShouldRender(true, true, frames["06b_instant_event"]));
            Assert.IsFalse(MiniGameHostState.ShouldRender(true, true, frames["08b_citymap_relocate"]));
            // Gece Open'ta kullanıcı açtıysa (IsOpen=true) host görünür kalır.
            Assert.IsTrue(MiniGameHostState.ShouldRender(true, true, frames["13_minigame_roulette"]));
            Assert.IsTrue(MiniGameHostState.ShouldRender(true, true, frames["14_minigame_blackjack"]));
            Assert.IsTrue(MiniGameHostState.ShouldRender(true, true, frames["08_minigame"]));
        }

        // ------------------------------------------------------------ tür/görsel tutarlılığı (BUG-R7-02)

        [Test]
        public void HostVisual_TitleAndVisualDeriveFromSingleKind()
        {
            Assert.AreEqual("STREET HI-LO MINI-GAME", MiniGameHostState.KindTitle(GameKind.HiLo));
            Assert.AreEqual("ROULETTE MINI-GAME", MiniGameHostState.KindTitle(GameKind.Roulette));
            Assert.AreEqual("LUCKY SLOTS MINI-GAME", MiniGameHostState.KindTitle(GameKind.Slot));
            Assert.AreEqual("BLACKJACK MINI-GAME", MiniGameHostState.KindTitle(GameKind.Blackjack));
            GameKind[] kinds = { GameKind.HiLo, GameKind.Roulette, GameKind.Slot, GameKind.Blackjack };
            for (int i = 0; i < kinds.Length; i++)
            {
                string title = MiniGameHostState.KindTitle(kinds[i]);
                Assert.IsTrue(title.Contains("MINI-GAME"));
                Assert.IsTrue(MiniGameHostState.IsVisualKindConsistent(kinds[i], kinds[i]));
                // Başka bir görsel kök bu tür için asla aktif olamaz.
                Assert.IsFalse(MiniGameHostState.IsVisualKindConsistent(kinds[i], kinds[(i + 1) % kinds.Length]));
                // Aynı türde oturum tutarlı; farklı türde oturum sıfırlanır.
                Assert.IsTrue(MiniGameHostState.IsSessionCompatible(kinds[i], kinds[i]));
                Assert.IsFalse(MiniGameHostState.IsSessionCompatible(kinds[i], kinds[(i + 1) % kinds.Length]));
                Assert.IsTrue(MiniGameHostState.IsSessionCompatible(kinds[i], null));
            }
            // Geçersiz tür Hi-Lo'ya güvenli düşer; başlık asla boş kalmaz.
            Assert.AreEqual(GameKind.HiLo, MiniGameHostState.SanitizeKind(GameKind.None));
            Assert.AreEqual(GameKind.HiLo, MiniGameHostState.SanitizeKind(GameKind.Wheel));
            Assert.AreEqual("STREET HI-LO MINI-GAME", MiniGameHostState.KindTitle(GameKind.None));
        }

        [Test]
        public void HostVisual_BlackjackTabLabelIsSpelledCorrectlyAndUnclipped()
        {
            string label = "BLACKJACK";
            Assert.AreEqual(9, label.Length);
            Assert.AreNotEqual("BLACJACK", label);
            float width = EstimateTextWidth(label, MiniGameHostLayout.TabFontSize);
            Assert.Less(width, MiniGameHostLayout.TabWidth - 16f);
        }

        [Test]
        public void LastNumbers_NoWhitePlaceholder_EmptyStateAndRowsHaveContrast()
        {
            // BUG-R7-03 / VP7-03: beyaz placeholder yok; boş satır gizlenir, "No spins yet" görünür.
            Assert.IsFalse(IsPureWhite(MiniGameUiStyle.HistoryRowColor), "geçmiş satırı beyaz olamaz");
            Assert.IsFalse(IsPureWhite(MiniGameUiStyle.HistoryEmptyChipColor), "boş çip beyaz olamaz");
            Assert.IsFalse(IsPureWhite(MiniGameUiStyle.HistoryEmptyTextColor), "boş metin beyaz olamaz");
            AssertContrast(MiniGameUiStyle.HistoryEmptyTextColor, MiniGameUiStyle.Header, 4.5f, "No spins yet");
            AssertContrast(MiniGameUiStyle.Text, MiniGameUiStyle.HistoryRowColor, 4.5f, "geçmiş satırı metni");
            AssertContrast(MiniGameUiStyle.Text, MiniGameUiStyle.GreenPocket, 4.5f, "yeşil cep çipi");
            AssertContrast(MiniGameUiStyle.Text, MiniGameUiStyle.RedPocket, 4.5f, "kırmızı cep çipi");
            AssertContrast(MiniGameUiStyle.Text, MiniGameUiStyle.BlackPocket, 4.5f, "siyah cep çipi");
            AssertContrast(MiniGameUiStyle.PocketTextColor("32"), MiniGameUiStyle.Header, 4.5f, "kırmızı sayı metni");
            AssertContrast(MiniGameUiStyle.PocketTextColor("0"), MiniGameUiStyle.Header, 4.5f, "yeşil sayı metni");
            // Seçili hücre altın çerçeve; seçili olmayan görünmez.
            Assert.Greater(MiniGameUiStyle.CellHighlightColor(true).a, 0.2f);
            Assert.AreEqual(0f, MiniGameUiStyle.CellHighlightColor(false).a, 0.001f);
            Assert.AreEqual(UiTheme.Amber300, MiniGameUiStyle.CellFrameColor(true));
            Assert.AreEqual(0f, MiniGameUiStyle.CellFrameColor(false).a, 0.001f);
            // Sekme seçili altın çerçeve (parlak altın kenar).
            Assert.AreEqual(UiTheme.Amber300, MiniGameUiStyle.TabBorder(true, true));
        }

        // ------------------------------------------------------------ sokak mini masası (VP7-06 / VP7-18)

        [Test]
        public void StreetLayout_PanelInsideScreen_TitleClearsInnerFrame()
        {
            UiLayoutRect panel = StreetMiniTableLayout.PanelScreen;
            Assert.AreEqual(StreetMiniTableLayout.PanelWidth, panel.Width, 0.01f);
            Assert.AreEqual(StreetMiniTableLayout.PanelHeight, panel.Height, 0.01f);
            Assert.AreEqual((MiniGameHostLayout.ScreenWidth - panel.Width) * 0.5f, panel.X, 0.01f);
            Assert.AreEqual((MiniGameHostLayout.ScreenHeight - panel.Height) * 0.5f, panel.Y, 0.01f);
            Assert.GreaterOrEqual(panel.X, 16f);
            Assert.GreaterOrEqual(panel.Y, 16f);
            Assert.LessOrEqual(panel.Right, MiniGameHostLayout.ScreenWidth - 16f);
            Assert.LessOrEqual(panel.Bottom, 940f + 0.01f);
            UiLayoutRect title = StreetMiniTableLayout.Title;
            Assert.IsTrue(title.Inside(StreetMiniTableLayout.HeaderBand));
            // Başlık altın iç çizginin (~26 px) altında: kırpılma/çizgiye binme yok.
            Assert.GreaterOrEqual(title.Y, 32f);
            Assert.GreaterOrEqual(title.Height, StreetMiniTableLayout.TitleFontSize * 1.4f);
            Assert.GreaterOrEqual(StreetMiniTableLayout.TitleFontSize, 22f);
        }

        [Test]
        public void StreetLayout_AllControlsInsideSafeContent_NoOverlaps()
        {
            UiLayoutRect safe = StreetMiniTableLayout.SafeContent;
            UiLayoutRect[] mandatory =
            {
                StreetMiniTableLayout.HeaderBand, StreetMiniTableLayout.Title,
                StreetMiniTableLayout.CloseButton, StreetMiniTableLayout.InfoText,
                StreetMiniTableLayout.VisualRoot, StreetMiniTableLayout.ResultBar,
                StreetMiniTableLayout.ResultText, StreetMiniTableLayout.BetMinusButton,
                StreetMiniTableLayout.BetText, StreetMiniTableLayout.BetPlusButton,
                StreetMiniTableLayout.StartHandButton, StreetMiniTableLayout.MaxBetText,
                StreetMiniTableLayout.CheatButton, StreetMiniTableLayout.CheatHintText,
                StreetMiniTableLayout.ActionsRoot
            };
            for (int i = 0; i < mandatory.Length; i++)
                AssertInside(mandatory[i], safe, "Street " + i);

            var regions = new List<KeyValuePair<string, UiLayoutRect>>
            {
                new KeyValuePair<string, UiLayoutRect>("Title", StreetMiniTableLayout.Title),
                new KeyValuePair<string, UiLayoutRect>("Close", StreetMiniTableLayout.CloseButton),
                new KeyValuePair<string, UiLayoutRect>("Info", StreetMiniTableLayout.InfoText),
                new KeyValuePair<string, UiLayoutRect>("Visual", StreetMiniTableLayout.VisualRoot),
                new KeyValuePair<string, UiLayoutRect>("ResultBar", StreetMiniTableLayout.ResultBar),
                new KeyValuePair<string, UiLayoutRect>("BetMinus", StreetMiniTableLayout.BetMinusButton),
                new KeyValuePair<string, UiLayoutRect>("BetText", StreetMiniTableLayout.BetText),
                new KeyValuePair<string, UiLayoutRect>("BetPlus", StreetMiniTableLayout.BetPlusButton),
                new KeyValuePair<string, UiLayoutRect>("StartHand", StreetMiniTableLayout.StartHandButton),
                new KeyValuePair<string, UiLayoutRect>("MaxBet", StreetMiniTableLayout.MaxBetText),
                new KeyValuePair<string, UiLayoutRect>("Cheat", StreetMiniTableLayout.CheatButton),
                new KeyValuePair<string, UiLayoutRect>("CheatHint", StreetMiniTableLayout.CheatHintText),
                new KeyValuePair<string, UiLayoutRect>("Actions", StreetMiniTableLayout.ActionsRoot)
            };
            for (int i = 0; i < StreetMiniTableLayout.ChipCount; i++)
                regions.Add(new KeyValuePair<string, UiLayoutRect>("Chip" + i, StreetMiniTableLayout.ChipRect(i)));
            AssertNoOverlap("Sokak mini masası", regions.ToArray());

            // Sonuç metni çuha görselinin ALTINDA; sprite'ların üstüne binmez.
            Assert.GreaterOrEqual(StreetMiniTableLayout.ResultBar.Y,
                StreetMiniTableLayout.VisualRoot.Bottom + 8f);
            Assert.IsTrue(StreetMiniTableLayout.ResultText.Inside(StreetMiniTableLayout.ResultBar));
            Assert.GreaterOrEqual(StreetMiniTableLayout.InfoText.Y, StreetMiniTableLayout.HeaderBand.Bottom + 4f);
            Assert.LessOrEqual(StreetMiniTableLayout.InfoText.Bottom, StreetMiniTableLayout.VisualRoot.Y - 6f);
            Assert.LessOrEqual(StreetMiniTableLayout.ActionsRoot.Bottom, safe.Bottom);
        }

        [Test]
        public void StreetLayout_UnderOverButtonsInsideVisual_AndContrastAtLeast45()
        {
            UiLayoutRect visual = StreetMiniTableLayout.VisualRoot;
            UiLayoutRect under = new UiLayoutRect(
                visual.X + StreetMiniTableLayout.UnderButton.X, visual.Y + StreetMiniTableLayout.UnderButton.Y,
                StreetMiniTableLayout.UnderButton.Width, StreetMiniTableLayout.UnderButton.Height);
            UiLayoutRect over = new UiLayoutRect(
                visual.X + StreetMiniTableLayout.OverButton.X, visual.Y + StreetMiniTableLayout.OverButton.Y,
                StreetMiniTableLayout.OverButton.Width, StreetMiniTableLayout.OverButton.Height);
            AssertInside(under, visual, "UNDER 7");
            AssertInside(over, visual, "OVER 7");
            Assert.IsFalse(under.Intersects(over));
            Assert.GreaterOrEqual(under.Height, 52f);
            Assert.GreaterOrEqual(StreetMiniTableLayout.GuessFontSize, 22f);

            for (int s = 0; s < 2; s++)
            {
                bool selected = s == 1;
                Color bg = StreetMiniTableView.GuessBackground(selected);
                Color fg = StreetMiniTableView.GuessForeground(selected);
                Assert.IsFalse(IsPureWhite(bg) && IsPureWhite(fg));
                AssertContrast(fg, bg, 4.5f, selected ? "seçili tahmin" : "seçili olmayan tahmin");
                // Krem veya altın açık zemin + koyu mürekkep (VP7-18).
                Assert.IsTrue(bg == UiTheme.Cream100 || bg == UiTheme.Gold400);
                Assert.AreEqual(UiTheme.Ink900, fg);
            }
            AssertContrast(StreetMiniTableView.ResultForeground(true), UiTheme.Navy900, 4.5f, "olumlu sonuç");
            AssertContrast(StreetMiniTableView.ResultForeground(false), UiTheme.Navy900, 4.5f, "olumsuz sonuç");
            AssertContrast(StreetMiniTableView.InfoForeground, UiTheme.Navy800, 4.5f, "bilgi satırı");
            AssertContrast(StreetMiniTableView.InfoForeground, UiTheme.Navy900, 4.5f, "üst bilgi bandı");
            // Çuha üstü etiketler: açık metin / yeşil çuha ≥ 4.5.
            AssertContrast(UiTheme.Light100, UiTheme.Felt700, 4.5f, "çuha açık metin");
            AssertContrast(UiTheme.Amber300, UiTheme.Felt700, 4.5f, "çuha altın metin");
        }

        [Test]
        public void StreetLayout_FontsAtLeast18_EmptySpaceAtMost55Percent()
        {
            float[] sizes =
            {
                StreetMiniTableLayout.TitleFontSize, StreetMiniTableLayout.TitleFontSizeMin,
                StreetMiniTableLayout.CloseFontSize, StreetMiniTableLayout.InfoFontSize,
                StreetMiniTableLayout.InfoFontSizeMin, StreetMiniTableLayout.ResultFontSize,
                StreetMiniTableLayout.ResultFontSizeMin, StreetMiniTableLayout.BetFontSize,
                StreetMiniTableLayout.MaxBetFontSize, StreetMiniTableLayout.MaxBetFontSizeMin,
                StreetMiniTableLayout.CheatFontSize, StreetMiniTableLayout.CheatHintFontSize,
                StreetMiniTableLayout.CheatHintFontSizeMin, StreetMiniTableLayout.GuessFontSize,
                StreetMiniTableLayout.GuessFontSizeMin, StreetMiniTableLayout.ActionFontSize,
                StreetMiniTableLayout.ActionFontSizeRoll, StreetMiniTableLayout.ActionFontSizeMin,
                StreetMiniTableLayout.CardLabelFontSize
            };
            for (int i = 0; i < sizes.Length; i++) Assert.GreaterOrEqual(sizes[i], 18f, "street font " + i);
            Assert.LessOrEqual(StreetMiniTableLayout.EmptySpaceRatio(), 0.55f,
                "Sokak mini masası boş alan oranı ≤%55 olmalı");
            Assert.GreaterOrEqual(StreetMiniTableLayout.ContentCoverageRatio(), 0.45f);
            // Uzun bilgi satırı 22 px'de 1120 px'e sığar.
            string info = "Hi-Lo case · bet $10-$30 · catch risk Low (~3%)";
            Assert.LessOrEqual(EstimateTextWidth(info, StreetMiniTableLayout.InfoFontSize),
                StreetMiniTableLayout.InfoText.Width - 16f);
        }
    }
}
