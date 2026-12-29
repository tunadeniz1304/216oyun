using System.Linq;
using System.Reflection;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Dükkân kartının bilgileri, satın almadan önceki alan önizlemesi ve şeridin yerleşimi (#675).
    public class ShopCardTests
    {
        World oldWorld; Crowd oldCrowd;
        [SetUp] public void Up() { (oldWorld, oldCrowd) = (World.I, Crowd.I); World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; (World.I, Crowd.I) = (oldWorld, oldCrowd); }

        static Game Open(int tier = 1) { var g = Game.Open(Game.FindSystems()); g.NewGame(675); if (tier > 1) Assert.IsNull(g.Find<Moving>().Jump(tier)); return g; }
        static ItemData New(string type) => Catalog.Get(type).NewData();

        [Test] public void Cards_tell_seats_house_share_and_reach()
        {
            Open();
            StringAssert.EndsWith("seats, keeps 8.3%", ItemShop.Gist(New("barbut")));
            StringAssert.EndsWith("keeps 10%", ItemShop.Gist(New("slot")));
            Assert.AreEqual("Reaches 4.5 m", ItemShop.Gist(New("aircon")));
            Assert.AreEqual("Reaches 3 m", ItemShop.Gist(New("sofa")));
            Assert.AreEqual("Watches 7 m", ItemShop.Gist(New("camera")));
            Assert.AreEqual("", ItemShop.Gist(New("plant")));
        }

        [Test] public void Cards_tell_the_running_cost_and_what_breaks()
        {
            Open();
            var slot = New("slot");
            Assert.AreEqual($"{Lang.Money(ItemStats.Nightly(slot))}/night, can break", ItemShop.Burden(slot));
            Assert.AreEqual("$25/night, can break", ItemShop.Burden(New("aircon")));
            Assert.AreEqual("$10/night", ItemShop.Burden(New("bar")));
            Assert.AreEqual("Can break", ItemShop.Burden(New("roulette")));
            Assert.AreEqual("", ItemShop.Burden(New("plant")));
        }

        [Test] public void Cards_tell_small_money_machines_extra_ones_are_decor_only()
        {
            Open(2);
            foreach (var key in ClubMoneyNumbers.Types)
            {
                var d = New(key);
                CollectionAssert.Contains(ItemShop.Details(d), "Up to 2 earn cash; extra ones are decor only.");
                Assert.AreEqual(ClubMoneyNumbers.ExtraDecorShort, ItemShop.Gist(d));
                Assert.LessOrEqual(ItemShop.Gist(d).Length, 26, key);
                Assert.IsFalse(LangCheck.IsTurkish(ItemShop.Gist(d)), key);
            }
        }

        [Test] public void Card_values_use_their_own_icons_and_write_their_names_on_hover()
        {
            var old = Hud.I;
            var go = new GameObject("Card"); go.SetActive(false);
            try
            {
                Open();
                var hud = go.AddComponent<Hud>();
                var values = typeof(Hud).GetMethod("Values", BindingFlags.Instance | BindingFlags.NonPublic);
                VisualElement Row(string key, out string tip, out string seatTip)
                {
                    var d = New(key); var card = new VisualElement();
                    values.Invoke(hud, new object[] { card, (System.Func<string>)(() => VenueStats.Effects(d)), Hud.CardSeats(d), true });
                    tip = card.Q<Label>(className: "card-fx").tooltip;
                    seatTip = card.Q<Label>(className: "card-unit")?.tooltip;
                    return card;
                }
                var plant = Row("plant", out string plantTip, out _);
                var fx = plant.Q<Label>(className: "card-fx");
                Assert.AreEqual(Ico.Magnet, plant.Q<Icon>().Kind);
                Assert.AreNotEqual(Ico.Star, plant.Q<Icon>().Kind);
                Assert.AreEqual("Appeal +1", plantTip);
                Assert.AreEqual(plantTip, fx.tooltip);
                Assert.AreEqual(PickingMode.Position, fx.pickingMode);

                var stool = Row("stool", out string stoolTip, out string seatTip);
                var icons = stool.Query<Icon>().ToList();
                Assert.AreEqual(Ico.Heart, icons[0].Kind);
                Assert.AreEqual("Comfort +1", stoolTip);
                Assert.AreEqual(Ico.Guest, icons[^1].Kind);
                Assert.AreEqual("1 seat", seatTip);
                Assert.AreEqual(seatTip, stool.Q<Label>(className: "card-unit").tooltip);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); Hud.I = old; }
        }

        /// İlk iki masa kartta birbirinden ayrılır: kasaya kalan pay ya da seven müşteri farklıdır.
        [Test] public void The_two_first_tables_do_not_look_the_same()
        {
            Open();
            string Card(string t) => ItemShop.Gist(New(t)) + "|" + ItemShop.Burden(New(t));
            Assert.AreNotEqual(Card("hilo"), Card("barbut"));
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)] public void Every_card_is_short_and_in_English(int tier)
        {
            Open(tier);
            foreach (var def in Catalog.All.Where(d => ItemStats.Of(d.key)?.venue > 0))
            {
                var d = def.NewData();
                foreach (var s in new[] { ItemShop.Gist(d), ItemShop.Burden(d) }) { Assert.LessOrEqual(s.Length, 26, def.key + ": " + s); Assert.IsFalse(LangCheck.IsTurkish(s), s); }
                foreach (var s in ItemShop.Details(d)) Assert.IsFalse(LangCheck.IsTurkish(s), s);
            }
        }

        // ---------- en iyi yer ----------
        static LayoutData Hall(params (string type, float x, float z)[] items)
        {
            var l = new LayoutData(); l.room.w = 12; l.room.d = 10;
            foreach (var (type, x, z) in items) { var d = New(type); (d.id, d.x, d.z) = (l.nextId++, x, z); l.items.Add(d); }
            return l;
        }

        [Test] public void The_preview_goes_where_most_tables_are()
        {
            var l = Hall(("barbut", 4, -3), ("hilo", 4, 0), ("hilo", -5, 4));
            var best = Zones.Best(l, New("sofa"), _ => true);
            Assert.AreEqual(2, Zones.Reached(l, best).Count);
        }
        [Test] public void The_preview_only_uses_free_places()
        {
            var l = Hall(("barbut", 4, -3), ("hilo", 4, 0), ("hilo", -5, 4));
            var best = Zones.Best(l, New("sofa"), d => d.x < 0);
            Assert.Less(best.x, 0); Assert.AreEqual(1, Zones.Reached(l, best).Count);
            Assert.IsNull(Zones.Best(l, New("sofa"), _ => false));
        }
        [Test] public void Items_without_a_reach_have_no_preview() => Assert.IsNull(Zones.Best(Hall(), New("plant"), _ => true));
        [Test] public void Wall_items_are_tried_on_the_back_walls()
        {
            var l = Hall(("hilo", 0, 3));
            foreach (var type in new[] { "aircon", "camera" })
                if (Catalog.Get(type).wall) Assert.Less(Zones.Best(l, New(type), _ => true).host, 0, type);
        }

        // ---------- yerleşim ----------
        /// Kart sayısı, kategori adı ve sağ panel hesaba girmez (#1211). Ekrandaki dikdörtgeni ShopDrawerGallery ölçer.
        [TestCase(1920)] [TestCase(2560)] [TestCase(1477)] public void The_drawer_always_fills_the_same_place(float screen)
        {
            var (left, width) = Hud.DrawerSpan(screen);
            Assert.AreEqual(110, left); Assert.AreEqual(screen - 20, left + width, .5f);
        }
        [TestCase(".he-tray .card-scroll")] [TestCase(".he-tray .card.fx")] public void Its_height_does_not_follow_the_cards(string part)
        {
            string uss = System.IO.File.ReadAllText("Assets/Resources/UI/Hud.uss"); int at = uss.IndexOf("\n" + part + " {");
            Assert.Greater(at, 0, part); StringAssert.IsMatch(@"[ ;]height: \d+px", uss.Substring(at, uss.IndexOf('}', at) - at));
        }
        [Test] public void Item_tools_move_out_from_under_the_door_button()
        {
            var door = new Rect(700, 400, 300, 90);
            Assert.AreEqual(100, Hud.LeftOfDoor(new Rect(100, 420, 320, 62), door), "değmiyorsa kıpırdamaz");
            Assert.AreEqual(372, Hud.LeftOfDoor(new Rect(500, 420, 320, 62), door)); Assert.AreEqual(500, Hud.LeftOfDoor(new Rect(500, 200, 320, 62), door), "üstündeyse kalır");
            Assert.AreEqual(500, Hud.LeftOfDoor(new Rect(500, 420, 320, 62), default), "kapı yokken");
        }
        [Test] public void A_message_moves_under_the_buttons_of_the_selected_item()
        {
            var say = new Rect(800, 152, 300, 44);
            Assert.AreEqual(152, Hud.ToastTop(152, say, Rect.zero));
            Assert.AreEqual(152, Hud.ToastTop(152, say, new Rect(100, 150, 262, 60)), "yanında");
            Assert.AreEqual(152, Hud.ToastTop(152, say, new Rect(820, 400, 262, 60)), "altında");
            Assert.AreEqual(228, Hud.ToastTop(152, say, new Rect(820, 160, 262, 60)));
        }
    }
}
