using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace HouseEdge.UI
{
    /// <summary>Yerleştirme etkileşim durumu (H-25).</summary>
    public enum PlacementInteractionMode
    {
        None = 0,
        Buying = 1,
        Moving = 2,
        Selected = 3
    }

    /// <summary>
    /// Hayalet önizlemenin saf sonucu: imleç hücresindeki footprint, geçerlilik,
    /// neden kodu ve kalite fiyatı. Görsel (yeşil/kırmızı) bu sonucun rengidir.
    /// </summary>
    public class PlacementGhostPreview
    {
        public string ItemDefinitionId = "";
        public ItemQuality Quality = ItemQuality.Standard;
        public int GridX;
        public int GridY;
        public int RotationQuarterTurns;
        public int WidthCells;
        public int HeightCells;
        public int Price;
        public bool IsValid;
        public string ReasonCode = "";
    }

    /// <summary>
    /// H-25 saf yerleştirme mantığı: döndürme footprint'i, hayalet geçerliliği,
    /// hücreden eşya bulma, dünya-&gt;hücre dönüşümü, kalite döngüsü/fiyatları,
    /// satış değeri ve katalog etiketi (basamak rozeti + etki özeti).
    /// Tüm yazmalar BuildVenueService üzerinden sahiplerinde kalır.
    /// </summary>
    public static class PlacementLogic
    {
        public static int NextRotationQuarterTurns(int rotationQuarterTurns)
        {
            return BuildFootprint.NormalizeQuarterTurns(rotationQuarterTurns + 1);
        }

        public static ItemQuality NextQuality(ItemQuality quality)
        {
            switch (quality)
            {
                case ItemQuality.Cheap: return ItemQuality.Standard;
                case ItemQuality.Standard: return ItemQuality.Luxury;
                default: return ItemQuality.Cheap;
            }
        }

        public static string QualityDisplayName(ItemQuality quality)
        {
            switch (quality)
            {
                case ItemQuality.Cheap: return "Cheap";
                case ItemQuality.Luxury: return "Luxury";
                default: return "Standard";
            }
        }

        public static int PriceFor(ItemDefinitionData definition, ItemQuality quality, BalanceConfigData balance)
        {
            return BuildPricing.GetBuyPrice(definition, quality, balance);
        }

        public static int SellValueFor(ItemPlacementState placement, IContentCatalog catalog)
        {
            if (placement == null || catalog == null) return 0;
            return BuildPricing.GetSellValue(placement, catalog, catalog.Balance);
        }

        /// <summary>D-25: sprite 2 yönlüdür ama footprint rotasyonu 4 çeyrek turdur; teklerde W&lt;-&gt;H takas.</summary>
        public static void GetRotatedSize(ItemDefinitionData definition, int rotationQuarterTurns,
            out int widthCells, out int heightCells)
        {
            if (definition == null)
            {
                widthCells = 0;
                heightCells = 0;
                return;
            }
            BuildFootprint.GetRotatedFootprint(definition.WidthCells, definition.HeightCells,
                rotationQuarterTurns, out widthCells, out heightCells);
        }

        public static ItemPlacementState CreateProposedPlacement(ItemDefinitionData definition, ItemQuality quality,
            int gridX, int gridY, int rotationQuarterTurns, string placementId)
        {
            int width, height;
            GetRotatedSize(definition, rotationQuarterTurns, out width, out height);
            return new ItemPlacementState
            {
                PlacementId = string.IsNullOrEmpty(placementId) ? Guid.NewGuid().ToString("N") : placementId,
                ItemDefinitionId = definition != null ? definition.Id : "",
                GameKind = definition != null ? definition.GameKind : GameKind.None,
                Quality = quality,
                GridX = gridX,
                GridY = gridY,
                RotationQuarterTurns = BuildFootprint.NormalizeQuarterTurns(rotationQuarterTurns),
                WidthCells = width,
                HeightCells = height,
                Durability = 100,
                ThemeKindId = definition != null && definition.Theme != ThemeKind.None
                    ? definition.Theme.ToString() : ""
            };
        }

        /// <summary>Hayalet geçerliliği: GridValidator'ın aynısı (sınır/çakışma/çöp/basamak/güç).</summary>
        public static PlacementGhostPreview EvaluateGhost(GameState state, VenueInstanceState venue,
            RoomInstanceState room, ItemDefinitionData definition, ItemQuality quality,
            int gridX, int gridY, int rotationQuarterTurns, string excludePlacementId, IContentCatalog catalog)
        {
            var preview = new PlacementGhostPreview
            {
                ItemDefinitionId = definition != null ? definition.Id : "",
                Quality = quality,
                GridX = gridX,
                GridY = gridY,
                RotationQuarterTurns = BuildFootprint.NormalizeQuarterTurns(rotationQuarterTurns),
                Price = definition != null
                    ? PriceFor(definition, quality, catalog != null ? catalog.Balance : null) : 0
            };
            GetRotatedSize(definition, rotationQuarterTurns, out preview.WidthCells, out preview.HeightCells);

            if (state == null || venue == null || room == null || definition == null || catalog == null)
            {
                preview.IsValid = false;
                preview.ReasonCode = "invalid_argument";
                return preview;
            }

            string proposedId = !string.IsNullOrEmpty(excludePlacementId)
                ? excludePlacementId : Guid.NewGuid().ToString("N");
            ItemPlacementState proposed = CreateProposedPlacement(definition, quality,
                gridX, gridY, rotationQuarterTurns, proposedId);
            PlacementValidationResult validation = new GridValidator().Validate(state, venue, room, proposed, catalog);
            preview.IsValid = validation != null && validation.IsValid;
            preview.ReasonCode = validation != null ? (validation.ReasonCode ?? "") : "invalid_argument";
            return preview;
        }

        /// <summary>Footprint hücresine tıklanan yerleşmiş eşya (taşıma/satış seçimi için).</summary>
        public static ItemPlacementState FindPlacementAtCell(RoomInstanceState room, int cellX, int cellY)
        {
            if (room == null || room.Placements == null) return null;
            for (int i = 0; i < room.Placements.Count; i++)
            {
                ItemPlacementState placement = room.Placements[i];
                if (placement == null) continue;
                if (cellX >= placement.GridX && cellX < placement.GridX + Math.Max(1, placement.WidthCells)
                    && cellY >= placement.GridY && cellY < placement.GridY + Math.Max(1, placement.HeightCells))
                {
                    return placement;
                }
            }
            return null;
        }

        /// <summary>Dünya noktası -&gt; oda hücresi. Origin, ItemsRoot dünya konumudur.</summary>
        public static void WorldToRoomCell(float worldX, float worldY, float originX, float originY,
            out int cellX, out int cellY)
        {
            IsometricGridMath.WorldToCell(worldX - originX, worldY - originY, out cellX, out cellY);
        }

        public static bool IsTierLocked(ItemDefinitionData definition, int venueTierValue)
        {
            return definition != null && definition.MinTier > venueTierValue;
        }

        /// <summary>H-20 basamak rozeti: "[T1]", kilitliyse "[T2 LOCKED]".</summary>
        public static string TierBadge(ItemDefinitionData definition, int venueTierValue)
        {
            if (definition == null) return "";
            int tier = Math.Max(1, definition.MinTier);
            return IsTierLocked(definition, venueTierValue)
                ? "[T" + tier + " LOCKED]"
                : "[T" + tier + "]";
        }

        /// <summary>"$240/$400/$800" — ucuz/standart/lüks fiyat üçlüsü.</summary>
        public static string FormatQualityPrices(ItemDefinitionData definition, BalanceConfigData balance)
        {
            if (definition == null) return "$0/$0/$0";
            return HudTextFormatter.FormatCash(PriceFor(definition, ItemQuality.Cheap, balance))
                + "/" + HudTextFormatter.FormatCash(PriceFor(definition, ItemQuality.Standard, balance))
                + "/" + HudTextFormatter.FormatCash(PriceFor(definition, ItemQuality.Luxury, balance));
        }

        /// <summary>
        /// Katalog satırı (H-20): basamak rozeti + ad + kalite fiyatları + boyut + etki özeti
        /// (oyun: kapasite/cazibe; mobilya/dekor: sıfırdan farklı puanlar) + gecelik gider.
        /// </summary>
        public static string ItemListLabel(ItemDefinitionData definition, int venueTierValue, BalanceConfigData balance)
        {
            if (definition == null) return "";
            var parts = new List<string>();
            parts.Add(TierBadge(definition, venueTierValue));
            parts.Add((string.IsNullOrEmpty(definition.DisplayNameEn) ? definition.Id : definition.DisplayNameEn)
                + " — " + FormatQualityPrices(definition, balance)
                + " (" + definition.WidthCells + "x" + definition.HeightCells + ")");
            if (definition.Category == ItemCategory.Game)
            {
                parts.Add("Cap " + definition.Capacity + " · Attr " + definition.Attraction);
            }
            else
            {
                if (definition.Attraction != 0) parts.Add("Attr " + definition.Attraction);
                if (definition.Comfort != 0) parts.Add("Comfort " + definition.Comfort);
                if (definition.Security != 0) parts.Add("Security " + definition.Security);
                if (definition.Concealment != 0) parts.Add("Conceal " + definition.Concealment);
            }
            if (definition.NightlyUpkeep > 0)
            {
                parts.Add(HudTextFormatter.FormatCash(definition.NightlyUpkeep) + "/night");
            }
            return string.Join(" · ", parts.ToArray());
        }
    }

    /// <summary>Plan hazır-oluş kontrol listesi satırı (H-20).</summary>
    public class PlanReadinessItem
    {
        public string Id = "";
        public string Label = "";
        public string Detail = "";
        public bool IsOk;
        /// <summary>True ise gece açılışı bu madde sağlanmadan yapılmaz (düğme toast ile durdurur).</summary>
        public bool IsBlocking;
    }

    public class PlanReadinessResult
    {
        public List<PlanReadinessItem> Items = new List<PlanReadinessItem>();
        public bool HasVenue;
        public int ActiveTableCount;
        public int PlacedGameTableCount;
        public int DealerRequiredCount;
        public int MissingDealerCount;
        public int TrashPileCount;
        public int CompletedRenovationCount;
        public int MachineCount;
        public bool HasActiveTable { get { return ActiveTableCount > 0; } }
        public bool HasPlacedTable { get { return PlacedGameTableCount > 0; } }
        /// <summary>
        /// Bloklayan madde yoksa true. Krupiyesiz masa açılışı engellemez
        /// (NightController uyarısı korunur); yalnızca mekânsızlık ve
        /// hiç masa yerleştirilmemiş olması geceyi açtırmaz.
        /// </summary>
        public bool CanOpenNight
        {
            get
            {
                for (int i = 0; i < Items.Count; i++)
                {
                    if (Items[i] != null && Items[i].IsBlocking && !Items[i].IsOk) return false;
                }
                return HasVenue && HasPlacedTable;
            }
        }

        public PlanReadinessItem FirstBlockingFailure()
        {
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i] != null && Items[i].IsBlocking && !Items[i].IsOk) return Items[i];
            }
            return null;
        }
    }

    /// <summary>
    /// H-20 hazır-oluş denetimi. Satırlar VenueSnapshotCalculator (gece anlık görüntüsü),
    /// oda çöp listeleri ve tadilat kayıtlarından türetilir; hiçbir durum değiştirilmez.
    /// Bloklayan: mekân yokluğu ve hiç masa yerleştirilmemiş olması.
    /// Uyarı: krupiyesiz masa, çöp, güç/tadilat (gece uyarıyla yine açılır).
    /// </summary>
    public static class PlanReadinessChecker
    {
        public static PlanReadinessResult Evaluate(GameState state, VenueInstanceState venue, IContentCatalog catalog)
        {
            var result = new PlanReadinessResult();
            result.HasVenue = venue != null;

            VenueNightSnapshot snapshot = null;
            if (venue != null)
            {
                snapshot = VenueSnapshotCalculator.Calculate(state, venue, catalog);
                result.ActiveTableCount = snapshot.ActiveGamePlacements.Count;
                for (int i = 0; i < snapshot.AllPlacements.Count; i++)
                {
                    VenuePlacementSnapshot ps = snapshot.AllPlacements[i];
                    if (ps == null || ps.Item == null || ps.Placement == null || ps.Placement.IsBroken) continue;
                    if (ps.Item.IsMachine) result.MachineCount++;
                    if (ps.Item.Category != ItemCategory.Game || ps.Item.Capacity <= 0) continue;
                    result.PlacedGameTableCount++;
                    if (!VenueSnapshotCalculator.PlacementRequiresDealer(ps.Placement, ps.Item, catalog)) continue;
                    result.DealerRequiredCount++;
                    if (!ps.IsActiveGame) result.MissingDealerCount++;
                }
            }

            if (venue != null && venue.Rooms != null)
            {
                for (int r = 0; r < venue.Rooms.Count; r++)
                {
                    RoomInstanceState room = venue.Rooms[r];
                    if (room == null) continue;
                    if (room.BlockedCells != null) result.TrashPileCount += room.BlockedCells.Count;
                    if (room.CompletedRenovationIds != null) result.CompletedRenovationCount += room.CompletedRenovationIds.Count;
                }
            }
            if (venue != null && venue.CompletedRenovationIds != null)
            {
                result.CompletedRenovationCount += venue.CompletedRenovationIds.Count;
            }

            int machineLimit = catalog != null && catalog.Balance != null
                ? Math.Max(0, catalog.Balance.MaxMachinesWithoutElectrical) : 2;
            bool powerWarning = venue != null && result.MachineCount > 0
                && !GridValidator.IsElectricalInstalled(venue, catalog)
                && result.MachineCount >= machineLimit;

            result.Items.Add(new PlanReadinessItem
            {
                Id = "venue",
                Label = "Venue",
                IsOk = result.HasVenue,
                IsBlocking = true,
                Detail = result.HasVenue
                    ? venue.DisplayName + " · Tier " + (int)Math.Max(1, (int)venue.Tier)
                    : "No venue yet — buy one on the City Map"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "tables",
                Label = "Table placed",
                IsOk = result.HasPlacedTable,
                IsBlocking = true,
                Detail = result.HasActiveTable
                    ? result.ActiveTableCount + " active table(s) ready"
                    : result.HasPlacedTable
                        ? "Table placed but closed tonight (see dealer line below)"
                        : "Place a game table first — an empty night earns nothing"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "dealers",
                Label = "Dealer assigned",
                IsOk = result.MissingDealerCount == 0,
                IsBlocking = false,
                Detail = result.MissingDealerCount == 0
                    ? (result.DealerRequiredCount > 0 ? "All dealer tables staffed" : "No dealer table needs staff")
                    : result.MissingDealerCount + " table(s) closed tonight — assign a dealer"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "trash",
                Label = "Trash cleared",
                IsOk = result.TrashPileCount == 0,
                IsBlocking = false,
                Detail = result.TrashPileCount == 0
                    ? "No trash piles"
                    : result.TrashPileCount + " pile(s) block cells — use Clean trash"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "renovation",
                Label = "Renovation / power",
                IsOk = !powerWarning,
                IsBlocking = false,
                Detail = powerWarning
                    ? "Electrical needed: machine limit (" + machineLimit + ") reached"
                    : (result.CompletedRenovationCount > 0
                        ? result.CompletedRenovationCount + " renovation(s) done"
                        : "No renovations yet (optional)")
            });
            return result;
        }

        /// <summary>"[OK] Dealer assigned — ..." / "[!] ..." satırları.</summary>
        public static string FormatChecklist(PlanReadinessResult result)
        {
            if (result == null || result.Items.Count == 0) return "Readiness: no venue yet.";
            var lines = new List<string>();
            for (int i = 0; i < result.Items.Count; i++)
            {
                PlanReadinessItem item = result.Items[i];
                if (item == null) continue;
                lines.Add((item.IsOk ? "[OK] " : "[!] ") + item.Label + " — " + item.Detail);
            }
            return string.Join("\n", lines.ToArray());
        }
    }

    /// <summary>
    /// H-20 "Tonight's estimate": NightSimulator'ın beklenen değeri.
    /// Müşteri sayısı EconomyCalculator formülü, bahis/gelir CustomerSpawner +
    /// PassiveVenueSimulator beklenen-değer akışıyla (arşetip ağırlıklı bütçe
    /// ortalaması × mahalle × handle × ev avantajı, kapasite ağırlıklı),
    /// giderler snapshot kira/maaş/işletme (+bu gece rüşveti) üzerinden hesaplanır.
    /// RNG tüketilmez, durum değişmez. Aralık: bütçe min/maks senaryoları.
    /// Hırsızlık, onarım, olay ve borç taksiti tahmine dahil değildir.
    /// </summary>
    public class TonightEstimate
    {
        public int Customers;
        public int ExpectedRevenue;
        public int LowRevenue;
        public int HighRevenue;
        public int DrinkRevenue;
        public int Rent;
        public int Wages;
        public int Electricity;
        public int Agreements;
        public int FixedExpenses;
        public int ExpectedNet;
        public int LowNet;
        public int HighNet;
        public bool HasActiveTables;
    }

    public static class TonightEstimateCalculator
    {
        public static TonightEstimate Calculate(GameState state, VenueInstanceState venue, IContentCatalog catalog)
        {
            var estimate = new TonightEstimate();
            if (venue == null) return estimate;

            BalanceConfigData balance = catalog != null && catalog.Balance != null
                ? catalog.Balance : new BalanceConfigData();
            VenueNightSnapshot snapshot = VenueSnapshotCalculator.Calculate(state, venue, catalog);

            estimate.Rent = snapshot.Rent;
            estimate.Wages = snapshot.WagesDue;
            estimate.Electricity = snapshot.Electricity;
            estimate.Agreements = state != null && state.TonightPlan != null
                ? Math.Max(0, state.TonightPlan.BribePaidTonight) : 0;
            if (snapshot.HasAccountant)
            {
                float discount = 1f - EconomyBalanceDefaults.AccountantExpenseDiscountFraction;
                estimate.Rent = (int)Math.Round(estimate.Rent * discount);
                estimate.Electricity = (int)Math.Round(estimate.Electricity * discount);
            }
            estimate.FixedExpenses = estimate.Rent + estimate.Wages + estimate.Electricity + estimate.Agreements;

            estimate.HasActiveTables = snapshot.ActiveGamePlacements.Count > 0;
            if (!estimate.HasActiveTables || snapshot.TotalCapacity <= 0)
            {
                Finish(estimate, 0, 0, 0, 0);
                return estimate;
            }

            float reputation = state != null && state.Resources != null ? state.Resources.Reputation : 0f;
            int customers = new EconomyCalculator().CalculateCustomerCount(
                snapshot.Tier, reputation, snapshot.Attraction, snapshot.TotalCapacity, balance);
            estimate.Customers = customers;
            if (customers <= 0)
            {
                Finish(estimate, 0, 0, 0, 0);
                return estimate;
            }

            float budgetMultiplier = EconomyBalanceDefaults.NeighborhoodBudgetMultiplier(snapshot.Neighborhood);
            float midBet = WeightedBudget(catalog, snapshot.Tier, snapshot.HasVipRoom, 1);
            float lowBet = WeightedBudget(catalog, snapshot.Tier, snapshot.HasVipRoom, 0);
            float highBet = WeightedBudget(catalog, snapshot.Tier, snapshot.HasVipRoom, 2);

            int drinkPerCustomer = (int)Math.Round(snapshot.BarRevenuePerCustomer);
            estimate.DrinkRevenue = drinkPerCustomer * customers;

            int gamingMid = (int)Math.Round(customers * GamingRevenuePerCustomer(snapshot, midBet, budgetMultiplier));
            int gamingLow = (int)Math.Round(customers * GamingRevenuePerCustomer(snapshot, lowBet, budgetMultiplier));
            int gamingHigh = (int)Math.Round(customers * GamingRevenuePerCustomer(snapshot, highBet, budgetMultiplier));

            Finish(estimate, gamingMid + estimate.DrinkRevenue,
                gamingLow + estimate.DrinkRevenue, gamingHigh + estimate.DrinkRevenue, estimate.DrinkRevenue);
            return estimate;
        }

        private static void Finish(TonightEstimate estimate, int expectedRevenue, int lowRevenue, int highRevenue, int drinkRevenue)
        {
            estimate.ExpectedRevenue = Math.Max(0, expectedRevenue);
            estimate.LowRevenue = Math.Min(estimate.ExpectedRevenue, Math.Max(0, lowRevenue));
            estimate.HighRevenue = Math.Max(estimate.ExpectedRevenue, Math.Max(0, highRevenue));
            estimate.DrinkRevenue = drinkRevenue;
            estimate.ExpectedNet = estimate.ExpectedRevenue - estimate.FixedExpenses;
            estimate.LowNet = estimate.LowRevenue - estimate.FixedExpenses;
            estimate.HighNet = estimate.HighRevenue - estimate.FixedExpenses;
        }

        /// <summary>Kapasite ağırlıklı oyun geliri/müşteri (CustomerSpawner beklenen değeri).</summary>
        private static float GamingRevenuePerCustomer(VenueNightSnapshot snapshot, float avgBudgetBet, float budgetMultiplier)
        {
            float weighted = 0f;
            int capSum = 0;
            for (int i = 0; i < snapshot.ActiveGamePlacements.Count; i++)
            {
                VenuePlacementSnapshot ps = snapshot.ActiveGamePlacements[i];
                if (ps == null || ps.Item == null) continue;
                int cap = Math.Max(0, ps.Item.Capacity);
                if (cap <= 0) continue;
                float handle = EconomyBalanceDefaults.HandleFactorFor(ps.GameKind);
                int handleCap = EconomyBalanceDefaults.HandleCapPerCustomerFor(ps.GameKind);
                float expectedBet = Math.Min(avgBudgetBet * budgetMultiplier * handle, handleCap);
                weighted += cap * expectedBet * ps.HouseEdge * (1f - ps.DealerLossRatio);
                capSum += cap;
            }
            return capSum > 0 ? weighted / capSum : 0f;
        }

        /// <summary>Arşetip ağırlıklı (risk ayarlı) bütçe: 0=min, 1=orta, 2=maks.</summary>
        private static float WeightedBudget(IContentCatalog catalog, VenueTier tier, bool hasVipRoom, int mode)
        {
            if (catalog == null || catalog.Archetypes == null) return 0f;
            double weighted = 0;
            double weights = 0;
            int tierValue = (int)tier;
            for (int i = 0; i < catalog.Archetypes.Count; i++)
            {
                CustomerArchetypeData a = catalog.Archetypes[i];
                if (a == null || a.MinTier > tierValue) continue;
                float w = EconomyBalanceDefaults.ArchetypeWeightFor(tier, a.Kind, a.Weight, hasVipRoom);
                if (a.Kind == CustomerArchetypeKind.Whale && !hasVipRoom) w = 0f;
                if (w <= 0f) continue;
                float budget = mode == 0
                    ? Math.Max(0, a.BudgetMin)
                    : mode == 2
                        ? Math.Max(a.BudgetMin, a.BudgetMax)
                        : (Math.Max(0, a.BudgetMin) + Math.Max(a.BudgetMin, a.BudgetMax)) / 2f;
                float risk = a.RiskAppetite > 0f && !float.IsNaN(a.RiskAppetite) ? a.RiskAppetite : 1f;
                weighted += w * budget * risk;
                weights += w;
            }
            return weights > 0 ? (float)(weighted / weights) : 0f;
        }

        public static string Format(TonightEstimate estimate)
        {
            if (estimate == null) return "Tonight's estimate: —";
            if (!estimate.HasActiveTables)
            {
                return "Tonight's estimate: no active table — revenue $0 · fixed costs "
                    + HudTextFormatter.FormatCash(estimate.FixedExpenses) + " (rent+wages+upkeep)";
            }
            return "Tonight's estimate: ~" + estimate.Customers + " customers · revenue "
                + HudTextFormatter.FormatCash(estimate.LowRevenue) + "–"
                + HudTextFormatter.FormatCash(estimate.HighRevenue)
                + " (expected " + HudTextFormatter.FormatCash(estimate.ExpectedRevenue) + ")"
                + " · fixed " + HudTextFormatter.FormatCash(estimate.FixedExpenses)
                + " · net " + HudTextFormatter.FormatCash(estimate.LowNet) + "–"
                + HudTextFormatter.FormatCash(estimate.HighNet);
        }
    }

    /// <summary>
    /// H-25 yerleştirme modu denetleyicisi (dünya tarafı): eşya seçilince hayalet
    /// footprint imleç hücresinde yeşil (geçerli) / kırmızı (geçersiz) görünür,
    /// sol tık yerleştirir/taşıma adımını tamamlar, R döndürür (D-25 dört çeyrek
    /// tur; sprite aynası ItemPlacementView'de), Esc iptal eder. Yerleşmiş eşya
    /// hücresine tıklamak seçer; Move/Rotate/Sell/Assign aksiyonları Plan
    /// panelindeki seçim düğmelerinden bu denetleyici üzerinden çalışır.
    /// Fare yalnızca oyun içi girdidir; bu sınıf gerçek imleci sürmez.
    /// </summary>
    public class PlacementModeController : MonoBehaviour
    {
        private BuildManager _buildManager;
        private StaffManager _staffManager;
        private GameSession _session;
        private VenuePlacementSync _placementSync;
        private PauseSettingsPanel _pausePanel;
        private Transform _itemsRoot;
        private Camera _worldCamera;

        private ItemDefinitionData _pendingItem;
        private ItemQuality _pendingQuality = ItemQuality.Standard;
        private ThemeKind _pendingTheme = ThemeKind.None;
        private int _rotationQuarterTurns;
        private int _ghostX;
        private int _ghostY;
        private bool _hasGhostCell;
        private string _selectedPlacementId = "";

        private int _pauseRestoreFrame = -1;
        private GameObject _ghostRoot;
        private readonly List<SpriteRenderer> _ghostCells = new List<SpriteRenderer>();
        private SpriteRenderer _ghostItemRenderer;
        private Sprite _diamondSprite;

        public event Action ModeChanged;

        public PlacementInteractionMode Mode { get; private set; }
        public string SelectedPlacementId { get { return _selectedPlacementId ?? ""; } }
        public ItemPlacementState SelectedPlacement { get; private set; }
        public ItemDefinitionData PendingItem { get { return _pendingItem; } }
        public ItemQuality PendingQuality { get { return _pendingQuality; } }
        public int GhostRotationQuarterTurns { get { return _rotationQuarterTurns; } }
        public bool HasGhostCell { get { return _hasGhostCell; } }
        public PlacementGhostPreview CurrentGhost { get; private set; }

        /// <summary>Plan paneli ipucu satırı: geçerli mod + tuş sözleşmesi.</summary>
        public string HintText
        {
            get
            {
                if (Mode == PlacementInteractionMode.Buying && _pendingItem != null)
                {
                    return "Placing " + _pendingItem.DisplayNameEn + " (" + PlacementLogic.QualityDisplayName(_pendingQuality)
                        + ") — click a cell to place · R rotate · Esc cancel";
                }
                if (Mode == PlacementInteractionMode.Moving && SelectedPlacement != null)
                {
                    return "Moving " + SelectedPlacement.ItemDefinitionId
                        + " — click a cell to drop it there · R rotate · Esc cancel";
                }
                if (Mode == PlacementInteractionMode.Selected && SelectedPlacement != null)
                {
                    string name = SelectedPlacementName();
                    return "Selected: " + name + " — use Move/Rotate/Sell/Assign below · Esc cancel";
                }
                return "Pick an item from the catalog, then click a cell on the grid to place it.";
            }
        }

        public string SelectedPlacementName()
        {
            if (SelectedPlacement == null) return "";
            IContentCatalog catalog = ResolveCatalog();
            ItemDefinitionData def;
            if (catalog != null && catalog.TryGetItem(SelectedPlacement.ItemDefinitionId, out def)
                && def != null && !string.IsNullOrEmpty(def.DisplayNameEn))
            {
                return def.DisplayNameEn;
            }
            return SelectedPlacement.ItemDefinitionId;
        }

        public int SelectedSellValue()
        {
            return PlacementLogic.SellValueFor(SelectedPlacement, ResolveCatalog());
        }

        private void OnEnable()
        {
            ResolveReferences();
        }

        private void OnDisable()
        {
            RestorePauseNow();
            HideGhost();
        }

        private void Update()
        {
            // Esc iptalinden sonraki karede duraklatma geri acilir; aksi halde
            // ayni karedeki wasPressedThisFrame ile panel yeniden acilabilirdi.
            if (_pauseRestoreFrame >= 0 && Time.frameCount >= _pauseRestoreFrame)
            {
                RestorePauseNow();
            }
            ResolveReferences();
            if (_buildManager == null || _session == null || _session.State == null) return;
            if (_session.State.CurrentPhase != NightPhase.Plan)
            {
                if (Mode != PlacementInteractionMode.None) CancelPlacement();
                return;
            }
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && !IsTextInputFocused())
            {
                if (keyboard.escapeKey.wasPressedThisFrame && Mode != PlacementInteractionMode.None)
                {
                    CancelOrDeselect();
                    return;
                }
                if (keyboard.rKey.wasPressedThisFrame)
                {
                    RotateByInput();
                }
            }

            Mouse mouse = Mouse.current;
            Camera camera = ResolveCamera();
            if (mouse == null || camera == null) return;

            Vector2 pointer = mouse.position.ReadValue();
            if (IsPointerOverUi()) return;

            Vector3 world = camera.ScreenToWorldPoint(new Vector3(pointer.x, pointer.y,
                -camera.transform.position.z));
            Vector3 origin = ResolveItemsOrigin();
            int cellX, cellY;
            PlacementLogic.WorldToRoomCell(world.x, world.y, origin.x, origin.y, out cellX, out cellY);

            if (Mode == PlacementInteractionMode.Buying || Mode == PlacementInteractionMode.Moving)
            {
                _ghostX = cellX;
                _ghostY = cellY;
                _hasGhostCell = true;
                RefreshGhostPreview();
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                HandleCellClick(cellX, cellY);
            }
        }

        // --- Mod giriş/çıkışları (Plan paneli düğmeleri bunları çağırır) ---

        public bool BeginBuyPlacement(ItemDefinitionData item, ItemQuality quality, ThemeKind theme)
        {
            ResolveReferences();
            if (item == null || _buildManager == null) { Toast("Build manager is unavailable."); return false; }
            RoomInstanceState room = FirstRoom();
            if (room == null)
            {
                Toast("No venue room yet — buy a venue on the city map first.");
                return false;
            }
            VenueInstanceState venue = ActiveVenue();
            if (venue != null && PlacementLogic.IsTierLocked(item, (int)venue.Tier))
            {
                Toast(item.DisplayNameEn + " is Tier " + item.MinTier + " — it unlocks at a higher venue tier.");
                return false;
            }
            _pendingItem = item;
            _pendingQuality = quality;
            _pendingTheme = theme;
            _rotationQuarterTurns = 0;
            _hasGhostCell = false;
            CurrentGhost = null;
            _selectedPlacementId = "";
            SelectedPlacement = null;
            Mode = PlacementInteractionMode.Buying;
            SetPauseSuppressed(true);
            RefreshGhostPreview();
            RaiseModeChanged();
            return true;
        }

        public bool BeginMoveSelected()
        {
            ResolveReferences();
            if (Mode != PlacementInteractionMode.Selected || SelectedPlacement == null)
            {
                Toast("Select a placed item first.");
                return false;
            }
            IContentCatalog catalog = ResolveCatalog();
            ItemDefinitionData def;
            if (catalog == null || !catalog.TryGetItem(SelectedPlacement.ItemDefinitionId, out def) || def == null)
            {
                Toast("Unknown item — cannot move it.");
                return false;
            }
            _pendingItem = def;
            _pendingQuality = SelectedPlacement.Quality;
            _rotationQuarterTurns = BuildFootprint.NormalizeQuarterTurns(SelectedPlacement.RotationQuarterTurns);
            _ghostX = SelectedPlacement.GridX;
            _ghostY = SelectedPlacement.GridY;
            _hasGhostCell = true;
            Mode = PlacementInteractionMode.Moving;
            SetPauseSuppressed(true);
            RefreshGhostPreview();
            RaiseModeChanged();
            return true;
        }

        public void CancelPlacement()
        {
            Mode = PlacementInteractionMode.None;
            _pendingItem = null;
            _selectedPlacementId = "";
            SelectedPlacement = null;
            CurrentGhost = null;
            _hasGhostCell = false;
            SetPauseSuppressed(false);
            HideGhost();
            NotifySelectionToSync();
            RaiseModeChanged();
        }

        /// <summary>Esc: hayalet/taşıma iptal (seçime dön), seçimdeyken seçimden çık.</summary>
        public void CancelOrDeselect()
        {
            if (Mode == PlacementInteractionMode.Buying)
            {
                CancelPlacement();
            }
            else if (Mode == PlacementInteractionMode.Moving)
            {
                Mode = PlacementInteractionMode.Selected;
                _pendingItem = null;
                CurrentGhost = null;
                _hasGhostCell = false;
                SetPauseSuppressed(false);
                HideGhost();
                NotifySelectionToSync();
                RaiseModeChanged();
            }
            else if (Mode == PlacementInteractionMode.Selected)
            {
                CancelPlacement();
            }
        }

        /// <summary>R tuşu: hayalette sonraki çeyrek tur; seçimdeyse yerleşmiş eşyayı anında döndür.</summary>
        public bool RotateByInput()
        {
            if (Mode == PlacementInteractionMode.Buying || Mode == PlacementInteractionMode.Moving)
            {
                _rotationQuarterTurns = PlacementLogic.NextRotationQuarterTurns(_rotationQuarterTurns);
                RefreshGhostPreview();
                RaiseModeChanged();
                return true;
            }
            if (Mode == PlacementInteractionMode.Selected)
            {
                return RotateSelected();
            }
            return false;
        }

        public bool RotateSelected()
        {
            ResolveReferences();
            RoomInstanceState room = RoomOfSelected();
            if (room == null || SelectedPlacement == null || _buildManager == null) return false;
            BuildOperationResult result = _buildManager.TryRotateItem(room, SelectedPlacement.PlacementId);
            if (result != null && result.Success)
            {
                AudioManager.Click();
                RefreshSelectedPlacement(room);
                Toast("Rotated " + SelectedPlacementName() + ".");
                RaiseModeChanged();
                return true;
            }
            PlacementMessage(PlacementFeedback.ForFailure(
                result != null ? result.ReasonCode : "", SelectedPlacementName(), true));
            return false;
        }

        public bool SellSelected()
        {
            ResolveReferences();
            RoomInstanceState room = RoomOfSelected();
            if (room == null || SelectedPlacement == null || _buildManager == null) return false;
            string name = SelectedPlacementName();
            BuildOperationResult result = _buildManager.TrySellItem(room, SelectedPlacement.PlacementId);
            if (result != null && result.Success)
            {
                AudioManager.Click();
                Toast("Sold " + name + " for " + HudTextFormatter.FormatCash(result.CashRefunded) + " (50%).");
                CancelPlacement();
                return true;
            }
            PlacementMessage(PlacementFeedback.ForFailure(
                result != null ? result.ReasonCode : "", name, false));
            return false;
        }

        public bool AssignDealerToSelected()
        {
            ResolveReferences();
            if (SelectedPlacement == null)
            {
                Toast("Select a table first.");
                return false;
            }
            GameState state = _session != null ? _session.State : (_buildManager != null ? _buildManager.State : null);
            bool ok = _staffManager != null
                ? _staffManager.CycleDealerAssignment(SelectedPlacement.PlacementId)
                : StaffManager.CycleDealerAssignment(state, SelectedPlacement.PlacementId);
            Toast(ok ? "Dealer assigned." : "No idle dealer to assign.");
            if (ok && _session != null) _session.RaiseStateChanged();
            RaiseModeChanged();
            return ok;
        }

        // --- Hücre tıklama dağıtımı (saf mantık PlacementLogic üzerinden) ---

        /// <summary>Sol tık: hayalet aktifse onay/yerleştir; değilse hücredeki eşyayı seç.</summary>
        public bool HandleCellClick(int cellX, int cellY)
        {
            ResolveReferences();
            if (_buildManager == null) return false;
            RoomInstanceState room = FirstRoom();
            if (room == null) return false;
            VenueInstanceState venue = ActiveVenue();
            GameState state = _session != null ? _session.State : _buildManager.State;
            IContentCatalog catalog = ResolveCatalog();

            if (Mode == PlacementInteractionMode.Buying)
            {
                PlacementGhostPreview preview = PlacementLogic.EvaluateGhost(state, venue, room,
                    _pendingItem, _pendingQuality, cellX, cellY, _rotationQuarterTurns, "", catalog);
                CurrentGhost = preview;
                UpdateGhostVisual(preview);
                if (!preview.IsValid)
                {
                    // FIX-11 (r10): ham anahtar yok; tek mesajlık krem kart (öncekini ezer).
                    PlacementMessage(PlacementFeedback.ForInvalidPlacement(
                        preview != null ? preview.ReasonCode : "", false));
                    return true;
                }
                BuildOperationResult result;
                if (_pendingItem.Category == ItemCategory.Game)
                {
                    result = _buildManager.TryBuyAndPlace(room, _pendingItem.Id, _pendingQuality, cellX, cellY, _rotationQuarterTurns);
                }
                else
                {
                    ThemeKind effectiveTheme = _pendingTheme != ThemeKind.None
                        ? _pendingTheme
                        : (room.ActiveTheme != ThemeKind.None ? room.ActiveTheme : _pendingItem.Theme);
                    result = _buildManager.TryBuyAndPlace(room, _pendingItem.Id, _pendingQuality, cellX, cellY, _rotationQuarterTurns, effectiveTheme);
                }
                string placedName = _pendingItem.DisplayNameEn;
                if (result != null && result.Success)
                {
                    AudioManager.Click();
                    PlacementMessage("Placed " + placedName + " ("
                        + PlacementLogic.QualityDisplayName(_pendingQuality) + ").");
                    SelectPlacement(result.PlacementId, room);
                }
                else
                {
                    PlacementMessage(PlacementFeedback.ForFailure(
                        result != null ? result.ReasonCode : "", placedName, false));
                }
                return true;
            }

            if (Mode == PlacementInteractionMode.Moving)
            {
                if (SelectedPlacement == null) { CancelPlacement(); return true; }
                PlacementGhostPreview preview = PlacementLogic.EvaluateGhost(state, venue, room,
                    _pendingItem, SelectedPlacement.Quality, cellX, cellY, _rotationQuarterTurns,
                    SelectedPlacement.PlacementId, catalog);
                CurrentGhost = preview;
                UpdateGhostVisual(preview);
                if (!preview.IsValid)
                {
                    PlacementMessage(PlacementFeedback.ForInvalidPlacement(
                        preview != null ? preview.ReasonCode : "", true));
                    return true;
                }
                string movingName = SelectedPlacementName();
                BuildOperationResult result = _buildManager.TryMoveItem(room, SelectedPlacement.PlacementId,
                    cellX, cellY, _rotationQuarterTurns);
                if (result != null && result.Success)
                {
                    AudioManager.Click();
                    PlacementMessage("Moved " + movingName + ".");
                    Mode = PlacementInteractionMode.Selected;
                    _pendingItem = null;
                    CurrentGhost = null;
                    SetPauseSuppressed(false);
                    RefreshSelectedPlacement(room);
                    HideGhost();
                    NotifySelectionToSync();
                }
                else
                {
                    PlacementMessage(PlacementFeedback.ForFailure(
                        result != null ? result.ReasonCode : "", movingName, true));
                }
                RaiseModeChanged();
                return true;
            }

            ItemPlacementState clicked = PlacementLogic.FindPlacementAtCell(room, cellX, cellY);
            if (clicked != null)
            {
                return SelectPlacement(clicked.PlacementId, room);
            }
            if (Mode == PlacementInteractionMode.Selected)
            {
                CancelPlacement();
                return true;
            }
            return false;
        }

        public bool SelectPlacement(string placementId, RoomInstanceState room)
        {
            if (room == null || string.IsNullOrEmpty(placementId)) return false;
            ItemPlacementState placement = BuildVenueService.FindPlacement(room, placementId);
            if (placement == null) return false;
            _selectedPlacementId = placementId;
            SelectedPlacement = placement;
            Mode = PlacementInteractionMode.Selected;
            _pendingItem = null;
            CurrentGhost = null;
            SetPauseSuppressed(true);
            HideGhost();
            NotifySelectionToSync();
            RaiseModeChanged();
            return true;
        }

        public void ClearSelectionIf(string placementId)
        {
            if (!string.IsNullOrEmpty(placementId) && SelectedPlacement != null
                && SelectedPlacement.PlacementId == placementId)
            {
                CancelPlacement();
            }
        }

        // --- Hayalet görseli ---

        private void RefreshGhostPreview()
        {
            if (Mode != PlacementInteractionMode.Buying && Mode != PlacementInteractionMode.Moving) return;
            if (_pendingItem == null || !_hasGhostCell) { HideGhost(); return; }
            RoomInstanceState room = FirstRoom();
            VenueInstanceState venue = ActiveVenue();
            GameState state = _session != null ? _session.State : (_buildManager != null ? _buildManager.State : null);
            IContentCatalog catalog = ResolveCatalog();
            string excludeId = Mode == PlacementInteractionMode.Moving && SelectedPlacement != null
                ? SelectedPlacement.PlacementId : "";
            ItemQuality quality = Mode == PlacementInteractionMode.Moving && SelectedPlacement != null
                ? SelectedPlacement.Quality : _pendingQuality;
            CurrentGhost = PlacementLogic.EvaluateGhost(state, venue, room, _pendingItem, quality,
                _ghostX, _ghostY, _rotationQuarterTurns, excludeId, catalog);
            UpdateGhostVisual(CurrentGhost);
        }

        private void UpdateGhostVisual(PlacementGhostPreview preview)
        {
            if (preview == null) { HideGhost(); return; }
            EnsureGhostVisual();
            if (_ghostRoot == null) return;
            _ghostRoot.SetActive(true);

            Color tint = preview.IsValid
                ? ItemPlacementView.GhostValidColor
                : ItemPlacementView.GhostInvalidColor;
            int needed = Math.Max(1, preview.WidthCells) * Math.Max(1, preview.HeightCells);
            while (_ghostCells.Count < needed)
            {
                _ghostCells.Add(CreateGhostCell());
            }
            int index = 0;
            for (int y = 0; y < preview.HeightCells; y++)
            {
                for (int x = 0; x < preview.WidthCells; x++)
                {
                    SpriteRenderer cell = _ghostCells[index++];
                    IsoWorldPosition center = IsometricGridMath.GridCellCenterToWorld(
                        preview.GridX + x, preview.GridY + y);
                    cell.transform.localPosition = new Vector3(center.X, center.Y, 0f);
                    cell.color = tint;
                    cell.sortingOrder = VenueSorting.ClampBelowUi(VenueSorting.ItemOrder(
                        IsometricGridMath.GetSortingOrder(preview.GridX + x, preview.GridY + y)) + 8);
                    cell.gameObject.SetActive(true);
                }
            }
            for (int i = index; i < _ghostCells.Count; i++)
            {
                _ghostCells[i].gameObject.SetActive(false);
            }

            if (_ghostItemRenderer != null)
            {
                Sprite sprite = ResolveGhostSprite(preview);
                _ghostItemRenderer.sprite = sprite;
                _ghostItemRenderer.gameObject.SetActive(sprite != null);
                if (sprite != null)
                {
                    IsoWorldPosition center = IsometricGridMath.FootprintCenterToWorld(
                        preview.GridX, preview.GridY, preview.WidthCells, preview.HeightCells);
                    _ghostItemRenderer.transform.localPosition = new Vector3(center.X, center.Y, 0f);
                    _ghostItemRenderer.flipX = ItemPlacementView.IsMirroredQuarterTurn(preview.RotationQuarterTurns);
                    _ghostItemRenderer.color = preview.IsValid
                        ? new Color(1f, 1f, 1f, 0.55f) : new Color(1f, 0.5f, 0.5f, 0.4f);
                    _ghostItemRenderer.sortingOrder = VenueSorting.ClampBelowUi(VenueSorting.ItemOrder(
                        IsometricGridMath.GetSortingOrder(preview.GridX, preview.GridY,
                            preview.WidthCells, preview.HeightCells)) + 9);
                }
            }
        }

        private Sprite ResolveGhostSprite(PlacementGhostPreview preview)
        {
            try
            {
                if (_placementSync == null)
                    _placementSync = FindAnyObjectByType<VenuePlacementSync>(FindObjectsInactive.Include);
            }
            catch (Exception) { return null; }
            if (_placementSync == null || preview == null) return null;
            return _placementSync.ResolveSpriteFor(preview.ItemDefinitionId, preview.Quality, _pendingTheme);
        }

        private void EnsureGhostVisual()
        {
            if (_ghostRoot != null) return;
            Vector3 origin = ResolveItemsOrigin();
            var rootObj = new GameObject("PlacementGhostRoot");
            rootObj.transform.position = origin;
            _ghostRoot = rootObj;
            _diamondSprite = CreateDiamondSprite();

            var itemObj = new GameObject("GhostItem");
            itemObj.transform.SetParent(_ghostRoot.transform, false);
            var renderer = itemObj.AddComponent<SpriteRenderer>();
            renderer.sortingLayerName = "Default";
            _ghostItemRenderer = renderer;
            itemObj.SetActive(false);
        }

        private SpriteRenderer CreateGhostCell()
        {
            var obj = new GameObject("GhostCell");
            obj.transform.SetParent(_ghostRoot.transform, false);
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = _diamondSprite;
            renderer.sortingLayerName = "Default";
            return renderer;
        }

        private static Sprite CreateDiamondSprite()
        {
            const int width = 64;
            const int height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Abs(x - width * 0.5f + 0.5f) / (width * 0.5f);
                    float dy = Mathf.Abs(y - height * 0.5f + 0.5f) / (height * 0.5f);
                    float fill = dx + dy;
                    pixels[y * width + x] = fill <= 0.92f
                        ? new Color(1f, 1f, 1f, 1f)
                        : new Color(1f, 1f, 1f, 0f);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f), 64f);
        }

        private void HideGhost()
        {
            if (_ghostRoot != null) _ghostRoot.SetActive(false);
        }

        // --- Çözümleme / yardımcılar ---

        private void ResolveReferences()
        {
            if (_session == null) _session = GameSession.Instance;
            if (_buildManager == null)
            {
                _buildManager = GetComponent<BuildManager>();
                if (_buildManager == null)
                    _buildManager = FindAnyObjectByType<BuildManager>(FindObjectsInactive.Include);
            }
            if (_staffManager == null)
            {
                _staffManager = GetComponent<StaffManager>();
                if (_staffManager == null)
                    _staffManager = FindAnyObjectByType<StaffManager>(FindObjectsInactive.Include);
            }
            if (_placementSync == null)
            {
                _placementSync = GetComponent<VenuePlacementSync>();
                if (_placementSync == null)
                    _placementSync = FindAnyObjectByType<VenuePlacementSync>(FindObjectsInactive.Include);
            }
            if (_buildManager != null && _session != null && _session.State != null
                && (_buildManager.State == null || _buildManager.Catalog == null))
            {
                IContentCatalog catalog = GameBootstrap.SnapshotOf(_session);
                if (catalog != null) _buildManager.Initialize(_session.State, catalog);
            }
        }

        private IContentCatalog ResolveCatalog()
        {
            if (_buildManager != null && _buildManager.Catalog != null) return _buildManager.Catalog;
            if (_session != null && _session.Catalog != null) return _session.Catalog;
            return null;
        }

        private VenueInstanceState ActiveVenue()
        {
            if (_session != null && _session.State != null) return _session.GetActiveVenue();
            return _buildManager != null ? _buildManager.ActiveVenue : null;
        }

        private RoomInstanceState FirstRoom()
        {
            VenueInstanceState venue = ActiveVenue();
            if (venue == null || venue.Rooms == null || venue.Rooms.Count == 0) return null;
            return venue.Rooms[0];
        }

        private RoomInstanceState RoomOfSelected()
        {
            if (SelectedPlacement == null) return null;
            VenueInstanceState venue = ActiveVenue();
            if (venue == null || venue.Rooms == null) return null;
            for (int i = 0; i < venue.Rooms.Count; i++)
            {
                RoomInstanceState room = venue.Rooms[i];
                if (room != null && BuildVenueService.FindPlacement(room, SelectedPlacement.PlacementId) != null)
                {
                    return room;
                }
            }
            return null;
        }

        private void RefreshSelectedPlacement(RoomInstanceState room)
        {
            if (SelectedPlacement == null) return;
            ItemPlacementState found = room != null
                ? BuildVenueService.FindPlacement(room, SelectedPlacement.PlacementId) : null;
            if (found != null) SelectedPlacement = found;
        }

        private Camera ResolveCamera()
        {
            if (_worldCamera != null) return _worldCamera;
            _worldCamera = Camera.main;
            return _worldCamera;
        }

        private Vector3 ResolveItemsOrigin()
        {
            if (_itemsRoot == null)
            {
                GameObject root = GameObject.Find("ItemsRoot");
                _itemsRoot = root != null ? root.transform : transform;
            }
            return _itemsRoot.position;
        }

        private void NotifySelectionToSync()
        {
            ResolveReferences();
            if (_placementSync != null)
            {
                _placementSync.SetSelectedPlacementId(
                    Mode == PlacementInteractionMode.Selected || Mode == PlacementInteractionMode.Moving
                        ? _selectedPlacementId : "");
            }
        }

        private void SetPauseSuppressed(bool suppressed)
        {
            if (suppressed)
            {
                _pauseRestoreFrame = -1;
                ResolvePausePanel();
                if (_pausePanel != null) _pausePanel.enabled = false;
            }
            else
            {
                _pauseRestoreFrame = Time.frameCount + 1;
            }
        }

        private void RestorePauseNow()
        {
            _pauseRestoreFrame = -1;
            ResolvePausePanel();
            if (_pausePanel != null) _pausePanel.enabled = true;
        }

        private void ResolvePausePanel()
        {
            try
            {
                if (_pausePanel == null)
                    _pausePanel = FindAnyObjectByType<PauseSettingsPanel>(FindObjectsInactive.Include);
            }
            catch (Exception) { _pausePanel = null; }
        }

        private static bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private static bool IsTextInputFocused()
        {
            var selected = EventSystem.current != null
                ? EventSystem.current.currentSelectedGameObject : null;
            return selected != null && selected.GetComponentInParent<TMPro.TMP_InputField>() != null;
        }

        private void Toast(string message)
        {
            if (_session != null) _session.ShowToast(message);
        }

        /// <summary>
        /// FIX-11 (r10): yerleştirme/taşıma/rotate/sell geri bildirimi tek mesajlık
        /// krem karta gider (önceki mesajı ezer, kuyruk biriktirmez, 3 sn sonra kaybolur).
        /// </summary>
        private void PlacementMessage(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (ToastView.RequestPlacementMessage(message)) return;
            Toast(message);
        }

        private void RaiseModeChanged()
        {
            if (ModeChanged != null) ModeChanged();
            if (_session != null) _session.RaiseStateChanged();
        }
    }
}
