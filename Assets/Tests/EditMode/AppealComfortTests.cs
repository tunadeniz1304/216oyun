using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Cazibe eğrisi, konfor sınırı, dekor puanı ve oda basamakları (#740).
    public class AppealComfortTests
    {
        Game g;
        Rooms rooms;
        [TearDown] public void Down() => Game.Close();

        void Open(int tier)
        {
            g = Make.Map(rooms = new Rooms(), new VenueStats(), new Police(), new Renovation(), new EarlyClose());
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, 500000, "test");
        }

        [Test] public void The_appeal_curve_never_breaks_suddenly()
        {
            float At(float appeal) => NightNumbers.Demand(3, 50, appeal, 1000, 100000);
            float last = float.MaxValue;
            for (int a = 1; a <= 50; a++)
            {
                float step = At(a) - At(a - 1);
                Assert.LessOrEqual(step, last + 2, $"{a}. puan");
                if (a > 1) Assert.Greater(step, last * .55f - 2, $"{a}. puan birden değersizleşmemeli");
                last = step;
            }
        }

        [Test] public void Decor_points_grow_with_the_venue_like_renovations()
        {
            var points = new float[3];
            for (int tier = 1; tier <= 3; tier++)
            {
                Open(tier);
                points[tier - 1] = Decor.FloorEffect(5).appeal;
                Assert.AreEqual(-.15f, Decor.FloorEffect(5).litter, .001f);
                StringAssert.StartsWith($"Appeal +{3 * tier}", Decor.FloorEffectText(5));
                Game.Close();
            }
            CollectionAssert.AreEqual(new[] { 3f, 6f, 9f }, points);
        }

        [Test] public void The_vault_and_the_tunnel_give_a_real_guarantee()
        {
            Open(3);
            foreach (var k in new[] { RoomKind.Vault, RoomKind.SecretEntrance }) Assert.IsTrue(rooms.Buy(Rooms.Def(k), Rooms.Sizes(k)[0]), k.ToString());
            Assert.AreEqual(1, g.Value(Rooms.RaidBribe));
            Assert.IsTrue(rooms.BuyStep(RoomKind.Vault)); Assert.IsTrue(rooms.BuyStep(RoomKind.SecretEntrance));
            g.Set(Stat.Cash, 10000, "test");
            Assert.AreEqual(Mathf.RoundToInt(10000 * PoliceNumbers.RobberyShare * .7f), RobberyEvent.LossOf(g), 1);
            Assert.AreEqual(.8f, g.Value(Rooms.RaidBribe), .001f);
        }

        [Test] public void Steps_cost_a_smaller_share_in_the_casino()
        {
            float Share(int tier)
            {
                Open(tier);
                Assert.IsTrue(rooms.Buy(Rooms.Def(RoomKind.Bar), Rooms.Sizes(RoomKind.Bar)[0]));
                var z = g.Venue.hall.rooms.Single();
                return (float)Rooms.StepPriceOf(RoomKind.Bar) / Rooms.PriceOf(Rooms.Def(RoomKind.Bar), z.w, tier);
            }
            float club = Share(2); Game.Close();
            float casino = Share(3);
            Assert.AreEqual(.75f, club, .02f); Assert.AreEqual(.6f, casino, .02f);
        }

        [Test] public void The_early_close_hour_is_the_real_limit()
        {
            Assert.AreEqual("02:00", EarlyClose.LastCall(1));
            Assert.AreEqual("Less money, less heat", EarlyClose.ShortText);
            Assert.AreEqual($"Before 02:00: Heat −{PoliceNumbers.CalmNight}, no venue Heat", EarlyClose.CalmText(1));
            StringAssert.Contains($"−{PoliceNumbers.CalmNight}", EarlyClose.CalmText(1));
        }

        [Test] public void The_shop_shows_the_same_gain_at_the_limit()
        {
            Open(1);
            var sofa = Catalog.Get("sofa").NewData();
            string gain = $"Comfort +{ItemStats.Value(sofa, Mod.Comfort)}";
            Assert.AreEqual(gain, VenueStats.Effects(sofa));
            for (int i = 0; i < 12; i++) { var d = Catalog.Get("sofa").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); }
            Assert.GreaterOrEqual(g.Value(Mod.Comfort), 32);
            Assert.AreEqual(gain, VenueStats.Effects(sofa));
        }
    }
}
