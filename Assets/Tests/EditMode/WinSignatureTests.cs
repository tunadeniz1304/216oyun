using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class WinSignatureTests
    {
        GameObject root;
        TableBets bets;
        bool[] taken;
        bool fewer, flashes;
        int speed;

        [SetUp] public void Up()
        {
            (fewer, flashes, speed) = (Effects.Fewer, Settings.FewerFlashes, Sim.Speed);
            Effects.Fewer = Settings.FewerFlashes = false;
            Sim.Speed = 1;
        }

        [TearDown] public void Down()
        {
            if (root) Object.DestroyImmediate(root);
            (Effects.Fewer, Settings.FewerFlashes, Sim.Speed) = (fewer, flashes, speed);
            Game.Close();
        }

        [TestCase("barbut", "dice")]
        [TestCase("poker", "chips")]
        [TestCase("blackjack", "card")]
        [TestCase("hilo", "card")]
        [TestCase("fortune", "wheel")]
        [TestCase("slot", "beep")]
        [TestCase("mines", "beep")]
        [TestCase("rocket", "beep")]
        [TestCase("videopoker", "beep")]
        [TestCase("plinko", "beep")]
        [TestCase("roulette", null)]
        public void Family(string type, string sound) => Assert.AreEqual(sound, WinSignature.Sound(type));

        Transform Part(string name) => root.transform.Find(name);
        void Result(string type)
        {
            var built = Catalog.Build(Catalog.Get(type).NewData());
            root = new GameObject(type);
            foreach (var part in built.partMeshes)
            {
                var child = new GameObject(part.kind).transform;
                child.SetParent(root.transform, false);
                child.localPosition = part.pos;
            }
            bets = TableBets.Of(root.transform, built, 911);
            taken = new bool[bets.Count];
            taken[0] = taken[1] = true;
            bets.Step(.02f, taken);
            bets.Played(0, -40, true);
            bets.Played(1, 10);
            bets.Step(.1f, taken);
            Assert.IsFalse(bets.Signature(0));
            bets.Step(bets.ResultAt - .09f, taken);
            Assert.IsTrue(bets.Told(0));
        }

        [Test] public void Wheel_makes_one_turn_and_stops_on_the_same_slice()
        {
            Result("fortune");
            var wheel = Part(FortuneWheel.Part);
            int slice = bets.Wheel.Slice;
            float last = wheel.localEulerAngles.z, total = 0;
            Assert.IsTrue(bets.Signature(0));
            for (int i = 0; i < 55; i++)
            {
                bets.Step(.02f, taken);
                float angle = wheel.localEulerAngles.z;
                total += Mathf.DeltaAngle(last, angle);
                last = angle;
            }
            Assert.AreEqual(360, total, .01f);
            Assert.AreEqual(slice, bets.Wheel.Slice);
            Assert.IsTrue(bets.Wheel.Lit);
        }

        [TestCase("barbut")]
        [TestCase("blackjack")]
        [TestCase("hilo")]
        public void Both_parts_return_without_changing_faces(string type)
        {
            Result(type);
            var a = Part(type == "barbut" ? "die0" : type == "hilo" ? TableThrow.Card(bets.Toss.Number) : TableBets.Cards(0, 0));
            var b = Part(type == "barbut" ? "die1" : type == "hilo" ? "flip" : TableBets.Cards(0, 1));
            var first = a.localPosition;
            var second = b.localPosition;
            var faces = (a.localRotation, b.localRotation, bets.Toss?.Number, bets.Deal?.Sum(0));
            Assert.IsTrue(bets.Signature(0));
            bets.Step(.12f, taken);
            if (type != "barbut") Assert.AreEqual(second, b.localPosition);
            bets.Step(.2f, taken);
            Assert.Greater(Vector3.Distance(first, a.localPosition), .02f);
            Assert.Greater(Vector3.Distance(second, b.localPosition), .02f);
            bets.Step(.5f, taken);
            Assert.AreEqual(first, a.localPosition);
            Assert.AreEqual(second, b.localPosition);
            Assert.AreEqual(faces, (a.localRotation, b.localRotation, bets.Toss?.Number, bets.Deal?.Sum(0)));
        }

        [Test] public void Bets_leave_in_sequence_then_resume_normal_payment()
        {
            Result("poker");
            var a = Part(TableBets.Bet(0));
            var b = Part(TableBets.Bet(1));
            var first = a.localPosition;
            var second = b.localPosition;
            Assert.IsTrue(bets.Signature(0));
            bets.Step(.06f, taken);
            Assert.AreNotEqual(first, a.localPosition);
            Assert.AreEqual(second, b.localPosition);
            bets.StopSignature();
            Assert.AreEqual(first, a.localPosition);
            Assert.AreEqual(second, b.localPosition);
        }

        [TestCase("slot")]
        [TestCase("mines")]
        [TestCase("rocket")]
        [TestCase("videopoker")]
        [TestCase("plinko")]
        public void At_most_two_pulses_or_one_steady_light(string type)
        {
            int peaks = 0;
            float last = 0;
            for (int i = 0; i < 1000; i++)
            {
                float t = i / 1000f;
                float value = MachineScreen.Brightness(type, t, false);
                if (last == 0 && value > 0) peaks++;
                last = value;
                Assert.AreEqual(MachineScreen.Brightness(type, 0, true), MachineScreen.Brightness(type, t, true));
            }
            Assert.That(peaks, Is.InRange(1, 2));
            Assert.Greater(MachineScreen.Brightness(type, 0, true), 0);
            Assert.AreEqual(0, MachineScreen.Brightness(type, 1, true));
            Assert.AreEqual(0, MachineScreen.Brightness(type, 1, false));
        }

        [Test] public void Fast_play_keeps_the_signature_but_never_flashes()
        {
            Assert.IsFalse(WinSignature.Steady);
            Sim.Speed = 3;
            Assert.IsTrue(WinSignature.Steady);
            Assert.IsFalse(WinSignature.Skip);
        }

        [Test] public void New_hand_clears_only_the_winning_screen()
        {
            Make.Map();
            root = new GameObject("slot");
            var row = root.AddComponent<PlacedItem>();
            row.Set(Catalog.Get("slot").NewData(), Vector3.zero, Quaternion.identity, false);
            var screen = row.Screens[1];
            var panel = screen.GetComponent<MeshRenderer>();
            var dice = new System.Random(911);
            var win = MachineGames.Reels(6, dice);
            screen.Play(win);
            screen.Step(ScreenArt.End(win) + .01f);
            Assert.IsTrue(screen.Signature(true));
            screen.Step(.1f);
            Assert.IsTrue(panel.HasPropertyBlock());
            Assert.IsFalse(row.Screens[0].GetComponent<MeshRenderer>().HasPropertyBlock());
            Assert.AreSame(win, screen.Round);
            var next = MachineGames.Reels(0, dice);
            screen.Play(next);
            screen.Step(.75f);
            Assert.AreSame(next, screen.Round);
            var block = new MaterialPropertyBlock();
            panel.GetPropertyBlock(block);
            Assert.IsTrue(block.isEmpty);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void Reduced_effects_stop_the_turn(bool less, bool calm)
        {
            Result("fortune");
            var wheel = Part(FortuneWheel.Part);
            var start = wheel.localRotation;
            Assert.IsTrue(bets.Signature(0));
            bets.Step(.25f, taken);
            Assert.AreNotEqual(start, wheel.localRotation);
            (Effects.Fewer, Settings.FewerFlashes) = (less, calm);
            bets.Step(.01f, taken);
            Assert.AreEqual(start, wheel.localRotation);
        }

        [Test] public void Same_seed_same_night_with_or_without_the_bounce()
        {
            Result("barbut");
            (int, string) Night(bool animate)
            {
                var probe = new Probe();
                var g = Make.Day(probe, new NightShift());
                g.Core.seed = 911;
                var item = Catalog.Get("barbut").NewData();
                item.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(item);
                if (animate)
                {
                    Assert.IsTrue(bets.Signature(0));
                    probe.onTick = () => bets.Step(.05f, taken);
                }
                Make.PlayNight(g);
                Assert.IsNotNull(g.Report);
                return (g.Dice("night").Next(), JsonUtility.ToJson(g.Report));
            }
            Assert.AreEqual(Night(false), Night(true));
        }
    }
}
