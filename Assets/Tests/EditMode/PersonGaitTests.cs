using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Yürüyüş, ayakta duruş ve oturup kalkma (PersonGait).
    public class PersonGaitTests
    {
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd; Random.State dice;

        [SetUp] public void Up()
        {
            PersonCast.Off = false; Game.Close(); dice = Random.state; oldWorld = World.I; oldCrowd = Crowd.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            var g = Make.Day(new Staff());
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12; Rebuild();
        }

        [TearDown] public void Down()
        {
            PersonCast.Off = false; Game.Close(); Random.state = dice;
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd;
        }

        void Rebuild() => world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
        PlacedItem Put(string type, int id, float x, float z)
        {
            var d = Catalog.Get(type).NewData(); d.id = id; d.x = x; d.z = z; world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[id] = p; Rebuild(); return p;
        }

        static Look LookFor(Role role, string figure, Pal hair = Pal.Hair1, Build build = Build.Normal)
        {
            var l = Look.For(role);
            l.role = role; l.figure = figure; l.hair = hair; l.build = build;
            l.style = Hair.Short; l.beard = false; l.mustache = false; l.glasses = false; l.hat = Hat.None; l.skirt = false;
            return l;
        }

        PersonBody Body(Look l)
        {
            var b = new GameObject("Body").AddComponent<PersonBody>();
            b.transform.SetParent(crowd.transform);
            b.Init(l); b.PoseAt(0f); return b;
        }

        static Transform Joint(PersonBody b, string name) => b.GetComponentsInChildren<Transform>().First(t => t.name == name);
        static float E(Transform t, int axis)
        {
            var v = t.localEulerAngles;
            return Mathf.DeltaAngle(0f, axis == 0 ? v.x : axis == 1 ? v.y : v.z);
        }
        static void Walk(PersonBody b)
        {
            b.act = Act.Walk; b.walkSpeed = 1.1f;
            for (int i = 0; i < 12; i++) b.Step(.08f, 0f);
            b.PoseAt(.5f);
        }

        [Test] public void The_same_person_always_walks_the_same_way()
        {
            var a = Body(LookFor(Role.Guest, "guest_onur"));
            Random.InitState(999);
            var b = Body(LookFor(Role.Guest, "guest_onur"));
            Assert.AreEqual(a.gait.step, b.gait.step, 1e-4f); Assert.AreEqual(a.gait.bounce, b.gait.bounce, 1e-4f);
            Assert.AreEqual(a.gait.arms, b.gait.arms, 1e-4f); Assert.AreEqual(a.gait.shoulders, b.gait.shoulders, 1e-4f);
            Assert.AreEqual(a.gait.lean, b.gait.lean, 1e-4f); Assert.AreEqual(a.gait.sway, b.gait.sway, 1e-4f);
            Assert.AreEqual(a.gait.head, b.gait.head, 1e-4f);
            Walk(a); Walk(b);
            foreach (var n in new[] { "LegL", "LegR", "KnL", "KnR", "ShL", "ShR", "Torso" })
                Assert.AreEqual(E(Joint(a, n), 0), E(Joint(b, n), 0), .25f, n + " aynı kişide değişti");
        }

        [Test] public void Security_and_elder_walk_differently()
        {
            var guard = Body(LookFor(Role.Guard, "guard_kadir"));
            var elder = Body(LookFor(Role.Guest, "who_hasan", Pal.Hair6));
            Assert.IsTrue(elder.look.Elder);
            Assert.Greater(guard.gait.shoulders, elder.gait.shoulders + 4f, "güvenlik geniş omuzlu");
            Assert.Greater(elder.gait.lean, guard.gait.lean + 2f, "yaşlı öne eğik");
            Assert.Less(elder.gait.step, guard.gait.step - .2f, "yaşlı kısa adım");
            Walk(guard); Walk(elder);
            Assert.Greater(E(Joint(elder, "Torso"), 0) - E(Joint(guard, "Torso"), 0), 2f, "yaşlı daha eğik yürür");
            Assert.Greater(Mathf.Abs(E(Joint(guard, "ShL"), 2)), Mathf.Abs(E(Joint(elder, "ShL"), 2)) + 3f, "güvenlik kolları açık");
        }

        [Test] public void Sitting_lowers_hips_steadily_to_the_seat()
        {
            var b = Body(LookFor(Role.Guest, "guest_onur"));
            b.act = Act.Idle; b.seated = false; b.seatHeight = .38f;
            float prev = float.MaxValue, first = 0f;
            for (int i = 0; i <= 10; i++)
            {
                b.sitting = i / 10f; b.PoseAt(1f);
                float y = Joint(b, "Hips").position.y;
                if (i == 0) first = y;
                Assert.LessOrEqual(y, prev + 1e-4f, $"kalça {i}. adımda yükseldi");
                prev = y;
            }
            b.sitting = -1f; b.act = Act.Sit; b.seated = true; b.seatHeight = .38f; b.PoseAt(1f);
            float seated = Joint(b, "Hips").position.y;
            Assert.AreEqual(seated, prev, .002f, "oturma yüksekliğine varmadı");
            Assert.Less(prev, first - .02f, "kalça hiç inmedi");
        }

        [Test] public void Standing_people_shift_weight_and_cycle_idle_poses()
        {
            // Piyanist boşta başka hareket yapmaz (StaffPianist yalnız Act.Piano'da çalışır).
            var b = Body(LookFor(Role.Pianist, "guest_onur"));
            b.act = Act.Idle; b.seated = false;
            Assert.IsTrue(b.look.role.IsStaff());
            Assert.Greater(b.gait.step, 0f, "çizilmiş kişi yüklenmedi");
            bool watch = false, clasp = false, shrug = false, behind = false;
            float hipMin = 999f, hipMax = -999f, knL = 0f, knR = 0f;
            for (float t = 0f; t < 60f; t += .15f)
            {
                b.PoseAt(t);
                float shRx = E(Joint(b, "ShR"), 0);
                float shLx = E(Joint(b, "ShL"), 0), shLz = E(Joint(b, "ShL"), 2);
                float elLz = E(Joint(b, "ElL"), 2), shLy = E(Joint(b, "ShL"), 1);
                float bendL = Quaternion.Angle(Quaternion.identity, Joint(b, "ElL").localRotation);
                float bendR = Quaternion.Angle(Quaternion.identity, Joint(b, "ElR").localRotation);
                if (shRx < -50f && bendR > 100f) watch = true;
                if (shLy > 10f && bendR > 62f && bendR < 90f && bendL > 62f && bendL < 90f) clasp = true;
                if (shLx < -8f && shLz < -13f) shrug = true;
                if (shLx > 12f && elLz > 35f) behind = true;
                float hz = E(Joint(b, "Hips"), 2);
                hipMin = Mathf.Min(hipMin, hz); hipMax = Mathf.Max(hipMax, hz);
                knL = Mathf.Max(knL, E(Joint(b, "KnL"), 0)); knR = Mathf.Max(knR, E(Joint(b, "KnR"), 0));
            }
            Assert.IsTrue(watch, "saatine bakma yok");
            Assert.IsTrue(clasp, "ellerini birleştirme yok");
            Assert.IsTrue(shrug, "omuz silme yok");
            Assert.IsTrue(behind, "elleri arkada duruş yok");
            Assert.Greater(hipMax, 2f, "ağırlık bir yana geçmiyor"); Assert.Less(hipMin, -2f, "ağırlık öbür yana geçmiyor");
            Assert.Greater(knL, 4f, "bir diz hafif bükülmüyor"); Assert.Greater(knR, 4f, "öbür diz hafif bükülmüyor");
        }

        [Test] public void Agent_sits_down_and_stands_up_by_moving_the_body()
        {
            var seat = Put("sofa", 1, 0, 0).seats[0];
            Assert.Greater(seat.spec.height, .1f);
            var l = LookFor(Role.Guest, "guest_onur");
            Random.InitState(4);
            var a = new GameObject("Guest").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
            a.Init(Role.Guest, new Vector2(4, 3), true, l);
            a.brain = x => { if (x.seat == null) x.GoToSeat(seat); }; crowd.all.Add(a);
            bool sat = false;
            for (int i = 0; i < 1600 && !(sat = a.StateName == "SitDown"); i++) a.Step(.05f);
            Assert.IsTrue(sat, "sandalyeye vardı ve oturmaya başladı");
            float prev = float.MaxValue, mid = 0f; int after = 0;
            while (a.StateName == "SitDown" && after++ < 200)
            {
                a.Step(.05f);
                a.body.PoseAt(0f);
                if (a.StateName != "SitDown") break;
                Assert.Greater(a.body.sitting, 0f); Assert.Less(a.body.sitting, 1f);
                mid = Mathf.Max(mid, Mathf.Min(a.body.sitting, 1f - a.body.sitting));
                float y = Joint(a.body, "Hips").position.y;
                Assert.LessOrEqual(y, prev + .003f, "otururken kalça yükselmez");
                prev = y;
            }
            Assert.AreEqual("Use", a.StateName); Assert.AreEqual(1f, a.body.sitting, 1e-3f);
            Assert.Greater(mid, .2f, "ortada çömelme anı yok");
            float seatedHip = Joint(a.body, "Hips").position.y;
            a.StandUp(); Assert.AreEqual("StandUp", a.StateName);
            bool rose = false; float last = seatedHip;
            for (int i = 0; i < 200 && a.StateName == "StandUp"; i++)
            {
                a.Step(.05f); a.body.PoseAt(0f);
                if (a.StateName != "StandUp") break;
                rose |= a.body.rising > .1f;
                float y = Joint(a.body, "Hips").position.y;
                Assert.GreaterOrEqual(y, last - .004f, "kalkarken kalça inmez");
                last = y;
            }
            Assert.AreNotEqual("StandUp", a.StateName);
            Assert.IsTrue(rose, "kalkma ilerlemedi");
            Assert.AreEqual(-1f, a.body.sitting, 1e-3f);
        }

        [Test] public void Standing_places_do_not_squat()
        {
            var b = Body(LookFor(Role.Guest, "guest_onur"));
            b.act = Act.Idle; b.seatHeight = 0f; b.sitting = -1f; b.PoseAt(1f);
            float stand = Joint(b, "Hips").position.y;
            // Ağırlık geçişi diz hafifçe büküldüğünde kalçayı ~3 mm oynatır; gerçekçi tolerans 6 mm.
            b.sitting = 0f; b.PoseAt(1f); Assert.AreEqual(stand, Joint(b, "Hips").position.y, .006f, "ayakta durulan yerde çömelmez");
        }

        [Test] public void Old_body_without_figure_is_unchanged()
        {
            PersonCast.Off = true;
            var b = Body(LookFor(Role.Guest, null, Pal.Hair1, Build.None));
            Assert.IsNull(b.look.figure);
            b.act = Act.Walk; b.walkSpeed = 1.1f;
            for (int i = 0; i < 8; i++) b.Step(.1f, 0f);
            b.PoseAt(.5f);
            var names = new[] { "Hips", "Torso", "Head", "ShL", "ShR", "ElL", "ElR", "LegL", "LegR", "KnL", "KnR" };
            var pos = names.Select(n => Joint(b, n).localPosition).ToArray();
            var rot = names.Select(n => Joint(b, n).localEulerAngles).ToArray();
            b.sitting = .5f; b.rising = .4f; b.tipsy = 1f; b.seatHeight = .2f; b.PoseAt(.5f);
            for (int i = 0; i < names.Length; i++)
            {
                Assert.Less(Vector3.Distance(pos[i], Joint(b, names[i]).localPosition), 1e-4f, names[i] + " eski gövde değişti");
                Assert.Less(Quaternion.Angle(Quaternion.Euler(rot[i]), Quaternion.Euler(Joint(b, names[i]).localEulerAngles)), .05f, names[i] + " eski gövde döndü");
            }
        }
    }
}
