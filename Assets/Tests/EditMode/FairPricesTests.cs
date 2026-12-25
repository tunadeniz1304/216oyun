using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    public class FairPricesTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; Game g;
        [SetUp] public void Up()
        {
            Game.Close();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }
        [TestCase(40, 1f)] [TestCase(60, 1f)] [TestCase(80, 1f)] [TestCase(95, 1f)] [TestCase(40, .4f)] [TestCase(60, .4f)]
        public void Measure(int fame, float keep)
        {
            foreach (string way in new[] { null, "deal", "shuttle" })
            {
                Game.Close();
                g = Game.Open(Game.FindSystems()); g.NewGame(); g.Core.seed = 77;
                Assert.IsNull(g.Find<Moving>().Jump(3));
                g.Set(Stat.Cash, 900000, "test");
                world.Apply(g.Venue.hall, false); world.ClearUndo();
                world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
                CasinoVenue.Furnish(g);
                if (keep < 1) { var play = g.Venue.hall.items.Where(i => HouseEdge.Of(i.type) != null).ToList(); foreach (var i in play.Skip((int)(play.Count * keep))) g.Venue.hall.items.Remove(i); g.Find<Shop>().Settle(); }
                g.Find<CityNights>().Data.hotel = way;
                var losses = new List<int>(); var wins = new List<float>(); var n = new List<int>(); var all = new List<int>();
                for (int i = 0; i < 25; i++)
                {
                    g.Set(Stat.Reputation, fame, "test"); g.Set(Stat.Heat, 0, "test"); g.Set(Stat.Cash, 900000, "test");
                    foreach (var w in g.Find<Staff>().All) w.loyalty = 5;
                    g.SkipNight();
                    var sim = g.Find<NightShift>().Sim;
                    losses.Add(-sim.Guests.Where(x => x.kind == GuestType.Tourist).Sum(x => x.Net)); n.Add(sim.Guests.Count(x => x.kind == GuestType.Tourist)); all.Add(sim.Guests.Count);
                    wins.Add(g.Report.lines.Where(l => l.stat == Stat.Cash && !l.day).Sum(l => l.amount));
                    if (g.Phase == Phase.Over) break;
                    g.NextDay();
                }
                TestContext.Out.WriteLine($"OLCUM ün {fame} salon {keep}: {way ?? "yok"} | turist {n.Average():0} / {all.Average():0} | turist kaybı {losses.Average():0} (min {losses.Min()} max {losses.Max()}) | gecelik net {wins.Average():0} | {losses.Count} gece");
            }
        }
    }
}
