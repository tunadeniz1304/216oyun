using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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

        /// <summary>Footprint (sol-üst hücre + boyut) tamamen oda ızgarasının içinde mi?</summary>
        public static bool IsFootprintInsideRoom(RoomInstanceState room, int gridX, int gridY,
            int widthCells, int heightCells)
        {
            if (room == null) return false;
            int width = Math.Max(1, widthCells);
            int height = Math.Max(1, heightCells);
            return gridX >= 0 && gridY >= 0
                && gridX + width <= room.GridWidth
                && gridY + height <= room.GridHeight;
        }

        /// <summary>
        /// A11Y18-01: klavye yerleştirme imleci — ok tuşu adımı. Yeni hücre
        /// (footprint) odanın içinde kalıyorsa true ve koordinatları verir;
        /// kenarda engellenir.
        /// </summary>
        public static bool TryStepCell(RoomInstanceState room, int cellX, int cellY, int dx, int dy,
            int width, int height, out int nextX, out int nextY)
        {
            nextX = cellX;
            nextY = cellY;
            if (room == null || (dx == 0 && dy == 0)) return false;
            int nx = cellX + dx;
            int ny = cellY + dy;
            if (!IsFootprintInsideRoom(room, nx, ny, width, height)) return false;
            nextX = nx;
            nextY = ny;
            return true;
        }

        /// <summary>
        /// FIX-23 (r10 / VP10-13): seçili eşya için odanın İLK GEÇERLİ hücresini
        /// bulur (soldan sağa, yukarıdan aşağıya). Hayalet yerleştirme moduna
        /// girerken oda dışına/dama zemine düşmesin diye kullanılır. Durum yazmaz.
        /// </summary>
        public static bool TryFindFirstValidCell(GameState state, VenueInstanceState venue,
            RoomInstanceState room, ItemDefinitionData definition, ItemQuality quality,
            int rotationQuarterTurns, string excludePlacementId, IContentCatalog catalog,
            out int gridX, out int gridY)
        {
            gridX = 0;
            gridY = 0;
            if (state == null || venue == null || room == null || definition == null || catalog == null)
            {
                return false;
            }
            int width, height;
            GetRotatedSize(definition, rotationQuarterTurns, out width, out height);
            for (int y = 0; y < room.GridHeight; y++)
            {
                for (int x = 0; x < room.GridWidth; x++)
                {
                    if (!IsFootprintInsideRoom(room, x, y, width, height)) continue;
                    PlacementGhostPreview preview = EvaluateGhost(state, venue, room, definition, quality,
                        x, y, rotationQuarterTurns, excludePlacementId, catalog);
                    if (preview != null && preview.IsValid)
                    {
                        gridX = x;
                        gridY = y;
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Geçerli hücre yoksa (ör. çöp/ocupied dolu oda) hayaletin yine de oda
        /// içinde görünmesi için ızgaraya sığan ilk hücreyi verir.
        /// </summary>
        public static bool TryFindFirstInRoomCell(RoomInstanceState room, ItemDefinitionData definition,
            int rotationQuarterTurns, out int gridX, out int gridY)
        {
            gridX = 0;
            gridY = 0;
            if (room == null || room.GridWidth <= 0 || room.GridHeight <= 0) return false;
            int width = definition != null ? Math.Max(1, definition.WidthCells) : 1;
            int height = definition != null ? Math.Max(1, definition.HeightCells) : 1;
            if (definition != null)
            {
                GetRotatedSize(definition, rotationQuarterTurns, out width, out height);
            }
            width = Math.Max(1, width);
            height = Math.Max(1, height);
            for (int y = 0; y < room.GridHeight; y++)
            {
                for (int x = 0; x < room.GridWidth; x++)
                {
                    if (!IsFootprintInsideRoom(room, x, y, width, height)) continue;
                    gridX = x;
                    gridY = y;
                    return true;
                }
            }
            // Oda footprint'ten küçükse sol-üst köşeye sabitle (kırmızı çerçeve).
            gridX = 0;
            gridY = 0;
            return true;
        }

        /// <summary>Hayaletin üst köşe noktası (dünya, ItemsRoot merkezine göre).</summary>
        public static Vector2 FootprintTopAnchor(int gridX, int gridY, int widthCells, int heightCells)
        {
            IsoWorldPosition top = IsometricGridMath.GridCellCenterToWorld(gridX, gridY);
            return new Vector2(top.X, top.Y + 0.25f);
        }

        /// <summary>Ayak izi dış çerçevesinin dört köşesi (dünya, saat yönü: üst-sağ-alt-sol).</summary>
        public static void FootprintCorners(int gridX, int gridY, int widthCells, int heightCells,
            out Vector2 top, out Vector2 right, out Vector2 bottom, out Vector2 left)
        {
            int w = Math.Max(1, widthCells);
            int h = Math.Max(1, heightCells);
            IsoWorldPosition topLeft = IsometricGridMath.GridCellCenterToWorld(gridX, gridY);
            IsoWorldPosition topRight = IsometricGridMath.GridCellCenterToWorld(gridX + w - 1, gridY);
            IsoWorldPosition bottomRight = IsometricGridMath.GridCellCenterToWorld(gridX + w - 1, gridY + h - 1);
            IsoWorldPosition bottomLeft = IsometricGridMath.GridCellCenterToWorld(gridX, gridY + h - 1);
            top = new Vector2(topLeft.X, topLeft.Y + 0.25f);
            right = new Vector2(topRight.X + 0.5f, topRight.Y);
            bottom = new Vector2(bottomRight.X, bottomRight.Y - 0.25f);
            left = new Vector2(bottomLeft.X - 0.5f, bottomLeft.Y);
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
        /// HCI18-19: gece ancak hazırlık listesindeki her madde tamamsa açılır.
        /// Mekân/masa/krupiye/çöp/güç eksikken OPEN NIGHT pasiftir ve panel
        /// başlığında somut engel yazar; krupiyesiz masayla gece başlayıp
        /// 3,5 sn'lik uyarı toast'ına düşmez. En az bir aktif masa zorunludur.
        /// </summary>
        public bool CanOpenNight
        {
            get
            {
                for (int i = 0; i < Items.Count; i++)
                {
                    if (Items[i] != null && !Items[i].IsOk) return false;
                }
                return HasVenue && HasPlacedTable && HasActiveTable;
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
    /// HCI18-19: tüm satırlar engelleyicidir — mekân, aktif masa, krupiye, çöp veya
    /// güç eksikken gece açılmaz; OPEN NIGHT pasif kalır ve neden panelde yazar.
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
                IsBlocking = true,
                Detail = result.MissingDealerCount == 0
                    ? (result.DealerRequiredCount > 0 ? "All dealer tables staffed" : "No dealer table needs staff")
                    : result.MissingDealerCount + " table(s) closed tonight — assign a dealer"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "trash",
                Label = "Trash cleared",
                IsOk = result.TrashPileCount == 0,
                IsBlocking = true,
                Detail = result.TrashPileCount == 0
                    ? "No trash piles"
                    : result.TrashPileCount + " pile(s) block cells — use Clean trash"
            });
            result.Items.Add(new PlanReadinessItem
            {
                Id = "renovation",
                Label = "Renovation / power",
                IsOk = !powerWarning,
                IsBlocking = true,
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
    /// FIX-23 (r10 / VP10-13): hayalet ipucu pili ("Click to place · R rotate ·
    /// Esc cancel", 17 px) için 1920×1080 sınır kutusu ve çakışma çözümü.
    /// Saf C# — EditMode'da doğrudan test edilir. Koordinatlar sol-üst orijinli
    /// (x sağa, y aşağı; HudLayout ile aynı sözleşme).
    /// </summary>
    public static class PlacementGhostHintLayout
    {
        public const float HintFontSize = 17f;
        public const float HintWidth = 420f;
        public const float HintHeight = 42f;
        public const float HintCornerRadius = 16f;
        public const float HintPaddingX = 16f;
        public const float ScreenMargin = 24f;
        public const float TopSafe = 112f;
        public const float BottomSafe = 984f;
        public const float PlanSafeGap = 16f;
        public const float Gap = 10f;
        public const string HintText = ItemPlacementView.GhostHintText;

        public static readonly Color SurfaceColor = UiTheme.Navy900;
        public static readonly Color BorderColor = UiTheme.GoldBorder;
        public static readonly Color TextColor = UiTheme.Cream100;

        /// <summary>
        /// İpucu canvas RectTransform'unu kesin 420x42 referans boyutuna sabitler.
        /// Canvas ilk kurulumda ScreenSpaceOverlay boyutunu (1920x1080) korursa
        /// "Pill" görseli tüm ekranı kaplayıp sahneyi karartıyor ve hayalet nesneyi
        /// örtüyordu (26c/15). Her güncellemede açıkça uygulanır.
        /// </summary>
        public static void ApplyHintRect(RectTransform rect, float scale)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(HintWidth, HintHeight);
            rect.localScale = new Vector3(scale, scale, 1f);
        }

        private static Rect[] _blockers;

        /// <summary>İpucu pilinin kaçınması gereken HUD/panel dikdörtgenleri.</summary>
        public static Rect[] Blockers()
        {
            if (_blockers != null) return _blockers;
            _blockers = new Rect[]
            {
                HudLayout.CapsuleGroupRect(),
                HudLayout.LicensedBadgeRect(),
                HudLayout.CityRankBadgeRect(),
                HudLayout.ObjectivesCardRect(),
                HudLayout.PlanPanelRect(),
                HudLayout.BuildActionBarRect(),
                HudLayout.TutorialVenueBubbleRectFor(HudLayout.TutorialVenueBubbleMaxHeight),
                HudLayout.SideChromeButtonRect(0),
                HudLayout.SideChromeButtonRect(1)
            };
            return _blockers;
        }

        public static float RightSafe()
        {
            return HudLayout.PlanPanelLeft - PlanSafeGap;
        }

        /// <summary>Hayaletin üst köşe noktasına göre pili üstte ortalar, ekrana sığdırır.</summary>
        public static Rect ResolveRect(float anchorScreenX, float anchorScreenY)
        {
            return ResolveRect(anchorScreenX, anchorScreenY, Blockers());
        }

        public static Rect ResolveRect(float anchorScreenX, float anchorScreenY, Rect[] blockers)
        {
            var desired = new Rect(
                anchorScreenX - HintWidth * 0.5f,
                anchorScreenY - HintHeight - Gap,
                HintWidth, HintHeight);
            return Resolve(desired, blockers);
        }

        /// <summary>İstenen dikdörtgeni 1920×1080 güvenli alana ve engellere çeker.</summary>
        public static Rect Resolve(Rect desired, Rect[] blockers)
        {
            float minX = ScreenMargin;
            float maxX = RightSafe() - HintWidth;
            float minY = TopSafe;
            float maxY = BottomSafe - HintHeight;
            var clamped = desired;
            clamped.width = HintWidth;
            clamped.height = HintHeight;
            clamped.x = Mathf.Clamp(desired.x, minX, maxX);
            clamped.y = Mathf.Clamp(desired.y, minY, maxY);
            if (blockers == null || blockers.Length == 0) return clamped;
            if (!OverlapsAny(clamped, blockers)) return clamped;

            // Aday konumları: engellerin hemen üstü/altı/sağı/sol uçları ve
            // köşeleri. İstenen merkeze en yakın, hiçbir engelle çakışmayan
            // aday seçilir (sıralı itme yöntemi salınım yapabildiği için).
            var candidates = new List<Rect>(8 + blockers.Length * 8);
            candidates.Add(clamped);
            float desiredCx = desired.x + desired.width * 0.5f;
            float desiredCy = desired.y + desired.height * 0.5f;
            for (int i = 0; i < blockers.Length; i++)
            {
                Rect b = blockers[i];
                float aboveY = b.y - Gap - HintHeight;
                float belowY = b.y + b.height + Gap;
                float leftX = b.x - Gap - HintWidth;
                float rightX = b.x + b.width + Gap;
                float[] xs = { clamped.x, b.x, b.x + b.width - HintWidth };
                float[] ys = { clamped.y, b.y, b.y + b.height - HintHeight };
                for (int k = 0; k < xs.Length; k++)
                {
                    candidates.Add(MakeCandidate(xs[k], aboveY, minX, maxX, minY, maxY));
                    candidates.Add(MakeCandidate(xs[k], belowY, minX, maxX, minY, maxY));
                }
                for (int k = 0; k < ys.Length; k++)
                {
                    candidates.Add(MakeCandidate(leftX, ys[k], minX, maxX, minY, maxY));
                    candidates.Add(MakeCandidate(rightX, ys[k], minX, maxX, minY, maxY));
                }
                candidates.Add(MakeCandidate(leftX, aboveY, minX, maxX, minY, maxY));
                candidates.Add(MakeCandidate(rightX, aboveY, minX, maxX, minY, maxY));
                candidates.Add(MakeCandidate(leftX, belowY, minX, maxX, minY, maxY));
                candidates.Add(MakeCandidate(rightX, belowY, minX, maxX, minY, maxY));
            }
            bool found = false;
            Rect best = clamped;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < candidates.Count; i++)
            {
                Rect c = candidates[i];
                if (OverlapsAny(c, blockers)) continue;
                float cx = c.x + c.width * 0.5f;
                float cy = c.y + c.height * 0.5f;
                float dx = cx - desiredCx;
                float dy = cy - desiredCy;
                float distance = dx * dx + dy * dy;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = c;
                    found = true;
                }
            }
            return found ? best : clamped;
        }

        private static Rect MakeCandidate(float x, float y, float minX, float maxX, float minY, float maxY)
        {
            return new Rect(Mathf.Clamp(x, minX, maxX), Mathf.Clamp(y, minY, maxY), HintWidth, HintHeight);
        }

        public static bool OverlapsAny(Rect rect, Rect[] blockers)
        {
            for (int i = 0; i < blockers.Length; i++)
            {
                if (Overlaps(rect, blockers[i])) return true;
            }
            return false;
        }

        public static bool Overlaps(Rect a, Rect b)
        {
            return a.x < b.x + b.width && a.x + a.width > b.x
                && a.y < b.y + b.height && a.y + a.height > b.y;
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
        private readonly List<SpriteRenderer> _ghostFrameBars = new List<SpriteRenderer>();
        private SpriteRenderer _ghostItemRenderer;
        private Sprite _diamondSprite;
        private Sprite _whitePixelSprite;
        private Canvas _ghostHintCanvas;
        private RectTransform _ghostHintRect;
        private TextMeshProUGUI _ghostHintLabel;
        private Sprite _ghostHintPillSprite;
        private int _visualGhostX;
        private int _visualGhostY;
        private int _visualGhostWidth = 1;
        private int _visualGhostHeight = 1;

        // WP-7 (V03): hayalet hücre/eşya/çerçeve dünya sprite'larının (duvar, kalabalık,
        // eşya) üstünde, tam ekran UI Canvas'ının ve hayalet ipucu canvas'ının (960)
        // altında çizilir. Böylece ince yeşil/kırmızı karo ön duvar veya guest ayağı
        // altında kaybolmaz; sahneyi karartan bir tam ekran overlay yoktur.
        public const int GhostCellSortingOrder = VenueSorting.UiCanvasOrder - 160;
        public const int GhostItemSortingOrder = VenueSorting.UiCanvasOrder - 150;
        public const int GhostFrameSortingOrder = VenueSorting.UiCanvasOrder - 140;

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
                if (keyboard.escapeKey.wasPressedThisFrame && Mode != PlacementInteractionMode.None
                    && !ModalEscapeGuard.ConsumedThisFrame)
                {
                    // REV-05: ESC yerleştirmeyi iptal ettiyse Pause aynı karede açılmasın.
                    ModalEscapeGuard.Consume();
                    CancelOrDeselect();
                    return;
                }
                if (keyboard.rKey.wasPressedThisFrame)
                {
                    RotateByInput();
                }
                // A11Y18-01: yerleştirme modunda ok tuşlarıyla hücre imleci + Enter ile koy.
                if (Mode == PlacementInteractionMode.Buying || Mode == PlacementInteractionMode.Moving)
                {
                    int stepX = 0;
                    int stepY = 0;
                    if (keyboard.leftArrowKey.wasPressedThisFrame) stepX = -1;
                    else if (keyboard.rightArrowKey.wasPressedThisFrame) stepX = 1;
                    if (keyboard.upArrowKey.wasPressedThisFrame) stepY = -1;
                    else if (keyboard.downArrowKey.wasPressedThisFrame) stepY = 1;
                    bool confirm = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
                    if (stepX != 0 || stepY != 0 || confirm)
                    {
                        RoomInstanceState keyboardRoom = FirstRoom();
                        if (keyboardRoom != null)
                        {
                            if (!_hasGhostCell) AssignDefaultGhostCell(keyboardRoom);
                            if (stepX != 0 || stepY != 0)
                            {
                                int moveWidth, moveHeight;
                                PlacementLogic.GetRotatedSize(_pendingItem, _rotationQuarterTurns,
                                    out moveWidth, out moveHeight);
                                int nextX, nextY;
                                if (PlacementLogic.TryStepCell(keyboardRoom, _ghostX, _ghostY, stepX, stepY,
                                    moveWidth, moveHeight, out nextX, out nextY))
                                {
                                    _ghostX = nextX;
                                    _ghostY = nextY;
                                    _hasGhostCell = true;
                                    RefreshGhostPreview();
                                }
                            }
                            if (confirm && _hasGhostCell)
                            {
                                HandleCellClick(_ghostX, _ghostY);
                                return;
                            }
                        }
                    }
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
                // FIX-23 (VP10-13): hayalet yalnız odanın içinde kalır. İmleç
                // oda dışındaki dama zemine çıkınca son geçerli oda hücresi
                // korunur; tıklama yine out_of_bounds mesajını verir.
                int width, height;
                PlacementLogic.GetRotatedSize(_pendingItem, _rotationQuarterTurns, out width, out height);
                RoomInstanceState room = FirstRoom();
                if (!_hasGhostCell)
                {
                    AssignDefaultGhostCell(room);
                }
                if (room != null && PlacementLogic.IsFootprintInsideRoom(room, cellX, cellY, width, height))
                {
                    _ghostX = cellX;
                    _ghostY = cellY;
                    _hasGhostCell = true;
                    RefreshGhostPreview();
                }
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
            if (item == null || _buildManager == null) { Toast("Can't place items right now — try again."); return false; }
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
            // FIX-23 (VP10-13): hayalet ilk açılışta odanın ilk GEÇERLİ
            // hücresine gelir (dama zemin/oda dışı yok).
            AssignDefaultGhostCell(room);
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
            RoomInstanceState moveRoom = FirstRoom();
            if (moveRoom != null)
            {
                int width, height;
                PlacementLogic.GetRotatedSize(_pendingItem, _rotationQuarterTurns, out width, out height);
                if (!PlacementLogic.IsFootprintInsideRoom(moveRoom, _ghostX, _ghostY, width, height))
                {
                    AssignDefaultGhostCell(moveRoom);
                }
            }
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
                // Döndürme footprint'i mevcut hücrede geçersiz kıldıysa (ör.
                // kenarda 2x1 -> 1x2) hayaleti odanın ilk geçerli hücresine oturt.
                if (CurrentGhost != null && !CurrentGhost.IsValid)
                {
                    RoomInstanceState room = FirstRoom();
                    if (TrySnapGhostToValidCell(room))
                    {
                        RefreshGhostPreview();
                    }
                }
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
                Toast(PlacementFeedback.Rotated(SelectedPlacementName()));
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
                Toast(PlacementFeedback.Sold(name, result.CashRefunded));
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
                if (preview != null && PlacementLogic.IsFootprintInsideRoom(
                    room, preview.GridX, preview.GridY, preview.WidthCells, preview.HeightCells))
                {
                    UpdateGhostVisual(preview);
                }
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
                    PlacementMessage(PlacementFeedback.Placed(placedName,
                        PlacementLogic.QualityDisplayName(_pendingQuality)));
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
                if (preview != null && PlacementLogic.IsFootprintInsideRoom(
                    room, preview.GridX, preview.GridY, preview.WidthCells, preview.HeightCells))
                {
                    UpdateGhostVisual(preview);
                }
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
                    PlacementMessage(PlacementFeedback.Moved(movingName));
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

        private void AssignDefaultGhostCell(RoomInstanceState room)
        {
            if (room == null) return;
            VenueInstanceState venue = ActiveVenue();
            GameState state = _session != null ? _session.State : (_buildManager != null ? _buildManager.State : null);
            IContentCatalog catalog = ResolveCatalog();
            string excludeId = Mode == PlacementInteractionMode.Moving && SelectedPlacement != null
                ? SelectedPlacement.PlacementId : "";
            ItemQuality quality = Mode == PlacementInteractionMode.Moving && SelectedPlacement != null
                ? SelectedPlacement.Quality : _pendingQuality;
            int gridX, gridY;
            if (PlacementLogic.TryFindFirstValidCell(state, venue, room, _pendingItem, quality,
                _rotationQuarterTurns, excludeId, catalog, out gridX, out gridY))
            {
                _ghostX = gridX;
                _ghostY = gridY;
                _hasGhostCell = true;
                return;
            }
            if (PlacementLogic.TryFindFirstInRoomCell(room, _pendingItem, _rotationQuarterTurns, out gridX, out gridY))
            {
                _ghostX = gridX;
                _ghostY = gridY;
                _hasGhostCell = true;
                return;
            }
            _hasGhostCell = false;
        }

        private bool TrySnapGhostToValidCell(RoomInstanceState room)
        {
            if (room == null) return false;
            VenueInstanceState venue = ActiveVenue();
            GameState state = _session != null ? _session.State : (_buildManager != null ? _buildManager.State : null);
            IContentCatalog catalog = ResolveCatalog();
            string excludeId = Mode == PlacementInteractionMode.Moving && SelectedPlacement != null
                ? SelectedPlacement.PlacementId : "";
            ItemQuality quality = Mode == PlacementInteractionMode.Moving && SelectedPlacement != null
                ? SelectedPlacement.Quality : _pendingQuality;
            int gridX, gridY;
            if (!PlacementLogic.TryFindFirstValidCell(state, venue, room, _pendingItem, quality,
                _rotationQuarterTurns, excludeId, catalog, out gridX, out gridY))
            {
                return false;
            }
            _ghostX = gridX;
            _ghostY = gridY;
            _hasGhostCell = true;
            return true;
        }

        private void UpdateGhostVisual(PlacementGhostPreview preview)
        {
            if (preview == null) { HideGhost(); return; }
            EnsureGhostVisual();
            if (_ghostRoot == null) return;
            _ghostRoot.SetActive(true);

            bool valid = preview.IsValid;
            Color tint = ItemPlacementView.GhostTint(valid);
            Color cellColor = ItemPlacementView.GhostCellColor(valid);
            Color frameColor = ItemPlacementView.GhostFrameColor(valid);
            int previewWidth = Math.Max(1, preview.WidthCells);
            int previewHeight = Math.Max(1, preview.HeightCells);
            _visualGhostX = preview.GridX;
            _visualGhostY = preview.GridY;
            _visualGhostWidth = previewWidth;
            _visualGhostHeight = previewHeight;

            int needed = previewWidth * previewHeight;
            while (_ghostCells.Count < needed)
            {
                _ghostCells.Add(CreateGhostCell());
            }
            int index = 0;
            for (int y = 0; y < previewHeight; y++)
            {
                for (int x = 0; x < previewWidth; x++)
                {
                    SpriteRenderer cell = _ghostCells[index++];
                    IsoWorldPosition center = IsometricGridMath.GridCellCenterToWorld(
                        preview.GridX + x, preview.GridY + y);
                    cell.transform.localPosition = new Vector3(center.X, center.Y, 0f);
                    cell.color = cellColor;
                    cell.sortingOrder = GhostCellSortingOrder;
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
                        preview.GridX, preview.GridY, previewWidth, previewHeight);
                    _ghostItemRenderer.transform.localPosition = new Vector3(center.X, center.Y, 0f);
                    _ghostItemRenderer.flipX = ItemPlacementView.IsMirroredQuarterTurn(preview.RotationQuarterTurns);
                    _ghostItemRenderer.color = tint;
                    _ghostItemRenderer.sortingOrder = GhostItemSortingOrder;
                }
            }

            UpdateGhostFrame(preview.GridX, preview.GridY, previewWidth, previewHeight, frameColor);
            UpdateGhostHint(valid);
        }

        private void UpdateGhostFrame(int gridX, int gridY, int widthCells, int heightCells, Color frameColor)
        {
            Vector2 top, right, bottom, left;
            PlacementLogic.FootprintCorners(gridX, gridY, widthCells, heightCells,
                out top, out right, out bottom, out left);
            int baseOrder = GhostFrameSortingOrder;
            PlaceGhostFrameBar(0, top, right, frameColor, baseOrder);
            PlaceGhostFrameBar(1, right, bottom, frameColor, baseOrder);
            PlaceGhostFrameBar(2, bottom, left, frameColor, baseOrder);
            PlaceGhostFrameBar(3, left, top, frameColor, baseOrder);
        }

        private void PlaceGhostFrameBar(int index, Vector2 from, Vector2 to, Color color, int sortingOrder)
        {
            if (index < 0 || index >= _ghostFrameBars.Count) return;
            SpriteRenderer bar = _ghostFrameBars[index];
            if (bar == null) return;
            Vector2 delta = to - from;
            float length = Mathf.Sqrt(delta.x * delta.x + delta.y * delta.y);
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            Vector2 mid = (from + to) * 0.5f;
            bar.transform.localPosition = new Vector3(mid.x, mid.y, 0f);
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            // Beyaz 1x1 piksel sprite'ı 1 dünya birimidir; kalınlık ve uzunluk ölçeklenir.
            bar.transform.localScale = new Vector3(length, ItemPlacementView.GhostFrameThickness, 1f);
            bar.color = color;
            bar.sortingOrder = sortingOrder;
            bar.gameObject.SetActive(true);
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
            _whitePixelSprite = CreateWhitePixelSprite();

            var itemObj = new GameObject("GhostItem");
            itemObj.transform.SetParent(_ghostRoot.transform, false);
            var renderer = itemObj.AddComponent<SpriteRenderer>();
            renderer.sortingLayerName = "Default";
            _ghostItemRenderer = renderer;
            itemObj.SetActive(false);

            for (int i = 0; i < 4; i++)
            {
                var barObj = new GameObject("GhostFrame" + i);
                barObj.transform.SetParent(_ghostRoot.transform, false);
                var barRenderer = barObj.AddComponent<SpriteRenderer>();
                barRenderer.sprite = _whitePixelSprite;
                barRenderer.sortingLayerName = "Default";
                _ghostFrameBars.Add(barRenderer);
                barObj.SetActive(false);
            }
            EnsureGhostHint();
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

        private static Sprite CreateWhitePixelSprite()
        {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, 4, 4),
                new Vector2(0.5f, 0.5f), 4f);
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

        // --- FIX-23 (VP10-13): hayalet ipucu pili (dünya-uzayı canvas) ---

        private void EnsureGhostHint()
        {
            if (_ghostHintCanvas != null || _ghostRoot == null) return;
            // FIX-26 (BUG-R11-06/26c): Canvas kökünde Graphic (Image) OLMAMALI.
            // Aynı GameObject'te Canvas+Image root canvas'ı ScreenSpace gibi
            // davranıp ipucu dolgusunu (Navy900) tüm ekrana yayıyor ve sahneyi
            // karartıyordu. Arka plan ayrı bir çocuk "Pill" nesnesindedir.
            var hintObj = new GameObject("GhostHint", typeof(RectTransform));
            hintObj.transform.SetParent(_ghostRoot.transform, false);
            _ghostHintCanvas = hintObj.AddComponent<Canvas>();
            _ghostHintCanvas.renderMode = RenderMode.WorldSpace;
            _ghostHintCanvas.sortingLayerName = "Default";
            _ghostHintCanvas.sortingOrder = VenueSorting.UiCanvasOrder - 40;
            _ghostHintRect = hintObj.GetComponent<RectTransform>();
            PlacementGhostHintLayout.ApplyHintRect(_ghostHintRect, 1f);

            _ghostHintPillSprite = CreateHintPillSprite();
            var pillObj = new GameObject("Pill", typeof(RectTransform), typeof(Image));
            pillObj.transform.SetParent(hintObj.transform, false);
            var pillRect = pillObj.GetComponent<RectTransform>();
            pillRect.anchorMin = Vector2.zero;
            pillRect.anchorMax = Vector2.one;
            pillRect.offsetMin = Vector2.zero;
            pillRect.offsetMax = Vector2.zero;
            var background = pillObj.GetComponent<Image>();
            background.sprite = _ghostHintPillSprite;
            background.type = Image.Type.Sliced;
            background.color = Color.white;
            background.raycastTarget = false;

            var labelObj = new GameObject("Label", typeof(RectTransform));
            labelObj.transform.SetParent(hintObj.transform, false);
            var labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(PlacementGhostHintLayout.HintPaddingX, 4f);
            labelRect.offsetMax = new Vector2(-PlacementGhostHintLayout.HintPaddingX, -4f);
            _ghostHintLabel = labelObj.AddComponent<TextMeshProUGUI>();
            _ghostHintLabel.text = PlacementGhostHintLayout.HintText;
            _ghostHintLabel.fontSize = PlacementGhostHintLayout.HintFontSize;
            _ghostHintLabel.fontSizeMax = PlacementGhostHintLayout.HintFontSize;
            _ghostHintLabel.fontSizeMin = 14f;
            _ghostHintLabel.enableAutoSizing = true;
            _ghostHintLabel.alignment = TextAlignmentOptions.Center;
            _ghostHintLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            _ghostHintLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _ghostHintLabel.overflowMode = TextOverflowModes.Ellipsis;
            _ghostHintLabel.color = PlacementGhostHintLayout.TextColor;
            _ghostHintLabel.raycastTarget = false;
            UiFontRegistry.ApplySemiBold(_ghostHintLabel);
            hintObj.SetActive(false);
        }

        private void UpdateGhostHint(bool valid)
        {
            if (_ghostHintCanvas == null) return;
            _ghostHintCanvas.gameObject.SetActive(true);
            if (_ghostHintRect != null)
                PlacementGhostHintLayout.ApplyHintRect(_ghostHintRect, _ghostHintRect.localScale.x);
            if (_ghostHintLabel != null)
            {
                _ghostHintLabel.text = PlacementGhostHintLayout.HintText;
            }
            UpdateGhostHintTransform();
        }

        private void UpdateGhostHintTransform()
        {
            if (_ghostHintCanvas == null || !_ghostHintCanvas.gameObject.activeSelf) return;
            Camera camera = ResolveCamera();
            if (camera == null || Screen.height <= 0) return;
            Vector3 origin = ResolveItemsOrigin();
            Vector2 topAnchor = PlacementLogic.FootprintTopAnchor(
                _visualGhostX, _visualGhostY, _visualGhostWidth, _visualGhostHeight);
            Vector3 anchorWorld = origin + new Vector3(topAnchor.x, topAnchor.y + 0.22f, 0f);
            Vector3 screen = camera.WorldToScreenPoint(
                new Vector3(anchorWorld.x, anchorWorld.y, Mathf.Abs(camera.transform.position.z)));
            float sx = screen.x * (HudLayout.ReferenceWidth / Mathf.Max(1f, Screen.width));
            float sy = (Screen.height - screen.y) * (HudLayout.ReferenceHeight / Mathf.Max(1f, Screen.height));
            Rect rect = PlacementGhostHintLayout.ResolveRect(sx, sy);
            float pixelX = (rect.x + rect.width * 0.5f) * (Screen.width / HudLayout.ReferenceWidth);
            float pixelY = (HudLayout.ReferenceHeight - (rect.y + rect.height * 0.5f))
                * (Screen.height / HudLayout.ReferenceHeight);
            float worldUnitsPerPixel = camera.orthographicSize * 2f / Mathf.Max(1f, Screen.height);
            Vector3 worldCenter = camera.ScreenToWorldPoint(
                new Vector3(pixelX, pixelY, Mathf.Abs(camera.transform.position.z)));
            worldCenter.z = 0f;
            // Canvas _ghostRoot altında; kök orijin konumunda (0,0,0) ölçek 1.
            float scale = worldUnitsPerPixel;
            PlacementGhostHintLayout.ApplyHintRect(_ghostHintRect, scale);
            _ghostHintRect.position = worldCenter;
        }

        private static Sprite CreateHintPillSprite()
        {
            int w = Mathf.RoundToInt(PlacementGhostHintLayout.HintWidth);
            int h = Mathf.RoundToInt(PlacementGhostHintLayout.HintHeight);
            float radius = PlacementGhostHintLayout.HintCornerRadius;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[w * h];
            Color32 fill = PlacementGhostHintLayout.SurfaceColor;
            Color32 border = PlacementGhostHintLayout.BorderColor;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float qx = Mathf.Max(0f, Mathf.Max(radius - (x + 0.5f), (x + 0.5f) - (w - radius)));
                    float qy = Mathf.Max(0f, Mathf.Max(radius - (y + 0.5f), (y + 0.5f) - (h - radius)));
                    float dist = Mathf.Sqrt(qx * qx + qy * qy);
                    float inside = Mathf.Clamp01(radius - dist + 0.5f);
                    if (inside <= 0f) { pixels[y * w + x] = new Color(0f, 0f, 0f, 0f); continue; }
                    Color c = dist > radius - 2.2f ? border : fill;
                    c.a = 0.94f * inside;
                    pixels[y * w + x] = c;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            sprite.name = "PlacementGhostHintPill";
            return sprite;
        }

        private void LateUpdate()
        {
            if (_ghostRoot == null || !_ghostRoot.activeSelf) return;
            UpdateGhostHintTransform();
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
