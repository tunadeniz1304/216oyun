using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Atmosfer turunun fiyatları (#1010): sayılar docs/DENGE.md içindeki ölçümden gelir, burada yalnız aralarındaki ilişki sınanır.
    public class PackPriceTests
    {
        [SetUp] public void Up() => Game.Close();
        [TearDown] public void Down() => Game.Close();

        static ItemData New(string key) => Catalog.Get(key).NewData();

        /// Cam bar oda istemez ama bar odasıyla aynı içkiyi satar: odadan belirgin ucuz olursa kimse bar odası açmaz.
        [TestCase(2)]
        [TestCase(3)]
        public void The_glass_bar_costs_about_as_much_as_a_bar_room(int tier)
        {
            int room = RoomDefs.PriceAt(RoomDefs.Of(RoomKind.Bar), tier) + ItemStats.Price(New("bar"), tier), glass = ItemStats.Price(New(Bars.Glass), tier);
            Assert.That(glass, Is.InRange(room * .7f, room), $"oda ve tezgâh {room}, cam bar {glass}");
        }

        /// Fiyatı mekâna göre değişen yeni eşya kulüpten kumarhaneye taşınıp yüklenince satış değeri artmaz.
        [Test] public void A_new_item_is_not_worth_more_after_the_move()
        {
            var g = Game.Open(new Shop());
            g.NewGame(1010);
            Assert.IsTrue(g.MoveIn(Make.Room(3), 0));
            var bar = New(Bars.Glass); bar.basis = ItemStats.Price(bar, 2);
            var dice = New("barbut"); dice.basis = ItemStats.Price(dice, 1);
            ItemStats.Reprice(bar); ItemStats.Reprice(dice);
            Assert.AreEqual(ItemStats.Price(bar, 2), bar.basis);
            Assert.AreEqual(ItemStats.Price(dice, 3), dice.basis, "eski kaydın kuralı sürüyor (#685)");
        }

        /// Küçük gelir makineleri kulüpte geçen on altı geceden önce bedelini çıkarır.
        [Test] public void Small_machines_pay_for_themselves_in_the_club()
        {
            foreach (var key in ClubMoneyNumbers.Types.Where(t => t != "cashmachine")) // onun geliri müşterinin çektiği paraya bağlı
                Assert.LessOrEqual(ItemStats.Price(New(key), 2) / (float)ClubMoneyNumbers.Income(key), 16, key);
        }

        /// Beş küçük gelir makinesinde sayı tablosu tavanı söyler: en çok iki tanesi para kazandırır (#1162).
        [Test] public void Small_machines_are_capped_at_two()
        {
            Assert.AreEqual(2, ClubMoneyNumbers.Most);
            foreach (var key in ClubMoneyNumbers.Types)
                Assert.AreEqual(2, ItemStats.Of(key).most, key);
        }
    }
}
