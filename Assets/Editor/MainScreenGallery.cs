using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Ana ekranın toplu kontrolü (#839): gündüz, eşya seçili ve gece; dört çözünürlük, iki yazı boyu. Resimler Builds/ana_*.png.
    public static class MainScreenGallery
    {
        [MenuItem("Casino/Ana Ekran Galerisi")]
        public static void Run() => PlayGallery.Run("ANA", Walk);

        static Game G => Game.I;
        static readonly (int w, int h)[] sizes = { (1280, 720), (1600, 900), (1920, 1080), (1440, 1080) };
        static VisualElement Q(string cls) => Root.Q(className: cls);

        static IEnumerator Walk()
        {
            KeepCard = CheckText = true;
            GameRunner.I.StartNew(); yield return 10;
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi"); yield return 3;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
            ClubVenue.Furnish(G); G.Core.night = 12; G.Venue.opened = 6;
            G.Set(Stat.Cash, 60000, "Test"); G.Set(Stat.Heat, 20, "Test"); yield return 20;
            Clear(); yield return 260; // hedef bildirimleri geçsin

            Check(Q("open-title") is Label { text: "OPEN DOORS" }, "kapı yazısı");
            Check(Q("he-last-btn").Q<Label>() == null && Q("he-last-btn").tooltip == "Last night", "Last night simge değil");
            Check(Q("he-time").Query(className: "speed").ToList().Count == 4, "hız kapsülü");
            Clear(); for (var e = All("gunduz"); e.MoveNext();) yield return e.Current;

            G.Find<NightPoster>().Pick(Poster.High);
            G.Set(Stat.Heat, 78, "Test"); yield return 20;
            BuildController.I.Select(World.I.items.Values.First(i => i.data.type == "roulette")); yield return 10;
            for (var e = All("esya"); e.MoveNext();) yield return e.Current;
            BuildController.I.Select(null); G.Set(Stat.Heat, 20, "Test"); yield return 10;

            Check(G.OpenNight() || G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 200;
            Clear(); G.Find<NightMoves>().Use(NightMove.Raise); G.Find<Events>().Try("1.1"); yield return 10;
            for (var e = All("gece"); e.MoveNext();) yield return e.Current;
        }

        static void Clear() { G.Find<Events>().Data.waiting.Clear(); RivalGallery.Clear(); RivalGallery.Close(); }

        static IEnumerator All(string name)
        {
            foreach (var (w, h) in sizes)
                foreach (var text in new[] { TextSize.Normal, TextSize.Large })
                {
                    Settings.Text = text; Size(w, h); yield return 40;
                    string file = $"ana_{name}_{w}x{h}_{text}";
                    Apart(file); Shot(file); yield return 2;
                }
            Settings.Text = TextSize.Normal; Size(1280, 720); yield return 10;
        }

        static bool Shown(VisualElement e)
        {
            for (var v = e; v != null; v = v.parent) if (v.resolvedStyle.display == DisplayStyle.None || v.resolvedStyle.visibility == Visibility.Hidden) return false;
            return e != null && e.worldBound.width > 2 && e.worldBound.height > 2;
        }

        /// Ana ekranın büyük parçaları birbirine değmez, hiçbiri ekrandan taşmaz.
        static void Apart(string file)
        {
            var parts = new[] { "he-topbar", "tr", "bl", "br", "drawer", "side", "he-side", "goals", "goal-pins", "open", "he-last-btn", "poster-trigger", "night-poster", "early-btn", "ev-strip" }
                .Select(c => (name: c, e: Q(c))).Concat(Root.Query(className: "night-move-row").ToList().Select((e, i) => (name: "hamle " + i, e))).Where(p => Shown(p.e)).ToList();
            var all = Root.worldBound;
            for (int i = 0; i < parts.Count; i++)
            {
                var a = parts[i].e.worldBound;
                if (a.xMin < all.xMin - 1 || a.yMin < all.yMin - 1 || a.xMax > all.xMax + 1 || a.yMax > all.yMax + 1) Problems.Add($"{file}: {parts[i].name} ekrandan taşıyor {a}");
                for (int j = 0; j < i; j++)
                {
                    var b = parts[j].e.worldBound;
                    if (Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > 2 && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > 2) Problems.Add($"{file}: {parts[i].name} ile {parts[j].name} üst üste {a} {b}");
                }
            }
        }
    }
}
