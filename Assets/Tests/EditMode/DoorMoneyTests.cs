using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kapıyı açmadan önce görünen para (#539, #1139): giderlerin toplamı, borç taksidi, kazananlar için gereken kasa, baskından kaçış bedeli ve eksik maaş.
    public class DoorMoneyTests
    {
        Game g; Staff staff; Costs costs;
        [TearDown] public void Down() => Game.Close();

        void Day(int tier, params GameSystem[] more)
        {
            staff = new Staff(); costs = new Costs();
            g = Make.Map(more.Concat(new GameSystem[] { staff, costs, new Shop(), new ItemShop() }).ToArray());
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, 900000, "test");
        }
        ItemData Put(string type) { var d = Catalog.Get(type).NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); g.Find<Shop>().Settle(); return d; }
        void Table() => staff.Assign(staff.All[0], Put("hilo").id);
        string Line() => TycoonHud.DoorLine(g).text;
        static int Paid(NightReport r, params string[] why) => -Mathf.RoundToInt(r.lines.Where(l => l.stat == Stat.Cash && !l.day && why.Contains(l.why)).Sum(l => l.amount));

        // ---------- beş gider ----------
        [TestCase(1, 0, false)] [TestCase(2, 1, true)] [TestCase(3, 2, true)] [TestCase(3, 2, false)]
        public void The_button_adds_up_all_five_costs_of_the_report(int tier, int fund, bool shuttle)
        {
            Day(tier, new Rooms(), new Wear(), new CityNights());
            Table(); Put("aircon"); Put("jukebox"); staff.ForceHire(Role.Guard);
            Assert.IsNull(g.Find<Wear>().SetFund(fund));
            if (shuttle) g.Find<CityNights>().Data.hotel = CityNights.Shuttle;
            string line = Line();
            int tonight = costs.Tonight;
            g.SkipNight();
            var r = g.Report;
            int upkeep = Paid(r, "Maintenance"), deals = Paid(r, CityNights.HotelVan);
            Assert.AreEqual(fund > 0, upkeep > 0);
            Assert.GreaterOrEqual(deals, shuttle ? CityTuning.Shuttle : 0);
            if (shuttle) { Assert.AreEqual(tonight, line.Length > 0 ? Paid(r, Costs.Rent) + Paid(r, Costs.Wages) + Paid(r, Costs.Power) + upkeep + CityTuning.Shuttle : 0); Assert.AreEqual($"Costs tonight: {Lang.Money(tonight)} and the shuttle's fares", line); return; }
            int rent = Paid(r, Costs.Rent), wages = Paid(r, Costs.Wages), rest = Paid(r, Costs.Power) + upkeep + deals, all = rent + wages + rest;
            Assert.AreEqual(all, tonight);
            Assert.AreEqual($"Rent {Lang.Money(rent)} + wages {Lang.Money(wages)} + {(fund > 0 ? "other" : "electricity")} {Lang.Money(rest)} = {Lang.Money(all)}", line);

            var sheet = new ReportSheet(r);
            Assert.AreEqual(-all, sheet.costs.Sum(c => c.amount), "raporun beş gideri");
        }

        [Test] public void The_share_of_the_hotel_is_named_because_nobody_knows_it_yet()
        {
            Day(2, new CityNights()); Table();
            g.Find<CityNights>().Data.hotel = CityNights.Deal;
            Assert.AreEqual($"Costs tonight: {Lang.Money(costs.Tonight)} and the hotel's share", Line());
        }

        // ---------- büyük kazanç ----------
        [Test] public void Machines_warn_about_a_big_win_the_till_cannot_pay()
        {
            Day(3); Put("videopoker");
            int bet = costs.BiggestBet, win = costs.BiggestWin;
            Assert.Greater(win, bet * 20);
            int cash = bet + 50;
            g.Set(Stat.Cash, cash, "test");
            Assert.Less(bet, cash);
            Assert.IsNull(g.AskFirst(), "yalnız uyarır, ikinci tık istemez");
            Assert.AreEqual((Low(cash), TycoonHud.DoorLook.Warn), TycoonHud.DoorLine(g));
        }
        /// Afiş ve evin tarzı bahisleri büyütünce sınır da büyür (#1161).
        [Test] public void Bigger_bets_need_more_cash()
        {
            Day(2); Table(); int bet = costs.BiggestBet, win = costs.BiggestWin;
            Day(2, new Bets()); Table();
            Assert.AreEqual(bet * 1.1f, costs.BiggestBet, 1.1f); Assert.AreEqual(win * 1.1f, costs.BiggestWin, 1.1f);
        }
        class Bets : GameSystem { public override void Mods(ModSheet m) => m.Times(NightPoster.Bets, 1.1f, "Test"); }

        [Test] public void Raising_the_limit_raises_the_biggest_win_until_it_ends()
        {
            Day(1, new NightShift(), new NightMoves()); Table(); g.Core.night = 5; int win = costs.BiggestWin;
            Assert.IsTrue(g.OpenNight(), g.WhyClosed()); g.Tick(1);
            Assert.IsTrue(g.Find<NightMoves>().Use(NightMove.Raise)); Assert.AreEqual(win * NightMoveNumbers.Raise, costs.BiggestWin, 2);
            for (int i = 0; i < NightMoveNumbers.Seconds + 1; i++) g.Tick(1);
            Assert.AreEqual(win, costs.BiggestWin, 1);
        }

        string Low(int cash) => $"Low cash: {Lang.Money(cash)}, keep {Lang.Money(costs.SafeCash)} for winners. Costs {Lang.Money(costs.Tonight)}";

        /// Tek büyük kazanca yeten kasa arka arkaya iki kazanca yetmez: sınır ondan yüksektir (#1139).
        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void The_warning_starts_just_below_the_safe_amount(int tier)
        {
            Day(tier); Table(); int keep = costs.SafeCash;
            Assert.AreEqual(Mathf.CeilToInt(costs.BiggestWin * CostNumbers.SafeWins), keep);
            Assert.Greater(keep, costs.BiggestWin);
            g.Set(Stat.Cash, keep - 1, "test");
            Assert.AreEqual((Low(keep - 1), TycoonHud.DoorLook.Warn), TycoonHud.DoorLine(g));
            Assert.AreEqual(Line(), TycoonHud.DoorShort(g), "uyarı kısalmaz");
            g.Set(Stat.Cash, keep, "test");
            Assert.AreEqual((costs.Bill, TycoonHud.DoorLook.Ready), TycoonHud.DoorLine(g));
        }

        /// Yüksek ısı az kasayı örtmez (#1139).
        [Test] public void High_heat_and_low_cash_are_both_in_the_line()
        {
            Day(2); Put("videopoker"); g.Core.night = 29; g.Set(Stat.Heat, 77, "test");
            int bribe = RaidRisk.Bribe(g), keep = costs.SafeCash; string risk = $"Raid risk {RaidRisk.Percent(g)}";
            Assume.That(keep, Is.GreaterThan(bribe));
            g.Set(Stat.Cash, keep - 1, "test");
            Assert.AreEqual(($"{risk}. Low cash: keep {Lang.Money(keep)} for winners", TycoonHud.DoorLook.Warn), TycoonHud.DoorLine(g));
            g.Set(Stat.Cash, keep, "test");
            Assert.AreEqual($"{risk} tonight. Costs {Lang.Money(costs.Tonight)}", Line());
            g.Set(Stat.Cash, bribe - 1, "test");
            Assert.AreEqual(($"{risk}. Low cash: bribe {Lang.Money(bribe)}, winners {Lang.Money(keep)}", TycoonHud.DoorLook.Warn), TycoonHud.DoorLine(g));
            Assert.IsNull(g.AskFirst()); Assert.IsTrue(g.PressOpen(), "uyarı soru sormaz");
        }

        /// Düğmenin yazısı iki satırı geçmesin: en büyük sayılarla bile kısa.
        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void Warnings_stay_short(int tier)
        {
            Day(tier, new Debt()); Table(); foreach (var game in HouseEdge.Games) Put(game.key);
            g.Core.night = 46; int keep = costs.SafeCash;
            Assert.IsTrue(g.Find<Debt>().Borrow(Lender.Shark, g.Find<Debt>().Offers(Lender.Shark)[3]));
            foreach (int heat in new[] { 0, 60, 77, 100 })
                foreach (int cash in new[] { costs.BiggestBet, RaidRisk.Bribe(g) - 1, RaidRisk.Bribe(g), keep - 1 })
                {
                    g.Set(Stat.Heat, heat, "test"); g.Set(Stat.Cash, cash, "test");
                    Assert.LessOrEqual(TycoonHud.DoorShort(g).Length, 66, TycoonHud.DoorShort(g));
                }
        }

        // ---------- borç taksidi ----------
        [Test] public void The_loan_payment_is_part_of_the_costs()
        {
            var debt = new Debt();
            Day(2, debt); Table(); int before = costs.Tonight; string bill = costs.Bill;
            StringAssert.DoesNotContain("loan", bill);
            Assert.IsTrue(debt.Borrow(Lender.Bank, 700)); Assert.IsTrue(debt.Borrow(Lender.Shark, 1500));
            int loan = debt.Data.bank.Instalment + debt.Data.shark.Instalment;
            Assert.AreEqual(110 + 390, loan);
            Assert.AreEqual(before + loan, costs.Tonight);
            Assert.AreEqual(bill.Replace($" = {Lang.Money(before)}", $" + loan {Lang.Money(loan)} = {Lang.Money(before + loan)}"), costs.Bill);
            Assert.AreEqual($"Costs tonight: {Lang.Money(before + loan)}", TycoonHud.DoorShort(g));
            g.SkipNight();
            Assert.AreEqual(loan, Paid(g.Report, Debt.BankLoan, Debt.SharkLoan, Debt.Interest), "kapıda yazan taksit ödendi");
        }

        [Test] public void A_payment_that_is_not_due_tonight_is_not_counted()
        {
            var debt = new Debt();
            Day(2, debt); Table(); int before = costs.Tonight;
            Assert.IsTrue(debt.BorrowTonight(3000));
            Assert.AreEqual(0, debt.Tonight); Assert.AreEqual(before, costs.Tonight);
            g.SkipNight(); g.NextDay();
            Assert.AreEqual(debt.Data.shark.Instalment, debt.Tonight);
        }

        // ---------- gece ödenemeyen kazanç ----------
        [Test] public void Only_the_first_unpaid_win_of_a_night_is_told()
        {
            var floor = new NightFloor();
            Day(1, floor); Table();
            for (int night = 0; night < 2; night++)
            {
                Assert.IsTrue(g.OpenNight());
                Assert.AreEqual("No cash for a $1,200 win. Guests trust you less.", floor.UnpaidNews(1200));
                Assert.IsNull(floor.UnpaidNews(900), "aynı gece ikinci bildirim çıktı");
                g.SkipNight(); g.NextDay();
            }
        }

        /// Sayılan kat gerçek ellere uyuyor: tablodaki hiçbir kazanç, roket ve mayının hiçbir eli ondan çok ödemez.
        [Test] public void The_big_win_is_the_most_a_hand_pays()
        {
            var dice = new System.Random(539);
            foreach (var game in HouseEdge.Games)
            {
                int most = 0;
                float edge = HouseEdge.Edge(Catalog.Get(game.key).NewData());
                for (int i = 0; i < 40000; i++) most = Math.Max(most, -HouseEdge.Deal(game, 100, edge, dice));
                int said = Mathf.RoundToInt(CostNumbers.BigPay(game) * 100);
                if (game.key == "videopoker") Assert.GreaterOrEqual(most, said / 2, game.key);
                else { Assert.LessOrEqual(most, said, game.key); Assert.Greater(most, said * .7f, game.key); }
            }
        }

        [TestCase("hilo")] [TestCase("barbut")]
        public void A_normal_first_night_shows_the_bill(string table)
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(5);
            var venue = VenueDefs.Of(1); g.MoveIn(venue.Make(), venue.price);
            staff = g.Find<Staff>(); costs = g.Find<Costs>();
            staff.Assign(staff.All[0], Put(table).id);
            StringAssert.StartsWith("Rent ", Line());
        }

        // ---------- baskın ----------
        [Test] public void High_heat_without_the_bribe_says_the_risk_and_the_price()
        {
            Day(3); Table(); g.Core.night = 46;
            g.Set(Stat.Heat, 87, "test"); g.Set(Stat.Cash, 8932, "test");
            Assert.AreEqual(("Raid risk 18%. A bribe costs $20,250, you have $8,932", TycoonHud.DoorLook.Warn), TycoonHud.DoorLine(g));
            Assert.AreEqual(" Raid risk tonight: 18%. A bribe costs $20,250, a lawyer $40,500. You cannot pay either.", RaidRisk.Tip(g));
            g.Set(Stat.Heat, 60, "test"); g.Set(Stat.Cash, 13499, "test");
            StringAssert.StartsWith("Raid risk 8%. A bribe costs $13,500", Line());
            g.Set(Stat.Cash, 900000, "test");
            StringAssert.StartsWith("Rent ", Line());
            Assert.AreEqual(" Raid risk tonight: 8%. A bribe costs $13,500, a lawyer $40,500.", RaidRisk.Tip(g));
            g.Set(Stat.Heat, 30, "test"); StringAssert.Contains("3%", RaidRisk.Tip(g));
            g.Set(Stat.Heat, 29, "test"); Assert.AreEqual("", RaidRisk.Tip(g));
        }

        [Test] public void The_price_on_the_door_is_the_price_on_the_raid_card()
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(5); g.MoveIn(VenueDefs.Of(2).Make(), 0);
            g.Core.night = 10; g.Set(Stat.Heat, 85, "test"); g.Set(Stat.Cash, 90000, "test");
            var raid = g.Find<Events>().Find("5.4") as CardEvent;
            Assert.AreEqual(raid.Cost("bribe"), RaidRisk.Bribe(g));
            Assert.AreEqual(raid.Cost("lawyer"), RaidRisk.Lawyer(g));
            g.Set(Stat.Cash, 10, "test");
            Assert.IsTrue(RaidRisk.Trapped(g));
            g.Find<Police>().TestDoor = true;
            Assert.IsTrue(RaidRisk.Trapped(g), "gizli çıkış her zaman tutmaz");
        }

        [Test] public void The_first_nights_have_no_raid_to_warn_about()
        {
            Day(1); Table(); g.Set(Stat.Heat, 90, "test"); g.Core.night = PoliceNumbers.SafeNights;
            Assert.AreEqual("", RaidRisk.Tip(g));
            StringAssert.StartsWith("Rent ", Line());
        }

        // ---------- eksik maaş ----------
        [TestCase(-1)] [TestCase(-100)] [TestCase(0)] [Repeat(20)]
        public void Wages_take_what_is_left_in_the_till(int beside)
        {
            Day(1); staff.ForceHire(Role.Guard); staff.ForceHire(Role.Waiter);
            foreach (var w in staff.All) w.wage = 60; // adayların maaşı zarla gelir, burada belli olsun
            int due = staff.Wages, left = due + beside;
            Assert.AreEqual(180, due);
            foreach (var w in staff.All) w.loyalty = 5;
            g.Set(Stat.Cash, CostNumbers.Rent[0] + left, "test");
            g.SkipNight();
            Assert.AreEqual(left, Paid(g.Report, Costs.Wages));
            Assert.AreEqual(0, g.Cash);
            Assert.AreEqual(beside == 0, g.Report.notes.Count == 0);
            if (beside < 0) StringAssert.StartsWith(Costs.NotPaid + " in full", g.Report.notes[0]);
            foreach (var w in staff.All) Assert.AreEqual(beside == 0 ? 5 : 4, w.loyalty);
        }

        [Test] public void An_empty_till_pays_nobody_and_does_not_go_deeper()
        {
            Day(1); g.Set(Stat.Cash, 50, "test");
            g.SkipNight();
            Assert.AreEqual(0, Paid(g.Report, Costs.Wages));
            Assert.AreEqual(50 - CostNumbers.Rent[0], g.Cash);
            StringAssert.StartsWith(Costs.NotPaid + ".", g.Report.notes[0]);
        }
    }
}
