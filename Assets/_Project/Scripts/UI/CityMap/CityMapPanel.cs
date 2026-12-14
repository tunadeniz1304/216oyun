using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Şehir haritası ekranı (D-13: mahalle başına bir satılık mekân, basamak
    /// atlanamaz). Liste WP4 CityMapController/BuildCityMapService'den gelir;
    /// seçim RelocationManager üzerinden ilk alım veya taşınmayı yapar.
    /// </summary>
    public class CityMapPanel : MonoBehaviour
    {
        private GameSession _session;
        private CityMapController _controller;

        private TextMeshProUGUI _summaryText;
        private Transform _venuesRoot;

        public string LastFailureReason { get; private set; }

        public void Bind(GameSession session, CityMapController controller)
        {
            _session = session;
            _controller = controller;
            if (_controller != null)
            {
                _controller.VenueSelected -= OnVenueSelected;
                _controller.VenueSelected += OnVenueSelected;
            }
            Refresh();
        }

        private void Awake()
        {
            _summaryText = UiLookup.FindText(transform, "SummaryText");
            _venuesRoot = UiLookup.FindChild(transform, "VenuesRoot");
            UiLookup.FindButton(transform, "LeaveButton", delegate
            {
                AudioManager.Click();
                LeaveMap();
            });
            TextMeshProUGUI title = UiLookup.FindText(transform, "TitleText");
            UiFontRegistry.ApplyTitle(title);
            if (_session == null) _session = GameSession.Instance;
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            Refresh();
        }

        private void OnDisable()
        {
            if (_controller != null) _controller.VenueSelected -= OnVenueSelected;
        }

        private CityMapController EnsureController()
        {
            if (_controller == null)
                _controller = FindAnyObjectByType<CityMapController>(FindObjectsInactive.Include);
            if (_controller != null)
            {
                // OnDisable aboneligi kaldirmis olabilir; -/+ ile her zaman tek abonelik.
                _controller.VenueSelected -= OnVenueSelected;
                _controller.VenueSelected += OnVenueSelected;
            }
            return _controller;
        }

        public void Refresh()
        {
            UiLookup.ClearChildren(_venuesRoot);
            if (EnsureController() == null)
            {
                UiLookup.SetText(_summaryText, "City map is unavailable.");
                return;
            }
            _controller.Refresh();
            UiLookup.SetText(_summaryText, _controller.SummaryText ?? "");
            var venues = _controller.AvailableVenues;
            if (venues == null) return;
            for (int i = 0; i < venues.Count; i++)
            {
                VenueDefinitionData venue = venues[i];
                if (venue == null) continue;
                string venueId = venue.Id;
                string label = venue.Neighborhood + " · Tier " + (int)venue.Tier
                    + " · " + (string.IsNullOrEmpty(venue.DisplayNameEn) ? venue.Id : venue.DisplayNameEn)
                    + " · " + HudTextFormatter.FormatCash(venue.PurchasePrice);
                UiLookup.CreateListButton(_venuesRoot, label, delegate
                {
                    AudioManager.Click();
                    SelectVenue(venueId);
                }, null);
            }
            if (venues.Count == 0 && _controller.IsUnlocked)
            {
                UiLookup.SetText(_summaryText, "No venue available right now.");
            }
        }

        private void SelectVenue(string venueDefinitionId)
        {
            if (EnsureController() == null)
            {
                // Sessiz donme (BUG-03 belirti) yerine neden hem gorunur hem loglu olsun.
                LastFailureReason = "missing_manager";
                Debug.LogWarning("[CityMapPanel] CityMapController bulunamadi; mekan secimi yapilamadi.");
                Toast("Cannot take this venue (missing_manager).");
                Refresh();
                return;
            }
            bool ok = _controller.SelectVenue(venueDefinitionId, RelocationItemHandling.TransportItems);
            LastFailureReason = _controller.LastFailureReason;
            if (!ok)
            {
                Toast("Cannot take this venue (" + LastFailureReason + ").");
                Refresh();
            }
        }

        private void OnVenueSelected(RelocationExecutionResult result)
        {
            if (result != null && result.Success)
            {
                AudioManager audio = AudioManager.Instance;
                if (audio != null) audio.PlayCashRegister();
                SceneFlow.LoadVenue();
            }
        }

        private void LeaveMap()
        {
            GameState state = _session != null ? _session.State : null;
            if (state != null && RelocationCalculator.FindActiveVenue(state) != null)
            {
                SceneFlow.LoadVenue();
            }
            else
            {
                SceneFlow.LoadStreet();
            }
        }

        private void Toast(string message)
        {
            if (_session != null) _session.ShowToast(message);
        }
    }
}
