using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Resim, ayna, halı ve lamba verdikleri puana göre pahalı değildir; eski kayıtta kasa oynamaz (#506).
    public class DecorPriceTests
    {
        [TearDown] public void Down() => Game.Close();

        static ItemData D(string key) => Catalog.Get(key).NewData();
        static int Points(string key) => ItemStats.Value(D(key), Mod.Appeal) + ItemStats.Value(D(key), Mod.Comfort);

        // ---------- bedel / puan ----------
        [TestCase("painting", "plant")] [TestCase("painting", "poster")] [TestCase("mirror", "plant")] [TestCase("rug", "plant")]
        [TestCase("lamp", "pendant")] [TestCase("lamp", "sconce")] [TestCase("lamp", "clock")]
        public void A_point_costs_the_same_as_in_the_small_decorations(string key, string small)
        {
            Assert.AreEqual((float)ItemStats.Price(D(small)) / Points(small), (float)ItemStats.Price(D(key)) / Points(key), .01f, key);
        }

        [Test] public void The_rug_gives_as_much_as_a_plant_and_a_poster_for_the_same_money()
        {
            int per = (ItemStats.Price(D("plant")) + ItemStats.Price(D("poster"))) / (Points("plant") + Points("poster"));
            Assert.AreEqual(per * Points("rug"), ItemStats.Price(D("rug")));
        }

        /// Tablodaki puan ekranda görünenle aynı olsun: 1,2 yazıp 1 saymak bu işin sebebiydi.
        [TestCase("painting")] [TestCase("mirror")] [TestCase("rug")] [TestCase("lamp")]
        public void The_table_holds_the_points_the_player_sees(string key)
        {
            var r = ItemStats.Of(key);
            Assert.AreEqual(r.appeal, ItemStats.Value(D(key), Mod.Appeal)); Assert.AreEqual(r.comfort, ItemStats.Value(D(key), Mod.Comfort));
        }

        // ---------- eski kayıt ----------
        /// #506'dan önceki fiyatlar.
        static readonly (string key, int price)[] Old = { ("painting", 200), ("mirror", 200), ("rug", 300), ("lamp", 150) };

        /// Süsleri eski fiyatla almış kayıt, açılmış hâli. Dün alınanın kayıtta yarı değeri ve o günkü fiyatı durur, bugün alınanın ikisi de 0'dır.
        static Game OldSave(bool today)
        {
            var g = Make.Day(new Shop(), new ItemShop(), new FixedSize());
            foreach (var (key, price) in Old) { var d = D(key); d.id = g.Venue.hall.nextId++; if (!today) (d.book, d.basis) = (price / 2f, price); g.Venue.hall.items.Add(d); }
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var h = Game.Open(new Shop(), new ItemShop(), new FixedSize()); h.Load(f); return h;
        }

        [Test] public void An_old_save_keeps_its_cash([Values] bool today)
        {
            var g = OldSave(today); var shop = g.Find<Shop>(); Assert.AreEqual(1500, g.Cash, "açılınca");
            shop.Settle(); Assert.AreEqual(1500, g.Cash, "salon ilk değişince");
            var plant = D("plant"); plant.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(plant); shop.Settle();
            Assert.AreEqual(1500 - ItemStats.Price(plant), g.Cash, "yalnız yeni eşyanın parası çıkar");
            g.Venue.hall.items.Remove(plant); shop.Settle(); Assert.AreEqual(1500, g.Cash);
        }

        [Test] public void Old_decorations_never_sell_for_more_than_before([Values] bool today)
        {
            var g = OldSave(today);
            foreach (var (key, price) in Old)
            {
                int cash = g.Cash, before = today ? price : price / 2; g.Venue.hall.items.Remove(g.Venue.hall.items.Single(i => i.type == key)); g.Find<Shop>().Settle();
                if (key == "lamp") Assert.That(g.Cash - cash, Is.InRange(1, before), key); // fiyatı inen tek süs
                else Assert.AreEqual(before, g.Cash - cash, key);
            }
        }
    }
}
