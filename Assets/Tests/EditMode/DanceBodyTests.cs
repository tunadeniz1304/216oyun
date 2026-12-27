using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Hazır çizilmiş kişiler dans ederken (#767): kol gövdeye, eteğe ve başa girmez, basan ayak kaymaz ve yere girmez, DJ'in elleri pikaplardadır.
    public class DanceBodyTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; Random.State dice; Mesh baked;

        [SetUp] public void Up()
        {
            PersonCast.Off = false; Game.Close(); dice = Random.state; (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            var g = Make.Day(new Staff());
            world.data = g.Venue.hall; Random.InitState(17); baked = new Mesh();
        }
        [TearDown] public void Down()
        {
            Game.Close(); Random.state = dice;
            Object.DestroyImmediate(baked); Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        internal static string[] Guests => new[] { "local", "tourist", "gambler", "whale", "vip", "guest" }.SelectMany(PersonCast.Pool).Distinct().ToArray();

        PersonBody Body(string figure)
        {
            var l = Look.For(Role.Guest); l.figure = figure; l.role = Role.Guest;
            var b = new GameObject(figure).AddComponent<PersonBody>();
            b.transform.SetParent(crowd.transform); b.Init(l); b.act = Act.Look; b.PoseAt(0); return b;
        }

        /// Bir bedenin ağı: hangi nokta gövdede, başta, ön kolda ya da ayakta.
        class Probe
        {
            const int Turn = 24; const float Slice = .02f, Ground = Shapes.DancePadTop;
            readonly PersonBody body; readonly SkinnedMeshRenderer skin; readonly Mesh mesh; readonly List<Vector3> v = new(), h = new();
            int[] bone; Mesh known; readonly float[,] far = new float[80, Turn]; readonly Vector2[] mid = new Vector2[80]; readonly int[] n = new int[80];
            public float trunk, head, low; public readonly Vector3[] sole = new Vector3[2]; public readonly float[] foot = new float[2];
            readonly List<int>[] under = { new(), new() };
            public readonly float[] slide = new float[2];
            public Probe(PersonBody b, Mesh m) { body = b; mesh = m; skin = b.GetComponentInChildren<SkinnedMeshRenderer>(); }

            void Read()
            {
                if (known != skin.sharedMesh)
                {
                    known = skin.sharedMesh; under[0].Clear(); under[1].Clear();
                    bone = known.boneWeights.Select(w => w.weight0 >= w.weight1 && w.weight0 >= w.weight2 && w.weight0 >= w.weight3 ? w.boneIndex0 : w.weight1 >= w.weight2 && w.weight1 >= w.weight3 ? w.boneIndex1 : w.weight2 >= w.weight3 ? w.boneIndex2 : w.boneIndex3).ToArray();
                }
                skin.BakeMesh(mesh, true); mesh.GetVertices(v);
                var to = body.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                for (int i = 0; i < v.Count; i++) v[i] = to.MultiplyPoint3x4(v[i]);
            }

            float Deep(Func<int, bool> of)
            {
                Array.Clear(far, 0, far.Length); Array.Clear(mid, 0, 80); Array.Clear(n, 0, 80);
                int S(float y) => Mathf.Clamp((int)(y / Slice), 0, 79);
                int A(Vector2 d) => (int)((Mathf.Atan2(d.y, d.x) / Mathf.PI + 1) * .5f * Turn) % Turn;
                for (int i = 0; i < v.Count; i++) if (of(bone[i])) { int s = S(v[i].y); mid[s] += new Vector2(v[i].x, v[i].z); n[s]++; }
                for (int s = 0; s < 80; s++) if (n[s] > 0) mid[s] /= n[s];
                for (int i = 0; i < v.Count; i++) if (of(bone[i])) { int s = S(v[i].y); var d = new Vector2(v[i].x, v[i].z) - mid[s]; int a = A(d); far[s, a] = Mathf.Max(far[s, a], d.magnitude); }
                float most = 0;
                void Try(Vector3 p) { int s = S(p.y); if (n[s] < 8) return; var d = new Vector2(p.x, p.z) - mid[s]; most = Mathf.Max(most, far[s, A(d)] - d.magnitude); }
                for (int i = 0; i < v.Count; i++) if (bone[i] is 5 or 6) Try(v[i]);
                foreach (var name in new[] { "HandL", "HandR" })
                    foreach (var f in body.GetComponentsInChildren<MeshFilter>()) if (f.name == name) { f.sharedMesh.GetVertices(h); var to = body.transform.worldToLocalMatrix * f.transform.localToWorldMatrix; foreach (var p in h) Try(to.MultiplyPoint3x4(p)); }
                return most;
            }

            public void Take(bool arms = true)
            {
                Read(); low = float.MaxValue;
                for (int e = 0; e < 2; e++)
                {
                    // bir önceki karede yere basan noktalar bu karede ne kadar kaydı
                    slide[e] = 0; var was = sole[e]; bool had = under[e].Count > 0; float floor = float.MaxValue;
                    if (had) { var now = Vector3.zero; foreach (int i in under[e]) now += v[i]; now /= under[e].Count; if (now.y < Ground + .012f && was.y < Ground + .012f) slide[e] = new Vector2(now.x - was.x, now.z - was.z).magnitude; }
                    for (int i = 0; i < v.Count; i++) if (bone[i] == 9 + e) floor = Mathf.Min(floor, v[i].y);
                    under[e].Clear(); sole[e] = Vector3.zero;
                    for (int i = 0; i < v.Count; i++) if (bone[i] == 9 + e && v[i].y < floor + .006f) { under[e].Add(i); sole[e] += v[i]; }
                    sole[e] /= under[e].Count; foot[e] = floor; low = Mathf.Min(low, floor);
                }
                if (arms) { trunk = Deep(b => b is 0 or 1 or 7 or 8 or 9 or 10); head = Deep(b => b == 2); }
            }
        }

        [Test] public void The_probe_sees_an_arm_inside_the_body()
        {
            var b = Body("guest_ece"); var p = new Probe(b, baked);
            p.Take(); float idle = p.trunk;
            var sh = b.transform.Find("Rig/Hips/Torso/ShL"); sh.localRotation = Quaternion.Euler(0, 0, 25);
            p.Take();
            Assert.Less(idle, .012f); Assert.Greater(p.trunk, .03f);
        }

        // ---------- dansçı ----------
        /// Boyu, kilosu ve şapkası birbirinden en farklı olanlar; hepsinin ölçüsü Report'ta.
        [Test] public void Every_body_dances_on_its_feet_without_touching_itself([Values("regular", "whale_sait", "gambler_kadir", "gambler_rifat", "local_veysel", "local_dursun", "tourist_lale", "tourist_pelin", "guest_ece")] string who)
        {
            var b = Body(who); var d = DanceMove.Of(b, () => true, 0); var p = new Probe(b, baked); float slid = 0;
            p.Take(); float idle = Mathf.Max(.015f, p.trunk + .002f); // göbeği geniş olanın eli boş dururken de hırkasına değer
            for (int i = 0; i < 400; i++)
            {
                b.PoseAt(i * .05f); d.Step(.05f); p.Take(i % 4 == 0);
                Assert.Less(p.trunk, i < 10 ? idle : .015f, $"{i * .05f:0.0} sn: kol gövdede"); Assert.Less(p.head, .01f, $"{i * .05f:0.0} sn: kol başta");
                if (i < 20) continue; // piste çıkıyor
                Assert.That(p.low, Is.InRange(Shapes.DancePadTop - .01f, Shapes.DancePadTop + .006f), $"{i * .05f:0.0} sn: basan ayak pistin üstünde");
                slid += p.slide[0] + p.slide[1];
            }
            Assert.Less(slid / 19, .03f, "basan ayak yerinde kalır (metre/saniye)");
        }

        [Test] public void The_phone_goes_away_and_the_glass_stays_in_the_hand()
        {
            var b = Body("guest_ece"); var d = DanceMove.Of(b, () => true, 1);
            b.GiveGlass(1000); var hand = b.transform.Find("Rig/Hips/Torso/ShL/ElL");
            for (int i = 0; i < 400; i++)
            {
                b.PoseAt(i * .05f); d.Step(.05f);
                Assert.Less((hand.TransformPoint(new Vector3(0, -.175f, .012f)) - b.GlassAt).magnitude, .1f, "bardak elde");
            }
            b.DropGlass();
            for (int i = 400; i < 2400; i++) { b.PoseAt(i * .05f); d.Step(.05f); Assert.IsFalse(b.GetComponentsInChildren<Transform>().Any(t => t.name.Contains("Phone")), "dans ederken telefon görünmez"); }
        }

        [Test] public void Old_bodies_dance_as_before()
        {
            PersonCast.Off = true;
            var b = Body(null); var d = DanceMove.Of(b, () => true, 0); PersonCast.Off = false;
            for (int i = 0; i < 40; i++) { b.PoseAt(i * .05f); d.Step(.05f); }
            Assert.IsFalse(b.dancing); Assert.AreEqual(0, b.transform.Find("Rig/Hips").localPosition.x, 1e-4f, "kalça yana kaymaz");
            Assert.Less(b.transform.Find("Rig/Hips").localPosition.y, .42f, "piste yükselmez");
        }

        // ---------- DJ ----------
        [Test] public void The_DJ_keeps_both_hands_on_the_decks()
        {
            var booth = new GameObject("Booth").transform; booth.SetParent(world.transform); booth.SetPositionAndRotation(new Vector3(2, 0, 3), Quaternion.Euler(0, 90, 0));
            var b = Body("dj_baris"); b.transform.SetParent(booth, false); b.transform.localPosition = Shapes.DJSpot; b.transform.localRotation = Quaternion.Euler(0, 180, 0); b.act = Act.Idle;
            var d = DanceMove.Of(b, () => true, 0, true); int up = 0;
            Vector3 Hand(string side) => booth.InverseTransformPoint(b.transform.Find($"Rig/Hips/Torso/Sh{side}/El{side}").TransformPoint(new Vector3(0, -.175f, .012f)));
            for (int i = 0; i < 1200; i++)
            {
                b.PoseAt(i * .05f); d.Step(.05f); if (i < 20) continue;
                Vector3 l = Hand("L"), r = Hand("R");
                Assert.That(l.y, Is.InRange(Shapes.Platter.y + .01f, Shapes.Platter.y + .08f), $"{i * .05f:0.0} sn: sol el masanın üstünde");
                Assert.IsTrue(l.x > -.05f && l.z < -.2f, $"{i * .05f:0.0} sn: sol el pikapla mikser arasında {l}");
                Assert.Greater(r.y, Shapes.Platter.y + .01f, $"{i * .05f:0.0} sn: sağ el masanın içinde");
                if (Mathf.Repeat((i + 1) * .05f, 11) is > 4.9f and < 9.4f) { if (r.y > Shapes.Platter.y + .2f) up++; continue; } // kolunu kaldırıp indiriyor
                Assert.Less(new Vector2(r.x + Shapes.Platter.x, r.z - Shapes.Platter.z).magnitude, .165f, $"{i * .05f:0.0} sn: sağ el plağın dışında {r}");
            }
            Assert.That(up, Is.InRange(200, 600), "ara ara kolunu kaldırır");
        }

        [Test, Explicit] public void Report()
        {
            var s = new StringBuilder("\nDANSOLCU kişi | figür | gövde cm | baş cm | kayma cm/sn | en çok kayma cm/kare | en alçak cm | en yüksek basan cm\n");
            foreach (var who in Guests)
            {
                var b = Body(who); var d = DanceMove.Of(b, () => true, 0); var p = new Probe(b, baked);
                for (int f = 0; f < DanceMove.Figures; f++)
                {
                    float trunk = 0, head = 0, slid = 0, jump = 0, low = 1, high = -1; float when = 0;
                    for (int i = 0; i < 100; i++)
                    {
                        b.PoseAt((f * 100 + i) * .05f); d.Step(.05f);
                        if (i == 0 && f == 0) continue;
                        p.Take(i % 3 == 0);
                        if (p.trunk > trunk) (trunk, when) = (p.trunk, i * .05f); head = Mathf.Max(head, p.head);
                        foreach (var x in p.slide) { slid += x; jump = Mathf.Max(jump, x); }
                        low = Mathf.Min(low, p.low); high = Mathf.Max(high, p.low);
                    }
                    s.AppendLine($"DANSOLCU {who} | {f} | {trunk * 100:0.0} @{when:0.0} | {head * 100:0.0} | {slid * 100 / 5:0.0} | {jump * 100:0.0} | {low * 100:0.0} | {high * 100:0.0}");
                }
                Object.DestroyImmediate(b.gameObject);
            }
            System.IO.Directory.CreateDirectory("Builds"); System.IO.File.WriteAllText("Builds/dance_measure.txt", s.ToString());
        }
    }
}
