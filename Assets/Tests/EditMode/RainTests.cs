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
            IsoCamera.I = null;
            Game.Close();
            foreach (var o in made) if (o) Object.DestroyImmediate(o);
            made.Clear();
        }

        static Vector2 Project(Vector3 p, Vector3 right, Vector3 up) => new(Vector3.Dot(p, right), Vector3.Dot(p, up));

        static float Cross2(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        static List<Vector2> BoxHull(Vector3 min, Vector3 max, Vector3 right, Vector3 up)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i < 8; i++)
                pts.Add(Project(new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z), right, up));
            pts.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            var hull = new List<Vector2>();
            foreach (var p in pts)
            {
                while (hull.Count >= 2 && Cross2(hull[^1] - hull[^2], p - hull[^1]) <= 0) hull.RemoveAt(hull.Count - 1);
                hull.Add(p);
            }
            int t = hull.Count + 1;
            for (int i = pts.Count - 2; i >= 0; i--)
            {
                while (hull.Count >= t && Cross2(hull[^1] - hull[^2], pts[i] - hull[^1]) <= 0) hull.RemoveAt(hull.Count - 1);
                hull.Add(pts[i]);
            }
            hull.RemoveAt(hull.Count - 1);
            return hull;
        }

        static bool SegmentHitsPoly(Vector2 a, Vector2 b, List<Vector2> poly)
        {
            var d = b - a; float t0 = 0, t1 = 1;
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 e0 = poly[i], edge = poly[(i + 1) % poly.Count] - e0;
                float c0 = Cross2(edge, a - e0), cd = Cross2(edge, d);
                if (Mathf.Abs(cd) < 1e-6f) { if (c0 < 0) return false; continue; }
                float t = -c0 / cd;
                if (cd > 0) t0 = Mathf.Max(t0, t); else t1 = Mathf.Min(t1, t);
                if (t0 > t1) return false;
            }
            return true;
        }

        /// Yağmur çizgileri binanın ekran siluetine değmiyor; gizlenenler sıfır alanlı, dışarıdakiler duruyor.
        static int CheckStreaks(Rain rain, Site site, Vector3 fwd, Vector3 right, Vector3 up, string where)
        {
            var hull = BoxHull(new Vector3(site.left, 0, site.front), new Vector3(site.right, World.WallH, site.back), right, up);
            var verts = rain.StreakMesh.vertices;
            int visible = 0;
            for (int i = 0; i < Rain.MaxStreaks; i++)
            {
                int v = i * 4;
                Vector3 a = verts[v], b = verts[v + 1], c = verts[v + 2], d = verts[v + 3];
                if (a == b && b == c && c == d) continue;
                visible++;
                var top = (a + b) * .5f; var bot = (c + d) * .5f;
                Assert.IsFalse(SegmentHitsPoly(Project(top, right, up), Project(bot, right, up), hull), $"{where}: çizgi binanın üstünde {top} -> {bot}");
            }
            return visible;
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
            Rain.Force = Sky.Rain;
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

        [Test] public void Streaks_never_cover_the_building_in_three_venues()
        {
            OpenNight();
            Rain.Force = Sky.Rain;
            var fwd = new Vector3(.6f, -.53f, .6f).normalized;
            var right = Vector3.Cross(Vector3.up, fwd).normalized;
            var up = Vector3.Cross(fwd, right);
            foreach (var v in VenueDefs.All)
            {
                var r = v.hall().room;
                var site = new Site(r);
                SurroundingShapes.Build(v.district, site);
                var root = new GameObject("ScreenRainTest");
                made.Add(root);
                var rain = Rain.Of(root, site);
                for (int step = 0; step < 16; step++)
                {
                    rain.Step(.07f);
                    int visible = CheckStreaks(rain, site, fwd, right, up, $"{v.name} adım {step}");
                    Assert.Greater(visible, Rain.MaxStreaks * 3 / 4, $"{v.name}: dışarıdaki yağmur azaldı ({visible})");
                }
            }
        }

        [Test] public void Streaks_stay_off_the_building_for_every_camera_quarter()
        {
            OpenNight();
            Rain.Force = Sky.Rain;
            var camGo = new GameObject("RainTestCamera");
            made.Add(camGo);
            IsoCamera.I = camGo.AddComponent<IsoCamera>();
            foreach (var v in VenueDefs.All)
            {
                var r = v.hall().room;
                var site = new Site(r);
                SurroundingShapes.Build(v.district, site);
                var root = new GameObject("TurnRainTest");
                made.Add(root);
                var rain = Rain.Of(root, site);
                for (int q = 0; q < 4; q++)
                {
                    camGo.transform.rotation = Quaternion.Euler(IsoCamera.Pitch, 45 + q * 90, 0);
                    rain.Step(.11f);
                    var rot = camGo.transform.rotation;
                    int visible = CheckStreaks(rain, site, rot * Vector3.forward, rot * Vector3.right, rot * Vector3.up, $"{v.name} yaw {45 + q * 90}");
                    Assert.Greater(visible, Rain.MaxStreaks * 3 / 4, $"{v.name} yaw {45 + q * 90}: dışarıdaki yağmur azaldı ({visible})");
                }
            }
        }

        [Test] public void Less_rain_gives_fewer_streaks_and_mutes_audio()
        {
            OpenNight();
            Rain.Force = Sky.Rain;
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
