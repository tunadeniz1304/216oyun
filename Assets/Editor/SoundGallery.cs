using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Oyunu gerçekten açar ve hangi sesin ne zaman çaldığını dinler: eller, kapı, olaylar, uğultu. Isı ışığının resmini çeker.
    /// "Sesleri Dosyaya Yaz" bütün sesleri Builds/sounds içine wav olarak koyar: kulakla dinlemek için.
    public static class SoundGallery
    {
        [MenuItem("Casino/Ses Galerisi")]
        public static void Run() => PlayGallery.Run("SES", Walk);

        [MenuItem("Casino/Sesleri Dosyaya Yaz")]
        public static void Export()
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "sounds");
            Directory.CreateDirectory(dir);
            foreach (var (name, make) in SoundKit.All) Wav(Path.Combine(dir, name + ".wav"), make());
            foreach (var c in Sfx.Recorded().SelectMany(t => t)) // kaydı olan ses oyunda bunlardan biridir
            {
                var d = new float[c.samples];
                c.GetData(d, 0);
                Wav(Path.Combine(dir, c.name + ".wav"), d);
            }
            Wav(Path.Combine(dir, "hum_few.wav"), SoundKit.Hum(false));
            Wav(Path.Combine(dir, "hum_many.wav"), SoundKit.Hum(true));
            Debug.Log("Sesler: " + dir);
        }

        /// 16 bit, tek kanal.
        static void Wav(string file, float[] d)
        {
            using var w = new BinaryWriter(File.Create(file));
            void Tag(string s) => w.Write(System.Text.Encoding.ASCII.GetBytes(s));
            Tag("RIFF"); w.Write(36 + d.Length * 2); Tag("WAVEfmt "); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(Synth.Hz); w.Write(Synth.Hz * 2); w.Write((short)2); w.Write((short)16); Tag("data"); w.Write(d.Length * 2);
            foreach (var x in d) w.Write((short)(Mathf.Clamp(x, -1, 1) * 32767));
        }

        static Game G => Game.I;
        static World W => World.I;
        static Events Events => G.Find<Events>();
        static readonly Dictionary<string, int> heard = new();
        static void Hear(string sound) => heard[sound] = heard.GetValueOrDefault(sound) + 1;
        static string Counts => string.Join(", ", heard.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}"));

        static IEnumerator Walk()
        {
            var time = Stopwatch.StartNew();
            foreach (var (_, make) in SoundKit.All) make();
            Debug.Log($"SES bütün kısa sesler {time.ElapsedMilliseconds} ms");
            Export();
            foreach (var (name, _) in SoundKit.All) Check(Sfx.Knows(name), name + " yüklenmedi");
            heard.Clear();
            Sfx.Heard += Hear;
            bool muted = Sfx.Muted;

            // ---------- 1. mekân: kart, kapı, uğultu ----------
            GameRunner.I.StartNew();
            yield return 5;
            G.Core.seed = 7;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            KeepCard = true;
            Put("hilo", -.6f, .6f);
            G.Find<Staff>().Assign(G.Find<Staff>().All[0], W.data.items.First(i => i.type == "hilo").id);
            Clear();
            yield return 30;
            var hum = UnityEngine.Object.FindFirstObjectByType<HallHum>();
            Check(hum && hum.Loud == 0, "gündüz uğultu var");
            heard.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            while (G.Clock < 32 && G.Phase == Phase.Night) { Clear(); yield return 1; }
            Debug.Log($"SES arka oda, 32 saniye: {Counts}. Müşteri {Crowd.I.Count(Role.Guest)}, uğultu {hum.Loud:0.00}");
            Check(heard.ContainsKey(HallSounds.SoundOf("hilo")) && heard.ContainsKey("deal") && heard.ContainsKey("entry"), "kart ya da kapı sesi yok");
            Check(hum.Loud > .05f, "gece uğultu yok");
            Check(Volume(hum) > .01f, "uğultu çalmıyor");
            Sfx.Muted = true;
            yield return 3;
            Check(Volume(hum) == 0, "ses kapalıyken uğultu sürüyor");
            Sfx.Muted = muted;
            G.LightsOff = true;
            for (var e = Wait(1.2f); e.MoveNext();) yield return e.Current;
            Check(hum.Loud < .05f, $"ışıklar kapalıyken kalabalık susmadı: {hum.Loud:0.00}");
            G.LightsOff = false;

            // ---------- olaylar ----------
            foreach (var id in new[] { "1.2", "1.5", "4.3" })
            {
                heard.Clear();
                if (Events.Start(id) is not { } live) { Debug.Log($"SES {id} şimdi olamadı"); continue; }
                yield return 5;
                Check(heard.ContainsKey(EventSounds.Of(live.what)), $"{id} sessiz geldi: {Counts}");
                if (id == "1.2")
                {
                    for (var e = Wait(3); e.MoveNext();) yield return e.Current;
                    Check(heard["fight"] > 1, "süren kavga sustu");
                }
            }
            G.SkipNight();
            heard.Clear();
            for (var e = Wait(.8f); e.MoveNext();) yield return e.Current;
            G.NextDay();
            yield return 10;

            // ---------- kulüp: bütün oyunlar ----------
            Clear();
            var why = G.Find<Moving>().Jump(2);
            Check(why == null, "kulübe geçilemedi: " + why);
            yield return 3;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            ClubVenue.Furnish(G);
            G.Set(Stat.Reputation, 90, "Test");
            Clear();
            yield return 60;
            heard.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            float start = Time.unscaledTime;
            while (G.Clock < 40 && G.Phase == Phase.Night) { Clear(); yield return 1; }
            int all = heard.Where(x => SoundKit.All.Any(s => s.name == x.Key) && x.Key != "deal").Sum(x => x.Value); // eski jeton sesi ve dağıtılan kartların hışırtısı ayrı
            Debug.Log($"SES kulüp, 40 saniye: {Counts}. Müşteri {Crowd.I.Count(Role.Guest)}, uğultu {hum.Loud:0.00}, saniyede {all / (Time.unscaledTime - start):0.0} ses");
            foreach (var game in G.Find<NightShift>().Sim.Plan.tables.Where(t => t.hands > 0).Select(t => t.type).Distinct())
                Check(heard.ContainsKey(HallSounds.SoundOf(game)), game + " sessiz oynandı");
            Check(all / (Time.unscaledTime - start) < 6.5f, "kulüpte sesler üst üste biniyor");

            // ---------- ısı ışığı ----------
            foreach (int heat in new[] { 0, 60, 80, 100 })
            {
                G.Set(Stat.Heat, heat, "Test");
                Clear();
                for (var e = Wait(2.2f); e.MoveNext();) yield return e.Current;
                var light = Root.Q("heat-light");
                Check(light.resolvedStyle.display == DisplayStyle.Flex == heat >= HeatLight.From, $"ısı {heat}: ışık yanlış");
                Shot($"heat_{heat}");
                if (heat != 100) continue;
                for (var e = Wait(HeatLight.Turn(100) / 2); e.MoveNext();) yield return e.Current;
                Shot("heat_100_other");
                Size(1920, 1080);
                yield return 12;
                LangGallery.Look("ısı 100");
                Shot("heat_100_1080");
                Size(1280, 720);
                yield return 5;
            }
            G.SkipNight();
            if (Events.Card != null) Clear();
            Sfx.Heard -= Hear;
        }

        static float Volume(HallHum hum) => hum.GetComponents<AudioSource>().Sum(s => s.volume);
        static IEnumerator Wait(float seconds) { for (float t = Time.unscaledTime + seconds; Time.unscaledTime < t;) yield return 1; }

        static void Clear()
        {
            Events.Data.waiting.Clear();
            for (int i = 0; i < 10 && Events.Card is { } card; i++)
            {
                var open = card.result == null ? card.choices.Find(c => c.why == null) : null;
                if (open != null) Events.Pick(open.key);
                Events.Continue();
            }
        }

        static void Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.x, d.z) = (x, z);
            W.ClampToRoom(d);
            Check(W.CanPlace(d, out var why), $"{type}: {why}");
            W.Add(d);
        }
    }
}
