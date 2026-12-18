using System.Collections.Generic;
using System.Reflection;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.Tests.Fakes;
using HouseEdge.Tests.WP2;
using HouseEdge.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace HouseEdge.Tests.RP3
{
    /// <summary>
    /// FIX-24 (BUG-R11-07): zarar raporunda EXPENSES sütununda Wages satırı
    /// düşüyordu. Nakit yetmeyince maaş ödenmez (Expenses.Wages = 0) ama
    /// WagesDue > 0'dır; rapor satır seti kâr raporuyla aynı kalır, toplamlar
    /// ve NET = gelir − gider mutabakatı korunur. Grafik renk/boşluk davranışı
    /// da burada sabitlenir.
    /// </summary>
    [TestFixture]
    public class Fix24ReportWagesTests
    {
        private static NightReport LossNightPaidWages()
        {
            // 12b'nin kâr/zarar aynası ama maaşlar ödenmiş varyant.
            var report = new NightReport
            {
                NightNumber = 3,
                GrossGamingRevenue = 669,
                Expenses = new ExpenseBreakdown { Rent = 20, Wages = 142, Electricity = 15 },
                WagesDue = 142,
                OtherCashDelta = -40000
            };
            report.NetProfit = 669 - (20 + 142 + 15 + 40000);
            return report;
        }

        private static NightReport LossNightUnpaidWages()
        {
            // 12b_loss karesi: -$40,000 debug gideri gece içi; nakit eksiye
            // düştüğü için maaş ödenmez (Expenses.Wages=0) ama personelin
            // maaş borcu 142 (WagesDue) vardır.
            var report = new NightReport
            {
                NightNumber = 3,
                GrossGamingRevenue = 669,
                Expenses = new ExpenseBreakdown { Rent = 20, Wages = 0, Electricity = 15 },
                WagesDue = 142,
                OtherCashDelta = -40000
            };
            report.NetProfit = 669 - (20 + 0 + 15 + 40000);
            return report;
        }

        [Test]
        public void LossNight_WithPaidWages_ListsAllExpenseRows_AndTotalsReconcile()
        {
            NightReport report = LossNightPaidWages();
            List<NightReportPanel.ReportRow> income = NightReportPanel.BuildIncomeRows(report);
            List<NightReportPanel.ReportRow> expenses = NightReportPanel.BuildExpenseRows(report);

            Assert.IsTrue(expenses.Exists(r => r.Label == "Wages" && r.Value == "-$142" && r.Amount == 142),
                "zarar gecesinde Wages satırı ve tutarı görünmeli");
            int totalExpenses = NightReportPanel.SumAmounts(expenses);
            Assert.AreEqual(40177, totalExpenses);
            Assert.AreEqual(-39508, report.NetProfit);
            Assert.AreEqual(report.NetProfit, NightReportPanel.SumAmounts(income) - totalExpenses,
                "NET = gelir − gider");
            StringAssert.Contains("Wages: -$142", NightReportPanel.FormatVenueReport(report));
        }

        [Test]
        public void LossNight_UnpaidWages_WagesRowStillListed_TotalsStayReconciled()
        {
            NightReport report = LossNightUnpaidWages();
            List<NightReportPanel.ReportRow> income = NightReportPanel.BuildIncomeRows(report);
            List<NightReportPanel.ReportRow> expenses = NightReportPanel.BuildExpenseRows(report);

            int wagesIndex = expenses.FindIndex(r => r.Label == "Wages (unpaid)");
            Assert.GreaterOrEqual(wagesIndex, 0, "maaş borcu varken Wages satırı düşmemeli");
            // Sıra: Rent, Wages, Electricity, Other cash (kâr raporuyla aynı şema).
            Assert.AreEqual("Rent", expenses[0].Label);
            Assert.AreEqual("Wages (unpaid)", expenses[1].Label);
            Assert.AreEqual("Electricity", expenses[2].Label);
            Assert.AreEqual("Other cash", expenses[3].Label);
            Assert.AreEqual(0, expenses[wagesIndex].Amount, "ödenmeyen maaş gider toplamına yazılmaz");
            Assert.AreEqual("$0", expenses[wagesIndex].Value);

            int totalIncome = NightReportPanel.SumAmounts(income);
            int totalExpenses = NightReportPanel.SumAmounts(expenses);
            Assert.AreEqual(669, totalIncome);
            Assert.AreEqual(40035, totalExpenses);
            Assert.AreEqual(report.NetProfit, totalIncome - totalExpenses, "NET = gelir − gider");
            Assert.AreEqual(-39366, report.NetProfit);

            string body = NightReportPanel.FormatVenueReport(report);
            StringAssert.Contains("Wages (unpaid): $0", body);
            // Ödenmeyen maaş rapordaki notlarda açıkça yazar.
            string notes = NightReportPanel.FormatReportNotes(report, FakeContentCatalog.CreateEmpty(), new GameState());
            StringAssert.Contains("Unpaid wages (carried): -$142", notes);
        }

        [Test]
        public void ProfitAndLossReports_ShareSameExpenseRowSet()
        {
            var profit = new NightReport
            {
                GrossGamingRevenue = 744,
                Expenses = new ExpenseBreakdown { Rent = 20, Wages = 142, Electricity = 15 },
                WagesDue = 142,
                OtherCashDelta = -75
            };
            profit.NetProfit = 492;
            List<NightReportPanel.ReportRow> profitRows = NightReportPanel.BuildExpenseRows(profit);
            List<NightReportPanel.ReportRow> lossRows = NightReportPanel.BuildExpenseRows(LossNightPaidWages());

            CollectionAssert.AreEqual(Labels(profitRows), Labels(lossRows));
            CollectionAssert.AreEqual(new[] { "Rent", "Wages", "Electricity", "Other cash" }, Labels(lossRows));

            // Ödenmeyen varyantta da çekirdek şema aynı; Wages $0 ile yerinde.
            List<NightReportPanel.ReportRow> unpaidRows = NightReportPanel.BuildExpenseRows(LossNightUnpaidWages());
            CollectionAssert.AreEqual(new[] { "Rent", "Wages (unpaid)", "Electricity", "Other cash" }, Labels(unpaidRows));
        }

        private static string[] Labels(List<NightReportPanel.ReportRow> rows)
        {
            var labels = new string[rows.Count];
            for (int i = 0; i < rows.Count; i++) labels[i] = rows[i].Label;
            return labels;
        }

        [Test]
        public void Simulator_PopulatesWagesDue_WhenStaffCannotBePaid()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            state.Resources.Cash = 0;
            state.Staff[0].WagePerNight = 500;
            state.Staff[1].WagePerNight = 500;

            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);

            Assert.AreEqual(0, report.Expenses.Wages, "nakit yetmeyince ödenen maaş 0 (mevcut kural)");
            Assert.AreEqual(1000, report.WagesDue, "maaş borcu raporda veri olarak taşınır");
            List<NightReportPanel.ReportRow> expenses = NightReportPanel.BuildExpenseRows(report);
            Assert.IsTrue(expenses.Exists(r => r.Label == "Wages (unpaid)"), "simülasyon çıktısında Wages (unpaid) satırı var");
            int totalIncome = NightReportPanel.SumAmounts(NightReportPanel.BuildIncomeRows(report));
            int totalExpenses = NightReportPanel.SumAmounts(expenses);
            Assert.AreEqual(report.NetProfit, totalIncome - totalExpenses, "NET = gelir − gider");
        }

        [Test]
        public void Simulator_PaidNight_WagesDueEqualsPaidWages_AndWagesRowExists()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(2024);

            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);

            Assert.AreEqual(60, report.Expenses.Wages);
            Assert.AreEqual(60, report.WagesDue);
            List<NightReportPanel.ReportRow> expenses = NightReportPanel.BuildExpenseRows(report);
            Assert.IsTrue(expenses.Exists(r => r.Label == "Wages" && r.Value == "-$60" && r.Amount == 60));
            string notes = NightReportPanel.FormatReportNotes(report, catalog, state);
            Assert.IsFalse(notes.Contains("Unpaid wages"), "ödenen maaş için borç notu çıkmaz");
        }

        [Test]
        public void ReportTitleFormat_AlwaysIncludesNightNumber_OneBasedRule()
        {
            // QA18 / D1: 12* rapor karelerinde baslik tek kaynaktan gelir ve gece
            // numarasi her zaman gorunur (NightNumber 1-tabanli; <=0 -> 1).
            Assert.AreEqual("END OF NIGHT 8 REPORT", NightReportPanel.FormatVenueReportTitle(8));
            Assert.AreEqual("END OF NIGHT 2 REPORT", NightReportPanel.FormatVenueReportTitle(2));
            Assert.AreEqual("END OF NIGHT 1 REPORT", NightReportPanel.FormatVenueReportTitle(1));
            Assert.AreEqual("END OF NIGHT 1 REPORT", NightReportPanel.FormatVenueReportTitle(0));
            Assert.AreEqual("NIGHT 1 STREET REPORT", NightReportPanel.FormatStreetReportTitle(1));
            Assert.AreEqual("NIGHT 7 STREET REPORT", NightReportPanel.FormatStreetReportTitle(7));
            Assert.AreEqual(1, NightReportPanel.ReportNightNumber(0));
            Assert.AreEqual(4, NightReportPanel.ReportNightNumber(4));
        }

        [Test]
        public void InactiveReportPanel_ResolvesHeaderNodes_WithoutAwake()
        {
            // QA18 / D1 regresyonu: rapor paneli pasifken Awake calismadan Show
            // cagrilinca _titleText/_bodyText null kaliyor ve prefab varsayilan
            // "END OF NIGHT REPORT" basiliyordu; ResolveReportNodes basligi cozmeli.
            var go = new GameObject("NightReportPanelD1Test");
            go.SetActive(false);
            try
            {
                var panel = go.AddComponent<NightReportPanel>();
                var titleGo = new GameObject("TitleText");
                titleGo.transform.SetParent(go.transform, false);
                var title = titleGo.AddComponent<TextMeshProUGUI>();
                title.text = "END OF NIGHT REPORT";
                var bodyGo = new GameObject("BodyText");
                bodyGo.transform.SetParent(go.transform, false);
                var body = bodyGo.AddComponent<TextMeshProUGUI>();

                MethodInfo resolve = typeof(NightReportPanel).GetMethod(
                    "ResolveReportNodes", BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.IsNotNull(resolve);
                resolve.Invoke(panel, null);

                FieldInfo titleField = typeof(NightReportPanel).GetField(
                    "_titleText", BindingFlags.NonPublic | BindingFlags.Instance);
                FieldInfo bodyField = typeof(NightReportPanel).GetField(
                    "_bodyText", BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.AreSame(title, titleField.GetValue(panel));
                Assert.AreSame(body, bodyField.GetValue(panel));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Chart_NegativeBarsAreRed_AndEmptySlotsStayClean()
        {
            // VP10-20 / FIX-24 koruma: zarar çubukları kırmızı, boş gece çubuğu yok.
            Color negative = NightReportPanel.ChartNegativeColor;
            Assert.Greater(negative.r, negative.g, "negatif çubuk kırmızı kanalı baskın olmalı");
            Assert.Greater(negative.r, negative.b);
            Assert.AreEqual(0f, NightReportPanel.ChartBarHeight(0, 40000));
            Assert.AreEqual(0f, NightReportPanel.ChartBarHeight(100, 0));
            Assert.AreEqual(NightReportPanel.ChartMaxBarHeight * 39400f / 40000f,
                NightReportPanel.ChartBarHeight(-39400, 40000), 0.01f);
            Assert.AreEqual(NightReportPanel.ChartMaxBarHeight,
                NightReportPanel.ChartBarHeight(-40000, 40000), 0.01f);
            Assert.AreEqual("-$39.4k", NightReportPanel.FormatChartValue(-39400));
            Assert.AreEqual("+$482", NightReportPanel.FormatChartValue(482));

            var history = new List<NightReportPanel.NightNetPoint>
            {
                new NightReportPanel.NightNetPoint { Night = 2, Value = 482 },
                new NightReportPanel.NightNetPoint { Night = 3, Value = -39366 }
            };
            NightReportPanel.SevenNightSlot[] slots = NightReportPanel.BuildSevenNightSlots(history, 3);
            Assert.AreEqual(7, slots.Length);
            // V63: 1. gece "—" yerine $0 dolu yuva; 2. ve 3. gerçek veri.
            Assert.IsTrue(slots[slots.Length - 3].HasData);
            Assert.AreEqual(1, slots[slots.Length - 3].Night);
            Assert.AreEqual(0, slots[slots.Length - 3].Value);
            Assert.IsTrue(slots[slots.Length - 2].HasData);
            Assert.AreEqual(482, slots[slots.Length - 2].Value);
            Assert.AreEqual(-39366, slots[slots.Length - 1].Value);
        }
    }
}
