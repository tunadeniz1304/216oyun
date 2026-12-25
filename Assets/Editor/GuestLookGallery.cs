using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kasketli müşteriler ve elde taşınan içki bardağı (#648): yakından, sonra dolu salonda oyun uzaklığından. Resimler Builds/guest_*.png.
    public static class GuestLookGallery
    {
        static Game G => Game.I;
        static readonly Vector3 Far = new(300, 0, 300);

        [MenuItem("Casino/Kasket ve Bardak Galerisi")]
        public static void Run() => PlayGallery.Run("KASKET", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); G.Core.seed = 648; G.Set(Stat.Cash, 90000, "Test"); yield return 5;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            if (G.Find<Staff>().All.All(w => w.Role != Role.Waiter)) Check(G.Find<Staff>().ForceHire(Role.Waiter) != null, "garson işe alınamadı");
            yield return 40;

            // kasketler: önden, arkadan ve tepeden
            foreach (var (name, yaw, pitch) in new[] { ("front", 0f, 35f), ("back", 180f, 35f), ("top", 150f, 70f) })
                Studio("caps_" + name, yaw, pitch, .98f, new Vector3(0, 1.1f, 0), 6, Capped);
            // bardaklar: üç renk elde, sonra garsonun tepsisi
            Studio("glass", 25, 30, .42f, new Vector3(0, .8f, .15f), 3, i => Holding(i));
            Studio("tray", 0, 35, .3f, new Vector3(-.12f, .75f, .2f), 1, _ => Body(Look.For(Role.Waiter)));

            Root.style.display = DisplayStyle.None;
            G.Set(Stat.Reputation, 100, "Test"); G.Find<Events>().Data.waiting.Clear(); G.Find<CityNights>().Data.holiday = G.Night;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Sim.Speed = 3;
            while (G.Clock < 25 && G.Phase == Phase.Night) yield return 1;
            Sim.Speed = 1;
            foreach (var a in Crowd.I.all) if (a.role == Role.Guest) a.body.GiveGlass(60, Mathf.Abs(a.GetHashCode()) % 3);
            IsoCamera.I.Frame(); yield return 60;
            Shot("guest_hall");
            var full = World.I.items.Values.OrderByDescending(i => i.seats.Count(s => s.user && s.user.Seated)).First();
            for (var e = Near("hall_table", full.transform.position + Vector3.up * .8f, 2.4f); e.MoveNext();) yield return e.Current;
            var waiter = Crowd.I.all.Find(a => a.role == Role.Waiter);
            Check(waiter, "garson salonda yok");
            if (waiter) for (var e = Near("hall_waiter", waiter.transform.position + Vector3.up * .8f, 2.4f); e.MoveNext();) yield return e.Current;
            Root.style.display = DisplayStyle.Flex;
            G.SkipNight(); yield return 5;
        }

        static PersonBody Body(Look l)
        {
            var b = new GameObject("Pose").AddComponent<PersonBody>(); b.Init(l); b.enabled = false; b.PoseAt(0);
            return b;
        }
        static PersonBody Capped(int i)
        {
            Random.InitState(20 + i);
            var l = Look.For(GuestType.Local);
            l.style = i switch { 0 or 3 => Hair.Side, 2 => Hair.Bald, _ => Hair.Short };
            l.hair = i switch { 0 => Pal.Hair1, 1 => Pal.Hair4, 3 => Pal.Hair5, 4 => Pal.Hair6, _ => Pal.Hair2 };
            return Body(l);
        }
        static PersonBody Holding(int i)
        {
            Random.InitState(40 + i);
            var b = Body(Look.For(Role.Guest)); b.GiveGlass(20, i); b.PoseAt(0);
            return b;
        }

        /// Boş yerde yan yana duranlar. pitch: kameranın yukarıdan açısı, yaw: kişilerin kameradan ne kadar döndüğü.
        static void Studio(string name, float yaw, float pitch, float size, Vector3 look, int n, System.Func<int, PersonBody> make)
        {
            const int W = 1200, H = 520;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            var cam = new GameObject("LookCamera").AddComponent<Camera>(); cam.CopyFrom(Camera.main);
            cam.orthographic = true; cam.orthographicSize = size; cam.nearClipPlane = .1f; cam.farClipPlane = 30; cam.rect = new Rect(0, 0, 1, 1);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.62f, .56f, .5f); cam.targetTexture = rt;
            var turn = Quaternion.Euler(0, 45, 0);
            var all = new PersonBody[n];
            for (int i = 0; i < n; i++)
            {
                all[i] = make(i);
                all[i].transform.SetPositionAndRotation(Far + turn * new Vector3((i - (n - 1) / 2f) * .72f, 0, 0), turn * Quaternion.Euler(0, 180 + yaw, 0));
                all[i].PoseAt(0);
            }
            var at = Far + turn * Quaternion.Euler(0, 180 + yaw, 0) * look;
            cam.transform.rotation = turn * Quaternion.Euler(pitch, 0, 0); cam.transform.position = at - cam.transform.forward * 8;
            cam.Render();
            var old = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); RenderTexture.active = old;
            System.IO.Directory.CreateDirectory("Builds");
            System.IO.File.WriteAllBytes($"Builds/guest_{name}.png", t.EncodeToPNG());
            cam.targetTexture = null;
            foreach (var b in all) Object.DestroyImmediate(b.gameObject);
            Object.Destroy(cam.gameObject); Object.Destroy(rt); Object.Destroy(t);
        }

        static IEnumerator Near(string name, Vector3 at, float size)
        {
            for (float t = Time.unscaledTime + 1.2f; Time.unscaledTime < t;)
            {
                var f = IsoCamera.I.transform.forward;
                (IsoCamera.I.target, IsoCamera.I.size) = (at - f * (at.y / f.y), size);
                yield return 1;
            }
            Shot("guest_" + name);
        }
    }
}
