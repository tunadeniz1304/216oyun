using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Sahne odası, eşyaları ve sanatçılar: ekransız kurallar.
    public class StageRulesTests
    {
        Game g;
        Staff staff;
        Rooms rooms;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        /// 3. mekânda, sahne odası açık. room false: odasız.
        void Open(bool room = true)
        {
            (staff, rooms) = (new Staff(), new Rooms());
            g = Make.Map(new Probe(), new ItemShop(), new Shop(), staff, rooms, new VenueStats(), new StageRoom());
            g.MoveIn(VenueDefs.Of(3).Make(), 0);
            g.Set(Stat.Cash, 9000, "test");
            if (room) Assert.IsTrue(rooms.OpenStage());
        }
        LayoutData Hall => g.Venue.hall;
        ItemData Item(string type) => Hall.items.SingleOrDefault(i => i.type == type);
        ModLine Line(Mod mod, string why) => g.Explain(mod).SingleOrDefault(l => l.why == why);

        [Test] public void The_room_comes_with_its_furniture_and_nobody_pays_for_it_twice()
        {
            Open();
            CollectionAssert.AreEquivalent(StageRoom.Kit, Hall.items.Select(i => i.type));
            Assert.AreEqual(9000, g.Cash);
            g.Find<Shop>().Settle();
            Assert.AreEqual(9000, g.Cash, "eşyaların parası odanın içinde");
            foreach (var d in Hall.items) Assert.AreEqual(0, Economy.Worth(d), d.type + " satılınca para etmemeli");
            Hall.items.RemoveAll(i => i.type == "piano");
            g.Find<Shop>().Settle();
            Assert.AreEqual(9000, g.Cash);
        }

        [Test] public void Its_furniture_belongs_only_there()
        {
            Open();
            var stage = Rooms.Area(RoomKind.Stage).Value;
            foreach (var type in StageRoom.Kit)
            {
                Assert.IsNull(Rooms.WhyNotHere(type, stage.center), type);
                Assert.Contains(type, RoomDefs.Of(RoomKind.Stage).only);
            }
            StringAssert.Contains("No games", Rooms.WhyNotHere("hilo", stage.center));
        }

        /// Oda yeri mekâna göre değişebilir (#338): dar da geniş de olsa her şey içine sığmalı.
        [Test] public void The_furniture_fits_a_room_of_any_width()
        {
            for (float w = StageRoom.Narrowest; w <= 8; w += .4f)
            {
                var z = new RoomZone { room = nameof(RoomKind.Stage), x = 0, z = -8, w = w, d = HallPlan.Depth, door = 0 };
                var r = HallPlan.Of(z);
                var all = StageRoom.Furniture(z);
                var platform = PlacedItem.FootprintOf(all[0], Catalog.Build(all[0]));
                foreach (var d in all)
                {
                    var o = PlacedItem.FootprintOf(d, Catalog.Build(d));
                    var e = o.Extents;
                    Assert.IsTrue(o.c.x - e.x > r.xMin - .02f && o.c.x + e.x < r.xMax + .02f && o.c.y - e.y > r.yMin - .02f && o.c.y + e.y < r.yMax + .02f, $"{d.type} {w:0.0} m odaya sığmıyor");
                    Assert.IsTrue(platform.Contains(new Vector2(d.x, d.z), -.05f), $"{d.type} {w:0.0} m odada platformun dışında");
                }
                for (int i = 1; i < all.Count; i++)
                    for (int j = i + 1; j < all.Count; j++)
                        Assert.IsFalse(PlacedItem.FootprintOf(all[i], Catalog.Build(all[i])).Overlaps(PlacedItem.FootprintOf(all[j], Catalog.Build(all[j])), .02f), $"{all[i].type} ile {all[j].type} çakışıyor, {w:0.0} m");
                var seats = StageRoom.Audience(z);
                Assert.IsTrue(seats.width > .5f && seats.height > 2, $"seyirciye yer yok, {w:0.0} m");
            }
        }

        // ---------- sanatçılar ----------
        [Test] public void Nobody_is_hired_without_a_stage()
        {
            Open(false);
            Assert.AreEqual("Needs a stage", staff.WhyLocked(Role.Singer));
            rooms.OpenStage();
            Assert.IsNull(staff.WhyLocked(Role.Singer));
        }

        /// Yapılan sahnede o gece kimse çıkmaz: maaşı boşa gitmesin (#1236).
        [Test] public void Nobody_is_hired_while_the_stage_is_being_built()
        {
            Open();
            var zone = Hall.rooms.Single(z => z.room == nameof(RoomKind.Stage));
            zone.opens = g.Night + 1;
            Assert.AreEqual(Rooms.OpensLater, staff.WhyLocked(Role.Singer));
            Assert.IsNull(staff.Hire(Role.Singer, 0));
            zone.opens = g.Night;
            Assert.IsNull(staff.WhyLocked(Role.Singer));
        }

        [Test] public void First_a_singer_then_a_pianist()
        {
            Open();
            Assert.IsFalse(staff.Pool(Role.Singer).Any(w => w.pianist));
            var singer = staff.Hire(Role.Singer, 0);
            Assert.IsTrue(staff.Pool(Role.Singer).All(w => w.pianist), "şarkıcı varken adaylar piyanist");
            var pianist = staff.Hire(Role.Singer, 0);
            Assert.AreEqual(("Singer", "Pianist"), (StaffTuning.Title(singer), StaffTuning.Title(pianist)));
            Assert.AreEqual("You have enough", staff.WhyLocked(Role.Singer));
            Assert.AreEqual(Role.Singer, singer.MakeLook().role);
            Assert.AreEqual(Role.Pianist, pianist.MakeLook().role);
            staff.Fire(singer);
            Assert.IsFalse(staff.Pool(Role.Singer).Any(w => w.pianist), "şarkıcı gidince yenisi aranır");
        }

        [Test] public void Performers_raise_appeal_and_demand()
        {
            Open();
            float appeal = g.Value(Mod.Appeal), demand = g.Value(Mod.Demand);
            var w = staff.Hire(Role.Singer, 0);
            Assert.AreEqual(appeal + ShowNumbers.Appeal(w.skill) * Staff.Pace(w), g.Value(Mod.Appeal), .001f);
            Assert.AreEqual(demand * (1 + (ShowNumbers.Demand(w.skill) - 1) * Staff.Pace(w)), g.Value(Mod.Demand), .001f);
            Assert.AreEqual(15, ShowNumbers.Appeal(4), "BALANCE bölüm 6");
        }

        [Test] public void A_performer_needs_the_instrument_on_the_platform()
        {
            Open();
            var singer = staff.Hire(Role.Singer, 0);
            var pianist = staff.Hire(Role.Singer, 0);
            Assert.IsTrue(StageRoom.Ready(singer) && StageRoom.Ready(pianist) && StageRoom.On);
            var room = Rooms.Area(RoomKind.Stage).Value;
            Item("mic").x = room.xMin + .3f; // platformdan indi
            Assert.IsFalse(StageRoom.Ready(singer));
            Assert.IsNull(Line(Mod.Appeal, "Singer"));
            Assert.IsNotNull(Line(Mod.Appeal, "Pianist"));
            Hall.items.RemoveAll(i => i.type == "piano");
            Assert.IsFalse(StageRoom.On);
        }

        /// "Sanatçılı gecede salon doldu": orta karar bir salonda gelen müşteri belirgin artar, cazibe tavandayken de artar.
        [Test] public void A_show_fills_the_house()
        {
            foreach (float appeal in new[] { 6f, 40f })
            {
                int without = NightNumbers.Demand(3, 60, appeal, 1, 200);
                int with = NightNumbers.Demand(3, 60, appeal + ShowNumbers.Appeal(3) * 2, ShowNumbers.Demand(3) * ShowNumbers.Demand(3), 200);
                Assert.Greater(with, without * 1.2f, $"cazibe {appeal}: {without} → {with}");
            }
        }

        [Test] public void The_stage_survives_a_reload()
        {
            Open();
            staff.Hire(Role.Singer, 0);
            staff.Hire(Role.Singer, 0);
            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var again = new Staff();
            g = Game.Open(new Probe(), new ItemShop(), new Shop(), again, new Rooms(), new StageRoom());
            g.Load(save);
            Assert.IsTrue(Rooms.Has(RoomKind.Stage));
            Assert.AreEqual(1, again.All.Count(w => w.pianist));
            Assert.IsTrue(again.All.Where(w => w.Role == Role.Singer).All(StageRoom.Ready));
        }
    }

    /// Salonda: eşyalar gerçekten konabiliyor mu, sanatçı yerine çıkabiliyor mu?
    public class StageHallTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;

        [SetUp] public void Up()
        {
            Game.Close();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(3));
            world.Apply(g.Venue.hall, false);
            Assert.IsTrue(g.Find<Rooms>().OpenStage());
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        [Test] public void Everything_stands_where_it_may_stand()
        {
            foreach (var type in StageRoom.Kit)
            {
                var p = world.items.Values.Single(i => i.data.type == type);
                Assert.IsTrue(world.CanPlace(p.data, out var why), $"{type}: {why}");
                if (type is "piano" or "mic") Assert.AreEqual(.28f, p.transform.position.y, .01f, type + " platformun üstünde");
            }
        }

        [Test] public void Performers_and_guests_can_walk_in()
        {
            foreach (var kind in new[] { SeatKind.Singer, SeatKind.Pianist })
                Assert.IsTrue(Agent.Reachable(world.items.Values.SelectMany(i => i.seats).Single(s => s.spec.kind == kind)), kind.ToString());
            var room = StageRoom.Audience(world.data.rooms.Single());
            int free = 0, all = 0;
            for (float x = room.xMin; x <= room.xMax; x += .2f)
                for (float z = room.yMin; z <= room.yMax; z += .2f)
                {
                    all++;
                    if (world.nav.IsFree(new Vector2(x, z)) && world.nav.Region(new Vector2(x, z)) == world.nav.Region(crowd.DoorInside)) free++;
                }
            Assert.Greater(free, all * .9f, "seyircinin yeri kapıdan yürünebilmeli");
        }
    }
}
