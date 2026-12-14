using System;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.Managers
{
    /// <summary>
    /// Taşınma ve ilk mekân alımının Unity tarafı. Hesabın tamamı saf
    /// RelocationCalculator'dadır; bu bileşen yalnızca durumu bağlar ve
    /// RelocationCompleted fırlatır. Sahne kurulumu BuildManager ile aynıdır.
    /// </summary>
    public class RelocationManager : MonoBehaviour
    {
        [SerializeField] private GameSession session;
        [SerializeField] private MonoBehaviour catalogBehaviour;

        public event Action<RelocationExecutionResult> RelocationCompleted;
        public event Action<string> RelocationFailed;

        public GameState State
        {
            get { return session != null ? session.State : null; }
        }

        public IContentCatalog Catalog
        {
            get { return catalogBehaviour != null ? catalogBehaviour as IContentCatalog : null; }
        }

        public bool CanRelocate(VenueDefinitionData target, out string reasonCode)
        {
            var calculator = new RelocationCalculator(Catalog);
            return calculator.CanRelocate(State, target, out reasonCode);
        }

        public int CalculateSaleValue(VenueInstanceState oldVenue)
        {
            VenueDefinitionData oldDefinition;
            if (oldVenue == null || Catalog == null
                || !Catalog.TryGetVenue(oldVenue.VenueDefinitionId, out oldDefinition))
            {
                return 0;
            }

            var calculator = new RelocationCalculator(Catalog);
            return calculator.CalculateSaleValue(oldVenue, oldDefinition, Catalog.Balance);
        }

        public int CalculateTransportCost()
        {
            if (Catalog == null)
            {
                return 0;
            }

            var calculator = new RelocationCalculator(Catalog);
            return calculator.CalculateTransportCost(State, Catalog.Balance, Catalog);
        }

        public bool ExecuteRelocation(VenueDefinitionData target, RelocationItemHandling handling,
            out RelocationExecutionResult result)
        {
            var calculator = new RelocationCalculator(Catalog);
            bool success = calculator.ExecuteRelocation(State, target, handling, Catalog, out result);
            if (success)
            {
                Action<RelocationExecutionResult> handler = RelocationCompleted;
                if (handler != null)
                {
                    handler(result);
                }
            }
            else
            {
                Action<string> failureHandler = RelocationFailed;
                if (failureHandler != null)
                {
                    failureHandler(result != null ? result.ReasonCode : "invalid_argument");
                }
            }

            return success;
        }
    }
}
