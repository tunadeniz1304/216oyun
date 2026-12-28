using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kahvenin kedisi (#978): eşya, model ve salondaki hareketleri.
    public class HouseCatTests
    {
        World oldWorld, world; Crowd oldCrowd; Game g;
        GameObject guestGo; Agent guest; Seat guestSeat;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; Lang.English = true;
            oldWorld = World.I; oldCrowd = Crowd.I;
            ItemPacks.Reset(); ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            if (guestGo) Object.DestroyImmediate(guestGo);
            Game.Close(); Sim.Hold = false;
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd;
            ItemPacks.Reset(); ItemNames.Register(); GameMode.OldMenu = false; Lang.English = true;
        }

        static ItemData Add(LayoutData hall, string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            d.id = hall.nextId++; d.x = x; d.z = z; hall.items.Add(d); return d;
        }

        void Open(bool stove, bool withGuest, bool table)
        {
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            g = Game.Open(new HouseCat());
            g.NewGame(978);
            g.MoveIn(Make.Room(1), 0);
            var hall = g.Venue.hall;
            Add(hall, "housecat", 0, 0);
            if (stove) Add(hall, "soba", -4.5f, 3.5f);
            if (table) Add(hall, "round", 3f, -2f);
            if (withGuest) Add(hall, "sofa", 3.5f, 3f);
            world.Apply(hall, false);
            if (withGuest)
            {
                var sofa = world.items.Values.First(p => p.data.type == "sofa");
                guestSeat = sofa.seats.First();
                guestGo = new GameObject("TestGuest");
                guest = guestGo.AddComponent<Agent>();
                guest.Init(Role.Guest, new Vector2(0, 0), true);
                guest.StartAt(guestSeat);
            }
        }

        // ---------- eşya ----------
        [Test] public void The_house_cat_is_sold_at_the_cafe_for_eighty_and_gives_no_points()
        {
            g = Make.Day(new Shop(), new ItemShop());
            var def = Catalog.Get(HouseCatPack.Id);
            Assert.IsNotNull(def);
            Assert.AreEqual("House cat", def.name);
            Assert.AreEqual("Dekor", def.cat);
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsFalse(GameMode.Locked(def));

            var stat = ItemStats.Of(HouseCatPack.Id);
            Assert.AreEqual((HouseCatPack.Cost, 80, 1, 0), (stat.price, ItemStats.Price(def.NewData()), stat.venue, stat.nightly));
            var d = def.NewData();
            Assert.AreEqual(0, ItemStats.Nightly(d));
            Assert.IsFalse(ItemStats.Breaks(HouseCatPack.Id));
            foreach (var mod in new[] { Mod.Appeal, Mod.Comfort, Mod.Security, Mod.Privacy }) Assert.AreEqual(0, ItemStats.Value(d, mod), mod.ToString());

            Game.Close(); GameMode.OldMenu = true;
            CollectionAssert.DoesNotContain(Catalog.All.Select(x => x.key).ToList(), HouseCatPack.Id, "eski modlarda kedi görünmez");
        }

        [Test] public void The_model_fits_its_footprint_with_a_bed_and_a_sleeping_cat_part()
        {
            g = Make.Day(new ItemShop());
            var d = Catalog.Get(HouseCatPack.Id).NewData();
            var b = Catalog.Build(d);
            Assert.Greater(b.mesh.vertexCount, 0);
            var m = b.mesh.bounds;
            Assert.That(m.min.y, Is.InRange(-.001f, .01f));
            Assert.LessOrEqual(m.max.y, b.height + .02f);
            Assert.LessOrEqual(m.size.x, b.footS.x + .04f);
            Assert.LessOrEqual(m.size.z, b.footS.y + .04f);
            Assert.IsEmpty(b.nav, "yolu kapatmaz");

            var file = ModelFile.Get("housecat");
            Assert.IsNotNull(file);
            HouseCatModel.Ensure();
            Assert.Greater(HouseCatModel.BedMesh.vertexCount, 0);
            Assert.Greater(HouseCatModel.RestMesh.vertexCount, 0);
            Assert.Less(HouseCatModel.BedMesh.bounds.size.y, .2f, "yatak alçak");
            Assert.Greater(HouseCatModel.RestMesh.bounds.max.y, .2f, "kedi yatakta yatıyor");
        }

        [Test] public void A_saved_hall_brings_the_cat_back()
        {
            g = Game.Open(new Shop(), new ItemShop(), new HouseCat());
            g.NewGame(978);
            g.MoveIn(Make.Room(1), 0);
            var d = Add(g.Venue.hall, HouseCatPack.Id, 1.5f, -2f);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var h = Game.Open(new Shop(), new ItemShop(), new HouseCat());
            h.Load(file);
            Assert.IsTrue(d.Same(h.Venue.hall.items.Single(i => i.id == d.id)));
        }

        [Test] public void The_cat_item_does_not_block_the_way()
        {
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.data.room.w = 12; world.data.room.d = 10;
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
            var p = world.Add(Catalog.Get(HouseCatPack.Id).NewData());
            Assert.IsEmpty(p.NavBlocks());
            var path = new List<Vector2>();
            Assert.IsTrue(world.nav.FindPath(new Vector2(-5, 0), new Vector2(5, 0), path));
            Assert.IsTrue(world.nav.LineFree(new Vector2(-5, 0), new Vector2(5, 0)), "kedinin üstünden geçilebilir");
        }

        // ---------- mekân ----------
        [Test] public void When_you_move_the_cat_stays_in_the_old_venue()
        {
            g = Make.Day(new HouseCat());
            var old = Add(g.Venue.hall, HouseCatPack.Id, 1f, 1f);
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            Assert.IsEmpty(g.Venue.hall.items);
            Assert.AreEqual(HouseCatPack.Id, g.Core.past[0].hall.items.Single(i => i.id == old.id).type);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var h = Game.Open(new HouseCat());
            h.Load(file);
            Assert.AreEqual(HouseCatPack.Id, h.Core.past[0].hall.items.Single(i => i.id == old.id).type, "kayıttan sonra da eski mekânda");
            Assert.IsEmpty(h.Venue.hall.items);
        }

        // ---------- gece ----------
        [Test] public void The_cat_walks_sleeps_by_the_stove_sits_and_rests_on_a_lap_without_climbing_a_table()
        {
            Open(stove: true, withGuest: true, table: true);
            var hc = g.Find<HouseCat>();
            var table = world.items.Values.First(p => p.data.type == "round");
            var stove = world.items.Values.First(p => p.data.type == "soba");
            var seen = new HashSet<HouseCat.CatState>();
            bool stoveSleep = false, lap = false;

            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 900 && g.Phase == Phase.Night; i++)
            {
                g.Tick(.1f);
                if (hc.FirstCat is not { } c) continue;
                seen.Add(c.State);
                if (c.State == HouseCat.CatState.Sleep && c.AtStove)
                {
                    stoveSleep = true;
                    Assert.IsTrue(stove.Footprint.Contains(c.Pos, 1.1f), "sobanın yanında değil");
                    Assert.IsFalse(stove.Footprint.Contains(c.Pos, .02f), "sobanın içinde");
                }
                if (c.State == HouseCat.CatState.Lap)
                {
                    lap = true;
                    Assert.IsTrue(c.OnLap);
                    Assert.IsNotNull(c.LapSeat);
                }
                if (c.State != HouseCat.CatState.Lap) Assert.IsTrue(world.nav.IsFree(c.Pos), $"{c.State} yürünebilir yerde değil");
                Assert.IsFalse(table.Footprint.Contains(c.Pos, .02f), $"{c.State} masanın üstünde");
            }
            CollectionAssert.AreEquivalent(new[] { HouseCat.CatState.Sleep, HouseCat.CatState.Walk, HouseCat.CatState.Sit, HouseCat.CatState.Lap }, seen);
            Assert.IsTrue(stoveSleep, "sobanın yanında uyumadı");
            Assert.IsTrue(lap, "kucağa çıkmadı");
        }

        [Test] public void Without_a_stove_it_sleeps_in_its_bed_and_no_one_to_hold_it_means_no_lap()
        {
            Open(stove: false, withGuest: false, table: true);
            var hc = g.Find<HouseCat>();
            var table = world.items.Values.First(p => p.data.type == "round");
            var seen = new HashSet<HouseCat.CatState>();
            bool bed = false;
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 900 && g.Phase == Phase.Night; i++)
            {
                g.Tick(.1f);
                if (hc.FirstCat is not { } c) continue;
                seen.Add(c.State);
                if (c.State == HouseCat.CatState.Sleep) { Assert.IsFalse(c.AtStove); bed |= c.InBed; }
                Assert.AreNotEqual(HouseCat.CatState.Lap, c.State);
                Assert.IsTrue(world.nav.IsFree(c.Pos), $"{c.State} yürünebilir yerde değil");
                Assert.IsFalse(table.Footprint.Contains(c.Pos, .02f), $"{c.State} masanın üstünde");
            }
            CollectionAssert.IsSubsetOf(new[] { HouseCat.CatState.Sleep, HouseCat.CatState.Walk, HouseCat.CatState.Sit }, seen);
            CollectionAssert.Contains(seen.ToList(), HouseCat.CatState.Walk);
            CollectionAssert.Contains(seen.ToList(), HouseCat.CatState.Sit);
            Assert.IsTrue(bed, "yatakta uyumadı");
        }

        [Test] public void A_guest_who_stands_up_puts_the_cat_back_on_the_floor()
        {
            Open(stove: true, withGuest: true, table: false);
            var hc = g.Find<HouseCat>();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 900 && hc.FirstCat?.State != HouseCat.CatState.Lap; i++) g.Tick(.1f);
            Assert.AreEqual(HouseCat.CatState.Lap, hc.FirstCat.State);
            guestSeat.user = null; guest.seat = null;
            g.Tick(.1f);
            var c = hc.FirstCat;
            Assert.AreNotEqual(HouseCat.CatState.Lap, c.State);
            Assert.IsTrue(world.nav.IsFree(c.Pos));
            Assert.IsFalse(c.OnLap);
        }

        [Test] public void At_night_the_built_model_splits_into_bed_and_cat_and_returns_by_day()
        {
            Open(stove: true, withGuest: false, table: false);
            var hc = g.Find<HouseCat>();
            var p = world.items.Values.First(i => i.data.type == HouseCatPack.Id);
            var built = p.transform.Find("Model").GetChild(0).GetComponent<MeshRenderer>();
            Assert.IsTrue(built.enabled, "gündüz yataklı model görünür");
            Assert.IsNull(p.transform.Find("Model/HouseCatBed"));

            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            g.Tick(.05f);
            Assert.IsFalse(built.enabled);
            Assert.IsNotNull(p.transform.Find("Model/HouseCatBed"));
            Assert.IsNotNull(world.transform.Find("HouseCat_" + p.data.id));
            Assert.IsTrue(hc.HasCat);

            for (int i = 0; i < 900 && g.Phase == Phase.Night; i++) g.Tick(.1f);
            Assert.AreNotEqual(Phase.Night, g.Phase);
            Assert.IsTrue(built.enabled, "sabah yataklı model geri gelir");
            Assert.IsNull(p.transform.Find("Model/HouseCatBed"));
            Assert.IsNull(world.transform.Find("HouseCat_" + p.data.id));
            Assert.IsFalse(hc.HasCat);
        }
    }
}
