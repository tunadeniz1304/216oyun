using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Poker masası kumarhanenin tek kazanan oyunu olmasın (#612).
    public class PokerBalanceTests
    {
        /// Dolu bir masanın, cebi 1 olan müşterilerden saniyede bekleyebileceği en çok kazanç.
        static float Best(string type)
        {
            var game = HouseEdge.Of(type); int seats = Catalog.Build(Catalog.Get(type).NewData()).seats.Count(s => s.kind == SeatKind.Table);
            return seats * game.stake * game.rules.Max(r => r.edge) / game.pace;
        }

        [Test] public void A_full_poker_table_earns_about_as_much_as_roulette()
        {
            float ratio = Best("poker") / Best("roulette");
            Assert.That(ratio, Is.InRange(.5f, 1.6f), "bahis 0,12 iken oran 1,26; 0,25 iken 2,63 idi ve botlar kumarhaneyi yalnız pokerle dolduruyordu");
        }
    }
}
