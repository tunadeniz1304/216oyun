using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Limanın arka plan sesi (#1173): kısık deniz döngüsü, gündüz seyrek martı, 2. ve 3. mekânda susma.
    public class HarborSoundTests
    {
        World oldWorld, world;
        GameObject worldGo, harborGo;
        bool oldMuted;
        float oldCrowd;
        readonly List<(string sound, float loud, float at)> heard = new();
        float clock;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false;
            oldWorld = World.I; oldMuted = Sfx.Muted; oldCrowd = Sfx.Level(SoundPart.Crowd);
            Sfx.Muted = false; Sfx.SetLevel(SoundPart.Crowd, 1f);
            MoveFeel.Clear();
            heard.Clear(); clock = 0;
            worldGo = new GameObject("HarborSoundWorld");
            world = World.I = worldGo.AddComponent<World>();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            Sfx.Muted = oldMuted; Sfx.SetLevel(SoundPart.Crowd, oldCrowd);
            MoveFeel.Clear();
            if (harborGo) Object.DestroyImmediate(harborGo);
            if (worldGo) Object.DestroyImmediate(worldGo);
            harborGo = null; worldGo = null; world = null;
            World.I = oldWorld;
        }

        /// 1., 2. ya da 3. mekânda gündüz başlar; dünya o salonu gösterir.
        Game At(int tier)
        {
            Game.Close();
            var g = Make.Map();
            Assert.IsTrue(g.MoveIn(Make.Room(tier), 0), tier + ". mekâna girilemedi");
            world.data = g.Venue.hall;
            return g;
        }

        HarborSound Harbor()
        {
            if (harborGo) Object.DestroyImmediate(harborGo);
            harborGo = new GameObject("HarborSound");
            var h = harborGo.AddComponent<HarborSound>();
            h.play = (sound, loud) => { heard.Add((sound, loud, clock)); return true; };
            return h;
        }

        void Run(HarborSound harbor, float seconds, bool paused = false)
        {
            for (float t = 0; t < seconds; t += .1f) { clock += .1f; harbor.Step(.1f, paused); }
        }

        [Test] public void Harbor_bed_is_quiet_seamless_and_stable()
        {
            Assert.AreEqual(8f, SoundKit.HarborSeconds);
            var d = SoundKit.HarborBed();
            Assert.AreEqual(SoundKit.HarborSeconds, d.Length / (float)Synth.Hz, .01f);
            Assert.IsFalse(d.Any(float.IsNaN));
            Assert.That(d.Max(Mathf.Abs), Is.InRange(.1f, .45f), "liman döngüsü kısık");
            Assert.Less(Mathf.Abs(d.Average()), .02f, "DC kayması");

            float jump = 0;
            for (int i = 1; i < d.Length; i++) jump = Mathf.Max(jump, Mathf.Abs(d[i] - d[i - 1]));
            Assert.LessOrEqual(Mathf.Abs(d[0] - d[^1]), jump, "başı-sonu dikişsiz");
            for (int s = 0; s < (int)SoundKit.HarborSeconds; s++)
                Assert.Greater(d.Skip(s * Synth.Hz).Take(Synth.Hz).Max(Mathf.Abs), .02f, s + ". saniye sessiz");
            CollectionAssert.AreEqual(d, SoundKit.HarborBed(), "her açılışta aynı");
        }

        [Test] public void Harbor_levels_never_lead_and_respect_the_gates()
        {
            Assert.Less(HarborSound.BedMost, HallHum.RoomMost, "deniz döngüsü oda tonundan kısık");
            Assert.LessOrEqual(HarborSound.BedMost, .12f);
            Assert.Less(HarborSound.GullMost, HallHum.Most * .5f, "martı uğultunun yarısından da kısık");
            Assert.Less(HarborSound.GullMost, MorningSounds.Plan.Where(p => p.sound == "gull").Min(p => p.loud), "sabah martısından kısık");
            Assert.GreaterOrEqual(HarborSound.GullMost * .4f * .6f, .03f, "en uzak kamerada ve sessiz saatte de duyulur (Sfx eşiği)");
            Assert.LessOrEqual(HarborSound.BedLevel(1f, 1f, 1f), .12f, "en açık liman bile kısık");
            Assert.AreEqual(0f, HarborSound.BedLevel(1f, 0f, 1f), "Crowd 0'da susar");
            Assert.AreEqual(0f, HarborSound.BedLevel(0f, 1f, 1f), "kapı kapalıyken susar");
            Assert.Less(HarborSound.BedLevel(1f, 1f, .6f), HarborSound.BedLevel(1f, 1f, 1f), "sessiz saatte daha kısık");

            Assert.AreEqual(1f, HarborSound.Gate(Phase.Day, false, false, false, false, false, false));
            Assert.AreEqual(1f, HarborSound.Gate(Phase.Night, false, false, false, false, false, false));
            Assert.AreEqual(1f, HarborSound.Gate(Phase.Closing, false, false, false, false, false, false));
            Assert.AreEqual(HarborSound.PausedShare, HarborSound.Gate(Phase.Night, false, false, false, true, false, false), .001f);
            foreach (var phase in new[] { Phase.Map, Phase.Report, Phase.Over })
                Assert.AreEqual(0f, HarborSound.Gate(phase, false, false, false, false, false, false), phase.ToString());
            Assert.AreEqual(0f, HarborSound.Gate(Phase.Night, true, false, false, false, false, false), "atlanan gece");
            Assert.AreEqual(0f, HarborSound.Gate(Phase.Night, false, true, false, false, false, false), "ışıklar kapalı");
            Assert.AreEqual(0f, HarborSound.Gate(Phase.Night, false, false, true, false, false, false), "duraklat menüsü");
            Assert.AreEqual(0f, HarborSound.Gate(Phase.Night, false, false, false, false, true, false), "sessiz");
            Assert.AreEqual(0f, HarborSound.Gate(Phase.Night, false, false, false, false, false, true), "gemide");

            Assert.AreEqual(1f, HarborSound.GullGate(Phase.Day, false, false, false, false, false, false));
            Assert.AreEqual(0f, HarborSound.GullGate(Phase.Night, false, false, false, false, false, false), "gece martı yok");
            Assert.AreEqual(0f, HarborSound.GullGate(Phase.Closing, false, false, false, false, false, false), "kapanışta martı yok");
            Assert.AreEqual(0f, HarborSound.GullGate(Phase.Day, true, false, false, false, false, false), "atlanan gündüz");
            Assert.AreEqual(0f, HarborSound.GullGate(Phase.Day, false, false, false, false, true, false), "sessizde martı yok");
            Assert.AreEqual(0f, HarborSound.GullGate(Phase.Day, false, false, false, true, false, false), "duraklamada martı yok");
            Assert.AreEqual(0f, HarborSound.GullGate(Phase.Day, false, false, false, false, false, true), "gemide martı yok");
        }

        [Test] public void Harbor_gulls_are_sparse_quiet_and_only_by_day_in_the_harbor()
        {
            var g = At(1);
            var harbor = Harbor();
            Run(harbor, 25f);
            var calls = heard.Where(h => h.sound == "gull").ToList();
            Assert.GreaterOrEqual(calls.Count, 2, "limanda gündüz kısık martı çalmalı");
            Assert.IsTrue(heard.All(h => h.sound == "gull"), "liman ambiyansı yalnız martı çağırır");
            foreach (var c in calls) Assert.LessOrEqual(c.loud, HarborSound.GullMost + .0001f, "martı kısık");
            Assert.GreaterOrEqual(calls[0].at, HarborSound.GullFirst - .11f, "ilk martı hemen patlamaz");
            for (int i = 1; i < calls.Count; i++)
                Assert.GreaterOrEqual(calls[i].at - calls[i - 1].at, HarborSound.GullMin - .11f, "martılar seyrek");

            heard.Clear(); clock = 0;
            Assert.IsTrue(g.OpenNight());
            Run(harbor, 20f);
            Assert.IsEmpty(heard, "gece limanda martı çalmaz");

            foreach (int tier in new[] { 2, 3 })
            {
                At(tier); heard.Clear(); clock = 0;
                var other = Harbor();
                Run(other, 25f);
                Assert.IsEmpty(heard, tier + ". mekânda liman ambiyansı çalmaz");
                Assert.AreEqual(0f, other.BedVolume, tier + ". mekânda deniz döngüsü susar");
                Assert.IsNull(other.GetComponent<AudioSource>(), tier + ". mekânda liman hoparlörü kurulmaz");
            }

            Game.Close(); heard.Clear(); clock = 0;
            Run(Harbor(), 10f);
            Assert.IsEmpty(heard, "eski modda (oyun yokken) liman ambiyansı çalmaz");
        }

        [Test] public void Harbor_sound_respects_mute_crowd_pause_and_quiet_night_move()
        {
            At(1);
            var harbor = Harbor();

            Sfx.Muted = true;
            Run(harbor, 10f);
            Assert.IsEmpty(heard, "sessizde liman susar");
            Sfx.Muted = false;

            Sfx.SetLevel(SoundPart.Crowd, 0f);
            Run(harbor, 10f);
            Assert.IsEmpty(heard, "Crowd 0'da liman susar");
            Sfx.SetLevel(SoundPart.Crowd, 1f);

            heard.Clear(); clock = 0;
            Run(harbor, 10f, paused: true);
            Assert.IsEmpty(heard, "duraklamada martı yok");

            heard.Clear(); clock = 0;
            MoveFeel.Step(NightMove.Quiet, false, 10f);
            float mood = MoveFeel.Sound(ClosingSound.Bar);
            Assert.Less(mood, 1f, "sessiz saatte sesler çekilir");
            Run(harbor, 25f);
            Assert.IsNotEmpty(heard, "sessiz saatte de liman duyulur");
            foreach (var c in heard) Assert.LessOrEqual(c.loud, HarborSound.GullMost * mood + .0001f, "sessiz saatte martı daha kısık");
        }
    }
}
