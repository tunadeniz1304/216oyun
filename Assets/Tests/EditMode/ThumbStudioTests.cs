using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Look = Casino.Look;

namespace Casino.Tests
{
    /// Katalog resmi ve portre (#1154): büyük, kenarında hale yok, altında gölgesi var; yüz kareyi doldurur.
    public class ThumbStudioTests
    {
        static readonly Dictionary<string, Color32[]> taken = new();
        GameObject home; World before;

        [SetUp] public void Up() { before = World.I; home = new GameObject("Studio"); Game.Open(); }
        [TearDown] public void Down() { Object.DestroyImmediate(home); Game.Close(); World.I = before; }
        [OneTimeTearDown] public void Clear() => taken.Clear();

        Color32[] Take(string key)
        {
            if (taken.TryGetValue(key, out var p)) return p;
            var (cam, rt) = ThumbStudio.Rig(home.transform);
            var t = ThumbStudio.Take(Catalog.Get(key), cam, home.transform);
            Assert.AreEqual((512, 384), (t.width, t.height)); Assert.Greater(t.mipmapCount, 4, "küçülünce titrer"); Assert.AreEqual(TextureFormat.DXT5, t.format, "yer tutar");
            taken[key] = p = t.GetPixels32();
            cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
            return p;
        }
        static float Light(Color32 c) => (c.r * .3f + c.g * .6f + c.b * .1f) / 255;

        [TestCase("piano")] [TestCase("roulette")] [TestCase("sofa")]
        public void The_picture_stands_free_on_its_card(string key)
        {
            var p = Take(key); const int w = ThumbStudio.W, h = ThumbStudio.H;
            foreach (int i in new[] { 0, w - 1, (h - 1) * w, h * w - 1 }) Assert.AreEqual(0, p[i].a, "köşesi dolu");
            float solid = p.Count(c => c.a > 250) / (float)p.Length;
            Assert.Greater(solid, .08f, "eşya çok küçük"); Assert.Less(solid, .9f);
        }

        /// Koyu piyanonun kenarı kendi içinden parlak olamaz: eski açık gri zemin burada beyaz çizgi bırakıyordu.
        [Test] public void The_edge_has_no_light_halo()
        {
            var p = Take("piano"); const int w = ThumbStudio.W; int edge = 0, bright = 0;
            for (int y = 6; y < ThumbStudio.H - 6; y++)
                for (int x = 6; x < w - 6; x++)
                {
                    int i = y * w + x; if (p[i].a < 40 || p[i].a > 215) continue;
                    foreach (int d in new[] { 1, -1, w, -w })
                    {
                        if (p[i + d * 4].a < 250 || p[i - d * 3].a > 215) continue;
                        edge++; float inside = Enumerable.Range(1, 4).Max(k => Light(p[i + d * k])); if (Light(p[i]) > inside + .15f) bright++;
                        break;
                    }
                }
            Assert.Greater(edge, 200); Assert.Less(bright / (float)edge, .02f, $"{bright}/{edge} kenar pikseli parlak");
        }

        [Test] public void A_floor_item_has_a_soft_shadow_and_a_wall_item_has_none()
        {
            static int Shade(Color32[] p) => p.Count(c => c.a is > 20 and < 200 && c.r + c.g + c.b < 12);
            Assert.Greater(Shade(Take("sofa")), 2000);
            Assert.Less(Shade(Take("clock")), 200);
        }

