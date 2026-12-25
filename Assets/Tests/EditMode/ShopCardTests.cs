using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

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
            Assert.AreEqual($"{Lang.Money(ItemStats.Nightly(slot))} a night, breaks down", ItemShop.Burden(slot));
            Assert.AreEqual("$25 a night, breaks down", ItemShop.Burden(New("aircon")));
            Assert.AreEqual("$10 a night", ItemShop.Burden(New("bar")));
            Assert.AreEqual("Breaks down", ItemShop.Burden(New("roulette")));
            Assert.AreEqual("", ItemShop.Burden(New("plant")));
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
            var g = Open(); var l = g.Venue.hall; l.items.Clear(); l.room.w = 12; l.room.d = 10;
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
        [Test] public void A_few_cards_make_a_short_strip_in_the_middle()
        {
            var (left, width) = Hud.DrawerSpan(5, 400, 1920, 20);
            Assert.Less(width, 1200); Assert.AreEqual(1920 / 2f, left + width / 2, .5f);
        }
        [TestCase(1920)] [TestCase(2560)] public void Many_cards_never_leave_the_screen(float screen)
        {
            var (left, width) = Hud.DrawerSpan(30, 400, screen, 366);
            Assert.AreEqual(20, left, .5f); Assert.AreEqual(screen - 366, left + width, .5f);
        }
        [Test] public void The_strip_is_never_narrower_than_its_tabs() => Assert.GreaterOrEqual(Hud.DrawerSpan(1, 600, 1920, 20).width, 600);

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
