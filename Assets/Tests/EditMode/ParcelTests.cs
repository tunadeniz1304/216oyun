using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Odaları derinleştiren parseller (#684). Ekransız.
    public class ParcelTests
    {
        Game g;
        Rooms Shop => g.Find<Rooms>();
        LayoutData Hall => g.Venue.hall;

        [TearDown] public void Down() => Game.Close();

        void Open(int tier, int cash = 500000)
        {
            g = Game.Open(new Rooms());
            g.NewGame();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, cash, "test");
        }
        void Room(RoomKind k) { Assert.IsNull(Shop.WhyNot(Rooms.Def(k)), k.ToString()); Assert.IsTrue(Shop.Buy(Rooms.Def(k))); }
        void Load(string json) { var file = JsonUtility.FromJson<SaveFile>(json); g = Game.Open(new Rooms()); g.Load(file); }

        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void Rooms_grow_away_from_the_hall_in_every_venue(int tier)
        {
            Open(tier);
            Room(RoomKind.Bar);
            var z = Hall.rooms.Last(); float door = z.door, top = HallPlan.Of(HallPlan.Plain(z)).yMax; var size = (Hall.room.w, Hall.room.d);
            int cash = g.Cash, rent = Rooms.Rent;
            Assert.AreEqual("Buy deeper rooms first", Shop.WhyNot(Parcel.Yard));
            Assert.IsFalse(Shop.Press(Parcel.Deeper)); Assert.IsTrue(Shop.Asked(Parcel.Deeper)); Assert.AreEqual(cash, g.Cash);
            Assert.IsTrue(Shop.Press(Parcel.Deeper)); Assert.IsTrue(Shop.Buy(Parcel.Yard));
            var (a, b) = (Rooms.ParcelOf(Parcel.Deeper), Rooms.ParcelOf(Parcel.Yard));
            Assert.AreEqual(cash - Rooms.PriceOf(a, tier) - Rooms.PriceOf(b, tier), g.Cash);
            Assert.AreEqual(rent + Rooms.RentOf(a, tier) + Rooms.RentOf(b, tier), Rooms.Rent);
            foreach (var r in Hall.rooms) { Assert.AreEqual(8, HallPlan.Plain(r).d, .001f); Assert.Greater(RoomOrder.Reach(Hall, r.room), 40, r.room); }
            Assert.AreEqual(door, z.door); Assert.AreEqual(top, HallPlan.Of(HallPlan.Plain(z)).yMax, .001f); Assert.AreEqual(size, (Hall.room.w, Hall.room.d));
            Assert.AreEqual("Already yours", Shop.WhyNot(Parcel.Yard));
        }

        [Test] public void A_room_bought_later_is_as_deep_as_the_others()
        {
            Open(2); Room(RoomKind.Bar); Assert.IsTrue(Shop.Buy(Parcel.Deeper)); Room(RoomKind.Toilet);
            Assert.IsTrue(Hall.rooms.All(r => r.d == 6)); Assert.AreEqual(1, Hall.rooms.Select(r => HallPlan.Of(r).yMin).Distinct().Count());
        }

        [Test] public void Needs_a_room_the_day_and_the_money()
        {
            Open(2); Assert.AreEqual("Buy a room first", Shop.WhyNot(Parcel.Deeper));
            Room(RoomKind.Bar); g.Set(Stat.Cash, Rooms.PriceOf(Rooms.ParcelOf(Parcel.Deeper), 2) - 40, "test"); Assert.AreEqual("$40 short", Shop.WhyNot(Parcel.Deeper));
            g.Set(Stat.Cash, 90000, "test"); g.OpenNight(); Assert.AreEqual("Only by day", Shop.WhyNot(Parcel.Deeper));
        }

        [Test] public void Items_and_tiles_stay_in_their_place()
        {
            Open(3); Room(RoomKind.Bar);
            var z = Hall.rooms.Last(); var r = HallPlan.Of(z);
            var d = Catalog.Get("plant").NewData(); (d.id, d.x, d.z) = (Hall.nextId++, z.x, z.z); Hall.items.Add(d);
            var from = Decor.Cell(r, 1, 2); Decor.SetFloor(Hall, z.room, new[] { new Vector2Int(1, 2) }, 3, true);
            Assert.IsTrue(Shop.Buy(Parcel.Deeper));
            Assert.AreEqual((z.x, r.center.y), (d.x, d.z));
            var to = Decor.Cell(HallPlan.Of(z), 1, 2 + Rooms.DeeperBy);
            Assert.AreEqual(3, Decor.FloorAt(Hall, z.room, 1, 2 + Rooms.DeeperBy)); Assert.Less((from.center - to.center).magnitude, .001f);
        }

        [Test] public void It_survives_the_save()
        {
            Open(2); Room(RoomKind.Bar); Assert.IsTrue(Shop.Buy(Parcel.Deeper)); Assert.IsTrue(Shop.Buy(Parcel.Shop)); float w = Hall.room.w; int rent = Rooms.Rent;
            Load(JsonUtility.ToJson(g.ToSave()));
            Assert.IsTrue(Rooms.Owns(Parcel.Deeper)); Assert.IsFalse(Rooms.Owns(Parcel.Yard)); Assert.AreEqual(6, HallPlan.DepthOf(Hall)); Assert.AreEqual((w, rent), (Hall.room.w, Rooms.Rent));
        }

        /// #684'ten önceki kayıt: odalar 4 m, basamak alanı yok, genişletilmiş salonun kirası yok.
        [Test] public void An_old_save_opens_as_it_was()
        {
            Open(3); Room(RoomKind.Bar); int rent = Rooms.Rent;
            Hall.works.Add("Wider"); Hall.room.w += Rooms.WiderBy;
            string old = JsonUtility.ToJson(g.ToSave()).Replace("\"level\":0", "\"gone\":0"); StringAssert.Contains("\"gone\":0", old);
            Load(old);
            Assert.AreEqual(4, HallPlan.DepthOf(Hall)); Assert.IsTrue(Hall.rooms.All(r => r.d == 4)); Assert.AreEqual(1, Rooms.LevelOf(RoomKind.Bar));
            Assert.IsTrue(Rooms.IsWide); Assert.AreEqual(rent, Rooms.Rent);
        }
    }
}
