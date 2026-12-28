using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class CounterTests
    {
        [TearDown] public void Down() => Game.Close();

        [TestCase("bar", 1.6f, 4.8f, 8f)]
        [TestCase("tea", 1.2f, 1.8f, 2.4f)]
        [TestCase("cashier", 1.6f, 4.4f, 7f)]
        [TestCase("safe", 0f, 0f, 0f)]
        [TestCase("soba", 0f, 0f, 0f)]
        public void Counter_models(string type, float min, float mid, float max)
        {
            var def = Catalog.Get(type);
            foreach (float len in new[] { min, mid, max }.Distinct())
            {
                Game.Close();
                var d = def.NewData();
                d.len = len;
                if (type == "bar") d.seats = Mathf.FloorToInt(len / .5f);
                var old = Catalog.Build(d);
                var g = Make.Map();
                g.MoveIn(VenueDefs.Of(3).Make(), 0);
                var first = Catalog.Build(d);
                Assert.AreNotSame(old.mesh, first.mesh);
                Assert.AreEqual((old.footC, old.footS, old.maxSeats), (first.footC, first.footS, first.maxSeats));
                Assert.AreEqual(old.nav, first.nav);
                CollectionAssert.AreEqual(old.lights, first.lights);
                CollectionAssert.AreEqual(old.partMeshes.Select(p => p.kind), first.partMeshes.Select(p => p.kind));
                // Eski modda bar daha alçak, gişede yalnız çift numaralı pencereler dolu.
                var seats = old.seats.Where(p => p.kind != SeatKind.Cashier).ToArray();
                if (type == "bar")
                    for (int i = 0; i < seats.Length - 1; i++) seats[i].height = Shapes.BarSeat + .01f;
                CollectionAssert.AreEqual(seats, first.seats.Where(p => p.kind != SeatKind.Cashier));
                if (type == "cashier")
                    CollectionAssert.AreEqual(seats.Select(p => new SeatSpec { pos = new Vector3(p.pos.x, 0, .42f), yaw = 180, kind = SeatKind.Cashier }),
                        first.seats.Where(p => p.kind == SeatKind.Cashier));

                var limit = old.mesh.bounds;
                if (type == "bar") limit.Encapsulate(Vector3.up * (Shapes.BarTop + Shapes.BeerTapHandleTopY));
                limit.Expand(.06f);
                for (d.colA = 0; d.colA < (def.a?.options.Length ?? 1); d.colA++)
                    for (d.colB = 0; d.colB < (def.b?.options.Length ?? 1); d.colB++)
                    {
                        var b = Catalog.Build(d);
                        Assert.LessOrEqual((b.mesh.triangles.Length + b.partMeshes.Sum(p => p.mesh.triangles.Length)) / 3, 9210, d.ShapeKey);
                        var box = b.mesh.bounds;
                        foreach (var p in b.partMeshes)
                        {
                            box.Encapsulate(p.pos + p.mesh.bounds.min);
                            box.Encapsulate(p.pos + p.mesh.bounds.max);
                        }
                        Assert.IsTrue(limit.Contains(box.min) && limit.Contains(box.max), d.ShapeKey);
                        Assert.AreEqual(0, box.min.y, .005f);
                        if (def.a != null) CollectionAssert.Contains(b.mesh.uv, Palette.UV(def.a.options[d.colA]));
                        if (def.b != null) CollectionAssert.Contains(b.mesh.uv, Palette.UV(def.b.options[d.colB]));
                    }
                Game.Close();
                d.colA = d.colB = 0;
                Assert.AreSame(old.mesh, Catalog.Build(d).mesh);
            }
        }

        [Test] public void Counter_details()
        {
            Game.Open();
            bool Has(Mesh m, Pal colour, System.Func<Vector3, bool> at)
            {
                var uv = m.uv;
                return m.vertices.Where((p, i) => uv[i] == Palette.UV(colour)).Any(at);
            }
            var safe = Catalog.Build(Catalog.Get("safe").NewData()).mesh;
            Assert.IsTrue(Has(safe, Pal.White, p => p.y > .85f && p.z < -.34f));
            var d = Catalog.Get("tea").NewData();
            d.len = 1.2f;
            var tea = Catalog.Build(d);
            Assert.IsTrue(Has(tea.mesh, Pal.Steel, p => Mathf.Abs(p.x) < .1f && p.y > 1 && p.z < -.25f));
            Assert.IsTrue(Has(tea.mesh, Pal.Zinc, p => p.z > .25f && p.y > 1.3f));
            CollectionAssert.AreEqual(Enumerable.Range(0, TeaService.TrayCapacity).Select(TeaService.CupPart),
                tea.partMeshes.Select(p => p.kind));
        }
    }
}
