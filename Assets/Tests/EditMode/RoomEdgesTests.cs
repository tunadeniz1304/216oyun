using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// 1. mekânın odaları üç kenarda (#986). Ekransız.
    public class RoomEdgesTests
    {
        Game g;
        Rooms Shop => g.Find<Rooms>();
        LayoutData Hall => g.Venue.hall;
        static readonly RoomKind[] Kinds = { RoomKind.Front, RoomKind.Toilet, RoomKind.Bar };

        [TearDown] public void Down() => Game.Close();

        void Open(int tier = 1) { g = Game.Open(new Rooms()); g.NewGame(); g.MoveIn(VenueDefs.Of(tier).Make(), 0); g.Set(Stat.Cash, 500000, "test"); }
        void Buy(RoomKind k, float width = 0) { Assert.IsNull(Shop.WhyNot(Rooms.Def(k), width), k.ToString()); Assert.IsTrue(Shop.Buy(Rooms.Def(k), width)); }
        void Reload() { var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); g = Game.Open(new Rooms()); g.Load(file); }
        RoomZone Zone(RoomKind k) => Hall.rooms.Find(z => z.room == k.ToString());
        ItemData Put(string type, float x, float z, float rot = 0) { var d = Catalog.Get(type).NewData(); (d.id, d.x, d.z, d.rot) = (Hall.nextId++, x, z, rot); Hall.items.Add(d); return d; }
        ItemData Hang(int host, float u) { var d = Catalog.Get("painting").NewData(); (d.id, d.host, d.u, d.h) = (Hall.nextId++, host, u, 1.6f); Hall.items.Add(d); return d; }

        void Sound(string when)
        {
            CollectionAssert.AllItemsAreUnique(Hall.rooms.Select(z => z.edge), when);
            var h = HallPlan.Hall(Hall);
            foreach (var z in Hall.rooms)
            {
                var r = HallPlan.Of(z);
                Assert.IsFalse(r.Overlaps(h), $"{when}: {z.room} salonun içinde");
                foreach (var o in Hall.rooms) if (o != z) Assert.IsFalse(r.Overlaps(HallPlan.Of(o)), $"{when}: {z.room} ile {o.room} üst üste");
                Assert.Greater(RoomOrder.Reach(Hall, z.room), 40, $"{when}: {z.room} yürünmüyor");
                Assert.IsTrue(h.Contains(HallPlan.AtDoor(Hall, z, .3f)), $"{when}: {z.room} kapısı salona açılmıyor");
                Assert.IsTrue(r.Contains(HallPlan.AtDoor(Hall, z, -.3f)), $"{when}: {z.room} kapısı odaya açılmıyor");
            }
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void Room_and_door_turn_both_ways(int edge)
        {
            var p = new Vector2(1.25f, -6);
            Assert.AreEqual(p, HallPlan.In(edge, HallPlan.Out(edge, p)));
            var plain = new RoomZone { room = "Front", x = p.x, z = p.y, w = 4.4f, d = 2.4f, door = .75f };
            var turned = HallPlan.Turned(plain, edge);
            if (edge == HallPlan.AtLeft)
            {
                Assert.AreEqual((-6f, -1.25f, -.75f), (turned.x, turned.z, turned.door));
                Assert.AreEqual(World.DoorWall, HallPlan.WallOf(edge, 2));
            }
            Assert.AreEqual(JsonUtility.ToJson(plain), JsonUtility.ToJson(HallPlan.Plain(turned)));
        }

        [Test] public void The_shop_preview_and_purchase_use_the_street_side()
        {
            Open();
            var preview = Rooms.Preview(RoomKind.Front, 0).Value;
            Assert.AreEqual(-4.5f, preview.xMin, .001f, "camı sokakta, kapının önü boş");
            Assert.AreEqual(-4.2f, preview.yMax, .001f);
            Assert.AreEqual(4.4f, preview.width, .001f);
            Assert.AreEqual(2.4f, preview.height, .001f);
            var box = new Rect(0, 0, 155, 155);
            // Bu ölçekte bir metre 10 piksel.
            var point = new Vector2(41.5f, 139.5f);
            Assert.AreEqual(RoomKind.Front, Rooms.PlanHit(Hall, Rooms.OnSale, box, point));
            int cash = g.Cash;
            Buy(RoomKind.Front);
            Assert.AreEqual(500, cash - g.Cash);
            Assert.AreEqual(10, Rooms.Rent);
            Assert.AreEqual(preview, Rooms.Area(RoomKind.Front).Value);
            Assert.AreEqual(RoomKind.Front, Rooms.PlanHit(Hall, Rooms.OnSale, box, point));
        }

        [Test] public void Old_shop_alone_moves_once_and_keeps_every_item()
        {
            Open();
            Hall.rooms.Add(new RoomZone { room = "Front", x = -3.1f, z = -6.2f, w = 2.8f, d = 4, door = -3.1f });
            var plant = Put("plant", -3, -7);
            var large = Put("round", -3, -5.5f); large.len = 1.6f;
            Reload();
            var shop = Zone(RoomKind.Front);
            Assert.AreEqual((HallPlan.AtFront, HallPlan.ShopWidth), (shop.edge, shop.w));
            var moved = Hall.items.Single(i => i.id == plant.id);
            var foot = PlacedItem.FootprintOf(moved, Catalog.Build(moved));
            Assert.IsTrue(HallPlan.Of(shop).Contains(foot.c));
            Assert.IsFalse(foot.Overlaps(HallPlan.Way(Hall, shop), .02f));
            Assert.IsFalse(HallPlan.OnFixture(Hall, foot));
            Assert.IsTrue(Hall.box.Exists(i => i.id == large.id));
            Assert.IsNotNull(Shop.MovedNote);
            string saved = JsonUtility.ToJson(Hall);
            Reload();
            Assert.AreEqual(saved, JsonUtility.ToJson(Hall));
            Assert.IsNull(Shop.MovedNote);
        }

        /// #988 ile #1169 arasındaki kayıt: kahvehane kapının önünde. İçindekilerle birlikte yana geçer, kapının önü açılır.
        [Test] public void A_shop_in_front_of_the_door_moves_aside_with_everything_in_it()
        {
            Open(); foreach (var k in new[] { RoomKind.Toilet, RoomKind.Bar }) Buy(k);
            Hall.rooms.Add(HallPlan.Turned(new RoomZone { room = "Front", x = 0, z = -HallPlan.Wall - 1.2f - 4.5f, w = 4.4f, d = 2.4f }, HallPlan.AtLeft));
            var was = Zone(RoomKind.Front); Assert.AreEqual((-5.9f, 0f), (was.x, was.z));
            var plant = Put("plant", -5.5f, -1.5f, 90); int cash = g.Cash, rent = Rooms.Rent; string others = JsonUtility.ToJson(Zone(RoomKind.Bar)) + JsonUtility.ToJson(Zone(RoomKind.Toilet));
            Reload(); Sound("988 kaydı");
            var now = Zone(RoomKind.Front); Assert.AreEqual(HallPlan.AtFront, now.edge); Assert.AreEqual(-4.5f, HallPlan.Of(now).xMin, .001f); Assert.AreEqual(-6.6f, HallPlan.Of(now).yMin, .001f);
            Assert.AreEqual(others, JsonUtility.ToJson(Zone(RoomKind.Bar)) + JsonUtility.ToJson(Zone(RoomKind.Toilet)));
            var moved = Hall.items.Find(i => i.id == plant.id); Assert.IsTrue(HallPlan.Of(now).Contains(new Vector2(moved.x, moved.z))); Assert.AreEqual(0, Mathf.DeltaAngle(0, moved.rot), .01f);
            Assert.IsEmpty(Hall.box); Assert.AreEqual((cash, rent), (g.Cash, Rooms.Rent)); Assert.AreEqual(-4.5f, HallPlan.All(Hall).xMin, .001f, "kapının önünde oda kalmaz"); Assert.IsNotNull(Shop.MovedNote);
            string after = JsonUtility.ToJson(Hall); Reload(); Assert.AreEqual(after, JsonUtility.ToJson(Hall)); Assert.IsNull(Shop.MovedNote);
        }

        [Test] public void Three_rooms_stand_on_three_sides_in_any_order()
        {
            foreach (var order in new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } })
                foreach (bool large in new[] { false, true })
                {
                    Open();
                    foreach (int i in order) { var s = Rooms.Sizes(Kinds[i]); Buy(Kinds[i], s[large ? s.Length - 1 : 0]); }
                    Sound(string.Join("", order) + large);
                    CollectionAssert.AreEqual(new[] { 0, 1, 2 }, Kinds.Select(k => Zone(k).edge)); Assert.AreEqual(-4.5f, HallPlan.Of(Zone(RoomKind.Front)).xMin, .001f, "vitrin sokakta");
                    Assert.AreEqual(3, Rooms.Opened); Assert.AreEqual(0, Rooms.Left); string before = JsonUtility.ToJson(Hall); Reload(); Assert.AreEqual(before, JsonUtility.ToJson(Hall)); Assert.IsNull(Shop.MovedNote);
                }
        }

        [Test] public void The_other_venues_keep_their_rooms_in_a_row()
        {
            foreach (int tier in new[] { 2, 3 }) { Open(tier); Shop.OpenAll(); Assert.IsFalse(HallPlan.Spread(Hall)); Assert.IsTrue(Hall.rooms.All(z => z.edge == 0)); Assert.AreEqual(1, Hall.rooms.Select(z => HallPlan.Of(z).yMax).Distinct().Count()); }
        }

        [Test] public void The_yard_between_the_rooms_is_not_walked()
        {
            Open(); Shop.OpenAll(); var nav = new NavGrid(); nav.Rebuild(HallPlan.All(Hall), HallPlan.Blocks(Hall));
            foreach (var p in new[] { new Vector2(6, 6), new Vector2(6, -6), new Vector2(2, -6), new Vector2(2, 6), new Vector2(6, 2) }) Assert.IsFalse(nav.IsFree(p), p.ToString());
            Assert.IsTrue(nav.IsFree(Vector2.zero)); foreach (var z in Hall.rooms) Assert.IsTrue(nav.IsFree(new Vector2(z.x, z.z)), z.room);
        }

        [Test] public void Something_on_the_wall_pushes_the_room_aside_and_a_full_wall_stops_it()
        {
            Open(); var one = Hang(-1, -3.5f); var place = Rooms.Preview(RoomKind.Toilet, 2).Value; Assert.Greater(place.xMin, -3.5f); Buy(RoomKind.Toilet, 2); Sound("kaydı"); Assert.AreEqual(-3.5f, one.u); Assert.Less(HallPlan.Spot(Hall, one).y, 4, "salonun duvarında kaldı");
            Open(); for (float u = -4; u <= 4; u += .8f) Hang(-1, u); for (float u = -3.6f; u <= 3.7f; u += .8f) Hang(-2, u);
            int cash = g.Cash; Assert.AreEqual(RoomEdges.Hung, Shop.WhyNot(Rooms.Def(RoomKind.Bar), 3)); Assert.IsFalse(Shop.Buy(Rooms.Def(RoomKind.Bar), 3)); Assert.AreEqual(cash, g.Cash);
        }

        /// Odanın dört yanındaki duvarda asılı olan, odanın içinde görünür.
        [Test] public void Things_on_a_rooms_walls_are_inside_the_room()
        {
            Open(); Shop.OpenAll();
            for (int wall = 0; wall < 4; wall++)
            {
                var runs = HallPlan.Runs(Hall, wall);
                for (int i = 0; i < runs.Count; i++) for (int j = i + 1; j < runs.Count; j++) Assert.IsTrue(runs[i].b <= runs[j].a + .01f || runs[j].b <= runs[i].a + .01f, $"{wall}: iki parça aynı aralıkta");
                foreach (var run in runs)
                {
                    var p = HallPlan.Spot(Hall, new ItemData { type = "painting", host = -wall - 1, u = (run.a + run.b) / 2 });
                    var home = run.room == "" ? HallPlan.Hall(Hall) : HallPlan.Of(Hall.rooms.Find(z => z.room == run.room)); Assert.IsTrue(home.Contains(p), $"{wall} {run.room} {p}");
                }
            }
        }

        [Test] public void Two_rooms_trade_sides_with_everything_in_them()
        {
            Open(); Hall.items.Clear(); foreach (var k in Kinds) Buy(k); var bar = Rooms.Area(RoomKind.Bar).Value; var counter = Put("bar", bar.xMax - 1, bar.center.y, 90); var lamp = Put("plant", 0, 0);
            var picture = Hang(-2, -bar.center.y); Hall.paints.Add(new WallPaint { room = "Bar", wall = 2, i = 1, color = 3 }); Hall.tiles.Add(new FloorTile { room = "Bar", x = 1, z = 0, floor = 3 });
            string before = JsonUtility.ToJson(Hall); int color = (int)Decor.WallAt(Hall, Decor.Walls(Hall).First(s => s.room == "Bar" && s.wall == 2 && s.i == 1));
            Assert.IsTrue(Shop.Swap(RoomKind.Bar, -1)); Sound("değişti"); Assert.AreEqual((1, 2), (Zone(RoomKind.Bar).edge, Zone(RoomKind.Toilet).edge)); Assert.AreEqual(0, lamp.x);
            var now = Rooms.Area(RoomKind.Bar).Value; Assert.IsTrue(now.Contains(new Vector2(counter.x, counter.z))); Assert.AreEqual(1, now.yMax - counter.z, .001f, "dış duvara uzaklığı aynı"); Assert.AreEqual(0, Mathf.DeltaAngle(0, counter.rot), .01f, "yüzü yine salona");
            Assert.AreEqual(-1, picture.host); Assert.IsTrue(now.Contains(HallPlan.Spot(Hall, picture))); Assert.AreEqual(color, (int)Decor.WallAt(Hall, Decor.Walls(Hall).First(s => s.room == "Bar" && s.wall == 2 && s.i == 1)));
            Assert.IsTrue(Shop.Swap(RoomKind.Bar, 1)); var was = JsonUtility.FromJson<LayoutData>(before); Assert.AreEqual(was.items.Last().u, picture.u, .001f); Assert.AreEqual(was.items.Find(i => i.id == counter.id).x, counter.x, .001f); Assert.AreEqual(was.items.Find(i => i.id == counter.id).z, counter.z, .001f);
        }

        [Test] public void Deeper_rooms_and_a_wider_hall_leave_things_in_their_rooms()
        {
            Open(); foreach (var k in Kinds) Buy(k); var put = Kinds.ToDictionary(k => k, k => { var c = Rooms.Area(k).Value.center; return Put("plant", c.x, c.y); });
            var picture = Hang(-2, -Rooms.Area(RoomKind.Bar).Value.center.y); var side = Hang(-1, Rooms.Area(RoomKind.Bar).Value.center.x);
            float left = Rooms.Area(RoomKind.Toilet).Value.xMin;
            void In(string when) { Sound(when); foreach (var k in Kinds) Assert.IsTrue(Rooms.Area(k).Value.Contains(new Vector2(put[k].x, put[k].z)), $"{when}: {k}"); foreach (var d in new[] { picture, side }) Assert.IsTrue(Rooms.Area(RoomKind.Bar).Value.Contains(HallPlan.Spot(Hall, d)), when); }
            Assert.IsTrue(Shop.Buy(Parcel.Deeper)); In("derin"); Assert.IsTrue(Shop.BuyWider()); In("geniş"); Assert.IsTrue(Shop.Buy(Parcel.Yard)); In("avlu");
            Assert.AreEqual((4.4f, 2.4f), (Zone(RoomKind.Front).w, Zone(RoomKind.Front).d), "kahvehane büyümez");
            Assert.AreEqual(-6.5f, HallPlan.DoorX(Hall), .001f); Assert.AreEqual(-6.5f, HallPlan.Of(Zone(RoomKind.Front)).xMin, .001f, "camı sokakta kalır");
            Assert.AreEqual(6.7f, Rooms.Area(RoomKind.Bar).Value.xMin, .001f); Assert.AreEqual(left - 2, Rooms.Area(RoomKind.Toilet).Value.xMin, .001f, "kapıya göre yerinde"); Reload(); Assert.IsNull(Shop.MovedNote);
        }

        [Test] public void Paint_on_the_hall_stays_where_it_was()
        {
            Open(); var last = Decor.Walls(Hall).Last(s => s.room == "" && s.wall == 0); Decor.SetWalls(Hall, new[] { last }, 5, true); float x = last.at.x; Buy(RoomKind.Toilet, 2);
            var red = Decor.Walls(Hall).Where(s => s.room == "" && Decor.WallAt(Hall, s) == Palette.RoomWalls[5]).ToList(); Assert.IsNotEmpty(red); Assert.IsTrue(red.All(s => s.wall == 0 && Mathf.Abs(s.at.x - x) < 1.3f));
        }

        // ---------- eski kayıt ----------
        /// #986'dan önceki plan: üç oda ön kenarda yan yana.
        void Old()
        {
            Open(); float at = -4.5f;
            foreach (var (k, w) in new[] { (RoomKind.Front, 2.8f), (RoomKind.Toilet, 2.2f), (RoomKind.Bar, 3.6f) }) { Hall.rooms.Add(new RoomZone { room = k.ToString(), x = at + w / 2, z = -6.2f, w = w, d = 4, door = at + w / 2, level = k == RoomKind.Bar ? 2 : 0 }); at += w + HallPlan.Wall; }
        }

        [Test] public void An_old_save_moves_to_the_new_plan_without_losing_anything()
        {
            Old(); var wc = Put("wc", -.6f, -7.6f, 180); var bar = Put("bar", 2.7f, -7, 180); var cup = Hang(-3, -2.7f); var end = Hang(-2, 6.2f); var tea = Hang(-3, 3); var hall = Hang(-4, 3.2f);
            Hall.paints.Add(new WallPaint { room = "Toilet", wall = 13, i = 0, color = 4 }); Hall.paints.Add(new WallPaint { room = "Toilet", wall = 11, i = 0, color = 4 });
            var ids = Hall.items.Select(i => i.id).OrderBy(i => i).ToList(); int rent = Rooms.Rent, cash = g.Cash; float gap = -8.2f + 7.6f;
            Reload(); Sound("eski kayıt"); CollectionAssert.AreEqual(new[] { 0, 1, 2 }, Kinds.Select(k => Zone(k).edge)); Assert.AreEqual(rent, Rooms.Rent); Assert.AreEqual(cash, g.Cash); Assert.AreEqual(2, Rooms.LevelOf(RoomKind.Bar));
            CollectionAssert.AreEqual(ids, Hall.items.Concat(Hall.box).Select(i => i.id).OrderBy(i => i)); StringAssert.StartsWith("Your rooms now sit on different sides of the hall", Shop.MovedNote);
            ItemData Now(ItemData d) => Hall.items.Find(i => i.id == d.id); var toilet = Rooms.Area(RoomKind.Toilet).Value; var place = Rooms.Area(RoomKind.Bar).Value;
            Assert.IsTrue(toilet.Contains(new Vector2(Now(wc).x, Now(wc).z))); Assert.AreEqual(-gap, toilet.yMax - Now(wc).z, .001f); Assert.AreEqual(0, Mathf.DeltaAngle(0, Now(wc).rot), .01f); Assert.IsTrue(place.Contains(new Vector2(Now(bar).x, Now(bar).z)));
            Assert.IsTrue(place.Contains(HallPlan.Spot(Hall, Now(cup)))); Assert.IsTrue(place.Contains(HallPlan.Spot(Hall, Now(end)))); Assert.IsTrue(Hall.box.Exists(i => i.id == tea.id), "dükkânın alçak duvarına asılmaz"); Assert.AreEqual((hall.host, hall.u), (Now(hall).host, Now(hall).u));
            CollectionAssert.AreEquivalent(new[] { 1, 3 }, Hall.paints.Where(p => p.room == "Toilet").Select(p => p.wall)); Assert.IsTrue(ReturnSummary.Build(g).note == Shop.MovedNote);
            string after = JsonUtility.ToJson(Hall); Reload(); Assert.AreEqual(after, JsonUtility.ToJson(Hall), "ikinci açılışta kimse kımıldamaz"); Assert.IsNull(Shop.MovedNote); Assert.IsNull(ReturnSummary.Build(g).note);
        }

        [Test] public void What_does_not_fit_goes_in_the_box()
        {
            Old(); for (float x = -4; x <= 4.1f; x += .8f) Put("crate", x, 3.6f); for (float z = -3.5f; z <= 2.9f; z += .8f) Put("crate", 4.1f, z); Hang(-1, -3); Hang(-2, 2);
            var ids = Hall.items.Select(i => i.id).OrderBy(i => i).ToList(); Reload(); Sound("dolu salon");
            Assert.That(Hall.box.Count, Is.InRange(2, 6), "yalnız kapının önündekiler"); CollectionAssert.AreEqual(ids, Hall.items.Concat(Hall.box).Select(i => i.id).OrderBy(i => i)); StringAssert.Contains($"and {Hall.box.Count} things that did not fit are in the box", Shop.MovedNote);
        }
    }
}
