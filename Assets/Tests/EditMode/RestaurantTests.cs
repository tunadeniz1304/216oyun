using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Deniz gören lokanta (#935): 3. mekânın üst katı. Ekransız, oyunun bütün sistemleriyle.
    public class RestaurantTests
    {
        Game g;
        [TearDown] public void Close() { Game.Close(); Sim.Hold = false; }
        static RoomDef Def => RoomDefs.Of(RoomKind.Restaurant);
        Rooms Shop => g.Find<Rooms>();

        void Open(int tier = 3, bool vip = true, bool kitchen = true)
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(); g.Core.seed = 935; g.RoomEmpty = () => false;
            Assert.IsNull(g.Find<Moving>().Jump(tier)); g.Set(Stat.Cash, 80000, "test"); g.Set(Stat.Reputation, 60, "test");
            if (tier == 3 && kitchen) Cook();
            if (!vip) return;
            Assert.IsTrue(Shop.OpenFree(RoomKind.Vip)); var at = Rooms.Area(RoomKind.Vip).Value.center;
            var d = Catalog.Get("roulette").NewData(); d.id = g.Venue.hall.nextId++; (d.x, d.z) = (at.x, at.y); g.Venue.hall.items.Add(d);
            foreach (var r in VenueNumbers.Renovations) if (!Renovation.Has(r.kind)) g.Venue.hall.works.Add(r.kind.ToString());
            var staff = g.Find<Staff>(); staff.Assign(staff.All.First(w => w.Role == Role.Dealer), d.id);
        }
        void Cook() => Assert.IsTrue(Shop.OpenFree(RoomKind.Kitchen), "mutfağa yer yok");
        float Line(Stat stat) => g.Report.lines.Where(l => l.stat == stat && !l.day && l.why == Def.name).Sum(l => l.amount);
        int Vips => g.Find<NightShift>().Plan().vips;
        void Night() { g.Find<Events>().Data.waiting.Clear(); g.SkipNight(); }

        [Test] public void Only_the_casino_sells_it_and_it_takes_no_floor()
        {
            foreach (int tier in new[] { 1, 2 }) { Open(tier, false); Assert.IsFalse(Rooms.OnSale.Contains(Def)); Assert.AreEqual("Opens at venue 3", Shop.WhyNot(Def)); Game.Close(); }
            Open(); int rooms = g.Venue.hall.rooms.Count, rent = Rooms.Rent, cash = g.Cash; float free = RoomOrder.Free(g.Venue.hall); int left = Rooms.Left;
            Assert.IsTrue(Shop.Buy(Def), Shop.WhyNot(Def)); Assert.IsTrue(Rooms.Has(RoomKind.Restaurant)); Assert.IsFalse(Rooms.Has(RoomKind.Front), "ön yüzle karışmaz");
            Assert.AreEqual(cash - Def.price, g.Cash); Assert.AreEqual(rent + 350, Rooms.Rent); Assert.AreEqual(rooms, g.Venue.hall.rooms.Count);
            Assert.AreEqual(free, RoomOrder.Free(g.Venue.hall)); Assert.AreEqual(left, Rooms.Left, "bütün odalar hedefine girmez"); Assert.AreEqual("Already yours", Shop.WhyNot(Def));
        }

        [Test] public void It_brings_more_rich_guests()
        {
            Open(); float before = g.Value(VipRoom.Guests); int vips = Vips, extra = Restaurant.Extra(g); Assert.Greater(extra, 0);
            Shop.Buy(Def); Assert.AreEqual(before * RestaurantNumbers.Guests, g.Value(VipRoom.Guests), .001f);
            Assert.AreEqual(vips + extra, Vips, "alınmadan önceki tahmin tutar"); Assert.AreEqual(extra, Restaurant.Extra(g), "alındıktan sonra da aynı sayıyı söyler");
        }

        [Test] public void A_night_with_rich_guests_gives_reputation_and_one_line()
        {
            Open(); Shop.Buy(Def); Night();
            Assert.IsTrue(g.Find<NightShift>().Sim.Guests.Exists(x => x.vip));
            Assert.AreEqual(2, Line(Stat.Reputation)); Assert.AreEqual(g.Find<NightShift>().Sim.Dined * RestaurantNumbers.Cover, Line(Stat.Cash)); Assert.Greater(Line(Stat.Cash), 0); Assert.AreEqual(1, g.Report.good.Count(x => x == Restaurant.FullNight));
        }

        [Test] public void An_empty_restaurant_only_costs_its_rent()
        {
            Open(3, false); int due = g.Find<Costs>().RentDue; Shop.Buy(Def); Assert.Greater(g.Find<Costs>().RentDue, due);
            StringAssert.StartsWith("VIP guests need", Restaurant.Estimate(g, 350));
            Night(); Assert.IsFalse(g.Report.lines.Exists(l => l.stat == Stat.Reputation && l.why == Def.name)); CollectionAssert.DoesNotContain(g.Report.good, Restaurant.FullNight);
        }

        [Test] public void Without_it_nothing_changes()
        {
            Open(); Night(); Assert.IsFalse(g.Report.lines.Exists(l => l.why == Def.name)); CollectionAssert.DoesNotContain(g.Report.good, Restaurant.FullNight);
        }

        [Test] public void The_card_says_what_it_brings_and_costs()
        {
            Open(); int n = Restaurant.Extra(g), cover = (Vips + n) * RestaurantNumbers.Cover;
            string say = $"About +{n} VIP guest{(n == 1 ? "" : "s")}, +{Lang.Money(cover)} and +2 reputation a night. Costs $350 a night.";
            Assert.AreEqual(say, Restaurant.Estimate(g, 350)); Shop.Buy(Def); Assert.AreEqual(say, Restaurant.Estimate(g, 350), "alındıktan sonra da aynısını söyler");
        }

        [Test] public void The_card_counts_only_the_plates_there_are()
        {
            string most = Lang.Money(KitchenNumbers.Meals * RestaurantNumbers.Cover);
            Assert.AreEqual($"About +3 VIP guests, +{most} and +2 reputation a night.", Restaurant.Words(3, KitchenNumbers.Meals));
            Assert.AreEqual($"About +3 VIP guests, +{most} and +2 reputation a night. 1 VIP guest gets no plate.", Restaurant.Words(3, KitchenNumbers.Meals + 1));
            Assert.AreEqual($"About +{most} and +2 reputation a night. 4 VIP guests get no plate.", Restaurant.Words(0, KitchenNumbers.Meals + 4));
        }

        // ---------- mutfağa bağlı (#1164) ----------
        [Test] public void Without_a_kitchen_it_is_closed()
        {
            Open(kitchen: false); float want = g.Value(VipRoom.Guests); Shop.Buy(Def);
            Assert.AreEqual(want, g.Value(VipRoom.Guests)); Assert.AreEqual("Closed without a kitchen. Costs $350 a night.", Restaurant.Estimate(g, 350));
            Night(); Assert.IsTrue(g.Find<NightShift>().Sim.Guests.Exists(x => x.vip));
            Assert.AreEqual((0f, 0f), (Line(Stat.Cash), Line(Stat.Reputation))); CollectionAssert.DoesNotContain(g.Report.good, Restaurant.FullNight);
        }

        [Test] public void A_flooded_kitchen_closes_it_until_it_is_dry()
        {
            Open(); Shop.Buy(Def); float want = g.Value(VipRoom.Guests); g.Find<Events>().Data.waiting.Clear();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed()); g.Find<Building>().Flood(RoomKind.Kitchen); var plan = g.Find<NightShift>().Sim.Plan;
            Assert.IsFalse(plan.dinner); Assert.AreEqual(0, plan.meals);
            Assert.IsFalse(Restaurant.Serving); Assert.Less(g.Value(VipRoom.Guests), want); StringAssert.StartsWith("Closed until the kitchen works.", Restaurant.Estimate(g, 350));
            g.Find<Building>().Dry(); Assert.IsTrue(plan.dinner); Assert.AreEqual(KitchenNumbers.Meals, plan.meals); Assert.AreEqual(want, g.Value(VipRoom.Guests));
            g.Find<Building>().Flood(RoomKind.Kitchen); Night(); Assert.AreEqual((0f, 0f), (Line(Stat.Cash), Line(Stat.Reputation)));
        }

        [Test] public void Buffet_and_kitchen_do_not_stack()
        {
            Open(kitchen: false); Assert.AreEqual(1, Service.StayTimes(g)); Cook(); Assert.AreEqual(KitchenNumbers.FoodStay, Service.StayTimes(g));
            var d = Catalog.Get(Service.Buffet).NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d);
            Assert.AreEqual(Mathf.Max(Service.FoodStay, KitchenNumbers.FoodStay), Service.StayTimes(g));
        }

        // ---------- VIP basamağı gerçek sayıyı yazar (#1164) ----------
        [TestCase(20)] [TestCase(60)] [TestCase(100)] public void The_vip_step_says_how_many_really_come(int reputation)
        {
            Open(); g.Set(Stat.Reputation, reputation, "test");
            var step = Rooms.StepTo(RoomKind.Vip, 2); int before = Vips; string say = Rooms.AboutOf(RoomKind.Vip, step);
            g.Systems.Add(new Probe { mods = m => m.Add(VipRoom.Guests, 1, "test") }); int more = Vips - before;
            if (more > 0) StringAssert.StartsWith($"{more} more VIP guest", say); else StringAssert.StartsWith("No more VIPs tonight", say);
        }

        // ---------- kulüpte gizli giriş balinası (#1164) ----------
        [Test] public void The_back_way_brings_whales_to_the_nightclub_but_less_often()
        {
            float Chance(int tier, bool back)
            {
                Game.Close(); Open(tier, false, false); g.Set(Stat.Trust, 70, "test");
                if (back)
                {
                    if (!Rooms.Has(RoomKind.SecretEntrance)) Assert.IsTrue(Shop.OpenFree(RoomKind.SecretEntrance));
                    if (!Rooms.Has(RoomKind.Office)) Assert.IsTrue(Shop.OpenOffice());
                    foreach (var z in g.Venue.hall.rooms) z.opens = 0;
                    if (!g.Find<Staff>().Has(Role.Manager)) g.Find<Staff>().ForceHire(Role.Manager);
                }
                return g.Find<Whales>().Chance;
            }
            Assert.AreEqual(0, Chance(2, false), "ön kapıdan kulübe gelmez");
            float club = Chance(2, true), casino = Chance(3, true);
            Assert.Greater(club, 0); Assert.Less(club, casino * .6f);
        }

        [Test] public void The_save_keeps_it()
        {
            Open(); Shop.Buy(Def); int rent = Rooms.Rent; var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            Game.Close(); g = Game.Open(Game.FindSystems()); g.Load(file); Assert.IsTrue(Restaurant.Open); Assert.AreEqual(rent, Rooms.Rent);
        }

        [Test] public void Its_strip_on_the_plan_can_be_clicked()
        {
            Open(); var box = new Rect(0, 0, 600, 400); int restaurant = 0, front = 0;
            for (float x = 0; x < 600; x += 2) for (float y = 0; y < 400; y += 2)
                switch (Rooms.PlanHit(g.Venue.hall, Rooms.OnSale, box, new Vector2(x, y))) { case RoomKind.Restaurant: restaurant++; break; case RoomKind.Front: front++; break; }
            Assert.Greater(restaurant, 0); Assert.Greater(front, 0);
        }
    }
}
