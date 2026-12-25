using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// #606: DJ kabininde gece biri çalar, pistte dans edilir, iki loca birbirinin kopyası değildir.
    public class ClubNightTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; Game g; RoomVisits visits; ClubNight club; Broken broken;

        /// İstenen türü bozar.
        class Broken : GameSystem { public string type; public override string OutOfUse(ItemData d) => d.type == type ? "Broken" : null; }

        [SetUp] public void Up()
        {
            Game.Close();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            visits = new RoomVisits(); club = new ClubNight(); broken = new Broken();
            g = Game.Open(new Shop(), new Staff(), new ItemShop(), visits, club, broken);
            g.NewGame();
            g.MoveIn(VenueDefs.Of(2).Make(), 0);
            world.Apply(g.Venue.hall, false);
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        PlacedItem Put(string type, float x = 0, float z = 0)
        {
            var d = Catalog.Get(type).NewData();
            (d.x, d.z) = (x, z);
            world.ClampToRoom(d);
            return world.Add(d);
        }
        Agent Guest()
        {
            var a = new GameObject("Guest").AddComponent<Agent>();
            a.transform.SetParent(crowd.transform);
            a.Init(Role.Guest, crowd.DoorInside, true);
            crowd.all.Add(a);
            a.brain = Rest;
            return a;
        }
        static void Rest(Agent a) => a.Halt(Act.Idle, 1);

        // ---------- DJ ----------
        [Test] public void The_DJ_plays_only_at_night_and_only_in_a_working_booth()
        {
            var booth = Put("dj", 0, 5.4f);
            club.Tick(1);
            Assert.AreEqual(0, club.Playing, "gündüz yok");

            club.NightStart(); club.Tick(1);
            Assert.AreEqual(1, club.Playing);
            var body = booth.GetComponentInChildren<PersonBody>();
            Assert.IsNotNull(body);
            Assert.IsTrue(booth.Footprint.Contains(new Vector2(body.transform.position.x, body.transform.position.z), -.2f), "kabinin içinde durur");
            Assert.AreEqual(0, crowd.all.Count, "müşteri sayılmaz");
            Assert.AreEqual(1, g.Find<Staff>().All.Count, "maaşlı çalışan değildir, yalnız çırak var");

            broken.type = "dj"; club.Tick(1);
            Assert.AreEqual(0, club.Playing, "bozuk kabinde çalmaz");
            broken.type = null; club.Tick(1);
            Assert.AreEqual(1, club.Playing);

            club.NightEnd(null);
            Assert.AreEqual(0, club.Playing);
            Assert.IsNull(booth.GetComponentInChildren<PersonBody>());
        }

        [Test] public void A_saved_booth_against_the_wall_still_fits()
        {
            // arka kenar aynı kaldı: kabin öne doğru büyüdü
            var b = Catalog.Build(Catalog.Get("dj").NewData());
            Assert.AreEqual(.4f, b.footC.y + b.footS.y / 2, .001f);
            Assert.AreEqual(3.04f, b.footS.x, .001f);
        }

        // ---------- dans ----------
        [Test] public void Guests_walk_to_the_floor_dance_apart_and_go_back()
        {
            var pad = Put("dancepad");
            var guests = Enumerable.Range(0, 4).Select(_ => Guest()).ToArray();
            foreach (var a in guests) Assert.IsTrue(visits.Dance(a, Rest));
            for (int i = 0; i < 1200 && visits.Dancing < 4; i++) foreach (var a in guests) a.Step(.05f);
            Assert.AreEqual(4, visits.Dancing);
            foreach (var a in guests)
            {
                Assert.IsTrue(pad.Footprint.Contains(a.Pos, 0), "pistin üstünde");
                foreach (var b in guests) if (a != b) Assert.Greater((a.Pos - b.Pos).magnitude, .4f, "iç içe değiller");
            }
            visits.Tick(.05f);
            Assert.IsTrue(guests.All(a => a.GetComponent<DanceMove>()));
            for (int i = 0; i < 800 && visits.Dancing > 0; i++) foreach (var a in guests) a.Step(.05f);
            Assert.AreEqual(0, visits.Dancing);
            Assert.IsTrue(guests.All(a => a.brain == Rest), "eski işine döner");
        }

        [Test] public void Nobody_dances_without_a_working_floor()
        {
            var a = Guest();
            Assert.IsFalse(visits.Dance(a, Rest), "pist yok");
            Put("dancepad");
            broken.type = "dancepad";
            Assert.IsFalse(visits.Dance(a, Rest), "pist bozuk");
            Assert.IsTrue(a.brain == Rest);
        }

        [Test] public void The_dance_moves_the_body_and_lets_it_go()
        {
            var a = Guest();
            bool on = true;
            var d = DanceMove.Of(a.body, () => on);
            Assert.AreSame(d, DanceMove.Of(a.body, () => on), "bir bedende tek dans");
            var arm = a.transform.Find("Rig/Hips/Torso/ShL");
            float moved = 0; var was = arm.localRotation;
            for (int i = 0; i < 100; i++) { a.body.PoseAt(i * .05f); d.Step(.05f); moved = Mathf.Max(moved, Quaternion.Angle(was, arm.localRotation)); }
            Assert.AreEqual(1, d.Share);
            Assert.Greater(moved, 25);
            on = false;
            for (int i = 0; i < 20; i++) d.Step(.05f);
            Assert.AreEqual(0, d.Share);
        }

        // ---------- localar ----------
        [Test] public void The_two_booths_and_their_tables_are_not_twins()
        {
            Game.Close();
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(2));
            g.Set(Stat.Cash, 90000, "test");
            world.Apply(g.Venue.hall, false);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
            Assert.AreEqual(0, ClubVenue.Furnish(g));
            var loca = world.data.items.Where(i => i.type == "loca").ToArray();
            var table = world.data.items.Where(i => i.type == "coffee").ToArray();
            Assert.AreEqual((2, 2), (loca.Length, table.Length));
            Assert.AreNotEqual(loca[0].colA, loca[1].colA);
            CollectionAssert.AreNotEqual(Catalog.Build(loca[0]).mesh.vertices, Catalog.Build(loca[1]).mesh.vertices, "kırlentlerin dizilişi de farklı");
            Assert.AreNotEqual((table[0].colA, table[0].rot), (table[1].colA, table[1].rot));
        }
    }
}
