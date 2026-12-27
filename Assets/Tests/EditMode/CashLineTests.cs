using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Kasiyerin işe alınması ve atanması, gişenin önündeki sıra, sahnenin önündeki yerler (#693).
    public class CashLineTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        StoryUI oldUI;
        Game g;
        Staff staff;
        CashLine line;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            StaffFloor.DropErrands();
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            Random.InitState(693);
        }
        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close();
            Sim.Hold = false;
            StaffFloor.DropErrands();
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        void Open(int tier, bool furnish = true)
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
            g = Game.Open(Game.FindSystems());
            g.NewGame(693);
            Assert.IsNull(g.Find<Moving>().Jump(tier));
            g.Set(Stat.Cash, 90000, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); }; // GameRunner.HallChanged
            (staff, line) = (g.Find<Staff>(), g.Find<CashLine>());
            if (furnish) Assert.AreEqual(0, tier == 2 ? ClubVenue.Furnish(g) : CasinoVenue.Furnish(g));
        }
        ItemData Desk(float x = 0, float z = 0)
        {
            var d = Catalog.Get("cashier").NewData();
            (d.x, d.z) = (x, z);
            Assert.IsTrue(world.CanPlace(d, out var why), why);
            world.Add(d);
            return world.data.items[^1];
        }
        PlacedItem DeskItem => world.items.Values.First(i => i.data.type == "cashier");

        /// Gece açılır, personel yerinde belirir.
        void Night()
        {
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            StaffFloor.Sync(true);
        }
        Agent Guest(Vector2 at, bool chips = true)
        {
            Assert.IsTrue(world.nav.Nearest(at, 3, out var p, world.nav.Region(crowd.DoorInside)));
            var a = new GameObject("Guest").AddComponent<Agent>();
            a.transform.SetParent(crowd.transform);
            a.Init(Role.Guest, p, true);
            crowd.all.Add(a);
            if (chips) a.KeepChips();
            a.SendOut();
            return a;
        }
        /// Yalnız insanlar yürür; gecenin hesabı durur.
        void Walk(float seconds, System.Action each = null)
        {
            for (float t = 0; t < seconds; t += .05f)
            {
                foreach (var a in crowd.all.ToArray()) if (a) { a.Step(.05f); a.body.Advance(.05f); }
                each?.Invoke();
            }
        }

        // ---------- işe alma ve atama ----------
        [Test] public void A_cashier_needs_a_desk_and_takes_a_free_window()
        {
            Open(2, false);
            Assert.AreEqual("Needs a cash desk", staff.WhyLocked(Role.Cashier));
            var desk = Desk();
            Assert.IsNull(staff.WhyLocked(Role.Cashier));
            Assert.AreEqual(2, Staff.Windows(desk));
            Assert.AreEqual(2, staff.EmptyWindows());
            int cash = g.Cash;
            var a = staff.Hire(Role.Cashier, 0);
            Assert.Less(g.Cash, cash, "bedava değil");
            Assert.Greater(a.wage, 0);
            Assert.AreEqual(desk.id, a.table, "hemen gişeye geçer");
            var b = staff.Hire(Role.Cashier, 0);
            Assert.AreEqual(desk.id, b.table);
            Assert.AreEqual("You have enough", staff.WhyLocked(Role.Cashier), "gişe kadar kasiyer");
        }

        [Test] public void Cashiers_are_moved_between_desks()
        {
            Open(3, false);
            var (one, two) = (Desk(-3, 0), Desk(3, 0));
            var all = Enumerable.Range(0, 4).Select(_ => staff.ForceHire(Role.Cashier)).ToList();
            for (int i = 0; i < 4; i++) all[i].skill = i + 1;
            Assert.AreEqual(4, staff.FillDesks());
            CollectionAssert.AreEqual(new[] { 2, 2 }, new[] { staff.CashiersOf(one.id).Count, staff.CashiersOf(two.id).Count });
            staff.Assign(all[3], one.id);
            Assert.AreEqual(2, staff.CashiersOf(one.id).Count, "gişeden çok kasiyer durmaz");
            Assert.AreEqual(0, all[0].table, "en az yetenekli yerini bırakır");
            Assert.AreEqual(1, staff.EmptyWindows());
            staff.Assign(all[3], 0);
            Assert.AreEqual(0, all[3].table);
            world.Remove(two.id);
            Assert.AreEqual(1, staff.EmptyWindows(), "satılan bankonun gişesi sayılmaz");
        }

        [Test] public void Only_a_cashier_at_a_desk_adds_comfort()
        {
            Open(2, false);
            float before = g.Value(Mod.Comfort);
            var w = staff.ForceHire(Role.Cashier);
            Assert.AreEqual(before, g.Value(Mod.Comfort), .001f);
            float desk = 0;
            var d = Desk();
            desk = g.Value(Mod.Comfort);
            staff.Assign(w, d.id);
            Assert.AreEqual(desk + (StaffTuning.CashierComfort + StaffTuning.PerSkill * w.skill) * Staff.Pace(w), g.Value(Mod.Comfort), .001f);
        }

        [Test] public void The_place_of_a_cashier_is_saved()
        {
            Open(2, false);
            var d = Desk();
            staff.Hire(Role.Cashier, 0);
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var again = Game.Open(Game.FindSystems());
            again.Load(f);
            Assert.AreEqual(1, again.Find<Staff>().CashiersOf(d.id).Count);
        }

        [Test] public void A_hall_without_a_desk_looks_for_no_cashier()
        {
            Open(2, false);
            g.SkipNight();
            Assert.IsFalse(staff.Data.pools.Exists(p => p.role == Role.Cashier.ToString()));
        }

        // ---------- gişe ----------
        [Test] public void The_guest_is_paid_at_the_window_and_then_leaves()
        {
            Open(3);
            Night();
            var a = Guest(DeskItem.Footprint.c + new Vector2(3, -.5f));
            Agent teller = null;
            bool notes = false, together = false;
            Walk(25, () =>
            {
                if (a && a.Using && a.seat.spec.kind == SeatKind.Stand) teller ??= CashLine.Teller(a.seat);
                if (!teller) return;
                teller.body.PoseAt(0);
                notes |= teller.body.NotesShown;
                together |= teller.body.Doing == Gesture.Pay && a && a.body.Doing == Gesture.Collect;
            });
            Assert.IsTrue(teller, "gişeye uğramadı");
            Assert.AreEqual(Role.Cashier, teller.role);
            Assert.IsTrue(notes && together, "kasiyer parayı uzatmadı");
            Assert.AreEqual((1, 0), (line.Served, line.Skipped));
            Assert.IsFalse(crowd.all.Contains(a), "sonra kapıdan çıkar");
        }

        [Test] public void Without_a_cashier_or_without_money_they_go_straight_out()
        {
            Open(3);
            var a = staff.All.Where(w => w.Role == Role.Cashier).ToList();
            Assert.AreEqual(2, a.Count, "hazır düzen kasiyeriyle gelir");
            Night();
            var broke = Guest(DeskItem.Footprint.c + new Vector2(3, -.5f), false);
            bool stood = false;
            Walk(15, () => stood |= broke && broke.Using);
            Assert.IsFalse(stood);
            foreach (var w in a) staff.Fire(w);
            StaffFloor.Sync();
            Walk(1);
            var rich = Guest(DeskItem.Footprint.c + new Vector2(3, -.5f));
            Walk(15, () => stood |= rich && rich.Using);
            Assert.IsFalse(stood, "boş gişeye kimse gitmez");
            Assert.AreEqual(0, line.Served);
        }

        [Test] public void A_crowd_makes_one_short_line_and_nobody_stands_on_another()
        {
            Open(3);
            Night();
            var c = DeskItem.Footprint.c;
            var all = Enumerable.Range(0, 9).Select(i => Guest(c + new Vector2(2 + i % 3, -1.5f + i / 3))).ToList();
            int most = 0;
            float close = float.MaxValue;
            Walk(45, () =>
            {
                most = Mathf.Max(most, line.Waiting);
                var still = all.Where(a => a && a.HasChips && a.StateName == "Think" && a.body.act == Act.Look).ToList();
                foreach (var a in still) foreach (var b in still) if (a != b && line.Waiting > 1) close = Mathf.Min(close, Settled(a) && Settled(b) ? (a.Pos - b.Pos).magnitude : close);
            });
            Assert.That(most, Is.InRange(2, CashLine.Longest));
            Assert.Greater(close, .45f, "sırada üst üste");
            Assert.GreaterOrEqual(line.Served, 2 + CashLine.Longest - 1, "sıradakiler de parasını aldı");
            Assert.AreEqual(9, line.Served + line.Skipped);
            Assert.IsTrue(all.TrueForAll(a => !crowd.all.Contains(a)), "herkes çıktı");
        }
        bool Settled(Agent a) => CashLine.SpotsOf(DeskItem).Exists(p => (p - a.Pos).sqrMagnitude < .04f);

        [Test] public void Closing_time_breaks_up_the_line()
        {
            Open(3);
            Night();
            g.RoomEmpty = () => false; // kapanış sürsün
            var c = DeskItem.Footprint.c;
            for (int i = 0; i < 8; i++) Guest(c + new Vector2(2 + i % 3, -1 + i / 3));
            Walk(4);
            Assert.Greater(line.Waiting, 0);
            g.CloseEarly();
            Assert.AreEqual(Phase.Closing, g.Phase);
            Walk(1.5f);
            Assert.AreEqual(0, line.Waiting);
        }

        [Test] public void The_line_fits_the_ready_halls_and_turned_desks([Values(0f, 90f, 180f, 270f)] float rot)
        {
            Open(3, false);
            var d = Catalog.Get("cashier").NewData();
            (d.x, d.z, d.rot) = (2, 0, rot);
            Assert.IsTrue(world.CanPlace(d, out var why), why);
            world.Add(d);
            Check(CashLine.SpotsOf(DeskItem));
        }
        [Test] public void The_line_of_the_ready_casino_keeps_the_way_open()
        {
            Open(3);
            var spots = CashLine.SpotsOf(DeskItem);
            Check(spots);
            foreach (var z in world.data.rooms) foreach (var p in spots) Assert.IsFalse(HallPlan.Way(world.data, z).Contains(p, .05f), z.room);
        }
        void Check(List<Vector2> spots)
        {
            Assert.AreEqual(CashLine.Longest, spots.Count);
            foreach (var p in spots) Assert.IsTrue(world.nav.IsFree(p));
            for (int i = 0; i < spots.Count; i++) for (int j = 0; j < i; j++) Assert.GreaterOrEqual((spots[i] - spots[j]).magnitude, CashLine.Space - .03f);
            foreach (var s in DeskItem.seats.Where(s => s.spec.kind == SeatKind.Stand)) foreach (var p in spots) Assert.Greater((new Vector2(s.Pos.x, s.Pos.z) - p).magnitude, .5f, "gişedekine değmez");
        }

        // ---------- sahnenin önü ----------
        [Test] public void Everyone_in_front_of_the_stage_has_a_place_of_their_own()
        {
            Open(3);
            var zone = world.data.rooms.Find(z => z.Is(RoomKind.Stage));
            var spots = StageRoom.Spots(zone);
            Assert.GreaterOrEqual(spots.Count, 8);
            var room = StageRoom.Audience(zone);
            for (int i = 0; i < spots.Count; i++)
            {
                Assert.IsTrue(room.xMin - .01f <= spots[i].x && spots[i].x <= room.xMax + .01f && room.yMin - .01f <= spots[i].y && spots[i].y <= room.yMax + .01f, "seyirci alanında");
                for (int j = 0; j < i; j++) Assert.GreaterOrEqual((spots[i] - spots[j]).magnitude, StageRoom.SpotSpace - .01f);
            }
            Assert.GreaterOrEqual(spots.Count(p => world.nav.IsFree(p)), 8, "çoğuna yürünür");
            Assert.AreEqual(room.xMax, spots[0].x, .001f, "önler önce dolar");
        }

        /// Gezinen müşteri seyircilerin arasında durmaz: o yerler seyredenindir.
        [Test] public void Strollers_leave_the_front_of_the_stage_free()
        {
            Open(3);
            var zone = world.data.rooms.Find(z => z.Is(RoomKind.Stage));
            foreach (var p in StageRoom.Spots(zone)) Assert.IsTrue(StageRoom.InFront(world.data, p));
            Assert.IsFalse(StageRoom.InFront(world.data, crowd.DoorInside));
            Assert.IsFalse(StageRoom.InFront(world.data, new Vector2(zone.door, HallPlan.Of(zone).yMax + .5f)), "odanın kapısının dışı");
            var pick = typeof(NightFloor).GetMethod("FreeSpot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            for (int i = 0; i < 300; i++)
            {
                var args = new object[] { null };
                if ((bool)pick.Invoke(null, args)) Assert.IsFalse(StageRoom.InFront(world.data, (Vector2)args[0]));
            }
        }

        [Test] public void An_exact_place_is_reached_exactly()
        {
            Open(3);
            Night();
            // yol karenin ortasında bitseydi 14 santime kadar kayardı
            Agent a = null;
            foreach (var spot in StageRoom.Spots(world.data.rooms.Find(z => z.Is(RoomKind.Stage))).Where(p => world.nav.IsFree(p)).Take(6))
            {
                a = Guest(spot + new Vector2(-1, 1), false);
                a.wantsOut = false;
                a.brain = x => x.Halt(Act.Look, 60);
                Assert.IsTrue(a.GoExactly(spot, Act.Look, 60));
                Walk(8);
                Assert.Less((a.Pos - spot).magnitude, .07f, spot.ToString());
            }
            Assert.IsFalse(a.GoExactly(new Vector2(500, 500), Act.Look, 1), "yürünmeyen yere gitmez");
        }
    }
}
