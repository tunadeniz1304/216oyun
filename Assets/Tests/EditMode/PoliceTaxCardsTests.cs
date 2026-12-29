using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// 4.3 soygun, 5.5 vergi müfettişi, 5.3 baskın söylentisi ve #494 bedel / gecelik kâr tablosu.
    public class PoliceTaxCardsTests
    {
        /// #547/#652 ölçümlerinin kârı; bu turda dokunulmayan dış tablolar hâlâ buna göre sınanıyor.
        static readonly float[] NightlyProfit = { 559f, 2788f, 10996f };
        /// docs/DENGE.md #1010 dengeli bot gecelik kârı; #1162'nin güncellediği kalemler buna göre.
        static readonly float[] MeasuredProfit = { 850f, 4122f, 18918f };

        World oldWorld; Crowd oldCrowd;
        Game g; Events events; Police police; Staff staff;

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; World.I = oldWorld; Crowd.I = oldCrowd; }

        void Night() { Assert.IsTrue(g.OpenNight(), g.WhyClosed()); g.Tick(1); }
        Choice Option(string key) => events.Card.choices.Single(c => c.key == key);

        void AddVault() =>
            g.Venue.hall.rooms.Add(new RoomZone { room = nameof(RoomKind.Vault), x = 0, z = -8, w = 4, d = 4, door = 0 });

        void OpenRobbery(int seed = 7, int cash = 4000)
        {
            events = new Events(new RobberyEvent());
            police = new Police(); staff = new Staff();
            g = Make.Map(events, police, staff);
            g.Core.seed = seed;
            g.MoveIn(Make.Room(), 0);
            g.Core.night = 10;
            g.Set(Stat.Cash, cash, "test");
            g.Set(Stat.Heat, 0, "test");
        }

        void OpenTax(int tier, int cash = 20000)
        {
            events = new Events(new TaxEvent());
            staff = new Staff();
            g = Make.Map(events, staff);
            g.Core.seed = 7;
            g.MoveIn(Make.Room(tier), 0);
            g.Core.night = 10;
            g.Set(Stat.Cash, cash, "test");
            g.Set(Stat.Heat, 50, "test");
        }

        void OpenRaid(int tier, int cash, float heat)
        {
            events = new Events(new RaidEvent());
            police = new Police(); staff = new Staff();
            g = Make.Map(events, police, staff);
            g.Core.seed = 7;
            g.MoveIn(Make.Room(tier), 0);
            g.Core.night = 10;
            g.Set(Stat.Cash, cash, "test");
            g.Set(Stat.Heat, 0, "test");
            Night();
            g.Set(Stat.Heat, heat, "test");
            Assert.IsNull(events.Try("5.4"));
            Sim.Hold = false;
        }

        void OpenRumour(float heat = 90, int cash = 20000)
        {
            events = new Events(new RumourEvent());
            police = new Police(); staff = new Staff();
            g = Make.Map(events, police, staff);
            g.Core.seed = 7;
            g.MoveIn(Make.Room(2), 0);
            g.Core.night = 10;
            g.Set(Stat.Cash, cash, "test");
            g.Set(Stat.Heat, heat, "test");
        }

        int RaidCost(int tier, int cash, float heat, string key) { OpenRaid(tier, cash, heat); return Option(key).cost; }
        int TaxCost(int tier, int cash, string key) { OpenTax(tier, cash); Assert.IsNull(events.Try("5.5")); int cost = Option(key).cost; Sim.Hold = false; return cost; }

        /// Tıklayınca engellenemeyen bir soygun bulur; gece açık ve kaybedilen para döner.
        int RobberyThatFails(int guards = 0, bool vault = false)
        {
            for (int seed = 0; seed < 100; seed++)
            {
                OpenRobbery(seed: seed);
                for (int i = 0; i < guards; i++) staff.ForceHire(Role.Guard);
                if (vault) AddVault();
                Night();
                Assert.IsNull(events.Try("4.3"));
                int before = g.Cash;
                events.Attend(events.Lives.Single());
                if (g.Cash < before) return before - g.Cash;
                g.SkipNight(); // sonraki tohum temiz yazılarla başlasın
            }
            Assert.Fail("soygun hiç kaçmadı");
            return 0;
        }

        string[] TaxOpenings(int tier, bool front)
        {
            OpenTax(tier);
            if (front) g.Venue.hall.works.Add(nameof(RoomKind.Front));
            var lines = new string[3];
            for (int i = 0; i < 3; i++)
            {
                Assert.IsNull(events.Try("5.5"));
                lines[i] = events.Card.line;
                events.Pick("fine");
                events.Continue();
            }
            return lines;
        }

        void CheckRatios(string name, int[] costs, float min, float max, float[] profit = null)
        {
            profit ??= NightlyProfit;
            Assert.AreEqual(3, costs.Length, name);
            var ratios = new float[3];
            for (int i = 0; i < 3; i++)
            {
                ratios[i] = costs[i] / profit[i];
                Assert.That(ratios[i], Is.InRange(min, max), $"{name}, {i + 1}. mekân: {ratios[i]:0.000}");
            }
            float spread = ratios.Max() / ratios.Min();
            Assert.LessOrEqual(spread, 1.15f, $"{name}: en yüksek / en düşük = {spread:0.000}");
            TestContext.Out.WriteLine($"{name}: {string.Join(" | ", ratios.Select(r => r.ToString("0.000")))}");
        }

        // ---------- 3.1 bedel / gecelik kâr tablosu ----------
        [Test]
        public void Penalty_ratios_match_nightly_profit_across_venues()
        {
            TestContext.Out.WriteLine($"Gecelik kâr: {string.Join(", ", MeasuredProfit)}");
            CheckRatios("TaxFine", PoliceNumbers.TaxFine, .18f, .25f, MeasuredProfit);
            CheckRatios("RaidBribe 60", new[] { PoliceNumbers.Bribe(1, 60), PoliceNumbers.Bribe(2, 60), PoliceNumbers.Bribe(3, 60) }, .60f, .75f, MeasuredProfit);
            CheckRatios("RaidBribe 80", new[] { PoliceNumbers.Bribe(1, 80), PoliceNumbers.Bribe(2, 80), PoliceNumbers.Bribe(3, 80) }, .90f, 1.10f, MeasuredProfit);
            CheckRatios("Lawyer", PoliceNumbers.Lawyer, 1.85f, 2.20f, MeasuredProfit);
        }

        /// Kartların bedelleri ve ödülleri (#652): mekân büyüdükçe kârın yanında ne erisin ne ezsin.
        [Test]
        public void Card_costs_and_rewards_keep_their_share_of_the_nightly_profit()
        {
            // #1162: kendi dosyalarımızdaki kalemler güncel kâra göre; dışarıdakiler eski ölçüm tablosunda.
            CheckRatios("Haydar", PoliceNumbers.Haydar, .18f, .25f, MeasuredProfit);
            CheckRatios("Doctor", StaffEventTuning.Doctor, .10f, .14f, MeasuredProfit);
            CheckRatios("Parts", StaffEventTuning.Parts, .13f, .17f, MeasuredProfit);
            CheckRatios("Plumber", BuildingNumbers.Plumber, .08f, .12f, MeasuredProfit);
            CheckRatios("Soundproofing", BuildingNumbers.Soundproofing, .35f, .45f, MeasuredProfit);
            CheckRatios("Gift", BuildingNumbers.Gift, .08f, .12f, MeasuredProfit);
            CheckRatios("Protection", DebtNumbers.Protection, .18f, .25f);
            CheckRatios("Damage", HallTuning.Damage, .07f, .10f);
            CheckRatios("Jackpot", SpecialTuning.Jackpot, .60f, .80f);
            CheckRatios("Treat", SpecialTuning.Treat, .13f, .17f);
            CheckRatios("Loan", SpecialTuning.Loan, .08f, .11f);
            CheckRatios("Discount", SpecialTuning.Discount, .05f, .07f);
            CheckRatios("Hasan", HasanTuning.Money, .06f, .08f);
            CheckRatios("Cut", RivalNumbers.Cut, .08f, .12f);
            CheckRatios("Advertise", RivalNumbers.Advertise, .35f, .45f);
            CheckRatios("Campaign", RivalNumbers.Campaign, .18f, .25f);
            CheckRatios("Notice", RivalNumbers.Notice, .10f, .14f);
            CheckRatios("Stake", RivalNumbers.Stake, .27f, .34f);
            CheckRatios("Screen", CityTuning.Screen, .08f, .12f);
            CheckRatios("Hush", CityTuning.Hush, .18f, .25f);
        }

        [Test]
        public void Raid_bribe_is_a_third_of_the_lawyer_and_half_when_hot()
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                int lawyer = PoliceNumbers.Lawyer[tier - 1];
                Assert.AreEqual(lawyer / 3, PoliceNumbers.Bribe(tier, 60), $"{tier}. mekân, ısı 60");
                Assert.AreEqual(lawyer / 3, PoliceNumbers.Bribe(tier, 79), $"{tier}. mekân, ısı 79");
                Assert.AreEqual(lawyer / 2, PoliceNumbers.Bribe(tier, 80), $"{tier}. mekân, ısı 80");
                Assert.AreEqual(lawyer / 2, PoliceNumbers.Bribe(tier, 100), $"{tier}. mekân, ısı 100");
            }
        }

        [Test]
        public void Bribes_and_fines_do_not_look_at_the_cash()
        {
            foreach (int tier in new[] { 1, 2, 3 })
            {
                Assert.AreEqual(PoliceNumbers.Bribe(tier, 60), RaidCost(tier, 100, 60, "bribe"));
                Assert.AreEqual(RaidCost(tier, 100, 60, "bribe"), RaidCost(tier, 200000, 60, "bribe"), $"rüşvet, {tier}. mekân");
                Assert.AreEqual(PoliceNumbers.Lawyer[tier - 1], RaidCost(tier, 100, 60, "lawyer"));
                Assert.AreEqual(RaidCost(tier, 100, 60, "lawyer"), RaidCost(tier, 200000, 60, "lawyer"), $"avukat, {tier}. mekân");
            }
            foreach (int tier in new[] { 2, 3 })
            {
                Assert.AreEqual(PoliceNumbers.TaxFine[tier - 1], TaxCost(tier, 100, "fine"));
                Assert.AreEqual(TaxCost(tier, 100, "fine"), TaxCost(tier, 200000, "fine"), $"ceza, {tier}. mekân");
                Assert.AreEqual(PoliceNumbers.TaxFine[tier - 1] / 2, TaxCost(tier, 100, "bribe"));
                Assert.AreEqual(TaxCost(tier, 100, "bribe"), TaxCost(tier, 200000, "bribe"), $"vergi rüşveti, {tier}. mekân");
            }
        }

        // ---------- 4.3 soygun ----------
        [TestCase(0, false, "10%")]
        [TestCase(1, false, "35%")]
        [TestCase(2, true, "70%")]
        public void Robbery_chance_is_written_on_the_warning_before_the_click(int guards, bool vault, string odds)
        {
            OpenRobbery();
            for (int i = 0; i < guards; i++) staff.ForceHire(Role.Guard);
            if (vault) AddVault();
            Night();
            Assert.IsNull(events.Try("4.3"));
            string hint = EventTexts.Get("4.3").hint;
            g.SkipNight();
            StringAssert.Contains(odds, hint);
            StringAssert.DoesNotContain("{odds}", hint);
            Assert.LessOrEqual(hint.Length, 60, hint);
        }

        [Test]
        public void A_failed_robbery_without_a_bouncer_names_the_odds_and_the_loss()
        {
            int lost = RobberyThatFails();
            string solved = EventTexts.Get("4.3").solved;
            g.SkipNight();
            StringAssert.Contains("No bouncer", solved);
            StringAssert.Contains("10%", solved);
            StringAssert.Contains(Lang.Money(lost), solved);
        }

        [Test]
        public void A_failed_robbery_with_a_bouncer_names_the_odds_and_the_loss()
        {
            int lost = RobberyThatFails(guards: 1);
            string solved = EventTexts.Get("4.3").solved;
            g.SkipNight();
            StringAssert.Contains("He broke free", solved);
            StringAssert.Contains("35%", solved);
            StringAssert.Contains(Lang.Money(lost), solved);
        }

        [Test]
        public void An_unanswered_robbery_names_the_loss()
        {
            OpenRobbery(); Night();
            Assert.IsNull(events.Try("4.3"));
            int before = g.Cash;
            for (int i = 0; i < 30 && events.Lives.Count > 0; i++) g.Tick(1);
            Assert.IsEmpty(events.Lives);
            int lost = before - g.Cash;
            string missed = EventTexts.Get("4.3").missed;
            g.SkipNight();
            Assert.Greater(lost, 0);
            StringAssert.Contains("Nobody stopped him in time", missed);
            StringAssert.Contains(Lang.Money(lost), missed);
        }

        [Test]
        public void Robbery_texts_return_to_the_shared_words_after_the_night()
        {
            OpenRobbery(); Night(); g.SkipNight(); // önceki testten kalmış yazı varsa tazelensin
            var t = EventTexts.Get("4.3");
            var (hint, solved, missed) = (t.hint, t.solved, t.missed);
            Assert.AreEqual("Robber! {odds} to stop him, or he takes up to {loss}.", hint);

            RobberyThatFails();
            string changedHint = t.hint, changedSolved = t.solved;
            g.SkipNight();
            Assert.AreNotEqual(hint, changedHint);
            Assert.AreNotEqual(solved, changedSolved);
            Assert.AreEqual(hint, t.hint);
            Assert.AreEqual(solved, t.solved);
            Assert.AreEqual(missed, t.missed);

            OpenRobbery(); Night();
            Assert.IsNull(events.Try("4.3"));
            Assert.AreNotEqual(hint, t.hint);
            for (int i = 0; i < 30 && events.Lives.Count > 0; i++) g.Tick(1);
            string changedMissed = t.missed;
            g.SkipNight();
            Assert.AreNotEqual(missed, changedMissed);
            Assert.AreEqual(hint, t.hint);
            Assert.AreEqual(solved, t.solved);
            Assert.AreEqual(missed, t.missed);
        }

        // ---------- 5.5 vergi müfettişi ----------
        [Test]
        public void Tax_inspector_names_the_business_and_not_the_front_room()
        {
            foreach (int tier in new[] { 2, 3 })
                foreach (bool front in new[] { false, true })
                {
                    string[] said = TaxOpenings(tier, front);
                    for (int i = 0; i < 2; i++)
                    {
                        StringAssert.Contains(tier == 2 ? "the books of the nightclub" : "the books of the seaside hotel", said[i].ToLowerInvariant());
                        StringAssert.DoesNotContain("front", said[i].ToLowerInvariant());
                        StringAssert.DoesNotContain("{name}", said[i]);
                    }
                    Assert.AreEqual("A routine visit. I brought my own pencil and plenty of time.", said[2]);
                }
        }

        // ---------- 5.3 baskın söylentisi ----------
        [Test]
        public void Closing_early_on_a_rumour_never_says_half()
        {
            StringAssert.DoesNotContain("half", EventTexts.Get("5.3").Option("close").result.ToLowerInvariant());
            OpenRumour();
            Night();
            g.RoomEmpty = () => false;
            Assert.IsNull(events.Try("5.3"));
            int cash = g.Cash;
            events.Pick("close");
            Assert.AreEqual(Phase.Closing, g.Phase);
            Assert.IsNotNull(events.Card?.result);
            Assert.AreEqual(cash, g.Cash);
            StringAssert.DoesNotContain("half", events.Card.result.ToLowerInvariant());
        }
    }
}
