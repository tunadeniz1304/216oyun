using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// #1285: 1. mekân devriye tutorial'ı, ilk kez ipucu balonları ve ? Kurallar & Riskler kartı testleri.
    public class TutorialTests
    {
        [SetUp] public void Up() => ItemNames.Register();
        [TearDown] public void Down() => Game.Close();

        static string Save(Game g) => JsonUtility.ToJson(g.ToSave());
        static Game Load(string json)
        {
            var g = Game.Open(Game.FindSystems());
            g.Load(JsonUtility.FromJson<SaveFile>(json));
            return g;
        }

        // ---------- 1. mekân polis devriyesi tutorial'ı ----------
        [Test] public void Patrol_tutorial_starts_only_once_in_first_venue()
        {
            var g = Make.Day(new PatrolTutorial());
            var pt = g.Find<PatrolTutorial>();

            Assert.IsTrue(pt.Begin());
            Assert.IsTrue(pt.Active);
            Assert.IsTrue(pt.Data.done);

            pt.Dismiss();
            Assert.IsFalse(pt.Active);
            Assert.IsFalse(pt.Begin());
        }

        [Test] public void Patrol_tutorial_does_not_start_in_second_venue()
        {
            var g = Make.Day(new PatrolTutorial());
            g.OpenMap(); g.MoveIn(Make.Room(2), 0);
            var pt = g.Find<PatrolTutorial>();

            Assert.IsFalse(pt.Begin());
            Assert.IsFalse(pt.Active);
        }

        [Test] public void Patrol_tutorial_save_and_old_saves_mark_done()
        {
            var g = Make.Day(new PatrolTutorial());
            var pt = g.Find<PatrolTutorial>();
            Assert.IsTrue(pt.Begin());
            pt.Dismiss();

            var g2 = Load(Save(g));
            Assert.IsTrue(g2.Find<PatrolTutorial>().Data.done);
            Assert.IsFalse(g2.Find<PatrolTutorial>().Begin());

            // Eski kayıtta 3. gecedeysek devriye tutorial'ı tekrar açılmaz
            var g3 = Make.Day();
            g3.OpenMap(); g3.MoveIn(Make.Room(1), 0);
            for (int i = 0; i < 2; i++) { Make.PlayNight(g3); g3.NextDay(); }
            var g4 = Load(Save(g3));
            Assert.IsTrue(g4.Find<PatrolTutorial>().Data.done);
        }

        // ---------- "İlk Kez" bağlamsal ipucu balonları ----------
        [Test] public void First_time_hints_do_not_trigger_on_first_night()
        {
            var g = Make.Day(new FirstNight(), new FirstTimeHints());
            var hints = g.Find<FirstTimeHints>();

            hints.CheckTriggers();
            Assert.IsNull(hints.Current);
        }

        [Test] public void First_time_hints_trigger_once_after_first_night_and_queue_cleanly()
        {
            var g = Make.Day(new FirstNight(), new FirstTimeHints());
            var hints = g.Find<FirstTimeHints>();
            g.Find<FirstNight>().Again(false);
            Make.PlayNight(g); g.NextDay(); // 2. güne geçer (G.Night == 2)

            hints.CheckTriggers();
            Assert.IsNotNull(hints.Current);
            Assert.AreEqual(FirstTimeHints.RoomsId, hints.Current.id);
            Assert.IsTrue(hints.HasSeen(FirstTimeHints.RoomsId));

            // Aynı ipucu bir daha eklenmez, yeni ipucu kuyruğa girer
            Assert.IsFalse(hints.TryShow(FirstTimeHints.RoomsId));
            Assert.IsTrue(hints.TryShow(FirstTimeHints.UnfairGamesId));
            Assert.AreEqual(FirstTimeHints.RoomsId, hints.Current.id);

            hints.Dismiss();
            Assert.AreEqual(FirstTimeHints.UnfairGamesId, hints.Current.id);

            hints.Dismiss();
            Assert.IsNull(hints.Current);
            Assert.IsFalse(hints.TryShow(FirstTimeHints.UnfairGamesId));
        }

        [Test] public void First_time_hints_persist_across_save_and_load()
        {
            var g = Make.Day(new FirstTimeHints());
            var hints = g.Find<FirstTimeHints>();
            Assert.IsTrue(hints.TryShow(FirstTimeHints.SecretExitId));
            hints.Dismiss();

            var g2 = Load(Save(g));
            var hints2 = g2.Find<FirstTimeHints>();
            Assert.IsTrue(hints2.HasSeen(FirstTimeHints.SecretExitId));
            Assert.IsFalse(hints2.TryShow(FirstTimeHints.SecretExitId));
        }

        [Test] public void All_first_time_hints_are_concise_single_sentence_english()
        {
            foreach (var h in FirstTimeHints.All)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(h.title), h.id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(h.text), h.id);
                Assert.LessOrEqual(h.text.Length, 110, $"{h.id} çok uzun: {h.text}");
            }
        }

        // ---------- "?" Kurallar & Riskler kartı ----------
        [Test] public void Help_risks_cover_core_rules_and_render_in_help_window()
        {
            var keys = TycoonHud.HelpRisks.Select(r => r.key).ToArray();
            CollectionAssert.AreEqual(new[] { "Heat", "Raids", "Bribes", "Unfair games", "Unpaid debt" }, keys);

            var help = new VisualElement();
            TycoonHud.FillHelp(help);
            var card = help.Q(className: "help-risks");
            Assert.IsNotNull(card, "help-risks kartı eklenmedi");
            var labels = card.Query<Label>(className: "help-key").ToList().Select(l => l.text).ToArray();
            CollectionAssert.AreEqual(keys, labels);
        }
    }
}
