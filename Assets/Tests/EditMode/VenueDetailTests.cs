using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Bar tezgâhı, tuvaletin alçak bölmesi, birbirine benzemeyen masalar ve vestiyer (#690).
    public class VenueDetailTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
        }
        [TearDown] public void Down()
        {
            Game.Close();
            GameMode.OldMenu = false;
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
            Assert.IsNull(g.Find<Moving>().Jump(tier));
            g.Core.seed = 690;
            g.Set(Stat.Cash, 90000, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
        }
        void Furnish(int tier) { Open(tier); Assert.AreEqual(0, tier == 2 ? ClubVenue.Furnish(g) : CasinoVenue.Furnish(g), "sığmayan eşya"); }
        static ItemData D(string type) => Catalog.Get(type).NewData();

        // ---------- bar ----------
        [Test] public void The_bar_is_tall_and_the_seats_follow()
        {
            Open(2);
            var b = Catalog.Build(D("bar"));
            var stools = b.seats.Where(s => s.kind == SeatKind.Bar).ToList();
            Assert.Greater(stools.Count, 2);
            foreach (var s in stools) Assert.AreEqual(Shapes.BarSeat, s.height, .02f);
            Assert.IsTrue(b.mesh.vertices.Any(v => Mathf.Abs(v.y - Shapes.BarTop) < .002f && Mathf.Abs(v.x) < .1f), "tezgâhın üstü");
            Assert.Less(b.mesh.triangles.Length / 3, 16000);
        }

        [Test] public void The_barman_works_behind_an_open_counter()
        {
            Open(2);
            var b = Catalog.Build(D("bar"));
            var back = b.mesh.vertices.Where(v => v.z > .35f).ToList();
            Assert.Greater(back.Count, 500, "arka yüzde çalışma ekipmanı var");
            Assert.LessOrEqual(back.Max(v => v.z), .56f, "barmenin durduğu yere taşmaz");
            Assert.LessOrEqual(b.mesh.bounds.max.x, b.footS.x / 2 + .03f);
        }

        [Test] public void Old_modes_keep_their_own_bar()
        {
            GameMode.OldMenu = true;
            Assert.IsFalse(GameMode.HouseEdge);
            var old = Catalog.Build(D("bar"));
            Assert.AreEqual(.57f, old.seats.First(s => s.kind == SeatKind.Bar).height, .001f);
            Assert.AreEqual(1.05f, old.height, .001f);
        }

        // ---------- tuvalet bölmesi ----------
        [Test] public void The_toilet_divider_is_low_and_holds_no_pictures([Values(2, 3)] int tier)
        {
            Furnish(tier);
            var low = world.items.Values.Single(p => p.data.type == "wall");
            Assert.IsTrue(Shapes.IsLow(low.data));
            Assert.AreEqual(Shapes.LowPartitionH, low.built.mesh.bounds.max.y, .02f);
            Assert.Less(Shapes.LowPartitionH, Shapes.PartitionH);
            var picture = D("painting");
            (picture.host, picture.h) = (low.data.id, 1);
            Assert.IsFalse(world.CanPlace(picture, out _));
        }

        [Test] public void Other_walls_stay_full_height()
        {
            Open(2);
            var wall = D("wall");
            Assert.IsFalse(Shapes.IsLow(wall));
            Assert.Greater(Catalog.Build(wall).mesh.bounds.max.y, Shapes.PartitionH);
        }

        // ---------- masalar ----------
        [Test] public void Tables_of_the_same_game_are_not_copies([Values(2, 3)] int tier)
        {
            Furnish(tier);
            foreach (var type in new[] { "roulette", "blackjack" })
            {
                var all = world.data.items.Where(i => i.type == type).ToList();
                Assert.Greater(all.Count, 1, type);
                Assert.GreaterOrEqual(all.Select(i => (i.colA, i.colB)).Distinct().Count(), 2, type + " renkleri");
                Assert.AreEqual(2, all.Select(i => i.variant).Distinct().Count(), type + " oturma biçimi");
                for (int i = 1; i < all.Count; i++) Assert.AreNotEqual((all[i - 1].colA, all[i - 1].colB, all[i - 1].variant), (all[i].colA, all[i].colB, all[i].variant), type + " art arda aynı");
            }
            foreach (var i in world.data.items)
            {
                var def = Catalog.Get(i.type);
                if (def.a != null) Assert.Less(i.colA, def.a.options.Length, i.type);
                if (def.b != null) Assert.Less(i.colB, def.b.options.Length, i.type);
                if (def.variants != null) Assert.Less(i.variant, def.variants.Length, i.type);
            }
        }

        /// Sandalyeli masa da taburelisi kadar yer kaplar ve aynı sayıda oyuncu alır.
        [Test] public void Both_seat_styles_take_the_same_room([Values("roulette", "blackjack", "hilo", "fortune")] string type)
        {
            Open(3);
            var (a, b) = (D(type), D(type));
            b.variant = 1 - a.variant;
            var (x, y) = (Catalog.Build(a), Catalog.Build(b));
            Assert.AreEqual(x.footS, y.footS);
            Assert.AreEqual(x.footC, y.footC);
            Assert.AreEqual(x.seats.Count, y.seats.Count);
        }

        [Test] public void A_table_the_player_painted_keeps_its_look()
        {
            Open(2);
            var d = D("roulette");
            (d.colA, d.x, d.z) = (4, 7, -1.5f);
            world.Add(d);
            VenueColours.DressAll();
            var mine = world.data.items.Single(i => i.type == "roulette");
            Assert.AreEqual((4, Catalog.Get("roulette").b.def, 0), (mine.colA, mine.colB, mine.variant));
        }

        // ---------- vestiyer ----------
        [Test] public void Coats_are_taken_right_by_the_door([Values(2, 3)] int tier)
        {
            Furnish(tier);
            var coats = world.items.Values.Single(p => p.data.type == "coats");
            var door = crowd.DoorInside;
            Assert.Less((coats.Footprint.c - door).magnitude, 3.2f, "girişin yanında");
            Assert.Less(coats.data.z, door.y, "girenin sağında");
            if (tier == 2) Assert.Less((world.items.Values.Single(p => p.data.type == "register").Footprint.c - coats.Footprint.c).magnitude, 2, "karşılama masası yanında");
            foreach (var p in world.items.Values) foreach (var s in p.seats) Assert.IsTrue(Agent.Reachable(s), $"{p.data.type} ({p.data.x}, {p.data.z})");
            foreach (var z in world.data.rooms) Assert.AreEqual(world.nav.Region(door), world.nav.Region(new Vector2(z.door, HallPlan.Of(z).yMax - .3f)), z.room);
        }
    }
}
