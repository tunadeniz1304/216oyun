using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Çay ocağının rafları (#507): yakından, orta uzaklıktan ve oyunun kendi uzaklığından.
    public static partial class TableBetsGallery
    {
        [MenuItem("Casino/Çay Ocağı Rafları")]
        public static void Tea() => PlayGallery.Run("CAY", Shelves);

        static IEnumerator Shelves()
        {
            GameRunner.I.StartNew(); yield return 5; G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); BuildController.I.Select(null); yield return 20;
            Root.style.display = UnityEngine.UIElements.DisplayStyle.None;
            var tea = World.I.items.Values.First(p => p.data.type == "tea").transform.position;
            foreach (var (name, size, up) in new[] { ("close", .8f, 1.1f), ("mid", 2.6f, .8f), ("game", 0, 0) })
            {
                if (size > 0) { IsoCamera.I.target = new Vector3(tea.x, 0, tea.z) + Quaternion.Euler(0, IsoCamera.I.Yaw, 0) * Vector3.forward * up; IsoCamera.I.size = size; } else IsoCamera.I.Frame();
                for (float end = Time.realtimeSinceStartup + 1.6f; Time.realtimeSinceStartup < end;) yield return 1;
                PlayGallery.Shot("tea_" + name);
            }
        }

        /// Çayın elden ele geçişi (#768): dört ayrı müşteriye servis, iki yandan kare kare. Resimler Builds/tea/*.png.
        [MenuItem("Casino/Çay Servisi")]
        public static void TeaServed() => PlayGallery.Run("CAYSERVIS", TeaHandover);

        static IEnumerator TeaHandover()
        {
            GameRunner.I.StartNew(); yield return 5; G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); BuildController.I.Select(null); yield return 20;
            Root.style.display = UnityEngine.UIElements.DisplayStyle.None; System.IO.Directory.CreateDirectory("Builds/tea");
            var tea = World.I.items.Values.First(p => p.data.type == "tea").transform; var service = G.Find<Casino.Tycoon.TeaService>(); int n = 0;
            Agent last = null;
            if (!World.I.items.Values.Any(p => p.data.type == "hilo")) { var hilo = Catalog.Get("hilo").NewData(); World.I.Add(hilo); }
            var staff = G.Find<Staff>(); staff.Assign(staff.All[0], World.I.items.Values.First(p => p.data.type == "hilo").data.id); StaffFloor.Sync(true); yield return 5;
            G.Core.seed = 768; Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 10;
            foreach (var who in new[] { "local_huseyin", "guest_ece", "regular", "tourist_lale" })
            {
                Agent a; // boy rastgeledir: eli yetişen gelene kadar yenisi denenir
                do
                {
                    if (last) Crowd.I.Gone(last);
                    var l = Casino.Look.For(Role.Guest); l.figure = who; a = new GameObject("TeaGuest").AddComponent<Agent>(); a.transform.SetParent(Crowd.I.transform);
                    var at = tea.TransformPoint(new Vector3(.4f, 0, -1.6f)); a.Init(Role.Guest, new Vector2(at.x, at.z), true, l); a.brain = x => x.Halt(Act.Idle, 1); Crowd.I.all.Insert(0, a); last = a; yield return 60;
                }
                while (a.body.StandShoulder < Casino.Tycoon.TeaService.LowestShoulder);
                service.ForceGuestVisit();
                for (float end = Time.realtimeSinceStartup + 12; !service.GuestAtCounter && Time.realtimeSinceStartup < end;) yield return 1;
                Check(service.GuestAtCounter, who + ": tezgâha gelmedi"); float from = Time.time;
                for (int f = 0; f < 75 && (service.GuestAtCounter || service.ServedCupVisible); f++)
                {
                    while (Time.time < from + f * .1f) yield return 1;
                    var look = tea.TransformPoint(new Vector3(Casino.Tycoon.TeaService.KeeperX(tea.GetComponent<PlacedItem>()), .95f, -.35f));
                    TeaClose($"tea/{n}_side_{f:00}", look, tea.TransformVector(new Vector3(1.75f, .45f, -.75f)));
                    if (f == 11 && a) { var g = tea.InverseTransformPoint(a.transform.position); var kp = tea.InverseTransformPoint(service.Keeper.TeaPalm); var gp = tea.InverseTransformPoint(a.body.TeaPalm); Debug.Log($"CAYYER {who} müşteri {g} dönük {Vector3.SignedAngle(tea.forward, a.transform.forward, Vector3.up):0} çaycı eli {kp} müşteri eli {gp} omuz {a.body.StandShoulder:0.00} çaycı omuz {service.Keeper.StandShoulder:0.00}"); }
                    if (f % 3 == 0) TeaClose($"tea/{n}_front_{f:00}", look, tea.TransformVector(new Vector3(-1.1f, .8f, -1.5f)));
                }
                Debug.Log($"CAYOLCU {who} el arası {service.HandGap * 100:0.0} cm");
                n++;
            }
            Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
        }

        /// Çay ocağının iki yüzü, soba ve personel listesi (#783). Resimler Builds/tea/look_*.png ve Builds/tea_staff.png.
        [MenuItem("Casino/Çay Ocağı Modeli")]
        public static void TeaCounter() => PlayGallery.Run("CAYOCAGI", TeaCounterShots);

        static IEnumerator TeaCounterShots()
        {
            GameRunner.I.StartNew(); yield return 5; G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); BuildController.I.Select(null); yield return 20;
            System.IO.Directory.CreateDirectory("Builds/tea");
            PlacedItem Find(string type) => World.I.items.Values.First(p => p.data.type == type);
            var tea = Find("tea").transform; var soba = Find("soba").transform;
            TeaClose("tea/look_front", tea.TransformPoint(new Vector3(0, .95f, -.2f)), tea.TransformVector(new Vector3(.9f, 1.1f, -2.1f)));
            TeaClose("tea/look_taps", tea.TransformPoint(new Vector3(.1f, .95f, -.2f)), tea.TransformVector(new Vector3(1.3f, 1.2f, .25f)));
            foreach (var w in Object.FindObjectsByType<RoomView>(FindObjectsSortMode.None)) w.gameObject.SetActive(false); // duvar arkayı kapatmasın
            TeaClose("tea/look_back", tea.TransformPoint(new Vector3(0, .95f, .5f)), tea.TransformVector(new Vector3(1f, .9f, 2.6f)));
            TeaClose("tea/look_soba", soba.TransformPoint(new Vector3(0, .95f, 0)), soba.TransformVector(new Vector3(1.1f, .7f, -.9f)));
            foreach (var w in Object.FindObjectsByType<RoomView>(FindObjectsInactive.Include, FindObjectsSortMode.None)) w.gameObject.SetActive(true);
            if (!World.I.items.Values.Any(p => p.data.type == "hilo")) World.I.Add(Catalog.Get("hilo").NewData());
            var staff = G.Find<Staff>(); staff.ForceHire(Role.Guard); staff.ForceHire(Role.Waiter); staff.Assign(staff.All[0], Find("hilo").data.id); StaffFloor.Sync(true); yield return 5;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 60; G.Find<Casino.Tycoon.TeaService>().ForceServe();
            G.Find<StaffPanel>().OpenTeam(); yield return 40; PlayGallery.Shot("tea_staff"); yield return 5;
        }

        static void TeaClose(string name, Vector3 look, Vector3 from)
        {
            const int w = 560, h = 460; var cam = new GameObject("TeaCamera").AddComponent<Camera>(); cam.CopyFrom(Camera.main);
            cam.orthographic = false; cam.fieldOfView = 36; cam.nearClipPlane = .2f; cam.farClipPlane = 60; cam.rect = new Rect(0, 0, 1, 1); cam.transform.position = look + from; cam.transform.LookAt(look);
            var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt; cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = old;
            System.IO.File.WriteAllBytes($"Builds/{name}.png", tex.EncodeToPNG()); cam.targetTexture = null; Object.Destroy(cam.gameObject); Object.Destroy(rt); Object.Destroy(tex);
        }
    }
}
