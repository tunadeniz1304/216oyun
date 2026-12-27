using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Nehir gemisinin yolculuğu (#838): saatler, dönüş, iskeleden ayrılış, sesler ve sallanma ayarı.
    public class RiverVoyageTests
    {
        World oldWorld, world; bool sway;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; oldWorld = World.I; sway = Settings.BoatSway;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
        }
        [TearDown] public void Down() { Settings.BoatSway = sway; RiverBoat.Hide(); Game.Close(); if (world) Object.DestroyImmediate(world.gameObject); World.I = oldWorld; }

        static string Hour(float clock) { int m = 21 * 60 + (int)(36 * Mathf.Clamp01(clock / Tuning.NightLength)) * 10; return $"{m / 60 % 24:00}:{m % 60:00}"; }

        [Test] public void The_boat_leaves_at_eleven_and_is_back_at_three()
        {
            Assert.AreEqual(("23:00", "03:00"), (Hour(RiverVoyage.Leaves + .01f), Hour(RiverVoyage.Returns)));
            Assert.AreEqual((0f, 1f), (RiverVoyage.At(RiverVoyage.Leaves), RiverVoyage.At(RiverVoyage.Returns)));
            Assert.AreEqual(0, RiverVoyage.At(3), "23:00'ten önce iskelede");
            for (int i = 0; i < RiverShoreShapes.Count; i++) Assert.AreEqual(RiverVoyage.SliceX(i, 0), RiverVoyage.SliceX(i, RiverVoyage.Gone(1)), .01f, "aynı iskeleye dönmeli");
            Assert.AreEqual((0f, 0f), (RiverVoyage.Off(0), RiverVoyage.Off(1)));
        }

        [Test] public void The_shore_never_runs_backwards_or_jumps_in_sight()
        {
            const int n = 3000; float seconds = RiverVoyage.Seconds / n, last = 0;
            for (int i = 1; i <= n; i++)
            {
                float now = RiverVoyage.Gone(i / (float)n); Assert.GreaterOrEqual(now, last - .001f); Assert.Less((now - last) / seconds, 5, "kıyı çok hızlı akıyor");
                for (int s = 0; s < RiverShoreShapes.Count; s++)
                    if (RiverVoyage.SliceX(s, now) < RiverVoyage.SliceX(s, last) - .01f) Assert.Less(RiverVoyage.SliceX(s, now), -60, "dilim göz önünde başa sardı");
                last = now;
            }
        }

        [Test] public void The_pier_never_touches_the_wheel_or_the_hull()
        {
            float wheelFrom = RiverBoatShapes.WheelX - RiverBoatShapes.WheelR - .4f, wheelTo = RiverBoatShapes.WheelX + RiverBoatShapes.WheelR + .4f, wheelZ = RiverBoatShapes.WheelZ + RiverBoatShapes.WheelWide / 2 + .3f;
            Assert.Greater(RiverShoreShapes.PierEnd, RiverBoatShapes.Beam + .05f);
            for (int i = 0; i <= 3000; i++)
            {
                float t = i / 3000f, x = RiverVoyage.SliceX(0, RiverVoyage.Gone(t)) + RiverShoreShapes.PierX, z = RiverShoreShapes.PierEnd + RiverVoyage.Off(t);
                if (x + RiverShoreShapes.PierHalf > wheelFrom && x - RiverShoreShapes.PierHalf < wheelTo) Assert.Greater(z, wheelZ, $"{t}: iskele çarka değiyor");
            }
        }

        [Test] public void A_night_moves_the_boat_and_nothing_else()
        {
            var g = Game.Open(new Rooms()); g.NewGame(838); g.MoveIn(VenueDefs.Of(1).Make(), 0); world.Apply(g.Venue.hall, false);
            string before = JsonUtility.ToJson(g.Venue.hall); int cash = g.Cash;
            RiverBoat.Show(); Assert.AreEqual(0, RiverBoat.I.Trip, "gündüz iskelede");
            RiverBoat.I.Sail(.5f); Assert.AreEqual(.5f, RiverBoat.I.Trip); RiverBoat.Hide();
            Assert.AreEqual((before, cash), (JsonUtility.ToJson(g.Venue.hall), g.Cash));
        }

        [Test] public void The_sway_can_be_switched_off_and_is_remembered()
        {
            foreach (bool on in new[] { false, true }) { Settings.BoatSway = on; Settings.Load(); Assert.AreEqual(on, Settings.BoatSway); }
        }

        [Test] public void The_sounds_are_clean()
        {
            foreach (var d in new[] { EngineSound.Whistle(), EngineSound.Paddles() })
            {
                Assert.IsFalse(d.Any(float.IsNaN)); Assert.LessOrEqual(d.Max(Mathf.Abs), .51f); Assert.Greater(d.Max(Mathf.Abs), .4f);
                Assert.Less(Mathf.Abs(d.Average()), .01f);
            }
            var loop = EngineSound.Paddles(); Assert.Less(Mathf.Abs(loop[0] - loop[^1]), .05f, "döngü başa sararken tıklar");
            var horn = EngineSound.Whistle(); Assert.Less(Mathf.Abs(horn[0]) + Mathf.Abs(horn[^1]), .02f);
        }
    }
}
