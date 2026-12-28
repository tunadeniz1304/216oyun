using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Çalışanlara yardım eden altı eşya (#999).
    public class StaffHelpTests
    {
        World world, previous;
        [SetUp] public void Up() { Game.Close(); GameMode.OldMenu = false; ItemNames.Register(); previous = World.I; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; if (world) Object.DestroyImmediate(world.gameObject); world = null; World.I = previous; }

        static Game Club(params GameSystem[] more)
        {
            var g = Game.Open(more.Append(new StaffHelp()).ToArray()); g.NewGame(); Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            return g;
        }
        static ItemData Put(Game g, string type, float x = 0, float z = 0)
        {
            var d = Catalog.Get(type).NewData(); (d.id, d.x, d.z) = (g.Venue.hall.nextId++, x, z);
            g.Venue.hall.items.Add(d);
            return d;
        }
        World Hall(Game g)
        {
            world = World.I = new GameObject("HelpWorld").AddComponent<World>();
            if (!world.room) { world.room = new GameObject("HelpRoom").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform); }
            world.Apply(g.Venue.hall, false);
            return world;
        }
        static ItemData New(string type, float x, float z) { var d = Catalog.Get(type).NewData(); (d.x, d.z) = (x, z); return d; }

        [TestCase("shuffler", 600)]
        [TestCase("numberboard", 300)]
        [TestCase("cleaningcart", 250)]
        [TestCase("toolcabinet", 400)]
        [TestCase("smokefilter", 500)]
        [TestCase("doorscanner", 1100)]
        public void Each_has_a_card_a_model_and_survives_loading(string key, int price)
        {
            var g = Club(new ItemShop()); var def = Catalog.Get(key); var d = Put(g, key);
            Assert.IsTrue(GameMode.InShop(def)); Assert.AreEqual(price, ItemStats.Price(d));
            CollectionAssert.Contains(ItemShop.Details(d), ItemPacks.Does(key));
            var b = Catalog.Build(d);
            Assert.AreEqual(0, b.mesh.bounds.min.y, .01f); Assert.IsEmpty(b.seats);
            var foot = new Rect(b.footC - b.footS / 2, b.footS); var size = b.mesh.bounds;
            Assert.GreaterOrEqual(size.min.x, foot.xMin - .001f); Assert.LessOrEqual(size.max.x, foot.xMax + .001f);
            Assert.GreaterOrEqual(size.min.z, foot.yMin - .001f); Assert.LessOrEqual(size.max.z, foot.yMax + .001f);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var h = Game.Open(new ItemShop(), new StaffHelp()); h.Load(file);
            Assert.IsTrue(d.Same(h.Venue.hall.items.Single()));
        }

        // ---------- kart karıştırıcı ----------
        [TestCase("blackjack")]
        [TestCase("poker")]
        public void The_shuffler_sits_on_the_table_and_follows_it(string type)
        {
            var g = Club(); var w = Hall(g); var table = w.Add(New(type, 0, 0));
            var d = New(StaffHelp.Shuffler, .4f, -.3f); w.ClampToRoom(d);
            Assert.IsTrue(w.CanPlace(d, out var why), why);
            var on = w.Add(d);
            Assert.AreEqual(.662f, on.transform.position.y, .001f); Assert.IsNull(g.OutOfUse(on.data));
            Assert.AreEqual(StaffHelpNumbers.ShufflerSpeed, StaffHelp.Speed(g, table.data));

            var second = New(StaffHelp.Shuffler, .4f, -.3f); w.ClampToRoom(second);
            Assert.IsFalse(w.CanPlace(second, out _), "bir masaya bir tane");

            var moved = table.data.Clone(); (moved.x, moved.z, moved.rot) = (2, 1, 90); w.Replace(moved);
            Assert.AreEqual(StaffHelpNumbers.ShufflerSpeed, StaffHelp.Speed(g, w.items[table.data.id].data), "taşınan masayla gider");
            Assert.AreEqual(.662f, on.transform.position.y, .001f);
            Assert.Less((new Vector2(on.transform.position.x, on.transform.position.z) - new Vector2(2, 1)).magnitude, 1);
            w.Undo(); g.Venue.hall = w.data; // oyunda bunu GameRunner yapar
            Assert.AreEqual(StaffHelpNumbers.ShufflerSpeed, StaffHelp.Speed(g, w.items[table.data.id].data), "geri alınca da masada");

            w.Remove(table.data.id);
            Assert.AreEqual(StaffHelp.NoTable, g.OutOfUse(on.data)); Assert.AreEqual(0, on.transform.position.y, .001f, "masa gidince yere iner");
        }

        [Test] public void The_shuffler_needs_a_card_table()
        {
            var g = Club(); var w = Hall(g); w.Add(New("roulette", 0, 0));
            var d = New(StaffHelp.Shuffler, .2f, 0); w.ClampToRoom(d);
            Assert.IsFalse(w.CanPlace(d, out var why)); StringAssert.Contains("blackjack or poker", why);
        }

        /// Karıştırıcı krupiyenin kart kutusuna, fiş tepsisine ve destesine girmez.
        [Test] public void The_shuffler_has_its_own_place([Values("blackjack", "poker")] string type, [Values(0, 1)] int size)
        {
            var g = Club(); var table = New(type, 0, 0); table.id = 1; if (size == 1) table.len = Catalog.Get(type).len.min; g.Venue.hall.items.Add(table);
            var d = New(StaffHelp.Shuffler, 0, 0); d.id = 2; StaffHelp.Snap(g.Venue.hall, d);
            var b = Catalog.Build(d); var at = new Bounds(new Vector3(d.x, .72f, d.z), new Vector3(b.mesh.bounds.size.x, .06f, b.mesh.bounds.size.z));
            var built = Catalog.Build(table); var v = built.mesh.vertices;
            Assert.IsFalse(v.Any(at.Contains), "masadaki bir şeyin içinde");
            Assert.IsFalse(at.Contains(new Vector3(built.shoe.x, .72f, built.shoe.z)), "kart kutusunun içinde");
        }

        [Test] public void Hands_are_faster_with_the_shuffler()
        {
            var t = new GameTable { type = "blackjack" }; float plain = t.Speed; t.haste = StaffHelpNumbers.ShufflerSpeed;
            Assert.AreEqual(plain * 1.1f, t.Speed, 1e-4f);
        }

        // ---------- rulet panosu ----------
        [Test] public void Every_pocket_has_its_own_number_in_its_own_colour()
        {
            var all = Enumerable.Range(0, RouletteBall.Pockets).ToList();
            Assert.AreEqual(all.Count, all.Select(RouletteBall.FaceOf).Distinct().Count());
            foreach (int p in all) Assert.AreEqual(RouletteBall.ColourOf(p), TableBets.ColourOf(RouletteBall.FaceOf(p)), "göz " + p);
        }

        [Test] public void The_board_shows_the_last_six_numbers_of_the_near_wheel()
        {
            var g = Club(); var w = Hall(g); var wheel = w.Add(New("roulette", 0, 0)); var far = w.Add(New("roulette", -5.5f, 0));
            var item = w.Add(New(StaffHelp.Board, 2.6f, 0)); var board = item.GetComponentInChildren<NumberBoard>(); board.Step();
            Assert.IsEmpty(board.Shown); Assert.AreEqual(wheel.data.id, StaffHelp.WheelOf(w.data, item.data).id);
            var pockets = new[] { 3, 0, 17, 22, 35, 8, 12 };
            foreach (int p in pockets)
            {
                wheel.Ball.Throw(p);
                for (float t = 0; t < RouletteBall.Seconds + RouletteBall.Rest + .2f; t += .05f) wheel.Ball.Step(.05f, true);
                board.Step(); Assert.AreEqual(RouletteBall.FaceOf(p), board.Shown[0]);
            }
            CollectionAssert.AreEqual(pockets.Reverse().Take(6).Select(RouletteBall.FaceOf), board.Shown);
            Assert.IsEmpty(far.Ball.Last);

            Assert.AreEqual(StaffHelpNumbers.BoardPull, StaffHelp.Pull(g, wheel.data)); Assert.AreEqual(1, StaffHelp.Pull(g, far.data));
            Assert.IsNotNull(ItemStats.Enjoyed(StaffHelp.Board));
            w.Remove(wheel.data.id); w.Remove(far.data.id); board.Step();
            Assert.IsEmpty(board.Shown); Assert.AreEqual(StaffHelp.NoWheel, g.OutOfUse(item.data));
        }

        // ---------- araba, dolap, hava temizleyici, dedektör ----------
        [Test] public void The_cart_halves_the_time_litter_takes()
        {
            var g = Club(); Assert.AreEqual(1, StaffHelp.LitterTimes(g));
            Put(g, StaffHelp.Cart); Assert.AreEqual(StaffHelpNumbers.CartLitter, StaffHelp.LitterTimes(g));
        }

        [Test] public void The_cabinet_helps_only_things_close_to_it()
        {
            var g = Club(); var near = Put(g, "slot", 2); var far = Put(g, "slot", 7); var table = Put(g, "blackjack", 0, 2);
            Assert.AreEqual(1, StaffHelp.RepairTimes(g, near));
            var d = Put(g, StaffHelp.Cabinet);
            Assert.AreEqual(StaffHelpNumbers.CabinetRepair, StaffHelp.RepairTimes(g, near)); Assert.AreEqual(1, StaffHelp.RepairTimes(g, far)); Assert.AreEqual(1, StaffHelp.RepairTimes(g, null));
            CollectionAssert.AreEqual(new[] { near }, Zones.Reached(g.Venue.hall, d), "masa bozulmaz"); StringAssert.StartsWith("1 thing", Zones.Note(g, d));
            Assert.AreEqual(0, Zones.Mood(g, table));
        }

        [Test] public void The_air_cleaner_needs_a_bar_and_never_adds_to_air_conditioning()
        {
            var g = Club(); var table = Put(g, "blackjack"); var d = Put(g, StaffHelp.Air, 2);
            Assert.AreEqual(0, Zones.Mood(g, table)); Assert.IsTrue(Zones.Wasted(g, d));
            var bar = Put(g, "bar", 5);
            Assert.AreEqual(StaffHelpNumbers.AirMood, Zones.Mood(g, table)); Assert.IsFalse(Zones.Wasted(g, d));
            bar.x = 7; Assert.AreEqual(0, Zones.Mood(g, table)); bar.x = 5;
            var cool = Put(g, "aircon"); (cool.host, cool.u) = (-1, 0); table.z = g.Venue.hall.room.d / 2 - 2; d.z = table.z; bar.z = table.z;
            Assert.AreEqual(Zones.Mood("aircon"), Zones.Mood(g, table));
            g.Venue.hall.items.Remove(cool); Assert.AreEqual(StaffHelpNumbers.AirMood, Zones.Mood(g, table));
        }

        [Test] public void The_scanner_lowers_danger_and_slows_the_door()
        {
            var g = Club(); Assert.AreEqual(1, g.Value(StaffHelp.FightTimes)); Assert.AreEqual(0, StaffHelp.DoorWait(g));
            Put(g, StaffHelp.Scanner); Put(g, StaffHelp.Scanner, 3);
            Assert.AreEqual(StaffHelpNumbers.ScannerDanger, g.Value(StaffHelp.FightTimes), 1e-4f, "ikincisi eklemez"); Assert.AreEqual(StaffHelpNumbers.ScannerDanger, g.Value(Press.RobberyTimes), 1e-4f);
            Assert.AreEqual(StaffHelpNumbers.ScannerWait, StaffHelp.DoorWait(g));
        }

        [Test] public void Guests_come_in_later_through_the_scanner()
        {
            float First(float wait)
            {
                var sim = new NightSim(new NightPlan { seed = 4, tier = 2, guests = 5, doorWait = wait }); float at = -1;
                sim.Arrived += _ => { if (at < 0) at = sim.Time; };
                for (int i = 0; i < 400 && at < 0; i++) sim.Run(.05f);
                return at;
            }
            Assert.AreEqual(StaffHelpNumbers.ScannerWait, First(StaffHelpNumbers.ScannerWait) - First(0), .3f);
        }

        /// Balina ve otobüs çağrılınca hemen içeride olmalı: çağıran sistem onu içeride bulur.
        [Test] public void A_called_guest_does_not_wait_at_the_scanner()
        {
            var sim = new NightSim(new NightPlan { seed = 4, tier = 2, guests = 5, doorWait = StaffHelpNumbers.ScannerWait });
            var g = sim.Bring(GuestType.Whale, 1, true).Single();
            Assert.IsNotNull(g.nature); CollectionAssert.Contains(sim.Inside, g);
        }

        [Test] public void People_can_walk_through_the_scanner()
        {
            var b = Catalog.Build(Catalog.Get(StaffHelp.Scanner).NewData());
            Assert.IsFalse(b.nav.Exists(r => r.Overlaps(new Rect(-.35f, -.5f, .7f, 1))));
        }
    }
}
