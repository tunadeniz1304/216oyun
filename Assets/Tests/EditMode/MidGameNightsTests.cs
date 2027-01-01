using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Orta ve son oyunun sabit geceleri, küçük bayram, iki katlı iddia ve dar kasadaki jackpot (#743).
    public class MidGameNightsTests
    {
        Game g; Events events;
        [TearDown] public void Down() => Game.Close();

        void Open(int tier, int night, int cash = 100000)
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(); g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Core.night = night; g.Set(Stat.Cash, cash, "test"); events = g.Find<Events>();
        }

        [TestCase(20, 1, "9.4")] [TestCase(45, 3, "9.4")] [TestCase(45, 1, "9.4")] [TestCase(30, 2, "9.4")] [TestCase(60, 3, "9.4")]
        [TestCase(14, 2, "8.5")] [TestCase(28, 2, "8.6")] [TestCase(49, 3, "8.1")] [TestCase(53, 3, "9.11")] [TestCase(58, 3, "9.12")]
        [TestCase(24, 2, "6.5")] [TestCase(24, 1, null)] [TestCase(24, 3, null)] [TestCase(42, 3, "8.4")] [TestCase(50, 3, "8.7")] [TestCase(50, 2, null)]
        public void Every_stretch_has_a_fixed_night(int night, int tier, string id) => Assert.AreEqual(id, EventCalendar.Fixed(night, tier));

        /// Hiçbir mekânın tipik döneminde yedi geceden uzun sabit boşluk kalmaz.
        [Test] public void No_week_passes_without_a_fixed_night([Values(2, 3)] int tier)
        {
            int last = 0;
            for (int night = 1; night <= Tuning.Nights; night++)
            {
                if (EventCalendar.Fixed(night, tier) == null) continue;
                Assert.LessOrEqual(night - last, 7, $"gece {last}-{night}"); last = night;
            }
        }

        [Test] public void A_small_holiday_is_smaller_and_cheaper()
        {
            Assert.AreEqual(CityTuning.HolidayDemandOn(20), CityTuning.HolidayDemandOn(45)); Assert.Less(CityTuning.HolidayDemandOn(20), CityTuning.HolidayDemandOn(30)); Assert.Greater(CityTuning.HolidayDemandOn(20), 1);
            Assert.Less(CityTuning.HolidayShareOn(20), CityTuning.HolidayShareOn(60));
            Open(1, 20); g.Find<Staff>().ForceHire(Role.Guard);
            Assert.IsNull(events.Try("9.4")); StringAssert.Contains("small holiday", events.Card.what.Intro(0));
        }

        [Test] public void The_bet_of_night_42_is_double_only_in_the_casino()
        {
            int Stake(int tier, int night) { Open(tier, night); Assert.IsNull(events.Try("8.4")); events.Pick("accept"); return g.Find<Rivals>().Data.bet.stake; }
            Assert.AreEqual(RivalNumbers.Stake[2] * 2, Stake(3, 42)); Game.Close();
            Assert.AreEqual(RivalNumbers.Stake[2], Stake(3, 35)); Game.Close();
            Assert.AreEqual(RivalNumbers.Stake[1], Stake(2, 42));
        }

        /// Sahildeki rakibin başlangıç haftası, iyi bir kumarhanenin birkaç gecesinde geçilecek kadar küçük olmasın (ölçülen: $28.000 idi).
        [Test] public void The_seaside_rival_is_worth_a_race()
        {
            Open(1, 1); var rivals = g.Find<Rivals>();
            int market = rivals.Of(District.Market).Week, coast = rivals.Of(District.Coast).Week;
            UnityEngine.Debug.Log($"RAKIP {rivals.Of(District.Harbor).Week} {market} {coast}");
            Assert.That(coast, Is.InRange(40000, 80000)); Assert.Greater(coast, market * 2);
        }

        /// Sahildeki rakip ilk hafta yerini savunur: haftası büyür, pazarı ve bizim talebimizi değiştirmez.
        [Test] public void The_seaside_rival_defends_its_place_for_a_week()
        {
            Open(3, 30); var rivals = g.Find<Rivals>();
            rivals.MovedIn(); float demand = rivals.Data.demand;
            Assert.IsTrue(rivals.Defending(District.Coast)); Assert.IsFalse(rivals.Defending(District.Market));
            Assert.AreEqual(30 + RivalNumbers.DefendNights - 1, rivals.Data.defendUntil); Assert.AreEqual(demand, rivals.Data.demand);
            g.Core.night = rivals.Data.defendUntil + 1; Assert.IsFalse(rivals.Defending(District.Coast));
            Game.Close(); Open(2, 30); g.Find<Rivals>().MovedIn(); Assert.AreEqual(0, g.Find<Rivals>().Data.defendUntil, "kulüpte savunma yok");
        }

        /// Rastgele gelmiş kart, birkaç gece sonra sabit gecesinde yinelenmez.
        [Test] public void A_guest_who_just_came_is_not_repeated()
        {
            Open(2, 23); Assert.IsNull(events.Try("6.5")); events.Pick("normal"); events.Continue();
            g.Core.night = EventCalendar.ClubStar; Assert.IsNull(Tonight());
            Open(2, EventCalendar.ClubStar); Assert.AreEqual("6.5", Tonight()?.Id, "hiç gelmediyse gelir");
            CardEvent Tonight() => (CardEvent)typeof(Events).GetMethod("FixedTonight", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(events, null);
        }

        [Test] public void A_thin_till_sees_more_jackpots()
        {
            float Chance(int cash)
            {
                Open(2, 10, cash);
                var d = Catalog.Get("slot").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d);
                g.Venue.hall.works.Add(RenovationKind.Electricity.ToString());
                float chance = ((InstantEvent)events.Find("6.3")).Chance; Game.Close(); return chance;
            }
            float rich = Chance(100000), thin = Chance(500);
            Assert.Greater(rich, 0); Assert.AreEqual(rich * SpecialTuning.ShortCash, thin, 1e-4f);
        }

        [Test] public void Fixed_calendar_varies_across_the_season_and_late_nights()
        {
            var casino = Enumerable.Range(1, Tuning.Nights).Select(n => EventCalendar.Fixed(n, 3)).Where(id => id != null).ToArray();
            Assert.LessOrEqual(casino.Count(id => id == "8.4"), 5, "8.4 haftalık iddia artık 8 kez tekrarlanmaz");
            Assert.AreEqual(4, casino.Count(id => id == "9.4"), "20 ve 45 küçük, 30 ve 60 büyük bayram (#743)");
            Assert.Contains("9.11", casino);
            Assert.Contains("9.12", casino);

            Open(3, 53);
            Assert.IsNull(events.Try("9.11"));
            float rep = g.Get(Stat.Reputation);
            events.Pick("host"); events.Continue();
            Assert.Greater(g.Value(Mod.Demand), 1f);
            Assert.Greater(g.Get(Stat.Reputation), rep);

            Open(3, 58);
            Assert.IsNull(events.Try("9.12"));
            float heat = g.Get(Stat.Heat);
            events.Pick("open"); events.Continue();
            Assert.Greater(g.Value(Mod.Demand), 1f);
            Assert.Greater(g.Get(Stat.Heat), heat);
        }
    }
}
