using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kodla üretilen sesler, hangi olayın hangi sesle geldiği ve kenar ışığı.
    public class SoundTests
    {
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static readonly Dictionary<string, float[]> made = new();
        static float[] Make(string name) => made.TryGetValue(name, out var d) ? d : made[name] = SoundKit.All.Single(s => s.name == name).make();

        [Test] public void Every_sound_is_short_clean_and_starts_at_once()
        {
            CollectionAssert.AllItemsAreUnique(SoundKit.All.Select(s => s.name));
            foreach (var (name, _) in SoundKit.All)
            {
                var d = Make(name);
                Assert.That(d.Length / (float)Synth.Hz, Is.InRange(.2f, 3), name);
                float peak = d.Max(Math.Abs), first = 0;
                Assert.That(peak, Is.InRange(.1f, .6f), name + " yüksekliği");
                Assert.IsFalse(d.Any(float.IsNaN), name);
                Assert.Less(Math.Abs(d[^1]), .02f, name + " sonunda tıklama");
                Assert.Less(Math.Abs(d.Average()), .02f, name + " ortası kaymış");
                while (first < d.Length && Math.Abs(d[(int)first]) < peak * .1f) first++;
                Assert.Less(first / Synth.Hz, .12f, name + " geç başlıyor");
            }
        }

        [Test] public void The_same_sound_comes_out_every_time()
        {
            foreach (var name in new[] { "dice", "fight", "queue" }) CollectionAssert.AreEqual(Make(name), SoundKit.All.Single(s => s.name == name).make(), name);
        }

        [Test] public void The_issue_list_is_complete()
        {
            // issue #342: kart, zar, çark, slot, jackpot, kavga, arıza, kapı, siren (Sfx.cs), kasa
            foreach (var name in new[] { "card", "dice", "wheel", "slot", "jackpot", "fight", "broken", "entry", "cash" }) Assert.IsNotNull(Make(name));
        }

        [Test] public void Every_game_has_a_sound()
        {
            foreach (var g in HouseEdge.Games) Assert.IsTrue(SoundKit.All.Any(s => s.name == HallSounds.SoundOf(g.key)), g.key);
        }

        // ---------- yeni oyun ve oda sesleri (#1173) ----------
        static readonly string[] NewGameSounds = { "tombala", "bingo", "coinpusher", "keno", "giantslot", "crapsdice", "sicbodice" };
        static readonly string[] NewRoomSounds = { "crate", "cloche", "cashcount", "curtain", "revolving" };

        [Test] public void New_game_and_room_sounds_exist_are_stable_and_belong_to_a_part()
        {
            var expected = new Dictionary<string, SoundPart>
            {
                ["tombala"] = SoundPart.Tables, ["bingo"] = SoundPart.Tables, ["coinpusher"] = SoundPart.Tables,
                ["keno"] = SoundPart.Tables, ["giantslot"] = SoundPart.Tables, ["crapsdice"] = SoundPart.Tables, ["sicbodice"] = SoundPart.Tables,
                ["crate"] = SoundPart.Warnings, ["cloche"] = SoundPart.Crowd, ["cashcount"] = SoundPart.Tables,
                ["curtain"] = SoundPart.Crowd, ["revolving"] = SoundPart.Crowd,
            };
            foreach (var pair in expected)
            {
                Assert.IsNotNull(Make(pair.Key), pair.Key + " SoundKit'te yok");
                Assert.AreNotEqual(SoundPart.Rest, Sfx.PartOf(pair.Key), pair.Key + " bir parçaya yazılmalı");
                Assert.AreEqual(pair.Value, Sfx.PartOf(pair.Key), pair.Key + " parçası");
                Assert.That(Make(pair.Key).Length / (float)Synth.Hz, Is.InRange(.2f, 3f), pair.Key + " süresi");
                CollectionAssert.AreEqual(Make(pair.Key), SoundKit.All.Single(s => s.name == pair.Key).make(), pair.Key + " her açılışta aynı");
            }
            CollectionAssert.AreEquivalent(expected.Keys.ToArray(), NewGameSounds.Concat(NewRoomSounds).ToArray(), "yeni ses listesi eksik");
        }

        [Test] public void New_game_signatures_all_sound_different()
        {
            // Yeni imzalar eski ortak seslerden ve birbirlerinden ayrı duyulmalı.
            foreach (var (name, old) in new[]
            {
                ("tombala", "clack"), ("bingo", "clack"), ("coinpusher", "coins"), ("keno", "peg"),
                ("giantslot", "slot"), ("crapsdice", "dice"), ("sicbodice", "rattle"),
                ("crate", "shutter"), ("cloche", "tray"), ("cashcount", "count"), ("curtain", "sweep"), ("revolving", "hinge"),
            })
                Assert.Greater(Difference(name, old), .5f, $"{name} eski {old} sesine çok benziyor");
            for (int i = 0; i < NewGameSounds.Length; i++)
                for (int j = i + 1; j < NewGameSounds.Length; j++)
                    Assert.Greater(Difference(NewGameSounds[i], NewGameSounds[j]), .5f, $"{NewGameSounds[i]} ve {NewGameSounds[j]} birbirine çok benziyor");
            float Difference(string a, string b) => Shape(Make(a)).Zip(Shape(Make(b)), (x, y) => Mathf.Abs(x - y)).Sum();
        }

        [Test] public void New_sounds_are_known_to_sfx()
        {
            var go = new GameObject("NewSoundSfx"); var oldMuted = Sfx.Muted;
            try
            {
                var sfx = go.AddComponent<Sfx>();
                typeof(Sfx).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(sfx, null);
                foreach (var name in NewGameSounds.Concat(NewRoomSounds)) Assert.IsTrue(Sfx.Knows(name), name + " Sfx içinde yok");
            }
            finally { Sfx.Muted = oldMuted; UnityEngine.Object.DestroyImmediate(go); }
        }

        // ---------- olaylar ----------
        static readonly string[] old = { "talk", "ring", "whistle", "siren", "bell", "door" }; // Sfx.cs içindekiler

        [Test] public void Every_event_has_a_known_sound()
        {
            var events = new Events();
            foreach (var t in EventTexts.All)
                if (events.Find(t.id) is { } e && EventSounds.Of(e) is { } sound)
                    Assert.IsTrue(old.Contains(sound) || SoundKit.All.Any(s => s.name == sound), $"{t.id}: {sound}");
        }

        [Test] public void Instant_events_can_be_told_apart_by_ear()
        {
            var events = new Events();
            var used = new Dictionary<string, string>();
            foreach (var t in EventTexts.All)
            {
                if (events.Find(t.id) is not InstantEvent e) continue;
                string sound = EventSounds.Of(e);
                Assert.AreNotEqual("talk", sound, t.id + " kendi sesiyle gelmeli (EventSounds)");
                Assert.IsFalse(used.ContainsKey(sound), $"{t.id} ile {used.GetValueOrDefault(sound)} aynı sesi çalıyor: {sound}");
                used[sound] = t.id;
            }
            Assert.Greater(used.Count, 8);
        }

        [Test] public void Calls_ring_and_the_raid_keeps_its_siren()
        {
            var events = new Events();
            Assert.AreEqual("ring", EventSounds.Of(events.Find("8.1")));
            Assert.IsNull(EventSounds.Of(events.Find("5.4")));
        }

        /// Kaba bir kulak: sesin ne kadarı pes, orta ve tiz, ne kadar uzun, ne kadar vurmalı, tonlu mu hışırtılı mı? Anlık olayların hiçbir ikisi hepsinde birden yakın olmasın.
        [Test] public void Instant_event_sounds_differ_in_shape()
        {
            var events = new Events();
            var shapes = EventTexts.All.Select(t => events.Find(t.id)).OfType<InstantEvent>().Select(e => EventSounds.Of(e)).ToDictionary(s => s, s => Shape(Make(s)));
            foreach (var a in shapes)
                foreach (var b in shapes)
                    if (string.CompareOrdinal(a.Key, b.Key) < 0)
                        Assert.Greater(a.Value.Zip(b.Value, (x, y) => Mathf.Abs(x - y)).Sum(), .5f, $"{a.Key} ve {b.Key} birbirine çok benziyor");
        }
        internal static float[] Shape(float[] d)
        {
            // iki basit süzgeç sesi 300 ve 2000 Hz'den böler
            float Keep(float hz) => 1 - Mathf.Exp(-2 * Mathf.PI * hz / Synth.Hz);
            float low = 0, mid = 0, l = 0, m = 0, h = 0;
            foreach (var x in d)
            {
                low += Keep(300) * (x - low);
                mid += Keep(2000) * (x - mid);
                l += low * low;
                m += (mid - low) * (mid - low);
                h += (x - mid) * (x - mid);
            }
            float all = l + m + h;
            // 20 ms'lik dilimlerin yüksekliği: ne kadar inip çıkıyor?
            var loud = Enumerable.Range(0, d.Length / 882).Select(k => { float e = 0; for (int i = 0; i < 882; i++) e += d[k * 882 + i] * d[k * 882 + i]; return Mathf.Sqrt(e / 882); }).ToArray();
            float mean = loud.Average(), spread = Mathf.Sqrt(loud.Average(x => (x - mean) * (x - mean)));
            // tonlu ses kendini tekrarlar: dilim, biraz kaymış hâline ne kadar benziyor? 0 hışırtı, 1 saf ton
            float tonal = 0, power = 0;
            for (int k = 0; k + 1 < loud.Length; k += 2)
            {
                float best = 0;
                for (int lag = 18; lag < 420; lag += 2)
                {
                    float ab = 0, aa = 1e-9f, bb = 1e-9f;
                    for (int i = 0; i < 882; i += 2) { float x = d[k * 882 + i], y = d[k * 882 + i + lag]; ab += x * y; aa += x * x; bb += y * y; }
                    best = Mathf.Max(best, ab / Mathf.Sqrt(aa * bb));
                }
                tonal += best * loud[k] * loud[k];
                power += loud[k] * loud[k];
            }
            return new[] { l / all, m / all, h / all, Mathf.Log(d.Length / (float)Synth.Hz, 2), spread / mean * 1.5f, tonal / power };
        }

        // ---------- uğultu ----------
        [Test] public void The_hum_grows_with_the_crowd()
        {
            Assert.AreEqual(0, HallHum.Of(0).loud);
            float before = 0;
            foreach (int n in new[] { 1, 5, 15, 30, 60 })
            {
                var (loud, _) = HallHum.Of(n);
                Assert.Greater(loud, before, n + " kişi");
                before = loud;
            }
            Assert.LessOrEqual(before, 1);
            Assert.AreEqual(0, HallHum.Of(3).dense);
            Assert.AreEqual(1, HallHum.Of(40).dense);
        }

        // ---------- şafak (#917) ----------
        static List<(string sound, float at)> Morning(float seconds, bool boat = false, Func<string, bool> free = null)
        {
            var heard = new List<(string, float)>(); float now = 0; var m = new MorningSounds();
            m.play = (sound, _) => { if (free?.Invoke(sound) == false) return false; heard.Add((sound, now)); return true; };
            for (; now <= seconds; now += .02f) m.Step(now / seconds, now, boat);
            return heard;
        }

        [Test] public void The_street_wakes_with_gulls_a_ferry_and_one_car()
        {
            var heard = Morning(Tuning.DawnSeconds);
            CollectionAssert.AreEqual(MorningSounds.Plan.Select(p => p.sound), heard.Select(h => h.sound));
            foreach (var name in new[] { "gull", "ferry", "firstcar" }) { CollectionAssert.Contains(heard.Select(h => h.sound), name); Assert.IsNotNull(Make(name)); Assert.AreEqual(SoundPart.Crowd, Sfx.PartOf(name)); }
            foreach (var p in MorningSounds.Plan) Assert.LessOrEqual(p.loud, .35f, "sabah kısık gelir");
        }

        [Test] public void Morning_sounds_never_pile_up_even_at_three_times_the_speed()
        {
            var heard = Morning(Tuning.DawnSeconds / 3);
            Assert.GreaterOrEqual(heard.Count, 3);
            for (int i = 1; i < heard.Count; i++) Assert.GreaterOrEqual(heard[i].at - heard[i - 1].at, MorningSounds.Breath - .03f);
        }

        [Test] public void No_dawn_means_no_morning_and_no_car_on_the_river()
        {
            var m = new MorningSounds(); m.play = (s, _) => { Assert.Fail(s); return true; };
            for (float t = 0; t < 30; t += .1f) m.Step(0, t, false);
            CollectionAssert.DoesNotContain(Morning(Tuning.DawnSeconds, true).Select(h => h.sound), "firstcar");
        }

        [Test] public void The_hum_loops_without_a_click()
        {
            foreach (bool crowd in new[] { false, true })
            {
                var d = SoundKit.Hum(crowd);
                Assert.AreEqual(SoundKit.HumSeconds, d.Length / (float)Synth.Hz, .01f);
                float jump = 0;
                for (int i = 1; i < d.Length; i++) jump = Math.Max(jump, Math.Abs(d[i] - d[i - 1]));
                Assert.LessOrEqual(Math.Abs(d[0] - d[^1]), jump, "dikiş duyuluyor");
                // kalabalık hiç susmaz: her saniyede ses var
                if (crowd) for (int s = 0; s < SoundKit.HumSeconds; s++) Assert.Greater(d.Skip(s * Synth.Hz).Take(Synth.Hz).Max(Math.Abs), .15f, s + ". saniye");
            }
        }

        // ---------- kenar ışığı ----------
        [Test] public void The_light_starts_at_sixty_and_grows()
        {
            Assert.AreEqual(0, HeatLight.Strength(0));
            Assert.AreEqual(0, HeatLight.Strength(59.9f));
            Assert.Greater(HeatLight.Strength(60), .3f);
            Assert.Greater(HeatLight.Strength(80), HeatLight.Strength(60));
            Assert.AreEqual(1, HeatLight.Strength(100), .001f);
        }

        [Test] public void The_light_never_flashes_fast()
        {
            for (float heat = 60; heat <= 100; heat += 5) Assert.GreaterOrEqual(HeatLight.Turn(heat), 1, "saniyede birden sık yanıp sönmesin");
        }
    }
}
