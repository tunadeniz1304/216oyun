using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.WP8
{
    /// <summary>
    /// VEN-M-03 (P-A Gece yaşam döngüsü): karar kartı (DecisionEvent) geceyi
    /// bitirmez. Open → DecisionEvent → Open döngüsünde personel ve müşteri
    /// GameObject'leri yok edilip yeniden yaratılmaz; kimlik (aynı örnek) ve
    /// konum korunur, hiçbir müşteri kapıya dönmez. Gece görseli yalnız gerçek
    /// gece sonunda (Report/Plan, mod değişimi, yeni gece) kapanır/yeniden kurulur.
    /// Not: edit modda Object.Destroy hata loglar; döngüde herhangi bir silme
    /// olursa test bu yüzden de kalır.
    /// </summary>
    [TestFixture]
    public class VenueCrowdLifecycleTests
    {
        private GameObject _host;

        [TearDown]
        public void TearDown()
        {
            GameObject crowdRoot = GameObject.Find("VenueCrowdRoot");
            if (crowdRoot != null) Object.DestroyImmediate(crowdRoot);
            if (_host != null) Object.DestroyImmediate(_host);
            _host = null;
        }

        // ---------------------------------------------------------------- saf karar

        [Test]
        public void Decision_DecisionEventIsPartOfTheNight_OnlyRealNightEndCleansUp()
        {
            const int night = 6;
            // Gece başlamadan.
            Assert.AreEqual(VenueCrowdController.NightVisualAction.None,
                VenueCrowdController.DecideNightVisualAction(false, 0, NightMode.Venue, NightPhase.Plan, night));
            Assert.AreEqual(VenueCrowdController.NightVisualAction.BeginNight,
                VenueCrowdController.DecideNightVisualAction(false, 0, NightMode.Venue, NightPhase.Open, night));
            Assert.AreEqual(VenueCrowdController.NightVisualAction.None,
                VenueCrowdController.DecideNightVisualAction(false, 0, NightMode.Street, NightPhase.Open, night),
                "sokak gecesi mekân kalabalığı kurmaz");

            // Gece sürerken: Open ↔ DecisionEvent hiçbir şey yapmaz.
            Assert.AreEqual(VenueCrowdController.NightVisualAction.None,
                VenueCrowdController.DecideNightVisualAction(true, night, NightMode.Venue, NightPhase.DecisionEvent, night),
                "karar kartı geceyi bitirmemeli (VEN-M-03)");
            Assert.AreEqual(VenueCrowdController.NightVisualAction.None,
                VenueCrowdController.DecideNightVisualAction(true, night, NightMode.Venue, NightPhase.Open, night),
                "karardan Open'a dönüş geceyi yeniden kurmamalı (VEN-M-03)");

            // Gerçek gece sonu.
            Assert.AreEqual(VenueCrowdController.NightVisualAction.EndNight,
                VenueCrowdController.DecideNightVisualAction(true, night, NightMode.Venue, NightPhase.Report, night));
            Assert.AreEqual(VenueCrowdController.NightVisualAction.EndNight,
                VenueCrowdController.DecideNightVisualAction(true, night, NightMode.Venue, NightPhase.Plan, night));
            Assert.AreEqual(VenueCrowdController.NightVisualAction.EndNight,
                VenueCrowdController.DecideNightVisualAction(true, night, NightMode.Street, NightPhase.Open, night));
            // Plan görülmeden yeni gece numarası: yeni gece olarak yeniden kur.
            Assert.AreEqual(VenueCrowdController.NightVisualAction.BeginNight,
                VenueCrowdController.DecideNightVisualAction(true, night, NightMode.Venue, NightPhase.Open, night + 1));

            Assert.IsTrue(VenueCrowdController.IsVenueNightRunning(NightMode.Venue, NightPhase.DecisionEvent));
            Assert.IsFalse(VenueCrowdController.IsVenueNightRunning(NightMode.Venue, NightPhase.Report));
        }

        // ---------------------------------------------------------------- GameObject sürekliliği

        [Test]
        public void OpenDecisionOpen_KeepsStaffAndCustomerObjects_IdentityAndPosition()
        {
            VenueNightSnapshot snapshot = MakeSnapshot();
            int arrivals = 0;
            _host = new GameObject("VenueCrowdLifecycleTests_Host");
            VenueCrowdController controller = _host.AddComponent<VenueCrowdController>();
            controller.UseHeadlessSources(() => snapshot, () => arrivals);

            var state = new GameState();
            state.CurrentMode = NightMode.Venue;
            state.NightNumber = 6;
            state.CurrentPhase = NightPhase.Plan;
            controller.TickNightLifecycle(state);
            Assert.IsNull(GameObject.Find("VenueCrowdRoot"), "Plan fazında gece kalabalığı kurulmaz");

            // Gece açılır: personel + 4 müşteri.
            state.CurrentPhase = NightPhase.Open;
            arrivals = 4;
            controller.TickNightLifecycle(state);
            controller.TickNightLifecycle(state);

            List<StaffView> staff = CollectStaff();
            List<CustomerView> customers = CollectCustomers();
            Assert.Greater(staff.Count, 0, "gece açılınca personel görünür");
            Assert.AreEqual(4, customers.Count, "gelen 4 müşteri görünür");

            // Müşteriler yolun ortasında (yürüyüş tween'i sürerken) yakalanmış gibi:
            // kapı konumundan farklı, her biri ayrı noktaya taşı.
            for (int i = 0; i < customers.Count; i++)
            {
                customers[i].transform.position += new Vector3(0.37f * (i + 1), 0.21f * (i + 1), 0f);
            }
            Dictionary<Component, Vector3> staffBefore = Positions(staff);
            Dictionary<Component, Vector3> customersBefore = Positions(customers);

            // Karar kartı açılır; birkaç kare geçer. Sim duraklı olsa da varış
            // sayısı artsa bile karar sırasında yeni müşteri eklenmez.
            state.CurrentPhase = NightPhase.DecisionEvent;
            arrivals = 6;
            for (int frame = 0; frame < 3; frame++) controller.TickNightLifecycle(state);

            AssertSameObjectsAndPositions(staffBefore, CollectStaff(), "karar sırasında personel");
            AssertSameObjectsAndPositions(customersBefore, CollectCustomers(), "karar sırasında müşteri");
            AssertNoneExiting(CollectCustomers(), "karar sırasında");

            // Karar kapanır, gece sürer: eski nesneler aynen yerinde, yeni varışlar eklenir.
            state.CurrentPhase = NightPhase.Open;
            controller.TickNightLifecycle(state);
            controller.TickNightLifecycle(state);

            AssertSameObjectsAndPositions(staffBefore, CollectStaff(), "karardan dönüşte personel");
            List<CustomerView> after = CollectCustomers();
            Assert.AreEqual(6, after.Count, "karardan sonra yeni varışlar eklenir, eskiler yeniden doğmaz");
            var afterSet = new HashSet<Component>(after);
            foreach (KeyValuePair<Component, Vector3> pair in customersBefore)
            {
                Assert.IsTrue(pair.Key != null && afterSet.Contains(pair.Key), "karar öncesi müşteri aynı nesne olarak kalmalı");
                Assert.AreEqual(pair.Value, pair.Key.transform.position, "karar öncesi müşteri kapıya ışınlanmamalı");
            }
            AssertNoneExiting(after, "karardan dönüşte");
        }

        // ---------------------------------------------------------------- yardımcılar

        private static List<StaffView> CollectStaff()
        {
            var list = new List<StaffView>();
            GameObject root = GameObject.Find("VenueCrowdRoot");
            if (root == null) return list;
            StaffView[] views = root.GetComponentsInChildren<StaffView>(true);
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i].gameObject.name.StartsWith("Staff_")) list.Add(views[i]);
            }
            return list;
        }

        private static List<CustomerView> CollectCustomers()
        {
            var list = new List<CustomerView>();
            GameObject root = GameObject.Find("VenueCrowdRoot");
            if (root == null) return list;
            CustomerView[] views = root.GetComponentsInChildren<CustomerView>(true);
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i].gameObject.name.StartsWith("Customer_")) list.Add(views[i]);
            }
            return list;
        }

        // Kimlik = aynı UnityEngine.Object örneği (referans); yeniden yaratılan nesne farklı anahtardır.
        private static Dictionary<Component, Vector3> Positions<T>(List<T> views) where T : Component
        {
            var map = new Dictionary<Component, Vector3>();
            for (int i = 0; i < views.Count; i++) map[views[i]] = views[i].transform.position;
            return map;
        }

        private static void AssertSameObjectsAndPositions<T>(Dictionary<Component, Vector3> before, List<T> now, string label)
            where T : Component
        {
            Assert.AreEqual(before.Count, now.Count, label + ": sayı değişmemeli");
            for (int i = 0; i < now.Count; i++)
            {
                Vector3 position;
                Assert.IsTrue(before.TryGetValue(now[i], out position),
                    label + ": nesne yeniden yaratılmış (" + now[i].gameObject.name + ")");
                Assert.AreEqual(position, now[i].transform.position, label + ": konum korunmalı (" + now[i].gameObject.name + ")");
            }
        }

        private static void AssertNoneExiting(List<CustomerView> customers, string label)
        {
            for (int i = 0; i < customers.Count; i++)
            {
                Assert.IsFalse(customers[i].IsExiting, label + ": müşteri kapıya yürümemeli (" + customers[i].gameObject.name + ")");
            }
        }

        private static VenueNightSnapshot MakeSnapshot()
        {
            StaffMemberState dealerHilo = MakeStaff("staff_dealer_a", StaffRoleKind.Dealer, "place_hilo");
            StaffMemberState dealerRoulette = MakeStaff("staff_dealer_b", StaffRoleKind.Dealer, "place_roulette");
            StaffMemberState bartender = MakeStaff("staff_bar_a", StaffRoleKind.Bartender, "");
            StaffMemberState waiter = MakeStaff("staff_waiter_a", StaffRoleKind.Waiter, "");

            var snap = new VenueNightSnapshot();
            snap.Tier = VenueTier.Tier1;
            snap.WorkingStaff = new List<StaffMemberState> { dealerHilo, dealerRoulette, bartender, waiter };
            snap.AllPlacements = new List<VenuePlacementSnapshot>
            {
                MakePlacement("place_roulette", 3, 1, 2, 2, "roulette_table", ItemCategory.Game, GameKind.Roulette, 6, true, dealerRoulette),
                MakePlacement("place_hilo", 1, 1, 1, 1, "hilo_table", ItemCategory.Game, GameKind.HiLo, 4, true, dealerHilo),
                MakePlacement("place_bar", 4, 0, 2, 1, "bar_counter", ItemCategory.Service, GameKind.None, 0, false, null),
            };
            snap.AllPlacements[2].IsActiveGame = false;
            snap.ActiveGamePlacements = new List<VenuePlacementSnapshot> { snap.AllPlacements[0], snap.AllPlacements[1] };
            return snap;
        }

        private static VenuePlacementSnapshot MakePlacement(
            string placementId, int gridX, int gridY, int width, int height,
            string itemId, ItemCategory category, GameKind gameKind, int capacity,
            bool requiresDealer, StaffMemberState dealer)
        {
            var item = new ItemDefinitionData();
            item.Id = itemId;
            item.Category = category;
            item.GameKind = gameKind;
            item.Capacity = capacity;
            item.RequiresDealer = requiresDealer;

            var placement = new ItemPlacementState();
            placement.PlacementId = placementId;
            placement.ItemDefinitionId = itemId;
            placement.GameKind = gameKind;
            placement.GridX = gridX;
            placement.GridY = gridY;
            placement.WidthCells = width;
            placement.HeightCells = height;

            var ps = new VenuePlacementSnapshot();
            ps.Placement = placement;
            ps.Item = item;
            ps.GameKind = gameKind;
            ps.IsActiveGame = category == ItemCategory.Game;
            ps.Dealer = dealer;
            return ps;
        }

        private static StaffMemberState MakeStaff(string id, StaffRoleKind role, string assignedPlacement)
        {
            var member = new StaffMemberState();
            member.StaffId = id;
            member.RoleKind = role;
            member.AssignedPlacementId = assignedPlacement ?? "";
            member.DisplayName = id;
            member.Skill = 3;
            member.Loyalty = 3;
            return member;
        }
    }
}
