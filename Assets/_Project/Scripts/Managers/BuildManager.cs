using System;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.Managers
{
    /// <summary>
    /// İnşa yöneticisi (Plan fazı): tüm yazma işlemlerini saf BuildVenueService'e
    /// devreder, başarılı işlemde BuildChanged fırlatır. GameSession (WP1) henüz
    /// main'de olmadığı için bu sınıf somut oturum tipine bağımlı değildir:
    /// entegrasyonda WP1/WP8, Initialize(session.State, catalog) çağırarak bağlar.
    /// catalogBehaviour alanına IContentCatalog uygulayan bir MonoBehaviour da
    /// (örn. ContentCatalog) Inspector'dan bağlanabilir.
    /// </summary>
    public class BuildManager : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour catalogBehaviour;

        private readonly GridValidator _validator = new GridValidator();
        private GameState _state;
        private IContentCatalog _catalog;

        public event Action BuildChanged;
        public event Action<string> OperationFailed;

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

        public VenueInstanceState ActiveVenue
        {
            get { return RelocationCalculator.FindActiveVenue(State); }
        }

        public PlacementValidationResult ValidatePlacement(RoomInstanceState room, ItemPlacementState proposed)
        {
            return _validator.Validate(State, ActiveVenue, room, proposed, Catalog);
        }

        public BuildOperationResult TryBuyAndPlace(RoomInstanceState room, string itemDefinitionId,
            ItemQuality quality, int gridX, int gridY, int rotationQuarterTurns)
        {
            BuildOperationResult result = BuildVenueService.TryBuyAndPlace(State, ActiveVenue, room,
                itemDefinitionId, quality, gridX, gridY, rotationQuarterTurns, Catalog);
            Notify(result);
            return result;
        }

        /// <summary>
        /// Tema parametreli satın alma/yerleştirme (bkz.
        /// BuildVenueService.TryBuyAndPlace tema aşırı yüklemesi): Plan
        /// panelinin seçtiği dekor temasını yerleşime yazar.
        /// </summary>
        public BuildOperationResult TryBuyAndPlace(RoomInstanceState room, string itemDefinitionId,
            ItemQuality quality, int gridX, int gridY, int rotationQuarterTurns, ThemeKind placementTheme)
        {
            BuildOperationResult result = BuildVenueService.TryBuyAndPlace(State, ActiveVenue, room,
                itemDefinitionId, quality, gridX, gridY, rotationQuarterTurns, placementTheme, Catalog);
            Notify(result);
            return result;
        }

        public BuildOperationResult TryMoveItem(RoomInstanceState room, string placementId,
            int newGridX, int newGridY, int newRotationQuarterTurns)
        {
            BuildOperationResult result = BuildVenueService.TryMoveItem(State, ActiveVenue, room,
                placementId, newGridX, newGridY, newRotationQuarterTurns, Catalog);
            Notify(result);
            return result;
        }

        public BuildOperationResult TryRotateItem(RoomInstanceState room, string placementId)
        {
            BuildOperationResult result = BuildVenueService.TryRotateItem(State, ActiveVenue, room,
                placementId, Catalog);
            Notify(result);
            return result;
        }

        public BuildOperationResult TrySellItem(RoomInstanceState room, string placementId)
        {
            BuildOperationResult result = BuildVenueService.TrySellItem(State, ActiveVenue, room,
                placementId, Catalog);
            Notify(result);
            return result;
        }

        public BuildOperationResult TryOpenRoom(string roomDefinitionId)
        {
            BuildOperationResult result = BuildVenueService.TryOpenRoom(State, ActiveVenue,
                roomDefinitionId, Catalog);
            Notify(result);
            return result;
        }

        public BuildOperationResult TryCompleteRenovation(RoomInstanceState room, string renovationDefinitionId)
        {
            BuildOperationResult result = BuildVenueService.TryCompleteRenovation(State, ActiveVenue, room,
                renovationDefinitionId, Catalog);
            Notify(result);
            return result;
        }

        public BuildOperationResult TryCleanTrashPile(RoomInstanceState room, int cellX, int cellY)
        {
            BuildOperationResult result = BuildVenueService.TryCleanTrashPile(State, ActiveVenue, room,
                cellX, cellY, Catalog);
            Notify(result);
            return result;
        }

        /// <summary>H-25: odadaki yerleşimi kimliğine göre bulur (seçim/taşıma).</summary>
        public ItemPlacementState FindPlacement(RoomInstanceState room, string placementId)
        {
            return BuildVenueService.FindPlacement(room, placementId);
        }

        /// <summary>H-25: satış değeri (kalite ayarlı değerin %50'si, BuildPricing).</summary>
        public int GetSellValue(RoomInstanceState room, string placementId)
        {
            ItemPlacementState placement = FindPlacement(room, placementId);
            if (placement == null || Catalog == null) return 0;
            return BuildPricing.GetSellValue(placement, Catalog, Catalog.Balance);
        }

        public int GetNightlyRent()
        {
            VenueInstanceState venue = ActiveVenue;
            if (venue == null || Catalog == null)
            {
                return 0;
            }

            VenueDefinitionData venueDefinition;
            Catalog.TryGetVenue(venue.VenueDefinitionId, out venueDefinition);
            return BuildVenueService.CalculateNightlyRent(venue, venueDefinition, Catalog);
        }

        private void Notify(BuildOperationResult result)
        {
            if (result != null && result.Success)
            {
                Action handler = BuildChanged;
                if (handler != null)
                {
                    handler();
                }
            }
            else if (result != null)
            {
                Action<string> failureHandler = OperationFailed;
                if (failureHandler != null)
                {
                    failureHandler(result.ReasonCode);
                }
            }
        }
    }
}
