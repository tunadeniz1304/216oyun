using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Üst çubuk (#827) ve soldaki chip rayı (#828) dört ekran boyunda ve büyük yazıda; resimler Builds/capsule_*.png.
    public static class CapsuleGallery
    {
        [MenuItem("Casino/Kapsül Galerisi")]
        public static void Run() => PlayGallery.Run("KAPSUL", Walk);

        static Game G => Game.I;
        static readonly (int w, int h)[] Sizes = { (1920, 1080), (1600, 900), (1280, 720), (1440, 1080) };

        static IEnumerator Walk()
        {
            var was = Settings.Text;
            GameRunner.I.StartNew(); yield return 5;
            KeepCard = true; Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); G.Find<Renovation>().DoAll(); G.Core.night = 34;
            CasinoVenue.Furnish(G); G.Find<Events>().Data.waiting.Clear();
            G.Set(Stat.Cash, 1248200, "Test"); G.Set(Stat.Reputation, 100, "Test"); G.Set(Stat.Heat, 72, "Test"); G.Set(Stat.Satisfaction, 84, "Test"); G.Set(Stat.Trust, 50, "Test");
            foreach (var (w, h) in Sizes)
                foreach (var text in new[] { TextSize.Normal, TextSize.Large })
                {
                    Settings.Text = text; Size(w, h); yield return 100;
                    string name = $"{w}x{h}{(text == TextSize.Large ? "_large" : "")}"; Shot("capsule_" + name); yield return 2; Fits(name);
                }
            Settings.Text = was; Size(1920, 1080);
        }

        /// Göstergeler birbirine, köşe düğmelerine ve ekranın kenarına değmez; yazıları kesilmez.
        static void Fits(string name)
        {
            var all = Root.Query(className: "he-stat").ToList(); var corner = Root.Q(className: "tr").worldBound;
            Check(all.Count == 7, $"{name}: {all.Count} gösterge");
            Check(all[0].worldBound.xMin >= 0 && all[^1].worldBound.xMax <= corner.xMin, $"{name}: çubuk sığmıyor");
            for (int i = 1; i < all.Count; i++) Check(all[i].worldBound.xMin >= all[i - 1].worldBound.xMax - 1, $"{name}: {all[i].name} öncekine biniyor");
            var chips = Root.Query(className: "he-chip").ToList(); var foot = Root.Q(className: "bl").worldBound; var drawer = Root.Q(className: "drawer").worldBound;
            Check(chips.Count == 7, $"{name}: rayda {chips.Count} chip");
            Check(chips[0].worldBound.yMin >= all[0].worldBound.yMax && chips[^1].Q<Label>().worldBound.yMax <= foot.yMin, $"{name}: ray sığmıyor");
            for (int i = 1; i < chips.Count; i++) Check(chips[i].worldBound.yMin >= chips[i - 1].Q<Label>().worldBound.yMax - 1, $"{name}: {chips[i].name} öncekine biniyor");
            Check(chips.All(c => !c.worldBound.Overlaps(drawer) && !c.Q<Label>().worldBound.Overlaps(drawer)), $"{name}: çekmece raya biniyor");
            all.AddRange(chips);
            foreach (var l in all.SelectMany(a => a.Query<Label>().ToList()).Where(l => l.text != "" && l.resolvedStyle.display != DisplayStyle.None))
                Check(l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x <= l.contentRect.width + 1, $"{name}: '{l.text}' kesiliyor");
        }
    }
}
