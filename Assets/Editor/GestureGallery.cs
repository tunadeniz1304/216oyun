using System;
using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Küçük hareketler (#558): garsonun bardağı vermesi, sıradan elin tepkisi, muhasebecinin sayımı, kapıcının çevirmesi. Resimler Builds/gesture_*.png.
    public static class GestureGallery
    {
        static Game G => Game.I;

        [MenuItem("Casino/Hareket Galerisi")]
        public static void Run() => PlayGallery.Run("HAREKET", Walk);
        /// Çekilen kişi: kamera karşısında, biraz yandan ve yukarıdan durur; salonun kendi kamerasına dokunmaz.
        internal static Agent subject;
        internal static void Shot(string name)
        {
            if (!subject) return;
            var t = subject.transform; var look = t.position + Vector3.up * .75f;
            var cam = new GameObject("GestureCamera").AddComponent<Camera>(); cam.CopyFrom(Camera.main);
            cam.orthographic = false; cam.fieldOfView = 34; cam.nearClipPlane = .6f; cam.farClipPlane = 60; cam.rect = new Rect(0, 0, 1, 1);
            cam.transform.position = look + Quaternion.Euler(0, 38, 0) * t.forward * 3.1f + Vector3.up * 1.1f; cam.transform.LookAt(look);
            var rt = new RenderTexture(480, 480, 24); cam.targetTexture = rt; cam.Render();
            var old = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(480, 480, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 480, 480), 0, 0); tex.Apply(); RenderTexture.active = old;
            System.IO.File.WriteAllBytes($"Builds/gesture_{name}.png", tex.EncodeToPNG());
            cam.targetTexture = null; UnityEngine.Object.Destroy(cam.gameObject); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex);
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 90000, "Test"); yield return 5;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            var staff = G.Find<Staff>();
            foreach (var r in new[] { Role.Waiter, Role.Accountant, Role.Doorman }) if (staff.All.All(w => w.Role != r)) Check(staff.ForceHire(r) != null, r + " işe alınamadı");
            G.Set(Stat.Reputation, 100, "Test"); G.Find<Events>().Data.waiting.Clear(); G.Find<CityNights>().Data.holiday = G.Night; yield return 20;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(3);
            while (G.Clock < 15 && G.Phase == Phase.Night) yield return 1;
            Hud.I.SetSpeed(1);
            Debug.Log($"HAREKET kapıcı: {string.Join(", ", Crowd.I.all.Where(a => a.role == Role.Doorman).Select(a => a.StateName + " " + a.body.act))}");

            Poses();

            // kapıcı: F1'deki düğmenin yaptığı
            G.Find<HiddenGuests>().TurnNextAway();
            Agent door = null;
            for (var e = Wait(40, () => door = Crowd.I.all.Find(x => x.role == Role.Doorman && x.body.Doing == Gesture.Stop)); e.MoveNext();) yield return e.Current;
            Check(door, "kapıcı kimseyi durdurmadı");
            if (door) { subject = door; float at = G.Clock; for (int i = 0; i < 5; i++) { while (G.Clock < at + i * .4f) yield return 1; Shot("door_" + i); } }

            // sıradan eller
            foreach (var kind in new[] { Gesture.Win, Gesture.Lose })
            {
                Agent a = null;
                for (var e = Wait(15, () => a = Crowd.I.all.Find(x => x.role == Role.Guest && x.body.Doing == kind && x.seat?.spec.kind == SeatKind.Table)); e.MoveNext();) yield return e.Current;
                Check(a, kind + ": tepki gelmedi"); if (!a) continue;
                subject = a; float at = G.Clock;
                for (int i = 0; i < 4; i++) { while (G.Clock < at + i * .3f) yield return 1; Shot($"{kind}_{i}".ToLowerInvariant()); }
            }

            // muhasebeci
            Agent clerk = null;
            for (var e = Wait(30, () => clerk = Crowd.I.all.Find(x => x.role == Role.Accountant && x.body.act == Act.Note)); e.MoveNext();) yield return e.Current;
            Check(clerk, "muhasebeci sayıma gitmedi");
            if (clerk) { subject = clerk; float at = G.Clock; for (int i = 0; i < 6; i++) { while (G.Clock < at + i * 1.3f) yield return 1; Shot("clerk_" + i); } }


            // garson
            Agent waiter = null; Guest who = null; int before = 0;
            G.Find<NightShift>().Sim.Drank += (g, _) => who = g;
            for (var e = Wait(25, () => waiter = Crowd.I.all.Find(a => a.role == Role.Waiter && a.body.Doing == Gesture.Give)); e.MoveNext();) yield return e.Current;
            Check(waiter, "garson bardak uzatmadı");
            if (waiter)
            {
                before = waiter.body.TrayGlasses; Check(before < PersonBody.FullTray, "tepsi eksilmedi");
                subject = waiter; who = null; Shot("waiter_0"); yield return 1;
                float at = G.Clock;
                for (int i = 1; i < 6; i++) { while (G.Clock < at + i * .3f) yield return 1; Shot("waiter_" + i); }
                var body = who == null ? null : G.Find<NightFloor>().BodyOf(who);
                Check(body && body.body.HasGlass && body.body.GlassShown, "müşterinin elinde bardak yok");
                if (body) { subject = body; at = G.Clock; for (int i = 0; i < 6; i++) { while (G.Clock < at + i * .9f) yield return 1; Shot("glass_" + i); } }
                for (var e = Wait(60, () => waiter.body.TrayGlasses > before); e.MoveNext();) yield return e.Current;
                Check(waiter.body.TrayGlasses > before, "garson tepsisini doldurmadı"); subject = waiter; yield return 2; Shot("refill");
            }
            G.SkipNight(); yield return 5;
        }

        /// Hareketlerin evreleri boş yerde: her satır bir hareket. Builds/gesture_poses.png
        static void Poses()
        {
            const int N = 6, Px = 300; var far = new Vector3(300, 0, 300);
            var rows = new (Role role, Act act, Gesture move, float sec)[] { (Role.Guest, Act.Idle, Gesture.Win, 1.3f), (Role.Guest, Act.Idle, Gesture.Lose, 1.3f), (Role.Waiter, Act.Idle, Gesture.Give, StaffFloor.GiveSeconds), (Role.Doorman, Act.Post, Gesture.Stop, StaffFloor.StopSeconds), (Role.Accountant, Act.Note, Gesture.None, 9), (Role.Guest, Act.Idle, Gesture.None, 6) };
            var sheet = new Texture2D(N * Px, rows.Length * Px, TextureFormat.RGB24, false); var rt = new RenderTexture(Px, Px, 24);
            var cam = new GameObject("PoseCamera").AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.orthographic = true; cam.orthographicSize = .85f; cam.nearClipPlane = .1f; cam.farClipPlane = 12; cam.rect = new Rect(0, 0, 1, 1); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.75f, .72f, .68f); cam.targetTexture = rt;
            cam.transform.position = far + new Vector3(3, 3.2f, 4); cam.transform.LookAt(far + Vector3.up * .75f);
            for (int r = 0; r < rows.Length; r++) for (int i = 0; i < N; i++)
            {
                var (role, act, move, sec) = rows[r]; UnityEngine.Random.InitState(3);
                var b = new GameObject("Pose").AddComponent<PersonBody>(); b.transform.position = far; b.Init(Casino.Look.For(role)); b.enabled = false; b.act = act;
                if (r == 5) b.GiveGlass(20, 1); if (move == Gesture.Give) b.LiftGlass(sec); else if (move != Gesture.None) b.Play(move, sec);
                b.Advance(sec * (i + .5f) / N * (move == Gesture.None ? 0 : 1)); b.PoseAt(sec * i / N);
                cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, Px, Px), i * Px, (rows.Length - 1 - r) * Px); RenderTexture.active = old;
                UnityEngine.Object.DestroyImmediate(b.gameObject);
            }
            sheet.Apply(); System.IO.File.WriteAllBytes("Builds/gesture_poses.png", sheet.EncodeToPNG());
            cam.targetTexture = null; UnityEngine.Object.Destroy(cam.gameObject); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(sheet);
        }

        static IEnumerator Wait(float seconds, Func<bool> done)
        {
            float until = G.Clock + seconds;
            while (G.Phase == Phase.Night && G.Clock < until && !done()) yield return 1;
            Debug.Log($"HAREKET saat {G.Clock:0} {G.Phase}");
        }
    }
}
