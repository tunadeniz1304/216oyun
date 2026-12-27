using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class RoomSwapTests
    {
        Game g;
        Rooms shop;
        LayoutData Hall => g.Venue.hall;
        string Order => string.Join(" ", RoomOrder.Sorted(Hall).Select(z => z.room));

        [TearDown] public void Down() => Game.Close();

        void Open(int tier, params RoomKind[] kinds)
        {
            g = Make.Map(shop = new Rooms());
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, 900000, "test");
            foreach (var k in kinds) Assert.IsTrue(shop.Buy(Rooms.Def(k), Rooms.Sizes(k)[0]), k.ToString());
        }

        void CasinoRooms()
        {
            Open(3, RoomKind.Bar, RoomKind.Stage, RoomKind.Toilet, RoomKind.Vip);
            Assert.IsTrue(shop.BuyStep(RoomKind.Stage));
            Assert.IsTrue(shop.BuyStep(RoomKind.Vip));
        }

        ItemData Put(string type, float x, float z)
        {
            var item = Catalog.Get(type).NewData();
            (item.id, item.x, item.z) = (Hall.nextId++, x, z);
            Hall.items.Add(item);
            return item;
        }

        [Test] public void Distant_rooms_keep_their_contents_and_swap_back()
        {
            CasinoRooms();
            foreach (var k in new[] { RoomKind.Bar, RoomKind.Vip })
            {
                var r = Rooms.Area(k).Value;
                Put("plant", r.xMin + .4f, r.yMin + .5f);
            }
            var before = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(Hall));
            int cash = g.Cash;
            foreach (bool back in new[] { false, true })
            {
                Assert.IsTrue(shop.Swap(RoomKind.Bar, RoomKind.Vip));
                Assert.AreEqual(back ? "Bar Stage Toilet Vip" : "Vip Stage Toilet Bar", Order);
                Assert.AreEqual(cash, g.Cash);
                Assert.AreEqual(before.items.Count, Hall.items.Count);
                foreach (var old in before.rooms)
                {
                    var now = Hall.rooms.Single(z => z.room == old.room);
                    Assert.AreEqual((old.level, old.w, old.d), (now.level, now.w, now.d));
                    if (back)
                    {
                        Assert.AreEqual(old.x, now.x, .001f);
                        Assert.AreEqual(old.door, now.door, .001f);
                    }
                }
                foreach (var item in before.items)
                {
                    var d = Hall.items.Single(x => x.id == item.id);
                    Assert.AreEqual((item.type, item.host, item.z), (d.type, d.host, d.z));
                    var room = before.rooms.Single(z => HallPlan.Of(z).Contains(new Vector2(item.x, item.z)));
                    float dx = Hall.rooms.Single(z => z.room == room.room).x - room.x;
                    Assert.AreEqual(item.x + dx, d.x, .001f);
                }
            }
        }

        [Test] public void Blocked_door_or_missing_target_changes_nothing()
        {
            Open(2, RoomKind.Toilet, RoomKind.Bar, RoomKind.Vip);
            for (float x = -9.6f; x < -1; x += .7f) Put("crate", x, -5.7f);
            string before = JsonUtility.ToJson(g.ToSave());
            Assert.AreEqual(RoomOrder.NoDoor, shop.PreviewSwap(RoomKind.Toilet, RoomKind.Vip).why);
            foreach (var k in new[] { RoomKind.Vip, RoomKind.Toilet, RoomKind.Vault })
            {
                Assert.IsFalse(shop.Swap(RoomKind.Toilet, k));
                Assert.AreEqual(before, JsonUtility.ToJson(g.ToSave()));
            }
        }

        [Test] public void Preview_matches_both_neighbour_effects_without_moving_anything()
        {
            CasinoRooms();
            float drinks = g.Value(Mod.DrinkIncome), guests = g.Value(VipRoom.Guests);
            string before = JsonUtility.ToJson(Hall);
            var preview = shop.PreviewSwap(RoomKind.Vip, RoomKind.Bar);
            Assert.IsNull(preview.why);
            Assert.AreEqual((-10, 1), (preview.drinks, preview.vips));
            Assert.AreEqual(before, JsonUtility.ToJson(Hall));
            Assert.IsTrue(shop.Swap(RoomKind.Vip, RoomKind.Bar));
            Assert.AreEqual(drinks + preview.drinks / 100f, g.Value(Mod.DrinkIncome), .001f);
            Assert.AreEqual(guests + preview.vips, g.Value(VipRoom.Guests), .001f);
        }

        [Test] public void Distant_swap_survives_a_save()
        {
            CasinoRooms();
            Assert.IsTrue(shop.Swap(RoomKind.Bar, RoomKind.Vip));
            string before = JsonUtility.ToJson(Hall);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(new Rooms());
            g.Load(file);
            Assert.AreEqual(before, JsonUtility.ToJson(Hall));
            Assert.AreEqual("Vip Stage Toilet Bar", Order);
        }
    }
}
