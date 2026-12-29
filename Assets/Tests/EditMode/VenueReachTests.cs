using System;
using System.IO;
using Casino.EditorTools;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Oyuncu 1. mekânda kilitlenmesin (#1127). Borçsuz bot DebtFreeBalanceTests'te; her oyunu denemeyen o bot, tek kötü masanın öbürlerini kilitlediğini göstermiyor.
    public class VenueReachTests
    {
        string dir;
        [SetUp] public void Up() => Saves.Dir = dir = Path.Combine(Path.GetTempPath(), "HouseEdgeReach_" + Guid.NewGuid().ToString("N"));
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Saves.Dir = null;
        }

        /// 24 oyunda 2. mekâna ortanca 16-17. gecede geçiliyor. İlk 8 tohumda 24. geceye 7 oyun yetişiyor, #1126 hatası varken 2 ya da 3.
        const int Games = 8, Limit = 24, Least = 5;

        [Test] public void Bots_reach_the_second_venue([Values("balanced", "careful")] string key)
        {
            int reached = 0;
            for (int seed = 1; seed <= Games; seed++) if (new BotPlayer(BotPlayer.Style(key), seed, Limit).Play().entered[2] > 0) reached++;
            Assert.GreaterOrEqual(reached, Least, $"{key}: {Limit}. geceye kadar geçen {reached}/{Games}");
        }

        /// Ayarına dokunulmamış oyun, satıldığı mekânların hiçbirinde herkese fazla gelmesin.
        [Test] public void No_game_is_too_much_for_everyone_as_it_comes([Values(1, 2, 3)] int tier)
        {
            int seen = 0;
            foreach (var game in HouseEdge.Games)
            {
                if (ItemStats.Of(game.key) is not { } stats || stats.venue <= 0 || stats.venue > tier || VenueDefs.LeftBehind(game.key, tier)) continue;
                seen++;
                Assert.AreNotEqual("Too much for everyone", EdgePanel.WhoMinds(HouseEdge.Felt(game.key, HouseEdge.Edge(Catalog.Get(game.key).NewData())), tier), game.key);
            }
            Assert.Greater(seen, 3);
        }
    }
}
