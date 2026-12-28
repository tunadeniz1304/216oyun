using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Casino.Tests
{
    /// Mekânın şarkıları (#846): klasörler, karışık sıra, kısılma, ayar ve izin listesi.
    public class HallMusicTests
    {
        int music;
        [SetUp] public void Up() => music = Settings.Part(SoundPart.Music);
        [TearDown] public void Down() => Settings.SetPart(SoundPart.Music, music);

        static string Dir => Path.Combine(Application.dataPath, "Resources", HallMusic.Root);

        [Test] public void Every_venue_has_its_own_folder()
        {
            var folders = VenueDefs.All.Select(v => HallMusic.FolderOf(v.tier)).ToList();
            CollectionAssert.AllItemsAreNotNull(folders);
            CollectionAssert.AllItemsAreUnique(folders);
            foreach (var f in folders) Assert.IsTrue(Directory.Exists(Path.Combine(Dir, f)), f);
        }

        [Test] public void No_folder_means_no_songs_and_no_error()
        {
            Assert.IsEmpty(HallMusic.Load(null));
            Assert.IsEmpty(HallMusic.Load("NoSuchVenue"));
            Assert.AreEqual(-1, new HallMusic.Deck(0, 1).Next());
        }

        [Test] public void All_songs_play_once_before_any_repeats([Values(2, 3, 7)] int count, [Values(1, 2, 3, 4)] int seed)
        {
            var deck = new HallMusic.Deck(count, seed);
            int before = -1;
            for (int round = 0; round < 20; round++)
            {
                var heard = new HashSet<int>();
                for (int i = 0; i < count; i++)
                {
                    int song = deck.Next();
                    Assert.AreNotEqual(before, song, "arka arkaya aynı şarkı");
                    Assert.IsTrue(heard.Add(song), "tur bitmeden yinelendi");
                    before = song;
                }
            }
        }

        [Test] public void A_single_song_plays_again()
        {
            var deck = new HallMusic.Deck(1, 1);
            Assert.AreEqual((0, 0), (deck.Next(), deck.Next()));
        }

        [Test] public void The_order_is_shuffled()
        {
            var orders = Enumerable.Range(0, 12).Select(seed => { var d = new HallMusic.Deck(5, seed); return string.Join(",", Enumerable.Range(0, 5).Select(_ => d.Next())); });
            Assert.Greater(orders.Distinct().Count(), 5);
        }

        [Test] public void Cards_and_raids_turn_it_down_and_the_dark_silences_it()
        {
            Assert.AreEqual(1, HallMusic.Share(false, false));
            Assert.That(HallMusic.Share(false, true), Is.InRange(.1f, .5f));
            Assert.AreEqual(0, HallMusic.Share(true, true));
        }

        /// Yakın çekim (#923): salon yumuşakça çekilir, susmaz; nefesle birlikte iki kez kısılmaz.
        [Test] public void The_close_up_and_the_breath_share_one_duck()
        {
            foreach (float held in new[] { 1, HallCheer.BreathHum, 1.2f }) Assert.AreEqual(held, HallHum.Duck(held, 0), "çekim yokken değişmez");
            float last = 1;
            for (float k = .05f; k <= 1; k += .05f) { float v = HallHum.Duck(1, k); Assert.Less(v, last); Assert.Less(last - v, .06f, "ses sıçramaz"); last = v; }
            Assert.AreEqual(HallHum.LookShare, HallHum.Duck(1, 1), 1e-4f); Assert.Greater(HallHum.LookShare, .1f, "tam sessizlik olmaz");
            Assert.AreEqual(HallHum.LookShare, HallHum.Duck(HallCheer.BreathHum, 1), 1e-4f, "iki kez kısılmaz");
            Assert.AreEqual(HallCheer.BreathHum, HallHum.Duck(HallCheer.BreathHum, .2f), 1e-4f);
            Assert.AreEqual(HallMusic.Share(false, true), HallHum.Duck(HallMusic.Share(false, true), .5f, HallMusic.LookShare), 1e-4f);
        }

        [Test] public void Dawn_turns_the_music_down_and_the_closing_ends_it()
        {
            Assert.AreEqual(1, HallMusic.NightShare(Phase.Night, 0, 1));
            Assert.That(HallMusic.NightShare(Phase.Night, 1, 1), Is.InRange(.3f, .7f));
            Assert.AreEqual(0, HallMusic.NightShare(Phase.Closing, 1, 0)); Assert.AreEqual(1, HallMusic.NightShare(Phase.Closing, 0, 1), "ilk mekânda şafak yok, müzik kapanışa kadar sürer");
            foreach (var p in new[] { Phase.Day, Phase.Map, Phase.Report }) Assert.AreEqual(1, HallMusic.NightShare(p, 1, 0), p.ToString());
        }

        [Test] public void Music_has_its_own_level()
        {
            CollectionAssert.Contains(Settings.Parts, SoundPart.Music);
            int crowd = Settings.Part(SoundPart.Crowd);
            Settings.SetPart(SoundPart.Music, 2);
            Settings.Load();
            Assert.AreEqual((2, crowd), (Settings.Part(SoundPart.Music), Settings.Part(SoundPart.Crowd)));
            Assert.AreEqual(.2f, Sfx.Level(SoundPart.Music), .001f);
        }

        [Test] public void Songs_are_not_taken_for_sound_effects()
        {
            var songs = Resources.LoadAll<AudioClip>(HallMusic.Root);
            CollectionAssert.IsEmpty(Sfx.Recorded().SelectMany(g => g).Intersect(songs));
            CollectionAssert.IsNotEmpty(Sfx.Recorded());
        }

        [Test] public void Every_song_has_its_source_and_licence_written()
        {
            var rows = File.ReadAllLines(Path.Combine(Dir, "KAYNAK.md")).Where(l => l.StartsWith("|")).Select(l => l.Split('|').Select(c => c.Trim()).ToArray()).ToList();
            foreach (var c in Resources.LoadAll<AudioClip>(HallMusic.Root))
                Assert.IsTrue(rows.Any(r => r.Length >= 6 && r[1] == c.name && r.Skip(2).Take(3).All(x => x != "")), c.name + ": KAYNAK.md içinde kaynağı ya da izni yok");
        }

        [Test] public void Songs_stream_from_the_disk()
        {
            foreach (var c in Resources.LoadAll<AudioClip>(HallMusic.Root)) Assert.AreEqual(AudioClipLoadType.Streaming, c.loadType, AssetDatabase.GetAssetPath(c));
        }
    }
}
