using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Personelin eksik hareketleri (görev F): tepsi, süpürge, şarkıcı, güvenlik ve eski gövde.
    public class PersonStaffTests
    {
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd; Random.State dice;

        [SetUp] public void Up()
        {
            PersonCast.Off = false; Game.Close(); dice = Random.state; oldWorld = World.I; oldCrowd = Crowd.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            var g = Make.Day(new Staff());
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
            Random.InitState(17);
        }

        [TearDown] public void Down()
        {
            PersonCast.Off = false; Game.Close(); Random.state = dice;
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        static Look LookFor(Role role, string figure)
        {
            var l = Look.For(role);
            l.role = role; l.figure = figure; l.build = Build.Normal;
            l.style = Hair.Short; l.beard = false; l.mustache = false; l.glasses = false; l.hat = Hat.None; l.skirt = false;
            return l;
        }

        PersonBody Body(Look l, float yaw = 0f)
        {
            var b = new GameObject("Body").AddComponent<PersonBody>();
            b.transform.SetParent(crowd.transform);
            b.transform.rotation = Quaternion.Euler(0, yaw, 0);
            b.Init(l); b.PoseAt(0f); return b;
        }

        static Transform Joint(PersonBody b, string name) => b.GetComponentsInChildren<Transform>().First(t => t.name == name);
        static Vector3 PalmAt(PersonBody b, bool right) => (right ? Joint(b, "ElR") : Joint(b, "ElL")).TransformPoint(new Vector3(0, -.175f, .012f));

        [Test] public void Waiter_tray_rests_horizontally_on_the_palm()
        {
            var b = Body(LookFor(Role.Waiter, "waiter_kadir"), 32f);
            var tray = b.transform.Find("Tray"); Assert.IsNotNull(tray, "garson tepside");
            foreach (var act in new[] { Act.Idle, Act.Serve })
            {
                b.act = act; if (act == Act.Serve) { b.walkSpeed = 1.1f; b.Step(.08f, 0f); }
                for (float t = 0; t < 14; t += .35f)
                {
                    b.PoseAt(t);
                    Vector3 palm = PalmAt(b, false), d = tray.position - palm;
                    Assert.That(d.magnitude, Is.LessThanOrEqualTo(.04f), $"{act} t={t:0.00}: tepsi avuçtan {d.magnitude:0.000} uzakta");
                    Assert.Greater(d.y, -.005f, $"{act} t={t:0.00}: tepsi avucun üstünde değil");
                    Assert.Less(Vector3.Angle(tray.up, Vector3.up), 2f, $"{act} t={t:0.00}: tepsi yatay değil");
                }
            }
        }

        [Test] public void Both_hands_grip_the_broom_shaft()
        {
            var b = Body(LookFor(Role.Janitor, "janitor_sevim"), 40f);
            b.act = Act.Sweep;
            var broom = b.transform.Find("Broom"); Assert.IsNotNull(broom, "temizlikçinin süpürgesi");
            for (float t = 0; t < 24; t += .2f)
            {
                b.PoseAt(t);
                foreach (bool right in new[] { false, true })
                {
                    Vector3 local = broom.InverseTransformPoint(PalmAt(b, right));
                    float radial = Mathf.Sqrt(local.x * local.x + local.z * local.z);
                    Assert.That(radial, Is.LessThanOrEqualTo(.025f), $"t={t:0.00} {(right ? "sağ" : "sol")} el saptan {radial:0.000} uzakta");
                    Assert.That(local.y, Is.InRange(-.34f, .45f), $"t={t:0.00} el sap boyunda değil");
                }
            }
        }

        [Test] public void Singer_holds_the_microphone_below_the_face()
        {
            var b = Body(LookFor(Role.Singer, "singer_ayla"), 25f);
            b.act = Act.Sing;
            var head = Joint(b, "Head");
            for (float t = 0; t < 16; t += .25f)
            {
                b.PoseAt(t);
                Vector3 mouth = head.TransformPoint(new Vector3(0f, .109f, .174f));
                Vector3 palm = PalmAt(b, true);
                Assert.GreaterOrEqual(mouth.y - palm.y, .10f, $"t={t:0.00}: el ağızdan en az 10 cm aşağıda değil");
                Vector3 body = b.transform.InverseTransformPoint(palm);
                Assert.That(body.y, Is.InRange(.70f, .80f), $"t={t:0.00}: mikrofon eli göğüs üstünde değil");
                Assert.That(body.z, Is.InRange(.16f, .24f), $"t={t:0.00}: mikrofon eli önde değil");
                Vector3 hl = head.InverseTransformPoint(palm);
                Assert.Less(hl.y, .02f, $"t={t:0.00}: el yüzü kapatıyor");
            }
        }

        PlacedItem Piano()
        {
            var d = Catalog.Get("piano").NewData(); d.id = 1; d.x = 0; d.z = 0; world.data.items.Add(d);
            var p = new GameObject("piano").AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[1] = p; return p;
        }

        [Test] public void Pianist_both_hands_rest_above_the_keys()
        {
            var piano = Piano();
            var seat = piano.seats.First(s => s.spec.kind == SeatKind.Pianist);
            var b = Body(LookFor(Role.Pianist, "pianist_ekrem"));
            b.transform.SetPositionAndRotation(seat.Pos, Quaternion.Euler(0, seat.Yaw, 0));
            b.act = Act.Piano; b.seatHeight = seat.Height;
            float keyTop = piano.transform.TransformPoint(new Vector3(0f, .55f, 0f)).y;
            for (float t = 0; t < 16; t += .25f)
            {
                b.PoseAt(t);
                Vector3 l = b.transform.InverseTransformPoint(PalmAt(b, false));
                Vector3 r = b.transform.InverseTransformPoint(PalmAt(b, true));
                Assert.That(l.x, Is.InRange(-.16f, -.05f), $"t={t:0.00}: sol el tuşlarda değil");
                Assert.That(r.x, Is.InRange(.05f, .16f), $"t={t:0.00}: sağ el tuşlarda değil");
                Assert.That(l.z, Is.InRange(.23f, .33f), $"t={t:0.00}: sol el klavyede değil");
                Assert.That(r.z, Is.InRange(.23f, .33f), $"t={t:0.00}: sağ el klavyede değil");
                Assert.That(PalmAt(b, false).y - keyTop, Is.InRange(.01f, .075f), $"t={t:0.00}: sol el tuş hizasında değil");
                Assert.That(PalmAt(b, true).y - keyTop, Is.InRange(.01f, .075f), $"t={t:0.00}: sağ el tuş hizasında değil");
            }
        }

        [Test] public void Cashier_stands_on_a_step_and_keeps_hands_below_the_head()
        {
            foreach (var figure in new[] { "cashier_aylin", "cashier_erol", "cashier_merve", "cashier_tarik" })
            {
                var b = Body(LookFor(Role.Cashier, figure));
                b.act = Act.Tend;
                var head = Joint(b, "Head");
                for (float t = 0; t < 2.5f; t += .1f)
                {
                    b.PoseAt(t);
                    if (t < .5f) continue;
                    Assert.That(b.StandLift, Is.InRange(.15f, .351f), $"{figure}: basamak yükselmesi {b.StandLift:0.000}");
                    Assert.IsTrue(b.StepShown, $"{figure}: basamak görünmüyor");
                    float headY = head.position.y;
                    foreach (bool right in new[] { false, true })
                    {
                        Vector3 palm = PalmAt(b, right);
                        Assert.GreaterOrEqual(headY - palm.y, .10f, $"{figure} t={t:0.0}: {(right ? "sağ" : "sol")} el baş hizasında");
                        Assert.Greater(palm.y, .93f, $"{figure} t={t:0.0}: el bankonun üstünde değil");
                    }
                }
            }
        }

        [Test] public void Guard_makes_at_least_two_kinds_of_moves_in_a_minute()
        {
            var b = Body(LookFor(Role.Guard, "guard_kadir"));
            b.act = Act.Idle;
            var head = Joint(b, "Head");
            bool earpiece = false, crossed = false; float minYaw = 0f, maxYaw = 0f;
            for (float t = 0; t < 60; t += .15f)
            {
                b.PoseAt(t);
                Vector3 r = PalmAt(b, true), l = PalmAt(b, false);
                Vector3 ear = head.TransformPoint(new Vector3(.155f, .105f, .025f));
                if ((r - ear).magnitude < .06f) earpiece = true;
                Vector3 rl = b.transform.InverseTransformPoint(r), ll = b.transform.InverseTransformPoint(l);
                if (rl.x < -.02f && ll.x > .02f && rl.z > .07f && ll.z > .07f && rl.z < .20f && ll.z < .20f && rl.y > .54f && rl.y < .69f && ll.y > .54f && ll.y < .69f) crossed = true;
                float yaw = Mathf.DeltaAngle(0f, head.localEulerAngles.y);
                if (yaw < minYaw) minYaw = yaw; if (yaw > maxYaw) maxYaw = yaw;
            }
            bool scanned = maxYaw - minYaw > 20f;
            int moves = (earpiece ? 1 : 0) + (crossed ? 1 : 0) + (scanned ? 1 : 0);
            Assert.GreaterOrEqual(moves, 2, $"kulaklık {earpiece}, kollar {crossed}, tarama {scanned}");
        }

        [Test] public void Old_body_keeps_its_old_poses_and_props()
        {
            PersonCast.Off = true;
            var waiter = Body(LookFor(Role.Waiter, "waiter_kadir"));
            waiter.act = Act.Idle; waiter.PoseAt(1.3f);
            var wTray = waiter.transform.Find("Tray"); Assert.IsNotNull(wTray);
            Vector3 oldTray = Joint(waiter, "ElL").TransformPoint(new Vector3(0, -.19f, .03f));
            Assert.Less((wTray.position - oldTray).magnitude, .001f, "eski garson tepsisi eski yerinde");
            Assert.Less(Quaternion.Angle(wTray.rotation, waiter.transform.rotation), .1f);

            var janitor = Body(LookFor(Role.Janitor, "janitor_sevim"), 20f);
            janitor.act = Act.Sweep;
            var broom = janitor.transform.Find("Broom"); Assert.IsNotNull(broom);
            Vector3 hand = new Vector3(0, -.16f, .006f);
            for (float t = 0; t < 6; t += .7f)
            {
                janitor.PoseAt(t);
                Vector3 a = janitor.transform.InverseTransformPoint(Joint(janitor, "ElL").TransformPoint(hand));
                Vector3 b = janitor.transform.InverseTransformPoint(Joint(janitor, "ElR").TransformPoint(hand));
                Vector3 upper = a.y > b.y ? a : b, dir = ((a.y > b.y ? b : a) - upper).normalized;
                dir.y = Mathf.Min(dir.y, -.75f); dir.Normalize();
                float length = upper.y / -dir.y;
                Vector3 at = upper + dir * (length - .4f);
                Assert.Less((broom.localPosition - at).magnitude, .001f, $"eski süpürge t={t:0.0}");
                Assert.Less(Quaternion.Angle(broom.localRotation, Quaternion.FromToRotation(Vector3.down, dir)), .5f);
            }

            var guard = Body(LookFor(Role.Guard, "guard_kadir"));
            guard.act = Act.Idle;
            for (float t = 0; t < 30; t += 1.1f)
            {
                guard.PoseAt(t);
                Assert.AreEqual(18f, Mathf.DeltaAngle(0f, Joint(guard, "ShR").localEulerAngles.x), .1f, "eski güvenlik eski pozunda");
                Assert.AreEqual(-38f, Mathf.DeltaAngle(0f, Joint(guard, "ElR").localEulerAngles.x), .1f);
            }

            var singer = Body(LookFor(Role.Singer, "singer_ayla"));
            singer.act = Act.Sing;
            for (float t = 0; t < 4; t += 1f)
            {
                singer.PoseAt(t);
                Assert.Less(Quaternion.Angle(Quaternion.Euler(-78f, -20f, 0f), Joint(singer, "ShR").localRotation), .1f, "eski şarkıcı eski pozunda");
                Assert.Less(Quaternion.Angle(Quaternion.Euler(-92f, 0f, 0f), Joint(singer, "ElR").localRotation), .1f, "eski şarkıcı dirseği eski açıda");
            }
        }
    }
}
