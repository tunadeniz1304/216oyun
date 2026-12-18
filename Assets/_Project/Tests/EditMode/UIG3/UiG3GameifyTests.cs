using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UIG3
{
    /// <summary>
    /// UI-G3 "oyunlaştırma" paketinin saf kuralları: PLAN panelindeki hazırlık
    /// rozetleri, "Tonight" istatistik çipleri, seçili eşya satırı, OBJECTIVES
    /// satır yükseklikleri/ilerlemesi ve toast ikon sınıfları. Hiçbir oyun
    /// kuralı/ekonomi değişmez; yalnız sunum ölçüleri doğrulanır.
    /// </summary>
    [TestFixture]
    public class UiG3GameifyTests
    {
        private static PlanReadinessResult SampleReadiness()
        {
            var result = new PlanReadinessResult();
            result.HasVenue = true;
            result.ActiveTableCount = 4;
            result.PlacedGameTableCount = 4;
            result.DealerRequiredCount = 4;
            result.MissingDealerCount = 2;
            result.TrashPileCount = 2;
            result.CompletedRenovationCount = 0;
            result.Items.Add(new PlanReadinessItem
            {
                Id = "venue", Label = "Venue", IsOk = true, IsBlocking = true,
                Detail = "Back Room Owner · Tier 1"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "tables", Label = "Table placed", IsOk = true, IsBlocking = true,
                Detail = "4 active table(s) ready"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "dealers", Label = "Dealer assigned", IsOk = false,
                Detail = "2 table(s) closed tonight — assign a dealer"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "trash", Label = "Trash cleared", IsOk = false,
                Detail = "2 pile(s) block cells — use Clean trash"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "renovation", Label = "Renovation / power", IsOk = true,
                Detail = "No renovations yet (optional)"
            });
            return result;
        }

        [Test]
        public void ReadinessChips_UseShortLabelsAndGreenOrAmberState()
        {
            PlanReadinessResult result = SampleReadiness();
            Assert.AreEqual("Back Room Owner · T1",
                PlanPanelController.ReadinessChipLabel("venue", result, 1));
            Assert.AreEqual("4 tables active", PlanPanelController.ReadinessChipLabel("tables", result, 1));
            Assert.AreEqual("2 need dealer", PlanPanelController.ReadinessChipLabel("dealers", result, 1));
            Assert.AreEqual("2 piles to clean", PlanPanelController.ReadinessChipLabel("trash", result, 1));
            Assert.AreEqual("Renovation optional",
                PlanPanelController.ReadinessChipLabel("renovation", result, 1));

            Assert.IsTrue(PlanPanelController.ReadinessChipOk("venue", result));
            Assert.IsTrue(PlanPanelController.ReadinessChipOk("tables", result));
            Assert.IsFalse(PlanPanelController.ReadinessChipOk("dealers", result));
            Assert.IsFalse(PlanPanelController.ReadinessChipOk("trash", result));
            Assert.IsTrue(PlanPanelController.ReadinessChipOk("renovation", result));

            // Rozet metinleri 16 px'lik çipte taşmaz: 24 karakter sınırı.
            string[] ids = { "venue", "tables", "dealers", "trash", "renovation" };
            for (int i = 0; i < ids.Length; i++)
            {
                string label = PlanPanelController.ReadinessChipLabel(ids[i], result, 1);
                Assert.IsNotEmpty(label, ids[i] + " etiketi boş olmamalı");
                Assert.LessOrEqual(label.Length, 24, ids[i] + " etiketi çip genişliğini aşmamalı");
                Assert.LessOrEqual(
                    PlanPanelSkin.EstimateBoldTextWidth(label, BuildCatalogRules.ChipLabelFontSize),
                    BuildCatalogRules.ChipWidth - BuildCatalogRules.ChipLabelLeft - 6f,
                    ids[i] + " etiketi 238 px karoya 15 px Bold sığar");
            }

            // Masa yerleşti ama dealer yok: masa çipi yeşil tikle "Table placed" der,
            // kapalılık uyarısını amber dealer çipi taşır (eskiden yeşil "Table closed").
            var placedNoDealer = new PlanReadinessResult();
            placedNoDealer.PlacedGameTableCount = 1;
            placedNoDealer.DealerRequiredCount = 1;
            placedNoDealer.MissingDealerCount = 1;
            Assert.AreEqual("Table placed", PlanPanelController.ReadinessChipLabel("tables", placedNoDealer, 1));
            placedNoDealer.ActiveTableCount = 1;
            Assert.AreEqual("1 table active", PlanPanelController.ReadinessChipLabel("tables", placedNoDealer, 1),
                "tek masada tekil (eskiden \"1 tables active\")");
            placedNoDealer.ActiveTableCount = 0;
            Assert.IsTrue(PlanPanelController.ReadinessChipOk("tables", placedNoDealer));
            Assert.AreEqual("1 need dealer", PlanPanelController.ReadinessChipLabel("dealers", placedNoDealer, 1));
            Assert.IsFalse(PlanPanelController.ReadinessChipOk("dealers", placedNoDealer));

            // Mekânsız durumda da rozetler çökmeden kısa metin üretir.
            var empty = new PlanReadinessResult();
            Assert.AreEqual("No venue", PlanPanelController.ReadinessChipLabel("venue", empty, 1));
            Assert.AreEqual("No table placed", PlanPanelController.ReadinessChipLabel("tables", empty, 1));
            Assert.IsFalse(PlanPanelController.ReadinessChipOk("venue", empty));
            Assert.IsFalse(PlanPanelController.ReadinessChipOk("tables", empty));
        }

        [Test]
        public void ReadinessChipGrid_TwoColumnsAndThreeRowsFitStatusCard()
        {
            float lastRight = 0f;
            float lastBottom = 0f;
            float minX = float.MaxValue;
            for (int i = 0; i < BuildCatalogRules.ReadinessChipCount; i++)
            {
                float x;
                float y;
                BuildCatalogRules.ReadinessChipOffset(i, out x, out y);
                minX = Mathf.Min(minX, x);
                Assert.GreaterOrEqual(x, BuildCatalogRules.ChipPadX - 0.01f);
                Assert.LessOrEqual(x + BuildCatalogRules.ChipWidth,
                    BuildCatalogRules.PanelInnerWidth + 0.01f,
                    "rozet " + i + " panel iç genişliğini aşmaz");
                lastRight = Mathf.Max(lastRight, x + BuildCatalogRules.ChipWidth);
                lastBottom = Mathf.Max(lastBottom, y + BuildCatalogRules.ChipHeight);
                // Etiket alanı madalyonun sağında ve uzun kısa etiketlere yeter.
                Assert.Greater(BuildCatalogRules.ChipLabelLeft, BuildCatalogRules.ChipIconLeft + BuildCatalogRules.ChipMedalSize);
                Assert.GreaterOrEqual(BuildCatalogRules.ChipWidth - BuildCatalogRules.ChipLabelLeft - 6f, 190f);
            }
            // 2 sütun × 3 satır: karo 24 px, 8 px aralık, eşit 238 px sütunlar.
            Assert.AreEqual(24f, BuildCatalogRules.ChipHeight, 0.01f);
            Assert.AreEqual(8f, BuildCatalogRules.ChipGapX, 0.01f);
            Assert.AreEqual(8f, BuildCatalogRules.ChipGapY, 0.01f);
            Assert.AreEqual(238f, BuildCatalogRules.ChipWidth, 0.01f);
            Assert.AreEqual(0f, minX, 0.001f);
            Assert.AreEqual(BuildCatalogRules.PanelInnerWidth, lastRight, 0.01f);
            Assert.AreEqual(BuildCatalogRules.ChipRowTop + 3f * BuildCatalogRules.ChipHeight +
                2f * BuildCatalogRules.ChipGapY, lastBottom, 0.01f);
            Assert.LessOrEqual(lastBottom, BuildCatalogRules.StatRowTop, "rozetler istatistik satırına binmez");
        }

        [Test]
        public void StatChips_ThreeChipsWithGuestsRevenueNetFitOneRow()
        {
            var estimate = new TonightEstimate
            {
                Customers = 15,
                LowRevenue = 349,
                HighRevenue = 1181,
                LowNet = 172,
                HighNet = 1004,
                FixedExpenses = 20
            };
            estimate.HasActiveTables = true;
            string guests;
            string revenue;
            string net;
            PlanPanelController.FormatEstimateChips(estimate, out guests, out revenue, out net);
            StringAssert.Contains("15", guests);
            StringAssert.Contains("guest", guests);
            StringAssert.StartsWith("$", revenue);
            StringAssert.Contains("-", revenue);
            StringAssert.StartsWith("$", net);
            Assert.LessOrEqual(guests.Length, 14);
            Assert.LessOrEqual(revenue.Length, 16);
            Assert.LessOrEqual(net.Length, 16);

            // Net alt ucu eksiyse aralık "to" ile yazılır; "-" ayırıcı eksiyle karışmaz
            // (oyunda "-$19-$92" çıkıyordu).
            var thin = new TonightEstimate
            {
                Customers = 4,
                LowRevenue = 43,
                HighRevenue = 154,
                LowNet = -19,
                HighNet = 92,
                FixedExpenses = 62
            };
            thin.HasActiveTables = true;
            PlanPanelController.FormatEstimateChips(thin, out guests, out revenue, out net);
            Assert.AreEqual("$43-$154", revenue);
            Assert.AreEqual("-$19 to $92", net);

            // Masa yokken tahmin çipleri sıfır/fixed gösterir, boş kalmaz.
            var empty = new TonightEstimate { FixedExpenses = 20 };
            PlanPanelController.FormatEstimateChips(empty, out guests, out revenue, out net);
            Assert.AreEqual("0 guests", guests);
            Assert.AreEqual("$0", revenue);
            Assert.AreEqual("-$20", net);

            // Üç eşit madalyon karosu (156 px) tek satıra 8 px aralıkla sığar.
            float total = 0f;
            for (int i = 0; i < BuildCatalogRules.StatChipCount; i++)
            {
                float x;
                float y;
                float width;
                BuildCatalogRules.StatChipRect(i, out x, out y, out width);
                Assert.AreEqual(BuildCatalogRules.StatRowTop, y, 0.01f);
                Assert.AreEqual(156f, width, 0.01f);
                Assert.GreaterOrEqual(x, -0.01f);
                Assert.LessOrEqual(x + width,
                    BuildCatalogRules.PanelInnerWidth + 0.01f,
                    "istatistik karosu " + i + " panel içinde kalır");
                total += width;
                if (i > 0)
                {
                    float previousX;
                    float previousY;
                    float previousWidth;
                    BuildCatalogRules.StatChipRect(i - 1, out previousX, out previousY, out previousWidth);
                    Assert.AreEqual(previousX + previousWidth + BuildCatalogRules.StatChipGap, x, 0.01f);
                }
            }
            Assert.AreEqual(3f * 156f, total, 0.01f);
            Assert.AreEqual(8f, BuildCatalogRules.StatChipGap, 0.01f);
            float rowBottom = BuildCatalogRules.StatRowTop + BuildCatalogRules.StatChipHeight;
            Assert.LessOrEqual(rowBottom, BuildCatalogRules.FixedCostsTop,
                "HCI18-20 sabit gider satırı istatistik karolarına binmez");
            Assert.LessOrEqual(BuildCatalogRules.FixedCostsTop + BuildCatalogRules.FixedCostsHeight,
                BuildCatalogRules.ContextRowTop, "sabit gider satırı bağlam satırına binmez");
            Assert.GreaterOrEqual(BuildCatalogRules.FixedCostsFontSize, 14f, "sabit gider dökümü okunur boyut");
            Assert.LessOrEqual(rowBottom, BuildCatalogRules.ContextRowTop, "istatistik satırı bağlam satırına binmez");
            Assert.LessOrEqual(BuildCatalogRules.ContextRowTop + BuildCatalogRules.ContextRowHeight,
                BuildCatalogRules.StatusHeight, "bağlam satırı durum bölgesinin içinde kalır");
        }

        [Test]
        public void StatusCardHoldsBadgesAndTabsStayBelowIt()
        {
            Assert.GreaterOrEqual(BuildCatalogRules.StatusHeight, 180f,
                "üç satır hazırlık + istatistik + bağlam şeridi için bölge yeterince yüksek");
            Assert.LessOrEqual(BuildCatalogRules.StatusTop + BuildCatalogRules.StatusHeight,
                BuildCatalogRules.PrimaryTabsTop, "durum bölgesi sekme bandına binmez");
            Assert.LessOrEqual(BuildCatalogRules.ViewportTop + BuildCatalogRules.ViewportHeight,
                BuildCatalogRules.FooterTop, "kart alanı alt satıra binmez");
            Assert.LessOrEqual(BuildCatalogRules.FooterTop + BuildCatalogRules.FooterHeight,
                BuildCatalogRules.PanelHeight - 4f, "QUALITY/CANCEL alt satırı panel içinde kalır");
            // İki kart satırı + 4 px maske payı görünür alana tam sığar.
            float gridBottom = BuildCatalogRules.ViewportTop + 4f + BuildCatalogRules.GridHeight(4);
            Assert.LessOrEqual(gridBottom, BuildCatalogRules.ViewportTop + BuildCatalogRules.ViewportHeight + 0.01f);
            Assert.LessOrEqual(gridBottom, BuildCatalogRules.FooterTop + 0.01f);
            Assert.AreEqual(BuildCatalogRules.ViewportTop + BuildCatalogRules.ViewportHeight, gridBottom, 0.01f);
            // Tipografi alt sınırları (15 px; başlık/değer 18-28 px).
            Assert.GreaterOrEqual(BuildCatalogRules.ChipLabelFontSize, 15f);
            Assert.GreaterOrEqual(BuildCatalogRules.StatValueFontSize, 18f);
            Assert.LessOrEqual(BuildCatalogRules.StatValueFontSize, 20f);
            Assert.GreaterOrEqual(BuildCatalogRules.StatLabelFontSize, 15f);
            Assert.GreaterOrEqual(BuildCatalogRules.ContextFontSize, 15f);
            Assert.GreaterOrEqual(BuildCatalogRules.ContextChipFontSize, 15f);
            Assert.That(BuildCatalogRules.HeaderTitleFontSize, Is.InRange(26f, 28f));
            // Hazırlık karosu renkleri: tamam #E8F4EA, uyarı #FFF3DC; ince çerçeve yok.
            var okChip = PlanPanelSkin.ReadinessTileColor(true);
            var warnChip = PlanPanelSkin.ReadinessTileColor(false);
            Assert.AreEqual(UiTheme.Hex("E8F4EA"), okChip);
            Assert.AreEqual(UiTheme.Hex("FFF3DC"), warnChip);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.ReadinessInk, okChip), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.ReadinessInk, warnChip), 4.5f);
            // Madalyonlar üzerindeki beyaz ikon ≥3:1 (grafik kontrastı).
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(Color.white, PlanPanelSkin.ReadinessMedalColor(true)), 3f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(Color.white, PlanPanelSkin.ReadinessMedalColor(false)), 3f);
            // İstatistik karoları: pastel zemin + doygun madalyon + okunur değer/etiket.
            for (int i = 0; i < 3; i++)
            {
                Color back = PlanPanelSkin.StatBackColor(i);
                Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.InkNavy, back), 4.5f);
                Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.StatLabelColor(i), back), 4.5f);
                Assert.GreaterOrEqual(UiTheme.ContrastRatio(Color.white, PlanPanelSkin.StatMedalColor(i)), 3f);
            }
            // Seçili eşya şeridi: krem metin lacivert üstünde, lacivert metin altın çipte.
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.ContextText, PlanPanelSkin.ContextStrip), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.ContextChipInk, PlanPanelSkin.ContextChip), 4.5f);
            // Sekme metinleri krem/altın zemin üstünde okunur.
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.TabInk, PlanPanelSkin.TabUnselected), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.TabInk, PlanPanelSkin.TabSelected), 4.5f);
        }

        [Test]
        public void ItemTypeBadge_SeparatesTablesSlotsBarAndDecor()
        {
            Assert.AreEqual("TABLE", PlanPanelController.ItemTypeBadge(new ItemDefinitionData
            {
                Category = ItemCategory.Game, IsMachine = false
            }));
            Assert.AreEqual("SLOT", PlanPanelController.ItemTypeBadge(new ItemDefinitionData
            {
                Category = ItemCategory.Game, IsMachine = true
            }));
            Assert.AreEqual("BAR", PlanPanelController.ItemTypeBadge(new ItemDefinitionData
            {
                Category = ItemCategory.Service
            }));
            Assert.AreEqual("DECOR", PlanPanelController.ItemTypeBadge(new ItemDefinitionData
            {
                Category = ItemCategory.Decor
            }));
            Assert.AreEqual("SECURITY", PlanPanelController.ItemTypeBadge(new ItemDefinitionData
            {
                Category = ItemCategory.Security
            }));
            // Rozet kartın sağ üstünde kalır ve vitrinin içinden taşmaz.
            Assert.GreaterOrEqual(BuildCatalogRules.CardBadgeHeight, 18f);
            Assert.AreEqual(16f, BuildCatalogRules.CardBadgeFontSize, 0.01f);
            Assert.LessOrEqual(BuildCatalogRules.CardBadgeMaxWidth, 124f);
            Assert.Greater(BuildCatalogRules.CardBadgeMaxWidth, BuildCatalogRules.CardBadgeHeight);
            Assert.LessOrEqual(BuildCatalogRules.CardBadgeTop + BuildCatalogRules.CardBadgeHeight,
                BuildCatalogRules.CardShowcaseTop + BuildCatalogRules.CardShowcaseHeight,
                "rozet vitrin alanının içinde kalır");
            Assert.AreEqual(4f, BuildCatalogRules.CardLiftPixels, 0.01f, "hover'da 4 px kalkma");
            Assert.That(BuildCatalogRules.CardLiftPixels, Is.InRange(2f, 4f));
            Assert.That(PlanPanelSkin.CardPressScale, Is.InRange(0.94f, 0.98f));
        }

        [Test]
        public void ObjectivesCard_RowsAreTallerWithIconAndKeepCardHeight()
        {
            // UI-G3: satır 36 px (ikon 22 + metin 17 + ilerleme çubuğu) — kart
            // yüksekliği 166 px'te kalır, EVENT LOG (300) ve sokak ipucu kaymaz.
            Assert.AreEqual(36f, HudLayout.ObjectivesRowHeight, 0.01f);
            Assert.GreaterOrEqual(HudLayout.ObjectivesRowHeight, 32f);
            float cardHeight = HudLayout.ObjectivesHeight(HudLayout.ObjectivesMaxRows);
            Assert.AreEqual(166f, cardHeight, 0.01f);
            Assert.LessOrEqual(cardHeight, HudLayout.ObjectivesMaxHeight);
            Assert.LessOrEqual(HudLayout.ObjectivesTop + cardHeight, 300f,
                "OBJECTIVES kartı EVENT LOG kartına binmez");
            Assert.GreaterOrEqual(HudLayout.ObjectivesRowFontSize, 18f);
            Assert.GreaterOrEqual(HudLayout.ObjectivesRowFontSizeMin, 16f);
            Assert.GreaterOrEqual(HudLayout.ObjectivesTitleFontSize, 18f);
            Assert.GreaterOrEqual(HudLayout.ObjectivesIconSize, 22f);

            // Satır içi yerleşim: metin ikonun sağında, bar metnin altında, tik sağda.
            Assert.Greater(HudLayout.ObjectivesTextLeft, HudLayout.ObjectivesIconSize);
            float rowInner = HudLayout.ObjectivesWidth - HudLayout.ObjectivesPadding * 2f;
            Assert.Greater(rowInner, HudLayout.ObjectivesTextLeft + HudLayout.ObjectivesTickSize);
            float textBottom = HudLayout.ObjectivesRowTextHeight;
            float barTop = 25f;
            Assert.GreaterOrEqual(barTop, textBottom, "ilerleme çubuğu metnin altında");
            Assert.LessOrEqual(barTop + HudLayout.ObjectivesRowBarHeight,
                HudLayout.ObjectivesRowHeight - 2f, "bar satırın içinde kalır");
            // Üç satır + başlık kartın içine sığar.
            float rowsBottom = 40f + HudLayout.ObjectivesMaxRows * HudLayout.ObjectivesRowHeight;
            Assert.LessOrEqual(rowsBottom, cardHeight - HudLayout.ObjectivesPadding);
            Assert.Less(HudLayout.ObjectivesContentInset, HudLayout.ObjectivesWidth * 0.5f);
        }

        [Test]
        public void ObjectiveProgress_ParsesCashCountAndCompletedRows()
        {
            float fraction;
            bool complete;
            Assert.IsTrue(UiGameBits.TryObjectiveProgress("$188 / $500 · $312 to go", out fraction, out complete));
            Assert.AreEqual(0.376f, fraction, 0.01f);
            Assert.IsFalse(complete);

            Assert.IsTrue(UiGameBits.TryObjectiveProgress("$1,440/500", out fraction, out complete));
            Assert.AreEqual(1f, fraction, 0.01f);
            Assert.IsTrue(complete);

            Assert.IsTrue(UiGameBits.TryObjectiveProgress("Clean Getaway 0/3", out fraction, out complete));
            Assert.AreEqual(0f, fraction, 0.001f);
            Assert.IsFalse(complete);

            Assert.IsTrue(UiGameBits.TryObjectiveProgress("Back Room Owner 1/1", out fraction, out complete));
            Assert.IsTrue(complete);

            Assert.IsTrue(UiGameBits.TryObjectiveProgress("$1,440 / $500 · OPEN", out fraction, out complete));
            Assert.IsTrue(complete);

            // İki sayı yoksa ilerleme çizilmez (bar gizli kalır).
            Assert.IsFalse(UiGameBits.TryObjectiveProgress("First venue: $1,712 to go", out fraction, out complete));
            Assert.IsFalse(complete);
            Assert.IsFalse(UiGameBits.TryObjectiveProgress("", out fraction, out complete));
        }

        [Test]
        public void ObjectiveIcons_MatchGoalKind()
        {
            Assert.AreEqual(UiGameBits.UiGameIcon.Mask, UiGameBits.ObjectiveIconFor("Clean Getaway 0/3"));
            Assert.AreEqual(UiGameBits.UiGameIcon.Bag, UiGameBits.ObjectiveIconFor("$188 / $500 to go"));
            Assert.AreEqual(UiGameBits.UiGameIcon.Building, UiGameBits.ObjectiveIconFor("First venue: $1,712 to go"));
            Assert.AreEqual(UiGameBits.UiGameIcon.Star, UiGameBits.ObjectiveIconFor("Big Night 588/$1,000"));
            Assert.AreEqual(UiGameBits.UiGameIcon.Trash, UiGameBits.ObjectiveIconFor("2 piles to clean"));
            Assert.AreEqual(UiGameBits.UiGameIcon.Staff, UiGameBits.ObjectiveIconFor("Dealer assigned"));
            Assert.AreEqual(UiGameBits.UiGameIcon.Star, UiGameBits.ObjectiveIconFor(null));
        }

        [Test]
        public void ToastIcons_FollowClassifiedKind()
        {
            Assert.AreEqual(UiGameBits.UiGameIcon.Check, UiGameBits.ToastIcon(ToastKind.Success));
            Assert.AreEqual(UiGameBits.UiGameIcon.Info, UiGameBits.ToastIcon(ToastKind.Info));
            Assert.AreEqual(UiGameBits.UiGameIcon.Warning, UiGameBits.ToastIcon(ToastKind.Warning));
            Assert.AreEqual(UiGameBits.UiGameIcon.Error, UiGameBits.ToastIcon(ToastKind.Error));

            // Metinden tür sınıflaması ikonla tutarlı: başarı tik, hata x, uyarı !.
            Assert.AreEqual(UiGameBits.UiGameIcon.Check,
                UiGameBits.ToastIcon(ToastView.Classify("Placed Blackjack Table.")));
            Assert.AreEqual(UiGameBits.UiGameIcon.Error,
                UiGameBits.ToastIcon(ToastView.Classify("Not enough cash for a bribe step.")));
            Assert.AreEqual(UiGameBits.UiGameIcon.Error,
                UiGameBits.ToastIcon(ToastView.Classify("Could not hire this candidate.")));
            Assert.AreEqual(UiGameBits.UiGameIcon.Warning,
                UiGameBits.ToastIcon(ToastView.Classify("Warning: power limit reached")));
            Assert.AreEqual(UiGameBits.UiGameIcon.Check,
                UiGameBits.ToastIcon(ToastView.Classify("Trash cleared.")));
            Assert.AreEqual(UiGameBits.UiGameIcon.Check,
                UiGameBits.ToastIcon(ToastView.Classify("Hired.")));

            // Madalyon renkleri krem kart üstünde okunur (kontrast ≥ 3:1 büyük ikon).
            ToastKind[] kinds = { ToastKind.Success, ToastKind.Info, ToastKind.Warning, ToastKind.Error };
            for (int i = 0; i < kinds.Length; i++)
            {
                Color medal = UiGameBits.ToastMedalColor(kinds[i]);
                float contrast = UiTheme.ContrastRatio(medal, UiTheme.Cream100);
                Assert.GreaterOrEqual(contrast, 3f, kinds[i] + " madalyonu krem üstünde ayrışır");
            }
            // Her satırda 26-28 px madalyon + 48 px metin başlangıcı + altın çizgi.
            Assert.GreaterOrEqual(HudLayout.ToastIconSize, 26f);
            Assert.LessOrEqual(HudLayout.ToastIconSize, 32f);
            Assert.GreaterOrEqual(HudLayout.ToastTextLeft,
                HudLayout.ToastIconLeft + HudLayout.ToastIconSize + 4f);
            Assert.Greater(HudLayout.ToastAccentWidth, 0f);
            Assert.AreEqual(18f, HudLayout.ToastRowFontSize, 0.01f);
        }

        [Test]
        public void CompactChipLabel_CutsLongVenueNames()
        {
            Assert.AreEqual("Back Room", BuildCatalogRules.CompactChipLabel("Back Room", 16));
            string longName = "The Grand Palace Lounge & Casino";
            string cut = BuildCatalogRules.CompactChipLabel(longName, 16);
            Assert.LessOrEqual(cut.Length, 17, "kırpılan etiket 16 karakter + ellipsis");
            StringAssert.EndsWith("…", cut);
            Assert.IsFalse(cut.Contains("  "));
        }
    }
}
