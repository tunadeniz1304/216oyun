using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Kulübün odaları (#332), ekransız: satış, göstergeye etkisi, kira, kayıt, VIP müşteri.
    public class ClubRoomRulesTests
    {
        Game g;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static readonly RoomKind[] Six = { RoomKind.Toilet, RoomKind.Bar, RoomKind.SlotHall, RoomKind.Vault, RoomKind.Vip, RoomKind.SecretEntrance };
        Rooms Shop => g.Find<Rooms>();
        Staff Staff => g.Find<Staff>();
        LayoutData Hall => g.Venue.hall;

        /// Oyunun bütün sistemleriyle tadilatsız, boş bir kulüp.
        void Club(int cash = 30000, int seed = 5)
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(2));
            g.Core.seed = seed;
            g.Set(Stat.Cash, cash, "test");
        }
        void Buy(params RoomKind[] kinds)
        {
            foreach (var k in kinds) { if (k == RoomKind.SlotHall) { Assert.IsTrue(Shop.OpenOldSlotHall(), "eski kayıttaki slot salonu (#960)"); continue; } Assert.IsNull(Shop.WhyNot(Rooms.Def(k)), k.ToString()); Assert.IsTrue(Shop.Buy(Rooms.Def(k))); }
        }
        void Water() => Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water)));
        ItemData Put(string type, float x, float z, float len = 0)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.x, d.z) = (Hall.nextId++, x, z);
            if (len > 0) d.len = len;
            Hall.items.Add(d);
            if (Staff.NeedsDealer(d)) Staff.Assign(Staff.ForceHire(Role.Dealer), d.id);
            return d;
        }
        ItemData PutIn(RoomKind room, string type) { var c = Rooms.Area(room).Value.center; return Put(type, c.x, c.y); }
        float Total(string name) => g.Find<VenueStats>().Total(VenueStats.Five.Single(v => v.name == name));
        Game Reload()
        {
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(Game.FindSystems());
            g.Load(file);
            return g;
        }

        // ---------- satış ----------
        [Test] public void The_club_sells_six_rooms_and_a_front()
        {
            Club();
            CollectionAssert.AreEqual(new[] { RoomKind.Front }.Concat(Six).Append(RoomKind.Office).Append(RoomKind.Security).Append(RoomKind.CountRoom).Append(RoomKind.LoadingDoor).Append(RoomKind.Terrace).Where(k => k != RoomKind.SlotHall), Rooms.OnSale.Select(r => r.kind));
            Assert.AreEqual(10, Rooms.Limit, "güvenlik (#993), sayım odası (#1004), yükleme kapısı (#1007) ve teras (#1006) ötekilerin hakkını yemez");
            var hall = HallPlan.Hall(Hall);
            var lots = Six.Select(k => Rooms.Lot(k).Value).OrderBy(r => r.xMin).ToArray();
            Assert.AreEqual(hall.xMin, lots[0].xMin, .001f);
            Assert.AreEqual(hall.xMax, lots[^1].xMax, .001f, "altı oda ön kenarı tam doldurur");
            for (int i = 1; i < lots.Length; i++) Assert.AreEqual(HallPlan.Wall, lots[i].xMin - lots[i - 1].xMax, .001f);
            Assert.IsNull(Rooms.Lot(RoomKind.Front), "ön yüz oda değildir");
            foreach (var (k, price, rent) in new[] { (RoomKind.Front, 2500, 60), (RoomKind.SlotHall, 2500, 80), (RoomKind.Vault, 2000, 30), (RoomKind.SecretEntrance, 1800, 20), (RoomKind.Vip, 6000, 200) }) Assert.AreEqual((price, rent), (Rooms.Def(k).price, Rooms.Def(k).rent), k.ToString());
        }

        /// #332 "Bitti sayılması için": dört oda da alındı, etkisi göstergede görüldü.
        [Test] public void The_four_rooms_are_bought_and_the_gauges_move()
        {
            Club();
            var before = VenueStats.Five.ToDictionary(v => v.name, v => Total(v.name));
            Buy(RoomKind.SlotHall, RoomKind.Vault, RoomKind.SecretEntrance, RoomKind.Vip);
            Assert.AreEqual(30000 - 2000 - 1800 - 6000, g.Cash, "eski slot salonu bedava açıldı");
            Assert.AreEqual(before["Appeal"] + 5, Total("Appeal"), "slot salonunun puanı mekânla büyür (#685)");
            Assert.AreEqual(before["Security"] + 5, Total("Security"));
            Assert.AreEqual(before["Privacy"] + 8, Total("Privacy"));
            Assert.AreEqual(before["Capacity"], Total("Capacity"));
            PutIn(RoomKind.Vip, "blackjack");
            Assert.Greater(Total("Capacity"), before["Capacity"], "VIP masası kapasiteyi artırır");
            StringAssert.StartsWith("VIP ", g.Find<VenueStats>().Sources(VenueStats.Five.Single(v => v.name == "Capacity")).Single().why);
            Assert.AreEqual(330, Rooms.Rent);
            Put("hilo", 0, 0);
            g.SkipNight();
            Assert.AreEqual(-(330 + CostNumbers.Rent[1]), g.Report.lines.Where(l => l.why == "Rent").Sum(l => l.amount));
        }

        [Test] public void Six_rooms_fill_the_building_and_the_front_still_fits()
        {
            Club();
            Water();
            Buy(Six);
            Assert.AreEqual(6, Hall.rooms.Count);
            Buy(RoomKind.Front);
            Assert.AreEqual(6, Hall.rooms.Count);
            Assert.AreEqual(6, Rooms.Owned.Count);
            foreach (var r in Rooms.OnSale) Assert.AreEqual(RoomDefs.Extra(r.kind) ? RoomOrder.NoSpace : "Already yours", Shop.WhyNot(r), r.name); // tablo ölçüsünde salon dolu (#845)
            Assert.AreEqual(45 + 120 + 80 + 30 + 200 + 20 + 60, Rooms.Rent);
        }

        // ---------- ön yüz ----------
        [Test] public void The_club_front_hides_the_place_and_pleases_the_bank()
        {
            Club();
            float privacy = Total("Privacy");
            int limit = g.Find<Debt>().BankLimit;
            Assert.AreEqual("Not for sale here", Shop.WhyNot(RoomDefs.Of(RoomKind.Front)), "kahvehane kulüpte satılmaz");
            Buy(RoomKind.Front);
            Assert.AreEqual(27500, g.Cash);
            Assert.AreEqual(privacy + 10, Total("Privacy"));
            Assert.IsTrue(g.Explain(Mod.Privacy).Any(l => l.why == "Club front"));
            Assert.Greater(g.Find<Debt>().BankLimit, limit);
            Assert.IsTrue(Rooms.Has(RoomKind.Front));
            Assert.IsNull(Rooms.Area(RoomKind.Front));
            Assert.IsEmpty(Hall.rooms);
            Assert.IsFalse(Shop.Buy(Rooms.Def(RoomKind.Front)), "ikinci kere alınmaz");
            Reload();
            Assert.IsTrue(Rooms.Has(RoomKind.Front));
            Assert.AreEqual(60, Rooms.Rent);
        }

        [Test] public void The_coffee_house_of_the_first_venue_is_as_before()
        {
            g = Make.Map(new Rooms(), new VenueStats());
            g.MoveIn(VenueDefs.Of(1).Make(), 0);
            g.Set(Stat.Cash, 3000, "test");
            CollectionAssert.AreEqual(new[] { RoomKind.Front, RoomKind.Toilet, RoomKind.Bar }, Rooms.OnSale.Select(r => r.kind));
            Assert.AreEqual(("Coffee house", 500, 10), (Rooms.Def(RoomKind.Front).name, Rooms.Def(RoomKind.Front).price, Rooms.Def(RoomKind.Front).rent));
            Assert.IsTrue(Shop.Buy(Rooms.Def(RoomKind.Front)));
            Assert.IsNotNull(Rooms.Area(RoomKind.Front));
            Assert.IsEmpty(Hall.works);
            Assert.AreEqual(10, g.Value(Mod.Privacy), "bina 5, kahvehane 5");
        }

        // ---------- kasa odası ve gizli giriş ----------
        [Test] public void The_vault_lets_an_accountant_in_and_stops_more_robbers()
        {
            Club();
            Assert.AreEqual("Needs a vault", Staff.WhyLocked(Role.Accountant));
            float block = RobberyEvent.Block(g);
            Buy(RoomKind.Vault);
            Assert.IsNull(Staff.WhyLocked(Role.Accountant));
            Assert.IsNotNull(Staff.Hire(Role.Accountant, 0));
            Assert.AreEqual(block + .1f, RobberyEvent.Block(g), 1e-4f);
        }

        [Test] public void The_raid_opens_the_hidden_exit_only_with_the_room([Values] bool room)
        {
            Club();
            if (room) Buy(RoomKind.SecretEntrance);
            Put("hilo", 0, 0);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            g.Tick(1);
            var events = g.Find<Events>();
            Assert.IsNull(events.Try("5.4"));
            Assert.AreEqual(room ? null : "You need the secret entrance.", events.Card.choices.Single(c => c.key == "backdoor").why);
        }

        /// Kaçan müşteri hesaptan da çıkar: o gece artık oynamaz. Sonradan gelenler oynar.
        [Test] public void Guests_who_run_stop_playing()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                Club(seed: seed);
                Buy(RoomKind.SecretEntrance);
                Put("hilo", 0, 0);
                Put("blackjack", 4, 0);
                g.Set(Stat.Heat, 0, "test");
                Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                var sim = g.Find<NightShift>().Sim;
                var events = g.Find<Events>();
                while (sim.Inside.Count < 6 && g.Clock < 60) { g.Tick(.25f); if (events.Card != null) { events.Pick(events.Card.choices.First(c => c.why == null).key); events.Continue(); } }
                var inside = sim.Inside.ToArray();
                Assert.GreaterOrEqual(inside.Length, 6);
                events.Try("5.4");
                events.Pick("backdoor");
                if (events.Card.result == null) { Sim.Hold = false; continue; } // bu sefer tutmadı
                Assert.IsEmpty(sim.Inside);
                Assert.IsTrue(inside.All(x => x.why == Leave.SentAway));
                Assert.AreEqual(inside.Length, g.Find<SecretExit>().Escaped);
                Assert.IsFalse(g.Find<SecretExit>().Running, "salon yokken görüntü beklenmez");
                int hands = inside.Sum(x => x.hands);
                events.Continue();
                Assert.IsTrue(g.SkipNight());
                Assert.AreEqual(hands, inside.Sum(x => x.hands));
                Assert.Greater(sim.Guests.Count, inside.Length, "gece sürer, yenileri gelir");
                return;
            }
            Assert.Fail("gizli çıkış hiç tutmadı");
        }

        // ---------- VIP oda ----------
        [Test] public void Only_rich_guests_sit_at_the_vip_tables_and_they_bring_more_money()
        {
            float vip = 0, others = 0;
            int rich = 0, plain = 0;
            for (int night = 0; night < 30; night++)
            {
                Club(seed: night, cash: 60000);
                g.Set(Stat.Reputation, 60, "test");
                Buy(RoomKind.Vip);
                var own = PutIn(RoomKind.Vip, "blackjack");
                Put("blackjack", 0, 0, 3);
                Put("roulette", 5, 0);
                g.SkipNight();
                var sim = g.Find<NightShift>().Sim;
                Assert.AreEqual(sim.Plan.vips, sim.Guests.Count(x => x.vip));
                Assert.AreEqual(NightNumbers.Vips(NightNumbers.VipGuests, 60, sim.Plan.tables.Single(t => t.vip).seats), sim.Plan.vips);
                Assert.AreEqual(own.id, sim.Plan.tables.Single(t => t.vip).id);
                Assert.IsTrue(sim.Guests.Where(x => x.table is { vip: true } || x.bet > 0 && x.table == null && x.vip).All(x => x.vip));
                rich += sim.Guests.Count(x => x.vip); plain += sim.Guests.Count(x => !x.vip);
                vip += sim.Guests.Where(x => x.vip).Sum(x => (float)x.budget); others += sim.Guests.Where(x => !x.vip).Sum(x => (float)x.budget);
            }
            Assert.Greater(rich, 60);
            Assert.Greater(vip / rich, others / plain * 3, "zengin müşterinin cebi derindir");
        }

        /// Hesabın kendisi: sıradan müşteri boş VIP masasına oturmaz, zengin müşteri orada yer varken başka masaya bakmaz.
        [Test] public void The_night_keeps_the_two_apart()
        {
            for (int seed = 0; seed < 25; seed++)
            {
                var plan = new NightPlan { seed = seed, guests = 14, tier = 2, vips = 3 };
                plan.tables.Add(new GameTable { id = 1, type = "blackjack", seats = 4, edge = .02f });
                plan.tables.Add(new GameTable { id = 2, type = "roulette", seats = 5, edge = .027f, vip = true });
                var sim = new NightSim(plan);
                sim.Seated += x => Assert.AreEqual(x.vip, x.table.vip, $"tohum {seed}, müşteri {x.no}");
                while (sim.Time < Tuning.NightLength) sim.Run(1);
                Assert.AreEqual(3, sim.Guests.Count(x => x.vip && x.hands > 0));
                Assert.AreEqual(17, sim.Guests.Count);
            }
        }
        [Test] public void A_rich_guest_plays_in_the_hall_when_the_vip_tables_are_shut()
        {
            var plan = new NightPlan { seed = 3, guests = 2, tier = 2, vips = 2 };
            plan.tables.Add(new GameTable { id = 1, type = "blackjack", seats = 6, edge = .02f });
            plan.tables.Add(new GameTable { id = 2, type = "roulette", seats = 5, edge = .027f, vip = true, open = false });
            var sim = new NightSim(plan);
            while (sim.Time < Tuning.NightLength) sim.Run(1);
            Assert.AreEqual(2, sim.Guests.Count(x => x.vip && x.hands > 0));
        }
        [Test] public void Rich_guests_do_not_change_who_else_comes()
        {
            string Others(int vips)
            {
                var plan = new NightPlan { seed = 9, guests = 12, tier = 2, vips = vips }; // masasız: kimse zara dokunmaz
                var sim = new NightSim(plan);
                while (sim.Time < Tuning.NightLength) sim.Run(1);
                return string.Join("|", sim.Guests.Where(x => !x.vip).Select(x => $"{x.no} {x.kind} {x.budget}"));
            }
            Assert.AreEqual(Others(0), Others(4));
        }
        [Test] public void Without_a_table_in_the_room_nobody_comes_for_it()
        {
            Club();
            Buy(RoomKind.Vip);
            Put("hilo", 0, 0);
            Assert.AreEqual(0, g.Find<NightShift>().Plan().vips);
            var d = PutIn(RoomKind.Vip, "blackjack");
            Assert.Greater(g.Find<NightShift>().Plan().vips, 0);
            Staff.Fire(Staff.DealerOf(d.id));
            Assert.AreEqual(0, g.Find<NightShift>().Plan().vips, "krupiyesiz masa kapalıdır");
        }
        [Test] public void The_vip_seats_do_not_bring_ordinary_guests()
        {
            Club();
            Buy(RoomKind.Vip);
            g.Set(Stat.Reputation, 100, "test");
            Put("hilo", 0, 0);
            int guests = g.Find<NightShift>().Plan().guests, seats = g.Find<NightShift>().Plan().tables.Sum(t => t.seats);
            Assert.AreEqual(Mathf.CeilToInt(seats * 1.5f), guests, "tek masa: yer sınırı");
            PutIn(RoomKind.Vip, "roulette");
            Assert.AreEqual(guests, g.Find<NightShift>().Plan().guests);
        }
        [Test] public void Another_system_can_send_more_rich_guests()
        {
            Club();
            Buy(RoomKind.Vip);
            PutIn(RoomKind.Vip, "blackjack").len = 3; // yer sınırı araya girmesin
            g.Set(Stat.Reputation, 50, "test");
            Assert.AreEqual(NightNumbers.VipGuests, g.Find<NightShift>().Plan().vips);
            g.Systems.Add(new Probe { mods = m => m.Add(VipRoom.Guests, 2, "test") }); // #336 ve #339 böyle ekler
            Assert.AreEqual(NightNumbers.VipGuests + 2, g.Find<NightShift>().Plan().vips);
        }

        /// Odanın parası: masalarının kasa payı kirasını ve krupiyelerini çıkarmalı. Şans karışmasın diye kazanç değil, oynanan paradan kalması beklenen sayılır.
        [Test] public void The_vip_room_earns_more_than_it_costs([Values(1, 2)] int tables)
        {
            float take = 0;
            const int nights = 60;
            for (int seed = 0; seed < nights; seed++)
            {
                Club(seed: seed * 17, cash: 90000);
                g.Set(Stat.Reputation, 60, "test");
                Put("blackjack", 0, 0, 3);
                Put("roulette", 5, 0);
                Buy(RoomKind.Vip);
                PutIn(RoomKind.Vip, "blackjack");
                if (tables > 1) PutIn(RoomKind.Vip, "roulette");
                g.SkipNight();
                take += g.Find<NightShift>().Sim.Plan.tables.Where(t => t.vip).Sum(t => t.bets * t.edge);
            }
            take /= nights;
            TestContext.Out.WriteLine($"VIP oda, {tables} masa: gecede beklenen ${take:0}, kira ${Rooms.Def(RoomKind.Vip).rent}");
            Assert.Greater(take, RoomDefs.Of(RoomKind.Vip).rent + tables * StaffTuning.Wage(Role.Dealer, 3));
        }

        // ---------- yerleştirme ----------
        [Test] public void Each_room_takes_only_its_own_games()
        {
            Club();
            Buy(RoomKind.SlotHall, RoomKind.Vault, RoomKind.Vip, RoomKind.SecretEntrance);
            string Why(string item, RoomKind room) => Rooms.WhyNotHere(item, Rooms.Area(room).Value.center);
            Assert.IsNull(Why("slot", RoomKind.SlotHall)); Assert.IsNull(Why("rocket", RoomKind.SlotHall)); Assert.IsNull(Why("fortune", RoomKind.SlotHall));
            Assert.IsNull(Why("roulette", RoomKind.SlotHall), "eski slot salonu sıradan odadır (#960)");
            Assert.IsNull(Why("roulette", RoomKind.Vip)); Assert.AreEqual("Only tables go in the VIP room", Why("slot", RoomKind.Vip));
            Assert.AreEqual("No games in the vault", Why("hilo", RoomKind.Vault)); Assert.AreEqual("No games in the secret entrance", Why("slot", RoomKind.SecretEntrance));
            foreach (var k in new[] { RoomKind.SlotHall, RoomKind.Vault, RoomKind.Vip }) Assert.IsNull(Why("sofa", k));
            Assert.IsNull(Rooms.WhyNotHere("slot", Vector2.zero), "makineler salonda da durabilir");
            Assert.AreEqual("Buy the bar room first", Rooms.WhyNotHere("bar", Vector2.zero));
        }

        // ---------- kayıt ve taşınma ----------
        [Test] public void The_rooms_are_saved_and_stay_behind_when_you_move()
        {
            Club(60000);
            Water();
            Buy(Six);
            Buy(RoomKind.Front);
            PutIn(RoomKind.Vip, "blackjack");
            string hall = JsonUtility.ToJson(Hall);
            Reload();
            Assert.AreEqual(hall, JsonUtility.ToJson(Hall));
            CollectionAssert.AreEquivalent(Six, Rooms.Owned.Select(r => r.kind));

            g.Find<OldVenues>().Chosen = new Worker { name = "Ada", role = Role.Manager.ToString(), skill = 3, wage = 150 }; // müdürsüz mekân satılır (#333)
            Assert.IsNull(g.Find<Moving>().Jump(3));
            Assert.IsEmpty(Hall.rooms);
            Assert.IsFalse(Six.Append(RoomKind.Front).Any(Rooms.Has));
            Assert.AreEqual(0, Rooms.Rent);
            Assert.AreEqual(hall, JsonUtility.ToJson(Moving.PastOf(2).hall), "odalar ve ön yüz eski mekânda kalır");
            Reload();
            Assert.AreEqual(hall, JsonUtility.ToJson(Moving.PastOf(2).hall));
        }

        /// #331'in kulübü: oda yok, tezgâh salonda. Açılır, oynanır, sonra oda alınır.
        [Test] public void A_club_saved_before_the_rooms_opens_and_can_buy_them()
        {
            Club();
            Put("slot", -5, 5.3f, 3);
            var bar = Put("bar", 8, 0);
            Staff.ForceHire(Role.Bartender);
            string before = JsonUtility.ToJson(Hall);
            Assert.IsEmpty(Hall.rooms);
            Reload();
            Assert.AreEqual(before, JsonUtility.ToJson(Hall));
            Assert.IsNull(g.OutOfUse(Hall.items.Single(i => i.id == bar.id)), "salondaki tezgâh çalışmaya devam eder");
            g.SkipNight();
            Assert.AreEqual(Phase.Report, g.Phase);
            g.NextDay();
            g.Find<Events>().Data.waiting.Clear();
            g.Set(Stat.Cash, 20000, "test");
            Buy(RoomKind.Bar, RoomKind.Vip);
            Assert.IsNull(g.OutOfUse(Hall.items.Single(i => i.id == bar.id)));
        }
    }

    /// Odalar gerçek kulüpte: bina, yürüme, kimin nereye girdiği ve tünelden kaçış.
    public class ClubRoomHallTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        StoryUI oldUI;
        Game g;

        static readonly RoomKind[] Six = { RoomKind.Toilet, RoomKind.Bar, RoomKind.SlotHall, RoomKind.Vault, RoomKind.Vip, RoomKind.SecretEntrance };

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            Random.InitState(332);
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>(); // kazanç yazıları ve simgeler buraya gider
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(2));
            g.Core.seed = 332;
            g.Set(Stat.Cash, 40000, "test");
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

        Rooms Shop => g.Find<Rooms>();
        void Buy(RoomKind k) { if (k == RoomKind.SlotHall) { Assert.IsTrue(Shop.OpenOldSlotHall()); return; } Assert.IsNull(Shop.WhyNot(Rooms.Def(k)), k.ToString()); Assert.IsTrue(Shop.Buy(Rooms.Def(k))); }
        bool Walk(Vector2 to) => world.nav.IsFree(to) && world.nav.Region(to) == world.nav.Region(crowd.DoorInside);
        string Things() => string.Join("\n", world.data.items.Select(i => JsonUtility.ToJson(i) + world.items[i.id].transform.position.ToString("F4")));
        ItemData New(string type, float x, float z, float rot = 0) { var d = Catalog.Get(type).NewData(); (d.x, d.z, d.rot) = (x, z, rot); return d; }

        static readonly RoomKind[][] orders = { Six, Six.Reverse().ToArray(), new[] { RoomKind.Vip, RoomKind.Toilet, RoomKind.SecretEntrance, RoomKind.Bar, RoomKind.Vault, RoomKind.SlotHall } };

        [Test] public void Six_rooms_in_any_order_move_nothing_and_are_all_reachable([ValueSource(nameof(orders))] RoomKind[] order)
        {
            g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water));
            foreach (var d in new[] { New("roulette", -5.6f, -4.2f), New("slot", -7, 5.3f), New("blackjack", 3, -3) }) { Assert.IsTrue(world.CanPlace(d, out var why), why); world.Add(d); }
            string things = Things();
            var door = crowd.DoorInside;
            for (int i = 0; i < 6; i++)
            {
                Buy(order[i]);
                Assert.AreEqual(things, Things());
                Assert.AreEqual(door, crowd.DoorInside);
                Assert.AreEqual((20f, 12f), (world.data.room.w, world.data.room.d));
                for (int j = 0; j <= i; j++)
                {
                    var r = Rooms.Area(order[j]).Value;
                    int free = 0, reached = 0;
                    for (float x = r.xMin + .3f; x < r.xMax - .2f; x += .2f) for (float z = r.yMin + .3f; z < r.yMax - .2f; z += .2f) { var p = new Vector2(x, z); if (!world.nav.IsFree(p)) continue; free++; if (Walk(p)) reached++; }
                    Assert.Greater(free, 60, order[j] + " içinde yürünecek yer");
                    Assert.GreaterOrEqual(reached, free * .97f, order[j] + " kapıdan yürünür");
                    var zone = world.data.rooms.Find(z => z.Is(order[j]));
                    Assert.IsTrue(Walk(new Vector2(zone.door, r.yMax + .1f)), order[j] + " kapısı açık");
                }
                for (int j = i + 1; j < 6; j++) Assert.IsFalse(world.nav.IsFree(Rooms.Lot(order[j]).Value.center), "alınmamış yer kapalı");
            }
            Assert.IsEmpty(HallPlan.Between(world.data).Where(HallPlan.IsClosed));
        }

        [Test] public void Built_in_parts_cannot_be_covered()
        {
            foreach (var k in new[] { RoomKind.Vault, RoomKind.SecretEntrance, RoomKind.Vip }) Buy(k);
            foreach (var z in world.data.rooms)
                foreach (var (area, _) in RoomFixtures.Of(z))
                {
                    Assert.IsTrue(HallPlan.Of(z).Contains(area.center), z.room);
                    Assert.IsFalse(world.CanPlace(New("plant", area.center.x, area.center.y), out _), $"{z.room} {area}");
                }
            var hatch = RoomFixtures.Hatch(world.data.rooms.Find(z => z.Is(RoomKind.SecretEntrance)));
            Assert.IsFalse(world.CanPlace(New("rug", hatch.center.x, hatch.center.y), out _), "halı kapağın üstünü örtmesin");
            Assert.IsTrue(Walk(hatch.center), "kapağa yürünür");
            Assert.IsNotNull(HatchView.I);
        }

        [Test] public void The_furnished_club_has_a_reachable_seat_everywhere()
        {
            Assert.AreEqual(0, ClubVenue.Furnish(g));
            Assert.AreEqual(7, Rooms.Owned.Count);
            foreach (var p in world.items.Values) foreach (var s in p.seats) Assert.IsTrue(Agent.Reachable(s), $"{p.data.type} ({p.data.x}, {p.data.z}) {s.spec.kind}");
            foreach (var room in new[] { RoomKind.Vip, RoomKind.Bar }) Assert.IsTrue(world.items.Values.Any(p => Rooms.At(new Vector2(p.data.x, p.data.z)) == room && p.seats.Count > 0), room.ToString());
            Assert.AreEqual(2, g.Find<NightShift>().Plan().tables.Count(t => t.vip && t.open));
        }

        [Test] public void Nobody_strolls_into_a_closed_room()
        {
            Assert.IsTrue(Shop.OpenOldSlotHall());
            Shop.OpenAll();
            int region = world.nav.Region(crowd.DoorInside);
            var seen = new HashSet<RoomKind>();
            for (int i = 0; i < 4000; i++) if (world.nav.RandomFree(region, out var p)) { Assert.IsFalse(Rooms.IsShut(p), p.ToString()); if (Rooms.At(p) is { } k) seen.Add(k); }
            CollectionAssert.IsSubsetOf(new[] { RoomKind.Hall, RoomKind.SlotHall, RoomKind.Bar }, seen);
        }

        // ---------- gece ----------
        void Step(float dt)
        {
            if (Sim.Hold) return;
            g.Tick(dt);
            foreach (var a in crowd.all.ToArray()) if (a && a.enabled) a.Step(dt);
            HatchView.I.Step(dt);
        }
        /// Kartları cevaplar, gece işlesin.
        void Answer()
        {
            var events = g.Find<Events>();
            while (events.Card is { } card)
            {
                if (card.result == null && !card.stuck) events.Pick(card.choices.First(c => c.why == null).key);
                events.Continue();
            }
        }
        void OpenFullNight(float reputation = 60)
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar, beden yine listeden çıkar
            Assert.AreEqual(0, ClubVenue.Furnish(g));
            g.Set(Stat.Reputation, reputation, "test");
            g.Set(Stat.Heat, 0, "test");
            g.Find<Events>().Data.waiting.Clear();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
        }

        [Test] public void Ordinary_guests_never_enter_the_vip_room()
        {
            OpenFullNight();
            var floor = g.Find<NightFloor>();
            var rich = new HashSet<Agent>();
            var inRooms = new HashSet<RoomKind>();
            while (g.Phase == Phase.Night && g.Clock < 70)
            {
                Step(.05f);
                Answer();
                foreach (var a in crowd.all)
                {
                    if (a.role != Role.Guest || Rooms.At(a.Pos2) is not { } at) continue;
                    var who = floor.GuestOf(a);
                    if (who is { vip: true }) rich.Add(a);
                    inRooms.Add(at);
                    if (RoomDefs.Of(at).shut) Assert.IsTrue(at == RoomKind.Vip && rich.Contains(a), $"{at}: {(who == null ? "gidiyor" : who.kind.ToString())} {a.StateName}, saat {g.Clock:0}");
                }
            }
            Assert.IsTrue(inRooms.Contains(RoomKind.Vip), "zengin müşteri odasına girdi");
        }

        /// #332 "Bitti sayılması için": baskında gizli giriş seçildi, müşteriler oradan çıktı.
        [Test] public void In_a_raid_the_guests_leave_through_the_tunnel()
        {
            OpenFullNight();
            while (g.Clock < 30) { Step(.05f); Answer(); }
            var events = g.Find<Events>();
            var exit = g.Find<SecretExit>();
            // baskın anında ön kapıya yürümeye başlamış biri: o da dönüp tünele koşar
            var early = crowd.all.First(a => a.role == Role.Guest && a.worker == null && a.StateName == "Use");
            early.SendOut();
            for (int i = 0; i < 100 && early.StateName != "Leave"; i++) Step(.05f);
            Assert.AreEqual("Leave", early.StateName);
            g.Set(Stat.Heat, 90, "test");
            for (int i = 0; i < 30; i++)
            {
                Assert.IsNull(events.Try("5.4"));
                events.Pick("backdoor");
                if (events.Card.result != null) break;
                g.Set(Stat.Cash, 40000, "test");
                events.Pick("lawyer"); // bu sefer tutmadı, yeniden
                events.Continue();
                Answer();
            }
            Assert.IsNotNull(events.Card.result, "gizli çıkış hiç tutmadı");
            Assert.IsEmpty(g.Find<NightShift>().Sim.Inside);
            Assert.IsTrue(exit.Running);
            Assert.Greater(exit.Escaped, 10);
            float clock = g.Clock;
            g.Tick(0);
            events.Continue();
            Answer();

            // kapıdan çoktan çıkmış olan (Exit) koşmaz, SecretExit de onu saymaz
            var running = crowd.all.Where(a => a.role == Role.Guest && a.StateName is not ("Enter" or "Exit")).ToDictionary(a => a, a => a.Pos2);
            Assert.AreEqual(exit.Escaped, running.Count);
            int arrived = g.Find<NightShift>().Sim.Guests.Count;
            for (float t = 0; t < 14 && g.Phase == Phase.Night; t += .05f)
            {
                Step(.05f);
                if (exit.Running) Assert.AreEqual(arrived, g.Find<NightShift>().Sim.Guests.Count, "görüntü sürerken kimse gelmez");
                foreach (var a in running.Keys.ToArray()) if (crowd.all.Contains(a)) running[a] = a.Pos2;
            }
            Assert.IsFalse(exit.Running, "görüntü kısa sürer");
            Assert.AreEqual(Phase.Night, g.Phase, "gece sürer");
            Assert.Greater(g.Clock, clock);
            var hatch = HatchView.I.At;
            int gone = running.Count(x => !crowd.all.Contains(x.Key)), through = running.Count(x => !crowd.all.Contains(x.Key) && (x.Value - hatch).magnitude < 1);
            TestContext.Out.WriteLine($"{running.Count} kişi koştu, {gone} çıktı, {through} tünelden");
            Assert.AreEqual(gone, through, "çıkan herkes tünelden çıktı");
            Assert.AreEqual(running.Count, gone, string.Join(", ", running.Keys.Where(crowd.all.Contains).Select(a => $"{a.StateName} {Rooms.At(a.Pos2)}")));
        }
    }
}
