using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Olay simgelerinin yeri, üst düğmeyle kapatılan ses, ilk gece notu ve göstergenin tek adı (#538).
    public class HudDetailTests
    {
        int volume; bool muted;
        [SetUp] public void Up() => (volume, muted) = (Settings.Volume, Settings.Muted);
        [TearDown] public void Down() { Settings.Sound = volume; Settings.Muted = muted; Game.Close(); Sim.Hold = false; }

        // ---------- olay simgeleri ----------
        static readonly Vector2 Screen = new(1280, 720);
        const float Bar = 67;

        [TestCase(640, -300)] [TestCase(640, 10)] [TestCase(-900, 300)] [TestCase(5000, 300)] [TestCase(640, 5000)] [TestCase(-50, -50)] [TestCase(1400, 900)]
        public void A_pin_never_leaves_the_screen_or_hides_under_the_top_bar(float x, float y)
        {
            var at = EventView.Inside(new Vector2(x, y), Screen, Bar);
            var icon = new Rect(at.x - 28, at.y - 56, 56, 56);
            Assert.Greater(icon.yMin, Bar);
            Assert.Greater(icon.xMin, 0);
            Assert.Less(icon.xMax, Screen.x);
            Assert.Less(icon.yMax, Screen.y);
        }

        [Test] public void A_pin_that_fits_stays_over_its_guest()
        {
            var at = new Vector2(500, 350);
            Assert.AreEqual(at, EventView.Inside(at, Screen, Bar));
        }

        [Test] public void Pins_pushed_to_the_same_corner_do_not_cover_each_other()
        {
            foreach (var spot in new[] { new Vector2(-400, -400), new Vector2(3000, 3000), new Vector2(-50, 300), new Vector2(640, -90) })
            {
                var taken = new List<Vector2>();
                for (int i = 0; i < 6; i++) taken.Add(EventView.Apart(EventView.Inside(spot, Screen, Bar), taken, Screen, Bar));
                for (int i = 0; i < taken.Count; i++)
                {
                    Assert.AreEqual(taken[i], EventView.Inside(taken[i], Screen, Bar), "ekranda kalır");
                    for (int k = 0; k < i; k++) Assert.IsTrue(Mathf.Abs(taken[i].x - taken[k].x) >= 56 || Mathf.Abs(taken[i].y - taken[k].y) >= 56, $"{spot}: {taken[i]} {taken[k]}");
                }
            }
        }

        // ---------- ses ----------
        /// Off'tan artı hep %10 yapar (#670); eski yüksekliği yalnız üst köşedeki düğme geri getirir.
        [Test] public void Plus_from_off_is_ten_percent_and_the_top_button_brings_back_the_old_level()
        {
            Settings.Sound = 10;
            Settings.Muted = true;
            Settings.Step(1);
            Assert.AreEqual((1, false), (Settings.Sound, Settings.Muted));
            Settings.Sound = 6;
            Settings.Muted = true;
            Settings.Muted = false;
            Assert.AreEqual(6, Settings.Sound);
            Settings.Step(1);
            Assert.AreEqual(7, Settings.Sound);
        }

        [Test] public void Plus_after_turning_it_down_to_off_starts_at_ten_percent()
        {
            Settings.Sound = 10;
            for (int i = 0; i < 10; i++) Settings.Step(-1);
            Assert.AreEqual((0, true), (Settings.Sound, Settings.Muted));
            Settings.Step(1);
            Assert.AreEqual((1, false), (Settings.Sound, Settings.Muted));
        }

        // ---------- ilk gece notu ----------
        /// Not yalnız gizli duran, ilk geceden sonra gerçekten açılan eşyaları sayar. Yanında duran kilitli oyunlar 2. mekânın.
        [Test] public void The_first_night_note_names_only_what_the_first_night_opens()
        {
            var g = Game.Open(Game.FindSystems());
            g.NewGame();
            g.MoveIn(VenueDefs.Of(1).Make(), 0);
            var first = g.Find<FirstNight>();
            Assert.IsTrue(first.Guiding);
            StringAssert.DoesNotContain("More items", FirstNight.LaterItems);

            var hidden = Catalog.All.Where(d => !GameMode.InShop(d)).ToList();
            var locked = Catalog.All.Where(d => GameMode.InShop(d) && GameMode.Locked(d)).ToList();
            Assert.IsNotEmpty(locked);
            foreach (var d in locked) Assert.AreEqual("Opens at venue " + g.TierOf(d), GameMode.LockReason(d), d.key);

            first.Data.done = true;
            var opened = hidden.Where(d => GameMode.InShop(d) && !GameMode.Locked(d)).Select(d => Lang.T(d.cat)).ToHashSet();
            foreach (var word in new[] { "Seating", "Bar and cashier", "Decor" }) CollectionAssert.Contains(opened, word);
            foreach (var d in locked) Assert.IsTrue(GameMode.Locked(d), d.key + " ilk geceden sonra da kilitli");
        }

        // ---------- göstergenin adı ----------
        [Test] public void Trust_is_never_written_alone()
        {
            var g = Make.Day();
            g.Set(Stat.Trust, 50, "test");
            g.Set(Stat.Reputation, 40, "test");
            var list = StatChanges.During(g, () =>
            {
                g.Add(Stat.Reputation, -1, "a");
                g.Add(Stat.Trust, -2, "b");
                g.Add(Stat.Cash, -60, "c");
            });
            CollectionAssert.AreEquivalent(new[] { "Customer trust −2", "Reputation −1", "Cash −$60" }, list.Select(StatNames.Say));
            Assert.AreEqual("Cash −$60, reputation −1, customer trust −2.", StatNames.Say(list));
            Assert.AreEqual("Customer trust −2.", StatNames.Say(list.Where(c => c.stat == Stat.Trust).ToList()));
            Assert.AreEqual("", StatNames.Say(new List<StatChange>()));
        }
    }
}
