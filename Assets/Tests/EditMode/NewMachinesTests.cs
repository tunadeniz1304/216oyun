using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Slot, video poker ve şans çarkının yeni modeli (#998).
    public class NewMachinesTests
    {
        [SetUp] public void Up() => Game.Close();
        [TearDown] public void Down() => Game.Close();

        static ItemData D(string type, int id = 0) { var d = Catalog.Get(type).NewData(); d.id = id; return d; }
        static int Triangles(Built b) => (b.mesh.triangles.Length + b.partMeshes.Sum(p => p.mesh.triangles.Length)) / 3;

        [Test] public void Video_poker_has_three_looks_and_one_keeps_the_card_fan()
        {
            Game.Open();
            var high = Enumerable.Range(1, 3).ToDictionary(i => i % 3, i => Catalog.Build(D("videopoker", i)).mesh.bounds.max.y);
            Assert.Greater(high.Values.Max(), 1.85f, "yelpaze");
            Assert.AreEqual(1, high.Values.Count(h => h > 1.8f), "yelpaze yalnız birinde");
            Assert.Less(Catalog.Build(D("videopoker")).mesh.bounds.max.y, 1.8f, "dükkânda yeni gövde");
        }

        /// Ekranın camı açık: gövdenin hiçbir parçası önüne geçmez, dört yanını çerçeve sarar.
        [TestCase("slot")] [TestCase("videopoker")] public void The_screen_is_clear_and_framed(string type)
        {
            Game.Open();
            var f = ScreenArt.Frame(type);
            for (int id = 0; id < 4; id++)
            {
                var b = Catalog.Build(D(type, id));
                float x0 = type == "slot" ? b.seats[0].pos.x : 0, z0 = type == "slot" ? .25f : 0;
                bool[] side = new bool[4];
                foreach (var p in b.mesh.vertices)
                {
                    var q = Quaternion.Inverse(f.Rot) * (p - new Vector3(x0, 0, z0) - f.at);
                    if (Mathf.Abs(q.x) < f.w / 2 - .01f && Mathf.Abs(q.y) < f.h / 2 - .01f && q.z is < 0 and > -.12f) Assert.Fail($"{type} {id}: ekranın önünde parça var {q}");
                    if (Mathf.Abs(q.z) > .03f) continue;
                    if (Mathf.Abs(q.y) < f.h / 2 + .03f) { side[0] |= q.x > f.w / 2 && q.x < f.w / 2 + .03f; side[1] |= q.x < -f.w / 2 && q.x > -f.w / 2 - .03f; }
                    if (Mathf.Abs(q.x) < f.w / 2 + .03f) { side[2] |= q.y > f.h / 2 && q.y < f.h / 2 + .03f; side[3] |= q.y < -f.h / 2 && q.y > -f.h / 2 - .03f; }
                }
                Assert.IsTrue(side.All(s => s), $"{type} {id}: çerçeve {string.Join(",", side)}");
            }
        }

        /// Çarkın masası, tabureleri, bahis kutuları ve dönen parçası eski yerinde durur.
        [Test] public void The_wheel_keeps_its_table_and_stools()
        {
            var old = Catalog.Build(D("fortune")); Game.Open(); var now = Catalog.Build(D("fortune"));
            CollectionAssert.AreEqual(old.seats, now.seats);
            Assert.AreEqual((old.footC, old.footS, old.height, old.layout, old.bank), (now.footC, now.footS, now.height, now.layout, now.bank));
            Vector3 At(Built b, string kind) => b.partMeshes.Find(p => p.kind == kind).pos;
            foreach (var kind in new[] { FortuneWheel.Part, FortuneWheel.SliceGlow, FortuneWheel.BoxGlow }) Assert.AreEqual(At(old, kind), At(now, kind), kind);
            Assert.AreNotEqual(old.mesh.vertexCount, now.mesh.vertexCount);
        }

        /// Çark dönerken ayaklara ve ibreye girmez, durunca dilimler yine yukarıdan sayılır.
        [Test] public void The_wheel_turns_free()
        {
            Game.Open(); var b = Catalog.Build(D("fortune")); var w = b.partMeshes.Find(p => p.kind == FortuneWheel.Part);
            var size = w.mesh.bounds;
            Assert.Less(size.center.magnitude, .06f, "ortasından döner");
            Assert.Greater(w.pos.y + size.min.y, .5f, "yere değmez");
            Assert.LessOrEqual(w.pos.z + size.max.z, b.footC.y + b.footS.y / 2 + .001f);
        }

        [Test] public void Every_machine_stays_light_and_inside_its_place()
        {
            Game.Open();
            foreach (var d in Enumerable.Range(0, 4).SelectMany(i => new[] { D("slot", i), D("videopoker", i), D("fortune", i) }))
            {
                var b = Catalog.Build(d); Assert.LessOrEqual(Triangles(b), 9210, d.type + " " + d.id);
                Assert.AreEqual(0, b.mesh.bounds.min.y, .002f, d.type);
                Assert.LessOrEqual(b.mesh.bounds.max.z, b.footC.y + b.footS.y / 2 + .001f, d.type);
            }
        }

        /// Eski modların modeli hazır dosya kullanmaz, aynı kalır.
        [Test] public void Old_modes_keep_their_machines()
        {
            foreach (var type in new[] { "slot", "videopoker", "fortune" })
            {
                int a = Triangles(Catalog.Build(D(type, 2))); Game.Open(); int now = Triangles(Catalog.Build(D(type, 2))); Game.Close();
                Assert.AreNotEqual(a, now, type); Assert.AreEqual(a, Triangles(Catalog.Build(D(type, 2))), type);
            }
        }
    }
}
