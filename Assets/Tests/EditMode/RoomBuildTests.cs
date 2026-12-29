using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// #992: yeni oda o gece yapılır, ertesi sabah açılır.
    public class RoomBuildTests
    {
        Game g;
        GameObject go;
        Rooms Shop => g.Find<Rooms>();
        LayoutData Hall => g.Venue.hall;
        [TearDown] public void Down() { if (go) Object.DestroyImmediate(go); Game.Close(); }

        /// 2. mekân, bir odası açık, ilk gece geçmiş.
        void Open(int tier = 2, bool first = true)
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(992);
            g.MoveIn(VenueDefs.Of(1).Make(), 0); Night();
            if (tier > 1) Assert.IsNull(g.Find<Moving>().Jump(tier));
            g.Set(Stat.Cash, 500000, "test");
            if (first) Buy(RoomKind.Toilet);
        }
        void Night() { g.Set(Stat.Heat, 0, "test"); g.SkipNight(); g.NextDay(); g.Set(Stat.Cash, 500000, "test"); }
        void Buy(RoomKind kind)
        {
            if (kind == RoomKind.Toilet) Hall.works.Add(nameof(RenovationKind.Water));
            Assert.IsNull(Shop.WhyNot(Rooms.Def(kind)), kind.ToString()); Assert.IsTrue(Shop.Buy(Rooms.Def(kind)));
        }
        RoomZone Zone(RoomKind kind) => Hall.rooms.Find(z => z.Is(kind));
        ItemData Put(string type, RoomKind kind) { var d = Catalog.Get(type).NewData(); var z = Zone(kind); (d.id, d.x, d.z) = (Hall.nextId++, z.x, z.z); Hall.items.Add(d); return d; }

        [Test] public void The_first_room_does_not_wait_and_the_next_one_does()
        {
            Open();
            Assert.IsFalse(Rooms.Unfinished(RoomKind.Toilet)); Assert.IsTrue(Rooms.Ready(RoomKind.Toilet));
            Buy(RoomKind.Bar);
            Assert.IsTrue(Rooms.Has(RoomKind.Bar)); Assert.IsTrue(Rooms.Unfinished(RoomKind.Bar)); Assert.IsFalse(Rooms.Ready(RoomKind.Bar));
            Assert.AreEqual("Already yours", Shop.WhyNot(Rooms.Def(RoomKind.Bar)));
            Night();
            Assert.IsTrue(Rooms.Ready(RoomKind.Bar), "atlanan geceden sonra sabah açık");
        }

        [Test] public void Nothing_waits_on_the_first_night()
        {
            g = Game.Open(new Rooms()); g.NewGame(); g.MoveIn(VenueDefs.Of(2).Make(), 0); g.Set(Stat.Cash, 500000, "test");
            Assert.AreEqual(1, g.Night);
            Assert.IsTrue(Shop.Buy(Rooms.Def(RoomKind.Bar))); Assert.IsTrue(Shop.Buy(Rooms.Def(RoomKind.Vault)));
            Assert.IsTrue(Hall.rooms.TrueForAll(z => !Rooms.Unfinished(z)));
        }

        /// Kahvehane tarafı salonun giriş yolu, mekânların ön yüzü ise oda değildir.
        [Test] public void The_front_never_waits([Values(1, 2, 3)] int tier)
        {
            Open(tier, false); var front = Rooms.Def(RoomKind.Front);
            Assert.IsFalse(Shop.Waits(front)); Assert.IsTrue(Shop.Buy(front)); Assert.IsTrue(Rooms.Ready(RoomKind.Front));
        }

        [Test] public void That_night_nothing_in_it_works()
        {
            Open(3); float vips = g.Value(VipRoom.Guests);
            Buy(RoomKind.Vip); Buy(RoomKind.Vault); Buy(RoomKind.SecretEntrance); Buy(RoomKind.Bar);
            var bar = Put("bar", RoomKind.Bar);
            Assert.AreEqual(Rooms.OpensLater, g.OutOfUse(bar));
            Assert.AreEqual(vips, g.Value(VipRoom.Guests)); Assert.IsFalse(g.Find<Police>().HasVault); Assert.IsFalse(g.Find<Police>().HasDoor);
            Assert.IsTrue(Rooms.IsShut(new Vector2(Zone(RoomKind.Bar).x, Zone(RoomKind.Bar).z)));
            Night();
            Assert.AreNotEqual(Rooms.OpensLater, g.OutOfUse(bar));
            Assert.Greater(g.Value(VipRoom.Guests), vips); Assert.IsTrue(g.Find<Police>().HasVault); Assert.IsTrue(g.Find<Police>().HasDoor);
            Assert.IsFalse(Rooms.IsShut(new Vector2(Zone(RoomKind.Bar).x, Zone(RoomKind.Bar).z)));
        }

        /// Kapı yalnız gece yürüyüşe kapanır: gündüz oda dizilirken engel yoktur.
        [Test] public void The_doorway_is_closed_only_at_night([Values(1, 2, 3)] int tier)
        {
            Open(tier); Buy(RoomKind.Bar);
            var z = Zone(RoomKind.Bar); var door = HallPlan.AtDoor(Hall, z, .2f);
            bool Shut() => HallPlan.Blocks(Hall).Any(b => b.Contains(door, 0));
            Assert.IsFalse(Shut());
            bool? night = null; g.PhaseChanged += () => { if (g.Phase == Phase.Night) night = Shut(); };
            Night();
            Assert.AreEqual(true, night);
            Assert.IsFalse(Shut());
        }

        [Test] public void The_save_keeps_the_morning_it_opens_and_an_old_room_stays_open()
        {
            Open(); Buy(RoomKind.Bar);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(Game.FindSystems()); g.Load(file);
            Assert.IsTrue(Rooms.Unfinished(RoomKind.Bar));
            Night();
            Assert.IsTrue(Rooms.Ready(RoomKind.Bar));
            Assert.IsFalse(Rooms.Unfinished(new RoomZone { room = nameof(RoomKind.Bar) }), "alanı olmayan eski kayıt");
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void Changing_sides_keeps_the_wait(int edge) =>
            Assert.AreEqual(7, HallPlan.Plain(HallPlan.Turned(new RoomZone { room = "Bar", w = 3, d = 4, opens = 7 }, edge)).opens);

        [Test] public void The_question_before_buying_says_so()
        {
            Open(); var r = Rooms.Def(RoomKind.Bar);
            Assert.IsTrue(Shop.Waits(r)); Assert.IsFalse(Shop.Press(r)); Assert.IsTrue(Shop.Asked(r));
            Assert.LessOrEqual(Rooms.OpensLater.Length, 24);
        }

        /// Güvenlik odası (#993) yapılırken masaya atanan fedai ekran başında sayılmaz, sabah sayılır.
        [Test] public void The_camera_desk_works_from_the_next_morning()
        {
            Open(); Buy(RoomKind.Security); var desk = Put(SecurityRoom.Desk, RoomKind.Security);
            var staff = g.Find<Staff>(); staff.Assign(staff.ForceHire(Role.Guard), desk.id);
            Assert.AreEqual(Rooms.OpensLater, g.OutOfUse(desk)); Assert.IsFalse(SecurityRoom.Manned(g)); Assert.AreEqual(1, SecurityRoom.Power(g), "yapılan oda kameraları etkilemez");
            Assert.AreEqual(Rooms.OpensLater, SecurityRoom.Missing(g), "kamera kilidi açılmaz"); Assert.AreEqual(Rooms.OpensLater, ItemShop.UnlockText(Catalog.Get(SecurityRoom.Camera)));
            Night();
            Assert.IsNull(g.OutOfUse(desk)); Assert.IsTrue(SecurityRoom.Manned(g)); Assert.IsNull(SecurityRoom.Missing(g));
        }

        /// #1163: kapalı oda kira ödetmez, açıldığı sabah kiraya girer.
        [Test] public void A_room_being_built_pays_no_rent([Values(1, 2, 3)] int tier)
        {
            Open(tier); int before = Rooms.Rent, due = g.Find<Costs>().RentDue;
            Buy(RoomKind.Bar); int own = Rooms.RentOf(Zone(RoomKind.Bar), tier); Assert.Greater(own, 0);
            Assert.AreEqual((before, due), (Rooms.Rent, g.Find<Costs>().RentDue));
            int paid = 0; g.Changed += (stat, amount, why) => { if (stat == Stat.Cash && why == "Rent") paid += (int)amount; };
            Night();
            Assert.AreEqual(-due, paid, "o gece kesilen kira"); Assert.AreEqual(before + own, Rooms.Rent);
        }

        [Test] public void A_vault_or_a_stage_being_built_changes_nothing()
        {
            Open(3); Buy(RoomKind.Vault); var staff = g.Find<Staff>();
            Assert.AreEqual(0, g.Value(Staff.SafeRoom)); Assert.AreEqual(Rooms.OpensLater, staff.WhyLocked(Role.Accountant));
            Buy(RoomKind.Stage); var mic = Catalog.Get("karaoke").NewData(); bool Blocked() => g.Systems.Any(s => s.OutOfUse(mic) == "Stage is here");
            Assert.IsFalse(Blocked(), "sahne yapılırken karaoke çalışır");
            Night();
            Assert.AreEqual(1, g.Value(Staff.SafeRoom)); Assert.IsNull(staff.WhyLocked(Role.Accountant)); Assert.IsTrue(Blocked());
        }

        [Test] public void The_message_says_when_it_opens_and_where_to_go_next()
        {
            Open(); Assert.AreEqual("The toilet is ready. Open Items and place a sink or a WC in it.", Rooms.Bought(Rooms.Def(RoomKind.Toilet)));
            Buy(RoomKind.Vault); Assert.AreEqual("The vault is being built and opens tomorrow morning.", Rooms.Bought(Rooms.Def(RoomKind.Vault)));
            Put("wc", RoomKind.Toilet); Assert.AreEqual("The toilet is ready. Place a sink or a WC in it.", Rooms.Bought(Rooms.Def(RoomKind.Toilet)));
        }

        /// Perde ve iskele kapının önündeki boş yere sığar, eşyaya değmez.
        [Test] public void Curtain_and_scaffold_stay_in_front_of_the_door()
        {
            var k = new MeshKit(); Shapes.WorkCurtain(k, HallPlan.Doorway); Shapes.WorkScaffold(k, HallPlan.Doorway);
            go = Mats.Spawn("test", k, null); var b = go.GetComponent<MeshFilter>().sharedMesh.bounds;
            Assert.GreaterOrEqual(b.min.z, 0); Assert.LessOrEqual(b.max.z, .6f); Assert.LessOrEqual(b.extents.x, HallPlan.Doorway / 2 + .1f); Assert.Less(b.max.y, World.WallH);
        }
    }
}
