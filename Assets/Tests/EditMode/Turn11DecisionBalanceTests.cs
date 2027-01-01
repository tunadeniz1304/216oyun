using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class Turn11DecisionBalanceTests
    {
        [TearDown] public void Down() => Game.Close();

        [Test]
        public void Trust_and_reputation_cards_are_balanced_against_cash()
        {
            var g = Make.Day(new CoffeeHouse());
            var dispute = new TableDisputeCard();
            Assert.GreaterOrEqual(dispute.Cost("pay"), 180);
            Assert.GreaterOrEqual(dispute.Cost("comp"), 80);

            Assert.AreEqual(1, CoffeeHouseTuning.KeepTrust);
            Assert.GreaterOrEqual(CoffeeHouseTuning.FrameMoney[0], 150);
            Assert.GreaterOrEqual(CoffeeHouseTuning.Chair, 180);
            Assert.AreEqual(2, CoffeeHouseTuning.ChairTrust);
        }

        [Test]
        public void Gala_host_option_beats_free_vip_even_in_full_hall()
        {
            var gala = new LateGalaEvent();
            var hostEffects = gala.Effects("host");
            var vipEffects = gala.Effects("vip");

            int hostRep = 0, hostTrust = 0, vipRep = 0, vipTrust = 0;
            foreach (var e in hostEffects)
            {
                if (e.stat == Stat.Reputation) hostRep += e.delta;
                if (e.stat == Stat.Trust) hostTrust += e.delta;
            }
            foreach (var e in vipEffects)
            {
                if (e.stat == Stat.Reputation) vipRep += e.delta;
                if (e.stat == Stat.Trust) vipTrust += e.delta;
            }

            Assert.Greater(hostRep, vipRep);
            Assert.GreaterOrEqual(hostTrust, vipTrust);
        }

        [Test]
        public void Failed_building_buy_offer_raises_rent_like_failed_haggle()
        {
            var rent = new RentEvent();
            Assert.AreEqual(rent.FailNote("haggle"), rent.FailNote("buy"));
            Assert.AreNotEqual(rent.Note("accept"), rent.FailNote("buy"));
        }

        [Test]
        public void Generator_fuel_with_two_refills_exceeds_75_second_night()
        {
            float totalSeconds = (BlackoutTuning.StartFuel + 2f * BlackoutTuning.RefuelAmount) * BlackoutTuning.TankSeconds;
            Assert.Greater(totalSeconds, 75f);
        }

        [Test]
        public void Optional_rooms_have_balanced_price_and_rent()
        {
            var count = RoomDefs.Get(RoomKind.CountRoom);
            var loading = RoomDefs.Get(RoomKind.LoadingDoor);
            var terrace = RoomDefs.Get(RoomKind.Terrace);

            Assert.LessOrEqual(count.price, 800);
            Assert.AreEqual(0, count.rent);

            Assert.LessOrEqual(loading.price, 650);
            Assert.AreEqual(0, loading.rent);

            Assert.LessOrEqual(terrace.price, 750);
            Assert.LessOrEqual(terrace.rent, 10);
        }
    }
}
