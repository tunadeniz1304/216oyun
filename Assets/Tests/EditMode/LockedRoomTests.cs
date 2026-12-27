using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Kilitli oda rozeti, puan sayıları ve durum ikonlarının dili (#777).
    public class LockedRoomTests
    {
        [TestCase(null, false)]
        [TestCase("$1,200 short", false)]
        [TestCase("Buy a room first", true)]
        [TestCase("Only by day", true)]
        public void Only_a_missing_condition_locks_a_room(string why, bool locked) => Assert.AreEqual(locked, Rooms.Closed(why));

        [Test] public void The_lock_sits_next_to_the_name_and_fades_the_card()
        {
            var card = new VisualElement(); var head = new VisualElement(); card.Add(head);
            Rooms.Lock(card, head);
            Assert.IsTrue(card.ClassListContains("locked"));
            Assert.AreEqual(1, head.Query<Icon>("lock").ToList().Count);
        }

        [TestCase("Skill", 1, false)] [TestCase("Loyalty", 2, true)] [TestCase("Loyalty", 3, false)]
        public void Ratings_can_be_read_without_counting(string label, int value, bool low)
        {
            var box = new VisualElement();
            StaffPanel.Dots(box, label, value);
            var number = box.Q<Label>(className: "staff-number");
            Assert.AreEqual(value.ToString(), number.text);
            Assert.AreEqual(low, number.ClassListContains("low"));
            Assert.AreEqual(value, box.Query<Icon>(className: "full").ToList().Count);
        }

        [TestCase(District.Harbor)] [TestCase(District.Market)] [TestCase(District.Coast)]
        public void A_rival_hall_is_furnished_and_fits_its_room(District d)
        {
            var l = RivalHall.Layout(d);
            Assert.Greater(l.items.Count, 3);
            Assert.AreEqual(l.items.Count, l.items.Select(i => i.id).Distinct().Count(), "aynı numara iki kez");
            foreach (var i in l.items.Where(i => !Catalog.Get(i.type).wall))
                Assert.IsTrue(Mathf.Abs(i.x) < l.room.w / 2 && Mathf.Abs(i.z) < l.room.d / 2, i.type);
        }

        [Test] public void The_sign_has_no_missing_letters() =>
            CollectionAssert.AreEqual(new[] { "Liman Kahvesi", "Kadife Kulup", "Altin Saray" }, new[] { District.Harbor, District.Market, District.Coast }.Select(RivalHall.Sign));

        [TestCase(0, 40, 0)] [TestCase(9, 40, 5)] [TestCase(40, 12, 12)] [TestCase(200, 99, 30)]
        public void A_busy_rival_looks_full(int guests, int seats, int inside) => Assert.AreEqual(inside, RivalHall.Inside(guests, seats));

        [Test] public void Every_event_icon_is_a_picture()
        {
            var events = typeof(InstantEvent).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(InstantEvent).IsAssignableFrom(t) && t.GetConstructor(System.Type.EmptyTypes) != null)
                .Select(t => (InstantEvent)System.Activator.CreateInstance(t)).ToArray();
            Assert.Greater(events.Length, 8);
            foreach (var e in events)
            {
                Assert.IsTrue(Icon.Is3D(e.Icon), $"{e.Id}: {e.Icon}");
                Assert.IsNotNull(Resources.Load<Texture2D>("Icons/" + e.Icon), e.Icon.ToString());
            }
        }
    }
}
