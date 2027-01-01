using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Risk ve olay kartları dengesi (#742): kara para, soygun sınırı, bayram, taksit, otel ve mekâna göre bedeller.
    public class RiskBalanceTests
    {
        Game g; Events events; Staff staff;

        void Open(int tier, int cash, params GameEvent[] cards)
        {
            GameMode.OldMenu = false; Game.Close(); Sim.Hold = false;
            events = new Events(cards); staff = new Staff();
            g = Make.Map(events, staff, new Debt(), new Police(), new CityNights(), new CoffeeHouse(), new Rivals(), new SpecialGuests());
            g.Core.seed = 742; g.MoveIn(Make.Room(tier), 0); g.Core.night = 10; g.Set(Stat.Cash, cash, "test");
        }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }
        Choice Option(string key) => events.Card.choices.Single(c => c.key == key);
        void Answer(string key) { events.Pick(key); events.Continue(); }

        // ---------- 7.3 kara para ----------
        [TestCase(50, 0)] [TestCase(80, 0)] [TestCase(84, 1)] [TestCase(92, 3)] [TestCase(100, 5)]
        public void Heat_that_does_not_fit_costs_reputation(float heat, int shame)
        {
            Open(3, 5000, new DirtyMoneyEvent());
            g.Set(Stat.Heat, heat, "test"); g.Set(Stat.Reputation, 60, "test");
            Assert.IsNull(events.Try("7.3"));
            Assert.AreEqual(shame > 0, Option("accept").note?.Contains("police") == true, "bedel seçmeden önce yazar");
            Answer("accept");
            Assert.AreEqual(60 - shame, g.Get(Stat.Reputation)); Assert.AreEqual(UnityEngine.Mathf.Min(100, heat + DebtNumbers.DirtyHeat), g.Get(Stat.Heat));
        }

        [Test] public void Dirty_money_never_pays_for_a_bribe()
        {
            for (int tier = 2; tier <= 3; tier++) Assert.Less(StaffEventTuning.ByTier(DebtNumbers.Dirty, tier), PoliceNumbers.Bribe(tier, 0), $"{tier}. mekân");
        }

        [Test] public void Dirty_money_matches_kararlar()
        {
            Assert.AreEqual(1500, StaffEventTuning.ByTier(DebtNumbers.Dirty, 2));
            Assert.AreEqual(3500, StaffEventTuning.ByTier(DebtNumbers.Dirty, 3));
        }

        [Test] public void Menu_hall_uses_latest_save_venue()
        {
            Assert.IsNull(GameRunner.MenuHall(new SlotInfo[0]));
            var backRoom = new LayoutData();
            var slot = new SlotInfo
            {
                slot = 1,
                file = new SaveFile
                {
                    version = 1,
                    core = new CoreData
                    {
                        autoSavedAt = "2027-01-01 10:00",
                        venue = new VenueData { tier = 1, name = "Back room", hall = backRoom }
                    }
                }
            };
            Assert.AreSame(backRoom, GameRunner.MenuHall(new[] { slot }));
        }

        // ---------- 4.3 soygun ----------
        [TestCase(1, 2000, 600)] [TestCase(1, 50000, 2500)] [TestCase(2, 100000, 12500)] [TestCase(3, 60000, 18000)] [TestCase(3, 400000, 57000)]
        public void A_robber_can_only_carry_so_much(int tier, int cash, int loss)
        {
            Assert.AreEqual(loss, PoliceNumbers.RobberyLoss(tier, cash, false));
            Assert.AreEqual(loss / 2, PoliceNumbers.RobberyLoss(tier, cash, true), "çelik kasa sınırı da yarıya indirir");
            Open(tier, cash, new RobberyEvent());
            Assert.AreEqual(loss, RobberyEvent.LossOf(g));
        }

        // ---------- taşınma ----------
        [Test] public void Moving_says_what_is_left_and_what_a_bribe_costs()
        {
            Open(1, 0); var club = VenueDefs.Of(2);
            g.Set(Stat.Cash, club.price + 500, "test"); g.Set(Stat.Heat, 40, "test");
            Assert.AreEqual($"After moving you will have $500. A raid bribe there costs {Lang.Money(PoliceNumbers.Bribe(2, 20))}.", MoveNumbers.BribeLine(g, club));
            Assert.IsTrue(MoveNumbers.BribeShort(g, club));
            g.Set(Stat.Cash, club.price + 50000, "test"); Assert.IsFalse(MoveNumbers.BribeShort(g, club));
        }

        // ---------- 9.4 bayram ----------
        [Test] public void Unpaid_staff_work_slower_for_one_night()
        {
            Open(2, 50000, new HolidayEvent()); staff.ForceHire(Role.Guard);
            g.Set(Stat.Reputation, 50, "test"); float drinks = g.Value(Mod.DrinkIncome);
            Assert.IsNull(events.Try("9.4")); StringAssert.Contains("15%", Option("refuse").note);
            Answer("refuse");
            Assert.AreEqual(drinks * CityTuning.RefusedDrinks, g.Value(Mod.DrinkIncome), .001f);
            Assert.AreEqual(50 - CityTuning.RefusedReputation, g.Get(Stat.Reputation));
            g.Core.night++; Assert.AreEqual(drinks, g.Value(Mod.DrinkIncome), .001f);
        }

        [Test] public void Paid_staff_work_as_usual()
        {
            Open(2, 50000, new HolidayEvent()); staff.ForceHire(Role.Guard); float drinks = g.Value(Mod.DrinkIncome), fame = g.Get(Stat.Reputation);
            Assert.IsNull(events.Try("9.4")); Answer("pay");
            Assert.AreEqual((drinks, fame), (g.Value(Mod.DrinkIncome), g.Get(Stat.Reputation)));
        }

        // ---------- 6.4 taksit ----------
        [Test] public void Instalments_keep_a_little_of_your_good_name()
        {
            Open(2, 2500, new EmptySafeEvent()); g.Set(Stat.Reputation, 50, "test"); g.Set(Stat.Trust, 50, "test");
            Assert.IsNull(events.Try("6.4")); Answer("instalments");
            Assert.AreEqual((50f + SpecialTuning.PartsTrust, 50f + SpecialTuning.PartsReputation), (g.Get(Stat.Trust), g.Get(Stat.Reputation)));
            Assert.Less(SpecialTuning.PartsTrust, SpecialTuning.PaidTrust); Assert.Less(SpecialTuning.PartsReputation, SpecialTuning.PaidReputation);
        }

        // ---------- 9.6 otel ----------
        [Test] public void The_shuttle_costs_more_when_it_carries_more()
        {
            Assert.AreEqual(CityTuning.Shuttle, CityNights.ShuttleBill(0));
            Assert.AreEqual(CityTuning.Shuttle + 8 * CityTuning.ShuttleSeat, CityNights.ShuttleBill(18), "18 turistin 8'ini servis getirir");
            Assert.AreEqual(CityTuning.Shuttle, CityNights.ShuttleBill(null));
        }

        // ---------- mekâna göre bedel ----------
        [TestCase(1, 150, 450)] [TestCase(2, 550, 2200)] [TestCase(3, 2000, 10000)]
        public void The_old_story_keeps_its_worth_in_every_venue(int tier, int frame, int paper)
        {
            Open(tier, 20000, new OldPhotoEvent(), new OldPaperEvent());
            Assert.IsNull(events.Try("10.1")); Answer("sell"); Assert.AreEqual(20000 + frame, g.Cash);
            Assert.IsNull(events.Try("10.3")); StringAssert.Contains(Lang.Money(paper), events.Card.line); Assert.AreEqual(paper, Option("give").cost);
            Answer("frame"); Assert.AreEqual(20000 + frame - paper, g.Cash);
        }

        // ---------- tema ----------
        [Test] public void The_harbour_rival_pours_no_tea_against_a_nightclub()
        {
            Open(2, 5000, new FreeTeaEvent()); var card = (CardEvent)events.Find("8.5");
            for (int times = 0; times < 4; times++) { StringAssert.DoesNotContain("tea", card.Intro(times)); StringAssert.DoesNotContain("ettle", card.Intro(times)); }
            StringAssert.DoesNotContain("tea", card.Text.title);
        }
    }
}
