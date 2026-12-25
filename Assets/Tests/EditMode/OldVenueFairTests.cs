using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Binası alınmış kapalı mekân, müdürün mekâna göre maaşı ve görünen sadakati (#592).
    public class OldVenueFairTests
    {
        Game g; OldVenues old; Building building;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static VenueData Venue(int tier) => new() { tier = tier, name = VenueDefs.Of(tier).name, hall = new LayoutData() };
        /// hiredAt: hangi mekândayken işe alındı.
        static Worker Manager(int hiredAt = 1, int skill = 3, int loyalty = 3) => new() { id = 900, name = "Ada", role = Role.Manager.ToString(), skill = skill, loyalty = loyalty, wage = StaffTuning.Wage(Role.Manager, skill, hiredAt) };

        /// Oyuncu 2. mekânda, arka oda verilen müdürle geride.
        void Open(Worker manager)
        {
            old = new OldVenues(); building = new Building(); g = Make.Map(old, new Staff(), building); g.Core.seed = 7;
            g.MoveIn(Venue(1), 0); g.Set(Stat.Cash, 20000, "test"); Night();
            old.Chosen = manager; g.OpenMap(); Assert.IsTrue(g.MoveIn(Venue(2), 0));
        }
        void Night() { g.SkipNight(); g.NextDay(); }
        VenueData Past => g.Core.past[0];
        /// Arka odanın binası bizim.
        void Own() { building.Data.houses.RemoveAll(h => h.tier == 1); building.Data.houses.Add(new Building.House { tier = 1, owned = true }); }
        string[] Card() { var card = new VisualElement(); Assert.IsTrue(OldVenuesView.Card(old, g, card, 1)); return card.Query<Label>().ToList().Select(l => l.text).ToArray(); }

        // ---------- binası bizim ----------
        [Test] public void A_closed_venue_we_own_loses_nothing_and_does_not_ask()
        {
            Open(Manager()); Own(); old.Dismiss(Past); for (int i = 0; i < 4; i++) Night();
            Assert.AreEqual((0, 0), (old.Of(1).cost, old.Of(1).losses)); Assert.IsNull(old.Asking);
            CollectionAssert.Contains(Card(), "No manager. No rent is due.");
        }
        [Test] public void A_closed_venue_we_rent_still_asks()
        {
            Open(Manager()); old.Dismiss(Past); CollectionAssert.Contains(Card(), "No manager. Only the rent runs.");
            for (int i = 0; i < OldVenueNumbers.Losses; i++) Night(); Assert.AreSame(Past, old.Asking);
        }
        [Test] public void A_losing_manager_still_asks_in_our_own_building()
        {
            Open(Manager()); Own(); old.Of(1).gross = 0; for (int i = 0; i < OldVenueNumbers.Losses; i++) Night(); Assert.AreSame(Past, old.Asking, "maaş zarar yazar");
        }

        // ---------- maaş ----------
        [TestCase(1)] [TestCase(2)] [TestCase(3)] public void The_wage_belongs_to_the_venue_not_to_the_day_of_hiring(int hiredAt)
        {
            Assert.AreEqual(60, OldVenues.WageAt(Venue(1), Manager(hiredAt))); Assert.AreEqual(150, OldVenues.WageAt(Venue(2), Manager(hiredAt)));
        }
        [Test] public void A_better_manager_is_still_paid_more()
        {
            Assert.AreEqual((40, 80), (OldVenues.WageAt(Venue(1), Manager(skill: 1)), OldVenues.WageAt(Venue(1), Manager(skill: 5))));
            Assert.AreEqual((100, 200), (OldVenues.WageAt(Venue(2), Manager(skill: 1)), OldVenues.WageAt(Venue(2), Manager(skill: 5))));
        }

        // ---------- sadakat ----------
        [Test] public void Lost_loyalty_is_in_the_report_and_on_the_map()
        {
            Open(Manager()); CollectionAssert.IsSubsetOf(new[] { "Loyalty", "3 of 5" }, Card());
            g.Set(Stat.Cash, -5000, "test"); g.SkipNight();
            CollectionAssert.Contains(g.Report.notes, "Ada at the back room lost loyalty, now 2 of 5. The till was empty."); g.NextDay();
            CollectionAssert.Contains(Card(), "2 of 5");
        }
        [Test] public void A_paid_manager_stays_loyal() { Open(Manager()); g.SkipNight(); Assert.AreEqual(3, OldVenues.ManagerOf(Past).loyalty); Assert.IsFalse(g.Report.notes.Exists(n => n.Contains("loyalty"))); }
        [Test] public void An_old_save_keeps_its_manager()
        {
            Open(Manager(hiredAt: 3)); var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            old = new OldVenues(); g = Game.Open(old, new Staff(), new Building()); g.Load(f);
            Assert.AreEqual("Ada", OldVenues.ManagerOf(Past).name); Assert.AreEqual(60, OldVenues.WageAt(Past, OldVenues.ManagerOf(Past)));
        }
    }
}
