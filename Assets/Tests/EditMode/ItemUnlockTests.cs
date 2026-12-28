using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Üç stil yıldızında açılan deneme eşyası (#959).
    public class StarStoolPack : ItemPack
    {
        public const string Id = "starstool";
        public override string Key => Id;
        public override string EnglishName => "Star stool";
        public override int Venue => 1;
        public override int Stars => 3;
        public override ItemDef MakeCard() => new() { cat = "Oturma", a = new Swatch("Kumaş", Palette.Fabrics), build = Shapes.StoolItem };
        public override ItemStat MakeStats() => new() { price = 100, comfort = 1 };
    }

    /// 3. gecede açılan deneme eşyası (#959).
    public class NightSofaPack : ItemPack
    {
        public const string Id = "nightsofa";
        public override string Key => Id;
        public override string EnglishName => "Night sofa";
        public override int Venue => 1;
        public override int Night => 3;
        public override ItemDef MakeCard() => new() { cat = "Oturma", a = new Swatch("Kumaş", Palette.Fabrics), b = new Swatch("Ahşap", Palette.Woods), build = Shapes.Sofa };
        public override ItemStat MakeStats() => new() { price = 150, comfort = 2 };
    }

    public class ItemUnlockTests
    {
        Game g;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; Lang.English = true;
            ItemPacks.Use(new StarStoolPack(), new NightSofaPack());
            ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            Game.Close(); ItemPacks.Reset(); ItemNames.Register();
            GameMode.OldMenu = false; Lang.English = true;
        }

        static ItemData Put(Game game, string type)
        {
            var d = Catalog.Get(type).NewData(); d.id = game.Venue.hall.nextId++; d.x = d.z = 0;
            game.Venue.hall.items.Add(d); return d;
        }
        static void Decor(Game game, params string[] types) { foreach (var t in types) Put(game, t); }
        static void PassNight(Game game) { Make.PlayNight(game); game.NextDay(); }

        [Test] public void Pack_item_opens_at_three_style_stars_and_says_so_while_locked()
        {
            var shop = new ItemShop(); g = Make.Day(shop);
            var def = Catalog.Get(StarStoolPack.Id);
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsTrue(GameMode.Locked(def));
            Assert.AreEqual("Opens at 3 stars", GameMode.LockLabel(def), "kilitli kartta tek kısa cümle");
            Assert.AreEqual("Opens at 3 stars", GameMode.LockReason(def));
            Assert.IsFalse(ItemShop.IsNew(def));

            Decor(g, "plant", "rug", "column", "dice"); // 4 çeşit: 2 yıldız
            Assert.AreEqual(2, VenueStats.StyleStars(g));
            Assert.IsTrue(GameMode.Locked(def), "iki yıldız yetmez");
            Assert.AreEqual("Opens at 3 stars", GameMode.LockLabel(def));

            Decor(g, "rope", "lamp", "soba"); // 7 çeşit: 3 yıldız
            Assert.AreEqual(3, VenueStats.StyleStars(g));
            Assert.IsFalse(GameMode.Locked(def), "üç yıldızda açılır");
            Assert.IsTrue(ItemShop.IsNew(def), "yeni açılan New olur");
            Assert.IsTrue(ItemShop.AnyNew, "dükkân düğmesinde New yazar");
        }

        [Test] public void Pack_item_opens_on_its_night_and_not_before()
        {
            var shop = new ItemShop(); g = Make.Day(shop);
            var def = Catalog.Get(NightSofaPack.Id);
            Assert.IsTrue(GameMode.Locked(def));
            Assert.AreEqual("Opens at night 3", GameMode.LockLabel(def));

            PassNight(g); // 2. gece
            Assert.AreEqual(2, g.Night);
            Assert.IsTrue(GameMode.Locked(def), "2. gecede daha kilitli");
            Assert.AreEqual("Opens at night 3", GameMode.LockLabel(def));

            PassNight(g); // 3. gece
            Assert.AreEqual(3, g.Night);
            Assert.IsFalse(GameMode.Locked(def), "3. gecede açılır");
            Assert.IsTrue(ItemShop.IsNew(def));
        }

        [Test] public void New_item_stands_first_and_loses_new_when_looked_at()
        {
            var shop = new ItemShop(); g = Make.Day(shop);
            PassNight(g); PassNight(g); // 3. gece: yeni kanepe açıldı
            var def = Catalog.Get(NightSofaPack.Id);
            Assert.IsTrue(ItemShop.IsNew(def));

            var section = Catalog.All.Where(d => d.cat == "Oturma" && GameMode.InShop(d) && !GameMode.Locked(d)).ToList();
            var ordered = ItemShop.Ordered(section);
            Assert.AreEqual(NightSofaPack.Id, ordered[0].key, "yeni açılan dükkânda en başta");
            Assert.IsTrue(ordered.Skip(1).All(d => !ItemShop.IsNew(d)), "var olan eşyalar yeni sayılmaz");

            ItemShop.Look(def); // fare karta geldi
            Assert.IsFalse(ItemShop.IsNew(def), "bakılınca New kalkar");
            Assert.IsFalse(ItemShop.AnyNew, "başka yeni yoksa düğmedeki New de kalkar");
            Assert.AreEqual(section[0].key, ItemShop.Ordered(section)[0].key, "görülen eşya eski sırasına döner");

            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var again = new ItemShop(); g = Game.Open(again);
            g.Load(f);
            Assert.IsFalse(ItemShop.IsNew(Catalog.Get(NightSofaPack.Id)), "bakılan eşya kayıttan da New gelmez");
            Assert.IsFalse(GameMode.Locked(Catalog.Get(NightSofaPack.Id)));
        }

        [Test] public void Unlock_stays_after_dropping_below_the_stars()
        {
            var shop = new ItemShop(); g = Make.Day(shop);
            Decor(g, "plant", "rug", "column", "dice", "rope", "lamp", "soba");
            var def = Catalog.Get(StarStoolPack.Id);
            Assert.IsFalse(GameMode.Locked(def));
            g.Venue.hall.items.Clear();
            Assert.AreEqual(0, VenueStats.StyleStars(g));
            Assert.IsFalse(GameMode.Locked(def), "hak edilen eşya geri kilitlenmez");
        }

        [Test] public void Old_save_opens_what_it_already_earned()
        {
            var shop = new ItemShop(); g = Make.Day(shop);
            Decor(g, "plant", "rug", "column", "dice", "rope", "lamp", "soba");
            g.Core.night = 4;
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            f.systems.RemoveAll(s => s.id == nameof(ItemShop)); // bu özellikten önceki kayıt

            var again = new ItemShop(); g = Game.Open(again);
            g.Load(f);
            Assert.IsFalse(GameMode.Locked(Catalog.Get(StarStoolPack.Id)), "üç yıldızı olan eski kayıtta açık");
            Assert.IsFalse(GameMode.Locked(Catalog.Get(NightSofaPack.Id)), "4. gecedeki eski kayıtta açık");
            Assert.IsTrue(ItemShop.IsNew(Catalog.Get(StarStoolPack.Id)), "hak edilen yeni sayılır");
        }

        [Test] public void Existing_items_keep_their_venue_unlocks_and_labels()
        {
            var shop = new ItemShop(); g = Make.Day(shop);
            foreach (var key in new[] { "hilo", "bar", "slot", "poker", "plant", "sofa" })
                Assert.IsFalse(ItemShop.Conditional(Catalog.Get(key)), key);
            Assert.IsFalse(GameMode.Locked(Catalog.Get("hilo")));
            Assert.IsFalse(GameMode.Locked(Catalog.Get("bar")));
            Assert.IsFalse(GameMode.Locked(Catalog.Get("plant")));
            Assert.AreEqual("Venue 2", GameMode.LockLabel(Catalog.Get("slot")));
            Assert.AreEqual("Opens at venue 2", GameMode.LockReason(Catalog.Get("slot")));
            Assert.AreEqual("Venue 3", GameMode.LockLabel(Catalog.Get("poker")));
            Assert.AreEqual("Opens at venue 3", GameMode.LockReason(Catalog.Get("poker")));
            Assert.IsFalse(ItemShop.IsNew(Catalog.Get("hilo")));
            Assert.IsFalse(ItemShop.IsNew(Catalog.Get("slot")));
        }
    }
}
