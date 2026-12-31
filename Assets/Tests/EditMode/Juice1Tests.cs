using System;
using System.Collections.Generic;
using System.Reflection;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// #1280 JUICE-1: kapanış fade-out, soygun önleme, balina zafer senkronu, olay kartı sonucu, rapor count-up, açılış sesleri, inşa undo/redo.
    public class Juice1Tests
    {
        GameObject sfxGo;
        readonly List<string> heard = new();

        void ListenSfx()
        {
            heard.Clear();
            sfxGo = new GameObject("SfxTest");
            var sfx = sfxGo.AddComponent<Sfx>();
            typeof(Sfx).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(sfx, null);
            Sfx.Muted = true;
            Sfx.Heard += OnHeard;
        }

        void OnHeard(string name) => heard.Add(name);

        [TearDown]
        public void Down()
        {
            Sfx.Heard -= OnHeard;
            Sfx.Muted = false;
            if (sfxGo) Object.DestroyImmediate(sfxGo);
            Game.Close();
        }

        [Test]
        public void Closing_skip_fades_hum_and_music_gradually()
        {
            float hum = 1f, music = 1f;
            hum = HallHum.StepClosingFade(hum, 0f, .05f);
            music = HallMusic.StepNightShare(music, 0f, .05f);
            Assert.That(hum, Is.InRange(.05f, .95f), "skip anında salon uğultusu tek karede sıfıra düşmemeli");
            Assert.That(music, Is.InRange(.05f, .95f), "skip anında müzik tek karede sıfıra düşmemeli");

            for (int i = 0; i < 20; i++)
            {
                hum = HallHum.StepClosingFade(hum, 0f, .05f);
                music = HallMusic.StepNightShare(music, 0f, .05f);
            }
            Assert.AreEqual(0f, hum, .001f);
            Assert.AreEqual(0f, music, .001f);
        }

        [Test]
        public void Event_card_result_distinguishes_success_and_failure()
        {
            Assert.AreEqual("win", EventSounds.ResultSound(Outcome.Done));
            Assert.AreEqual("win", EventSounds.ResultSound(Outcome.Later));
            Assert.AreEqual("no", EventSounds.ResultSound(Outcome.Failed));
            Assert.AreEqual("no", EventSounds.ResultSound(Outcome.Again));
        }

        [Test]
        public void Repelled_robbery_plays_positive_sound()
        {
            ListenSfx();
            for (int seed = 0; seed < 50; seed++)
            {
                heard.Clear();
                var robbery = new RobberyEvent();
                var events = new Events(robbery);
                var police = new Police { TestVault = true };
                var staff = new Staff();
                var g = Make.Day(events, police, staff, new SecurityNotes());
                g.Core.seed = seed;
                g.Core.night = 4;
                g.Set(Stat.Cash, 2000, "test");
                g.OpenNight();
                staff.ForceHire(Role.Guard);
                Assert.IsNull(events.Try("4.3"));
                int before = g.Cash;
                robbery.Solved(events.Lives[0]);
                bool repelled = g.Cash == before;
                Game.Close();
                if (repelled)
                {
                    CollectionAssert.Contains(heard, "win");
                    return;
                }
            }
            Assert.Fail("soygun hiç önlenemedi");
        }

        [Test]
        public void Whale_closeup_light_delay_matches_synced_constant()
        {
            Assert.AreEqual(TableLook.Down * .85f, TableLook.LightDelay, .0001f);
        }

        [Test]
        public void Report_count_up_eases_from_zero_to_target()
        {
            Assert.AreEqual(0, ReportScreen.CountUpValue(1200, 0f));
            Assert.AreEqual(1200, ReportScreen.CountUpValue(1200, 1f));
            Assert.AreEqual(-850, ReportScreen.CountUpValue(-850, 1f));
            int mid = ReportScreen.CountUpValue(1000, .5f);
            Assert.That(mid, Is.InRange(800, 950));
        }

        [Test]
        public void Venue_intro_uses_separate_sounds_for_repair_and_cleaning()
        {
            Assert.AreEqual("wrench", IntroStage.FixSound(0));
            Assert.AreEqual("place", IntroStage.FixSound(1));
            Assert.AreEqual("sweep", IntroStage.SweepSound);
            Assert.AreNotEqual(IntroStage.FixSound(0), IntroStage.SweepSound);
        }

        [Test]
        public void World_undo_and_redo_return_whether_state_changed()
        {
            var oldWorld = World.I;
            var go = new GameObject("WorldTest");
            var w = World.I = go.AddComponent<World>();
            w.room = new GameObject("RoomTest").AddComponent<RoomView>();
            w.room.transform.SetParent(w.transform);
            try
            {
                var g = Make.Day();
                w.Apply(g.Venue.hall, false);
                w.ClearUndo();
                Assert.IsFalse(w.Undo());
                Assert.IsFalse(w.Redo());

                w.Remember();
                Assert.IsTrue(w.Undo());
                Assert.IsFalse(w.Undo());
                Assert.IsTrue(w.Redo());
                Assert.IsFalse(w.Redo());
            }
            finally
            {
                World.I = oldWorld;
                Object.DestroyImmediate(go);
            }
        }
    }
}
