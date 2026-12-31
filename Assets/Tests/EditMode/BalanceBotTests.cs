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
            BotPlayer.Off.Clear();
            Game.Close();
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Saves.Dir = null;
        }

        static string Text(BotResult r) => $"{r.ending} {r.nights} {r.cash} {r.reputation} {r.heat} {r.trust} {r.raids} {r.Profit} {r.shows} {r.whales} {r.whaleTake} " +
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

        /// Bot yeni sistemleri de oynar (#696); kapatılınca oynamaz, yoksa ölçümün öncesi ve sonrası karşılaştırılamaz.
        [Test] public void The_new_systems_are_played_and_can_be_switched_off()
        {
            var r = new BotPlayer(BotPlayer.Style("balanced"), 5, Few).Play();
            Assert.Greater(r.played.Where(x => Enum.IsDefined(typeof(Poster), x.Key)).Sum(x => x.Value), 0, "afiş");
            Assert.Greater(r.played.Where(x => Enum.IsDefined(typeof(NightMove), x.Key)).Sum(x => x.Value), 0, "hamle");
            try
            {
                BotPlayer.Off.UnionWith(new[] { "parcels", "steps", "posters", "moves" });
                r = new BotPlayer(BotPlayer.Style("balanced"), 5, Few).Play();
                Assert.IsEmpty(r.played);
                Assert.IsEmpty(r.grown);
            }
            finally { BotPlayer.Off.Clear(); }
        }

        /// 2. mekâna geçemeyen oyunun nedeni raporda görünür (#1131).
        [Test] public void The_report_says_what_the_first_venue_is_missing()
        {
            var r = new BotPlayer(BotPlayer.Style("balanced"), 5, 6).Play();
            Assert.AreEqual(0, r.entered[2], "altı gecede taşındı, tohumu değiştir");
            Assert.IsTrue(r.waits.Keys.Any(k => k.StartsWith("1/")), "eksik şart yok");
            Assert.IsFalse(r.waits.Keys.Any(k => k.StartsWith("2/")));
            Assert.IsNotEmpty(r.lastWait);
            string table = BalanceReport.Table(BotPlayer.Style("balanced"), new() { r });
            StringAssert.Contains("| 1. mekânda eksik kalan şart, oyun başına gece | " + r.waits.OrderByDescending(x => x.Value).First().Key[2..] + " ", table);
            StringAssert.Contains("| 2. mekâna geçemeden biten: " + r.ending + ", son eksik " + r.lastWait + " | 1 oyun, tohum 5 |", table);
            StringAssert.DoesNotContain("2. mekânda eksik kalan şart", table);
            Assert.IsNotEmpty(r.fame); Assert.IsTrue(r.fame.Keys.All(k => k.StartsWith("1/")), "itibarın sebebi mekânıyla yazılmalı");
            StringAssert.Contains("| 1. mekânda itibarı değiştiren, 10 gecede | " + r.fame.OrderByDescending(x => System.Math.Abs(x.Value)).First().Key[2..] + " ", table);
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

        /// Kumarhaneye parası ve güveniyle gelmiş bot (#391).
        static BotResult InCasino(string key, int nights = Few, int seed = 4) => new BotPlayer(BotPlayer.Style(key), seed, nights)
        {
            begin = g =>
            {
                g.Add(Stat.Cash, 90000, "Test");
                Assert.IsNull(g.Find<Moving>().Jump(3));
                g.Add(Stat.Trust, 90 - g.Get(Stat.Trust), "Test");
                g.Add(Stat.Reputation, 80 - g.Get(Stat.Reputation), "Test");
            },
        }.Play();

        [Test] public void Careful_players_fill_the_stage_and_host_whales([Values("careful", "balanced")] string key)
        {
            // bot parasını önce bahis salonuna (#1008) ve terasa (#1006) yatırır, 12 gecede sahneye sıra gelmez: burada sınanan sahne ve balina
            BotPlayer.Off.Add("racebook"); BotPlayer.Off.Add("terrace");
            var r = InCasino(key, nights: 20);
            // balinası erken kazanan oyunda sahneye para kalmaz: tek zara bakma (#741). 20 tohumun yarısında 12 gecede hiç gösteri yok (#893)
            for (int seed = 5; r.shows == 0 && seed <= 20; seed++) { Game.Close(); r = InCasino(key, nights: 20, seed: seed); }
            Assert.Greater(r.at[3], 5, Text(r));
            Assert.Greater(r.shows, 0, "sahneye kimse çıkmadı");
            Assert.Greater(r.whales, 0, "balina hiç gelmedi");
            Assert.AreNotEqual(0, r.whaleTake);
        }

        [Test] public void Without_the_casino_there_is_no_show_and_no_whale()
        {
            var r = new BotPlayer(BotPlayer.Style("balanced"), 3, Few).Play();
            Assert.AreEqual((0, 0, 0), (r.shows, r.whales, r.whaleTake));
        }

        /// Craps iki krupiye ister (#971): bot birini tutup bırakınca masa hiç açılmıyordu (#1010).
        [Test] public void The_bot_opens_a_craps_table()
        {
            var r = new BotPlayer(BotPlayer.Style("balanced"), 4, 8, "craps").StartAt(3).Play();
            Assert.IsTrue(r.games.TryGetValue("3/craps", out var craps) && craps.nights > 0, Text(r));
        }

        /// Paketle gelen eşyalar (#1010) ölçüm için kapatılabilir; oyunlar açık kalır.
        [Test] public void The_bot_buys_the_new_items_and_can_leave_them()
        {
            bool Item(string key) => HouseEdge.Of(key[2..]) == null;
            Assert.IsTrue(InCasino("balanced").bought.Keys.Any(Item), "yeni eşya almadı");
            BotPlayer.Off.Add("extras");
            Assert.IsEmpty(InCasino("balanced").bought.Keys.Where(Item));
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

        [Test] public void Reputation_thresholds_45_and_70_are_locked()
        {
            Assert.AreEqual(45, VenueDefs.Of(2).reputation);
            Assert.AreEqual(70, VenueDefs.Of(3).reputation);
        }

        /// 1–60. gece nakit, ısı ve itibar eğrileri ile 45/70 itibar eşiklerini ve geç oyun kasa eğrisini kilitler (#1288).
        [Test] public void Sixty_night_curve_verifies_cash_heat_and_reputation([Values("careful", "balanced")] string key)
        {
            BotResult finished = null;
            for (int seed = 0; seed < 5; seed++)
            {
                var candidate = new BotPlayer(BotPlayer.Style(key), seed, Tuning.Nights).Play();
                if (candidate.Finished && candidate.entered[2] > 1 && candidate.entered[3] > 1) { finished = candidate; break; }
            }
            Assert.IsNotNull(finished, $"{key} 60 geceyi bitirip kumarhaneye geçemedi");
            Assert.AreEqual(Tuning.Nights, finished.curve.Count);

            // 45 ve 70 itibar eşikleri: yeni mekâna geçilen geceden önceki gece sonunda eşiğe ulaşılmış olmalı (sabah küçük artış tamamlayabilir)
            var beforeClub = finished.curve[finished.entered[2] - 2];
            var beforeCasino = finished.curve[finished.entered[3] - 2];
            Assert.GreaterOrEqual(beforeClub.reputation, VenueDefs.Of(2).reputation - 1f, "2. mekân öncesi itibar 44 altı");
            Assert.GreaterOrEqual(beforeCasino.reputation, VenueDefs.Of(3).reputation - 1f, "3. mekân öncesi itibar 69 altı");

            // Erken oyun (1-15) -> geç oyun (46-60) kasa eğrisi büyümeli ve itibar yüksek kalmalı
            double earlyCash = finished.curve.Where(p => p.night <= 15).Average(p => p.cash);
            double lateCash = finished.curve.Where(p => p.night >= 46).Average(p => p.cash);
            Assert.Greater(lateCash, earlyCash, "geç oyun kasa eğrisi erken oyunun üstünde olmalı");
            Assert.Greater(finished.cash, 15000, Text(finished));
            Assert.GreaterOrEqual(finished.reputation, 70f, Text(finished));
            Assert.IsTrue(finished.curve.All(p => p.heat is >= 0 and <= 100));

            foreach (int night in new[] { 1, 15, 30, 45, 60 })
            {
                var p = finished.curve[night - 1];
                TestContext.Out.WriteLine($"{key} G{p.night}: tier={p.tier} cash=${p.cash} rep={p.reputation:0.0} heat={p.heat:0.0} trust={p.trust:0.0}");
            }
        }

        [Test] public void Diary_logs_guest_demand_sources()
        {
            var bot = new BotPlayer(BotPlayer.Style("balanced"), 3, 4) { diary = new System.Text.StringBuilder() };
            bot.Play();
            string text = bot.diary.ToString();
            StringAssert.Contains("hedef ", text);
            StringAssert.Contains("/kap ", text);
            StringAssert.Contains("talep x", text);
        }
    }
}
