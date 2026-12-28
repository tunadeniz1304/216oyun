using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// 3. mekân, kumarhane (#338): şartlar, odalar, taşınma, kayıt. Ekransız, oyunun bütün sistemleriyle.
    public class CasinoRulesTests
    {
        Game g;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static readonly RoomKind[] Seven = { RoomKind.Vip, RoomKind.Bar, RoomKind.Toilet, RoomKind.Stage, RoomKind.SlotHall, RoomKind.Vault, RoomKind.SecretEntrance };
        static VenueDef Three => VenueDefs.Of(3);
        Rooms Shop => g.Find<Rooms>();
        CityMap Map => g.Find<CityMap>();
        Staff Staff => g.Find<Staff>();
        LayoutData Hall => g.Venue.hall;

        void New()
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            g.Core.seed = 338;
        }
        void Go(int tier)
        {
            Assert.IsNull(g.Find<Moving>().Jump(tier));
            g.Set(Stat.Cash, tier == 3 ? 80000 : 40000, "test");
        }
        void Casino() { New(); Go(3); }
        void Water() => Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water)));
        void Buy(params RoomKind[] kinds)
        {
            foreach (var k in kinds) { if (k == RoomKind.SlotHall) { Assert.IsTrue(Shop.OpenOldSlotHall(), "eski kayıttaki slot salonu (#960)"); continue; } Assert.IsNull(Shop.WhyNot(Rooms.Def(k)), k.ToString()); Assert.IsTrue(Shop.Buy(Rooms.Def(k))); }
        }
        float Total(string name) => g.Find<VenueStats>().Total(VenueStats.Five.Single(v => v.name == name));
        static string Json(object o) => JsonUtility.ToJson(o);
        Game Reload()
        {
            var file = JsonUtility.FromJson<SaveFile>(Json(g.ToSave()));
            g = Game.Open(Game.FindSystems());
            g.Load(file);
            return g;
        }

        // ---------- alma ----------
        [Test] public void One_missing_condition_keeps_the_casino_closed([Values(Need.Goals, Need.Reputation, Need.Cash)] Need missing)
        {
            New();
            Go(2);
            g.OpenMap();
            if (missing != Need.Goals) g.Find<Goals>().Force(VenueDefs.FiveQuietNights);
            g.Set(Stat.Reputation, missing == Need.Reputation ? 69 : 70, "test");
            g.Set(Stat.Cash, missing == Need.Cash ? 14999 : 15000, "test");

            CollectionAssert.AreEqual(new[] { missing }, Map.CanBuy(Three).terms.Where(t => !t.done).Select(t => t.need));
            Assert.IsFalse(Map.Buy(Three, Staff.All));
            Assert.AreEqual(2, g.Venue.tier);
        }

        [Test] public void With_all_three_the_casino_is_bought_empty()
        {
            New();
            Go(2);
            g.OpenMap();
            g.Find<Goals>().Force(VenueDefs.FiveQuietNights);
            g.Set(Stat.Reputation, 70, "test");
            g.Set(Stat.Cash, 15000, "test");
            Assert.IsTrue(Map.Buy(Three, Staff.All));
            Assert.AreEqual(3600, g.Cash, "bedel ödendi, müdür bırakılmayan kulüp yüzde 60'a satıldı");
            Assert.AreEqual(3, g.Venue.tier);
            Assert.IsEmpty(Hall.items);
            Assert.IsEmpty(Hall.rooms);
            Assert.IsEmpty(Hall.works);
            Assert.AreEqual(CasinoVenue.Look, Hall.room.look);
            Assert.AreEqual((CasinoVenue.Width, CasinoVenue.Depth), (Hall.room.w, Hall.room.d));
            Assert.AreEqual("Casino Baron", g.Find<Goals>().Title);
        }

        [Test] public void Both_old_venues_have_their_own_line_in_the_night_report()
        {
            New();
            var old = g.Find<OldVenues>();
            static Worker Manager(int id, string name) => new() { id = id, name = name, role = Role.Manager.ToString(), skill = 4, loyalty = 3, wage = StaffTuning.Wage(Role.Manager, 4) };
            void Night()
            {
                var d = Catalog.Get("hilo").NewData();
                d.id = Hall.nextId++;
                Hall.items.Add(d);
                Staff.Assign(Staff.ForceHire(Role.Dealer), d.id);
                g.SkipNight();
                g.NextDay();
            }
            Go(1);
            Night();
            old.Chosen = Manager(901, "Ada");
            Go(2);
            Night();
            old.Chosen = Manager(902, "Ege");
            Go(3);
            Assert.AreEqual(2, Moving.Past.Count);
            g.SkipNight();
            foreach (var v in Moving.Past) Assert.AreEqual(1, g.Report.lines.Count(l => l.stat == Stat.Cash && !l.day && l.why == v.name), v.name);
        }

        // ---------- odalar ----------
        [Test] public void Seven_rooms_and_the_front_fill_the_building()
        {
            Casino();
            CollectionAssert.AreEqual(new[] { RoomKind.Front }.Concat(Seven).Append(RoomKind.Office).Append(RoomKind.Security).Append(RoomKind.CountRoom).Append(RoomKind.LoadingDoor).Append(RoomKind.Kitchen).Append(RoomKind.RaceBook).Append(RoomKind.Terrace).Append(RoomKind.Restaurant).Where(k => k != RoomKind.SlotHall), Rooms.OnSale.Select(r => r.kind));
            Assert.AreEqual(13, Rooms.Limit, "güvenlik (#993), sayım odası (#1004), yükleme kapısı (#1007), mutfak (#1005), bahis salonu (#1008) ve teras (#1006) ötekilerin hakkını yemez");
            Assert.AreEqual(13, Three.rooms, "ana salon ve dıştaki ön yüz sayılmaz (#599), slot salonu da (#960)");
            var front = Rooms.Def(RoomKind.Front);
            Assert.AreEqual(("Hotel front", 9000, 200, true), (front.name, front.price, front.rent, front.outside));
            Water();
            float privacy = Total("Privacy");
            Buy(RoomKind.Front);
            Assert.AreEqual(privacy + 15, Total("Privacy"));
            Buy(Seven);
            var hall = HallPlan.Hall(Hall);
            var lots = Seven.Select(k => Rooms.Area(k).Value).ToArray();
            Assert.AreEqual(hall.xMin, lots[0].xMin, .001f);
            Assert.AreEqual(hall.xMax, lots[^1].xMax, .001f, "yedi oda ön kenarı tam doldurur");
            for (int i = 1; i < lots.Length; i++) Assert.AreEqual(HallPlan.Wall, lots[i].xMin - lots[i - 1].xMax, .001f);
            Assert.AreEqual(120 + 600 + 320 + 350 + 240 + 90 + 60 + 200, Rooms.Rent);
            foreach (var r in Rooms.OnSale) if (r.kind != RoomKind.Restaurant) Assert.AreEqual(RoomDefs.Extra(r.kind) ? RoomOrder.NoSpace : "Already yours", Shop.WhyNot(r), r.name); // tablo ölçüsünde salon dolu (#845)
        }

        // ---------- kayıt ----------
        [Test] public void The_save_keeps_the_casino()
        {
            Casino();
            Water();
            Buy(RoomKind.Front, RoomKind.Stage, RoomKind.Vip);
            string venue = Json(g.Venue);
            Reload();
            Assert.AreEqual(venue, Json(g.Venue));
        }

        [Test] public void A_placeholder_casino_of_an_old_save_becomes_the_casino_once()
        {
            Casino();
            var old = new LayoutData { people = new PeopleData { waiters = 0, guards = 0 } };
            var plant = Catalog.Get("plant").NewData();
            (plant.id, plant.x, plant.z) = (old.nextId++, 2, 3);
            old.items.Add(plant);
            old.room.wood = 2;
            g.Venue.hall = old;
            string things = Json(plant);

            Reload();
            Assert.AreEqual(CasinoVenue.Look, Hall.room.look);
            Assert.AreEqual((CasinoVenue.Width, CasinoVenue.Depth), (Hall.room.w, Hall.room.d));
            Assert.AreEqual(2, Hall.room.wood, "oyuncunun seçtiği ahşap kalır");
            Assert.AreEqual(CasinoVenue.Hall().room.wall, Hall.room.wall);
            Assert.AreEqual(1.4f, Hall.people.speed, .001f);
            Assert.AreEqual(things, Json(Hall.items.Single()));
            string venue = Json(g.Venue);
            Reload();
            Assert.AreEqual(venue, Json(g.Venue), "ikinci açılışta değişmez");
        }

        // ---------- oyunlar, müşteri, görünüş ----------
        [Test] public void Video_poker_waits_for_the_casino_and_more_guests_come()
        {
            New();
            var poker = Catalog.Get("videopoker");
            Go(2);
            Assert.IsTrue(GameMode.Locked(poker));
            Go(3);
            Assert.IsTrue(GameMode.InShop(poker) && !GameMode.Locked(poker));
            Assert.AreEqual(15, NightNumbers.Demand(3, 50, 0, 1, 200), "itibar 50, cazibe yok: taban");
        }

        [Test] public void Only_the_casino_sees_its_carpet_and_walls()
        {
            int floors = Mats.FloorNames.Length, walls = Palette.RoomWalls.Length;
            Assert.AreEqual(floors, Mats.FloorKeys.Length);
            Assert.AreEqual("FloorCasino", Mats.FloorKeys[CasinoVenue.Carpet]);
            Assert.IsNotNull(Mats.Floor(CasinoVenue.Carpet).GetTexture("_BaseMap"));
            CollectionAssert.AreEqual(new[] { "FloorDance", "FloorBlack", "FloorDark" }, Mats.FloorKeys.Skip(8).Take(3), "kayıtlardaki sıra değişmez");
            CollectionAssert.AreEqual(new[] { Pal.WallViolet, Pal.WallMidnight, Pal.WallMagenta, Pal.WallVelvet, Pal.WallIvory }, Palette.RoomWalls.Skip(8));
            New();
            Go(1);
            Assert.AreEqual((8, 8), (GameMode.FloorChoices.Length, GameMode.WallChoices.Length));
            Go(2);
            Assert.AreEqual((21, 11), (GameMode.FloorChoices.Length, GameMode.WallChoices.Length));
            Go(3);
            Assert.AreEqual((floors, walls), (GameMode.FloorChoices.Length, GameMode.WallChoices.Length));
            Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Floor)));
            Assert.AreEqual(CasinoVenue.Carpet, Hall.room.floor);
        }
    }

    /// Kumarhanenin salonu gerçekten kurulur: dokuz oyun ve yedi oda, her yere yürünür.
    public class CasinoHallTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        StoryUI oldUI;
        Game g;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            UnityEngine.Random.InitState(338);
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(3));
            g.Core.seed = 338;
            g.Set(Stat.Cash, 80000, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); }; // GameRunner.HallChanged
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        [Test] public void Buying_the_stage_and_the_front_keeps_the_undo_list_and_what_was_bought_stays()
        {
            var rooms = g.Find<Rooms>();
            var d = Catalog.Get("plant").NewData();
            Assert.IsTrue(ItemShop.FindSpot(world, d));
            int start = g.Cash;
            world.Add(d);
            int plant = start - g.Cash;
            Assert.IsTrue(rooms.Buy(Rooms.Def(RoomKind.Stage)), rooms.WhyNot(Rooms.Def(RoomKind.Stage)));
            Assert.IsTrue(rooms.Buy(Rooms.Def(RoomKind.Front)), rooms.WhyNot(Rooms.Def(RoomKind.Front)));
            int paid = start - g.Cash - plant;
            var kit = world.data.items.Where(i => i.type != "plant").Select(i => i.type).ToArray();
            CollectionAssert.IsSubsetOf(StageRoom.Kit, kit);

            Assert.IsTrue(world.CanUndo);
            world.Undo();
            Assert.IsFalse(world.data.items.Exists(i => i.type == "plant"));
            Assert.AreEqual(start - paid, g.Cash);
            Assert.IsTrue(Rooms.Has(RoomKind.Stage));
            Assert.IsTrue(Rooms.Has(RoomKind.Front));
            CollectionAssert.AreEquivalent(kit, world.data.items.Select(i => i.type), "sahnenin takımı yerinde");
            foreach (var i in world.data.items) Assert.IsTrue(world.items.ContainsKey(i.id), i.type);

            var again = Catalog.Get("plant").NewData();
            Assert.IsTrue(ItemShop.FindSpot(world, again));
            world.Add(again);
            CollectionAssert.AllItemsAreUnique(world.data.items.Select(i => i.id));
        }

        [Test] public void The_furnished_casino_has_all_nine_games_and_every_seat_and_room_is_reachable()
        {
            g.Find<Rooms>().OpenAll();
            foreach (var z in world.data.rooms)
            {
                var r = HallPlan.Of(z);
                int free = 0, reached = 0;
                for (float x = r.xMin + .3f; x < r.xMax - .2f; x += .2f)
                    for (float y = r.yMin + .3f; y < r.yMax - .2f; y += .2f)
                    {
                        var p = new Vector2(x, y);
                        if (!world.nav.IsFree(p)) continue;
                        free++;
                        if (Walk(p)) reached++;
                    }
                Assert.Greater(free, 30, z.room + " içinde yürünecek yer");
                Assert.GreaterOrEqual(reached, free * .97f, z.room + " girişten yürünür");
            }
            Assert.AreEqual(0, CasinoVenue.Furnish(g), string.Join(", ", world.data.items.Select(i => i.type)));
            Assert.AreEqual(8, Rooms.Owned.Count);
            foreach (var key in new[] { "hilo", "barbut", "slot", "fortune", "roulette", "blackjack", "poker", "rocket", "mines", "videopoker" }) Assert.IsTrue(world.items.Values.Any(p => p.data.type == key), key);
            foreach (var p in world.items.Values) foreach (var s in p.seats) Assert.IsTrue(Agent.Reachable(s), $"{p.data.type} ({p.data.x}, {p.data.z}) {s.spec.kind}");
            // döşeliyken de her odanın kapısından girilir
            foreach (var z in world.data.rooms) Assert.IsTrue(Walk(new Vector2(z.door, HallPlan.Of(z).yMax - .3f)), z.room + " kapısı açık");
            Assert.AreEqual(2, g.Find<NightShift>().Plan().tables.Count(t => t.vip && t.open));
            Assert.IsNull(g.WhyClosed());
        }
        bool Walk(Vector2 to) => world.nav.IsFree(to) && world.nav.Region(to) == world.nav.Region(crowd.DoorInside);

        [Test] public void The_shell_glows_at_night_and_has_no_colliders()
        {
            g.Find<Renovation>().DoAll();
            g.Find<Rooms>().OpenAll();
            world.Apply(g.Venue.hall, false);
            var all = world.room.GetComponentsInChildren<Transform>(true);
            Assert.IsTrue(all.Any(t => t.name == "Neon"));
            Assert.IsNotNull(world.room.GetComponentInChildren<ClubGlow>(true));
            Assert.That(world.room.GetComponentsInChildren<Light>(true).Length, Is.InRange(8, 20));
            Assert.IsEmpty(world.room.GetComponentsInChildren<Collider>(true));
            Assert.IsFalse(GameMode.HasStreet);
        }
    }
}
