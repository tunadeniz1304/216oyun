using System;
using System.Collections.Generic;
using System.Linq;
using Casino.EditorTools;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Casino.Tests
{
    /// Tuşların atanması (#1243): kayıtta kalır, çakışma yer değiştirir, hiçbir iş tuşsuz kalmaz, varsayılana döner, eski modlara dokunmaz.
    public class KeymapTests
    {
        Action back;
        [SetUp] public void Up() { Game.Close(); back = ControlsGallery.KeepKeys(); Keymap.Reset(); }
        [TearDown] public void Down() { Game.Close(); back(); }

        static Dictionary<(KeyAct, int), Key> Now => Keymap.All.SelectMany(a => new[] { 0, 1 }.Select(s => (a, s))).ToDictionary(x => x, x => Keymap.Get(x.a, x.s));
        static void Whole()
        {
            foreach (var a in Keymap.All) Assert.AreNotEqual(Key.None, Keymap.Get(a, 0), a + " tuşsuz kaldı");
            CollectionAssert.AllItemsAreUnique(Now.Values.Where(k => k != Key.None), "bir tuş iki işte");
        }

        [Test] public void Every_action_starts_with_its_own_key()
        {
            Whole(); Assert.IsFalse(Keymap.Changed);
            foreach (var ((a, _), k) in Now) if (k != Key.None) Assert.IsTrue(Keymap.Allowed(k, a), $"{a} {k}");
            CollectionAssert.AllItemsAreUnique(Keymap.All.Select(Keymap.Title));
            Assert.AreEqual(Keymap.All.Length, Keymap.Groups.Sum(g => g.to - g.from + 1), "bir iş ekranda yok");
            foreach (var a in Keymap.All) Assert.IsFalse(LangCheck.IsTurkish(Keymap.Title(a)));
        }

        [Test] public void A_changed_key_is_remembered_and_the_defaults_come_back()
        {
            var first = Now;
            Assert.AreEqual("Turn left is now T", Keymap.Set(KeyAct.TurnLeft, 0, Key.T)); Keymap.Set(KeyAct.HeatMap, 1, Key.B);
            Settings.Load(); // oyunun yeniden açılması
            Assert.AreEqual(Key.T, Keymap.Get(KeyAct.TurnLeft, 0)); Assert.AreEqual(Key.B, Keymap.Get(KeyAct.HeatMap, 1)); Assert.IsTrue(Keymap.Changed);
            Keymap.Reset(); CollectionAssert.AreEqual(first, Now); Assert.IsFalse(Keymap.Changed);
            Settings.Load(); CollectionAssert.AreEqual(first, Now);
        }

        [Test] public void A_taken_key_changes_places()
        {
            StringAssert.Contains("Snap to grid is now Q", Keymap.Set(KeyAct.RotateLeft, 0, Key.G));
            Assert.AreEqual((Key.G, Key.Q), (Keymap.Get(KeyAct.RotateLeft, 0), Keymap.Get(KeyAct.Snap, 0))); Whole();
            Keymap.Set(KeyAct.RotateRight, 0, Key.R); // kendi yedeği
            Assert.AreEqual((Key.R, Key.E), (Keymap.Get(KeyAct.RotateRight, 0), Keymap.Get(KeyAct.RotateRight, 1))); Whole();
        }

        [Test] public void An_action_never_loses_its_last_key()
        {
            // boş yere başkasının tek tuşu alınmaz, yedeği olandan alınır
            StringAssert.Contains("the only key for Fit the hall", Keymap.Set(KeyAct.HeatMap, 1, Key.F)); Assert.AreEqual(Key.F, Keymap.Get(KeyAct.FitHall, 0));
            Keymap.Set(KeyAct.HeatMap, 1, Key.E); Assert.AreEqual((Key.R, Key.None), (Keymap.Get(KeyAct.RotateRight, 0), Keymap.Get(KeyAct.RotateRight, 1))); Whole();
            // hızın 1'i başka işe geçemez: yer değiştirme olmaz
            string said = Keymap.Set(KeyAct.Speed1, 0, Key.V); StringAssert.Contains("the only key for", said); Assert.AreEqual(Key.Digit1, Keymap.Get(KeyAct.Speed1, 0)); Whole();
        }

        [TestCase(Key.Escape)] [TestCase(Key.Enter)] [TestCase(Key.F1)] [TestCase(Key.LeftShift)] [TestCase(Key.RightCtrl)] [TestCase(Key.LeftMeta)] [TestCase(Key.Digit4)]
        public void Keys_with_a_fixed_job_are_refused(Key k)
        {
            var before = Now; StringAssert.EndsWith("is used by the game", Keymap.Set(KeyAct.Walls, 0, k)); CollectionAssert.AreEqual(before, Now);
        }

        /// Aramayı açan / tuşu verilmez; Türkçe klavyede o yerde nokta vardır, nokta verilir.
        [Test] public void The_search_key_is_found_by_its_name() => Assert.AreEqual(Keymap.Name(Key.Slash) != "/", Keymap.Allowed(Key.Slash, KeyAct.Walls));

        [TestCase("ı", true, "I")] [TestCase("i", true, "İ")] [TestCase("i", false, "I")] [TestCase("ş", true, "Ş")] [TestCase("q", false, "Q")] [TestCase("Page Up", false, "Page Up")]
        public void The_letter_on_the_key_is_a_capital(string key, bool turkish, string shown) => Assert.AreEqual(shown, Keymap.Capital(key, turkish));

        [Test] public void Any_order_of_changes_keeps_the_map_whole()
        {
            var dice = new System.Random(1243); var keys = Enumerable.Range((int)Key.Space, (int)Key.F12).Select(i => (Key)i).Where(k => Enum.IsDefined(typeof(Key), k)).ToArray();
            for (int i = 0; i < 400; i++) { Keymap.Set(Keymap.All[dice.Next(Keymap.All.Length)], dice.Next(2), keys[dice.Next(keys.Length)]); Whole(); }
            var now = Now; Keymap.Load(); CollectionAssert.AreEqual(now, Now);
        }

        [TestCase(99999)] [TestCase((int)Key.Escape)] [TestCase((int)Key.W)] public void A_broken_record_falls_back_to_the_defaults(int saved)
        {
            PlayerPrefs.SetInt(Keymap.Pref(KeyAct.Photo, 0), saved); Keymap.Load(); Assert.AreEqual(Key.P, Keymap.Get(KeyAct.Photo, 0)); Assert.IsFalse(Keymap.Changed); Whole();
        }

        [Test] public void Old_modes_keep_their_keys_and_the_help_names_the_new_one()
        {
            Keymap.Set(KeyAct.TurnLeft, 0, Key.T); Assert.IsFalse(GameMode.HouseEdge);
            Assert.IsTrue(Keymap.Is(KeyAct.TurnLeft, 0, Key.Z)); Assert.AreEqual("Z", Keymap.Hint(KeyAct.TurnLeft));
            Make.Map(); Assert.IsTrue(GameMode.HouseEdge);
            Assert.IsTrue(Keymap.Is(KeyAct.TurnLeft, 0, Key.T)); Assert.IsTrue(TycoonHud.HelpKeys.Any(k => k.Item1 == "T / X"));
        }
    }
}
