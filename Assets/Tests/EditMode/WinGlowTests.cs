using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Büyük kazançta kazanan masanın altın ışığı (#819).
    public class WinGlowTests
    {
        World world, old; bool calm, fewer;

        [SetUp] public void Up()
        {
            old = World.I; (calm, fewer) = (Settings.FewerFlashes, Effects.Fewer); Settings.FewerFlashes = Effects.Fewer = false;
            world = new GameObject("World").AddComponent<World>(); World.I = world; world.data = new LayoutData { room = new RoomData { w = 14, d = 12 } };
        }
        [TearDown] public void Down()
        {
            WinSpark.HideAll(); (Settings.FewerFlashes, Effects.Fewer) = (calm, fewer);
            foreach (var g in Object.FindObjectsByType<WinGlow>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(g.gameObject);
            Object.DestroyImmediate(world.gameObject); World.I = old; Game.Close();
        }

        PlacedItem Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData(); (d.id, d.x, d.z) = (world.data.nextId++, x, z); world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform, false); p.Set(d, new Vector3(x, 0, z), Quaternion.identity, false); world.items[d.id] = p;
            return p;
        }
        static Seat Place(PlacedItem p) => p.seats.First(s => s.spec.kind is SeatKind.Table or SeatKind.Slot);

        [Test] public void It_opens_and_fades_softly_in_about_a_second()
        {
            var t = Put("roulette", 0, 0); Assert.IsTrue(WinGlow.Show(Place(t))); Assert.AreSame(t, WinGlow.Table);
            float last = WinGlow.Alpha, most = 0, passed = 0; Assert.AreEqual(0, last, .001f, "birden parlamaz");
            const float dt = .02f; int turns = 0; bool rising = true;
            while (WinGlow.On)
            {
                WinGlow.Now.Step(dt); passed += dt; float now = WinGlow.Alpha;
                Assert.Less(Mathf.Abs(now - last), .06f, "çakma yok");
                if (rising && now < last - .0001f) { rising = false; turns++; } else if (!rising && now > last + .0001f) turns++;
                (last, most) = (now, Mathf.Max(most, now));
            }
            Assert.That(passed, Is.InRange(.9f, 1.3f)); Assert.AreEqual(1, turns, "bir kez açılır, bir kez söner"); Assert.Greater(most, .25f); Assert.IsNull(WinGlow.Table);
        }

        [Test] public void Pause_holds_it() { WinGlow.Show(Place(Put("hilo", 0, 0))); WinGlow.Now.Step(.2f); float a = WinGlow.Alpha; WinGlow.Now.Step(0); Assert.AreEqual(a, WinGlow.Alpha); }

        [Test] public void Wins_at_the_same_time_do_not_pile_up()
        {
            var a = Put("roulette", -4, 0); var b = Put("hilo", 4, 0); WinGlow.Show(Place(a)); WinGlow.Now.Step(.4f); float lit = WinGlow.Alpha;
            Assert.IsFalse(WinGlow.Show(Place(b))); Assert.IsFalse(WinGlow.Show(Place(a))); Assert.AreSame(a, WinGlow.Table); Assert.AreEqual(lit, WinGlow.Alpha, "yeniden başlamaz");
            Assert.AreEqual(1, Object.FindObjectsByType<WinGlow>(FindObjectsSortMode.None).Length);
            WinGlow.Now.Step(WinGlow.Seconds); Assert.IsTrue(WinGlow.Show(Place(b)), "sönünce sıradaki yanar"); Assert.AreSame(b, WinGlow.Table);
        }

        [Test] public void Fewer_flashes_makes_it_fainter()
        {
            var seat = Place(Put("roulette", 0, 0)); WinGlow.Show(seat); WinGlow.Now.Step(WinGlow.Open); float full = WinGlow.Alpha;
            Settings.FewerFlashes = true; Assert.AreEqual(full * WinGlow.Soft, WinGlow.Alpha, .001f); Assert.Greater(WinGlow.Alpha, 0);
            Settings.FewerFlashes = false; Effects.Fewer = true; Assert.Less(WinGlow.Alpha, full);
        }

        [Test] public void Tiers_get_brighter_and_only_a_record_spills_on_the_floor()
        {
            var seat = Place(Put("roulette", 0, 0)); float last = 0;
            foreach (WinTier tier in System.Enum.GetValues(typeof(WinTier)))
            {
                Assert.IsTrue(WinGlow.Show(seat, tier)); WinGlow.Now.Step(WinGlow.Open); Assert.Greater(WinGlow.Alpha, last); last = WinGlow.Alpha;
                Assert.AreEqual(tier == WinTier.Record ? 2 : 1, WinGlow.Now.GetComponentsInChildren<MeshRenderer>().Length); WinGlow.Hide();
            }
        }

        /// Işık masanın kendisinde ve hemen çevresindedir: yandaki masaya ulaşmaz, salonun dışına taşmaz.
        [Test] public void Only_the_winners_table_is_lit()
        {
            foreach (var type in new[] { "roulette", "blackjack", "poker", "hilo", "barbut" })
            {
                var t = Put(type, 5, 4); WinGlow.Show(Place(t), WinTier.Record); var foot = t.Footprint; var hall = HallPlan.At(world.data, foot.c);
                foreach (var r in WinGlow.Now.GetComponentsInChildren<MeshRenderer>())
                {
                    var b = r.bounds; Assert.Less(Mathf.Abs(b.center.x - foot.c.x), 1, type); Assert.Less(b.extents.x, foot.Extents.x + 1, type); Assert.Less(b.extents.z, foot.Extents.y + 1, type);
                    if (r.name == "Floor") Assert.IsTrue(b.min.x >= hall.xMin - .01f && b.max.x <= hall.xMax + .01f && b.max.z <= hall.yMax + .01f, type + ": ışık duvardan taştı");
                }
                WinGlow.Hide();
            }
        }

        [Test] public void In_a_row_of_machines_only_the_winners_machine_is_lit()
        {
            var bank = Put("slot", 0, 0); var seats = bank.seats.Where(s => s.spec.kind == SeatKind.Slot).ToList(); Assert.Greater(seats.Count, 1);
            Vector3 Lit(Seat s) { WinGlow.Hide(); WinGlow.Show(s); return WinGlow.Now.GetComponentsInChildren<MeshRenderer>().Single().bounds.center; }
            Assert.Greater((Lit(seats[0]) - Lit(seats[^1])).magnitude, .6f);
        }

        // ---------- slotta koşan ampuller (#1001) ----------
        /// Makinelerin canlı ekranı yalnız House Edge'dedir.
        PlacedItem Bank(float z) { if (!GameMode.HouseEdge) { GameMode.OldMenu = false; Make.Map(); } return Put("slot", 0, z); }
        static void Win(MachineScreen s, float pays)
        {
            var r = MachineGames.Reels(pays, new System.Random(3)); s.Play(r);
            for (float t = 0, end = ScreenArt.End(r) + .05f; t < end; t += .05f) s.Step(.05f);
        }
        static void Pass(PlacedItem bank, float seconds) { for (float t = 0; t < seconds; t += .05f) foreach (var s in bank.Screens) s.Step(.05f); }

        [Test] public void A_small_win_runs_only_on_its_own_machine()
        {
            var bank = Bank(0); var s = bank.Screens[1]; Win(s, 3); Pass(bank, .1f);
            CollectionAssert.AreEqual(new[] { s }, bank.Screens.Where(x => x.Running));
            var steps = new System.Collections.Generic.HashSet<int>(); int changes = 0, last = s.RunStep;
            for (float t = 0; t < 1; t += .05f) { Pass(bank, .05f); steps.Add(s.RunStep); if (s.RunStep != last) { changes++; Assert.AreEqual((last + 1) % 3, s.RunStep, "ışık sırayla ilerler"); last = s.RunStep; } }
            Assert.AreEqual(3, steps.Count); Assert.LessOrEqual(changes, 9, "bir ampul saniyede üçten çok yanmaz");
            Pass(bank, MachineScreen.SmallRun); Assert.IsFalse(bank.Screens.Any(x => x.Running), "sonunda söner");
        }

        [Test] public void A_big_win_runs_along_the_row_and_other_rows_stay_dark()
        {
            var bank = Bank(0); var other = Bank(4); Win(bank.Screens[0], 9);
            Pass(bank, .05f); Assert.IsTrue(bank.Screens[0].Running); Assert.IsFalse(bank.Screens[^1].Running, "sıradan sıraya geçer");
            Pass(bank, 1); Assert.IsTrue(bank.Screens.All(x => x.Running)); Assert.IsFalse(other.Screens.Any(x => x.Running));
            Pass(bank, MachineScreen.BigRun + 1); Assert.IsFalse(bank.Screens.Any(x => x.Running));
        }

        [Test] public void A_loss_and_a_dark_machine_stay_dark()
        {
            var bank = Bank(0); Win(bank.Screens[0], 0); Pass(bank, .5f); Assert.IsFalse(bank.Screens.Any(x => x.Running));
            Win(bank.Screens[1], 9); Pass(bank, .3f); bank.Screens[1].On = false; Assert.IsFalse(bank.Screens[1].Running, "bozulan makine söner");
        }

        [Test] public void Calm_settings_keep_the_bulbs_still([Values(true, false)] bool flashes)
        {
            if (flashes) Settings.FewerFlashes = true; else Effects.Fewer = true;
            var bank = Bank(0); var s = bank.Screens[0]; Win(s, 9);
            for (float t = 0; t < 1; t += .05f) { Pass(bank, .05f); Assert.IsTrue(s.Running); Assert.AreEqual(-1, s.RunStep, "koşmaz, sabit yanar"); Assert.AreEqual(1, bank.Screens.Count(x => x.Running), "yalnız kazananın makinesi"); }
        }

        [Test] public void The_light_stays_inside_the_machine()
        {
            foreach (bool low in new[] { true, false })
                for (int step = -1; step < 3; step++)
                {
                    var b = Shapes.SlotBulbs(low, step).mesh.bounds; Assert.Less(b.max.x, .3f); Assert.Greater(b.min.x, -.3f); Assert.Less(b.max.y, low ? 1.46f : 1.54f);
                }
            var bank = Bank(0); WinGlow.Show(bank.seats.First(s => s.spec.kind == SeatKind.Slot), WinTier.Record);
            Assert.LessOrEqual(WinGlow.Now.GetComponentsInChildren<MeshRenderer>().Single().transform.localScale.x, .4f);
        }

        [Test] public void The_coins_still_fly() { var s = WinSpark.Show(Vector3.zero); Assert.IsTrue(s.On); Assert.AreEqual(WinSpark.Most, WinSpark.Flying); }
    }
}
