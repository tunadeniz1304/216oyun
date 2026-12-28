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

        [Test] public void The_coins_still_fly() { var s = WinSpark.Show(Vector3.zero); Assert.IsTrue(s.On); Assert.AreEqual(WinSpark.Most, WinSpark.Flying); }
    }
}
