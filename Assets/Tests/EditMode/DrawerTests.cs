using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    public class DrawerTests
    {
        [Test] public void Every_section_has_one_chip()
        {
            Assert.That(Hud.DrawerGroups.Length, Is.InRange(6, 7));
            CollectionAssert.AreEquivalent(Catalog.Categories.Concat(new[] { "Floors", "Walls" }), Hud.DrawerGroups.SelectMany(g => g.sections));
            foreach (var (name, icon, sections) in Hud.DrawerGroups)
            {
                Assert.IsNotEmpty(name);
                Assert.IsTrue(Icon.Is3D(icon), name);
                Assert.IsNotEmpty(sections);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Sections_find_their_tab(bool houseEdge)
        {
            var old = Hud.I;
            var go = new GameObject("Drawer"); go.SetActive(false);
            try
            {
                var hud = go.AddComponent<Hud>();
                var tabs = new VisualElement();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(Hud).GetField("houseEdge", flags).SetValue(hud, houseEdge);
                typeof(Hud).GetMethod("BuildTabs", flags).Invoke(hud, new object[] { tabs });
                Assert.AreEqual(houseEdge ? Hud.DrawerGroups.Length : Catalog.Categories.Length, tabs.childCount);
                if (!houseEdge)
                {
                    foreach (var section in Catalog.Categories) Assert.AreEqual(Lang.T(section), ((Label)hud.TabOf(section)).text);
                    return;
                }
                foreach (var (name, icon, sections) in Hud.DrawerGroups)
                {
                    var tab = hud.TabOf(sections[0]);
                    Assert.NotNull(tab, name);
                    Assert.IsTrue(tab.ClassListContains("tab"));
                    Assert.AreEqual(name, tab.tooltip);
                    Assert.AreEqual(icon, tab.Q<Icon>().Kind);
                    foreach (var section in sections) Assert.AreSame(tab, hud.TabOf(section));
                }
            }
            finally { Object.DestroyImmediate(go); Hud.I = old; }
        }

        // ---------- arama ve odanın sekmesi (#1238) ----------
        [TestCase("", true)] [TestCase("sink", true)] [TestCase("SINK", true)] [TestCase("equip", true)] [TestCase("roulette", false)]
        public void Search_looks_at_the_name_and_the_tab(string query, bool found) =>
            Assert.AreEqual(found, Hud.Matches(query, "Sink and WC", Catalog.Get("wc").cat));

        [Test] public void A_room_opens_the_shop_at_the_tab_of_its_own_item()
        {
            string Tab(Casino.Tycoon.RoomKind kind) => Hud.GroupOf(Catalog.Get(Casino.Tycoon.Rooms.FirstItem(Casino.Tycoon.RoomDefs.Of(kind))).cat).name;
            Assert.AreEqual("Equipment", Tab(Casino.Tycoon.RoomKind.Toilet));
            Assert.AreEqual("Bar and seating", Tab(Casino.Tycoon.RoomKind.Bar));
            Assert.AreEqual("Tables", Tab(Casino.Tycoon.RoomKind.Vip));
            foreach (var r in Casino.Tycoon.RoomDefs.All.Where(r => r.next.StartsWith("Place "))) Assert.IsNotNull(Hud.GroupOf(Catalog.Get(Casino.Tycoon.Rooms.FirstItem(r)).cat).sections, r.name);
        }

        [TestCase("Appeal +1.5, Comfort +2", "+1.5")]
        [TestCase("Comfort +6", "+6")]
        [TestCase("Robbery loss −50%", "")]
        [TestCase("No bonus", "")]
        [TestCase("", "")]
        public void Only_the_first_value_is_shown(string effects, string value) => Assert.AreEqual(value, Hud.CardEffect(effects));

        [TestCase("stool", "1")]
        [TestCase("plant", "")]
        [TestCase("cashier", "")]
        public void Only_guest_seats_are_counted(string key, string count) =>
            Assert.AreEqual(count, Hud.CardSeats(Catalog.Get(key).NewData()));

        [TestCase("Appeal +2", Ico.Magnet)]
        [TestCase("Appeal +1.5, Comfort +2", Ico.Magnet)]
        [TestCase("Comfort +6", Ico.Heart)]
        [TestCase("Security +5", Ico.Shield)]
        public void Appeal_is_not_the_star_and_comfort_keeps_the_heart(string effects, Ico icon)
        {
            Assert.AreEqual(icon, Hud.CardIcon(effects));
            Assert.AreNotEqual(Ico.Star, Hud.CardIcon(effects));
        }

        [TestCase("Appeal +2", "Appeal +2")]
        [TestCase("Comfort +1", "Comfort +1")]
        [TestCase("Appeal +1.5, Comfort +2", "Appeal +1.5")]
        [TestCase("Robbery loss −50%", null)]
        public void First_value_tip_names_its_stat(string effects, string tip) =>
            Assert.AreEqual(tip, Hud.CardTip(effects));

        [TestCase("4", "4 seats")]
        [TestCase("1", "1 seat")]
        public void Seat_tip_writes_seats(string count, string tip) =>
            Assert.AreEqual(tip, Hud.SeatTip(count));
    }
}
