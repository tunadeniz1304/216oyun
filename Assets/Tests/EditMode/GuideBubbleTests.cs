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
            int button = GuideView.Weight(Of("btn")), panel = GuideView.Weight(Of("panel"));
            Assert.AreEqual(GuideView.Side.Right, GuideView.Fit(target, size, screen, new[] { above, below, left, right }, new[] { button, button, button, panel }).side);
        }

        /// İşe alma: "Hire" düğmesinin üstünde adayın yazıları, altında solda boş yer, sağda başka düğmeler var.
        [Test] public void The_bubble_slides_aside_to_leave_the_candidate_readable()
        {
            var hire = new Rect(300, 755, 180, 40); var size = new Vector2(362, 62); var screen = new Rect(0, 0, 1920, 1080);
            var keep = new[] { new Rect(240, 510, 300, 240), new Rect(560, 510, 330, 350), new Rect(512, 872, 200, 44) };
            var (side, say, arrow) = GuideView.Fit(hire, size, screen, keep, new[] { 10, 10, 10 });
            Assert.AreEqual(GuideView.Side.Down, side);
            foreach (var k in keep) Assert.IsFalse(say.Overlaps(k) || arrow.Overlaps(k), $"{say} {arrow} {k}");
            Assert.IsTrue(arrow.xMin >= say.xMin - 1 && arrow.xMax <= say.xMax + 1, "ok cümleden ayrıldı");
        }

        /// Solda tam boy oka yer yokken ok kısalır, cümle ekrandan taşmaz ve karşıdaki yazıyı örtmez.
        [Test] public void The_arrow_gets_shorter_before_the_bubble_leaves_the_screen()
        {
            var target = new Rect(425, 500, 200, 50); var size = new Vector2(362, 62); var screen = new Rect(0, 0, 1920, 1080);
            var keep = new[] { new Rect(0, 0, 1920, 490), new Rect(0, 560, 1920, 520), new Rect(640, 490, 1280, 70) };
            var (side, say, arrow) = GuideView.Fit(target, size, screen, keep, new[] { 10, 10, 10 });
            Assert.AreEqual(GuideView.Side.Left, side);
            Assert.Less(arrow.width, 62);
            Assert.GreaterOrEqual(say.xMin, 0);
            Assert.IsFalse(arrow.Overlaps(target));
        }

        [Test] public void The_words_of_the_opening_scene_never_fade_once_shown()
        {
            Assert.AreEqual(0, IntroStage.WordsAt(0), .001f);
            for (float t = .6f; t <= IntroStage.EndAt; t += .02f) Assert.AreEqual(1, IntroStage.WordsAt(t), .001f, $"{t:0.00}. saniye");
        }

        /// İlk gün dükkân notu tek kısa satırdır (#896): kutuya sığsın diye satır bölmez ve 24 harfi geçmez.
        [Test] public void The_shop_note_is_one_short_line()
        {
            Assert.AreEqual("More opens after night 1", FirstNight.LaterItems);
            Assert.IsFalse(FirstNight.LaterItems.Contains('\n'));
            Assert.LessOrEqual(FirstNight.LaterItems.Length, 24);
        }
    }
}
