using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Üst çubuk (#827) ve soldaki ray (#828) dört ekran boyunda ve büyük yazıda; resimler Builds/capsule_*.png.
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
            // ---------- titreme (#1156): para, itibar ve ısı değişirken hiçbir göz yerinden oynamaz ----------
            foreach (var text in new[] { TextSize.Normal, TextSize.Large })
            {
                Settings.Text = text; Size(1280, 720); yield return 60;
                var cells = Root.Q(className: "he-topbar").Children().ToList(); var at = cells.Select(c => c.worldBound).ToList();
                foreach (int cash in new[] { 7, 111, 8888, 71111, 888888, 1111111, 9999999, -41250, 1248200 })
                {
                    G.Set(Stat.Cash, cash, "Test"); G.Set(Stat.Reputation, cash % 100, "Test"); G.Set(Stat.Satisfaction, 40 + cash % 60, "Test");
                    for (int i = 0; i < 12; i++)
                    {
                        yield return 3;
                        for (int c = 0; c < cells.Count; c++) Check(cells[c].worldBound == at[c], $"{text}: para {cash} olurken {cells[c].name} oynadı {at[c]} -> {cells[c].worldBound}");
                    }
                    Fits($"titreme {text} {cash}");
                }
            }
            TycoonHud.I.CloseWindow(); yield return 10; // eksi kasa satış penceresini açtı
            // ---------- siren ----------
            Settings.Text = TextSize.Normal; Size(1280, 720);
            var looks = new System.Collections.Generic.List<(int, Ico)>(); var siren = Root.Q<Siren>();
            foreach (int heat in new[] { 10, 45, 70, 85 })
            {
                G.Set(Stat.Heat, heat, "Test"); yield return 40; looks.Add((siren.Level, siren.Look)); Shot("siren_" + heat); yield return 2;
            }
            Check(string.Join(" ", looks) == "(0, SirenOff) (1, SirenAmber) (2, Alarm) (3, Alarm)", "siren ısıyı izlemiyor: " + string.Join(" ", looks));
            Check(siren.Moving || Settings.FewerFlashes, "alarmda siren durgun");
            Settings.Text = was; Size(1920, 1080);
        }

        /// Göstergeler birbirine, köşe düğmelerine ve ekranın kenarına değmez; yazıları kesilmez.
        static void Fits(string name)
        {
            var all = Root.Query(className: "he-stat").ToList(); var corner = Root.Q(className: "tr").worldBound;
            Check(all.Count == 7, $"{name}: {all.Count} gösterge");
            Check(all[0].worldBound.xMin >= 0 && all[^1].worldBound.xMax <= corner.xMin, $"{name}: çubuk sığmıyor");
            for (int i = 1; i < all.Count; i++) Check(all[i].worldBound.xMin >= all[i - 1].worldBound.xMax - 1, $"{name}: {all[i].name} öncekine biniyor");
            var chips = Root.Query(className: "he-tile").ToList(); var foot = Root.Q(className: "bl").worldBound; var drawer = Root.Q(className: "drawer").worldBound;
            Check(chips.Count == 7, $"{name}: rayda {chips.Count} düğme");
            Check(chips[0].worldBound.yMin >= all[0].worldBound.yMax && chips[^1].Q<Label>().worldBound.yMax <= foot.yMin, $"{name}: ray sığmıyor");
            for (int i = 1; i < chips.Count; i++) Check(chips[i].worldBound.yMin >= chips[i - 1].Q<Label>().worldBound.yMax - 1, $"{name}: {chips[i].name} öncekine biniyor");
            Check(chips.All(c => !c.worldBound.Overlaps(drawer) && !c.Q<Label>().worldBound.Overlaps(drawer)), $"{name}: çekmece raya biniyor");
            all.AddRange(chips);
            foreach (var l in all.SelectMany(a => a.Query<Label>().ToList()).Where(l => l.text != "" && l.resolvedStyle.display != DisplayStyle.None))
                Check(l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x <= l.contentRect.width + 1, $"{name}: '{l.text}' kesiliyor");
        }
    }
}
