using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Şehir haritası paneli iskeleti (Dalga 1: ilk mekân seçimi). Liste,
    /// BuildCityMapService.GetAvailableVenues çıktısıdır (D-13: basamak atlanamaz).
    /// Seçim, RelocationManager üzerinden ilk alım veya taşınmayı tetikler.
    /// Gerçek harita görseli ve buton yerleşimi CityMap sahnesi kurulumundadır.
    /// </summary>
    public class CityMapController : MonoBehaviour
    {
        [SerializeField] private RelocationManager relocationManager;

        /// <summary>Bootstrap atamasi (reflection yerine acik setter); liste tazelenir.</summary>
        public RelocationManager RelocationManager
        {
            get { return relocationManager; }
            set
            {
                relocationManager = value;
                Refresh();
            }
        }

        public IReadOnlyList<VenueDefinitionData> AvailableVenues { get; private set; }
        public IReadOnlyList<CityMapPin> Pins { get; private set; }
        public CityMapPin SelectedPin { get; private set; }
        public string SummaryText { get; private set; }
        public string LastFailureReason { get; private set; }
        /// <summary>Secili pin alinamazsa Ingilizce neden (panel detay kartinda gosterilir).</summary>
        public string LastLockReasonEn { get; private set; }

        public event Action<RelocationExecutionResult> VenueSelected;
        public event Action<CityMapPin> PinSelected;

        private void OnEnable()
        {
            Refresh();
        }

        public void Refresh()
        {
            AvailableVenues = new List<VenueDefinitionData>();
            Pins = new List<CityMapPin>();
            SummaryText = "";
            // Ayni Systems objesindeki yonetici hicbir zaman baglanamadiysa
            // (sahne kurulumu) buradan yakala; durum/katalog henuz yoksa
            // asagidaki koruma yine bos liste birakir.
            if (relocationManager == null) relocationManager = GetComponent<RelocationManager>();
            if (relocationManager == null || relocationManager.State == null || relocationManager.Catalog == null)
            {
                return;
            }

            GameState state = relocationManager.State;
            IContentCatalog catalog = relocationManager.Catalog;
            AvailableVenues = BuildCityMapService.GetAvailableVenues(state, catalog);
            Pins = CityMapPinCatalog.GetPins(state, catalog);
            RestoreSelection();

            int cash = state.Resources != null ? state.Resources.Cash : 0;
            SummaryText = FormatSummaryText(cash);
        }

        /// <summary>
        /// Harita ozet satiri (D-29: harita bastan acik; $500 esigi yok).
        /// Saf C#, EditMode testlerinde dogrulanir.
        /// </summary>
        public static string FormatSummaryText(int cash)
        {
            return "Cash " + HudTextFormatter.FormatCash(cash)
                + " · Select a pin, then Buy or Relocate.";
        }

        private void RestoreSelection()
        {
            string previousVenueId = SelectedPin != null ? SelectedPin.VenueId : "";
            SelectedPin = null;
            if (Pins == null) return;
            CityMapPin firstForSale = null;
            for (int i = 0; i < Pins.Count; i++)
            {
                CityMapPin pin = Pins[i];
                if (pin == null) continue;
                if (firstForSale == null && pin.Kind == CityMapPinKind.ForSale) firstForSale = pin;
                if (!string.IsNullOrEmpty(previousVenueId) && pin.VenueId == previousVenueId
                    && pin.Kind != CityMapPinKind.Rival)
                {
                    SelectedPin = pin;
                }
            }
            if (SelectedPin == null) SelectedPin = firstForSale != null ? firstForSale : (Pins.Count > 0 ? Pins[0] : null);
        }

        /// <summary>Pini secer (satilik/kilitli/rakip hepsi secilebilir; alim ayrica dogrulanir).</summary>
        public void SelectPin(CityMapPin pin)
        {
            SelectedPin = pin;
            LastLockReasonEn = pin != null ? (pin.LockReasonEn ?? "") : "";
            if (PinSelected != null) PinSelected(pin);
        }

        public bool TryBuyPin(CityMapPin pin)
        {
            if (pin == null || pin.Kind == CityMapPinKind.Rival || pin.Kind == CityMapPinKind.Owned)
            {
                LastFailureReason = pin != null && pin.Kind == CityMapPinKind.Rival ? "rival_venue" : "invalid_argument";
                LastLockReasonEn = pin != null ? (pin.LockReasonEn ?? "") : "";
                return false;
            }
            if (!pin.CanBuy)
            {
                LastFailureReason = "locked";
                LastLockReasonEn = pin.LockReasonEn ?? "";
                return false;
            }
            LastLockReasonEn = "";
            return SelectVenue(pin.VenueId, RelocationItemHandling.TransportItems);
        }

        public bool TryBuySelectedPin()
        {
            return TryBuyPin(SelectedPin);
        }

        /// <summary>Onay penceresi özeti: seçili pin için seçeneklerle hesap (durum değişmez).</summary>
        public RelocationPreview PreviewSelectedPin(RelocationOptions options)
        {
            if (relocationManager == null) relocationManager = GetComponent<RelocationManager>();
            if (relocationManager == null || relocationManager.Catalog == null || SelectedPin == null)
                return new RelocationPreview { ReasonCode = "missing_manager" };
            VenueDefinitionData target;
            if (!relocationManager.Catalog.TryGetVenue(SelectedPin.VenueId, out target) || target == null)
                return new RelocationPreview { ReasonCode = "unknown_venue" };
            return relocationManager.BuildPreview(target, options);
        }

        /// <summary>Taşınmayı onay seçenekleriyle uygular (eski mekân satışı/pasif tutma, eşya taşıma/satış).</summary>
        public bool TryRelocateSelectedPin(RelocationOptions options)
        {
            if (SelectedPin == null || SelectedPin.Kind == CityMapPinKind.Rival || SelectedPin.Kind == CityMapPinKind.Owned)
            {
                LastFailureReason = "invalid_argument";
                return false;
            }
            if (relocationManager == null) relocationManager = GetComponent<RelocationManager>();
            if (relocationManager == null || relocationManager.Catalog == null)
            {
                LastFailureReason = "missing_manager";
                return false;
            }

            VenueDefinitionData target;
            if (!relocationManager.Catalog.TryGetVenue(SelectedPin.VenueId, out target) || target == null)
            {
                LastFailureReason = "unknown_venue";
                return false;
            }

            RelocationExecutionResult result;
            bool success = relocationManager.ExecuteRelocation(target, options, out result);
            LastFailureReason = success ? "" : (result != null ? result.ReasonCode : "invalid_argument");
            if (success) CompleteVenueSelection(result);

            return success;
        }

        public bool SelectVenue(string venueDefinitionId, RelocationItemHandling handling)
        {
            if (relocationManager == null) relocationManager = GetComponent<RelocationManager>();
            if (relocationManager == null || relocationManager.Catalog == null)
            {
                LastFailureReason = "missing_manager";
                return false;
            }

            VenueDefinitionData target;
            if (!relocationManager.Catalog.TryGetVenue(venueDefinitionId, out target) || target == null)
            {
                LastFailureReason = "unknown_venue";
                return false;
            }

            RelocationExecutionResult result;
            bool success = relocationManager.ExecuteRelocation(target, handling, out result);
            LastFailureReason = success ? "" : (result != null ? result.ReasonCode : "invalid_argument");
            if (success) CompleteVenueSelection(result);

            return success;
        }

        /// <summary>
        /// Başarılı alımın/taşınmanın ortak son adımı. HE-36: ilk mekân unvanı,
        /// VenueSelected dinleyicisi Venue sahnesine geçmeden önce verilir. Açılış
        /// gecesi sahnesini Venue'da NarrativeTriggers bir kez kuyruğa alır.
        /// </summary>
        private void CompleteVenueSelection(RelocationExecutionResult result)
        {
            MilestoneDefinitions.GrantFirstVenueTitle(relocationManager.State);
            Action<RelocationExecutionResult> handler = VenueSelected;
            if (handler != null) handler(result);
            Refresh();
        }
    }
}
