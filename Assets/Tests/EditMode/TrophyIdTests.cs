using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Hedef ödülü kupa kendi numarasını alır, duvarda görünür ve kasaya dokunmaz (#542).
    public class TrophyIdTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        BuildController oldBuild, build;
        Game g; Goals goals; Shop shop;

        [SetUp] public void Up()
        {
            (oldWorld, oldCrowd, oldBuild) = (World.I, Crowd.I, BuildController.I);
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            build = BuildController.I = new GameObject("TestBuild").AddComponent<BuildController>();
            (goals, shop) = (new Goals(), new Shop());
            g = Game.Open(new ItemShop(), shop, goals);
            g.NewGame();
            var hall = new LayoutData();
            hall.room.w = 16;
            hall.room.d = 12;
            g.MoveIn(new VenueData { tier = 3, name = "Casino", hall = hall }, 0);
            g.Set(Stat.Cash, 80000, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            shop.Loaded();
            world.Changed += Settle;
        }

        [TearDown] public void Down()
        {
            Game.Close();
            foreach (var o in new Component[] { build, crowd, world }) Object.DestroyImmediate(o.gameObject);
            (World.I, Crowd.I, BuildController.I) = (oldWorld, oldCrowd, oldBuild);
        }

        /// GameRunner.HallChanged gibi.
        void Settle() { g.Venue.hall = world.data; shop.Settle(); }
        PlacedItem Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.x, d.z) = (x, z);
            return world.Add(d);
        }
        List<ItemData> Items => g.Venue.hall.items;
        ItemData Trophy(string type) => Items.Single(i => i.type == type);
        void Unique() => CollectionAssert.AllItemsAreUnique(Items.Select(i => i.id).ToList());

        /// Geri alma listesi doluyken: hata buradan çıkıyordu.
        [TestCase(Goals.EveryRoom, Trophies.Key)] [TestCase(Goals.StayFirst, Trophies.Cup)] [TestCase(Goals.ThreeWhales, Trophies.Whale)]
        public void A_trophy_gets_its_own_number_and_is_seen(string goal, string type)
        {
            for (int i = 0; i < 6; i++) Put("wc", i * 1.6f - 5, 2);
            Assert.IsTrue(world.CanUndo);
            goals.Force(goal);
            int cash = g.Cash, count = Items.Count;
            Assert.IsTrue(Trophies.Hang(g));

            Unique();
            var d = Trophy(type);
            Assert.AreEqual(count + 1, Items.Count);
            Assert.AreEqual(Items.Count, world.items.Count, "her eşyanın bedeni var");
            Assert.AreSame(d, world.items[d.id].data, "duvardaki beden kupanın kendisi");
            Assert.AreEqual(type, world.items[d.id].data.type);
            Assert.AreEqual(cash, g.Cash, "kupa para getirmez");
            Settle();
            Assert.AreEqual(cash, g.Cash);
            Assert.IsNull(Trophies.Waiting(g), "ikinci kez asılmaz");
        }

        [Test] public void The_hall_goes_on_as_usual_after_a_trophy()
        {
            for (int i = 0; i < 4; i++) Put("wc", i * 1.6f - 5, 2);
            goals.Force(Goals.EveryRoom);
            Trophies.Hang(g);
            var key = Trophy(Trophies.Key);
            int cash = g.Cash;

            var chair = Put("chair", 3, -2);
            Unique();
            Assert.AreEqual(cash - Economy.Price(chair.data), g.Cash);
            world.Undo();
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(1, Items.Count(i => i.type == Trophies.Key), "geri almak kupayı indirmez");

            var moved = Trophy(Trophies.Key).Clone();
            moved.u += 1;
            world.Replace(moved);
            Assert.AreEqual(key.id, Trophy(Trophies.Key).id);
            Assert.AreEqual(cash, g.Cash, "taşımak bedava");

            foreach (var wc in Items.Where(i => i.type == "wc").ToArray()) world.Remove(wc.id);
            Assert.AreEqual(1, Items.Count);
            Assert.AreEqual(1, world.items.Count, "yalnız kupa kaldı");
        }

        /// Üç kupa birden beklerken her biri ayrı numara alır.
        [Test] public void Three_trophies_hang_side_by_side()
        {
            Put("wc", 0, 2);
            foreach (var goal in new[] { Goals.EveryRoom, Goals.StayFirst, Goals.ThreeWhales }) goals.Force(goal);
            for (int i = 0; i < 3; i++) Assert.IsTrue(Trophies.Hang(g));
            Assert.IsFalse(Trophies.Hang(g));
            Unique();
            Assert.AreEqual(4, world.items.Count);
        }

        // ---------- eski kayıt ----------
        /// Bozuk kayıt: kupa, lavabonun numarasını taşıyor.
        SaveFile Broken(out int id, out int cash)
        {
            for (int i = 0; i < 3; i++) Put("wc", i * 1.6f - 5, 2);
            goals.Force(Goals.EveryRoom);
            var d = Catalog.Get(Trophies.Key).NewData();
            Assert.IsTrue(ItemShop.FindSpot(world, d));
            id = d.id = Items[1].id;
            Items.Add(d);
            cash = g.Cash;
            return JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
        }

        [Test] public void An_older_save_with_a_shared_number_is_repaired()
        {
            var file = Broken(out int id, out int cash);
            world.Changed -= Settle;
            (goals, shop) = (new Goals(), new Shop());
            g = Game.Open(new ItemShop(), shop, goals);
            g.Load(file);
            Unique();
            Assert.AreEqual("wc", Items.Single(i => i.id == id).type, "numara asıl sahibinde kalır");
            Assert.Greater(g.Venue.hall.nextId, Items.Max(i => i.id));

            world.Apply(g.Venue.hall, false);
            world.Changed += Settle;
            Settle();
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(Items.Count, world.items.Count);
            Assert.AreEqual(Trophies.Key, world.items[Trophy(Trophies.Key).id].data.type, "kupa artık görünüyor");
        }

        [Test] public void A_healthy_hall_is_left_alone()
        {
            Put("wc", 0, 2);
            goals.Force(Goals.EveryRoom);
            Trophies.Hang(g);
            string before = JsonUtility.ToJson(g.Venue.hall);
            Assert.IsFalse(Trophies.Repair(g.Venue.hall));
            Assert.AreEqual(before, JsonUtility.ToJson(g.Venue.hall));
        }

        /// Aynı numarayı taşıyan iki eşya bile kasadan para çıkarmaz ya da kasaya para koymaz.
        [Test] public void The_till_does_not_pay_for_a_shared_number()
        {
            Broken(out _, out int cash);
            for (int i = 0; i < 3; i++) { shop.Settle(); Assert.AreEqual(cash, g.Cash); }
        }
    }
}
