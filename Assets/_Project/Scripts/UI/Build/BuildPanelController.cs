using System.Text;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// İnşa paneli iskeleti: BuildManager'ın BuildChanged olayını dinler, aktif
    /// mekân metriklerini özet metin olarak sunar. Gerçek buton/liste yerleşimi
    /// sahne entegrasyonunda (WP8 Venue sahnesi) yapılır; bu bileşen hesap yapmaz.
    /// </summary>
    public class BuildPanelController : MonoBehaviour
    {
        [SerializeField] private BuildManager buildManager;

        /// <summary>Bootstrap atamasi (reflection yerine acik setter); ozet tazelenir.</summary>
        public BuildManager BuildManager
        {
            get { return buildManager; }
            set
            {
                if (buildManager != null)
                {
                    buildManager.BuildChanged -= Refresh;
                    buildManager.OperationFailed -= OnOperationFailed;
                }
                buildManager = value;
                if (buildManager != null && gameObject.activeInHierarchy)
                {
                    buildManager.BuildChanged -= Refresh;
                    buildManager.BuildChanged += Refresh;
                    buildManager.OperationFailed -= OnOperationFailed;
                    buildManager.OperationFailed += OnOperationFailed;
                }
                Refresh();
            }
        }

        public string SummaryText { get; private set; }
        public string LastFailureReason { get; private set; }

        private void OnEnable()
        {
            if (buildManager != null)
            {
                buildManager.BuildChanged -= Refresh;
                buildManager.BuildChanged += Refresh;
                buildManager.OperationFailed -= OnOperationFailed;
                buildManager.OperationFailed += OnOperationFailed;
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (buildManager != null)
            {
                buildManager.BuildChanged -= Refresh;
                buildManager.OperationFailed -= OnOperationFailed;
            }
        }

        public void Refresh()
        {
            if (buildManager == null || buildManager.State == null)
            {
                SummaryText = "";
                return;
            }

            GameState state = buildManager.State;
            VenueInstanceState venue = buildManager.ActiveVenue;
            var builder = new StringBuilder();
            builder.Append("Cash: $").Append(state.Resources.Cash);
            if (venue != null && venue.Metrics != null)
            {
                builder.Append(" | Attraction: ").Append(venue.Metrics.Attraction);
                builder.Append(" | Comfort: ").Append(venue.Metrics.Comfort);
                builder.Append(" | Capacity: ").Append(venue.Metrics.Capacity);
                builder.Append(" | Security: ").Append(venue.Metrics.Security);
                builder.Append(" | Concealment: ").Append(venue.Metrics.Concealment);
                builder.Append(" | NightlyRent: $").Append(buildManager.GetNightlyRent());
                // H-20 ozeti: Plan panelindeki tam kontrol listesi/tahmin
                // PlanPanelController'dadir; burada tek satirlik hazirlik bilgisi.
                if (buildManager.Catalog != null)
                {
                    PlanReadinessResult readiness = PlanReadinessChecker.Evaluate(state, venue, buildManager.Catalog);
                    builder.Append(" | Ready: ").Append(readiness.CanOpenNight ? "yes" : "no");
                    builder.Append(" | Tonight: ")
                        .Append(TonightEstimateCalculator.Format(
                            TonightEstimateCalculator.Calculate(state, venue, buildManager.Catalog)));
                }
            }

            SummaryText = builder.ToString();
        }

        private void OnOperationFailed(string reasonCode)
        {
            LastFailureReason = reasonCode;
        }
    }
}
