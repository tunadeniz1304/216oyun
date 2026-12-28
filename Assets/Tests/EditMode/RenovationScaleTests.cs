using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Mekânla büyüyen tadilat bedeli, haritadaki oda sayısı ve Security'nin açıklaması (#599).
    public class RenovationScaleTests
    {
        [TearDown] public void Down() => Game.Close();

        /// docs/DENGE.md (#562) dengeli bot gecelik kârı (1., 2. ve 3. mekân).
        static readonly float[] NightlyProfit = { 603f, 3034f, 10242f };

        static Game At(int tier, params GameSystem[] more)
        {
            var g = Make.Map(more); g.MoveIn(VenueDefs.Of(tier).Make(), 0); g.Set(Stat.Cash, 100000, "test"); return g;
        }

        [Test] public void The_first_venue_keeps_its_prices()
        {
            CollectionAssert.AreEqual(new[] { 300, 400, 600, 500, 200 }, VenueNumbers.Renovations.Select(r => VenueNumbers.RenovationPrice(r, 1)));
        }

        [Test] public void Renovations_cost_about_the_same_nights_in_every_venue([Values(1, 2, 3)] int tier)
        {
            float nights = VenueNumbers.Renovations.Sum(r => VenueNumbers.RenovationPrice(r, tier)) / NightlyProfit[tier - 1];
            TestContext.Out.WriteLine($"Tadilat T{tier}: {nights:0.0} gece"); Assert.That(nights, Is.InRange(1.5f, 3.5f));
        }

        [Test] public void The_till_pays_the_price_of_this_venue([Values(1, 2, 3)] int tier)
        {
            var works = new Renovation(); var g = At(tier, works); var paint = Renovation.Of(RenovationKind.Paint); int price = VenueNumbers.RenovationPrice(paint, tier);
            Assert.AreEqual(price, works.Price(paint)); Assert.IsTrue(works.Buy(paint)); Assert.AreEqual(100000 - price, g.Cash); Assert.AreEqual(price, works.Paid(RenovationKind.Paint));
        }

        [Test] public void The_first_renovation_discount_halves_the_scaled_price()
        {
            var works = new Renovation(); At(3, works, new Probe { mods = m => m.Times(Renovation.PriceTimes, .5f, "First renovation") }); var floor = Renovation.Of(RenovationKind.Floor);
            Assert.AreEqual(3200, works.FullPrice(floor)); Assert.AreEqual(1600, works.Price(floor));
        }

        /// Haritada yazan sayı gerçekten alınabilen odaların sayısıdır, dıştaki ön yüz ayrıca yazar.
        [Test] public void The_map_promises_only_rooms_that_exist([Values(1, 2, 3)] int tier)
        {
            At(tier, new Rooms()); var v = VenueDefs.Of(tier); int inside = Rooms.OnSale.Count(r => !r.outside), front = Rooms.OnSale.Count(r => r.kind == RoomKind.Front && r.outside);
            Assert.AreEqual(inside, v.rooms); Assert.AreEqual(inside, Rooms.Limit); Assert.AreEqual(front > 0, v.RoomsText.Contains("front"));
            Assert.AreEqual(new[] { "Up to 3", "Up to 10 + club front", "Up to 11 + hotel front" }[tier - 1], v.RoomsText);
        }

        [Test] public void Security_tells_about_fights_and_robberies()
        {
            string about = VenueStats.Five.Single(v => v.name == "Security").about; foreach (var word in new[] { "fights", "robberies", "camera", "vault" }) StringAssert.Contains(word, about);
            Assert.Less(PoliceNumbers.RobberyChance(20), PoliceNumbers.RobberyChance(0)); Assert.Greater(PoliceNumbers.BlockChance(0, true, true), PoliceNumbers.BlockChance(0, false, false));
        }
    }
}
