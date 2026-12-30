using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Mutfak (#1005): 3. mekânın yemek odası. Önce ekransız gece, sonra oyunun bütün sistemleriyle.
    public class KitchenTests
    {
        Game g;
        [TearDown] public void Close() { Game.Close(); Sim.Hold = false; }
        static RoomDef Def => RoomDefs.Of(RoomKind.Kitchen);
        Rooms Shop => g.Find<Rooms>();

        // ---------- gecenin hesabı ----------
        static NightSim Night(int seed, int meals, bool dinner = false, int vips = 0)
        {
            var plan = new NightPlan { seed = seed, tier = 3, guests = 30, vips = vips, meals = meals, dinner = dinner };
            for (int i = 0; i < 4; i++) plan.tables.Add(new GameTable { type = "hilo", seats = 6, edge = .05f });
            if (vips > 0) plan.tables.Add(new GameTable { type = "roulette", seats = 6, edge = .05f, vip = true });
            var sim = new NightSim(plan) { Till = () => int.MaxValue };
            return sim;
        }
        static NightSim Played(NightSim sim) { sim.Run(Tuning.NightLength); sim.Close(); return sim; }
        static int Hands(NightSim s) => s.Guests.Sum(x => x.hands);

        [Test] public void The_same_night_is_longer_and_earns_more_with_a_kitchen()
        {
            int with = 0, without = 0, food = 0, hands = 0, before = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                NightSim a = Played(Night(seed, KitchenNumbers.Meals)), b = Played(Night(seed, 0));
                Assert.AreEqual(b.Guests.Count, a.Guests.Count, "gelen müşteri aynıdır"); Assert.AreEqual(0, b.Food); Assert.AreEqual(0, b.Meals);
                Assert.LessOrEqual(a.Meals, KitchenNumbers.Meals); Assert.AreEqual(a.Meals, a.Guests.Count(x => x.ate), "gecede bir kez yer");
                Assert.That(a.Food, Is.InRange(a.Meals * KitchenNumbers.PriceMin, a.Meals * KitchenNumbers.PriceMax));
                with += a.Take + a.Food; without += b.Take; food += a.Food; hands += Hands(a); before += Hands(b);
            }
            Assert.Greater(food, 0); Assert.Greater(hands, before, "yiyen kalır ve oynar"); Assert.Greater(with, without);
        }

        [Test] public void The_same_seed_gives_the_same_dinner()
        {
            NightSim a = Played(Night(7, 14)), b = Played(Night(7, 14));
            Assert.AreEqual((a.Food, a.Meals, a.Take), (b.Food, b.Meals, b.Take));
        }

        [Test] public void The_guest_stays_at_the_table_and_pays_when_the_plate_comes()
        {
            var sim = Night(3, 14); (Guest g, int pay) order = default; int paid = 0;
            sim.OrderFood = (x, pay) => { if (order.g == null) order = (x, pay); return true; };
            sim.Ate += (_, pay) => paid += pay;
            while (order.g == null && sim.Time < Tuning.NightLength) sim.Run(.25f);
            Assert.IsNotNull(order.g, "kimse yemek söylemedi"); Assert.AreEqual(Leave.None, order.g.why); Assert.IsNotNull(order.g.table);
            Assert.AreEqual(0, sim.Food, "tabak gelmeden para yazılmaz");
            sim.ServeFood(order.g, order.pay); Assert.AreEqual(order.pay, sim.Food); Assert.AreEqual(order.pay, paid);
            sim.Close(); sim.ServeFood(order.g, order.pay); Assert.AreEqual(order.pay, sim.Food, "kapanıştan sonra yazılmaz");
        }

        [Test] public void The_guest_waits_for_a_plate_on_its_way_but_not_all_night()
        {
            foreach (bool comes in new[] { true, false })
            {
                var sim = Night(3, 14); Guest eater = null; int pay = 0; float at = 0;
                sim.OrderFood = (x, p) => { if (eater == null) (eater, pay, at) = (x, p, sim.Time); return true; };
                while (eater == null && sim.Time < Tuning.NightLength) sim.Run(.25f);
                Assert.IsNotNull(eater); eater.wallet = 100000; eater.stay = .01f; eater.mood = 90;
                sim.Run(KitchenNumbers.Wait - 2); Assert.AreEqual(Leave.None, eater.why, "tabağını bekler");
                if (comes) { sim.ServeFood(eater, pay); sim.Run(1); Assert.AreEqual(Leave.None, eater.why, "gelir gelmez kalkmaz"); }
                sim.Run(40); Assert.AreNotEqual(Leave.None, eater.why); Assert.AreEqual(comes ? pay : 0, sim.Food);
            }
        }

        [Test] public void Rich_guests_eat_upstairs_from_the_same_plates()
        {
            NightSim up = Night(5, 14, true, 4), down = Night(5, 14, false, 4); int first = 0;
            up.Arrived += x => { if (x.vip && x.kind != GuestType.Whale) first++; };
            Played(up); Played(down);
            Assert.Greater(first, 0); Assert.IsTrue(up.Guests.Where(x => x.vip && x.kind != GuestType.Whale).All(x => x.ate));
            Assert.LessOrEqual(up.Meals, 14, "iki yemek yeri, tek mutfak");
            Assert.AreEqual(0, Played(Night(5, 0, true, 4)).Food, "mutfaksız lokanta yemek satmaz");
        }

        /// Tabak bitince gelen zengin yemiş sayılmaz: masa parası bırakmaz (#1234).
        [Test] public void Only_guests_who_get_a_plate_count_as_dined()
        {
            var plan = new NightPlan { seed = 5, tier = 3, guests = 0, vips = 30, meals = KitchenNumbers.Meals, dinner = true };
            plan.tables.Add(new GameTable { type = "roulette", seats = 6, edge = .05f, vip = true });
            var sim = Played(new NightSim(plan) { Till = () => int.MaxValue });
            Assert.Greater(sim.Guests.Count(x => x.vip && x.kind != GuestType.Whale), KitchenNumbers.Meals, "sınırdan çok zengin gelmeli");
            Assert.AreEqual(KitchenNumbers.Meals, sim.Dined); Assert.AreEqual(sim.Meals, sim.Dined); Assert.AreEqual(sim.Dined, sim.Guests.Count(x => x.ate));
        }

        // ---------- oda ----------
        void Open(int tier = 3)
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(); g.Core.seed = 1005; g.RoomEmpty = () => false;
            Assert.IsNull(g.Find<Moving>().Jump(tier)); g.Set(Stat.Cash, 80000, "test"); g.Set(Stat.Reputation, 60, "test");
        }
        void Buy() { float w = Rooms.Sizes(RoomKind.Kitchen)[0]; Assert.IsTrue(Shop.Buy(Def, w), Shop.WhyNot(Def, w)); }
        /// Müşterilerin oturacağı masa.
        void Seat()
        {
            var d = Catalog.Get("roulette").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d);
            var staff = g.Find<Staff>(); staff.Assign(staff.All.First(w => w.Role == Role.Dealer), d.id);
        }
        void Pass() { g.Find<Events>().Data.waiting.Clear(); g.SkipNight(); }
        float Line(string why) => g.Report.lines.Where(l => l.stat == Stat.Cash && !l.day && l.why == why).Sum(l => l.amount);

        [Test] public void Only_the_casino_sells_it()
        {
            foreach (int tier in new[] { 1, 2 }) { Open(tier); Assert.IsFalse(Rooms.OnSale.Contains(Def)); Game.Close(); }
            Open(); Assert.AreEqual("Kitchen", Def.name); Assert.IsTrue(Rooms.OnSale.Contains(Def)); int cash = g.Cash, left = Rooms.Left; Assert.IsFalse(Kitchen.Open);
            Buy(); Assert.IsTrue(Kitchen.Open); Assert.AreEqual(cash - Def.price, g.Cash); Assert.LessOrEqual(Rooms.Left, left);
        }

        [Test] public void Its_money_is_one_line_in_the_report()
        {
            Open(); Buy(); Seat(); Pass(); var sim = g.Find<NightShift>().Sim;
            Assert.Greater(sim.Meals, 0); Assert.AreEqual(sim.Food, Line("Food")); Assert.AreEqual(KitchenNumbers.Meals, sim.Plan.meals);
        }

        [Test] public void The_restaurant_adds_no_second_food_income()
        {
            Open(); Seat(); Assert.IsTrue(Shop.Buy(RoomDefs.Of(RoomKind.Restaurant)));
            Assert.AreEqual(0, g.Find<NightShift>().Plan().meals); Assert.IsFalse(g.Find<NightShift>().Plan().dinner, "lokanta tek başına yemek satmaz");
            Buy(); var plan = g.Find<NightShift>().Plan(); Assert.IsTrue(plan.dinner); Assert.AreEqual(KitchenNumbers.Meals, plan.meals);
            Pass(); Assert.AreEqual(g.Find<NightShift>().Sim.Food, Line("Food"));
        }

        [Test] public void Without_it_there_is_no_food()
        {
            Open(); Seat(); Pass(); Assert.AreEqual(0, Line("Food")); Assert.AreEqual(0, g.Find<NightShift>().Sim.Plan.meals);
        }

        [Test] public void The_save_keeps_it()
        {
            Open(); Buy(); int rent = Rooms.Rent; var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            Game.Close(); g = Game.Open(Game.FindSystems()); g.Load(file); Assert.IsTrue(Kitchen.Open); Assert.AreEqual(rent, Rooms.Rent);
        }

        [Test] public void The_other_rooms_keep_their_sizes()
        {
            var lots = RoomDefs.Lots(3).Where(l => !RoomDefs.Extra(l.room)).ToArray();
            Assert.AreEqual(VenueDefs.Of(3).hall().room.w, lots.Sum(l => l.width) + (lots.Length - 1) * HallPlan.Wall, .01f);
            Assert.IsTrue(RoomDefs.Extra(RoomKind.Kitchen));
        }
    }
}
