using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// House Edge'de Türkçe yazı kalmasın. Gerçek ekranları Casino > Dil Galerisi gezer; burası kodu ve ekransız çizilebilen sayfaları denetler.
    public class LangScreenTests
    {
        [SetUp] public void Up() { Lang.English = true; ItemNames.Register(); } // oyunda açılışta yazılır, tek başına çalışan testte yazılmamış olur
        [TearDown] public void Down() { Lang.English = true; Game.Close(); Sim.Hold = false; }

        // ---------- denetçinin kendisi ----------
        [TestCase("Kapıyı aç")] [TestCase("Masalar")] [TestCase("Bu gece")] [TestCase("KASA")] [TestCase("Halı")] [TestCase("Çınar açtı")]
        public void The_checker_finds_Turkish(string text) => Assert.IsTrue(LangCheck.IsTurkish(text));

        [TestCase("Open the doors")] [TestCase("Rıza’s men")] [TestCase("Boss of Altın Saray")] [TestCase("Cindy asks for a raise")] [TestCase("Hasan Amca")] [TestCase("Poyraz")] [TestCase("$1,500")] [TestCase("Bar")] [TestCase("")] [TestCase(null)]
        public void The_checker_leaves_English_and_names_alone(string text) => Assert.IsFalse(LangCheck.IsTurkish(text));

        [Test] public void The_checker_looks_inside_the_page_and_at_tooltips()
        {
            var page = new VisualElement();
            var box = new VisualElement { tooltip = "Geri al (Ctrl+Z)" };
            page.Add(box);
            box.Add(new Label("Duvarları indir"));
            box.Add(new Label("Walls"));
            CollectionAssert.AreEquivalent(new[] { "Geri al (Ctrl+Z)", "Duvarları indir" }, LangCheck.In(page));
        }

        // ---------- kod ----------
        static readonly Regex Literal = new("\"((?:[^\"\\\\]|\\\\.)*)\"");
        static string Scripts => Path.Combine(Application.dataPath, "Scripts");

        /// Dosyadaki yazılar. Yorum, günlük ve programcı hatası oyuncuya görünmez.
        static IEnumerable<(int line, string text)> Texts(string file)
        {
            int n = 0;
            foreach (var raw in File.ReadLines(file))
            {
                n++;
                if (Regex.IsMatch(raw, @"^\s*//|Debug\.Log|Exception\(")) continue;
                foreach (Match m in Literal.Matches(raw))
                {
                    int note = raw.IndexOf(" //", StringComparison.Ordinal);
                    if ((note < 0 || m.Index < note) && !m.Value.EndsWith(".json\"")) yield return (n, m.Groups[1].Value);
                }
            }
        }

        [Test] public void New_code_has_no_Turkish_texts()
        {
            // sözlüklerin kendisi, denetçi ve eski modların cevabını da veren köprü
            var skip = new[] { "Lang.cs", "LangCheck.cs", "ItemNames.cs", "GameMode.cs" };
            var bad = new List<string>();
            foreach (var f in Directory.GetFiles(Path.Combine(Scripts, "Tycoon"), "*.cs", SearchOption.AllDirectories))
                if (!skip.Contains(Path.GetFileName(f)))
                    foreach (var (line, text) in Texts(f))
                        if (LangCheck.IsTurkish(text)) bad.Add($"{Path.GetFileName(f)}:{line} \"{text}\"");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// Bu iki dosyadaki yazıların hepsi House Edge'de de çıkar: yenisini ekleyen İngilizcesini Lang.cs'e yazar.
        [TestCase("BuildController.cs")] [TestCase("World.cs")]
        public void Warnings_of_the_hall_are_translated(string file)
        {
            var bad = Texts(Path.Combine(Scripts, file)).Where(t => LangCheck.IsTurkish(Lang.T(t.text))).Select(t => $"{file}:{t.line} \"{t.text}\"").ToList();
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test] public void Speakers_have_English_names()
        {
            foreach (Who w in Enum.GetValues(typeof(Who))) Assert.IsFalse(LangCheck.IsTurkish(Lang.T(StoryText.Name(w))), w.ToString());
            Lang.English = false;
            Assert.AreEqual("Müfettiş", Lang.T(StoryText.Name(Who.Inspector)));
        }

        // ---------- ekransız çizilen sayfalar ----------
        [Test] public void Pages_and_item_panels_are_English()
        {
            var g = Game.Open(Game.FindSystems());
            g.NewGame();
            Clean(Page(g), "ilk harita");
            g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            var before = g.WhyClosed();
            Assert.IsNotNull(before);
            Assert.IsFalse(LangCheck.IsTurkish(before), before);

            foreach (var def in Catalog.All)
            {
                if (g.TierOf(def) <= 0) continue;
                var d = def.NewData();
                d.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(d);
                var panel = new VisualElement();
                foreach (var s in g.Systems) s.ItemPanel(d, panel);
                Clean(panel, def.key);
                foreach (var t in new[] { def.name, def.len?.label, def.wid?.label, def.a?.label, def.b?.label, def.variantLabel }.Concat(def.variants ?? new string[0]))
                    Assert.IsFalse(LangCheck.IsTurkish(Lang.T(t)), $"{def.key}: {t}");
                g.Venue.hall.items.Remove(d);
            }

            for (int i = 0; i < 3; i++)
            {
                g.SkipNight();
                Assert.AreEqual(Phase.Report, g.Phase);
                // sayfanın kendisi yüz çizer, onu Dil Galerisi gezer; burada yazılarına bakılır
                var sheet = new ReportSheet(g.Report);
                foreach (var t in sheet.income.Concat(sheet.costs).Concat(sheet.events).Concat(sheet.loans).Concat(sheet.venues).Select(r => r.name).Concat(g.Report.lines.Select(l => l.why)).Concat(g.Report.notes).Append(Necmi.About(g.Report, 1)))
                    Assert.IsFalse(LangCheck.IsTurkish(t), $"{g.Night}. gecenin raporu: {t}");
                g.NextDay();
            }
            g.OpenMap();
            Clean(Page(g), "harita");
        }

        [Test] public void The_help_window_explains_every_gauge()
        {
            CollectionAssert.AreEquivalent(new[] { Stat.Reputation, Stat.Heat, Stat.Satisfaction, Stat.Trust }, TycoonHud.Gauges.Select(x => x.stat));
            var help = new VisualElement();
            TycoonHud.FillHelp(help);
            Clean(help, "yardım");
            var rows = help.Query(className: "help-row").Where(r => !r.parent.ClassListContains("help-risks")).ToList().ToDictionary(r => r.Q<Label>(className: "help-key").text, r => r.Q<Label>(className: "help-text").text);
            Assert.AreEqual(TycoonHud.HelpGame.Length + TycoonHud.Gauges.Length + TycoonHud.HelpKeys.Length, rows.Count);
            foreach (var (_, name, about) in TycoonHud.Gauges)
            {
                Assert.AreEqual(about.ToLowerInvariant(), rows[name].ToLowerInvariant());
                Assert.IsTrue(char.IsUpper(rows[name][0]) && about.EndsWith(".") && about.Length <= 100, name);
            }
        }

        static VisualElement Page(Game g)
        {
            var page = new VisualElement();
            Assert.IsTrue(g.Systems.Exists(s => s.DrawPage(g.Phase, page)), g.Phase.ToString());
            return page;
        }
        static void Clean(VisualElement e, string where) { var found = LangCheck.In(e); Assert.IsEmpty(found, where + ": " + string.Join(", ", found)); }

        [Test] public void Event_cards_are_English()
        {
            foreach (var e in EventTexts.All)
                foreach (var t in new[] { e.title, e.hint, e.solved, e.missed }.Concat(e.intros ?? new string[0]).Concat((e.options ?? new EventOption[0]).SelectMany(o => new[] { o.label, o.result, o.fail, o.needs })))
                    Assert.IsFalse(LangCheck.IsTurkish(t), $"{e.id}: {t}");
            foreach (Speaker s in Enum.GetValues(typeof(Speaker))) Assert.IsFalse(LangCheck.IsTurkish(EventTexts.Name(s)), s.ToString());
        }

        // ---------- salondaki basılı yazılar ----------
        [Test] public void Printed_signs_follow_the_language()
        {
            foreach (var s in new[] { Sub.Print, Sub.Screen })
            {
                Lang.English = true;
                var en = Mats.Of(s).GetTexture("_BaseMap");
                Assert.AreEqual("PrintsEN", en.name);
                Lang.English = false;
                var tr = Mats.Of(s).GetTexture("_BaseMap");
                Assert.AreEqual("Prints", tr.name);
                Assert.AreEqual((tr.width, tr.height), (en.width, en.height), "iki atlasın yerleşimi aynı olmalı");
            }
        }
    }

    public class SettingsTests
    {
        int volume;
        bool muted;
        [SetUp] public void Up() => (volume, muted) = (Settings.Volume, Settings.Muted);
        [TearDown] public void Down() { Settings.Sound = volume; Settings.Muted = muted; }

        static Vector2Int V(int x, int y) => new(x, y);

        [Test] public void Sound_goes_down_to_off_and_the_button_brings_it_back()
        {
            Settings.Sound = 4;
            Assert.AreEqual(.4f, AudioListener.volume, .001f);
            Assert.IsFalse(Sfx.Muted);
            Settings.Muted = true;
            Assert.AreEqual(0, Settings.Sound);
            Settings.Muted = false;
            Assert.AreEqual(4, Settings.Sound);
            Settings.Sound = 0;
            Assert.IsTrue(Sfx.Muted);
            Settings.Sound = 1;
            Assert.IsFalse(Sfx.Muted);
        }

        [Test] public void Sound_is_remembered()
        {
            Settings.Sound = 3;
            Settings.Muted = true;
            Settings.Load();
            Assert.AreEqual((3, true), (Settings.Volume, Settings.Muted));
        }

        [Test] public void Full_screen_offers_the_desktop_itself_and_a_window_must_be_smaller()
        {
            CollectionAssert.AreEqual(new[] { V(1280, 720), V(1600, 900), V(1920, 1080) }, Settings.Sizes(V(1920, 1080), true));
            CollectionAssert.AreEqual(new[] { V(1280, 720), V(1600, 900) }, Settings.Sizes(V(1920, 1080), false));
            CollectionAssert.AreEqual(new[] { V(1280, 720), V(1366, 768) }, Settings.Sizes(V(1366, 768), true));
        }
        [Test] public void A_small_desktop_still_has_one_size() => CollectionAssert.AreEqual(new[] { V(1280, 720) }, Settings.Sizes(V(1280, 720), false));

        [Test] public void Sizes_go_from_small_to_large_on_any_desktop()
        {
            foreach (var desktop in new[] { V(1280, 800), V(1366, 768), V(1440, 900), V(1680, 1050), V(1920, 1200), V(2560, 1080), V(2560, 1600), V(3440, 1440), V(3840, 2160), V(5120, 2880) })
                foreach (bool full in new[] { true, false })
                {
                    var all = Settings.Sizes(desktop, full);
                    var walk = new List<Vector2Int> { all[0] };
                    while (Settings.Next(walk[^1], 1, all) is { } next && walk.Count < 20) walk.Add(next);
                    CollectionAssert.AreEquivalent(all, walk, $"{desktop} {full}: her ölçüye düğmeyle ulaşılmalı");
                    while (Settings.Next(walk[^1], -1, all) is { } back && walk.Count < 40) walk.Add(back);
                    Assert.AreEqual(walk[0], walk[^1], $"{desktop} {full}: geri dönülmeli");
                }
        }

        [Test] public void A_window_stretched_by_hand_moves_to_its_neighbour()
        {
            var all = Settings.Sizes(V(2560, 1440), false);
            Assert.AreEqual(V(1600, 900), Settings.Next(V(1437, 803), 1, all));
            Assert.AreEqual(V(1280, 720), Settings.Next(V(1437, 803), -1, all));
            Assert.IsNull(Settings.Next(V(1280, 720), -1, all));
            Assert.IsNull(Settings.Next(V(1920, 1080), 1, all));
        }

        [Test] public void Leaving_full_screen_returns_to_the_last_window_if_it_fits()
        {
            var all = Settings.Sizes(V(1920, 1080), false);
            Assert.AreEqual(V(1280, 720), Settings.WindowSize(V(1280, 720), all));
            Assert.AreEqual(V(1600, 900), Settings.WindowSize(V(0, 0), all), "ilk kez");
            Assert.AreEqual(V(1600, 900), Settings.WindowSize(V(2560, 1440), all), "ekran küçülmüş");
        }
    }
}
