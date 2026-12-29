using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine.UIElements;
using Place = Casino.Tycoon.CityDrawing.Place;

namespace Casino.Tests
{
    public class CityMoodTests
    {
        CityMap map; Rivals rivals;
        static VenueDef One => VenueDefs.Of(1);

        [TearDown] public void Down() => Game.Close();

        Game New() => Make.Map(map = new CityMap(), rivals = new Rivals());

        /// İyi geçen gece: ilk mekân, iyi gece sınırının üstünde kâr, en çok kazandıran oyun rulet.
        Game GoodNight()
        {
            var g = New();
            Assert.IsTrue(map.Buy(One));
            Assert.IsTrue(g.OpenNight());
            g.Add(Stat.Cash, Necmi.GoodNight(1) + 250, "Roulette");
            Assert.IsTrue(g.SkipNight());
            return g;
        }

        static void CheckLine(string line)
        {
            Assert.IsNotNull(line);
            Assert.IsFalse(Regex.IsMatch(line, @"\d"), line);
            Assert.IsFalse(LangCheck.IsTurkish(line), line);
            if (string.IsNullOrEmpty(line)) return;
            Assert.AreEqual('.', line[line.Length - 1], line);
            Assert.AreEqual(-1, line.IndexOf('.', 0, line.Length - 1), line);
        }

        [Test] public void Good_night_brightens_our_building_and_weak_rival_dims()
        {
            float good = CityDrawing.LightOf(Place.BackRoom, 50f, 1f);
            float bad = CityDrawing.LightOf(Place.BackRoom, 50f, -1f);
            float weak = CityDrawing.LightOf(Place.HarborRival, 10f, -1f);
            float neutral = CityDrawing.LightOf(Place.BackRoom, 50f);
            Assert.Greater(good, .3f);
            Assert.Less(bad, -.3f);
            Assert.Less(weak, -.6f);
            Assert.AreEqual(0f, neutral, .0001f);

            foreach (Place at in System.Enum.GetValues(typeof(Place)))
            {
                var bright = CityDrawing.MoodColor(at, .6f);
                Assert.Greater(bright.a, 0f, at.ToString());
                if (at == Place.Nightclub) Assert.Greater(bright.b, 0f, at.ToString());
                else Assert.Greater(bright.r, bright.b, at.ToString());

                var dim = CityDrawing.MoodColor(at, weak);
                Assert.Greater(dim.a, 0f, at.ToString());
                Assert.Less(dim.r, .2f, at.ToString());
                Assert.Less(dim.g, .2f, at.ToString());
                Assert.Less(dim.b, .2f, at.ToString());
                Assert.AreEqual(0f, CityDrawing.MoodColor(at, 0f).a, at.ToString());
            }
        }

        [Test] public void Mood_line_mentions_top_game_on_a_good_night()
        {
            GoodNight();
            Assert.AreEqual("Harbor talks about your roulette.", map.MoodLine());
        }

        [Test] public void Mood_line_has_no_numbers_and_is_English()
        {
            var g = New();
            Assert.IsTrue(map.Buy(One));
            for (int mode = 0; mode <= 3; mode++)
            {
                map.SetMoodPreview(mode);
                CheckLine(map.MoodLine());
            }

            map.SetMoodPreview(0);
            Assert.IsTrue(g.OpenNight());
            Assert.IsTrue(g.SkipNight());
            CheckLine(map.MoodLine());
        }

        [Test] public void Map_page_shows_bottom_mood_line_without_extra_buttons_or_panels()
        {
            var g = GoodNight();
            g.NextDay();
            g.OpenMap();
            var page = new VisualElement();
            Assert.IsTrue(map.DrawPage(Phase.Map, page));

            var labels = page.Query<Label>().ToList().Select(l => l.text).ToList();
            CollectionAssert.Contains(labels, "Harbor talks about your roulette.");

            // Yeni satır kartın dışında durur; panel ve düğme sayısı artmaz.
            var panels = page.Query(className: "panel").ToList();
            Assert.AreEqual(3, panels.Count);
            Assert.IsTrue(panels.Exists(e => e.ClassListContains("map-head")));
            Assert.IsTrue(panels.Exists(e => e.ClassListContains("map-stats")));
            Assert.IsTrue(panels.Exists(e => e.ClassListContains("map-card")));

            var buttons = page.Query(className: "btn").ToList();
            Assert.AreEqual(1, buttons.Count);
            Assert.IsTrue(buttons.Exists(e => e.ClassListContains("map-back")));
        }

        [Test] public void Dev_preview_switches_mood_and_resets_on_new_game()
        {
            var g = New();
            g.NewGame(42);
            Assert.IsTrue(map.Buy(One));
            var real = map.Moods();

            map.SetMoodPreview(1);
            var good = map.Moods();
            Assert.AreEqual(1f, good[Place.BackRoom], .0001f);
            Assert.AreEqual(real[Place.HarborRival], good[Place.HarborRival], .0001f);

            map.SetMoodPreview(2);
            Assert.AreEqual(-1f, map.Moods()[Place.BackRoom], .0001f);

            map.SetMoodPreview(3);
            var weak = map.Moods();
            Assert.AreEqual(-1f, weak[Place.HarborRival], .0001f);
            Assert.AreEqual(real[Place.BackRoom], weak[Place.BackRoom], .0001f);

            map.SetMoodPreview(0);
            var off = map.Moods();
            Assert.AreEqual(real[Place.BackRoom], off[Place.BackRoom], .0001f);
            Assert.AreEqual(real[Place.HarborRival], off[Place.HarborRival], .0001f);

            // Önizleme yeni oyunda sıfırlanır; ışıklar yeniden gerçek değerlere döner.
            map.SetMoodPreview(1);
            Assert.AreEqual(1f, map.Moods()[Place.BackRoom], .0001f);
            g.NewGame(42);
            var fresh = map.Moods();
            Assert.AreEqual(0f, fresh[Place.BackRoom], .0001f);
            Assert.AreEqual(real[Place.HarborRival], fresh[Place.HarborRival], .0001f);
        }

        [Test] public void Weakened_rival_dims_on_map_and_in_line()
        {
            var g = New();
            Assert.IsTrue(map.Buy(One));
            rivals.Hit(District.Harbor, -30);
            Assert.IsTrue(g.SkipNight()); // gece sakin geçsin: kâr 0

            // Rakibin gecelik ticareti son günü yukarı taşımasın: son gün düşük kalsın.
            var harbor = rivals.Of(District.Harbor);
            harbor.days.Clear();
            for (int i = 0; i < 6; i++) harbor.days.Add(1000);
            harbor.days.Add(1);

            Assert.Less(map.Moods()[Place.HarborRival], -.25f);
            Assert.AreEqual("Liman Kahvesi looks dim tonight.", map.MoodLine());
        }
    }
}
