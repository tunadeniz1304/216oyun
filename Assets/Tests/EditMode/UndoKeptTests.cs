using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Tamir, tadilat ve odaların yer değiştirmesi önceki hamleleri silmez; kendileri geri alınmaz ve geri alma hiç para kazandırmaz (#503).
    public class UndoKeptTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; Game g; Wear wear; Renovation works; Rooms rooms; Shop shop;
        LayoutData Hall => world.data;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; oldWorld = World.I; oldCrowd = Crowd.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>(); crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
            Open(2);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; shop.Settle(); }; // GameRunner.HallChanged
        }
        [TearDown] public void Down() { Game.Close(); GameMode.OldMenu = false; Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject); World.I = oldWorld; Crowd.I = oldCrowd; }

        /// row: 1. mekânda da odalar ön kenarda yan yana dursun (öteki mekânların kuralı, #986).
        void Open(int tier, bool row = false)
        {
            Game.Close();
            foreach (var p in world.items.Values.ToArray()) Object.DestroyImmediate(p.gameObject);
            world.items.Clear();
            g = Game.Open(wear = new Wear(), works = new Renovation(), rooms = new Rooms(), shop = new Shop(), new Staff(), new ItemShop()); g.NewGame(5);
            g.MoveIn(VenueDefs.Of(tier).Make(), 0); if (row) { g.Venue.hall.room.look = 2; g.Venue.hall.room.w = 10.6f; } g.Set(Stat.Cash, 90000, "test");
            world.Apply(g.Venue.hall, false); world.ClearUndo(); shop.Settle();
        }
        static ItemData New(string type, float x, float z) { var d = Catalog.Get(type).NewData(); (d.x, d.z) = (x, z); return d; }
        ItemData Put(string type, float x, float z) { var d = New(type, x, z); world.ClampToRoom(d); Assert.IsTrue(world.CanPlace(d, out var why), $"{type}: {why}"); return world.Add(d).data; }
        ItemData Find(string type) => Hall.items.Find(i => i.type == type);
        ItemData Real(int id) => Hall.items.Find(i => i.id == id);
        void Move(int id, float x, float z) { var d = Real(id).Clone(); (d.x, d.z) = (x, z); world.ClampToRoom(d); Assert.IsTrue(world.CanPlace(d, out var why), why); world.Replace(d); }
        void Buy(RoomKind k, int size = 0) { float w = Rooms.Sizes(k)[size]; Assert.IsNull(rooms.WhyNot(Rooms.Def(k), w), k.ToString()); Assert.IsTrue(rooms.Buy(Rooms.Def(k), w)); }
        void Night() { g.SkipNight(); g.NextDay(); world.ClearUndo(); } // GameRunner geceden sonra listeyi siler
        string Order => string.Join(" ", RoomOrder.Sorted(Hall).Select(z => z.room));
        static string Zones(LayoutData l) => string.Join("\n", l.rooms.Select(z => $"{z.room} {z.x:0.00} {z.door:0.00}"));

        // ---------- tamir ----------
        [Test] public void After_a_repair_earlier_moves_undo_but_the_repair_and_its_price_stay()
        {
            int id = Put("jukebox", 0, 0).id; for (int i = 0; i < 3; i++) Night();
            Real(id).broken = true; int start = g.Cash;
            Move(id, 3, 1); Put("plant", -3, 2); int plant = start - g.Cash; Assert.Greater(plant, 0);
            int price = Wear.RepairPrice(Real(id)); Assert.AreEqual(160, price); Assert.IsTrue(wear.Repair(Real(id)));
            Assert.IsTrue(world.CanUndo, "önceki hamleler duruyor");

            world.Undo(); Assert.IsNull(Find("plant")); Assert.AreEqual(start - price, g.Cash, "saksının parası döner, tamirinki dönmez");
            world.Undo(); Assert.AreEqual(0, Real(id).x, .01f); Assert.AreEqual(start - price, g.Cash); Assert.IsFalse(world.CanUndo, "tamir listede değil");
            Assert.AreEqual(100, Wear.Durability(Real(id))); Assert.IsFalse(Wear.IsBroken(Real(id))); Assert.AreEqual("Nothing to repair", wear.WhyNot(Real(id)));
            while (world.CanRedo) world.Redo();
            Assert.AreEqual(start - price - plant, g.Cash); Assert.AreEqual(3, Real(id).x, .01f); Assert.AreEqual(100, Wear.Durability(Real(id))); Assert.IsFalse(Wear.IsBroken(Real(id)));
        }

        [Test] public void Selling_a_repaired_thing_and_undoing_is_worth_nothing()
        {
            int id = Put("jukebox", 0, 0).id; Night(); Night(); int start = g.Cash;
            Put("plant", -3, 2); int plant = start - g.Cash, price = Wear.RepairPrice(Real(id)); wear.Repair(Real(id)); world.Remove(id);
            world.Undo(); Assert.AreEqual(start - plant - price, g.Cash); Assert.AreEqual(100, Wear.Durability(Real(id)));
            world.Undo(); Assert.AreEqual(start - price, g.Cash); Assert.AreEqual(100, Wear.Durability(Real(id)), "eski hâlde de tamirli");
        }

        [Test] public void A_repair_drops_only_what_could_be_redone()
        {
            int id = Put("jukebox", 0, 0).id; Night(); Move(id, 3, 1); Put("plant", -3, 2); world.Undo(); Assert.IsTrue(world.CanRedo); int cash = g.Cash, price = Wear.RepairPrice(Real(id));
            wear.Repair(Real(id)); Assert.IsFalse(world.CanRedo); world.Redo(); Assert.AreEqual(cash - price, g.Cash); Assert.IsNull(Find("plant")); Assert.IsTrue(world.CanUndo);
        }

        // ---------- tadilat ----------
        [Test] public void After_every_renovation_earlier_moves_undo_and_the_building_stays([Values(1, 2, 3)] int tier)
        {
            Open(tier); int start = g.Cash; Put("plant", 0, 2); Assert.Less(g.Cash, start); int spent = 0;
            foreach (var r in VenueNumbers.Renovations) { if (works.WhyNot(r) != null) continue; int before = g.Cash; Assert.IsTrue(works.Buy(r)); spent += before - g.Cash; Assert.IsTrue(world.CanUndo, r.name); }
            Assert.GreaterOrEqual(Renovation.Done, 4); string done = string.Join(" ", Hall.works); int floor = Hall.room.floor;
            world.Undo(); Assert.IsNull(Find("plant")); Assert.AreEqual(start - spent, g.Cash); Assert.AreEqual(done, string.Join(" ", Hall.works)); Assert.AreEqual(floor, Hall.room.floor); Assert.AreNotEqual(7, floor, "eski tahta geri gelmez"); Assert.IsFalse(world.CanUndo);
            world.Redo(); Assert.IsNotNull(Find("plant")); Assert.AreEqual(done, string.Join(" ", Hall.works)); Assert.AreEqual(floor, Hall.room.floor);
        }

        [Test] public void Undo_past_new_wiring_leaves_every_machine_running()
        {
            var ids = new List<int>(); for (int i = 0; i < 4; i++) ids.Add(Put("rocket", -6 + i * 3, 2).id);
            Assert.AreEqual(2, ids.Count(i => g.OutOfUse(Real(i)) == Renovation.NoPower)); works.Buy(Renovation.Of(RenovationKind.Electricity));
            world.Undo(); Assert.AreEqual(3, Hall.items.Count(i => i.type == "rocket")); foreach (var i in Hall.items) Assert.AreNotEqual(Renovation.NoPower, g.OutOfUse(i));
        }

        // ---------- odaların sırası ----------
        [Test] public void After_a_swap_earlier_moves_undo_inside_the_room_where_it_stands_now()
        {
            works.Buy(Renovation.Of(RenovationKind.Water)); Buy(RoomKind.Toilet); Buy(RoomKind.Bar, 1); Buy(RoomKind.Vip); world.ClearUndo();
            var bar = Rooms.Area(RoomKind.Bar).Value; int id = Put("plant", bar.xMin + .4f, bar.yMin + .5f).id; float first = Real(id).x - bar.xMin; Move(id, bar.xMin + 2, bar.yMin + .5f); int cash = g.Cash;
            Assert.IsTrue(rooms.Swap(RoomKind.Bar, -1)); Assert.AreEqual("Bar Toilet Vip", Order); string zones = Zones(Hall); Assert.IsTrue(world.CanUndo);

            world.Undo(); var now = Rooms.Area(RoomKind.Bar).Value; Assert.AreEqual(zones, Zones(Hall), "sıra geri alınmaz"); Assert.AreEqual(first, Real(id).x - now.xMin, .01f, "bitki barın yeni yerinde"); Assert.AreEqual(RoomKind.Bar, Rooms.At(new Vector2(Real(id).x, Real(id).z)));
            Assert.AreEqual(Real(id).x, world.items[id].transform.position.x, .01f); Assert.AreEqual(cash, g.Cash);
            Assert.IsTrue(world.CanPlace(Real(id), out var why, false), why);
            world.Redo(); Assert.AreEqual(2, Real(id).x - now.xMin, .01f); Assert.AreEqual(zones, Zones(Hall)); Assert.AreEqual(cash, g.Cash);
        }

        [Test] public void Undo_never_puts_a_thing_back_into_a_door_that_moved_there()
        {
            works.Buy(Renovation.Of(RenovationKind.Water)); Buy(RoomKind.Toilet); Buy(RoomKind.Bar, 1); world.ClearUndo(); string was = Zones(Hall);
            rooms.Swap(RoomKind.Toilet, 1); float door = Hall.rooms.Find(z => z.room == "Bar").door; rooms.Swap(RoomKind.Toilet, -1); Assert.AreEqual(was, Zones(Hall)); // barın kapısı orada açılacak
            int start = g.Cash, id = Put("plant", door, -Hall.room.d / 2 + .3f).id; Move(id, 0, 2); Assert.IsTrue(rooms.Swap(RoomKind.Toilet, 1)); Assert.AreEqual(door, Hall.rooms.Find(z => z.room == "Bar").door, .01f);
            world.Undo(); Assert.IsNull(Find("plant"), "kapının önündeki hâl atlanır"); Assert.AreEqual(start, g.Cash); Assert.IsFalse(world.CanUndo);
        }

        [Test] public void A_new_room_that_pushes_the_others_keeps_the_undo_list()
        {
            Open(1, true); Buy(RoomKind.Bar); works.Buy(Renovation.Of(RenovationKind.Water)); Buy(RoomKind.Toilet); world.ClearUndo();
            var bar = Rooms.Area(RoomKind.Bar).Value; int start = g.Cash, id = Put("plant", bar.xMin + .4f, bar.yMin + .5f).id; float inside = Real(id).x - bar.xMin; Move(id, 0, 2); int plant = start - g.Cash;
            Buy(RoomKind.Front); Assert.AreEqual("Front Bar Toilet", Order); var now = Rooms.Area(RoomKind.Bar).Value; Assert.Greater(now.xMin, bar.xMin + 1, "bar kaydı"); int room = start - plant - g.Cash;
            world.Undo(); Assert.AreEqual(3, Hall.rooms.Count); Assert.AreEqual(inside, Real(id).x - now.xMin, .01f); Assert.AreEqual(start - plant - room, g.Cash);
            world.Undo(); Assert.IsNull(Find("plant")); Assert.AreEqual(start - room, g.Cash); Assert.AreEqual("Front Bar Toilet", Order);
        }

        // ---------- rastgele ----------
        /// Kasa her an: başlangıç, eksi eşyaların bugünkü değeri, eksi zemin ve duvar, eksi tamire, tadilata ve odaya gerçekten verilen.
        [Test] public void No_mix_of_moves_ever_earns_money([NUnit.Framework.Range(1, 12)] int seed)
        {
            var dice = new System.Random(seed); Open(seed % 3 + 1);
            if (seed % 2 == 0) { works.Buy(Renovation.Of(RenovationKind.Water)); foreach (var r in Rooms.OnSale) if (!r.outside && rooms.WhyNot(r, Rooms.Sizes(r.kind)[0]) == null) rooms.Buy(r, Rooms.Sizes(r.kind)[0]); }
            for (int i = 0; i < 24; i++) Try(dice, true); Night(); Night(); Night(); foreach (var i in Hall.items) if (ItemStats.Breaks(i.type) && dice.Next(3) == 0) i.broken = true;
            float Held() => Hall.items.Sum(i => Economy.Worth(i)) + Hall.decor;
            float start = g.Cash + Held(); int spent = 0, undone = 0, kept = 0, swapped = 0; var mended = new HashSet<int>(); string did = "";
            for (int step = 0; step < 200; step++)
            {
                int cash = g.Cash, pick = dice.Next(14); string rooms0 = Zones(Hall), works0 = string.Join(" ", Hall.works); bool list = world.CanUndo;
                if (pick is <= 2 or >= 12) { did = "koy, taşı ya da sat"; Try(dice); }
                else if (pick <= 5) { did = "geri al"; if (world.CanUndo) undone++; world.Undo(); }
                else if (pick == 6) { did = "ileri al"; world.Redo(); }
                else if (pick is 7 or 8) { did = "tamir"; var worn = Hall.items.Where(i => wear.WhyNot(i) == null).ToList(); if (worn.Count > 0) { var d = worn[dice.Next(worn.Count)]; int price = Wear.RepairPrice(d); Assert.IsTrue(wear.Repair(d)); mended.Add(d.id); spent += price; if (list && world.CanUndo) kept++; } }
                else if (pick == 9) { did = "tadilat"; var r = VenueNumbers.Renovations[dice.Next(5)]; if (works.WhyNot(r) == null) { spent += works.Price(r); Assert.IsTrue(works.Buy(r)); } }
                else if (pick == 10 && Rooms.OnSale.Count > 0) { did = "oda"; var r = Rooms.OnSale[dice.Next(Rooms.OnSale.Count)]; float w = r.outside ? 0 : Rooms.Sizes(r.kind)[dice.Next(Rooms.Sizes(r.kind).Length)]; if (rooms.WhyNot(r, w) == null) { spent += Rooms.PriceOf(r, w); Assert.IsTrue(rooms.Buy(r, w)); } }
                else if (Hall.rooms.Count > 1) { did = "yer değiştir"; var k = Rooms.Owned[dice.Next(Rooms.Owned.Count)].kind; if (rooms.WhyNotSwap(k, 1) == null) { Assert.IsTrue(rooms.Swap(k, 1)); Assert.AreEqual(cash, g.Cash, "bedava"); if (list && world.CanUndo) swapped++; } }

                string at = $"{seed}.{step} {did}";
                Assert.AreEqual(start - spent, g.Cash + Held(), 1.5f, at);
                foreach (int id in mended) if (Real(id) is { } d) { Assert.AreEqual(100, Wear.Durability(d), at); Assert.IsFalse(d.broken, at); }
                if (pick is >= 3 and <= 6) { Assert.AreEqual(rooms0, Zones(Hall), at); Assert.AreEqual(works0, string.Join(" ", Hall.works), at); foreach (var i in Hall.items) if (!Catalog.Get(i.type).flat) Assert.IsTrue(world.CanPlace(i, out var why, false), $"{at}: {i.type} {why}"); }
                Assert.AreEqual(Hall.items.Count, world.items.Count, at);
            }
            Assert.Greater(undone, 10); TestContext.WriteLine($"geri alınan {undone}, tamirden sonra duran liste {kept}, yer değişince {swapped}, ödenen {spent}");
        }
        /// Rastgele bir eşya konur, taşınır ya da satılır; zemin boyanır.
        void Try(System.Random dice, bool put = false)
        {
            var all = Hall.items.Where(i => !Catalog.Get(i.type).wall).ToList(); int what = put ? 3 : dice.Next(5);
            if (what == 0 && all.Count > 0) { world.Remove(all[dice.Next(all.Count)].id); return; }
            if (what == 1) { var h = HallPlan.Hall(Hall); world.Decorate(l => Decor.SetFloor(l, "", new[] { new Vector2Int(dice.Next((int)h.width), dice.Next((int)h.height)) }, dice.Next(6), true)); return; }
            var d = what == 2 && all.Count > 0 ? all[dice.Next(all.Count)].Clone() : New(new[] { "plant", "jukebox", "hilo", "aircon" }[dice.Next(4)], 0, 0);
            var area = HallPlan.All(Hall);
            for (int i = 0; i < 30; i++)
            {
                (d.x, d.z) = (Mathf.Lerp(area.xMin, area.xMax, (float)dice.NextDouble()), Mathf.Lerp(area.yMin, area.yMax, (float)dice.NextDouble())); world.ClampToRoom(d);
                if (!world.CanPlace(d, out _)) continue;
                if (d.id == 0) world.Add(d); else world.Replace(d);
                return;
            }
        }
    }
}
