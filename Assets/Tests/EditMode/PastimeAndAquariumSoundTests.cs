using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Eğlence masaları (bilardo, langırt, hava hokeyi, atari, pinball) ve akvaryum sesleri (#1241).
    public class PastimeAndAquariumSoundTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;
        bool oldEffects, oldMuted;

        static readonly (string item, string sound)[] PastimeCases =
        {
            ("pooltable", "pool"),
            ("foosball", "foosball"),
            ("airhockey", "airhockey"),
            ("arcade", "arcade"),
            ("pinball", "pinball"),
            ("cocktailarcade", "arcade"),
        };

        static readonly string[] AllNewSounds = { "pool", "foosball", "airhockey", "arcade", "pinball", "aquarium" };

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            ItemPacks.Reset();
            ItemNames.Register();
            StaffFloor.DropErrands();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            (oldEffects, oldMuted) = (Effects.Fewer, Sfx.Muted);
            Effects.Fewer = false;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            g = Make.Map(new Staff(), new Rooms());
            Assert.IsTrue(g.MoveIn(Make.Room(3), 1500));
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
            Effects.Fewer = oldEffects;
            Sfx.Muted = oldMuted;
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
            ItemPacks.Reset();
            ItemNames.Register();
        }

        PlacedItem Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.x, d.z) = (world.data.nextId++, x, z);
            world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>();
            p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d);
            p.Set(d, pos, rot, false);
            world.items[d.id] = p;
            world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(i => i.NavBlocks()));
            return p;
        }

        Agent Guest(Vector2 at)
        {
            var a = new GameObject("Guest").AddComponent<Agent>();
            a.transform.SetParent(crowd.transform);
            a.Init(Role.Guest, at, true);
            a.transform.position = new Vector3(at.x, 0, at.y);
            crowd.all.Add(a);
            return a;
        }

        static float[] MakeSound(string name) => SoundKit.All.Single(s => s.name == name).make();

        [Test] public void Pastime_and_aquarium_sounds_exist_are_clean_and_belong_to_a_part()
        {
            var sfxGo = new GameObject("SfxTest");
            try
            {
                var sfx = sfxGo.AddComponent<Sfx>();
                typeof(Sfx).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(sfx, null);
                foreach (var name in AllNewSounds)
                {
                    var d = MakeSound(name);
                    Assert.IsNotNull(d, name);
                    Assert.IsTrue(Sfx.Knows(name), name + " Sfx içinde yok");
                    Assert.AreEqual(name == "aquarium" ? SoundPart.Crowd : SoundPart.Tables, Sfx.PartOf(name), name + " bölümü");
                    Assert.That(d.Length / (float)Synth.Hz, Is.InRange(.2f, 3f), name + " süresi");
                    Assert.That(d.Max(Mathf.Abs), Is.InRange(.1f, .6f), name + " yüksekliği");
                    Assert.IsFalse(d.Any(float.IsNaN), name);
                    Assert.Less(Mathf.Abs(d[^1]), .02f, name + " sonunda tıklama");
                    Assert.Less(Mathf.Abs(d.Average()), .02f, name + " DC kayması");
                    CollectionAssert.AreEqual(d, MakeSound(name), name + " sabit tohumlu");
                }
                Assert.LessOrEqual(MakeSound("aquarium").Max(Mathf.Abs), .14f, "akvaryum sesi çok kısık olmalı");

                var unique = new[] { "pool", "foosball", "airhockey", "arcade", "pinball" };
                for (int i = 0; i < unique.Length; i++)
                    for (int j = i + 1; j < unique.Length; j++)
                    {
                        float diff = SoundTests.Shape(MakeSound(unique[i])).Zip(SoundTests.Shape(MakeSound(unique[j])), (x, y) => Mathf.Abs(x - y)).Sum();
                        Assert.Greater(diff, .5f, $"{unique[i]} ve {unique[j]} birbirine çok benziyor");
                    }
            }
            finally { Object.DestroyImmediate(sfxGo); }
        }

        [Test] public void Pastimes_map_every_game_to_a_sound_and_leave_benches_silent()
        {
            foreach (var (item, sound) in PastimeCases)
            {
                Assert.AreEqual(sound, Pastimes.SoundOf(item), item);
                CollectionAssert.Contains(PeopleSounds.All, sound, item);
            }
            Assert.IsNull(Pastimes.SoundOf("queuebench"));
            Assert.IsNull(Pastimes.SoundOf("borne"));
        }

        [Test] public void Pastime_sounds_play_sparsely_only_when_near_and_not_for_spectators()
        {
            foreach (var (item, sound) in PastimeCases)
            {
                var heard = new List<(string sound, float at)>();
                float now = 100;
                var people = new PeopleSounds
                {
                    near = _ => 1f,
                    speaker = (s, _, _, _) => { heard.Add((s, now)); return true; },
                };

                var p = Put(item, 0, 0);
                var guest = Guest(Vector2.zero);
                guest.StartAt(p.seats[0]);

                for (float t = 0; t < 18f; t += .05f) { now += .05f; people.Step(g, now); }

                var hits = heard.Where(h => h.sound == sound).Select(h => h.at).ToList();
                Assert.GreaterOrEqual(hits.Count, 2, $"{item} ({sound}) seyrek de olsa duyulmalı");
                for (int i = 1; i < hits.Count; i++)
                    Assert.GreaterOrEqual(hits[i] - hits[i - 1], PeopleSounds.Gap(sound) - .02f, item);

                // kamera uzaktayken duyulmaz
                heard.Clear();
                people.Clear();
                people.near = _ => PeopleSounds.PastimeNear - .05f;
                for (float t = 0; t < 12f; t += .05f) { now += .05f; people.Step(g, now); }
                Assert.AreEqual(0, heard.Count(h => h.sound == sound), $"{item} uzakta sessiz olmalı");

                crowd.all.Remove(guest);
                Object.DestroyImmediate(guest.gameObject);
                world.items.Remove(p.data.id);
                world.data.items.Remove(p.data);
                Object.DestroyImmediate(p.gameObject);
            }

            // hava hokeyi seyircisi (seat 2 -> Act.Look) ses çıkarmaz
            var hockey = Put("airhockey", 0, 0);
            var watcher = Guest(Vector2.zero);
            watcher.StartAt(hockey.seats[2]);
            var watcherHeard = new List<string>();
            var people2 = new PeopleSounds { near = _ => 1f, speaker = (s, _, _, _) => { watcherHeard.Add(s); return true; } };
            for (float t = 0; t < 12f; t += .05f) people2.Step(g, 100 + t);
            Assert.AreEqual(0, watcherHeard.Count(s => s == "airhockey"), "seyirci hava hokeyi sesi çıkarmamalı");
        }

        [Test] public void Aquarium_plays_soft_intermittent_water_sound_only_when_working_and_near()
        {
            var p = Put(Lobby.Aquarium, 0, 0);
            var motion = p.GetComponentInChildren<AquariumMotion>();
            Assert.IsNotNull(motion);

            float now = 0, nearness = 1f;
            var heard = new List<(float at, float loud)>();
            motion.near = _ => nearness;
            motion.speaker = (s, _, l) => { if (s == "aquarium") heard.Add((now, l)); return true; };

            void Run(float seconds)
            {
                for (float t = 0; t < seconds; t += .05f)
                {
                    now += .05f;
                    motion.Step(.05f);
                }
            }

            // yakında: seyrek aralıklarla ve kısık sesle çalar
            Run(15f);
            Assert.That(heard.Count, Is.InRange(1, 4), "akvaryum arada bir duyulmalı");
            Assert.IsTrue(heard.All(h => h.loud <= .25f), "akvaryum sesi kısık kalmalı");
            for (int i = 1; i < heard.Count; i++)
                Assert.GreaterOrEqual(heard[i].at - heard[i - 1].at, AquariumMotion.SoundGap - .02f);

            // uzakta: baskınlaşmaz, hiç çalmaz
            heard.Clear();
            nearness = AquariumMotion.SoundNear - .05f;
            Run(15f);
            Assert.IsEmpty(heard, "akvaryum kamera uzaktayken duyulmamalı");

            // bozukken veya Fewer effects açıkken sessiz
            nearness = 1f;
            p.data.broken = true;
            Run(10f);
            Assert.IsEmpty(heard, "bozuk akvaryum sessiz");

            p.data.broken = false;
            Effects.Fewer = true;
            Run(10f);
            Assert.IsEmpty(heard, "Fewer effects açıkken akvaryum sessiz");
        }
    }
}
