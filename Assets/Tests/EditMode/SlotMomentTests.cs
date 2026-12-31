using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Casino.Tests
{
    /// Slot anları (#927): ağırlaşan üçüncü makara ve sıfıra inen ikramiye tabelası. Hepsi görüntü ve ses, hesap aynı kalır.
    public class SlotMomentTests
    {
        World oldWorld, world;
        bool oldFlashes, oldFewer;
        Game g;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            (oldWorld, oldFlashes, oldFewer) = (World.I, Settings.FewerFlashes, Effects.Fewer);
            Settings.FewerFlashes = Effects.Fewer = false;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            g = Make.Map(new NightShift(), new BigPot(), new Press());
            Assert.IsTrue(g.MoveIn(Make.Room(), 1500));
            world.data = g.Venue.hall;
            (world.data.room.w, world.data.room.d) = (14, 12);
            world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
        }

        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close();
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld;
            (Settings.FewerFlashes, Effects.Fewer) = (oldFlashes, oldFewer);
        }

        PlacedItem Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.x, d.z) = (world.items.Count + 1, x, z);
            world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>();
            p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d);
            p.Set(d, pos, rot, false);
            world.items[d.id] = p;
            return p;
        }

        static SlotRound Round(float pays, params int[] stops) => new() { pays = pays, stops = stops };
        static SlotRound Near => Round(0, 2, 2, 4);

        // ---------- üçüncü makara ----------
        [Test] public void Only_a_real_near_miss_makes_the_third_reel_heavy()
        {
            float usual = ScreenArt.End(Round(0, 1, 2, 4));
            Assert.AreEqual(usual + ScreenArt.Drag, ScreenArt.End(Near), .001f);
            foreach (var r in new[] { Round(3, 2, 2, 2), Round(0, 1, 2, 2), Round(0, 2, 1, 2) })
            {
                Assert.IsFalse(r.Close);
                Assert.AreEqual(usual, ScreenArt.End(r), .001f);
                for (float t = 0; t < 3; t += .1f) Assert.AreEqual(0, ScreenArt.Passed(r, t));
            }
        }

        [Test] public void The_next_bet_never_waits_for_it() =>
            Assert.AreEqual(ScreenArt.Length(Round(0, 1, 2, 4)), ScreenArt.Length(Near), .001f, "el aynı sürede biter");

        /// Semboller zardan nasıl geldiyse öyle: yakın kayıp, rastgele üç sembolde ne kadar çıkarsa o kadar.
        [Test] public void Near_misses_come_only_as_often_as_chance_makes_them()
        {
            var dice = new Random(3);
            int close = 0;
            const int all = 20000;
            for (int i = 0; i < all; i++) if (MachineGames.Reels(0, dice).Close) close++;
            Assert.AreEqual(1 / 7f, close / (float)all, .01f);
            for (int i = 0; i < 500; i++) Assert.IsFalse(MachineGames.Reels(2 + i % 20, dice).Close);
        }

        [Test] public void The_symbols_pass_slower_and_slower()
        {
            var at = new List<float>();
            for (float t = 0; t < 2; t += .002f) while (ScreenArt.Passed(Near, t) > at.Count) at.Add(t);
            Assert.AreEqual(ScreenArt.Passes, at.Count);
            float end = ScreenArt.End(Near);
            Assert.AreEqual(end, at[^1], .005f, "sonuncusu duruş");
            Assert.Greater(at[0], end - ScreenArt.Drag - ScreenArt.Last);
            for (int i = 2; i < at.Count; i++) Assert.Greater(at[i] - at[i - 1], at[i - 1] - at[i - 2], i + ". sembol");
        }

        [Test] public void Each_passing_symbol_ticks_one_tone_higher_and_the_stop_is_low()
        {
            LogAssert.ignoreFailingMessages = true;
            var slot = Put("slot", 0, 0);
            var ticks = new List<float>();
            var loud = new List<float>();
            var far = new List<string>();
            float share = 1;
            bool here = true;
            var machines = new MachineSounds
            {
                near = _ => here ? 1 : 0,
                close = (s, _, l, p) => { if (s == "peg") ticks.Add(p); else loud.Add(l); },
                far = (s, _, _, _) => far.Add(s),
                slots = () => share,
            };
            void Play(SlotRound r)
            {
                ticks.Clear(); far.Clear();
                foreach (var s in slot.Screens) { s.On = false; s.On = true; }
                machines.Step(world.items.Values, .02f);
                slot.Screens[0].Play(r);
                for (float t = 0; t < 2.5f; t += .02f)
                {
                    slot.Screens[0].Step(.02f);
                    machines.Step(world.items.Values, .02f);
                }
            }

            Play(Near);
            Assert.AreEqual(ScreenArt.Passes, ticks.Count);
            for (int i = 1; i < ticks.Count - 1; i++) Assert.AreEqual(MachineSounds.Tone, ticks[i] / ticks[i - 1], .001f);
            Assert.Less(ticks[^1], ticks[0], "duruş tok");

            Play(Round(0, 1, 2, 4)); Assert.IsEmpty(ticks);
            Play(Round(3, 1, 1, 1)); Assert.IsEmpty(ticks, "kazançta gerilim yok");

            share = .5f;
            Play(Round(0, 1, 2, 4));
            Assert.AreEqual(loud[0] / 2, loud[^1], .001f, "ikramiye düşerken yarısı");

            // kulağın olmadığı makineden tık gelmez
            here = false; machines.Clear();
            Play(Near);
            Assert.IsEmpty(ticks);
            CollectionAssert.DoesNotContain(far, "peg");
        }

        // ---------- ikramiye ----------
        [Test] public void The_number_flows_to_zero_in_a_few_steps()
        {
            var seen = new List<int>();
            for (float t = 0; t < 2; t += .01f) { int n = PotNumbers.Flow(18000, t); if (seen.Count == 0 || seen[^1] != n) seen.Add(n); }
            Assert.AreEqual(PotNumbers.FlowSteps, seen.Count);
            CollectionAssert.AreEqual(seen.OrderByDescending(n => n), seen);
            Assert.Less(seen[0], 18000);
            Assert.AreEqual(0, seen[^1]);
            Assert.AreEqual(0, PotNumbers.Flow(18000, PotNumbers.FlowSeconds));
            Assert.That(PotNumbers.FlowSeconds, Is.InRange(.6f, .8f));
            Assert.AreEqual(0, PotNumbers.Flow(int.MaxValue, 1));
            Assert.Greater(PotNumbers.Flow(int.MaxValue, 0), 0);
        }

        /// İkramiye düşene kadar geceyi yürütür.
        BigPot Fall(int amount)
        {
            var pot = g.Find<BigPot>();
            (pot.Data.amount, pot.Data.tonight) = (amount, true);
            g.OpenNight();
            var sim = g.Find<NightShift>().Sim;
            for (float t = 0; t < PotNumbers.Latest + 5 && pot.Data.tonight; t += .05f)
            {
                if (sim.Time > 5 && sim.Inside.Count == 0) sim.Bring(GuestType.Local, 3);
                Assert.AreEqual(1, pot.Hush);
                Assert.AreEqual(amount, pot.Shown);
                g.Tick(.05f);
            }
            Assert.IsFalse(pot.Data.tonight, "ikramiye düşmedi");
            return pot;
        }

        [Test] public void The_sign_empties_softly_stays_at_zero_and_fills_again()
        {
            LogAssert.ignoreFailingMessages = true;
            Put("slot", 0, 0);
            var pot = Fall(7000);
            Assert.AreEqual(0, pot.Data.amount, "hesapta hemen sıfır");
            Assert.That(pot.Shown, Is.InRange(1, 6999));
            Assert.AreEqual(HallCheer.BreathHum, pot.Hush, .001f);
            for (float t = 0; t < PotNumbers.FlowSeconds; t += .05f) g.Tick(.05f);
            Assert.AreEqual(0, pot.Shown);
            Assert.AreEqual(HallCheer.BreathHum, pot.Hush, .001f);
            for (float t = 0; t < PotNumbers.HushSeconds + PotNumbers.HushBack; t += .05f) g.Tick(.05f);
            Assert.AreEqual(1, pot.Hush, .001f);
            Assert.AreEqual(0, pot.Shown);

            foreach (var t in g.Find<NightShift>().Sim.Plan.tables) t.take = 500;
            g.CloseEarly();
            Assert.AreEqual(50, pot.Data.amount);
            Assert.AreEqual(50, pot.Shown);
            Assert.AreEqual(1, pot.Hush);
        }

        [Test] public void The_board_is_drawn_once_while_the_number_flows()
        {
            LogAssert.ignoreFailingMessages = true;
            Put("slot", 0, 4);
            var pot = g.Find<BigPot>();
            pot.Data.amount = 7000;
            world.room.Build(world.data);
            var sign = world.gameObject.AddComponent<PotSign>();
            sign.Step();
            Assert.AreEqual((1, 1), (sign.Boards, sign.Numbers), "tabela asılmadı");
            for (int i = 0; i < 10; i++) sign.Step();
            Assert.AreEqual((1, 1), (sign.Boards, sign.Numbers), "değişmeyen tabela çizilmez");

            Fall(7000);
            sign.Step(); // TONIGHT kalkar
            int boards = sign.Boards, numbers = sign.Numbers;
            var board = world.transform.Find("Jackpot");
            for (float t = 0; t < 2; t += .02f) { g.Tick(.02f); sign.Step(); }
            Assert.AreEqual(boards, sign.Boards);
            Assert.AreSame(board, world.transform.Find("Jackpot"));
            Assert.That(sign.Numbers - numbers, Is.InRange(PotNumbers.FlowSteps - 2, PotNumbers.FlowSteps - 1));
            Assert.AreEqual(1, board.childCount);
        }

        [Test] public void The_winners_lamp_lights_one_machine_only()
        {
            LogAssert.ignoreFailingMessages = true;
            var slot = Put("slot", 0, 0);
            Assert.Greater(slot.seats.Count, 1);
            JackpotLamp.On(slot, slot.seats[^1]);
            var lamp = slot.GetComponentInChildren<JackpotLamp>().GetComponent<Light>();
            Assert.AreEqual(slot.seats[^1].spec.pos.x, lamp.transform.localPosition.x, .001f);
            Assert.Less(lamp.range, 2);
        }

        [Test] public void Pot_sign_clears_wall_molding_and_uses_glow_for_all_digits()
        {
            Assert.Less(PotNumbers.WallY, World.WallH - PotNumbers.Height / 2 - .4f);
            Assert.Greater(PotNumbers.WallOut, PotNumbers.Gap);
            var mesh = PotSign.MakeNumber(6187).ToMesh("JackpotNumber", out var subs);
            try { CollectionAssert.AreEqual(new[] { (int)Sub.Glow }, subs); }
            finally { Object.DestroyImmediate(mesh); }
        }
    }
}
