using System.Collections;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;
using Object = UnityEngine.Object;

namespace Casino.EditorTools
{
    /// Odaların içindeki dört küçük hareket (#1002): oyunun içinde tek tek, F1'in çağırdığı yoldan. Resimler Builds/life_*.png.
    public static class RoomLifeGallery
    {
        [MenuItem("Casino/Oda Hareketleri Galerisi")]
        public static void Run() => PlayGallery.Run("ODA", Walk);

        static Game G => Game.I;

        /// Oyunun kamerasından ayrı, yakın bir bakış.
        static void Close(string name, Vector3 at, float size, float pitch, float yaw, int w = 1100, int h = 900)
        {
            var cam = new GameObject("CloseCamera").AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            cam.enabled = false;
            cam.rect = new Rect(0, 0, 1, 1);
            cam.orthographicSize = size;
            cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            cam.transform.position = at - cam.transform.forward * IsoCamera.Dist;
            cam.nearClipPlane = IsoCamera.Dist - 3;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.Destroy(cam.gameObject);
            Object.Destroy(rt);
            Object.Destroy(tex);
        }
        static void Look(Vector3 at, float size) { IsoCamera.I.target = at; IsoCamera.I.size = size; }
        static Vector3 High(Agent a, float y = .9f) => a.transform.position + Vector3.up * y;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 10;
            G.MoveIn(VenueDefs.Of(3).Make(), 0);
            yield return 2;
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 300000, "Test");
            yield return 10;
            CasinoVenue.Furnish(G);
            yield return 10;
            var staff = G.Find<Staff>();
            foreach (var r in new[] { Role.Accountant, Role.Waiter, Role.Bartender, Role.Cashier, Role.Singer }) if (!staff.Has(r)) staff.ForceHire(r);
            G.Set(Stat.Reputation, 90, "Test");
            G.Set(Stat.Trust, 70, "Test");
            G.Find<Events>().Data.waiting.Clear();
            G.Set(Stat.Heat, 0, "Test");
            G.Core.seed = 7; // bu gece sahneyi su basmaz
            yield return 10;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            float limit = Time.realtimeSinceStartup + 60;
            while (G.Clock < 14 && Time.realtimeSinceStartup < limit) yield return 1;

            // ---------- servis penceresi ----------
            limit = Time.realtimeSinceStartup + 25;
            while (!StaffFloor.TryWindow() && Time.realtimeSinceStartup < limit) yield return 1;
            Agent waiter = null;
            while (!(waiter = Crowd.I.all.Find(a => a && WindowGlasses.Of(a))) && Time.realtimeSinceStartup < limit) yield return 1;
            Check(waiter, "garson pencereye gitmedi");
            if (waiter)
            {
                while (WindowGlasses.Of(waiter) && waiter.body.Doing != Gesture.Fetch && Time.realtimeSinceStartup < limit) yield return 1;
                float yaw = IsoCamera.I.Yaw;
                for (int i = 0; i < 4; i++) { Close("life_window" + i, High(waiter, 1), .8f, 28, waiter.transform.eulerAngles.y - 50 - 10 * i); yield return 7; }
                Look(waiter.transform.position, 3.2f);
                yield return 2;
                Shot("life_window");
                Debug.Log($"ODA garson {waiter.Pos}, tepsi {waiter.body.TrayGlasses}");
            }

            // ---------- sahne ----------
            limit = Time.realtimeSinceStartup + 25;
            var stage = G.Find<StageRoom>();
            int heads = 0;
            while (G.Clock < 28 && Time.realtimeSinceStartup < limit) yield return 1;
            while ((heads = stage.TurnHeads(true)) == 0 && Time.realtimeSinceStartup < limit) yield return 5;
            Check(heads > 0, $"sahneye bakan olmadı, gösteri {StageRoom.On}");
            yield return 25;
            var turned = Crowd.I.all.Where(a => a && a.Using && a.role == Role.Guest && a.TryGetComponent<Glance>(out var l) && l.On && l.Casual).OrderBy(a => (a.Pos2 - StageRoom.Middle.Value).sqrMagnitude).Take(heads).ToList();
            Debug.Log($"ODA sahneye bakan {heads}, açılar {string.Join(", ", turned.Select(a => a.GetComponent<Glance>().Yaw.ToString("0")))}");
            if (turned.Count > 0)
            {
                var mid = StageRoom.Middle.Value; var one = turned[0];
                Look((one.transform.position + new Vector3(mid.x, 0, mid.y)) / 2, 4.4f);
                yield return 1;
                Shot("life_stage");
                for (int i = 0; i < turned.Count && i < 3; i++) Close("life_stage_near" + i, High(turned[i]), 1.3f, 30, IsoCamera.I.Yaw);
            }

            // ---------- VIP camı ----------
            var visits = G.Find<RoomVisits>();
            limit = Time.realtimeSinceStartup + 40;
            while (!visits.PeekNow() && Time.realtimeSinceStartup < limit) yield return 5;
            var zone = G.Venue.hall.rooms.Find(z => z.Is(RoomKind.Vip));
            var spots = VipRoom.GlassSpots(zone, .5f).ToList();
            Agent looks = null;
            while (!looks && Time.realtimeSinceStartup < limit) { looks = Crowd.I.all.Find(a => a && a.role == Role.Guest && a.StateName == "Think" && a.body.act == Act.Look && spots.Exists(s => (s - a.Pos).sqrMagnitude < .02f)); yield return 1; }
            Check(looks, "camdan bakan olmadı");
            if (looks) { yield return 20; Look(looks.transform.position, 3.6f); yield return 2; Shot("life_vip"); Close("life_vip_near", High(looks), 1.5f, 30, IsoCamera.I.Yaw); }

            // ---------- fiş sayımı ----------
            limit = Time.realtimeSinceStartup + 90;
            while (!ChipCount.Counting && G.Phase == Phase.Night && Time.realtimeSinceStartup < limit) yield return 1;
            Check(ChipCount.Counting, "fişler sayılmadı");
            Debug.Log($"ODA sayım saati {G.Clock:0.0}");
            if (ChipCount.Who)
            {
                var who = ChipCount.Who;
                while (ChipCount.Done < 5 && G.Phase == Phase.Night) yield return 1;
                Look(who.transform.position, 2.8f);
                yield return 2;
                Shot("life_chips");
                Close("life_chips_near", High(who, .75f), .8f, 40, IsoCamera.I.Yaw);
                Close("life_chips_front", High(who, .7f), .6f, 50, 270);
                while (G.Phase == Phase.Night) yield return 1;
                yield return 60;
                if (G.Phase == Phase.Closing) { Shot("life_closing"); }
                Debug.Log($"ODA kapanışta yığın {ChipCount.Done}");
            }
            limit = Time.realtimeSinceStartup + 60;
            while (G.Phase != Phase.Report && Time.realtimeSinceStartup < limit) yield return 5;
            Check(G.Phase == Phase.Report, "rapor gelmedi");
            Debug.Log($"ODA raporda yığın {ChipCount.Done}");
            yield return 30;
            G.NextDay();
            yield return 10;
            Check(!ChipCount.Who, "sabah masa boş değil");
        }
    }
}
