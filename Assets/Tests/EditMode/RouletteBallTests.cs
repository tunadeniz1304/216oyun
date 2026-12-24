using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Rulet topu ve duvar saati (#422).
    public class RouletteBallTests
    {
        GameObject root; Transform wheel, ball; RouletteBall r;

        [SetUp] public void Up()
        {
            root = new GameObject("Table"); wheel = new GameObject("wheel").transform; ball = new GameObject("ball").transform;
            wheel.SetParent(root.transform, false); ball.SetParent(root.transform, false); wheel.localPosition = new Vector3(-1, .8f, 0);
            r = new RouletteBall(wheel, ball, 5);
        }
        [TearDown] public void Down() { Object.DestroyImmediate(root); Game.Close(); }

        void Run(float seconds, bool playing, float dt = .02f) { for (float t = 0; t < seconds; t += dt) r.Step(dt, playing); }
        /// Topun çarkın içindeki açısı, sahnedeki yerlerinden.
        float Seen() { var p = Quaternion.Inverse(wheel.localRotation) * (ball.localPosition - wheel.localPosition); return Mathf.Repeat(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, 360); }
        float Away() { var p = ball.localPosition - wheel.localPosition; return new Vector2(p.x, p.z).magnitude; }

        [Test] public void The_ball_lands_in_the_middle_of_its_pocket_and_stays()
        {
            foreach (int pocket in new[] { 0, 17, 35, 4 })
            {
                r.Throw(pocket); Assert.IsTrue(r.Spinning); Run(RouletteBall.Seconds + .1f, true);
                Assert.IsFalse(r.Spinning); Assert.AreEqual(pocket, r.Number); Assert.AreEqual(0, Mathf.DeltaAngle(pocket * 10 + 5, Seen()), .5f); Assert.Less(Away(), .25f, "gözde");
                Run(RouletteBall.Rest, true); Assert.AreEqual(0, Mathf.DeltaAngle(pocket * 10 + 5, Seen()), .5f, "çarkla birlikte döner");
            }
        }

        [Test] public void It_runs_against_the_wheel_and_slows_down()
        {
            Run(3, true); r.Throw(20); float last = Seen(), before = float.MaxValue, far = 0;
            for (int i = 0; i < 10; i++)
            {
                float way = 0; for (int s = 0; s < 10; s++) { r.Step(.03f, true); way += Mathf.DeltaAngle(Seen(), last); last = Seen(); }
                if (i is > 0 and < 9) { Assert.Greater(way, 0, "çarkın tersine"); Assert.Less(way, before, "yavaşlıyor"); before = way; }
                far = Mathf.Max(far, Away());
            }
            Assert.Greater(far, .3f, "kenarda koşar"); Assert.Greater(r.Speed, 0);
        }

        [Test] public void A_new_throw_starts_where_the_ball_lies()
        {
            r.Throw(9); Run(RouletteBall.Seconds + RouletteBall.Rest + .1f, true); var was = ball.localPosition; r.Throw(30); r.Step(.001f, true);
            Assert.Less((ball.localPosition - was).magnitude, .02f, "yerinden sıçramaz");
        }

        [Test] public void Hands_during_a_throw_do_not_restart_it() { r.Throw(3); Run(1, true); r.Throw(12); Assert.AreEqual(3, r.Number); Run(2.2f, true); r.Throw(12); Assert.AreEqual(3, r.Number, "yeni düştü"); Run(1, true); r.Throw(12); Assert.AreEqual(12, r.Number); }

        [Test] public void The_wheel_stops_when_nobody_plays()
        {
            Assert.AreEqual(0, r.Speed, "boş masada hiç dönmez"); Run(2, false); Assert.AreEqual(0, r.Speed);
            Run(3, true); Assert.Greater(r.Speed, 50); r.Throw(8); Run(1, false); Assert.IsTrue(r.Spinning); Assert.Greater(r.Speed, 50, "atılan top bitene kadar döner"); Run(5, false); Assert.AreEqual(0, r.Speed);
            var turn = wheel.localRotation; var at = ball.localPosition; Run(2, false); Assert.AreEqual(turn, wheel.localRotation); Assert.AreEqual(at, ball.localPosition);
        }

        /// 3x hızda ve takılan karede de aynı göze düşer; duraklatınca kımıldamaz.
        [TestCase(.15f)] [TestCase(.05f)] [TestCase(.004f)] public void Speed_and_pause_do_not_break_it(float dt)
        {
            r.Throw(22); Run(1, true, dt); var at = ball.localPosition; for (int i = 0; i < 50; i++) r.Step(0, true); Assert.AreEqual(at, ball.localPosition); Assert.IsTrue(r.Spinning);
            Run(2.3f, true, dt); Assert.IsFalse(r.Spinning); Assert.AreEqual(0, Mathf.DeltaAngle(225, Seen()), .5f);
        }

        [Test] public void The_ball_is_a_part_of_its_own()
        {
            var b = Catalog.Build(Catalog.Get("roulette").NewData()); Assert.IsTrue(b.partMeshes.Exists(p => p.kind == "wheel") && b.partMeshes.Exists(p => p.kind == "ball"));
            var w = b.partMeshes.Find(p => p.kind == "wheel").pos; var at = b.partMeshes.Find(p => p.kind == "ball").pos - w; Assert.AreEqual(.245f, new Vector2(at.x, at.z).magnitude, .005f, "eski modlarda yeri aynı");
        }

        // ---------- duvar saati ----------
        [Test] public void The_hall_clock_shows_the_time_on_the_top_bar()
        {
            var g = Make.Day(); Assert.AreEqual(21 * 60, g.Minutes, "gündüz dokuzda durur"); g.OpenNight(); Assert.AreEqual("21:00", g.ClockText); bool half = false;
            while (g.Phase == Phase.Night) { Assert.AreEqual($"{g.Minutes / 60 % 24:00}:{g.Minutes % 60:00}", g.ClockText); half |= g.ClockText == "23:40" && g.Minutes == 23 * 60 + 40; g.Tick(.5f); }
            Assert.IsTrue(half); Assert.AreEqual(27 * 60, g.Minutes);
        }
    }
}
