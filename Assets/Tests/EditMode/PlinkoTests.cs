using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Casino.Tests
{
    /// Plinkonun hesabı ve topun yolu (#837): sonuç baştan bellidir, görünen yol o kutuya gider ve inandırıcıdır.
    public class PlinkoTests
    {
        static readonly HouseEdge.GameInfo Info = HouseEdge.Of("plinko");
        static IEnumerable<PlinkoRound> Every(int shakes = 6) { for (int path = 0; path < 128; path++) for (int s = 0; s < shakes; s++) yield return new PlinkoRound { path = path, shake = (s + .5f) / shakes, pays = 0 }; }

        [Test] public void The_boxes_pay_back_exactly_what_the_board_says()
        {
            double back = 0; int empty = 0;
            foreach (var r in Every(1)) { int pays = MachineGames.PlinkoPays[r.Box]; back += pays; if (pays == 0) empty++; }
            Assert.AreEqual(1 - MachineGames.PlinkoEdge, back / 128, 1e-7); Assert.AreEqual(MachineGames.PlinkoMiss, empty / 128.0, 1e-9);
            CollectionAssert.AreEqual(MachineGames.PlinkoPays, MachineGames.PlinkoPays.Reverse(), "iki yan aynı");
        }

        [Test] public void The_house_share_is_fixed()
        {
            Assert.AreEqual(1, Info.rules.Length); Assert.IsFalse(Info.machine, "geri ödeme düğmesi yok");
            var d = new ItemData { type = "plinko" }; foreach (int rule in new[] { 0, 1, 2, 92 }) { d.rule = rule; Assert.AreEqual(MachineGames.PlinkoEdge, HouseEdge.Edge(d)); }
            Assert.IsFalse(HouseEdge.NeedsDealer("plinko"));
        }

        [TestCase(0f)] [TestCase(-.3f)] [TestCase(-.1f)] [TestCase(.1f)] [TestCase(.35f)] public void The_night_can_shift_the_luck(float pull)
        {
            var dice = new Random(8); double back = 0; const int n = 200000; float edge = MachineGames.PlinkoEdge + pull;
            for (int i = 0; i < n; i++)
            {
                int gain = HouseEdge.Deal(Info, 20, edge, dice); var r = (PlinkoRound)MachineGames.Last;
                if (r.pays != MachineGames.PlinkoPays[r.Box] || gain != 20 - 20 * (int)r.pays) Assert.Fail($"kutu {r.Box} {r.pays} kat yazdı, {20 - gain} ödedi");
                back += r.pays;
            }
            Assert.AreEqual(1 - edge, back / n, .012);
        }

        [Test] public void Only_the_outer_boxes_are_a_big_win() { Assert.IsTrue(HouseEdge.Big("plinko", 10, 10 - 100)); Assert.IsFalse(HouseEdge.Big("plinko", 10, 10 - 40)); }

        // ---------- görünen top ----------
        [Test] public void The_ball_ends_in_the_box_that_was_paid()
        {
            foreach (var r in Every(PlinkoFall.Looks)) // görülebilecek bütün düşüşler
            {
                float end = PlinkoBoard.End(r); var at = PlinkoBoard.At(r, end + .8f);
                Assert.AreEqual(PlinkoBoard.BoxX(r.Box), at.x, .001f); Assert.AreEqual(PlinkoBoard.Landing, at.y, .002f);
                Assert.That(end, Is.InRange(1.9f, 2.8f)); Assert.Less(ScreenArt.Length(r), Info.pace * .8f, "en hızlı el gelmeden top yerine inmeli");
            }
        }

        [Test] public void The_ball_touches_pegs_but_never_goes_through_one()
        {
            const float dt = 1 / 240f; float half = PlinkoBoard.Boxes * PlinkoBoard.Gap / 2;
            foreach (var r in Every(3))
            {
                var was = PlinkoBoard.At(r, 0); int taps = 0; float end = PlinkoBoard.End(r);
                for (float t = 0; t < end + .3f; t += dt)
                {
                    var at = PlinkoBoard.At(r, t); Assert.Less((at - was).magnitude, .02f, "top sıçradı"); was = at;
                    Assert.Less(Mathf.Abs(at.x) + PlinkoBoard.Ball, half + .001f, "tahtadan çıktı");
                    for (int row = 0; row < PlinkoBoard.Rows; row++)
                    {
                        if (Mathf.Abs(at.y - PlinkoBoard.PegY(row)) > .1f) continue;
                        int n = row % 2 == 0 ? PlinkoBoard.Boxes - 1 : PlinkoBoard.Boxes;
                        for (int i = 0; i < n; i++)
                        {
                            float far = Vector2.Distance(at, new Vector2((i - (n - 1) / 2f) * PlinkoBoard.Gap, PlinkoBoard.PegY(row)));
                            if (far < PlinkoBoard.Ball + PlinkoBoard.Peg - .006f) Assert.Fail($"yol {r.path}, {t:0.00} sn: çivinin içinden geçti ({far:0.000})");
                        }
                    }
                    // kutuların arasındaki bölme
                    if (at.y < PlinkoBoard.Landing + .22f && at.y > PlinkoBoard.Landing) { float off = Mathf.Abs(at.x - PlinkoBoard.BoxX(r.Box)); Assert.Less(off, PlinkoBoard.Gap / 2 - PlinkoBoard.Ball + .012f, "bölmenin içinden geçti"); }
                    int now = PlinkoBoard.Taps(r, t); Assert.That(now - taps, Is.InRange(0, 1), "ses atladı"); taps = now;
                }
                Assert.That(taps, Is.InRange(5, 24)); Assert.AreEqual(PlinkoBoard.Taps(r), taps, "son ses kutunun dibi");
            }
        }

        /// Topun bu andaki yerinden en yakın çiviye, yan duvara ya da bölmeye boşluğu.
        static float Room(Vector2 at)
        {
            float room = PlinkoBoard.Boxes * PlinkoBoard.Gap / 2 - Mathf.Abs(at.x) - PlinkoBoard.Ball;
            for (int row = 0; row < PlinkoBoard.Rows; row++) for (int i = 0; i < PlinkoBoard.Pegs(row); i++) room = Mathf.Min(room, Vector2.Distance(at, new Vector2(PlinkoBoard.PegX(row, i), PlinkoBoard.PegY(row))) - PlinkoBoard.Ball - PlinkoBoard.Peg);
            for (int i = 1; i < PlinkoBoard.Boxes; i++) { float x = PlinkoBoard.BoxX(i) - PlinkoBoard.Gap / 2; room = Mathf.Min(room, Vector2.Distance(at, new Vector2(x, Mathf.Min(at.y, .67f))) - PlinkoBoard.Ball - .009f); }
            return room;
        }
        [Test] public void It_only_turns_where_it_touches_something()
        {
            foreach (var r in Every(3))
            {
                var fall = PlinkoFall.Of(r); int heard = 0;
                for (int i = 1; i < fall.legs.Count; i++)
                {
                    var l = fall.legs[i]; if (l.t >= fall.Floor) break; var at = PlinkoBoard.At(r, l.t);
                    Assert.Less(Mathf.Abs(Room(at)), .006f, $"yol {r.path}, {l.t:0.00} sn: havada yön değiştirdi");
                    if (l.hit) { heard++; Assert.AreEqual(heard, PlinkoBoard.Taps(r, l.t), "ses çarpmanın anında değil"); Assert.AreEqual(heard - 1, PlinkoBoard.Taps(r, l.t - .0005f)); }
                }
                Assert.AreEqual(PlinkoBoard.Taps(r) - 1, heard); Assert.AreEqual(heard + 1, PlinkoBoard.Taps(r, fall.Floor + .0005f), "kutunun dibi");
            }
        }
        [Test] public void Every_bounce_loses_speed_and_no_two_are_alike()
        {
            int grazed = 0, all = 0; float least = 9, most = 0;
            foreach (var r in Every(3))
            {
                var fall = PlinkoFall.Of(r);
                for (int i = 1; i < fall.legs.Count; i++)
                {
                    var was = fall.legs[i - 1]; var l = fall.legs[i]; if (l.t >= fall.Floor) break;
                    float end = Mathf.Sqrt(was.vx * was.vx + Mathf.Pow((PlinkoBoard.At(r, l.t - .0005f).y - PlinkoBoard.At(r, l.t - .0015f).y) / .001f, 2)), start = Mathf.Sqrt(l.vx * l.vx + l.vy * l.vy);
                    if (l.hit) { Assert.Less(start, end + .1f, "çarpınca hızlandı"); all++; if (start > end * .75f) grazed++; if (l.vy > 0) { float high = l.vy * l.vy / 20; least = Mathf.Min(least, high); most = Mathf.Max(most, high); } }
                }
            }
            Assert.Greater(grazed / (float)all, .08f, "hiç sıyırıp geçmiyor"); Assert.Greater(most - least, .04f, "bütün sekişler aynı boyda");
            TestContext.Out.WriteLine($"{all} çarpma, {grazed} sıyırma, sekiş {least:0.000}-{most:0.000} m");
        }
        [Test] public void It_hops_in_the_box_and_rolls_on_the_way()
        {
            foreach (var r in Every(2))
            {
                var fall = PlinkoFall.Of(r); float high = 0; for (float t = fall.Floor; t < fall.End; t += .01f) high = Mathf.Max(high, PlinkoBoard.At(r, t).y - PlinkoBoard.Landing);
                Assert.That(high, Is.InRange(.01f, .1f), "dipte sekmedi"); Assert.AreEqual(PlinkoBoard.Spin(r, fall.End + .5f), PlinkoBoard.Spin(r, fall.End + 1), .01f, "dururken dönüyor");
                float least = 0, most = 0; for (float t = 0; t < fall.End; t += .02f) { least = Mathf.Min(least, PlinkoBoard.Spin(r, t)); most = Mathf.Max(most, PlinkoBoard.Spin(r, t)); } Assert.Greater(most - least, 60, "top dönmüyor");
            }
        }
        [Test] public void The_same_hand_always_falls_the_same_way()
        {
            var made = (Dictionary<int, PlinkoFall>)typeof(PlinkoFall).GetField("made", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null); var r = new PlinkoRound { path = 91, shake = .42f };
            made.Clear(); var a = Enumerable.Range(0, 60).Select(i => PlinkoBoard.At(r, i * .05f)).ToList(); PlinkoBoard.At(new PlinkoRound { path = 12, shake = .7f }, 1); made.Clear();
            for (int i = 0; i < 60; i++) Assert.AreEqual(a[i], PlinkoBoard.At(r, i * .05f));
        }

        [Test] public void Two_balls_with_the_same_path_do_not_look_the_same()
        {
            var a = new PlinkoRound { path = 37, shake = .1f }; var b = new PlinkoRound { path = 37, shake = .8f }; float most = 0;
            for (float t = 0; t < 2.5f; t += .05f) most = Mathf.Max(most, (PlinkoBoard.At(a, t) - PlinkoBoard.At(b, t)).magnitude); Assert.Greater(most, .02f);
        }
    }

    /// Plinko dükkânda, gecede ve salonda.
    public class PlinkoHallTests
    {
        World oldWorld, world;
        [SetUp] public void Up() { Game.Close(); GameMode.OldMenu = false; oldWorld = World.I; world = World.I = new GameObject("TestWorld").AddComponent<World>(); world.data.room.w = 12; world.data.room.d = 10; world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform); }
        [TearDown] public void Down() { Object.DestroyImmediate(world.gameObject); World.I = oldWorld; Game.Close(); GameMode.OldMenu = false; }
        static ItemData D(float x = 0, float z = 0) { var d = Catalog.Get("plinko").NewData(); (d.x, d.z) = (x, z); return d; }

        [Test] public void It_opens_at_the_nightclub_and_old_modes_never_see_it()
        {
            var g = Make.Map(new ItemShop()); g.MoveIn(Make.Room(1), 0); Assert.IsTrue(GameMode.Locked(Catalog.Get("plinko"))); Game.Close();
            g = Make.Map(new ItemShop()); g.MoveIn(Make.Room(2), 0); Assert.IsFalse(GameMode.Locked(Catalog.Get("plinko"))); Assert.IsTrue(GameMode.InShop(Catalog.Get("plinko"))); Game.Close();
            GameMode.OldMenu = true; CollectionAssert.DoesNotContain(Catalog.All, Catalog.Get("plinko"));
        }

        [TestCase(0, 4, 0f)] [TestCase(5, 1, 90f)] [TestCase(-2, -4, 180f)] [TestCase(-5, 2.5f, 270f)] public void It_turns_to_the_nearest_wall_and_leans_on_it(float x, float z, float rot)
        {
            var d = D(x, z); d.rot = 45; world.ClampToRoom(d); Assert.AreEqual(rot, d.rot); Assert.IsTrue(world.CanPlace(d, out var why), why);
            var box = PlacedItem.FootprintOf(d, Catalog.Build(d)); float gap = rot switch { 0 => 5 - box.c.y - box.Extents.y, 90 => 6 - box.c.x - box.Extents.x, 180 => box.c.y - box.Extents.y + 5, _ => box.c.x - box.Extents.x + 6 };
            Assert.AreEqual(0, gap, .01f, "sırtı duvara değmiyor");
        }
        [Test] public void It_cannot_stand_in_the_middle_or_face_the_wall()
        {
            Assert.IsFalse(world.CanPlace(D(), out var why)); Assert.AreEqual("Put its back to a wall", why);
            var d = D(0, 4); world.ClampToRoom(d); d.rot = 180; Assert.IsFalse(world.CanPlace(d, out _), "yüzü duvara dönük");
            d.rot = 0; var p = world.Add(d); p.data.z = 1; Assert.IsTrue(world.CanPlace(p.data, out why, false), "duvar uzaklaştıysa yerinde kalır: " + why);
        }
        [Test] public void It_does_not_swallow_what_hangs_on_the_wall()
        {
            var clock = Catalog.Get("painting").NewData(); clock.host = -1; clock.u = 1; world.Add(clock);
            var d = D(1, 4); world.ClampToRoom(d); Assert.IsFalse(world.CanPlace(d, out var why)); Assert.AreEqual("Something hangs on this wall", why);
            d = D(-3, 4); world.ClampToRoom(d); Assert.IsTrue(world.CanPlace(d, out why), why);
        }
        [Test] public void It_goes_down_with_its_wall()
        {
            var ps = new[] { (0f, 4f), (5f, 0f), (0f, -4f), (-5f, 3f) }.Select(at => { var d = D(at.Item1, at.Item2); world.ClampToRoom(d); return world.Add(d); }).ToList(); world.RefreshWalls();
            foreach (var p in ps) Assert.AreEqual(world.WallHigh(WallBacked.WallOf(p.data)) ? 1 : WallBacked.Low, p.transform.localScale.y, .001f, p.data.rot + " derece");
            world.ToggleWalls(); foreach (var p in ps) Assert.AreEqual(WallBacked.Low, p.transform.localScale.y, .001f); world.ToggleWalls();
            float top = 0; foreach (var p in ps) top = Mathf.Max(top, p.transform.localScale.y); Assert.AreEqual(1, top, "arka duvardaki geri kalkmadı");
        }
        [Test] public void The_shop_finds_it_a_wall() { for (int i = 0; i < 4; i++) { var d = D(); Assert.IsTrue(ItemShop.FindSpot(world, d), i + ". duvar"); Assert.IsNull(WallBacked.WhyNot(world, d)); world.Add(d); } }

        [Test] public void One_guest_stands_beside_the_lever()
        {
            var p = world.Add(Spot()); Assert.AreEqual(1, p.seats.Count); Assert.AreEqual(SeatKind.Table, p.seats[0].spec.kind); Assert.AreEqual(0, p.seats[0].spec.height, "ayakta oynar");
            var knob = PlinkoBoard.KnobAt(0); Assert.Less(Vector2.Distance(new Vector2(knob.x, knob.z), new Vector2(PlinkoBoard.Stand.x, PlinkoBoard.Stand.z)), HandReach.Standing + .06f, "kola yetişemez");
            Assert.IsNotNull(p.Screen); Assert.IsNull(p.Bets);
        }
        ItemData Spot() { var d = D(); Assert.IsTrue(ItemShop.FindSpot(world, d)); return d; }

        [Test] public void The_ball_falls_while_someone_plays_and_goes_back_after()
        {
            var p = world.Add(Spot()); var ball = p.Screen.transform; var home = ball.localPosition; var lever = ball.parent.Find(PlinkoDrop.Lever); var bulbs = ball.parent.Find(PlinkoDrop.Bulbs); Assert.IsNotNull(lever); Assert.IsTrue(bulbs.gameObject.activeSelf);
            var win = (PlinkoRound)Machines.Sample(p.data, true, new Random(3)); p.Screen.Play(win); Assert.AreSame(win, p.Screen.Round);
            p.Screen.Step(.25f); Assert.Less(Mathf.DeltaAngle(0, lever.localEulerAngles.x), -40, "kol inmedi"); Assert.IsFalse(p.Screen.Told);
            p.Screen.Step(1); Assert.Less(ball.localPosition.y, home.y - .3f); Assert.Greater(ball.localPosition.y, PlinkoBoard.Landing + .2f);
            p.Screen.Step(PlinkoBoard.End(win) - 1.25f + .05f); Assert.IsTrue(p.Screen.Told); Assert.AreEqual(PlinkoBoard.BoxX(win.Box), ball.localPosition.x, .001f); Assert.IsTrue(ball.parent.Find(PlinkoDrop.Lit).gameObject.activeSelf, "kazanan kutu yanmadı");
            for (int i = 0; i < 80 && p.Screen.Round != null; i++) p.Screen.Step(.05f);
            Assert.IsNull(p.Screen.Round); Assert.Less((ball.localPosition - home).magnitude, .001f); Assert.IsFalse(ball.parent.Find(PlinkoDrop.Lit).gameObject.activeSelf);
        }
        [Test] public void A_broken_board_goes_dark()
        {
            var p = world.Add(Spot()); var ball = p.Screen.transform; var home = ball.localPosition; var bulbs = ball.parent.Find(PlinkoDrop.Bulbs).gameObject; var r = Machines.Sample(p.data, true, new Random(1));
            p.Screen.Play(r); p.Screen.Step(1); p.Screen.On = false; Assert.IsFalse(bulbs.activeSelf); Assert.Less((ball.localPosition - home).magnitude, .001f); p.Screen.Play(r); Assert.IsNull(p.Screen.Round);
            p.Screen.On = true; Assert.IsTrue(bulbs.activeSelf);
        }

        /// Şans düzeltmesiyle bir gecede kasada kalan pay, ve öteki makinelerle yan yana gecelik kazancı.
        [Test] public void A_night_earns_about_as_much_as_the_other_machines()
        {
            var take = new Dictionary<string, double>();
            foreach (var key in new[] { "rocket", "mines", "plinko" })
            {
                double sum = 0, bets = 0; int nights = key == "plinko" ? 2000 : 400; float edge = HouseEdge.Edge(new ItemData { type = key });
                for (int seed = 0; seed < nights; seed++) { var s = new NightSim(new NightPlan { seed = seed, guests = 9, tier = 2, tables = Enumerable.Range(0, 5).Select(i => new GameTable { id = i, type = key, edge = edge, seats = 1 }).ToList() }); s.Run(80); s.Close(); sum += s.Take; bets += s.Plan.tables.Sum(t => t.bets); }
                take[key] = sum / nights / 5; TestContext.Out.WriteLine($"{key}: panelde {edge:0.0000}, gecede {sum / bets:0.0000}, makine başına ${take[key]:0}");
                if (key == "plinko") Assert.That(sum / bets, Is.InRange(edge - .012, edge + .012));
            }
            Assert.That(take["plinko"], Is.InRange(take["mines"] * .8, take["rocket"] * 1.4));
        }

        [Test] public void The_night_puts_it_in_the_till_and_the_report()
        {
            var g = Make.Map(new NightShift(), new Machines()); g.MoveIn(Make.Room(2), 0); g.Add(Stat.Cash, 9000, "x"); for (int i = 0; i < 3; i++) { var d = D(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); }
            int before = g.Cash; Make.PlayNight(g); var sim = g.Find<NightShift>().Sim; Assert.AreEqual(sim.Take, g.Cash - before); Assert.Greater(sim.Plan.tables.Sum(t => t.hands), 20);
            Assert.AreEqual(sim.Take, g.Report.lines.Where(l => l.stat == Stat.Cash && l.why == "Plinko").Sum(l => l.amount), .5f);
        }
    }
}
