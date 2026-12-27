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

        [Test, Explicit] public void Report([Values(40, 80)] int people) { Club(); Run(people, 120); }
        [Test, Explicit] public void Report_empty() { Empty(); Run(80, 120); }
    }
}
