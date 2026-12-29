using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// #985: taşınınca kutudakiler yeni mekâna kutuda gelir, salondakiler kalır.
    public class StorageMoveTests
    {
        Game g;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static ItemData Item(string type, LayoutData hall) { var d = Catalog.Get(type).NewData(); d.id = hall.nextId++; return d; }

        LayoutData Open()
        {
            g = Make.Day(new Shop(), new ItemShop(), new TableWarnings(), new Wear(), new Storage());
            g.Set(Stat.Cash, 50000, "test");
            var hall = g.Venue.hall;
            hall.items.Add(Item("hilo", hall)); hall.items.Add(Item("sofa", hall));
            foreach (var type in new[] { "blackjack", "plant", "plant" }) hall.box.Add(Item(type, hall));
            (hall.box[0].rule, hall.box[0].wear, hall.box[0].broken) = (1, 40, true);
            return hall;
        }
        void Move() { g.OpenMap(); Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 6000)); }

        [Test] public void The_box_comes_full_and_the_hall_stays_behind()
        {
            var old = Open(); Move(); var hall = g.Venue.hall;
            CollectionAssert.AreEqual(new[] { "blackjack", "plant", "plant" }, hall.box.Select(d => d.type));
            Assert.AreEqual((1, 40f, true), (hall.box[0].rule, (float)hall.box[0].wear, hall.box[0].broken), "ayarı ve yıpranması olduğu gibi gelir");
            CollectionAssert.AreEqual(new[] { "hilo", "sofa" }, old.items.Select(d => d.type)); Assert.IsEmpty(old.box, "eşya iki yerde birden olmaz");
            var ids = hall.items.Concat(hall.box).Select(d => d.id).ToArray();
            CollectionAssert.AllItemsAreUnique(ids); Assert.Greater(hall.nextId, ids.Max());
            var again = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(hall)); Assert.AreEqual(3, again.box.Count, "kayıtta da kutuda");
        }

        [Test] public void Carrying_the_box_costs_a_share_of_its_price()
        {
            var old = Open(); int fee = Mathf.RoundToInt(old.box.Sum(Economy.Price) * MoveNumbers.Carry), cash = g.Cash;
            Assert.Greater(fee, 0); Assert.AreEqual(fee, MoveNumbers.CarryCost(g));
            Move();
            Assert.AreEqual(cash - 6000 - fee, g.Cash);
            Assert.AreEqual(-fee, g.Core.today.lines.Single(l => l.why == "Carrying the box").amount);
        }

        /// #1160: kumarhanede aynı masa daha pahalıdır; kutuyla gelen eski fiyatından fazlaya satılmaz.
        [TestCase("hilo", false)] [TestCase("hilo", true)] [TestCase("glassblocks", false)] [TestCase("glassblocks", true)] public void A_carried_item_never_sells_for_more_than_before(string type, bool old)
        {
            var hall = Open(); Move(); hall = g.Venue.hall; hall.box.Clear();
            var d = Item(type, hall); hall.box.Add(d); g.Find<Shop>().Loaded();
            if (old) { Economy.Age(hall); g.Find<Shop>().Loaded(); }
            float club = Economy.Price(d), before = Economy.Worth(d);
            g.OpenMap(); g.Set(Stat.Cash, 500000, "test"); Assert.IsTrue(g.MoveIn(VenueDefs.Of(3).Make(), 15000));
            Assert.Greater(Economy.Price(d), club, "kumarhanede dükkân fiyatı daha yüksek");
            Assert.AreEqual(before, Economy.Worth(d), .01f);
            var again = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(g.Venue.hall)); ItemStats.Reprice(again.box[0]);
            Assert.AreEqual(before, Economy.Worth(again.box[0]), .01f, "kayıttan dönünce de aynı");
            Economy.Age(g.Venue.hall);
            Assert.AreEqual(club / 2, Economy.Worth(d), .01f, "bir gece sonra ödenenin yarısı");
        }

        [Test] public void An_empty_box_costs_nothing()
        {
            Open().box.Clear(); int cash = g.Cash;
            Move();
            Assert.AreEqual(cash - 6000, g.Cash); Assert.IsFalse(g.Core.today.lines.Any(l => l.why == "Carrying the box"));
        }

        /// Yalnız odada duran ya da artık satılmayan eşya da kaybolmaz, kutuda bekler.
        [Test] public void What_has_no_place_there_waits_in_the_box()
        {
            var old = Open(); var room = RoomDefs.Of(RoomKind.Toilet).only[0];
            old.box.Add(Item(room, old));
            Move();
            Assert.AreEqual(4, g.Venue.hall.box.Count); Assert.AreEqual(room, g.Venue.hall.box[3].type);
        }

        [Test] public void The_move_screen_shows_what_comes()
        {
            Open(); var panel = new VisualElement();
            foreach (var s in g.Systems) s.MovePanel(VenueDefs.Of(2), panel);
            StringAssert.StartsWith(StorageView.Comes, panel.Q<Label>(className: "move-box-title").text);
            StringAssert.Contains(Lang.Money(MoveNumbers.CarryCost(g)), panel.Q<Label>(className: "move-box-title").text);
            CollectionAssert.AreEqual(new[] { "Blackjack table", "Potted plant ×2" }, panel.Query<Label>(className: "move-box-name").ToList().Select(l => l.text));
            g.Venue.hall.box.Clear(); panel.Clear();
            foreach (var s in g.Systems) s.MovePanel(VenueDefs.Of(2), panel);
            Assert.AreEqual(0, panel.childCount, "kutu boşsa satır yok");
        }
    }
}
