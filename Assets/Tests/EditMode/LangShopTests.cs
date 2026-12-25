using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class LangTests
    {
        [TearDown] public void Down() { Lang.English = true; Game.Close(); }

        [Test] public void House_Edge_is_English_and_old_modes_are_Turkish() { Lang.English = true; Assert.AreEqual("Rotate left", Lang.T("Sola çevir")); Lang.English = false; Assert.AreEqual("Sola çevir", Lang.T("Sola çevir")); }
        [Test] public void An_unknown_text_comes_back_unchanged() { Lang.English = true; Assert.AreEqual("Hi-Lo", Lang.T("Hi-Lo")); Assert.IsNull(Lang.T(null)); }
        [Test] public void Others_can_add_their_own_words() { Lang.Add(("Deneme sözü", "Test word")); Assert.AreEqual("Test word", Lang.T("Deneme sözü")); }
        [TestCase(1500, "$1,500")] [TestCase(-200, "-$200")] [TestCase(0, "$0")] [TestCase(-.3f, "$0")] [TestCase(1234567, "$1,234,567")]
        public void Money_is_written_the_English_way(float v, string want) { Lang.English = true; Assert.AreEqual(want, Lang.Money(v)); Assert.AreEqual(want, Economy.Money(v)); }
        [Test] public void Old_modes_keep_their_money_format() { Lang.English = false; Assert.AreEqual("1.500 $", Economy.Money(1500)); }
    }

    public class ShopTests
    {
        [TearDown] public void Down() => Game.Close();
        static ItemDef D(string k) => Catalog.Get(k);

        [Test] public void The_first_venue_sells_two_games() { Make.Day(new Shop()); foreach (var k in new[] { "hilo", "barbut" }) Assert.IsFalse(GameMode.Locked(D(k)), k); foreach (var k in new[] { "slot", "fortune", "roulette", "blackjack" }) { Assert.IsTrue(GameMode.InShop(D(k)), k); Assert.IsTrue(GameMode.Locked(D(k)), k); } }
        [Test] public void Partition_walls_are_not_for_sale_and_poker_waits_for_the_casino() { Make.Day(new Shop()); foreach (var k in new[] { "wall", "glass", "arch" }) Assert.IsFalse(GameMode.InShop(D(k)), k); Assert.IsTrue(GameMode.InShop(D("poker"))); Assert.IsTrue(GameMode.Locked(D("poker"))); }
        [Test] public void The_old_price_is_used_until_a_system_brings_its_own() { var p = new Probe(); Make.Day(p); var hilo = D("hilo").NewData(); Assert.AreEqual(400, Economy.Price(hilo)); p.price = 420; Assert.AreEqual(420, Economy.Price(hilo)); }
        [Test] public void A_system_can_change_where_an_item_opens() { var p = new Probe { tier = 3 }; Make.Day(p); Assert.IsTrue(GameMode.Locked(D("hilo"))); p.tier = 0; Assert.IsFalse(GameMode.InShop(D("hilo"))); }
        [Test] public void You_cannot_buy_what_you_cannot_pay() { var g = Make.Day(); var barbut = D("barbut").NewData(); Assert.IsTrue(GameMode.Afford(null, barbut)); g.Add(Stat.Cash, -400, "x"); Assert.IsFalse(GameMode.Afford(null, barbut)); }

        static (Game g, Shop shop) Open() { var shop = new Shop(); return (Make.Day(shop), shop); }
        static ItemData Put(Game g, string key) { var d = D(key).NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); return d; }

        [Test] public void Buying_takes_the_price_and_names_the_item() { var (g, shop) = Open(); Put(g, "hilo"); shop.Settle(); Assert.AreEqual(1100, g.Cash); Assert.IsTrue(g.Core.today.lines.Exists(l => l.amount == -400 && l.why == Lang.T(D("hilo").name))); }
        [Test] public void Undoing_a_purchase_leaves_no_trace() { var (g, shop) = Open(); int before = g.Core.today.lines.Count; var d = Put(g, "hilo"); shop.Settle(); g.Venue.hall.items.Remove(d); shop.Settle(); Assert.AreEqual(1500, g.Cash); Assert.AreEqual(before, g.Core.today.lines.Count); }
        [Test] public void Making_it_bigger_costs_only_the_difference() { var (g, shop) = Open(); var d = Put(g, "hilo"); shop.Settle(); d.len += .4f; shop.Settle(); Assert.AreEqual(1500 - Economy.Price(d), g.Cash, .5f); Assert.Less(g.Cash, 1100); }
        [Test] public void After_a_night_an_item_sells_for_half() { var (g, shop) = Open(); var d = Put(g, "hilo"); shop.Settle(); g.SkipNight(); g.NextDay(); int before = g.Cash; g.Venue.hall.items.Remove(d); shop.Settle(); Assert.AreEqual(before + 200, g.Cash); }
        [Test] public void Settling_twice_charges_once() { var (g, shop) = Open(); Put(g, "hilo"); shop.Settle(); shop.Settle(); Assert.AreEqual(1100, g.Cash); }
        [Test] public void Items_that_came_with_the_venue_are_not_charged() { var shop = new Shop(); var g = Make.Map(shop); var v = Make.Room(); var d = D("tea").NewData(); d.id = 1; v.hall.items.Add(d); g.MoveIn(v, 1500); shop.Settle(); Assert.AreEqual(1500, g.Cash); }
        [Test] public void A_loaded_hall_is_not_charged_again() { var (g, shop) = Open(); Put(g, "hilo"); shop.Settle(); var f = g.ToSave(); var again = new Shop(); var h = Game.Open(again); h.Load(f); again.Settle(); Assert.AreEqual(1100, h.Cash); }
    }

    public class BridgeTests
    {
        [TearDown] public void Down() => Game.Close();

        [Test] public void Building_is_only_for_the_day() { var g = Make.Map(); Assert.IsFalse(GameMode.Building); g.MoveIn(Make.Room(), 0); Assert.IsTrue(GameMode.Building); g.OpenNight(); Assert.IsFalse(GameMode.Building); Assert.IsTrue(GameMode.InNight); }
        [Test] public void Guests_come_only_at_night() { var g = Make.Day(new GuestProbe()); Assert.AreEqual(0, GameMode.GuestTarget(14)); g.OpenNight(); Assert.AreEqual(6, GameMode.GuestTarget(14)); }
        [Test] public void Lights_come_back_on_every_night() { var g = Make.Day(); g.OpenNight(); g.LightsOff = true; Assert.IsTrue(GameMode.Dark); g.SkipNight(); g.NextDay(); Assert.IsFalse(GameMode.Dark); }
        [Test] public void Old_saves_stay_in_the_folder_of_the_old_name() { StringAssert.EndsWith("Casino Salonu/salon.json", GameMode.OldSave("salon.json").Replace('\\', '/')); }
        [Test] public void Without_an_open_game_the_old_rules_answer() { Assert.IsFalse(GameMode.HouseEdge); Assert.IsTrue(GameMode.Building); Assert.IsFalse(GameMode.Playing); Assert.AreEqual(14, GameMode.GuestTarget(14)); }

        class GuestProbe : GameSystem { public override int? Guests() => 6; }
    }
}
