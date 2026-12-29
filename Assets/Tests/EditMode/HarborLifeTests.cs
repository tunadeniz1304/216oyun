using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Limanın hareketi ve çevreyi saran su (#692): tekneler sallanır, dalgalar, yayalar ve martılar kıpırdar, kamera nereye dönerse dönsün dünyanın kenarı görünmez.
    public class HarborLifeTests
    {
        World oldWorld, world; readonly List<Object> made = new();

        [SetUp] public void Up() { Game.Close(); oldWorld = World.I; world = World.I = new GameObject("TestWorld").AddComponent<World>(); world.data = new LayoutData(); }
        [TearDown] public void Down()
        {
            Game.Close();
            foreach (var o in made) if (o) Object.DestroyImmediate(o);
            made.Clear();
            Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld;
        }

        static Site Around(District d, float more = 0) { var r = VenueDefs.All.First(v => v.district == d).hall().room; var s = new Site(new RoomData { w = r.w + more, d = r.d + more }); SurroundingShapes.Build(d, s); return s; }
        static Vector3[] Points(MeshKit k) => k.Empty ? new Vector3[0] : k.ToMesh("test", out _).vertices;
        StreetLife Life(Site s)
        {
            world.data.room.w = s.right - s.left; world.data.room.d = s.back - s.front;
            var root = new GameObject("Around"); made.Add(root);
            var m = Resources.Load<Material>("Mats/Backdrop");
            var walls = new Transform[4];
            for (int i = 0; i < 4; i++) { walls[i] = new GameObject("Tall").transform; walls[i].SetParent(root.transform); }
            return StreetLife.Of(root, s, m, m, Resources.Load<Material>("Mats/Glow"), walls);
        }
        static Transform[] Parts(StreetLife l, string name) => l.transform.root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray();

        [Test] public void The_harbour_moves_without_cars_of_its_own()
        {
            var life = Life(Around(District.Harbor));
            Assert.IsNotNull(life);
            Assert.That(StreetLife.Walkers, Is.InRange(4, 6));
            Assert.GreaterOrEqual(life.Boats, 2);
            Assert.Greater(life.Gulls, 0);
            life.Step(.05f);
            var was = life.Places().ToArray(); var far = new float[was.Length];
            for (int i = 0; i < 40; i++) { life.Step(.05f); int n = 0; foreach (var p in life.Places()) { far[n] = Mathf.Max(far[n], (p - was[n]).magnitude); n++; } }
            Assert.GreaterOrEqual(far.Count(x => x > .1f), StreetLife.Walkers + life.Gulls + 1);
            for (int i = 0; i < 600; i++) life.Step(.05f);
            Assert.AreEqual(0, life.Cars, "limanın arabası Street'indir");
            Assert.IsEmpty(life.GetComponentsInChildren<Collider>(true), "tıklanmaz");
        }

        [Test] public void Boats_rock_on_the_spot_and_each_in_its_own_time()
        {
            var life = Life(Around(District.Harbor)); var boats = Parts(life, "Boat");
            Assert.AreEqual(life.Boats, boats.Length);
            var at = boats.Select(b => b.position).ToArray(); var turn = boats.Select(b => b.rotation).ToArray(); var tilt = new float[boats.Length];
            bool apart = false;
            for (int i = 0; i < 200; i++)
            {
                life.Step(.05f);
                for (int b = 0; b < boats.Length; b++)
                {
                    tilt[b] = Mathf.Max(tilt[b], Quaternion.Angle(turn[b], boats[b].rotation));
                    Assert.Less((boats[b].position - at[b]).magnitude, .15f, "yerinden ayrılmaz");
                    Assert.Less(Vector3.Angle(boats[b].up, Vector3.up), 8, "devrilmez");
                }
                if (Vector3.Angle(boats[0].up, boats[1].up) > 1) apart = true;
            }
            foreach (float t in tilt) Assert.Greater(t, 2);
            Assert.IsTrue(apart, "hepsi birlikte sallanıyor");
        }

        static readonly string[] Models = { "trawler", "skiff", "crane", "lighthouse", "buoy" };

        [Test] public void The_blender_models_are_whole([ValueSource(nameof(Models))] string name)
        {
            var m = ModelFile.Get(name); Assert.IsNotNull(m);
            Assert.IsTrue(m.corners.All(c => c >= 0 && c < m.points.Length)); Assert.IsTrue(m.colours.All(c => c < m.slots.Length));
            foreach (var s in m.slots) if (s is not ("A" or "B")) Assert.IsTrue(System.Enum.TryParse<Pal>(s, out _), s + " Palette'te yok");
            int wrong = 0;
            for (int i = 0; i < m.corners.Length; i += 3)
            {
                Vector3 a = m.points[m.corners[i]], b = m.points[m.corners[i + 1]], c = m.points[m.corners[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), m.normals[m.corners[i]] + m.normals[m.corners[i + 1]] + m.normals[m.corners[i + 2]]) < 0) wrong++;
            }
            Assert.Less(wrong, m.colours.Length / 200f, "ters yüz");
            Assert.That(m.colours.Length, Is.InRange(500, 14000), "ağırlık");
        }

        /// Teknelerin direği hiçbir yönden salonun önüne gelmez, gövdesi binaya girmez.
        [Test] public void Boats_never_hide_the_hall([Values] District d, [Values(0, 9)] int more)
        {
            var s = Around(d, more); float slope = Mathf.Tan(IsoCamera.Pitch * Mathf.Deg2Rad);
            foreach (var (kit, at, yaw) in s.boats) foreach (var v in Points(kit))
            {
                var p = at + Quaternion.Euler(0, yaw, 0) * v;
                for (int turn = 0; turn < 4 && p.y > 0; turn++)
                {
                    var hits = p + Quaternion.Euler(0, 45 + turn * 90, 0) * Vector3.forward * (p.y / slope);
                    Assert.IsFalse(hits.x > s.left && hits.x < s.right && hits.z > s.front && hits.z < s.back, $"{d}: {p}, yön {turn}");
                }
            }
        }

        /// Yaya suya da yola da basmaz: ayağının altında kaldırım vardır.
        [Test] public void Walkers_stay_on_the_pavement([Values] bool grown)
        {
            var s = Around(District.Harbor, grown ? 9 : 0);
            var ground = new GameObject("Ground"); made.Add(ground);
            ground.AddComponent<MeshCollider>().sharedMesh = s.ground.ToMesh("ground", out _);
            Physics.SyncTransforms();
            Assert.Greater(s.walks.Count, 0);
            foreach (var (from, to) in s.walks)
                for (float t = 0; t <= 1; t += .02f)
                {
                    var p = Vector2.Lerp(from, to, t);
                    Assert.IsTrue(Physics.Raycast(new Vector3(p.x, 5, p.y), Vector3.down, out var hit, 10), $"boşlukta: {p}");
                    Assert.That(hit.point.y, Is.InRange(-.1f, .05f), $"kaldırımda değil: {p}");
                    foreach (var box in new[] { s.props }) Assert.IsFalse(Points(box).Any(v => v.y > .1f && v.y < 1.6f && Mathf.Abs(v.x - p.x) < .12f && Mathf.Abs(v.z - p.y) < .12f), $"eşyanın içinden geçiyor: {p}");
                }
        }

        [Test] public void Gulls_fly_by_day_and_are_gone_at_night()
        {
            var life = Life(Around(District.Harbor)); var gull = Parts(life, "Gull")[0];
            life.Light(Color.white, 0); life.Step(.05f); Assert.Greater(gull.localScale.x, .9f);
            for (int i = 0; i < 400; i++) { life.Step(.05f); Assert.Greater(gull.position.y, 3, "binaya ve direklere çarpmaz"); }
            life.Light(Color.white, 1); life.Step(.05f); Assert.Less(gull.localScale.x, .01f);
        }

        /// Noktanın altında ya da üstünde zemin parçası var mı (yukarıdan bakınca)?
        static bool Covers(Vector3[] v, int[] tri, Vector3 p)
        {
            static float Side(Vector3 a, Vector3 b, Vector3 c) => (b.x - a.x) * (c.z - a.z) - (b.z - a.z) * (c.x - a.x);
            for (int i = 0; i < tri.Length; i += 3)
            {
                Vector3 a = v[tri[i]], b = v[tri[i + 1]], c = v[tri[i + 2]];
                if (Mathf.Abs(Side(a, b, c)) < 1e-4f) continue;
                float q = Side(a, b, p), w = Side(b, c, p), e = Side(c, a, p);
                if (q >= 0 && w >= 0 && e >= 0 || q <= 0 && w <= 0 && e <= 0) return true;
            }
            return false;
        }

        /// En uzak bakışta bile ekranın dört köşesi suyun ya da kaldırımın üstüne düşer.
        [Test] public void The_edge_of_the_world_is_never_on_screen([Values] District d, [Values(0, 1, 2, 3)] int turn)
        {
            var site = Around(d); var water = Points(site.water); bool sea = d != District.Market; // çarşı karadadır (#1203)
            Assert.AreEqual(sea, water.Length > 0);
            float x = 0, z = 0, top = 0; Vector3[] land = null; int[] tri = null;
            if (sea)
            {
                x = water.Max(v => v.x); z = water.Max(v => v.z); top = water.Max(v => v.y);
                Assert.AreEqual(-x, water.Min(v => v.x), .01f); Assert.AreEqual(-z, water.Min(v => v.z), .01f);
                Assert.Less(top, -.2f, "kaldırımın altındadır");
            }
            else { var m = site.ground.ToMesh("land", out _); (land, tri) = (m.vertices, m.triangles); }
            var r = VenueDefs.All.First(v => v.district == d).hall().room;
            var look = Quaternion.Euler(IsoCamera.Pitch, 45 + turn * 90, 0); var ahead = look * Vector3.forward;
            const float size = 24, wide = size * 21 / 9f;
            foreach (float a in new[] { -1f, 1 }) foreach (float b in new[] { -1f, 1 }) foreach (float tx in new[] { -1f, 1 }) foreach (float tz in new[] { IsoCamera.South(r, site.landing), r.d * .7f })
            {
                var from = new Vector3(tx * r.w * .7f, 0, tz) + look * new Vector3(a * wide, b * size, -IsoCamera.Dist);
                var p = from + ahead * ((top - from.y) / ahead.y);
                if (sea) { Assert.Less(Mathf.Abs(p.x), x, $"{d} yön {turn}: {p}"); Assert.Less(Mathf.Abs(p.z), z, $"{d} yön {turn}: {p}"); }
                else Assert.IsTrue(Covers(land, tri, p), $"{d} yön {turn}: {p} zeminin dışında");
                float depth = Vector3.Dot(p - from, ahead); Assert.That(depth, Is.InRange(1, 110), "kameranın görebildiği aralıkta");
            }
        }
    }
}
