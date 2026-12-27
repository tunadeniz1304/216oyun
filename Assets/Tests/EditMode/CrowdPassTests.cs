using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Kalabalıkta yürüyenler birbirinin içinden geçmez, sıkışmaz ve geç kalmaz (#769).
    public class CrowdPassTests
    {
        /// Gövdeler bu kadar yakınken gözle iç içe görünür (metre).
        const float Inside = .3f;
        World oldWorld, world; Crowd oldCrowd, crowd; Random.State dice; Game g;

        [SetUp] public void Up()
        {
            Game.Close(); dice = Random.state; (oldWorld, oldCrowd) = (World.I, Crowd.I); PersonCast.Off = true; // ölçülen yürüyüş, gövde değil
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
            Random.InitState(17);
        }
        [TearDown] public void Down()
        {
            PersonCast.Off = false; Game.Close(); Random.state = dice;
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject); (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        void Club()
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(); Assert.IsNull(g.Find<Moving>().Jump(2)); g.Set(Stat.Cash, 90000, "test");
            world.Apply(g.Venue.hall, false);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
            Assert.AreEqual(0, ClubVenue.Furnish(g));
        }
        void Empty()
        {
            g = Game.Open(new Shop(), new Staff(), new ItemShop()); g.NewGame(); g.MoveIn(VenueDefs.Of(2).Make(), 0); g.Venue.hall.items.Clear(); world.Apply(g.Venue.hall, false);
        }
        Agent Walker(Vector2 at, Action<Agent> brain)
        {
            var a = new GameObject("Walker").AddComponent<Agent>(); a.transform.SetParent(crowd.transform); a.Init(Role.Guest, at, true); a.brain = brain; crowd.all.Add(a); crowd.Moved(a); return a;
        }

        class Result { public float walked, inside, longest, late, slowest; public int trips, stuck, pairs; public double ms; }

        /// people kişi rastgele yerler arasında dolaşır, arada durur. Yürüyenin birinin içinde geçirdiği süre sayılır.
        Result Run(int people, float seconds)
        {
            const float dt = 1 / 30f; var r = new Result(); int region = Mathf.Max(1, world.nav.Region(crowd.DoorInside)); float now = 0;
            var trip = new Dictionary<Agent, (float at, float length)>(); var ratios = new List<float>(); var path = new List<Vector2>(); var held = new Dictionary<(Agent, Agent), float>();
            void Next(Agent a)
            {
                if (trip.Remove(a, out var t) && t.length > 2) ratios.Add((now - t.at) / t.length);
                for (int i = 0; i < 10; i++)
                {
                    if (!world.nav.RandomFree(region, out var p) || !world.nav.FindPath(a.Pos, p, path)) continue;
                    float len = 0; var from = a.Pos; foreach (var q in path) { len += (q - from).magnitude; from = q; }
                    // varınca durduğu süre yolculuğa sayılmaz: bir sonraki kararda düşülür
                    float rest = Random.value < .5f ? 0 : Random.Range(1, 5f);
                    if (!a.GoNear(p, Act.Look, rest)) continue;
                    trip[a] = (now + rest, len); return;
                }
                a.Halt(Act.Idle, 1);
            }
            for (int i = 0; i < people; i++) { world.nav.RandomFree(region, out var p); Walker(p, Next); }
            var clock = new Stopwatch(); var all = crowd.all.ToArray();
            for (int step = 0; now < seconds; step++)
            {
                now += dt; clock.Start(); foreach (var a in all) a.Step(dt); clock.Stop();
                if (now < 3) continue; // rastgele dağıtılanlar ayrılsın
                foreach (var a in all) if (a.Strolling) r.walked += dt;
                for (int i = 0; i < all.Length; i++) for (int j = i + 1; j < all.Length; j++)
                {
                    var key = (all[i], all[j]);
                    if (!(all[i].Strolling || all[j].Strolling) || (all[i].Pos - all[j].Pos).sqrMagnitude > Inside * Inside) { held.Remove(key); continue; }
                    r.inside += dt; if (!held.ContainsKey(key)) r.pairs++; held[key] = held.GetValueOrDefault(key) + dt; r.longest = Mathf.Max(r.longest, held[key]);
                }
                foreach (var a in all) if (a.Strolling && trip.TryGetValue(a, out var t) && now - t.at > 6 + t.length * 4) { r.stuck++; trip.Remove(a); }
            }
            ratios.Sort(); r.trips = ratios.Count; r.late = ratios.Average(); r.slowest = ratios[(int)(ratios.Count * .95f)]; r.ms = clock.Elapsed.TotalMilliseconds / (seconds / dt);
            Debug.Log($"KALABALIK {people} kişi: yürüyüşün %{100 * r.inside / r.walked:0.0} kadarı iç içe, {r.pairs} kez, en uzunu {r.longest:0.00} sn; {r.trips} yol, metre başına {r.late:0.00} sn (yavaş %5: {r.slowest:0.00}), sıkışan {r.stuck}; adım {r.ms:0.00} ms");
            return r;
        }

        /// Eski hâlinde bu ölçü 80 kişide %3,6, boş salonda %2,6 idi.
        [Test] public void A_packed_club_walks_around_each_other_without_getting_stuck()
        {
            Club(); var r = Run(80, 45);
            Assert.Less(r.inside / r.walked, .012f, "iç içe geçirilen süre"); Assert.Less(r.longest, 1.2f, "kimse kimsenin içinde kalmaz");
            Assert.AreEqual(0, r.stuck, "sıkışan"); Assert.Less(r.late, .87f, "metre başına saniye; eskiden 0,79"); Assert.Greater(r.trips, 250);
        }
        [Test] public void In_an_open_hall_hardly_anyone_touches()
        {
            Empty(); var r = Run(80, 45);
            Assert.Less(r.inside / r.walked, .005f); Assert.AreEqual(0, r.stuck); Assert.Less(r.late, .87f);
        }

        [Test] public void Someone_crossing_from_the_side_is_not_walked_through()
        {
            Empty(); float least = float.MaxValue;
            for (int n = 0; n < 8; n++)
            {
                void Stay(Agent x) => x.Halt(Act.Idle, 9);
                var a = Walker(new Vector2(-3, 0), Stay); var b = Walker(new Vector2(0, -3 - n * .1f), Stay); a.Step(.0001f); b.Step(.0001f); a.Halt(Act.Idle, 0); b.Halt(Act.Idle, 0);
                Assert.IsTrue(a.GoNear(new Vector2(3, 0), Act.Look, 9) && b.GoNear(new Vector2(0, 3), Act.Look, 9));
                for (int i = 0; i < 300; i++) { a.Step(1 / 30f); b.Step(1 / 30f); least = Mathf.Min(least, (a.Pos - b.Pos).magnitude); }
                Assert.Greater(a.Pos.x, 2.5f); Assert.Greater(b.Pos.y, 2.5f); crowd.all.Clear(); crowd.Clear(); Object.DestroyImmediate(a.gameObject); Object.DestroyImmediate(b.gameObject);
            }
            Assert.Greater(least, .3f);
        }

        /// Tek kişilik geçitte yüz yüze gelen ikisi kilitlenmez.
        [Test] public void Two_people_in_a_narrow_gap_get_through()
        {
            Empty(); world.nav.Rebuild(new Rect(-4, -.25f, 8, .5f), Array.Empty<Obb>());
            Assert.IsTrue(world.nav.Nearest(new Vector2(-3, 0), 1, out var l)); Assert.IsTrue(world.nav.Nearest(new Vector2(3, 0), 1, out var r));
            void Stay(Agent x) => x.Halt(Act.Idle, 9);
            var a = Walker(l, Stay); var b = Walker(r, Stay); a.Step(.0001f); b.Step(.0001f); a.Halt(Act.Idle, 0); b.Halt(Act.Idle, 0);
            Assert.IsTrue(a.GoNear(r, Act.Look, 9) && b.GoNear(l, Act.Look, 9));
            for (int i = 0; i < 30 * 14; i++) { a.Step(1 / 30f); b.Step(1 / 30f); }
            Assert.Less((a.Pos - r).magnitude, .6f); Assert.Less((b.Pos - l).magnitude, .6f);
        }

        [Test, Explicit] public void Report([Values(40, 80)] int people) { Club(); Run(people, 120); }
        [Test, Explicit] public void Report_empty() { Empty(); Run(80, 120); }
    }
}
