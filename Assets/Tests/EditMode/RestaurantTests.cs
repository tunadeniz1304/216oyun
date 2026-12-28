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

        void Open(int tier = 3, bool vip = true)
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(); g.Core.seed = 935; g.RoomEmpty = () => false;
            Assert.IsNull(g.Find<Moving>().Jump(tier)); g.Set(Stat.Cash, 80000, "test"); g.Set(Stat.Reputation, 60, "test");
            if (!vip) return;
            Assert.IsTrue(Shop.OpenFree(RoomKind.Vip)); var at = Rooms.Area(RoomKind.Vip).Value.center;
            var d = Catalog.Get("roulette").NewData(); d.id = g.Venue.hall.nextId++; (d.x, d.z) = (at.x, at.y); g.Venue.hall.items.Add(d);
            foreach (var r in VenueNumbers.Renovations) if (!Renovation.Has(r.kind)) g.Venue.hall.works.Add(r.kind.ToString());
            var staff = g.Find<Staff>(); staff.Assign(staff.All.First(w => w.Role == Role.Dealer), d.id);
        }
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

        [Test] public void It_brings_a_quarter_more_rich_guests()
        {
            Open(); float before = g.Value(VipRoom.Guests); int vips = Vips, extra = Restaurant.Extra(g); Assert.Greater(extra, 0);
            Shop.Buy(Def); Assert.AreEqual(before * 1.25f, g.Value(VipRoom.Guests), .001f);
            Assert.AreEqual(vips + extra, Vips, "alınmadan önceki tahmin tutar"); Assert.AreEqual(extra, Restaurant.Extra(g), "alındıktan sonra da aynı sayıyı söyler");
        }

        [Test] public void A_night_with_rich_guests_gives_reputation_and_one_line()
        {
            Open(); Shop.Buy(Def); Night();
            Assert.IsTrue(g.Find<NightShift>().Sim.Guests.Exists(x => x.vip));
            Assert.AreEqual(2, g.Report.lines.Single(l => l.stat == Stat.Reputation && l.why == Def.name).amount); Assert.AreEqual(1, g.Report.good.Count(x => x == Restaurant.FullNight));
        }

        [Test] public void An_empty_restaurant_only_costs_its_rent()
        {
            Open(3, false); int due = g.Find<Costs>().RentDue; Shop.Buy(Def); Assert.Greater(g.Find<Costs>().RentDue, due);
            StringAssert.StartsWith("Rich guests need", Restaurant.Estimate(g, 350));
            Night(); Assert.IsFalse(g.Report.lines.Exists(l => l.stat == Stat.Reputation && l.why == Def.name)); CollectionAssert.DoesNotContain(g.Report.good, Restaurant.FullNight);
        }

        [Test] public void Without_it_nothing_changes()
        {
            Open(); Night(); Assert.IsFalse(g.Report.lines.Exists(l => l.why == Def.name)); CollectionAssert.DoesNotContain(g.Report.good, Restaurant.FullNight);
        }

        [Test] public void The_card_says_what_it_brings_and_costs()
        {
            Open(); int n = Restaurant.Extra(g);
            Assert.AreEqual($"About +{n} rich guest{(n == 1 ? "" : "s")} and +2 reputation a night. Costs $350 a night.", Restaurant.Estimate(g, 350));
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
