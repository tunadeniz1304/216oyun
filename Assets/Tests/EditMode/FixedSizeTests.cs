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
        /// old: #728'den önceki kayıt, boyların elden geçtiği yazmaz.
        Game Reload(Game g, bool old = false)
        {
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            if (old) Assert.AreEqual(1, f.systems.RemoveAll(s => s.id == g.Find<FixedSize>().Id));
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
            var h = Reload(g, true);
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
            int before = g.Cash; var h = Reload(g, true);
            Assert.AreEqual(1, h.Venue.hall.items.Count, "ikisi yan yana sığmaz, biri kalır");
            Assert.AreEqual(before + 100, h.Cash);
            Assert.AreEqual(100, Economy.Worth(h.Venue.hall.items[0]), "kalanın satış değeri de değişmez");
        }

        /// Kısa masa, uzun makine sırası ve dar kanepe kayıttan aynen döner, hiçbiri satılmaz (#728).
        [Test] public void Loading_keeps_every_saved_size()
        {
            var g = Day(); g.Venue.hall.room.w = 20;
            void Row(string key, float len, float x) { var d = D(key); (d.len, d.x) = (len, x); Put(g, d); }
            Row("roulette", 4, -5); Row("slot", 7, 3); Row("blackjack", 2.4f, 0);
            g.Venue.hall.items[2].z = 3;
            for (int i = 0; i < 2; i++) { var s = D("sofa"); (s.scale, s.x, s.z) = (.7f, i * 1.6f, -3); Put(g, s); }
            string was = JsonUtility.ToJson(g.Venue.hall); int cash = g.Cash;
            for (int i = 0; i < 3; i++) { g = Reload(g); Assert.AreEqual((was, cash), (JsonUtility.ToJson(g.Venue.hall), g.Cash), $"{i + 1}. açılış"); }
        }

        /// Boyu farklı masa kaydedilip açılınca satış değeri değişmez: eskiden büyük masa ödenenden fazlaya satılıyordu (#728).
        [Test] public void Loading_does_not_change_what_a_resized_table_sells_for([Values(.7f, 1.5f)] float scale)
        {
            var g = Day(); int before = g.Cash;
            var t = D("hilo"); t.scale = scale; Put(g, t); g.Find<Shop>().Settle();
            Assert.Less(g.Cash, before);
            g = Reload(g); g.Venue.hall.items.Clear(); g.Find<Shop>().Settle();
            Assert.AreEqual(before, g.Cash);
        }

        [Test] public void An_old_save_is_only_changed_once()
        {
            Game Load(SaveFile f) { var h = Game.Open(new Shop(), new ItemShop(), new FixedSize()); h.Load(f); return h; }
            SaveFile Copy(Game x) => JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(x.ToSave()));
            var g = Day(); var t = D("roulette"); t.len = 4; Put(g, t);
            var old = Copy(g); old.systems.RemoveAll(s => s.id == nameof(FixedSize));
            g = Load(old); Assert.AreEqual(D("roulette").len, g.Venue.hall.items[0].len);
            g.Venue.hall.items[0].len = 4;
            g = Load(Copy(g)); Assert.AreEqual(4, g.Venue.hall.items[0].len);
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
