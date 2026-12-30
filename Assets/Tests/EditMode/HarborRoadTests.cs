using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Liman dış yolunun rıhtım kenarına hizalanması ve şehir haritası yerleri (#778).
    public class HarborRoadTests
    {
        World oldWorld, world;

        [SetUp] public void Up()
        {
            Game.Close();
            oldWorld = World.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.data = VenueDefs.Of(1).hall();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld;
        }

        static Vector3[] Points(MeshKit k) => k.Empty ? Array.Empty<Vector3>() : k.ToMesh("test", out _).vertices;

        static IEnumerable<TestCaseData> HarborLayouts()
        {
            yield return new TestCaseData("base", false, false, false);
            yield return new TestCaseData("deeper", true, false, false);
            yield return new TestCaseData("yard", true, true, false);
            yield return new TestCaseData("wider", false, false, true);
            yield return new TestCaseData("wider_yard", true, true, true);
        }

        static LayoutData Layout(bool deeper, bool yard, bool wider)
        {
            var l = VenueDefs.Of(1).hall();
            if (deeper) l.works.Add(HallPlan.DeeperKey);
            if (yard) l.works.Add(HallPlan.YardKey);
            if (wider) l.room.w += Rooms.WiderByOf(1);
            return l;
        }

        [TestCaseSource(nameof(HarborLayouts))]
        public void Harbor_road_mesh_stays_inside_quay_bounds_for_all_room_depths(string name, bool deeper, bool yard, bool wider)
        {
            var l = Layout(deeper, yard, wider);
            world.data = l;
            float edge = SurroundingShapes.HarborEdge(l);
            float minZ = SurroundingShapes.HarborRoadMinZ(l);
            float maxZ = SurroundingShapes.HarborRoadMaxZ(l);
            var lights = new List<LightSpec>();

            var kit = Street.BuildRoadMesh(Street.RoadAt(l.room, true), minZ, maxZ, lights);
            var pts = Points(kit);

            Assert.IsNotEmpty(pts, name);
            Assert.AreEqual(edge + SurroundingShapes.HarborRoadLip, minZ, .001f, name);
            Assert.Less(maxZ - minZ, 50f, $"{name}: yol arkadaki sahadan uzun"); // depolar 4 m geriye alınınca yol da uzadı (#1239)
            Assert.GreaterOrEqual(pts.Min(p => p.z), minZ - .01f, $"{name}: yol parçası minZ dışına taştı");
            Assert.GreaterOrEqual(pts.Min(p => p.z), edge - .01f, $"{name}: yol denize taştı");
            Assert.LessOrEqual(pts.Max(p => p.z), maxZ + .01f, $"{name}: yol arka ucu aştı");
            Assert.AreEqual(2, lights.Count, name);
            foreach (var spec in lights) Assert.That(spec.pos.z, Is.InRange(minZ, maxZ), name);
        }

        [TestCaseSource(nameof(HarborLayouts))]
        public void Harbor_quay_sides_align_at_the_front_edge(string name, bool deeper, bool yard, bool wider)
        {
            var l = Layout(deeper, yard, wider);
            var s = new Site(l.room, HallPlan.DepthOf(l));
            SurroundingShapes.Build(District.Harbor, s);

            Assert.AreEqual(-l.room.w / 2 - 6.05f, s.harborRoad, .001f);
            float road = s.harborRoad, near = road + 1.82f, far = road - 1.82f;
            float edge = s.front - 1.6f, quay = far - 2.6f;

            var ground = Points(s.ground);
            // batı rıhtım plakası eski edge + 2 yerine edge hizasına kadar uzanır
            Assert.IsTrue(ground.Any(p => p.x >= quay - .05f && p.x <= far + .05f && p.z <= edge + .2f && p.z >= edge - .2f),
                $"{name}: batı rıhtım ön kenarı edge hizasında değil");
            // yol ucunda rıhtım duvarı ve taş dudak bulunur
            Assert.IsTrue(ground.Any(p => p.x >= far - .05f && p.x <= near + .05f && p.z <= edge + .2f && p.z >= edge - .2f),
                $"{name}: yol ucunda rıhtım duvarı yok");

            // yolun ön ucunda rıhtım babaları durur
            var props = Points(s.props);
            int bollards = props.Count(p => p.y > .15f && p.x >= road - 1.5f && p.x <= road + 1.5f && p.z >= edge - .1f && p.z <= edge + .45f);
            Assert.GreaterOrEqual(bollards, 30, $"{name}: yol ucunda rıhtım babaları eksik");
        }

        [Test]
        public void Old_modes_keep_the_46_meter_street()
        {
            Game.Close();
            Assert.IsFalse(GameMode.HouseEdge);
            Assert.AreEqual(-23f, Street.RoadMinZ, .001f);
            Assert.AreEqual(23f, Street.RoadMaxZ, .001f);
            Assert.AreEqual(-23f, Street.CarEndZ(-23f, false), .001f);

            var g = Make.Map();
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(1).Make(), 1500));
            world.data = g.Venue.hall;
            Assert.IsTrue(GameMode.HouseEdge);
            Assert.AreEqual(SurroundingShapes.HarborRoadMinZ(world.data), Street.RoadMinZ, .001f);
            Assert.AreEqual(SurroundingShapes.HarborRoadMaxZ(world.data), Street.RoadMaxZ, .001f);
            Assert.Less(Street.RoadMaxZ - Street.RoadMinZ, 44f);
        }

        [TestCaseSource(nameof(HarborLayouts))]
        public void Harbor_car_front_bumper_never_crosses_quay_edge(string name, bool deeper, bool yard, bool wider)
        {
            var l = Layout(deeper, yard, wider);
            float edge = SurroundingShapes.HarborEdge(l);
            float minZ = SurroundingShapes.HarborRoadMinZ(l);
            float maxZ = SurroundingShapes.HarborRoadMaxZ(l);
            float endZ = Street.CarEndZ(minZ, true);

            Assert.Less(endZ, -Street.Zone - 2f, $"{name}: devriye kapı alanından çıkmadan siliniyor");
            for (float z = maxZ - 5f; z >= endZ; z -= .1f)
            {
                float scale = Mathf.Clamp01(Mathf.Min((z - endZ) / 1.6f, (maxZ - z) / 1.6f) + .05f);
                float frontBumper = z - 1.28f * scale;
                Assert.GreaterOrEqual(frontBumper, edge, $"{name}: z={z:0.00} noktasında ön tampon rıhtım kenarını geçti ({frontBumper:0.00} < {edge:0.00})");
            }
        }

        [Test]
        public void City_drawing_landmarks_stay_inside_map_canvas()
        {
            foreach (CityDrawing.Place place in Enum.GetValues(typeof(CityDrawing.Place)))
            {
                var top = CityDrawing.Top(place);
                Assert.IsFalse(float.IsNaN(top.x) || float.IsNaN(top.y), place.ToString());
                Assert.That(top.x, Is.InRange(0f, CityDrawing.Width), place.ToString());
                Assert.That(top.y, Is.InRange(0f, CityDrawing.Height), place.ToString());
            }
        }
    }
}
