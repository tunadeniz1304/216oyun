using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Kumarhanenin servisi ve karşılaması (#1003): puro dolabı, şampanya kulesi, açık büfe, piyano, döner kapı, altın telefon.
    public class ServiceTests
    {
        World previous, world;
        Game g;

        [SetUp] public void Up()
        {
            Game.Close();
            previous = World.I;
            GameMode.OldMenu = false;
            ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = previous;
        }

        /// 27 x 14 kumarhane; VIP oda ön kenarda, (-11, -9.2).
        void Open(params GameSystem[] more)
        {
            g = Game.Open(new GameSystem[] { new Service(), new NightShift(), new Rooms(), new VenueStats(), new ItemShop() }.Concat(more).ToArray());
            g.NewGame(1003);
            var v = Make.Room(3);
            (v.hall.room.w, v.hall.room.d) = (27, 14);
            v.hall.rooms.Add(new RoomZone { room = nameof(RoomKind.Vip), x = -10.8f, z = -9.2f, w = 5.4f, d = 4, door = -10.8f });
            g.MoveIn(v, 0);
            g.Set(Stat.Cash, 60000, "test");
        }
        ItemData Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.x, d.z) = (g.Venue.hall.nextId++, x, z);
            g.Venue.hall.items.Add(d);
            return d;
        }
        NightPlan Plan => g.Find<NightShift>().Plan();

        static readonly object[] Sold =
        {
            new object[] { Service.Cigars, "Cigar cabinet", 900 }, new object[] { Service.Champagne, "Champagne tower", 600 }, new object[] { Service.Buffet, "Buffet", 1800 },
            new object[] { Service.Door, "Revolving door", 2200 }, new object[] { Service.Phone, "Gold phone", 500 }, new object[] { Service.Piano, "Grand piano", 1800 }
        };
        [TestCaseSource(nameof(Sold))]
        public void Sold_in_the_casino_says_what_it_does_and_comes_back_from_a_save(string key, string name, int price)
        {
            Open();
            var def = Catalog.Get(key);
            Assert.AreEqual(name, Lang.T(def.name));
            Assert.AreEqual(price, ItemStats.Price(def.NewData(), 3));
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsFalse(GameMode.Locked(def));
            g.Venue.tier = 2;
            Assert.IsTrue(GameMode.Locked(def));
            g.Venue.tier = 3;
            Assert.IsNotNull(ItemPacks.Does(key));
            Assert.LessOrEqual(ItemPacks.Does(key).Length, 72);
            var built = Catalog.Build(def.NewData());
            int triangles = built.mesh.triangles.Length / 3 + built.partMeshes.Sum(p => p.mesh.triangles.Length / 3);
            TestContext.Out.WriteLine($"{name}: {triangles} üçgen");
            Assert.Less(triangles, 10000);

            var d = Put(key, 0, 0);
            var loaded = Game.Open(new Service(), new NightShift(), new Rooms(), new VenueStats());
            loaded.Load(JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())));
            Assert.AreEqual(key, loaded.Venue.hall.items.Single(i => i.id == d.id).type);
        }

        [Test] public void A_casino_without_them_plays_exactly_as_before()
        {
            Open();
            var p = Plan;
            Assert.AreEqual((0f, false, 1f, 0f), (p.cigars, p.champagne, p.foodStay, p.doorSaves));
            Assert.AreEqual(0, Service.FoodDue(g));
        }

        // ---------- puro ----------
        [Test] public void Cigars_sell_only_in_the_vip_room()
        {
            Open();
            var d = Put(Service.Cigars, 4, 4);
            Assert.AreEqual("Works only in the VIP room", g.OutOfUse(d));
            Assert.AreEqual(0, Plan.cigars);
            (d.x, d.z) = (-10.8f, -8.5f);
            Assert.IsNull(g.OutOfUse(d));
            Assert.AreEqual(Service.CigarShare, Plan.cigars);
        }

        static List<int> Drinks(float cigars, bool vip)
        {
            var plan = new NightPlan { seed = 5, tier = 3, bar = true, cigars = cigars };
            plan.tables.Add(new GameTable { type = "roulette", seats = 6, edge = .027f, vip = vip });
            var sim = new NightSim(plan);
            var pays = new List<int>();
            sim.Drank += (_, pay) => pays.Add(pay);
            sim.Bring(GuestType.Gambler, 6, vip);
            sim.Run(40);
            return pays;
        }
        [Test] public void A_vip_drink_comes_with_a_cigar()
        {
            var (plain, with) = (Drinks(0, true), Drinks(Service.CigarShare, true));
            Assert.Greater(plain.Count, 0);
            Assert.AreEqual(plain.Select(p => p + Mathf.RoundToInt(p * Service.CigarShare)), with);
            CollectionAssert.AreEqual(Drinks(0, false), Drinks(Service.CigarShare, false), "salondakiler almaz");
        }

        // ---------- şampanya ----------
        [Test] public void A_big_win_brings_champagne_once_to_everyone_at_the_table()
        {
            float cheered = 0, plain = 0;
            int served = 0;
            for (int seed = 0; seed < 20; seed++)
                foreach (bool tower in new[] { true, false })
                {
                    var plan = new NightPlan { seed = seed, tier = 3, champagne = tower };
                    plan.tables.Add(new GameTable { type = "roulette", seats = 6, edge = .027f });
                    var sim = new NightSim(plan);
                    var guests = sim.Bring(GuestType.Tourist, 6);
                    float last = -100;
                    sim.Toasted += (winner, table) =>
                    {
                        served++;
                        Assert.IsTrue(tower);
                        Assert.Contains(winner, table.players);
                        Assert.IsTrue(table.players.All(p => p.treat == Service.ToastMood));
                        Assert.GreaterOrEqual(sim.Time - last, Service.ToastRest);
                        last = sim.Time;
                    };
                    sim.Run(30);
                    if (tower) cheered += guests.Average(x => x.mood); else { plain += guests.Average(x => x.mood); Assert.IsTrue(guests.All(x => x.treat == 0)); }
                }
            Assert.Greater(served, 10);
            Assert.Greater(cheered, plain);
        }

        // ---------- büfe ----------
        [Test] public void The_buffet_keeps_guests_a_little_longer_and_costs_food_every_night()
        {
            Open(new Costs(), new Wear());
            float before = g.Find<Costs>().Tonight;
            Put("slot", 0, 3);
            Put(Service.Buffet, 5, 0);
            Put(Service.Buffet, 5, 3);
            Assert.AreEqual(Service.FoodStay, Plan.foodStay, "ikincisi eklemez");
            Assert.GreaterOrEqual(g.Find<Costs>().Tonight - before, Service.FoodCost);
            Make.PlayNight(g);
            Assert.AreEqual(-Service.FoodCost, g.Report.lines.Single(l => l.why == Service.Food).amount);
            Assert.AreEqual(-Service.FoodCost, new ReportSheet(g.Report).costs.Single(r => r.name == Service.Food).amount);

            float Stay(float times)
            {
                var plan = new NightPlan { seed = 3, tier = 3, foodStay = times };
                plan.tables.Add(new GameTable { type = "roulette", seats = 6, edge = .027f });
                var sim = new NightSim(plan);
                var left = new List<float>();
                sim.Left += x => { if (x.why == Leave.Done) left.Add(sim.Time); };
                sim.Bring(GuestType.Local, 6);
                sim.Run(Tuning.NightLength);
                return left.Average();
            }
            Assert.Greater(Stay(1.05f), Stay(1));
        }

        // ---------- döner kapı ----------
        void OpenWorld()
        {
            Open();
            world = World.I = new GameObject("ServiceWorld").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("ServiceRoom").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(g.Venue.hall, false);
        }
        [Test] public void The_door_goes_into_the_entrance_and_guests_walk_through_it()
        {
            OpenWorld();
            var d = Catalog.Get(Service.Door).NewData();
            (d.x, d.z, d.rot) = (6, 3, 90);
            world.ClampToRoom(d);
            Assert.AreEqual((-13.2f, 0f, 0f), (d.x, d.z, d.rot));
            Assert.IsTrue(world.CanPlace(d, out var why), why);
            var door = world.Add(d);
            Assert.IsTrue(world.nav.IsFree(new Vector2(-13, 0)), "içinden geçilir");
            var second = Catalog.Get(Service.Door).NewData();
            world.ClampToRoom(second);
            Assert.IsFalse(world.CanPlace(second, out why));
            Assert.AreEqual("One revolving door is enough", why);
            Assert.IsTrue(RevolvingDoor.Here);
            Assert.IsFalse(FixedSize.Turns(Catalog.Get(Service.Door)));

            var wings = door.Part(RevolvingDoor.Wings);
            var still = wings.localRotation;
            RevolvingDoor.Turn(door, .1f);
            Assert.AreEqual(0, Quaternion.Angle(still, wings.localRotation), .01f, "kimse yokken durur");
        }
        [Test] public void Guests_reach_their_first_table_faster()
        {
            Open();
            Put(Service.Door, -13.2f, 0);
            Assert.AreEqual(Service.DoorSaves, Plan.doorSaves);
            float First(float saves)
            {
                var plan = new NightPlan { seed = 2, tier = 3, doorSaves = saves };
                plan.tables.Add(new GameTable { type = "roulette", seats = 4, edge = .027f });
                var sim = new NightSim(plan);
                float at = 0;
                sim.Played += (_, _, _) => { if (at == 0) at = sim.Time; };
                sim.Bring(GuestType.Local, 1);
                sim.Run(12);
                return at;
            }
            Assert.AreEqual(First(0) - Service.DoorSaves, First(Service.DoorSaves), .01f);
        }

        // ---------- altın telefon ----------
        /// Gündüz verilen haber geceyle aynı olmalı: aynı zar, aynı sonuç.
        [Test] public void The_phone_rings_in_the_morning_only_when_a_whale_is_really_coming()
        {
            int rings = 0, whales = 0;
            for (int night = 0; night < 24; night++)
            {
                Open(new Whales());
                g.Core.seed = 100 + night;
                g.Set(Stat.Trust, 90, "test");
                Put("roulette", -10.8f, -9.2f);
                Assert.IsFalse(g.Find<Service>().WhaleBooked, "telefon yok");
                Put(Service.Phone, 3, 3);
                Assert.IsTrue(g.Find<Service>().WhaleTableReady);
                bool booked = g.Find<Service>().WhaleBooked, came = false; // gündüz, kapılar açılmadan
                Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                for (int i = 0; i < 1400 && g.Phase == Phase.Night; i++) g.Tick(.05f);
                came = g.Find<NightShift>().Sim.Guests.Exists(x => x.kind == GuestType.Whale);
                Assert.AreEqual(booked, came, $"gece {night}");
                if (booked) rings++;
                if (came) whales++;
                Game.Close();
            }
            Assert.That(rings, Is.InRange(5, 21));
            Assert.AreEqual(rings, whales);
        }

        /// Sabah telefonu çalar, oyuncu gündüz VIP masasının kuralını düzeltince balina oturur.
        [Test] public void A_morning_call_lets_the_player_give_the_whale_a_fair_vip_table()
        {
            int seed = -1;
            for (int s = 0; s < 200 && seed < 0; s++)
            {
                Open(new Whales());
                g.Core.seed = s; g.Set(Stat.Trust, 90, "test");
                Put("blackjack", -10.8f, -9.2f);
                Put(Service.Phone, 3, 3);
                if (g.Find<Service>().WhaleBooked) seed = s;
                Game.Close();
            }
            Assert.GreaterOrEqual(seed, 0, "denenen tohumlarda balina yok");
            var service = Morning(seed, fair: false);
            Assert.IsTrue(service.WhaleBooked);
            Assert.IsTrue(service.Calls == 1 && service.LastCall == Service.NeedsTable, "uygunsuz VIP masada uyarı gelmeli");
            Assert.IsFalse(service.WhaleTableReady);
            HouseEdge.SetRule(g.Venue.hall.items.Single(d => d.type == "blackjack"), 0); // gündüz 3:2'ye çevir
            Assert.IsTrue(service.WhaleTableReady);
            Assert.IsTrue(Came(), "3:2 VIP masada balina gelmeli");

            service = Morning(seed, fair: true);
            Assert.IsTrue(service.WhaleBooked);
            Assert.IsTrue(service.Calls == 1 && service.LastCall == Service.Booked, "uygun VIP masada müjde gelmeli");
            Assert.IsTrue(service.WhaleTableReady);
        }

        /// Sabahı, telefon ve VIP blackjack masası hazır bir kumarhaneyle açar. fair: 3:2, değilse 6:5.
        Service Morning(int seed, bool fair)
        {
            g = Game.Open(new GameSystem[] { new Service(), new NightShift(), new Rooms(), new VenueStats(), new ItemShop(), new Whales() });
            g.NewGame(seed); g.Set(Stat.Trust, 90, "test");
            var v = Make.Room(3);
            (v.hall.room.w, v.hall.room.d) = (27, 14);
            v.hall.rooms.Add(new RoomZone { room = nameof(RoomKind.Vip), x = -10.8f, z = -9.2f, w = 5.4f, d = 4, door = -10.8f });
            ItemData Add(string key, float x, float z) { var d = Catalog.Get(key).NewData(); (d.id, d.x, d.z) = (v.hall.nextId++, x, z); v.hall.items.Add(d); return d; }
            Add(Service.Phone, 3, 3);
            var table = Add("blackjack", -10.8f, -9.2f);
            if (fair) HouseEdge.SetRule(table, 0); // Pays 3 to 2, balinanın hissettiği pay %0,5
            g.MoveIn(v, 0);
            return g.Find<Service>();
        }

        bool Came()
        {
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 1400 && g.Phase == Phase.Night; i++) g.Tick(.05f);
            return g.Find<NightShift>().Sim.Guests.Exists(x => x.kind == GuestType.Whale);
        }

        // ---------- piyano ----------
        [Test] public void Tables_near_the_piano_are_happier()
        {
            Open();
            var near = Put("roulette", 0, 2);
            var far = Put("roulette", 9, 2);
            Put(Service.Piano, 0, 5);
            Put(Service.Piano, 2, 5);
            var plan = Plan;
            Assert.AreEqual(3, plan.tables.Single(t => t.id == near.id).near, "ikincisi eklemez");
            Assert.AreEqual(0, plan.tables.Single(t => t.id == far.id).near);
            StringAssert.Contains("Grand piano", Zones.Note(g, near));
        }

        // ---------- ölçüm ----------
        /// Dolu kumarhanede her eşyanın gecelik beklenen kazancı.
        [Test] public void What_each_one_earns_in_a_full_casino()
        {
            double Night(System.Action<NightPlan> set)
            {
                double sum = 0;
                const int nights = 150;
                for (int seed = 0; seed < nights; seed++)
                {
                    var plan = new NightPlan { seed = seed, guests = 90, vips = 6, tier = 3, bar = true, trust = 60, comfort = 20 };
                    int id = 0;
                    foreach (var c in CasinoVenue.Crowded)
                        if (HouseEdge.Of(c.type) is { } game) plan.tables.Add(new GameTable { id = ++id, type = c.type, edge = HouseEdge.Edge(new ItemData { type = c.type }), seats = c.type == "slot" ? 7 : 5 });
                    plan.tables.Add(new GameTable { id = 99, type = "roulette", edge = .027f, seats = 6, vip = true });
                    set(plan);
                    var sim = new NightSim(plan);
                    sim.Run(Tuning.NightLength);
                    sim.Close();
                    sum += plan.tables.Sum(t => (double)t.bets * t.edge) + sim.Drinks;
                }
                return sum / nights;
            }
            double plain = Night(_ => { });
            var gains = new Dictionary<string, double>
            {
                ["puro"] = Night(p => p.cigars = Service.CigarShare) - plain, ["şampanya"] = Night(p => p.champagne = true) - plain,
                ["büfe"] = Night(p => p.foodStay = Service.FoodStay) - plain - Service.FoodCost, ["kapı"] = Night(p => p.doorSaves = Service.DoorSaves) - plain,
                ["piyano"] = Night(p => { foreach (var t in p.tables.Take(4)) t.near = 3; }) - plain
            };
            // #1162 fiyatları: servis eşyası hem dekor hem etki; bedelini kaç gecede çıkardığına bakılır.
            var prices = new Dictionary<string, int> { ["puro"] = 900, ["şampanya"] = 600, ["büfe"] = 1800, ["kapı"] = 2200, ["piyano"] = 1800 };
            TestContext.Out.WriteLine($"gecelik {plain:0}; " + string.Join(", ", gains.Select(x => $"{x.Key} {x.Value:+0;-0}" + (System.Math.Abs(x.Value) < .5 ? "" : $" ({prices[x.Key] / x.Value:0.0} gece)"))));
            foreach (var x in gains) Assert.Less(System.Math.Abs(x.Value) / plain, .06, x.Key + " gecenin %6'sını geçmesin");
            foreach (string key in new[] { "puro", "büfe", "kapı" })
            {
                Assert.Greater(gains[key], 0.0, key + " nakit kazandırmalı");
                Assert.That(prices[key] / gains[key], Is.GreaterThanOrEqualTo(2.5).And.LessThanOrEqualTo(10), key + " bedelini makul sürede çıkarsın");
            }
            // Şampanya ve piyano nakit değil keyif getirir (kendi testleri ayrı); fiyatları dekor karşılığıdır.
            Assert.Less(System.Math.Abs(gains["şampanya"]), plain * .01, "şampanya");
            Assert.Less(System.Math.Abs(gains["piyano"]), plain * .01, "piyano");
        }
    }
}
