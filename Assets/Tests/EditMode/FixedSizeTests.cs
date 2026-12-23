using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// House Edge'de boy, koltuk ve fiyat ürünle sabittir; eski kayıtlar ilk boya döner (#411).
    public class FixedSizeTests
    {
        World oldWorld, world;
        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; oldWorld = World.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
        }
        [TearDown] public void Down() { Game.Close(); Object.DestroyImmediate(world.gameObject); World.I = oldWorld; }

        static ItemData D(string key) => Catalog.Get(key).NewData();
        static Game Day() => Make.Day(new Shop(), new ItemShop(), new FixedSize());
        static ItemData Put(Game g, ItemData d) { d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); return d; }

        /// Kaydedip açar, salonu çizer ve sığmayanları satar: GameRunner.EnterHall gibi.
        Game Reload(Game g)
        {
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var h = Game.Open(new Shop(), new ItemShop(), new FixedSize()); h.Load(f);
            world.Apply(h.Venue.hall, false); h.Find<FixedSize>().Fit(world); h.Venue.hall = world.data; h.Find<Shop>().Settle();
            return h;
        }

        [TestCase("roulette")] [TestCase("blackjack")] [TestCase("hilo")] [TestCase("barbut")] [TestCase("fortune")] [TestCase("bar")] [TestCase("round")]
        public void A_table_comes_with_every_seat_it_can_hold(string key)
        {
            Day(); var b = Catalog.Build(D(key));
            Assert.AreEqual(b.maxSeats, b.seats.Count(s => s.kind is SeatKind.Table or SeatKind.Bar or SeatKind.Lounge));
        }
        [Test] public void Old_modes_keep_their_own_seats() { foreach (var def in Catalog.All) Assert.AreEqual(-1, def.NewData().seats, def.key); }

        [Test] public void Only_flat_pictures_tilt_and_only_a_little()
        {
            foreach (var def in Catalog.All.Where(d => d.wall))
            {
                bool tilts = def.key is "painting" or "poster" or "mirror";
                Assert.AreEqual(tilts, FixedSize.Turns(def), def.key);
                foreach (var (rot, want) in new[] { (0f, 0f), (15, 15), (30, 15), (180, 15), (345, 345), (300, 345) }) if (rot != 180) Assert.AreEqual(tilts ? want : 0, FixedSize.Tilt(def, rot), .01f, $"{def.key} {rot}");
            }
            Assert.IsTrue(FixedSize.Turns(Catalog.Get("roulette")));
        }

        [Test] public void A_changed_item_returns_to_its_first_size_when_loaded()
        {
            var g = Day();
            var t = D("roulette"); (t.len, t.wid, t.scale, t.seats) = (2.2f, 1.1f, .7f, 1); Put(g, t);
            var m = D("mirror"); (m.len, m.wid, m.host, m.h, m.rot) = (.4f, .5f, -1, 1.75f, 180); Put(g, m);
            var n = D("neon"); (n.host, n.h, n.rot) = (-2, 2, 180); Put(g, n);
            var h = Reload(g);
            Assert.AreEqual(3, h.Venue.hall.items.Count);
            foreach (var d in h.Venue.hall.items)
            {
                var first = D(d.type); Assert.AreEqual((first.len, first.wid, 1f, first.seats), (d.len, d.wid, d.scale, d.seats), d.type);
                Assert.AreEqual(FixedSize.Tilt(Catalog.Get(d.type), d.rot), d.rot, .01f, d.type);
            }
            string once = JsonUtility.ToJson(h.Venue.hall); int cash = h.Cash; h = Reload(h);
            Assert.AreEqual((once, cash), (JsonUtility.ToJson(h.Venue.hall), h.Cash), "ikinci açılışta bir şey değişmez");
        }

        [Test] public void An_item_that_no_longer_fits_is_sold_for_what_it_was_worth()
        {
            var g = Day();
            for (int i = 0; i < 2; i++) { var s = D("sofa"); (s.scale, s.x) = (.7f, i * 1.6f); (s.book, s.basis) = (100, 330); Put(g, s); } // 400 x %82 = 330
            int before = g.Cash; var h = Reload(g);
            Assert.AreEqual(1, h.Venue.hall.items.Count, "ikisi yan yana sığmaz, biri kalır");
            Assert.AreEqual(before + 100, h.Cash);
            Assert.AreEqual(100, Economy.Worth(h.Venue.hall.items[0]), "kalanın satış değeri de değişmez");
        }

        [Test] public void The_stage_keeps_the_size_its_room_gave_it()
        {
            var g = Day(); g.Venue.hall.room.w = 20;
            var zone = new RoomZone { room = nameof(RoomKind.Stage), x = 0, z = -8.2f, w = 5, d = 4, door = 0 }; g.Venue.hall.rooms.Add(zone);
            foreach (var d in StageRoom.Furniture(zone))
            {
                var was = (d.len, d.wid, d.scale); if (d.type == "stage") d.basis = 700; // eski kayıtta bedel boyla çarpılıydı
                Assert.IsFalse(FixedSize.Reset(d, g.Venue.hall), d.type); Assert.AreEqual(was, (d.len, d.wid, d.scale), d.type);
            }
        }
        [Test] public void Selling_the_old_stage_pays_nothing()
        {
            var g = Day(); g.Venue.hall.room.w = 20;
            var zone = new RoomZone { room = nameof(RoomKind.Stage), x = 0, z = -8.2f, w = 5, d = 4, door = 0 }; g.Venue.hall.rooms.Add(zone);
            var s = StageRoom.Furniture(zone).Single(d => d.type == "stage");
            s.basis = Mathf.RoundToInt(1500 * (s.len / 5) * (s.wid / 3) / 5) * 5; // odayla gelen platformun eski kayıttaki bedeli
            FixedSize.Reset(s, g.Venue.hall);
            Assert.AreEqual(0, Economy.Worth(s));
        }
    }
}
