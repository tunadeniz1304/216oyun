using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// #781: Pist kapalı odalara konamaz; VIP müşteri VIP odada dans eder, kasa odasına kimse giremez.
    public class VipDanceAccessTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;
        Rooms rooms;
        NightShift shift;
        NightFloor floor;
        RoomVisits visits;

        [SetUp] public void Up()
        {
            Game.Close();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            rooms = new Rooms(); shift = new NightShift(); floor = new NightFloor(); visits = new RoomVisits();
            g = Game.Open(rooms, new VipRoom(), new Shop(), new Staff(), new ItemShop(), shift, floor, visits);
            g.NewGame();
            g.MoveIn(VenueDefs.Of(2).Make(), 0);
            g.Set(Stat.Cash, 60000, "test");
            world.Apply(g.Venue.hall, false);
        }

        [TearDown] public void Down()
        {
            Game.Close();
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        void Buy(params RoomKind[] kinds)
        {
            foreach (var k in kinds) Assert.IsTrue(k == RoomKind.SlotHall ? rooms.OpenOldSlotHall() : rooms.Buy(Rooms.Def(k)), k.ToString());
        }

        static ItemData DancePad(Vector2 at)
        {
            var d = Catalog.Get("dancepad").NewData();
            d.len = 2.4f; d.wid = 2.4f; (d.x, d.z) = (at.x, at.y);
            return d;
        }

        PlacedItem PutPad(Vector2 at) => world.Add(DancePad(at));

        PlacedItem Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.x, d.z) = (x, z);
            world.ClampToRoom(d);
            return world.Add(d);
        }

        static void Rest(Agent a) => a.Halt(Act.Idle, 1);

        static void Enter(Agent a)
        {
            for (int i = 0; i < 200 && a.StateName == "Enter"; i++) a.Step(.05f);
            Assert.AreNotEqual("Enter", a.StateName, "müşteri kapıdan içeri girmiş olmalı");
        }

        [Test] public void Dance_floor_cannot_be_placed_in_shut_rooms_but_fits_in_main_hall()
        {
            Buy(RoomKind.Vip, RoomKind.Vault, RoomKind.SecretEntrance, RoomKind.SlotHall);
            var vip = Rooms.Area(RoomKind.Vip).Value.center;
            var vault = Rooms.Area(RoomKind.Vault).Value.center;
            var secret = Rooms.Area(RoomKind.SecretEntrance).Value.center;
            var slots = Rooms.Area(RoomKind.SlotHall).Value.center;

            Assert.AreEqual("No dance floor in the VIP room", Rooms.WhyNotHere("dancepad", vip));
            Assert.AreEqual("No dance floor in the vault", Rooms.WhyNotHere("dancepad", vault));
            Assert.AreEqual("No dance floor in the secret entrance", Rooms.WhyNotHere("dancepad", secret));
            Assert.IsNull(Rooms.WhyNotHere("dancepad", Vector2.zero));
            Assert.IsNull(Rooms.WhyNotHere("dancepad", slots));

            // VIP merkezine konamaz.
            Assert.IsFalse(world.CanPlace(DancePad(vip), out var why));
            Assert.AreEqual("No dance floor in the VIP room", why);

            // Eski modlarda (oyun kapalı) sınır yok.
            Game.Close();
            Assert.IsNull(Rooms.WhyNotHere("dancepad", Vector2.zero));
        }

        [Test] public void VipRoom_MayEnter_enforces_vip_and_null_guest_rules()
        {
            Buy(RoomKind.Vip, RoomKind.Vault);
            var vip = Rooms.Area(RoomKind.Vip).Value.center;
            var vault = Rooms.Area(RoomKind.Vault).Value.center;
            var normal = new Guest();
            var rich = new Guest { vip = true };

            Assert.IsFalse(VipRoom.MayEnter(null, vip));
            Assert.IsFalse(VipRoom.MayEnter(normal, vip));
            Assert.IsTrue(VipRoom.MayEnter(rich, vip));

            Assert.IsFalse(VipRoom.MayEnter(null, vault));
            Assert.IsFalse(VipRoom.MayEnter(normal, vault));
            Assert.IsFalse(VipRoom.MayEnter(rich, vault));

            Assert.IsTrue(VipRoom.MayEnter(null, Vector2.zero));
            Assert.IsTrue(VipRoom.MayEnter(normal, Vector2.zero));
            Assert.IsTrue(VipRoom.MayEnter(rich, Vector2.zero));
        }

        [Test] public void Normal_guest_never_dances_on_a_saved_dance_floor_in_vip_room()
        {
            Buy(RoomKind.Vip);
            Put("slot", -4, 0);
            world.Add(DancePad(Rooms.Area(RoomKind.Vip).Value.center)); // eski kayıt: VIP odada pist
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());

            var guest = shift.Sim.Bring(GuestType.Local, 1, vip: false)[0];
            var agent = floor.BodyOf(guest);
            Assert.IsNotNull(agent);
            Enter(agent);
            Assert.IsFalse(visits.Dance(agent, Rest));

            // FillFloor normal müşteriyi VIP pistine göndermeyi denesin.
            for (int i = 0; i < 30; i++) visits.Tick(.2f);

            Assert.IsFalse(visits.Away(agent));
            Assert.AreEqual(0, visits.Dancing);
            Assert.AreNotEqual(RoomKind.Vip, Rooms.At(agent.Pos));
        }

        [Test] public void Normal_guest_skips_vip_dance_floor_and_uses_main_hall_floor()
        {
            Buy(RoomKind.Vip);
            world.Add(DancePad(Rooms.Area(RoomKind.Vip).Value.center));
            var mainPad = PutPad(Vector2.zero);
            Put("slot", -4, 0);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());

            var guest = shift.Sim.Bring(GuestType.Local, 1, vip: false)[0];
            var agent = floor.BodyOf(guest);
            Assert.IsNotNull(agent);
            Enter(agent);
            Assert.IsTrue(visits.Dance(agent, Rest));
            for (int i = 0; i < 1200 && visits.Dancing == 0; i++) agent.Step(.05f);

            Assert.AreEqual(1, visits.Dancing);
            Assert.IsTrue(mainPad.Footprint.Contains(agent.Pos, 0));
            Assert.AreNotEqual(RoomKind.Vip, Rooms.At(agent.Pos));
        }

        [Test] public void Vip_guest_may_dance_in_vip_room_but_never_in_vault()
        {
            Buy(RoomKind.Vip, RoomKind.Vault);
            Put("slot", -4, 0);
            world.Add(DancePad(Rooms.Area(RoomKind.Vault).Value.center));
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());

            var vip = shift.Sim.Bring(GuestType.Gambler, 1, vip: true)[0];
            var agent = floor.BodyOf(vip);
            Assert.IsNotNull(agent);
            Enter(agent);
            Assert.IsFalse(visits.Dance(agent, Rest)); // VIP bile kasaya giremez.

            world.Add(DancePad(Rooms.Area(RoomKind.Vip).Value.center));
            Assert.IsTrue(visits.Dance(agent, Rest));
            for (int i = 0; i < 1200 && visits.Dancing == 0; i++) agent.Step(.05f);
            Assert.AreEqual(1, visits.Dancing);
            Assert.AreEqual(RoomKind.Vip, Rooms.At(agent.Pos));
        }
    }
}
