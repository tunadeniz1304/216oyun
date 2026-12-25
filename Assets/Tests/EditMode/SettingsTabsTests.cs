using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Casino.Tests
{
    /// Üç sekmeli Ayarlar (#670): ses bölümleri, arka planda susma, kare sınırı, az yanıp sönme, sahnelerin akışı, F1 ve simge.
    public class SettingsTabsTests
    {
        (int sound, bool muted, bool away, bool calm, bool hand, int frames) old;
        int[] parts;

        [SetUp] public void Up()
        {
            old = (Settings.Volume, Settings.Muted, Settings.MuteInBackground, Settings.FewerFlashes, Settings.ScenesByHand, Settings.Frames);
            parts = Settings.Parts.Select(Settings.Part).ToArray();
        }
        [TearDown] public void Down()
        {
            Settings.Focus(true);
            Settings.Sound = old.sound;
            Settings.Muted = old.muted;
            (Settings.MuteInBackground, Settings.FewerFlashes, Settings.ScenesByHand, Settings.Frames) = (old.away, old.calm, old.hand, old.frames);
            for (int i = 0; i < parts.Length; i++) Settings.SetPart(Settings.Parts[i], parts[i]);
        }

        [Test] public void Each_part_of_the_sound_has_its_own_level()
        {
            foreach (var p in Settings.Parts) Settings.SetPart(p, 10);
            Settings.SetPart(SoundPart.Warnings, 3);
            Assert.AreEqual(.3f, Sfx.Level(Sfx.PartOf("siren")), .001f);
            Assert.AreEqual(1, Sfx.Level(Sfx.PartOf("chip")));
            Assert.AreEqual(1, Sfx.Level(Sfx.PartOf("click")), "düğme sesi yalnız genel sese bağlı");
            Settings.SetPart(SoundPart.Warnings, -4);
            Assert.AreEqual(0, Settings.Part(SoundPart.Warnings));
            Settings.SetPart(SoundPart.Warnings, 14);
            Assert.AreEqual(10, Settings.Part(SoundPart.Warnings));
        }

        [Test] public void Every_made_sound_belongs_to_a_part()
        {
            var loose = SoundKit.All.Select(s => s.name).Where(n => Sfx.PartOf(n) == SoundPart.Rest);
            CollectionAssert.IsEmpty(loose, "Sfx.cs içindeki ses bölümlerine yazılmamış");
        }

        [Test] public void The_game_is_silent_in_the_background_only_if_asked()
        {
            Settings.Sound = 8;
            Settings.MuteInBackground = false;
            Settings.Focus(false);
            Assert.AreEqual(.8f, AudioListener.volume, .001f);
            Settings.MuteInBackground = true;
            Assert.AreEqual(0, AudioListener.volume);
            Settings.Focus(true);
            Assert.AreEqual(.8f, AudioListener.volume, .001f);
        }

        [Test] public void The_new_settings_are_remembered()
        {
            Settings.SetPart(SoundPart.Tables, 4);
            (Settings.MuteInBackground, Settings.FewerFlashes, Settings.ScenesByHand, Settings.Frames) = (true, true, true, 120);
            Settings.Load();
            Assert.AreEqual((4, true, true, true, 120), (Settings.Part(SoundPart.Tables), Settings.MuteInBackground, Settings.FewerFlashes, Settings.ScenesByHand, Settings.Frames));
        }

        [Test] public void An_unknown_frame_limit_becomes_60()
        {
            Settings.Frames = 0;
            Assert.AreEqual(60, Settings.Frames);
        }

        [Test] public void One_key_does_not_open_the_dev_menu_in_the_delivered_game()
        {
            Assert.IsFalse(DevMenu.Opens(false, false));
            Assert.IsTrue(DevMenu.Opens(true, false), "Ctrl+Shift+F1 her derlemede açar");
            Assert.IsTrue(DevMenu.Opens(false, true));
        }

        [Test] public void The_game_has_its_own_icon() =>
            Assert.IsNotNull(PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any).FirstOrDefault(), "Casino > Kurulumu Yenile simgeyi yazar");
    }
}
