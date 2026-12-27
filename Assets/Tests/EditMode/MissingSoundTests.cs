using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Eksik ses efektleri (#735): altı rakip olayı ipucu sesleri, mayın/video poker ayrımı, görsel makine sesleri ve sakin salonda yürüme sesi.
    public class MissingSoundTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;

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
            world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
            Random.InitState(1);
        }

        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close();
            StaffFloor.DropErrands();
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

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
            return p;
        }

        Agent Person(Role role, Vector2 at, bool inside = true)
        {
            var a = new GameObject(role.ToString()).AddComponent<Agent>();
            a.transform.SetParent(crowd.transform);
            a.Init(role, at, inside);
            a.transform.position = new Vector3(at.x, 0, at.y);
            crowd.all.Add(a);
            return a;
        }

        static float[] MakeSound(string name) => SoundKit.All.Single(s => s.name == name).make();

        // ---------- altı rakip olayı ----------
        [Test] public void Rival_phone_events_have_unique_distinct_cues()
        {
            var events = new Events();
            var ids = new[] { "8.1", "8.2", "8.3", "8.4", "8.5", "8.7" };
            var cues = new List<string>();
            foreach (var id in ids)
            {
                var e = events.Find(id);
                Assert.IsNotNull(e, id + " bulunamadı");
                Assert.AreEqual("ring", EventSounds.Of(e), id + " telefon zili korunmalı");
                string cue = EventSounds.Cue(e);
                Assert.IsNotNull(cue, id + " ipucu sesi eksik");
                Assert.AreNotEqual("talk", cue, id + " düz bip olmamalı");
                Assert.AreNotEqual("ring", cue, id + " yalnız zilden ibaret olmamalı");
                Assert.IsTrue(SoundKit.All.Any(s => s.name == cue), $"{id}: {cue} SoundKit içinde yok");
                cues.Add(cue);
            }
            CollectionAssert.AllItemsAreUnique(cues, "altı rakip olayının ipucu sesleri farklı olmalı");
        }

        // ---------- mayın ve video poker ayrımı ----------
        [Test] public void Mines_and_video_poker_use_distinct_sounds_in_tables_part()
        {
            Assert.AreEqual("mine", HallSounds.SoundOf("mines"));
            Assert.AreEqual("beep", HallSounds.SoundOf("videopoker"));
            Assert.AreNotEqual(HallSounds.SoundOf("mines"), HallSounds.SoundOf("videopoker"));
            Assert.AreEqual(SoundPart.Tables, Sfx.PartOf("mine"));
            Assert.AreEqual(SoundPart.Crowd, Sfx.PartOf("walk"));

            var mine = SoundTests.Shape(MakeSound("mine"));
            var beep = SoundTests.Shape(MakeSound("beep"));
            float diff = mine.Zip(beep, (x, y) => Mathf.Abs(x - y)).Sum();
            Assert.Greater(diff, .5f, "mayın ve video poker sesleri birbirine çok benziyor");
        }

        [Test] public void Walk_sound_is_short_soft_and_clean()
        {
            CollectionAssert.Contains(PeopleSounds.All, "walk");
            Assert.GreaterOrEqual(PeopleSounds.Gap("walk"), 1.5f);
            var d = MakeSound("walk");
            var sit = MakeSound("sit");
            static float Rms(float[] x) => Mathf.Sqrt(x.Average(v => v * v));
            Assert.That(d.Length / (float)Synth.Hz, Is.InRange(.2f, .5f));
            Assert.LessOrEqual(d.Max(Mathf.Abs), .14f);
            Assert.Less(Rms(d), Rms(sit), "yürüme sesi oturmadan kısık olmalı");
            Assert.Less(Mathf.Abs(d[0]), .005f, "başında tıklama");
            Assert.Less(Mathf.Abs(d[^1]), .005f, "sonunda tıklama");
        }

        // ---------- görsel makine sesleri ----------
        [Test] public void Machine_sounds_follow_visual_rounds_and_nearest_ear()
        {
            LogAssert.ignoreFailingMessages = true;
            var mines = Put("mines", -3, 0);
            var poker = Put("videopoker", 3, 0);
            var rocket = Put("rocket", 0, 3);
            var slot = Put("slot", 0, -3);
            Assert.IsNotNull(mines.Screen);
            Assert.IsNotNull(poker.Screen);
            Assert.IsNotNull(rocket.Screen);
            Assert.Greater(slot.Screens.Count, 0);

            var focus = new Vector3(-3, 0, 0);
            var close = new List<string>();
            var far = new List<string>();
            var machines = new MachineSounds
            {
                near = p => Mathf.Clamp01(1 - (p - focus).magnitude / 20),
                close = (s, _, _, _) => close.Add(s),
                far = (s, _, _, _) => far.Add(s),
            };

            void Step(float seconds)
            {
                for (float t = 0; t < seconds; t += .05f)
                {
                    foreach (var p in world.items.Values) foreach (var s in p.Screens) s.Step(.05f);
                    machines.Step(world.items.Values, .05f);
                }
            }

            Step(.5f);
            Assert.IsEmpty(close, "boşta makine sessiz");
            Assert.IsEmpty(far, "uzak makine boşta sessiz");
            Assert.AreSame(mines, machines.Ear);

            // mayın en yakında: her açılan kutu tıkırtı verir, hiç beep çalmaz
            var minesRound = new MinesRound { order = Enumerable.Range(0, MachineGames.Boxes).ToArray(), mines = new bool[MachineGames.Boxes], opened = 4, pays = 2 };
            mines.Screen.Play(minesRound);
            Step(2.2f);
            Assert.AreEqual(4, close.Count(s => s == "mine"));
            Assert.AreEqual(0, close.Count(s => s == "beep"));
            Assert.IsEmpty(far);

            // video poker en yakında: ilk dağıtım ve değişim iki kez beep; mayın uzakta yalnız ilk kutu
            close.Clear(); far.Clear();
            focus = new Vector3(3, 0, 0);
            Step(.1f);
            Assert.AreSame(poker, machines.Ear);
            var pokerRound = new PokerRound
            {
                dealt = new[] { 0, 5, 10, 15, 20 },
                final = new[] { 1, 6, 11, 16, 21 },
                held = 0,
                hand = PokerHand.Nothing,
                pays = 0,
            };
            poker.Screen.Play(pokerRound);
            mines.Screen.Play(new MinesRound { order = Enumerable.Range(0, MachineGames.Boxes).ToArray(), mines = new bool[MachineGames.Boxes], opened = 4, pays = 2 });
            Step(2.4f);
            Assert.AreEqual(2, close.Count(s => s == "beep"), "yakındaki video poker dağıtım ve değişimde ses verir");
            Assert.AreEqual(1, far.Count(s => s == "mine"), "uzaktaki mayın yalnız ilk açılışta duyulur");

            // roket kalkışta, slot başlangıçta ses verir
            close.Clear(); far.Clear();
            rocket.Screen.Play(new RocketRound { stop = 2, crash = 3, pays = 2 });
            slot.Screens[0].Play(new SlotRound { stops = new[] { 0, 1, 2 }, pays = 0 });
            Step(.5f);
            Assert.AreEqual(1, far.Count(s => s == "rocket"));
            Assert.AreEqual(1, far.Count(s => s == "slot"));

            // atlanan gecede sessiz
            close.Clear(); far.Clear();
            machines.quiet = () => true;
            poker.Screen.Play(new PokerRound { dealt = new[] { 0, 5, 10, 15, 20 }, final = new[] { 1, 6, 11, 16, 21 }, held = 0 });
            Step(1.5f);
            Assert.IsEmpty(close);
            Assert.IsEmpty(far);
        }

        // ---------- sakin salonda yürüme sesi ----------
        [Test] public void Walking_footsteps_play_only_when_moving_inside_quiet_and_near()
        {
            var heard = new List<(string sound, float at)>();
            float now = 100;
            var people = new PeopleSounds
            {
                near = _ => 1,
                speaker = (s, _, _, _) => { heard.Add((s, now)); return true; },
            };

            void WalkSteps(Agent a, int count, Vector3 delta)
            {
                for (int i = 0; i < count; i++)
                {
                    now += .1f;
                    a.transform.position += delta;
                    people.Step(g, now);
                }
            }

            // hareketsiz ama Act.Walk: sessiz
            var guest = Person(Role.Guest, new Vector2(0, 0), true);
            guest.body.act = Act.Walk;
            WalkSteps(guest, 30, Vector3.zero);
            Assert.IsEmpty(heard, "hareketsiz ajan ses çıkarmamalı");

            // içeride hareket ederken, sakin salonda ve kameraya yakın: duyulur, aralar korunur
            WalkSteps(guest, 100, new Vector3(.12f, 0, 0));
            var walkTimes = heard.Where(h => h.sound == "walk").Select(h => h.at).ToList();
            Assert.GreaterOrEqual(walkTimes.Count, 3, "sakin salonda yürüyen müşteri duyulmalı");
            for (int i = 1; i < walkTimes.Count; i++)
                Assert.GreaterOrEqual(walkTimes[i] - walkTimes[i - 1], PeopleSounds.Gap("walk") - .01f);

            // kamera uzaktayken sessiz
            heard.Clear();
            people.Clear();
            people.near = _ => PeopleSounds.WalkNear - .1f;
            WalkSteps(guest, 40, new Vector3(-.12f, 0, 0));
            Assert.IsEmpty(heard, "kamera uzaktayken yürüme sesi duyulmamalı");

            // kapının dışında sessiz
            heard.Clear();
            people.Clear();
            people.near = _ => 1;
            var outside = Person(Role.Guest, new Vector2(-world.data.room.w / 2 - 1f, 0), false);
            outside.body.act = Act.Walk;
            WalkSteps(outside, 40, new Vector3(0, 0, .12f));
            Assert.IsEmpty(heard, "kapı dışında yürüyen duyulmamalı");

            // kalabalık >= 10 iken sessiz
            heard.Clear();
            people.Clear();
            for (int i = crowd.Count(Role.Guest); i < PeopleSounds.QuietCrowd; i++)
                Person(Role.Guest, new Vector2(1 + i * .2f, 2), true);
            Assert.GreaterOrEqual(crowd.Count(Role.Guest), PeopleSounds.QuietCrowd);
            WalkSteps(guest, 50, new Vector3(.12f, 0, 0));
            Assert.IsEmpty(heard, "kalabalıkta yürüme sesi susturulmalı");
        }
    }
}
