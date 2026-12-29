using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Beş ekranda her yazının zeminiyle kontrastını ve sık basılan düğmelerin boyunu ölçer (#537); resimleri Builds/contrast_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class ContrastGallery
    {
        [MenuItem("Casino/Kontrast Galerisi")]
        public static void Run() => PlayGallery.Run("KONTRAST", Walk);

        /// Okunan yazı için en az kontrast (WCAG AA) ve 1280x720'de basılan yer için en az boy (#1154).
        const float Least = 4.5f, SmallestPress = 32;
        static Game G => Game.I;
        static World W => World.I;
        static Events Events => G.Find<Events>();

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Click(Root.Q(className: "map-buy")); yield return 3;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            KeepCard = true;
            yield return 200; // unvan uyarısı kaybolsun

            // ---------- ilk gece rehberi: kapalı menü ve kilitli masalar ----------
            for (var e = Both("1_first_night", ".he-side", ".drawer"); e.MoveNext();) yield return e.Current;
            var hilo = Put("hilo", -1.6f, 1.2f);
            BuildController.I.Select(W.items[hilo.id]);
            for (var e = Both("1_table", ".staff-seat", ".side-head"); e.MoveNext();) yield return e.Current;
            BuildController.I.Select(null);
            var staff = G.Find<Staff>();
            staff.Assign(staff.All[0], hilo.id);

            // ---------- gece raporu: iki ve yedi gecelik çizgi ----------
            for (int n = 1; n <= 8; n++)
            {
                Clear();
                G.SkipNight(); yield return 20;
                if (n is 2 or 8) for (var e = Both("2_report_" + n, ".rp"); e.MoveNext();) yield return e.Current;
                G.NextDay(); yield return 5;
            }

            // ---------- kumarhane: olay kartı, Venue, hedefler ----------
            Clear();
            G.OpenMap();
            Check(G.MoveIn(VenueDefs.Of(3).Make(), 0), "kumarhaneye geçilemedi"); yield return 10;
            G.Set(Stat.Cash, 90000, "Test");
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            Clear();
            if (Hud.I.DrawerOpen) Click(Root.Q(className: "bl").Q(className: "btn")); // dükkân açıkken hedefler kısa durur
            yield return 200;
            Check(Root.Query(className: "goals-buy").ToList().Any(Seen), "Gala düğmesi görünmüyor");
            for (var e = Both("5_goals", ".goals"); e.MoveNext();) yield return e.Current;
            G.Set(Stat.Cash, 500, "Test"); yield return 20;
            for (var e = Both("5_goals_poor", ".goals"); e.MoveNext();) yield return e.Current;
            G.Set(Stat.Cash, 90000, "Test"); yield return 5;
            Click(MenuButton("Venue")); yield return 20;
            for (var e = Both("4_venue", ".he-window"); e.MoveNext();) yield return e.Current;
            Click(Root.Q("window")?.Q(className: "x")); yield return 10;
            Clear();
            string why = Events.Try("7.1");
            Check(why == null, "7.1 açılmadı: " + why); yield return 20;
            for (var e = Both("3_event", ".ev-card"); e.MoveNext();) yield return e.Current;
        }

        /// Aynı ekran iki boyda çekilir ve ölçülür.
        static IEnumerator Both(string name, params string[] parts)
        {
            foreach (var (w, h) in new[] { (1600, 900), (1280, 720) })
            {
                Size(w, h); yield return 25;
                Shot($"contrast_{name}_{w}");
                foreach (var part in parts)
                {
                    var found = Root.Query(className: part.Substring(1)).ToList().Where(Seen).ToList();
                    Check(found.Count > 0, $"{name}: {part} görünmüyor");
                    foreach (var l in found.SelectMany(f => f.Query<Label>().ToList()).Where(l => Seen(l) && Cover(l) >= .6f && !string.IsNullOrWhiteSpace(l.text)))
                    {
                        float c = Contrast(l);
                        if (w == 1600) Debug.Log($"KONTRAST OLCU {name} .{string.Join(".", l.GetClasses())} '{l.text.Replace('\n', ' ')}' {c:0.00}");
                        Check(c >= Least, $"{name}: '{l.text}' (.{l.GetClasses().LastOrDefault()}) kontrastı {c:0.00}");
                    }
                }
                if (w != 1280) continue;
                float scale = w / Root.worldBound.width;
                foreach (var cls in new[] { "tab", "x", "staff-btn" })
                    foreach (var b in Root.Query(className: cls).ToList().Where(Seen))
                    {
                        float high = b.worldBound.height * scale, wide = b.worldBound.width * scale;
                        Debug.Log($"KONTRAST BOY {name} .{cls} {wide:0.0}x{high:0.0}");
                        Check(Mathf.Min(high, wide) >= SmallestPress, $"{name}: .{cls} 1280x720'de {wide:0.0}x{high:0.0} px");
                    }
            }
        }

        // ---------- bütün ekranlar (#1154) ----------
        /// Basılan yerler. Haritadaki tabela ve salondaki simge kendi boyunu taşır.
        static readonly string[] Pressed = { "btn", "tab", "x", "opt", "step", "sw", "menu", "rig", "open", "look-head", "he-top-btn", "staff-role-btn", "old-pick", "br-pick", "sv-level", "rp-opens", "goal-pin" };
        static readonly HashSet<string> told = new();

        /// HE_READ=1 ile koşan her galeri, çektiği her resimde bütün yazıların kontrastını ve düğmelerin 1280x720'deki boyunu ölçer.
        /// Zemini salon olan yazıya bakmaz: onların kendi dış çizgisi var.
        public static void Look(VisualElement root, string at, int width)
        {
            if (GameMode.OldMenu) return; // eski modların arayüzü değişmez
            float scale = width / root.worldBound.width;
            foreach (var l in root.Query<Label>().ToList().Where(l => Seen(l) && Inside(l) && !string.IsNullOrWhiteSpace(l.text)))
            {
                if (Cover(l) < .6f || Moving(l)) continue;
                float c = Contrast(l);
                if (c < Least) Tell($"{l.GetClasses().LastOrDefault()} {c:0.0}", $"{at}: '{l.text.Replace('\n', ' ')}' (.{string.Join(".", l.GetClasses())}) kontrastı {c:0.00}");
            }
            if (width != 1280) return;
            foreach (var b in root.Query<VisualElement>().ToList().Where(e => e.pickingMode == PickingMode.Position && Pressed.Any(e.ClassListContains) && Seen(e) && Inside(e)))
            {
                float high = b.worldBound.height * scale;
                if (high < SmallestPress - .5f) Tell($"{string.Join(".", b.GetClasses())} {high:0}", $"{at}: .{string.Join(".", b.GetClasses())} '{b.Q<Label>()?.text}' {b.worldBound.width * scale:0.0}x{high:0.0} px");
            }
        }

        static void Tell(string key, string what) { if (told.Add(key)) Problems.Add("OKUNMA " + what); }

        /// Belirirken ya da kaybolurken yakalanan yazı ölçülmez. Kapalı düğme ölçülür: onun da yazısı okunur kalmalı.
        static bool Moving(VisualElement e)
        {
            for (; e != null; e = e.parent) if (e.resolvedStyle.opacity < .99f && e.enabledInHierarchy && !e.ClassListContains("off") && !e.ClassListContains("shut")) return true;
            return false;
        }

        /// Kayan listenin görünen parçasında mı?
        static bool Inside(VisualElement e)
        {
            for (var p = e.parent; p != null; p = p.parent)
                if (p is ScrollView v && !v.contentViewport.worldBound.Overlaps(e.worldBound)) return false;
            return true;
        }

        /// Yazının arkasında ne kadar zemin var: 0 salon, 1 dolu kutu.
        static float Cover(VisualElement e)
        {
            float open = 1;
            for (; e != null; e = e.parent) open *= 1 - e.resolvedStyle.backgroundColor.a;
            return 1 - open;
        }

        static bool Seen(VisualElement e)
        {
            if (e.worldBound.width < 1 || e.worldBound.height < 1) return false;
            for (var p = e; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden || p.resolvedStyle.opacity < .01f) return false;
            return true;
        }

        // ---------- ölçü ----------
        /// Yazının, üst üste binen zeminler ve saydamlıklar uygulandıktan sonra ekrandaki kontrastı.
        static float Contrast(VisualElement text)
        {
            var chain = new List<VisualElement>();
            for (var e = text; e != null; e = e.parent) chain.Insert(0, e);
            var (back, ink) = Paint(chain, 0, Color.gray);
            float a = Light(back), b = Light(ink);
            return (Mathf.Max(a, b) + .05f) / (Mathf.Min(a, b) + .05f);
        }

        static (Color back, Color ink) Paint(List<VisualElement> chain, int i, Color behind)
        {
            var s = chain[i].resolvedStyle;
            var here = Over(s.backgroundColor, behind);
            var (back, ink) = i < chain.Count - 1 ? Paint(chain, i + 1, here) : (here, Over(s.color, here));
            return (Color.Lerp(behind, back, s.opacity), Color.Lerp(behind, ink, s.opacity));
        }

        static Color Over(Color top, Color under) => Color.Lerp(under, new Color(top.r, top.g, top.b, 1), top.a);

        static float Light(Color c)
        {
            static float Line(float v) => v <= .04045f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
            return .2126f * Line(c.r) + .7152f * Line(c.g) + .0722f * Line(c.b);
        }

        // ---------- yardımcılar ----------
        static void Clear()
        {
            while (Events.Card != null)
            {
                var open = Events.Card.result == null ? Events.Card.choices.LastOrDefault(c => c.why == null) : null;
                if (open != null) Events.Pick(open.key);
                Events.Continue();
            }
        }

        static ItemData Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.x, d.z) = (x, z);
            W.ClampToRoom(d);
            Check(W.CanPlace(d, out var why), $"{type} konamadı: {why}");
            W.Add(d);
            return W.data.items.Last(i => i.type == type);
        }
    }
}
