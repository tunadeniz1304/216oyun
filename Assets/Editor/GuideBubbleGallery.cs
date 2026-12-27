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
    /// Rehber balonları düğmeleri ve aday bilgilerini örtüyor mu, açılış sahnesinde yazı her karede okunuyor mu (#730)?
    /// Resimler Builds/bubble_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class GuideBubbleGallery
    {
        [MenuItem("Casino/Rehber Balonu Galerisi")]
        public static void Run() => PlayGallery.Run("BALON", Walk);

        static readonly (int w, int h)[] Sizes = { (1280, 720), (1024, 768), (1680, 720) };
        static Game G => Game.I;
        static Staff Team => G.Find<Staff>();
        static BuildController B => BuildController.I;

        static IEnumerator Walk()
        {
            // ---------- açılış sahnesi ----------
            GameRunner.I.StartNew(); yield return 10;
            Click(Root.Q(className: "map-buy")); yield return 2;
            float least = 1; int frames = 0; bool swap = false;
            while (VenueIntro.Playing)
            {
                float t = IntroStage.I.Clock;
                if (t > .65f && t < IntroStage.EndAt - .45f) { least = Mathf.Min(least, Root.Q(className: "in-big").resolvedStyle.opacity); frames++; }
                if (!swap && t > IntroStage.DoneAt - .06f) { swap = true; Shot("bubble_intro"); float inside = Differ("Builds/bubble_intro.png"); Debug.Log($"BALON OLCU perde: dışarısı {inside:0.000}"); Check(inside > .02f, "toz perdesi bütün ekranı kapattı"); }
                yield return 1;
            }
            Debug.Log($"BALON OLCU yazı: {frames} karede en soluk {least:0.00}");
            Check(frames > 20 && least > .99f, $"sahnenin yazısı soldu: {least:0.00}");
            yield return 60;

            // ---------- ilk gece ----------
            for (var e = Look("1_shop"); e.MoveNext();) yield return e.Current;
            Click(Root.Q(className: "bl").Q(className: "btn")); yield return 20;
            for (var e = Look("1_closed"); e.MoveNext();) yield return e.Current;
            Click(Root.Q(className: "bl").Q(className: "btn")); yield return 20;
            Team.Fire(Team.All[0]); yield return 5;
            var hilo = Catalog.Get("hilo").NewData();
            Check(ItemShop.FindSpot(World.I, hilo), "masaya yer yok"); World.I.Add(hilo); yield return 20;
            for (var e = Look("1_table"); e.MoveNext();) yield return e.Current;
            B.Select(World.I.items.Values.First(p => p.data.type == "hilo")); yield return 20;
            for (var e = Look("1_seat"); e.MoveNext();) yield return e.Current;
            Click(Root.Q(className: "staff-seat").Q(className: "btn")); yield return 20;
            for (var e = Look("1_pick"); e.MoveNext();) yield return e.Current;
            Click(Root.Query(className: "pick").ToList().Last()); yield return 60;
            for (var e = Look("1_hire"); e.MoveNext();) yield return e.Current;
            Settings.Text = TextSize.Large; yield return 20;
            for (var e = Look("1_hire_large"); e.MoveNext();) yield return e.Current;
            Settings.Text = TextSize.Normal; yield return 10;
            Click(Root.Q(className: "hire")); yield return 10; Click(Root.Q(className: "hire")); yield return 20;
            if (Root.Q("window") != null) { for (var e = Look("1_close"); e.MoveNext();) yield return e.Current; Click(Root.Q("window").Q(className: "x")); yield return 20; }
            for (var e = Look("1_next"); e.MoveNext();) yield return e.Current;

            // ---------- yeni mekânın ilk günü ----------
            foreach (int tier in new[] { 2, 3 })
            {
                GameRunner.I.ToMenu(); yield return 5; GameRunner.I.StartNew(); yield return 10;
                Check(G.Find<Moving>().Jump(tier - 1) == null, "önceki mekâna gidilemedi"); yield return 3; IntroStage.I.End(); yield return 3;
                G.OpenMap(); G.Find<Goals>().ReadyForNext();
                Check(G.Find<CityMap>().Buy(VenueDefs.Of(tier), null), "mekân alınamadı"); yield return 3; IntroStage.I.End();
                G.Set(Stat.Cash, 60000, "Test"); yield return 200;
                for (var e = Look($"{tier}_start"); e.MoveNext();) yield return e.Current;
                foreach (var (menu, name) in new[] { ("Staff", "staff"), ("Venue", "venue"), ("Rooms", "rooms") })
                {
                    Click(MenuButton(menu)); yield return 40;
                    if (GuideView.I.Sentence != null) for (var e = Look($"{tier}_{name}"); e.MoveNext();) yield return e.Current;
                    if (Root.Q("window") != null) Click(MenuButton(menu)); yield return 10;
                }
            }
        }

        /// Balonun ve okun altında kalan düğme, sekme ve aday yazısı. Üç ekran oranında bakar.
        static IEnumerator Look(string name)
        {
            foreach (var (w, h) in Sizes)
            {
                Size(w, h); yield return 30;
                if (GuideView.I.Sentence == null) { Check(false, name + ": rehber sustu"); break; }
                Shot($"bubble_{name}_{w}");
                var say = Root.Q(className: "fn-say"); var arrow = Root.Q(className: "fn-arrow");
                foreach (var (part, what) in new[] { (say, "balon"), (arrow, "ok") })
                    foreach (var e in Root.Query().ToList().Where(e => !say.Contains(e) && Matters(e) && Area(Words(e), part.worldBound) > .1f))
                    {
                        string text = e is Label l ? l.text : e.Q<Label>()?.text;
                        Debug.Log($"BALON OLCU {name} {w}x{h}: {what} '{text}' üstünde ({Area(Words(e), part.worldBound):0%})");
                        if (what == "balon" && !e.ClassListContains("fn-later")) Check(false, $"{name} {w}x{h}: balon '{text}' yazısını örtüyor");
                    }
            }
            Size(1280, 720); yield return 10;
        }

        /// Farenin altında gerçekten duran düğme, sekme ya da aday yazısı; gösterilen yerin kendisi değil.
        static bool Matters(VisualElement e)
        {
            if (e.resolvedStyle.display == DisplayStyle.None || e.worldBound.width < 2) return false;
            bool button = e.ClassListContains("btn") || e.ClassListContains("tab") || e.ClassListContains("open");
            bool person = false; for (var p = e.parent; p != null && e is Label; p = p.parent) person |= p.ClassListContains("staff-card");
            if (!button && !person) return false;
            var top = Root.panel.Pick(e.worldBound.center); // pencerenin arkasında kalan sayılmaz
            for (var at = e; at != null; at = at.parent) if (at == top) return button ? at == e || e.Contains(top) : true;
            return top != null && e.Contains(top);
        }

        /// Düğmede yazının yeri: kenarına değen balon yazıyı okutuyorsa sorun değil.
        static Rect Words(VisualElement e) => e is Label ? e.worldBound : e.Q<Label>() is { } l && l.worldBound.width > 1 ? l.worldBound : e.worldBound;

        /// b'nin örttüğü pay.
        static float Area(Rect a, Rect b) =>
            Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin)) * Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin)) / Mathf.Max(1, a.width * a.height);

        /// Şeritlerin arasında, resmin kenar bölgesindeki parlaklık farkı: tek renk perde 0'a yakındır.
        static float Differ(string file)
        {
            var shot = new Texture2D(2, 2); shot.LoadImage(System.IO.File.ReadAllBytes(file));
            var lights = new List<float>();
            for (int x = 0; x < shot.width; x += 4) for (int y = 130; y < shot.height - 70; y += 4) if (x < shot.width * .2f || x > shot.width * .8f) lights.Add(shot.GetPixel(x, y).grayscale);
            Object.DestroyImmediate(shot);
            float mean = lights.Average();
            return Mathf.Sqrt(lights.Average(l => (l - mean) * (l - mean)));
        }
    }
}
