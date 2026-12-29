using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Boş salonun oda tonu, kalabalık geçişi, ısıya bağlı uğultu kalınlaşması ve saat tıkırtısı (#898).
    public class RoomToneTests
    {
        readonly List<Object> made = new();

        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            foreach (var o in made) if (o) Object.DestroyImmediate(o);
            made.Clear();
        }

        // ---------- misafir sayısı ve oda tonu / uğultu dengesi ----------
        [Test] public void Room_tone_leads_at_two_guests_and_hum_leads_at_thirty()
        {
            var quiet = HallHum.Mix(2, 20, 50);
            var packed = HallHum.Mix(30, 20, 50);

            Assert.Greater(quiet.room, quiet.hum, "2 misafirde oda tonu uğultudan yüksek olmalı");
            Assert.Greater(quiet.room * HallHum.RoomMost, quiet.hum * HallHum.Most, "2 misafirde gerçek oda tonu sesi uğultudan yüksek olmalı");
            Assert.Less(quiet.hum, .05f, "10'dan az misafirde uğultu neredeyse susmalı");

            Assert.Greater(packed.hum, packed.room, "30 misafirde uğultu oda tonundan yüksek olmalı");
            Assert.Greater(packed.hum * HallHum.Most, packed.room * HallHum.RoomMost, "30 misafirde gerçek uğultu oda tonundan yüksek olmalı");
            Assert.Less(HallHum.RoomMost, HallHum.Most * .5f, "oda tonu en yüksek hâlinde kalabalık uğultusunun yarısından az olmalı");
        }

        [Test] public void Crowd_transition_is_smooth_between_ten_and_twenty_guests()
        {
            Assert.AreEqual(0f, HallHum.Mix(0, 20, 50).hum);
            Assert.Greater(HallHum.Mix(0, 20, 50).room, .9f, "boş salonda oda tonu duyulmalı");

            float prevHum = 0f, prevRoom = 2f;
            for (int n = 1; n <= 30; n++)
            {
                var t = HallHum.Mix(n, 20, 50);
                Assert.GreaterOrEqual(t.hum, prevHum, $"{n} misafirde uğultu düşmemeli");
                Assert.LessOrEqual(t.room, prevRoom, $"{n} misafirde oda tonu yükselmemeli");
                if (n < HallHum.QuietGuests) Assert.Less(t.hum, .05f, $"{n} misafirde uğultu neredeyse suskun");
                prevHum = t.hum;
                prevRoom = t.room;
            }
            Assert.Greater(HallHum.Mix(15, 20, 50).hum, HallHum.Mix(10, 20, 50).hum);
            Assert.Greater(HallHum.Mix(20, 20, 50).hum, HallHum.Mix(15, 20, 50).hum);
        }

        // ---------- ısı ve keyif ----------
        [Test] public void Pitch_drops_at_hot_threshold_not_at_fifty_nine_and_recovers_when_heat_falls()
        {
            var below = HallHum.Mix(30, PoliceNumbers.RaidHot - 1f, 50);
            var atHot = HallHum.Mix(30, PoliceNumbers.RaidHot, 50);
            var maxHot = HallHum.Mix(30, 100f, 50);
            var cooled = HallHum.Mix(30, 20f, 50);
            var joyful = HallHum.Mix(30, 20f, 95f);

            Assert.GreaterOrEqual(below.pitch, 1f, "59 ısıda perde düşmemeli");
            Assert.AreEqual(0f, below.hush, "59 ısıda duraksama olmamalı");

            Assert.Less(atHot.pitch, 1f, "60 (Hot) ısıda perde düşmeli");
            Assert.Greater(atHot.hush, 0f, "60 ısıda duraksama başlamalı");

            Assert.Less(maxHot.pitch, atHot.pitch, "ısı arttıkça perde biraz daha kalınlaşmalı");
            Assert.GreaterOrEqual(maxHot.pitch, .90f, "perde en çok %10 düşmeli");
            Assert.Greater(maxHot.hush, atHot.hush, "ısı arttıkça duraksama sıklaşmalı");

            Assert.AreEqual(1f, cooled.pitch, .001f, "ısı düşünce normal perdeye dönmeli");
            Assert.AreEqual(0f, cooled.hush);

            Assert.Greater(joyful.pitch, 1f, "ısı düşük ve keyif yüksekken perde hafifçe yükselip canlanmalı");
            Assert.LessOrEqual(joyful.pitch, 1.04f, "perde en çok %4 yükselmeli");
        }

        // ---------- sessizlik ve kısılma kuralları ----------
        [Test] public void Gate_silences_outside_night_when_lights_off_skipping_muted_or_crowd_zero()
        {
            Assert.AreEqual(1f, HallHum.Gate(Phase.Night, false, false, false, false, false, 1f));
            Assert.AreEqual(1f, HallHum.Gate(Phase.Closing, false, false, false, false, false, .5f));
            Assert.AreEqual(.45f, HallHum.Gate(Phase.Night, false, false, false, true, false, 1f), .001f, "kart/duraklatmada kısılır");

            Assert.AreEqual(0f, HallHum.Gate(Phase.Day, false, false, false, false, false, 1f), "gündüz susar");
            Assert.AreEqual(0f, HallHum.Gate(Phase.Map, false, false, false, false, false, 1f), "haritada susar");
            Assert.AreEqual(0f, HallHum.Gate(Phase.Report, false, false, false, false, false, 1f), "raporda susar");
            Assert.AreEqual(0f, HallHum.Gate(Phase.Over, false, false, false, false, false, 1f), "oyun sonunda susar");
            Assert.AreEqual(0f, HallHum.Gate(Phase.Night, true, false, false, false, false, 1f), "gece atlarken susar");
            Assert.AreEqual(0f, HallHum.Gate(Phase.Night, false, true, false, false, false, 1f), "ışıklar kapalıyken susar");
            Assert.AreEqual(0f, HallHum.Gate(Phase.Night, false, false, true, false, false, 1f), "duraklat menüsünde susar");
            Assert.AreEqual(0f, HallHum.Gate(Phase.Night, false, false, false, false, true, 1f), "sessize alınınca susar");
            Assert.AreEqual(0f, HallHum.Gate(Phase.Night, false, false, false, false, false, 0f), "Crowd 0'da susar");
        }

        // ---------- dikişsiz döngüler ve saat tıkı ----------
        [Test] public void Loops_are_seamless_bounded_and_deterministic()
        {
            foreach (var (name, make, seconds) in new (string, Func<float[]>, float)[]
            {
                ("room", SoundKit.RoomTone, SoundKit.RoomSeconds),
                ("street", SoundKit.StreetBed, SoundKit.StreetSeconds),
                ("harbor", SoundKit.HarborBed, SoundKit.HarborSeconds),
            })
            {
                var d = make();
                Assert.AreEqual(seconds, d.Length / (float)Synth.Hz, .01f, name);
                Assert.IsFalse(d.Any(float.IsNaN), name);
                float peak = d.Max(Math.Abs);
                Assert.That(peak, Is.InRange(.1f, 1f), name + " tepe değeri 1'i aşmamalı");
                Assert.Less(Math.Abs(d.Average()), .02f, name + " DC kayması");

                float maxJump = 0;
                for (int i = 1; i < d.Length; i++) maxJump = Math.Max(maxJump, Math.Abs(d[i] - d[i - 1]));
                Assert.LessOrEqual(Math.Abs(d[0] - d[^1]), maxJump, name + " başı-sonu dikişsiz olmalı");

                for (int s = 0; s < (int)seconds; s++)
                    Assert.Greater(d.Skip(s * Synth.Hz).Take(Synth.Hz).Max(Math.Abs), .02f, $"{name} {s}. saniye sessiz");

                CollectionAssert.AreEqual(d, make(), name + " kararlı olmalı");
            }

            var tick = SoundKit.ClockTick();
            Assert.IsFalse(tick.Any(float.IsNaN));
            Assert.That(tick.Max(Math.Abs), Is.InRange(.1f, 1f));
            Assert.Less(Math.Abs(tick[0]), .01f);
            Assert.Less(Math.Abs(tick[^1]), .01f);
            CollectionAssert.AreEqual(tick, SoundKit.ClockTick());
        }

        // ---------- saat tıkırtısı yalnız salonda Saat varsa ----------
        [Test] public void Clock_ticks_only_when_a_clock_item_exists_in_the_hall()
        {
            Assert.IsNotNull(Catalog.Get(HallHum.ClockKey), "katalogda saat anahtarı olmalı");
            Assert.AreEqual(0f, HallHum.ClockVolume(false, 1f, 1f, 1f, false), "saat yoksa tıkırtı yok");
            Assert.AreEqual(0f, HallHum.ClockVolume(true, 1f, 1f, 0f, false), "Crowd 0'da tıkırtı yok");
            Assert.AreEqual(0f, HallHum.ClockVolume(true, 1f, 1f, 1f, true), "Muted iken tıkırtı yok");
            Assert.AreEqual(0f, HallHum.ClockVolume(true, 0f, 1f, 1f, false), "oda tonu kapalıyken tıkırtı yok");
            Assert.Greater(HallHum.ClockVolume(true, 1f, 1f, 1f, false), 0f, "saat varken tıkırtı duyulur");

            var lamp = MakeItem("lamp", Vector3.zero);
            Assert.IsNull(HallHum.FindNearestClock(new[] { lamp }, _ => 1f), "saat eşyası yoksa null");

            var farClock = MakeItem(HallHum.ClockKey, new Vector3(10, 2, 0));
            var nearClock = MakeItem(HallHum.ClockKey, new Vector3(1, 2, 0));
            var picked = HallHum.FindNearestClock(new[] { lamp, farClock, nearClock }, p => 1f / (1f + p.magnitude));
            Assert.AreSame(nearClock, picked, "en yakın saat seçilmeli");
        }

        PlacedItem MakeItem(string type, Vector3 pos)
        {
            var go = new GameObject(type);
            made.Add(go);
            go.transform.position = pos;
            var p = go.AddComponent<PlacedItem>();
            p.data = Catalog.Get(type).NewData();
            return p;
        }

        // ---------- aynı tohumla geceler aynı kalır ----------
        [Test] public void Same_seed_produces_identical_nights_and_audio_never_touches_unity_random()
        {
            UnityEngine.Random.InitState(77);
            var before = UnityEngine.Random.state;
            _ = SoundKit.RoomTone();
            _ = SoundKit.StreetBed();
            _ = SoundKit.HarborBed();
            _ = SoundKit.ClockTick();
            _ = HallHum.Mix(2, 65, 80);
            Assert.AreEqual(before, UnityEngine.Random.state, "ses üretimi UnityEngine.Random durumunu değiştirmemeli");

            (int cash, float rep, float heat, float joy, float trust, int profit) RunOnce()
            {
                var g = Game.Open(new NightShift(), new Heat(), new HallSounds());
                g.NewGame(898);
                Assert.IsTrue(g.MoveIn(Make.Room(), 1500));
                var slot = Catalog.Get("slot").NewData();
                slot.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(slot);
                Make.PlayNight(g);
                var result = (g.Cash, g.Get(Stat.Reputation), g.Get(Stat.Heat), g.Get(Stat.Satisfaction), g.Get(Stat.Trust), g.Report.Profit);
                Game.Close();
                return result;
            }

            Assert.AreEqual(RunOnce(), RunOnce(), "aynı tohumla geceler birebir aynı kalmalı");
        }
    }
}
