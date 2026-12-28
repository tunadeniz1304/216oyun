using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Müşterinin, sahnedekilerin ve çalışanların hareketleri ses çıkarıyor mu, ses yığılmıyor mu (#561)?
    public class PeopleSoundTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;
        PeopleSounds people;
        readonly List<(string sound, float at)> heard = new();
        float now;
        bool deaf;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            StaffFloor.DropErrands();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            g = Make.Map(new Staff(), new Rooms());
            Assert.IsTrue(g.MoveIn(Make.Room(), 1500));
            world.data = g.Venue.hall;
            (world.data.room.w, world.data.room.d) = (14, 12);
            Rebuild();
            Random.InitState(1);
            (now, deaf) = (100, false);
            heard.Clear();
            people = new PeopleSounds { near = _ => 1, speaker = (s, _, _, _) => { if (deaf) return false; heard.Add((s, now)); return true; } };
        }

        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close();
            StaffFloor.DropErrands();
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        // ---------- yardımcılar ----------
        void Rebuild() => world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
        PlacedItem Put(string type, float x, float z, int variant = 0)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.x, d.z, d.variant) = (world.items.Count + 1, x, z, variant);
            world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>();
            p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d);
            p.Set(d, pos, rot, false);
            world.items[d.id] = p;
            Rebuild();
            return p;
        }
        Agent Person(Role role, Vector2 at, bool works = false)
        {
            var a = new GameObject(role.ToString()).AddComponent<Agent>();
            a.transform.SetParent(crowd.transform);
            if (works) a.worker = new Worker { role = role.ToString() };
            a.Init(role, at, true);
            a.transform.position = new Vector3(at.x, 0, at.y);
            crowd.all.Add(a);
            return a;
        }
        void Step(float seconds = .05f) { for (float t = 0; t < seconds; t += .05f) { now += .05f; people.Step(g, now); } }
        int Count(string sound) => heard.Count(h => h.sound == sound);

        // ---------- müşteri ----------
        [Test] public void A_chair_is_heard_once_when_a_guest_sits_and_once_when_they_stand()
        {
            var a = Person(Role.Guest, new Vector2(2, 0));
            Step(1);
            Assert.IsEmpty(heard, "ayakta duran sessiz");
            a.StartAt(Put("chair", 0, 0).seats[0]);
            Step(6);
            Assert.AreEqual(1, Count("sit"));
            a.StandUp();
            Step(6);
            Assert.AreEqual((1, 1, 2), (Count("sit"), Count("stand"), heard.Count));
        }

        [Test] public void Someone_already_seated_when_the_night_opens_is_silent()
        {
            Person(Role.Guest, Vector2.zero).StartAt(Put("chair", 0, 0).seats[0]);
            Step(3);
            Assert.IsEmpty(heard);
        }

        [Test] public void The_cabin_door_and_the_flush_are_heard()
        {
            var cabin = Put("wc", 0, 0, 1);
            Assert.AreEqual(SeatKind.Stall, cabin.seats[0].spec.kind);
            var a = Person(Role.Guest, new Vector2(2, 0));
            Step();
            a.StartAt(cabin.seats[0]);
            Step(1);
            Assert.AreEqual(1, Count("cabin"));
            a.StandUp();
            Step(1);
            Assert.AreEqual(1, Count("flush"));
            Assert.AreEqual(0, Count("sit") + Count("stand"), "klozet sandalye değil");
        }

        [Test] public void The_door_is_heard_only_when_a_guest_leaves()
        {
            var far = Person(Role.Guest, new Vector2(2, 0));
            Step();
            far.wantsOut = true;
            Step(3);
            Assert.IsEmpty(heard, "kapıya daha varmadı");

            var a = Person(Role.Guest, crowd.DoorInside);
            Step(3);
            Assert.IsEmpty(heard, "yeni giren");
            a.wantsOut = true;
            Step(8);
            Assert.AreEqual(1, Count("leave"), "çıkan bir kez duyulur");
        }

        // ---------- keyif (#926) ----------
        [TestCase(90, true, "cheerup", PeopleSounds.Laugh)] [TestCase(45, true, "cheerup", 1)] [TestCase(20, true, null, 0)]
        [TestCase(90, false, null, 0)] [TestCase(45, false, "sigh", 1)] [TestCase(20, false, "sigh", PeopleSounds.Grumble)]
        public void Small_results_sound_like_the_guests_mood(float mood, bool won, string sound, float pitch)
        {
            float got = 0; people.guest = _ => new Guest { mood = mood }; people.speaker = (s, _, _, p) => { heard.Add((s, now)); if (s != "stand") got = p; return true; };
            var a = Person(Role.Guest, Vector2.zero); a.StartAt(Put("chair", 0, 0).seats[0]); Step();
            a.body.Play(won ? Gesture.Win : Gesture.Lose, 1); Step(2);
            if (sound == null) { Assert.IsEmpty(heard); return; }
            Assert.AreEqual(1, Count(sound)); Assert.AreEqual(pitch, got, 1e-4f);
            Assert.AreEqual(mood < NightNumbers.MoodUnhappy ? 1 : 0, Count("stand"), "yalnız homurdanan kımıldar");
        }

        [Test] public void An_unhappy_guest_grumbles_now_and_then_not_every_hand()
        {
            people.guest = _ => new Guest { mood = 20 };
            var a = Person(Role.Guest, Vector2.zero); a.StartAt(Put("chair", 0, 0).seats[0]); Step();
            for (int i = 0; i < 30; i++) { a.body.Play(Gesture.Lose, .5f); Step(.6f); a.body.Play(Gesture.None, 0); Step(.4f); }
            Assert.That(Count("sigh"), Is.InRange(2, 4)); Assert.LessOrEqual(Count("stand"), Count("sigh"));
        }

        [Test] public void An_unhappy_guest_sighs_before_the_chair_creaks([Values(20, 70)] float mood)
        {
            var who = new Guest { mood = 70 }; bool known = true; people.guest = _ => known ? who : null;
            var a = Person(Role.Guest, new Vector2(2, 0)); Step(); a.StartAt(Put("chair", 0, 0).seats[0]); Step(4); heard.Clear();
            (who.mood, known) = (mood, false); // giderken hesaptan silinir
            a.StandUp(); Step(3);
            CollectionAssert.AreEqual(mood < 30 ? new[] { "sigh", "stand" } : new[] { "stand" }, heard.Select(h => h.sound));
            if (mood < 30) Assert.Less(heard[1].at - heard[0].at, .8f);
        }

        // ---------- çalışan ve sahne ----------
        static readonly (Role role, Act act, string sound)[] works = { (Role.Janitor, Act.Sweep, "sweep"), (Role.Technician, Act.Fix, "wrench") };

        [Test] public void Sweeping_and_repairing_are_heard_while_they_last()
        {
            foreach (var (role, act, sound) in works)
            {
                heard.Clear();
                people.Clear();
                var a = Person(role, new Vector2(1, 1), true);
                a.body.act = Act.Walk;
                Step(4);
                Assert.IsEmpty(heard, role + " yürürken sessiz");
                a.body.act = act;
                Step(20);
                Assert.That(Count(sound), Is.InRange(4, 9), role.ToString());
                a.body.act = Act.Idle;
                heard.Clear();
                Step(10);
                Assert.IsEmpty(heard, role + " işi bitince susar");
            }
        }

        [Test] public void The_barman_is_silent_until_a_drink_is_mixed()
        {
            var bar = Put("bar", 0, 0);
            Person(Role.Bartender, new Vector2(2, 2), true).StartAt(bar.seats.First(s => s.spec.kind == SeatKind.Bartender));
            Person(Role.Guest, new Vector2(3, 3));
            Step(30);
            Assert.IsEmpty(heard, "elini oynatmayan barmenin sesi yok (#695); hazırladığı içkininki SyncedSoundTests içinde");
        }

        [Test] public void The_tray_clinks_when_a_glass_is_taken_and_when_it_is_filled()
        {
            var a = Person(Role.Waiter, new Vector2(1, 1), true);
            Assert.AreEqual(PersonBody.FullTray, a.body.TrayGlasses);
            Step(5);
            Assert.IsEmpty(heard, "dolaşırken sessiz");
            a.body.LiftGlass(1);
            Step(1);
            Assert.IsEmpty(heard, "eli bardağa varmadan sessiz");
            a.body.Advance(.5f);
            Step(5);
            Assert.AreEqual(1, Count("tray"));
            a.body.FillTray();
            Step(5);
            Assert.AreEqual(2, heard.Count);
        }

        [Test] public void The_stage_makes_small_sounds_with_long_silences()
        {
            Person(Role.Singer, new Vector2(2, 2), true).StartAt(Put("piano", 0, 0).seats.First(s => s.spec.kind == SeatKind.Pianist));
            Person(Role.Singer, new Vector2(-2, 2), true).StartAt(Put("mic", -3, 0).seats.First(s => s.spec.kind == SeatKind.Singer));
            Step(60);
            Assert.That(Count("piano"), Is.InRange(5, 10));
            Assert.That(Count("mic"), Is.InRange(2, 4));
            var chords = heard.Where(h => h.sound == "piano").Select(h => h.at).ToList();
            for (int i = 1; i < chords.Count; i++) Assert.GreaterOrEqual(chords[i] - chords[i - 1], 5.9f, "akorlar ezgi olmasın");
        }

        // ---------- yığılma ----------
        [Test] public void A_packed_house_never_piles_up()
        {
            var chairs = Enumerable.Range(0, 40).Select(i => Put("stool", -5 + i % 10, -3 + i / 10 * 1.5f)).ToList();
            var guests = chairs.Select(c => Person(Role.Guest, new Vector2(c.data.x, c.data.z + 5))).ToList();
            for (int i = 0; i < 6; i++) Person(Role.Janitor, new Vector2(i, 4), true).body.act = Act.Sweep;
            Step();
            for (int turn = 0; turn < 300; turn++)
            {
                int i = turn % 40;
                if (guests[i].Using) guests[i].StandUp(); else guests[i].StartAt(chairs[i].seats[0]);
                Step(.1f);
            }
            for (int i = 1; i < heard.Count; i++) Assert.GreaterOrEqual(heard[i].at - heard[i - 1].at, PeopleSounds.Breath - .01f);
            foreach (var one in heard.GroupBy(h => h.sound))
            {
                var at = one.Select(h => h.at).ToList();
                for (int i = 1; i < at.Count; i++) Assert.GreaterOrEqual(at[i] - at[i - 1], PeopleSounds.Gap(one.Key) - .01f, one.Key);
            }
            Assert.Greater(Count("sit"), 3);
            Assert.Greater(Count("stand"), 3);
            Assert.Greater(Count("sweep"), 3, "sandalyeler süpürgeyi susturmaz");
        }

        [Test] public void A_sound_that_could_not_play_does_not_use_up_its_turn()
        {
            Person(Role.Janitor, new Vector2(1, 1), true).body.act = Act.Sweep;
            deaf = true;
            Step(5);
            deaf = false;
            Step();
            Assert.AreEqual(1, Count("sweep"));
        }

        /// Kalabalıkta sıra sık sık oyunun seslerindedir: kapı kısa süre bekler, geç kalırsa hiç duyulmaz.
        [Test] public void The_door_waits_a_moment_for_its_turn_and_then_gives_up()
        {
            foreach (var (wait, times) in new[] { (.3f, 1), (1f, 0) })
            {
                people.Clear();
                heard.Clear();
                var a = Person(Role.Guest, crowd.DoorInside);
                Step();
                deaf = true;
                a.wantsOut = true;
                Step(wait);
                deaf = false;
                Step(5);
                Assert.AreEqual(times, Count("leave"), wait + " saniye sonra");
            }
        }

        [Test] public void Far_people_are_not_heard()
        {
            people.near = _ => 0;
            Person(Role.Janitor, new Vector2(1, 1), true).body.act = Act.Sweep;
            Step(5);
            Assert.IsEmpty(heard);
        }

        [Test] public void Every_movement_has_a_quiet_sound_of_its_own()
        {
            CollectionAssert.AllItemsAreUnique(PeopleSounds.All);
            foreach (var sound in PeopleSounds.All)
            {
                var d = SoundKit.All.Single(s => s.name == sound).make();
                Assert.LessOrEqual(d.Length / (float)Synth.Hz, 2.3f, sound + " müzik parçası değil, kısa ses");
                Assert.LessOrEqual(d.Max(Mathf.Abs), .27f, sound + " oyunun seslerinden kısık");
                Assert.GreaterOrEqual(PeopleSounds.Gap(sound), 1.5f, sound);
            }
        }
    }

    /// Döşenmiş kulübün tuvaletinde lavabo sesi: oda gerekir.
    public class SinkSoundTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;

        [SetUp] public void Up()
        {
            Game.Close();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        [Test] public void The_tap_runs_once_for_each_visit_to_the_sink()
        {
            var g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(2));
            g.Set(Stat.Cash, 90000, "test");
            world.Apply(g.Venue.hall, false);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
            Assert.AreEqual(0, ClubVenue.Furnish(g));

            var heard = new List<string>();
            var people = new PeopleSounds { near = _ => 1, speaker = (s, _, _, _) => { heard.Add(s); return true; } };
            var sink = world.items.Values.Single(p => p.data.type == "wc" && p.seats.Count == 0);
            var o = sink.Footprint;
            Agent Guest(Vector2 at)
            {
                var a = new GameObject("Guest").AddComponent<Agent>();
                a.transform.SetParent(crowd.transform);
                a.Init(Role.Guest, at, true);
                crowd.all.Add(a);
                return a;
            }
            Guest(Rooms.Area(RoomKind.Toilet).Value.center + new Vector2(0, -1.7f)); // tuvalette ama lavaboda değil
            float now = 10;
            for (int i = 0; i < 100; i++) people.Step(g, now += .1f);
            CollectionAssert.DoesNotContain(heard, "tap");

            var a = Guest(o.c - o.ay * (o.h.y + .25f));
            a.body.act = Act.Walk;
            people.Step(g, now += .1f);
            CollectionAssert.DoesNotContain(heard, "tap", "yürüyor");
            a.body.act = Act.Tend;
            for (int i = 0; i < 100; i++) people.Step(g, now += .1f);
            Assert.AreEqual(1, heard.Count(s => s == "tap"));
        }
    }
}
