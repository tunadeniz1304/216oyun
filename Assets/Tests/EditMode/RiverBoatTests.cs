using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Nehir gemisi (#826): hazır salon kurallara uyar, gemi oyuncunun salonuna dokunmaz.
    public class RiverBoatTests
    {
        World oldWorld, world;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; oldWorld = World.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
        }
        [TearDown] public void Down() { RiverBoat.Hide(); Game.Close(); if (world) Object.DestroyImmediate(world.gameObject); World.I = oldWorld; }

        [Test] public void The_hall_has_what_the_boat_promises()
        {
            var l = RiverBoat.Hall(); int Count(string type) => l.items.Count(i => i.type == type);
            Assert.AreEqual((2, 1, 1, 1), (Count("roulette"), Count("blackjack"), Count("bar"), Count("stage")));
            var slot = l.items.Single(i => i.type == "slot"); Assert.AreEqual(6, Catalog.Build(slot).seats.Count(s => s.kind == SeatKind.Slot), "altı slot");
            Assert.AreEqual(l.items.Count, l.items.Select(i => i.id).Distinct().Count()); Assert.Greater(l.nextId, l.items.Max(i => i.id));
        }

        [Test] public void Every_item_stands_where_the_rules_allow()
        {
            world.Apply(RiverBoat.Hall(), false);
            foreach (var d in world.data.items) Assert.IsTrue(world.CanPlace(d, out string why, false), d.type + ": " + why);
            foreach (var p in world.items.Values) foreach (var s in p.seats) Assert.IsFalse(s.blocked, p.data.type + " koltuğu kapalı");
        }

        [Test] public void Every_seat_can_be_reached_from_the_door()
        {
            world.Apply(RiverBoat.Hall(), false); var door = new Vector2(-RiverBoat.Width / 2 + .5f, 0);
            foreach (var p in world.items.Values) foreach (var s in p.seats)
                Assert.IsTrue(world.nav.FindPath(door, s.Behind, new System.Collections.Generic.List<Vector2>()), $"{p.data.type}: {s.spec.kind} yerine yol yok");
        }

        [Test] public void The_hall_and_the_deck_fit_on_the_hull()
        {
            float w = RiverBoat.Width / 2 + RoomView.T, d = RiverBoat.Depth / 2 + RoomView.T;
            foreach (int e in new[] { -1, 1 }) Assert.Greater(RiverBoatShapes.Half(e * w), d + .7f, "salonun çevresinde yürüyecek güverte kalmalı");
            foreach (var p in RiverBoatShapes.RailPosts()) Assert.Less(Mathf.Abs(p.y), RiverBoatShapes.Half(p.x) + .001f, $"küpeşte direği güvertenin dışında: {p}");
            Assert.Less(RiverBoatShapes.WheelY - RiverBoatShapes.WheelR, RiverBoatShapes.Waterline - .2f, "çark suya değmeli");
        }

        [Test] public void Looking_at_the_boat_leaves_the_players_place_alone()
        {
            var g = Game.Open(new Rooms()); g.NewGame(826); g.MoveIn(VenueDefs.Of(1).Make(), 0); world.Apply(g.Venue.hall, false);
            string before = JsonUtility.ToJson(g.Venue.hall); int items = world.items.Count, cash = g.Cash;
            RiverBoat.Show(); Assert.IsTrue(RiverBoat.I); Assert.AreEqual(RiverBoat.Hall().items.Count, RiverBoat.I.items.Count);
            foreach (var p in RiverBoat.I.items) { Assert.IsFalse(p.GetComponent<Collider>().enabled, p.data.type + " tıklanmamalı"); Assert.Greater(p.transform.position.z, 500); }
            RiverBoat.Show(); Assert.AreEqual(1, Object.FindObjectsByType<RiverBoat>(FindObjectsSortMode.None).Length, "ikinci gemi kurulmaz");
            RiverBoat.Hide(); Assert.IsFalse(RiverBoat.I); Assert.IsEmpty(Object.FindObjectsByType<RiverBoat>(FindObjectsSortMode.None));
            Assert.AreEqual((before, items, cash), (JsonUtility.ToJson(g.Venue.hall), world.items.Count, g.Cash));
        }
    }
}
