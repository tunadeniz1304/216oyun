using System;
using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Garsonun bardak verişi (#764): ayaktaki, masadaki ve slottaki müşteriye. Resimler ve video: Builds/waiter_*.
    public static class WaiterGallery
    {
        const int W = 640, H = 480, Fps = 30;
        static Game G => Game.I;

        [MenuItem("Casino/Garson Galerisi")]
        public static void Run() => PlayGallery.Run("GARSON", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 90000, "Test"); yield return 5;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            var staff = G.Find<Staff>();
            if (staff.All.All(w => w.Role != Role.Waiter)) Check(staff.ForceHire(Role.Waiter) != null, "garson işe alınamadı");
            G.Set(Stat.Reputation, 60, "Test"); G.Find<Events>().Data.waiting.Clear(); G.Find<CityNights>().Data.holiday = G.Night; yield return 20;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            G.Find<NightShift>().Sim.OrderDrink = (_, _) => true; // yalnız galerinin siparişleri gitsin
            Hud.I.SetSpeed(3); while (G.Clock < 14 && G.Phase == Phase.Night) yield return 1;

            for (var e = Close(); e.MoveNext();) yield return e.Current;
            var size = new VideoTrackAttributes { frameRate = new MediaRational(Fps), width = W, height = H, includeAlpha = false, bitRateMode = VideoBitrateMode.Medium };
            using (var film = new MediaEncoder("Builds/waiter.mp4", size))
                foreach (var (name, fits) in new (string, Func<Agent, bool>)[]
                {
                    ("table", a => a.Using && a.seat.spec.kind == SeatKind.Table),
                    ("slot", a => a.Using && a.seat.spec.kind == SeatKind.Slot),
                    ("standing", a => a.seat == null && a.body.act is Act.Idle or Act.Look)
                })
                {
                    // müşteri o arada kalkıp giderse sahne baştan çekilir
                    for (int take = 0; take < 4 && !done; take++) for (var e = Serve(name, fits, film); e.MoveNext();) yield return e.Current;
                    Check(done, name + ": garson bardağı veremedi"); done = false;
                }
            Time.captureFramerate = 0; G.SkipNight(); yield return 5;
        }

        static bool done;
        static int Near(Agent a) => Crowd.I.all.Count(b => b != a && (b.Pos2 - a.Pos2).sqrMagnitude < 1.4f);

        /// Tepsi ve eller yakından, boş yerde. Builds/waiter_close.png
        static IEnumerator Close()
        {
            const int N = 5, Px = 480; var far = new Vector3(300, 0, 300); var sheet = new Texture2D(N * Px, 2 * Px, TextureFormat.RGB24, false); var rt = new RenderTexture(Px, Px, 24);
            var cam = new GameObject("CloseCamera").AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.orthographic = true; cam.orthographicSize = .42f; cam.nearClipPlane = .1f; cam.farClipPlane = 12; cam.rect = new Rect(0, 0, 1, 1); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.75f, .72f, .68f); cam.targetTexture = rt;
            for (int row = 0; row < 2; row++)
            {
                UnityEngine.Random.InitState(3 + row);
                var b = new GameObject("Pose").AddComponent<PersonBody>(); b.transform.position = far; b.Init(Casino.Look.For(Role.Waiter)); b.enabled = false; yield return 40; /* yüzün boyası sırayla yüklenir */ b.PoseAt(0); foreach (var skin in b.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.forceMatrixRecalculationPerRender = true; b.LiftGlass(StaffFloor.GiveSeconds);
                // üst sıra önden yukarıdan, alt sıra önden aşağıdan
                cam.transform.position = far + new Vector3(-2, row == 0 ? 2.4f : .1f, 3); cam.transform.LookAt(far + new Vector3(0, .72f, .2f));
                for (int i = 0; i < N; i++)
                {
                    for (int k = 0; k < 5; k++) { b.Advance(StaffFloor.GiveSeconds * .6f / N / 5); b.PoseAt(1); }
                    cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, Px, Px), i * Px, (1 - row) * Px); RenderTexture.active = old;
                }
                UnityEngine.Object.DestroyImmediate(b.gameObject);
            }
            sheet.Apply(); System.IO.File.WriteAllBytes("Builds/waiter_close.png", sheet.EncodeToPNG());
            cam.targetTexture = null; UnityEngine.Object.Destroy(cam.gameObject); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(sheet);
        }

        static IEnumerator Serve(string name, Func<Agent, bool> fits, MediaEncoder film)
        {
            Agent waiter = null, guest = null; bool served = false; var floor = G.Find<NightFloor>(); var tried = 0;
            Time.captureFramerate = 0; Hud.I.SetSpeed(2); float until = G.Clock + 45;
            while (G.Clock < until && G.Phase == Phase.Night)
            {
                if (waiter && guest && waiter.body.Doing == Gesture.Give) break;
                if (!guest || guest.wantsOut || served || !fits(guest) && (!waiter || waiter.body.Doing != Gesture.Give))
                {
                    StaffFloor.DropErrands(); served = false;
                    var who = G.Find<NightShift>().Sim.Inside.Where(g => g.why == Leave.None && floor.BodyOf(g) is { } b && !b.wantsOut && fits(b)).OrderBy(g => Near(floor.BodyOf(g))).Skip(tried++ % 3).FirstOrDefault();
                    guest = who != null && StaffFloor.OrderDrink(who, 5, () => served = true) ? floor.BodyOf(who) : null;
                }
                waiter = Crowd.I.all.Find(a => a.role == Role.Waiter && a.body.Doing == Gesture.Give);
                yield return 1;
            }
            if (!waiter || !guest || waiter.body.Doing != Gesture.Give) yield break;

            Hud.I.SetSpeed(1); Time.captureFramerate = Fps * 2; // gezintinin her adımı iki kare sürer
            var cam = new GameObject("WaiterCamera").AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.orthographic = false; cam.fieldOfView = 30; cam.nearClipPlane = .4f; cam.farClipPlane = 60; cam.rect = new Rect(0, 0, 1, 1);
            var mid = (waiter.transform.position + guest.transform.position) / 2 + Vector3.up * .72f; var ahead = waiter.transform.forward;
            // tepsi ile sağ el görünsün: garsonun önünden, yandan ve biraz yukarıdan; araya en az kişinin girdiği taraftan
            var eye = waiter.transform.position + Vector3.up * .7f; Vector3 From(float side) => mid + Quaternion.Euler(0, side, 0) * ahead * 2.3f + Vector3.up * 1.9f;
            int Between(float side) => Crowd.I.all.Count(p => p != waiter && HandleUtility.DistancePointLine(p.transform.position + Vector3.up * .8f, eye, From(side)) < .42f) + (World.I.nav.Region(new Vector2(From(side).x, From(side).z)) > 0 ? 0 : 5); // duvarın arkasından çekmesin
            float best = new[] { -58f, 58, -80, 80, -100, 100, 125, -125 }.OrderBy(Between).First();
            cam.transform.position = From(best); cam.transform.LookAt(mid);
            var rt = new RenderTexture(W, H, 24); cam.targetTexture = rt; var shot = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var strip = new Texture2D(W * 4, H * 2, TextureFormat.RGB24, false); int cell = 0, early = 0; var frames = new System.Collections.Generic.List<Color32[]>(); float jump = 0, lift = 0, through = -9; Vector3? last = null; bool given = false;
            for (int f = 0; f < 75; f++)
            {
                var b = waiter.body;
                if (b.GlassWaits && b.GlassShown) early++;
                if (guest.body.GlassShown) given = true;
                bool his = b.GlassWaits || b.GlassShown;
                if (his || guest.body.GlassShown) { var at = (his ? b : guest.body).GlassAt; if (last is { } l) { jump = Mathf.Max(jump, (at - l).magnitude); if (his) lift = Mathf.Max(lift, (at - l).magnitude); } last = at; }
                through = Mathf.Max(through, Fingers(b));
                cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; shot.ReadPixels(new Rect(0, 0, W, H), 0, 0); shot.Apply(); RenderTexture.active = old;
                frames.Add(shot.GetPixels32());
                if (f % 7 == 3 && cell < 8) { strip.SetPixels(cell % 4 * W, (1 - cell / 4) * H, W, H, shot.GetPixels()); cell++; }
                yield return 1;
            }
            strip.Apply(); System.IO.File.WriteAllBytes($"Builds/waiter_{name}.png", strip.EncodeToPNG());
            Debug.Log($"GARSON {name}: erken {early} kare, sıçrama {jump:0.00} m, garsonda {lift:0.00} m, parmak {through:0.000} m, teslim {given}");
            if (given && served) { done = true; foreach (var f in frames) { shot.SetPixels32(f); shot.Apply(); film.AddFrame(shot); } }
            Check(early == 0, $"{name}: bardak tepsideyken elde de göründü"); if (done) Check(lift < .09f, $"{name}: bardak garsonun elinde {lift:0.00} m sıçradı");
            Check(through < .004f, $"{name}: parmak tabağın {through:0.000} m içinde");
            cam.targetTexture = null; UnityEngine.Object.Destroy(cam.gameObject); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(shot); UnityEngine.Object.Destroy(strip);
        }

        static Transform Part(PersonBody b, string name) => b.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == name);

        /// Sol elin tabağın dibinden ne kadar yukarı çıktığı (metre). Eksiyse el altında.
        static float Fingers(PersonBody b)
        {
            var hand = b.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "HandL"); var tray = b.transform.Find("Tray"); float top = -9;
            if (!hand) return 9;
            foreach (var v in hand.GetComponent<MeshFilter>().sharedMesh.vertices) { var p = tray.InverseTransformPoint(hand.TransformPoint(v)); if (p.x * p.x + p.z * p.z < .027f) top = Mathf.Max(top, p.y); }
            return top;
        }
    }
}
