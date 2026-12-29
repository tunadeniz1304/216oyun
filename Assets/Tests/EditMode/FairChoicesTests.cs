using System;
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
    /// Hiçbir seçenek ötekini her bakımdan geçmesin (#688): baskında denemenin, kartlarda her düğmenin kendi bedeli var; soygunun riski önceden yazar.
    public class FairChoicesTests
    {
        World oldWorld;
        Crowd oldCrowd;
        Game g;
        Events events;
        Staff staff;
        Police police;

        [SetUp] public void Up() { (oldWorld, oldCrowd) = (World.I, Crowd.I); (World.I, Crowd.I) = (null, null); }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; (World.I, Crowd.I) = (oldWorld, oldCrowd); }

        void Open(int tier, int cash, int seed, CardEvent card, params GameSystem[] more)
        {
            Game.Close();
            Sim.Hold = false;
            (events, staff) = (new Events(card), new Staff());
            g = Make.Map(new GameSystem[] { staff, events }.Concat(more).ToArray());
            g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0);
            g.Core.night = 10;
            g.Set(Stat.Cash, cash, "test");
        }
        Choice Option(string key) => events.Card.choices.Single(c => c.key == key);
        void Answer(string key) { events.Pick(key); events.Continue(); }

        // ---------- 5.4 baskın ----------
        const int Rich = 200000;
        void Raid(float heat, int seed, int tier = 2)
        {
            police = new Police { TestDoor = true };
            Open(tier, Rich, seed, new RaidEvent(), police);
            g.Set(Stat.Heat, 0, "test"); // kendiliğinden baskın planlanmasın
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            g.Tick(1);
            g.Set(Stat.Heat, heat, "test");
            Assert.IsNull(events.Try("5.4"));
        }
        /// Bu yolun tutmadığı bir akşam bulur.
        void RaidThatFails(string key, float heat)
        {
            for (int seed = 0; seed < 200; seed++)
            {
                Raid(heat, seed);
                events.Pick(key);
                if (police.Failed > 0) return;
            }
            Assert.Fail(key + " hep tuttu");
        }

        [TestCase("bribe")] [TestCase("backdoor")]
        public void A_try_that_fails_costs_reputation_and_heat(string key)
        {
            RaidThatFails(key, 90);
            float before = g.Core.today.lines.Where(l => l.stat == Stat.Reputation).Sum(l => l.amount);
            Assert.AreEqual(-PoliceNumbers.FailedReputation, before);
            Assert.AreEqual(Rich, g.Cash, "tutmayan rüşvetin parası geri gelir (KARARLAR)");
            Assert.AreEqual("Already tried", Option(key).why);
            Assert.AreEqual(PoliceNumbers.Lawyer[1], Option("lawyer").cost, "avukatın bedeli denemeyle değişmez");
            StringAssert.Contains("+10", Option("lawyer").note);
            events.Pick("lawyer");
            Assert.AreEqual(PoliceNumbers.HeatAfterLawyer + PoliceNumbers.FailedHeat, g.Get(Stat.Heat));
        }

        [Test] public void The_price_of_failing_is_written_on_the_button()
        {
            Raid(85, 3);
            foreach (var key in new[] { "bribe", "backdoor" })
            {
                Assert.AreEqual(-PoliceNumbers.FailedReputation, Option(key).failEffects.Single(e => e.stat == Stat.Reputation).amount, key);
                StringAssert.Contains($"+{PoliceNumbers.FailedHeat}", Option(key).failNote, key);
                Assert.AreEqual(60 - 85, Option(key).effects.Single(e => e.stat == Stat.Heat).amount, key);
            }
            Assert.AreEqual(40 - 85, Option("lawyer").effects.Single(e => e.stat == Stat.Heat).amount);
            Assert.IsEmpty(Option("lawyer").failEffects);
        }

        [Test] public void Failing_hurts_a_quiet_place_too()
        {
            RaidThatFails("bribe", 35);
            Assert.AreEqual(35, g.Get(Stat.Heat), "baskın sürerken ısı değişmez, rüşvetin şansı da");
            Assert.AreEqual(10, Option("lawyer").effects.Single(e => e.stat == Stat.Heat).amount);
            events.Pick("lawyer");
            Assert.AreEqual(45, g.Get(Stat.Heat));
        }

        [Test] public void The_next_raid_starts_clean()
        {
            RaidThatFails("bribe", 90);
            events.Pick("lawyer");
            events.Continue();
            g.SkipNight();
            Assert.AreEqual(0, police.Failed);
        }

        // ---------- 4.3 soygun ----------
        [Test] public void There_is_no_edge_under_which_robbers_stay_away()
        {
            Assert.AreEqual(PoliceNumbers.RobberyChance(0, 1000), PoliceNumbers.RobberyChance(0, 999), .001f);
            Assert.AreEqual(PoliceNumbers.RobberyChance(0) / 2, PoliceNumbers.RobberyChance(0, 500), .0001f);
            Assert.AreEqual(0, PoliceNumbers.RobberyChance(0, 0));
            Assert.AreEqual(PoliceNumbers.RobberyChance(30), PoliceNumbers.RobberyChance(30, 50000));
            float last = 0;
            for (int cash = 0; cash <= 2000; cash += 50)
            {
                float risk = PoliceNumbers.RobberyChance(0, cash) * cash;
                Assert.GreaterOrEqual(risk, last, "parası çok olan daha az riskte olamaz");
                last = risk;
            }
        }

        [Test] public void The_robbery_risk_is_written_beforehand()
        {
            Open(2, 3000, 1, new DerbyEvent(), new Police());
            Assert.AreEqual("Robber tonight: 10%, takes up to $900.", RobberyEvent.RiskLine(g));
            var safe = Catalog.Get("safe").NewData();
            safe.id = 5;
            g.Venue.hall.items.Add(safe);
            Assert.AreEqual("Robber tonight: 10%, takes up to $450.", RobberyEvent.RiskLine(g), "çelik kasa yarıya indirir");
            g.Set(Stat.Cash, 0, "test");
            Assert.IsEmpty(RobberyEvent.RiskLine(g));
            g.Set(Stat.Cash, 3000, "test");
            g.Core.night = PoliceNumbers.SafeNights;
            Assert.IsEmpty(RobberyEvent.RiskLine(g), "ilk geceler sakindir");
        }

        // ---------- 6.4 ----------
        [Test] public void Instalments_cost_more_than_paying_at_once()
        {
            var special = new SpecialGuests();
            Open(2, 5000, 1234, new EmptySafeEvent(), special, new Debt());
            Assert.IsNull(events.Try("6.4"));
            int owed = special.JackpotAmount, first = Option("instalments").cost;
            Assert.AreEqual(owed, Option("pay").cost);
            StringAssert.Contains(Lang.Money(SpecialTuning.InParts(owed)), Option("instalments").note);
            Answer("instalments");
            Assert.AreEqual(SpecialTuning.InParts(owed), first + special.Data.owed.Single().left);
            Assert.Greater(SpecialTuning.InParts(owed), owed);
            Assert.Less(SpecialTuning.InParts(owed), Debt.Total(Lender.Shark, owed), "Rıza daha pahalı ama güven ve itibar kazandırır");
        }

        [Test] public void A_till_that_can_pay_may_pay_at_once()
        {
            var special = new SpecialGuests();
            Open(2, 5000, 1234, new EmptySafeEvent(), special, new Debt());
            float trust = g.Get(Stat.Trust), reputation = g.Get(Stat.Reputation);
            Assert.IsNull(events.Try("6.4"));
            int owed = special.JackpotAmount;
            Answer("pay");
            Assert.AreEqual(5000 - owed, g.Cash, "bir kez kesilir");
            Assert.AreEqual((trust + SpecialTuning.PaidTrust, reputation + SpecialTuning.PaidReputation), (g.Get(Stat.Trust), g.Get(Stat.Reputation)));
            Assert.IsEmpty(special.Data.owed);

            Open(2, owed - 1, 1234, new EmptySafeEvent(), new SpecialGuests(), new Debt());
            Assert.IsNull(events.Try("6.4"));
            Assert.AreEqual("Not enough cash", Option("pay").why);
        }

        // ---------- 3.2, 3.3 ----------
        (NightShift shift, Worker who, Worker other, Worker loyal) Partner()
        {
            var shift = new NightShift();
            Open(2, 5000, 1234, new PartnerEvent(), shift, new StaffTrouble());
            var table = Catalog.Get("roulette").NewData();
            table.id = 1;
            g.Venue.hall.items.Add(table);
            staff.Fire(staff.All[0]);
            Worker Dealer(int loyalty) { var w = staff.ForceHire(Role.Dealer); w.loyalty = loyalty; return w; }
            var (who, other, loyal) = (Dealer(2), Dealer(1), Dealer(4));
            staff.Assign(who, 1);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 700 && !shift.Sim.Inside.Exists(x => x.table != null); i++) g.Tick(.1f);
            Assert.IsTrue(events.Open("3.3"));
            return (shift, who, other, loyal);
        }

        [Test] public void Throwing_both_out_teaches_the_other_dealers()
        {
            var (_, who, other, loyal) = Partner();
            Assert.AreEqual(1, Option("both").effects.Single().amount);
            Answer("both");
            Assert.IsFalse(staff.All.Contains(who));
            Assert.AreEqual((2, 4), (other.loyalty, loyal.loyalty), "yalnız sadakatsiz olan ders alır");
        }

        [Test] public void A_warned_dealer_is_offended()
        {
            var (_, who, other, _) = Partner();
            Assert.AreEqual(-1, Option("warn").effects.Single().amount);
            Answer("warn");
            Assert.AreEqual((1, 1), (who.loyalty, other.loyalty));
        }

        /// Geri gelen para ile ısının komiserdeki bedeli birbirine yakın: ne hep doğru ne hep yanlış.
        [Test] public void The_tape_brings_about_as_much_as_it_costs([Values(1, 2, 3)] int tier)
        {
            float back = StaffTuning.Wage(Role.Dealer, 3, tier) * (StaffEventTuning.LeastShare + StaffEventTuning.MostShare) / 2;
            float heat = StaffEventTuning.TapeHeat * StaffEventTuning.ByTier(PoliceNumbers.Haydar, tier) / PoliceNumbers.BribeHeat(tier);
            TestContext.Out.WriteLine($"{tier}. mekân: geri gelen {back:0} dolar, ısının bedeli {heat:0} dolar");
            Assert.That(heat / back, Is.InRange(.4f, 2.5f));
        }

        // ---------- 9.1, 9.4, 2.8 ----------
        /// Salon derbide de doluyken sorulacak bir şey yok: kart gelmez (#1142). Boş yer kalıyorsa gelir ve ekran satılır.
        [TestCase(100, false)] [TestCase(0, true)]
        public void The_derby_card_comes_only_when_the_screen_can_help(int reputation, bool comes)
        {
            var shift = new NightShift();
            Open(2, 5000, 1234, new DerbyEvent(), shift, new CityNights());
            var slot = Catalog.Get("slot").NewData();
            slot.id = 1;
            slot.len = 1;
            g.Venue.hall.items.Add(slot); // tek yer: derbide de dolar
            if (comes) for (int i = 2; i < 12; i++) { var more = Catalog.Get("slot").NewData(); more.id = i; g.Venue.hall.items.Add(more); }
            g.Set(Stat.Reputation, reputation, "test");
            float demand = g.Value(Mod.Demand);
            Assert.AreEqual(comes, events.Find("9.1").CanHappen());
            Assert.AreEqual(comes ? null : "This cannot happen now", events.Try("9.1"));
            if (comes) Assert.IsNull(Option("screen").why);
            else Assert.AreEqual(demand, g.Value(Mod.Demand), "gelmeyen derbi geceyi de sakinleştirmez");
        }

        [Test] public void The_holiday_extra_is_half_of_the_wages()
        {
            Open(2, 90000, 1234, new HolidayEvent(), new CityNights());
            foreach (var r in new[] { Role.Guard, Role.Waiter, Role.Dealer }) staff.ForceHire(r);
            Assert.IsNull(events.Try("9.4"));
            Assert.AreEqual(staff.Wages * CityTuning.HolidayShare, Option("pay").cost, .51f);
            // sadakati 1 düşen krupiyeler yirmi gecede bundan fazlasını çalar: ikisi de anlamlı
            float more = StaffEventTuning.TheftChance(2) - StaffEventTuning.TheftChance(3), share = (StaffEventTuning.LeastShare + StaffEventTuning.MostShare) / 2;
            Assert.Greater(more * share * 20, CityTuning.HolidayShare);
            Assert.Less(more * share * 5, CityTuning.HolidayShare, "oyunun son gecelerinde reddetmek de doğru olabilir");
        }

        [Test] public void The_landlord_sells_to_a_good_name()
        {
            Assert.Less(BuildingNumbers.SellChance(20), BuildingNumbers.SellChance(50));
            Assert.Less(BuildingNumbers.SellChance(50), BuildingNumbers.SellChance(90));
            Assert.AreEqual(.6f, BuildingNumbers.SellChance(100), .001f);
            foreach (int r in new[] { 30, 50, 70, 100 }) Assert.Less(BuildingNumbers.SellChance(r), RentEvent.HaggleChance(r) + .001f, "pazarlık daha kolay tutar");
        }

        // ---------- 8.2 ----------
        [Test] public void Every_answer_to_the_rumour_costs_something_else()
        {
            // bedava iki yol: biri itibarı, öteki güveni daha az yorar
            Assert.Less(RivalNumbers.IgnoreTrust, RivalNumbers.RumourTrust);
            Assert.Less(RivalNumbers.RumourShame, 0);
            Assert.Less(RivalNumbers.RumourReputation, 0, "rakip de zarar görür");
        }

        // ---------- 6.1 ----------
        [Test] public void Hiring_and_firing_him_on_the_same_day_brings_nothing()
        {
            var memory = new HasanMemory();
            Open(2, 5000, 1234, new HasanEvent(), memory);
            float Total() => (g.Phase == Phase.Report ? g.Report : g.Core.today).lines.Where(l => l.stat == Stat.Trust && l.why == "Hasan Amca works here").Sum(l => l.amount);
            for (int i = 0; i < 2; i++)
            {
                Assert.IsNull(events.Try("6.1"));
                StringAssert.Contains($"+{HasanTuning.JobTrust} after his first night", Option("job").note);
                Answer("job");
                staff.Fire(staff.All.Single(w => w.who == Worker.Hasan));
                Assert.AreEqual(0, Total());
                g.SkipNight();
                Assert.AreEqual(0, Total(), "gece sonunda da");
                g.NextDay();
            }

            Assert.IsNull(events.Try("6.1"));
            Answer("job");
            Assert.AreEqual(0, Total(), "daha çalışmadı");
            g.SkipNight();
            Assert.AreEqual(HasanTuning.JobTrust, Total(), "ilk gecesinin sonunda");
            g.NextDay();
            g.SkipNight();
            Assert.AreEqual(0, Total(), "bir kez");
            Assert.IsTrue(memory.Data.worked);
        }

        // ---------- KARARLAR ----------
        static string Decisions()
        {
            string file = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "docs", "KARARLAR.md");
            Assert.IsTrue(File.Exists(file), file);
            return File.ReadAllText(file).Replace("\r\n", "\n"); // Windows kopyasında satır sonu farklı olabilir
        }
        static int[] Money(string text) => Regex.Matches(text, @"\$([\d.]+)").Select(m => int.Parse(m.Groups[1].Value.TrimEnd('.').Replace(".", ""), CultureInfo.InvariantCulture)).ToArray();

        /// Dökümandaki tablo ile oyun bir daha ayrılmasın.
        [Test] public void The_decisions_and_the_game_agree_about_raids()
        {
            string text = Decisions();
            var rows = Regex.Matches(text, @"^\| (\d+)(?:-(\d+))? \| (Yok|%(\d+)) \| (-|%(\d+)) \|$", RegexOptions.Multiline);
            Assert.AreEqual(5, rows.Count, "baskın tablosu");
            foreach (Match r in rows)
                foreach (string end in new[] { r.Groups[1].Value, r.Groups[2].Value })
                {
                    if (end == "") continue;
                    float heat = float.Parse(end, CultureInfo.InvariantCulture);
                    Assert.AreEqual(r.Groups[4].Success ? int.Parse(r.Groups[4].Value) : 0, PoliceNumbers.RaidChance(heat) * 100, .01f, "ısı " + heat);
                    if (r.Groups[6].Success) Assert.AreEqual(int.Parse(r.Groups[6].Value), PoliceNumbers.BribeChance(heat) * 100, .01f, "rüşvet, ısı " + heat);
                }

            string line = text.Split('\n').Single(l => l.StartsWith("- Rüşvet sabit tutardır"));
            var said = Money(line).Take(9).ToArray();
            CollectionAssert.AreEqual(PoliceNumbers.Lawyer
                .Concat(new[] { 1, 2, 3 }.Select(t => PoliceNumbers.Bribe(t, 50)))
                .Concat(new[] { 1, 2, 3 }.Select(t => PoliceNumbers.Bribe(t, 90))), said, "avukat, rüşvet, 80'den sonra rüşvet");

            string failed = text.Split('\n').Single(l => l.StartsWith("- Tutmayan her deneme"));
            foreach (float n in new[] { PoliceNumbers.FailedReputation, PoliceNumbers.FailedHeat, PoliceNumbers.HeatAfterRaid, PoliceNumbers.HeatAfterLawyer })
                StringAssert.Contains(n.ToString(CultureInfo.InvariantCulture), failed);
        }
    }
}
