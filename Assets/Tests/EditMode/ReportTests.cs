using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Gece raporunun hesabı, Kara Necmi'nin sözü ve çözülen olaylar.
    public class ReportTests
    {
        Game g;
        [TearDown] public void Down() { Sim.Hold = false; Game.Close(); }

        static NightReport Page(int night, params (string why, float amount, bool day)[] lines)
        {
            var r = new NightReport { night = night }; r.start[0] = 1000; foreach (var (why, amount, day) in lines) r.lines.Add(new ReportLine { stat = Stat.Cash, why = why, amount = amount, day = day, times = 1 });
            r.end[0] = 1000 + lines.Sum(l => l.amount); for (int i = 1; i < 5; i++) r.start[i] = r.end[i] = 50; return r;
        }
        static int Sum(ReportSheet s) => s.income.Sum(x => x.amount) + s.costs.Sum(x => x.amount) + s.events.Sum(x => x.amount) + s.loans.Sum(x => x.amount) + s.venues.Sum(x => x.amount) + s.shopping;
        static int Of(List<ReportRow> rows, string name) => rows.Where(r => r.name == name).Sum(r => r.amount);

        // ---------- toplam ----------
        /// Bütün oyunla rastgele geceler: rapordaki satırların toplamı kasadaki değişimin kendisi.
        [Test] public void The_rows_add_up_to_the_change_in_the_till()
        {
            int nights = 0, unpaid = 0;
            for (int seed = 0; seed < 6; seed++)
            {
                var dice = new System.Random(seed); g = Game.Open(Game.FindSystems()); g.NewGame(); g.Core.seed = seed; g.MoveIn(VenueDefs.Of(1).Make(), 1500); var staff = g.Find<Staff>(); var events = g.Find<Events>();
                for (int night = 0; night < 8; night++)
                {
                    Answer(); if (night > 0) { if (night == 1) g.Add(Stat.Cash, 4000, "test"); foreach (var t in new[] { "hilo", "bar", "aircon", "jukebox" }) if (dice.Next(3) == 0) Put(t); if (dice.Next(3) == 0) staff.ForceHire(Role.Guard); if (night == 5) g.Set(Stat.Cash, 30, "test"); } else Put("hilo");
                    foreach (var d in g.Venue.hall.items) if (Staff.NeedsDealer(d) && staff.DealerOf(d.id) == null) staff.Assign(staff.All.FirstOrDefault(w => w.Role == Role.Dealer && w.table == 0) ?? staff.ForceHire(Role.Dealer), d.id);
                    if (!g.OpenNight()) g.SkipNight(); for (int i = 0; i < 1200 && g.Phase == Phase.Night; i++) { Answer(); g.Tick(.1f); } Assert.AreEqual(Phase.Report, g.Phase);
                    var r = g.Report; var s = new ReportSheet(r); nights++; if (r.notes.Count > 0) unpaid++;
                    Assert.AreEqual(r.End(Stat.Cash) - r.Start(Stat.Cash), Sum(s), $"tohum {seed}, gece {r.night}"); Assert.AreEqual(Sum(s), s.total); Assert.AreEqual(g.Cash, r.End(Stat.Cash)); g.NextDay();
                }
            }
            Assert.AreEqual(48, nights); Assert.Greater(unpaid, 0);

            void Answer() { var events = g.Find<Events>(); while (events.Card != null) { var c = events.Card; if (c.result == null && !c.stuck) events.Pick(c.choices.First(x => x.why == null).key); events.Continue(); } }
            void Put(string t) { var d = Catalog.Get(t).NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); g.Find<Shop>().Settle(); }
        }

        /// Borç alıp ödeyen ve taksit kaçıran geceler de tutar.
        [Test] public void The_rows_add_up_with_debts()
        {
            var debt = new Debt(); g = Make.Day(debt, new Costs(), new Shop(), new ItemShop(), new ReportScreen());
            Assert.IsTrue(debt.Borrow(Lender.Bank, 700)); Assert.IsTrue(debt.Borrow(Lender.Shark, 1000));
            for (int night = 0; night < 8; night++)
            {
                if (night == 3) g.Set(Stat.Cash, 0, "test");
                g.SkipNight(); var r = g.Report; var s = new ReportSheet(r);
                Assert.AreEqual(r.End(Stat.Cash) - r.Start(Stat.Cash), Sum(s), $"gece {r.night}"); Assert.AreEqual(Sum(s), s.total); g.NextDay();
            }
        }

        [Test] public void Borrowed_money_is_not_shopping_and_not_earnings()
        {
            var s = new ReportSheet(Page(3, ("Bank loan", 750, true), ("Bar", -1200, true), ("Bank loan", -100, false), ("Loan interest", -10, false), ("Hi-Lo", 500, false)));
            Assert.AreEqual(650, Of(s.loans, "Bank loan")); Assert.AreEqual(-10, Of(s.loans, "Loan interest")); Assert.AreEqual(-1200, s.shopping); Assert.AreEqual(490, s.Night); Assert.AreEqual(-60, s.total);
        }

        [Test] public void Necmi_does_not_talk_about_wages_when_a_payment_is_missed()
        {
            var late = Page(3, ("Hi-Lo", 500, false)); late.notes.Add($"{Debt.MissedNote}: Rıza, 1 of 3.");
            string line = Says(late); StringAssert.DoesNotContain("wages", line); Assert.That(line, Does.Contain("payment").Or.Contain("debt"));
            var both = Page(3, ("Hi-Lo", 500, false)); both.notes.Add($"{Debt.MissedNote}: Rıza, 1 of 3."); both.notes.Add(Costs.NotPaid + ".");
            Assert.AreNotEqual(line, Says(both));
        }

        // ---------- satırların yeri ----------
        [Test] public void The_five_costs_are_always_there() { var s = new ReportSheet(Page(1)); CollectionAssert.AreEqual(new[] { "Rent", "Wages", "Electricity", "Upkeep", "Deals" }, s.costs.Select(r => r.name)); Assert.AreEqual(0, s.total); Assert.IsEmpty(s.income); Assert.IsEmpty(s.events); }
        [Test] public void Every_line_goes_to_its_own_place()
        {
            var s = new ReportSheet(Page(4, ("Hi-Lo", 120, false), ("Drinks", 45, false), ("Rent", -20, false), ("Wages", -65, false), ("Electricity", -25, false), ("Maintenance", -10, false), ("Repairs", -140, true), ("Equipment breakdown", -30, false),
                ("Haydar drops by", -200, true), ("Protection money", -90, false), ("Noise complaint", -60, false), ("A lesson from Necmi", -100, true), ("Missing cash", -35, false), ("Hi-Lo table", -400, true), ("Bar", -1200, true)));
            Assert.AreEqual(120, Of(s.income, "Hi-Lo")); Assert.AreEqual(45, Of(s.income, "Drinks")); Assert.AreEqual(-20, Of(s.costs, "Rent")); Assert.AreEqual(-65, Of(s.costs, "Wages")); Assert.AreEqual(-25, Of(s.costs, "Electricity"));
            Assert.AreEqual(-180, Of(s.costs, "Upkeep")); Assert.AreEqual(-290, Of(s.costs, "Deals")); Assert.AreEqual(-60, Of(s.events, "Noise complaint")); Assert.AreEqual(-100, Of(s.events, "A lesson from Necmi")); Assert.AreEqual(-35, Of(s.events, "Missing cash")); Assert.AreEqual(-1600, s.shopping);
            Assert.AreEqual(5, s.costs.Count); Assert.AreEqual(3, s.events.Count);
        }
        [Test] public void Gifts_by_day_are_not_shopping_and_buying_the_building_is()
        {
            var s = new ReportSheet(Page(2, ("Hasan Amca", 300, true), ("Opening advance", 120, true), ("The building", -9000, false), ("Bar", -1200, true)));
            Assert.AreEqual(300, Of(s.events, "Hasan Amca")); Assert.AreEqual(120, Of(s.events, "Opening advance")); Assert.AreEqual(-10200, s.shopping); Assert.AreEqual(420, s.Night);
        }
        [Test] public void Lines_that_cancel_out_are_left_out() { var s = new ReportSheet(Page(1, ("Raid!", 0, false), ("Missing cash", 0, false), ("Drinks", 0, false))); Assert.IsEmpty(s.events); Assert.IsEmpty(s.income); }
        [Test] public void The_same_event_by_day_and_by_night_is_one_row() { var s = new ReportSheet(Page(1, ("Noise complaint", -60, true), ("Noise complaint", -40, false))); Assert.AreEqual(-100, s.events.Single().amount); }

        // ---------- Kara Necmi ----------
        static string Says(NightReport r, int tier = 1) => Necmi.About(r, tier);
        [Test] public void Necmi_talks_about_what_mattered_most()
        {
            var unpaid = Page(3, ("Hi-Lo", 500, false)); unpaid.notes.Add("Wages were not paid."); string a = Says(unpaid);
            var broke = Page(3, ("Rent", -1500, false)); string b = Says(broke);
            string rent = Says(Page(3, ("Hi-Lo", 50, false), ("Rent", -90, false))), wages = Says(Page(3, ("Hi-Lo", 50, false), ("Wages", -90, false))), cards = Says(Page(3, ("Hi-Lo", -300, false), ("Rent", -20, false)));
            string empty = Says(Page(3, ("Rent", -20, false))), good = Says(Page(3, ("Hi-Lo", 900, false), ("Rent", -20, false))), calm = Says(Page(3, ("Hi-Lo", 60, false), ("Rent", -20, false))), first = Says(Page(1, ("Hi-Lo", 60, false), ("Rent", -20, false)));
            CollectionAssert.AllItemsAreUnique(new[] { a, b, rent, wages, cards, empty, good, calm, first });
        }
        [Test] public void He_warns_about_heat_and_angry_guests()
        {
            string calm = Says(Page(3, ("Hi-Lo", 60, false))); var hot = Page(3, ("Hi-Lo", 60, false)); hot.end[(int)Stat.Heat] = 80; var sour = Page(3, ("Hi-Lo", 60, false)); sour.end[(int)Stat.Satisfaction] = 20;
            Assert.AreNotEqual(calm, Says(hot)); Assert.AreNotEqual(calm, Says(sour)); Assert.AreNotEqual(Says(hot), Says(sour));
        }
        [Test] public void The_same_night_is_told_the_same_way_and_the_next_one_differently() { var a = Page(4, ("Hi-Lo", 60, false)); Assert.AreEqual(Says(a), Says(a)); Assert.AreNotEqual(Says(a), Says(Page(5, ("Hi-Lo", 60, false)))); }
        [Test] public void A_good_night_means_more_money_in_a_bigger_place() { var r = Page(3, ("Hi-Lo", 500, false)); Assert.AreNotEqual(Says(r), Says(r, 3)); }
        [Test] public void Every_sentence_is_short_and_plain_English() { foreach (var line in Necmi.All) { Assert.LessOrEqual(line.Length, 90, line); Assert.IsFalse(line.Any(c => "çğıöşüÇĞİÖŞÜ—".Contains(c)), line); StringAssert.EndsWith(".", line); } CollectionAssert.AllItemsAreUnique(Necmi.All); }

        // ---------- aynı konu en çok iki gece üst üste (#445) ----------
        static NightReport Hot(int night, float heat = 80, int profit = 5000) { var r = Page(night, ("Hi-Lo", profit, false)); r.end[(int)Stat.Heat] = heat; return r; }
        ReportScreen Screen() { var s = new ReportScreen(); g = Make.Day(s); return s; }

        [Test] public void Hot_nights_are_not_only_about_the_police()
        {
            var s = Screen(); var topics = new List<string>(); var said = new List<string>();
            for (int n = 10; n < 22; n++) { said.Add(s.Words(Hot(n))); topics.Add(s.Data.topic); }
            CollectionAssert.AreEqual(new[] { "hot", "hot", "good", "hot", "hot" }, topics.Take(5)); Assert.IsTrue(said.Zip(said.Skip(1), (a, b) => a != b).All(x => x));
            for (int i = 2; i < topics.Count; i++) Assert.IsFalse(topics[i] == topics[i - 1] && topics[i] == topics[i - 2], string.Join(" ", topics));
            Assert.AreEqual(8, said.Take(8).Distinct().Count(), "altı ısı, iki kazanç cümlesi: bitmeden başa dönmez");
        }
        /// Bütün hâller: hiçbir konu üç gece sürmez, her gece söyleyecek ikinci bir konu vardır.
        [Test] public void No_topic_lasts_three_nights()
        {
            var nights = new System.Func<int, NightReport>[]
            {
                n => Page(n, ("Hi-Lo", 60, false)), n => Page(n, ("Hi-Lo", 900, false)), n => Page(n), n => Page(n, ("Hi-Lo", -300, false)), n => Page(n, ("Hi-Lo", 50, false), ("Rent", -90, false)), n => Page(n, ("Rent", -1500, false)),
                n => { var r = Hot(n); r.end[(int)Stat.Satisfaction] = 20; return r; }, n => { var r = Hot(n, 10, 60); r.end[(int)Stat.Satisfaction] = 90; return r; }, n => { var r = Hot(n); r.notes.Add(Costs.NotPaid + "."); return r; }
            };
            foreach (var make in nights)
            {
                var s = Screen(); string a = "", b = "";
                for (int n = 2; n < 12; n++) { var r = make(n); s.Words(r); Assert.IsFalse(a == b && b == s.Data.topic, s.Data.topic); CollectionAssert.Contains(Necmi.Topics(r, 1), s.Data.topic); (a, b) = (b, s.Data.topic); }
            }
        }
        [Test] public void What_he_said_does_not_change_when_read_again_or_loaded()
        {
            var s = Screen(); for (int n = 10; n < 12; n++) s.Words(Hot(n)); var r = Hot(12); string line = s.Words(r); Assert.AreEqual("good", s.Data.topic); Assert.AreEqual(line, s.Words(r));
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); var again = new ReportScreen(); g = Game.Open(again); g.Load(f); Assert.AreEqual(line, again.Words(r)); again.Words(Hot(13)); Assert.AreEqual("hot", again.Data.topic);
        }
        [Test] public void A_skipped_night_counts_too()
        {
            var s = Screen(); for (int n = 1; n <= 6; n++) { g.SkipNight(); Assert.AreEqual(n, s.Data.night); g.NextDay(); }
        }
        [Test] public void Every_game_can_start_with_another_line()
        {
            var first = new HashSet<string>(); for (int seed = 0; seed < 6; seed++) { var s = Screen(); g.Core.seed = seed; first.Add(s.Words(Hot(10))); } Assert.AreEqual(6, first.Count);
            var last = Screen(); g.Core.seed = int.MaxValue; Assert.IsNotEmpty(last.Words(Hot(10)));
        }
        [Test] public void Heat_has_six_lines_and_one_names_the_button()
        {
            var hot = Enumerable.Range(0, 20).Select(n => Necmi.Line("hot", n)).Distinct().ToArray(); Assert.AreEqual(6, hot.Length); Assert.AreEqual(1, hot.Count(l => l.Contains("Close early")));
        }

        // ---------- çözülen olaylar ----------
        class Spill : InstantEvent { public override string Id => "1.5"; public override Ico Icon => Ico.Drop; public override float Seconds => 5; public bool over; public override bool Over(Live e) => over; }
        class Noise : CardEvent { public override string Id => "2.6"; public override Outcome Choose(string key) => Outcome.Done; }
        Events Open(params GameEvent[] list) { var events = new Events(list); g = Make.Day(events, new ReportScreen()); return events; }
        string[] Solved() { if (g.Phase != Phase.Report) g.SkipNight(); return g.Report.solved.ToArray(); }

        [Test] public void What_you_took_care_of_is_listed() { var e = Open(new Spill(), new Noise()); g.OpenNight(); e.Attend(e.Start("1.5")); e.Try("2.6"); e.Pick("gift"); e.Continue(); CollectionAssert.AreEqual(new[] { "Litter on the floor", "Noise complaint" }, Solved()); }
        [Test] public void What_you_missed_is_not() { var e = Open(new Spill()); g.OpenNight(); e.Start("1.5"); for (int i = 0; i < 60; i++) g.Tick(.1f); Assert.IsEmpty(e.Lives); Assert.IsEmpty(Solved()); }
        [Test] public void What_went_away_by_itself_is_not() { var s = new Spill(); var e = Open(s); g.OpenNight(); e.Start("1.5"); g.Tick(.1f); s.over = true; g.Tick(.1f); Assert.IsEmpty(e.Lives); Assert.IsEmpty(Solved()); }
        [Test] public void What_was_still_going_on_at_closing_is_not() { var e = Open(new Spill()); g.OpenNight(); while (g.Clock < 73) g.Tick(.5f); e.Start("1.5"); while (g.Phase == Phase.Night) g.Tick(.5f); Assert.IsEmpty(Solved()); }
        [Test] public void The_same_thing_twice_is_one_line() { var e = Open(new Spill()); g.OpenNight(); for (int i = 0; i < 3; i++) e.Attend(e.Start("1.5")); Assert.AreEqual(1, Solved().Length); }
        [Test] public void A_card_answered_by_day_counts_for_that_night() { var e = Open(new Noise()); e.Try("2.6"); e.Pick("gift"); e.Continue(); CollectionAssert.AreEqual(new[] { "Noise complaint" }, Solved()); }
        [Test] public void It_still_works_after_loading_a_save() { Open(new Noise()); var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); var e = new Events(new Noise()); g = Game.Open(e, new ReportScreen()); g.Load(f); e.Try("2.6"); e.Pick("gift"); e.Continue(); Assert.AreEqual(1, Solved().Length); }
        [Test] public void The_list_and_the_notes_are_saved_with_the_report()
        {
            var e = Open(new Noise()); e.Try("2.6"); e.Pick("gift"); e.Continue(); g.Core.today.notes.Add("test"); g.SkipNight(); var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); g = Game.Open(new ReportScreen()); g.Load(f);
            Assert.AreEqual(Phase.Report, g.Phase); Assert.AreEqual("Noise complaint", g.Report.solved.Single()); Assert.AreEqual("test", g.Report.notes.Single());
        }
        [Test] public void A_report_from_an_older_save_opens() { var r = JsonUtility.FromJson<NightReport>("{\"night\":3,\"start\":[10,0,0,0,0],\"end\":[10,0,0,0,0],\"lines\":[]}"); Assert.IsEmpty(r.solved); Assert.IsEmpty(r.notes); Assert.AreEqual(0, new ReportSheet(r).total); Assert.IsNotEmpty(Necmi.About(r, 1)); }

        // ---------- dünkü rapor ve son 7 gece (#437) ----------
        static SaveFile Copy(Game g) => JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));

        [Test] public void The_last_seven_profits_are_kept_and_the_last_one_is_the_reports()
        {
            Open(); var all = new List<int>();
            for (int n = 1; n <= 10; n++)
            {
                g.Add(Stat.Cash, -10, "Hi-Lo"); // gündüz: kâra girmez
                Assert.IsTrue(g.OpenNight(), g.WhyClosed()); g.Add(Stat.Cash, n % 3 == 0 ? -50 : 100 * n, "Hi-Lo"); g.SkipNight(); if (g.Phase != Phase.Report) while (g.Phase != Phase.Report) g.Tick(1);
                all.Add(g.Report.Profit); Assert.AreEqual(g.Report.Profit, g.Core.week[^1]);
                CollectionAssert.AreEqual(all.Skip(all.Count - Game.WeekNights), g.Core.week); g.NextDay();
            }
            Assert.AreEqual(7, g.Core.week.Count); CollectionAssert.Contains(all, -50);
        }

        [Test] public void By_day_the_report_is_still_there_also_after_loading()
        {
            Open(); Assert.IsNull(g.Report, "ilk geceden önce yok"); g.SkipNight(); g.NextDay(); g.SkipNight(); g.NextDay();
            Assert.AreEqual((Phase.Day, 3, 2), (g.Phase, g.Night, g.Report.night)); var week = g.Core.week.ToArray(); var f = Copy(g);
            g = Game.Open(new ReportScreen()); g.Load(f); Assert.AreEqual((Phase.Day, 3, 2), (g.Phase, g.Night, g.Report.night)); CollectionAssert.AreEqual(week, g.Core.week);
        }

        [Test] public void An_older_save_starts_the_line_with_its_last_night()
        {
            Open(); g.OpenNight(); g.Add(Stat.Cash, 120, "Hi-Lo"); g.SkipNight(); g.NextDay(); var f = Copy(g); f.core.week.Clear();
            g = Game.Open(new ReportScreen()); g.Load(f); CollectionAssert.AreEqual(new[] { 120 }, g.Core.week);
            Open(); f = Copy(g); g = Game.Open(new ReportScreen()); g.Load(f); Assert.IsEmpty(g.Core.week, "hiç gece oynanmadı");
        }

        [Test] public void After_moving_last_night_still_belongs_to_the_old_place()
        {
            string Place() => g.Find<ReportScreen>().PlaceOf(g.Report).name;
            Open(); g.Venue.name = "Old"; g.SkipNight(); g.NextDay(); Assert.AreEqual("Old", Place());
            g.OpenMap(); var next = Make.Room(2); next.name = "New"; Assert.IsTrue(g.MoveIn(next, 0)); Assert.AreEqual("Old", Place());
            g.SkipNight(); Assert.AreEqual("New", Place()); g.NextDay(); Assert.AreEqual("New", Place());
        }

        // ---------- kapanış sayımı (#909) ----------
        static string Cheat => EventTexts.Get("4.1").title;

        [Test] public void The_closing_count_splits_tables_and_cash()
        {
            Assert.IsNull(Page(3).CountLine);
            Assert.IsNull(Page(3, ("Hi-Lo", -200, false), ("Haydar drops by", -100, false), ("Items", -300, true)).CountLine, "kaybedilen oyun ve gider sayım eksiği değildir");
            Assert.AreEqual("Table count is $12 short.", Page(3, ("Missing cash: Deniz (Blackjack)", -12, false)).CountLine);
            Assert.AreEqual("Table count is $50 short.", Page(3, ("Missing cash", -30, false), (Cheat, -20, false)).CountLine);
            Assert.AreEqual("Cash count is $300 short.", Page(3, ("Robbery", -300, false)).CountLine);
            Assert.AreEqual("Table count is $12 short, cash count is $300 short.", Page(3, ("Missing cash", -12, false), ("Robbery", -300, false)).CountLine);
            Assert.IsNull(Page(3, ("Missing cash", -30, false), ("Recovered cash", 30, false)).CountLine, "geri gelen para eksik değildir");
            Assert.IsNull(Page(3, (Cheat, 0, false)).CountLine);
        }

        [Test] public void The_count_changes_no_money()
        {
            var r = Page(3, ("Hi-Lo", 400, false), ("Missing cash", -12, false), ("Robbery", -300, false)); int profit = r.Profit, total = new ReportSheet(r).total, lines = r.lines.Count;
            _ = r.CountLine; g = Make.Day(new ReportScreen()); g.Find<ReportScreen>().CountHint(r);
            Assert.AreEqual((profit, total, lines), (r.Profit, new ReportSheet(r).total, r.lines.Count)); Assert.AreEqual(88, r.Profit);
        }

        [Test] public void The_hint_accuses_nobody_and_stays_the_same()
        {
            var staff = new Staff(); g = Make.Day(staff, new ReportScreen()); var screen = g.Find<ReportScreen>(); staff.Fire(staff.All[0]);
            string Hint(params (string, float, bool)[] lines) => screen.CountHint(Page(1, lines));
            Assert.AreEqual("", Hint());
            Assert.AreEqual(ReportScreen.LostChips, Hint(("Missing cash", -20, false)));
            Assert.AreEqual(ReportScreen.NoSafe, Hint(("Robbery", -300, false), ("Missing cash", -12, false)));
            g.Venue.hall.items.Add(new ItemData { id = 71, type = "safe" }); Assert.AreEqual(ReportScreen.MoreSecurity, Hint(("Robbery", -300, false)));
            g.Venue.hall.items.Add(new ItemData { id = 72, type = "jukebox", broken = true }); Assert.AreEqual(ReportScreen.BrokenItem, Hint(("Missing cash", -20, false)));

            var w = staff.ForceHire(Role.Dealer); w.loyalty = 1;
            Assert.AreEqual(ReportScreen.CheatNoCamera, Hint((Cheat, -20, false)), "hilecinin aldığı krupiyeye yazılmaz");
            var r = Page(1, ("Missing cash: " + w.name + " (Hi-Lo)", -12, false)); Assert.AreEqual(ReportScreen.UnhappyDealer, screen.CountHint(r));
            StringAssert.DoesNotContain(w.name, r.CountLine + screen.CountHint(r));

            staff.Fire(w); var loaded = JsonUtility.FromJson<NightReport>(JsonUtility.ToJson(r));
            Assert.AreEqual(ReportScreen.UnhappyDealer, screen.CountHint(loaded), "kayıttan sonra ipucu değişti");
            foreach (var line in new[] { ReportScreen.UnhappyDealer, ReportScreen.BrokenItem, ReportScreen.LostChips, ReportScreen.NoSafe, ReportScreen.MoreSecurity, ReportScreen.CheatNoCamera, ReportScreen.CheatCamera, ReportScreen.CheatUnseen, ReportScreen.CheatFlagged }) Assert.LessOrEqual(line.Length, 90, line);
        }

        /// Hilecinin aldığı para için rapor çareyi söyler (#1141).
        [Test] public void A_cheats_loss_points_to_a_camera_or_a_doorman()
        {
            var staff = new Staff(); g = Make.Day(staff, new Wear(), new ReportScreen()); var screen = g.Find<ReportScreen>(); var v = Make.Room(2); v.hall.room.w = 20; v.hall.room.d = 12; g.MoveIn(v, 0); var items = g.Venue.hall.items; items.Clear();
            string Hint(params (string, float, bool)[] lines) => screen.CountHint(Page(1, lines));
            items.Add(new ItemData { id = 81, type = "blackjack", z = 2 });
            Assert.AreEqual(ReportScreen.CheatNoCamera, Hint((Cheat, -20, false), ("Missing cash", -12, false)));
            Assert.AreEqual(ReportScreen.LostChips, Hint((Cheat, -12, false), ("Missing cash", -20, false)), "eksiğin çoğu hilecinin değil");
            staff.ForceHire(Role.Doorman); Assert.AreEqual(ReportScreen.CheatCamera, Hint((Cheat, -20, false)), "kapı görevlisi zaten var");
            var camera = new ItemData { id = 82, type = "camera", host = -1 }; items.Add(camera); Assert.AreEqual(ReportScreen.CheatFlagged, Hint((Cheat, -20, false)));
            camera.broken = true; Assert.AreEqual(ReportScreen.CheatUnseen, Hint((Cheat, -20, false)), "bozuk kamera görmez"); camera.broken = false;
            items.Add(new ItemData { id = 83, type = "hilo", x = 8, z = -4 }); Assert.AreEqual(ReportScreen.CheatUnseen, Hint((Cheat, -20, false)));
        }

        /// Keyif satırının nedeni değişimin tersini söylemez (#1141).
        [Test] public void The_mood_reason_goes_the_same_way_as_the_change()
        {
            Assert.AreEqual("Happy guests", NightShift.MoodWhy(4, 70, 0, false, 0));
            Assert.AreEqual(NightShift.PlainNight, NightShift.MoodWhy(-5.6f, 70, 0, false, 0), "iyi gecede keyif düştü");
            Assert.AreEqual(NightShift.PlainNight, NightShift.MoodWhy(2.5f, 40, -9, true, 20), "kötü gecede keyif arttı");
            Assert.AreEqual("Unpaid wins", NightShift.MoodWhy(-2.5f, 40, 0, false, 20)); Assert.AreEqual("High house edge", NightShift.MoodWhy(-1, 40, -5, true, 20));
            Assert.AreEqual("No free seats", NightShift.MoodWhy(-1, 55, 0, true, 0)); Assert.AreEqual("Dull night", NightShift.MoodWhy(-1, 55, 0, false, 0));
        }

        // ---------- hırsızın notları (#912) ----------
        [Test] public void Thief_notes_are_shown_in_the_report_with_one_hint_and_close_when_fixed()
        {
            var oldWorld = World.I; var world = new GameObject("World").AddComponent<World>(); World.I = world; world.data = new LayoutData();
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            try
            {
                g = Game.Open(new Costs(), new Shop(), new ItemShop(), new Wear(), new Renovation(), new Rooms(), new ReportScreen(), new SecurityNotes(), new Staff(), new Police());
                g.NewGame(); g.MoveIn(VenueDefs.Of(1).Make(), 1500);
                var notes = g.Find<SecurityNotes>();
                notes.Repelled();
                Assert.That(notes.Data.notes.Count, Is.InRange(1, SecurityNotes.Most));
                g.SkipNight();
                var r = g.Report;
                Assert.AreEqual(notes.Data.notes.Count, r.notes.Count(SecurityNotes.IsNote));
                Assert.AreEqual(ReportScreen.ThiefHint, r.thiefHint);
                Assert.AreEqual(ReportScreen.ThiefHint, g.Find<ReportScreen>().ThiefHintFor(r));
                Assert.LessOrEqual(ReportScreen.ThiefHint.Length, 90);
                Assert.IsFalse(LangCheck.IsTurkish(ReportScreen.ThiefHint));

                var page = new VisualElement();
                Assert.IsTrue(g.Find<ReportScreen>().DrawPage(Phase.Report, page));
                var labels = page.Query<Label>().ToList().Select(l => l.text).ToList();
                foreach (var line in notes.Lines()) CollectionAssert.Contains(labels, line);
                Assert.AreEqual(1, labels.Count(t => t == ReportScreen.ThiefHint), "notun altında tek cümle ipucu");

                // Önlemler alınınca notlar kapanır, raporda da kalmaz.
                g.Find<Staff>().ForceHire(Role.Guard);
                var cam = Catalog.Get("camera").NewData(); cam.id = g.Venue.hall.nextId++;
                if (Zones.Best(g.Venue.hall, cam, _ => true) is { } best) (cam.host, cam.u) = (best.host, best.u);
                g.Venue.hall.items.Add(cam);
                g.Find<Police>().TestVault = true;
                notes.Prune();
                Assert.IsEmpty(notes.Data.notes);
                Assert.IsEmpty(r.notes.Where(SecurityNotes.IsNote));
                Assert.AreEqual("", r.thiefHint);
                page = new VisualElement(); g.Find<ReportScreen>().DrawPage(Phase.Report, page);
                labels = page.Query<Label>().ToList().Select(l => l.text).ToList();
                Assert.IsFalse(labels.Any(t => t.StartsWith(SecurityNotes.Prefix)));
                Assert.IsFalse(labels.Contains(ReportScreen.ThiefHint));
            }
            finally { UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false; Game.Close(); World.I = oldWorld; Object.DestroyImmediate(world.gameObject); }
        }

        [Test] public void An_old_report_without_a_thief_hint_opens_clean()
        {
            var r = JsonUtility.FromJson<NightReport>("{\"night\":3,\"start\":[10,0,0,0,0],\"end\":[10,0,0,0,0],\"lines\":[]}");
            Assert.IsFalse(r.HasThiefNotes); Assert.IsEmpty(r.thiefHint);
            g = Make.Day(new ReportScreen());
            Assert.AreEqual("", g.Find<ReportScreen>().ThiefHintFor(r));
        }

        [Test] public void The_report_names_the_mood_gauge_and_keeps_details()
        {
            var oldWorld = World.I; var world = new GameObject("World").AddComponent<World>(); World.I = world; world.data = new LayoutData();
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; // başsız editörde portre RenderTexture'sı kurulamaz
            try
            {
                g = Game.Open(new Costs(), new Shop(), new ItemShop(), new Wear(), new Renovation(), new Rooms(), new ReportScreen());
                g.NewGame(); g.MoveIn(VenueDefs.Of(1).Make(), 1500);
                g.Add(Stat.Satisfaction, -8, "Brawl at the door");
                g.SkipNight();
                var page = new VisualElement();
                Assert.IsTrue(g.Find<ReportScreen>().DrawPage(Phase.Report, page));
                var labels = page.Query<Label>().ToList().Select(l => l.text).ToList();
                CollectionAssert.Contains(labels, "Mood");
                CollectionAssert.DoesNotContain(labels, "Satisfaction");
                CollectionAssert.Contains(labels, "Details");
                Assert.IsTrue(page.Query(className: "rp-more-btn").ToList().Any(b => b.Q<Label>()?.text == "Details"));
                Assert.IsNull(page.Q(className: "rp-count"), "temiz gecede sayım satırı var");

                g.NextDay(); g.Core.today.Write(Stat.Cash, -12, StaffTrouble.Missing, false); g.SkipNight(); page = new VisualElement(); g.Find<ReportScreen>().DrawPage(Phase.Report, page);
                CollectionAssert.AreEqual(new[] { "Table count is $12 short.", ReportScreen.LostChips }, page.Q(className: "rp-count").Query<Label>().ToList().Select(l => l.text));
                Assert.AreEqual(1, page.Query(className: "rp-count").ToList().Count);
            }
            finally { UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false; Game.Close(); World.I = oldWorld; Object.DestroyImmediate(world.gameObject); }
        }
    }
}
