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

        /// Okunan yazı için en az kontrast (WCAG AA) ve 1280x720'de basılan yer için en az boy.
        const float Least = 4.5f, SmallestPress = 24;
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
                    foreach (var l in found.SelectMany(f => f.Query<Label>().ToList()).Where(l => Seen(l) && !string.IsNullOrWhiteSpace(l.text)))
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
