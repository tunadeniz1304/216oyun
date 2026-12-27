using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    public class ItemSnapTests
    {
        World oldWorld, world;
        BuildController oldBuild, build;
        Sfx sfx;
        readonly List<GameObject> made = new();
        Func<float> oldClock;
        bool oldMuted, oldFlashes;

        [SetUp] public void Up()
        {
            oldClock = Sfx.Clock; oldMuted = Sfx.Muted; oldFlashes = Settings.FewerFlashes;
            oldWorld = World.I; oldBuild = BuildController.I;
            Game.Close();
            Sfx.Muted = false;
            Settings.FewerFlashes = false;
            made.Clear();
            sfx = null; world = null; build = null;
        }

        [TearDown] public void Down()
        {
            Game.Close();
            Sfx.ResetPlace();
            for (int i = 0; i < made.Count; i++) if (made[i]) Object.DestroyImmediate(made[i]);
            made.Clear();
            sfx = null; world = null; build = null;
            Sfx.Clock = oldClock;
            Sfx.Muted = oldMuted;
            Settings.FewerFlashes = oldFlashes;
            World.I = oldWorld;
            BuildController.I = oldBuild;
        }

        T Track<T>(T c) where T : Component { made.Add(c.gameObject); return c; }

        [Test] public void Place_sound_is_short_clean_and_deterministic()
        {
            var d = Sfx.BuildPlaceSamples();
            Assert.IsNotNull(d);
            Assert.That(d.Length / (float)Synth.Hz, Is.InRange(.06f, .20f));
            Assert.IsFalse(d.Any(float.IsNaN));
            float peak = d.Max(Mathf.Abs);
            Assert.That(peak, Is.InRange(.25f, .85f));
            Assert.Less(Math.Abs(d[0]), .01f);
            Assert.Less(Math.Abs(d[^1]), .01f);
            Assert.Less(Math.Abs(d.Average()), .02f);
            CollectionAssert.AreEqual(d, Sfx.BuildPlaceSamples());
        }

        [Test] public void Place_tone_scales_pitch_and_volume_with_weight()
        {
            var soft = Sfx.PlaceTone(0f);
            var mid = Sfx.PlaceTone(.5f);
            var hard = Sfx.PlaceTone(1f);
            Assert.Greater(soft.pitch, mid.pitch);
            Assert.Greater(mid.pitch, hard.pitch);
            Assert.Less(soft.volume, mid.volume);
            Assert.Less(mid.volume, hard.volume);
            var low = Sfx.PlaceTone(-1f); var high = Sfx.PlaceTone(2f);
            Assert.AreEqual(soft.pitch, low.pitch); Assert.AreEqual(soft.volume, low.volume);
            Assert.AreEqual(hard.pitch, high.pitch); Assert.AreEqual(hard.volume, high.volume);
        }

        [Test] public void Group_place_sound_plays_once_without_overlapping()
        {
            sfx = Track(new GameObject("TestSfx").AddComponent<Sfx>());
            typeof(Sfx).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(sfx, null);
            float now = 10f;
            Sfx.Clock = () => now;
            Sfx.Muted = true;
            Sfx.ResetPlace();
            var heard = new List<string>();
            Action<string> onHeard = k => heard.Add(k);
            Sfx.Heard += onHeard;
            try
            {
                Sfx.PlayPlace(.2f);
                Sfx.PlayPlace(.5f);
                Sfx.PlayPlace(.9f);
                Sfx.Play("place");
                Assert.AreEqual(1, heard.Count(k => k == "place"));
                now += Sfx.PlaceGap + .01f;
                Sfx.PlayPlace(.4f);
                Assert.AreEqual(2, heard.Count(k => k == "place"));
            }
            finally { Sfx.Heard -= onHeard; }
        }

        [Test] public void Heavier_items_weigh_more_and_settle_more_slowly()
        {
            var pd = Catalog.Get("plant").NewData(); var pb = Catalog.Build(pd);
            var rd = Catalog.Get("roulette").NewData(); var rb = Catalog.Build(rd);
            float small = PlacedItem.WeightOf(pd, pb), heavy = PlacedItem.WeightOf(rd, rb);
            Assert.Greater(heavy, small);
            Assert.Less(PlacedItem.PopSpeedOf(heavy), PlacedItem.PopSpeedOf(small));
            Assert.Greater(PlacedItem.SettlePose(0f, heavy).lift, PlacedItem.SettlePose(0f, small).lift);
            foreach (float w in new[] { small, heavy })
            {
                var mid = PlacedItem.SettlePose(.36f, w);
                Assert.Less(mid.scale.y, 1f);
                Assert.Greater(mid.scale.x, 1f);
                var rest = PlacedItem.SettlePose(1f, w);
                Assert.AreEqual(Vector3.one, rest.scale);
                Assert.AreEqual(0f, rest.lift);
            }
        }

        [Test] public void Reject_shake_is_short_damped_and_calmer_with_fewer_flashes()
        {
            Assert.AreEqual(0f, PlacedItem.ShakeOffset(0f));
            Assert.AreEqual(0f, PlacedItem.ShakeOffset(1f));
            float Peak(float from, float to, bool calm = false)
            {
                float peak = 0f;
                for (int i = 0; i <= 400; i++)
                {
                    float t = Mathf.Lerp(from, to, i / 400f);
                    peak = Mathf.Max(peak, Mathf.Abs(PlacedItem.ShakeOffset(t, calm)));
                }
                return peak;
            }
            float best = 0f, bestAt = 0f;
            for (int i = 1; i < 200; i++)
            {
                float t = i / 200f, v = Mathf.Abs(PlacedItem.ShakeOffset(t));
                Assert.LessOrEqual(Mathf.Abs(PlacedItem.ShakeOffset(t, true)), v + 1e-5f);
                if (v > best) { best = v; bestAt = t; }
            }
            Assert.Greater(best, .005f);
            Assert.Less(Mathf.Abs(PlacedItem.ShakeOffset(bestAt, true)), best);
            float early = Peak(.02f, .3f), late = Peak(.55f, .85f), tail = Peak(.9f, .999f);
            Assert.Greater(early, late);
            Assert.Greater(late, tail);
            Assert.Less(tail, best * .3f);
        }

        [Test] public void Collect_flash_cells_covers_footprint_and_rotation()
        {
            var cells = new List<Vector2>();
            var small = Obb.Of(Vector2.zero, 0f, Vector2.zero, new Vector2(1f, 1f));
            Assert.AreEqual(0, BuildController.CollectFlashCells(small, 0f, cells));
            Assert.AreEqual(0, BuildController.CollectFlashCells(small, -.25f, cells));
            int smallCount = BuildController.CollectFlashCells(small, .25f, cells);
            Assert.Greater(smallCount, 0);
            Assert.AreEqual(smallCount, cells.Count);
            foreach (var c in cells) Assert.IsTrue(small.Contains(c, .01f));
            var large = Obb.Of(Vector2.zero, 0f, Vector2.zero, new Vector2(3f, 2f));
            int largeCount = BuildController.CollectFlashCells(large, .25f, cells);
            Assert.Greater(largeCount, smallCount);
            foreach (var c in cells) Assert.IsTrue(large.Contains(c, .01f));
            var rotated = Obb.Of(new Vector2(2f, -1f), 45f, Vector2.zero, new Vector2(2f, 2f));
            int rotatedCount = BuildController.CollectFlashCells(rotated, .25f, cells);
            Assert.Greater(rotatedCount, 0);
            foreach (var c in cells)
            {
                Assert.IsTrue(rotated.Contains(c, .01f));
                Assert.Less(Vector2.Distance(c, rotated.c), 2f);
            }
        }

        [Test] public void Invalid_drop_shakes_ghost_and_leaves_world_unchanged()
        {
            world = World.I = Track(new GameObject("World").AddComponent<World>());
            build = BuildController.I = Track(new GameObject("Build").AddComponent<BuildController>());
            var ghost = Track(new GameObject("Ghost").AddComponent<PlacedItem>());
            ghost.transform.SetParent(world.transform);
            var d = Catalog.Get("plant").NewData();
            ghost.Set(d, Vector3.zero, Quaternion.identity, false);
            build.mode = BuildController.Mode.Place;
            build.ghost = ghost;
            build.Drop(false);
            Assert.AreEqual(0, world.data.items.Count);
            Assert.IsTrue(ghost.Rejecting);
            Assert.AreEqual(BuildController.Mode.Place, build.mode);
        }

        [Test] public void Item_snap_dev_system_is_discovered()
        {
            Assert.IsTrue(Game.FindSystems().Exists(s => s is ItemSnapDev));
        }
    }
}
