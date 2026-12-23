using System;
using System.IO;
using System.Linq;
using Casino.EditorTools;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Denge botu (#343): tekrarlanabilir mi, oyuncunun kaydına dokunuyor mu, her bot oynayabiliyor mu?
    public class BalanceBotTests
    {
        const int Few = 12;
        string dir;

        [SetUp] public void Up() => Saves.Dir = dir = Path.Combine(Path.GetTempPath(), "HouseEdgeBot_" + Guid.NewGuid().ToString("N"));
        [TearDown] public void Down()
        {
            Game.Close();
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Saves.Dir = null;
        }

        static string Text(BotResult r) => $"{r.ending} {r.nights} {r.cash} {r.reputation} {r.heat} {r.trust} {r.raids} {r.Profit} " +
            string.Join(",", r.games.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key + x.Value));

        [Test] public void Every_bot_plays_some_nights([Values("careful", "balanced", "greedy", "careless")] string key)
        {
            var r = new BotPlayer(BotPlayer.Style(key), 3, Few).Play();
            Assert.Greater(r.at.Sum(), 0);
            Assert.IsTrue(r.nights == Few || r.ending is Police.Ending or Debt.Ending, Text(r));
            Assert.IsNotEmpty(r.games);
        }

        [Test] public void The_same_seed_gives_the_same_game([Values("balanced", "careless")] string key)
        {
            string first = Text(new BotPlayer(BotPlayer.Style(key), 5, Few).Play());
            // yerleri hatırlayan liste boşken de sonuç değişmemeli
            BotHall.Forget();
            Assert.AreEqual(first, Text(new BotPlayer(BotPlayer.Style(key), 5, Few).Play()));
            Assert.AreNotEqual(first, Text(new BotPlayer(BotPlayer.Style(key), 6, Few).Play()));
        }

        [Test] public void The_players_save_is_not_touched()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Saves.FilePath, "oyuncunun kaydı");
            UnityEngine.Random.InitState(9);
            var dice = JsonUtility.ToJson(UnityEngine.Random.state);
            Sim.Hold = false;
            new BotPlayer(BotPlayer.Style("balanced"), 1, Few).Play();
            Assert.AreEqual("oyuncunun kaydı", File.ReadAllText(Saves.FilePath));
            Assert.AreEqual(1, Directory.GetFiles(dir).Length);
            Assert.IsNull(Game.I);
            Assert.IsFalse(Sim.Hold);
            Assert.AreEqual(dice, JsonUtility.ToJson(UnityEngine.Random.state));
        }

        [Test] public void Tables_never_block_the_way()
        {
            var g = Game.Open(Game.FindSystems());
            g.NewGame(1);
            Assert.IsTrue(g.Find<CityMap>().Buy(VenueDefs.Of(1)));
            var hall = g.Venue.hall;
            int n = 0;
            for (; n < 20; n++)
            {
                var d = Catalog.Get(n % 2 == 0 ? "hilo" : "barbut").NewData();
                if (!BotHall.Find(hall, d)) break;
                d.id = hall.nextId++;
                hall.items.Add(d);
                Assert.IsTrue(BotHall.Reachable(hall));
            }
            Assert.That(n, Is.InRange(2, 8), "küçük salona sınırsız masa sığmaz");
        }
    }
}
