using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// FIX-16 (r10): rapor NET renkleri + kasa mutabakati, siralama bos durum
    /// kompozisyonu (gercek rakip adlari, gri bar yok, >=16 px, kontrast) ve
    /// tier zemin eslemesi + tier3 varsayilan dekor onizlemesi.
    /// </summary>
    [TestFixture]
    public class Fix16ReportRankingTierTests
    {
        private static void AssertContrast(Color fg, Color bg, float min, string label)
        {
            float ratio = UiTheme.ContrastRatio(fg, bg);
            Assert.GreaterOrEqual(ratio, min, label + " kontrast " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        // ------------------------------------------------------------
        // 1. Rapor: NET LOSS rengi + kasa mutabakati
        // ------------------------------------------------------------

        [Test]
        public void NetResult_NegativeIsRed_PositiveIsGreen_ZeroIsNeutral()
        {
            Assert.AreEqual(UiTheme.ModalDanger, NightReportPanel.NetResultTextColor(-25));
            Assert.AreEqual(UiTheme.ModalSuccess, NightReportPanel.NetResultTextColor(75));
            Assert.AreEqual(NightReportPanel.NetNeutralTextColor, NightReportPanel.NetResultTextColor(0));
            Assert.AreNotEqual(UiTheme.ModalSuccess, NightReportPanel.NetResultTextColor(-25));
            Assert.AreNotEqual(NightReportPanel.NetLossSurfaceColor, NightReportPanel.NetProfitSurfaceColor);
            Assert.AreEqual(NightReportPanel.NetLossSurfaceColor, NightReportPanel.NetResultSurfaceColor(-25));
            Assert.AreEqual(NightReportPanel.NetProfitSurfaceColor, NightReportPanel.NetResultSurfaceColor(75));
            Assert.AreEqual(NightReportPanel.NetNeutralSurfaceColor, NightReportPanel.NetResultSurfaceColor(0));

            Assert.AreEqual("NET PROFIT", NightReportPanel.NetResultLabel(75, "NET PROFIT", "NET LOSS"));
            Assert.AreEqual("NET LOSS", NightReportPanel.NetResultLabel(-25, "NET PROFIT", "NET LOSS"));
            Assert.AreEqual("BREAK EVEN", NightReportPanel.NetResultLabel(0, "NET PROFIT", "NET LOSS"));
        }

        [Test]
        public void NetResult_TextAndSurfaceContrastAtLeast4Point5()
        {
            AssertContrast(NightReportPanel.NetResultTextColor(-25), NightReportPanel.NetResultSurfaceColor(-25), 4.5f, "NET LOSS");
            AssertContrast(NightReportPanel.NetResultLabelColor(-25), NightReportPanel.NetResultSurfaceColor(-25), 4.5f, "NET LOSS etiketi");
            AssertContrast(NightReportPanel.NetResultTextColor(75), NightReportPanel.NetResultSurfaceColor(75), 4.5f, "NET PROFIT");
            AssertContrast(NightReportPanel.NetResultTextColor(0), NightReportPanel.NetResultSurfaceColor(0), 4.5f, "BREAK EVEN");
            AssertContrast(NightReportPanel.NetResultBorderColor(-25), NightReportPanel.NetLossSurfaceColor, 1.5f, "kayip cercevesi");
        }

        [Test]
        public void ReportTotalCash_MatchesHudLedgerAndFinalSnapshot()
        {
            const int opening = 200;
            const int net = -25;
            var state = new GameState();
            state.Resources.Cash = opening + net; // ledger sonucu
            var report = new NightReport { NetProfit = net, CashAfter = state.Resources.Cash };

            Assert.AreEqual("Total Cash: $175", NightReportPanel.FormatTotalCash(report.CashAfter));
            Assert.IsTrue(NightReportPanel.MatchesReportCash(state, report.CashAfter));
            Assert.AreEqual(report.CashAfter, NightReportPanel.ResolveHudCash(state, report.CashAfter),
                "HUD kasa degeri rapor Total Cash ile ayni");
            Assert.AreEqual("Total Cash: $175",
                NightReportPanel.FormatTotalCash(report.CashAfter));
            Assert.AreEqual(NightReportPanel.FormatTotalCash(state.Resources.Cash),
                NightReportPanel.TotalCashPrefix + HudTextFormatter.FormatCash(state.Resources.Cash));

            // HUD animasyonu ara deger gosterse bile raporun kesin son degeri esas alinir.
            state.Resources.Cash = 183;
            Assert.IsFalse(NightReportPanel.MatchesReportCash(state, report.CashAfter));
            Assert.AreEqual(175, NightReportPanel.ResolveHudCash(state, report.CashAfter));

            // Sokak raporu ayni bicim.
            var street = new StreetNightReport { NetChangeTonight = net, CashAfter = 175 };
            Assert.AreEqual("Total Cash: $175", NightReportPanel.FormatTotalCash(street.CashAfter));
            Assert.AreEqual("NET LOSS", NightReportPanel.NetResultLabel(street.NetChangeTonight, "NET PROFIT", "NET LOSS"));
        }

        // ------------------------------------------------------------
        // 2. Siralama bos durumu
        // ------------------------------------------------------------

        [Test]
        public void RankingEmptyState_UsesRequiredTitleAndTitleFontSizes()
        {
            Assert.AreEqual("First ranking table opens on Night 7", RankingPanel.EmptyTitleText);
            string night8 = RankingPanel.EmptySubtitleFor(8, 7, false);
            Assert.That(night8.Length, Is.GreaterThan(10));
            StringAssert.Contains("weekly", night8);
            StringAssert.Contains("night 7", RankingPanel.EmptySubtitleFor(3, 7, false));
            StringAssert.Contains("Posted Night 7", RankingPanel.EmptySubtitleFor(8, 7, 7, true));

            Assert.That(RankingPanel.EmptyMinFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.EmptyTitleFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.EmptySubtitleFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.EmptyTableHeaderFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.EmptyTableColumnFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.EmptyTableRankFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.EmptyTableValueFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.EmptyVenueNameFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.EmptyTipFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.BadgeFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.AreEqual("CityLeaderboardCard", RankingPanel.BackgroundLeaderboardNodeName);
        }

        [Test]
        public void RankingEmptyState_PreviewRowsUseRealRivalNamesAndNoBlankBars()
        {
            var state = new GameState { NightNumber = 8 };
            state.Player.DisplayName = "Lucky Tony";
            state.Resources.Cash = 3000;
            RivalDefaults.EnsureDefaultRivals(state);

            List<RankingPanel.RankingPreviewRow> rows = RankingPanel.BuildPreviewRows(state, null, RankingPanel.EmptyTableRowCount);
            Assert.AreEqual(RankingPanel.EmptyTableRowCount, rows.Count);
            bool hasGolden = false, hasVelvet = false, hasHarbor = false, hasPlayer = false;
            for (int i = 0; i < rows.Count; i++)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(rows[i].Name), "satir " + i + " ad bos olamaz");
                Assert.AreEqual("#" + (i + 1), rows[i].RankText);
                Assert.That(rows[i].Name.Length, Is.GreaterThan(1));
                StringAssert.StartsWith("$", rows[i].Value);
                StringAssert.EndsWith("/wk", rows[i].Weekly);
                if (rows[i].Name == "Golden Palace") hasGolden = true;
                if (rows[i].Name == "Velvet Club") hasVelvet = true;
                if (rows[i].Name == "Harbor Coffee") hasHarbor = true;
                if (rows[i].Name == "Lucky Tony (YOU)" && rows[i].IsPlayer) hasPlayer = true;
            }
            Assert.IsTrue(hasGolden && hasVelvet && hasHarbor && hasPlayer, "gercek rakip adlari + oyuncu");
            Assert.IsFalse(rows[0].HasData == false, "ilk satir canli veri");

            // Veri yoksa gri bar yerine acik "—" placeholder.
            var empty = new GameState { NightNumber = 2 };
            List<RankingPanel.RankingPreviewRow> fallback = RankingPanel.BuildPreviewRows(empty, null, 4);
            Assert.AreEqual(4, fallback.Count);
            bool hasDash = false;
            for (int i = 0; i < fallback.Count; i++)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(fallback[i].Name));
                if (fallback[i].Name == "—") hasDash = true;
            }
            Assert.IsTrue(hasDash);
        }

        [Test]
        public void RankingEmptyState_ColorsContrastOnSurfaces()
        {
            AssertContrast(RankingPanel.EmptyTitleColor, UiTheme.Navy700, 4.5f, "baslik");
            AssertContrast(RankingPanel.EmptyBodyColor, UiTheme.Navy700, 4.5f, "alt baslik");
            AssertContrast(RankingPanel.EmptyVenueNameColor, RankingPanel.EmptyTableRowSurface, 7f, "mekan adi");
            AssertContrast(RankingPanel.EmptyPlayerNameColor, RankingPanel.EmptyTableSurface, 4.5f, "oyuncu adi");
            AssertContrast(UiTheme.Light100, RankingPanel.EmptyTableRowSurface, 7f, "deger");
            AssertContrast(UiTheme.Light400, RankingPanel.EmptyTableSurface, 4.5f, "kolon basligi");
            AssertContrast(UiTheme.Gold400, RankingPanel.EmptyTableRowSurface, 4.5f, "rank");
            AssertContrast(UiTheme.Light100, UiTheme.Navy700, 7f, "ipucu");
        }

        // ------------------------------------------------------------
        // 3. Tier zemin eslemesi + tier3 dekor onizlemesi
        // ------------------------------------------------------------

        [Test]
        public void TierFloorMapping_IsTierIdentifiedAndTier3NeverUsesBlueTile()
        {
            // Tier1 eski esleme birebir korunur.
            Assert.AreEqual(RoomTileSet.FloorWood, RoomTileSet.FloorFileName(RoomKind.MainHall));
            Assert.AreEqual(RoomTileSet.FloorWood, RoomTileSet.FloorFileName(RoomKind.MainHall, 1));
            Assert.AreEqual(RoomTileSet.FloorTile, RoomTileSet.FloorFileName(RoomKind.SlotSalon));
            Assert.AreEqual(RoomTileSet.FloorCarpet, RoomTileSet.FloorFileName(RoomKind.VipRoom));
            Assert.AreEqual(RoomTileSet.FloorConcrete, RoomTileSet.FloorFileName(RoomKind.CashOffice));

            // Tier2: mor/koyu kulup kimligi.
            Assert.AreEqual(RoomTileSet.FloorTile, RoomTileSet.FloorFileName(RoomKind.MainHall, 2));
            Assert.AreEqual(RoomTileSet.FloorTile, RoomTileSet.FloorFileName(RoomKind.SlotSalon, 2));
            Assert.AreEqual(RoomTileSet.FloorCarpet, RoomTileSet.FloorFileName(RoomKind.VipRoom, 2));
            Assert.AreEqual(RoomTileSet.FloorWood, RoomTileSet.FloorFileName(RoomKind.Bar, 2));
            uint purpleTint = RoomTileSet.FloorTintRgb(RoomKind.MainHall, 2);
            int pr = (int)((purpleTint >> 16) & 0xFF);
            int pg = (int)((purpleTint >> 8) & 0xFF);
            int pb = (int)(purpleTint & 0xFF);
            Assert.Greater(pb, pg, "tier2 zemin mor tonlu");
            Assert.Greater(pr, pg, "tier2 zemin mor tonlu");
            Assert.AreEqual(0xFFFFFFu, RoomTileSet.FloorTintRgb(RoomKind.MainHall, 1));

            // Tier3: altin/kirmizi hali; mavi-beyaz karo hicbir odada yok.
            RoomKind[] kinds = (RoomKind[])System.Enum.GetValues(typeof(RoomKind));
            for (int i = 0; i < kinds.Length; i++)
            {
                if (kinds[i] == RoomKind.None) continue;
                string tier3 = RoomTileSet.FloorFileName(kinds[i], 3);
                Assert.AreNotEqual(RoomTileSet.FloorTile, tier3, "tier3 " + kinds[i] + " mavi karo kullanmamali");
                Assert.IsTrue(RoomTileSet.IsKnownFloorFileName(tier3), "bilinen zemin " + kinds[i]);
            }
            Assert.AreEqual(RoomTileSet.FloorCarpet, RoomTileSet.FloorFileName(RoomKind.MainHall, 3));
            Assert.AreEqual(RoomTileSet.FloorCarpet, RoomTileSet.FloorFileName(RoomKind.Stage, 3));
            Assert.AreEqual(RoomTileSet.FloorCarpet, RoomTileSet.FloorFileName(RoomKind.VipRoom, 3));
            Assert.AreEqual(RoomTileSet.FloorCarpet, RoomTileSet.FloorFileName(RoomKind.SlotSalon, 3));
            Assert.AreEqual(RoomTileSet.FloorWood, RoomTileSet.FloorFileName(RoomKind.Bar, 3));
        }

        [Test]
        public void Tier3DefaultDecor_ContainsStageBarChandelierInsideRooms()
        {
            Tier3DecorSpec[] decor = VenueLayoutDefaults.Tier3DefaultDecor();
            Assert.That(decor.Length, Is.GreaterThanOrEqualTo(5));
            var keys = new HashSet<string>();
            for (int i = 0; i < decor.Length; i++)
            {
                keys.Add(decor[i].SpriteKey);
                RoomLayout room;
                Assert.IsTrue(VenueLayoutDefaults.TryGetRoomLayout(VenueTier.Tier3, decor[i].Room, out room),
                    "oda tier3 layout'ta " + decor[i].Room);
                int w = decor[i].WidthCells > 0 ? decor[i].WidthCells : 1;
                int h = decor[i].HeightCells > 0 ? decor[i].HeightCells : 1;
                Assert.GreaterOrEqual(decor[i].GridX, 0, decor[i].SpriteKey + " x");
                Assert.GreaterOrEqual(decor[i].GridY, 0, decor[i].SpriteKey + " y");
                Assert.LessOrEqual(decor[i].GridX + w, room.Width, decor[i].SpriteKey + " tasma x");
                Assert.LessOrEqual(decor[i].GridY + h, room.Height, decor[i].SpriteKey + " tasma y");
                Assert.Greater(decor[i].Scale, 0f);
            }
            Assert.IsTrue(keys.Contains(VenueLayoutDefaults.Tier3StageSprite), "sahne platformu");
            Assert.IsTrue(keys.Contains(VenueLayoutDefaults.Tier3BarCounterSprite), "bar tezgahi");
            Assert.IsTrue(keys.Contains(VenueLayoutDefaults.Tier3ChandelierSprite), "avize");
            Assert.IsTrue(keys.Contains(VenueLayoutDefaults.Tier3VipTableSprite), "VIP masa");
            Assert.GreaterOrEqual(VenueLayoutDefaults.Tier3DefaultDecorFor(RoomKind.Stage).Count, 1);
            Assert.GreaterOrEqual(VenueLayoutDefaults.Tier3DefaultDecorFor(RoomKind.Bar).Count, 2);
            Assert.GreaterOrEqual(VenueLayoutDefaults.Tier3DefaultDecorFor(RoomKind.VipRoom).Count, 2);
            Assert.AreEqual(0, VenueLayoutDefaults.Tier3DefaultDecorFor(RoomKind.MainHall).Count);
        }
    }
}
