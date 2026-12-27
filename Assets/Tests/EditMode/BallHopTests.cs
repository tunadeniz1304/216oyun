using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Rulet topunun son sıçrayışı (#820): komşu gözde bir an durur, bir kez sıçrar, kendi gözüne düşer.
    public class BallHopTests
    {
        GameObject root; Transform wheel, ball; RouletteBall r; World world, old;

        [SetUp] public void Up()
        {
            old = World.I; root = new GameObject("Table"); wheel = new GameObject("wheel").transform; ball = new GameObject("ball").transform;
            wheel.SetParent(root.transform, false); ball.SetParent(root.transform, false); r = new RouletteBall(wheel, ball, 5);
        }
        [TearDown] public void Down() { Object.DestroyImmediate(root); if (world) Object.DestroyImmediate(world.gameObject); World.I = old; Game.Close(); }

        /// Topun çarkın içindeki açısı ve yüksekliği, sahnedeki yerinden.
        float Seen() { var p = Quaternion.Inverse(wheel.localRotation) * (ball.localPosition - wheel.localPosition); return Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg; }
        float High => ball.localPosition.y - wheel.localPosition.y;
        void To(float time, float dt = .01f) { while (r.Time < time) r.Step(dt, true); }

        [Test] public void It_waits_in_the_pocket_before_then_hops_once()
        {
            foreach (int pocket in new[] { 0, 1, 18, 35 })
            {
                r.Throw(pocket); float own = pocket * 10 + 5; To(RouletteBall.SitAt);
                float low = High;
                while (r.Time < RouletteBall.JumpAt - .02f) { r.Step(.01f, true); Assert.AreEqual(10, Mathf.DeltaAngle(own, Seen()), .5f, "bir önceki gözde oyalanır"); Assert.AreEqual(low, High, .001f); }
                int hops = 0; bool up = false; float most = 0;
                while (r.Spinning) { r.Step(.01f, true); bool now = High > low + .01f; if (now && !up) hops++; up = now; most = Mathf.Max(most, High - low); }
                Assert.AreEqual(1, hops, "tek sıçrayış"); Assert.Greater(most, .05f); Assert.AreEqual(low, High, .001f); Assert.AreEqual(0, Mathf.DeltaAngle(own, Seen()), .5f);
                To(RouletteBall.Seconds + RouletteBall.Rest);
            }
        }

        [Test] public void It_never_jumps_from_one_place_to_another()
        {
            r.Throw(12); To(.4f); var last = ball.localPosition;
            while (r.Time < RouletteBall.Seconds + .3f) { r.Step(.005f, true); Assert.Less((ball.localPosition - last).magnitude, .05f, $"{r.Time:0.00}. saniyede"); last = ball.localPosition; }
        }

        [Test] public void The_throw_is_not_longer() { Assert.AreEqual(3, RouletteBall.Seconds); Assert.AreEqual(1.1f, RouletteBall.Rest); Assert.Less(RouletteBall.SitAt, RouletteBall.JumpAt); Assert.Less(RouletteBall.JumpAt, RouletteBall.Seconds); }

        /// 3x hızda ve takılan karede de her atışta bir kez sayılır, duraklatınca sayılmaz.
        [TestCase(.004f)] [TestCase(.05f)] [TestCase(.4f)] public void Every_throw_counts_one_hop(float dt)
        {
            Assert.AreEqual(0, r.Hops);
            for (int i = 1; i <= 3; i++) { r.Throw(i * 5); To(RouletteBall.JumpAt - .5f, dt); for (int k = 0; k < 20; k++) r.Step(0, true); To(RouletteBall.Seconds + RouletteBall.Rest, dt); Assert.AreEqual(i, r.Hops); }
        }

        [Test] public void Only_the_nearest_wheel_is_heard_hopping()
        {
            world = World.I = new GameObject("World").AddComponent<World>(); world.data = new LayoutData { room = new RoomData { w = 20, d = 12 } };
            var g = Make.Map(new Staff(), new Rooms()); Assert.IsTrue(g.MoveIn(Make.Room(), 1500)); GameMode.OldMenu = false;
            PlacedItem Put(float x)
            {
                var d = Catalog.Get("roulette").NewData(); (d.id, d.x) = (world.data.nextId++, x); world.data.items.Add(d);
                var p = new GameObject("roulette").AddComponent<PlacedItem>(); p.transform.SetParent(world.transform, false); p.Set(d, new Vector3(x, 0, 0), Quaternion.identity, false); return world.items[d.id] = p;
            }
            PlacedItem a = Put(-5), b = Put(5); var spot = a.transform.position; var close = new List<string>(); var far = new List<string>();
            var ears = new TableSounds { near = p => 1 - (p - spot).magnitude / 20, close = (s, at, _, _) => close.Add($"{s} {at.x}"), far = (s, _, _, _) => far.Add(s) };
            void Run(float seconds) { for (float t = 0; t < seconds; t += .02f) { a.Ball.Step(.02f, true); b.Ball.Step(.02f, true); ears.Step(world.items.Values); } }
            Run(.1f); a.Ball.Throw(4); b.Ball.Throw(9); Run(RouletteBall.JumpAt - .1f); Assert.IsEmpty(close.Where(s => s.StartsWith("hop")));
            Run(1.6f); CollectionAssert.AreEqual(new[] { "hop -5" }, close.Where(s => s.StartsWith("hop"))); Assert.IsFalse(far.Contains("hop"));
            spot = b.transform.position; Run(.1f); Assert.AreEqual(1, close.Count(s => s.StartsWith("hop")), "yeni dinlenen masanın eski sıçrayışı duyulmaz");
        }

        // ---------- ses ----------
        static float[] Made(string name) => SoundKit.All.Single(s => s.name == name).make();
        static float Loud(float[] d, float at, float len) { int from = (int)(at * Synth.Hz), n = (int)(len * Synth.Hz); return d.Skip(from).Take(n).DefaultIfEmpty().Max(x => Mathf.Abs(x)); }

        [Test] public void The_sounds_fall_with_the_ball()
        {
            var w = Made("wheel"); float sit = RouletteBall.SitAt - RouletteBall.Grab; Assert.Greater(Loud(w, sit, .05f), Loud(w, sit - .07f, .05f) * 2, "komşu göze düşüş"); Assert.Less(Loud(w, sit + .25f, .4f), .02f, "sonrası sessiz");
            var h = Made("hop"); float fall = RouletteBall.Seconds - RouletteBall.JumpAt; Assert.Greater(Loud(h, 0, .03f), .02f, "kalkarken çıt"); Assert.Greater(Loud(h, fall, .05f), Loud(h, fall - .08f, .05f) * 3, "düşerken tok");
        }
    }
}
