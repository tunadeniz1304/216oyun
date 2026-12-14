using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Kariyer özeti ekranı: 60. gece veya erken bitişte (haciz/baskın) bir kez
    /// gösterilir (ARCH §4.4). Süre dolmuşsa "keep going" sınırsız devamı açar;
    /// kaybedilmiş oyunda yalnızca ana menüye dönüş vardır.
    /// </summary>
    public class CareerSummaryPanel : MonoBehaviour
    {
        private GameSession _session;
        private MilestoneManager _milestoneManager;

        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _bodyText;
        private UnityEngine.UI.Button _endlessButton;

        public CareerSummaryData LastSummary { get; private set; }

        public void Bind(GameSession session, MilestoneManager milestoneManager)
        {
            _session = session;
            _milestoneManager = milestoneManager;
        }

        private void Awake()
        {
            _titleText = UiLookup.FindText(transform, "TitleText");
            _bodyText = UiLookup.FindText(transform, "BodyText");
            _endlessButton = UiLookup.FindButton(transform, "EndlessButton", OnEndlessClicked);
            UiLookup.FindButton(transform, "MenuButton", delegate
            {
                AudioManager.Click();
                SceneFlow.LoadMainMenu();
            });
            UiLookup.FindButton(transform, "QuitButton", delegate
            {
                AudioManager.Click();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });
            UiFontRegistry.ApplyTitle(_titleText);
            UiFontRegistry.ApplyBody(_bodyText);
            if (_session == null) _session = GameSession.Instance;
        }

        private void OnEnable()
        {
            ShowSummary();
        }

        public void ShowSummary()
        {
            GameState state = _session != null ? _session.State : null;
            if (state == null)
            {
                UiLookup.SetText(_bodyText, "No career to summarize yet.");
                return;
            }
            CareerSummaryData data = _milestoneManager != null
                ? _milestoneManager.BuildCareerSummary(state, _session.Catalog)
                : CareerSummaryBuilder.Build(state, _session != null ? _session.Catalog : null);
            LastSummary = data;
            UiLookup.SetText(_titleText, data.IsGameOver ? "Career over" : "60 nights complete");
            UiLookup.SetText(_bodyText, FormatSummary(data, state));
            if (_endlessButton != null)
            {
                _endlessButton.interactable = data.IsCareerComplete && !data.IsGameOver;
            }
        }

        private void OnEndlessClicked()
        {
            AudioManager.Click();
            GameState state = _session != null ? _session.State : null;
            if (state == null) return;
            bool ok = _milestoneManager != null
                ? _milestoneManager.ContinueEndless(state)
                : GameEndChecker.ContinueEndless(state);
            if (!ok) return;
            if (_session != null) _session.RaiseStateChanged();
            if (RelocationCalculator.FindActiveVenue(state) != null)
            {
                SceneFlow.LoadVenue();
            }
            else if (BuildCityMapService.IsUnlocked(state, _session.Catalog != null ? _session.Catalog.Balance : null)
                && (state.Venues == null || state.Venues.Count == 0))
            {
                SceneFlow.LoadCityMap();
            }
            else
            {
                SceneFlow.LoadStreet();
            }
        }

        /// <summary>Saf biçimlendirme (test edilebilir).</summary>
        public static string FormatSummary(CareerSummaryData data, GameState state)
        {
            if (data == null) return "";
            var builder = new System.Text.StringBuilder();
            if (data.IsGameOver)
            {
                builder.AppendLine(data.EndReason == GameEndReason.Foreclosed
                    ? "Foreclosed — the business was seized."
                    : "Raid sealed — the doors are chained shut.");
            }
            builder.Append("Highest title: ")
                .AppendLine(string.IsNullOrEmpty(data.HighestTitleId) ? "—" : data.HighestTitleId);
            builder.Append("Venue value: ").AppendLine(HudTextFormatter.FormatCash(data.VenueValue));
            builder.Append("City rank: ").AppendLine(data.PlayerRank > 0 ? "#" + data.PlayerRank : "—");
            builder.Append("Lifetime profit: ").AppendLine(HudTextFormatter.FormatCash(data.TotalProfitLifetime));
            builder.Append("Best single night: ").AppendLine(HudTextFormatter.FormatCash(data.BestSingleNightProfit));
            builder.Append("Customers served: ").AppendLine(data.TotalCustomersServed.ToString());
            builder.Append("Customer trust: ").AppendLine((int)System.Math.Round(data.CustomerTrust) + "/100");
            builder.Append("Reputation: ").AppendLine((int)System.Math.Round(data.Reputation) + "/100");
            builder.Append("Cash: ").AppendLine(HudTextFormatter.FormatCash(data.Cash));
            builder.Append("Nights played: ").AppendLine(data.NightsPlayed.ToString());
            builder.Append("Biggest moment: ").AppendLine(BiggestMomentText(data.BiggestMomentCode));
            return builder.ToString().TrimEnd();
        }

        public static string BiggestMomentText(string code)
        {
            switch (code)
            {
                case "foreclosure": return "The seizure — everything taken at dawn.";
                case "raid_sealed": return "The raid — doors chained, lights out.";
                case "city_rank_1": return "Number one in the city.";
                case "best_night_1000": return "The thousand-dollar night.";
                case "casino_opening": return "Opening the casino.";
                case "club_opening": return "Opening the club.";
                case "venue_opening": return "Opening the first back room.";
                default: return "Sixty nights on the street and in the rooms.";
            }
        }
    }
}
