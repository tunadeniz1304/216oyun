using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class StoryArcEventsTests
    {
        Game g;
        Events events;
        StoryArcs story;
        Staff staff;
        Police police;
        Debt debt;
        NightShift shift;

        [TearDown]
        public void Down()
        {
            Rain.Force = null;
            Sim.Hold = false;
            Game.Close();
        }

        void SetupNight(int night = 4, int cash = 1500, Sky sky = Sky.Rain)
        {
            Rain.Force = sky;
            story = new StoryArcs();
            staff = new Staff();
            police = new Police();
            debt = new Debt();
            shift = new NightShift();
            events = new Events(new WetSailorEvent(), new StaffDebtorsEvent(), new LastChanceWhaleEvent(), new SmugglerOfferEvent(), new RaidEvent());
            g = Make.Map(events, story, staff, police, debt, shift, new CareerBook(), new SecretExit(), new Goals());
            g.Core.night = night;
            g.MoveIn(Make.Room(1), 0);
            g.RoomEmpty = () => false;

            var table = Catalog.Get("hilo").NewData();
            table.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(table);
            var dealer = staff.All.FirstOrDefault(w => w.Role == Role.Dealer) ?? staff.ForceHire(Role.Dealer);
            staff.Assign(dealer, table.id);

            g.Set(Stat.Cash, cash, "test");
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            shift.Sim.Bring(GuestType.Local, 1);
        }

        [Test]
        public void Sailor_given_coffee_on_rainy_early_night_delays_raid_after_15_nights()
        {
            SetupNight(night: 4, cash: 500, sky: Sky.Rain);
            Assert.IsTrue(events.Find("11.1").CanHappen());
            Assert.IsTrue(events.Open("11.1"));
            events.Pick("coffee");
            events.Continue();

            Assert.AreEqual(490, g.Cash);
            Assert.AreEqual("coffee", story.Data.sailorChoice);
            Assert.AreEqual(19, story.Data.sailorDueNight);
            Assert.IsFalse(story.SailorRescueReady);

            // 15 gece sonra baskın geldiğinde erteler
            g.Core.night = 19;
            Assert.IsTrue(story.SailorRescueReady);
            g.Set(Stat.Heat, 95, "test");
            police.Force();
            g.Tick(0.1f);

            Assert.IsFalse(police.Raiding);
            Assert.IsNull(events.Card);
            Assert.IsTrue(story.Data.sailorHelped);
            Assert.IsTrue(g.Core.today.good.Any(s => s.Contains("delayed the police raid")));
        }

        [Test]
        public void Sailor_backdoor_opens_when_raid_card_is_forced()
        {
            SetupNight(night: 4, cash: 500, sky: Sky.Rain);
            Assert.IsTrue(events.Open("11.1"));
            events.Pick("coffee");
            events.Continue();

            g.Core.night = 19;
            Assert.IsFalse(police.HasDoor);
            Assert.IsTrue(events.Open("5.4"));
            var backdoor = events.Card.choices.Find(c => c.key == "backdoor");
            Assert.IsNull(backdoor.why);
            Assert.AreEqual(1f, backdoor.chance);
            events.Pick("backdoor");
            Assert.AreEqual(Outcome.Done, events.Card.outcome);
            Assert.IsTrue(story.Data.sailorHelped);
        }

        [Test]
        public void Sailor_turned_away_does_not_help_later()
        {
            SetupNight(night: 4, cash: 500, sky: Sky.Rain);
            Assert.IsTrue(events.Open("11.1"));
            events.Pick("turnaway");
            events.Continue();

            g.Core.night = 19;
            Assert.IsFalse(story.SailorRescueReady);
            Assert.IsFalse(story.TrySailorDelayRaid());
        }

        [Test]
        public void Staff_debtors_protect_raises_loyalty_and_fire_lowers_team_loyalty()
        {
            SetupNight(night: 5, cash: 1000);
            var w1 = staff.ForceHire(Role.Waiter);
            var w2 = staff.ForceHire(Role.Guard);
            foreach (var w in staff.All) w.loyalty = 3;

            Assert.IsTrue(events.Open("11.2"));
            events.Pick("protect");
            events.Continue();
            Assert.Less(g.Cash, 1000);
            Assert.IsTrue(staff.All.Any(w => w.loyalty == 5));

            // Kovma seçeneği ekibin kalanının sadakatini düşürür
            foreach (var w in staff.All) w.loyalty = 3;
            int beforeCount = staff.All.Count;
            Assert.IsTrue(events.Open("11.2"));
            events.Pick("fire");
            events.Continue();
            Assert.AreEqual(beforeCount - 1, staff.All.Count);
            Assert.IsTrue(staff.All.All(w => w.loyalty == 2));
        }

        [Test]
        public void Last_chance_whale_arrives_when_cash_is_under_200()
        {
            SetupNight(night: 6, cash: 150);
            Assert.IsTrue(events.Find("11.3").CanHappen());
            int beforeGuests = shift.Sim.Guests.Count;

            Assert.IsTrue(events.Open("11.3"));
            events.Pick("welcome");
            events.Continue();

            Assert.AreEqual(beforeGuests + 1, shift.Sim.Guests.Count);
            var whale = shift.Sim.Guests[^1];
            Assert.GreaterOrEqual(whale.bet, StoryArcTuning.LastChanceBet[0]);
            Assert.GreaterOrEqual(whale.pocket, StoryArcTuning.LastChancePocket[0]);
        }

        [Test]
        public void Smuggler_accept_clears_debt_adds_cash_heat_and_permanently_reduces_demand()
        {
            SetupNight(night: 6, cash: 300);
            debt.BorrowTonight(500);
            Assert.Greater(debt.Of(Lender.Shark).left, 0);

            Assert.IsTrue(events.Find("11.4").CanHappen());
            Assert.IsTrue(events.Open("11.4"));
            events.Pick("accept");
            events.Continue();

            Assert.AreEqual(2300, g.Cash);
            Assert.AreEqual(0, debt.Of(Lender.Shark).left);
            Assert.AreEqual(0, debt.Of(Lender.Bank).left);
            Assert.GreaterOrEqual(g.Get(Stat.Heat), StoryArcTuning.SmugglerHeat);
            Assert.IsTrue(story.Data.smugglerAccepted);
            Assert.Less(g.Value(Mod.Demand), 1f);
            Assert.Greater(g.Value(Mod.HeatGain), 1f);
        }

        [Test]
        public void Smuggler_refuse_reduces_demand_for_next_week()
        {
            SetupNight(night: 6, cash: 300);
            Assert.IsTrue(events.Open("11.4"));
            events.Pick("refuse");
            events.Continue();

            Assert.AreEqual(6 + StoryArcTuning.SmugglerHarassNights + 1, story.Data.smugglerHarassUntil);
            Assert.Less(g.Value(Mod.Demand), 1f);

            g.Core.night = story.Data.smugglerHarassUntil;
            Assert.AreEqual(1f, g.Value(Mod.Demand), 0.001f);
        }

        [Test]
        public void Story_arcs_save_and_load_preserves_state()
        {
            SetupNight(night: 4, cash: 500, sky: Sky.Rain);
            Assert.IsTrue(events.Open("11.1"));
            events.Pick("coffee");
            events.Continue();

            string json = story.SaveJson();
            var loaded = new StoryArcs();
            loaded.LoadJson(json);

            Assert.AreEqual("coffee", loaded.Data.sailorChoice);
            Assert.AreEqual(19, loaded.Data.sailorDueNight);
            Assert.IsFalse(loaded.Data.sailorHelped);
        }
    }
}
