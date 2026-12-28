using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Deneme paketi: dükkânda çıkan, konabilen ve kaydedilen küçük bir eşya.
    public class TrialStoolPack : ItemPack
    {
        public const string Id = "trialstool";
        public const string En = "Trial stool";
        public const int Tier = 1, Cost = 100, Comfort = 1;
        public override string Key => Id;
        public override string EnglishName => En;
        public override int Venue => Tier;
        public override ItemDef MakeCard() => new()
        {
            cat = "Oturma",
            a = new Swatch("Kumaş", Palette.Fabrics),
            build = Shapes.StoolItem
        };
        public override ItemStat MakeStats() => new() { price = Cost, nightly = 0, appeal = 0, comfort = Comfort };
    }

    /// İkinci deneme paketi: 2. mekânda açılır, sıranın anahtara göre olduğunu da sınar.
    public class TrialMatPack : ItemPack
    {
        public const string Id = "aatrial";
        public const string En = "Trial mat";
        public const int Tier = 2, Cost = 50;
        public override string Key => Id;
        public override string EnglishName => En;
        public override int Venue => Tier;
        public override ItemDef MakeCard() => new()
        {
            cat = "Oturma",
            a = new Swatch("Kumaş", Palette.Fabrics),
            build = Shapes.StoolItem
        };
        public override ItemStat MakeStats() => new() { price = Cost, nightly = 0, comfort = 1 };
    }

    /// Yalnız sıralama denemesi için: parametresiz kurucusu yok, kendiliğinden bulunmaz.
    public class KeyedPack : ItemPack
    {
        readonly string key;
        public KeyedPack(string key) => this.key = key;
        public override string Key => key;
        public override string EnglishName => "Keyed " + key;
        public override int Venue => 0;
        public override ItemDef MakeCard() => new() { cat = "Oturma", build = Shapes.StoolItem };
        public override ItemStat MakeStats() => new() { price = 0 };
    }

    public class ItemPackTests
    {
        World oldWorld, world;

        [SetUp] public void Up()
        {
            oldWorld = World.I;
            ItemPacks.Reset();
            Game.Close();
            GameMode.OldMenu = false;
            Lang.English = true;
            ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            if (world) Object.DestroyImmediate(world.gameObject);
            world = null;
            World.I = oldWorld;
            ItemPacks.Reset();
            ItemNames.Register();
            GameMode.OldMenu = false;
            Lang.English = true;
        }

        [Test] public void Packs_are_found_and_sorted_the_same_way_on_every_machine()
        {
            var found = ItemPacks.Discover(typeof(ItemPackTests).Assembly);
            var keys = found.Select(p => p.Key).ToList();
            CollectionAssert.Contains(keys, TrialStoolPack.Id);
            CollectionAssert.Contains(keys, TrialMatPack.Id);
            CollectionAssert.AreEqual(keys.OrderBy(k => k, StringComparer.Ordinal).ToList(), keys);
            CollectionAssert.AreEqual(keys, ItemPacks.Discover(typeof(ItemPackTests).Assembly).Select(p => p.Key).ToList());

            var shuffled = new ItemPack[] { new KeyedPack("z"), new KeyedPack("a"), new KeyedPack("m") };
            var first = ItemPacks.Sort(shuffled).Select(p => p.Key).ToArray();
            var second = ItemPacks.Sort(shuffled.Reverse()).Select(p => p.Key).ToArray();
            CollectionAssert.AreEqual(new[] { "a", "m", "z" }, first);
            CollectionAssert.AreEqual(first, second);
            Assert.Throws<InvalidOperationException>(() => ItemPacks.Sort(new ItemPack[] { new KeyedPack("same"), new KeyedPack("same") }));
        }

        [Test] public void Catalog_ItemStats_and_ItemNames_find_a_pack_themselves()
        {
            ItemPacks.Use();
            var before = Catalog.All.Select(d => d.key).ToList();
            var beforeStats = ItemStats.All.Select(r => r.key).ToList();
            ItemPacks.Use(new TrialStoolPack(), new TrialMatPack());
            ItemNames.Register();

            var def = Catalog.Get(TrialStoolPack.Id);
            Assert.IsNotNull(def);
            Assert.AreEqual(TrialStoolPack.En, def.name);
            Assert.AreEqual("Oturma", def.cat);
            Assert.IsTrue(def.houseEdge);
            var stat = ItemStats.Of(TrialStoolPack.Id);
            Assert.IsNotNull(stat);
            Assert.AreEqual(TrialStoolPack.Cost, stat.price);
            Assert.AreEqual(TrialStoolPack.Tier, stat.venue);
            Assert.AreEqual(TrialStoolPack.Cost, ItemStats.Price(def.NewData()));
            Assert.AreEqual(TrialStoolPack.Comfort, ItemStats.Value(def.NewData(), Mod.Comfort));
            Assert.AreEqual(TrialMatPack.Tier, ItemStats.Of(TrialMatPack.Id).venue);

            Assert.IsTrue(ItemNames.Words.Any(w => w.tr == TrialStoolPack.En && w.en == TrialStoolPack.En));
            Assert.AreEqual(TrialStoolPack.En, Lang.T(def.name));
            Assert.AreEqual("trial stool", ItemNames.InText(def.NewData()));

            // Var olan eşyalar yerinde kalır, paketler sona eklenir ve anahtara göre sıralanır.
            CollectionAssert.AreEqual(before, Catalog.All.Take(before.Count).Select(d => d.key).ToList());
            CollectionAssert.AreEqual(beforeStats, ItemStats.All.Take(beforeStats.Count).Select(r => r.key).ToList());
            CollectionAssert.AreEqual(new[] { TrialMatPack.Id, TrialStoolPack.Id }, Catalog.All.Skip(before.Count).Select(d => d.key).ToArray());
        }

        [Test] public void Old_modes_never_see_pack_items()
        {
            ItemPacks.Use(new TrialStoolPack());
            GameMode.OldMenu = true;
            CollectionAssert.DoesNotContain(Catalog.All.Select(d => d.key).ToList(), TrialStoolPack.Id);
            Assert.IsFalse(Catalog.All.Exists(d => d.houseEdge));
        }

        [Test] public void Trial_pack_item_shows_in_the_shop_can_be_placed_and_comes_back_from_a_save()
        {
            ItemPacks.Use(new TrialStoolPack(), new TrialMatPack());
            var shop = new Shop();
            var g = Make.Day(shop, new ItemShop());
            var def = Catalog.Get(TrialStoolPack.Id);
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsFalse(GameMode.Locked(def));
            var locked = Catalog.Get(TrialMatPack.Id);
            Assert.IsTrue(GameMode.InShop(locked));
            Assert.IsTrue(GameMode.Locked(locked), "2. mekânda açılan paket eşyası 1. mekânda kilitli");

            world = World.I = new GameObject("PackWorld").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("PackRoom").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(g.Venue.hall, false);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; shop.Settle(); };

            var d = def.NewData();
            Assert.IsTrue(ItemShop.FindSpot(world, d), "boş salonda yer yok");
            var placed = world.Add(d);
            Assert.AreEqual(TrialStoolPack.Id, placed.data.type);
            Assert.Greater(placed.built.mesh.vertexCount, 0);
            Assert.AreEqual(1, g.Venue.hall.items.Count);
            Assert.AreEqual(1500 - TrialStoolPack.Cost, g.Cash);

            int cash = g.Cash;
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var againShop = new Shop();
            var h = Game.Open(againShop, new ItemShop());
            h.Load(f);
            againShop.Settle();
            Assert.AreEqual(cash, h.Cash);
            Assert.AreEqual(1, h.Venue.hall.items.Count);
            Assert.AreEqual(TrialStoolPack.Id, h.Venue.hall.items[0].type);
            Assert.IsTrue(placed.data.Same(h.Venue.hall.items[0]));
        }
    }
}
