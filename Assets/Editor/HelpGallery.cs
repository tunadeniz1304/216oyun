using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;
using Button = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace Casino.EditorTools
{
    /// Göstergelerin açıklaması, "?" yardımı ve Snap düğmesi (#415). Yardımda yazan her tuşa gerçekten basar ve işe yaradığına bakar:
    /// yardıma denenmeyen bir tuş eklenirse galeri söyler. Resimler Builds/help_*.png.
    public static class HelpGallery
    {
        [MenuItem("Casino/Yardım Galerisi")]
        public static void Run() => PlayGallery.Run("YARDIM", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static BuildController B => BuildController.I;
        static IsoCamera Cam => IsoCamera.I;
        static Keyboard keys;
        static Mouse mouse;
        static PlacedItem Table => W.items.Values.First(p => p.data.type == "hilo");

        internal static void Devices()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keys = InputSystem.AddDevice<Keyboard>();
            keys.MakeCurrent();
            mouse = InputSystem.AddDevice<Mouse>();
            mouse.MakeCurrent();
        }

        static IEnumerator Walk()
        {
            Devices();

            GameRunner.I.StartNew(); yield return 10;
            Click(Root.Q(className: "map-buy")); yield return 2;
            IntroStage.I.End(); yield return 20;
            G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 20000, "Test");
            var d = Catalog.Get("hilo").NewData();
            d.x = d.z = 0;
            W.Add(d); yield return 30;

            // ---------- göstergeler ----------
            foreach (var (w, h) in new[] { (1920, 1080), (1280, 720), (1024, 768) })
            {
                Size(w, h); yield return 12;
                foreach (var (stat, name, about) in TycoonHud.Gauges)
                {
                    var gauge = Root.Q("gauge " + stat);
                    Check(Tip == null, $"{stat}: fare gelmeden açıklama açık");
                    Over(gauge, true); yield return 8;
                    Check(Tip?.Q<Label>().text == $"{name}: {about}" + (stat == Stat.Heat ? GaugeInfo.HeatNote(Game.I) : stat == Stat.Satisfaction ? $" Now: {GaugeInfo.JoyState(G.Get(stat))}." : ""), $"{stat} açıklaması çıkmadı: {Tip?.Q<Label>().text}");
                    if (Tip == null) continue;
                    var screen = Root.worldBound;
                    Check(Tip.worldBound.xMin >= screen.xMin && Tip.worldBound.xMax <= screen.xMax && Tip.worldBound.yMin >= gauge.worldBound.yMax, $"{stat} açıklaması yerinde değil: {Tip.worldBound}");
                    LangGallery.Look($"{stat} {w}");
                    if (stat is Stat.Heat or Stat.Trust) Shot($"help_tip_{stat}_{w}");
                    Over(gauge, false); yield return 3;
                }
                Click(Help); yield return 8;
                Check(Hud.I.HelpOpen, "yardım açılmadı");
                foreach (var (_, name, _) in TycoonHud.Gauges) Check(Root.Q(className: "help").Query<Label>(className: "help-key").ToList().Any(l => l.text == name), $"yardımda {name} yok");
                LangGallery.Look($"yardım {w}");
                Shot($"help_window_{w}");
                Click(Help); yield return 5;
            }
            Size(1280, 720); yield return 20;

            // ---------- Snap düğmesi ----------
            var snap = Root.Q(className: "br").Query(className: "btn").ToList().Find(b => b.tooltip == "Snap (G)");
            Check(snap != null && snap.resolvedStyle.display == DisplayStyle.Flex && snap.ClassListContains("on") && B.snap, "Snap düğmesi yok ya da açık başlamadı");
            Click(snap); yield return 5;
            Check(!B.snap && !snap.ClassListContains("on"), "Snap düğmesi kapatmadı");
            Shot("help_snap_off");
            Click(snap); yield return 5;
            Check(B.snap && snap.ClassListContains("on"), "Snap düğmesi açmadı");

            // ---------- yardımdaki her tuş ----------
            foreach (var (key, _) in TycoonHud.HelpKeys)
            {
                if (key is "L" or "Drag on the floor" or "Click a guest" or "Click a table") continue; // L gece, en sonda; ötekileri toplu seçim, güvenlik ve masa galerileri dener
                if (!tries.TryGetValue(key, out var go)) { Problems.Add($"yardımdaki \"{key}\" denenmiyor"); continue; }
                for (var e = go(); e.MoveNext();) yield return e.Current;
                Debug.Log($"YARDIM tuş {key} denendi");
                B.Cancel(); B.Select(null); yield return 5;
            }

            var staff = G.Find<Staff>();
            staff.FillTables(); yield return 5;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 10;
            Check(snap.resolvedStyle.display == DisplayStyle.None, "Snap düğmesi gece duruyor");
            for (var e = Tap(Key.L); e.MoveNext();) yield return e.Current;
            Check(G.LightsOff, "L ışığı kapatmadı");
            for (var e = Tap(Key.L); e.MoveNext();) yield return e.Current;
            Check(!G.LightsOff, "L ışığı açmadı");

            // ---------- rapor: para her yerde Cash ----------
            G.SkipNight(); yield return 10;
            Check(Root.Q(className: "rp-till")?.Q<Label>(className: "rp-sum-name")?.text == "Cash", "raporda para Cash değil");
            Shot("help_report");

            // eski modlarda düğme yok, yardım eskisi gibi
            GameRunner.I.OpenBackRoom(); yield return 10;
            snap = Root.Q(className: "bl").Query(className: "btn").ToList().Find(b => b.Q<Label>()?.text == "Snap");
            Check(snap == null || snap.resolvedStyle.display == DisplayStyle.None, "eski modda Snap düğmesi görünüyor");
            Check(!Root.Q(className: "help").ClassListContains("wide"), "eski modun yardımı değişti");
            GameRunner.I.BackToHouseEdge(); yield return 5;
        }

        internal static VisualElement Help => Root.Q(className: "tr").Query(className: "btn").ToList()[^2];
        /// Görünen açıklama, yoksa null.
        static VisualElement Tip => Root.Q(className: "he-tip") is { } t && t.resolvedStyle.display == DisplayStyle.Flex ? t : null;

        static void Over(VisualElement e, bool on)
        {
            using EventBase move = on ? PointerEnterEvent.GetPooled() : PointerLeaveEvent.GetPooled();
            move.target = e;
            e.SendEvent(move);
        }

        // ---------- tuşlar ----------
        static readonly Dictionary<string, Func<IEnumerator>> tries = new()
        {
            ["Space"] = Pause, ["Esc"] = Menu, ["1 / 2 / 3"] = Speed, ["Q / E"] = () => Turn(false), ["Shift + Q / E"] = () => Turn(true), ["Shift + click"] = Several, ["Ctrl + D"] = Copy,
            ["Ctrl + Z"] = Undo, ["Ctrl + Y"] = Undo, ["G"] = Snap, ["V"] = Walls, ["Z / X"] = Camera, ["F"] = Fit, ["Right drag, wheel"] = MoveCamera, ["W A S D"] = Slide, ["Delete"] = Remove, ["H"] = Heat, ["P"] = Photo
        };

        internal static IEnumerator Tap(params Key[] k)
        {
            InputSystem.QueueStateEvent(keys, new KeyboardState(k)); yield return 3;
            InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return 3;
        }
        static void Point(Vector2 px, Button? down = null, float wheel = 0)
        {
            var s = new MouseState { position = px, scroll = new Vector2(0, wheel) };
            if (down is { } b) s = s.WithButton(b);
            InputSystem.QueueStateEvent(mouse, s);
        }
        /// Salonun ortasındaki boş zemin.
        static Vector2 Floor(float x, float z) => Cam.cam.WorldToScreenPoint(new Vector3(x, 0, z));

        static IEnumerator Pause()
        {
            int was = Sim.Speed;
            for (var e = Tap(Key.Space); e.MoveNext();) yield return e.Current;
            Check(Sim.Speed == 0, "Space durdurmadı");
            for (var e = Tap(Key.Space); e.MoveNext();) yield return e.Current;
            Check(Sim.Speed == was, "Space sürdürmedi");
        }
        static IEnumerator Menu()
        {
            for (var e = Tap(Key.Escape); e.MoveNext();) yield return e.Current;
            Check(PauseMenu.On, "Esc menüyü açmadı");
            for (var e = Tap(Key.Escape); e.MoveNext();) yield return e.Current;
            Check(!PauseMenu.On, "Esc menüyü kapatmadı");
        }
        static IEnumerator Speed()
        {
            foreach (var (k, n) in new[] { (Key.Digit2, 2), (Key.Digit3, 3), (Key.Digit1, 1) })
            {
                for (var e = Tap(k); e.MoveNext();) yield return e.Current;
                Check(Sim.Speed == n, $"{n} tuşu hızı değiştirmedi");
            }
        }
        static IEnumerator Turn(bool fine)
        {
            B.Select(Table); yield return 3;
            float was = Table.data.rot, step = fine ? 15 : 45;
            for (var e = fine ? Tap(Key.LeftShift, Key.E) : Tap(Key.E); e.MoveNext();) yield return e.Current;
            Check(Mathf.Approximately(Mathf.DeltaAngle(was, Table.data.rot), step), $"E {step} derece çevirmedi: {was} {Table.data.rot}");
            for (var e = fine ? Tap(Key.LeftShift, Key.Q) : Tap(Key.Q); e.MoveNext();) yield return e.Current;
            Check(Mathf.Approximately(Mathf.DeltaAngle(was, Table.data.rot), 0), $"Q geri çevirmedi: {was} {Table.data.rot}");
        }
        static IEnumerator Several()
        {
            int n = W.data.items.Count;
            B.BeginPlace(Catalog.Get("chair")); yield return 3;
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.LeftShift)); yield return 2;
            // komut satırında ekran ölçüsü resimden farklıdır: bazı noktalar arayüzün üstünde sanılır, sıradakine geçilir
            foreach (var at in new[] { new Vector2(-2.5f, 0), new Vector2(2.5f, 0), new Vector2(0, -2.2f), new Vector2(2, -2), new Vector2(-1, -2.2f), new Vector2(2.5f, 1.5f) })
            {
                if (W.data.items.Count >= n + 2) break;
                var px = Floor(at.x, at.y);
                Point(px); yield return 6;
                Point(px, Button.Left); yield return 3;
                Point(px); yield return 4;
            }
            Check(W.data.items.Count == n + 2 && B.mode == BuildController.Mode.Place, $"Shift + click art arda koymadı: {n} {W.data.items.Count} {B.mode} {B.problem}");
            InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return 3;
        }
        static IEnumerator Copy()
        {
            B.Select(Table); yield return 3;
            for (var e = Tap(Key.LeftCtrl, Key.D); e.MoveNext();) yield return e.Current;
            Check(B.mode == BuildController.Mode.Place && B.ghost && B.ghost.data.type == "hilo", "Ctrl + D kopyalamadı");
        }
        static IEnumerator Undo()
        {
            var d = Catalog.Get("chair").NewData();
            d.x = 0; d.z = -2.5f;
            W.Add(d); yield return 3;
            int n = W.data.items.Count;
            for (var e = Tap(Key.LeftCtrl, Key.Z); e.MoveNext();) yield return e.Current;
            Check(W.data.items.Count == n - 1, "Ctrl + Z geri almadı");
            for (var e = Tap(Key.LeftCtrl, Key.Y); e.MoveNext();) yield return e.Current;
            Check(W.data.items.Count == n, "Ctrl + Y ileri almadı");
            W.Undo(); yield return 3;
        }
        static IEnumerator Snap()
        {
            for (int i = 0; i < 2; i++)
            {
                bool was = B.snap;
                for (var e = Tap(Key.G); e.MoveNext();) yield return e.Current;
                Check(B.snap != was, "G ızgarayı değiştirmedi");
            }
        }
        static IEnumerator Walls()
        {
            for (int i = 0; i < 2; i++)
            {
                bool was = W.WallsDown;
                for (var e = Tap(Key.V); e.MoveNext();) yield return e.Current;
                Check(W.WallsDown != was, "V duvarları değiştirmedi");
            }
        }
        static IEnumerator Camera()
        {
            float was = Cam.Yaw;
            for (var e = Tap(Key.X); e.MoveNext();) yield return e.Current;
            Check(Mathf.Abs(Mathf.DeltaAngle(was, Cam.Yaw)) > 80, "X kamerayı çevirmedi");
            for (var e = Tap(Key.Z); e.MoveNext();) yield return e.Current;
            Check(Mathf.Approximately(Mathf.DeltaAngle(was, Cam.Yaw), 0), "Z kamerayı geri çevirmedi");
            yield return 40;
        }
        static IEnumerator MoveCamera()
        {
            for (var e = Tap(Key.F); e.MoveNext();) yield return e.Current;
            yield return 40;
            var mid = Floor(0, 0);
            var was = Cam.transform.position;
            Point(mid); yield return 4;
            Point(mid, Button.Right); yield return 4;
            Point(mid + new Vector2(120, 0), Button.Right); yield return 20;
            Point(mid + new Vector2(120, 0)); yield return 4;
            Check((Cam.transform.position - was).magnitude > .5f, "sağ tuşla sürükleme kamerayı taşımadı");
            float size = Cam.cam.orthographicSize;
            for (int i = 0; i < 4; i++) { Point(mid, null, 1); yield return 1; Point(mid); yield return 2; }
            yield return 30;
            Check(Cam.cam.orthographicSize < size * .9f, $"tekerlek yakınlaştırmadı: {size} {Cam.cam.orthographicSize}");
        }
        internal static IEnumerator Slide()
        {
            foreach (var k in new[] { Key.W, Key.A, Key.S, Key.D, Key.UpArrow, Key.LeftArrow, Key.DownArrow, Key.RightArrow })
            {
                var was = Cam.transform.position;
                InputSystem.QueueStateEvent(keys, new KeyboardState(k));
                for (float end = Time.realtimeSinceStartup + .4f; Time.realtimeSinceStartup < end;) yield return 1;
                InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return 3;
                Check((Cam.transform.position - was).magnitude > .2f, $"{k} kamerayı kaydırmadı");
            }
            Cam.Frame();
        }
        internal static IEnumerator Remove()
        {
            var d = Catalog.Get("chair").NewData();
            d.x = 0; d.z = -2.5f;
            var chair = W.Add(d); yield return 3;
            int n = W.data.items.Count, cash = G.Cash;
            B.Select(chair); yield return 3;
            for (int i = 0; i < 2; i++) for (var e = Tap(Key.Delete); e.MoveNext();) yield return e.Current; // ilki sorar, ikincisi satar
            Check(W.data.items.Count == n - 1 && G.Cash > cash, $"Delete satmadı: {n} {W.data.items.Count}, kasa {cash} {G.Cash}");
        }
        static IEnumerator Heat()
        {
            var map = Root.Q(className: "br").Query(className: "btn").ToList().Find(b => b.tooltip.StartsWith("Heat map"));
            foreach (bool on in new[] { true, false }) { for (var e = Tap(Key.H); e.MoveNext();) yield return e.Current; Check(map.ClassListContains("on") == on, "H ısı haritasını değiştirmedi"); }
        }
        static IEnumerator Photo()
        {
            foreach (bool on in new[] { true, false }) { for (var e = Tap(Key.P); e.MoveNext();) yield return e.Current; Check(PhotoMode.On == on, "P fotoğraf modunu değiştirmedi"); yield return 5; }
        }
        static IEnumerator Fit()
        {
            Cam.Zoom(.4f); for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end;) yield return 1; // kamera kareyle değil süreyle yerleşir
            float size = Cam.cam.orthographicSize;
            for (var e = Tap(Key.F); e.MoveNext();) yield return e.Current;
            for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end;) yield return 1;
            Check(Cam.cam.orthographicSize > size * 1.5f, $"F salonu sığdırmadı: {size} {Cam.cam.orthographicSize}");
        }
    }
}
