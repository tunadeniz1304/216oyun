using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino.Tests
{
    public class ReactionMotionTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Random.State dice;
        bool off;

        [SetUp] public void Up()
        {
            dice = Random.state; off = PersonCast.Off; PersonCast.Off = false;
            Game.Close(); Random.InitState(766);
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("World").AddComponent<World>();
            crowd = Crowd.I = new GameObject("Crowd").AddComponent<Crowd>();
            world.data = Make.Day(new Staff()).Venue.hall;
            world.data.room.w = 16; world.data.room.d = 14;
        }

        [TearDown] public void Down()
        {
            Game.Close();
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
            PersonCast.Off = off; Random.state = dice;
        }

        Agent Person(Role role, string figure, float size, Vector2 pos = default)
        {
            var a = new GameObject(figure).AddComponent<Agent>();
            a.transform.SetParent(crowd.transform);
            var l = Look.For(role); l.figure = figure;
            a.Init(role, pos, true, l); crowd.all.Add(a);
            a.transform.localScale = Vector3.one * size;
            return a;
        }

        static Transform Joint(PersonBody b, string name) => b.GetComponentsInChildren<Transform>().First(j => j.name == name);
        static Vector3 Hand(Transform el) => el.TransformPoint(0, -.175f, .012f);

        [TestCase("doorman_cevdet", .88f, "guest_onur", 1.1f)]
        [TestCase("doorman_emre", 1.1f, "guest_ece", .88f)]
        public void Open_palm_stays_in_front_of_the_chest(string door, float ds, string guest, float gs)
        {
            var a = Person(Role.Doorman, door, ds, crowd.DoorInside + new Vector2(.2f, -.9f));
            var g = Person(Role.Guest, guest, gs, a.Pos + new Vector2(StaffFloor.StopGap, 0));
            a.worker = new Worker { role = "Doorman" };
            g.SendOut();
            StaffFloor.TurnAway(a.worker, g);
            var dir = (g.transform.position - a.transform.position).normalized;
            a.transform.forward = dir; g.transform.forward = -dir;
            var original = a.transform.position;
            var chest = Joint(g.body, "ShR");
            for (int i = 1; i <= 47; i++)
            {
                a.body.Advance(.05f); a.body.PoseAt(i * .05f); g.body.PoseAt(i * .05f);
                Assert.AreEqual(Gesture.Stop, a.body.Doing);
                if (i < 7 || i > 25) continue;
                Assert.AreSame(g.body, a.body.StoppedGuest);
                Assert.AreEqual(HandShape.Flat, a.body.handR);
                var wrist = Joint(a.body, "HandR");
                var palm = wrist.TransformPoint(0, -.035f, 0);
                Assert.Greater(Vector3.Dot(-wrist.up, Vector3.up), .98f);
                Assert.Greater(Vector3.Dot(-wrist.right, dir), .98f);
                Assert.Less(Abs(palm.y - (chest.position.y - .06f * gs)), .075f);
                Vector3 gap = g.transform.InverseTransformPoint(palm);
                Assert.That(gap.z, Is.InRange(.20f, .27f));
                Assert.Less(Abs(gap.x), .03f);
                Assert.Greater(Vector3.Dot(palm - Joint(a.body, "Hips").position, dir), .10f);
                Assert.AreEqual(original, a.transform.position);
            }
            a.body.Advance(.051f); a.body.PoseAt(2.401f);
            Assert.AreEqual(Gesture.None, a.body.Doing);
            Assert.AreEqual(0, a.transform.Find("Rig").localPosition.z, .001f);
        }

        PlacedItem Put(string type)
        {
            var d = Catalog.Get(type).NewData(); d.id = 1;
            world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[1] = p;
            return p;
        }

        [TestCase("slot", .42f)] [TestCase("videopoker", .36f)]
        [TestCase("rocket", .33f)] [TestCase("mines", .39f)]
        [TestCase("roulette", .2f)] [TestCase("blackjack", .2f)]
        [TestCase("poker", .21f)] [TestCase("barbut", .24f)]
        public void Reactions_clear_each_seat(string type, float edge)
        {
            var item = Put(type);
            foreach (float size in new[] { .88f, 1.1f })
            {
                var a = Person(Role.Guest, size < 1 ? "guest_ece" : "guest_onur", size);
                var b = a.body;
                var head = Joint(b, "Head"); var knee = Joint(b, "KnL");
                var elbows = new[] { Joint(b, "ElL"), Joint(b, "ElR") };
                var model = PersonFigure.Get(b.look.figure);
                foreach (var seat in item.seats.Where(s => s.spec.kind is SeatKind.Table or SeatKind.Slot))
                {
                    a.StartAt(seat); a.transform.rotation = Quaternion.Euler(0, seat.Yaw, 0);
                    float top = seat.spec.kind == SeatKind.Slot ? item.built.height : PersonBody.EdgeHeight(type);
                    if (!b.seated) b.TableLift(top, 1, .16f);
                    b.PoseAt(0); b.PoseAt(.4f);
                    var play = b.act;
                    foreach (var move in new[] { Gesture.Win, Gesture.Lose, Gesture.None })
                    {
                        b.act = move == Gesture.None ? Act.Cheer : play;
                        b.Play(move, HallCheer.SmallSeconds);
                        for (int i = 0; i < 39; i++)
                        {
                            if (i > 0) b.Advance(1f / 30);
                            b.PoseAt(1 + i / 30f);
                            float peak = -10;
                            foreach (var el in elbows)
                            {
                                Vector3 hand = Hand(el);
                                peak = Max(peak, hand.y - head.position.y);
                                Assert.Greater((hand - head.TransformPoint(0, .13f, 0)).magnitude, .16f * size);
                                foreach (var point in new[] { el.parent.position, el.position, hand, (hand + el.position) / 2 })
                                {
                                    Vector3 q = (a.transform.InverseTransformPoint(point) * size) / item.data.scale;
                                    float depth = Min(q.z - edge, top - q.y);
                                    Assert.LessOrEqual(depth, .001f, $"{type} {move} {i} {q}");
                                }
                                if (i == 16 && move == Gesture.Lose)
                                    Assert.Less(hand.y, el.parent.position.y - .22f * size);
                            }
                            if (i < 10 || i > 28) continue;
                            if (move != Gesture.Lose) Assert.Greater(peak, .18f * size);
                            else Assert.Less(head.forward.y, -.55f);
                            float foot = knee.TransformPoint(0, -model.joints[9].y, 0).y;
                            Assert.That(foot, Is.InRange(-.01f, b.seated ? .42f : .23f));
                        }
                        Assert.AreEqual(move, b.Doing);
                        b.Advance(.04f); Assert.AreEqual(Gesture.None, b.Doing);
                    }
                    seat.user = null;
                }
            }
        }

        [Test] public void Neighbours_raise_a_fist_without_leaving_their_places()
        {
            var item = Put("barbut");
            var seats = item.seats.Where(s => s.spec.kind == SeatKind.Table).Take(2).ToArray();
            var a = Person(Role.Guest, "guest_onur", 1.1f);
            var b = Person(Role.Guest, "guest_ece", .88f);
            a.StartAt(seats[0]); b.StartAt(seats[1]);
            a.Step(.02f); b.Step(.02f);
            b.body.PoseAt(0);
            var cheer = new HallCheer();
            Assert.IsTrue(cheer.React(a, item, 0));
            CollectionAssert.Contains(cheer.Watching, b);
            var glance = b.GetComponent<Glance>();
            var l = Joint(b.body, "ElL"); var r = Joint(a.body, "ElR");
            float peak = 0;
            for (int i = 1; i <= 60; i++)
            {
                a.Step(.05f); b.Step(.05f);
                a.body.PoseAt(i * .05f); b.body.PoseAt(i * .05f); glance.Step(.05f);
                if (i <= 42) Assert.AreEqual(Act.Cheer, a.body.act);
                if (i < 4 || i > 26) continue;
                peak = Max(peak, Hand(l).y - Joint(b.body, "Head").position.y);
                Assert.Greater(Vector3.Distance(Hand(l), Hand(r)), .075f);
                Assert.AreEqual(seats[0].Pos, a.transform.position);
                Assert.AreEqual(seats[1].Pos, b.transform.position);
            }
            Assert.Greater(peak, .14f);
            Assert.AreEqual(Act.PlayTable, a.body.act);
        }

        [Test] public void Blocks_keep_the_old_arm_angles()
        {
            PersonCast.Off = true;
            var b = Person(Role.Guest, "guest_ece", 1).body;
            b.act = Act.PlaySlot;
            b.Play(Gesture.Win, 1.3f); b.Advance(.5f); b.PoseAt(.5f);
            Assert.Less(Quaternion.Angle(Joint(b, "ShR").localRotation, Quaternion.Euler(-62 + Sin(7) * 12, -6, 12)), .1f);
            b.Play(Gesture.Lose, 1.3f); b.Advance(.5f); b.PoseAt(.5f);
            Assert.AreEqual(.45f + .085f - .012f, Joint(b, "Hips").localPosition.y, .001f);
            var d = Person(Role.Doorman, "doorman_pelin", 1).body;
            d.Play(Gesture.Stop, 1.8f); d.Advance(.6f); d.PoseAt(.6f);
            Assert.Less(Quaternion.Angle(Joint(d, "ShR").localRotation, Quaternion.Euler(-92, 0, 4)), .1f);
        }
    }
}
