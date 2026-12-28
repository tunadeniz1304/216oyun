using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class CarShapesTests
    {
        GameObject root;
        Random.State state;

        [SetUp] public void Up()
        {
            Game.Close();
            state = Random.state;
            root = new GameObject("Cars");
        }

        [TearDown] public void Down()
        {
            Object.DestroyImmediate(root);
            Game.Close();
            Random.state = state;
        }

        [Test] public void Each_body_has_lights_four_grounded_wheels_and_a_shared_mesh()
        {
            foreach (CarKind kind in System.Enum.GetValues(typeof(CarKind)))
            {
                var size = CarShapes.Size(kind);
                Mesh cached = null;
                for (int pass = 0; pass < 2; pass++)
                {
                    int wheels = 0;
                    var before = Random.state;
                    CarShapes.Shape(root.transform, kind, Pal.Navy, (part, wheel) =>
                    {
                        var mesh = part.GetComponent<MeshFilter>().sharedMesh;
                        var renderer = part.GetComponent<MeshRenderer>();
                        if (wheel)
                        {
                            wheels++;
                            Assert.AreEqual("wheel", part.name);
                            Assert.AreEqual(CarShapes.Ground, renderer.bounds.min.y, .001f);
                            Assert.AreEqual(size.radius, renderer.bounds.extents.y, .001f);
                            return;
                        }
                        if (pass == 0) cached = mesh;
                        else Assert.AreSame(cached, mesh);
                        Assert.AreEqual(size.length, mesh.bounds.size.z, .001f);
                        Assert.LessOrEqual(mesh.vertexCount, kind == CarKind.Bus ? 2000 : 1500);
                        CollectionAssert.Contains(renderer.sharedMaterials, Mats.Of(Sub.Glow));
                    });
                    Assert.AreEqual(4, wheels);
                    Assert.AreEqual(before, Random.state);
                }
                var kit = new MeshKit();
                CarShapes.Parked(kit, kind, Pal.Teal);
                var parked = kit.ToMesh("Parked", out _);
                try
                {
                    Assert.LessOrEqual(parked.vertexCount, 700);
                    Assert.AreEqual(0, parked.bounds.min.y, .001f);
                    Assert.AreEqual(size.length, parked.bounds.size.z, .001f);
                }
                finally { Object.DestroyImmediate(parked); }
            }
        }

        [Test] public void Fleets_are_local_and_do_not_draw_random_numbers()
        {
            var before = Random.state;
            foreach (var venue in VenueDefs.All)
            {
                var d = venue.district;
                var moving = Enumerable.Range(0, 12).Select(i => CarShapes.Pick(d, i).kind).Distinct().ToArray();
                var parked = Enumerable.Range(0, 12).Select(i => CarShapes.Pick(d, i, parked: true).kind).Distinct().ToArray();
                Assert.That(moving.Length, Is.InRange(2, 3));
                Assert.That(parked.Length, Is.InRange(2, 3));
                CollectionAssert.Contains(moving, CarKind.Taxi);
                CollectionAssert.DoesNotContain(parked, CarKind.Bus);
                Assert.AreEqual(d == District.Harbor, moving.Contains(CarKind.Bus));
            }
            Assert.AreEqual(CarKind.Coupe, CarShapes.Pick(District.Market, 0, vip: true).kind);
            Assert.AreEqual(CarKind.Luxury, CarShapes.Pick(District.Coast, 0, vip: true).kind);
            Assert.AreEqual(before, Random.state);
        }

        [Test] public void Bus_disappears_before_its_bumper_reaches_the_water()
        {
            float length = CarShapes.Size(CarKind.Bus).length;
            const float min = -12, max = 23;
            for (float z = max - 5; z > Street.CarEndZ(min, true); z -= .05f)
                Assert.GreaterOrEqual(z - length * Street.CarScale(z, min, max, length) / 2, min);
        }

        [Test] public void Legacy_taxi_keeps_its_original_body()
        {
            Assert.IsFalse(GameMode.HouseEdge);
            Street.Shape(root.transform, Pal.Cream, (_, _) => { });
            Assert.AreEqual(2292, root.transform.Find("Body").GetComponent<MeshFilter>().sharedMesh.vertexCount);
        }

        [Test] public void Limo_stays_on_the_road_waits_at_the_door_and_leaves()
        {
            var previous = World.I;
            var world = World.I = new GameObject("TestWorld").AddComponent<World>();
            try
            {
                world.data = VenueDefs.All.First(v => v.district == District.Coast).hall();
                var site = new Site(world.data.room);
                SurroundingShapes.Build(District.Coast, site);
                var m = Resources.Load<Material>("Mats/Backdrop");
                var life = StreetLife.Of(root, site, m, m, Resources.Load<Material>("Mats/Glow"), new Transform[4]);
                life.WhaleCar();
                life.Step(.05f);
                Assert.AreEqual(2, life.Cars);
                var limo = root.transform.GetChild(root.transform.childCount - 1);
                Assert.AreEqual(CarShapes.Size(CarKind.Limo).length, limo.Find("Body").GetComponent<MeshFilter>().sharedMesh.bounds.size.z, .001f);
                var wheels = limo.Find("wheel");
                var start = wheels.localRotation;
                float stopped = 0;
                bool turned = false, left = false;
                for (int i = 0; i < 900 && limo; i++)
                {
                    life.Step(.05f);
                    if (!limo) break;
                    if (i == 1) Assert.Greater(Quaternion.Angle(start, wheels.localRotation), 1);
                    if (limo.forward.z < -.9f) turned = true;
                    if (turned && Mathf.Abs(limo.position.z + 3) < .01f && limo.GetComponent<EngineSound>().Speed == 0) stopped += .05f;
                    if (stopped > 3 && limo.position.z > 0) left = true;
                    Bounds? first = null;
                    foreach (Transform car in root.transform)
                    {
                        if (car.name != "Car") continue;
                        var bounds = car.Find("Body").GetComponent<MeshRenderer>().bounds;
                        foreach (Transform part in car)
                            if (part.name == "wheel") bounds.Encapsulate(part.GetComponent<MeshRenderer>().bounds);
                        // Dönüşte en çok tamponu bordürün üstünden geçer.
                        Assert.GreaterOrEqual(bounds.min.x, site.road.x - site.road.wide / 2 - .35f);
                        Assert.LessOrEqual(bounds.max.x, site.road.x + site.road.wide / 2 + .35f);
                        Assert.GreaterOrEqual(bounds.min.z, site.road.z0 - .001f);
                        Assert.LessOrEqual(bounds.max.z, site.road.z1 + .001f);
                        if (first.HasValue) Assert.IsFalse(first.Value.Intersects(bounds));
                        first = bounds;
                    }
                }
                Assert.That(stopped, Is.InRange(3.4f, 3.65f));
                Assert.IsTrue(left);
                Assert.IsFalse(limo);
            }
            finally
            {
                Object.DestroyImmediate(world.gameObject);
                World.I = previous;
            }
        }
    }
}
