using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Gece hamlelerinin salondaki ışığı, sesi ve kadeh kaldırma (#919). Hepsi görüntü: gecenin hesabı aynı kalır.
    public class MoveFeelTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI; bool oldFlashes, oldFewer;
        Game g; Staff staff; NightShift shift; NightFloor floor; NightMoves moves;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; StaffFloor.DropErrands();
            (oldWorld, oldCrowd, oldUI, oldFlashes, oldFewer) = (World.I, Crowd.I, StoryUI.I, Settings.FewerFlashes, Effects.Fewer);
            Settings.FewerFlashes = Effects.Fewer = false;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            staff = new Staff(); shift = new NightShift(); floor = new NightFloor(); moves = new NightMoves();
            g = Make.Map(staff, shift, floor, moves); g.Core.seed = 1;
            Assert.IsTrue(g.MoveIn(Make.Room(), 1500)); g.Core.night = 2;
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12; Rebuild();
            Random.InitState(1);
            MoveFeel.Clear();
        }

        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            MoveFeel.Clear(); Game.Close(); StaffFloor.DropErrands();
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
            Settings.FewerFlashes = oldFlashes; Effects.Fewer = oldFewer;
        }

        void Rebuild() => world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
        PlacedItem Put(string type, int id, float x, float z)
        {
            var d = Catalog.Get(type).NewData(); d.id = id; d.x = x; d.z = z; world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[id] = p; Rebuild(); return p;
        }
        void Frame(bool night = true) { if (night) g.Tick(.05f); foreach (var a in crowd.all.ToArray()) if (a) { a.Step(.05f); a.body.Advance(.05f); } }
        List<Agent> Guests => crowd.all.Where(a => a && a.role == Role.Guest).ToList();

        // ---------- ışık ve ses ----------
        /// Hedefe varana kadar geçen süre; yolda hiçbir karede sıçrama olmaz.
        static float Reach(NightMove? move, System.Func<float> value, float want, float most)
        {
            float t = 0, last = value();
            for (; t < 10 && Mathf.Abs(value() - want) > .0001f; t += .02f)
            {
                MoveFeel.Step(move, false, .02f);
                Assert.Less(Mathf.Abs(value() - last), most, $"{t:0.00}. saniyede sıçradı");
                last = value();
            }
            return t;
        }

        [Test] public void The_feel_comes_and_goes_softly()
        {
            Assert.AreEqual(1, MoveFeel.Light); Assert.AreEqual(1, MoveFeel.Lamps);
            Assert.AreEqual(MoveFeel.Seconds, Reach(NightMove.Quiet, () => MoveFeel.Quiet, 1, .03f), .05f);
            Assert.AreEqual(0, MoveFeel.Raise);
            Assert.AreEqual(MoveFeel.Seconds, Reach(null, () => MoveFeel.Quiet, 0, .03f), .05f);
            Assert.AreEqual(1, MoveFeel.Light); Assert.AreEqual(1, MoveFeel.Lamps);
        }

        [Test] public void Fewer_flashes_makes_it_slower()
        {
            Settings.FewerFlashes = true;
            foreach (var move in new[] { NightMove.Raise, NightMove.Quiet })
            {
                float Now() => move == NightMove.Raise ? MoveFeel.Raise : MoveFeel.Quiet;
                Assert.AreEqual(MoveFeel.Soft, Reach(move, Now, 1, .015f), .05f);
                Assert.AreEqual(MoveFeel.Soft, Reach(null, Now, 0, .015f), .05f);
            }
            Assert.Greater(MoveFeel.Soft, MoveFeel.Seconds);
        }

        [Test] public void Nothing_goes_dark_or_silent()
        {
            Reach(NightMove.Quiet, () => MoveFeel.Quiet, 1, 1);
            foreach (ClosingSound s in System.Enum.GetValues(typeof(ClosingSound))) Assert.That(MoveFeel.Sound(s), Is.InRange(.5f, .8f), s.ToString());
            Assert.Greater(MoveFeel.Light, .8f, "ışık kapatmayla karışmaz"); Assert.That(MoveFeel.Lamps, Is.InRange(.5f, .8f));
            Assert.AreEqual(1, MoveFeel.Pitch("chips"));
            MoveFeel.Clear(); Reach(NightMove.Raise, () => MoveFeel.Raise, 1, 1);
            foreach (ClosingSound s in System.Enum.GetValues(typeof(ClosingSound))) Assert.AreEqual(1, MoveFeel.Sound(s));
            Assert.Greater(MoveFeel.Light, .8f); Assert.AreEqual(1, MoveFeel.Lamps);
        }

        [Test] public void The_feel_leaves_when_the_lights_are_cut()
        {
            Reach(NightMove.Raise, () => MoveFeel.Raise, 1, 1);
            for (int i = 0; i < 15; i++) MoveFeel.Step(NightMove.Raise, true, .02f);
            Assert.AreEqual(0, MoveFeel.Raise); Assert.AreEqual(0, TablePools.Count);
        }

        [Test] public void Only_chips_and_the_ball_sound_deeper()
        {
            var table = Put("roulette", 1, 0, 0); var heard = new List<(string sound, float loud, float pitch)>();
            var ears = new TableSounds { near = _ => 1, close = (s, _, loud, pitch) => heard.Add((s, loud, pitch)) };
            ears.Step(world.items.Values);
            void Say() { heard.Clear(); foreach (var s in new[] { "chips", "wheel" }) table.Bets.Sounded(s, 1); }
            Say(); var before = heard.ToList();
            Reach(NightMove.Raise, () => MoveFeel.Raise, 1, 1); Say();
            Assert.Less(heard[0].pitch, before[0].pitch); Assert.Greater(heard[0].loud, before[0].loud);
            Assert.AreEqual(before[1], heard[1], "çarkın sesi aynı");
            Assert.IsTrue(MoveFeel.IsDeep("hop"));
            MoveFeel.Clear(); Reach(NightMove.Quiet, () => MoveFeel.Quiet, 1, 1); Say();
            for (int i = 0; i < 2; i++) { Assert.Less(heard[i].loud, before[i].loud); Assert.AreEqual(1, heard[i].pitch); }
        }

        [Test] public void The_warm_light_falls_on_the_tables_only()
        {
            Put("hilo", 1, -3, 2); Put("roulette", 2, 3, 2); Put("slot", 3, 0, -4); Put("hilo", 4, -3, -3);
            staff.Assign(staff.All[0], 1); staff.Assign(staff.ForceHire(Role.Dealer), 2); // dördüncünün krupiyesi yok, masa kapalı
            MoveFeel.Step(NightMove.Raise, false, .5f);
            Assert.AreEqual(2, TablePools.Count); Assert.That(TablePools.Alpha, Is.InRange(.001f, TablePools.Strong));
            Assert.AreEqual(0, world.GetComponentsInChildren<TablePools>().Sum(p => p.GetComponentsInChildren<Light>().Length), "yeni ışık kaynağı yok");
            Reach(NightMove.Raise, () => MoveFeel.Raise, 1, 1); Assert.AreEqual(TablePools.Strong, TablePools.Alpha, .0001f);
            Reach(null, () => MoveFeel.Raise, 0, 1); MoveFeel.Step(null, false, .1f); Assert.AreEqual(0, TablePools.Count);
        }

        // ---------- ikram ----------
        [TestCase(Act.Idle)] [TestCase(Act.PlayTable)] [TestCase(Act.Drink)] public void The_glass_goes_up_and_comes_down(Act act)
        {
            var b = new GameObject("Guest").AddComponent<PersonBody>(); b.transform.SetParent(crowd.transform); b.Init(Casino.Look.For(Role.Guest));
            b.act = act; b.GiveGlass(5); b.PoseAt(0); float low = b.GlassAt.y;
            Assert.IsTrue(b.Toast(1)); b.Advance(PersonBody.ToastSeconds / 2); b.PoseAt(0);
            Assert.IsTrue(b.GlassShown); Assert.Greater(b.GlassAt.y, low + .08f, "bardak kalktı");
            b.Advance(PersonBody.ToastSeconds); b.PoseAt(0); Assert.AreEqual(Gesture.None, b.Doing); Assert.AreEqual(low, b.GlassAt.y, .03f, "indi");
            Assert.That(PersonBody.ToastSeconds, Is.InRange(1, 2));
            b.Play(Gesture.Take, 1); Assert.IsFalse(b.Toast(1), "bardak alırken araya girmez");
        }

        void Open(bool waiter)
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Crowd.Gone Destroy hata yazar
            Put("hilo", 1, -1.5f, 2.2f); Put("hilo", 2, 2.5f, 2.2f); staff.Assign(staff.All[0], 1);
            if (waiter) Assert.IsNotNull(staff.ForceHire(Role.Waiter));
            StaffFloor.Sync(true); g.Set(Stat.Cash, 9000, "test");
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 800 && Guests.Count < 4; i++) Frame();
            Assert.GreaterOrEqual(Guests.Count, 4);
        }

        [Test] public void Without_a_waiter_everyone_lifts_their_own_glass()
        {
            Open(false); var inside = Guests.Where(a => !a.wantsOut).ToList();
            Assert.IsTrue(moves.Use(NightMove.Round), moves.WhyNot(NightMove.Round));
            var lifted = new HashSet<Agent>();
            for (int i = 0; i < 30; i++) { Frame(); foreach (var a in Guests) if (a.body.Doing == Gesture.Toast) { lifted.Add(a); Assert.IsTrue(a.body.HasGlass); } }
            Assert.GreaterOrEqual(lifted.Count, inside.Count(a => a && !a.wantsOut) - 1);
            for (int i = 0; i < 40; i++) Frame();
            Assert.IsFalse(Guests.Any(a => a.body.Doing == Gesture.Toast), "bir kez kaldırır");
        }

        [Test] public void The_waiter_hands_glasses_from_the_tray_and_stays_free_for_orders()
        {
            Open(true); var waiter = crowd.all.Single(a => a.role == Role.Waiter);
            Assert.AreEqual(PersonBody.FullTray, waiter.body.TrayGlasses);
            Assert.IsTrue(moves.Use(NightMove.Round), moves.WhyNot(NightMove.Round));
            bool gave = false; int least = PersonBody.FullTray;
            for (int i = 0; i < 400; i++)
            {
                Frame(); gave |= waiter.body.Doing == Gesture.Give; least = Mathf.Min(least, waiter.body.TrayGlasses);
                Assert.IsFalse(StaffFloor.IsBusy(waiter), "ikram garsonu meşgul saymaz");
            }
            Assert.IsTrue(gave, "tepsiden verdi"); Assert.Less(least, PersonBody.FullTray);
            Assert.AreEqual(0, StaffFloor.ActiveDrinkOrders);
        }

        [Test] public void A_real_order_comes_before_the_round()
        {
            Open(true); var waiter = crowd.all.Single(a => a.role == Role.Waiter);
            Assert.IsTrue(moves.Use(NightMove.Round)); for (int i = 0; i < 4; i++) Frame();
            var guest = shift.Sim.Inside.First(x => floor.BodyOf(x) is { } a && a && !a.wantsOut); int served = 0;
            Assert.IsTrue(StaffFloor.OrderDrink(guest, 10, () => served++));
            Assert.IsTrue(StaffFloor.IsServingDrink(waiter));
            for (int i = 0; i < 800 && StaffFloor.IsServingDrink(waiter); i++) Frame(false);
            Assert.AreEqual(1, served);
        }

        [Test] public void The_glass_already_on_its_way_counts_as_the_round()
        {
            Open(true); var waiter = crowd.all.Single(a => a.role == Role.Waiter);
            var guest = shift.Sim.Inside.First(x => floor.BodyOf(x) is { } b && b && !b.wantsOut && (b.Pos2 - waiter.Pos).magnitude < 6); var a = floor.BodyOf(guest);
            bool served = false; Assert.IsTrue(StaffFloor.OrderDrink(guest, 10, () => served = true));
            Assert.IsTrue(moves.Use(NightMove.Round));
            for (int i = 0; i < 800 && !served; i++) { Frame(false); if (!served) Assert.AreNotEqual(Gesture.Toast, a.body.Doing, "bardağı gelmeden kaldırmaz"); }
            Assert.IsTrue(served); Assert.AreEqual(Gesture.Toast, a.body.Doing);
        }

        /// Salonu olan ve olmayan gece aynı hamlelerle aynı parayı ve ısıyı verir.
        [Test] public void The_night_counts_the_same_with_and_without_the_hall()
        {
            LogAssert.ignoreFailingMessages = true;
            (List<int> gains, float cash, float heat) Night(bool hall)
            {
                Game.Close(); crowd.Clear(); MoveFeel.Clear();
                var s = new NightShift(); var m = new NightMoves();
                var game = Make.Map(hall ? new GameSystem[] { s, m, new NightFloor() } : new GameSystem[] { s, m });
                game.MoveIn(Make.Room(), 0); (game.Core.seed, game.Core.night) = (9, 2);
                var d = Catalog.Get("hilo").NewData(); d.id = 1; game.Venue.hall.items.Add(d);
                game.Set(Stat.Cash, 5000, "test"); game.Set(Stat.Heat, 40, "test");
                var list = new List<int>(); game.OpenNight(); s.Sim.Played += (_, _, gain) => list.Add(gain);
                bool round = false, raise = false, quiet = false;
                for (int i = 0; i < 4000 && game.Phase is Phase.Night or Phase.Closing; i++)
                {
                    game.Tick(.05f);
                    if (hall) MoveFeel.Step(m.Running, game.LightsOff, .05f);
                    if (game.Clock > 10) round |= !round && m.Use(NightMove.Round);
                    if (game.Clock > 12) raise |= !raise && m.Use(NightMove.Raise);
                    if (game.Clock > 30) quiet |= !quiet && m.Use(NightMove.Quiet);
                }
                Assert.IsTrue(round && raise && quiet, "üç hamle de yapıldı");
                return (list, game.Cash, game.Get(Stat.Heat));
            }
            var plain = Night(false); var full = Night(true);
            Assert.Greater(plain.gains.Count, 5); CollectionAssert.AreEqual(plain.gains, full.gains);
            Assert.AreEqual(plain.cash, full.cash); Assert.AreEqual(plain.heat, full.heat);
        }
    }
}
