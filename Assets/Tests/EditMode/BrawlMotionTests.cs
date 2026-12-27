using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class BrawlMotionTests
    {
        World world, oldWorld;
        Crowd crowd, oldCrowd;
        StoryUI oldUI;
        Game game;
        Random.State dice;
        Staff staff;
        NightShift shift;
        Events events;

        [SetUp] public void Up()
        {
            dice = Random.state;
            Game.Close();
            PersonCast.Off = false;
            StaffFloor.DropErrands();
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            World.I = world = new GameObject("World").AddComponent<World>();
            Crowd.I = crowd = new GameObject("Crowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            staff = new Staff();
            shift = new NightShift();
            events = new Events(new DrunkEvent(), new BrawlEvent(), new BrawlCard());
            game = Make.Map(staff, shift, new NightFloor(), events);
            game.Core.seed = 1;
            Assert.IsTrue(game.MoveIn(Make.Room(), 1500));
            world.data = game.Venue.hall;
            world.data.room.w = 14;
            world.data.room.d = 12;
            Random.InitState(1);
        }

        [TearDown] public void Down()
        {
            Game.Close();
            StaffFloor.DropErrands();
            PersonCast.Off = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
            Random.state = dice;
        }

        PersonBody Body(string name, float scale)
        {
            var b = new GameObject(name).AddComponent<PersonBody>();
            b.transform.SetParent(crowd.transform);
            var look = Look.For(Role.Guest);
            look.figure = name;
            b.Init(look);
            b.transform.localScale = Vector3.one * scale;
            return b;
        }

        static Transform Joint(PersonBody b, string name) => b.GetComponentsInChildren<Transform>().First(x => x.name == name);

        // Ayakkabının tabanındaki gerçek noktaları diz uzayında örnekle.
        class Shoe
        {
            readonly Transform knee;
            readonly Vector3[] points;
            public Shoe(PersonBody b, bool right)
            {
                knee = Joint(b, right ? "KnR" : "KnL");
                var joint = PersonFigure.Get(b.look.figure).joints[right ? 10 : 9];
                points = b.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh.vertices
                    .Where(v => v.y < .045f && (v.x > 0) == right).Select(v => v - joint).ToArray();
            }
            public Vector3 Lowest() => points.Select(v => knee.TransformPoint(v)).OrderBy(v => v.y).First();
        }

        [TestCase("guest_ece", .88f)]
        [TestCase("guest_onur", 1.1f)]
        public void Stagger_has_support_and_the_head_stays_over_the_feet(string name, float scale)
        {
            var b = Body(name, scale);
            b.tipsy = 1;
            var head = Joint(b, "Head");
            var left = new Shoe(b, false); var right = new Shoe(b, true);
            foreach (var act in new[] { Act.Idle, Act.Walk })
            {
                b.act = act;
                float low = 1, high = -1;
                Vector3 prevL = default, prevR = default;
                for (int i = 0; i < 360; i++)
                {
                    if (act == Act.Walk)
                    {
                        b.transform.position += Vector3.forward * .012f;
                        b.Step(.012f, 0);
                    }
                    b.PoseAt(i / 60f);
                    var l = left.Lowest(); var r = right.Lowest();
                    Assert.That(Mathf.Min(l.y, r.y), Is.InRange(-.009f, .015f));
                    if (i > 0 && act == Act.Walk)
                        Assert.Less(Mathf.Min(Mathf.Abs(l.z - prevL.z), Mathf.Abs(r.z - prevR.z)), .014f);
                    prevL = l; prevR = r;
                    Vector3 top = head.TransformPoint(0, .12f, 0);
                    Vector3 lean = Vector3.ProjectOnPlane(top - (l + r) * .5f, Vector3.up);
                    Assert.Less(lean.magnitude, top.y * .35f);
                    Assert.Greater(Vector3.Dot(head.forward, Vector3.forward), .75f);
                    low = Mathf.Min(low, top.x); high = Mathf.Max(high, top.x);
                }
                Assert.Greater(high - low, .18f * scale);
            }
        }

        // Dirsekten yumruğa kadar taranan küreler ile gövde kapsülü arasındaki boşluk.
        static float Clearance(PersonBody a, PersonBody b, bool right)
        {
            var el = Joint(a, right ? "ElR" : "ElL");
            var torso = Joint(b, "Torso");
            var fig = PersonFigure.Get(a.look.figure);
            var hand = fig.Hand(right);
            var end = el.TransformPoint(hand.wrist + Vector3.down * (hand.fist - .031f));
            float min = 10;
            for (int i = 0; i <= 16; i++)
            {
                Vector3 p = torso.InverseTransformPoint(Vector3.Lerp(el.position, end, i / 16f));
                p.y -= Mathf.Clamp(p.y, .06f, PersonFigure.Get(b.look.figure).joints[4].y - figHeight(b));
                min = Mathf.Min(min, (p.magnitude - b.ChestDepth) * b.transform.lossyScale.y - .031f * a.transform.lossyScale.y);
            }
            return min;
            static float figHeight(PersonBody body) => PersonFigure.Get(body.look.figure).joints[0].y;
        }

        [TestCase("guest_ece", .88f, "guest_onur", 1.1f)]
        [TestCase("guest_onur", 1.1f, "guest_arda", 1.1f)]
        [TestCase("guest_ece", .88f, "local_huseyin", .88f)]
        public void Blows_alternate_without_crossing_the_chest(string one, float sa, string two, float sb)
        {
            var a = Body(one, sa); var b = Body(two, sb);
            a.rival = b; b.rival = a; b.second = true;
            float gap = a.FightGap(b);
            Assert.That(gap, Is.InRange(.37f, .9f));
            b.transform.SetPositionAndRotation(Vector3.forward * gap, Quaternion.Euler(0, 180, 0));
            a.act = b.act = Act.Fight;
            var shoes = new[] { new Shoe(a, false), new Shoe(a, true), new Shoe(b, false), new Shoe(b, true) };
            int last = 0, hits = 0; float ax = 9, bx = 9;
            for (int i = 0; i < 144; i++)
            {
                a.exchange = b.exchange = i / 60f;
                a.PoseAt(a.exchange); b.PoseAt(b.exchange + 7);
                float x = Clearance(a, b, true), y = Clearance(b, a, true);
                ax = Mathf.Min(ax, x); bx = Mathf.Min(bx, y);
                Assert.GreaterOrEqual(Mathf.Min(x, y), -.003f, $"kare {i}");
                Assert.Greater(Mathf.Min(Clearance(a, b, false), Clearance(b, a, false)), 0);
                Assert.Greater(Mathf.Max(x, y), .065f);
                int now = x < .055f ? 1 : y < .055f ? 2 : 0;
                if (now != 0 && now != last) { Assert.AreEqual(1 + hits % 2, now); hits++; last = now; }
                foreach (var foot in shoes) Assert.That(foot.Lowest().y, Is.InRange(-.008f, .014f));
            }
            Assert.AreEqual(4, hits, $"en yakın {ax:0.000} / {bx:0.000}, ara {gap:0.000}");
        }

        [Test] public void Old_body_ignores_tipsy_and_keeps_the_old_fighting_stance()
        {
            PersonCast.Off = true;
            var b = Body("guest_onur", 1);
            b.act = Act.Walk; b.PoseAt(1);
            var head = Joint(b, "Head"); var before = head.position;
            b.tipsy = 1; b.PoseAt(1);
            Assert.Less(Vector3.Distance(before, head.position), .0001f);
            b.act = Act.Fight; b.PoseAt(1);
            Assert.Less(Quaternion.Angle(Joint(b, "LegL").localRotation, Quaternion.Euler(-14, 0, 0)), .01f);
        }
    }
}
