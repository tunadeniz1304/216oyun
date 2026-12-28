using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Tuvalet kabinleri (#428): klozet bölmeli ve kapılıdır, müşteri içine girip çıkar.
    public class ToiletCabinTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI; Game g; Rooms rooms; Shop shop; RoomVisits visits;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; oldWorld = World.I; oldCrowd = Crowd.I; oldUI = StoryUI.I; world = World.I = new GameObject("TestWorld").AddComponent<World>(); crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
            rooms = new Rooms(); shop = new Shop(); visits = new RoomVisits(); g = Game.Open(rooms, shop, new Staff(), new ItemShop(), visits); g.NewGame(); Move(1);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; shop.Settle(); };
        }
        [TearDown] public void Down() { Game.Close(); GameMode.OldMenu = false; Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject); World.I = oldWorld; Crowd.I = oldCrowd; StoryUI.I = oldUI; }

        void Move(int tier)
        {
            g.MoveIn(VenueDefs.Of(tier).Make(), 1500); g.Set(Stat.Cash, 90000, "test"); Show();
        }
        /// Mekânın salonunu sahneye kurar.
        void Show()
        {
            foreach (var p in world.items.Values.ToArray()) Object.DestroyImmediate(p.gameObject);
            world.items.Clear(); world.Apply(g.Venue.hall, false); world.ClearUndo(); shop.Settle();
        }
        void BuyToilet() => Assert.IsTrue(rooms.Buy(RoomDefs.Of(RoomKind.Toilet)));
        /// Oda ön kenardaymış gibi: sağ duvara dayalı, sola bakan klozet (variant 1) ya da lavabo (0). z: kapının karşısındaki duvardan. Oda hangi kenardaysa eşya onunla döner (#986).
        PlacedItem Wc(int variant, float z)
        {
            var zone = world.data.rooms.Find(q => q.Is(RoomKind.Toilet)); var r = HallPlan.Of(HallPlan.Plain(zone)); var at = HallPlan.Out(zone.edge, new Vector2(r.xMax - .4f, r.yMin + z)); var d = Catalog.Get("wc").NewData();
            d.variant = variant; (d.x, d.z) = (at.x, at.y); d.rot = Mathf.Repeat(90 + HallPlan.Yaw(zone.edge), 360);
            world.ClampToRoom(d); Assert.IsTrue(world.CanPlace(d, out var why), why); return world.Add(d);
        }
        Agent Guest()
        {
            var a = new GameObject("Guest").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
            a.Init(Role.Guest, crowd.DoorInside, true); crowd.all.Add(a); a.brain = x => x.Halt(Act.Idle, 1); return a;
        }
        static bool Inside(PlacedItem p, Agent a) => p.Footprint.Contains(new Vector2(a.transform.position.x, a.transform.position.z), 0);
        static void Run(Agent a, System.Func<bool> until, System.Action<float> also = null)
        {
            for (int i = 0; i < 1200 && !until(); i++) { a.Step(.05f); also?.Invoke(.05f); }
            Assert.IsTrue(until());
        }

        [Test] public void A_toilet_is_a_cabin_and_a_sink_is_not()
        {
            BuyToilet(); var toilet = Wc(1, .6f); var sink = Wc(0, 2.4f);
            Assert.AreEqual(1, toilet.seats.Count); Assert.AreEqual(SeatKind.Stall, toilet.seats[0].spec.kind);
            var at = toilet.seats[0].Pos; Assert.IsTrue(toilet.Footprint.Contains(new Vector2(at.x, at.z), 0), "duran kişi kabinin içinde");
            Assert.IsEmpty(sink.seats);
        }

        [Test] public void A_guest_walks_into_the_cabin_and_out_again()
        {
            BuyToilet(); var toilet = Wc(1, .6f); var a = Guest();
            Assert.IsTrue(a.GoToSeat(toilet.seats[0])); Run(a, () => a.Using);
            Assert.IsTrue(Inside(toilet, a));
            a.StandUp(); Run(a, () => a.StateName != "StandUp");
            Assert.IsFalse(Inside(toilet, a)); Assert.IsNull(toilet.seats[0].user); Assert.IsTrue(world.nav.IsFree(a.Pos));
        }

        [Test] public void The_door_is_shut_except_when_someone_passes()
        {
            BuyToilet(); var toilet = Wc(1, .6f); var a = Guest();
            toilet.Swing(1); Assert.AreEqual(0, toilet.DoorOpen, "boşken kapalı: klozet salondan görünmez");
            float widest = 0;
            Assert.IsTrue(a.GoToSeat(toilet.seats[0])); Run(a, () => a.Using, dt => { toilet.Swing(dt); widest = Mathf.Max(widest, toilet.DoorOpen); });
            Assert.Greater(widest, 60, "girerken açılır");
            for (int i = 0; i < 40; i++) toilet.Swing(.05f);
            Assert.AreEqual(0, toilet.DoorOpen, "içeride biri varken kapalı");
            a.StandUp(); widest = 0;
            for (int i = 0; i < 6; i++) { a.Step(.05f); toilet.Swing(.05f); widest = Mathf.Max(widest, toilet.DoorOpen); }
            Assert.Greater(widest, 60, "çıkarken açılır");
            for (int i = 0; i < 60; i++) toilet.Swing(.05f);
            Assert.AreEqual(0, toilet.DoorOpen, "arkasından kapanır");
        }

        [Test] public void A_visit_takes_one_guest_at_a_time_and_lets_them_out()
        {
            BuyToilet(); var toilet = Wc(1, .6f); var a = Guest(); var b = Guest(); bool done = false, went = false;
            Assert.IsTrue(visits.Wash(a, x => { done = true; x.brain = y => y.Halt(Act.Idle, 1); }));
            Assert.IsFalse(visits.Wash(b, x => { }), "tek kabin dolu");
            Run(a, () => done, dt => { visits.Tick(dt); went |= a.Using && Inside(toilet, a); });
            Assert.IsTrue(went, "kabine girdi"); Assert.IsFalse(Inside(toilet, a)); Assert.IsNull(toilet.seats[0].user);
            Assert.IsTrue(visits.Wash(b, x => { }), "boşalan kabin yeniden alınır");
        }

        [Test] public void Nobody_picks_a_cabin_to_pass_the_time()
        {
            BuyToilet(); Wc(1, .6f);
            foreach (var i in world.data.items.Where(i => i.type != "wc").ToArray()) world.Remove(i.id);
            var a = Guest();
            for (int i = 0; i < 20; i++) Assert.IsNull(crowd.PickSeat(a));
        }

        [TestCase(2)] [TestCase(3)] public void A_furnished_venue_fits_its_cabins_and_keeps_a_way_past(int tier)
        {
            Game.Close(); StoryUI.I = world.gameObject.AddComponent<StoryUI>(); g = Game.Open(Game.FindSystems()); g.NewGame(); Assert.IsNull(g.Find<Moving>().Jump(tier)); g.Set(Stat.Cash, 90000, "test"); Show();
            Assert.AreEqual(0, tier == 2 ? ClubVenue.Furnish(g) : CasinoVenue.Furnish(g), "her eşya yerine sığar");
            var cabins = world.items.Values.Where(p => p.data.type == "wc" && p.data.variant == 1).ToList(); Assert.AreEqual(2, cabins.Count);
            foreach (var p in cabins) Assert.IsTrue(Agent.Reachable(p.seats[0]));
            var r = Rooms.Area(RoomKind.Toilet).Value; var deep = new Vector2(r.xMin + .4f, r.yMin + .4f);
            Assert.IsTrue(world.nav.IsFree(deep)); Assert.AreEqual(world.nav.Region(crowd.DoorInside), world.nav.Region(deep), "kabinlerin önünden geçilir");
        }
    }
}
