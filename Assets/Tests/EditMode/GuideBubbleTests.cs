using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Rehber balonu basılan ve okunan yerden kaçınır, açılış sahnesinin yazısı sönmez (#730).
    public class GuideBubbleTests
    {
        static VisualElement Of(string cls) { var e = new VisualElement(); e.AddToClassList(cls); return e; }

        [TestCase("btn", 10)]
        [TestCase("tab", 10)]
        [TestCase("open", 10)]
        [TestCase("goal-card", 10)]
        [TestCase("card", 3)]
        [TestCase("panel", 1)]
        public void Things_you_press_cost_more_than_empty_panels(string cls, int weight) => Assert.AreEqual(weight, GuideView.Weight(Of(cls)));

        [Test] public void Words_on_a_candidate_cost_as_much_as_a_button()
        {
            var card = Of("staff-card"); var row = new VisualElement(); var name = new Label("Deniz"); row.Add(name); card.Add(row);
            Assert.AreEqual(10, GuideView.Weight(name));
            Assert.AreEqual(1, GuideView.Weight(new Label("Deniz")));
        }

        /// Balonun yolunda aynı büyüklükte bir düğme ve boş bir panel varsa panelin üstüne konur.
        [Test] public void The_bubble_prefers_an_empty_panel_to_a_button()
        {
            var target = new Rect(700, 500, 200, 60); var size = new Vector2(260, 62); var screen = new Rect(0, 0, 1920, 1080);
            var above = new Rect(0, 0, 1920, 490); var below = new Rect(0, 570, 1920, 510); var left = new Rect(0, 490, 690, 80); var right = new Rect(910, 490, 1010, 80);
            var keep = new System.Collections.Generic.List<Rect> { right };
            for (int i = 0; i < GuideView.Weight(Of("btn")); i++) { keep.Add(above); keep.Add(below); keep.Add(left); }
            Assert.AreEqual(GuideView.Side.Right, GuideView.Fit(target, size, screen, keep).side);
        }

        [Test] public void The_words_of_the_opening_scene_never_fade_once_shown()
        {
            Assert.AreEqual(0, IntroStage.WordsAt(0), .001f);
            for (float t = .6f; t <= IntroStage.EndAt; t += .02f) Assert.AreEqual(1, IntroStage.WordsAt(t), .001f, $"{t:0.00}. saniye");
        }
    }
}
