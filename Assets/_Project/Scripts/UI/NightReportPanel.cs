using System;
using System.Collections.Generic;
using System.Text;
using HouseEdge.Core;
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
            // H-21: milestone/olay adları katalogdan, hırsız ismi güncel
            // personelden çözülür (rapor sözleşmesinde bu alanlar yok).
            GameSession session = GameSession.Instance;
            string body = FormatVenueReport(report,
                session != null ? session.Catalog : null,
                session != null ? session.State : null);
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
            return FormatVenueReport(report, null, null);
        }

        /// <summary>
        /// H-21: katalog/durum verilirse milestone ve olay adları okunur
        /// İngilizce basılır, hırsızlık satırı nedeni (eli uzun personel)
        /// söyler, en üstte büyük renkli net sonuç ve sonda "Next goal"
        /// satırı yer alır. Verilmezse ham ID'ler insanlaştırılır.
        /// </summary>
        public static string FormatVenueReport(NightReport report, IContentCatalog catalog, GameState state)
        {
            if (report == null) return "";
            var builder = new StringBuilder();
            // H-21: net sonuç en üstte, büyük ve renkli.
            builder.Append(HudTextFormatter.FormatNetResult(report.NetProfit, "Net profit")).AppendLine();
            builder.Append("Customers served: ").Append(report.CustomersServed).AppendLine();
            builder.Append("Total bets: ").Append(HudTextFormatter.FormatCash(report.TotalBet)).AppendLine();
            builder.Append("Gaming revenue: ").Append(HudTextFormatter.FormatCash(report.GrossGamingRevenue)).AppendLine();
            builder.Append("Drink revenue: ").Append(HudTextFormatter.FormatCash(report.DrinkRevenue)).AppendLine();
            if (report.TheftAmount > 0)
            {
                builder.Append("Theft: ").Append(HudTextFormatter.FormatCash(-report.TheftAmount));
                builder.Append(" (").Append(FormatTheftReason(state)).Append(")").AppendLine();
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
            // Dalga 2c (W2c): pasif (müdürlü) mekânlar tek tek satırla.
            List<string> passiveLines = FormatPassiveVenueLines(report, state);
            for (int i = 0; i < passiveLines.Count; i++)
            {
                builder.Append(passiveLines[i]).AppendLine();
            }
            List<string> eventNames = ResolveEventNames(report, catalog, state);
            if (report.EventsCashDelta != 0)
            {
                if (eventNames.Count > 0)
                {
                    builder.Append("Events — ").Append(string.Join(", ", eventNames))
                        .Append(": ").Append(HudTextFormatter.FormatSignedCash(report.EventsCashDelta)).AppendLine();
                }
                else
                {
                    builder.Append("Events: ").Append(HudTextFormatter.FormatSignedCash(report.EventsCashDelta)).AppendLine();
                }
            }
            else if (eventNames.Count > 0
                && (report.EventsHeatDelta != 0f || report.EventsReputationDelta != 0f || report.EventsTrustDelta != 0f))
            {
                builder.Append("Events tonight: ").Append(string.Join(", ", eventNames)).AppendLine();
            }
            // Dalga 2a (W2a): bu gece çözülen karar olayları raporda satır satır.
            List<string> decisionLines = FormatDecisionResolutionLines(report);
            if (decisionLines.Count > 0)
            {
                builder.AppendLine("Decisions tonight:");
                for (int i = 0; i < decisionLines.Count; i++)
                {
                    builder.Append("· ").Append(decisionLines[i]).AppendLine();
                }
            }
            if (report.OtherCashDelta != 0)
            {
                builder.Append("Other cash changes: ").Append(HudTextFormatter.FormatSignedCash(report.OtherCashDelta)).AppendLine();
            }
            if (report.DebtInstallmentPaid > 0)
            {
                builder.Append("Debt installments: ").Append(HudTextFormatter.FormatCash(-report.DebtInstallmentPaid)).AppendLine();
            }
            builder.Append("Satisfaction: ").Append((int)Math.Round(report.AverageSatisfaction)).Append("/100").AppendLine();
            builder.Append("Reputation ").Append(HudTextFormatter.FormatSignedFloat(report.ReputationDelta, 1))
                .Append(" · Heat ").Append(HudTextFormatter.FormatSignedFloat(report.HeatDelta, 1))
                .Append(" · Trust ").Append(HudTextFormatter.FormatSignedFloat(report.CustomerTrustDelta, 1)).AppendLine();
            builder.Append("Cash on hand: ").Append(HudTextFormatter.FormatCash(report.CashAfter)).AppendLine();
            if (report.MilestoneIdsCompleted != null && report.MilestoneIdsCompleted.Count > 0)
            {
                builder.Append("Milestones: ")
                    .Append(string.Join(", ", FormatMilestoneNames(report.MilestoneIdsCompleted, catalog)))
                    .AppendLine();
            }
            string nextGoal = FormatNextGoal(state, catalog);
            if (!string.IsNullOrEmpty(nextGoal)) builder.Append(nextGoal).AppendLine();
            if (report.ForeclosureTriggered) builder.AppendLine("Foreclosure — the venue was seized.");
            if (report.RaidTriggered) builder.AppendLine("Raid — the venue was sealed.");
            return builder.ToString().TrimEnd();
        }

        /// <summary>
        /// H-21 hırsızlık nedeni: kasadan yalnız "eli uzun" (LightFingers)
        /// personel çalabilir (StaffNightCalculator.RollTheft). İsimler
        /// güncel personelden çözülür; bulunamazsa genel neden yazılır.
        /// </summary>
        public static string FormatTheftReason(GameState state)
        {
            List<string> names = new List<string>();
            if (state != null && state.Staff != null)
            {
                for (int i = 0; i < state.Staff.Count; i++)
                {
                    StaffMemberState member = state.Staff[i];
                    if (member == null || member.HiddenTrait != StaffTrait.LightFingers) continue;
                    string name = !string.IsNullOrEmpty(member.DisplayName) ? member.DisplayName : member.StaffId;
                    if (!string.IsNullOrEmpty(name) && !names.Contains(name)) names.Add(name);
                }
            }
            return names.Count > 0
                ? "Light-fingered staff: " + string.Join(", ", names)
                : "Light-fingered staff";
        }

        /// <summary>Milestone ID'lerini katalog DisplayNameEn ile (yoksa insanlaştırarak) çözer.</summary>
        public static List<string> FormatMilestoneNames(IReadOnlyList<string> milestoneIds, IContentCatalog catalog)
        {
            var names = new List<string>();
            if (milestoneIds == null) return names;
            for (int i = 0; i < milestoneIds.Count; i++)
            {
                string id = milestoneIds[i];
                if (string.IsNullOrEmpty(id)) continue;
                MilestoneDefinitionData def;
                if (catalog != null && catalog.TryGetMilestone(id, out def)
                    && def != null && !string.IsNullOrEmpty(def.DisplayNameEn))
                {
                    names.Add(def.DisplayNameEn);
                }
                else
                {
                    names.Add(HudTextFormatter.HumanizeId(id));
                }
            }
            return names;
        }

        /// <summary>
        /// Bu geceki olay adları: aktif anlık olaylar + bekleyen karar olayı
        /// (katalog TitleEn) ve rapordaki ana olay kodları. Foreclosure/Raid
        /// kendi satırlarına sahip olduğundan burada tekrarlanmaz.
        /// </summary>
        public static List<string> ResolveEventNames(NightReport report, IContentCatalog catalog, GameState state)
        {
            var names = new List<string>();
            if (state != null && state.ActiveInstantEvents != null)
            {
                for (int i = 0; i < state.ActiveInstantEvents.Count; i++)
                {
                    EventInstanceState instance = state.ActiveInstantEvents[i];
                    if (instance == null || string.IsNullOrEmpty(instance.EventDefinitionId)) continue;
                    AddEventName(names, instance.EventDefinitionId, catalog);
                }
            }
            if (state != null && !string.IsNullOrEmpty(state.PendingDecisionEventId))
            {
                AddEventName(names, state.PendingDecisionEventId, catalog);
            }
            if (report != null && report.MajorEventIds != null)
            {
                for (int i = 0; i < report.MajorEventIds.Count; i++)
                {
                    string code = report.MajorEventIds[i];
                    if (string.IsNullOrEmpty(code)) continue;
                    if (code == "foreclosure" || code == "raid_triggered") continue;
                    AddEventName(names, code, catalog);
                }
            }
            return names;
        }

        private static void AddEventName(List<string> names, string eventId, IContentCatalog catalog)
        {
            EventDefinitionData def;
            string name = catalog != null && catalog.TryGetEvent(eventId, out def)
                && def != null && !string.IsNullOrEmpty(def.TitleEn)
                ? def.TitleEn
                : HudTextFormatter.HumanizeId(eventId);
            if (!string.IsNullOrEmpty(name) && !names.Contains(name)) names.Add(name);
        }

        /// <summary>
        /// Pasif mekân satırları: önce PassiveVenueReportLines sağlayıcısı
        /// (durum + bu gece sonuçları), durum yoksa raporun PassiveVenues
        /// listesinden aynı biçimde üretilir.
        /// </summary>
        public static List<string> FormatPassiveVenueLines(NightReport report, GameState state)
        {
            var lines = new List<string>();
            if (report == null) return lines;
            List<PassiveVenueReportLine> provided = PassiveVenueReportLines.Build(state, report);
            for (int i = 0; i < provided.Count; i++)
            {
                if (provided[i] != null && !string.IsNullOrEmpty(provided[i].LineTextEn))
                    lines.Add(provided[i].LineTextEn);
            }
            if (lines.Count == 0 && report.PassiveVenues != null)
            {
                for (int i = 0; i < report.PassiveVenues.Count; i++)
                {
                    PassiveVenueResult result = report.PassiveVenues[i];
                    if (result == null) continue;
                    lines.Add("Held venue '" + HudTextFormatter.HumanizeId(result.VenueInstanceId) + "': "
                        + HudTextFormatter.FormatSignedCash(result.NetCash) + " net, "
                        + HudTextFormatter.FormatSignedFloat(result.HeatDelta, 0) + " heat");
                }
            }
            return lines;
        }

        /// <summary>
        /// Dalga 2a karar kayıtlarını rapor satırlarına çevirir:
        /// "Başlık — Seçim: Sonuç metni". Başlık/seçim metni yoksa ID insanlaştırılır.
        /// </summary>
        public static List<string> FormatDecisionResolutionLines(NightReport report)
        {
            var lines = new List<string>();
            if (report == null || report.DecisionResolutions == null) return lines;
            for (int i = 0; i < report.DecisionResolutions.Count; i++)
            {
                DecisionResolutionState record = report.DecisionResolutions[i];
                if (record == null) continue;
                string title = !string.IsNullOrEmpty(record.TitleEn)
                    ? record.TitleEn : HudTextFormatter.HumanizeId(record.EventId);
                if (string.IsNullOrEmpty(title)) continue;
                string choice = !string.IsNullOrEmpty(record.ChoiceLabelEn)
                    ? record.ChoiceLabelEn : HudTextFormatter.HumanizeId(record.ChoiceId);
                string line = title;
                if (!string.IsNullOrEmpty(choice)) line += " — " + choice;
                if (!string.IsNullOrEmpty(record.OutcomeTextEn)) line += ": " + record.OutcomeTextEn;
                lines.Add(line);
            }
            return lines;
        }

        /// <summary>
        /// H-21/H-02: sıradaki tamamlanmamış milestone (katalog sırası).
        /// Durum/katalog yoksa boş döner.
        /// </summary>
        public static string FormatNextGoal(GameState state, IContentCatalog catalog)
        {
            if (state == null || catalog == null || catalog.Milestones == null) return "";
            for (int i = 0; i < catalog.Milestones.Count; i++)
            {
                MilestoneDefinitionData def = catalog.Milestones[i];
                if (def == null || string.IsNullOrEmpty(def.Id)) continue;
                float current = 0f;
                bool completed = false;
                if (state.Milestones != null)
                {
                    for (int j = 0; j < state.Milestones.Count; j++)
                    {
                        MilestoneProgressState progress = state.Milestones[j];
                        if (progress != null && progress.MilestoneId == def.Id)
                        {
                            current = progress.CurrentValue;
                            completed = progress.IsCompleted;
                        }
                    }
                }
                if (completed) continue;
                string name = !string.IsNullOrEmpty(def.DisplayNameEn)
                    ? def.DisplayNameEn : HudTextFormatter.HumanizeId(def.Id);
                return "Next goal: " + name + " (" + FormatGoalValue(current)
                    + " / " + FormatGoalValue(def.Threshold) + ")";
            }
            return "";
        }

        private static string FormatGoalValue(float value)
        {
            long rounded = (long)Math.Round(value);
            if (rounded >= 1000) return HudTextFormatter.FormatCash((int)Math.Min(rounded, int.MaxValue));
            return rounded.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        public static string FormatStreetReport(StreetNightReport report)
        {
            if (report == null) return "";
            var builder = new StringBuilder();
            // H-21: sokak raporunda da net sonuç en üstte, büyük ve renkli.
            builder.Append(HudTextFormatter.FormatNetResult(report.NetChangeTonight, "Net change")).AppendLine();
            builder.Append("Hands played: ").Append(report.HandsPlayedTonight).AppendLine();
            builder.Append("Won on the street: ").Append(HudTextFormatter.FormatCash(report.CashEarnedTonight)).AppendLine();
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
