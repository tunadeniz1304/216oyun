using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Eski mekân: müdürle işletme, satış, ısı ve sabah sorusu (#333).
    public class OldVenuesTests
    {
        Game g; OldVenues old; Staff staff; Building building; Probe probe; int earn;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        /// 1. mekânda, kasada $20,000, gecelik brüt geliri earn olan oyun.
        void Open(int gross = 1000, params GameSystem[] more)
        {
            earn = gross;
            probe = new Probe();
            probe.onEnd = _ => g.Add(Stat.Cash, earn, "Drinks");
            old = new OldVenues(); staff = new Staff(); building = new Building();
            g = Make.Map(more.Concat(new GameSystem[] { probe, old, staff, building }).ToArray());
            g.Core.seed = 7;
            g.MoveIn(Venue(1), 0);
            g.Set(Stat.Cash, 20000, "test");
        }
        static VenueData Venue(int tier) => new() { tier = tier, name = VenueDefs.Of(tier).name, hall = new LayoutData() };
        static Worker Manager(int skill = 3, string name = "Ada", int loyalty = 3) =>
            new() { id = 900 + skill, name = name, role = Role.Manager.ToString(), skill = skill, loyalty = loyalty, wage = StaffTuning.Wage(Role.Manager, skill) };
        void Night() { g.SkipNight(); g.NextDay(); }
        void Nights(int n) { for (int i = 0; i < n; i++) Night(); }
        /// Gündüzden sıradaki mekâna.
        void Move(Worker manager = null)
        {
            old.Chosen = manager;
            staff.Bring(staff.All.ToList()); // eski mekânda yalnız testin koydukları kalsın
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Venue(g.Venue.tier + 1), 0));
        }
        /// Bir gece işletip arka odadan kulübe.
        void Leave(Worker manager = null) { Night(); Move(manager); }
        VenueData Past => g.Core.past[0];
        ItemData Put(string type)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            return d;
        }
        static float Line(NightReport r, string why, bool day = false) => r.lines.Where(l => l.stat == Stat.Cash && l.day == day && l.why == why).Sum(l => l.amount);
        static float Heat(NightReport r, string why) => r.lines.Where(l => l.stat == Stat.Heat && l.why == why).Sum(l => l.amount);

        // ---------- işletme ----------
        [Test] public void With_a_manager_the_old_venue_keeps_earning()
        {
            Open();
            Leave(Manager());
            Assert.AreEqual(1, g.Core.past.Count);
            Assert.AreEqual("Ada", OldVenues.ManagerOf(Past).name);
            Assert.AreEqual(1000, old.Of(1).gross);
            Night();
            // brüt 1000'in %60'ı, eksi kira ve 1. mekânda maaşın %40'ı 60
            Assert.AreEqual(600 - CostNumbers.Rent[0] - 60, Line(g.Report, "Back room"));
            Assert.AreEqual((600, CostNumbers.Rent[0] + 60), (old.Of(1).earned, old.Of(1).cost));
            Assert.AreEqual("Runs without you", old.Status(1));
        }

        [Test] public void The_gross_is_the_average_of_the_last_seven_nights()
        {
            Open(9000);
            Night();
            earn = 700;
            Nights(7);
            Move(Manager());
            Assert.AreEqual(700, old.Of(1).gross);
            CollectionAssert.IsEmpty(old.Data.days);
        }

        [Test] public void Without_one_it_is_sold_for_sixty_percent()
        {
            Open();
            Night();
            int cash = g.Cash;
            Move();
            CollectionAssert.IsEmpty(g.Core.past);
            Assert.AreEqual(cash + 900, g.Cash);
            Assert.AreEqual(900, g.Core.today.lines.Single(l => l.why == "Sold the back room" && l.day).amount);
            Assert.AreEqual("Sold", old.Status(1));
            Assert.IsNull(old.Of(1));
        }

        [Test] public void The_line_is_exactly_the_change_in_the_till()
        {
            Open(337);
            Leave(Manager(2));
            earn = 0;
            int cash = g.Cash;
            g.SkipNight();
            Assert.AreEqual(g.Cash - cash, Line(g.Report, "Back room"));
            Assert.AreEqual(old.Of(1).earned - old.Of(1).cost, Line(g.Report, "Back room"));
            Assert.AreEqual(Mathf.RoundToInt(337 * .55f), old.Of(1).earned);
        }

        /// #985: müdürle işleyen mekân, boşaltıldığı kadar az kazanır.
        [Test] public void Taking_items_out_before_leaving_cuts_what_it_earns()
        {
            Open();
            var hall = g.Venue.hall;
            Put("hilo"); var second = Put("hilo"); Put("plant");
            Night();
            Assert.AreEqual(1f, old.LeftIn(hall)); Assert.AreEqual(600, old.EarnedBy(g.Venue, 3));
            hall.items.Remove(second); hall.box.Add(second);
            Assert.AreEqual(.5f, old.LeftIn(hall), .01f, "masaların yarısı kaldı, süs kurtarmaz");
            Move(Manager());
            Assert.AreEqual(500, old.Of(1).gross, 5); Assert.AreEqual(300, old.EarnedBy(Past, 3), 5);
            CollectionAssert.IsEmpty(old.Data.stock); CollectionAssert.IsEmpty(old.Data.games);
        }

        [Test] public void Taking_only_decor_cuts_it_too_and_adding_items_gives_no_bonus()
        {
            Open();
            var hall = g.Venue.hall;
            Put("hilo"); var sofa = Put("sofa");
            Night();
            hall.items.Remove(sofa);
            Assert.That(old.LeftIn(hall), Is.GreaterThan(0f).And.LessThan(1f));
            hall.items.Add(sofa); Put("hilo");
            Assert.AreEqual(1f, old.LeftIn(hall));
        }

        /// Bu kuraldan önceki kayıtta gecelerin eşyası yazmaz: gelir düşmez.
        [Test] public void An_old_save_without_the_record_loses_nothing()
        {
            Open(); Put("hilo"); Night();
            old.Data.stock.Clear(); old.Data.games.Clear(); g.Venue.hall.items.Clear();
            Assert.AreEqual(1f, old.LeftIn(g.Venue.hall));
        }

        [Test] public void A_better_manager_earns_more()
        {
            Open();
            Leave(Manager());
            Assert.AreEqual(500, old.EarnedBy(Past, 1));
            Assert.AreEqual(600, old.EarnedBy(Past, 3));
            Assert.AreEqual(700, old.EarnedBy(Past, 5));
        }

        [Test] public void Tables_without_a_dealer_cost_a_wage()
        {
            Open();
            var table = Put("hilo");
            Leave(Manager());
            int filled = old.CostOf(Past, OldVenues.ManagerOf(Past));
            Assert.AreEqual(CostNumbers.Rent[0] + 60 + StaffTuning.Wage(Role.Dealer, 1), filled);
            Past.people.Add(new Worker { id = 1, name = "Can", role = Role.Dealer.ToString(), skill = 3, wage = 55, table = table.id });
            Assert.AreEqual(CostNumbers.Rent[0] + 60 + 55, old.CostOf(Past, OldVenues.ManagerOf(Past)));
        }

        [Test] public void Rooms_and_machines_cost_but_broken_ones_do_not()
        {
            Open();
            var slot = Put("slot");
            g.Venue.hall.rooms.Add(new RoomZone { room = RoomKind.Toilet.ToString() });
            Leave(Manager());
            int rent = CostNumbers.Rent[0] + RoomDefs.Of(RoomKind.Toilet).rent;
            Assert.AreEqual(rent + 60 + ItemStats.Nightly(slot), old.CostOf(Past, OldVenues.ManagerOf(Past)));
            slot.broken = true;
            Assert.AreEqual(rent + 60, old.CostOf(Past, OldVenues.ManagerOf(Past)));
        }

        [Test] public void The_front_of_the_club_keeps_its_rent()
        {
            Open();
            Leave(Manager());
            Night();
            g.Venue.hall.works.Add(nameof(RoomKind.Front));
            Move(Manager());
            Assert.AreEqual(CostNumbers.Rent[1] + RoomDefs.FrontOf(2).rent, old.CostOf(g.Core.past[1], null));
        }

        // ---------- kapalı mekân ----------
        [Test] public void A_closed_venue_still_pays_rent()
        {
            Open();
            Leave(Manager());
            Past.people.Add(new Worker { id = 1, name = "Can", role = Role.Guard.ToString(), skill = 3, wage = 55 });
            old.Dismiss(Past);
            Assert.IsNull(OldVenues.ManagerOf(Past));
            Assert.AreEqual("Closed", old.Status(1));
            g.SkipNight();
            Assert.AreEqual(-CostNumbers.Rent[0], Line(g.Report, "Back room"));
            Assert.AreEqual(1, old.Of(1).losses);
        }

        [Test] public void Three_losing_nights_ask()
        {
            Open(0);
            Leave(Manager());
            Nights(2);
            Assert.IsNull(old.Asking);
            Night();
            Assert.AreSame(Past, old.Asking);
            old.Keep(Past);
            Assert.IsNull(old.Asking);
            Assert.AreEqual(0, old.Of(1).losses);
        }

        [Test] public void A_winning_night_breaks_the_row()
        {
            Open(0);
            Leave(Manager());
            Nights(2);
            old.Of(1).gross = 1000;
            Night();
            Assert.AreEqual(0, old.Of(1).losses);
        }

        [Test] public void An_unpaid_manager_quits()
        {
            Open(0);
            Leave(Manager(loyalty: 2));
            g.Set(Stat.Cash, -5000, "test");
            Night();
            Assert.AreEqual(1, OldVenues.ManagerOf(Past).loyalty);
            g.SkipNight();
            Assert.IsNull(OldVenues.ManagerOf(Past));
            CollectionAssert.Contains(g.Report.notes, "Ada quit. The back room is closed.");
            Assert.IsFalse(g.Report.notes.Exists(n => n.StartsWith(Costs.NotPaid)));
        }

        // ---------- ısı ----------
        [Test] public void Half_its_heat_reaches_us()
        {
            Open(0, new Heat());
            Leave(Manager());
            g.SkipNight();
            Assert.AreEqual(2 * 1.5f * .5f, Heat(g.Report, "Old venue"), .001f);
            g.NextDay();
            old.Dismiss(Past);
            g.SkipNight();
            Assert.AreEqual(0, Heat(g.Report, "Old venue"), "kapalı mekân ısı yapmaz");
        }

        [Test] public void A_quiet_night_stays_calm()
        {
            Open(0, new Heat());
            Leave(Manager());
            g.Set(Stat.Heat, 50, "test");
            g.SkipNight();
            Assert.AreEqual(-PoliceNumbers.CalmNight, Heat(g.Report, "Calm night"), .001f);
            Assert.Greater(Heat(g.Report, "Old venue"), 0);
        }

        // ---------- birden çok mekân, müdür ----------
        [Test] public void Two_old_venues_work_side_by_side()
        {
            Open();
            Leave(Manager());
            earn = 4000;
            Night();
            Move(Manager(5, "Ege"));
            earn = 0;
            g.SkipNight();
            Assert.AreEqual(2, g.Core.past.Count);
            Assert.AreEqual(600 - CostNumbers.Rent[0] - 60, Line(g.Report, "Back room"));
            // brüt 4000'in %70'i, eksi kulübün kirası ve tam maaş 200
            Assert.AreEqual(2800 - CostNumbers.Rent[1] - 200, Line(g.Report, "Nightclub"));
        }

        [Test] public void Your_own_manager_can_stay()
        {
            Open();
            Leave(Manager());
            var mine = staff.ForceHire(Role.Manager);
            Night();
            old.Chosen = Manager(5, "Ege");
            g.OpenMap();
            staff.Bring(staff.All.Where(w => w.Role != Role.Manager).ToList());
            Assert.IsTrue(g.MoveIn(Venue(3), 0));
            var club = g.Core.past[1];
            Assert.AreEqual(mine.name, OldVenues.ManagerOf(club).name);
            Assert.AreEqual(1, club.people.Count(w => w.Role == Role.Manager), "seçilen aday oraya girmez");
            Assert.IsNull(old.Chosen);
        }

        [Test] public void A_closed_venue_takes_a_new_manager_once()
        {
            Open();
            Leave(Manager());
            Night();
            Move(Manager(2, "Ege"));
            var room = g.Core.past[0];
            var club = g.Core.past[1];
            old.Dismiss(room);
            old.Dismiss(club);
            var candidate = old.Candidates[0];
            Assert.IsTrue(old.Hire(room, candidate));
            CollectionAssert.DoesNotContain(old.Candidates.Select(w => w.id), candidate.id);
            Assert.IsFalse(old.Hire(room, old.Candidates[0]), "müdürü olan mekân ikincisini almaz");

            var mine = staff.ForceHire(Role.Manager);
            Assert.IsTrue(old.Hire(club, mine));
            Assert.IsFalse(staff.Holds(mine));
            Assert.AreSame(mine, OldVenues.ManagerOf(club));
        }

        // ---------- satış ----------
        [Test] public void A_sold_venue_is_gone()
        {
            Open();
            Leave(Manager());
            var room = Past;
            int cash = g.Cash;
            Assert.IsTrue(old.Sell(room));
            Assert.IsFalse(old.Sell(room));
            Assert.AreEqual(cash + 900, g.Cash);
            CollectionAssert.IsEmpty(g.Core.past);
            Assert.IsNull(Moving.PastOf(1));
            g.SkipNight();
            Assert.AreEqual(0, Line(g.Report, "Back room"));
            Assert.AreEqual("Sold", old.Status(1));
        }

        [Test] public void Nothing_is_sold_at_night()
        {
            Open();
            Leave(Manager());
            g.OpenNight();
            Assert.IsFalse(old.Sell(Past));
            old.Dismiss(Past);
            Assert.IsNotNull(OldVenues.ManagerOf(Past));
        }

        [Test] public void A_bought_building_is_worth_more()
        {
            Open();
            building.BuyBuilding();
            Leave(Manager());
            Assert.AreEqual(1800, old.SalePrice(Past));
            Assert.AreEqual(60, old.CostOf(Past, OldVenues.ManagerOf(Past)), "kira yok");
        }

        // ---------- kayıt ----------
        static SaveFile Copy(Game g) => JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));

        [Test] public void Old_saves_are_asked()
        {
            // #331 ile taşınmış kayıt: eski mekân duruyor, bu sistem kayıtta yok
            g = Make.Day(new Probe { onEnd = _ => Game.I.Add(Stat.Cash, 800, "Drinks") });
            g.SkipNight();
            g.NextDay();
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Venue(2), 0));
            var file = Copy(g);

            g = Game.Open(old = new OldVenues());
            g.Load(file);
            Assert.AreEqual(800, old.Of(1).gross);
            Assert.AreSame(Past, old.Asking);
            Assert.AreEqual("Closed", old.Status(1));

            g = Game.Open(old = new OldVenues());
            g.Load(file);
            Assert.AreEqual(1, old.Data.venues.Count, "ikinci açılışta kayıt çoğalmaz");
        }

        [Test] public void A_save_without_an_old_venue_stays_as_it_was()
        {
            g = Make.Day(new Probe());
            g.Venue.tier = 2;
            var file = Copy(g);
            g = Game.Open(old = new OldVenues());
            g.Load(file);
            Assert.IsNull(old.Asking);
            Assert.IsNull(old.Status(1), "satılmadı, hiç saklanmadı");
            g.SkipNight();
            Assert.AreEqual(Phase.Report, g.Phase);
        }

        [Test] public void Backing_out_changes_nothing()
        {
            Open(1000, new CityMap());
            Night();
            old.Candidates.ToList();
            g.OpenMap();
            string before = JsonUtility.ToJson(g.ToSave());
            old.Chosen = old.Candidates[0];
            Assert.IsFalse(g.Find<CityMap>().Buy(VenueDefs.Of(2)), "şartlar dolu değil");
            Assert.AreEqual(before, JsonUtility.ToJson(g.ToSave()));
            CollectionAssert.IsEmpty(g.Core.past);
        }

        [Test] public void Everything_survives_saving()
        {
            Open();
            Leave(Manager());
            Night();
            Move();
            Nights(2);
            string venues = JsonUtility.ToJson(old.Data), past = JsonUtility.ToJson(g.Core.past[0]);
            var file = Copy(g);

            var again = new OldVenues();
            g = Game.Open(new Probe(), again, new Staff(), new Building());
            g.Load(file);
            Assert.AreEqual(venues, JsonUtility.ToJson(again.Data));
            Assert.AreEqual(past, JsonUtility.ToJson(g.Core.past[0]));
            CollectionAssert.AreEqual(new[] { 2 }, again.Data.sold);
        }

        // ---------- ekranlar ----------
        static List<string> Texts(VisualElement e) => e.Query<Label>().ToList().Select(l => l.text).ToList();
        VisualElement Map(out CityMap map)
        {
            map = g.Find<CityMap>();
            var page = new VisualElement();
            g.OpenMap();
            Assert.IsTrue(map.DrawPage(Phase.Map, page));
            return page;
        }

        [Test] public void The_report_adds_up_with_an_old_venue()
        {
            Open(337);
            Leave(Manager());
            earn = 100;
            g.SkipNight();
            var r = g.Report;
            var s = new ReportSheet(r);
            Assert.AreEqual(Line(r, "Back room"), s.venues.Single().amount);
            Assert.AreEqual(r.End(Stat.Cash) - r.Start(Stat.Cash), s.total);
            Assert.AreEqual(s.total, s.income.Sum(x => x.amount) + s.costs.Sum(x => x.amount) + s.events.Sum(x => x.amount) + s.venues.Sum(x => x.amount) + s.loans.Sum(x => x.amount) + s.shopping);
            Assert.AreEqual(s.total, s.Night);
            CollectionAssert.DoesNotContain(s.events.Select(x => x.name), "Back room");
        }

        [Test] public void Selling_by_day_is_shopping_in_the_report()
        {
            Open();
            Leave(Manager());
            old.Sell(Past);
            g.SkipNight();
            var s = new ReportSheet(g.Report);
            Assert.AreEqual(900, s.shopping);
            CollectionAssert.IsEmpty(s.venues);
        }

        [Test] public void The_map_writes_what_happens_there()
        {
            Open(1000, new CityMap());
            Leave(Manager());
            var page = Map(out var map);
            CollectionAssert.Contains(Texts(page), "Runs without you");
            map.Select(CityDrawing.Place.BackRoom);
            CollectionAssert.IsSubsetOf(new[] { "Runs without you", "Ada runs it, skill 3.", "Let the manager go", "Sell for $900" }, Texts(map.Card));

            old.Dismiss(Past);
            map.Select(CityDrawing.Place.BackRoom);
            var texts = Texts(map.Card);
            CollectionAssert.IsSubsetOf(new[] { "Closed", "Hire a manager", "Sell for $900" }, texts);
            Assert.AreEqual(3, map.Card.Query(className: "old-hire").ToList().Count);

            old.Sell(Past);
            page = Map(out map);
            CollectionAssert.Contains(Texts(page), "Sold");
        }

        [Test] public void Selling_takes_two_clicks()
        {
            Open(1000, new CityMap());
            Leave(Manager());
            Map(out var map);
            map.Select(CityDrawing.Place.BackRoom);
            var button = map.Card.Q(className: "old-sell");
            int cash = g.Cash;
            OldVenuesView.Press(button, () => old.Sell(Past));
            Assert.AreEqual("Sure? Sell for $900", button.Q<Label>().text);
            Assert.AreEqual((cash, 1), (g.Cash, g.Core.past.Count));
            OldVenuesView.Press(button, () => old.Sell(Past));
            Assert.AreEqual(cash + 900, g.Cash);
            CollectionAssert.IsEmpty(g.Core.past);
        }

        [Test] public void The_moving_screen_asks_what_happens_to_the_room()
        {
            Open();
            var panel = new VisualElement();
            old.Chosen = Manager();
            old.MovePanel(VenueDefs.Of(2), panel);
            Assert.IsNull(old.Chosen, "eski seçim unutulur");
            CollectionAssert.IsSubsetOf(new[] { "What happens to the back room?", "Sell it", "+$900", "Pick a manager to keep it, or sell it." }, Texts(panel));
            Assert.AreEqual(4, panel.Query(className: "old-pick").ToList().Count);
            var mine = staff.ForceHire(Role.Manager);
            panel.Clear();
            old.MovePanel(VenueDefs.Of(2), panel);
            CollectionAssert.Contains(Texts(panel), $"If {mine.name} stays, you keep the back room and {mine.name} runs it.");
        }

        // ---------- taşınma ekranının kasası (#1140) ----------
        CityMap map;
        VisualElement MoveScreen(int cash)
        {
            map = new CityMap();
            Open(1000, map);
            foreach (var w in staff.All.ToArray()) staff.Fire(w); // yüzler sahnesiz çekilemez
            g.Set(Stat.Cash, cash, "test");
            g.OpenMap();
            var page = new VisualElement();
            MoveView.Open(page, map, VenueDefs.Of(2));
            return page;
        }
        static string Go(VisualElement page) => page.Q(className: "move-go").Q<Label>().text;
        static bool Shut(VisualElement page) => page.Q(className: "move-go").ClassListContains("off");

        [Test] public void Nothing_is_chosen_and_nothing_can_be_paid_until_the_player_picks()
        {
            var page = MoveScreen(8000);
            Assert.IsFalse(old.Picked);
            Assert.IsEmpty(page.Query(className: "old-pick").ToList().FindAll(p => p.ClassListContains("on")));
            Assert.IsTrue(Shut(page));
            Assert.AreEqual("Pick a manager or sell first", Go(page));
            old.Pick(Manager());
            Assert.IsFalse(Shut(page));
            Assert.AreEqual("Pay $6,000 and move in", Go(page));
        }

        [Test] public void The_sale_is_counted_and_matches_what_you_have_after_moving()
        {
            var page = MoveScreen(8000);
            CollectionAssert.Contains(Texts(page), "$8,000  →  $2,000");
            old.Pick(null);
            CollectionAssert.Contains(Texts(page), "$8,000  →  $2,900");
            old.Pick(Manager());
            CollectionAssert.Contains(Texts(page), "$8,000  →  $2,000");
            old.Pick(null);
            Assert.IsTrue(g.MoveIn(Venue(2), 6000));
            Assert.AreEqual(2900, g.Cash);
            Assert.IsFalse(old.Picked, "seçim sonraki taşınmaya kalmaz");
        }

        [Test] public void The_bribe_warning_counts_the_sale_too()
        {
            var page = MoveScreen(7000);
            string Note() => page.Q<Label>(className: "move-note").text;
            StringAssert.Contains("you will have $1,000.", Note());
            old.Pick(null);
            Assert.AreEqual(1900 < PoliceNumbers.Bribe(2, MoveNumbers.HeatAfter(g.Get(Stat.Heat))), Note().Contains("you will have $1,900."));
            Assert.IsFalse(Note().Contains("$1,000."));
        }

        /// Satış parası taşınınca gelir: bedele yetmeyen kasayı o kurtarmaz.
        [Test] public void The_sale_does_not_help_to_pay_the_price()
        {
            var page = MoveScreen(5500);
            old.Pick(null);
            Assert.IsTrue(Shut(page));
            StringAssert.StartsWith("You are $500 short.", page.Q<Label>(className: "move-note").text);
        }

        [Test] public void Your_own_manager_who_stays_needs_no_choice()
        {
            Open();
            var mine = staff.ForceHire(Role.Manager);
            Assert.AreSame(mine, old.Stayer(new List<Worker>()));
            Assert.IsNull(old.Stayer(new List<Worker> { mine }));
            old.Pick(null);
            Assert.AreEqual(0, old.SaleOnMove(new List<Worker>()), "o kalınca satılmaz");
            Assert.AreEqual(900, old.SaleOnMove(new List<Worker> { mine }));
        }

        /// Önce "Sell it" seçilip sonra kendi müdür bırakılırsa ekran satılıyor gibi görünmez.
        [Test] public void The_choice_goes_away_while_your_own_manager_stays()
        {
            Open();
            var mine = staff.ForceHire(Role.Manager);
            var panel = new VisualElement();
            old.MovePanel(VenueDefs.Of(2), panel);
            old.Pick(null);
            panel.Query(className: "old-pick").Last().AddToClassList("on");
            OldVenuesView.Stays(panel, mine);
            Assert.IsFalse(old.Picked);
            Assert.IsEmpty(panel.Query(className: "old-pick").ToList().FindAll(p => p.ClassListContains("on")));
            Assert.IsFalse(panel.Q(className: "old-picks").enabledSelf);
            CollectionAssert.Contains(Texts(panel), $"{mine.name} stays and runs it. Nothing to pick.");
            OldVenuesView.Stays(panel, null);
            Assert.IsTrue(panel.Q(className: "old-picks").enabledSelf);
            CollectionAssert.Contains(Texts(panel), "Pick a manager to keep it, or sell it.");
        }

        [Test] public void The_manager_cards_show_loyalty()
        {
            Open();
            var panel = new VisualElement();
            old.MovePanel(VenueDefs.Of(2), panel);
            foreach (var w in old.Candidates) CollectionAssert.Contains(Texts(panel), $"Skill {w.skill}, loyalty {w.loyalty}");
        }

        [Test] public void The_real_game_finds_it() => Assert.IsTrue(Game.FindSystems().Exists(s => s is OldVenues));
    }
}
