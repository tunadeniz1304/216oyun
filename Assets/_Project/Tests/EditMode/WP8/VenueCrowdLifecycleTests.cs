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

        // ---------------------------------------------------------------- GameObject sürekliliği

        [TestCase(false)]
        [TestCase(true)]
        public void Customer_FollowsDepthAndRetracesRouteToDoor(bool exitEarly)
        {
            _host = new GameObject("RouteTest");
            var view = _host.AddComponent<CustomerView>();
            var sprite = _host.GetComponent<SpriteRenderer>();
            var assignment = VenueCrowdPlanner.BuildPlan(MakeSnapshot(), 1, 1, true).Customers[0];
            var origin = new Vector3(2f, -3f, 0f);
            view.ConfigureRoute(assignment, origin, null, Color.white, null);
            var shadow = _host.transform.Find("Shadow").GetComponent<SpriteRenderer>();
            var door = shadow.transform.position;
            Assert.AreEqual(origin.x + assignment.Route[0].X, door.x, 0.001f);
            Assert.AreEqual(origin.y + assignment.Route[0].Y, door.y, 0.001f);
            int initial = sprite.sortingOrder;
            view.Advance(0.15f);
            Assert.Greater(sprite.sortingOrder, initial);
            Assert.Less(sprite.sortingOrder, initial + IsometricGridMath.SortingOrderPerDiagonal);
            Assert.AreEqual(sprite.sortingOrder - 1, shadow.sortingOrder);
            Assert.IsFalse(view.IsSeated);
            if (!exitEarly)
            {
                view.Advance(20f);
                Assert.IsTrue(view.IsSeated);
                Assert.AreEqual(assignment.SortingOrder, sprite.sortingOrder);
            }
            view.BeginExit();
            view.Advance(exitEarly ? 0.16f : 20f);
            Assert.IsTrue(view.HasArrivedAtDoor);
            Assert.AreEqual(initial, sprite.sortingOrder);
            Assert.Less(Vector3.Distance(door, shadow.transform.position), 0.001f);
        }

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
            Assert.IsEmpty(CollectCustomers(), "Plan fazında gerçek müşteri bulunmaz");
            Assert.IsEmpty(CollectStaff(), "Plan fazında vardiya başlamaz");

            // Gece açılır: personel + 4 müşteri.
            state.CurrentPhase = NightPhase.Open;
            arrivals = 4;
            controller.TickNightLifecycle(state, 0f);
            controller.TickNightLifecycle(state, 0.2f);
            Assert.AreEqual(1, CollectCustomers().Count, "kapıda aynı anda tek giriş");
            for (int i = 0; i < 3; i++) controller.TickNightLifecycle(state, 0.5f);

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
            controller.TickNightLifecycle(state, 0.5f);
            controller.TickNightLifecycle(state, 0.5f);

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

        [Test]
        public void Ambient_PlanAndNight_OnlyToggleTailAcrossArrivalsAndDecision()
        {
            VenueNightSnapshot snapshot = MakeSnapshot();
            int arrivals = 0;
            _host = new GameObject("VenueAmbientLifecycleTests_Host");
            var controller = _host.AddComponent<VenueCrowdController>();
            controller.UseHeadlessSources(() => snapshot, () => arrivals);
            var state = new GameState { CurrentMode = NightMode.Venue, NightNumber = 6, CurrentPhase = NightPhase.Plan };
            controller.TickNightLifecycle(state);
            var plan = CollectAmbient();
            Assert.IsNotEmpty(plan);

            state.CurrentPhase = NightPhase.Open;
            controller.TickNightLifecycle(state);
            var open = CollectAmbient();
            // Beklenti sabit sayı değil, planlayıcının kendi kapasite hesabıdır (M13-H): ambient plan boyutu
            // oda zemininin güvenle taşıdığı kadardır (PT19-04'te güvenlik figürü çıkınca 5'ti, 10x10 ana
            // salonla M13-G'den beri 8). Oda büyüyünce sayı da büyür; test yalnız sayının
            // min(plan, hedef - gelen - personel; taban) kuralına uymasını ve yalnız kuyruğun açılıp
            // kapandığını doğrular.
            const VenueTier tier = VenueTier.Tier1;
            int planSize = VenueCrowdPlanner.BuildAmbientAssignments(
                snapshot, tier, state.NightNumber, VenueCrowdPlanner.AmbientTargetTotal(tier)).Count;
            Assert.GreaterOrEqual(planSize, VenueCrowdPlanner.AmbientMinimum(tier), "plan tabanın altına düşmemeli");
            Assert.AreEqual(
                System.Math.Min(planSize, VenueCrowdPlanner.AmbientCountFor(tier, 0, CollectStaff().Count)),
                open.Count, "gece açılışında ambient sayısı kapasite kuralına uymalı");
            foreach (var pair in plan) Assert.AreSame(pair.Value, open[pair.Key]);
            var positions = Positions(new List<SpriteRenderer>(open.Values));
            var sprites = new Dictionary<string, Sprite>();
            foreach (var pair in open)
            {
                sprites.Add(pair.Key, pair.Value.sprite);
                Assert.IsNotNull(pair.Value.GetComponent<CrowdIdleBob>());
                Assert.IsNull(pair.Value.GetComponent<CrowdWinBalloon>());
                var guest = pair.Value.GetComponent<CustomerView>();
                if (guest != null) Assert.IsFalse(guest.enabled, "dekoratif misafir hedefe yürümemeli");
            }

            // Az gelende plan tavanı ya da hedefin kalanı, çok gelende AmbientMinimum geçerlidir;
            // karar kartı sayıyı değiştirmez.
            arrivals = 1;
            CheckVisible();
            state.CurrentPhase = NightPhase.DecisionEvent;
            arrivals = 2;
            CheckVisible();
            state.CurrentPhase = NightPhase.Open;
            CheckVisible();
            arrivals = 6;
            CheckVisible();
            Assert.AreEqual(VenueCrowdPlanner.AmbientMinimum(tier), CollectAmbient().Count,
                "çok gelende ambient tabana iner");

            void CheckVisible()
            {
                for (int i = 0; i < arrivals; i++) controller.TickNightLifecycle(state, 0.5f);
                var visible = CollectAmbient();
                int expected = System.Math.Min(planSize, VenueCrowdPlanner.AmbientCountFor(
                    tier, CollectCustomers().Count, CollectStaff().Count));
                Assert.AreEqual(expected, visible.Count);
                Assert.LessOrEqual(plan.Count * 2, visible.Count);
                foreach (var pair in visible)
                {
                    Assert.AreSame(open[pair.Key], pair.Value);
                    Assert.AreSame(sprites[pair.Key], pair.Value.sprite);
                    Assert.AreEqual(positions[pair.Value], pair.Value.transform.position);
                }
            }
        }

        // ---------------------------------------------------------------- yardımcılar

        private static Dictionary<string, SpriteRenderer> CollectAmbient()
        {
            var visible = new Dictionary<string, SpriteRenderer>();
            var root = GameObject.Find("VenueCrowdRoot");
            if (root == null) return visible;
            foreach (Transform child in root.transform)
                if (child.gameObject.activeSelf && child.name.StartsWith("Ambient_"))
                    visible.Add(child.name, child.GetComponent<SpriteRenderer>());
            return visible;
        }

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
                MakePlacement("place_bar", 7, 0, 2, 1, "bar_counter", ItemCategory.Service, GameKind.None, 0, false, null),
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

        [Test]
        public void Decision_DecisionEventIsPartOfTheNight_OnlyRealNightEndCleansUp()
        {
            const int night = 6;
            // Gece başlamadan.
            Assert.AreEqual(VenueCrowdController.NightVisualAction.None,
                VenueCrowdController.DecideNightVisualAction(false, 0, NightMode.Venue, NightPhase.Plan, night));
            Assert.AreEqual(VenueCrowdController.NightVisualAction.BeginNight,
                VenueCrowdController.DecideNightVisualAction(false, 0, NightMode.Venue, NightPhase.Open, night));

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
            // Plan görülmeden yeni gece numarası: yeni gece olarak yeniden kur.
            Assert.AreEqual(VenueCrowdController.NightVisualAction.BeginNight,
                VenueCrowdController.DecideNightVisualAction(true, night, NightMode.Venue, NightPhase.Open, night + 1));

            Assert.IsTrue(VenueCrowdController.IsVenueNightRunning(NightMode.Venue, NightPhase.DecisionEvent));
            Assert.IsFalse(VenueCrowdController.IsVenueNightRunning(NightMode.Venue, NightPhase.Report));
        }
    }
}
