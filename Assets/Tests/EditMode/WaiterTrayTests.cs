using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Garson (#764): bardak el varana kadar tepside durur, tepsi avucun üstündedir ve parmak tabaktan geçmez.
    public class WaiterTrayTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; Random.State dice;

        [SetUp] public void Up()
        {
            PersonCast.Off = false; Game.Close(); dice = Random.state; (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.data = Make.Day(new Staff()).Venue.hall; Random.InitState(5);
        }

        [TearDown] public void Down()
        {
            Game.Close(); Random.state = dice;
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        PersonBody Body(Role r, Vector3 at = default, float yaw = 0)
        {
            var b = new GameObject(r.ToString()).AddComponent<PersonBody>(); b.transform.SetParent(crowd.transform);
            b.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); b.Init(Look.For(r)); b.PoseAt(0); return b;
        }
        static Transform Part(PersonBody b, string name) => b.GetComponentsInChildren<Transform>().First(t => t.name == name);

        /// Sol elin tabağın dibinden yukarı çıkan en yüksek noktası ve elin en üst noktasıyla tabak arası (metre).
        static (float through, float gap) Fingers(PersonBody b)
        {
            var hand = Part(b, "HandL"); var tray = b.transform.Find("Tray"); float top = -9;
            foreach (var v in hand.GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                var p = tray.InverseTransformPoint(hand.TransformPoint(v));
                if (new Vector2(p.x, p.z).magnitude < .165f) top = Mathf.Max(top, p.y);
            }
            return (top, -top);
        }

        [Test] public void No_finger_goes_through_the_plate([Values(Act.Idle, Act.Walk, Act.Serve, Act.Look)] Act act)
        {
            for (int who = 0; who < 4; who++)
            {
                var b = Body(Role.Waiter, default, 40 * who); b.act = act;
                for (float t = 0; t < 13; t += .4f)
                {
                    b.PoseAt(t); var (through, gap) = Fingers(b);
                    Assert.AreEqual(HandShape.Flat, b.handL);
                    Assert.LessOrEqual(through, .002f, $"{act} {t:0.0}: parmak tabağın içinde");
                    Assert.Less(gap, .012f, $"{act} {t:0.0}: tepsi elin üstünde havada");
                }
            }
        }

        /// Birine bakarken gövde döner (Glance): tepsi elin üstünde kalır.
        [Test] public void The_tray_follows_the_hand_when_the_waiter_looks_aside()
        {
            var a = new GameObject("Waiter").AddComponent<Agent>(); a.transform.SetParent(crowd.transform); a.worker = new Worker { role = "Waiter" }; a.Init(Role.Waiter, Vector2.zero, true); a.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); var b = a.body; b.PoseAt(1);
            var glance = Glance.At(a, new Vector3(3, 0, .2f), 0, 5, true);
            for (int i = 0; i < 30; i++)
            {
                b.PoseAt(1); glance.Step(.05f); var (through, gap) = Fingers(b);
                Assert.LessOrEqual(through, .002f, $"{i}: parmak tabağın içinde"); Assert.Less(gap, .012f, $"{i}: tepsi havada");
                var palm = Part(b, "HandL").TransformPoint(new Vector3(0, -.05f, 0)) - b.transform.Find("Tray").position; palm.y = 0;
                Assert.Less(palm.magnitude, .02f, $"{i}: tepsi elin yanında kaldı");
            }
            Assert.Greater(Mathf.Abs(glance.Yaw), 30);
        }

        [Test] public void The_glass_waits_on_the_tray_until_the_hand_touches_it([Values(0, 1, 2)] int before)
        {
            var guest = Body(Role.Guest, new Vector3(0, 0, .8f), 180); var b = Body(Role.Waiter); const float dt = 1 / 60f, sec = StaffFloor.GiveSeconds;
            for (int i = 0; i < before; i++) { b.LiftGlass(sec); b.HandTo(guest); b.Advance(9); guest.Advance(9); b.PoseAt(0); }
            int had = b.TrayGlasses; Assert.AreEqual(PersonBody.FullTray - before, had);
            b.LiftGlass(sec); guest.TakeFrom(b, sec); bool grabbed = false; Vector3 last = b.GlassAt; float up = last.y;
            for (float t = 0; t < sec * PersonBody.MeetAt; t += dt)
            {
                b.Advance(dt); guest.Advance(dt); b.PoseAt(t); guest.PoseAt(t);
                Assert.LessOrEqual(Fingers(b).through, .002f, $"{t:0.00}: parmak tabağın içinde");
                if (b.GlassWaits) { Assert.IsFalse(b.GlassShown, $"{t:0.00}: bardak erken elde"); Assert.AreEqual(had, b.TrayGlasses); }
                else
                {
                    if (!grabbed) { float far = (b.GlassAt - Part(b, "HandR").position).magnitude; Assert.Less(far, .11f, $"{before}: el bardağa varmadı"); }
                    grabbed = true; Assert.IsTrue(b.GlassShown); Assert.AreEqual(had - 1, b.TrayGlasses);
                }
                if (t > dt) Assert.Less((b.GlassAt - last).magnitude, .09f, $"{t:0.00}: bardak sıçradı");
                last = b.GlassAt;
            }
            Assert.IsTrue(grabbed);
            b.HandTo(guest); b.PoseAt(1); Assert.IsFalse(b.GlassShown); Assert.AreEqual(had - 1, b.TrayGlasses); Assert.IsTrue(guest.HasGlass);
        }

        [Test] public void The_old_body_lifts_the_glass_at_once()
        {
            PersonCast.Off = true;
            try { var b = Body(Role.Waiter); b.LiftGlass(1); b.PoseAt(0); Assert.IsFalse(b.GlassWaits); Assert.IsTrue(b.GlassShown); Assert.AreEqual(PersonBody.FullTray - 1, b.TrayGlasses); }
            finally { PersonCast.Off = false; }
        }
    }
}
