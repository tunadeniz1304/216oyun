using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Kulüp ve kumarhanenin kimliği (#555): kulübün kendi eşyaları, mekânın renkleri ve iki hazır düzen.
    public class VenueIdentityTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;

        [SetUp] public void Up()
        {
            Game.Close();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        void Open(int tier)
        {
            Game.Close();
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            if (tier > 1) Assert.IsNull(g.Find<Moving>().Jump(tier)); else g.MoveIn(VenueDefs.Of(1).Make(), 0);
            g.Core.seed = 555;
            g.Set(Stat.Cash, 90000, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); }; // GameRunner.HallChanged
        }
        List<ItemData> Items => world.data.items;
        int Count(string type) => Items.Count(i => i.type == type);
        static ItemData D(string type) => Catalog.Get(type).NewData();

        // ---------- kulübün eşyaları ----------
        static readonly string[] New = { "dancepad", "dj", "loca" };

        [Test] public void The_club_items_open_at_the_second_venue()
        {
            Make.Day(new ItemShop());
            foreach (var t in New) Assert.IsTrue(GameMode.InShop(Catalog.Get(t)) && GameMode.Locked(Catalog.Get(t)), t);
            Open(2);
            foreach (var t in New) Assert.IsFalse(GameMode.Locked(Catalog.Get(t)), t);
        }

        [Test] public void They_stand_on_the_floor_inside_their_place([ValueSource(nameof(New))] string type)
        {
            Open(2);
            var b = Catalog.Build(D(type));
            var box = b.mesh.bounds;
            Assert.AreEqual(0, box.min.y, .01f, "havada durmaz");
            Assert.LessOrEqual(box.max.x, b.footC.x + b.footS.x / 2 + .03f); Assert.GreaterOrEqual(box.min.x, b.footC.x - b.footS.x / 2 - .03f);
            Assert.LessOrEqual(box.max.z, b.footC.y + b.footS.y / 2 + .03f); Assert.GreaterOrEqual(box.min.z, b.footC.y - b.footS.y / 2 - .03f);
            Assert.Less(b.mesh.triangles.Length / 3, 9000);
        }

        /// Pistin üstünden yürünür ve üstüne eşya konabilir; topu başlara değmez.
        [Test] public void The_dance_floor_is_walked_on()
        {
            Open(2);
            world.Add(D("dancepad"));
            Assert.IsTrue(world.nav.IsFree(Vector2.zero));
            Assert.IsTrue(world.CanPlace(D("hilo"), out var why), why);
            var above = Catalog.Build(D("dancepad")).mesh.vertices.Where(v => v.y > .1f).ToList();
            Assert.Greater(above.Min(v => v.y), 2.2f);
        }

        [Test] public void Guests_can_reach_a_booth_that_stands_against_the_wall()
        {
            Open(2);
            var d = D("loca");
            (d.x, d.z) = (0, 5.4f);
            world.ClampToRoom(d);
            var p = world.Add(d);
            Assert.AreEqual(3, p.seats.Count);
            foreach (var s in p.seats)
            {
                Assert.IsTrue(Agent.Reachable(s));
                Assert.IsTrue(world.nav.Nearest(s.Behind, 1.6f, out _, world.nav.Region(crowd.DoorInside)), "yanına yürünür");
            }
        }

        // ---------- renkler ----------
        [TestCase("roulette")] [TestCase("bar")] [TestCase("barshelf")] [TestCase("sofa")] [TestCase("coffee")] [TestCase("column")] [TestCase("rug")]
        public void The_same_item_comes_in_other_colours_in_each_venue(string type)
        {
            var seen = new List<(int, int)>();
            foreach (int tier in new[] { 1, 2, 3 }) { Open(tier); var d = VenueColours.Dress(D(type)); seen.Add((d.colA, d.colB)); }
            Assert.AreEqual((D(type).colA, D(type).colB), seen[0], "kahvehane ilk renkleriyle kalır");
            Assert.AreNotEqual(seen[1], seen[2], "kulüp ve kumarhane");
        }

        [Test] public void Every_colour_exists_and_no_price_changes([Values(1, 2, 3)] int tier)
        {
            Open(tier);
            foreach (var def in Catalog.All)
            {
                var plain = def.NewData();
                var d = VenueColours.Dress(def.NewData());
                Assert.That(d.colA, Is.InRange(0, def.a?.options.Length - 1 ?? 0), def.key);
                Assert.That(d.colB, Is.InRange(0, def.b?.options.Length - 1 ?? 0), def.key);
                Assert.AreEqual(Economy.Price(plain), Economy.Price(d), def.key);
                Assert.AreEqual(VenueStats.Effects(plain), VenueStats.Effects(d), def.key);
            }
        }

        [Test] public void A_colour_the_player_chose_is_kept()
        {
            Open(2);
            var d = D("sofa");
            d.colA = 4;
            Assert.AreEqual(4, VenueColours.Dress(d).colA);
        }

        [Test] public void Old_modes_have_no_venue_colours()
        {
            Assert.IsFalse(GameMode.HouseEdge);
            var d = D("sofa");
            Assert.AreEqual((D("sofa").colA, D("sofa").colB), (VenueColours.Dress(d).colA, VenueColours.Dress(d).colB));
        }

        // ---------- hazır düzenler ----------
        [Test] public void The_furnished_club_has_a_dance_floor_a_DJ_and_booths()
        {
            Open(2);
            Assert.AreEqual(0, ClubVenue.Furnish(g));
            Assert.AreEqual((1, 1, 2), (Count("dancepad"), Count("dj"), Count("loca")));
            var pad = Items.Single(i => i.type == "dancepad");
            var area = PlacedItem.FootprintOf(pad, Catalog.Build(pad));
            Assert.IsFalse(Items.Any(i => HouseEdge.Of(i.type) != null && PlacedItem.FootprintOf(i, Catalog.Build(i)).Overlaps(area, .02f)), "pistte masa durmaz");
            Assert.GreaterOrEqual(g.Find<NightShift>().Plan().tables.Where(t => t.open).Sum(t => t.seats), 60);
        }

        [Test] public void The_furnished_casino_has_a_cashier_cameras_and_a_lounge()
        {
            Open(3);
            Assert.AreEqual(0, CasinoVenue.Furnish(g));
            Assert.AreEqual((1, 1, 4, 1, 2, 3), (Count("cashier"), Count("chips"), Count("camera"), Count("sofa"), Count("armchair"), Count("column")));
            Assert.AreEqual(0, Count("dancepad") + Count("dj") + Count("loca"), "kulübün eşyası kumarhanede yok");
            foreach (var c in Items.Where(i => i.type == "camera")) Assert.IsNotEmpty(Zones.Reached(world.data, c), "boşa duran kamera");
            Assert.IsTrue(Items.Any(c => c.type == "camera" && Zones.Reached(world.data, c).Any(i => i.type == "cashier")), "kasa bankosu kamerada");
        }

        [Test] public void Both_are_open_from_the_door_to_every_seat_and_room([Values(2, 3)] int tier)
        {
            Open(tier);
            Assert.AreEqual(0, tier == 2 ? ClubVenue.Furnish(g) : CasinoVenue.Furnish(g));
            foreach (var p in world.items.Values) foreach (var s in p.seats) Assert.IsTrue(Agent.Reachable(s), $"{p.data.type} ({p.data.x}, {p.data.z}) {s.spec.kind}");
            foreach (var z in world.data.rooms) Assert.AreEqual(world.nav.Region(crowd.DoorInside), world.nav.Region(new Vector2(z.door, HallPlan.Of(z).yMax - .3f)), z.room);
        }

        [Test] public void The_vault_door_faces_the_camera([Values(2, 3)] int tier)
        {
            Open(tier);
            if (tier == 2) ClubVenue.Furnish(g); else CasinoVenue.Furnish(g);
            var safe = world.items.Values.Single(p => p.data.type == "safe");
            var front = safe.transform.rotation * Vector3.back;
            // ilk bakışta kamera sol önden bakar: -x ya da -z'ye dönük yüz görünür
            Assert.IsTrue(front.x < -.9f || front.z < -.9f, front.ToString());
            // kameraya giden yolda uzun makine durmaz
            var slots = Items.Where(i => i.type == "slot").Select(i => PlacedItem.FootprintOf(i, Catalog.Build(i))).ToList();
            for (float t = .5f; t < 2.6f; t += .1f)
            {
                var at = new Vector2(safe.data.x, safe.data.z) - Vector2.one * (t * .7071f);
                Assert.IsFalse(slots.Any(s => s.Contains(at, 0)), $"{t:0.0} m önünde makine var");
            }
        }
    }
}
