using System;
using System.Collections.Generic;
using System.Text;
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
        public string SummaryText { get; private set; }
        public string LastFailureReason { get; private set; }

        public event Action<RelocationExecutionResult> VenueSelected;

        private void OnEnable()
        {
            Refresh();
        }

        public bool IsUnlocked
        {
            get
            {
                return relocationManager != null && relocationManager.Catalog != null
                    && BuildCityMapService.IsUnlocked(relocationManager.State, relocationManager.Catalog.Balance);
            }
        }

        public void Refresh()
        {
            AvailableVenues = new List<VenueDefinitionData>();
            SummaryText = "";
            // Ayni Systems objesindeki yonetici hicbir zaman baglanamadiysa
            // (sahne kurulumu) buradan yakala; durum/katalog henuz yoksa
            // asagidaki koruma yine bos liste birakir.
            if (relocationManager == null) relocationManager = GetComponent<RelocationManager>();
            if (relocationManager == null || relocationManager.State == null || relocationManager.Catalog == null)
            {
                return;
            }

            AvailableVenues = BuildCityMapService.GetAvailableVenues(
                relocationManager.State, relocationManager.Catalog);

            var builder = new StringBuilder();
            builder.Append(IsUnlocked ? "City map open" : "City map locked ($500)");
            foreach (VenueDefinitionData definition in AvailableVenues)
            {
                builder.Append(" | ").Append(definition.Neighborhood)
                    .Append(" tier ").Append((int)definition.Tier)
                    .Append(" $").Append(definition.PurchasePrice);
            }

            SummaryText = builder.ToString();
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
            if (success)
            {
                Action<RelocationExecutionResult> handler = VenueSelected;
                if (handler != null)
                {
                    handler(result);
                }

                Refresh();
            }

            return success;
        }
    }
}
