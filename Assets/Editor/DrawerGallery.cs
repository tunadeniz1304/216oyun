using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Her sekmeyi dört ekranda iki yazı boyuyla çeker (#829).
    public static class DrawerGallery
    {
        [MenuItem("Casino/Çekmece Galerisi")]
        public static void Run() => PlayGallery.Run("CEKMECE", Walk);

        static IEnumerator Walk()
        {
            var was = Settings.Text;
            GameRunner.I.StartNew(); yield return 5;
            var g = Game.I;
            KeepCard = true;
            Check(g.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            g.Find<FirstNight>().Again(false); g.Find<FirstNight>().EndTour();
            g.Find<Renovation>().DoAll(); g.Find<Events>().Data.waiting.Clear();
            g.Set(Stat.Cash, 90000, "Test");
            BuildController.I.Select(null);
            if (!Hud.I.DrawerOpen) Click(Root.Q(className: "bl").Q(className: "btn"));
            foreach (var (w, h) in new[] { (1280, 720), (1600, 900), (1920, 1080), (1440, 1080) })
                foreach (var text in new[] { TextSize.Normal, TextSize.Large })
                {
                    Settings.Text = text; Size(w, h); yield return 100;
                    foreach (var (name, _, sections) in Hud.DrawerGroups)
                    {
                        var chip = Hud.I.TabOf(sections[0]);
                        Check(chip != null && chip.worldBound.width > 0, name + " sekmesi yok");
                        if (chip == null) continue;
                        Click(chip); yield return 20;
                        string file = $"cekmece_{w}x{h}_{text}_{name.Replace(' ', '_')}";
                        Check(Root.Q<Label>(className: "tray-title").text == name && chip.ClassListContains("on"), file + " yanlış sekme");
                        Check(Root.Q(className: "cards").childCount > 0, file + " boş grup");
                        Fits(file); Shot(file); yield return 2;
                    }
                }
            Settings.Text = was; Size(1920, 1080);
        }

        // TextFit ayrı katmanlardaki düğmeleri karşılaştırmaz.
        static void Fits(string file)
        {
            TextFit.Look(Root, file);
            var buttons = new[] { "bl", "br", "drawer" }.SelectMany(c => Root.Q(className: c).Query(className: "btn").ToList())
                .Concat(Root.Query(className: "he-dock-btn").ToList()).Concat(Hud.DrawerGroups.Select(g => Hud.I.TabOf(g.sections[0])))
                .Where(b => b != null && b.worldBound.width > 1 && b.resolvedStyle.display != DisplayStyle.None).ToList();
            for (int i = 0; i < buttons.Count; i++)
                for (int j = 0; j < i; j++)
                    if (buttons[i].worldBound.Overlaps(buttons[j].worldBound))
                        Problems.Add($"{file} düğmeler üst üste {buttons[i].worldBound} {buttons[j].worldBound}");
        }
    }
}
