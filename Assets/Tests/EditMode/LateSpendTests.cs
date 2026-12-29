using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Geç oyunun temposu ve harcamaları (#650, #1162): iki basışlı gala ve şarkıcı, boş salonda gala yok, erken açılan küçük ilk hedef, yarı fiyat gala, büyük gala, büyüyen gala kademesi, ucuzlayan salon.
    public class LateSpendTests
    {
        World oldWorld; Crowd oldCrowd; UnityEngine.Random.State oldRandom; bool english;
        Game g;
        Goals Goals => g.Find<Goals>();
        LateGoals Late => g.Find<LateGoals>();
        StarNight Star => g.Find<StarNight>();

        [SetUp] public void Up() { (oldWorld, oldCrowd, english) = (World.I, Crowd.I, Lang.English); oldRandom = UnityEngine.Random.state; World.I = null; Crowd.I = null; Lang.English = true; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; (World.I, Crowd.I, Lang.English) = (oldWorld, oldCrowd, english); UnityEngine.Random.state = oldRandom; }

        void Open(int tier = 3, int games = 6, bool rooms = false)
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(650);
            Assert.IsNull(g.Find<Moving>().Jump(tier));
            g.Find<CarRaffle>().Data.asked = true; // araba çekilişinin kartı sabahı kapatmasın (#987)
            g.Venue.hall.items.RemoveAll(d => HouseEdge.Of(d.type) != null); // yalnız burada konan oyunlar
            if (rooms) { g.Find<Renovation>().DoAll(); g.Find<Rooms>().OpenAll(); }
            for (int i = 0; i < games; i++) AddGame();
            g.Find<Shop>().Settle();
            g.Set(Stat.Cash, 200000, "test"); g.Set(Stat.Reputation, 80, "test"); g.Set(Stat.Trust, 85, "test");
        }
        ItemData AddGame(bool dealer = true)
        {
            var d = Catalog.Get("roulette").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d);
            if (dealer) g.Find<Staff>().Assign(g.Find<Staff>().ForceHire(Role.Dealer), d.id);
            return d;
        }
        void Night(float heat = 0)
        {
            var e = g.Find<Events>();
            void Answer() { for (int i = 0; i < 20 && e.Card != null; i++) { if (e.Card.result == null && e.Card.choices.Find(c => c.why == null) is { } c) e.Pick(c.key); e.Continue(); } }
            Answer();
            g.Set(Stat.Heat, heat, "test");
            Assert.IsNull(g.WhyClosed());
            for (int i = 0; i < 50 && !g.SkipNight(); i++) Answer();
            Assert.AreEqual(Phase.Report, g.Phase);
        }
        void Reload() { var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); g = Game.Open(Game.FindSystems()); g.Load(file); }
        float Line(Stat s, string why) => g.Report.lines.Where(l => l.stat == s && l.why == why).Sum(l => l.amount);

        // ---------- iki basış ----------
        [TestCase(false)] [TestCase(true)] public void The_gala_asks_first_and_cancel_is_one_press(bool grand)
        {
            Open(); Late.Data.galas = 1;
            int cash = g.Cash;
            Assert.IsFalse(Late.PressGala(grand));
            Assert.IsTrue(Late.GalaAsked(grand)); Assert.IsFalse(Late.GalaAsked(!grand));
            Assert.IsFalse(Late.GalaBooked); Assert.AreEqual(cash, g.Cash);

            Assert.IsFalse(Late.PressGala(!grand), "öteki gala kendi sorusunu sorar");
            Assert.IsFalse(Late.GalaBooked);
            Assert.IsFalse(Late.PressGala(grand));

            Assert.IsTrue(Late.PressGala(grand));
            Assert.AreEqual(cash - Late.FeeOf(grand), g.Cash); Assert.AreEqual(grand, Late.Data.galaGrand);
            Assert.IsTrue(Late.CancelGala()); Assert.AreEqual(cash, g.Cash);
            Assert.IsFalse(Late.GalaAsked(grand), "iptalden sonra yeniden sorar");
        }

        [Test] public void The_question_is_forgotten_when_the_day_or_the_cash_is_gone()
        {
            Open();
            Late.PressGala(); g.Set(Stat.Cash, 10, "test");
            Assert.IsFalse(Late.GalaAsked()); Assert.IsFalse(Late.PressGala()); Assert.AreEqual(10, g.Cash);
            g.Set(Stat.Cash, 200000, "test");
            Assert.IsFalse(Late.PressGala()); Assert.IsTrue(Late.GalaAsked());
            Night(); g.NextDay();
            Assert.IsFalse(Late.GalaAsked()); Assert.IsFalse(Late.PressGala(), "ertesi gün ilk basış yine sorar");
        }

        static void Press(VisualElement b) => ((Action)b.userData)();
        [Test] public void The_star_asks_first_and_cancel_is_one_press()
        {
            Open(rooms: true);
            var panel = g.Find<StaffPanel>();
            typeof(StaffPanel).GetField("role", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(panel, Role.Singer);
            var ui = panel.DrawForTest(hire: true);
            VisualElement Book() => ui.Q(className: "book");
            string Text() => Book().Q<Label>().text;
            int cash = g.Cash;
            Assert.AreEqual("Book for tonight", Text());
            Press(Book());
            Assert.IsFalse(Star.Booked); Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual("Sure? Book for $30,000", Text()); Assert.IsTrue(Book().ClassListContains("ask"));
            Press(Book());
            Assert.IsTrue(Star.Booked); Assert.AreEqual(cash - StarNumbers.Fee, g.Cash);
            Assert.AreEqual("Cancel", Text());
            Press(Book());
            Assert.IsFalse(Star.Booked); Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual("Book for tonight", Text());
        }

        // ---------- boş salon ve tahmin ----------
        [Test] public void The_gala_waits_until_enough_games_are_open()
        {
            Open(games: 0);
            Assert.AreEqual($"Needs {LateGoalNumbers.GalaGames} working games (0 now)", Late.WhyNotGala());
            Assert.IsFalse(Late.PressGala()); Assert.IsFalse(Late.BookGala()); Assert.AreEqual(200000, g.Cash);

            for (int i = 0; i < LateGoalNumbers.GalaGames - 1; i++) AddGame();
            var last = AddGame(dealer: false);
            Assert.AreEqual($"Needs {LateGoalNumbers.GalaGames} working games ({LateGoalNumbers.GalaGames - 1} now)", Late.WhyNotGala(), "krupiyesiz masa çalışmaz");
            g.Find<Staff>().Assign(g.Find<Staff>().ForceHire(Role.Dealer), last.id);
            Assert.IsNull(Late.WhyNotGala());
        }

        [TestCase(2, false)] [TestCase(3, false)] [TestCase(3, true)] public void The_guess_is_close_to_what_the_door_takes(int tier, bool grand)
        {
            Open(tier); if (tier == 2) Goals.Force(VenueDefs.FiveQuietNights); Late.Data.galas = 1;
            var before = JsonUtility.ToJson(Late.Data);
            int guests = Late.GalaGuests(grand);
            Assert.AreEqual(before, JsonUtility.ToJson(Late.Data), "tahmin kaydı değiştirmez");
            Assert.AreEqual($"About {guests} guests pay {Lang.Money(guests * LateGoalNumbers.GalaCoverFor(tier, grand))}.", Late.GalaGuess(grand));
            Assert.IsTrue(Late.BookGala(grand), Late.WhyNotGala(grand));
            Night();
            float door = Line(Stat.Cash, LateGoals.GalaCoverName);
            Assert.AreEqual(guests * LateGoalNumbers.GalaCoverFor(tier, grand), door, door * .2f);
        }

        // ---------- ilk hedef ----------
        [Test] public void The_casino_chain_opens_three_nights_after_moving_in()
        {
            Open();
            g.Venue.moved = g.Core.night = 38;
            Assert.IsFalse(Late.Active);
            g.Core.night = 38 + LateGoalNumbers.SettleNights - 1; Assert.IsFalse(Late.Active);
            g.Core.night++; Assert.IsTrue(Late.Active);
        }

        /// Borçsuz temkinli oyuncu 3. mekâna ortanca 42. gecede geçer, gecelik kârı 4.641 dolar (docs/DENGE.md).
        [Test] public void A_poor_casino_gets_its_first_rewards_in_a_few_nights()
        {
            const int poor = 4641, moved = 42;
            int step = 0, earned = 0, first = 0;
            for (int night = moved + LateGoalNumbers.SettleNights; night <= Tuning.Nights; night++)
            {
                if ((earned += poor) < LateGoalNumbers.Target(step)) continue;
                if (step++ == 0) first = night;
                earned = 0;
            }
            Assert.LessOrEqual(first - moved, 5, "ilk ödül"); Assert.GreaterOrEqual(step, 4);
        }

        [Test] public void The_first_casino_reward_halves_the_next_gala_once()
        {
            Open(); Goals.Reach(Goals.NumberOne);
            StringAssert.Contains("next gala at half price", Late.Current.reward);
            Assert.AreEqual(LateGoalNumbers.GalaFee, Late.GalaFee);
            Assert.IsTrue(Late.ForceStep());
            StringAssert.DoesNotContain("half price", Late.Current.reward);
            Reload();
            Assert.AreEqual(LateGoalNumbers.GalaFee / 2, Late.GalaFee);
            Assert.AreEqual(LateGoalNumbers.GrandFee, Late.FeeOf(true), "büyük gala ucuzlamaz");

            int cash = g.Cash;
            Assert.IsTrue(Late.BookGala()); Assert.AreEqual(cash - LateGoalNumbers.GalaFee / 2, g.Cash);
            Assert.IsTrue(Late.CancelGala()); Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(LateGoalNumbers.GalaFee / 2, Late.GalaFee, "iptal hakkı geri verir");
            Assert.IsTrue(Late.BookGala());
            Night();
            Assert.AreEqual(LateGoalNumbers.GalaFee, Late.GalaFee); Assert.AreEqual(1, Late.Data.galas);
        }

        // ---------- büyük gala ----------
        [Test] public void The_grand_gala_comes_after_a_gala_and_can_be_repeated()
        {
            Open();
            Assert.IsFalse(Late.SellsGrand); Assert.AreEqual("Host a gala first", Late.WhyNotGala(true)); Assert.IsFalse(Late.BookGala(true));
            Assert.IsTrue(Late.BookGala()); Night(); g.NextDay();
            Assert.IsTrue(Late.SellsGrand);
            for (int i = 0; i < 2; i++)
            {
                g.Core.night += LateGoalNumbers.GalaRest; g.Set(Stat.Cash, 200000, "test");
                float demand = g.Value(Mod.Demand), heat = g.Value(Mod.HeatGain), vips = g.Value(VipRoom.Guests);
                Assert.IsTrue(Late.BookGala(true), Late.WhyNotGala(true));
                Assert.AreEqual(200000 - LateGoalNumbers.GrandFee, g.Cash); Assert.AreEqual(LateGoals.GrandName, Late.GalaTitle);
                Assert.AreEqual(demand * LateGoalNumbers.GrandDemand, g.Value(Mod.Demand), .01f);
                Assert.AreEqual(heat * LateGoalNumbers.GrandHeatTimes, g.Value(Mod.HeatGain), .01f);
                Assert.AreEqual(vips + LateGoalNumbers.GrandVips, g.Value(VipRoom.Guests), .01f);
                Reload(); Assert.IsTrue(Late.GalaBooked && Late.Data.galaGrand);
                Night(heat: 40);
                Assert.AreEqual(g.Find<NightShift>().Sim.Guests.Count * LateGoalNumbers.GrandCover, Line(Stat.Cash, LateGoals.GalaCoverName), .01f);
                Assert.AreEqual(-LateGoalNumbers.GrandHeatDrop, Line(Stat.Heat, LateGoals.GalaName), .01f);
                Assert.IsTrue(g.Report.good.Any(x => x.StartsWith(LateGoals.GrandName)));
                Assert.AreEqual(i + 2, Late.Data.galas);
                g.NextDay();
            }
        }

        [Test] public void The_club_has_no_grand_gala_and_no_half_price()
        {
            Open(2); Goals.Force(VenueDefs.FiveQuietNights); Late.Data.galas = 1; Late.Data.galaHalf = true;
            Assert.IsFalse(Late.SellsGrand); Assert.IsFalse(Late.BookGala(true));
            Assert.AreEqual(LateGoalNumbers.ClubGalaFee, Late.GalaFee);
        }

        [Test] public void The_grand_text_says_its_numbers()
        {
            foreach (var part in new[] { "$200", "+50% guests", "VIPs need a VIP room", "Reputation +10", "Heat −20", "Heat gain −50%" }) StringAssert.Contains(part, LateGoals.GrandAbout);
            Assert.IsFalse(LangCheck.IsTurkish(LateGoals.GrandAbout));
        }

        // ---------- kademeli gala (#1162) ----------
        [TestCase(0, 0)] [TestCase(1, 0)] [TestCase(2, 0)] [TestCase(3, 1)] [TestCase(4, 1)]
        [TestCase(5, 2)] [TestCase(6, 2)] [TestCase(11, LateGoalNumbers.GalaMaxLevel)] [TestCase(40, LateGoalNumbers.GalaMaxLevel)]
        public void Casino_galas_raise_the_gala_scale_up_to_the_cap(int galas, int level)
        {
            Assert.AreEqual(level, LateGoalNumbers.GalaLevel(galas));
            Assert.AreEqual(level, LateGoalNumbers.GalaLevel(LateGoalNumbers.GalasForLevel(level)));
        }

        [Test]
        public void The_fourth_casino_gala_costs_more_and_brings_more()
        {
            Open();
            Assert.AreEqual(0, Late.Data.galas);
            Assert.AreEqual(LateGoalNumbers.GalaFee, Late.FeeOf(false));
            Assert.AreEqual(LateGoalNumbers.GrandFee, Late.FeeOf(true));

            Late.Data.galas = 3;
            Assert.AreEqual(1, Late.GalaLevel);
            Assert.AreEqual(LateGoalNumbers.GalaFee + LateGoalNumbers.GalaFeeStep, Late.FeeOf(false));
            Assert.AreEqual(LateGoalNumbers.GrandFee + LateGoalNumbers.GrandFeeStep, Late.FeeOf(true));
            Assert.AreEqual(LateGoalNumbers.GrandCover + LateGoalNumbers.GrandCoverStep, LateGoalNumbers.GalaCoverFor(3, true, 1));

            string grand = Late.GalaTip(true);
            StringAssert.EndsWith(LateGoals.GrandAboutAt(1), grand);
            StringAssert.Contains("$300 entry", grand);
            StringAssert.Contains("+60% guests", grand);
            StringAssert.Contains("Reputation +12", grand);
            StringAssert.Contains("Heat −25", grand);
            StringAssert.StartsWith(LateGoals.GrandNameAt(1) + ":", Late.GalaDeal(true));
            StringAssert.Contains("$125,000 now", Late.GalaDeal(true));
            Assert.IsFalse(LangCheck.IsTurkish(grand));

            StringAssert.Contains("$150 entry", Late.GalaAboutText);
            StringAssert.Contains("+40% guests", Late.GalaAboutText);
            StringAssert.Contains("Appeal +12", Late.GalaAboutText);
            StringAssert.Contains("Reputation +7", Late.GalaAboutText);
            StringAssert.Contains("Heat −10", Late.GalaAboutText);
            Assert.IsFalse(LangCheck.IsTurkish(Late.GalaAboutText));
            StringAssert.StartsWith(LateGoals.GalaNameAt(1) + ":", Late.GalaDeal());
        }

        [Test]
        public void A_scaled_grand_gala_charges_its_fee_and_pays_scaled_perks()
        {
            Open(); Late.Data.galas = 3;
            float demand = g.Value(Mod.Demand), heat = g.Value(Mod.HeatGain), vips = g.Value(VipRoom.Guests);
            int cash = g.Cash;
            Assert.IsTrue(Late.BookGala(true), Late.WhyNotGala(true));
            Assert.AreEqual(LateGoals.GrandNameAt(1), Late.GalaTitle);
            Assert.AreEqual(cash - (LateGoalNumbers.GrandFee + LateGoalNumbers.GrandFeeStep), g.Cash);
            Assert.AreEqual(demand * (LateGoalNumbers.GrandDemand + LateGoalNumbers.GrandDemandStep), g.Value(Mod.Demand), .01f);
            Assert.AreEqual(vips + LateGoalNumbers.GrandVips + LateGoalNumbers.GrandVipsStep, g.Value(VipRoom.Guests), .01f);
            Assert.AreEqual(heat * LateGoalNumbers.GrandHeatTimes, g.Value(Mod.HeatGain), .01f);

            Reload();
            Assert.AreEqual(3, Late.Data.galas); Assert.AreEqual(1, Late.GalaLevel);
            Assert.AreEqual(LateGoalNumbers.GrandFee + LateGoalNumbers.GrandFeeStep, Late.FeeOf(true));
            Assert.IsTrue(Late.GalaBooked);

            Night(heat: 40);
            Assert.AreEqual(g.Find<NightShift>().Sim.Guests.Count * (LateGoalNumbers.GrandCover + LateGoalNumbers.GrandCoverStep),
                Line(Stat.Cash, LateGoals.GalaCoverName), .01f);
            Assert.AreEqual(LateGoalNumbers.GrandReputation + LateGoalNumbers.GrandReputationStep, Line(Stat.Reputation, LateGoals.GalaName), .01f);
            Assert.AreEqual(-(LateGoalNumbers.GrandHeatDrop + LateGoalNumbers.GrandHeatDropStep), Line(Stat.Heat, LateGoals.GalaName), .01f);
            Assert.IsTrue(g.Report.good.Any(x => x.StartsWith(LateGoals.GrandNameAt(1))));
            Assert.AreEqual(4, Late.Data.galas);
            Assert.AreEqual(1, Late.GalaLevel, "dördüncü gala da ikinci kademede");
        }

        [Test]
        public void A_scaled_gala_half_price_and_cancel_follow_the_new_fee()
        {
            Open(); Late.Data.galas = 5;
            Assert.AreEqual(2, Late.GalaLevel);
            Assert.AreEqual(LateGoalNumbers.GalaFee + 2 * LateGoalNumbers.GalaFeeStep, Late.FeeOf(false));
            Assert.AreEqual(LateGoalNumbers.GrandFee + 2 * LateGoalNumbers.GrandFeeStep, Late.FeeOf(true));

            Late.Data.galaHalf = true;
            int half = Late.FeeOf(false);
            Assert.AreEqual((LateGoalNumbers.GalaFee + 2 * LateGoalNumbers.GalaFeeStep) / 2, half, "yarı fiyat yeni tam ücretin yarısı");
            int cash = g.Cash;
            Assert.IsTrue(Late.BookGala(), Late.WhyNotGala());
            Assert.AreEqual(cash - half, g.Cash);
            Assert.IsFalse(Late.HalfPrice);
            Assert.IsTrue(Late.CancelGala());
            Assert.AreEqual(cash, g.Cash);
            Assert.IsTrue(Late.Data.galaHalf, "iptal yarı fiyat hakkını geri verir");
            Assert.IsTrue(Late.BookGala(), Late.WhyNotGala());
            Night();
            Assert.AreEqual(6, Late.Data.galas);
            Assert.AreEqual(2, Late.GalaLevel);
            Assert.AreEqual(LateGoalNumbers.GalaFee + 2 * LateGoalNumbers.GalaFeeStep, Late.FeeOf(false));
            Assert.IsFalse(Late.Data.galaHalf);
        }

        [Test]
        public void The_scale_stops_at_the_top()
        {
            Open(); Late.Data.galas = 99;
            Assert.AreEqual(LateGoalNumbers.GalaMaxLevel, Late.GalaLevel);
            Assert.AreEqual(LateGoalNumbers.GalaFee + LateGoalNumbers.GalaMaxLevel * LateGoalNumbers.GalaFeeStep, Late.FeeOf(false));
            Assert.AreEqual(LateGoalNumbers.GrandFee + LateGoalNumbers.GalaMaxLevel * LateGoalNumbers.GrandFeeStep, Late.FeeOf(true));
            Assert.AreEqual(LateGoalNumbers.GrandCover + LateGoalNumbers.GalaMaxLevel * LateGoalNumbers.GrandCoverStep,
                LateGoalNumbers.GalaCoverFor(3, true, LateGoalNumbers.GalaMaxLevel));
            Assert.Less(Late.FeeOf(true), 400000);
        }

        [Test]
        public void The_club_gala_ignores_casino_galas()
        {
            Open(2); Goals.Force(VenueDefs.FiveQuietNights); Late.Data.galas = 11;
            Assert.AreEqual(LateGoalNumbers.ClubGalaFee, Late.FeeOf(false));
            Assert.AreEqual(LateGoals.ClubGalaAbout, Late.GalaAboutText);
        }

        // ---------- geniş salon ----------
        /// Dengeli oyuncunun son kasası ortanca 72.534 dolar (docs/DENGE.md, #612).
        [Test] public void The_wider_hall_fits_the_usual_purse() { Assert.That(Rooms.WiderPrice, Is.InRange(60000, 65000)); Assert.Less(Rooms.WiderPrice, 72534); }
    }
}
