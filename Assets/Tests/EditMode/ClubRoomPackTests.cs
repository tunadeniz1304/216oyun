using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class ClubRoomPackTests
    {
        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            ItemPacks.Reset();
            ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            ItemPacks.Reset();
            ItemNames.Register();
        }

        static Game Club(params GameSystem[] systems)
        {
            var g = Game.Open(systems);
            g.NewGame(980);
            Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            g.Venue.hall.room.look = ClubVenue.Look;
            return g;
        }

        static ItemData Put(Game g, string key, float x = 0)
        {
            var d = Catalog.Get(key).NewData();
            d.id = g.Venue.hall.nextId++;
            d.x = x;
            g.Venue.hall.items.Add(d);
            return d;
        }

        [TestCase("speakers", 550)]
        [TestCase("vinylwall", 350)]
        [TestCase("synth", 380)]
        [TestCase("mirrorwall", 600)]
        [TestCase("banquette", 900)]
        [TestCase("glassblocks", 3000)]
        public void Club_item_fits_its_card_and_survives_a_save(string key, int price)
        {
            var g = Club(new ItemShop());
            var def = Catalog.Get(key);
            Assert.IsTrue(def.houseEdge && GameMode.InShop(def) && !GameMode.Locked(def));
            Assert.AreEqual(2, ItemStats.Of(key).venue);
            Assert.AreEqual(price, ItemStats.Price(def.NewData()));
            var d = Put(g, key);
            Assert.IsTrue(ItemShop.Details(d).First().EndsWith("."));
            var b = Catalog.Build(d);
            var box = b.mesh.bounds;
            Assert.Greater(b.mesh.vertexCount, 0);
            Assert.AreEqual(key == "vinylwall", def.wall);
            Assert.AreEqual(key == "mirrorwall", WallBacked.Is(key));
            if (def.wall) { d.host = -1; Assert.LessOrEqual(box.max.z, .001f); }
            else Assert.AreEqual(0, box.min.y, .002f);
            Assert.LessOrEqual(Mathf.Abs(box.center.x - b.footC.x) + box.extents.x, b.footS.x / 2 + .005f);
            float depth = def.wall ? box.extents.y : Mathf.Abs(box.center.z - b.footC.y) + box.extents.z;
            Assert.LessOrEqual(depth, b.footS.y / 2 + .005f);
            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var loaded = Game.Open(new ItemShop());
            loaded.Load(save);
            Assert.IsTrue(d.Same(loaded.Venue.hall.items.Single()));
        }

        [Test] public void All_six_can_be_placed_in_the_same_hall()
        {
            var g = Club(new ItemShop());
            var previous = World.I;
            var world = World.I = new GameObject("ClubWorld").AddComponent<World>();
            try
            {
                if (!world.room)
                {
                    world.room = new GameObject("ClubRoom").AddComponent<RoomView>();
                    world.room.transform.SetParent(world.transform);
                }
                world.Apply(g.Venue.hall, false);
                foreach (var pack in ItemPacks.All.OfType<ClubRoomPack>())
                {
                    var d = Catalog.Get(pack.Key).NewData();
                    Assert.IsTrue(ItemShop.FindSpot(world, d), pack.Key);
                    Assert.AreEqual(pack.Key, world.Add(d).data.type);
                }
                Assert.AreEqual(6, world.data.items.Count);
            }
            finally
            {
                Object.DestroyImmediate(world.gameObject);
                World.I = previous;
            }
        }

        [Test] public void Only_working_speakers_near_the_floor_add_two_dancers_once()
        {
            var visits = new RoomVisits();
            var g = Club(visits, new Wear());
            var table = Put(g, "hilo");
            var pad = Put(g, "dancepad");
            var speaker = Put(g, "speakers", 6);
            Assert.AreEqual(5, visits.DanceLimit(30));
            Assert.IsFalse(GuestMind.Loud(g.Venue.hall, table));
            speaker.x = 3;
            Assert.IsTrue(GuestMind.Loud(g.Venue.hall, table));
            Assert.AreEqual(7, visits.DanceLimit(30));
            var second = Put(g, "speakers", -3);
            Assert.AreEqual(7, visits.DanceLimit(30));
            Assert.AreEqual(4, visits.DanceLimit(8));
            pad.x = 7.5f;
            Assert.AreEqual(5, visits.DanceLimit(30));
            pad.x = 0;
            speaker.broken = second.broken = true;
            Assert.IsFalse(GuestMind.Loud(g.Venue.hall, table));
            Assert.AreEqual(5, visits.DanceLimit(30));
        }

        [Test] public void Noise_stops_during_the_night_when_the_speaker_fails()
        {
            var shift = new NightShift();
            var g = Club(shift, new Wear());
            Put(g, "hilo");
            var speaker = Put(g, "speakers", 3);
            Assert.IsTrue(g.OpenNight());
            var table = shift.Sim.Plan.tables.Single();
            Assert.IsTrue(table.loud);
            VenueStats.DuringNight(g, () => speaker.broken = true);
            Assert.IsFalse(table.loud);
        }

        [Test] public void Duplicate_decor_and_seating_have_a_limit()
        {
            var g = Club(new VenueStats());
            for (int i = 0; i < 3; i++) { Put(g, "synth"); Put(g, "banquette"); }
            var appeal = g.Value(Mod.Appeal);
            var comfort = g.Value(Mod.Comfort);
            Put(g, "synth"); Put(g, "banquette");
            Assert.AreEqual(appeal, g.Value(Mod.Appeal));
            Assert.AreEqual(comfort, g.Value(Mod.Comfort));
        }

        [Test] public void Booth_seats_face_the_table_and_leave_an_open_entrance()
        {
            Club();
            var b = Catalog.Build(Catalog.Get("banquette").NewData());
            Assert.AreEqual(6, b.seats.Count);
            foreach (var s in b.seats)
            {
                Assert.AreEqual(SeatKind.Lounge, s.kind);
                Assert.AreEqual(.44f, s.height, .01f);
                Assert.Greater(Vector3.Dot(Quaternion.Euler(0, s.yaw, 0) * Vector3.forward, -s.pos.normalized), .99f);
                Assert.IsTrue(b.nav.Any(r => r.Contains(new Vector2(s.pos.x, s.pos.z))));
                Assert.AreEqual(1, b.seats.Count(t => Vector3.Distance(t.pos, s.pos) < .5f));
            }
            Assert.IsTrue(b.nav.Any(r => r.Contains(Vector2.zero)));
            Assert.IsFalse(b.nav.Any(r => r.Contains(new Vector2(.5f, -.3f))));
        }

        [Test] public void Hall_bar_needs_a_bartender_but_no_bar_room()
        {
            var staff = new Staff();
            var shift = new NightShift();
            var g = Club(staff, shift);
            var bar = Put(g, Bars.Glass);
            Assert.IsNull(Rooms.WhyNotHere(bar.type, Vector2.zero));
            Assert.IsNotNull(Rooms.WhyNotHere("bar", Vector2.zero));
            Assert.IsFalse(shift.Plan().bar);
            staff.ForceHire(Role.Bartender);
            Assert.IsTrue(shift.Plan().bar);
            var b = Catalog.Build(bar);
            var tender = b.seats.Single(s => s.kind == SeatKind.Bartender);
            Assert.AreEqual(4, b.seats.Count(s => s.kind == SeatKind.Bar));
            Assert.IsTrue(b.seats.Where(s => s.kind == SeatKind.Bar).All(s => s.pos.z < tender.pos.z));
            Assert.IsFalse(b.nav.Any(r => r.Contains(new Vector2(tender.pos.x, tender.pos.z))));
            Assert.IsTrue(b.mesh.vertices.Any(p => Mathf.Abs(p.y - Shapes.BarTop) < .001f));
        }

        static (int cash, int hands, float mood) Night(bool club, bool skip)
        {
            var shift = new NightShift();
            var g = Club(shift, new RoomVisits(), new VenueStats());
            Put(g, "hilo");
            if (club)
            {
                Put(g, "speakers", 3);
                Put(g, "dancepad");
                Put(g, Bars.Glass, -3);
            }
            if (skip) g.SkipNight(); else Make.PlayNight(g);
            Assert.Greater(shift.Sim.Guests.Count, 0);
            return (g.Cash, shift.Sim.Guests.Sum(x => x.hands), shift.Sim.Mood);
        }

        [Test] public void Discovery_alone_does_not_change_a_seeded_night()
        {
            var before = Night(false, false);
            ItemPacks.Use(ItemPacks.All.Where(p => p is not ClubRoomPack).ToArray());
            Assert.AreEqual(before, Night(false, false));
        }

        [Test] public void Skipping_the_club_night_preserves_the_till()
            => Assert.AreEqual(Night(true, false).cash, Night(true, true).cash);
    }
}
