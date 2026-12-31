using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Dışarının hareketi (#560): giriş kapısının kanatları, yoldan geçen arabanın motoru, çarşının ve sahilin arabaları, yayaları, dalgaları.
    public class OutsideTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; IsoCamera oldCam; Game g; readonly List<Object> made = new();

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; (oldWorld, oldCrowd, oldCam) = (World.I, Crowd.I, IsoCamera.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>(); crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            g = Make.Map(new Staff(), new NightShift()); Assert.IsTrue(g.MoveIn(Make.Room(), 1500)); world.data = g.Venue.hall;
        }
        [TearDown] public void Down()
        {
            Rain.Force = null; StreetLife.ForceSnowFight = null; Surroundings.ForceStep = null;
            Game.Close(); GameMode.OldMenu = false; foreach (var o in made) if (o) Object.DestroyImmediate(o); made.Clear();
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject); (World.I, Crowd.I, IsoCamera.I) = (oldWorld, oldCrowd, oldCam);
        }

        // ---------- kapı ----------
        RoomView Shell(int look)
        {
            world.data.room.look = look; var v = new GameObject("Shell").AddComponent<RoomView>(); made.Add(v.gameObject); v.Build(world.data); return v;
        }
        static void Run(DoorLeaves d, float seconds) { for (float t = 0; t < seconds; t += .05f) d.Step(.05f); }

        [Test] public void The_door_opens_for_somebody_and_closes_behind([Values(1, ClubVenue.Look, CasinoVenue.Look)] int look)
        {
            var d = Shell(look).GetComponentInChildren<DoorLeaves>(); Assert.IsNotNull(d); Run(d, 3); Assert.AreEqual(0, d.Angle, "kimse yokken kapalı");
            var leaves = d.GetComponentsInChildren<Transform>().Where(t => t.name == "DoorLeaf").ToArray(); Assert.AreEqual(2, leaves.Length);
            Assert.Less(leaves.Max(l => Quaternion.Angle(l.localRotation, Quaternion.identity)), .1f);

            var a = new GameObject("Guest").AddComponent<Agent>(); a.transform.SetParent(crowd.transform); a.Init(Role.Guest, crowd.DoorOutside, true); crowd.all.Add(a);
            d.Step(.05f); Assert.That(d.Angle, Is.InRange(1, 30), "bir anda değil, dönerek"); Run(d, 1); Assert.AreEqual(DoorLeaves.Open, d.Angle);
            Assert.AreEqual(DoorLeaves.Open, Quaternion.Angle(leaves[0].localRotation, Quaternion.identity), .1f);
            a.waitAt = crowd.DoorOutside; Run(d, 3); Assert.AreEqual(0, d.Angle, "sırada bekleyen kapıyı açık tutmaz"); a.waitAt = null; Run(d, 1); Assert.AreEqual(DoorLeaves.Open, d.Angle);
            crowd.all.Remove(a); Run(d, DoorLeaves.Hold - .2f); Assert.AreEqual(DoorLeaves.Open, d.Angle, "arkasından hemen çarpmaz"); Run(d, 2); Assert.AreEqual(0, d.Angle);
            d.Step(0); Assert.IsEmpty(d.GetComponentsInChildren<Collider>());
        }

        /// Kapalıyken iki kanat ortada buluşur, çerçevenin dışına taşmaz.
        [Test] public void Closed_leaves_fill_the_doorway([Values(1, ClubVenue.Look, CasinoVenue.Look)] int look)
        {
            var d = Shell(look).GetComponentInChildren<DoorLeaves>(); Run(d, 3);
            var xs = d.GetComponentsInChildren<MeshFilter>().Where(f => f.name == "DoorLeaf").SelectMany(f => f.sharedMesh.vertices.Select(v => f.transform.localPosition.x + v.x)).ToArray();
            Assert.LessOrEqual(xs.Max(), World.DoorWidth / 2 + .02f); Assert.GreaterOrEqual(xs.Min(), -World.DoorWidth / 2 - .02f);
            Assert.Less(xs.Where(x => x > 0).Min(), .06f, "ortada aralık kalmaz");
        }

        [Test] public void Old_modes_keep_the_door_open_as_it_was()
        {
            Game.Close(); GameMode.OldMenu = true; world.data = new LayoutData(); var v = Shell(0);
            Assert.IsNull(v.GetComponentInChildren<DoorLeaves>()); Assert.IsFalse(v.GetComponentsInChildren<Transform>().Any(t => t.name == "DoorLeaf"));
        }

        // ---------- motor ----------
        [Test] public void The_engine_loop_has_no_click_at_the_seam()
        {
            var d = EngineSound.Wave(); float step = 0; for (int i = 1; i < d.Length; i++) step = Mathf.Max(step, Mathf.Abs(d[i] - d[i - 1]));
            Assert.LessOrEqual(Mathf.Abs(d[0] - d[^1]), step); Assert.Less(d.Max(Mathf.Abs), 1); Assert.Greater(d.Max(Mathf.Abs), .2f);
        }

        [Test] public void The_engine_fades_with_distance()
        {
            var cam = IsoCamera.I = new GameObject("Cam").AddComponent<IsoCamera>(); made.Add(cam.gameObject); cam.target = Vector3.zero; cam.size = 7;
            float last = 2; for (float z = 0; z <= 25; z += 5) { float n = EngineSound.Near(new Vector3(-5, 0, z)); Assert.LessOrEqual(n, last); last = n; }
            Assert.Greater(EngineSound.Near(new Vector3(-5, 0, 10)), .2f, "ekranın kenarında da duyulur"); Assert.AreEqual(0, last, "uzakta susar");
            Assert.That(EngineSound.Most, Is.InRange(.16f, .2f), "motor arka planda kısık kalır");
            Assert.LessOrEqual(EngineSound.Volume(1f, 1f, false), .2f, "en yakın motor bile ortam sesinin altında");
        }

        // ---------- çarşı ve sahil ----------
        StreetLife Life(District d)
        {
            var r = VenueDefs.All.First(v => v.district == d).hall().room; world.data.room.w = r.w; world.data.room.d = r.d;
            var s = new Site(r); SurroundingShapes.Build(d, s); var root = new GameObject("Around"); made.Add(root);
            var m = Resources.Load<Material>("Mats/Backdrop"); var walls = new Transform[4]; for (int i = 0; i < 4; i++) { walls[i] = new GameObject("Tall").transform; walls[i].SetParent(root.transform); }
            return StreetLife.Of(root, s, m, m, Resources.Load<Material>("Mats/Glow"), walls);
        }

        [Test] public void Market_and_coast_move()
        {
            foreach (var d in new[] { District.Market, District.Coast })
            {
                var life = Life(d); Assert.AreEqual(1, life.Cars, "ilk araba hemen yolda"); var was = life.Places().ToArray(); life.Step(.05f); var far = new float[was.Length]; for (int i = 0; i < 20; i++) { life.Step(.05f); int n = 0; foreach (var at in life.Places()) { far[n] = Mathf.Max(far[n], (at - was[n]).magnitude); n++; } } // yolun sonundan dönen yaya başladığı yere yakın bitirebilir: en uzağına bakılır
                var now = life.Places().ToArray(); Assert.AreEqual(was.Length, now.Length); Assert.GreaterOrEqual(far.Count(x => x > .1f), StreetLife.Walkers + 1, d.ToString());
                Assert.IsEmpty(life.GetComponentsInChildren<Collider>(true), "tıklanmaz"); Assert.IsEmpty(life.GetComponentsInChildren<Agent>(true), "müşteri değildir");
                Assert.IsTrue(life.GetComponentsInChildren<Transform>().Any(t => t.name == "Sign"), d + ": tabela yok");
                now = life.Places().ToArray(); life.Step(0); CollectionAssert.AreEqual(now, life.Places().ToArray(), "oyun durunca durur");
            }
        }

        [Test] public void Cars_keep_to_the_road_do_not_overlap_and_leave()
        {
            foreach (var d in new[] { District.Market, District.Coast })
            {
                var life = Life(d); float left = -world.data.room.w / 2; int came = 0, before = 1; float most = 0;
                for (float t = 0; t < 180; t += .05f)
                {
                    life.Step(.05f); Assert.LessOrEqual(life.Cars, StreetLife.MostCars); if (life.Cars > before) came++; before = life.Cars; most = Mathf.Max(most, life.Cars);
                    var at = life.Places().Take(life.Cars).ToArray(); foreach (var p in at) Assert.Less(p.x, left - 3.5f, d + ": kaldırıma çıktı");
                    if (at.Length == 2) Assert.Greater((at[0] - at[1]).magnitude, 1.4f, $"{d} {t:0.0}: iç içe geçtiler");
                }
                Assert.Greater(came, 5, d + ": arkası gelmiyor"); Assert.AreEqual(2, most);
            }
        }

        [Test] public void The_street_never_touches_the_games_dice()
        {
            Random.InitState(5); float want = Random.value; Random.InitState(5); var life = Life(District.Market); for (int i = 0; i < 400; i++) life.Step(.05f); Assert.AreEqual(want, Random.value);
        }

        [Test] public void Harbor_has_steaming_lit_iskembeci()
        {
            var model = ModelFile.Get("iskembeci");
            Assert.IsNotNull(model);
            Assert.Greater(model.corners.Length, 100);
            var life = Life(District.Harbor);
            Assert.IsTrue(life.HasIskembeciLight);
            Assert.Greater(life.SteamCount, 0);
            Assert.IsEmpty(life.GetComponentsInChildren<Collider>(true));
            Assert.IsEmpty(life.GetComponentsInChildren<Agent>(true));
        }

        [Test] public void Snowball_youths_only_play_in_winter()
        {
            foreach (var d in new[] { District.Harbor, District.Market, District.Coast })
            {
                Rain.Force = Sky.Clear;
                var life = Life(d);
                life.Step(.1f);
                Assert.IsFalse(life.SnowFightActive, d + ": yazın kartopu oynamazlar");

                Rain.Force = Sky.Snow;
                life.Step(.1f);
                Assert.IsTrue(life.SnowFightActive, d + ": kışın kartopu oynarlar");
                var p0 = life.SnowballPos;
                life.Step(.25f);
                Assert.Greater((life.SnowballPos - p0).magnitude, .1f, d + ": kartopu hareket etmiyor");
                Assert.IsEmpty(life.GetComponentsInChildren<Collider>(true));
                Assert.IsEmpty(life.GetComponentsInChildren<Agent>(true));
            }
        }

        [Test] public void Market_police_car_triggers_taxi_horn_warning_and_laundromat_light()
        {
            var harbor = Life(District.Harbor);
            Assert.IsFalse(harbor.HasLaundromatLight);

            var market = Life(District.Market);
            Assert.IsTrue(market.HasLaundromatLight);
            int hornsBefore = market.HornCount;
            market.TriggerPolicePatrol();
            Assert.IsTrue(market.HasPoliceCar);
            Assert.Greater(market.HornCount, hornsBefore);
            Assert.IsEmpty(market.GetComponentsInChildren<Collider>(true));

            var coast = Life(District.Coast);
            Assert.IsFalse(coast.HasLaundromatLight);
        }
    }
}
