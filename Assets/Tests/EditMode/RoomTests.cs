using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Odaların tablosu ve ekransız kuralları.
    public class RoomRulesTests
    {
        [TearDown] public void Down() => Game.Close();

        class Pipes : GameSystem, IPlumbing { public bool ok; public bool HasPlumbing => ok; }

        static Game Day(out Rooms rooms, params GameSystem[] more)
        {
            rooms = new Rooms();
            var g = Game.Open(new GameSystem[] { rooms }.Concat(more));
            g.NewGame();
            g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            g.Set(Stat.Cash, 3000, "test");
            return g;
        }
        static RoomDef Def(RoomKind k) => RoomDefs.Of(k);

        [Test] public void The_table_has_every_room_of_the_game()
        {
            Assert.AreEqual(17, RoomDefs.All.Length);
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(RoomKind)), RoomDefs.All.Select(r => r.kind));
            void Row(RoomKind k, int venue, int price, int rent) { var r = Def(k); Assert.AreEqual((venue, price, rent), (r.venue, r.price, r.rent), k.ToString()); }
            Row(RoomKind.Front, 1, 500, 10); Row(RoomKind.Toilet, 1, 600, 15); Row(RoomKind.Bar, 1, 1200, 40);
            Row(RoomKind.SlotHall, 2, 2500, 80); Row(RoomKind.Vault, 2, 2000, 30); Row(RoomKind.SecretEntrance, 2, 1800, 20); Row(RoomKind.Vip, 2, 6000, 200); Row(RoomKind.Stage, 3, 9500, 350); Row(RoomKind.Office, 2, 1500, 20); Row(RoomKind.Security, 2, 2500, 20); Row(RoomKind.Restaurant, 3, 6000, 350); Row(RoomKind.CountRoom, 2, 1500, 20); Row(RoomKind.LoadingDoor, 2, 1200, 20); Row(RoomKind.Kitchen, 3, 7000, 250); Row(RoomKind.RaceBook, 3, 3000, 50); Row(RoomKind.Terrace, 2, 1300, 25);
        }

        [Test] public void The_first_venue_sells_three_rooms_and_the_third_thirteen_a_front_and_a_restaurant()
        {
            var g = Day(out var rooms);
            CollectionAssert.AreEquivalent(new[] { RoomKind.Front, RoomKind.Toilet, RoomKind.Bar }, Rooms.OnSale.Select(r => r.kind));
            Assert.AreEqual(3, Rooms.Limit);
            foreach (var r in RoomDefs.All) if (!Rooms.OnSale.Contains(r)) Assert.IsNotNull(rooms.WhyNot(r), r.name);
            g.Core.venue = VenueDefs.Of(3).Make(); Assert.AreEqual(15, Rooms.OnSale.Count); Assert.AreEqual(13, Rooms.Limit); Assert.AreEqual("Buy the bar room first", Rooms.WhyNotHere("bar", Vector2.zero)); // 2. mekân: ClubRoomTests, 3.: CasinoVenueTests
        }

        [Test] public void A_room_costs_its_price_and_adds_its_rent()
        {
            var g = Day(out var rooms);
            Assert.AreEqual(0, Rooms.Rent);
            Assert.IsTrue(rooms.Buy(Def(RoomKind.Toilet))); Assert.AreEqual(2400, g.Cash); Assert.AreEqual(15, Rooms.Rent);
            Assert.IsTrue(rooms.Buy(Def(RoomKind.Bar))); Assert.AreEqual(1200, g.Cash); Assert.AreEqual(55, Rooms.Rent);
            Assert.IsTrue(rooms.Buy(Def(RoomKind.Front))); Assert.AreEqual(700, g.Cash); Assert.AreEqual(65, Rooms.Rent);
            // kirayı mekânınkiyle birlikte Costs keser: CostsTests, PaymentOrderTests
        }
        [Test] public void Without_rooms_there_is_no_rent_line() { var g = Day(out _); Make.PlayNight(g); Assert.AreEqual(3000, g.Cash); Assert.IsFalse(g.Report.lines.Any(l => l.why == "Rent")); }

        [Test] public void A_room_is_bought_on_the_second_press_and_the_first_one_only_asks()
        {
            var g = Day(out var rooms);
            Assert.IsFalse(rooms.Press(Def(RoomKind.Toilet))); Assert.IsTrue(rooms.Asked(Def(RoomKind.Toilet))); Assert.AreEqual(3000, g.Cash); Assert.IsFalse(Rooms.Has(RoomKind.Toilet));
            Assert.IsFalse(rooms.Press(Def(RoomKind.Bar))); Assert.IsFalse(rooms.Asked(Def(RoomKind.Toilet)), "başka odaya basınca soru ona geçer"); Assert.IsFalse(Rooms.Has(RoomKind.Bar));
            Assert.IsFalse(rooms.Press(Def(RoomKind.Toilet))); rooms.Forget(); Assert.IsFalse(rooms.Press(Def(RoomKind.Toilet)), "pencere yeniden açılınca yeniden sorar");
            Assert.IsTrue(rooms.Press(Def(RoomKind.Toilet))); Assert.IsTrue(Rooms.Has(RoomKind.Toilet)); Assert.AreEqual(2400, g.Cash); Assert.IsFalse(rooms.Asked(Def(RoomKind.Toilet)));
        }
        [Test] public void A_room_that_cannot_be_bought_is_not_asked_about() { var g = Day(out var rooms); g.Set(Stat.Cash, 100, "test"); Assert.IsFalse(rooms.Press(Def(RoomKind.Bar))); Assert.IsFalse(rooms.Asked(Def(RoomKind.Bar))); }

        // ---------- slot salonu (#960) ----------
        static Game Club(out Rooms rooms, int tier = 2)
        {
            rooms = new Rooms();
            var g = Game.Open(new GameSystem[] { rooms });
            g.NewGame();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, 50000, "test");
            return g;
        }

        [Test] public void The_slot_hall_is_not_sold_and_its_place_goes_to_the_other_rooms([Values(2, 3)] int tier)
        {
            Club(out var rooms, tier);
            Assert.IsFalse(Rooms.OnSale.Exists(r => r.kind == RoomKind.SlotHall));
            Assert.AreEqual("Not for sale", rooms.WhyNot(Def(RoomKind.SlotHall))); Assert.IsFalse(rooms.Buy(Def(RoomKind.SlotHall)));
            rooms.OpenAll();
            Assert.IsFalse(Rooms.Has(RoomKind.SlotHall)); Assert.AreEqual(Rooms.Limit - (tier == 3 ? 5 : 3), Rooms.Owned.Count, "büyük boylarla üçü (#1004, #1007, #1006), 3. mekânda mutfak (#1005) ve bahis salonuyla (#1008) beşi dışında hepsi sığar"); Assert.AreEqual(0, Rooms.Left);
        }

        [Test] public void Machines_stand_in_the_hall_and_the_bar()
        {
            Club(out var rooms); Assert.IsTrue(rooms.Buy(Def(RoomKind.Bar)));
            foreach (var type in new[] { "slot", "rocket", "mines", "videopoker" })
            {
                Assert.IsNull(Rooms.WhyNotHere(type, Vector2.zero), type); Assert.IsNull(Rooms.WhyNotHere(type, Rooms.Area(RoomKind.Bar).Value.center), type);
            }
        }

        [Test] public void An_old_slot_hall_still_works_as_a_plain_room()
        {
            var g = Club(out var rooms); int limit = Rooms.Limit;
            Assert.IsTrue(rooms.OpenOldSlotHall());
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(new GameSystem[] { rooms = new Rooms() }); g.Load(file);
            Assert.IsTrue(Rooms.Has(RoomKind.SlotHall)); Assert.IsTrue(Rooms.OnSale.Exists(r => r.kind == RoomKind.SlotHall), "kartı görünür"); Assert.AreEqual(80, Rooms.Rent);
            Assert.AreEqual(limit + 1, Rooms.Limit, "başka odanın hakkını yemez");
            var at = Rooms.Area(RoomKind.SlotHall).Value.center;
            Assert.IsNull(Rooms.WhyNotHere("slot", at)); Assert.IsNull(Rooms.WhyNotHere("roulette", at));
        }

        [Test] public void An_old_slot_hall_is_sold_for_half_and_its_things_go_in_the_box()
        {
            var g = Club(out var rooms); var hall = g.Venue.hall;
            Assert.IsTrue(rooms.OpenOldSlotHall()); Assert.IsTrue(rooms.Buy(Def(RoomKind.Bar)));
            var at = Rooms.Area(RoomKind.SlotHall).Value.center;
            void Put(string type, Vector2 p) { var d = Catalog.Get(type).NewData(); (d.id, d.x, d.z) = (hall.nextId++, p.x, p.y); hall.items.Add(d); }
            Put("slot", at); Put("hilo", Vector2.zero);
            Assert.AreEqual("A room stays with the building", rooms.WhyNotSell(RoomKind.Bar)); Assert.IsFalse(rooms.Sell(RoomKind.Bar));
            Assert.AreEqual(1250, rooms.SaleOf(RoomKind.SlotHall)); int cash = g.Cash;
            Assert.IsFalse(rooms.PressSell(RoomKind.SlotHall), "ilk basış sorar"); Assert.IsTrue(rooms.AskedSale(RoomKind.SlotHall)); Assert.AreEqual(cash, g.Cash);
            Assert.IsTrue(rooms.PressSell(RoomKind.SlotHall));
            Assert.AreEqual(cash + 1250, g.Cash); Assert.IsFalse(Rooms.Has(RoomKind.SlotHall)); Assert.IsTrue(Rooms.Has(RoomKind.Bar));
            Assert.AreEqual("slot", hall.box.Single().type); Assert.AreEqual("hilo", hall.items.Single().type);
            Assert.AreEqual("Not for sale", rooms.WhyNot(Def(RoomKind.SlotHall)), "satılınca geri alınmaz");
        }

        [Test] public void Has_and_Area_answer_other_systems()
        {
            Assert.IsFalse(Rooms.Has(RoomKind.Bar), "oyun yokken"); Assert.IsNull(Rooms.Area(RoomKind.Hall)); Assert.AreEqual(0, Rooms.Rent); Assert.IsEmpty(Rooms.Owned);
            Day(out var rooms);
            Assert.IsTrue(Rooms.Has(RoomKind.Hall)); Assert.AreEqual(new Rect(-4.5f, -4, 9, 8), Rooms.Area(RoomKind.Hall));
            Assert.IsFalse(Rooms.Has(RoomKind.Bar)); Assert.IsNull(Rooms.Area(RoomKind.Bar));
            rooms.Buy(Def(RoomKind.Bar));
            Assert.IsTrue(Rooms.Has(RoomKind.Bar)); Assert.IsFalse(Rooms.Has(RoomKind.Toilet));
            var bar = Rooms.Area(RoomKind.Bar).Value; Assert.AreEqual(4, bar.width, .001f); Assert.AreEqual(3.6f, bar.height, .001f); Assert.AreEqual(4.7f, bar.xMin, .001f, "sağ kenarda"); Assert.AreEqual(-4, bar.yMin, .001f);
            Assert.AreEqual(RoomKind.Bar, Rooms.At(bar.center)); Assert.AreEqual(RoomKind.Hall, Rooms.At(Vector2.zero)); Assert.IsNull(Rooms.At(new Vector2(0, -6)), "kapalı yer");
            CollectionAssert.AreEqual(new[] { RoomKind.Bar }, Rooms.Owned.Select(r => r.kind));
        }

        [Test] public void What_cannot_be_bought_says_why_and_changes_nothing()
        {
            var g = Day(out var rooms); string before = JsonUtility.ToJson(g.Venue.hall);
            void No(RoomKind k, string part) { int cash = g.Cash; StringAssert.Contains(part, rooms.WhyNot(Def(k))); Assert.IsFalse(rooms.Buy(Def(k))); Assert.AreEqual(cash, g.Cash); }
            g.Set(Stat.Cash, 599, "test"); No(RoomKind.Toilet, "$1 short"); g.Set(Stat.Cash, 9000, "test");
            No(RoomKind.Vip, "venue 2"); No(RoomKind.Stage, "venue 3"); No(RoomKind.Hall, "Already");
            Assert.AreEqual(before, JsonUtility.ToJson(g.Venue.hall));
            Assert.IsTrue(rooms.Buy(Def(RoomKind.Toilet))); No(RoomKind.Toilet, "Already"); Assert.AreEqual(1, g.Venue.hall.rooms.Count);
            g.OpenNight(); No(RoomKind.Bar, "by day");
        }

        [Test] public void The_building_holds_no_more_rooms_than_its_venue_allows()
        {
            var g = Day(out var rooms);
            for (int i = 0; i < Rooms.Limit; i++) g.Venue.hall.rooms.Add(new RoomZone { room = "Test" + i, x = 40 + i * 3, z = -6.2f, w = 2, d = 4, door = 40 + i * 3 });
            StringAssert.Contains("No more rooms", rooms.WhyNot(Def(RoomKind.Bar)));
        }

        [Test] public void The_toilet_waits_for_plumbing_only_when_someone_knows_about_it()
        {
            var pipes = new Pipes(); Day(out var rooms, pipes);
            Assert.AreEqual(Rooms.NeedsPlumbing, rooms.WhyNot(Def(RoomKind.Toilet))); Assert.IsNull(rooms.WhyNot(Def(RoomKind.Bar))); Assert.IsNull(rooms.WhyNot(Def(RoomKind.Front)));
            pipes.ok = true; Assert.IsNull(rooms.WhyNot(Def(RoomKind.Toilet)));
            Day(out rooms); Assert.IsNull(rooms.WhyNot(Def(RoomKind.Toilet)), "tadilat sistemi gelene kadar şart yok");
        }

        [Test] public void No_room_is_sold_before_the_first_night_has_opened()
        {
            var g = Day(out var rooms, new FirstNight()); string before = JsonUtility.ToJson(g.Venue.hall);
            foreach (var r in Rooms.OnSale) { Assert.AreEqual(FirstNight.Later, rooms.WhyNot(r)); Assert.IsFalse(rooms.Buy(r)); }
            Assert.AreEqual(3000, g.Cash); Assert.AreEqual(before, JsonUtility.ToJson(g.Venue.hall));
            g.SkipNight(); g.NextDay(); foreach (var r in Rooms.OnSale) Assert.IsTrue(rooms.Buy(r), r.name);
        }

        [Test] public void A_new_venue_starts_without_rooms() { var g = Day(out var rooms); rooms.Buy(Def(RoomKind.Bar)); g.OpenMap(); g.Set(Stat.Cash, 6000, "test"); g.MoveIn(VenueDefs.Of(2).Make(), 6000); Assert.IsFalse(Rooms.Has(RoomKind.Bar)); Assert.AreEqual(0, Rooms.Rent); }

        [Test] public void Rooms_are_saved_with_the_hall()
        {
            var g = Day(out var rooms); foreach (var k in new[] { RoomKind.Bar, RoomKind.Front, RoomKind.Toilet }) Assert.IsTrue(rooms.Buy(Def(k)));
            g.Venue.hall.items.Add(new ItemData { id = 90, type = "bar", x = 3, z = -6 });
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); string hall = JsonUtility.ToJson(g.Venue.hall);
            var h = Game.Open(new Rooms()); h.Load(file);
            Assert.AreEqual(hall, JsonUtility.ToJson(h.Venue.hall)); Assert.AreEqual(65, Rooms.Rent);
            CollectionAssert.AreEqual(new[] { RoomKind.Bar, RoomKind.Front, RoomKind.Toilet }, Rooms.Owned.Select(r => r.kind));
        }

        [Test] public void A_save_from_before_rooms_still_opens()
        {
            var g = Day(out _); g.Venue.hall.items.Add(new ItemData { id = 90, type = "bar", x = 1 });
            string json = JsonUtility.ToJson(g.ToSave()); StringAssert.Contains(",\"rooms\":[]", json);
            var h = Game.Open(new Rooms()); h.Load(JsonUtility.FromJson<SaveFile>(json.Replace(",\"rooms\":[]", "")));
            Assert.IsNotNull(h.Venue.hall.rooms); Assert.IsEmpty(h.Venue.hall.rooms); Assert.IsTrue(h.Venue.hall.items.Exists(i => i.type == "bar"));
        }
        [Test] public void A_room_this_version_does_not_know_is_harmless() { var g = Day(out _); g.Venue.hall.rooms.Add(new RoomZone { room = "Aquarium", x = 0, z = -6.2f, w = 3, d = 4 }); Assert.IsEmpty(Rooms.Owned); Assert.AreEqual(0, Rooms.Rent); }

        [Test] public void Skipping_nights_with_every_system_works_with_all_rooms()
        {
            var g = Game.Open(Game.FindSystems()); g.NewGame(); g.MoveIn(VenueDefs.Of(1).Make(), 1500); g.SkipNight(); g.NextDay(); g.Set(Stat.Cash, 9000, "test"); Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water)), "tuvalet su ister"); foreach (var r in Rooms.OnSale) Assert.IsTrue(g.Find<Rooms>().Buy(r));
            for (int i = 0; i < 3; i++) { /* ilk gece yalnız kahvehane tarafı: ötekiler yapılıyor (#1163) */ g.SkipNight(); Assert.AreEqual(-((i == 0 ? 10 : 65) + CostNumbers.Rent[0]), g.Report.lines.Where(l => l.why == "Rent").Sum(l => l.amount)); g.NextDay(); }
        }
    }

    /// Odalar gerçek salonda: bina büyür, eskiler yerinde kalır, herkes her odaya yürür.
    /// Ön kenarda yan yana duran odalar. 1. mekânda odalar üç kenara dağıldığı için (#986, RoomEdgesTests) küçük salon burada kulübün görünüşüyle kurulur: kuralları öteki mekânlarınkidir.
    public class RoomHallTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; Game g; Rooms rooms; Shop shop; Staff staff;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; oldWorld = World.I; oldCrowd = Crowd.I; world = World.I = new GameObject("TestWorld").AddComponent<World>(); crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
            rooms = new Rooms(); shop = new Shop(); staff = new Staff(); g = Game.Open(rooms, shop, staff, new ItemShop()); g.NewGame(); g.MoveIn(VenueDefs.Of(1).Make(), 1500); g.Venue.hall.room.look = 2; g.Venue.hall.room.w = 10.6f; g.Set(Stat.Cash, 9000, "test");
            world.Apply(g.Venue.hall, false); world.ClearUndo(); shop.Settle();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; shop.Settle(); }; // GameRunner.HallChanged
        }
        [TearDown] public void Down() { Game.Close(); GameMode.OldMenu = false; Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject); World.I = oldWorld; Crowd.I = oldCrowd; }

        static RoomDef Def(RoomKind k) => RoomDefs.Of(k);
        void Buy(params RoomKind[] kinds) { foreach (var k in kinds) { Assert.IsNull(rooms.WhyNot(Def(k)), k.ToString()); Assert.IsTrue(rooms.Buy(Def(k))); } }
        static ItemData New(string type, float x, float z, float rot = 0) { var d = Catalog.Get(type).NewData(); d.x = x; d.z = z; d.rot = rot; return d; }
        PlacedItem Put(string type, float x, float z, float rot = 0) { var d = New(type, x, z, rot); world.ClampToRoom(d); Assert.IsTrue(world.CanPlace(d, out var why), $"{type}: {why}"); return world.Add(d); }
        bool Walk(Vector2 to) => world.nav.FindPath(crowd.DoorInside, to, new List<Vector2>()) && world.nav.Region(to) == world.nav.Region(crowd.DoorInside);
        /// Eşyaların kaydı ve sahnedeki yeri.
        string Things() => string.Join("\n", world.data.items.Select(i => JsonUtility.ToJson(i) + world.items[i.id].transform.position.ToString("F4") + world.items[i.id].transform.rotation.ToString("F4")));

        static IEnumerable<RoomKind[]> Orders()
        {
            var k = new[] { RoomKind.Toilet, RoomKind.Bar, RoomKind.Front };
            foreach (var a in k) foreach (var b in k) foreach (var c in k) if (a != b && b != c && a != c) yield return new[] { a, b, c };
        }

        [Test] public void Three_rooms_in_any_order_move_nothing_and_are_all_reachable([ValueSource(nameof(Orders))] RoomKind[] order)
        {
            Put("hilo", -1.6f, 1.2f); Put("barbut", -.9f, -2f); Put("plant", 1.6f, -3.7f);
            string things = Things(); var door = crowd.DoorInside; var outside = crowd.DoorOutside; float street = Street.RoadX; var frame = world.WallFrame(World.DoorWall); int cash = g.Cash;
            for (int i = 0; i < 3; i++)
            {
                Buy(order[i]); cash -= Def(order[i]).price; Assert.AreEqual(cash, g.Cash);
                Assert.AreEqual(things, Things(), "eşyalar yerinde"); Assert.AreEqual(door, crowd.DoorInside); Assert.AreEqual(outside, crowd.DoorOutside); Assert.AreEqual(street, Street.RoadX); Assert.AreEqual(frame, world.WallFrame(World.DoorWall));
                Assert.AreEqual((10.6f, 8f), (world.data.room.w, world.data.room.d), "salonun ölçüsü değişmez"); Assert.AreEqual(Rect.MinMaxRect(-5.3f, -8.2f, 5.3f, 4), HallPlan.All(world.data));
                for (int j = 0; j <= i; j++) { var r = Rooms.Area(order[j]).Value; foreach (var p in new[] { r.center, new Vector2(r.xMin + .5f, r.yMin + .5f), new Vector2(r.xMax - .5f, r.yMax - .5f) }) Assert.IsTrue(Walk(p), $"{order[j]} {p}"); }
                for (int j = i + 1; j < 3; j++) { var lot = Rooms.Lot(order[j]).Value; Assert.IsFalse(world.nav.IsFree(lot.center), "alınmamış yer kapalı"); }
            }
            Assert.IsEmpty(HallPlan.Between(world.data).Where(HallPlan.IsClosed), "üç oda ön kenarı doldurur");
        }

        [Test] public void Street_door_moves_but_the_hall_entry_stays_clear()
        {
            world.data.room.look = 1;
            var inside = crowd.DoorInside;
            var outside = crowd.DoorOutside;
            Assert.AreEqual(-world.data.room.w / 2 - 1.2f, outside.x, .001f);
            Buy(RoomKind.Front);
            var shop = Rooms.Area(RoomKind.Front).Value;
            Assert.AreEqual(inside, crowd.DoorInside);
            Assert.AreEqual(outside.x - 2.6f, crowd.DoorOutside.x, .001f);
            Assert.IsTrue(world.nav.LineFree(new Vector2(shop.xMin + .4f, 0), inside));
            Assert.IsTrue(Walk(shop.center));
            foreach (float z in new[] { -.7f, 0, .7f })
                Assert.IsFalse(world.CanPlace(New("plant", shop.center.x, z), out _));
            Assert.IsFalse(world.CanPlace(New("plant", inside.x, 0), out _));
            Assert.IsTrue(world.CanPlace(New("plant", shop.center.x, -1.5f), out _));
            foreach (float u in new[] { 0f, 1.6f })
            {
                var clock = New("clock", 0, 0);
                (clock.host, clock.u, clock.h) = (-4, u, 1.5f);
                Assert.IsFalse(world.CanPlace(clock, out _));
            }
        }

        [Test] public void The_doorway_goes_where_the_hall_is_free()
        {
            var bar = Rooms.Lot(RoomKind.Bar).Value; Assert.IsNotNull(HallPlan.FindDoor(world.data, bar));
            var middle = HallPlan.FindDoor(world.data, bar).Value; Put("plant", middle, -3.7f); Buy(RoomKind.Bar); var zone = world.data.rooms[0]; Assert.Greater(Mathf.Abs(zone.door - middle), .5f, "kapı saksının yanına kayar"); Assert.IsTrue(Walk(bar.center));
            Assert.GreaterOrEqual(zone.door - HallPlan.Doorway / 2, bar.xMin); Assert.LessOrEqual(zone.door + HallPlan.Doorway / 2, bar.xMax);
        }
        [Test] public void A_wall_full_of_furniture_refuses_the_room_and_takes_no_money()
        {
            var lot = Rooms.Lot(RoomKind.Toilet).Value; Put("jukebox", lot.center.x - .4f, -3.7f); Put("jukebox", lot.center.x + .6f, -3.7f); int cash = g.Cash;
            StringAssert.Contains("space for its door", rooms.WhyNot(Def(RoomKind.Toilet))); Assert.IsFalse(rooms.Buy(Def(RoomKind.Toilet))); Assert.AreEqual(cash, g.Cash); Assert.IsEmpty(world.data.rooms);
            world.Remove(world.data.items[^1].id); world.Remove(world.data.items[^1].id); Buy(RoomKind.Toilet);
        }
        [Test] public void Something_hanging_on_the_wall_that_opens_must_come_down_first()
        {
            var d = New("clock", 0, 0); d.host = -3; d.u = 2; Assert.IsTrue(world.CanPlace(d, out _)); var p = world.Add(d); StringAssert.Contains("hangs", rooms.WhyNot(Def(RoomKind.Bar)));
            world.Remove(p.data.id); Buy(RoomKind.Bar);
        }

        // ---------- eşyalar ----------
        [Test] public void A_bar_counter_goes_only_into_the_bar_and_washroom_things_only_into_the_toilet()
        {
            void No(ItemData d, string part) { world.ClampToRoom(d); Assert.IsFalse(world.CanPlace(d, out var why), d.type); StringAssert.Contains(part, why); }
            No(New("bar", 0, 0), "Buy the bar"); No(New("wc", 0, 0), "Buy the toilet"); Assert.IsFalse(ItemShop.FindSpot(world, New("wc", 0, 0)));
            Buy(RoomKind.Toilet, RoomKind.Bar, RoomKind.Front); var bar = Rooms.Area(RoomKind.Bar).Value; var toilet = Rooms.Area(RoomKind.Toilet).Value; var front = Rooms.Area(RoomKind.Front).Value;
            No(New("bar", 0, 0), "goes in the bar"); No(New("bar", front.center.x, front.center.y, 90), "goes in the bar"); No(New("wc", bar.center.x, bar.center.y), "goes in the toilet"); No(New("wc", 0, 0), "goes in the toilet");
            Assert.IsTrue(bar.Contains(Flat(Put("bar", bar.center.x, bar.yMin + 1.2f)))); Assert.IsTrue(toilet.Contains(Flat(Put("wc", toilet.xMax - .4f, toilet.yMin + .6f, 90))));
            var found = New("wc", 0, 0); Assert.IsTrue(ItemShop.FindSpot(world, found), "deneme menüsü odayı kendisi bulur"); Assert.AreEqual(RoomKind.Toilet, Rooms.At(new Vector2(found.x, found.z)));
            foreach (var type in new[] { "hilo", "sofa", "plant" }) foreach (var r in new[] { bar, front }) { var d = New(type, r.center.x, r.yMin + 1); world.ClampToRoom(d); if (r == front && type == "hilo") d = New("tea", r.center.x, r.yMin + .5f); var o = world.CanPlace(d, out var why); if (r == front) Assert.IsTrue(o, $"{type}: {why}"); }
        }
        static Vector2 Flat(PlacedItem p) => new(p.data.x, p.data.z);

        [Test] public void Things_stay_inside_one_room()
        {
            Buy(RoomKind.Bar, RoomKind.Toilet); var bar = Rooms.Area(RoomKind.Bar).Value; var toilet = Rooms.Area(RoomKind.Toilet).Value;
            foreach (var type in new[] { "plant", "round", "rug", "sofa" })
                for (float x = -5.2f; x < 5.3f; x += .45f) for (float z = -8.1f; z < 4; z += .45f)
                {
                    var d = New(type, x, z); world.ClampToRoom(d); var f = PlacedItem.FootprintOf(d, Catalog.Build(d)); var home = HallPlan.At(world.data, f.c); var e = f.Extents; if (e.x * 2 > home.width || e.y * 2 > home.height) continue;
                    Assert.IsTrue(f.c.x - e.x > home.xMin - .01f && f.c.x + e.x < home.xMax + .01f && f.c.y - e.y > home.yMin - .01f && f.c.y + e.y < home.yMax + .01f, $"{type} {x} {z}"); Assert.That(home, Is.EqualTo(bar).Or.EqualTo(toilet).Or.EqualTo(HallPlan.Hall(world.data)));
                }
            Assert.IsFalse(world.CanPlace(New("plant", (bar.xMin + toilet.xMax) / 2, -6), out _), "duvarın üstüne"); Assert.IsFalse(world.CanPlace(New("plant", -3.5f, -6), out _), "kapalı yere"); Assert.IsFalse(world.CanPlace(New("plant", bar.center.x, -4.1f), out _), "iki odaya birden");
        }
        [Test] public void A_doorway_cannot_be_blocked()
        {
            Buy(RoomKind.Toilet); float door = world.data.rooms[0].door; foreach (float z in new[] { -3.7f, -4.5f }) { Assert.IsFalse(world.CanPlace(New("plant", door, z), out var why)); StringAssert.Contains("doorway", why); } Assert.IsTrue(world.CanPlace(New("plant", door, -3f), out _));
        }
        [Test] public void Things_hang_on_the_outer_wall_of_a_room_but_not_over_a_closed_lot()
        {
            bool Hang(float u, float clamped) { var d = New("neon", 0, 0); d.host = -2; d.h = 2.4f; d.u = world.ClampU(d, u, World.WallHalf(d).x); Assert.AreEqual(clamped, d.u, .001f); return world.CanPlace(d, out _); }
            float half = World.WallHalf(New("neon", 0, 0)).x; Assert.IsTrue(Hang(6, 4 - half), "oda yokken salonun köşesinde kalır"); Buy(RoomKind.Toilet); Assert.IsTrue(Hang(6, 4 - half), "barın yeri henüz kapalı"); Buy(RoomKind.Bar); Assert.IsTrue(Hang(6, 6));
            var over = New("neon", 0, 0); over.host = -2; over.u = 4.1f; Assert.IsFalse(world.CanPlace(over, out _), "iç duvarın üstüne taşamaz");
            Buy(RoomKind.Front); var glass = New("clock", 0, 0); glass.host = -4; glass.u = Rooms.Area(RoomKind.Front).Value.center.y; Assert.IsFalse(world.CanPlace(glass, out _), "vitrinin camına asılmaz");
        }
        [Test] public void Rotating_or_moving_a_thing_in_the_hall_works_as_before() { Buy(RoomKind.Bar); var p = Put("hilo", 0, 1); var d = p.data.Clone(); d.rot = 90; world.ClampToRoom(d); Assert.IsTrue(world.CanPlace(d, out var why), why); world.Replace(d); Assert.AreEqual(90, world.items[d.id].data.rot); world.Undo(); Assert.AreEqual(0, world.items[d.id].data.rot); Assert.IsTrue(Rooms.Has(RoomKind.Bar)); }

        // ---------- duvarlar satılmaz ----------
        [Test] public void Room_walls_are_not_things_so_they_cannot_be_sold_dragged_or_undone()
        {
            Put("plant", 0, 2); int items = world.data.items.Count; Buy(RoomKind.Toilet, RoomKind.Bar, RoomKind.Front); int cash = g.Cash;
            Assert.AreEqual(items, world.data.items.Count); Assert.IsFalse(world.data.items.Exists(i => Catalog.Get(i.type).partition)); Assert.AreEqual(items, world.items.Count);
            Assert.IsEmpty(world.room.GetComponentsInChildren<Collider>(), "fareyle seçilecek bir duvar yok");
            var all = world.data.items.ToArray(); foreach (var i in all) world.Remove(i.id); Assert.AreEqual(3, world.data.rooms.Count, "salon boşalsa da odalar durur"); Assert.Greater(g.Cash, cash); foreach (var _ in all) world.Undo(); Assert.AreEqual(cash, g.Cash);
            while (world.CanUndo) world.Undo(); Assert.AreEqual(3, world.data.rooms.Count, "oda alma geri alınmaz");
        }

        // ---------- oda alınca geri alma listesi ----------
        bool Has(string type) => world.data.items.Exists(i => i.type == type);

        [Test] public void Buying_a_room_keeps_the_undo_list_and_undo_leaves_the_room_and_the_cash_right()
        {
            int start = g.Cash; Put("plant", 0, 2); int plant = start - g.Cash; Assert.Greater(plant, 0);
            Buy(RoomKind.Toilet); Assert.IsTrue(world.CanUndo, "saksı hâlâ geri alınır");
            world.Undo(); Assert.IsFalse(Has("plant")); Assert.IsTrue(Rooms.Has(RoomKind.Toilet)); Assert.AreEqual(start - 600, g.Cash); Assert.IsFalse(world.CanUndo, "odanın kendisi listede değil"); Assert.IsTrue(Walk(Rooms.Area(RoomKind.Toilet).Value.center));
            world.Redo(); Assert.IsTrue(Has("plant")); Assert.IsTrue(Rooms.Has(RoomKind.Toilet)); Assert.AreEqual(start - 600 - plant, g.Cash);
        }
        [Test] public void Buying_a_room_drops_what_could_be_redone()
        {
            Put("plant", 0, 2); world.Undo(); Assert.IsTrue(world.CanRedo); Buy(RoomKind.Toilet); Assert.IsFalse(world.CanRedo);
        }
        [Test] public void Undo_never_puts_a_thing_back_into_the_new_doorway()
        {
            float door = HallPlan.FindDoor(world.data, Rooms.Lot(RoomKind.Toilet).Value).Value; int start = g.Cash;
            var d = Put("plant", door, -3.7f).data.Clone(); d.x = 3; d.z = 2; world.Replace(d); Buy(RoomKind.Toilet); Assert.AreEqual(door, world.data.rooms[0].door, .001f);
            world.Undo(); Assert.IsFalse(Has("plant"), "kapının önündeki hâl atlanır"); Assert.AreEqual(start - 600, g.Cash); Assert.IsTrue(Rooms.Has(RoomKind.Toilet));
        }
        [Test] public void Undo_never_hangs_a_thing_back_on_the_wall_that_opened()
        {
            var d = New("clock", 0, 0); d.host = -3; d.u = 2; int start = g.Cash; world.Remove(world.Add(d).data.id); Buy(RoomKind.Bar);
            world.Undo(); Assert.IsFalse(world.data.items.Exists(i => i.host == -3), "açılan duvarda bir şey kalmaz"); Assert.IsTrue(Rooms.Has(RoomKind.Bar)); Assert.AreEqual(start - 1200, g.Cash);
        }
        /// Geri alma, 1. mekânda başka kenarda açılan kapıyı ve duvarı da kapatmaz (#986).
        [TestCase(RoomKind.Toilet)] [TestCase(RoomKind.Bar)] public void Undo_leaves_a_door_on_another_side_free(RoomKind kind)
        {
            world.data.room.look = 1; float width = Rooms.Sizes(kind)[0]; var zone = RoomEdges.Find(world.data, kind.ToString(), width, out _); Assert.AreNotEqual(0, zone.edge);
            var at = HallPlan.AtDoor(world.data, zone, .4f); var d = Put("plant", at.x, at.y).data.Clone(); d.x = 0; d.z = 0; world.Replace(d);
            var c = New("clock", 0, 0); c.host = -HallPlan.WallOf(zone.edge, 2) - 1; c.u = zone.edge == HallPlan.AtBack ? zone.x : -zone.z; world.Remove(world.Add(c).data.id);
            Assert.IsTrue(rooms.Buy(Def(kind), width)); var now = world.data.rooms[0]; Assert.AreEqual((zone.edge, zone.door), (now.edge, now.door));
            while (world.CanUndo) world.Undo();
            Assert.IsTrue(Rooms.Has(kind)); Assert.IsFalse(world.data.items.Exists(i => i.id == c.id)); Assert.IsFalse(Has("plant")); Assert.IsTrue(Walk(Rooms.Area(kind).Value.center));
        }
        [Test] public void Repainting_the_hall_keeps_the_rooms() { Buy(RoomKind.Bar); var r = world.data.room; world.SetRoom(new RoomData { w = r.w, d = r.d, wall = 0, wood = 3, floor = 5, look = r.look }, true); Assert.IsTrue(Rooms.Has(RoomKind.Bar)); Assert.AreEqual(-8.2f, HallPlan.All(world.data).yMin, .001f); Assert.IsTrue(Walk(Rooms.Area(RoomKind.Bar).Value.center)); }

        // ---------- kayıt ----------
        [Test] public void Saving_and_opening_brings_back_the_same_building()
        {
            Buy(RoomKind.Toilet, RoomKind.Bar, RoomKind.Front); var bar = Rooms.Area(RoomKind.Bar).Value; Put("bar", bar.center.x, bar.yMin + 1.2f); Put("wc", 1.1f, -7.6f, 90); var neon = New("neon", 0, 0); neon.host = -2; neon.u = 6.2f; Assert.IsTrue(world.CanPlace(neon, out _)); world.Add(neon);
            string things = Things(), hall = JsonUtility.ToJson(world.data); int cash = g.Cash; var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            foreach (var p in world.items.Values.ToArray()) Object.DestroyImmediate(p.gameObject); world.items.Clear();
            shop = new Shop(); g = Game.Open(new Rooms(), shop, new Staff(), new ItemShop()); g.Load(file); world.Apply(g.Venue.hall, false); shop.Settle();
            Assert.AreEqual(hall, JsonUtility.ToJson(world.data)); Assert.AreEqual(things, Things()); Assert.AreEqual(cash, g.Cash); foreach (var k in new[] { RoomKind.Toilet, RoomKind.Bar, RoomKind.Front }) Assert.IsTrue(Walk(Rooms.Area(k).Value.center + new Vector2(0, 1.2f)), k.ToString());
        }

        /// Bar odasından önceki kayıt: tezgâh salonda kalır, çalışır, satılır; taşınırsa yalnız bara gider.
        [Test] public void A_bar_counter_from_before_the_bar_room_keeps_working()
        {
            var hall = world.data; hall.items.Add(New("bar", 0, 2)); hall.items[^1].id = hall.nextId++; world.Apply(hall, false); var p = world.items[hall.nextId - 1]; staff.ForceHire(Role.Bartender);
            Assert.IsNull(g.OutOfUse(p.data)); Assert.IsNotNull(p.transform); Assert.IsFalse(world.CanPlace(p.data, out _)); string at = JsonUtility.ToJson(p.data);
            Buy(RoomKind.Bar); Assert.AreEqual(at, JsonUtility.ToJson(world.items[p.data.id].data)); Assert.IsNull(g.OutOfUse(p.data));
            var moved = p.data.Clone(); var bar = Rooms.Area(RoomKind.Bar).Value; (moved.x, moved.z) = (bar.center.x, bar.yMin + 1.2f); Assert.IsTrue(world.CanPlace(moved, out var why), why);
            int cash = g.Cash; world.Remove(p.data.id); Assert.Greater(g.Cash, cash);
        }

        // ---------- yürümek ----------
        /// Duvar dibindeki koltuğa arkadaki odadan geçilmez.
        [Test] public void Guests_reach_a_seat_by_the_wall_from_their_own_room()
        {
            foreach (var i in world.data.items.Where(i => i.type is "round" or "soba").ToArray()) world.Remove(i.id); Buy(RoomKind.Toilet, RoomKind.Bar); float at = -3; bool Fits() { var d = New("hilo", at, -4); world.ClampToRoom(d); return world.CanPlace(d, out _); } while (at < 4 && !Fits()) at += .1f; var table = Put("hilo", at, -4); Assert.Less(table.Footprint.c.y - table.Footprint.Extents.y, -3.99f, "masa duvara dayalı"); int sat = 0;
            foreach (var s in table.seats)
            {
                if (s.IsStaff || !Agent.Reachable(s)) continue; var a = new GameObject("Guest").AddComponent<Agent>(); a.transform.SetParent(crowd.transform); a.Init(Role.Guest, new Vector2(-2, .5f), true); crowd.all.Add(a); a.brain = x => x.Halt(Act.Idle, 1); Assert.IsTrue(a.GoToSeat(s));
                for (int i = 0; i < 800 && !a.Using; i++) { a.Step(.05f); Assert.Greater(a.transform.position.z, -4, "salondan çıkmadan oturur"); } Assert.IsTrue(a.Using); sat++; crowd.all.Remove(a); s.user = null; Object.DestroyImmediate(a.gameObject);
            }
            Assert.GreaterOrEqual(sat, 4);
        }

        /// Çay ocağının başındaki yer barmeni çekmesin: House Edge'de o yalnız bar tezgâhında durur.
        [Test] public void The_bartender_stands_behind_the_bar_counter()
        {
            Assert.IsTrue(world.data.items.Exists(i => i.type == "tea")); Buy(RoomKind.Bar); var bar = Rooms.Area(RoomKind.Bar).Value; Put("bar", bar.center.x, bar.yMin + 1.2f); var w = staff.ForceHire(Role.Bartender); StaffFloor.Sync(true);
            Assert.AreEqual("bar", crowd.all.Single(a => a.worker == w).seat.item.data.type);
        }

        // ---------- eski modlar ----------
        [Test] public void The_tea_stove_keeps_its_place_for_staff_in_the_old_modes()
        {
            var tea = world.items.Values.Single(p => p.data.type == "tea"); Assert.IsEmpty(tea.seats); foreach (var p in world.items.Values.ToArray()) Object.DestroyImmediate(p.gameObject); world.items.Clear(); Game.Close(); world.Apply(StoryHall.BackRoom(), false); Assert.AreEqual(SeatKind.Bartender, world.items.Values.Single(p => p.data.type == "tea").seats.Single().spec.kind);
        }
        [Test] public void Halls_without_rooms_are_the_same_as_before()
        {
            Game.Close();
            foreach (var l in new[] { SampleHall.Make(), StoryHall.Make(), StoryHall.BackRoom() })
            {
                foreach (var p in world.items.Values.ToArray()) Object.DestroyImmediate(p.gameObject); world.items.Clear(); world.Apply(l, false); float w = l.room.w, d = l.room.d;
                Assert.AreEqual(-w / 2 - 3.45f, Street.RoadX, .001f);
                Assert.AreEqual(new Rect(-w / 2, -d / 2, w, d), HallPlan.All(l)); Assert.IsEmpty(HallPlan.Blocks(l)); for (int i = 0; i < 4; i++) { float half = world.WallLength(i) / 2; CollectionAssert.AreEqual(new[] { (-half, half) }, HallPlan.Spans(l, i)); }
                Assert.AreEqual(new Vector3(0, 0, -d / 2), world.WallFrame(2).pos); var plain = new NavGrid(); plain.Rebuild(l.room, world.items.Values.SelectMany(p => p.NavBlocks())); for (float x = -w / 2 - 1; x < w / 2 + 1; x += .1f) for (float z = -d / 2 - 1; z < d / 2 + 1; z += .1f) Assert.AreEqual(plain.Region(new Vector2(x, z)), world.nav.Region(new Vector2(x, z)));
                Assert.IsTrue(world.CanPlace(New("bar", 0, 0), out _) || world.data.items.Count > 0); Assert.IsNull(Rooms.WhyNotHere("bar", Vector2.zero), "eski modlarda tezgâh serbest");
            }
        }
    }
}
