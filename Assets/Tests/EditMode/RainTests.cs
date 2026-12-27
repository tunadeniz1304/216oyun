using System.Collections.Generic;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Yağmurlu geceler ve itibar basamakları (#822): saf yağmur ihtimali, oda dışı damlalar, LessRain, basamak eşikleri ve kapı sırası.
    public class RainTests
    {
        readonly List<Object> made = new();
        bool savedLessRain, hadRainKey;
        int savedRainPref;

        [SetUp] public void Up()
        {
            savedLessRain = Settings.LessRain;
            hadRainKey = PlayerPrefs.HasKey("settings.rain");
            savedRainPref = PlayerPrefs.GetInt("settings.rain", 0);
            Settings.LessRain = false;
            Rain.Force = null;
        }

        [TearDown] public void Down()
        {
            Rain.Force = null;
            Settings.LessRain = savedLessRain;
            if (hadRainKey) PlayerPrefs.SetInt("settings.rain", savedRainPref);
            else PlayerPrefs.DeleteKey("settings.rain");
            Game.Close();
            foreach (var o in made) if (o) Object.DestroyImmediate(o);
            made.Clear();
        }

        static Game OpenNight()
        {
            var g = Game.Open(Game.FindSystems());
            g.NewGame(1);
            g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            var table = Catalog.Get("hilo").NewData();
            table.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(table);
            var staff = g.Find<Staff>();
            staff.Assign(staff.ForceHire(Role.Dealer), table.id);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            return g;
        }

        [Test] public void Falls_is_deterministic_dry_for_first_three_nights_and_around_thirty_percent()
        {
            Assert.IsFalse(Rain.Falls(1));
            Assert.IsFalse(Rain.Falls(2));
            Assert.IsFalse(Rain.Falls(3));

            int wet = 0;
            for (int n = 1; n <= 60; n++)
            {
                bool a = Rain.Falls(n), b = Rain.Falls(n);
                Assert.AreEqual(a, b, $"gece {n} kararlı olmalı");
                if (a) wet++;
            }
            Assert.That(wet / 60f, Is.InRange(.2f, .4f), $"60 gecede {wet} yağmurlu");
        }

        [Test] public void Falls_never_touches_unity_random_state()
        {
            Random.InitState(19);
            var before = Random.state;
            for (int n = 1; n <= 60; n++) _ = Rain.Falls(n);
            Assert.AreEqual(before, Random.state);
        }

        [Test] public void No_raindrop_enters_the_room_rectangle()
        {
            OpenNight();
            Rain.Force = true;
            foreach (var v in VenueDefs.All)
            {
                var r = v.hall().room;
                var site = new Site(r);
                SurroundingShapes.Build(v.district, site);
                var root = new GameObject("RainTest");
                made.Add(root);
                var rain = Rain.Of(root, site);
                for (int step = 0; step < 12; step++)
                {
                    rain.Step(.1f);
                    var verts = rain.StreakMesh.vertices;
                    for (int i = 0; i < verts.Length; i++)
                    {
                        var p = verts[i];
                        bool inside = p.x > -r.w * .5f && p.x < r.w * .5f && p.z > -r.d * .5f && p.z < r.d * .5f;
                        Assert.IsFalse(inside, $"{v.name} adım {step}: damla odanın içinde {p}");
                    }
                }
                Assert.LessOrEqual(rain.StreakCount, Rain.MaxStreaks);
                Assert.IsEmpty(root.GetComponentsInChildren<Collider>(true));
            }
        }

        [Test] public void Less_rain_gives_fewer_streaks_and_mutes_audio()
        {
            OpenNight();
            Rain.Force = true;
            var r = VenueDefs.Of(1).hall().room;
            var site = new Site(r);
            SurroundingShapes.Build(District.Harbor, site);
            var root = new GameObject("LessRainTest");
            made.Add(root);
            var rain = Rain.Of(root, site);
            rain.Step(.6f);

            int fullCount = rain.StreakCount;
            uint fullTris = rain.StreakMesh.GetIndexCount(0) / 6;
            Assert.AreEqual(Rain.MaxStreaks, fullCount);
            Assert.AreEqual((uint)Rain.MaxStreaks, fullTris);

            Settings.LessRain = true;
            rain.Step(.1f);

            Assert.Less(rain.StreakCount, fullCount);
            Assert.AreEqual(Rain.LessStreaks, rain.StreakCount);
            Assert.AreEqual((uint)Rain.LessStreaks, rain.StreakMesh.GetIndexCount(0) / 6);
            Assert.AreEqual(0f, rain.AudioVolume);
        }

        [Test] public void Rain_audio_loop_is_seamless_and_quiet()
        {
            var d = Rain.Wave();
            Assert.That(d.Length / (float)Synth.Hz, Is.InRange(2f, 3f));
            float step = 0;
            for (int i = 1; i < d.Length; i++) step = Mathf.Max(step, Mathf.Abs(d[i] - d[i - 1]));
            Assert.LessOrEqual(Mathf.Abs(d[0] - d[^1]), step, "dikiş tıklaması");
            Assert.LessOrEqual(Rain.MaxVolume, .12f);
        }

        [Test] public void Reputation_step_thresholds()
        {
            Assert.AreEqual(0, Surroundings.Step(0));
            Assert.AreEqual(0, Surroundings.Step(29.9f));
            Assert.AreEqual(1, Surroundings.Step(30));
            Assert.AreEqual(1, Surroundings.Step(54.9f));
            Assert.AreEqual(2, Surroundings.Step(55));
            Assert.AreEqual(2, Surroundings.Step(79.9f));
            Assert.AreEqual(3, Surroundings.Step(80));
            Assert.AreEqual(3, Surroundings.Step(100));
        }

        [Test] public void Front_queue_length_is_monotone_and_caps_at_eight()
        {
            Assert.AreEqual(8, FrontQueue.Most);
            Assert.AreEqual(0, FrontQueue.Length(29));
            Assert.AreEqual(1, FrontQueue.Length(30));
            Assert.AreEqual(2, FrontQueue.Length(45));
            Assert.AreEqual(3, FrontQueue.Length(60));
            Assert.AreEqual(4, FrontQueue.Length(75));
            Assert.AreEqual(5, FrontQueue.Length(90));
            Assert.AreEqual(8, FrontQueue.Length(95));
            Assert.AreEqual(8, FrontQueue.Length(120));

            int last = 0;
            for (int rep = 0; rep <= 120; rep++)
            {
                int n = FrontQueue.Length(rep);
                Assert.GreaterOrEqual(n, last, $"itibar {rep} düştü");
                Assert.LessOrEqual(n, 8, $"itibar {rep} 8'i aştı");
                last = n;
            }
        }
    }
}
