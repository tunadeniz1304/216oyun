using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Odanın boyunu ve yerini oyuncu seçer (#444).
    public class RoomOrderTests
    {
        Game g;
        Rooms Shop => g.Find<Rooms>();
        LayoutData Hall => g.Venue.hall;
        static RoomDef Def(RoomKind k) => Rooms.Def(k);

        [TearDown] public void Down() => Game.Close();

        void Open(int tier = 2, int cash = 90000)
        {
            g = Game.Open(new Rooms());
            g.NewGame();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, cash, "test");
        }
        void Buy(RoomKind k, float width) { if (k == RoomKind.SlotHall) { Assert.IsTrue(Shop.OpenOldSlotHall(width)); return; } Assert.IsNull(Shop.WhyNot(Def(k), width), $"{k} {width}"); Assert.IsTrue(Shop.Buy(Def(k), width)); }
        ItemData Put(string type, float x, float z) { var d = Catalog.Get(type).NewData(); (d.id, d.x, d.z) = (Hall.nextId++, x, z); Hall.items.Add(d); return d; }
        RoomZone Zone(RoomKind k) => Hall.rooms.Find(z => z.room == k.ToString());
        /// Tablo ölçüsüyle salonu dolduran odalar. Müdür odası tablonun dışındadır (#845, BossOfficeTests).
        static RoomKind[] Kinds(int tier) => RoomDefs.Lots(tier).Select(l => l.room).Where(k => !RoomDefs.Extra(k)).ToArray();
        string Order => string.Join(" ", RoomOrder.Sorted(Hall).Select(z => z.room));

        /// Odalar salonun eninde, birbirine değmeden ve hepsine girişten yürünür.
        void Sound(string when)
        {
            var h = HallPlan.Hall(Hall); float at = h.xMin - HallPlan.Wall;
            foreach (var z in RoomOrder.Sorted(Hall))
            {
                var r = HallPlan.Of(z);
                Assert.GreaterOrEqual(r.xMin, at + HallPlan.Wall - .01f, $"{when}: {z.room} komşusunun içinde"); at = r.xMax;
                Assert.That(z.door, Is.InRange(r.xMin + HallPlan.Doorway / 2, r.xMax - HallPlan.Doorway / 2), $"{when}: {z.room} kapısı");
                Assert.Greater(RoomOrder.Reach(Hall, z.room), 40, $"{when}: {z.room} yürünmüyor");
            }
            Assert.LessOrEqual(at, h.xMax + .01f, when);
        }

        // ---------- boylar ----------
        [Test] public void Each_first_venue_room_fits_its_own_side()
        {
            Open(1);
            foreach (var lot in RoomDefs.Lots(1))
            {
                Assert.GreaterOrEqual(lot.small, HallPlan.Doorway + .4f);
                Assert.LessOrEqual(lot.small, lot.width);
                Assert.GreaterOrEqual(lot.large, lot.width);
                Buy(lot.room, lot.large);
            }
            Assert.AreEqual(3, Hall.rooms.Select(z => z.edge).Distinct().Count());
        }

        [TestCase(2)] [TestCase(3)] public void Every_room_fits_small_but_not_every_room_fits_large(int tier)
        {
            float w = VenueDefs.Of(tier).hall().room.w; var lots = RoomDefs.Lots(tier).Where(l => !RoomDefs.Extra(l.room)).ToArray();
            Assert.LessOrEqual(RoomDefs.Lots(tier).Where(l => l.room is not (RoomKind.Security or RoomKind.CountRoom or RoomKind.LoadingDoor or RoomKind.Kitchen or RoomKind.RaceBook or RoomKind.Terrace)).Sum(l => l.small + HallPlan.Wall) - HallPlan.Wall, w + .01f, "küçük boylarla müdür odası da sığar");
            float Sum(System.Func<RoomLot, float> size) => lots.Sum(size) + (lots.Length - 1) * HallPlan.Wall;
            Assert.AreEqual(w, Sum(l => l.width), .01f, "tablo salonu doldurur");
            Assert.Less(Sum(l => l.small), w); Assert.Greater(Sum(l => l.large), w + .5f);
            Assert.IsTrue(lots.Any(l => l.large > l.small && Sum(x => x.room == l.room ? x.large : x.small) <= w + .01f), "en az bir oda büyük alınıp ötekiler de sığar");
            foreach (var l in lots) { Assert.GreaterOrEqual(l.small, HallPlan.Doorway + .4f); Assert.LessOrEqual(l.small, l.width); Assert.GreaterOrEqual(l.large, l.width); if (l.room == RoomKind.Stage) Assert.GreaterOrEqual(l.small, StageRoom.Narrowest); }
        }

        [Test] public void Price_and_rent_grow_with_the_room()
        {
            Open(); var vip = Def(RoomKind.Vip);
            CollectionAssert.AreEqual(new[] { 4f, 6.4f }, Rooms.Sizes(RoomKind.Vip)); CollectionAssert.AreEqual(new[] { 2f }, Rooms.Sizes(RoomKind.Vault));
            Assert.AreEqual((6000, 200), (Rooms.PriceOf(vip, 0), Rooms.RentOf(vip, 0))); Assert.AreEqual((6000, 200), (Rooms.PriceOf(vip, 5.2f), Rooms.RentOf(vip, 5.2f)));
            Assert.AreEqual((4600, 155), (Rooms.PriceOf(vip, 4), Rooms.RentOf(vip, 4))); Assert.AreEqual((7400, 245), (Rooms.PriceOf(vip, 6.4f), Rooms.RentOf(vip, 6.4f)));
            int cash = g.Cash; Buy(RoomKind.Vip, 6.4f); Assert.AreEqual(cash - 7400, g.Cash); Assert.AreEqual(245, Rooms.Rent); Assert.AreEqual(6.4f, Zone(RoomKind.Vip).w);
            Assert.AreEqual(200, Rooms.RentOf(new RoomZone { room = "Vip", w = 5.2f }, 2), "eski kayıttaki oda"); Assert.AreEqual(200, Rooms.RentOf(new RoomZone { room = "Vip" }, 2));
        }

        [Test] public void The_other_size_asks_again()
        {
            Open(); var bar = Def(RoomKind.Bar);
            Assert.IsFalse(Shop.Press(bar, 3)); Assert.IsTrue(Shop.Asked(bar, 3)); Assert.IsFalse(Shop.Asked(bar, 4.4f));
            Assert.IsFalse(Shop.Press(bar, 4.4f), "öteki boy yeniden sorar"); Assert.IsTrue(Shop.Press(bar, 4.4f)); Assert.AreEqual(4.4f, Zone(RoomKind.Bar).w);
        }

        [Test] public void Large_rooms_leave_no_space_for_the_last_one()
        {
            Open(); foreach (var k in new[] { RoomKind.Vip, RoomKind.SlotHall, RoomKind.Bar }) Buy(k, Rooms.Sizes(k)[1]);
            Sound("üç büyük"); Assert.AreEqual(20 - 16.2f - .6f, RoomOrder.Free(Hall), .01f);
            Buy(RoomKind.Toilet, 2); int cash = g.Cash;
            Assert.AreEqual(RoomOrder.NoSpace, Shop.WhyNot(Def(RoomKind.Vault), 2)); Assert.IsFalse(Shop.Buy(Def(RoomKind.Vault), 2)); Assert.AreEqual(cash, g.Cash); Assert.IsNull(Rooms.Preview(RoomKind.Vault, 2));
        }

        // ---------- yer ----------
        [Test] public void Old_rooms_stay_where_they_are_and_new_ones_fill_the_gaps()
        {
            Open(); foreach (var k in new[] { RoomKind.Bar, RoomKind.Vip }) Assert.IsTrue(Shop.Buy(Def(k))); // tablodaki yeri: eski kayıt
            Assert.AreEqual(Rooms.Lot(RoomKind.Bar), Rooms.Area(RoomKind.Bar)); Assert.AreEqual(Rooms.Lot(RoomKind.Vip), Rooms.Area(RoomKind.Vip));
            string before = JsonUtility.ToJson(Zone(RoomKind.Bar)) + JsonUtility.ToJson(Zone(RoomKind.Vip));
            Buy(RoomKind.SlotHall, 5.4f); Assert.AreEqual(before, JsonUtility.ToJson(Zone(RoomKind.Bar)) + JsonUtility.ToJson(Zone(RoomKind.Vip)), "aradaki boşluğa sığdı"); Sound("boşluk");
        }

        [Test] public void Rooms_close_up_when_the_free_space_is_in_pieces()
        {
            Open(); Assert.IsTrue(Shop.Buy(Def(RoomKind.Bar))); Assert.IsTrue(Shop.Buy(Def(RoomKind.Vault)));
            var plant = Put("plant", Rooms.Area(RoomKind.Vault).Value.xMin + .4f, Rooms.Area(RoomKind.Vault).Value.yMin + 3.2f);
            float inside = plant.x - Rooms.Area(RoomKind.Vault).Value.xMin;
            Buy(RoomKind.Vip, 6.4f); Sound("ilk boşluk"); Buy(RoomKind.SlotHall, 5.4f); Sound("sıkıştı");
            Assert.AreEqual(inside, plant.x - Rooms.Area(RoomKind.Vault).Value.xMin, .001f, "eşya odasıyla kayar"); Assert.AreEqual(4, Hall.rooms.Count);
        }

        [Test] public void The_coffee_house_always_faces_the_street()
        {
            Open(1); Buy(RoomKind.Bar, 3); Buy(RoomKind.Toilet, 2); Assert.AreEqual("Toilet Bar", Order, "önce arka, sonra sağ kenar");
            Assert.AreEqual(-7.1f, Rooms.Preview(RoomKind.Front, 4.4f).Value.xMin, .001f);
            Buy(RoomKind.Front, 4.4f); Assert.AreEqual("Front Toilet Bar", Order);
            Assert.AreEqual("", Shop.WhyNotSwap(RoomKind.Front, 1)); Assert.AreEqual("", Shop.WhyNotSwap(RoomKind.Toilet, -1)); Assert.IsTrue(Shop.Swap(RoomKind.Bar, -1)); Assert.AreEqual("Front Bar Toilet", Order);
        }
        [Test] public void Nothing_hangs_where_the_shop_window_opens()
        {
            Open(1); Buy(RoomKind.Bar, 3); var clock = Put("clock", 0, 0); (clock.host, clock.u) = (-4, 1.6f);
            Assert.AreEqual(RoomEdges.Hung, Shop.WhyNot(Def(RoomKind.Front), 4.4f)); Hall.items.Remove(clock); Assert.IsNull(Shop.WhyNot(Def(RoomKind.Front), 4.4f));
        }

        // ---------- komşusuyla yer değiştirme ----------
        [Test] public void A_room_moves_with_everything_in_it()
        {
            Open(); Buy(RoomKind.Toilet, 2); Buy(RoomKind.Bar, 4.4f); Buy(RoomKind.Vip, 4);
            var bar = Rooms.Area(RoomKind.Bar).Value; var counter = Put("bar", bar.center.x, bar.yMin + 1.4f); var sofa = Put("plant", 0, 0); var neon = Put("neon", 0, 0); (neon.host, neon.u) = (-3, -bar.center.x);
            Hall.tiles.Add(new FloorTile { room = "Bar", x = 1, z = 2, floor = 3 }); Hall.paints.Add(new WallPaint { room = "Bar", wall = 13, i = 1, color = 2 });
            float at = counter.x - bar.xMin, door = Zone(RoomKind.Bar).door - bar.xMin; string before = JsonUtility.ToJson(Hall);

            Assert.IsNull(Shop.WhyNotSwap(RoomKind.Bar, -1)); Assert.IsTrue(Shop.Swap(RoomKind.Bar, -1)); Assert.AreEqual("Bar Toilet Vip", Order);
            var now = Rooms.Area(RoomKind.Bar).Value; Assert.AreEqual(-10, now.xMin, .001f); Assert.AreEqual(at, counter.x - now.xMin, .001f); Assert.AreEqual(now.center.x, -neon.u, .001f, "duvarındaki neon"); Assert.AreEqual(0, sofa.x, "salondaki yerinde");
            Assert.AreEqual(door, Zone(RoomKind.Bar).door - now.xMin, .001f, "kapısı"); Assert.AreEqual(3, Decor.FloorAt(Hall, "Bar", 1, 2)); Assert.AreEqual(3, Hall.paints.Single().wall, "sol duvarı artık dış duvar");
            Sound("değişti");
            Assert.IsTrue(Shop.Swap(RoomKind.Bar, 1)); var back = JsonUtility.FromJson<LayoutData>(before);
            for (int i = 0; i < Hall.items.Count; i++) { Assert.AreEqual(back.items[i].x, Hall.items[i].x, .001f); Assert.AreEqual(back.items[i].u, Hall.items[i].u, .001f); }
            for (int i = 0; i < 3; i++) { Assert.AreEqual(back.rooms[i].x, Hall.rooms[i].x, .001f); Assert.AreEqual(back.rooms[i].door, Hall.rooms[i].door, .001f); }
            Assert.AreEqual((13, 1), (Hall.paints[0].wall, Hall.paints[0].i));
        }

        [Test] public void The_last_wall_keeps_its_paint_the_right_way_round()
        {
            Open(); foreach (var k in Kinds(2)) Assert.IsTrue(k == RoomKind.SlotHall ? Shop.OpenOldSlotHall() : Shop.Buy(Def(k))); // tablodaki ölçü: son oda dış duvara dayanır
            Hall.paints.Add(new WallPaint { room = "SecretEntrance", wall = 1, i = 0, color = 5 });
            var was = Decor.Walls(Hall).Find(s => s.room == "SecretEntrance" && s.wall == 1 && s.i == 0).at;
            Assert.IsTrue(Shop.Swap(RoomKind.SecretEntrance, -1)); var p = Hall.paints.Single(); var spot = Decor.Walls(Hall).Find(s => s.room == p.room && s.wall == p.wall && s.i == p.i);
            Assert.AreEqual(11, p.wall); Assert.AreEqual(was.z, spot.at.z, .01f, "aynı uçtaki parça");
        }

        [Test] public void A_table_in_front_of_the_new_door_stops_the_swap()
        {
            Open(); Buy(RoomKind.Toilet, 2); Buy(RoomKind.Bar, 3); string before = JsonUtility.ToJson(Hall);
            for (float x = -9.6f; x < -4; x += .7f) Put("crate", x, -5.7f);
            Zone(RoomKind.Toilet).door = -9; string blocked = JsonUtility.ToJson(Hall);
            Assert.AreEqual(RoomOrder.NoDoor, Shop.WhyNotSwap(RoomKind.Toilet, 1)); Assert.IsFalse(Shop.Swap(RoomKind.Toilet, 1)); Assert.AreEqual(blocked, JsonUtility.ToJson(Hall)); Assert.AreNotEqual(before, blocked);
        }

        [Test] public void Rooms_trade_places_only_by_day() { Open(); Buy(RoomKind.Toilet, 2); Buy(RoomKind.Bar, 3); g.OpenNight(); Assert.AreEqual("Only by day", Shop.WhyNotSwap(RoomKind.Bar, -1)); Assert.IsFalse(Shop.Swap(RoomKind.Bar, -1)); }

        /// Altı odanın 720 sıralamasının hepsi, her adımda iki komşu yer değiştirerek.
        [Test] public void Every_order_of_the_club_can_be_walked()
        {
            Open(); var kinds = Kinds(2); foreach (var k in kinds) Buy(k, Rooms.Sizes(k)[0]);
            foreach (var k in new[] { RoomKind.Bar, RoomKind.Toilet, RoomKind.Vip }) { var r = Rooms.Area(k).Value; Put("plant", r.xMin + .4f, r.yMin + .5f); }
            var seen = new HashSet<string> { Order }; int n = kinds.Length; var place = Enumerable.Range(0, n).ToArray(); var way = Enumerable.Repeat(-1, n).ToArray();
            while (true)
            {
                // Steinhaus-Johnson-Trotter: en büyük yürüyebilen
                int m = -1, at = -1;
                for (int i = 0; i < n; i++) { int v = place[i], j = i + way[v]; if (j >= 0 && j < n && place[j] < v && v > m) (m, at) = (v, i); }
                if (m < 0) break;
                var kind = System.Enum.Parse<RoomKind>(RoomOrder.Sorted(Hall)[at].room); string why = Shop.WhyNotSwap(kind, way[m]); Assert.IsNull(why, $"{Order}: {kind} {way[m]} {why}"); Assert.IsTrue(Shop.Swap(kind, way[m]));
                (place[at], place[at + way[m]]) = (place[at + way[m]], place[at]); for (int v = m + 1; v < n; v++) way[v] = -way[v];
                Assert.IsTrue(seen.Add(Order)); if (seen.Count % 24 == 0) Sound(Order);
            }
            Assert.AreEqual(720, seen.Count);
        }

        [Test] public void The_casino_survives_many_swaps()
        {
            Open(3, 200000); var dice = new System.Random(4); foreach (var k in Kinds(3)) Buy(k, Rooms.Sizes(k)[0]); int stage = Hall.items.Count; Assert.AreEqual(4, stage, "sahnenin takımı");
            for (int i = 0; i < 60; i++) { var k = Kinds(3)[dice.Next(7)]; int side = dice.Next(2) * 2 - 1; if (Shop.WhyNotSwap(k, side) == null) { Assert.IsTrue(Shop.Swap(k, side)); Sound($"{i} {Order}"); } else Assert.AreEqual("", Shop.WhyNotSwap(k, side), Order); }
            var area = Rooms.Area(RoomKind.Stage).Value; Assert.IsTrue(Hall.items.All(d => d.host != 0 || area.Contains(new Vector2(d.x, d.z))), "takım sahnenin içinde");
        }

        // ---------- salonda boş yere basmak (#991) ----------
        /// Her boş yerde yazan her oda, en küçük boyuyla tam oraya açılır; yer bitince işaret de biter.
        [TestCase(1)] [TestCase(2)] [TestCase(3)] public void A_room_opens_where_you_clicked(int tier)
        {
            for (int turn = 0; turn < 4; turn++)
            {
                Open(tier, 900000);
                for (int n = 0; Rooms.Places() is { Count: > 0 } places; n++)
                {
                    Assert.Less(n, 12);
                    var here = places[(turn + n) % places.Count]; Assert.IsNotEmpty(here.rooms);
                    foreach (var x in here.rooms) Assert.IsNull(Shop.WhyNot(x, Rooms.Sizes(x.kind)[0], here), $"{x.kind}");
                    var r = here.rooms[(turn * 2 + n) % here.rooms.Count]; float w = Rooms.Sizes(r.kind)[0];
                    var before = Hall.rooms.ToDictionary(z => z.room, z => HallPlan.Of(z));
                    Assert.IsTrue(Shop.Buy(r, w, here));
                    var at = HallPlan.Of(Zone(r.kind)); var area = here.area;
                    Assert.IsTrue(at.xMin >= area.xMin - .01f && at.xMax <= area.xMax + .01f && at.yMin >= area.yMin - .01f && at.yMax <= area.yMax + .01f, $"{r.kind} {at} {area}");
                    foreach (var z in Hall.rooms) if (z.room != r.kind.ToString()) Assert.AreEqual(before[z.room], HallPlan.Of(z), "öteki odalar yerinde kalır");
                    Assert.IsFalse(Rooms.Places().Any(p => p.rooms.Any(x => x.kind == r.kind)), "alınan oda bir daha çıkmaz");
                    if (tier > 1) Sound($"{tier} {turn} {r.kind}");
                }
                Game.Close();
            }
            Open(tier);
        }

        [Test] public void A_small_gap_lists_only_what_fits()
        {
            Open(); Assert.AreEqual(1, Rooms.Places().Count);
            Shop.Buy(Def(RoomKind.Vip)); // tablodaki yerine, arada
            foreach (var p in Rooms.Places())
            {
                foreach (var r in Rooms.OnSale.Where(r => !r.outside && !Rooms.Has(r.kind)))
                    Assert.AreEqual(Rooms.Sizes(r.kind)[0] <= p.width + .01f, p.rooms.Contains(r), $"{r.kind} {p.width}");
                foreach (var r in p.rooms) foreach (var w in Rooms.Sizes(r.kind).Where(w => w > p.width + .01f)) Assert.AreEqual(RoomOrder.NoSpace, Shop.WhyNot(r, w, p));
            }
        }

        [Test] public void Cards_say_one_sentence()
        {
            foreach (var r in RoomDefs.All) if (r.about != "") { Assert.Less(Rooms.Short(r).Length, 80, r.name); StringAssert.EndsWith(".", Rooms.Short(r)); Assert.IsFalse(Rooms.Short(r).Contains(". ")); }
        }

        [Test] public void Places_show_only_by_day() { Open(); Assert.IsTrue(Shop.PlacesOpen); g.OpenNight(); Assert.IsFalse(Shop.PlacesOpen); }

        [Test] public void The_new_plan_is_saved()
        {
            Open(); Buy(RoomKind.Bar, 4.4f); Buy(RoomKind.Toilet, 2.8f); Shop.Swap(RoomKind.Bar, 1); string hall = JsonUtility.ToJson(Hall); int rent = Rooms.Rent;
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); g = Game.Open(new Rooms()); g.Load(file); Assert.AreEqual(hall, JsonUtility.ToJson(Hall)); Assert.AreEqual(rent, Rooms.Rent);
        }
    }
}
