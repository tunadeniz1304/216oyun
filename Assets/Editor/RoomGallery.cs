using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.EditorTools
{
    /// Oyunu gerçekten açar, üç odayı pencereden sırayla alır, döşer, bir gece oynatır ve her adımı Builds/rooms_*.png olarak çeker.
    /// Müşterilerin odalara gerçekten girdiğini de sayar. Oyuncunun kaydına dokunmaz. Komut satırından -quit olmadan çalıştırılır.
    public static class RoomGallery
    {
        [MenuItem("Casino/Oda Galerisi")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene("Assets/Scenes/Casino.unity");
            problems.Clear();
            Saves.Dir = Path.Combine(Path.GetTempPath(), "HouseEdgeRooms_" + Guid.NewGuid().ToString("N"));
            Application.logMessageReceived += Listen;
            walk = Walk();
            wait = 0;
            EditorApplication.update += Step;
            EditorApplication.EnterPlaymode();
        }

        static IEnumerator walk;
        static int wait;
        static readonly List<string> problems = new();
        static PanelSettings panel;
        static VisualElement root;
        static Game G => Game.I;
        static World W => World.I;

        static void Listen(string text, string stack, LogType type)
        {
            if ((type is LogType.Error or LogType.Exception or LogType.Assert) && !stack.Contains("UnityEditor.Search")) problems.Add("Konsol: " + text);
        }
        static void Check(bool ok, string what) { if (!ok) problems.Add(what); }

        static void Step()
        {
            if (!EditorApplication.isPlaying || wait-- > 0) return;
            bool more;
            try { more = walk.MoveNext(); } catch (Exception e) { problems.Add(e.ToString()); more = false; }
            if (more) { wait = walk.Current is int n ? n : 1; return; }

            EditorApplication.update -= Step;
            Application.logMessageReceived -= Listen;
            if (Directory.Exists(Saves.Dir)) Directory.Delete(Saves.Dir, true);
            foreach (var p in problems) Debug.Log("ODA SORUN " + p);
            Debug.Log(problems.Count == 0 ? "ODA OK" : $"ODA {problems.Count} SORUN");
            if (Application.isBatchMode) { EditorApplication.Exit(problems.Count == 0 ? 0 : 1); return; }
            EditorApplication.ExitPlaymode();
            Saves.Dir = null;
        }

        // ---------- gezinti ----------
        static IEnumerator Walk()
        {
            while (!TycoonHud.I || !GameRunner.I || !IsoCamera.I) yield return 1;
            yield return 5;
            var doc = TycoonHud.I.GetComponent<UIDocument>();
            panel = Object.Instantiate(doc.panelSettings);
            doc.panelSettings = panel;
            root = doc.rootVisualElement;
            Size(1280, 720);
            yield return 5;

            GameRunner.I.StartNew();
            yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            yield return 60;
            Check(W.data.rooms.Count == 0, "arka oda odasız başlamalı");
            Put("hilo", -1.6f, 1.2f);
            Put("barbut", -.9f, -2.2f);
            G.SkipNight(); // ilk gece geçsin
            G.NextDay();
            yield return Quiet();
            Shot("0_before");

            // pencere: para azken ve yeterken
            G.Set(Stat.Cash, 900, "Test");
            Click(MenuButton("Rooms"));
            yield return 60;
            Shot("panel_poor");
            G.Set(Stat.Cash, 9000, "Test");
            yield return 60;
            Shot("panel_rich");
            Fits("panel_rich");

            var before = W.data.items.ToDictionary(i => i.id, i => (W.items[i.id].transform.position, JsonUtility.ToJson(i)));
            var door = Crowd.I.DoorInside;
            float street = Street.RoadX;
            int n = 0;
            foreach (var kind in new[] { RoomKind.Toilet, RoomKind.Bar, RoomKind.Front })
            {
                int cash = G.Cash;
                Click(BuyButton(kind));
                yield return 8;
                Check(Rooms.Has(kind) && G.Cash == cash - RoomDefs.Of(kind).price, $"{kind} alınamadı: {G.Cash}");
                if (kind == RoomKind.Bar) Shot("panel_two");
                Click(MenuButton("Rooms"));
                yield return Quiet();
                Shot($"{++n}_{kind.ToString().ToLowerInvariant()}_empty");
                foreach (var (id, was) in before) Check(W.items[id].transform.position == was.position && JsonUtility.ToJson(W.items[id].data) == was.Item2, $"{kind}: {W.items[id].data.type} yerinden oynadı");
                Check(Crowd.I.DoorInside == door && Street.RoadX == street, $"{kind}: kapı ya da sokak kaydı");
                Furnish(kind);
                yield return Quiet();
                Shot($"{n}_{kind.ToString().ToLowerInvariant()}");
                Click(MenuButton("Rooms"));
                yield return 6;
            }
            Shot("panel_all");
            Fits("panel_all");
            Click(MenuButton("Rooms"));
            yield return 5;

            // yakından ve öbür yönlerden
            foreach (var kind in new[] { RoomKind.Front, RoomKind.Toilet, RoomKind.Bar })
            {
                var r = Rooms.Area(kind).Value;
                yield return Look(new Vector3(r.center.x, 0, r.center.y + .4f), 2.9f);
                Shot("near_" + kind.ToString().ToLowerInvariant());
            }
            IsoCamera.I.Frame();
            for (int i = 1; i < 4; i++)
            {
                IsoCamera.I.Turn(1);
                yield return Quiet();
                Shot("turn" + i);
            }
            IsoCamera.I.Turn(1);
            yield return Quiet();

            // kaydet, menüye dön, sür
            string rooms = JsonUtility.ToJson(W.data);
            G.Set(Stat.Cash, 3400, "Test");
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return 5;
            Check(JsonUtility.ToJson(W.data) == rooms, "kayıttan açılan salon aynı değil");
            Check(HallPlan.All(W.data).yMin < -8, "kayıttan açılan bina odasız");

            // gece
            var staff = G.Find<Staff>();
            staff.ForceHire(Role.Bartender);
            staff.ForceHire(Role.Dealer);
            var tables = W.data.items.Where(Staff.NeedsDealer).ToList();
            for (int i = 0; i < tables.Count; i++) staff.Assign(staff.All.Where(w => w.Role == Role.Dealer).ElementAt(i), tables[i].id);
            G.Set(Stat.Reputation, 70, "Test");
            yield return 10;
            Check(G.WhyClosed() == null, "gece açılamıyor: " + G.WhyClosed());
            G.OpenNight();
            Hud.I.SetSpeed(1);
            var seen = new Dictionary<RoomKind, HashSet<Agent>>();
            int shots = 0;
            while (G.Phase == Phase.Night)
            {
                foreach (var a in Crowd.I.all)
                {
                    if (a.role != Role.Guest || Rooms.At(a.Pos2) is not { } at) continue;
                    if (!seen.TryGetValue(at, out var who)) seen[at] = who = new HashSet<Agent>();
                    who.Add(a);
                }
                bool inBar = Crowd.I.all.Any(a => a.role == Role.Guest && a.Using && a.seat.spec.kind == SeatKind.Bar), inToilet = Crowd.I.all.Any(a => a.role == Role.Guest && Rooms.At(a.Pos2) == RoomKind.Toilet && a.StateName == "Think");
                if (shots == 0 && G.Clock > 24) { shots++; Shot("night_1"); }
                if (shots == 1 && inBar) { shots++; Shot("night_bar"); }
                if (shots == 2 && inToilet) { shots++; Shot("night_toilet"); }
                if (shots == 3 && inBar && inToilet) { shots++; Shot("night_both"); }
                yield return 1;
            }
            var visits = G.Find<RoomVisits>();
            Debug.Log($"ODA gece: {G.Find<NightShift>().Sim?.Guests.Count} müşteri. İçeri giren: " + string.Join(", ", seen.Select(x => $"{x.Key} {x.Value.Count}")) + $". Uğrama: bar {visits.Count(RoomKind.Bar)}, tuvalet {visits.Count(RoomKind.Toilet)}, kahvehane {visits.Count(RoomKind.Front)}. Çekilen {shots}/4");
            foreach (var kind in new[] { RoomKind.Bar, RoomKind.Toilet, RoomKind.Front }) Check(seen.ContainsKey(kind), $"{kind} odasına kimse girmedi");
            while (G.Phase == Phase.Closing) yield return 1;
            yield return 5;
            Check(G.Report.lines.Any(l => l.why == "Rent" && l.amount == -65), "raporda kira yok");
            Shot("report");
            G.NextDay();
            yield return Quiet();
            Shot("next_day");
            GameRunner.I.ToMenu();
            yield return 4;

            // eski modlar eskisi gibi
            GameRunner.I.OpenFree();
            yield return Quiet();
            Check(W.data.rooms.Count == 0, "Serbest Mod'da oda var");
            Shot("old_free");
            Story.I.NewGame(1);
            yield return Quiet();
            Shot("old_backroom");
        }

        /// Kamera ve gündüz ışığı yerine otursun.
        static int Quiet() => 70;
        static int Look(Vector3 at, float size) { IsoCamera.I.target = at; IsoCamera.I.size = size; return Quiet(); }

        static void Furnish(RoomKind kind)
        {
            var r = Rooms.Area(kind).Value;
            if (kind == RoomKind.Toilet)
            {
                Put("wc", r.xMax - .38f, r.yMin + .5f, 90, d => d.variant = 1);
                Put("wc", r.xMax - .38f, r.yMin + 1.35f, 90, d => d.variant = 1);
                Put("wc", r.xMax - .3f, r.yMin + 2.5f, 90);
            }
            else if (kind == RoomKind.Bar)
            {
                Put("bar", r.xMax - 1.55f, r.yMin + 1.7f, 90, d => d.len = 2.8f);
                Put("barshelf", r.xMax - .17f, r.yMin + 1.7f, 90, d => d.len = 2.4f);
                Put("plant", r.xMin + .35f, r.yMin + .35f);
                Wall("neon", -2, 6.2f, d => { d.variant = 3; d.h = 2.45f; });
            }
            else
            {
                Put("round", r.xMin + .95f, r.yMin + 1f, 20, d => { d.variant = 1; d.seats = 3; });
                Put("tea", r.xMax - .35f, r.yMin + 2.3f, 90);
                Put("plant", r.xMin + .3f, r.yMin + 3.3f);
            }
        }

        static void Put(string type, float x, float z, float rot = 0, Action<ItemData> set = null)
        {
            var d = Catalog.Get(type).NewData();
            d.x = x; d.z = z; d.rot = rot;
            set?.Invoke(d);
            W.ClampToRoom(d);
            if (!W.CanPlace(d, out var why)) { problems.Add($"{type} ({x}, {z}) konamadı: {why}"); return; }
            W.Add(d);
        }
        static void Wall(string type, int host, float u, Action<ItemData> set) => Put(type, 0, 0, 0, d => { d.host = host; d.u = u; set(d); d.u = W.ClampU(d, d.u, World.WallHalf(d).x); });

        static VisualElement MenuButton(string text) => root.Query(className: "he-menu").ToList().Find(b => b.Q<Label>().text == text);
        static VisualElement BuyButton(RoomKind kind) => root.Query(className: "rooms-card").ToList().Find(c => c.Q<Label>(className: "rooms-name").text == RoomDefs.Of(kind).name)?.Q(className: "rooms-buy");

        static void Click(VisualElement e)
        {
            if (e == null) { problems.Add("tıklanacak öğe yok"); return; }
            using var click = ClickEvent.GetPooled();
            click.target = e;
            e.SendEvent(click);
        }

        /// Penceredeki her yazı sığıyor mu, pencere ekranda mı?
        static void Fits(string name)
        {
            var window = root.Q(className: "he-window");
            if (window == null) { problems.Add($"{name}: pencere yok"); return; }
            var screen = window.parent.worldBound;
            var box = window.worldBound;
            if (box.xMin < screen.xMin || box.yMin < screen.yMin || box.xMax > screen.xMax || box.yMax > screen.yMax) problems.Add($"{name}: pencere ekrandan taşıyor {box}");
            foreach (var l in window.Query<Label>().ToList())
            {
                var r = l.contentRect;
                var need = l.MeasureTextSize(l.text, r.width, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                var one = l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                bool wraps = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                if (wraps ? need.y > r.height + 1 : one.x > r.width + 1) problems.Add($"{name}: '{l.text}' kesiliyor");
                if (l.worldBound.xMax > box.xMax || l.worldBound.yMax > box.yMax) problems.Add($"{name}: '{l.text}' pencereden taşıyor");
            }
            Debug.Log($"ODA {name}: ekran {screen.width:0}x{screen.height:0}, pencere {box.width:0}x{box.height:0}");
        }

        // ---------- resim ----------
        static RenderTexture ui, hall;

        static void Size(int w, int h)
        {
            ui = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            hall = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            panel.targetTexture = ui;
            panel.clearColor = true;
            panel.colorClearValue = Color.clear;
            IsoCamera.I.cam.targetTexture = hall;
        }

        static Color32[] Read(RenderTexture rt)
        {
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = old;
            var a = t.GetPixels32();
            Object.DestroyImmediate(t);
            return a;
        }

        static void Shot(string name)
        {
            IsoCamera.I.cam.Render();
            Color32[] top = Read(ui), back = Read(hall);
            for (int i = 0; i < top.Length; i++)
            {
                float a = 1 - top[i].a / 255f;
                byte Over(byte t, byte b) => (byte)Mathf.Clamp(t + b * a, 0, 255);
                top[i] = new Color32(Over(top[i].r, back[i].r), Over(top[i].g, back[i].g), Over(top[i].b, back[i].b), 255);
            }
            var t = new Texture2D(ui.width, ui.height, TextureFormat.RGB24, false);
            t.SetPixels32(top);
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, $"rooms_{name}.png"), t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }
    }
}
