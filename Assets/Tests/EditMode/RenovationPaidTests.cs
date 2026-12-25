using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Tadilat iki basışta alınır; tadilata, odaya ve geniş salona gerçekten ödenen bedel hatırlanır (#503).
    public class RenovationPaidTests
    {
        Game g;
        Renovation Works => g.Find<Renovation>();
        Rooms Rooms => g.Find<Rooms>();
        static RenovationDef Def(RenovationKind k) => Renovation.Of(k);

        [TearDown] public void Down() => Game.Close();

        void Open(int tier = 2, int cash = 200000)
        {
            g = Game.Open(new Renovation(), new Rooms(), new Goals()); g.NewGame();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0); g.Set(Stat.Cash, cash, "test");
        }
        void Reload(System.Action<SaveFile> change = null)
        {
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); change?.Invoke(file);
            g = Game.Open(new Renovation(), new Rooms(), new Goals()); g.Load(file);
        }

        // ---------- iki basış ----------
        [Test] public void The_first_click_asks_and_the_second_one_buys()
        {
            Open(1); var walls = Def(RenovationKind.Walls); int cash = g.Cash;
            Assert.IsFalse(Works.Press(walls)); Assert.IsTrue(Works.Asked(walls)); Assert.AreEqual(cash, g.Cash); Assert.IsFalse(Renovation.Has(walls.kind));
            Assert.IsTrue(Works.Press(walls)); Assert.AreEqual(cash - walls.price, g.Cash); Assert.IsTrue(Renovation.Has(walls.kind)); Assert.IsFalse(Works.Asked(walls));
        }
        [Test] public void Another_card_asks_for_itself_and_closing_the_window_forgets()
        {
            Open(1); var walls = Def(RenovationKind.Walls); var paint = Def(RenovationKind.Paint); int cash = g.Cash;
            Works.Press(walls); Assert.IsFalse(Works.Press(paint)); Assert.IsFalse(Works.Asked(walls)); Assert.IsFalse(Works.Press(walls), "soru ötekine geçmişti");
            Works.Forget(); Assert.IsFalse(Works.Press(walls)); Assert.AreEqual(cash, g.Cash);
        }
        [Test] public void What_cannot_be_bought_is_not_asked()
        {
            Open(1, 100); var walls = Def(RenovationKind.Walls); Assert.IsFalse(Works.Press(walls)); Assert.IsFalse(Works.Asked(walls));
            g.Set(Stat.Cash, 300, "test"); Works.Press(walls); g.Set(Stat.Cash, 299, "test"); Assert.IsFalse(Works.Press(walls)); Assert.AreEqual(299, g.Cash); Assert.IsFalse(Renovation.Has(walls.kind));
        }

        // ---------- ödenen ----------
        [Test] public void The_window_can_tell_what_was_really_paid()
        {
            Open(); Assert.IsNull(Works.Paid(RenovationKind.Walls)); Assert.AreEqual(0, Works.PaidTotal); int cash = g.Cash;
            Works.Buy(Def(RenovationKind.Walls)); Assert.AreEqual(VenueNumbers.RenovationPrice(Def(RenovationKind.Walls), 2), Works.Paid(RenovationKind.Walls));
            var water = Def(RenovationKind.Water); Assert.AreEqual(VenueNumbers.RenovationPrice(water, 2) / 2, Works.Price(water), "hedef ödülü"); Works.Buy(water);
            Assert.AreEqual(VenueNumbers.RenovationPrice(water, 2) / 2, Works.Paid(RenovationKind.Water)); Assert.IsNull(Works.Paid(RenovationKind.Paint)); Assert.AreEqual(cash - g.Cash, Works.PaidTotal);
        }
        [Test] public void Rooms_remember_the_price_of_the_size_that_was_bought()
        {
            Open(); int cash = g.Cash; float large = Rooms.Sizes(RoomKind.Vip)[1]; Assert.IsTrue(Rooms.Buy(Rooms.Def(RoomKind.Vip), large)); Assert.IsTrue(Rooms.Buy(Rooms.Def(RoomKind.Front)));
            Assert.AreEqual(7400, Rooms.Paid(RoomKind.Vip)); Assert.AreEqual(Rooms.Def(RoomKind.Front).price, Rooms.Paid(RoomKind.Front)); Assert.IsNull(Rooms.Paid(RoomKind.Bar)); Assert.AreEqual(cash - g.Cash, Rooms.PaidTotal);
        }
        [Test] public void The_wider_hall_is_in_the_total() { Open(3); int cash = g.Cash; Assert.IsTrue(Rooms.BuyWider()); Assert.AreEqual(Rooms.WiderPrice, Rooms.PaidTotal); Assert.AreEqual(cash - g.Cash, Rooms.PaidTotal); }
        [Test] public void Free_rooms_and_pipes_have_no_price() { Open(); Rooms.OpenAll(); Works.DoAll(); Assert.IsTrue(Rooms.Has(RoomKind.Bar)); Assert.IsNull(Rooms.Paid(RoomKind.Bar)); Assert.IsNull(Works.Paid(RenovationKind.Water)); Assert.AreEqual(0, Rooms.PaidTotal + Works.PaidTotal); }
        [Test] public void The_next_venue_starts_from_zero()
        {
            Open(1); Works.Buy(Def(RenovationKind.Water)); Rooms.Buy(Rooms.Def(RoomKind.Bar)); Assert.Greater(Works.PaidTotal, 0); Assert.Greater(Rooms.PaidTotal, 0);
            g.OpenMap(); Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 0)); Assert.AreEqual(0, Works.PaidTotal + Rooms.PaidTotal);
            Works.Buy(Def(RenovationKind.Water)); Assert.AreEqual(Works.PaidTotal, Works.Paid(RenovationKind.Water));
        }

        // ---------- kayıt ----------
        [Test] public void Paid_prices_are_saved()
        {
            Open(); Works.Buy(Def(RenovationKind.Walls)); Rooms.Buy(Rooms.Def(RoomKind.Bar)); int works = Works.PaidTotal, rooms = Rooms.PaidTotal; Reload();
            Assert.AreEqual((works, rooms), (Works.PaidTotal, Rooms.PaidTotal)); Assert.AreEqual(VenueNumbers.RenovationPrice(Def(RenovationKind.Walls), 2), Works.Paid(RenovationKind.Walls)); Assert.AreEqual(rooms, Rooms.Paid(RoomKind.Bar));
        }
        [Test] public void In_an_old_save_the_price_is_unknown_and_only_new_ones_are_added_up()
        {
            Open(); Works.Buy(Def(RenovationKind.Walls)); Rooms.Buy(Rooms.Def(RoomKind.Bar)); int cash = g.Cash;
            Reload(f => Assert.AreEqual(2, f.systems.RemoveAll(s => s.id is "Renovation" or "Rooms"), "eski kayıtta bu iki sistem yok"));
            Assert.AreEqual(cash, g.Cash); Assert.IsTrue(Renovation.Has(RenovationKind.Walls)); Assert.IsTrue(Rooms.Has(RoomKind.Bar));
            Assert.IsNull(Works.Paid(RenovationKind.Walls)); Assert.IsNull(Rooms.Paid(RoomKind.Bar)); Assert.AreEqual(0, Works.PaidTotal + Rooms.PaidTotal);
            Works.Buy(Def(RenovationKind.Paint)); Assert.AreEqual(cash - g.Cash, Works.PaidTotal);
        }
    }
}
