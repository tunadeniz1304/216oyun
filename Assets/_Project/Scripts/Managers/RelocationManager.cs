using System;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.Managers
{
    /// <summary>
    /// Taşınma ve ilk mekân alımının Unity tarafı. Hesabın tamamı saf
    /// RelocationCalculator'dadır; bu bileşen yalnızca durumu bağlar ve
    /// RelocationCompleted fırlatır. GameSession (WP1) henüz main'de olmadığı
    /// için somut oturum tipine bağımlı değildir: entegrasyonda WP1/WP8,
    /// Initialize(session.State, catalog) çağırarak bağlar. catalogBehaviour
    /// alanına IContentCatalog uygulayan bir MonoBehaviour da Inspector'dan
    /// bağlanabilir.
    /// </summary>
    public class RelocationManager : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour catalogBehaviour;

        private GameState _state;
        private IContentCatalog _catalog;

        public event Action<RelocationExecutionResult> RelocationCompleted;
        public event Action<string> RelocationFailed;

        public GameState State
        {
            get { return _state; }
            set { _state = value; }
        }

        public IContentCatalog Catalog
        {
            get
            {
                if (_catalog != null)
                {
                    return _catalog;
                }

                return catalogBehaviour != null ? catalogBehaviour as IContentCatalog : null;
            }
            set { _catalog = value; }
        }

        public void Initialize(GameState state, IContentCatalog catalog)
        {
            _state = state;
            _catalog = catalog;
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

        /// <summary>Onay penceresi özeti (durumu değiştirmez).</summary>
        public RelocationPreview BuildPreview(VenueDefinitionData target, RelocationOptions options)
        {
            var calculator = new RelocationCalculator(Catalog);
            return calculator.BuildPreview(State, target, options, Catalog);
        }

        public bool ExecuteRelocation(VenueDefinitionData target, RelocationOptions options,
            out RelocationExecutionResult result)
        {
            var calculator = new RelocationCalculator(Catalog);
            bool success = calculator.ExecuteRelocation(State, target, options, Catalog, out result);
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
