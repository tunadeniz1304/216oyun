using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Ana ekranın sade yazıları (#901): gala kutusunun iki satırı, ipucundaki sayılar ve GOAL DONE kartının yeri.
    public class MainScreenTextTests
    {
        World oldWorld; Crowd oldCrowd; Random.State oldRandom; bool english;
        Game g;
        LateGoals Late => g.Find<LateGoals>();

        [SetUp] public void Up() { (oldWorld, oldCrowd, english, oldRandom) = (World.I, Crowd.I, Lang.English, Random.state); World.I = null; Crowd.I = null; Lang.English = true; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; (World.I, Crowd.I, Lang.English) = (oldWorld, oldCrowd, english); Random.state = oldRandom; }

        void Open(int tier, int games)
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(901);
            Assert.IsNull(g.Find<Moving>().Jump(tier));
            g.Venue.hall.items.RemoveAll(d => HouseEdge.Of(d.type) != null);
            for (int i = 0; i < games; i++) Table(0, 0);
            g.Set(Stat.Cash, 200000, "test"); g.Set(Stat.Reputation, 80, "test"); g.Set(Stat.Trust, 85, "test");
        }
        void Table(float x, float z)
        {
            var d = Catalog.Get("blackjack").NewData(); d.id = g.Venue.hall.nextId++; (d.x, d.z) = (x, z); g.Venue.hall.items.Add(d);
            g.Find<Staff>().Assign(g.Find<Staff>().ForceHire(Role.Dealer), d.id);
        }

        // ---------- gala ----------
        [TestCase(2, false)] [TestCase(3, false)] [TestCase(3, true)]
        public void The_first_line_is_what_you_pay_and_what_comes_back(int tier, bool grand)
        {
            Open(tier, 6); Late.Data.galas = 1;
            string back = Lang.Money(Late.GalaGuests(grand) * LateGoalNumbers.GalaCoverFor(tier, grand));
            Assert.AreEqual($"{Lang.Money(Late.FeeOf(grand))} now, about {back} back at the door", Late.GalaDeal(grand));
            StringAssert.Contains(back, Late.GalaGuess(grand), "ipucundaki tahminle aynı");
        }

        [Test] public void The_second_line_has_no_numbers_and_promises_vips_only_when_they_can_come()
        {
            Open(3, 6);
            Assert.AreEqual("More guests, less heat", Late.GalaPerks(), "VIP odası yok");
            Assert.IsTrue(g.Find<Rooms>().Buy(Rooms.Def(RoomKind.Vip)));
            var at = Rooms.Area(RoomKind.Vip).Value.center;
            Table(at.x, at.y);
            Assert.AreEqual("More guests, more VIPs, less heat", Late.GalaPerks());
            Assert.IsFalse(Late.GalaPerks().Any(char.IsDigit));
        }

        [TestCase(2, false)] [TestCase(3, false)] [TestCase(3, true)]
        public void Every_number_is_in_the_tooltip(int tier, bool grand)
        {
            Open(tier, 6); Late.Data.galas = 1;
            string about = grand ? LateGoals.GrandAbout : tier == 2 ? LateGoals.ClubGalaAbout : LateGoals.GalaAbout;
            if (Late.WhyNotGala(grand) == null) Assert.AreEqual(Late.GalaGuess(grand) + "\n" + about, Late.GalaTip(grand));
            else StringAssert.EndsWith(Late.GalaGuess(grand) + "\n" + about, Late.GalaTip(grand));
            Assert.IsFalse(LangCheck.IsTurkish(Late.GalaTip(grand)));
        }

        [Test] public void The_tooltip_starts_with_the_reason_when_the_gala_is_shut()
        {
            Open(3, 0);
            StringAssert.StartsWith($"Needs {LateGoalNumbers.GalaGames} working games (0 now).\n", Late.GalaTip());
            for (int i = 0; i < LateGoalNumbers.GalaGames; i++) Table(0, 0);
            g.Set(Stat.Cash, 100, "test");
            StringAssert.StartsWith("Not enough cash.\n", Late.GalaTip());
        }

        // ---------- GOAL DONE kartı ----------
        static readonly Rect Boxes = new(930, 104, 330, 200);
        static readonly Vector2 Card = new(330, 90);

        [Test] public void The_card_opens_under_the_goal_box_on_the_right_edge()
        {
            var at = GoalsView.Under(Boxes, Card, 620);
            Assert.IsTrue(at.HasValue);
            Assert.AreEqual(Boxes.xMax, at.Value.x + Card.x, "sağ kenara hizalı");
            Assert.Greater(at.Value.y, Boxes.yMax); Assert.Less(at.Value.y - Boxes.yMax, 20);
        }

        [TestCase(404, false)] // kart tam değerdi
        [TestCase(413, false)]
        [TestCase(414, true)]
        public void The_card_never_reaches_the_shop_or_the_door(float floor, bool fits) => Assert.AreEqual(fits, GoalsView.Under(Boxes, Card, floor).HasValue);
    }
}
