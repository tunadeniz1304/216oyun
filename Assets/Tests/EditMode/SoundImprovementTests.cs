using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Issue #785: motor, anlık sesler, uzak masalar ve gece uğultusu üst üste binmesin, uzaktan kısılsın.
    public class SoundImprovementTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        IsoCamera oldCam, cam;
        Func<float> oldClock;
        bool oldMuted;
        GameObject sfxGo, camGo, worldGo, crowdGo;
        Game g;
        PeopleSounds people;
        readonly List<(string sound, float at)> heard = new();
        float now;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            StaffFloor.DropErrands();
            oldWorld = World.I; oldCrowd = Crowd.I; oldCam = IsoCamera.I;
            oldClock = Sfx.Clock; oldMuted = Sfx.Muted;
            Sfx.Muted = false;
            Sfx.Clock = () => Time.unscaledTime;
            heard.Clear();
            now = 0;
        }

        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close();
            StaffFloor.DropErrands();
            if (sfxGo) Object.DestroyImmediate(sfxGo);
            if (camGo) Object.DestroyImmediate(camGo);
            if (crowdGo) Object.DestroyImmediate(crowdGo);
            if (worldGo) Object.DestroyImmediate(worldGo);
            Sfx.Muted = oldMuted;
            Sfx.Clock = oldClock;
            IsoCamera.I = oldCam;
            World.I = oldWorld;
            Crowd.I = oldCrowd;
            (sfxGo, camGo, worldGo, crowdGo, cam, world, crowd, g, people) = (null, null, null, null, null, null, null, null, null);
        }

        // ---------- motor ve uğultu ----------
        [Test] public void Engine_wave_is_filtered_noise_loop_not_pure_sine()
        {
            var d = EngineSound.Wave();
            Assert.GreaterOrEqual(d.Length / (float)Synth.Hz, 1f, "motor en az bir saniyelik döngü");
            Assert.IsFalse(d.Any(float.IsNaN));
            float maxStep = 0;
            for (int i = 1; i < d.Length; i++) maxStep = Mathf.Max(maxStep, Mathf.Abs(d[i] - d[i - 1]));
            Assert.LessOrEqual(Mathf.Abs(d[0] - d[^1]), maxStep, "döngü dikişi tıklamaz");
            Assert.Less(Mathf.Abs(d.Average()), .02f, "motor DC kayması");
            float peak = d.Max(x => Mathf.Abs(x));
            Assert.Greater(peak, .2f);
            Assert.Less(peak, 1f);
            CollectionAssert.AreEqual(d, EngineSound.Wave(), "motor her açılışta aynı");

            var shape = SoundTests.Shape(d);
            Assert.Greater(shape[0], .45f, "motorun gövdesi pes");
            Assert.Less(shape[2], .25f, "tiz enerji az");
            Assert.Less(shape[5], .65f, "saf sinüs değil, süzülmüş hışırtı");
        }

        [Test] public void Engine_voice_stays_in_the_background()
        {
            Assert.That(EngineSound.Most, Is.InRange(.16f, .20f), "motor artık ortam seviyesinde kısık");
            Assert.LessOrEqual(EngineSound.Most, .2f);
            Assert.AreEqual(EngineSound.Most, EngineSound.Volume(1f, 1f, false), 1e-5f, "en yakın araba bile kısık");
            Assert.Less(EngineSound.Volume(1f, 1f, false), .21f);
            Assert.Less(EngineSound.Volume(.45f, 1f, false), EngineSound.Volume(1f, 1f, false), "uzaktaki araba daha kısık");
            Assert.AreEqual(0f, EngineSound.Volume(1f, 1f, true), "ses kapalıyken motor susar");
            Assert.AreEqual(0f, EngineSound.Volume(1f, 0f, false), "Crowd 0'da motor susar");
            var d = EngineSound.Wave();
            Assert.That(d.Max(Mathf.Abs), Is.InRange(.2f, 1f), "motor dalgası şeklini korur");
        }

        [Test] public void Night_hum_and_improved_sounds_are_warm_clean_and_seamless()
        {
            foreach (bool crowd in new[] { false, true })
            {
                var d = SoundKit.Hum(crowd);
                string who = crowd ? "kalabalık uğultu" : "sakin uğultu";
                Assert.IsFalse(d.Any(float.IsNaN), who);
                float jump = 0;
                for (int i = 1; i < d.Length; i++) jump = Mathf.Max(jump, Mathf.Abs(d[i] - d[i - 1]));
                Assert.LessOrEqual(Mathf.Abs(d[0] - d[^1]), jump, who + " dikişsiz döner");
                Assert.Less(Mathf.Abs(d.Average()), .02f, who + " DC kayması");
                float rms = Mathf.Sqrt(d.Average(x => x * x));
                if (!crowd) Assert.Greater(rms, .02f, "sakin salonun havası sessiz anlarda da sıfıra düşmez");
                else Assert.Less(SoundTests.Shape(d)[5], .75f, "kalabalık uğultusu vızıltılı robot korosu değil");
            }

            var limits = new Dictionary<string, (float lo, float hi)>
            {
                ["slot"] = (.12f, .34f),
                ["beep"] = (.10f, .24f),
                ["glass"] = (.10f, .26f),
                ["entry"] = (.12f, .28f),
                ["wheel"] = (.14f, .32f),
                ["piano"] = (.14f, .32f),
            };
            foreach (var pair in limits)
            {
                string name = pair.Key;
                var (lo, hi) = pair.Value;
                var d = SoundKit.All.Single(s => s.name == name).make();
                Assert.IsFalse(d.Any(float.IsNaN), name);
                Assert.Less(Mathf.Abs(d[0]), .02f, name + " tıkla başlamaz");
                Assert.Less(Mathf.Abs(d[^1]), .02f, name + " tıkla bitmez");
                Assert.Less(Mathf.Abs(d.Average()), .02f, name + " DC kayması");
                Assert.That(d.Max(x => Mathf.Abs(x)), Is.InRange(lo, hi), name + " tepe sınırı");
            }
        }

        // ---------- anlık sesler ----------
        [Test] public void Sfx_now_enforces_global_breath_and_channel_limit()
        {
            sfxGo = new GameObject("TestSfx");
            var sfx = sfxGo.AddComponent<Sfx>();
            // Düzenleme kipinde Awake kendiliğinden çağrılmaz: hoparlörleri ve sesleri elle kur.
            typeof(Sfx).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(sfx, null);
            camGo = new GameObject("TestCam");
            cam = camGo.AddComponent<IsoCamera>();
            cam.target = Vector3.zero;
            cam.size = 8.2f;
            IsoCamera.I = cam;
            Sfx.Muted = true;
            now = 10f;
            Sfx.Clock = () => now;
            Sfx.ResetNow();

            Assert.IsTrue(Sfx.Now("flip", Vector3.zero, 1f));
            Assert.IsFalse(Sfx.Now("shaker", Vector3.zero, 1f), "aynı anda farklı ses genel nefeste reddedilir");
            now += Sfx.NowBreath + .01f;
            Assert.IsTrue(Sfx.Now("shaker", Vector3.zero, 1f), "nefes geçince sıradaki ses çalar");

            now = 20f;
            Sfx.ResetNow();
            Assert.IsTrue(Sfx.Now("wheel", Vector3.zero, 1f));
            now += Sfx.NowBreath + .01f;
            Assert.IsTrue(Sfx.Now("clack", Vector3.zero, 1f));
            now += Sfx.NowBreath + .01f;
            Assert.IsTrue(Sfx.Now("shaker", Vector3.zero, 1f));
            now += Sfx.NowBreath + .01f;
            Assert.IsFalse(Sfx.Now("dice", Vector3.zero, 1f), "kanallar dolunca dördüncü ses susar");
            now += 4f;
            Assert.IsTrue(Sfx.Now("dice", Vector3.zero, 1f), "ilk sesin süresi bitince kanal açılır");
        }

        [Test] public void People_moments_respect_distance_breath_and_per_sound_gap()
        {
            Hall();
            now = 100f;
            people = new PeopleSounds
            {
                near = _ => 1f,
                speaker = (sound, _, _, _) => { heard.Add((sound, now)); return true; },
                moment = (sound, _, _) => heard.Add((sound, now))
            };
            Assert.Greater(PeopleSounds.MomentGap, PeopleSounds.MomentBreath);

            var b1 = Worker(Role.Bartender, new Vector2(-2, 0));
            var b2 = Worker(Role.Bartender, new Vector2(2, 0));
            b1.body.Play(Gesture.Mix, PersonBody.MixSeconds);
            b2.body.Play(Gesture.Mix, PersonBody.MixSeconds);
            Watch(new[] { b1, b2 }, .4f);
            Assert.AreEqual(1, heard.Count(h => h.sound == "shaker"), "aynı karede iki barmen tek shaker çalar");
            float first = heard.Single(h => h.sound == "shaker").at;

            now = first + PeopleSounds.MomentBreath + .02f;
            MixingBartender(new Vector2(0, 2));
            people.Step(g, now);
            Assert.AreEqual(1, heard.Count(h => h.sound == "shaker"), "MomentGap içinde aynı ses susar");

            now = first + PeopleSounds.MomentGap + .02f;
            MixingBartender(new Vector2(0, -2));
            people.Step(g, now);
            Assert.AreEqual(2, heard.Count(h => h.sound == "shaker"), "MomentGap geçince aynı ses yeniden çalar");

            crowd.all.Clear();
            heard.Clear();
            now = 200f;
            people = new PeopleSounds
            {
                near = _ => 1f,
                speaker = (sound, _, _, _) => { heard.Add((sound, now)); return true; },
                moment = (sound, _, _) => heard.Add((sound, now))
            };
            var bMix = Worker(Role.Bartender, new Vector2(-1, 0));
            var guard = Worker(Role.Guard, new Vector2(1, 0));
            var guard2 = Worker(Role.Guard, new Vector2(2, 0));
            people.Step(g, now); // ilk karede mevcut duruşları kaydet
            heard.Clear();
            now += .05f;
            bMix.body.Play(Gesture.Mix, PersonBody.MixSeconds);
            bMix.body.Advance(.31f);
            guard.body.Play(Gesture.Part, 2f);
            people.Step(g, now);
            CollectionAssert.AreEqual(new[] { "shaker" }, heard.Select(h => h.sound).ToArray(), "barmen ve fedai aynı anda: nefes ikinciyi keser");

            now += PeopleSounds.MomentBreath + .02f;
            guard2.body.Play(Gesture.Part, 2f);
            people.Step(g, now);
            CollectionAssert.AreEqual(new[] { "shaker", "tussle" }, heard.Select(h => h.sound).ToArray(), "nefes geçince yeni anlık ses çalar");

            crowd.all.Clear();
            heard.Clear();
            now = 300f;
            people = new PeopleSounds
            {
                near = _ => 0f,
                speaker = (sound, _, _, _) => { heard.Add((sound, now)); return true; },
                moment = (sound, _, _) => heard.Add((sound, now))
            };
            var farGuard = Worker(Role.Guard, new Vector2(0, 0));
            var farCashier = Worker(Role.Cashier, new Vector2(1, 0));
            people.Step(g, now);
            now += .05f;
            MixingBartender(new Vector2(-1, 0));
            farGuard.body.Play(Gesture.Part, 2f);
            farCashier.body.Play(Gesture.Pay, PersonBody.PaySeconds);
            people.Step(g, now);
            Assert.IsEmpty(heard, "uzaktaki çalışanların anlık sesi duyulmaz");
        }

        // ---------- uzak masalar ----------
        [Test] public void Distant_tables_are_attenuated_by_distance_and_offscreen_tables_are_silent()
        {
            Assert.AreEqual(0f, TableSounds.FarScale(0f));
            Assert.AreEqual(0f, TableSounds.FarScale(TableSounds.FarFloor));
            Assert.AreEqual(0f, TableSounds.FarScale(TableSounds.FarFloor - .05f));
            float last = 0;
            foreach (float p in new[] { .11f, .25f, .5f, .75f, 1f })
            {
                float scale = TableSounds.FarScale(p);
                Assert.Greater(scale, last, p + " yakınlığında ses büyümeli");
                Assert.LessOrEqual(scale, TableSounds.FarCap);
                last = scale;
            }
            Assert.AreEqual(TableSounds.FarCap, TableSounds.FarScale(1f), 1e-4f);
            Assert.AreEqual(TableSounds.FarCap, TableSounds.FarScale(3f), 1e-4f);

            Hall();
            var a = Put("blackjack", 0, 0);
            var b = Put("hilo", 1, 0);
            var c = Put("barbut", 2, 0);
            var d = Put("roulette", 3, 0);
            Assert.IsNotNull(a.Bets); Assert.IsNotNull(b.Bets); Assert.IsNotNull(c.Bets); Assert.IsNotNull(d.Bets);
            var proximity = new Dictionary<Vector3, float>
            {
                [a.transform.position] = 1f,
                [b.transform.position] = .55f,
                [c.transform.position] = .2f,
                [d.transform.position] = .05f,
            };
            var close = new List<(string sound, Vector3 at, float loud)>();
            var far = new List<(string sound, Vector3 at, float loud)>();
            var ears = new TableSounds
            {
                near = p => proximity.GetValueOrDefault(p, 0f),
                close = (sound, at, loud, pitch) => close.Add((sound, at, loud)),
                far = (sound, at, loud, pitch) => far.Add((sound, at, loud))
            };
            ears.Step(world.items.Values);
            Assert.AreSame(a, ears.Ear);
            foreach (var table in new[] { a, b, c, d }) table.Bets.Sounded("flip", 1f);
            Assert.AreEqual(1, close.Count, "yalnız odak masası yakından duyulur");
            Assert.AreEqual(a.transform.position, close[0].at);
            Assert.AreEqual(2, far.Count, "orta ve uzak masa duyulur, ekran dışı masa susar");
            Assert.Less(far[0].loud, close[0].loud, "uzaktaki masa odak masasından kısık");
            Assert.Less(far[1].loud, far[0].loud, "daha uzak masa daha kısık");
            Assert.AreEqual(b.transform.position, far[0].at);
            Assert.AreEqual(c.transform.position, far[1].at);
        }

        // ---------- salon ve çalışanlar ----------
        void Hall()
        {
            LogAssert.ignoreFailingMessages = true;
            Game.Close();
            GameMode.OldMenu = false;
            StaffFloor.DropErrands();
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            worldGo = world.gameObject;
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            crowdGo = crowd.gameObject;
            g = Make.Map(new Staff(), new Rooms());
            Assert.IsTrue(g.MoveIn(Make.Room(), 1500));
            world.data = g.Venue.hall;
            (world.data.room.w, world.data.room.d) = (14, 12);
            Rebuild();
        }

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

        Agent Worker(Role role, Vector2 at)
        {
            var a = new GameObject(role.ToString()).AddComponent<Agent>();
            a.transform.SetParent(crowd.transform);
            a.worker = new Worker { role = role.ToString() };
            a.Init(role, at, true);
            a.transform.position = new Vector3(at.x, 0, at.y);
            crowd.all.Add(a);
            return a;
        }

        Agent MixingBartender(Vector2 at)
        {
            var a = Worker(Role.Bartender, at);
            a.body.Play(Gesture.Mix, PersonBody.MixSeconds);
            a.body.Advance(.31f);
            return a;
        }

        void Watch(IEnumerable<Agent> agents, float seconds)
        {
            for (float t = 0; t < seconds; t += .02f)
            {
                now += .02f;
                foreach (var a in agents) if (a) a.body.Advance(.02f);
                people.Step(g, now);
            }
        }
    }
}
