using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Oyunu gezer ve her ekranın arayüz ağacını olduğu gibi Builds/ui-export içine yazar (#1176): sınıflar, C#'ın verdiği ölçüler, yazılar, kodla çizilen resimler.
    /// Web sayfalarını bundan Tools/export_ui.py üretir. Yeni ekran eklemek için Walk'a bir See satırı yeter.
    public static class UiExport
    {
        [MenuItem("Casino/Arayüzü Web'e Aktar")]
        public static void Run() => PlayGallery.Run("ARAYUZ", Walk);

        static Game G => Game.I;
        static string Dir => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "ui-export");

        // ---------- gezinti ----------
        static IEnumerator Walk()
        {
            if (Directory.Exists(Dir)) Directory.Delete(Dir, true);
            Directory.CreateDirectory(Path.Combine(Dir, "img"));
            order = 0;
            var text = Settings.Text;
            Settings.Text = TextSize.Normal;
            Size(1920, 1080); yield return 30;

            // ana menü
            for (var e = See("menu", "Main menu", "menu"); e.MoveNext();) yield return e.Current;
            Click(Item("Settings")); yield return 5;
            foreach (var name in new[] { "Sound", "Screen", "Play" })
            {
                Click(Root.Q(className: "ps-tabs").Query<Label>(className: "tab").ToList().Find(t => t.text == name)); yield return 5;
                for (var e = See("settings_" + name.ToLowerInvariant(), "Settings: " + name, "menu"); e.MoveNext();) yield return e.Current;
            }
            PauseMenu.I.Back(); yield return 5;
            Click(Item("New game")); yield return 20;
            for (var e = See("new_game", "New game", "menu"); e.MoveNext();) yield return e.Current;

            // ilk gün
            GameRunner.I.StartNew(); yield return 15;
            G.Core.seed = 7;
            for (var e = See("map", "City map", null); e.MoveNext();) yield return e.Current;
            Click(Root.Q(className: "map-buy")); yield return 3;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            yield return 200;
            for (var e = See("first_day", "First day", "day1"); e.MoveNext();) yield return e.Current;

            // kulüp: dolu mekân
            G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi"); yield return 5;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            G.Find<FirstNight>().EndTour();
            ClubVenue.Furnish(G);
            G.Set(Stat.Cash, 48250, "Test"); G.Set(Stat.Reputation, 58, "Test"); G.Set(Stat.Satisfaction, 72, "Test"); G.Set(Stat.Trust, 64, "Test");
            G.Find<CareerBook>().Invent(24);
            yield return 200;
            TycoonHud.I.CloseWindow(); yield return 5;
            foreach (int heat in new[] { 10, 45, 85 })
            {
                G.Set(Stat.Heat, heat, "Test"); yield return 90;
                for (var e = See("day_heat" + heat, $"Day, heat {heat}", "day2"); e.MoveNext();) yield return e.Current;
            }
            G.Set(Stat.Heat, 10, "Test"); yield return 90;
            foreach (var (_, _, sections) in Hud.DrawerGroups)
            {
                var tab = Hud.I.TabOf(sections[0]);
                if (tab.resolvedStyle.display == DisplayStyle.None) continue;
                Click(tab); yield return 12;
                for (var e = See("shop_" + Plain(tab.tooltip), "Shop: " + tab.tooltip, "day2"); e.MoveNext();) yield return e.Current;
            }
            BuildController.I.Select(World.I.items.Values.First(p => p.data.type == "roulette")); yield return 12;
            for (var e = See("item", "Item panel", "day2"); e.MoveNext();) yield return e.Current;
            BuildController.I.Select(null); yield return 5;
            foreach (var name in new[] { "Staff", "Rooms", "Venue", "Loans", "Ranking", "Stats", "Career" })
            {
                var button = MenuButton(name);
                if (button == null || button.resolvedStyle.display == DisplayStyle.None) continue;
                Click(button); yield return 15;
                if (Root.Q("window") == null) { Problems.Add(name + " penceresi açılmadı"); continue; }
                for (var e = See(Plain(name), name, "day2"); e.MoveNext();) yield return e.Current;
                foreach (var (tab, title) in new[] { ("Hire", "Hire"), ("Look", "Venue look") })
                {
                    if (tab == "Hire" != (name == "Staff") || tab == "Look" != (name == "Venue")) continue;
                    Click(Root.Q("window").Query(className: "btn").ToList().Find(b => b.Q<Label>()?.text == tab)); yield return 15;
                    for (var e = See(Plain(title), title, "day2"); e.MoveNext();) yield return e.Current;
                }
                TycoonHud.I.CloseWindow(); yield return 5;
            }
            Click(Root.Q(className: "tr").Query(className: "btn").ToList()[^2]); yield return 8;
            for (var e = See("help", "Help", "day2"); e.MoveNext();) yield return e.Current;
            Click(Root.Q(className: "help").Q(className: "x")); yield return 5;

            // olay kartı
            KeepCard = true;
            string why = G.Find<Tycoon.Events>().Try("5.1");
            Check(why == null, "5.1 açılmadı: " + why); yield return 25;
            for (var e = See("event", "Event card", "day2"); e.MoveNext();) yield return e.Current;
            G.Find<Tycoon.Events>().Pick(G.Find<Tycoon.Events>().Card.choices[0].key); yield return 25;
            for (var e = See("event_result", "Event result", "day2"); e.MoveNext();) yield return e.Current;
            G.Find<Tycoon.Events>().Continue(); KeepCard = false; yield return 20;

            // gece
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            while (G.Phase == Phase.Night && G.Clock < 25) yield return 1;
            foreach (int heat in new[] { 10, 45, 85 })
            {
                G.Set(Stat.Heat, heat, "Test"); yield return 90;
                for (var e = See("night_heat" + heat, $"Night, heat {heat}", "night2"); e.MoveNext();) yield return e.Current;
            }
            G.Set(Stat.Heat, 10, "Test");
            PauseMenu.I.Open(); yield return 10;
            for (var e = See("pause", "Paused", "night2"); e.MoveNext();) yield return e.Current;
            Click(Item("Load")); yield return 10;
            for (var e = See("load", "Load a save", "night2"); e.MoveNext();) yield return e.Current;
            PauseMenu.I.Close(); yield return 5;
            for (int i = 0; G.Phase is Phase.Night or Phase.Closing && i < 200; i++) { G.SkipNight(); yield return 3; }
            yield return 60;
            Check(G.Phase == Phase.Report, "gece raporu gelmedi: " + G.Phase);
            for (var e = See("report", "Night report", "dawn2"); e.MoveNext();) yield return e.Current;
            G.NextDay(); yield return 20;

            // kumarhane ve son
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 5;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            G.Find<FirstNight>().EndTour();
            CasinoVenue.Furnish(G); G.Set(Stat.Cash, 236400, "Test"); yield return 200;
            for (var e = See("casino", "Casino, day", "day3"); e.MoveNext();) yield return e.Current;
            G.GameOver(Game.NightsDone); yield return 30;
            for (var e = See("ending", "Ending", "day3"); e.MoveNext();) yield return e.Current;
            Click(Root.Query(className: "cr-tab").ToList().Find(b => b.Q<Label>().text.StartsWith("Badges"))); yield return 20;
            for (var e = See("badges", "Badges", "day3"); e.MoveNext();) yield return e.Current;
            Settings.Text = text;
            Debug.Log("ARAYUZ yazıldı: " + Dir);
        }

        static VisualElement Item(string text) => Root.Query(className: "menu").ToList().Find(m => m.Q<Label>().text == text);
        static string Plain(string s) => s.ToLowerInvariant().Replace(" and ", "_").Replace(' ', '_');

        /// Ekranı iki yazı boyuyla yazar. hall: arkadaki salon resminin adı, aynı ad bir kez çekilir; yoksa arkası düzdür.
        static IEnumerator See(string name, string title, string hall)
        {
            bool held = Sim.Paused;
            Sim.Paused = true;
            foreach (var size in new[] { TextSize.Normal, TextSize.Large })
            {
                Settings.Text = size; yield return 25;
                string file = size == TextSize.Normal ? name : name + "_large";
                Shot("uiweb_" + file);
                if (hall != null && !File.Exists(Path.Combine(Dir, hall + ".jpg"))) Hall(hall);
                for (var e = Write(file, title, hall); e.MoveNext();) yield return e.Current;
            }
            Settings.Text = TextSize.Normal; yield return 10;
            Sim.Paused = held;
        }

        static void Hall(string name)
        {
            var cam = IsoCamera.I.cam;
            cam.Render();
            var old = RenderTexture.active;
            RenderTexture.active = cam.targetTexture;
            var t = new Texture2D(cam.targetTexture.width, cam.targetTexture.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(Dir, name + ".jpg"), t.EncodeToJPG(82));
            Object.DestroyImmediate(t);
        }

        // ---------- ağaç ----------
        sealed class Node
        {
            public VisualElement e; public Rect at; public string image, art; public List<Node> kids = new();
        }

        static int order; // ekranların listedeki sırası
        static IEnumerator Write(string file, string title, string hall)
        {
            var all = new List<Node>();
            var root = Read(Root, all);
            var texts = all.ToDictionary(n => n, n => Describe(n.e));
            for (var e = Pictures(all); e.MoveNext();) yield return e.Current;
            var o = new StringBuilder($"{{\"order\":{order++},\"title\":{Quote(title)},\"hall\":{Quote(hall)},\"width\":{Num(root.at.width)},\"height\":{Num(root.at.height)},\"root\":");
            Put(o, root, texts);
            File.WriteAllText(Path.Combine(Dir, file + ".json"), o.Append('}').ToString());
        }

        static Node Read(VisualElement e, List<Node> all)
        {
            var n = new Node { e = e, at = e.worldBound };
            all.Add(n);
            foreach (var kid in e.hierarchy.Children()) if (kid.resolvedStyle.display != DisplayStyle.None) n.kids.Add(Read(kid, all));
            return n;
        }

        static void Put(StringBuilder o, Node n, Dictionary<Node, string> texts)
        {
            o.Append('{').Append(texts[n]).Append($",\"at\":[{Num(n.at.x)},{Num(n.at.y)},{Num(n.at.width)},{Num(n.at.height)}]");
            if (n.image != null) o.Append(",\"image\":").Append(Quote(n.image));
            if (n.art != null) o.Append(",\"art\":").Append(Quote(n.art));
            if (n.kids.Count > 0)
            {
                o.Append(",\"kids\":[");
                for (int i = 0; i < n.kids.Count; i++) { if (i > 0) o.Append(','); Put(o, n.kids[i], texts); }
                o.Append(']');
            }
            o.Append('}');
        }

        static string Describe(VisualElement e)
        {
            var sheets = new List<string>();
            for (int i = 0; i < e.styleSheets.count; i++) if (e.styleSheets[i]) sheets.Add(e.styleSheets[i].name);
            var o = new StringBuilder($"\"type\":{Quote(e is Label ? "Label" : e.GetType().Name)},\"classes\":{Quote(string.Join(" ", e.GetClasses()))}");
            if (!string.IsNullOrEmpty(e.name)) o.Append(",\"name\":").Append(Quote(e.name));
            if (sheets.Count > 0) o.Append(",\"sheets\":").Append(Quote(string.Join(" ", sheets)));
            if (e is TextElement { text: { Length: > 0 } text }) o.Append(",\"text\":").Append(Quote(text));
            else if (e is TextElement hint && !string.IsNullOrEmpty(((ITextEdition)hint).placeholder)) o.Append(",\"text\":").Append(Quote(((ITextEdition)hint).placeholder));
            if (!e.enabledSelf) o.Append(",\"disabled\":true");
            var inline = Inline(e.style);
            if (inline.Count > 0) o.Append(",\"style\":{").Append(string.Join(",", inline.Select(s => Quote(s.name) + ":" + Quote(s.value)))).Append('}');
            return o.ToString();
        }

        // ---------- C#'ın verdiği stiller ----------
        static readonly PropertyInfo[] Props = typeof(IStyle).GetProperties();

        static List<(string name, string value)> Inline(IStyle style)
        {
            var list = new List<(string, string)>();
            foreach (var p in Props)
            {
                object v = p.GetValue(style);
                var keyword = (StyleKeyword)v.GetType().GetProperty("keyword").GetValue(v);
                if (keyword == StyleKeyword.Null) continue;
                string name = Kebab(p.Name);
                if (name.StartsWith("unity-")) name = "-" + name;
                string value = keyword != StyleKeyword.Undefined ? keyword.ToString().ToLowerInvariant() : v switch
                {
                    StyleLength l => Len(l.value),
                    StyleFloat f => Num(f.value) + (name.Contains("width") ? "px" : ""),
                    StyleColor c => Paint(c.value),
                    StyleTranslate t => Len(t.value.x) + " " + Len(t.value.y),
                    StyleRotate r => Num(r.value.angle.ToDegrees()) + "deg",
                    StyleScale s => Num(s.value.value.x) + " " + Num(s.value.value.y),
                    StyleTransformOrigin t => Len(t.value.x) + " " + Len(t.value.y),
                    StyleFontDefinition f => f.value.fontAsset ? f.value.fontAsset.name : f.value.font ? f.value.font.name : null,
                    StyleTextShadow t => $"{Num(t.value.offset.x)}px {Num(t.value.offset.y)}px {Num(t.value.blurRadius)}px {Paint(t.value.color)}",
                    _ => v.GetType().Name.StartsWith("StyleEnum") ? Kebab(v.GetType().GetProperty("value").GetValue(v).ToString()) : null
                };
                if (value != null) list.Add((name, value));
            }
            return list;
        }

        static string Kebab(string s) => string.Concat(s.Select((c, i) => char.IsUpper(c) ? (i > 0 ? "-" : "") + char.ToLowerInvariant(c) : c.ToString()));
        static string Num(float f) => float.IsNaN(f) ? "0" : (Mathf.Round(f * 100) / 100).ToString("0.##", CultureInfo.InvariantCulture);
        static string Len(Length l) => l.IsAuto() ? "auto" : l.IsNone() ? "none" : Num(l.value) + (l.unit == LengthUnit.Percent ? "%" : "px");
        static string Paint(Color c) { var b = (Color32)c; return b.a == 255 ? $"#{b.r:X2}{b.g:X2}{b.b:X2}" : $"rgba({b.r}, {b.g}, {b.b}, {Num(c.a)})"; }
        static string Quote(string s)
        {
            if (s == null) return "null";
            var o = new StringBuilder("\"");
            foreach (char c in s) o.Append(c switch { '"' => "\\\"", '\\' => "\\\\", '\n' => "\\n", _ => c < ' ' ? $"\\u{(int)c:x4}" : c.ToString() });
            return o.Append('"').ToString();
        }

        // ---------- kodla çizilen resimler ----------
        /// Simge, portre, eşya resmi, çizelge ve harita: stil dosyasında olmayan her çizim.
        static bool Drawn(VisualElement e) => e is not TextElement && (e.generateVisualContent != null || e is Image) && Art(e) == null;

        /// C#'ın verdiği hazır resim. Ekrandan kesilmez, kendi boyunda yazılır.
        static Texture Art(VisualElement e)
        {
            if (e.style.backgroundImage.keyword != StyleKeyword.Undefined) return null;
            var b = e.style.backgroundImage.value;
            return b.texture ? b.texture : b.renderTexture ? b.renderTexture : b.sprite ? b.sprite.texture : null;
        }

        const int Longest = 512;
        static readonly Dictionary<Texture, string> arts = new();
        static string Save(Texture t)
        {
            if (arts.TryGetValue(t, out var name) && File.Exists(Path.Combine(Dir, "img", name))) return name;
            float scale = Mathf.Min(1, (float)Longest / Mathf.Max(t.width, t.height));
            int w = Mathf.Max(1, Mathf.RoundToInt(t.width * scale)), h = Mathf.Max(1, Mathf.RoundToInt(t.height * scale));
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var old = RenderTexture.active;
            Graphics.Blit(t, rt);
            RenderTexture.active = rt;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = old;
            RenderTexture.ReleaseTemporary(rt);
            return arts[t] = Store(copy, string.IsNullOrEmpty(t.name) ? "" : new string(t.name.ToLowerInvariant().Where(c => c is >= 'a' and <= 'z' or >= '0' and <= '9').ToArray()) + "-");
        }

        static string Store(Texture2D t, string start = "")
        {
            var png = t.EncodeToPNG();
            Object.DestroyImmediate(t);
            string name = start + Hash128.Compute(png).ToString().Substring(0, 10) + ".png", path = Path.Combine(Dir, "img", name);
            if (!File.Exists(path)) File.WriteAllBytes(path, png);
            return name;
        }

        /// Yalnız çizimler görünür kalır, saydam zemine basılır ve her biri kendi yerinden kesilir. Kayan listenin dışında kalan için liste kaydırılır.
        static IEnumerator Pictures(List<Node> all)
        {
            foreach (var n in all) if (Art(n.e) is { } art) n.art = Save(art);
            var left = all.Where(n => Drawn(n.e) && n.at.width >= 1 && n.at.height >= 1).ToList();
            if (left.Count == 0) yield break;
            var before = all.Select(n => (n.e, seen: n.e.style.visibility)).ToList();
            var lists = all.Select(n => n.e).OfType<ScrollView>().Select(s => (s, at: s.scrollOffset)).ToList();
            while (left.Count > 0)
            {
                // üst üste binen çizimler ayrı turda çekilir, biri öbürünün resmine girmesin
                var now = new List<Node>();
                foreach (var n in left) if (Whole(n.e) && !now.Any(o => o.e.worldBound.Overlaps(n.e.worldBound))) now.Add(n);
                if (now.Count == 0)
                {
                    left[0].e.GetFirstAncestorOfType<ScrollView>().ScrollTo(left[0].e); yield return 3;
                    now.Add(left[0]); // listeye sığmıyorsa görünen yanı alınır
                }
                var shown = new HashSet<VisualElement>(now.Select(n => n.e));
                foreach (var n in all) n.e.style.visibility = shown.Contains(n.e) ? Visibility.Visible : Visibility.Hidden;
                yield return 3;
                var (pixels, w, h) = Layer();
                foreach (var n in now) { n.image = Cut(n.e, pixels, w, h); left.Remove(n); }
            }
            foreach (var (e, seen) in before) e.style.visibility = seen;
            foreach (var (s, at) in lists) s.scrollOffset = at;
            yield return 3;
        }

        /// Kayan listenin dışında kalan yanı yok. Ekrandan taşan ama kaymayan çizim zaten olduğu kadar görünür.
        static bool Whole(VisualElement e)
        {
            var at = e.worldBound;
            for (var p = e.hierarchy.parent; p != null; p = p.hierarchy.parent)
            {
                if (!p.ClassListContains("unity-scroll-view__content-viewport")) continue;
                var seen = p.worldBound;
                if (at.xMin < seen.xMin - 1 || at.yMin < seen.yMin - 1 || at.xMax > seen.xMax + 1 || at.yMax > seen.yMax + 1) return false;
            }
            return true;
        }

        static string Cut(VisualElement e, Color32[] pixels, int width, int height)
        {
            float scale = width / Root.worldBound.width, fade = 1;
            for (var p = e; p != null; p = p.hierarchy.parent) fade *= p.resolvedStyle.opacity; // solukluk stilden gelir, resme gömülmez
            var at = e.worldBound;
            var b = e.resolvedStyle; // kenar çizgisi stilden gelir, resme girmez
            at = Rect.MinMaxRect(at.xMin + b.borderLeftWidth, at.yMin + b.borderTopWidth, at.xMax - b.borderRightWidth, at.yMax - b.borderBottomWidth);
            int x0 = Mathf.RoundToInt(at.x * scale), y0 = Mathf.RoundToInt(at.y * scale), w = Mathf.Max(1, Mathf.RoundToInt(at.width * scale)), h = Mathf.Max(1, Mathf.RoundToInt(at.height * scale));
            var cut = new Color32[w * h];
            bool any = false;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int sx = x0 + x, sy = height - 1 - (y0 + y);
                    if (sx < 0 || sy < 0 || sx >= width || sy >= height) continue;
                    var c = pixels[sy * width + sx];
                    if (c.a == 0) continue;
                    any = true;
                    float a = c.a / 255f; // katman ön çarpımlıdır
                    byte Clear(byte v) => (byte)Mathf.Clamp(v / a, 0, 255);
                    cut[(h - 1 - y) * w + x] = new Color32(Clear(c.r), Clear(c.g), Clear(c.b), (byte)Mathf.Clamp(c.a / Mathf.Max(.02f, fade), 0, 255));
                }
            if (!any) return null;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels32(cut);
            return Store(t);
        }
    }
}
