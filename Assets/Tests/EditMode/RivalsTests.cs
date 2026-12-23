using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Rakipler, ortak müşteri pazarı ve haftalık sıralama (#327).
    public class RivalsTests
    {
        Game g; Rivals rivals; Probe probe; float appeal; int earn;

        [TearDown] public void Down() => Game.Close();

        /// Cazibemiz appeal, gecelik kazancımız earn kadar olan oyun.
        void Open(int tier = 1, int seed = 7, params GameSystem[] more)
        {
            appeal = 0; earn = 0;
            rivals = new Rivals();
            probe = new Probe();
            probe.mods = m => m.Add(Mod.Appeal, appeal, "test");
            probe.onEnd = _ => g.Add(Stat.Cash, earn, "Drinks");
            g = Make.Map(more.Concat(new GameSystem[] { probe, rivals }).ToArray());
            g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0);
        }
        void Night() { g.SkipNight(); g.NextDay(); }
        void Nights(int n) { for (int i = 0; i < n; i++) Night(); }
        RivalState Of(District d) => rivals.Of(d);
        static District[] All => new[] { District.Harbor, District.Market, District.Coast };

        /// Bir gece sonunda üç rakibin müşterisi.
        int[] AfterOneNight(float ourAppeal, float reputation, int tier = 1)
        {
            Open(tier);
            appeal = ourAppeal;
            g.Set(Stat.Reputation, reputation, "test");
            Night();
            var guests = All.Select(d => Of(d).guests).ToArray();
            Game.Close();
            return guests;
        }

        [Test] public void More_guests_for_us_means_fewer_for_the_rivals()
        {
            int[] few = AfterOneNight(0, 10), many = AfterOneNight(18, 90);
            Assert.Less(many.Sum(), few.Sum());
            for (int i = 0; i < 3; i++) Assert.LessOrEqual(many[i], few[i]);
        }

        [Test] public void The_rival_next_door_loses_the_most()
        {
            foreach (int tier in new[] { 1, 2, 3 })
            {
                int[] few = AfterOneNight(0, 10, tier), many = AfterOneNight(18, 90, tier);
                var lost = Enumerable.Range(0, 3).Select(i => 1 - many[i] / (float)few[i]).ToList();
                Assert.AreEqual(lost.Max(), lost[tier - 1], $"mekân {tier}");
            }
        }

        [Test] public void Nothing_changes_for_us_on_the_first_night()
        {
            foreach (int tier in new[] { 1, 2, 3 })
            {
                Open(tier);
                Assert.AreEqual(1, g.Value(Mod.Demand), $"mekân {tier}");
                Assert.IsEmpty(g.Explain(Mod.Demand));
                foreach (var d in All) // oyunun tohumu her seferinde başka: güç başlangıç sayısının tam kendisi olmalı
                {
                    Assert.AreEqual(RivalNumbers.Reputation[(int)d], Of(d).reputation);
                    Assert.AreEqual(RivalNumbers.Appeal[(int)d], Of(d).appeal);
                }
                Game.Close();
            }
        }

        [Test] public void A_strong_neighbour_takes_our_guests()
        {
            Open();
            var next = Of(District.Harbor);
            next.reputation = 90; next.appeal = 18;
            Night();
            Assert.AreEqual(RivalNumbers.DemandLeast, g.Value(Mod.Demand), .001f);
            Assert.AreEqual("Rivals", g.Explain(Mod.Demand).Single().why);
            next.reputation = 10; next.appeal = 4;
            Night();
            Assert.AreEqual(RivalNumbers.DemandMost, g.Value(Mod.Demand), .001f);
            // öteki mahallenin rakibi bizi ilgilendirmez
            next.reputation = RivalNumbers.Reputation[0]; next.appeal = RivalNumbers.Appeal[0];
            Of(District.Coast).reputation = 95; Of(District.Coast).appeal = 18;
            Night();
            Assert.AreEqual(1, g.Value(Mod.Demand), .1f);
        }

        /// Bir gece sonra Liman Kahvesi'nin cazibesi.
        float HarborAppealWhenWeEarn(int perNight)
        {
            Open();
            earn = perNight;
            Night();
            float result = Of(District.Harbor).appeal;
            Game.Close();
            return result;
        }

        [Test] public void A_rival_far_ahead_invests_less_and_one_far_behind_more()
        {
            float behind = HarborAppealWhenWeEarn(0), even = HarborAppealWhenWeEarn(150), ahead = HarborAppealWhenWeEarn(100000);
            Assert.Less(behind, even, "rakip çok önde: az yatırır");
            Assert.Greater(ahead, even, "rakip çok geride: çok yatırır");
        }

        [Test] public void In_sixty_nights_nobody_disappears_or_runs_away()
        {
            foreach (bool strong in new[] { false, true })
                for (int seed = 0; seed < 20; seed++)
                {
                    Open(strong ? 1 + seed % 3 : 1, seed);
                    var start = All.Select(d => Of(d).Week).ToArray();
                    if (strong) { appeal = 30; earn = 200000; g.Set(Stat.Reputation, 100, "test"); }
                    for (int night = 0; night < 60; night++)
                    {
                        if (night < 59) Night(); else g.SkipNight();
                        foreach (var d in All)
                        {
                            var r = Of(d);
                            string who = $"{d} gece {night + 1} tohum {seed} güçlü {strong}";
                            Assert.GreaterOrEqual(r.guests, 1, who);
                            Assert.That(r.reputation, Is.InRange(10f, 95f), who);
                            Assert.That(r.appeal, Is.InRange(RivalNumbers.Appeal[(int)d] * RivalNumbers.AppealLeast, RivalNumbers.AppealMost), who);
                            Assert.That(r.Week, Is.InRange(start[(int)d] / 10, start[(int)d] * 2), who);
                        }
                    }
                    Game.Close();
                }
        }

        [Test] public void The_ranking_comes_every_seventh_night()
        {
            Open();
            Nights(6);
            Assert.IsEmpty(rivals.Ranking);
            Night();
            Assert.AreEqual(4, rivals.Ranking.Count);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, rivals.Ranking.Select(r => r.rank));
            Assert.AreEqual(Rivals.Us, rivals.Ranking[3].key, "başta sonuncuyuz");
            Assert.AreEqual("Back room", rivals.NameOf(rivals.Ranking[3].key));
            Assert.IsTrue(rivals.Ranking.All(r => r.was == 0));
            var first = rivals.Ranking;
            earn = 1000000;
            Nights(6);
            Assert.AreSame(first, rivals.Ranking, "yediden önce yenilenmez");
            Night();
            Assert.AreEqual(Rivals.Us, rivals.Ranking[0].key);
            Assert.AreEqual(4, rivals.Ranking[0].was);
            Assert.AreEqual(rivals.OurWeek, rivals.Ranking[0].week);
        }

        [Test] public void A_new_ranking_is_news_and_says_when_the_next_one_comes()
        {
            Open();
            Assert.AreEqual(7, rivals.NextRanking);
            Assert.IsFalse(rivals.Data.news);
            Nights(7);
            Assert.IsTrue(rivals.Data.news);
            Assert.AreEqual(14, rivals.NextRanking);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var again = new Rivals();
            Game.Open(new Probe(), again).Load(file);
            Assert.IsTrue(again.Data.news, "görülmeden çıkıldı: yeniden açılacak");
            Assert.AreEqual(4, again.Ranking.Count);
        }

        [Test] public void First_place_reaches_the_goal()
        {
            var goals = new Goals();
            Open(3, 7, goals);
            Nights(7);
            Assert.IsFalse(goals.IsDone(Goals.NumberOne));
            earn = 1000000;
            Nights(7);
            Assert.IsTrue(goals.IsDone(Goals.NumberOne));
        }

        [Test] public void The_map_shows_live_numbers()
        {
            var map = new CityMap();
            Open(1, 7, map);
            Of(District.Harbor).reputation = 61;
            var info = map.Rivals.Single(r => r.district == District.Harbor);
            Assert.AreEqual("Liman Kahvesi", info.name);
            Assert.AreEqual(61, info.reputation);
            Assert.AreEqual(Of(District.Harbor).guests, info.guests);
            Assert.AreEqual(Of(District.Harbor).Week, info.week);
            CollectionAssert.AllItemsAreUnique(map.Rivals.Select(r => r.week));
            Assert.Greater(info.week, 0);
        }

        static string Json(Rivals r) => JsonUtility.ToJson(r.Data);

        [Test] public void Rivals_survive_saving()
        {
            Open();
            earn = 40;
            Nights(9);
            string before = Json(rivals);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var again = new Rivals();
            Game.Open(new Probe(), again).Load(file);
            Assert.AreEqual(before, Json(again));
        }

        [Test] public void Old_saves_get_rivals()
        {
            var old = Make.Day(new Probe());
            old.SkipNight(); old.NextDay();
            var file = old.ToSave();
            var again = new Rivals();
            var loaded = Game.Open(new Probe(), again);
            loaded.Load(file);
            foreach (var d in All) { Assert.AreEqual(7, again.Of(d).days.Count); Assert.Greater(again.Of(d).Week, 0); }
            Assert.AreEqual(0, again.OurWeek);
            Assert.AreEqual(1, loaded.Value(Mod.Demand));
            Assert.AreEqual(Phase.Day, loaded.Phase);
        }
    }
}
