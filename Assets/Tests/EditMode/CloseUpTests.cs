using System.Collections.Generic;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Balina büyük kazanınca masaya inen kamera (#832): yumuşak iniş ve çıkış, geçince sıçramama, önü açık açı, ayar. Gerçek gecedeki hâli CloseUpGallery'de.
    public class CloseUpTests
    {
        const float Dt = 1 / 60f;
        static float Going(float t) => TableLook.Near(t, -1, 0, 1);

        [Test] public void It_comes_down_and_goes_back_softly()
        {
            Assert.AreEqual(0, Going(0)); Assert.AreEqual(1, Going(TableLook.Down)); Assert.AreEqual(1, Going(TableLook.Down + TableLook.Stay));
            Assert.AreEqual(1.5f, TableLook.Down); Assert.AreEqual(1.5f, TableLook.Up);
            for (float t = 0; t < TableLook.Down; t += Dt) Assert.That(Going(t + Dt) - Going(t), Is.InRange(0, .02f), $"iniş {t:0.00}");
            for (float t = 0; t < TableLook.Up; t += Dt) Assert.That(TableLook.Near(9, t, 1, TableLook.Up) - TableLook.Near(9, t + Dt, 1, TableLook.Up), Is.InRange(0, .02f), $"çıkış {t:0.00}");
            Assert.AreEqual(0, TableLook.Near(9, TableLook.Up, 1, TableLook.Up));
        }

        [Test] public void Skipping_starts_from_where_the_camera_is([Values(.2f, .75f, 1.4f, 2.5f)] float when)
        {
            float from = Going(when); Assert.AreEqual(from, TableLook.Near(when, 0, from, TableLook.Fast), .0001f);
            for (float t = 0; t < TableLook.Fast; t += Dt) Assert.That(TableLook.Near(when, t, from, TableLook.Fast) - TableLook.Near(when, t + Dt, from, TableLook.Fast), Is.InRange(0, .05f));
            Assert.AreEqual(0, TableLook.Near(when, TableLook.Fast, from, TableLook.Fast)); Assert.Less(TableLook.Fast, TableLook.Up);
        }

        /// Masanın önüne ya da arkasına dikilen iki üçgenlik bir levha.
        static Vector3[] Board(CloseView v, float ahead, float half, float side = 0)
        {
            var look = Quaternion.Euler(v.pitch, v.yaw, 0); Vector3 At(float x, float y) => v.at + look * new Vector3(x + side, y, ahead);
            return new[] { At(-half, -half), At(half, -half), At(half, half), At(-half, -half), At(half, half), At(-half, half) };
        }

        [Test] public void Things_in_front_of_the_table_count([ValueSource(typeof(TableLook), nameof(TableLook.Pitches))] float pitch)
        {
            var v = new CloseView { at = new Vector3(3, 1, -2), yaw = 45, pitch = pitch, size = 1.35f };
            var points = new List<(Vector3, float)> { (v.at, 3), (v.at + Vector3.up * .3f, 2) }; var free = new bool[2];
            Assert.AreEqual(0, TableLook.Blocked(points, free, new Vector3[0], v));
            Assert.GreaterOrEqual(TableLook.Blocked(points, free, Board(v, -3, .6f), v), 5, "önündeki palmiye");
            Assert.AreEqual(0, TableLook.Blocked(points, free, Board(v, 3, .6f), v), "arkasındaki duvar");
            Assert.AreEqual(0, TableLook.Blocked(points, free, Board(v, -3, .3f, 6), v), "kadrajın dışı");
            Assert.That(TableLook.Blocked(points, free, Board(v, -3, .45f, 1.5f), v), Is.InRange(.1f, 1), "kenardaki az sayılır");
            Assert.AreEqual(3, TableLook.Blocked(points, new[] { true, false }, new Vector3[0], v), "önünde duran insan");
        }

        /// Bundan çok dönerse kameraya yakın sayılan duvarın arkası görünürdü.
        [Test] public void The_camera_never_turns_past_a_wall()
        {
            foreach (float turn in TableLook.Turns) Assert.Less(Mathf.Abs(turn), 45);
            foreach (float pitch in TableLook.Pitches) Assert.That(pitch, Is.InRange(12, IsoCamera.Pitch - 1));
        }

        [Test] public void It_can_be_turned_off()
        {
            const string key = "settings.closeup"; bool had = PlayerPrefs.HasKey(key), was = Settings.CloseUps;
            try { Settings.CloseUps = false; Assert.AreEqual(0, PlayerPrefs.GetInt(key, 1)); Settings.CloseUps = true; Assert.AreEqual(1, PlayerPrefs.GetInt(key, 0)); }
            finally { Settings.CloseUps = was; if (!had) PlayerPrefs.DeleteKey(key); }
        }

        [Test] public void Nothing_happens_without_a_night() { Assert.IsFalse(TableLook.Go(null)); Assert.IsFalse(TableLook.On); Assert.AreEqual(Sim.Dt, TableLook.Dt); }
    }
}
