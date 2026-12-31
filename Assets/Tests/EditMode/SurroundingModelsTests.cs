using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class SurroundingModelsTests
    {
        static Site Build(District district, float extra = 0)
        {
            var room = VenueDefs.All.Single(v => v.district == district).hall().room;
            room.w += extra;
            room.d += extra;
            var site = new Site(room);
            SurroundingShapes.Build(district, site);
            return site;
        }

        static Vector3[] Points(MeshKit kit)
        {
            var mesh = kit.ToMesh("test", out _);
            try { return mesh.vertices; }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test] public void Each_block_has_five_distinct_neighbours()
        {
            for (int start = 0; start < 5; start++)
                Assert.AreEqual(5, Enumerable.Range(start, 5).Select(SurroundingModels.Variant).Distinct().Count());
        }

        [Test] public void Upper_floor_details_leave_room_for_blade_signs()
        {
            const float width = 3.34f;
            for (int i = 0; i < 5; i++)
            {
                var s = new Site(new RoomData());
                SurroundingModels.House(s, 0, s.tall[0], Vector3.zero, width, 4.4f, 3,
                    Pal.WallCream, Pal.Red, new System.Random(11), i, false);
                foreach (var p in Points(s.tall[0]))
                {
                    if (p.z < -3.201f) Assert.Fail($"Front projection {i} at {p}");
                    if (p.z < -2.201f && p.y >= 2.9f && p.y <= 6.3f && Mathf.Abs(p.x) > width / 2 - .35f)
                        Assert.Fail($"Sign clearance {i} at {p}");
                }
            }
        }

        [TestCase(District.Harbor)]
        [TestCase(District.Market)]
        [TestCase(District.Coast)]
        public void Scenery_stays_within_budget_and_outside_the_expanded_hall(District district)
        {
            foreach (float extra in new[] { 0, 3, 9 })
            {
                var site = Build(district, extra);
                int count = 0;
                foreach (var kit in site.tall.Append(site.props).Append(site.ground).Append(site.town))
                {
                    if (kit.Empty) continue;
                    var points = Points(kit);
                    count += points.Length;
                    foreach (var p in points)
                        if (p.y > -.02f && p.x > site.left && p.x < site.right && p.z > site.front && p.z < site.back)
                            Assert.Fail($"{district} +{extra} at {p}");
                }
                TestContext.WriteLine($"{district} +{extra} = {count}");
                if (extra == 0) Assert.Less(count, 275000);
            }
        }

        static void Positions(IList<Vector3> actual, params Vector3[] expected)
        {
            Assert.AreEqual(expected.Length, actual.Count);
            for (int i = 0; i < expected.Length; i++)
                Assert.Less(Vector3.Distance(expected[i], actual[i]), .001f, $"[{i}] {actual[i]} vs {expected[i]}");
        }

        static void Walks(Site site, params Vector2[] ends)
        {
            var actual = site.walks.SelectMany(line => new[] { line.a, line.b }).ToArray();
            Assert.AreEqual(ends.Length, actual.Length);
            for (int i = 0; i < ends.Length; i++)
                Assert.Less(Vector2.Distance(ends[i], actual[i]), .001f);
        }

        static void Boats(Site site, int[] yaw, params Vector3[] at)
        {
            Positions(site.boats.Select(b => b.at).ToArray(), at);
            CollectionAssert.AreEqual(yaw.Select(y => (float)y), site.boats.Select(b => b.yaw));
        }

        static void Road(Site site, float x, float width, float start, float end, bool turns)
        {
            Assert.AreEqual(x, site.road.x, .001f);
            Assert.AreEqual(width, site.road.wide, .001f);
            Assert.AreEqual(start, site.road.z0, .001f);
            Assert.AreEqual(end, site.road.z1, .001f);
            Assert.AreEqual(turns, site.road.turns);
        }

        [Test] public void Harbor_keeps_the_quays_and_four_distinct_trawlers()
        {
            var s = Build(District.Harbor);
            Assert.IsNull(s.road);
            Walks(s, new(-12.77f, -7.06f), new(-12.77f, 17), new(-6.23f, 25.01f), new(24.96f, 25.01f),
                new(-13.27f, 18), new(-13.27f, -6.06f));
            Positions(s.lamps);
            Positions(s.lampSpots, new(-9.65f, -.16f, -7.2f), new(-9.65f, -.16f, 7.2f), new(.46f, -.05f, 13.46f),
                new(11.08f, -.05f, 13.46f), new(13.34f, -.05f, 1));
            Boats(s, new[] { 176, 24, 0, 0, 178, 184, 12, 174 }, new(3.54f, -.62f, -13.26f), new(-2.36f, -.62f, -14.66f),
                new(8.24f, -.62f, -18.06f), new(-23.47f, -.62f, -21.06f), new(-15.37f, -.62f, -13.26f),
                new(11.96f, -.62f, -13.06f), new(17.56f, -.62f, -12.46f), new(22.96f, -.62f, -13.66f));
            var counts = new[] { 0, 4, 5, 7 }.Select(i => Points(s.boats[i].kit).Length);
            Assert.AreEqual(4, counts.Distinct().Count());
        }

        [Test] public void Market_keeps_the_road_and_signs_on_the_same_seams()
        {
            var s = Build(District.Market);
            Road(s, -16.46f, 3.4f, -44.46f, 39.26f, false);
            Walks(s, new(-13.41f, -27.46f), new(-13.41f, 22.26f), new(-22.41f, -27.46f), new(-22.41f, 22.26f));
            Assert.IsEmpty(s.boats);
            Positions(s.lamps, new(-14.73f, 2.6f, -4.6f), new(-14.73f, 2.6f, 4.6f));
            Positions(s.lampSpots, new(-15.44f, -.16f, -11), new(-15.44f, -.16f, -4.6f), new(-15.44f, -.16f, 4.6f),
                new(-15.44f, -.16f, 11), new(-17.48f, -.16f, -8.4f), new(-17.48f, -.16f, 8.4f));
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 3 }, s.bladeSigns.Select(b => b.wall));
            Assert.AreEqual(27, s.buildingSeams.Count);
            Positions(s.bladeSigns.Select(b => b.at).ToArray(), new(-8.19791f, -.05f, 11.26f), new(-.036234f, -.05f, 11.26f),
                new(15.26f, -.05f, -.130922f), new(-26.06f, -.05f, 1.23034f));
            foreach (var sign in s.bladeSigns) Assert.Contains(sign, s.buildingSeams);
        }

        [Test] public void Coast_keeps_the_promenade_and_moorings()
        {
            var s = Build(District.Coast);
            Road(s, -20.46f, 3.6f, -12.86f, 53.26f, true);
            Walks(s, new(-17.31f, -12.26f), new(-17.31f, 32.26f), new(-48.56f, -13.96f), new(40.76f, -13.96f),
                new(-26.41f, -12.26f), new(-26.41f, 32.26f));
            Positions(s.lamps, new(-18.63f, 2.6f, -5.4f), new(-18.63f, 2.6f, 5.4f));
            Positions(s.lampSpots, new(-19.38f, -.16f, -5.4f), new(-19.38f, -.16f, 5.4f),
                new(-30.34f, -.03f, -13.08f), new(-11.94f, -.03f, -13.08f), new(6.46f, -.03f, -13.08f),
                new(24.86f, -.03f, -13.08f), new(-27.98f, -.05f, -4.5f));
            Boats(s, new[] { 70, 0 }, new(22.76f, -.3f, -25.26f), new(29.76f, -.3f, -29.26f));
        }

        [Test] public void Step_models_are_built_in_blender_and_used_across_venues()
        {
            foreach (var name in new[] { "step_lantern", "step_cafeset", "step_arch_post", "step_arch_bulb" })
            {
                var m = ModelFile.Get(name);
                Assert.IsNotNull(m, name);
                Assert.Greater(m.points.Length, 20, name);
            }
            foreach (var d in new[] { District.Harbor, District.Market, District.Coast })
            {
                var s = Build(d);
                for (int i = 0; i < 3; i++) Assert.IsFalse(s.steps[i].Empty, $"{d} step {i}");
            }
        }
    }
}
