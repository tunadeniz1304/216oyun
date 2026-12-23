using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;
using Object = UnityEngine.Object;

namespace Casino.EditorTools
{
    /// Roket, mayın ve video poker (#330). Run: modeller ve ekran kareleri, sahneye dokunmaz. Night: oyunu açıp makineli bir gece oynatır.
    /// Resimler Builds/machines_*.png.
    public static class MachineGallery
    {
        static readonly Vector3 Far = new(-500, -500, 500);
        static string Dir { get { var d = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds"); Directory.CreateDirectory(d); return d; } }

        [MenuItem("Casino/Makine Galerisi")]
        public static void Run()
        {
            var oldWorld = World.I; var root = new GameObject("MachineGallery") { hideFlags = HideFlags.DontSave };
            var (mode, sky, mid, low, fog, reflect) = (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.fog, RenderSettings.reflectionIntensity);
            try
            {
                World.I = root.AddComponent<World>();
                RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.62f, .64f, .72f); RenderSettings.ambientEquatorColor = new Color(.5f, .46f, .48f); RenderSettings.ambientGroundColor = new Color(.3f, .25f, .25f); RenderSettings.fog = false; RenderSettings.reflectionIntensity = .35f;
                var sun = new GameObject("Sun").AddComponent<Light>(); sun.transform.SetParent(root.transform); sun.type = LightType.Directional; sun.color = new Color(1, .941f, .847f); sun.intensity = 1.25f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .62f; sun.transform.rotation = Quaternion.Euler(50, 12, 0);
                Line(root); foreach (var key in Machines.Keys) { Screens(root, key); Cost(key); }
                Debug.Log("MAKINE GALERISI OK " + Dir);
            }
            finally
            {
                Object.DestroyImmediate(root); World.I = oldWorld;
                (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.fog, RenderSettings.reflectionIntensity) = (mode, sky, mid, low, fog, reflect);
            }
        }

        // ---------- yan yana ----------
        static void Line(GameObject root)
        {
            var stage = Stage(root, Pal.WoodMid); var wall = new MeshKit(); wall.Box(new Vector3(0, 1.45f, 1.2f), new Vector3(16, 2.9f, .1f), Pal.WallNavy, .01f); Mats.Spawn("Wall", wall, stage);
            string[] row = { "slot", "rocket", "mines", "videopoker" };
            for (int i = 0; i < 4; i++)
            {
                var d = Catalog.Get(row[i]).NewData(); if (row[i] == "slot") { d.len = 1; d.variant = 0; }
                Model(stage, d, new Vector3(-2.2f + i * 1.3f, 0, 0), i == 0 ? null : Machines.Sample(d, i != 2, new System.Random(4)), .75f);
            }
            Person(stage, new Vector3(3f, 0, .1f), 200, Act.Idle); Person(stage, new Vector3(-2.2f + 2.6f, 0, -.5f), 0, Act.PlaySlot);
            Save(stage, "machines_line", Quaternion.Euler(18, 20, 0), 1.1f, 1.75f, 1600, 900);
            // oyunun kamera açısı ve uzaklığı: yakın ve bütün salon
            Save(stage, "machines_iso", Quaternion.Euler(IsoCamera.Pitch, 45, 0), .9f, 2.2f, 1600, 900);
            Save(stage, "machines_far", Quaternion.Euler(IsoCamera.Pitch, 45, 0), .9f, 8, 1600, 900);
            Object.DestroyImmediate(stage.gameObject);
        }

        // ---------- ekranlar ----------
        static void Screens(GameObject root, string key)
        {
            var d = Catalog.Get(key).NewData(); var dice = new System.Random(key == "rocket" ? 9 : 3); MachineRound win, lose;
            do win = Machines.Sample(d, true, dice); while (key == "mines" ? ((MinesRound)win).opened < 4 : key == "rocket" ? win.pays < 4 : ((PokerRound)win).hand != PokerHand.FullHouse);
            do lose = Machines.Sample(d, false, dice); while (key == "mines" ? ((MinesRound)lose).opened < 4 : key == "rocket" && ((RocketRound)lose).crash < 2);
            var shots = new List<(MachineRound r, float t)> { (null, 0) }; float w = ScreenArt.End(win), l = ScreenArt.End(lose);
            shots.Add((win, w * .3f)); shots.Add((win, w * .65f)); shots.Add((win, w * .97f)); shots.Add((win, w + .12f)); shots.Add((lose, l * .5f)); shots.Add((lose, l + .1f)); shots.Add((lose, l + .35f));
            const int W = 480, H = 460; var sheet = new Texture2D(W * 4, H * 2, TextureFormat.RGB24, false);
            for (int i = 0; i < shots.Count; i++)
            {
                var stage = Stage(root, Pal.Beige); Model(stage, d, Vector3.zero, shots[i].r, shots[i].t); var f = ScreenArt.Frame(key); var rot = Quaternion.Euler(f.tilt, 0, 0);
                Shoot(stage, rot, f.at, .34f, W, H, sheet, i % 4 * W, (1 - i / 4) * H); Object.DestroyImmediate(stage.gameObject);
            }
            sheet.Apply(); File.WriteAllBytes(Path.Combine(Dir, $"machines_screen_{key}.png"), sheet.EncodeToPNG()); Object.DestroyImmediate(sheet);
        }

        /// Bir ekranı bir kere yenilemek ne kadar sürüyor? Oynanan makine bunu saniyede en fazla 15 kere yapar.
        static void Cost(string key)
        {
            var d = Catalog.Get(key).NewData(); var dice = new System.Random(1); var c = new ScreenCanvas(ScreenArt.Frame(key)); var m = new Mesh(); m.MarkDynamic(); const int n = 2000; var clock = System.Diagnostics.Stopwatch.StartNew(); double play = 0;
            for (int i = 0; i < n; i++) { var from = clock.Elapsed.TotalMilliseconds; var r = Machines.Sample(d, i % 2 == 0, dice); play += clock.Elapsed.TotalMilliseconds - from; ScreenArt.Draw(c, key, r, i % 20 * .1f); c.Into(m); }
            Debug.Log($"MAKINE ekranı {key}: bir yenileme {(clock.Elapsed.TotalMilliseconds - play) / n:0.000} ms, son kare {m.vertexCount} köşe"); Object.DestroyImmediate(m);
        }

        // ---------- oyunda bir gece ----------
        [MenuItem("Casino/Makineli Gece")]
        public static void Night() => PlayGallery.Run("MAKINE", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static readonly Vector3 Middle = Vector3.zero;

        static PlacedItem Put(string type, float x, float z, float rot = 0)
        {
            var d = Catalog.Get(type).NewData();
            if (type == "slot") d.len = 1;
            d.x = x; d.z = z; d.rot = rot;
            W.ClampToRoom(d);
            Check(W.CanPlace(d, out var why), $"{type} konamadı: {why}");
            return W.Add(d);
        }
        static List<PlacedItem> Live => W.items.Values.Where(p => p.Screen).ToList();
        static bool Busy(PlacedItem p) => p.Screen.Round != null && p.seats[0].user && p.seats[0].user.Seated;
        static int Aim(Vector3 at, float size) { IsoCamera.I.target = at; IsoCamera.I.size = size; return 45; }
        static VisualElement PayoutStep(int i) => Root.Query(className: "edge-step").ToList().Last().Query(className: "step").ToList()[i];
        static void Dev(string text)
        {
            var menu = Object.FindFirstObjectByType<DevMenu>();
            menu.Toggle();
            Click(Root.Query(className: "he-dev-btn").ToList().Find(b => b.Q<Label>().text == text));
            menu.Toggle();
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.MoveIn(VenueDefs.Of(3).Make(), 0);
            IntroStage.I.Skip();
            while (VenueIntro.Playing) yield return 1;
            G.Set(Stat.Cash, 60000, "Test");
            G.Set(Stat.Reputation, 90, "Test");
            yield return 10;
            Dev("Do every renovation"); // eski tesisat yalnız iki makine çalıştırır
            string[] row = { "slot", "rocket", "mines", "videopoker", "slot", "rocket", "mines", "videopoker" };
            for (int i = 0; i < row.Length; i++) Put(row[i], -6.6f + i * 1.45f, 4.9f);
            for (int i = 0; i < 3; i++) Put(Machines.Keys[i], 7, 2.2f - i * 1.5f, 90);
            yield return 70;
            Shot("machines_day");

            for (var e = Settings(); e.MoveNext();) yield return e.Current;
            Check(G.WhyClosed() == null, "krupiyesiz makineyle gece açılmıyor: " + G.WhyClosed());
            for (var e = PlayNight(); e.MoveNext();) yield return e.Current;

            // F1 düğmeleri
            G.NextDay();
            yield return 60;
            Dev("Screens: win");
            yield return 20;
            Check(Live.All(p => p.Screen.Round is { Won: true }), "F1 ekranları oynatmadı");
            int before = W.items.Count;
            Dev("Place the 3 machines");
            yield return 20;
            Check(W.items.Count == before + 3, "F1 makineleri koymadı");

            // eski mod yeni makineleri görmez
            GameRunner.I.OpenFree();
            yield return 30;
            Check(!Catalog.All.Exists(d => Machines.Keys.Contains(d.key)), "Serbest Mod yeni makineleri görüyor");
            Shot("machines_free_mode");
            GameRunner.I.BackToHouseEdge();
            yield return 5;
        }

        /// Seçili makinenin paneli: yüzde uçlarda durur, video pokerin üç tablosu vardır, ayarlar kayıttan geri gelir.
        static IEnumerator Settings()
        {
            var rocket = Live.First(p => p.data.type == "rocket");
            Click(Root.Query(className: "tab").ToList().Find(t => t.Q<Label>().text == "Machines"));
            BuildController.I.Select(rocket);
            yield return 20;
            Shot("machines_panel_rocket");
            for (int i = 0; i < 8; i++) { Click(PayoutStep(1)); yield return 2; }
            Check(HouseEdge.PayoutOf(rocket.data) == 97, "roket 97'de durmadı: " + HouseEdge.PayoutOf(rocket.data));
            for (int i = 0; i < 9; i++) { Click(PayoutStep(0)); yield return 2; }
            Check(HouseEdge.PayoutOf(rocket.data) == 92, "roket 92'de durmadı: " + HouseEdge.PayoutOf(rocket.data));

            var poker = Live.First(p => p.data.type == "videopoker");
            BuildController.I.Select(poker);
            yield return 20;
            var rules = Root.Query(className: "edge-rule").ToList();
            Check(rules.Count == 3, "video pokerde üç tablo yok: " + rules.Count);
            Click(rules[1]);
            yield return 10;
            Check(HouseEdge.RuleOf(poker.data) == 1, "8/5 seçilmedi");
            Shot("machines_panel_videopoker");
            BuildController.I.Select(null);

            int a = rocket.data.id, b = poker.data.id;
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return 20;
            Check(Live.Count == 9 && HouseEdge.PayoutOf(W.items[a].data) == 92 && HouseEdge.RuleOf(W.items[b].data) == 1, "kayıttan sonra makineler ya da ayarları değişti");
        }

        /// Makineli bir gece: salondan, sıradan ve her makinenin yanından kareler; sonunda raporla karşılaştırma.
        static IEnumerator PlayNight()
        {
            int cash = G.Cash, most = 0, still = 0;
            float clock = 0;
            var live = Live;
            var seen = live.ToDictionary(p => p, _ => new HashSet<MachineRound>());
            var sat = live.ToDictionary(p => p, _ => -9f); // son kez oturan görüldüğü an
            void Count()
            {
                foreach (var p in live) if (p.seats[0].user && p.seats[0].user.Seated) sat[p] = G.Clock;
                foreach (var p in live)
                {
                    if (p.Screen.Round is not { } r) continue;
                    if (seen[p].Add(r)) Check(G.Clock - sat[p] < 3, $"{p.data.type} ekranı boş taburede oynadı"); // kalkanın son eli bitebilir
                }
                most = Mathf.Max(most, live.Count(p => p.Screen.Round != null));
                still = G.Clock == clock ? still + 1 : 0;
                clock = G.Clock;
                if (still == 600) Problems.Add("gece durdu, kart mı açıldı?");
            }
            IEnumerator Wait(Func<bool> until, float seconds) { for (float end = G.Clock + seconds; G.Phase == Phase.Night && still < 600 && G.Clock < end && !until();) { yield return 1; Count(); } }

            Check(G.OpenNight(), "gece açılmadı");
            for (var w = Wait(() => live.Count(Busy) >= 6, 60); w.MoveNext();) yield return w.Current;
            Shot("machines_night_hall");
            yield return Aim(live[2].transform.position, 3.4f);
            Shot("machines_night_row");
            foreach (var key in Machines.Keys)
            {
                PlacedItem one = null;
                for (var w = Wait(() => one = live.FirstOrDefault(p => p.data.type == key && Busy(p)), 20); w.MoveNext();) yield return w.Current;
                Check(one, key + " başında oynayan yok");
                if (!one) continue;
                yield return Aim(one.transform.position + Vector3.up * .3f, 2.2f);
                for (int i = 0; i < 4; i++) { Shot($"machines_night_{key}_{i}"); for (var w = Wait(() => false, .45f); w.MoveNext();) yield return w.Current; }
            }
            Aim(Middle, 9);
            for (var w = Wait(() => false, 99); w.MoveNext();) yield return w.Current;
            while (G.Phase == Phase.Closing) yield return 1;
            yield return 30;
            Shot("machines_report");

            var tables = G.Find<NightShift>().Sim.Plan.tables;
            foreach (var key in Machines.Keys)
            {
                var t = tables.Where(x => x.type == key).ToList();
                int hands = t.Sum(x => x.hands), take = t.Sum(x => x.take), shown = live.Where(p => p.data.type == key).Sum(p => seen[p].Count);
                float told = G.Report.lines.Where(l => l.stat == Stat.Cash && l.why == HouseEdge.Of(key).name).Sum(l => l.amount);
                Debug.Log($"MAKINE {key}: {hands} el, bahis ${t.Sum(x => x.bets)}, kasa ${take}, raporda ${told}, ekranda {shown} el");
                Check(hands > 20 && take == Mathf.RoundToInt(told), key + " raporda farklı");
                Check(shown > 10, key + " ekranında az el göründü");
            }
            Debug.Log($"MAKINE gecesi: kasa {G.Cash - cash:+0;-0}, aynı anda en çok {most} ekran oynadı");
        }

        // ---------- yardımcılar ----------
        static Transform Stage(GameObject root, Pal floor) { var s = new GameObject("Stage").transform; s.SetParent(root.transform); s.position = Far; var k = new MeshKit(); k.Box(new Vector3(0, -.05f, 0), new Vector3(16, .1f, 16), floor, .01f); Mats.Spawn("Floor", k, s); return s; }
        static void Model(Transform t, ItemData d, Vector3 at, MachineRound r = null, float time = 0)
        {
            var b = Catalog.Build(d); var g = new GameObject(d.type).transform; g.SetParent(t, false); g.localPosition = at; Mats.Spawn("Body", b.mesh, b.subs, g); foreach (var l in b.lights) Mats.AddLight(g, l);
            foreach (var (kind, mesh, subs, p) in b.partMeshes) { var o = Mats.Spawn(kind, mesh, subs, g, p); if (kind != "screen" || r == null) continue; var s = o.AddComponent<MachineScreen>(); s.type = d.type; s.Play(r); s.Step(time); }
        }
        static void Person(Transform t, Vector3 at, float yaw, Act act) { var g = new GameObject("Guest"); g.transform.SetParent(t, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); var b = g.AddComponent<PersonBody>(); b.Init(Look.For(Role.Guest)); b.act = act; b.PoseAt(.4f); }
        static void Save(Transform stage, string file, Quaternion rot, float aim, float size, int w, int h) { var t = new Texture2D(w, h, TextureFormat.RGB24, false); Shoot(stage, rot, new Vector3(0, aim, 0), size, w, h, t, 0, 0); File.WriteAllBytes(Path.Combine(Dir, file + ".png"), t.EncodeToPNG()); Object.DestroyImmediate(t); }
        static void Shoot(Transform stage, Quaternion rot, Vector3 at, float size, int w, int h, Texture2D sheet, int x, int y)
        {
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.transform.SetParent(stage); cam.enabled = false; cam.orthographic = true; cam.orthographicSize = size; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.165f, .255f, .333f); cam.nearClipPlane = 1; cam.farClipPlane = 110; cam.allowMSAA = true;
            var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; data.renderShadows = true; cam.transform.SetPositionAndRotation(Far + at - rot * Vector3.forward * 45, rot);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, w, h), x, y); RenderTexture.active = old; cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(cam.gameObject);
        }
    }
}
