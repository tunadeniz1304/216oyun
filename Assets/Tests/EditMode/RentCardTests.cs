using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// 2.8 kira kartı: tutmayan teklifin zammı hem seçmeden önce hem sonuçta okunur (#496).
    public class RentCardTests
    {
        World oldWorld; Crowd oldCrowd;
        Game g; Events events; Building building;

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; World.I = oldWorld; Crowd.I = oldCrowd; }

        /// 2. mekânda, daha önce bu kadar zam yapılmış binada kartı açar.
        void Open(int seed = 7, int raises = 0)
        {
            events = new Events(new RentEvent()); building = new Building();
            g = Make.Map(building, new NightShift(), events);
            g.Core.seed = seed;
            g.MoveIn(VenueDefs.Of(2).Make(), 0);
            g.Set(Stat.Cash, 9000, "test"); g.Set(Stat.Reputation, 60, "test");
            for (int i = 0; i < raises; i++) building.Raise();
            Assert.IsNull(events.Try("2.8"));
        }
        string Label(string key) => events.Card.choices.Single(c => c.key == key).label;

        [Test] public void The_buttons_say_the_raise_before_choosing()
        {
            Open();
            Assert.AreEqual("Accept the new rent", Label("accept"));
            Assert.AreEqual("Bargain", Label("haggle"));
            var bargain = events.Card.choices.Find(c => c.key == "haggle");
            Assert.AreEqual(.6f, bargain.chance);
            Assert.AreEqual("Rent +30%", bargain.failNote);
            var offer = events.Card.choices.Find(c => c.key == "buy");
            Assert.AreEqual(-6000, offer.effects[0].amount);
            Assert.AreEqual(.4f, offer.chance.Value, .001f, "itibar 60");
            Assert.AreEqual("Rent +20%", offer.failNote);
            Assert.AreEqual("Offer to buy the building", Label("buy"));
        }

        /// Son zam hakkında da düğmenin ve sonucun dediği kadar artar.
        [Test] public void A_failed_attempt_raises_the_rent_as_much_as_it_says([Values("haggle", "buy")] string key, [Values(0, 1, 2)] int raises)
        {
            int failed = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                Open(seed, raises); string label = events.Card.choices.Single(c => c.key == key).failNote; float before = g.Value(Building.RentTimes);
                events.Pick(key);
                float raise = g.Value(Building.RentTimes) - before;
                if (raise <= 0) { StringAssert.DoesNotContain("more from now on", events.Card.result); continue; }
                failed++;
                string percent = Mathf.RoundToInt(raise * 100) + "%";
                Assert.AreEqual(key == "haggle" ? "30%" : "20%", percent);
                Assert.AreEqual($"{EventTexts.Get("2.8").Option(key).fail} You pay {percent} more from now on.", events.Card.result);
                StringAssert.EndsWith($"Rent +{percent}", label);
            }
            Assert.Greater(failed, 0);
        }

        /// Sınıra gelince kart hiç açılmaz: düğme olmayacak bir zam söylemez.
        [Test] public void At_the_limit_the_card_does_not_open()
        {
            Open(raises: BuildingNumbers.MostRaises - 1); events.Pick("accept"); events.Continue();
            Assert.IsFalse(building.CanRaise); Assert.IsNotNull(events.Try("2.8")); Assert.IsNull(events.Card);
        }
    }
}
