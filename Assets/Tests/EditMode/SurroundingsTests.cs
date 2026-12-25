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
            foreach (var k in s.tall.Append(s.props).Append(s.ground))
                foreach (var p in Points(k))
                    if (p.y > -.02f && p.x > s.left && p.x < s.right && p.z > s.front && p.z < s.back) Assert.Fail($"{d} {w}x{depth}: {p}");
        }

        /// Dört yönden bakışta alçak eşyanın hiçbir köşesi salonun zemininin önüne gelmez. Yüksek yapılar yalnız arkadayken görünür.
        [TestCaseSource(nameof(Halls))] public void Nothing_stands_between_the_camera_and_the_hall(District d, float w, float depth)
        {
            var s = Make(d, w, depth);
            var points = s.tall.Append(s.props).ToDictionary(k => k, Points);
            float slope = Mathf.Tan(IsoCamera.Pitch * Mathf.Deg2Rad);
            for (int turn = 0; turn < 4; turn++)
            {
                float yaw = 45 + turn * 90;
                var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                var seen = new List<MeshKit> { s.props };
                for (int i = 0; i < 4; i++) if (Vector3.Dot(Quaternion.Euler(0, i * 90, 0) * Vector3.forward, ahead) > .15f) seen.Add(s.tall[i]);
                foreach (var k in seen)
                    foreach (var p in points[k])
                    {
                        if (p.y <= 0) continue;
                        var hits = p + ahead * (p.y / slope); // bakış çizgisinin yere değdiği yer
                        if (Mathf.Abs(hits.x) < w / 2 && Mathf.Abs(hits.z) < depth / 2) Assert.Fail($"{d} {w}x{depth}, yön {yaw}: {p} salonun önünde");
                    }
            }
        }

        [Test] public void Every_venue_has_its_own_place()
        {
            CollectionAssert.AreEqual(new[] { District.Harbor, District.Market, District.Coast }, VenueDefs.All.Select(v => v.district));
            foreach (var v in VenueDefs.All)
            {
                var r = v.hall().room; var s = Make(v.district, r.w, r.d);
                Assert.IsFalse(s.ground.Empty || s.props.Empty || s.tall[0].Empty || s.tall[1].Empty, v.name);
                Assert.Less(s.tall.Append(s.props).Append(s.ground).Sum(k => Points(k).Length), 275000, v.name + ": çok ağır");
            }
        }

        /// Işıma kapalıysa çevre arka plana karışmaz, kararır; derlenmiş oyunda da açık kalmalı.
        [Test] public void The_faded_material_keeps_its_glow()
        {
            var m = Resources.Load<Material>("Mats/Backdrop");
            Assert.IsNotNull(m); Assert.IsTrue(m.IsKeywordEnabled("_EMISSION")); Assert.IsNotNull(m.GetTexture("_BaseMap"));
        }
    }
}
