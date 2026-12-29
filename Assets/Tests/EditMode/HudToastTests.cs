using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Parlayan göstergeler ve kapalı reklam düğmesi okunur, balonlar birbirine ve bildirime binmez (#637).
    /// Ekranın kendisini Casino > Bildirim ve Gösterge Galerisi ölçer.
    public class HudToastTests
    {
        const string Core = "Tycoon/Core.uss|", Off = "Tycoon/Rivals.uss|.btn.rank-next.off";

        [TestCase(Core + ".he-stat.flash-good .he-state", Core + ".he-stat.flash-good")]
        [TestCase(Core + ".he-stat.flash-bad .he-state", Core + ".he-stat.flash-bad")]
        [TestCase(Core + ".he-stat.flash-good .he-low", Core + ".he-stat.flash-good")]
        [TestCase(Core + ".he-stat.flash-bad .he-low", Core + ".he-stat.flash-bad")]
        [TestCase(Core + ".he-stat .stat-value", Core + ".he-stat.flash-good")]
        [TestCase(Core + ".he-stat .stat-value", Core + ".he-stat.flash-bad")]
        [TestCase(Core + ".he-stat .he-low", Core + ".he-topbar")]
        [TestCase(Off, Off)]
        [TestCase(Off + ":hover", Off + ":hover")]
        public void Text_can_be_read(string text, string back) => new ContrastTests().Text_stands_out_from_its_background(text, back);

        [Test] public void The_closed_advert_button_does_not_fade() => new ContrastTests().Closed_things_do_not_fade_their_text(Off);

        // ---------- balonlar ----------
        const float Bar = 100, Wide = 1920;
        static Rect Pin(float x, float y) => new(x, y, 42, 50);
        static Rect Apart(Rect want, List<Rect> taken, Vector2 last = default) => StoryUI.Apart(want, taken, Bar, Wide, last);

        [Test] public void A_bubble_with_room_stays_over_its_guest() => Assert.AreEqual(Pin(300, 300), Apart(Pin(300, 300), new List<Rect> { Pin(400, 300) }));

        [Test] public void Bubbles_in_a_crowd_never_touch()
        {
            var placed = new List<Rect>();
            for (int i = 0; i < 20; i++) placed.Add(Apart(Pin(300 + i % 5 * 11, 110 + i % 4 * 9), placed));
            for (int a = 0; a < placed.Count; a++)
            {
                Assert.GreaterOrEqual(placed[a].yMin, Bar, "üst çubuğun altında kalır");
                for (int b = 0; b < a; b++) Assert.IsFalse(placed[a].Overlaps(placed[b]), $"{a} ile {b} üst üste");
            }
        }

        [Test] public void A_bubble_moves_only_as_far_as_it_must()
        {
            var at = Apart(Pin(330, 300), new List<Rect> { Pin(300, 300) });
            Assert.AreEqual(Pin(342, 300), at, "az değen yana çekilir");
        }

        [Test] public void A_bubble_leaves_the_message_free()
        {
            var toast = new Rect(860, 152, 200, 44);
            foreach (float y in new[] { 100f, 130, 150, 170, 190 })
            {
                var at = Apart(Pin(940, y), new List<Rect> { toast });
                Assert.IsFalse(at.Overlaps(toast), $"{y} yerindeki balon bildirimin üstünde"); Assert.GreaterOrEqual(at.yMin, Bar);
            }
        }

        [Test] public void A_bubble_does_not_jump_between_two_equal_places()
        {
            var other = new List<Rect> { Pin(300, 300) }; var first = Apart(Pin(301, 300), other); var last = first.position - Pin(301, 300).position;
            Assert.AreEqual(first.x > 300, Apart(Pin(299, 300), other, last).x > 300, "orta çizgiyi geçince yanı değişmez");
        }

        [Test] public void A_bubble_stays_on_the_screen() => Assert.GreaterOrEqual(Apart(Pin(4, 300), new List<Rect> { Pin(6, 300) }).xMin, 0);

        // ---------- gelir yazıları ----------
        [Test] public void A_gain_goes_under_the_message()
        {
            var toast = new Rect(860, 152, 200, 44); var want = new Rect(900, 160, 70, 26);
            var at = StoryUI.Clear(want, new List<Rect> { toast }, new List<Rect> { toast });
            Assert.AreEqual(toast.yMax, at.yMin);
        }

        [Test] public void A_gain_under_the_message_still_misses_the_bubbles()
        {
            var toast = new Rect(860, 152, 200, 44); var want = new Rect(900, 150, 70, 26); var bubble = Pin(910, 180);
            Assert.IsFalse(StoryUI.Clear(want, new List<Rect> { toast }, new List<Rect> { toast, bubble }).Overlaps(bubble));
        }
    }
}
