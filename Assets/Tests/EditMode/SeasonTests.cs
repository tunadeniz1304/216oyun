using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Hava ve mevsimler (#918): gündüzden belli olan hava, kışın kar, karlı zemin ve kışlık giyim. Hiçbiri hesaba karışmaz.
    public class SeasonTests
    {
        readonly List<GameObject> made = new();
        bool lessRain;

        [SetUp] public void Up() { lessRain = Settings.LessRain; Settings.LessRain = false; Rain.Force = null; }
        [TearDown] public void Down()
        {
            Settings.LessRain = lessRain; Rain.Force = null;
            foreach (var g in made) if (g) Object.DestroyImmediate(g);
            made.Clear();
            Game.Close();
        }

        Rain Falling(int tier)
        {
            var r = VenueDefs.Of(tier).hall().room;
            var site = new Site(r);
            SurroundingShapes.Build(VenueDefs.Of(tier).district, site);
            var root = new GameObject("SeasonTest"); made.Add(root);
            return Rain.Of(root, site);
        }

        [Test] public void Seasons_follow_the_night_number_and_the_first_three_nights_stay_dry()
        {
            Assert.AreEqual(Season.Autumn, Rain.SeasonOf(1));
            Assert.AreEqual(Season.Autumn, Rain.SeasonOf(Tuning.SeasonNights));
            Assert.AreEqual(Season.Winter, Rain.SeasonOf(Tuning.SeasonNights + 1));
            Assert.AreEqual(Season.Spring, Rain.SeasonOf(Tuning.SeasonNights * 2 + 1));
            Assert.AreEqual(Season.Summer, Rain.SeasonOf(Tuning.SeasonNights * 3 + 1));
            Assert.AreEqual(Season.Autumn, Rain.SeasonOf(Tuning.SeasonNights * 4 + 1), "yıl başa döner");
            for (int n = 1; n <= 3; n++) Assert.AreEqual(Sky.Clear, Rain.SkyOf(n, true), "gece " + n);
        }

        [Test] public void It_snows_on_some_winter_nights_and_only_in_winter()
        {
            var g = Make.Day();
            var skies = new Dictionary<Season, List<Sky>>();
            for (int n = 1; n <= Tuning.Nights; n++)
            {
                g.Core.night = n;
                if (!skies.TryGetValue(Rain.SeasonOf(n), out var l)) skies[Rain.SeasonOf(n)] = l = new();
                l.Add(Rain.Tonight);
            }
            Assert.That(skies[Season.Winter].Count(s => s == Sky.Snow), Is.InRange(2, Tuning.SeasonNights / 2), "kar bazı gecelerde yağar");
            Assert.IsFalse(skies[Season.Winter].Contains(Sky.Rain), "kışın yağmur kara döner");
            foreach (var s in new[] { Season.Autumn, Season.Spring, Season.Summer }) { Assert.IsFalse(skies[s].Contains(Sky.Snow), s.ToString()); Assert.IsTrue(skies[s].Contains(Sky.Rain), s.ToString()); }

            g.Core.difficulty = Level.HotSummer;
            for (int n = 1; n <= Tuning.Nights; n++) { g.Core.night = n; Assert.AreNotEqual(Sky.Snow, Rain.Tonight, "Hot summer'da kar yağdı, gece " + n); Assert.IsFalse(Rain.Winter); }
        }

        [Test] public void The_day_already_shows_the_weather_of_the_night()
        {
            var g = Make.Day();
            Rain.Force = Sky.Rain;
            Assert.AreEqual(Phase.Day, g.Phase); Assert.IsTrue(Rain.Active);
            var rain = Falling(1);
            rain.Step(3);
            Assert.AreEqual(1, rain.Wet, .001f, "sokak gündüz de ıslak");
            Assert.That(rain.Amount, Is.EqualTo(Rain.ByDay).Within(.001f), "gündüz ince yağar");
            Assert.IsTrue(On(rain, "Puddles")); Assert.IsFalse(On(rain, "WetRoad"), "gündüz lamba yansıması olmaz");

            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            rain.Step(3);
            Assert.AreEqual(1, rain.Amount, .001f); Assert.IsTrue(On(rain, "WetRoad"));

            Rain.Force = Sky.Clear;
            rain.Step(3); rain.Step(.1f);
            Assert.AreEqual(0, rain.Amount); Assert.AreEqual(0, rain.Wet); Assert.IsFalse(On(rain, "Puddles")); Assert.IsFalse(On(rain, "RoadCover"));
        }
        static bool On(Rain rain, string part) => rain.transform.Find(part).gameObject.activeSelf;

        [Test] public void Snow_starts_after_the_rain_stops_and_less_weather_thins_it()
        {
            Make.Day(); Rain.Force = Sky.Rain;
            var rain = Falling(1);
            rain.Step(3);
            Rain.Force = Sky.Snow;
            rain.Step(.1f); Assert.AreEqual(Sky.Rain, rain.Shown, "yağmur dinmeden kar başladı");
            for (int i = 0; i < 40; i++) rain.Step(.1f);
            Assert.AreEqual(Sky.Snow, rain.Shown); Assert.AreEqual(1, rain.White, .001f); Assert.AreEqual(0, rain.Wet);
            Assert.AreEqual((uint)Rain.MaxFlakes * 6, rain.StreakMesh.GetIndexCount(0));
            Assert.Greater(rain.AudioVolume, 0); Assert.Less(rain.AudioVolume, .06f);

            Settings.LessRain = true; rain.Step(.1f);
            Assert.AreEqual((uint)Rain.LessFlakes * 6, rain.StreakMesh.GetIndexCount(0));
            Assert.AreEqual(0, rain.AudioVolume);
            Assert.AreEqual(1, rain.White, .001f, "örtü kalır, yalnız uçuşan taneler azalır");
        }

        [Test] public void No_flake_enters_the_hall_even_at_three_times_the_speed()
        {
            Make.Day(); Rain.Force = Sky.Snow;
            for (int tier = 1; tier <= 3; tier++)
            {
                var r = VenueDefs.Of(tier).hall().room;
                var rain = Falling(tier);
                foreach (float dt in new[] { .016f, .05f, .3f })
                    for (int step = 0; step < 20; step++)
                    {
                        rain.Step(dt);
                        foreach (var p in rain.StreakMesh.vertices)
                            Assert.IsFalse(Mathf.Abs(p.x) < r.w / 2 && Mathf.Abs(p.z) < r.d / 2, $"{tier}. mekân: tane salonda {p}");
                    }
            }
        }

        [Test] public void Snow_lies_only_on_faces_that_look_up()
        {
            var k = new MeshKit();
            k.Box(Vector3.zero, Vector3.one, Pal.Red);
            var cap = SnowCover.Lay(new SnowCover.Shape(k.ToMesh("box", out _))).ToMesh();
            Assert.Greater(cap.vertexCount, 0);
            foreach (var p in cap.vertices) Assert.Greater(p.y, .4f, "yan yüze kar yapıştı");
            Object.DestroyImmediate(cap);
        }

        [Test] public void Winter_clothes_go_on_the_head_and_the_neck_and_a_hat_is_not_covered()
        {
            Make.Day();
            var old = World.I;
            var world = World.I = new GameObject("TestWorld").AddComponent<World>(); made.Add(world.gameObject);
            world.data = Game.I.Venue.hall;
            try { Dress(); } finally { World.I = old; }
        }
        void Dress()
        {
            foreach (bool hat in new[] { false, true })
            {
                var body = new GameObject("Walker").AddComponent<PersonBody>(); made.Add(body.gameObject);
                var look = Look.For(Role.Guest); look.hat = hat ? Hat.Cap : Hat.None;
                body.Init(look);
                bool kept = body.look.hat == Hat.None;
                var worn = new List<GameObject>();
                Rain.DressWarm(body, 1, null, worn);
                Assert.AreEqual(kept ? 2 : 1, worn.Count);
                Assert.IsTrue(worn.Any(w => w.name == "Scarf"));
            }
        }

        /// Aynı tohumla karlı ve açık gece kuruşu kuruşuna aynı biter; oyunun zarları da kaymaz.
        [Test] public void Weather_never_changes_the_money_or_the_dice()
        {
            (int cash, float fame, Random.State dice) Night(Sky sky)
            {
                Rain.Force = sky;
                Random.InitState(918);
                var g = Make.Day();
                g.Core.seed = 918;
                var rain = Falling(1);
                rain.Step(1);
                Make.PlayNight(g);
                rain.Step(1);
                var end = (g.Cash, g.Get(Stat.Reputation), Random.state);
                Game.Close();
                return end;
            }
            var clear = Night(Sky.Clear);
            Assert.AreEqual(clear, Night(Sky.Snow));
            Assert.AreEqual(clear, Night(Sky.Rain));
        }

        [Test] public void The_snow_wind_is_seamless_and_quiet()
        {
            var d = Rain.WindWave();
            float step = 0;
            for (int i = 1; i < d.Length; i++) step = Mathf.Max(step, Mathf.Abs(d[i] - d[i - 1]));
            Assert.LessOrEqual(Mathf.Abs(d[0] - d[^1]), step, "dikiş tıklaması");
            Assert.Less(Rain.SnowVolume, Rain.MaxVolume, "karlı gece yağmurdan sessizdir");
        }
    }
}
