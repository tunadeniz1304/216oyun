using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    public class CityMapTests
    {
        /// #326'nın yerine geçen deneme sistemi.
        class FakeGoals : GameSystem, IVenueGoals
        {
            public readonly HashSet<string> done = new();
            public bool IsDone(string goal) => done.Contains(goal);
        }

        /// #327'nin yerine geçen deneme sistemi.
        class FakeRivals : GameSystem, IRivalSource
        {
            public readonly List<RivalInfo> list = new();
            public IReadOnlyList<RivalInfo> Rivals => list;
        }

        CityMap map; FakeGoals goals;
        static VenueDef One => VenueDefs.Of(1);
        static VenueDef Two => VenueDefs.Of(2);
        static VenueDef Three => VenueDefs.Of(3);

        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            if (Saves.Dir != null && Directory.Exists(Saves.Dir)) Directory.Delete(Saves.Dir, true);
            Saves.Dir = null;
        }

        Game New() => Make.Map(map = new CityMap(), goals = new FakeGoals());
        /// 1. mekân haritadan alınmış, yeniden haritada.
        Game WithFirst() { var g = New(); Assert.IsTrue(map.Buy(One)); g.OpenMap(); return g; }
        static List<string> Texts(VisualElement e) => e.Query<Label>().ToList().Select(l => l.text).ToList();
        VisualElement Page() { var page = new VisualElement(); Assert.IsTrue(map.DrawPage(Phase.Map, page)); return page; }

        // ---------- tablo ----------
        [Test] public void There_is_one_venue_in_each_district_with_the_agreed_numbers()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, VenueDefs.All.Select(v => v.tier));
            CollectionAssert.AreEqual(new[] { District.Harbor, District.Market, District.Coast }, VenueDefs.All.Select(v => v.district));
            CollectionAssert.AreEqual(new[] { 1500, 6000, 15000 }, VenueDefs.All.Select(v => v.price));
            CollectionAssert.AreEqual(new[] { 3, 10, 13 }, VenueDefs.All.Select(v => v.rooms));
            CollectionAssert.AreEqual(new[] { 0, 45, 70 }, VenueDefs.All.Select(v => v.reputation));
            foreach (var v in VenueDefs.All) foreach (var key in v.games) Assert.IsNotNull(HouseEdge.Of(key), key);
        }

        // ---------- satın alma ----------
        [Test] public void Buying_the_first_venue_leaves_1500()
        {
            var g = New();
            Assert.IsTrue(map.CanBuy(One).Ok);
            Assert.IsTrue(map.Buy(One));
            Assert.AreEqual(1500, g.Cash); Assert.AreEqual(Phase.Day, g.Phase);
            Assert.AreEqual(1, g.Venue.tier); Assert.AreEqual("Back room", g.Venue.name); Assert.AreEqual(1, g.Venue.hall.room.look);
        }

        [Test] public void The_first_venue_asks_only_for_cash()
        {
            var g = New(); g.Add(Stat.Cash, -1600, "Test");
            var c = map.CanBuy(One);
            CollectionAssert.AreEqual(new[] { Need.Cash }, c.terms.Select(t => t.need));
            Assert.IsFalse(c.Ok); Assert.AreEqual("$100 short", c[Need.Cash].missing);
            Assert.IsFalse(map.Buy(One)); Assert.IsNull(g.Venue); Assert.AreEqual(1400, g.Cash);
        }

        [Test] public void The_second_venue_names_every_missing_condition()
        {
            WithFirst();
            var c = map.CanBuy(Two);
            CollectionAssert.AreEqual(new[] { Need.Goals, Need.Reputation, Need.Cash }, c.terms.Select(t => t.need));
            Assert.IsFalse(c.Ok);
            Assert.AreEqual("0 / 2", c[Need.Goals].now); Assert.AreEqual("2 goals left", c[Need.Goals].missing);
            Assert.AreEqual("20 / 45", c[Need.Reputation].now); Assert.AreEqual("25 more needed", c[Need.Reputation].missing);
            Assert.AreEqual("$1,500 / $6,000", c[Need.Cash].now); Assert.AreEqual("$4,500 short", c[Need.Cash].missing);
        }

        [Test] public void Each_condition_is_checked_on_its_own([Values(Need.Goals, Need.Reputation, Need.Cash)] Need missing)
        {
            var g = WithFirst();
            goals.done.Add(VenueDefs.FirstRenovation);
            if (missing != Need.Goals) goals.done.Add(VenueDefs.SecondTable);
            if (missing != Need.Reputation) g.Set(Stat.Reputation, 45, "Test");
            if (missing != Need.Cash) g.Set(Stat.Cash, 6000, "Test");
            var c = map.CanBuy(Two);
            CollectionAssert.AreEqual(new[] { missing }, c.terms.Where(t => !t.done).Select(t => t.need));
            Assert.IsNotNull(c[missing].missing); Assert.IsTrue(c.terms.Where(t => t.done).All(t => t.missing == null));
            int cash = g.Cash; Assert.IsFalse(map.Buy(Two)); Assert.AreEqual(1, g.Venue.tier); Assert.AreEqual(cash, g.Cash);
        }

        [Test] public void With_all_three_conditions_the_second_venue_is_sold()
        {
            var g = WithFirst(); Ready(g, Two);
            Assert.IsTrue(map.CanBuy(Two).Ok); Assert.IsTrue(map.Buy(Two));
            Assert.AreEqual(2, g.Venue.tier); Assert.AreEqual(0, g.Cash); Assert.AreEqual(0, g.Venue.hall.items.Count);
            Assert.IsTrue(map.CanBuy(One).owned); Assert.IsFalse(map.CanBuy(One).Ok);
        }

        [Test] public void Reputation_counts_as_the_number_on_the_screen()
        {
            var g = WithFirst(); g.Set(Stat.Reputation, 44.4f, "Test"); Assert.IsFalse(map.CanBuy(Two)[Need.Reputation].done);
            g.Set(Stat.Reputation, 44.5f, "Test"); Assert.AreEqual("45", g.Get(Stat.Reputation).ToString("0")); Assert.IsTrue(map.CanBuy(Two)[Need.Reputation].done);
        }

        [Test] public void The_order_cannot_be_skipped()
        {
            var g = New(); Ready(g, Three);
            Assert.IsFalse(map.Buy(Three)); Assert.IsFalse(map.Buy(Two)); Assert.IsNull(g.Venue);
            Assert.AreEqual("Buy the back room first", map.CanBuy(Two)[Need.Order].missing);

            map.Buy(One); g.OpenMap(); Ready(g, Three);
            Assert.IsFalse(map.Buy(Three)); Assert.AreEqual(1, g.Venue.tier);
            Assert.AreEqual("Buy the nightclub first", map.CanBuy(Three)[Need.Order].missing);

            Ready(g, Two); Assert.IsTrue(map.Buy(Two)); g.OpenMap(); Ready(g, Three);
            Assert.IsNull(map.CanBuy(Three)[Need.Order]); Assert.IsTrue(map.Buy(Three)); Assert.AreEqual(3, g.Venue.tier);
        }

        [Test] public void A_venue_is_not_sold_twice_or_outside_the_map()
        {
            var g = WithFirst(); g.Add(Stat.Cash, 9000, "Test"); Assert.IsFalse(map.Buy(One));
            Ready(g, Two); g.CloseMap(); Assert.IsFalse(map.Buy(Two)); Assert.AreEqual(1, g.Venue.tier);
        }

        [Test] public void Without_a_goal_system_no_goal_is_done()
        {
            var g = Make.Map(map = new CityMap()); map.Buy(One); g.OpenMap(); g.Set(Stat.Reputation, 100, "Test"); g.Set(Stat.Cash, 50000, "Test");
            CollectionAssert.AreEqual(new[] { Need.Goals }, map.CanBuy(Two).terms.Where(t => !t.done).Select(t => t.need));
        }

        void Ready(Game g, VenueDef v)
        {
            foreach (var x in v.goals) goals.done.Add(x.key);
            g.Set(Stat.Reputation, Mathf.Max(v.reputation, g.Get(Stat.Reputation)), "Test"); g.Set(Stat.Cash, v.price, "Test");
        }

        // ---------- gidip dönme ve kayıt ----------
        [Test] public void Going_to_the_map_and_back_changes_nothing()
        {
            var probe = new Probe(); var g = Make.Map(map = new CityMap(), new Shop(), new Staff(), probe); map.Buy(One);
            g.Venue.hall.items.Add(new ItemData { id = 40, type = "hilo", x = 1 }); g.Add(Stat.Heat, 12, "Test"); g.Add(Stat.Cash, -400, "Table");
            var hall = g.Venue.hall; string before = JsonUtility.ToJson(g.ToSave()); probe.log.Clear();
            g.OpenMap(); Assert.AreEqual(Phase.Map, g.Phase); Page(); g.CloseMap();
            Assert.AreEqual(Phase.Day, g.Phase); Assert.AreSame(hall, g.Venue.hall); Assert.AreEqual(before, JsonUtility.ToJson(g.ToSave())); CollectionAssert.IsEmpty(probe.log);
        }

        [Test] public void The_bought_venue_is_there_after_loading()
        {
            Saves.Dir = Path.Combine(Path.GetTempPath(), "HouseEdgeTest_" + System.Guid.NewGuid().ToString("N"));
            var g = Game.Open(map = new CityMap()); g.OnSave = Saves.Write; g.NewGame(); map.Buy(One); g.OpenMap(); g.Save(); // haritadayken çıkıldı
            var h = Game.Open(map = new CityMap()); h.Load(Saves.Read(out var problem));
            Assert.IsNull(problem); Assert.AreEqual(Phase.Day, h.Phase); Assert.AreEqual(1500, h.Cash); Assert.AreEqual(1, h.Venue.tier);
            h.OpenMap(); Assert.IsTrue(map.CanBuy(One).owned); Assert.AreEqual("25 more needed", map.CanBuy(Two)[Need.Reputation].missing);
        }

        [Test] public void A_new_game_closed_on_the_map_can_still_buy()
        {
            Saves.Dir = Path.Combine(Path.GetTempPath(), "HouseEdgeTest_" + System.Guid.NewGuid().ToString("N"));
            var g = Game.Open(map = new CityMap()); g.OnSave = Saves.Write; g.NewGame();
            var h = Game.Open(map = new CityMap()); h.Load(Saves.Read(out _)); Assert.AreEqual(Phase.Map, h.Phase); Assert.IsTrue(map.Buy(One)); Assert.AreEqual(1500, h.Cash);
        }

        // ---------- olay kartlarıyla birlikte (#314) ----------
        Game WithCard(out Events events, out FakeCard card)
        {
            events = new Events(card = new FakeCard { morning = true }); var g = Make.Map(map = new CityMap(), goals = new FakeGoals(), events); map.Buy(One);
            events.Data.waiting.Add(card.Id); return g;
        }

        [Test] public void A_card_waiting_for_the_day_is_asked_after_the_map()
        {
            var g = WithCard(out var events, out var card); Assert.IsTrue(map.Open()); Assert.AreEqual(Phase.Map, g.Phase);
            events.Step(); Assert.IsNull(events.Card, "haritada kart açılmaz"); Assert.IsFalse(Sim.Hold);
            g.CloseMap(); Assert.AreEqual("Answer the card first", g.WhyClosed()); events.Step(); Assert.AreSame(card, events.Card.what);
            events.Pick("accept"); events.Continue(); Assert.AreEqual("accept", card.picked); Assert.IsNull(events.Card); Assert.IsNull(g.WhyClosed()); Assert.IsTrue(g.OpenNight());
        }

        [Test] public void The_map_does_not_open_over_a_card()
        {
            var g = WithCard(out var events, out _); events.Step(); Assert.IsNotNull(events.Card);
            Assert.IsFalse(map.Open()); Assert.AreEqual(Phase.Day, g.Phase); Assert.IsNull(events.Card.result);
            events.Pick("accept"); events.Continue(); Assert.IsTrue(map.Open()); g.CloseMap(); Assert.AreEqual(Phase.Day, g.Phase);
        }

        [Test] public void A_waiting_card_survives_moving_to_the_next_venue()
        {
            var g = WithCard(out var events, out var card); map.Open(); Ready(g, Two); Assert.IsTrue(map.Buy(Two));
            events.Step(); Assert.AreSame(card, events.Card.what); Assert.AreEqual(1, events.TimesSeen(card.Id));
        }

        // ---------- rakipler ----------
        [Test] public void Three_rivals_wait_for_their_numbers_one_in_each_district()
        {
            New(); CollectionAssert.AreEquivalent(new[] { "Altın Saray", "Kadife Kulüp", "Liman Kahvesi" }, map.Rivals.Select(r => r.name));
            CollectionAssert.AreEquivalent(new[] { District.Harbor, District.Market, District.Coast }, map.Rivals.Select(r => r.district));
        }

        [Test] public void The_rival_system_replaces_the_placeholder_numbers()
        {
            var rivals = new FakeRivals(); rivals.list.Add(new RivalInfo { name = "Test Club", district = District.Coast, reputation = 61, guests = 17, week = 4321 });
            Make.Map(map = new CityMap(), rivals); Assert.AreSame(rivals.list, map.Rivals);
            var texts = Texts(Page()); CollectionAssert.Contains(texts, "Test Club"); CollectionAssert.DoesNotContain(texts, "Altın Saray");
            map.Select(CityDrawing.Place.CoastRival); texts = Texts(map.Card); CollectionAssert.IsSubsetOf(new[] { "Test Club", "61", "17", "$4,321" }, texts);
        }

        // ---------- ekran ----------
        [Test] public void The_first_map_offers_the_back_room()
        {
            New(); var page = Page(); var card = Texts(map.Card);
            CollectionAssert.IsSubsetOf(new[] { "HARBOR", "Back room", "$1,500", "Up to 3", "Hi-Lo", "Street craps", "Buy for $1,500" }, card);
            Assert.IsNull(page.Q(className: "map-back"), "mekân yokken dönülecek yer yok"); Assert.AreEqual(6, page.Query(className: "map-pin").ToList().Count);
        }

        [Test] public void The_first_venue_buy_button_requires_two_clicks()
        {
            var g = New(); Page();
            var btn = map.Card.Q(className: "map-buy");
            Assert.IsNotNull(btn);
            ((System.Action)btn.userData)();
            Assert.AreEqual(Phase.Map, g.Phase);
            Assert.IsNull(g.Venue);
            Assert.IsTrue(btn.ClassListContains("ask"));
            Assert.AreEqual("Sure? Buy for $1,500", btn.Q<Label>().text);

            ((System.Action)btn.userData)();
            Assert.AreEqual(Phase.Day, g.Phase);
            Assert.IsNotNull(g.Venue);
            Assert.AreEqual(1, g.Venue.tier);
            Assert.AreEqual(1500, g.Cash);
        }

        [Test] public void The_locked_card_writes_what_is_missing_and_has_no_buy_button()
        {
            WithFirst(); var page = Page(); map.Select(CityDrawing.Place.Nightclub); var card = Texts(map.Card);
            CollectionAssert.IsSubsetOf(new[] { "Nightclub", "Locked", "Goals", "2 goals left", "Do your first renovation", "Place a second game table", "Reputation", "25 more needed", "Cash", "$4,500 short" }, card);
            Assert.IsNull(map.Card.Q(className: "map-buy")); Assert.IsNotNull(page.Q(className: "map-back"));
        }

        /// Kendi yerinde yalnız kira, oda sayısı ve Go inside kalır (#895).
        [Test] public void Your_own_card_is_short()
        {
            var g = WithFirst(); Page(); map.Select(CityDrawing.Place.BackRoom); var card = Texts(map.Card);
            CollectionAssert.IsSubsetOf(new[] { "Your place", "Rent", "Rooms", "Up to 3", "Go inside" }, card);
            foreach (var gone in new[] { "Your title", "Price", "Opened here", "Hi-Lo" }) CollectionAssert.DoesNotContain(card, gone);
            Assert.IsNull(map.Card.Q(className: "map-say")); Assert.IsNotNull(map.Card.Q(className: "map-go")); Assert.AreEqual(Phase.Map, g.Phase);
        }

        [Test] public void The_open_card_follows_the_numbers()
        {
            var g = WithFirst(); Page(); map.Select(CityDrawing.Place.Nightclub); Ready(g, Two); map.Select(CityDrawing.Place.Nightclub);
            Assert.IsNotNull(map.Card.Q(className: "map-buy")); CollectionAssert.Contains(Texts(map.Card), "Buy for $6,000");
        }

        [Test] public void Other_pages_are_left_to_their_owners() { New(); var page = new VisualElement(); Assert.IsFalse(map.DrawPage(Phase.Report, page)); Assert.IsFalse(map.DrawPage(Phase.Over, page)); Assert.AreEqual(0, page.childCount); }

        [Test] public void The_real_game_finds_the_map() => Assert.IsTrue(Game.FindSystems().Exists(s => s is CityMap));
    }
}
