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
    /// Dans edenin ayağı ve DJ'in plağı kısık ve seyrek duyulur, ritim olmaz; kımıldayan yoksa ses de yoktur (#649).
    public class DanceSoundTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; Game g; ClubNight club; Broken broken;
        PeopleSounds people;
        readonly List<(string sound, float at, Vector3 from)> heard = new();
        float now;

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
            club = new ClubNight(); broken = new Broken();
            g = Game.Open(new Shop(), new Staff(), new ItemShop(), club, broken);
            g.NewGame();
            g.MoveIn(VenueDefs.Of(2).Make(), 0);
            world.Apply(g.Venue.hall, false);
            Random.InitState(1);
            now = 100;
            heard.Clear();
            people = new PeopleSounds { near = _ => 1, speaker = (s, at, _, _) => { heard.Add((s, now, at)); return true; } };
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        // ---------- yardımcılar ----------
        Agent Dancer(float x, int first = 0, Func<bool> on = null)
        {
            var a = new GameObject("Guest").AddComponent<Agent>();
            a.transform.SetParent(crowd.transform);
            a.Init(Role.Guest, new Vector2(x, 0), true);
            a.transform.position = new Vector3(x, 0, 0);
            crowd.all.Add(a);
            DanceMove.Of(a.body, on ?? (() => true), first);
            return a;
        }
        PlacedItem Booth()
        {
            var d = Catalog.Get("dj").NewData();
            (d.x, d.z) = (0, 5.4f);
            world.ClampToRoom(d);
            return world.Add(d);
        }
        /// seconds gerçek saniye; speed oyunun hız düğmesi, 0 duraklatma.
        void Run(float seconds, float speed = 1)
        {
            for (float t = 0; t < seconds; t += .05f)
            {
                now += .05f;
                club.Tick(.05f * speed);
                foreach (var a in crowd.all) a.GetComponent<DanceMove>().Step(.05f * speed);
                foreach (var p in world.items.Values) if (p.GetComponentInChildren<DanceMove>() is { } dj && dj) dj.Step(.05f * speed);
                people.Step(g, now);
            }
        }
        int Count(string sound) => heard.Count(h => h.sound == sound);
        float[] Gaps(string sound) { var at = heard.Where(h => h.sound == sound).Select(h => h.at).ToArray(); return at.Skip(1).Zip(at, (b, a) => b - a).ToArray(); }

        // ---------- dansçılar ----------
        [Test] public void Dancing_feet_are_heard_now_and_then_at_any_speed([Values(1, 2, 3)] int speed)
        {
            for (int i = 0; i < 5; i++) Dancer(i * .8f, i * 37);
            Run(120, speed);
            Assert.That(Count("step"), Is.InRange(18, 40), "iki dakikada");
            var gaps = Gaps("step");
            Assert.GreaterOrEqual(gaps.Min(), 2.95f);
            Assert.Greater(gaps.Max() - gaps.Min(), 1.5f, "aralar eşit değil, ritim çıkmaz");
            Assert.AreEqual(heard.Count, Count("step"), "başka ses yok");
        }

        [Test] public void The_nearest_dancer_is_the_one_heard()
        {
            people.near = at => Mathf.Clamp01(1 - at.magnitude / 10);
            bool on = true;
            Dancer(5, 3); Dancer(1, 8, () => on); Dancer(-3, 5);
            Run(40);
            Assert.Greater(Count("step"), 4);
            Assert.IsTrue(heard.All(h => Mathf.Approximately(h.from.x, 1)), "hep en yakındaki");
            on = false;
            Run(1);
            heard.Clear();
            Run(40);
            Assert.Greater(Count("step"), 4);
            Assert.IsTrue(heard.All(h => Mathf.Approximately(h.from.x, -3)), "o bırakınca sıradaki yakın");
        }

        [Test] public void Nobody_dancing_is_silent()
        {
            var a = Dancer(0, 0, () => false);
            Run(20);
            Assert.IsEmpty(heard, "dans etmeyen müşteri");
            crowd.all.Remove(a);
            Object.DestroyImmediate(a.gameObject);
            Run(20);
            Assert.IsEmpty(heard, "boş pist");
        }

        // ---------- DJ ----------
        [Test] public void The_DJ_is_heard_only_while_his_hand_moves_the_record([Values(1, 2, 3)] int speed)
        {
            var booth = Booth();
            Run(20);
            Assert.IsEmpty(heard, "gündüz DJ yok");

            club.NightStart();
            Run(120, speed);
            Assert.That(Count("vinyl"), Is.InRange(8, 20), "iki dakikada");
            var gaps = Gaps("vinyl");
            Assert.GreaterOrEqual(gaps.Min(), PeopleSounds.Gap("vinyl") - .05f);
            Assert.Greater(gaps.Max() - gaps.Min(), 1, "aralar eşit değil");
            Assert.AreEqual(heard.Count, Count("vinyl"));
            Assert.Less((heard[0].from - booth.transform.position).magnitude, 1.5f, "kabinden gelir");

            broken.type = "dj";
            Run(1);
            heard.Clear();
            Run(20);
            Assert.IsEmpty(heard, "bozuk kabinde DJ yok");
            broken.type = null;
            club.NightEnd(null);
            Run(20);
            Assert.IsEmpty(heard, "gece bitti");
        }

        [Test] public void The_record_sounds_only_when_the_right_arm_is_moving()
        {
            Booth();
            club.NightStart();
            Run(2);
            var arm = world.items.Values.First().GetComponentInChildren<PersonBody>().transform.Find("Rig/Hips/Torso/ShR");
            heard.Clear();
            for (int i = 0; i < 2400; i++)
            {
                var was = arm.localRotation; int n = heard.Count;
                Run(.05f);
                if (heard.Count > n) Assert.Greater(Quaternion.Angle(was, arm.localRotation), .2f, "kol dururken ses geldi");
            }
            Assert.Greater(heard.Count, 5);
        }

        // ---------- ikisi birden ----------
        [Test] public void Frozen_time_and_far_cameras_are_silent()
        {
            Booth();
            club.NightStart();
            for (int i = 0; i < 5; i++) Dancer(i * .8f, i * 37);
            Run(20);
            Assert.Greater(Count("step"), 2); Assert.Greater(Count("vinyl"), 0);
            Run(.05f, 0);
            heard.Clear();
            Run(30, 0);
            Assert.IsEmpty(heard, "zaman duruyor");
            people.near = _ => 0;
            Run(30);
            Assert.IsEmpty(heard, "kamera uzakta");
        }

        [Test] public void The_club_floor_leaves_a_breath_between_sounds()
        {
            Booth();
            club.NightStart();
            for (int i = 0; i < 5; i++) Dancer(i * .8f, i * 37);
            Run(120, 3);
            for (int i = 1; i < heard.Count; i++) Assert.GreaterOrEqual(heard[i].at - heard[i - 1].at, PeopleSounds.Breath - .01f);
            Assert.LessOrEqual(heard.Count, 60, "üç kat hızda da iki dakikada en çok 60");
        }

        // ---------- sesin kendisi ----------
        [Test] public void The_new_sounds_are_short_quiet_and_clean()
        {
            float[] Make(string name) => SoundKit.All.Single(s => s.name == name).make();
            float Rms(float[] d) => Mathf.Sqrt(d.Average(x => x * x));
            string Say(string n) { var d = Make(n); return $"{n}: {d.Length / (float)Synth.Hz:0.00} sn, tepe {d.Max(Mathf.Abs):0.000}, rms {Rms(d):0.0000}, ilk {d[0]:0.0000}, son {d[^1]:0.0000}"; }
            foreach (var n in new[] { "step", "vinyl", "sit", "stand", "sweep", "count", "tray", "tap" }) Debug.Log("DANS SESİ " + Say(n));
            float sit = Rms(Make("sit"));
            foreach (var n in new[] { "step", "vinyl" })
            {
                var d = Make(n);
                Assert.IsFalse(d.Any(x => float.IsNaN(x) || float.IsInfinity(x)), n);
                Assert.LessOrEqual(d.Length / (float)Synth.Hz, .4f, n + " tek kısa hareket");
                Assert.LessOrEqual(d.Max(Mathf.Abs), .14f, n);
                Assert.Less(Rms(d), sit, n + " oturmadan kısık");
                Assert.Less(Mathf.Abs(d[0]), .002f, n + " başında tıklama");
                Assert.Less(d.Skip(d.Length - 44).Max(Mathf.Abs), .002f, n + " sonunda tıklama");
            }
        }
    }
}
