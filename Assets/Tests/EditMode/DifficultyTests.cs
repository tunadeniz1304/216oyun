using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Yeni oyunun üç zorluğu ve demonun sınırı (#671).
    public class DifficultyTests
    {
        class DoneGoals : GameSystem, IVenueGoals { public bool IsDone(string goal) => true; }

        [TearDown] public void Down() { Game.Close(); Demo.On = false; Sim.Hold = false; Saves.Dir = null; }

        static Game Open(Level level, params GameSystem[] systems)
        {
            var g = Game.Open(systems.Append(new Difficulty()));
            g.NewGame(7, level);
            return g;
        }
        static Game Whole(Level level)
        {
            var g = Game.Open(Game.FindSystems()); g.NewGame(7, level);
            Assert.IsTrue(g.Find<CityMap>().Buy(VenueDefs.Of(1)));
            return g;
        }
        static string[] Texts(VisualElement e) => e.Query<Label>().ToList().Select(l => l.text).ToArray();
        static CityMap OnMap(out Game g)
        {
            var map = new CityMap(); g = Open(Level.Harbor, map, new DoneGoals());
            Assert.IsTrue(map.Buy(VenueDefs.Of(1))); g.OpenMap();
            g.Set(Stat.Cash, 9000, "test"); g.Set(Stat.Reputation, 60, "test");
            return map;
        }

        // ---------- zorluk ----------
        [Test] public void Only_heat_and_rent_change()
        {
            float[] Start(Level l) { var g = Open(l); return (float[])g.Core.stats.Clone(); }
            CollectionAssert.AreEqual(Start(Level.Harbor), Start(Level.QuietStreet));
            CollectionAssert.AreEqual(Start(Level.Harbor), Start(Level.HotSummer));
        }

        [TestCase(Level.QuietStreet, .7f, 1)]
        [TestCase(Level.Harbor, 1, 1)]
        [TestCase(Level.HotSummer, 1.4f, 1.25f)]
        public void Each_level_has_its_own_multipliers(Level level, float heat, float rent)
        {
            var g = Open(level);
            Assert.AreEqual(heat, g.Value(Mod.HeatGain), 1e-4f);
            Assert.AreEqual(rent, g.Value(Building.RentTimes), 1e-4f);
        }

        /// Seçim ekranındaki sözler çarpanlarla aynı şeyi söyler.
        [Test] public void The_words_match_the_numbers()
        {
            string Percent(float times) => $"{(times > 1 ? "+" : "-")}{Mathf.RoundToInt(Mathf.Abs(times - 1) * 100)}%";
            foreach (var d in Difficulty.All)
            {
                if (d.heat != 1) StringAssert.Contains("heat " + Percent(d.heat), d.effect);
                if (d.rent != 1) StringAssert.Contains("Rent " + Percent(d.rent), d.effect);
                else StringAssert.DoesNotContain("Rent", d.effect);
            }
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(Level)), Difficulty.All.Select(d => d.level));
        }

        [Test] public void Rent_is_the_same_on_the_map_the_move_window_and_the_report()
        {
            var g = Whole(Level.HotSummer);
            int first = Mathf.RoundToInt(CostNumbers.Rent[0] * 1.25f);
            Assert.AreEqual(first, g.Find<Costs>().RentDue);
            Assert.AreEqual(first, CityMap.BaseRent(VenueDefs.Of(1)));
            Assert.AreEqual(CostNumbers.Rent[1] * 5 / 4, MoveView.FirstRent(VenueDefs.Of(2), new Worker[0]));
            g.SkipNight();
            Assert.AreEqual(-first, g.Report.lines.Where(l => l.why == Costs.Rent).Sum(l => l.amount));
        }

        [Test] public void The_old_venue_pays_the_same_rent_rise()
        {
            int Rent(Level level) { var g = Whole(level); return g.Find<OldVenues>().CostOf(VenueDefs.Of(2).Make(), null); }
            Assert.AreEqual(Mathf.RoundToInt(Rent(Level.Harbor) * 1.25f), Rent(Level.HotSummer));
        }

        [Test] public void A_bought_building_is_free_on_every_level()
        {
            var g = Whole(Level.HotSummer);
            g.Find<Building>().BuyBuilding();
            Assert.AreEqual(0, g.Find<Costs>().RentDue);
        }

        [Test] public void The_level_is_saved_and_an_old_save_is_harbor()
        {
            var json = JsonUtility.ToJson(Open(Level.HotSummer).ToSave());
            StringAssert.Contains("\"difficulty\":2", json);
            var g = Game.Open(new Difficulty()); g.Load(JsonUtility.FromJson<SaveFile>(json));
            Assert.AreEqual(1.4f, g.Value(Mod.HeatGain), 1e-4f);

            var old = json.Replace("\"difficulty\":2,", "");
            StringAssert.DoesNotContain("difficulty", old);
            g = Game.Open(new Difficulty()); g.Load(JsonUtility.FromJson<SaveFile>(old));
            Assert.AreEqual(Level.Harbor, g.Core.difficulty);
            Assert.AreEqual(1, g.Value(Mod.HeatGain));
        }

        [Test] public void An_unknown_level_is_harbor() => Assert.AreEqual(Level.Harbor, Difficulty.Of((Level)9).level);

        // ---------- seçim ekranı ----------
        /// Ana menünün logosu okunmuyordu: iki sınıf adı tek ad sanılıyordu.
        [Test] public void A_text_can_have_two_classes()
        {
            var l = Hud.Text("HOUSE EDGE", "he-logo sv-logo");
            Assert.IsTrue(l.ClassListContains("he-logo")); Assert.IsTrue(l.ClassListContains("sv-logo"));
        }

        [Test] public void The_choice_shows_three_levels_and_cancel_starts_nothing()
        {
            var host = new VisualElement(); Level? picked = null;
            SaveUI.ShowDifficulty(host, l => picked = l);
            try
            {
                foreach (var d in Difficulty.All) CollectionAssert.IsSubsetOf(new[] { d.name, d.about, d.effect }, Texts(host));
                Assert.IsTrue(SaveUI.ModalOpen);
            }
            finally { SaveUI.CloseOverlay(); }
            Assert.IsNull(picked);
            Assert.AreEqual(0, host.childCount);
        }

        // ---------- demo ----------
        [Test] public void The_full_game_sells_the_nightclub()
        {
            var map = OnMap(out var g);
            Assert.IsTrue(map.CanBuy(VenueDefs.Of(2)).Ok); Assert.IsFalse(map.CanBuy(VenueDefs.Of(2)).DemoEnds);
            Assert.IsTrue(map.Buy(VenueDefs.Of(2))); Assert.AreEqual(2, g.Venue.tier);
        }

        [Test] public void The_demo_ends_at_the_nightclub_door()
        {
            var map = OnMap(out var g); Demo.On = true;
            int cash = g.Cash;
            Assert.IsFalse(map.Buy(VenueDefs.Of(2)));
            Assert.AreEqual((1, cash), (g.Venue.tier, g.Cash));
            Assert.IsTrue(map.CanBuy(VenueDefs.Of(2)).DemoEnds);

            var page = new VisualElement(); Assert.IsTrue(map.DrawPage(Phase.Map, page));
            CollectionAssert.IsSubsetOf(new[] { Demo.EndTitle, Demo.EndText }, Texts(page));
            Assert.IsFalse(Texts(page).Any(t => t.StartsWith("Buy for")));
        }

        [Test] public void The_demo_does_not_end_before_the_goals()
        {
            var map = OnMap(out var g); Demo.On = true; g.Set(Stat.Reputation, 20, "test");
            var check = map.CanBuy(VenueDefs.Of(2));
            Assert.IsFalse(check.DemoEnds); Assert.IsFalse(check.Ok); Assert.IsFalse(check[Need.Reputation].done);
            var page = new VisualElement(); map.DrawPage(Phase.Map, page);
            CollectionAssert.DoesNotContain(Texts(page), Demo.EndTitle);
        }

        [Test] public void The_demo_sells_the_back_room_and_its_save_goes_on_in_the_full_game()
        {
            Demo.On = true;
            var map = OnMap(out var g);
            var json = JsonUtility.ToJson(g.ToSave());
            Demo.On = false;
            g = Game.Open(map = new CityMap(), new DoneGoals()); g.Load(JsonUtility.FromJson<SaveFile>(json));
            Assert.AreEqual(1, g.Venue.tier);
            g.OpenMap(); Assert.IsTrue(map.Buy(VenueDefs.Of(2)));
        }
    }
}
