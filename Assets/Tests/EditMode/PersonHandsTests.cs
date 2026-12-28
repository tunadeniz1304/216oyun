using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Hazır çizilmiş kişilerin elleri: düz bilek kesimi, Blender eli ve avuç yönleri.
    public class PersonHandsTests
    {
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd; Random.State dice;

        [SetUp] public void Up()
        {
            PersonCast.Off = false; Game.Close(); dice = Random.state; oldWorld = World.I; oldCrowd = Crowd.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            var g = Make.Day(new Staff());
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
        }

        [TearDown] public void Down()
        {
            PersonCast.Off = false; Game.Close(); Random.state = dice;
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        static Look LookFor(string figure, Role role = Role.Guest)
        {
            var l = Look.For(role);
            l.role = role; l.figure = figure; l.hair = Pal.Hair1; l.build = Build.Normal;
            l.style = Hair.Short; l.beard = false; l.mustache = false; l.glasses = false; l.hat = Hat.None; l.skirt = false;
            return l;
        }

        PersonBody Body(Look l)
        {
            var b = new GameObject("Body").AddComponent<PersonBody>();
            b.transform.SetParent(crowd.transform);
            b.Init(l); b.PoseAt(0f); return b;
        }

        static MeshRenderer HandRenderer(PersonBody b, bool left) =>
            b.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name == (left ? "HandL" : "HandR"));
        static Mesh HandMesh(PersonBody b, bool left) =>
            b.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == (left ? "HandL" : "HandR")).sharedMesh;

        [Test] public void Every_figure_has_a_flat_wrist_cut_ring()
        {
            foreach (var who in PersonCast.Everyone)
            {
                var p = PersonFigure.Get(who);
                Assert.IsNotNull(p, who);
                foreach (bool right in new[] { false, true })
                {
                    var ring = p.HandRing(right);
                    Assert.IsNotNull(ring, who);
                    Assert.Greater(ring.Length, 8, who + " bilek halkası yok");
                    var axis = p.HandAxis(right);
                    float lo = float.MaxValue, hi = float.MinValue;
                    foreach (var pt in ring)
                    {
                        float t = Vector3.Dot(pt, axis);
                        if (t < lo) lo = t; if (t > hi) hi = t;
                    }
                    Assert.Less(hi - lo, .002f, who + " kesim halkası eksen boyunca düz değil");
                }
            }
        }

        [Test] public void Generated_hand_is_one_mesh_with_boundary_only_at_wrist()
        {
            Assert.IsTrue(GameMode.HouseEdge, "House Edge açılmadı");
            var body = Body(LookFor("dealer_kerem"));
            var mesh = HandMesh(body, true);
            Assert.IsNotNull(mesh, "üretilen el ağı yok");
            Assert.AreEqual(1, mesh.subMeshCount, "el tek alt ağ olmalı");
            var verts = mesh.vertices; var tris = mesh.triangles;
            Assert.That(tris.Length / 3, Is.InRange(260, 420), "el üçgen sayısı");
            var adj = new List<int>[verts.Length]; for (int i = 0; i < adj.Length; i++) adj[i] = new List<int>();
            var edges = new Dictionary<long, int>();
            for (int t = 0; t < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                adj[a].Add(b); adj[b].Add(a); adj[b].Add(c); adj[c].Add(b); adj[c].Add(a); adj[a].Add(c);
                for (int k = 0; k < 3; k++)
                {
                    int u = tris[t + k], v = tris[t + (k + 1) % 3];
                    long key = u < v ? ((long)u << 32) | (uint)v : ((long)v << 32) | (uint)u;
                    edges.TryGetValue(key, out int n); edges[key] = n + 1;
                }
            }
            int comps = 0; var seen = new bool[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                if (seen[i]) continue; comps++; var st = new Stack<int>(); st.Push(i); seen[i] = true;
                while (st.Count > 0) { int v = st.Pop(); foreach (int n in adj[v]) if (!seen[n]) { seen[n] = true; st.Push(n); } }
            }
            Assert.AreEqual(1, comps, "el tek parça olmalı");
            float maxY = verts.Max(v => v.y), minY = verts.Min(v => v.y);
            int boundary = 0;
            foreach (var kv in edges)
            {
                if (kv.Value != 1) continue;
                boundary++;
                int u = (int)(kv.Key >> 32), v = (int)(kv.Key & 0xffffffff);
                Assert.Greater(verts[u].y, maxY - .002f, "sınır kenarı bilekte değil");
                Assert.Greater(verts[v].y, maxY - .002f, "sınır kenarı bilekte değil");
            }
            Assert.Greater(boundary, 2, "bilek sınır halkası yok");
            Assert.Less(minY, -.08f, "el boyu kısa");
        }

        [Test] public void Flat_hand_palm_faces_down_when_forearm_reaches_forward()
        {
            var body = Body(LookFor("dealer_kerem"));
            var left = HandRenderer(body, true); var right = HandRenderer(body, false);
            Assert.IsTrue(left.gameObject.activeInHierarchy && left.enabled, "sol el görünür");
            Assert.IsTrue(right.gameObject.activeInHierarchy && right.enabled, "sağ el görünür");
            Vector3 nL = left.transform.TransformDirection(Vector3.right), nR = right.transform.TransformDirection(Vector3.left);
            Assert.Greater(Vector3.Dot(nL, body.transform.right), .8f, "sarkan sol el avuç içi gövdeye bakmıyor");
            Assert.Greater(Vector3.Dot(nR, -body.transform.right), .8f, "sarkan sağ el avuç içi gövdeye bakmıyor");

            body.act = Act.PlayTable; body.askL = HandShape.Flat; body.askR = HandShape.Flat; body.PoseAt(1f);
            Assert.AreEqual(HandShape.Flat, body.handL, "düz sol el");
            Assert.AreEqual(HandShape.Flat, body.handR, "düz sağ el");
            nL = left.transform.TransformDirection(Vector3.right);
            nR = right.transform.TransformDirection(Vector3.left);
            Assert.Greater(Vector3.Dot(nL, Vector3.down), .8f, "masaya uzanan sol avuç aşağı bakmıyor");
            Assert.Greater(Vector3.Dot(nR, Vector3.down), .8f, "masaya uzanan sağ avuç aşağı bakmıyor");
            // Serve: garsonun sol eli tepsi için avuç yukarı
            var waiter = Body(LookFor("waiter_kadir", Role.Waiter));
            waiter.act = Act.Serve; waiter.PoseAt(2f);
            Assert.AreEqual(HandShape.Flat, waiter.handL, "tepsici sol el düz");
            var wl = HandRenderer(waiter, true);
            Assert.Greater(Vector3.Dot(wl.transform.TransformDirection(Vector3.right), Vector3.up), .8f, "tepsi tutan sol avuç yukarı bakmıyor");
        }

        [Test] public void Hand_length_stays_within_fist_ratio_for_every_figure()
        {
            int count = 0;
            foreach (var who in PersonCast.Everyone)
            {
                var p = PersonFigure.Get(who);
                Assert.IsNotNull(p, who);
                count++;
                foreach (bool right in new[] { false, true })
                {
                    var mesh = PersonHand.Get(p, HandShape.Relaxed, right);
                    Assert.IsNotNull(mesh, who + " el ağı yok");
                    float fist = p.FistLength(right);
                    Assert.Greater(fist, .02f, who + " yumruk boyu yok");
                    float ratio = -mesh.bounds.min.y / fist;
                    Assert.That(ratio, Is.InRange(.85f, 1.3f), $"{who} {(right ? "sağ" : "sol")} el/yumruk oranı {ratio:0.000}");
                    Assert.LessOrEqual(ratio, 1.2501f, who + " el boyu yumruğun 1.25 katından büyük");
                }
            }
            Assert.AreEqual(188, count, "figür sayısı");
        }

        [Test] public void Same_shape_and_fist_switch_reuses_the_same_mesh()
        {
            var body = Body(LookFor("dealer_kerem"));
            var skin = body.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var relaxedMesh = HandMesh(body, true); var relaxedTris = skin.sharedMesh.triangles.Length;
            body.askL = HandShape.Flat; body.askR = HandShape.Flat; body.PoseAt(0f);
            var flatMesh = HandMesh(body, true); Assert.IsNotNull(flatMesh);
            body.askL = HandShape.Fist; body.askR = HandShape.Fist; body.PoseAt(0f);
            Assert.AreEqual(HandShape.Fist, body.handL, "yumruk geri geldi");
            Assert.IsFalse(HandRenderer(body, true).gameObject.activeInHierarchy, "yumrukta üretilen el gizli");
            Assert.Greater(skin.sharedMesh.triangles.Length, relaxedTris, "yumruk üçgenleri geri geldi");
            body.askL = HandShape.Flat; body.askR = HandShape.Relaxed; body.PoseAt(0f);
            Assert.AreSame(flatMesh, HandMesh(body, true), "aynı biçim yeni Mesh üretmemeli");
            body.PoseAt(0f);
            Assert.AreSame(relaxedMesh, HandMesh(body, true), "doğal el ağı yeniden kullanılmalı");
        }
    }
}
