using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Salon komşu dükkâna bir kez uzar (#449, her mekânda #684). Ekransız.
    public class WiderHallTests
    {
        Game g;
        Rooms Shop => g.Find<Rooms>();
        LayoutData Hall => g.Venue.hall;

        [TearDown] public void Down() => Game.Close();

        void Open(int tier = 3, int cash = 200000)
        {
            g = Game.Open(new Rooms());
            g.NewGame();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, cash, "test");
        }
        ItemData Put(string type, float x, float z) { var d = Catalog.Get(type).NewData(); (d.id, d.x, d.z) = (Hall.nextId++, x, z); Hall.items.Add(d); return d; }
        ItemData Hang(int host, float u) { var d = Catalog.Get("painting").NewData(); (d.id, d.host, d.u, d.h) = (Hall.nextId++, host, u, 1.6f); Hall.items.Add(d); return d; }
        void Buy(RoomKind k, float width) { if (k == RoomKind.SlotHall) { Assert.IsTrue(Shop.OpenOldSlotHall(width)); return; } Assert.IsNull(Shop.WhyNot(Rooms.Def(k), width), k.ToString()); Assert.IsTrue(Shop.Buy(Rooms.Def(k), width)); }

        [Test] public void The_second_click_buys_it_and_only_once()
        {
            Open();
            float w = Hall.room.w, d = Hall.room.d;
            Assert.IsFalse(Shop.PressWider()); Assert.IsTrue(Shop.AskedWider); Assert.AreEqual(200000, g.Cash);
            Assert.IsTrue(Shop.PressWider()); Assert.AreEqual(200000 - Rooms.WiderPrice, g.Cash);
            Assert.AreEqual((w + Rooms.WiderBy, d), (Hall.room.w, Hall.room.d)); Assert.IsTrue(Rooms.IsWide);
            g.Set(Stat.Cash, 200000, "test");
            Assert.AreEqual("Already yours", Shop.WhyNotWider()); Assert.IsFalse(Shop.PressWider()); Assert.IsFalse(Shop.BuyWider()); Assert.AreEqual(200000, g.Cash);
        }

        [Test] public void Asking_about_a_room_forgets_the_question()
        {
            Open();
            Shop.PressWider(); Shop.Press(Rooms.Def(RoomKind.Bar), 3); Assert.IsFalse(Shop.AskedWider);
            Shop.PressWider(); Assert.IsFalse(Shop.Asked(Rooms.Def(RoomKind.Bar))); Assert.IsFalse(Rooms.IsWide);
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void Every_venue_sells_it_at_its_own_price(int tier)
        {
            Open(tier); var p = Rooms.ParcelOf(Parcel.Shop); float w = Hall.room.w; int rent = Rooms.Rent;
            Assert.IsTrue(Rooms.SellsWider); Assert.IsTrue(Shop.BuyWider());
            Assert.AreEqual(200000 - Rooms.PriceOf(p, tier), g.Cash); Assert.AreEqual(w + Rooms.WiderByOf(tier), Hall.room.w); Assert.AreEqual(rent + Rooms.RentOf(p, tier), Rooms.Rent);
        }

        [Test] public void It_needs_the_money_and_the_day()
        {
            Open(3, Rooms.WiderPrice - 40); Assert.AreEqual("$40 short", Shop.WhyNotWider()); Assert.IsFalse(Shop.BuyWider());
            g.Set(Stat.Cash, Rooms.WiderPrice, "test"); g.OpenNight(); Assert.AreEqual("Only by day", Shop.WhyNotWider());
        }

        /// Her şey kapıya göre yerinde kalır, odalara yine yürünür, açılan yere oda da sığar.
        [Test] public void Everything_stays_where_it_was_from_the_door()
        {
            Open();
            foreach (var lot in RoomDefs.Lots(3)) if (lot.room != RoomKind.Office) Buy(lot.room, lot.width); // ofis tablonun dışında (#845)
            var table = Put("hilo", 4, 3); var back = Hang(-1, 5); var front = Hang(-3, -6); var side = Hang(-4, 4); var far = Hang(-2, 2);
            float Door() => -Hall.room.w / 2;
            var before = Hall.rooms.ToDictionary(z => z.room, z => (x: z.x - Door(), door: z.door - Door()));
            Vector2 From(ItemData d) => HallPlan.Spot(Hall, d) - new Vector2(Door(), 0);
            var were = new[] { table, back, front, side }.Select(From).ToArray();
            float free = RoomOrder.Free(Hall), wall = HallPlan.Hall(Hall).xMax - Door();

            Assert.IsTrue(Shop.BuyWider());
            foreach (var z in Hall.rooms) { Assert.AreEqual(before[z.room].x, z.x - Door(), .001f, z.room); Assert.AreEqual(before[z.room].door, z.door - Door(), .001f, z.room); Assert.Greater(RoomOrder.Reach(Hall, z.room), 40, z.room); }
            var now = new[] { table, back, front, side }.Select(From).ToArray();
            for (int i = 0; i < now.Length; i++) Assert.Less((now[i] - were[i]).magnitude, .001f, i.ToString());
            Assert.AreEqual(2, far.u); Assert.AreEqual(wall + Rooms.WiderBy, HallPlan.Hall(Hall).xMax - Door(), .001f);
            Assert.AreEqual(0, free); Assert.AreEqual(Rooms.WiderBy - HallPlan.Wall, RoomOrder.Free(Hall), .01f, "yeni odanın duvarı düşülür");
        }

        [Test] public void Paint_and_tiles_stay_under_the_same_things()
        {
            Open();
            Buy(RoomKind.SecretEntrance, 0); // uçtaki oda
            var end = Hall.rooms[0]; end.x = Hall.room.w / 2 - end.w / 2; end.door = end.x;
            foreach (var s in Decor.Walls(Hall).Where(s => s.room == "" && s.wall == 0).Take(3).Concat(Decor.Walls(Hall).Where(s => s.room != "" && s.wall == 1).Take(1)).ToList())
                Decor.SetWalls(Hall, new[] { s }, 2, true);
            var red = Decor.Walls(Hall).First(s => s.room != "" && s.wall == 1).at.z;
            Decor.SetFloor(Hall, "", new[] { new Vector2Int(4, 5) }, 3, true);
            float edge = -Hall.room.w / 2;

            Assert.IsTrue(Shop.BuyWider());
            var painted = Decor.Walls(Hall).Where(s => Decor.WallAt(Hall, s) == Palette.RoomWalls[2]).ToList();
            var back = painted.Where(s => s.room == "").ToList();
            Assert.IsTrue(back.All(s => s.wall == 0)); Assert.AreEqual(6, back.Sum(s => s.width), .7f); Assert.Less(back.Max(s => s.at.x) + Hall.room.w / 2, 6.5f, "kapı tarafında kaldı");
            var inner = painted.Single(s => s.room != ""); Assert.AreEqual(11, inner.wall); Assert.AreEqual(red, inner.at.z, .01f);
            var cell = Decor.Cell(HallPlan.Hall(Hall), 4, 5); Assert.AreEqual(4, cell.xMin + Hall.room.w / 2, .001f); Assert.AreEqual(1, cell.width, .001f); Assert.AreEqual(3, Decor.FloorAt(Hall, "", 4, 5));
            Assert.AreEqual(edge - Rooms.WiderBy / 2, -Hall.room.w / 2);
        }

        [Test] public void What_hangs_on_the_last_rooms_outer_wall_must_come_down_first()
        {
            Open();
            var d = Hang(-2, Hall.room.d / 2 + 2);
            StringAssert.StartsWith("Take down", Shop.WhyNotWider()); Assert.IsFalse(Shop.BuyWider());
            Hall.items.Remove(d); Assert.IsTrue(Shop.BuyWider());
        }

        [Test] public void The_wider_hall_is_saved()
        {
            Open();
            Shop.BuyWider(); float w = Hall.room.w;
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(new Rooms()); g.Load(file);
            Assert.AreEqual(w, Hall.room.w); Assert.IsTrue(Rooms.IsWide);
        }
    }
}
