using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// UI-G4 (r12): mini oyun masaları + gece raporu "oyun gibi" rötuş testleri.
    /// - Kazanç anı juice'u: yüzen "+$X" etiketi eğrileri ve rapor NET sayacının
    ///   son değerinin birebir doğru olması.
    /// - Slot kabini / blackjack / Hi-Lo yerleşimleri: yeni katmanlar masa
    ///   dikdörtgeni içinde, çakışmasız ve okunur (≥18 px / ≥4.5:1).
    /// - Sonuç şeridi renkleri ve kapsül metinleri.
    /// </summary>
    [TestFixture]
    public class UiG4JuiceTests
    {
        private static void AssertContrast(Color fg, Color bg, float min, string label)
        {
            float ratio = UiTheme.ContrastRatio(fg, bg);
            Assert.GreaterOrEqual(ratio, min,
                label + " kontrast " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        // ------------------------------------------------------------ yüzen etiket

        [Test]
        public void FloatLabel_RisesFadesAndPopsMonotonically()
        {
            Assert.AreEqual(0f, MiniGameJuiceMath.FloatRise(0f), 0.01f);
            Assert.AreEqual(MiniGameJuiceMath.FloatLabelRise, MiniGameJuiceMath.FloatRise(1f), 0.01f);
            float previous = -1f;
            for (int i = 0; i <= 10; i++)
            {
                float rise = MiniGameJuiceMath.FloatRise(i / 10f);
                Assert.GreaterOrEqual(rise + 0.001f, previous, "yükselme tek yönlü olmalı");
                previous = rise;
            }
            Assert.AreEqual(1f, MiniGameJuiceMath.FloatAlpha(0f), 0.001f);
            Assert.AreEqual(1f, MiniGameJuiceMath.FloatAlpha(0.4f), 0.001f);
            Assert.AreEqual(0f, MiniGameJuiceMath.FloatAlpha(1f), 0.001f);
            Assert.Less(MiniGameJuiceMath.FloatAlpha(0.8f), MiniGameJuiceMath.FloatAlpha(0.6f));
            // Ölçek: başlangıç < 1, tepe > 1, son 1.
            Assert.Less(MiniGameJuiceMath.FloatScale(0f), 1f);
            Assert.Greater(MiniGameJuiceMath.FloatScale(0.22f), 1f);
            Assert.AreEqual(1f, MiniGameJuiceMath.FloatScale(1f), 0.001f);
            // Animasyon süresi oyun hissi için 150–900 ms aralığında.
            Assert.GreaterOrEqual(MiniGameJuiceMath.FloatLabelDuration, 0.15f);
            Assert.LessOrEqual(MiniGameJuiceMath.FloatLabelDuration, 0.9f);
        }

        [Test]
        public void WinLabel_IsSignedCashText()
        {
            Assert.AreEqual("+$492", MiniGameJuice.WinLabelText(492));
            Assert.AreEqual("-$25", MiniGameJuice.WinLabelText(-25));
            Assert.AreEqual("$0", MiniGameJuice.WinLabelText(0));
        }

        // ------------------------------------------------------------ rapor NET sayacı

        [Test]
        public void ReportNetCountUp_EndsOnExactReportValue()
        {
            string[] finals = { "+$492", "-$39,366", "$0", "+$1,932" };
            for (int i = 0; i < finals.Length; i++)
            {
                Assert.AreEqual(finals[i], NightReportPanel.FormatNetCountUp(finals[i], 1f),
                    "sayaç son karede nihai değeri birebir yazmalı: " + finals[i]);
            }
            // Sayaç 0'dan başlar (işaret/önek korunur) ve ara değerler monotondur.
            Assert.AreEqual("+$0", NightReportPanel.FormatNetCountUp("+$492", 0f));
            // Negatif değerde sayaç "$0" ile başlar (işaret sıfırda yazılmaz), son karede "-$..." olur.
            Assert.AreEqual("$0", NightReportPanel.FormatNetCountUp("-$39,366", 0f));
            double previous = -1.0;
            for (int i = 0; i <= 10; i++)
            {
                string text = NightReportPanel.FormatNetCountUp("+$492", i / 10f);
                NumericPopMath.ParsedText parsed;
                Assert.IsTrue(NumericPopMath.TryParse(text, out parsed), "ara değer sayı olmalı: " + text);
                Assert.GreaterOrEqual(parsed.Value + 0.001, previous, "sayaç tek yönlü artmalı");
                previous = parsed.Value;
            }
            Assert.AreEqual(MiniGameJuiceMath.ReportCountDuration, NightReportPanel.NetCountDurationSeconds, 0.001f);
            Assert.GreaterOrEqual(NightReportPanel.NetCountDurationSeconds, 0.15f);
            Assert.LessOrEqual(NightReportPanel.NetCountDurationSeconds, 0.9f);
        }

        [Test]
        public void ReportDim_CoversScreenAndIsOpaqueEnough()
        {
            Assert.GreaterOrEqual(NightReportPanel.ReportDimAlpha, 0.7f,
                "rapor arkası tamamen karartılmalı (PLAN/DONE okunmamalı)");
            Assert.LessOrEqual(NightReportPanel.ReportDimAlpha, 0.92f, "karartma paneli yutacak kadar koyu olmasın");
        }

        [Test]
        public void ReportChartValueLabels_AreReadableAndInsideCard()
        {
            Assert.GreaterOrEqual(NightReportPanel.ChartValueFontSize, 16f, "grafik değer etiketi ≥16 px");
            float slotWidth = NightReportPanel.ChartInnerWidth / NightReportPanel.SevenNightCount;
            Assert.GreaterOrEqual(slotWidth, 40f);
            Assert.GreaterOrEqual(NightReportPanel.ChartBaselineY,
                NightReportPanel.ChartMaxBarHeight + NightReportPanel.ChartValueGap
                + NightReportPanel.ChartValueLabelHeight);
        }

        [Test]
        public void ReportMilestoneBadges_FitInsideNotesColumn()
        {
            Assert.GreaterOrEqual(NightReportPanel.MaxMilestoneBadges, 3);
            float total = NightReportPanel.MaxMilestoneBadges * NightReportPanel.MilestoneStarGap;
            Assert.LessOrEqual(total, NightReportPanel.RightColumnWidth,
                "milestone yıldızları sağ sütundan taşmamalı");
            Assert.LessOrEqual(NightReportPanel.MilestoneTextInset, 40f);
            Assert.LessOrEqual(NightReportPanel.MilestoneStarSize, NightReportPanel.MilestoneTextInset);
        }

        // ------------------------------------------------------------ R12-FIX: milestone ikonları

        [Test]
        public void ReportMilestoneBadges_IconGroupStaysLeftOfText_NoOverlap()
        {
            // R14 karesi: 4 yıldız "Milestones:" etiketinin ÜSTÜNE biniyordu. Yeni düzen:
            // yıldızlar ayrı ikon grubu, metin x'i grup genişliği + 8 px'ten başlar.
            UiLayoutRect column = NightReportPanel.NotesColumn;
            UiLayoutRect screen = new UiLayoutRect(0f, 0f, 1920f, 1080f);
            Assert.IsTrue(column.Inside(screen), "not sütunu 1920x1080 içinde");
            Assert.LessOrEqual(column.Right, NightReportPanel.ReportPanelWidth - 20f,
                "not sütunu panel iç payını aşmaz");
            for (int count = 1; count <= NightReportPanel.MaxMilestoneBadges; count++)
            {
                float groupWidth = NightReportPanel.MilestoneIconGroupWidth(count);
                float inset = NightReportPanel.MilestoneTextInsetFor(count);
                UiLayoutRect text = NightReportPanel.MilestoneTextRect(count, column);
                Assert.AreEqual(groupWidth + NightReportPanel.MilestoneIconPadding, inset, 0.01f,
                    "metin iç payı = ikon grubu + 8 px");
                Assert.AreEqual(column.X + inset, text.X, 0.01f, "metin x'i ikon grubunun sağında");
                Assert.Greater(text.Width, 200f, "kalan metin genişliği 2 satırlık listeyi saracak kadar geniş");
                Assert.AreEqual(column.Right, text.Right, 0.01f, "metin sağ kenarı sütunla hizalı");
                Assert.IsTrue(text.Inside(column));
                float groupRight = column.X + groupWidth;
                Assert.LessOrEqual(groupRight + NightReportPanel.MilestoneIconPadding, text.X + 0.01f,
                    "ikon grubu ile metin arasında en az 8 px nefes var");
                UiLayoutRect previous = new UiLayoutRect(0f, 0f, 0f, 0f);
                for (int i = 0; i < count; i++)
                {
                    UiLayoutRect star = NightReportPanel.MilestoneBadgeRect(i, count, column.X, column.Y + 3f);
                    Assert.IsTrue(star.Inside(column), "yıldız " + i + " sütun içinde");
                    Assert.IsTrue(star.Inside(screen), "yıldız " + i + " ekran içinde");
                    Assert.IsFalse(star.Intersects(text), "yıldız " + i + " metin rect'iyle kesişmemeli");
                    if (i > 0)
                        Assert.IsFalse(star.Intersects(previous), "yıldızlar birbirine binmemeli");
                    previous = star;
                }
                // Son yıldızın sağ kenarı metnin başlangıcına değmez.
                Assert.LessOrEqual(previous.Right + NightReportPanel.MilestoneIconPadding, text.X + 0.01f);
            }
            Assert.AreEqual(0f, NightReportPanel.MilestoneIconGroupWidth(0), "milestone yoksa ikon grubu yok");
            Assert.AreEqual(0f, NightReportPanel.MilestoneTextInsetFor(0), "milestone yoksa metin tam genişlik");
            Assert.AreEqual(column.Width, NightReportPanel.MilestoneTextRect(0, column).Width, 0.01f);
        }

        [Test]
        public void ReportMilestoneBadges_LongListWrapsInsideNarrowerTextRect()
        {
            // Uzun milestone listesi 2+ satıra sarar: metin kutusu daralır ama ikonların
            // altına taşmaz (metin sol kenarı ikon grubunun sağındadır).
            UiLayoutRect column = NightReportPanel.NotesColumn;
            for (int count = 1; count <= NightReportPanel.MaxMilestoneBadges; count++)
            {
                UiLayoutRect text = NightReportPanel.MilestoneTextRect(count, column);
                float groupWidth = NightReportPanel.MilestoneIconGroupWidth(count);
                Assert.GreaterOrEqual(text.X - column.X, groupWidth + 8f - 0.01f);
                Assert.LessOrEqual(text.Height, column.Height, "metin sütun yüksekliğini aşmaz");
                Assert.GreaterOrEqual(text.Y, column.Y);
            }
            // 4 ikonlu tipik durumda metin hâlâ rahat iki satır sığdıracak genişlikte.
            UiLayoutRect four = NightReportPanel.MilestoneTextRect(NightReportPanel.MaxMilestoneBadges, column);
            Assert.GreaterOrEqual(four.Width, 320f);
            Assert.GreaterOrEqual(NightReportPanel.MilestoneIconPadding, 8f);
        }

        // ------------------------------------------------------------ sonuç şeridi

        [Test]
        public void ResultBand_ColorsKeepTextContrast()
        {
            string[] tokens = { "gold", "green", "red", "neutral" };
            for (int i = 0; i < tokens.Length; i++)
            {
                Color bg = MiniGameJuice.ResultBandColor(tokens[i]);
                Color fg = MiniGameJuice.ResultBandTextColor(tokens[i]);
                AssertContrast(fg, bg, 4.5f, "sonuç şeridi " + tokens[i]);
            }
        }

        [Test]
        public void ResultBand_MapsWinLossPushTokens()
        {
            // Kazanç yeşil, kayıp kırmızı, eşitlik nötr (lacivert) şerit.
            Assert.AreNotEqual(MiniGameJuice.ResultBandColor("green"), MiniGameJuice.ResultBandColor("red"));
            Assert.AreNotEqual(MiniGameJuice.ResultBandColor("green"), MiniGameJuice.ResultBandColor("neutral"));
            Assert.AreEqual(UiTheme.Navy900, MiniGameJuice.ResultBandColor("neutral"));
            Assert.Greater(MiniGameJuiceMath.BannerPulseAmplitude, 0.01f);
            Assert.LessOrEqual(MiniGameJuiceMath.BannerPulseDuration, 0.5f);
        }

        // ------------------------------------------------------------ eylem kapsülleri

        [Test]
        public void ActionCapsules_HitStandDoubleHierarchyKeepsContrast()
        {
            // HIT yeşil + koyu mürekkep, STAND altın + koyu mürekkep, DOUBLE krem + koyu mürekkep.
            AssertContrast(MiniGameUiStyle.Ink, MiniGameUiStyle.Success, 4.5f, "HIT");
            AssertContrast(MiniGameUiStyle.Ink, MiniGameUiStyle.Gold, 4.5f, "STAND");
            AssertContrast(MiniGameUiStyle.Ink, MiniGameUiStyle.Cream, 4.5f, "DOUBLE DOWN");
            AssertContrast(MiniGameUiStyle.Cream, MiniGameUiStyle.Danger, 4.5f, "LOWER");
            Assert.AreNotEqual(MiniGameUiStyle.Success, MiniGameUiStyle.Gold);
            Assert.AreNotEqual(MiniGameUiStyle.Gold, MiniGameUiStyle.Cream);
        }

        [Test]
        public void IconKindEnum_CoversEveryJuiceRole()
        {
            // Rapor madalyonları (bag/receipt/chart), milestone yıldızı, eylem ikonları
            // ve slot süsleri için ikon türleri eksiksiz tanımlı olmalı.
            MiniGameIconKind[] required =
            {
                MiniGameIconKind.Circle, MiniGameIconKind.Star, MiniGameIconKind.Coin,
                MiniGameIconKind.Bag, MiniGameIconKind.Receipt, MiniGameIconKind.Chart,
                MiniGameIconKind.Plus, MiniGameIconKind.Stop, MiniGameIconKind.Double,
                MiniGameIconKind.Up, MiniGameIconKind.Down, MiniGameIconKind.Diamond
            };
            for (int i = 0; i < required.Length; i++)
            {
                Assert.AreNotEqual(MiniGameIconKind.None, required[i]);
                Assert.IsTrue(System.Enum.IsDefined(typeof(MiniGameIconKind), required[i]));
            }
            Assert.AreEqual(0, (int)MiniGameIconKind.None, "None ilk değer olmalı");
        }

        // ------------------------------------------------------------ slot masası

        [Test]
        public void SlotManifest_NewDecorStaysInsideCabinet()
        {
            UiLayoutRect cabinet = MiniGameVisualLayout.SlotCabinet;
            UiLayoutRect[] decor =
            {
                MiniGameVisualLayout.SlotMarquee, MiniGameVisualLayout.SlotReelWindow,
                MiniGameVisualLayout.SlotPayline, MiniGameVisualLayout.SlotFooter
            };
            for (int i = 0; i < decor.Length; i++)
            {
                Assert.IsTrue(decor[i].Inside(cabinet), "slot dekor kabin içinde: " + decor[i].X + "," + decor[i].Y);
            }
            Assert.IsTrue(MiniGameVisualLayout.SlotWinGlow.Inside(MiniGameVisualLayout.SlotBackdrop),
                "kazanç parlaması masa içinde kalmalı");
            // Kazanan çizgi makara penceresinin dikey ortasında.
            float windowCenter = MiniGameVisualLayout.SlotReelWindow.Y
                + MiniGameVisualLayout.SlotReelWindow.Height * 0.5f;
            float paylineCenter = MiniGameVisualLayout.SlotPayline.Y
                + MiniGameVisualLayout.SlotPayline.Height * 0.5f;
            Assert.AreEqual(windowCenter, paylineCenter, 1.5f, "altın kazanan çizgi makara merkezinde");
            for (int i = 0; i < 3; i++)
            {
                UiLayoutRect reel = MiniGameVisualLayout.SlotReel(i);
                Assert.IsTrue(reel.Inside(MiniGameVisualLayout.SlotReelWindow),
                    "makara cam penceresi tüm makaraları kapsamalı: Reel" + i);
            }
        }

        [Test]
        public void SlotManifest_PaylineCrossesAllThreeReels()
        {
            UiLayoutRect line = MiniGameVisualLayout.SlotPayline;
            for (int i = 0; i < 3; i++)
            {
                UiLayoutRect reel = MiniGameVisualLayout.SlotReel(i);
                Assert.LessOrEqual(line.X, reel.X + 0.01f, "çizgi Reel" + i + " solundan başlar");
                Assert.GreaterOrEqual(line.Right, reel.Right - 0.01f, "çizgi Reel" + i + " sağını kapsar");
            }
        }

        [Test]
        public void SlotManifest_SpecsIncludeGamifiedLayers()
        {
            List<MiniGameVisualLayerSpec> specs = MiniGameVisualLayout.ContentSpecs(GameKind.Slot);
            string[] required = { "SlotMarquee", "SlotReelWindow", "SlotPayline", "SlotFooter" };
            for (int i = 0; i < required.Length; i++)
            {
                bool found = false;
                for (int k = 0; k < specs.Count; k++)
                {
                    if (specs[k].Name != required[i]) continue;
                    found = true;
                    Assert.AreEqual("SlotVisualRoot", specs[k].Parent);
                    Assert.AreEqual(MiniGameVisualLayerKind.Content, specs[k].Kind);
                    Assert.IsTrue(specs[k].InitiallyActive);
                    Assert.IsTrue(specs[k].Rect.Inside(MiniGameVisualLayout.SlotCabinet));
                }
                Assert.IsTrue(found, "slot manifest katmanı eksik: " + required[i]);
            }
        }

        // ------------------------------------------------------------ blackjack masası

        [Test]
        public void BlackjackManifest_CapsulesAndPlaqueClearCards()
        {
            UiLayoutRect felt = MiniGameVisualLayout.FeltRect;
            Assert.IsTrue(MiniGameVisualLayout.BlackjackDealerCapsule.Inside(felt));
            Assert.IsTrue(MiniGameVisualLayout.BlackjackPlayerCapsule.Inside(felt));
            Assert.IsTrue(MiniGameVisualLayout.BlackjackRulePlaque.Inside(felt));
            Assert.IsFalse(MiniGameVisualLayout.BlackjackRulePlaque.Intersects(
                MiniGameVisualLayout.BlackjackRow(7, MiniGameVisualLayout.BlackjackPlayerRowTop)),
                "tabela 7 kartlık elde bile kartlarla çakışmamalı");
            // Toplam kapsülleri etiketleri kapsar, satırlara değmez.
            Assert.IsTrue(MiniGameVisualLayout.BlackjackDealerLabel.Inside(
                MiniGameVisualLayout.BlackjackDealerCapsule));
            Assert.IsTrue(MiniGameVisualLayout.BlackjackPlayerLabel.Inside(
                MiniGameVisualLayout.BlackjackPlayerCapsule));
            Assert.LessOrEqual(MiniGameVisualLayout.BlackjackDealerCapsule.Bottom,
                MiniGameVisualLayout.BlackjackRow(1, MiniGameVisualLayout.BlackjackDealerRowTop).Y);
            Assert.LessOrEqual(MiniGameVisualLayout.BlackjackPlayerCapsule.Bottom,
                MiniGameVisualLayout.BlackjackRow(1, MiniGameVisualLayout.BlackjackPlayerRowTop).Y);
            // Kapsül metinleri: 26 px kalın etiketler kapsül yüksekliğine sığar.
            Assert.GreaterOrEqual(MiniGameVisualLayout.BlackjackDealerCapsule.Height,
                MiniGameVisualLayout.BlackjackLabelFontSize + 14f);
            Assert.GreaterOrEqual(MiniGameVisualLayout.BlackjackDealerCapsule.Width, 320f);
        }

        [Test]
        public void BlackjackManifest_SpecsContainCapsuleAndPlaque()
        {
            List<MiniGameVisualLayerSpec> specs = MiniGameVisualLayout.ContentSpecs(GameKind.Blackjack);
            string[] required = { "DealerHandCapsule", "PlayerHandCapsule", "BjRulePlaque" };
            for (int i = 0; i < required.Length; i++)
            {
                bool found = false;
                for (int k = 0; k < specs.Count; k++)
                {
                    if (specs[k].Name != required[i]) continue;
                    found = true;
                    Assert.AreEqual("BjFelt", specs[k].Parent);
                    Assert.IsTrue(specs[k].Rect.Inside(MiniGameVisualLayout.FeltRect));
                }
                Assert.IsTrue(found, "blackjack manifest katmanı eksik: " + required[i]);
            }
        }

        // ------------------------------------------------------------ Hi-Lo masası

        [Test]
        public void HiLoManifest_MultiplierChipSitsBetweenPotAndRules()
        {
            UiLayoutRect pot = MiniGameVisualLayout.HiLoPot;
            UiLayoutRect chip = MiniGameVisualLayout.HiLoMultiplierChip;
            UiLayoutRect rules = MiniGameVisualLayout.HiLoRules;
            Assert.IsTrue(chip.Inside(MiniGameVisualLayout.FeltRect));
            Assert.GreaterOrEqual(chip.X, pot.Right, "çarpan çipi potun sağında");
            Assert.LessOrEqual(chip.Right, rules.X, "çarpan çipi kural kartına değmez");
            Assert.IsFalse(chip.Intersects(pot));
            Assert.IsFalse(chip.Intersects(rules));
            Assert.IsTrue(MiniGameVisualLayout.HiLoWinGlow.Inside(MiniGameVisualLayout.FeltRect),
                "kazanan kart parlaması masa içinde");
        }

        [Test]
        public void HiLoManifest_SpecsContainMultiplierChip()
        {
            List<MiniGameVisualLayerSpec> specs = MiniGameVisualLayout.ContentSpecs(GameKind.HiLo);
            bool found = false;
            for (int i = 0; i < specs.Count; i++)
            {
                if (specs[i].Name != "HiLoMultiplierChip") continue;
                found = true;
                Assert.AreEqual("HiLoFelt", specs[i].Parent);
                Assert.AreEqual(MiniGameVisualLayerKind.Content, specs[i].Kind);
                Assert.IsTrue(specs[i].InitiallyActive);
            }
            Assert.IsTrue(found, "HiLo manifestinde çarpan çipi olmalı");
        }

        // ------------------------------------------------------------ kapasite/performans

        [Test]
        public void JuiceDurations_StayInsideJuiceBudget()
        {
            Assert.GreaterOrEqual(MiniGameJuiceMath.FlashDuration, 0.15f);
            Assert.LessOrEqual(MiniGameJuiceMath.FlashDuration, 0.5f);
            Assert.GreaterOrEqual(MiniGameJuiceMath.PressDuration, 0.05f);
            Assert.LessOrEqual(MiniGameJuiceMath.PressDuration, 0.3f);
            Assert.Less(MiniGameJuiceMath.PressScale, 1f);
            Assert.Greater(MiniGameJuiceMath.PressScale, 0.88f);
            Assert.LessOrEqual(CoinBurstMath.MaxPooledParticles, 24, "parçacık havuzu sınırlı kalmalı");
        }
    }
}
