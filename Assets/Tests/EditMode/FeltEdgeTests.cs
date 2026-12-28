using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Hissedilen kasa payı her yerde aynı sayı, poker kurallarının karşılığı ve müşterinin sevdiği oyunlar (#641).
    public class FeltEdgeTests
    {
        [TearDown] public void Down() => Game.Close();

        static ItemData Item(string type, int? rule = null) { var d = Catalog.Get(type).NewData(); if (rule is { } r) HouseEdge.SetRule(d, r); return d; }
        static float Felt(string type, int rule) => HouseEdge.Felt(type, HouseEdge.Edge(Item(type, rule)));
        static NightSim Play(int seed, int tier, params GameTable[] tables)
        {
            var sim = new NightSim(new NightPlan { seed = seed, guests = 12, tier = tier, trust = 60, tables = tables.ToList() });
            for (float t = 0; t < 80; t += .5f) sim.Run(.5f);
            sim.Close();
            return sim;
        }

        // ---------- panel ----------
        [TestCase("blackjack", 1, "House keeps 2%, guests feel 7%. Too much for tourists.")]
        [TestCase("hilo", 1, "House keeps 5%, guests feel 7%. Too much for tourists.")]
        [TestCase("blackjack", 0, "House keeps 0.5%. Everyone is fine with this.")]
        [TestCase("poker", 0, "House keeps 3%. Everyone is fine with this.")]
        [TestCase("poker", 1, "House keeps 5%, guests feel 6.6%. Too much for tourists.")]
        public void The_panel_shows_what_guests_feel(string type, int rule, string want) => Assert.AreEqual(want, EdgePanel.Say(Item(type, rule), 3));

        [Test] public void The_number_on_the_panel_agrees_with_who_minds()
        {
            foreach (var game in HouseEdge.Games.Where(x => !x.machine)) for (int r = 0; r < game.rules.Length; r++) for (int tier = 1; tier <= 3; tier++)
            {
                string say = EdgePanel.Say(Item(game.key, r), tier); float felt = Felt(game.key, r), edge = game.rules[r].edge;
                Assert.AreEqual(EdgePanel.Percent(felt) != EdgePanel.Percent(edge), say.Contains("guests feel " + EdgePanel.Percent(felt)), $"{game.key} {r}: {say}");
                if (felt * 100 <= NightNumbers.Of(GuestType.Tourist).tolerance) StringAssert.Contains("Everyone is fine", say);
            }
        }

        [Test] public void The_vip_table_names_whales_only_in_the_casino()
        {
            Assert.AreEqual("House keeps 2%, guests feel 7%. Too much for whales.", EdgePanel.Say(Item("blackjack", 1), 3, true));
            Assert.AreEqual("House keeps 8%, guests feel 12%. Too much for whales.", EdgePanel.Say(Item("poker", 2), 3, true));
            StringAssert.Contains("Everyone is fine", EdgePanel.Say(Item("poker", 0), 3, true));
            for (int tier = 1; tier <= 3; tier++) StringAssert.DoesNotContain("whales", EdgePanel.Say(Item("poker", 2), tier));
            StringAssert.DoesNotContain("whales", EdgePanel.WhoMinds(.2f, 2, true));
            Assert.AreEqual("Too much for everyone", EdgePanel.WhoMinds(.2f, 3, true));
        }

        /// Panelin balina cümlesi ile balinanın gerçek seçimi aynı sınıra bakar.
        [Test] public void The_vip_line_and_the_whale_agree()
        {
            foreach (var game in HouseEdge.Games.Where(x => !x.machine)) for (int r = 0; r < game.rules.Length; r++)
            {
                bool sits = Whales.Likes(new GameTable { type = game.key, vip = true, edge = game.rules[r].edge }); string say = EdgePanel.WhoMinds(Felt(game.key, r), 3, true);
                Assert.AreEqual(sits, say == "Everyone is fine with this", $"{game.key} {r}: {say}");
            }
        }

        [Test] public void The_drawn_panel_has_the_lines()
        {
            var g = Game.Open(Game.FindSystems()); g.NewGame(); Assert.IsNull(g.Find<Moving>().Jump(3));
            var panel = new VisualElement(); g.Find<EdgePanel>().ItemPanel(Item("blackjack", 1), panel); var said = panel.Query<Label>().ToList().Select(l => l.text).ToList();
            CollectionAssert.Contains(said, "House keeps 2%, guests feel 7%. Too much for tourists.");
            CollectionAssert.Contains(said, "Guests who like this: tourists and night shift");
        }

        // ---------- balina ve ertesi gün ----------
        [Test] public void A_whale_does_not_sit_at_a_six_to_five_blackjack()
        {
            GameTable Bj(int rule) => new() { id = 1, type = "blackjack", seats = 6, vip = true, edge = HouseEdge.Edge(Item("blackjack", rule)) };
            Assert.IsTrue(Whales.Likes(Bj(0))); Assert.IsFalse(Whales.Likes(Bj(1))); Assert.IsFalse(Whales.Likes(new GameTable { type = "hilo", vip = true, edge = .05f }));
            foreach (int rule in new[] { 0, 1 })
            {
                var table = Bj(rule); var sim = new NightSim(new NightPlan { seed = 4, guests = 0, tier = 3, tables = new List<GameTable> { table } }); sim.Run(1);
                var whale = sim.Bring(GuestType.Whale, 1, true)[0]; for (int i = 0; i < 40; i++) sim.Run(.5f);
                Assert.AreEqual(rule == 0, whale.hands > 0, "kural " + rule); sim.Close();
            }
        }

        [Test] public void Six_to_five_makes_fewer_tourists_come_the_next_day()
        {
            float Tourists(int rule)
            {
                var g = Make.Day(new Guests(), new NightShift()); g.Core.seed = 3; var d = Item("blackjack", rule); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); g.SkipNight(); return g.Find<Guests>().Data.tourists;
            }
            Assert.AreEqual(1, Tourists(0), 1e-4f); Assert.AreEqual(1 - .5f * 5 / 40, Tourists(1), 1e-3f, "hissedilen %7, turistin sınırı %6");
        }

        // ---------- poker ----------
        /// Her kuralın öbürlerinde olmayan bir karşılığı var: pay büyüdükçe kazanç artar, oturan azalır.
        [Test] public void No_poker_rule_is_a_weaker_copy()
        {
            var info = HouseEdge.Of("poker"); int Fine(int r) => new[] { GuestType.Local, GuestType.Tourist, GuestType.Whale }.Count(k => !NightNumbers.Of(k).Minds(Felt("poker", r)));
            Assert.AreEqual(3, Fine(0)); Assert.AreEqual(1, Fine(1)); Assert.AreEqual(0, Fine(2));
            for (int r = 1; r < info.rules.Length; r++) { Assert.Greater(info.rules[r].edge, info.rules[r - 1].edge); Assert.Greater(Felt("poker", r), Felt("poker", r - 1) + .02f); }
        }

        [Test] public void Low_rake_wins_guests_from_other_tables()
        {
            (int tourists, float mood) Night(int rule)
            {
                int n = 0; float mood = 0; int all = 0;
                for (int seed = 0; seed < 200; seed++)
                {
                    var poker = new GameTable { id = 1, type = "poker", edge = HouseEdge.Edge(Item("poker", rule)), seats = 12 }; var other = new GameTable { id = 2, type = "videopoker", edge = .0271f, seats = 12 };
                    var sim = new NightSim(new NightPlan { seed = seed, guests = 12, tier = 3, trust = 60, tables = new List<GameTable> { poker, other } }); sim.Seated += g => { if (g.kind == GuestType.Tourist && g.table == poker) n++; };
                    for (float t = 0; t < 80; t += .5f) sim.Run(.5f); sim.Close(); foreach (var g in sim.Guests) { mood += g.mood; all++; }
                }
                return (n, mood / all);
            }
            var low = Night(0); var usual = Night(1); var high = Night(2); Debug.Log($"POKER turist {low.tourists} / {usual.tourists} / {high.tourists}, keyif {low.mood:0.0} / {usual.mood:0.0} / {high.mood:0.0}");
            Assert.Greater(low.tourists, usual.tourists * 1.15f); Assert.Greater(usual.tourists, high.tourists * 1.3f); Assert.Greater(low.mood, usual.mood); Assert.Greater(usual.mood, high.mood);
        }

        // ---------- sevilen oyunlar ----------
        [Test] public void Every_guest_type_likes_two_real_games()
        {
            foreach (var t in NightNumbers.Types) { Assert.AreEqual(2, t.likes.Distinct().Count(), t.name); foreach (var k in t.likes) Assert.IsNotNull(HouseEdge.Of(k), $"{t.name}: {k}"); }
            Assert.IsNull(EdgePanel.WhoLikes("rocket", 3)); Assert.AreEqual("Guests who like this: gamblers", EdgePanel.WhoLikes("barbut", 1));
            Assert.AreEqual("Guests who like this: whales", EdgePanel.WhoLikes("blackjack", 3, true)); Assert.AreEqual("Guests who like this: VIPs", EdgePanel.WhoLikes("poker", 2, true));
            foreach (var game in HouseEdge.Games) for (int tier = 1; tier <= 3; tier++) if (EdgePanel.WhoLikes(game.key, tier) is { } who) { StringAssert.DoesNotContain("cheat", who.ToLowerInvariant()); StringAssert.DoesNotContain("cop", who.ToLowerInvariant()); }
        }

        /// Payı aynı iki masa: seven tip birine 1,5 kat gider, sevmeyen ikisine eşit.
        [Test] public void Guests_choose_the_game_they_like_more_often()
        {
            int liked = 0, other = 0, a = 0, b = 0;
            for (int seed = 0; seed < 400; seed++)
            {
                var hilo = new GameTable { id = 1, type = "hilo", edge = 0, seats = 12 }; var fortune = new GameTable { id = 2, type = "fortune", edge = 0, seats = 12 };
                var sim = new NightSim(new NightPlan { seed = seed, guests = 12, tier = 1, tables = new List<GameTable> { hilo, fortune } });
                sim.Seated += g => { if (g.kind == GuestType.Local) { if (g.table == hilo) liked++; else other++; } else if (g.table == hilo) a++; else b++; };
                for (float t = 0; t < 80; t += .5f) sim.Run(.5f); sim.Close();
            }
            Assert.AreEqual(NightNumbers.LikedWeight, (float)liked / other, .2f); Assert.AreEqual(1, (float)a / b, .12f);
        }

        [Test] public void Guests_enjoy_the_game_they_like()
        {
            float Mood(string type) { float sum = 0; int n = 0; for (int seed = 0; seed < 60; seed++) foreach (var g in Play(seed, 1, new GameTable { id = 1, type = type, edge = .02f, seats = 12 }).Guests) if (g.kind == GuestType.Gambler && g.hands >= 8) { sum += g.mood; n++; } return sum / n; }
            Assert.AreEqual(NightNumbers.LikedMood, Mood("barbut") - Mood("fortune"), 1);
        }

        /// EKSIKLER madde 4: farklı masalar aynı masadan iki taneden daha mutlu bir salon yapar.
        [Test] public void Different_tables_make_a_happier_hall_than_copies()
        {
            float Mood(string one, string two) { float sum = 0; for (int seed = 0; seed < 200; seed++) sum += Play(seed, 1, new GameTable { id = 1, type = one, edge = .02f, seats = 6 }, new GameTable { id = 2, type = two, edge = .02f, seats = 6 }).Mood; return sum / 200; }
            float mixed = Mood("hilo", "barbut"); Assert.Greater(mixed, Mood("hilo", "hilo")); Assert.Greater(mixed, Mood("barbut", "barbut") - .5f);
        }
    }
}
