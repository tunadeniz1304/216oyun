using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Ekranlarda yazan kira kasadan düşenle aynı mı, eski mekânın geri alınamayan düğmeleri soruyor mu (#540).
    public class RentShownTests
    {
        Game g; CityMap map; Rooms rooms; Staff staff; Building building; Costs costs; OldVenues old;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Open(int tier = 1)
        {
            (map, rooms, staff, building, costs, old) = (new CityMap(), new Rooms(), new Staff(), new Building(), new Costs(), new OldVenues());
            g = Make.Map(map, rooms, staff, building, costs, old);
            g.MoveIn(new VenueData { tier = tier, name = VenueDefs.Of(tier).name, hall = new LayoutData() }, 0);
            g.Set(Stat.Cash, 50000, "test");
            foreach (var w in staff.All.ToArray()) staff.Fire(w);
        }
        void Room(RoomKind kind) => g.Venue.hall.rooms.Add(new RoomZone { room = kind.ToString() });
        Worker Accountant(int skill)
        {
            var w = staff.ForceHire(Role.Accountant);
            w.skill = skill;
            w.loyalty = 3; // sadakat indirimi değiştirmesin (#741)
            return w;
        }

        static List<string> Texts(VisualElement e) => e.Query<Label>().ToList().Select(l => l.text).ToList();
        /// Haritadaki kartın "Rent" satırı.
        string RentOnMap(int tier)
        {
            if (g.Phase != Phase.Map) g.OpenMap();
            map.DrawPage(Phase.Map, new VisualElement());
            map.Select(VenueDefs.Of(tier).place);
            var texts = Texts(map.Card);
            int i = texts.IndexOf("Rent");
            return i < 0 ? null : texts[i + 1];
        }
        List<string> MoveTexts()
        {
            if (g.Phase != Phase.Map) g.OpenMap();
            var page = new VisualElement();
            MoveView.Open(page, map, VenueDefs.Of(g.Venue.tier + 1));
            return Texts(page);
        }
        float PaidRent()
        {
            g.SkipNight();
            return -g.Report.lines.Where(l => l.stat == Stat.Cash && !l.day && l.why == Costs.Rent).Sum(l => l.amount);
        }

        // ---------- harita ----------
        [Test] public void The_map_writes_the_rent_of_every_venue_ahead()
        {
            Open();
            Assert.AreEqual($"{Lang.Money(CostNumbers.Rent[1])} a night", RentOnMap(2));
            Assert.AreEqual($"{Lang.Money(CostNumbers.Rent[2])} a night", RentOnMap(3));
        }

        [Test] public void Your_own_card_writes_what_you_really_pay()
        {
            Open();
            Room(RoomKind.Bar);
            building.Raise();
            Accountant(5);
            string shown = RentOnMap(1);
            g.CloseMap();
            Assert.AreEqual($"{Lang.Money(PaidRent())} a night", shown);
        }

        [Test] public void Your_own_building_has_no_rent_on_the_map()
        {
            Open();
            building.BuyBuilding();
            Assert.AreEqual("$0, building owned", RentOnMap(1));
        }

        // ---------- taşınma ----------
        [Test] public void The_moving_screen_writes_both_rents()
        {
            Open();
            Room(RoomKind.Bar);
            var texts = MoveTexts();
            CollectionAssert.Contains(texts, "RENT A NIGHT");
            CollectionAssert.Contains(texts, $"{Lang.Money(costs.RentDue)}  →  {Lang.Money(CostNumbers.Rent[1])}");
        }

        [TestCase(2)] [TestCase(3)]
        public void The_first_night_costs_the_rent_that_was_shown(int tier)
        {
            Open(tier - 1);
            var w = Accountant(4);
            int shown = MoveView.FirstRent(VenueDefs.Of(tier), new[] { w });
            Assert.Less(shown, CostNumbers.Rent[tier - 1]);
            Assert.AreEqual(CostNumbers.Rent[tier - 1], MoveView.FirstRent(VenueDefs.Of(tier), new Worker[0]), "muhasebeci kalırsa indirim yok");
            g.OpenMap();
            staff.Bring(new[] { w });
            Assert.IsTrue(g.MoveIn(new VenueData { tier = tier, name = VenueDefs.Of(tier).name, hall = new LayoutData() }, 0));
            Assert.AreEqual(shown, PaidRent());
        }

        // ---------- odalar ----------
        [Test] public void Rooms_follow_the_landlord_and_the_accountant()
        {
            Open();
            Room(RoomKind.Bar);
            Assert.AreEqual(40, rooms.DueOf(40));
            building.Raise();
            Assert.AreEqual(48, rooms.DueOf(40));
            Accountant(5);
            Assert.AreEqual(41, rooms.DueOf(40), "48 × 0,85");
            Assert.AreEqual(costs.RentDue, PaidRent(), "indirim iki kere düşmez");
        }

        [Test] public void Rooms_in_your_own_building_cost_nothing()
        {
            Open();
            Room(RoomKind.Bar);
            Assert.IsFalse(rooms.NoRent);
            building.BuyBuilding();
            Assert.IsTrue(rooms.NoRent);
            Assert.AreEqual(0, rooms.DueOf(Rooms.Rent));
            Assert.AreEqual(0, PaidRent());
        }

        // ---------- iki tıklama ----------
        /// Müdürüyle bırakılmış arka oda, haritada açık kartı.
        VenueData LeftBehind()
        {
            Open();
            g.SkipNight();
            g.NextDay();
            old.Chosen = new Worker { id = 901, name = "Ada", role = Role.Manager.ToString(), skill = 3, loyalty = 3, wage = StaffTuning.Wage(Role.Manager, 3) };
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(new VenueData { tier = 2, name = VenueDefs.Of(2).name, hall = new LayoutData() }, 0));
            g.OpenMap();
            map.DrawPage(Phase.Map, new VisualElement());
            map.Select(VenueDefs.Of(1).place);
            return g.Core.past[0];
        }

        [Test] public void Letting_the_manager_go_takes_two_clicks()
        {
            var v = LeftBehind();
            var button = map.Card.Q(className: "old-dismiss");
            OldVenuesView.Press(button, () => old.Dismiss(v));
            Assert.AreEqual("Sure? Let the manager go", button.Q<Label>().text);
            Assert.IsNotNull(OldVenues.ManagerOf(v));
            OldVenuesView.Press(button, () => old.Dismiss(v));
            Assert.IsNull(OldVenues.ManagerOf(v));
        }

        [Test] public void Only_one_question_is_open_at_a_time()
        {
            var v = LeftBehind();
            VisualElement go = map.Card.Q(className: "old-dismiss"), sell = map.Card.Q(className: "old-sell");
            OldVenuesView.Press(sell, () => old.Sell(v));
            OldVenuesView.Press(go, () => old.Dismiss(v));
            Assert.AreEqual(("Sell for $900", "Sure? Let the manager go"), (sell.Q<Label>().text, go.Q<Label>().text));
            OldVenuesView.Press(sell, () => old.Sell(v));
            Assert.AreEqual(1, g.Core.past.Count, "yeniden sormadan satılmaz");
            Assert.IsNotNull(OldVenues.ManagerOf(v));
        }
    }
}
