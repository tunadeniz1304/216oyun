using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Boyarken bugüne kadar verilen para yazar; "Apply to all" yazıyı, resmi ve biçimi de verir (#502).
    public class HallPanelTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        BuildController oldBuild, build;
        Game g;

        [SetUp] public void Up()
        {
            (oldWorld, oldCrowd, oldBuild) = (World.I, Crowd.I, BuildController.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            build = BuildController.I = new GameObject("TestBuild").AddComponent<BuildController>();
            g = Game.Open(new ItemShop(), new Shop());
            g.NewGame();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            foreach (var o in new Component[] { build, crowd, world }) Object.DestroyImmediate(o.gameObject);
            (World.I, Crowd.I, BuildController.I) = (oldWorld, oldCrowd, oldBuild);
        }

        /// Kulüpte bir gündüz. Duvar eşyası arka duvara asılır, numaralar 1'den başlar.
        void Hall(params string[] types)
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar: değişen eşyanın eski şekli
            var l = new LayoutData();
            foreach (var t in types)
            {
                var d = Catalog.Get(t).NewData();
                d.id = l.nextId++;
                if (Catalog.Get(t).wall) (d.host, d.u) = (-1, d.id * 3 - 7.5f); else (d.x, d.z) = (d.id * 4 - 10, 0);
                l.items.Add(d);
            }
            g.MoveIn(new VenueData { tier = 2, name = "Club", hall = l }, 0);
            g.Set(Stat.Cash, 500, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            g.Find<Shop>().Loaded();
        }
        ItemData It(int id) => world.data.items.Find(i => i.id == id);
        void Settle() { g.Venue.hall = world.data; g.Find<Shop>().Settle(); }
        void Set(int id, int variant) { build.Select(world.items[id]); build.Edit(d => d.variant = variant, "var"); Assert.AreEqual(variant, It(id).variant); }

        [Test] public void Ten_painted_tiles_say_exactly_what_left_the_cash_and_undo_lowers_it()
        {
            Hall();
            Assert.AreEqual("Spent so far: " + Lang.Money(0), Decorating.Spent);
            for (int i = 0; i < 10; i++) { int x = i; world.Decorate(l => Decor.SetFloor(l, "", new[] { new Vector2Int(x, 0) }, 5, true)); Settle(); }
            Assert.AreEqual(150, 500 - g.Cash);
            Assert.AreEqual("Spent so far: " + Lang.Money(500 - g.Cash), Decorating.Spent);
            world.Undo(); Settle();
            Assert.AreEqual(135, 500 - g.Cash);
            Assert.AreEqual("Spent so far: " + Lang.Money(500 - g.Cash), Decorating.Spent);
        }

        [TestCase("slot", 1)] [TestCase("neon", 3)] [TestCase("painting", 6)] [TestCase("poster", 2)] [TestCase("mirror", 0)] [TestCase("rug", 1)] [TestCase("drape", 0)]
        public void Text_picture_and_shape_go_to_every_twin_for_free(string type, int variant)
        {
            Hall(type, type, type);
            int old = It(2).variant;
            Set(1, variant);
            Assert.IsTrue(build.HasTwins);
            Assert.AreEqual(2, build.ApplyToAll());
            Assert.IsTrue(world.data.items.All(i => i.variant == variant));
            Settle(); Assert.AreEqual(500, g.Cash);
            world.Undo(); Assert.AreEqual((variant, old, old), (It(1).variant, It(2).variant, It(3).variant), "tek geri alma adımı");
        }

        /// Bedeli ve sığması sorulmadan verilen seçenek ne fiyatı ne boyu değiştirmeli.
        [TestCase("slot")] [TestCase("neon")] [TestCase("painting")] [TestCase("poster")] [TestCase("mirror")] [TestCase("rug")] [TestCase("drape")]
        public void Those_options_change_neither_price_nor_size(string type)
        {
            Hall();
            var a = Catalog.Get(type).NewData();
            for (int v = 0; v < Catalog.Get(type).variants.Length; v++)
            {
                var b = a.Clone(); b.variant = v;
                Assert.AreEqual(Economy.Price(a), Economy.Price(b)); Assert.AreEqual(Catalog.Build(a).footS, Catalog.Build(b).footS, $"{type} {v}");
            }
        }

        /// Lavabo klozet olmaz, kamera dönmez, masanın oturması yerinde kalır. Slotun oyunu kopyalanır (#541, ApplyAllTests).
        [TestCase("wc", 1)] [TestCase("camera", 2)] [TestCase("roulette", 1)] [TestCase("crate", 2)] [TestCase("plant", 1)]
        public void Other_options_stay_with_their_item(string type, int variant)
        {
            Hall(type, type);
            int old = It(2).variant;
            Set(1, variant);
            build.Edit(d => (d.colA, d.colB) = (1, 2), "a");
            Assert.AreEqual(1, build.ApplyToAll());
            Assert.AreEqual((old, 1, 2), (It(2).variant, It(2).colA, It(2).colB));
        }
    }
}