        [Test] public void The_shadow_is_dark_under_the_item_and_fades_out()
        {
            ThumbStudio.FloorShade Under(float height)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube); var mesh = box.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(box);
                var s = new ThumbStudio.FloorShade(new Bounds(new Vector3(0, .5f, 0), Vector3.one)); s.Add(mesh, new Vector3(0, .5f + height, 0)); s.Soften(); return s;
            }
            var low = Under(0); var high = Under(.5f);
            Assert.Greater(low.At(0, 0), .6f); Assert.Greater(low.At(0, 0), low.At(.55f, 0)); Assert.Greater(low.At(.55f, 0), 0); Assert.AreEqual(0, low.At(3, 3));
            Assert.Greater(low.At(0, 0), high.At(0, 0), "yüksekteki parça daha açık iz bırakır"); Assert.Greater(high.At(0, 0), 0);
        }

        /// Eski kadraj 0,37-0,43 metreydi: yüz karenin ortasında küçücük kalıyordu.
        [TestCase("dealer_kerem")] [TestCase("guard_selin")] [TestCase("who_baron")] [TestCase("who_necmi")] [TestCase("guest_aylin")]
        public void The_portrait_is_a_head_and_shoulders(string figure)
        {
            var dice = Random.state; World.I = home.AddComponent<World>();
            try
            {
                var body = new GameObject("P").AddComponent<PersonBody>(); body.transform.SetParent(home.transform); body.Init(new Look { role = Role.Guest, figure = figure });
                var (middle, size) = Portraits.Frame(body);
                Assert.That(size, Is.InRange(.2f, .32f)); Assert.Less(size, .37f / 1.15f, "eskisinden yakın değil");
                float neck = body.head.position.y - body.transform.position.y;
                Assert.Less(middle - size, neck, "omuz görünmüyor"); Assert.Greater(middle, neck, "yüz ortada değil");
            }
            finally { Random.state = dice; }
        }

        [Test] public void Portraits_are_sharp_enough_for_the_event_card() => Assert.AreEqual(256, Portraits.N);

        [Test] public void FloorShade_Reset_clears_previous_shadow()
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mesh = box.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(box);
            var s = new ThumbStudio.FloorShade();
            s.Reset(new Bounds(new Vector3(0, .5f, 0), Vector3.one));
            s.Add(mesh, new Vector3(0, .5f, 0));
            s.Soften();
            Assert.Greater(s.At(0, 0), .6f);

            s.Reset(new Bounds(new Vector3(0, .5f, 0), Vector3.one));
            s.Soften();
            Assert.AreEqual(0f, s.At(0, 0), 1e-5f);
        }

        [Test] public void Studio_lights_reuse_restores_ambient_and_sun()
        {
            var beforeMode = UnityEngine.Rendering.RenderSettings.ambientMode;
            var beforeSky = UnityEngine.Rendering.RenderSettings.ambientSkyColor;
            using (var lights = new ThumbStudio.Lights(0, keepReusable: true))
            {
                Assert.AreEqual(beforeMode, UnityEngine.Rendering.RenderSettings.ambientMode);
                lights.Begin(32);
                Assert.AreEqual(UnityEngine.Rendering.AmbientMode.Trilight, UnityEngine.Rendering.RenderSettings.ambientMode);
                lights.End();
                Assert.AreEqual(beforeMode, UnityEngine.Rendering.RenderSettings.ambientMode);
                Assert.AreEqual(beforeSky, UnityEngine.Rendering.RenderSettings.ambientSkyColor);
            }
            Assert.AreEqual(beforeMode, UnityEngine.Rendering.RenderSettings.ambientMode);
        }

        [Test] public void AsyncGPUReadback_matches_ReadPixels_orientation()
        {
            if (!SystemInfo.supportsAsyncGPUReadback) Assert.Ignore("AsyncGPUReadback not supported in this environment");
            var (cam, rt) = ThumbStudio.Rig(home.transform);
            var def = Catalog.Get("piano");
            var d = Tycoon.VenueColours.Dress(def.NewData());
            var b = Catalog.Build(d);
            var root = new GameObject("Thumb"); root.transform.SetParent(home.transform); root.transform.position = ThumbStudio.At;
            Mats.Spawn("m", b.mesh, b.subs, root.transform);
            foreach (var (kind, mesh, subs, p) in b.partMeshes)
                if (!Tycoon.TableBets.IsLive(kind)) Mats.Spawn("p", mesh, subs, root.transform, p);

            var rot = Quaternion.Euler(30, 32, 0);
            Vector2 lo = Vector2.one * 99, hi = -lo; var inv = Quaternion.Inverse(rot);
            for (int i = 0; i < 8; i++)
            {
                var c = inv * (b.mesh.bounds.center + Vector3.Scale(b.mesh.bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                lo = Vector2.Min(lo, c); hi = Vector2.Max(hi, c);
            }
            var eye = rot * new Vector3((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, 0) - rot * Vector3.forward * 25;
            cam.transform.SetPositionAndRotation(ThumbStudio.At + eye, rot);
            cam.orthographicSize = Mathf.Max((hi.y - lo.y) / 2, (hi.x - lo.x) / 2 * ThumbStudio.H / ThumbStudio.W) * 1.1f;

            using (new ThumbStudio.Lights(rot.eulerAngles.y)) cam.Render();

            var syncTex = new Texture2D(ThumbStudio.W, ThumbStudio.H, TextureFormat.RGBA32, false);
            var old = RenderTexture.active; RenderTexture.active = rt;
            syncTex.ReadPixels(new Rect(0, 0, ThumbStudio.W, ThumbStudio.H), 0, 0, false);
            RenderTexture.active = old;

            var req = UnityEngine.Rendering.AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32);
            req.WaitForCompletion();
            Assert.IsFalse(req.hasError);

            var asyncTex = new Texture2D(ThumbStudio.W, ThumbStudio.H, TextureFormat.RGBA32, false);
            ThumbStudio.CopyReadback(req.GetData<Color32>(), asyncTex.GetPixelData<Color32>(0));

            var a = syncTex.GetPixelData<Color32>(0);
            var r = asyncTex.GetPixelData<Color32>(0);
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                if (Mathf.Abs(a[i].a - r[i].a) > 2) diff++;

            cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt);
            Object.DestroyImmediate(syncTex); Object.DestroyImmediate(asyncTex); Object.DestroyImmediate(root);
            Assert.Less(diff, 50, $"AsyncGPUReadback yönü ReadPixels ile uyuşmuyor ({diff} piksel fark)");
        }
    }
}
