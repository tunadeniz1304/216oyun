using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// "Open the doors" düğmesinin alt satırı (#501): gecenin gideri, boş kasa sorusu, baskın uyarısı ve yazıların kontrastı.
    public class DoorLineTests
    {
        const string NoCash = "You have no cash to pay winners";
        Game g; Staff staff; Costs costs;
        [TearDown] public void Down() => Game.Close();

        void Day(int tier = 1, params GameSystem[] more)
        {
            staff = new Staff(); costs = new Costs();
            g = Make.Map(more.Concat(new GameSystem[] { staff, costs, new Shop(), new ItemShop(), new TableWarnings() }).ToArray());
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, 90000, "test");
        }
        ItemData Put(string type) { var d = Catalog.Get(type).NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); g.Find<Shop>().Settle(); return d; }
        void Table() => staff.Assign(staff.All[0], Put("hilo").id);
        static int Paid(NightReport r, string why) => -Mathf.RoundToInt(r.lines.Where(l => l.stat == Stat.Cash && !l.day && l.why == why).Sum(l => l.amount));

        string Empty => $"{NoCash}. Costs {Lang.Money(costs.Tonight)}";
        string Line() => TycoonHud.DoorLine(g).text;

        // ---------- gider ----------
        /// Düğmede yazan dört sayı, o gecenin raporundakilerle aynı.
        void SameAsTheReport(string when)
        {
            string line = Line();
            g.SkipNight(); Assert.AreEqual(Phase.Report, g.Phase, when);
            int rent = Paid(g.Report, Costs.Rent), wages = Paid(g.Report, Costs.Wages), power = Paid(g.Report, Costs.Power);
            Assert.AreEqual($"Rent {Lang.Money(rent)} + wages {Lang.Money(wages)} + electricity {Lang.Money(power)} = {Lang.Money(rent + wages + power)}", line, when);
        }

        [Test] public void The_first_night_costs_what_the_button_said()
        {
            Day(); Table();
            Assert.AreEqual($"Rent $110 + wages {Lang.Money(StaffTuning.ApprenticeWage)} + electricity $0 = {Lang.Money(110 + StaffTuning.ApprenticeWage)}", Line());
            SameAsTheReport("ilk gece");
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void Rooms_discounts_and_people_are_in_the_line(int tier)
        {
            Day(tier, new Rooms(), new Probe { mods = m => { m.Times(Building.RentTimes, 1.2f, "test"); m.Times(Mod.Costs, .85f, "test"); } });
            Table(); Put("aircon"); Put("jukebox"); g.Venue.hall.rooms.Add(new RoomZone { room = "Bar" });
            staff.ForceHire(Role.Guard); staff.ForceHire(Role.Waiter); staff.Raise(staff.All[1], 15);
            SameAsTheReport($"{tier}. mekân");
        }

        /// Bütün oyunla, arka arkaya geceler: sadakat, olaylar ve yıpranma da işin içinde.
        [Test] public void Night_after_night_the_whole_game_agrees()
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(5); g.MoveIn(VenueDefs.Of(1).Make(), 1500); g.Set(Stat.Cash, 20000, "test"); staff = g.Find<Staff>(); costs = g.Find<Costs>(); Table(); Put("aircon"); staff.ForceHire(Role.Guard);
            for (int i = 0; i < 3; i++)
            {
                var events = g.Find<Events>(); events.Step(); while (events.Card != null) { var c = events.Card; if (c.result == null && !c.stuck) events.Pick(c.choices.Last(x => x.why == null).key); events.Continue(); events.Step(); }
                g.Set(Stat.Heat, 0, "test"); g.Set(Stat.Cash, 20000, "test");
                Assert.IsNull(g.WhyClosed()); int due = costs.WagesDue; string line = Line();
                g.SkipNight(); Assert.AreEqual(Phase.Report, g.Phase); Debug.Log($"GIDER {g.Night}: {line}");
                if (staff.Wages == due) StringAssert.StartsWith($"Rent {Lang.Money(Paid(g.Report, Costs.Rent))} + wages {Lang.Money(Paid(g.Report, Costs.Wages))} + electricity {Lang.Money(Paid(g.Report, Costs.Power))} = ", line);
                g.NextDay();
            }
        }

        // ---------- boş kasa ----------
        [Test] public void With_an_empty_till_the_first_click_asks_and_the_second_opens()
        {
            Day(); Table(); g.Set(Stat.Cash, 0, "test");
            Assert.AreEqual(Empty, Line()); Assert.IsNull(g.WhyClosed(), "uyarı kapıyı kilitledi");
            Assert.IsFalse(g.PressOpen()); Assert.AreEqual(Phase.Day, g.Phase); Assert.AreEqual(Empty + ". Click again", Line());
            Assert.IsTrue(g.PressOpen()); Assert.AreEqual(Phase.Night, g.Phase);
        }
        [Test] public void Money_makes_the_question_go_away()
        {
            Day(); Table(); g.Set(Stat.Cash, 0, "test"); Assert.IsFalse(g.PressOpen()); Assert.IsTrue(g.Asked);
            g.Set(Stat.Cash, 5000, "test"); Assert.IsFalse(g.Asked); StringAssert.StartsWith("Rent ", Line());
            g.Set(Stat.Cash, 0, "test"); Assert.IsFalse(g.PressOpen(), "eski soru geçerli kaldı");
        }
        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void The_question_starts_below_the_biggest_bet(int tier)
        {
            Day(tier); Table(); int bet = costs.BiggestBet; Debug.Log($"EN BUYUK BAHIS {tier}. mekân: {bet}"); Assert.Greater(bet, 0);
            g.Set(Stat.Cash, bet, "test"); Assert.IsNull(g.AskFirst()); g.Set(Stat.Cash, bet - 1, "test"); Assert.AreEqual($"Only {Lang.Money(bet - 1)} for winners, keep {Lang.Money(bet)}", g.AskFirst());
        }
        /// Kural gecenin kendisine uyuyor mu? Kimse en büyük bahisten fazlasını koymaz.
        [Test] public void No_guest_bets_more_than_the_biggest_bet()
        {
            int most = 0, limit = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                Day(1, new NightShift()); g.Core.seed = seed; Table(); limit = costs.BiggestBet; g.OpenNight();
                var sim = g.Find<NightShift>().Sim; sim.Seated += guest => most = Mathf.Max(most, guest.bet); g.SkipNight();
            }
            Assert.Greater(most, 0); Assert.LessOrEqual(most, limit);
        }
        [Test] public void A_closed_table_cannot_ask_for_money_but_zero_always_does()
        {
            Day(); Put("roulette"); g.Set(Stat.Cash, 5, "test"); Assert.AreEqual(0, costs.BiggestBet); Assert.IsNull(g.AskFirst(), "krupiyesiz masada kimse kazanmaz");
            g.Set(Stat.Cash, 0, "test"); Assert.AreEqual(NoCash, g.AskFirst());
        }
        [Test] public void Without_a_table_the_older_question_comes_first() { Day(); g.Set(Stat.Cash, 0, "test"); Assert.AreEqual("No game tables yet", Line()); }
        [Test] public void Below_zero_the_door_still_says_what_to_do() { Day(); Table(); Put("jukebox"); g.Set(Stat.Cash, -50, "test"); Assert.IsNotNull(g.WhyClosed()); Assert.AreEqual(g.WhyClosed(), Line()); }

        /// İlk gece, olağan parayla: hangi masa alınırsa alınsın soru çıkmaz.
        [TestCase("hilo")] [TestCase("barbut")]
        public void A_normal_first_night_is_not_asked(string table)
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(5); var venue = VenueDefs.Of(1); g.MoveIn(venue.Make(), venue.price); staff = g.Find<Staff>();
            staff.Assign(staff.All[0], Put(table).id); Debug.Log($"ILK GECE {table}: kasa {g.Cash}, en büyük bahis {g.Find<Costs>().BiggestBet}");
            Assert.IsNull(g.AskFirst()); Assert.IsTrue(g.PressOpen());
        }

        // ---------- baskın ----------
        [Test] public void High_heat_warns_and_keeps_the_total()
        {
            Day(); Table(); string total = Lang.Money(costs.RentDue + costs.WagesDue + costs.PowerDue);
            g.Core.night = PoliceNumbers.SafeNights + 1; g.Set(Stat.Heat, 69, "test"); StringAssert.StartsWith("Rent ", Line());
            g.Set(Stat.Heat, 70, "test"); Assert.AreEqual($"Raid risk 8% tonight. Costs {total}", Line());
            Assert.IsNull(g.AskFirst()); Assert.IsTrue(g.PressOpen(), "baskın uyarısı soru sormaz");
        }
        [Test] public void The_empty_till_comes_before_the_raid() { Day(); Table(); g.Set(Stat.Heat, 90, "test"); g.Set(Stat.Cash, 0, "test"); Assert.AreEqual(Empty, Line()); }

        // ---------- yardım ----------
        [Test] public void Help_lists_the_camera_and_delete_keys()
        {
            Assert.IsTrue(TycoonHud.HelpKeys.Any(k => k.Item1 == "W A S D")); Assert.IsTrue(TycoonHud.HelpKeys.Any(k => k.Item1 == "Delete"));
        }

        // ---------- kontrast ----------
        static string Uss(string file) => File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", file));
        /// Seçicinin kuralındaki renk: Of("Hud.uss", ".open-sub", "color").
        static string Of(string file, string selector, string property)
        {
            foreach (Match m in Regex.Matches(ContrastTests.WithTokens(Regex.Replace(Uss(file), @"/\*.*?\*/", "", RegexOptions.Singleline)), @"([^{}]+)\{([^}]*)\}"))
                if (m.Groups[1].Value.Split(',').Any(s => s.Trim() == selector) && Regex.Match(m.Groups[2].Value, $@"(?<![\w-]){property}:\s*#([0-9A-Fa-f]{{6}})") is { Success: true } c) return c.Groups[1].Value;
            Assert.Fail($"{file}: {selector} içinde {property} yok"); return null;
        }
        static double Light(string hex)
        {
            double C(int i) { double v = int.Parse(hex.Substring(i, 2), NumberStyles.HexNumber) / 255.0; return v <= .03928 ? v / 12.92 : System.Math.Pow((v + .055) / 1.055, 2.4); }
            return .2126 * C(0) + .7152 * C(2) + .0722 * C(4);
        }
        static double Contrast(string a, string b) { double x = Light(a), y = Light(b); return (System.Math.Max(x, y) + .05) / (System.Math.Min(x, y) + .05); }

        [Test] public void The_contrast_formula_is_the_known_one() { Assert.AreEqual(21, Contrast("000000", "FFFFFF"), .01); Assert.AreEqual(3.47, Contrast("DDF3E6", "2F8F58"), .01, "issue'daki eski düğme"); }

        static IEnumerable<TestCaseData> Pairs()
        {
            foreach (var text in new[] { ".open.he-ready .open-sub", ".open.he-ready .open-sub.he-warn" })
                foreach (var back in new[] { ".open.he-ready", ".open.he-ready:hover" }) yield return new TestCaseData("Hud.uss", text, back);
            yield return new TestCaseData("Tycoon/Core.uss", ".open.he-ask .open-sub", ".open.he-ask");
            yield return new TestCaseData("Tycoon/CityMap.uss", ".map-state", ".sale .map-sign");
            yield return new TestCaseData("Tycoon/CityMap.uss", ".map-tag", ".map-tag.sale");
            foreach (var back in new[] { ".btn.map-buy", ".btn.map-buy:hover" }) yield return new TestCaseData("Tycoon/CityMap.uss", ".btn.map-buy", back);
        }
        [TestCaseSource(nameof(Pairs))]
        public void Light_text_on_green_is_readable(string file, string text, string back)
        {
            string a = Of(file, text, "color"), b = Of(file, back, "background-color"); double c = Contrast(a, b);
            Assert.GreaterOrEqual(c, 4.5, $"{text} #{a}, {back} #{b}: {c:0.00}");
        }
        [Test] public void The_old_modes_keep_their_button() { Assert.AreEqual("2F8F58", Of("Hud.uss", ".open", "background-color")); Assert.AreEqual("DDF3E6", Of("Hud.uss", ".open-sub", "color")); }
    }
}
