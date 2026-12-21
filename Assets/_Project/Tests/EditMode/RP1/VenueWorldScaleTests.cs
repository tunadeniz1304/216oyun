using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.RP1
{
    /// <summary>
    /// M13-F: tek dünya ölçeği (VenueWorldScale). HE-23: varsayılan 0,85 (D-30 Ek 13); Override = 1 iken
    /// eski hesaplar birebir aynıdır; 0,85 / 0,70 için karakter ve eşya boyutları orantılı, ayak noktası (pivot) sabittir; zemin/duvar
    /// ölçüleri etkilenmez; Override sıfırlanır.
    /// </summary>
    public class VenueWorldScaleTests
    {
        private const float Tol = 0.0001f;
        private const float CanvasWorld = 12f; // 768x1024 tuval @ PPU 64 -> yükseklik 16; rastgele örnek 12

        [SetUp]
        public void SetUp() { VenueWorldScale.ResetOverride(); }

        private GameObject _host;

        [TearDown]
        public void TearDown()
        {
            GameObject crowdRoot = GameObject.Find("VenueCrowdRoot");
            if (crowdRoot != null) Object.DestroyImmediate(crowdRoot);
            if (_host != null) Object.DestroyImmediate(_host);
            _host = null;
            VenueWorldScale.ResetOverride();
        }

        // ------------------------------------------------------------ varsayılan / Override

        [Test]
        public void DefaultFactorIs085_AndOverrideIsNull()
        {
            Assert.AreEqual(0.85f, VenueWorldScale.DefaultFactor, 0f);
            Assert.IsNull(VenueWorldScale.Override);
            Assert.AreEqual(0.85f, VenueWorldScale.Factor, 0f);
            Assert.AreEqual(0.62f * 0.85f, VenueWorldScale.Scaled(0.62f), Tol);
        }

        [Test]
        public void Override_SetsFactor_AndResetClears()
        {
            VenueWorldScale.Override = 0.85f;
            Assert.AreEqual(0.85f, VenueWorldScale.Factor, Tol);
            VenueWorldScale.ResetOverride();
            Assert.IsNull(VenueWorldScale.Override);
            Assert.AreEqual(VenueWorldScale.DefaultFactor, VenueWorldScale.Factor, 0f);
            VenueWorldScale.Override = 0.7f;
            VenueWorldScale.Override = null;
            Assert.AreEqual(VenueWorldScale.DefaultFactor, VenueWorldScale.Factor, 0f);
        }

        [Test]
        public void Override_IsClampedToSafeRange_AndInvalidValuesFallBack()
        {
            VenueWorldScale.Override = 0f;
            Assert.AreEqual(VenueWorldScale.MinFactor, VenueWorldScale.Factor, 0f);
            VenueWorldScale.Override = 99f;
            Assert.AreEqual(VenueWorldScale.MaxFactor, VenueWorldScale.Factor, 0f);
            VenueWorldScale.Override = float.NaN;
            Assert.AreEqual(VenueWorldScale.DefaultFactor, VenueWorldScale.Factor, 0f);
        }

        [Test]
        public void Changed_FiresOnlyWhenValueChanges()
        {
            int fired = 0;
            System.Action handler = () => fired++;
            VenueWorldScale.Changed += handler;
            try
            {
                VenueWorldScale.Override = 0.85f;
                VenueWorldScale.Override = 0.85f;
                VenueWorldScale.ResetOverride();
                VenueWorldScale.ResetOverride();
                Assert.AreEqual(2, fired);
            }
            finally { VenueWorldScale.Changed -= handler; }
        }

        // ------------------------------------------------------------ karakter

        [Test]
        public void Character_AtFactorOne_MatchesLegacyFormula()
        {
            VenueWorldScale.Override = 1f;
            const float target = 1.05f;
            float legacyScale = target / (CanvasWorld * 0.75f);
            float legacyLift = (0.5f - 0.10f) * CanvasWorld * legacyScale;
            float scale = VenueWorldScale.CharacterUniformScale(CanvasWorld, target);
            Assert.AreEqual(legacyScale, scale, Tol);
            Assert.AreEqual(legacyLift, VenueWorldScale.CharacterFootLift(CanvasWorld, scale), Tol);
            Assert.AreEqual(0.75f, CustomerView.VisibleHeightFraction, 0f);
            Assert.AreEqual(0.10f, CustomerView.FootBottomFraction, 0f);
        }

        [TestCase(0.85f)]
        [TestCase(0.70f)]
        public void Character_ScalesProportionally_AndKeepsFootPivot(float factor)
        {
            const float target = 1.05f;
            VenueWorldScale.Override = 1f;
            float baseScale = VenueWorldScale.CharacterUniformScale(CanvasWorld, target);
            float baseLift = VenueWorldScale.CharacterFootLift(CanvasWorld, baseScale);
            VenueWorldScale.Override = factor;
            float scale = VenueWorldScale.CharacterUniformScale(CanvasWorld, target);
            float lift = VenueWorldScale.CharacterFootLift(CanvasWorld, scale);
            Assert.AreEqual(baseScale * factor, scale, Tol);
            // Görünür boy hedefin faktör katı.
            Assert.AreEqual(target * factor, CanvasWorld * VenueWorldScale.CharacterVisibleHeightFraction * scale, Tol);
            // Ayak noktası: merkez (ayak + lift) ile tuval altı arası = ayak tabanı payı; ayak çapada sabit.
            float footWorldFromCenter = lift - (0.5f - VenueWorldScale.CharacterFootBottomFraction) * CanvasWorld * scale;
            Assert.AreEqual(0f, footWorldFromCenter, Tol);
            Assert.AreEqual(baseLift * factor, lift, Tol);
        }

        [Test]
        public void Character_InvalidCanvasHeight_ReturnsZero()
        {
            Assert.AreEqual(0f, VenueWorldScale.CharacterUniformScale(0f, 1.05f), 0f);
            Assert.AreEqual(0f, VenueWorldScale.CharacterUniformScale(-3f, 1.05f), 0f);
        }

        // ------------------------------------------------------------ eşya

        [Test]
        public void Item_AtFactorOne_ScalesAreLegacy()
        {
            VenueWorldScale.Override = 1f;
            Assert.AreEqual(1.38f, ItemPlacementView.ScaleForFootprint(2, 2), 0f);
            Assert.AreEqual(1.70f, ItemPlacementView.ScaleForFootprint(2, 1), 0f);
            Assert.AreEqual(1.70f, ItemPlacementView.ScaleForFootprint(1, 3), 0f);
            Assert.AreEqual(1.0f, ItemPlacementView.ScaleForFootprint(1, 1), 0f);
            Assert.AreEqual(1.0f, ItemPlacementView.ScaleForFootprint(0, 0), 0f);
        }

        [TestCase(0.85f)]
        [TestCase(0.70f)]
        public void Item_ScaleIsProportionalToFactor(float factor)
        {
            VenueWorldScale.Override = factor;
            Assert.AreEqual(1.38f * factor, ItemPlacementView.ScaleForFootprint(2, 2), Tol);
            Assert.AreEqual(1.70f * factor, ItemPlacementView.ScaleForFootprint(2, 1), Tol);
            Assert.AreEqual(1.0f * factor, ItemPlacementView.ScaleForFootprint(1, 1), Tol);
            // Taban (faktörsüz) hesap değişmez.
            Assert.AreEqual(1.38f, ItemPlacementView.BaseScaleForFootprint(2, 2), 0f);
        }

        [Test]
        public void SelectionRing_StaysOnFootprintGrid_NotAffectedByFactor()
        {
            float before = ItemPlacementView.SelectionRingScaleForFootprint(2, 2);
            VenueWorldScale.Override = 0.7f;
            Assert.AreEqual(before, ItemPlacementView.SelectionRingScaleForFootprint(2, 2), 0f);
        }

        // ------------------------------------------------------------ zemin / duvar sabitleri

        [Test]
        public void FloorGridConstants_AreUnaffected()
        {
            float cellX = IsometricGridMath.CellSizeX;
            float cellY = IsometricGridMath.CellSizeY;
            IsoWorldPosition a = IsometricGridMath.GridCellCenterToWorld(3, 2);
            VenueWorldScale.Override = 0.7f;
            Assert.AreEqual(cellX, IsometricGridMath.CellSizeX, 0f);
            Assert.AreEqual(cellY, IsometricGridMath.CellSizeY, 0f);
            IsoWorldPosition b = IsometricGridMath.GridCellCenterToWorld(3, 2);
            Assert.AreEqual(a.X, b.X, 0f);
            Assert.AreEqual(a.Y, b.Y, 0f);
        }

        // ------------------------------------------------------------ planlayıcı ofsetleri

        private static VenueNightSnapshot Snapshot()
        {
            var room = new RoomInstanceState
            {
                RoomInstanceId = "r-main", RoomDefinitionId = "main_hall", Kind = RoomKind.MainHall,
                GridWidth = 10, GridHeight = 8,
                Placements = new List<ItemPlacementState>
                {
                    new ItemPlacementState { PlacementId = "p_bar", ItemDefinitionId = "bar_counter", GridX = 6, GridY = 4, WidthCells = 1, HeightCells = 2 },
                    new ItemPlacementState { PlacementId = "p_rou", ItemDefinitionId = "roulette_table", GridX = 3, GridY = 1, WidthCells = 2, HeightCells = 2 }
                }
            };
            var venue = new VenueInstanceState { Tier = VenueTier.Tier1 };
            venue.Rooms = new List<RoomInstanceState> { room };
            var waiter = new StaffMemberState { StaffId = "w1", RoleKind = StaffRoleKind.Waiter, DisplayName = "w1" };
            var bartender = new StaffMemberState { StaffId = "b1", RoleKind = StaffRoleKind.Bartender, DisplayName = "b1" };
            var dealer = new StaffMemberState { StaffId = "d1", RoleKind = StaffRoleKind.Dealer, DisplayName = "d1", AssignedPlacementId = "p_rou" };
            var snap = new VenueNightSnapshot { Venue = venue, Tier = VenueTier.Tier1 };
            snap.WorkingStaff = new List<StaffMemberState> { waiter, bartender, dealer };
            snap.AllPlacements = new List<VenuePlacementSnapshot>
            {
                new VenuePlacementSnapshot
                {
                    Placement = room.Placements[0],
                    Item = new ItemDefinitionData { Id = "bar_counter", Category = ItemCategory.Service },
                    GameKind = GameKind.None
                },
                new VenuePlacementSnapshot
                {
                    Placement = room.Placements[1],
                    Item = new ItemDefinitionData { Id = "roulette_table", Category = ItemCategory.Game, GameKind = GameKind.Roulette, Capacity = 6, RequiresDealer = true },
                    GameKind = GameKind.Roulette, IsActiveGame = true, Dealer = dealer
                }
            };
            snap.ActiveGamePlacements = new List<VenuePlacementSnapshot> { snap.AllPlacements[1] };
            return snap;
        }

        [Test]
        public void Planner_AtFactorOne_KeepsLegacyAnchorOffsets()
        {
            VenueWorldScale.Override = 1f;
            VenueNightSnapshot snap = Snapshot();
            VenueCrowdPlan plan = VenueCrowdPlanner.BuildPlan(snap, 0, 1, true);
            VenueSeatSlot rou = plan.Slots.Find(s => s.PlacementId == "p_rou");
            VenueSeatSlot bar = plan.Slots.Find(s => s.PlacementId == "p_bar");
            VenueStaffAssignment dealer = plan.Staff.Find(a => a.RoleKind == StaffRoleKind.Dealer);
            VenueStaffAssignment bartender = plan.Staff.Find(a => a.RoleKind == StaffRoleKind.Bartender);
            Assert.AreEqual(0.62f, dealer.OffsetY, 0f);
            Assert.AreEqual(rou.CenterY + 0.62f, dealer.WorldY, 0.0001f);
            Assert.AreEqual(0.85f, bartender.OffsetX, 0f);
            Assert.AreEqual(0.25f, bartender.OffsetY, 0f);
            Assert.AreEqual(bar.CenterX + 0.85f, bartender.WorldX, 0.0001f);
            VenueTableStatusInfo status = VenueCrowdPlanner.BuildTableStatuses(plan.Slots, true).Find(s => s.PlacementId == "p_rou");
            Assert.IsNotNull(status);
            Assert.AreEqual(rou.CenterY + 0.95f, status.WorldY, 0.0001f);
        }

        [TestCase(0.85f)]
        [TestCase(0.70f)]
        public void Planner_AnchorOffsetsScaleAroundTablePivot(float factor)
        {
            VenueNightSnapshot snap = Snapshot();
            VenueWorldScale.Override = factor;
            VenueCrowdPlan plan = VenueCrowdPlanner.BuildPlan(snap, 0, 1, true);
            VenueSeatSlot rou = plan.Slots.Find(s => s.PlacementId == "p_rou");
            VenueSeatSlot bar = plan.Slots.Find(s => s.PlacementId == "p_bar");
            VenueStaffAssignment dealer = plan.Staff.Find(a => a.RoleKind == StaffRoleKind.Dealer);
            VenueStaffAssignment bartender = plan.Staff.Find(a => a.RoleKind == StaffRoleKind.Bartender);
            // Masa/bar merkezi (pivot) ölçekten bağımsız: yalnız ofsetler değişir.
            Assert.AreEqual(0.62f * factor, dealer.OffsetY, Tol);
            Assert.AreEqual(rou.CenterX, dealer.WorldX, Tol);
            Assert.AreEqual(rou.CenterY + 0.62f * factor, dealer.WorldY, Tol);
            Assert.AreEqual(0.85f * factor, bartender.OffsetX, Tol);
            Assert.AreEqual(bar.CenterY + 0.25f * factor, bartender.WorldY, Tol);
            VenueTableStatusInfo status = VenueCrowdPlanner.BuildTableStatuses(plan.Slots, true).Find(s => s.PlacementId == "p_rou");
            Assert.AreEqual(rou.CenterY + 0.95f * factor, status.WorldY, Tol);
        }

        // ------------------------------------------------------------ HE-23: ambient misafir ölçeği

        private static VenueNightSnapshot AmbientSnapshot()
        {
            var room = new RoomInstanceState
            {
                RoomInstanceId = "r-main", RoomDefinitionId = "main_hall", Kind = RoomKind.MainHall,
                GridWidth = 10, GridHeight = 8,
                Placements = new List<ItemPlacementState>
                {
                    new ItemPlacementState { PlacementId = "place_roulette", ItemDefinitionId = "roulette_table", GameKind = GameKind.Roulette, GridX = 3, GridY = 1, WidthCells = 2, HeightCells = 2 },
                    new ItemPlacementState { PlacementId = "place_bar", ItemDefinitionId = "bar_counter", GridX = 7, GridY = 0, WidthCells = 2, HeightCells = 1 }
                }
            };
            var venue = new VenueInstanceState { Tier = VenueTier.Tier1 };
            venue.Rooms = new List<RoomInstanceState> { room };
            var dealer = new StaffMemberState { StaffId = "d1", RoleKind = StaffRoleKind.Dealer, DisplayName = "d1", AssignedPlacementId = "place_roulette", Skill = 3, Loyalty = 3 };
            var bartender = new StaffMemberState { StaffId = "b1", RoleKind = StaffRoleKind.Bartender, DisplayName = "b1", Skill = 3, Loyalty = 3 };
            var snap = new VenueNightSnapshot { Venue = venue, Tier = VenueTier.Tier1 };
            snap.WorkingStaff = new List<StaffMemberState> { dealer, bartender };
            snap.AllPlacements = new List<VenuePlacementSnapshot>
            {
                new VenuePlacementSnapshot
                {
                    Placement = room.Placements[0],
                    Item = new ItemDefinitionData { Id = "roulette_table", Category = ItemCategory.Game, GameKind = GameKind.Roulette, Capacity = 6, RequiresDealer = true },
                    GameKind = GameKind.Roulette, IsActiveGame = true, Dealer = dealer
                },
                new VenuePlacementSnapshot
                {
                    Placement = room.Placements[1],
                    Item = new ItemDefinitionData { Id = "bar_counter", Category = ItemCategory.Service },
                    GameKind = GameKind.None
                }
            };
            snap.ActiveGamePlacements = new List<VenuePlacementSnapshot> { snap.AllPlacements[0] };
            return snap;
        }

        private VenueCrowdController NewHeadlessController(VenueNightSnapshot snapshot)
        {
            _host = new GameObject("VenueWorldScaleTests_Host");
            var controller = _host.AddComponent<VenueCrowdController>();
            controller.UseHeadlessSources(() => snapshot, () => 0);
            return controller;
        }

        private static List<Transform> AmbientGuests()
        {
            var list = new List<Transform>();
            GameObject root = GameObject.Find("VenueCrowdRoot");
            if (root == null) return list;
            foreach (Transform child in root.transform)
                if (child.gameObject.activeSelf && child.name.StartsWith("Ambient_") && child.GetComponent<CustomerView>() != null)
                    list.Add(child);
            return list;
        }

        private static bool AmbientDirty(VenueCrowdController controller)
        {
            System.Reflection.FieldInfo f = typeof(VenueCrowdController).GetField(
                "_ambientDirty", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(f, "_ambientDirty alanı bulunamadı");
            return (bool)f.GetValue(controller);
        }

        [Test]
        public void AmbientCrowd_RebuildsWhenWorldScaleChanges()
        {
            VenueNightSnapshot snapshot = AmbientSnapshot();
            VenueCrowdController controller = NewHeadlessController(snapshot);
            var state = new GameState { CurrentMode = NightMode.Venue, NightNumber = 6, CurrentPhase = NightPhase.Plan };
            controller.TickNightLifecycle(state);
            Assert.IsFalse(AmbientDirty(controller), "ilk kurulumdan sonra ambient temiz olmalı");

            VenueWorldScale.Override = 0.7f;
            Assert.IsTrue(AmbientDirty(controller), "dünya ölçeği değişince ambient yeniden kurulmak üzere işaretlenmeli");

            controller.TickNightLifecycle(state);
            Assert.IsFalse(AmbientDirty(controller), "yeniden kurulumdan sonra ambient temiz olmalı");
        }

        [Test]
        public void AmbientGuest_ScaleFollowsWorldScale()
        {
            // Aynı controller üzerinde ölçek canlı değişir: düzeltme (Changed aboneliği + yeniden kurulum)
            // olmadan ambient misafir eski boyutta kalır ve bu test kırılır (HE-23 kök neden).
            VenueNightSnapshot snapshot = AmbientSnapshot();
            var state = new GameState { CurrentMode = NightMode.Venue, NightNumber = 6, CurrentPhase = NightPhase.Plan };

            VenueWorldScale.Override = 1f;
            VenueCrowdController controller = NewHeadlessController(snapshot);
            controller.TickNightLifecycle(state);
            List<Transform> atOne = AmbientGuests();
            Assert.IsNotEmpty(atOne, "plan fazında ambient misafir görünmeli");
            float baseScale = atOne[0].localScale.y;
            Assert.Greater(baseScale, 0f);

            VenueWorldScale.Override = 0.7f;
            controller.TickNightLifecycle(state);
            List<Transform> atSeventy = AmbientGuests();
            Assert.IsNotEmpty(atSeventy);
            Assert.AreEqual(baseScale * 0.7f, atSeventy[0].localScale.y, Tol,
                "ambient misafir boyu, ölçek canlı değişince de dünya ölçeğiyle orantılı olmalı");
        }
    }
}
