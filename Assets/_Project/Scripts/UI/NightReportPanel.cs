using System;
using System.Text;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Gece raporu paneli: gelir, beş gider kalemi ayrı ayrı (D-03 rapor
    /// görünürlüğü), net kâr ve kaynak değişimleri. Continue düğmesi
    /// NightController.AdvanceAfterReport'a delege edilir (sahne yönlendirmesi
    /// oradadır: sokak/harita/mekân/kariyer özeti).
    /// </summary>
    public class NightReportPanel : MonoBehaviour
    {
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _bodyText;
        private NightController _nightController;

        public bool IsVisible { get; private set; }
        public string LastBodyText { get; private set; }

        public void Bind(NightController nightController)
        {
            _nightController = nightController;
        }

        private void Awake()
        {
            _titleText = UiLookup.FindText(transform, "TitleText");
            _bodyText = UiLookup.FindText(transform, "BodyText");
            UiFontRegistry.ApplyTitle(_titleText);
            UiFontRegistry.ApplyBody(_bodyText);
            // BUG-R3-04 satirlari govdeyi uzatir: autosize govde dikdortgenine
            // sigdirir (panel SceneBuilder'da da buyutuldu; eski prefab'da
            // bile metin Continue dugmesinin ustune tasmaz).
            if (_bodyText != null)
            {
                _bodyText.fontSizeMax = 24f;
                _bodyText.fontSizeMin = 18f;
                _bodyText.enableAutoSizing = true;
            }
            UiLookup.FindButton(transform, "ContinueButton", delegate
            {
                AudioManager.Click();
                Hide();
                if (_nightController != null) _nightController.AdvanceAfterReport();
            });
            gameObject.SetActive(false);
        }

        public void Show(NightReport report)
        {
            if (report == null) return;
            UiLookup.SetText(_titleText, "Night " + report.NightNumber + " report");
            string body = FormatVenueReport(report);
            LastBodyText = body;
            UiLookup.SetText(_bodyText, body);
            gameObject.SetActive(true);
            IsVisible = true;
        }

        public void ShowStreet(StreetNightReport report)
        {
            if (report == null) return;
            UiLookup.SetText(_titleText, "Night " + report.NightNumber + " — street report");
            string body = FormatStreetReport(report);
            LastBodyText = body;
            UiLookup.SetText(_bodyText, body);
            gameObject.SetActive(true);
            IsVisible = true;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            IsVisible = false;
        }

        /// <summary>Saf biçimlendirme (test edilebilir): beş gider kalemi ayrı satırlardadır.</summary>
        public static string FormatVenueReport(NightReport report)
        {
            if (report == null) return "";
            var builder = new StringBuilder();
            builder.Append("Customers served: ").Append(report.CustomersServed).AppendLine();
            builder.Append("Total bets: ").Append(HudTextFormatter.FormatCash(report.TotalBet)).AppendLine();
            builder.Append("Gaming revenue: ").Append(HudTextFormatter.FormatCash(report.GrossGamingRevenue)).AppendLine();
            builder.Append("Drink revenue: ").Append(HudTextFormatter.FormatCash(report.DrinkRevenue)).AppendLine();
            if (report.TheftAmount > 0)
            {
                builder.Append("Theft: ").Append(HudTextFormatter.FormatCash(-report.TheftAmount)).AppendLine();
            }
            builder.AppendLine("— Nightly expenses —");
            if (report.Expenses != null)
            {
                builder.Append("Rent: ").Append(HudTextFormatter.FormatCash(-report.Expenses.Rent)).AppendLine();
                builder.Append("Wages: ").Append(HudTextFormatter.FormatCash(-report.Expenses.Wages)).AppendLine();
                builder.Append("Electricity: ").Append(HudTextFormatter.FormatCash(-report.Expenses.Electricity)).AppendLine();
                builder.Append("Maintenance: ").Append(HudTextFormatter.FormatCash(-report.Expenses.Maintenance)).AppendLine();
                builder.Append("Agreements: ").Append(HudTextFormatter.FormatCash(-report.Expenses.Agreements)).AppendLine();
            }
            if (report.PassiveNetTotal != 0)
            {
                builder.Append("Held venues net: ").Append(HudTextFormatter.FormatSignedCash(report.PassiveNetTotal)).AppendLine();
            }
            if (report.EventsCashDelta != 0)
            {
                builder.Append("Events: ").Append(HudTextFormatter.FormatSignedCash(report.EventsCashDelta)).AppendLine();
            }
            if (report.OtherCashDelta != 0)
            {
                builder.Append("Other cash changes: ").Append(HudTextFormatter.FormatSignedCash(report.OtherCashDelta)).AppendLine();
            }
            if (report.DebtInstallmentPaid > 0)
            {
                builder.Append("Debt installments: ").Append(HudTextFormatter.FormatCash(-report.DebtInstallmentPaid)).AppendLine();
            }
            builder.Append("Net profit: ").Append(HudTextFormatter.FormatSignedCash(report.NetProfit)).AppendLine();
            builder.Append("Satisfaction: ").Append((int)Math.Round(report.AverageSatisfaction)).Append("/100").AppendLine();
            builder.Append("Reputation ").Append(HudTextFormatter.FormatSignedFloat(report.ReputationDelta, 1))
                .Append(" · Heat ").Append(HudTextFormatter.FormatSignedFloat(report.HeatDelta, 1))
                .Append(" · Trust ").Append(HudTextFormatter.FormatSignedFloat(report.CustomerTrustDelta, 1)).AppendLine();
            builder.Append("Cash on hand: ").Append(HudTextFormatter.FormatCash(report.CashAfter)).AppendLine();
            if (report.MilestoneIdsCompleted != null && report.MilestoneIdsCompleted.Count > 0)
            {
                builder.Append("Milestones: ").Append(string.Join(", ", report.MilestoneIdsCompleted)).AppendLine();
            }
            if (report.ForeclosureTriggered) builder.AppendLine("Foreclosure — the venue was seized.");
            if (report.RaidTriggered) builder.AppendLine("Raid — the venue was sealed.");
            return builder.ToString().TrimEnd();
        }

        public static string FormatStreetReport(StreetNightReport report)
        {
            if (report == null) return "";
            var builder = new StringBuilder();
            builder.Append("Hands played: ").Append(report.HandsPlayedTonight).AppendLine();
            builder.Append("Won on the street: ").Append(HudTextFormatter.FormatCash(report.CashEarnedTonight)).AppendLine();
            builder.Append("Net change: ").Append(HudTextFormatter.FormatSignedCash(report.NetChangeTonight)).AppendLine();
            if (report.LoanFromKaraNecmi > 0)
            {
                builder.Append("Loan from Kara Necmi: ").Append(HudTextFormatter.FormatSignedCash(report.LoanFromKaraNecmi)).AppendLine();
            }
            builder.Append("Cash on hand: ").Append(HudTextFormatter.FormatCash(report.CashAfter)).AppendLine();
            // H-01/H-02: sıradaki eşik her sokak raporunda yazılıdır.
            builder.Append(GoalProgress.FormatStreetReportGoal(
                report.CashAfter,
                report.CityMapUnlockCash,
                report.IsCityMapUnlocked || report.CityMapUnlockedNow,
                report.FirstVenuePriceCash,
                report.FirstTablePriceCash)).AppendLine();
            if (report.ClosedGameIds != null && report.ClosedGameIds.Count > 0)
            {
                builder.Append("Closed tonight: ").Append(string.Join(", ", report.ClosedGameIds)).AppendLine();
            }
            if (report.CityMapUnlockedNow)
            {
                int threshold = report.CityMapUnlockCash > 0
                    ? report.CityMapUnlockCash
                    : GoalProgress.DefaultCityMapUnlockCash;
                builder.AppendLine("The city map is open — " + GoalProgress.FormatCash(threshold) + " reached.");
            }
            return builder.ToString().TrimEnd();
        }
    }
}
