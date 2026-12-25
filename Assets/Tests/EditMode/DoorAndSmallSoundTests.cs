using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Zil eşikte çalar, kapı kanadı duyulur; muhasebeci, kapıcı, küçük kazanç ve kayıp, alkış ve kasadan alınan para ses çıkarır, ama yığılmaz (#610).
    public class DoorAndSmallSoundTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;
        PeopleSounds people;
        Action<Vector3> oldCreak;
        readonly List<(string sound, float at)> heard = new();
        float now;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            StaffFloor.DropErrands();
            (oldWorld, oldCrowd, oldCreak) = (World.I, Crowd.I, DoorLeaves.creak);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            g = Make.Map(new Staff(), new Rooms());
            Assert.IsTrue(g.MoveIn(Make.Room(), 1500));
            world.data = g.Venue.hall;
            (world.data.room.w, world.data.room.d) = (14, 12);
            Rebuild();
            Random.InitState(1);
            now = 100;
            heard.Clear();
            people = new PeopleSounds { near = _ => 1, speaker = (s, _, _, _) => { heard.Add((s, now)); return true; } };
        }

        [TearDown] public void Down()
        {
            Game.Close();
            StaffFloor.DropErrands();
            DoorLeaves.creak = oldCreak;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        // ---------- yardımcılar ----------
        void Rebuild() => world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
        PlacedItem Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.x, d.z) = (world.items.Count + 1, x, z);
            world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>();
            p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d);
            p.Set(d, pos, rot, false);
            world.items[d.id] = p;
            Rebuild();
            return p;
        }
        Agent Person(Role role, Vector2 at, bool inside = true, bool works = false)
        {
            var a = new GameObject(role.ToString()).AddComponent<Agent>();
            a.transform.SetParent(crowd.transform);
            if (works) a.worker = new Worker { role = role.ToString() };
            a.Init(role, at, inside);
            a.transform.position = new Vector3(at.x, 0, at.y);
            crowd.all.Add(a);
            return a;
        }
        void Listen(float seconds) { for (float t = 0; t < seconds; t += .05f) { now += .05f; people.Step(g, now); } }
        int Count(string sound) => heard.Count(h => h.sound == sound);
        float Wall => -world.data.room.w / 2;

        // ---------- kapı ----------
        [Test] public void The_bell_rings_when_the_guest_crosses_the_threshold()
        {
            var a = Person(Role.Guest, crowd.DoorOutside, false);
            a.ComeFrom(new Vector2(Wall - 1.2f, 4.4f), new Vector2(Wall - 1.2f, .35f)); // Surroundings.Arrive
            float rang = float.NaN;
            for (int i = 0; i < 400 && (float.IsNaN(rang) || i < 300); i++)
            {
                a.Step(.05f);
                Listen(.05f);
                if (float.IsNaN(rang) && Count("entry") > 0) rang = a.Pos.x;
            }
            Assert.AreEqual(1, Count("entry"), "içeri giren bir kez çaldırır");
            Assert.That(rang, Is.InRange(Wall - .01f, Wall + .4f), "tam eşikte");
        }

        [Test] public void Nobody_rings_from_the_pavement_or_the_queue()
        {
            var a = Person(Role.Guest, crowd.DoorOutside, false);
            a.waitAt = crowd.DoorOutside + new Vector2(-.3f, 1);
            for (int i = 0; i < 200; i++) { a.Step(.05f); Listen(.05f); }
            Assert.AreEqual(0, Count("entry"), "kuyrukta bekleyen");
            a.waitAt = null;
            for (int i = 0; i < 200 && a.Inbound; i++) { a.Step(.05f); Listen(.05f); }
            Assert.AreEqual(1, Count("entry"), "sırası gelince");
        }

        [Test] public void The_ones_inside_and_the_staff_do_not_ring()
        {
            Person(Role.Guest, crowd.DoorInside);
            var w = Person(Role.Guard, crowd.DoorOutside, false, true);
            for (int i = 0; i < 100; i++) { w.Step(.05f); Listen(.05f); }
            Assert.AreEqual(0, Count("entry"));
        }

        [Test] public void The_door_creaks_once_each_time_it_opens()
        {
            int creaks = 0;
            DoorLeaves.creak = _ => creaks++;
            world.data.room.look = 1;
            var shell = new GameObject("Shell").AddComponent<RoomView>();
            shell.Build(world.data);
            var d = shell.GetComponentInChildren<DoorLeaves>();
            void Run(float seconds) { for (float t = 0; t < seconds; t += .05f) d.Step(.05f); }
            Run(4);
            creaks = 0;
            var a = Person(Role.Guest, crowd.DoorOutside);
            Run(3);
            Assert.AreEqual(1, creaks, "açık duran kapı susar");
            crowd.all.Remove(a);
            Run(3);
            Assert.AreEqual((1, 0f), (creaks, d.Angle), "kapanırken ses yok");
            crowd.all.Add(a);
            Run(1);
            Assert.AreEqual(2, creaks);
            Object.DestroyImmediate(shell.gameObject);
        }

        // ---------- çalışanlar ----------
        [Test] public void The_accountant_is_heard_only_while_counting()
        {
            var a = Person(Role.Accountant, new Vector2(1, 1), works: true);
            a.body.act = Act.Look;
            Listen(8);
            Assert.IsEmpty(heard);
            a.body.act = Act.Note;
            Listen(30);
            Assert.That(Count("count"), Is.InRange(4, 8));
        }

        [Test] public void The_doorman_is_heard_once_when_he_stops_somebody()
        {
            var a = Person(Role.Doorman, new Vector2(-5, 1), works: true);
            Listen(3);
            Assert.IsEmpty(heard);
            a.body.Play(Gesture.Stop, StaffFloor.StopSeconds);
            Listen(6);
            Assert.AreEqual(1, Count("halt"));
        }

        // ---------- müşteriler ----------
        [Test] public void Small_wins_and_losses_have_their_own_quiet_sounds([Values] bool won, [Values] bool strong)
        {
            var chair = Put("slot", 0, 0);
            var a = Person(Role.Guest, new Vector2(2, 2));
            a.StartAt(chair.seats[0]);
            Listen(3);
            heard.Clear();
            a.body.Play(won ? Gesture.Win : Gesture.Lose, HallCheer.SmallSeconds);
            if (strong) a.React(won);
            Listen(6);
            Assert.AreEqual((won ? 1 : 0, won ? 0 : 1, 1), (Count("cheerup"), Count("sigh"), heard.Count));
        }

        [Test] public void The_audience_claps_with_pauses()
        {
            var a = Person(Role.Guest, new Vector2(1, 1));
            var b = Person(Role.Guest, new Vector2(2, 1));
            a.body.act = b.body.act = Act.Look;
            Listen(5);
            Assert.IsEmpty(heard);
            a.body.act = b.body.act = Act.Cheer;
            Listen(30);
            var at = heard.Where(h => h.sound == "clap").Select(h => h.at).ToList();
            Assert.That(at.Count, Is.InRange(11, 21));
            for (int i = 1; i < at.Count; i++) Assert.That(at[i] - at[i - 1], Is.InRange(1.45f, 2.65f));
        }

        [Test] public void Money_is_heard_when_a_leaving_guest_steps_away_from_the_cage()
        {
            var bank = Put("cashier", 0, 0);
            var spot = bank.seats.First(s => s.spec.kind == SeatKind.Stand);
            var a = Person(Role.Guest, new Vector2(3, 3));
            Listen(.1f);
            a.StartAt(spot);
            Listen(3);
            Assert.IsEmpty(heard, "bankoda beklerken sessiz");
            a.wantsOut = true;
            a.StandUp();
            Listen(3);
            Assert.AreEqual(1, Count("cash"));
        }

        [Test] public void Every_new_sound_exists_and_has_a_pause()
        {
            foreach (var s in new[] { "entry", "cash", "cheerup", "sigh", "clap", "count", "halt" })
            {
                CollectionAssert.Contains(PeopleSounds.All, s);
                Assert.GreaterOrEqual(PeopleSounds.Gap(s), 1.5f, s);
            }
            foreach (var s in PeopleSounds.All.Append("hinge")) Assert.IsTrue(SoundKit.All.Any(x => x.name == s), s);
        }
    }
}
