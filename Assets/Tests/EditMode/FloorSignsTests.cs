using System;
using System.Collections.Generic;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Zemin işaretleri: 3B ve çizgi ikon seti, olay türleri, yakınlaştırma ölçeği ve kümeleme.
    public class FloorSignsTests
    {
        [TearDown] public void TearDown() { Game.Close(); Sim.Hold = false; }

        [Test]
        public void All_33_3D_icons_load_as_transparent_textures()
        {
            Assert.AreEqual(33, Icon.Set3D.Count);
            foreach (var ico in Icon.Set3D)
            {
                Assert.IsTrue(Icon.Is3D(ico), ico.ToString());
                var tex = Icon.TextureOf(ico);
                Assert.IsNotNull(tex, ico.ToString());
                Assert.GreaterOrEqual(tex.width, 64, ico.ToString());
                Assert.GreaterOrEqual(tex.height, 64, ico.ToString());
                var icon = new Icon(ico);
                Assert.IsTrue(icon.Uses3D, ico.ToString());
                Assert.IsTrue(icon.ClassListContains("ico-3d"), ico.ToString());
            }
        }

        [Test]
        public void Tool_and_utility_icons_stay_clean_vector_lines()
        {
            var line = new[]
            {
                Ico.Undo, Ico.Redo, Ico.Left, Ico.Right, Ico.Close, Ico.Move, Ico.Copy, Ico.Trash, Ico.Walls,
                Ico.Grid, Ico.CamL, Ico.CamR, Ico.Fit, Ico.Pause, Ico.Play, Ico.Sound, Ico.Mute, Ico.Help,
                Ico.Sample, Ico.Clear, Ico.Check, Ico.Next, Ico.Out, Ico.Seat, Ico.Box
            };
            Assert.AreEqual(25, line.Length);
            Assert.AreEqual(33 + 25, Enum.GetValues(typeof(Ico)).Length);
            foreach (var ico in line)
            {
                Assert.IsFalse(Icon.Is3D(ico), ico.ToString());
                Assert.IsNull(Icon.TextureOf(ico), ico.ToString());
                var icon = new Icon(ico);
                Assert.IsFalse(icon.Uses3D, ico.ToString());
                Assert.IsTrue(icon.ClassListContains("ico-line"), ico.ToString());
            }
        }

        [Test]
        public void Changing_icon_kind_switches_between_3D_and_line()
        {
            var ic = new Icon(Ico.Undo);
            Assert.IsFalse(ic.Uses3D);
            ic.Kind = Ico.Coin;
            Assert.IsTrue(ic.Uses3D);
            ic.Kind = Ico.Close;
            Assert.IsFalse(ic.Uses3D);
        }

        static void Kind(InstantEvent e, FloorSigns.PinKind expected) =>
            Assert.AreEqual(expected, FloorSigns.KindOf(e), e.GetType().Name);

        [Test]
        public void Every_instant_event_maps_to_expected_sign_kind()
        {
            Kind(new BrawlEvent(), FloorSigns.PinKind.Danger);
            Kind(new RobberyEvent(), FloorSigns.PinKind.Danger);
            Kind(new CheatEvent(), FloorSigns.PinKind.Danger);
            Kind(new OfficerEvent(), FloorSigns.PinKind.Danger);
            Kind(new DriftEvent(), FloorSigns.PinKind.Danger);

            Kind(new VipDoorEvent(), FloorSigns.PinKind.Vip);
            Kind(new JackpotEvent(), FloorSigns.PinKind.Vip);

            Kind(new LitterEvent(), FloorSigns.PinKind.Work);
            Kind(new QueueEvent(), FloorSigns.PinKind.Work);
            Kind(new BreakdownEvent(), FloorSigns.PinKind.Work);
            Kind(new PipeEvent(), FloorSigns.PinKind.Work);
            Kind(new DrunkEvent(), FloorSigns.PinKind.Work);

            Assert.AreEqual("pin-work", FloorSigns.ClassOf(FloorSigns.PinKind.Work));
            Assert.AreEqual("pin-danger", FloorSigns.ClassOf(FloorSigns.PinKind.Danger));
            Assert.AreEqual("pin-vip", FloorSigns.ClassOf(FloorSigns.PinKind.Vip));
        }

        [Test]
        public void Zooming_out_keeps_danger_large_and_shrinks_work_signs()
        {
            foreach (var kind in new[] { FloorSigns.PinKind.Work, FloorSigns.PinKind.Danger, FloorSigns.PinKind.Vip })
                Assert.AreEqual(1f, FloorSigns.ScaleFor(kind, 7f), 1e-4f, kind.ToString());

            float work = FloorSigns.ScaleFor(FloorSigns.PinKind.Work, 20f);
            float vip = FloorSigns.ScaleFor(FloorSigns.PinKind.Vip, 20f);
            float danger = FloorSigns.ScaleFor(FloorSigns.PinKind.Danger, 20f);
            Assert.GreaterOrEqual(danger, 1f);
            Assert.Greater(danger, vip);
            Assert.Greater(vip, work);
            Assert.Less(work, .8f);

            Assert.Greater(FloorSigns.WearScaleFor(true, 20f), FloorSigns.WearScaleFor(false, 20f));
        }

        [Test]
        public void Nearby_pins_merge_with_danger_and_urgency_on_top()
        {
            var entries = new List<FloorSigns.PinEntry>
            {
                new FloorSigns.PinEntry { index = 0, pos = new Vector2(100, 100), kind = FloorSigns.PinKind.Work, left = 12, title = "Dirty floor", hint = "Click to clean" },
                new FloorSigns.PinEntry { index = 1, pos = new Vector2(120, 100), kind = FloorSigns.PinKind.Danger, left = 8, title = "Fight", hint = "Break it up" },
            };
            var clusters = FloorSigns.Cluster(entries);
            Assert.AreEqual(1, clusters.Count);
            Assert.AreEqual(2, clusters[0].Count);
            Assert.AreEqual(FloorSigns.PinKind.Danger, clusters[0].lead.kind);
            StringAssert.Contains("(+1 more nearby)", clusters[0].HintText());

            var urgent = new List<FloorSigns.PinEntry>
            {
                new FloorSigns.PinEntry { index = 2, pos = new Vector2(300, 300), kind = FloorSigns.PinKind.Work, left = 15, title = "Litter", hint = "Long" },
                new FloorSigns.PinEntry { index = 3, pos = new Vector2(320, 300), kind = FloorSigns.PinKind.Work, left = 4, title = "Queue", hint = "Short" },
            };
            var one = FloorSigns.Cluster(urgent);
            Assert.AreEqual(1, one.Count);
            Assert.AreEqual(2, one[0].Count);
            Assert.AreEqual(4f, one[0].lead.left);

            var far = new List<FloorSigns.PinEntry>
            {
                new FloorSigns.PinEntry { index = 4, pos = new Vector2(0, 0), kind = FloorSigns.PinKind.Work, left = 10, title = "One", hint = "One" },
                new FloorSigns.PinEntry { index = 5, pos = new Vector2(200, 0), kind = FloorSigns.PinKind.Work, left = 9, title = "Two", hint = "Two" },
            };
            Assert.AreEqual(2, FloorSigns.Cluster(far).Count);
        }

        [Test]
        public void Infinite_duration_events_do_not_draw_a_countdown_timer()
        {
            Assert.IsFalse(FloorSigns.HasTimer(new OfficerEvent()));
            Assert.IsFalse(FloorSigns.HasTimer(new JackpotEvent()));
            Assert.IsTrue(FloorSigns.HasTimer(new LitterEvent()));
            Assert.IsTrue(FloorSigns.HasTimer(new BrawlEvent()));
        }
    }
}
