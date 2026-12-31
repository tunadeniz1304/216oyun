using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Binanın çevresi (#419): ölçüsünü salondan alır, binanın içine girmez, salonun önünü kapatmaz.
    public class SurroundingsTests
    {
        static Vector3[] Points(MeshKit k) => k.Empty ? new Vector3[0] : k.ToMesh("test", out _).vertices;
        static Site Make(District d, float w, float depth) { var s = new Site(new RoomData { w = w, d = depth }); SurroundingShapes.Build(d, s); return s; }

        /// Bugünkü üç salon ve büyütülmüş hâlleri (#449).
        static IEnumerable<TestCaseData> Halls()
        {
            foreach (var v in VenueDefs.All)
            {
                var r = v.hall().room;
                foreach (float more in new[] { 0, 3, 9 }) yield return new TestCaseData(v.district, r.w + more, r.d + more);
            }
        }

        [TestCaseSource(nameof(Halls))] public void It_never_enters_the_building(District d, float w, float depth)
        {
            var s = Make(d, w, depth);
            foreach (var k in s.tall.Append(s.props).Append(s.ground).Append(s.town).Concat(s.steps))
                foreach (var p in Points(k))
                    if (p.y > -.02f && p.x > s.left && p.x < s.right && p.z > s.front && p.z < s.back) Assert.Fail($"{d} {w}x{depth}: {p}");
        }

        /// Dört yönden bakışta alçak eşyanın hiçbir köşesi salonun zemininin önüne gelmez. Yüksek yapılar yalnız arkadayken görünür.
        [TestCaseSource(nameof(Halls))] public void Nothing_stands_between_the_camera_and_the_hall(District d, float w, float depth)
        {
            var s = Make(d, w, depth);
            var points = s.tall.Append(s.props).Append(s.town).Concat(s.steps).ToDictionary(k => k, Points);
            float slope = Mathf.Tan(IsoCamera.Pitch * Mathf.Deg2Rad);
            for (int turn = 0; turn < 4; turn++)
            {
                float yaw = 45 + turn * 90;
                var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                var seen = new List<MeshKit> { s.props, s.town };
                seen.AddRange(s.steps);
                for (int i = 0; i < 4; i++) if (s.open || Vector3.Dot(Quaternion.Euler(0, i * 90, 0) * Vector3.forward, ahead) > .15f) seen.Add(s.tall[i]);
                foreach (var k in seen)
                    foreach (var p in points[k])
                    {
                        if (p.y <= 0) continue;
                        var hits = p + ahead * (p.y / slope); // bakış çizgisinin yere değdiği yer
                        if (Mathf.Abs(hits.x) < w / 2 && Mathf.Abs(hits.z) < depth / 2) Assert.Fail($"{d} {w}x{depth}, yön {yaw}: {p} salonun önünde");
                    }
            }
        }

        /// 3. mekân ada değildir (#1202): plajın ardında her yer kara, önünde her yer deniz; mekânın önü gemi için boş.
        [Test] public void The_coast_joins_the_city([Values(0, 9)] int more)
        {
            var r = VenueDefs.Of(3).hall().room; var s = Make(District.Coast, r.w + more, r.d + more);
            float sea = s.front - 8.8f;
            var root = new GameObject("Ground"); root.AddComponent<MeshCollider>().sharedMesh = s.ground.ToMesh("ground", out _);
            try
            {
                Physics.SyncTransforms();
                for (float x = -90; x <= 90; x += 4.3f)
                    for (float z = sea - 20; z <= 90; z += 4.3f)
                    {
                        if (new Vector2(x, z).magnitude > 95 || Mathf.Abs(z - sea) < 1) continue;
                        if (x > s.left - 1 && x < s.right + 1 && z > s.front - 1 && z < s.back + 1) continue; // bina
                        Assert.AreEqual(z > sea, Physics.Raycast(new Vector3(x, 9, z), Vector3.down, 9.5f), $"({x:0.0}, {z:0.0})");
                    }
            }
            finally { Object.DestroyImmediate(root); }
            Assert.IsTrue(s.open, "kamera dönünce yapılar kaybolmaz");
            foreach (int wall in new[] { 0, 1, 3 }) Assert.Greater(Points(s.tall[wall]).Max(p => new Vector2(p.x, p.z).magnitude), 80, "yan " + wall);
            foreach (var (_, at, _) in s.boats) { Assert.Less(at.z, sea, "tekne karada"); Assert.Greater(at.x, s.right, "tekne geminin yerinde"); }
        }

        /// Haftalık gemi (#1239): kamera güneye kadar gidebilir, gemi ve iskele dört yönden de ekrana sığar.
        [Test] public void The_docked_boat_can_be_seen_whole([Values(0, 1, 2, 3)] int turn, [Values(0, 9)] int more)
        {
            var hall = VenueDefs.Of(3).hall().room; var r = new RoomData { w = hall.w + more, d = hall.d + more };
            var pier = Make(District.Coast, r.w, r.d).landing; const float size = 14.8f, wide = size * 16 / 9;
            var target = new Vector3(Mathf.Clamp(pier.berth.x, -r.w * .7f, r.w * .7f), 0, IsoCamera.South(r, pier));
            var back = Quaternion.Inverse(Quaternion.Euler(IsoCamera.Pitch, 45 + turn * 90, 0));
            var points = new List<Vector3> { new(pier.tip.x, 0, pier.tip.y), new(pier.walk.x, 0, pier.walk.y) };
            foreach (float x in new[] { RiverBoatShapes.Bow, RiverBoatShapes.Stern }) points.Add(pier.berth + Vector3.right * x);
            foreach (float z in new[] { -RiverBoatShapes.Beam, RiverBoatShapes.Beam }) foreach (float x in new[] { -7f, 7 }) points.Add(pier.berth + new Vector3(x, 0, z));
            foreach (var p in points)
            {
                var on = back * (p - target);
                Assert.Less(Mathf.Abs(on.x), wide * .95f, $"{p} yandan taşıyor"); Assert.Less(Mathf.Abs(on.y), size * .8f, $"{p} üstten ya da alttan taşıyor");
            }
            Assert.AreEqual(-r.d * .7f, IsoCamera.South(r, null), .001f, "iskelesi olmayan mekânda sınır eskisi gibi");
        }

        /// 2. mekân ada değildir (#1203): dört yan da kara, su yok; mahalle her yönde ekranın köşesine kadar.
        [Test] public void The_market_is_inside_the_city([Values(0, 9)] int more)
        {
            var r = VenueDefs.Of(2).hall().room; var s = Make(District.Market, r.w + more, r.d + more);
            var root = new GameObject("Ground"); root.AddComponent<MeshCollider>().sharedMesh = s.ground.ToMesh("ground", out _);
            try
            {
                Physics.SyncTransforms();
                for (float x = -90; x <= 90; x += 4.3f)
                    for (float z = -90; z <= 90; z += 4.3f)
                    {
                        if (new Vector2(x, z).magnitude > 95 || x > s.left - 1 && x < s.right + 1 && z > s.front - 1 && z < s.back + 1) continue;
                        Assert.IsTrue(Physics.Raycast(new Vector3(x, 9, z), Vector3.down, 9.5f), $"({x:0.0}, {z:0.0}) boş");
                    }
            }
            finally { Object.DestroyImmediate(root); }
            Assert.IsTrue(s.water.Empty && s.waves.All(w => w.Empty), "çarşıda su yok");
            var town = Points(s.town);
            foreach (var way in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) Assert.Greater(town.Max(p => Vector3.Dot(p, way)), 75, way.ToString());
            Assert.IsFalse(town.Any(p => p.y > .5f && Mathf.Abs(p.x - s.road.x) < s.road.wide / 2), "yolun üstünde yapı var");
        }

        [Test] public void Every_venue_has_its_own_place()
        {
            CollectionAssert.AreEqual(new[] { District.Harbor, District.Market, District.Coast }, VenueDefs.All.Select(v => v.district));
            foreach (var v in VenueDefs.All)
            {
                var r = v.hall().room; var s = Make(v.district, r.w, r.d);
                Assert.IsFalse(s.ground.Empty || s.props.Empty || s.tall[0].Empty || s.tall[1].Empty, v.name);
                Assert.Less(s.tall.Append(s.props).Append(s.ground).Append(s.town).Sum(k => Points(k).Length), 275000, v.name + ": çok ağır");
            }
        }

        [TestCaseSource(nameof(Halls))]
        public void Only_the_club_has_a_plaza_and_it_leaves_the_street_clear(District d, float w, float depth)
        {
            var s = Make(d, w, depth);
            Assert.AreEqual(d == District.Market, s.plaza != null);
            if (s.plaza == null) return;
            Assert.IsNull(s.stop);
            Assert.That(s.plaza.friends.Length, Is.InRange(3, 5));

            var cars = new MeshKit();
            SurroundingShapes.ClubCars(cars, s.left);
            var kiosk = new MeshKit();
            SurroundingShapes.Kiosk(kiosk);
            var parked = Points(cars);
            var stall = Points(kiosk).Select(p => p + s.plaza.kiosk).ToArray();
            Assert.IsNotEmpty(parked);
            Assert.Greater(parked.Min(p => p.z), stall.Max(p => p.z));
            foreach (var p in parked.Concat(stall)) Check(p, 0);
            foreach (var friend in s.plaza.friends) Check(friend.at, .45f);
            Check(s.plaza.musician, .75f);

            void Check(Vector3 p, float radius)
            {
                // Yol, manevra alanı, vale ve iki yaya hattının tamamı solda.
                float left = p.x - radius;
                if (left <= s.road.x + s.road.wide / 2 || left <= s.park.curb ||
                    left <= s.park.edge || left <= s.park.valet.x)
                    Assert.Fail($"Traffic at {p}");
                foreach (var (a, b) in s.walks)
                    if (left <= Mathf.Max(a.x, b.x) + .65f) Assert.Fail($"Walk at {p}");
                foreach (var post in s.posts)
                    if (Vector3.Distance(p, post.at) < radius + .5f) Assert.Fail($"Post at {p}");

                // Kapıya gelenler z=-4.9'a kadar uzanır. İki kuyruk da bu sınırın içinde.
                float height = radius > 0 ? 2 : Mathf.Max(0, p.y);
                float reach = height / (Mathf.Sqrt(2) * Mathf.Tan(IsoCamera.Pitch * Mathf.Deg2Rad));
                if (p.z + radius + reach >= -4.9f) Assert.Fail($"Queue at {p}");
            }
        }

        [Test] public void The_kiosk_and_busker_open_at_dusk_and_rain_sends_people_home()
        {
            var previous = World.I;
            var root = new GameObject("Plaza");
            var world = new GameObject("World");
            var dice = Random.state;
            try
            {
                World.I = world.AddComponent<World>();
                World.I.data = VenueDefs.Of(2).hall();
                var s = new Site(World.I.data.room);
                SurroundingShapes.Build(District.Market, s);
                var m = Resources.Load<Material>("Mats/Backdrop");
                var life = StreetLife.Of(root, s, m, m, Resources.Load<Material>("Mats/Glow"), new Transform[4]);
                var friends = root.transform.Find("Friends");
                var busker = root.GetComponentsInChildren<PersonBody>(true).Single(b => b.act == Act.Sing);
                Assert.AreEqual(3, friends.childCount);
                Assert.IsEmpty(life.Kiosk.GetComponentsInChildren<Light>(true));
                Check(0, false, false, false);
                Check(.5f, false, true, true);
                Assert.AreEqual(.5f, life.Kiosk.localScale.x, .001f);
                Check(1, false, true, true);
                Check(1, true, true, false);
                Check(0, false, false, false);

                void Check(float night, bool rain, bool open, bool playing)
                {
                    life.ShowPlaza(night, rain, false);
                    Assert.AreEqual(open, life.Kiosk.gameObject.activeInHierarchy);
                    Assert.AreEqual(playing, busker.gameObject.activeInHierarchy);
                    Assert.AreEqual(!rain, friends.gameObject.activeInHierarchy);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(world);
                World.I = previous;
                Random.state = dice;
            }
        }

        /// Işıma kapalıysa çevre arka plana karışmaz, kararır; derlenmiş oyunda da açık kalmalı.
        [Test] public void The_faded_material_keeps_its_glow()
        {
            var m = Resources.Load<Material>("Mats/Backdrop");
            Assert.IsNotNull(m); Assert.IsTrue(m.IsKeywordEnabled("_EMISSION")); Assert.IsNotNull(m.GetTexture("_BaseMap"));
        }

        [Test] public void Each_venue_has_three_reputation_steps_and_harbor_has_iskembeci()
        {
            foreach (var v in VenueDefs.All)
            {
                var r = v.hall().room;
                var s = Make(v.district, r.w, r.d);
                for (int i = 0; i < 3; i++) Assert.IsFalse(s.steps[i].Empty, $"{v.name} step {i + 1}");
                Assert.AreEqual(v.district == District.Harbor, s.iskembeci.HasValue, v.name);
                Assert.IsTrue(s.snowFight.HasValue, v.name);
            }
        }

        [Test] public void Taxi_stand_vip_fleet_and_laundromat_match_venue_tiers()
        {
            foreach (string model in new[] { "taxistand", "taxi_parked", "vip_sedan", "vip_limo", "laundromat" })
            {
                var loaded = ModelFile.Get(model);
                Assert.IsNotNull(loaded, model);
                Assert.Greater(loaded.corners.Length, 100, model);
            }
            var harbor = Make(District.Harbor, VenueDefs.Of(1).hall().room.w, VenueDefs.Of(1).hall().room.d);
            Assert.IsFalse(harbor.taxiStand.HasValue);
            Assert.IsFalse(harbor.laundromat.HasValue);
            Assert.IsFalse(harbor.hasVipFleet);

            var market = Make(District.Market, VenueDefs.Of(2).hall().room.w, VenueDefs.Of(2).hall().room.d);
            Assert.IsTrue(market.taxiStand.HasValue);
            Assert.IsTrue(market.taxiCab.HasValue);
            Assert.IsTrue(market.laundromat.HasValue);
            Assert.IsFalse(market.hasVipFleet);

            var coast = Make(District.Coast, VenueDefs.Of(3).hall().room.w, VenueDefs.Of(3).hall().room.d);
            Assert.IsTrue(coast.taxiStand.HasValue);
            Assert.IsTrue(coast.taxiCab.HasValue);
            Assert.IsFalse(coast.laundromat.HasValue);
            Assert.IsTrue(coast.hasVipFleet);
        }
    }
}
