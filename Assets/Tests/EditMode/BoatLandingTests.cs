using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class BoatLandingTests
    {
        [Test] public void Only_the_closed_boat_night_has_games()
        {
            Assert.IsFalse(RiverBoat.Hall().items.Any(Economy.IsGame));
            Assert.IsTrue(BoatNight.CasinoHall().items.Any(Economy.IsGame));
        }

        [TestCase(3)]
        [TestCase(5)]
        public void The_clock_alone_places_the_boat_and_gangway(int visitors)
        {
            var start = BoatLanding.Pose(0, visitors);
            Assert.That(start.offset.magnitude, Is.InRange(44f, 46f));
            Assert.AreEqual(0, start.down);
            var first = BoatLanding.Pose(BoatNumbers.From, visitors);
            Assert.AreEqual(Vector3.zero, first.offset);
            Assert.AreEqual(1, first.down);
            float last = BoatNumbers.From + (visitors - 1) * BoatNumbers.Gap;
            Assert.AreEqual(1, BoatLanding.Pose(last + 4, visitors).down);
            Assert.AreEqual((Vector3.zero, 0f, 0f), BoatLanding.Pose(20, visitors));
            Assert.AreEqual(first, BoatLanding.Pose(BoatNumbers.From, visitors));
        }

        static Site Build(int tier)
        {
            var venue = VenueDefs.Of(tier);
            var site = new Site(venue.hall().room);
            SurroundingShapes.Build(venue.district, site);
            return site;
        }

        [TestCase(1)]
        [TestCase(2)]
        public void Other_districts_have_no_landing(int tier) => Assert.IsNull(Build(tier).landing);

        [Test] public void The_pier_connects_the_gangway_to_the_sidewalk()
        {
            var s = Build(3);
            var p = s.landing;
            Assert.AreEqual(p.berth.x, p.tip.x);
            Assert.AreEqual(-.3f, p.berth.y + RiverBoatShapes.Waterline, .001f);
            Assert.AreEqual(p.tip.y, p.berth.z + RiverBoatShapes.Beam + 2.4f * Mathf.Cos(19 * Mathf.Deg2Rad), .1f);
            Assert.That(p.tip.y, Is.InRange(s.front - 3.6f - BoatLanding.Pier.Length, s.front - 8.8f));
            Assert.That(p.walk.y, Is.InRange(s.front - 3.6f, s.front - 1.4f));
            Assert.Greater(p.pavement.y, s.front - 1.4f);
            foreach (var point in new[] { p.tip, p.walk, p.pavement })
                Assert.That(point.x, Is.InRange(s.road.x + s.road.wide / 2 + .3f, s.left));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Each_cruise_guest_walks_from_the_pier_in_their_own_body(int speed)
        {
            var oldWorld = World.I;
            var oldCrowd = Crowd.I;
            var oldSurroundings = Surroundings.I;
            var root = new GameObject("LandingTest");
            try
            {
                var boat = new BoatNight();
                var shift = new NightShift();
                var floor = new NightFloor();
                var g = Game.Open(boat, shift, floor);
                g.NewGame(1205);
                g.MoveIn(VenueDefs.Of(3).Make(), 0);
                var hall = g.Venue.hall;
                var slots = Catalog.Get("slot").NewData();
                slots.id = hall.nextId++;
                hall.items.Add(slots);
                var w = World.I = root.AddComponent<World>();
                w.room = new GameObject("Room").AddComponent<RoomView>();
                w.room.transform.SetParent(root.transform);
                w.Apply(hall, false);
                Crowd.I = root.AddComponent<Crowd>();
                Surroundings.I = root.AddComponent<Surroundings>();
                var pier = Surroundings.I.pier = Build(3).landing;
                Assert.IsTrue(boat.Call());
                Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                var landed = new HashSet<Agent>();
                shift.Sim.Arrived += guest =>
                {
                    shift.Sim.Keep(guest, 30); // testte yalnız giriş yürüyüşü
                    var a = floor.BodyOf(guest);
                    Assert.IsNotNull(a);
                    Assert.AreEqual(guest.cruise, a.Pos == pier.tip);
                    if (guest.cruise) landed.Add(a);
                };
                float dt = .05f * speed;
                for (int i = 0; i < 24 / dt; i++)
                {
                    g.Tick(dt);
                    foreach (var a in landed)
                    {
                        if (!a.Inbound) continue;
                        a.Step(dt);
                        if (a.Pos.y < pier.walk.y) Assert.Less(Mathf.Abs(a.Pos.x - pier.tip.x), .8f);
                    }
                }
                Assert.AreEqual(boat.Visitors, landed.Count);
                Assert.IsTrue(landed.All(a => !a.Inbound && a.Pos.x > hall.room.w / -2));
            }
            finally
            {
                Game.Close();
                Object.DestroyImmediate(root);
                (World.I, Crowd.I, Surroundings.I) = (oldWorld, oldCrowd, oldSurroundings);
            }
        }
    }
}
