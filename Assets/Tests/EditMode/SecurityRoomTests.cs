using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Güvenlik odası, kamera masası ve kameranın kilidi (#993), ekransız.
    public class SecurityRoomTests
    {
        Game g; Staff staff; Rooms rooms;
        static ItemDef Camera => Catalog.Get("camera");
        static RoomDef Room => Rooms.Def(RoomKind.Security);

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Open(int tier = 2)
        {
            g = Game.Open(new GameSystem[] { staff = new Staff(), rooms = new Rooms(), new ItemShop(), new SecurityRoom(), new VenueStats() });
            g.NewGame();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, 90000, "test");
        }
        ItemData Put(string type, Vector2? at = null)
        {
            var d = Catalog.Get(type).NewData(); d.id = g.Venue.hall.nextId++;
            if (at is { } p) (d.x, d.z) = (p.x, p.y);
            if (type == "camera") d.host = -1;
            g.Venue.hall.items.Add(d);
            return d;
        }
        ItemData Desk() => Put(SecurityRoom.Desk, Rooms.Area(RoomKind.Security).Value.center);
        static string Lock => ItemShop.UnlockText(Camera);

        [TestCase(2)] [TestCase(3)] public void The_card_names_only_the_next_missing_thing(int tier)
        {
            Open(tier);
            Assert.IsTrue(GameMode.Locked(Camera)); Assert.AreEqual("Needs a security room", Lock); Assert.AreEqual(Lock, GameMode.LockReason(Camera)); Assert.IsTrue(ItemShop.Conditional(Camera));
            Assert.IsTrue(rooms.Buy(Room), rooms.WhyNot(Room)); Assert.AreEqual("Needs a camera desk", Lock);
            var desk = Desk(); Assert.AreEqual("Needs a bouncer at the desk", Lock);
            var guard = staff.ForceHire(Role.Guard); Assert.AreEqual("Needs a bouncer at the desk", Lock, "kapıdaki fedai yetmez");
            staff.Assign(guard, desk.id); Assert.IsNull(Lock); Assert.IsFalse(GameMode.Locked(Camera));
            staff.Fire(guard); Assert.AreEqual("Needs a bouncer at the desk", Lock);
        }

        [Test] public void The_first_venue_sells_no_camera_room_or_desk()
        {
            Open(1);
            Assert.IsTrue(GameMode.Locked(Camera)); Assert.AreEqual("Opens at venue 2", GameMode.LockReason(Camera));
            Assert.IsTrue(GameMode.Locked(Catalog.Get(SecurityRoom.Desk))); Assert.AreEqual("Opens at venue 2", rooms.WhyNot(Room));
        }

        [Test] public void The_desk_goes_only_in_the_security_room_and_only_once()
        {
            Open();
            Assert.AreEqual("Buy the security room first", Rooms.WhyNotHere(SecurityRoom.Desk, Vector2.zero));
            rooms.Buy(Room); var inside = Rooms.Area(RoomKind.Security).Value.center;
            Assert.AreEqual("This goes in the security room", Rooms.WhyNotHere(SecurityRoom.Desk, Vector2.zero)); Assert.IsNull(Rooms.WhyNotHere(SecurityRoom.Desk, inside));
            var desk = Desk();
            Assert.AreEqual("One camera desk is enough", SecurityRoom.WhyNoMore(g.Venue.hall, SecurityRoom.Desk, 0));
            Assert.IsNull(SecurityRoom.WhyNoMore(g.Venue.hall, SecurityRoom.Desk, desk.id), "duran masa taşınabilir");
            Assert.AreEqual("No games in the security room", Rooms.WhyNotHere("slot", inside));
        }

        [Test] public void Cameras_drop_to_half_power_when_the_guard_leaves()
        {
            Open(); rooms.Buy(Room); var desk = Desk(); Put("camera"); Put("camera");
            var guard = staff.ForceHire(Role.Guard); float door = g.Value(Mod.Security);
            Assert.AreEqual(SecurityRoom.HalfPower, Zones.Power(g)); float alone = RobberyEvent.Block(g);
            staff.Assign(guard, desk.id);
            Assert.AreEqual(1, Zones.Power(g)); Assert.AreEqual(door + 5, g.Value(Mod.Security), .001f, "iki kameranın 10 puanının yarısı geri gelir");
            float watched = g.Value(Mod.Security);
            staff.Fire(guard);
            Assert.AreEqual(SecurityRoom.HalfPower, Zones.Power(g)); Assert.Less(g.Value(Mod.Security), watched - 4.9f);
            // para yeri yokken çalışan her kamera sayılır: masa doluyken +%10, boşken +%5; masadaki fedai soyguncuya koşmaz
            Assert.AreEqual(PoliceNumbers.BlockBase + PoliceNumbers.BlockPerRoom / 2, RobberyEvent.Block(g), .001f);
            Assert.AreEqual(PoliceNumbers.BlockBase + PoliceNumbers.BlockPerRoom / 2 + PoliceNumbers.BlockPerGuard, alone, .001f);
        }

        [Test] public void Cameras_of_an_old_save_need_no_room()
        {
            foreach (int tier in new[] { 1, 2 })
            {
                Open(tier); float bare = g.Value(Mod.Security); var c = Put("camera");
                Assert.AreEqual(1, Zones.Power(g)); Assert.AreEqual(bare + 5, g.Value(Mod.Security), .001f); Assert.IsTrue(Zones.Sees(g, 0));
                StringAssert.DoesNotContain("Half power", Zones.Note(g, c)); Assert.AreEqual(RobberyEvent.CameraBonus, RobberyEvent.BonusLine(g, c));
                Game.Close();
            }
        }

        [Test] public void The_camera_panel_says_when_nobody_watches()
        {
            Open(); rooms.Buy(Room); var desk = Desk(); var c = Put("camera");
            StringAssert.EndsWith(SecurityRoom.Alone, Zones.Note(g, c)); CollectionAssert.Contains(ItemShop.Details(Catalog.Get("camera").NewData()), RobberyEvent.CameraShop); Assert.AreEqual(RobberyEvent.CameraHalf, RobberyEvent.BonusLine(g, c));
            staff.Assign(staff.ForceHire(Role.Guard), desk.id);
            StringAssert.DoesNotContain(SecurityRoom.Alone, Zones.Note(g, c)); CollectionAssert.Contains(ItemShop.Details(Catalog.Get("camera").NewData()), RobberyEvent.CameraBonus); Assert.AreEqual(RobberyEvent.CameraBonus, RobberyEvent.BonusLine(g, c));
        }

        [Test] public void The_guard_at_the_desk_is_not_at_the_door()
        {
            Open(); rooms.Buy(Room); var desk = Desk();
            var one = staff.ForceHire(Role.Guard); var two = staff.ForceHire(Role.Guard); Assert.AreEqual(2, staff.FloorGuards);
            staff.Assign(one, desk.id); Assert.AreEqual(1, staff.FloorGuards); Assert.IsTrue(staff.Watching(one));
            staff.Assign(two, desk.id); Assert.IsFalse(staff.Watching(one)); Assert.AreSame(two, staff.WatcherOf(desk.id)); Assert.AreEqual(1, staff.FloorGuards);
            Assert.IsTrue(staff.OnFloor(Role.Guard)); staff.Fire(one); Assert.IsFalse(staff.OnFloor(Role.Guard)); Assert.IsTrue(staff.Has(Role.Guard));
            g.Venue.hall.items.Remove(desk); Assert.IsFalse(staff.Watching(two), "masa satılınca salona döner"); Assert.AreEqual(1, staff.FloorGuards);
        }

        [Test] public void A_new_bouncer_takes_the_empty_desk()
        {
            Open(); rooms.Buy(Room); var desk = Desk();
            var first = staff.Hire(Role.Guard, 0); Assert.AreSame(first, staff.WatcherOf(desk.id));
            var second = staff.Hire(Role.Guard, 0); Assert.AreEqual(0, second.table); Assert.AreSame(first, staff.WatcherOf(desk.id));
        }

        [Test] public void The_guard_and_the_desk_survive_a_save()
        {
            Open(); rooms.Buy(Room); var desk = Desk(); staff.Assign(staff.ForceHire(Role.Guard), desk.id);
            string json = JsonUtility.ToJson(staff.Data); var back = JsonUtility.FromJson<Staff.Save>(json);
            Assert.AreEqual(desk.id, back.workers.Single(w => w.Role == Role.Guard).table);
            var hall = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(g.Venue.hall));
            Assert.IsTrue(hall.rooms.Exists(z => z.Is(RoomKind.Security))); Assert.IsTrue(hall.items.Exists(SecurityRoom.IsDesk));
        }

        [Test] public void The_screens_cover_six_different_parts_of_one_picture()
        {
            var m = SecurityScreens.Panes();
            try
            {
                Assert.AreEqual(24, m.vertexCount); Assert.AreEqual(6, m.uv.Where((_, i) => i % 4 == 0).Distinct().Count());
                foreach (var n in m.normals) Assert.Less(Vector3.Distance(n, Vector3.back), .01f);
                var desk = Catalog.Build(Catalog.Get(SecurityRoom.Desk).NewData());
                Assert.Less(m.bounds.max.y, desk.height); Assert.LessOrEqual(Mathf.Abs(m.bounds.max.x), .8f);
                Assert.AreEqual(1, desk.seats.Count(s => s.kind == SeatKind.Guard));
            }
            finally { Object.DestroyImmediate(m); }
        }
    }

    /// Fedai masasına yürür, oturur ve salondaki işlere gönderilmez.
    public class SecurityRoomFloorTests
    {
        World world, oldWorld; Crowd crowd, oldCrowd; StoryUI oldUI; Game g;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            Random.InitState(993);
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(2));
            g.Set(Stat.Cash, 40000, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); }; // GameRunner.HallChanged
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        void Run(float seconds) { for (float t = 0; t < seconds; t += .05f) foreach (var a in crowd.all.ToArray()) a.Step(.05f); }
        Agent Body(Worker w) => crowd.all.Single(a => a.worker == w && !a.wantsOut);

        [Test] public void The_four_steps_of_the_dev_menu_seat_a_guard_who_stays_there()
        {
            var s = g.Find<SecurityRoom>(); var staff = g.Find<Staff>();
            foreach (var step in new[] { SecurityRoom.NoRoom, SecurityRoom.NoDesk, SecurityRoom.NoGuard }) { Assert.AreEqual(step, SecurityRoom.Missing(g)); Assert.IsNull(s.NextStep(), step); }
            Assert.IsNull(SecurityRoom.Missing(g)); Assert.AreEqual("Nothing is missing", s.NextStep());
            Assert.AreEqual(RoomKind.Security, Rooms.At(HallPlan.Spot(world.data, SecurityRoom.DeskOf(g))));

            var guard = SecurityRoom.Watcher(g); StaffFloor.Sync(true); Run(60);
            var body = Body(guard); Assert.IsTrue(body.Using); Assert.AreEqual(SeatKind.Guard, body.seat.spec.kind); Assert.IsTrue(body.Seated);
            Assert.IsNull(StaffFloor.Nearest(Role.Guard, crowd.DoorInside), "masadaki fedai işe gönderilmez");
            var other = staff.ForceHire(Role.Guard); StaffFloor.Sync(true);
            Assert.AreSame(Body(other), StaffFloor.Nearest(Role.Guard, crowd.DoorInside));
            staff.Assign(guard, 0); StaffFloor.Sync(); Run(20); Assert.IsFalse(body.seat != null && body.seat.spec.kind == SeatKind.Guard, "masadan alınan salona döner");
        }
    }
}
