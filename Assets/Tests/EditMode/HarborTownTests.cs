using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Liman ada değildir (#1170): deniz yalnız ön kenarda, yapılar her açıda yerinde, yayalar yolun ucunda küçülmez.
    public class HarborTownTests
    {
        World oldWorld, world; GameObject root;
        [SetUp] public void Up() { Game.Close(); oldWorld = World.I; world = World.I = new GameObject("TestWorld").AddComponent<World>(); world.data = VenueDefs.Of(1).hall(); }
        [TearDown] public void Down() { Game.Close(); if (root) Object.DestroyImmediate(root); Object.DestroyImmediate(world.gameObject); World.I = oldWorld; }

        static Site Harbor(float more = 0) { var r = VenueDefs.Of(1).hall().room; var s = new Site(new RoomData { w = r.w + more, d = r.d + more, look = r.look }); SurroundingShapes.Build(District.Harbor, s); return s; }
        static Vector3[] Points(MeshKit k) => k.Empty ? new Vector3[0] : k.ToMesh("test", out _).vertices;

        [Test] public void Sea_is_only_in_front([Values(0, 9)] int more)
        {
            var s = Harbor(more); float edge = s.front - 1.6f;
            root = new GameObject("Ground"); root.AddComponent<MeshCollider>().sharedMesh = s.ground.ToMesh("ground", out _);
            Physics.SyncTransforms();
            float road = s.harborRoad;
            for (float x = -90; x <= 90; x += 4.3f)
                for (float z = edge - 20; z <= 90; z += 4.3f)
                {
                    if (new Vector2(x, z).magnitude > 95 || Mathf.Abs(z - edge) < 1 || Mathf.Abs(x - road) < 2) continue; // yolun kendisini Street çizer
                    if (x > s.left - 1 && x < s.right + 1 && z > s.front - 1 && z < s.back + 1) continue; // bina
                    bool land = Physics.Raycast(new Vector3(x, 9, z), Vector3.down, 9.5f);
                    Assert.AreEqual(z > edge, land, $"({x:0.0}, {z:0.0})");
                }
            foreach (var (_, at, _) in s.boats) Assert.Less(at.z, edge, "tekne karada");
        }

        [Test] public void Buildings_stand_on_every_land_side_and_never_hide()
        {
            var s = Harbor();
            Assert.IsTrue(s.open);
            foreach (int wall in new[] { 0, 1, 3 }) Assert.Greater(Points(s.tall[wall]).Max(p => new Vector2(p.x, p.z).magnitude), 80, "yan " + wall);
            // yapıların içinde yük kalmaz: eskiden bina gizlenince altından konteyner çıkıyordu
            var walls = Points(s.tall[0]).Where(p => p.z > s.back + 5 && p.z < s.back + 11 && p.x < s.right).ToArray();
            float x0 = walls.Min(p => p.x), x1 = walls.Max(p => p.x);
            Assert.IsFalse(Points(s.props).Any(p => p.y > .5f && p.x > x0 + 1 && p.x < x1 - 1 && p.z > s.back + 6.5f && p.z < s.back + 10), "deponun içinde eşya var");
        }

        [Test] public void Walkers_keep_their_height_and_fade_at_the_ends()
        {
            var s = Harbor(); root = new GameObject("Around"); var m = Resources.Load<Material>("Mats/Backdrop");
            var life = StreetLife.Of(root, s, m, m, Resources.Load<Material>("Mats/Glow"), new Transform[4]);
            var people = root.GetComponentsInChildren<PersonBody>(true); var size = people.Select(p => p.transform.localScale.x).ToArray();
            float faintest = 1;
            for (int i = 0; i < 900; i++)
            {
                life.Step(.05f);
                for (int p = 0; p < people.Length; p++)
                {
                    Assert.AreEqual(size[p], people[p].transform.localScale.x, .001f, "boyu değişti");
                    foreach (var r in people[p].GetComponentsInChildren<Renderer>())
                        if (r.sharedMaterial.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")) faintest = Mathf.Min(faintest, r.sharedMaterial.GetColor("_BaseColor").a);
                }
            }
            Assert.Less(faintest, .1f, "uçta saydamlaşmıyor");
        }
    }
}
