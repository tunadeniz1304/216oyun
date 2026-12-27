using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Sade eşya kartı ve hedef pinleri (#830).
    public class ItemCardTests
    {
        World world, oldWorld;
        Crowd crowd, oldCrowd;
        BuildController build, oldBuild;
        Game g;

        [SetUp] public void Up()
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
            (oldWorld, oldCrowd, oldBuild) = (World.I, Crowd.I, BuildController.I);
            ItemNames.Register();
            world = World.I = new GameObject("World").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            crowd = Crowd.I = new GameObject("Crowd").AddComponent<Crowd>();
            build = BuildController.I = new GameObject("Build").AddComponent<BuildController>();
            g = Make.Day(new CityMap(), new Shop(), new ItemShop(), new TableWarnings(), new Wear(), new EdgePanel());
            g.Set(Stat.Cash, 6000, "test");
            world.Apply(g.Venue.hall, false);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
        }

        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            foreach (var c in new Component[] { build, crowd, world }) if (c) Object.DestroyImmediate(c.gameObject);
            (World.I, Crowd.I, BuildController.I) = (oldWorld, oldCrowd, oldBuild);
        }

        PlacedItem Put(string type, float x = 0)
        {
            var d = Catalog.Get(type).NewData();
            d.x = x;
            return world.Add(d);
        }

        VisualElement Row(PlacedItem item)
        {
            build.Select(item);
            var row = new VisualElement();
            ItemCard.Actions(row, item.data);
            return row;
        }

        [TestCase("blackjack", 1, "Keeps 2%, feels 7% · some object")]
        [TestCase("blackjack", 0, "Keeps 0.5% · all fine")]
        public void The_edge_sentence_is_short_on_the_card_and_whole_on_hover(string type, int rule, string brief)
        {
            var d = Catalog.Get(type).NewData();
            HouseEdge.SetRule(d, rule);
            var panel = new VisualElement();
            var say = Hud.Text(EdgePanel.Say(d, 3), "edge-say");
            string full = say.text;
            panel.Add(say);
            ItemCard.Compact(panel);
            ItemCard.Compact(panel); // ikinci geçiş bir şey bozmaz
            Assert.AreEqual(brief, say.text);
            Assert.AreEqual(full, say.tooltip);
            Assert.AreEqual(full, ItemCard.Full(say));
            Assert.AreEqual(PickingMode.Position, say.pickingMode);
        }

        [TestCase("vs-trouble", "No power: the old wiring already runs 3 machines. Fix it in the Venue window.", "No power")]
        [TestCase("tw-panel", "Guests cannot reach this table", "Unreachable")]
        [TestCase("vs-adds", "A whale sits here if guests feel 3% or less and trust you.", "Whale seat")]
        [TestCase("vs-adds", "Guests at 2 tables close to it are happier.", "Cheers 2 tables")]
        [TestCase("vs-adds", "Close to this table: Plant, Camera.", "Near: Plant, Camera")]
        public void Long_lines_keep_their_full_text(string cls, string full, string brief)
        {
            var panel = new VisualElement();
            var line = Hud.Text(full, cls);
            panel.Add(line);
            ItemCard.Compact(panel);
            Assert.AreEqual(brief, line.text);
            Assert.AreEqual(full, line.tooltip);
        }

        [Test] public void Turn_copy_and_sell_sit_in_one_row()
        {
            var row = Row(Put("slot"));
            CollectionAssert.AreEqual(new[] { Ico.Right, Ico.Copy, Ico.Trash }, row.Children().Select(b => b.Q<Icon>().Kind));
            Assert.AreEqual(3, row.Query(className: "he-act").ToList().Count);
            Assert.AreEqual(Lang.Money(Costs.SalePrice(build.selected.data)), row.Q(className: "sell").Q<Label>().text);
        }

        [Test] public void Selling_from_the_card_takes_two_presses()
        {
            Put("slot", -2);
            var plant = Put("plant", 2);
            int cash = g.Cash, sale = Costs.SalePrice(plant.data);
            var sell = Row(plant).Q(className: "sell");
            ItemCard.PressSell(sell);
            Assert.AreEqual((2, cash), (world.items.Count, g.Cash));
            Assert.IsTrue(sell.ClassListContains("ask"));
            Assert.AreEqual("Sure? " + Lang.Money(sale), sell.Q<Label>().text);
            ItemCard.PressSell(sell);
            Assert.AreEqual((1, cash + sale), (world.items.Count, g.Cash));
        }

        [Test] public void The_last_game_cannot_be_sold_and_says_why()
        {
            var sell = Row(Put("slot")).Q(className: "sell");
            Assert.IsTrue(sell.ClassListContains("off"));
            Assert.AreEqual(TableWarnings.LastGame, sell.tooltip);
            ItemCard.PressSell(sell);
            Assert.AreEqual(1, world.items.Count);
        }

        [Test] public void Pins_stand_for_the_three_stamps()
        {
            var row = new VisualElement();
            GoalsView.Pins(row, g.Find<CityMap>().CanBuy(VenueDefs.Of(2)), new GoalsView.Peek());
            var pins = row.Query(className: "goal-pin").ToList();
            CollectionAssert.AreEqual(new[] { Ico.Check, Ico.Star, Ico.Coin }, pins.Select(p => p.Q<Icon>().Kind));
            CollectionAssert.AreEqual(new[] { Need.Goals, Need.Reputation, Need.Cash }, pins.Select(p => (Need)p.userData));
            GoalsView.Pins(row, null, new GoalsView.Peek()); // son mekân
            Assert.AreEqual(Ico.Check, row.Query(className: "goal-pin").ToList().Single().Q<Icon>().Kind);
        }

        [Test] public void Hover_opens_a_pin_and_a_click_holds_it()
        {
            var peek = new GoalsView.Peek();
            Assert.AreEqual(-1, peek.Open);
            peek.Enter(1); Assert.AreEqual(1, peek.Open);
            peek.Leave(1); Assert.AreEqual(-1, peek.Open);
            peek.Enter(2); peek.Click(2); peek.Leave(2);
            Assert.AreEqual(2, peek.Open, "tıklanan kalır");
            peek.Enter(3); peek.Click(2);
            Assert.AreEqual(-1, peek.Open, "yeniden tıklanınca kapanır");
        }

        [Test] public void Goals_turn_into_pins_only_beside_a_house_edge_item_card()
        {
            Assert.IsTrue(GoalsView.Pinned(true, true));
            Assert.IsFalse(GoalsView.Pinned(true, false), "eşya seçili değilken kutu eskisi gibi");
            Assert.IsFalse(GoalsView.Pinned(false, true), "eski modlar değişmez");
        }

        [Test] public void The_clock_card_says_a_casino_has_no_clocks()
        {
            var lines = ItemShop.Details(Catalog.Get("clock").NewData());
            CollectionAssert.Contains(lines, ItemShop.ClockHint);
            Assert.AreEqual("No clocks in a casino: guests are meant to lose track of time.", ItemShop.ClockHint);
            Assert.IsFalse(LangCheck.IsTurkish(ItemShop.ClockHint), ItemShop.ClockHint);
            foreach (var def in Catalog.All)
                if (def.key != "clock")
                    CollectionAssert.DoesNotContain(ItemShop.Details(def.NewData()), ItemShop.ClockHint, def.key);
            var stat = ItemStats.Of("clock");
            Assert.AreEqual(100, stat.price); Assert.AreEqual(0, stat.nightly); Assert.AreEqual(1, stat.venue);
            Assert.AreEqual(0f, stat.appeal); Assert.AreEqual(1f, stat.comfort);
        }

        [Test] public void The_clock_hint_is_due_once_per_session()
        {
            var shop = g.Find<ItemShop>();
            Assert.IsFalse(shop.TakeClockHint("plant"));
            Assert.IsTrue(shop.TakeClockHint("clock"));
            Assert.IsFalse(shop.TakeClockHint("clock"), "ikinci Saat'te tekrar etmez");
        }
    }
}
