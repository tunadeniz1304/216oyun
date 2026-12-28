using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Otel girişindeki host masası (#937): yalnız 9.6'daki otelle, yalnız görüntü.
    public class HostDeskTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        StoryUI oldUI;
        GameObject root;
        HostDesk desk;
        Game g;
        CityNights City => g.Find<CityNights>();

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            Random.InitState(937);
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(3));
            world.Apply(g.Venue.hall, false);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
            CasinoVenue.Furnish(g, false);
            g.Set(Stat.Trust, 70, "test");
            g.Find<Events>().Data.waiting.Clear();
            root = new GameObject("Around");
            desk = HostDesk.Of(root, null);
        }
        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Object.DestroyImmediate(root);
            Game.Close();
            StaffFloor.DropErrands();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        void Night() { Assert.IsTrue(g.OpenNight(), g.WhyClosed()); desk.Step(.01f); }
        Agent Guest(GuestType t) => crowd.Send(Role.Guest, Look.For(t));
        float Pavement => HallPlan.DoorX(world.data) - 2.25f;

        [Test] public void The_desk_stands_only_while_the_hotel_sends_guests()
        {
            Assert.IsFalse(desk.Shown);
            foreach (var way in new[] { CityNights.Deal, CityNights.Shuttle }) { City.Data.hotel = way; desk.Step(0); Assert.IsTrue(desk.Shown, way); }
            City.Data.hotel = null; desk.Step(0);
            Assert.IsFalse(desk.Shown);
            City.Data.hotel = CityNights.Deal; g.Core.venue.tier = 2;
            Assert.IsFalse(HostDesk.On, "yalnız 3. mekânda");
        }

        [Test] public void Only_the_hotels_share_of_the_tourists_comes_by_the_desk()
        {
            Night();
            Assert.IsFalse(desk.Take(Guest(GuestType.Tourist), Pavement), "otel yokken");
            City.Data.hotel = CityNights.Deal; desk.Step(.01f);
            for (int i = 0; i < 4; i++) Assert.IsFalse(desk.Take(Guest(GuestType.Local), Pavement));
            Assert.AreEqual(2, Enumerable.Range(0, 4).Count(_ => desk.Take(Guest(GuestType.Tourist), Pavement)), "iki katına çıkan turistin yarısı oteldendir");
        }

        [Test] public void A_tourist_stops_for_the_card_and_goes_in()
        {
            City.Data.hotel = CityNights.Deal; Night();
            int staff = g.Find<Staff>().All.Count, cash = g.Cash; var dice = g.Find<NightShift>().Sim.Guests.Count;
            var a = Guest(GuestType.Tourist);
            while (!desk.Take(a, Pavement)) { }
            float stood = 0, t = 0;
            for (; t < 40 && a.Pos.x < HallPlan.DoorX(world.data) + .3f; t += .05f)
            {
                var was = a.Pos;
                a.Step(.05f); desk.Step(.05f);
                if (a.body.act == Act.Idle && (a.Pos - was).magnitude < .001f) stood += .05f;
            }
            Assert.Less(t, 40, "içeri girmedi");
            Assert.GreaterOrEqual(stood, HostDesk.Serve - .2f);
            Assert.AreEqual(1, desk.CameIn);
            Assert.AreEqual((staff, cash, dice), (g.Find<Staff>().All.Count, g.Cash, g.Find<NightShift>().Sim.Guests.Count), "ne çalışan, ne para, ne yeni müşteri");
        }

        [Test] public void Others_take_a_card_and_go_back_to_the_hotel()
        {
            City.Data.hotel = CityNights.Shuttle; Night();
            for (float t = 0; t < 40; t += .05f) desk.Step(.05f);
            Assert.Greater(desk.Cards, 1); Assert.AreEqual(0, desk.CameIn); Assert.LessOrEqual(desk.Waiting, HostDesk.Most);
        }

        [Test] public void Closing_time_lets_everyone_go()
        {
            City.Data.hotel = CityNights.Deal; Night();
            var a = Guest(GuestType.Tourist);
            while (!desk.Take(a, Pavement)) { }
            City.Data.hotel = null; desk.Step(.05f);
            Assert.IsNull(a.hold); Assert.AreEqual(0, desk.Waiting);
        }
    }
}
