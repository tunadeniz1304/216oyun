using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// 1. mekândan gece kulübüne geçiş: şartlar, gelen ve kalan, kayıt. Oyunun bütün sistemleriyle, ekransız.
    public class ClubMoveTests
    {
        Game g;
        static VenueDef Two => VenueDefs.Of(2);
        CityMap Map => g.Find<CityMap>();
        Staff Staff => g.Find<Staff>();

        [SetUp] public void Up() => Saves.Dir = Path.Combine(Path.GetTempPath(), "HouseEdgeClub_" + Guid.NewGuid().ToString("N"));
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            if (Directory.Exists(Saves.Dir)) Directory.Delete(Saves.Dir, true);
            Saves.Dir = null;
        }

        /// Burada eski mekân olduğu gibi durur. Onu işleten ya da satan sistem OldVenuesTests'te denenir (#333).
        static List<GameSystem> Systems() => Game.FindSystems().FindAll(s => s is not OldVenues);

        // ---------- hazırlık ----------
        /// Bir gece çalışmış arka oda: iki masa, bir oda, iki tadilat, yıpranmış ve bozuk eşya, dört çalışan. Haritada bekler.
        void BackRoom()
        {
            g = Game.Open(Systems());
            g.OnSave = Saves.Write;
            g.NewGame();
            g.Core.seed = 77;
            Assert.IsTrue(Map.Buy(VenueDefs.Of(1)));
            g.Set(Stat.Cash, 20000, "test");
            Put("hilo", -1.6f, 1.2f);
            Staff.Assign(Staff.All[0], Last.id);
            g.SkipNight();
            g.NextDay();

            Put("barbut", 1.6f, -1.2f).rule = 2;
            Staff.Assign(Staff.ForceHire(Role.Dealer), Last.id);
            Staff.ForceHire(Role.Guard);
            Staff.ForceHire(Role.Technician);
            Put("jukebox", -3.5f, 3).wear = 64;
            Put("tv", 0, 0).broken = true;
            foreach (var k in new[] { RenovationKind.Water, RenovationKind.Paint }) Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(k)));
            Assert.IsTrue(g.Find<Rooms>().Buy(RoomDefs.Of(RoomKind.Toilet)));
            g.Find<Building>().Raise();
            g.Find<Shop>().Settle();
            g.Set(Stat.Heat, 40, "test");
            g.OpenMap();
        }
        ItemData Last => g.Venue.hall.items[^1];
        ItemData Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.x, d.z) = (g.Venue.hall.nextId++, x, z);
            g.Venue.hall.items.Add(d);
            return d;
        }
        void Ready()
        {
            foreach (var goal in Two.goals) g.Find<Goals>().Force(goal.key);
            g.Set(Stat.Reputation, 45, "test");
            g.Set(Stat.Cash, 6000, "test");
        }
        Game Reload()
        {
            var file = Saves.Read(out var problem);
            Assert.IsNull(problem);
            g = Game.Open(Systems());
            g.OnSave = Saves.Write;
            g.Load(file);
            return g;
        }
        static string Json(object o) => JsonUtility.ToJson(o);

        // ---------- üç şart ----------
        [Test] public void One_missing_condition_keeps_the_club_closed([Values(Need.Goals, Need.Reputation, Need.Cash)] Need missing)
        {
            BackRoom();
            Ready();
            if (missing == Need.Goals) g.Find<Goals>().Data.done.Remove(VenueDefs.SecondTable);
            if (missing == Need.Reputation) g.Set(Stat.Reputation, 44, "test");
            if (missing == Need.Cash) g.Set(Stat.Cash, 5999, "test");
            string before = Json(g.ToSave());

            CollectionAssert.AreEqual(new[] { missing }, Map.CanBuy(Two).terms.Where(t => !t.done).Select(t => t.need));
            Assert.IsFalse(Map.Buy(Two, Staff.All));
            Assert.AreEqual(1, g.Venue.tier);
            Assert.IsEmpty(Moving.Past);
            Assert.AreEqual(before, Json(g.ToSave()), "alınamayınca hiçbir şey değişmez");

            // reddedilen alıştaki seçim sonrakine karışmaz
            Ready();
            Assert.IsTrue(Map.Buy(Two));
            Assert.IsEmpty(Staff.All);
        }

        // ---------- ne gelir, ne kalır ----------
        [Test] public void Money_and_a_little_less_reputation_come_along_and_the_heat_halves()
        {
            BackRoom();
            Ready();
            g.Set(Stat.Cash, 7300, "test");
            float trust = g.Get(Stat.Trust);
            Assert.IsTrue(Map.Buy(Two, Staff.All));
            Assert.AreEqual(1300, g.Cash);
            Assert.AreEqual(35, g.Get(Stat.Reputation));
            Assert.AreEqual(20, g.Get(Stat.Heat));
            Assert.AreEqual(trust, g.Get(Stat.Trust));
            Assert.AreEqual(Phase.Day, g.Phase);
            Assert.IsFalse(Goals.Has(Goals.OpenClub));
            Assert.AreEqual("Club Boss", g.Find<Goals>().Title);
        }
        /// Mekân bütün kasayı götürürse oyun kilitlenmez: banka boş kulübe de ilk masanın parasını verir.
        [Test] public void Without_a_dollar_left_the_bank_pays_for_the_first_table()
        {
            BackRoom();
            Ready();
            Map.Buy(Two, Staff.All);
            Assert.AreEqual(0, g.Cash);
            var debt = g.Find<Debt>();
            Assert.GreaterOrEqual(debt.BankLimit, 400);
            Assert.IsTrue(debt.Borrow(Lender.Bank, debt.BankLimit));
        }
        [Test] public void Debts_come_along([Values] Lender lender)
        {
            BackRoom();
            g.CloseMap();
            var debt = g.Find<Debt>();
            Assert.IsTrue(debt.Borrow(lender, debt.Offers(lender)[0]));
            string before = Json(debt.Data);
            g.OpenMap();
            Ready();
            Map.Buy(Two, Staff.All);
            Assert.AreEqual(before, Json(debt.Data));
        }
        [Test] public void The_first_venue_costs_no_reputation()
        {
            g = Game.Open(Systems());
            g.NewGame();
            Assert.IsTrue(Map.Buy(VenueDefs.Of(1)));
            Assert.AreEqual(20, g.Get(Stat.Reputation));
            Assert.IsEmpty(Moving.Past);
        }

        [Test] public void The_club_starts_empty_with_its_own_hall()
        {
            BackRoom();
            Ready();
            Map.Buy(Two);
            var hall = g.Venue.hall;
            Assert.IsEmpty(hall.items);
            Assert.IsEmpty(hall.rooms);
            Assert.IsEmpty(hall.works);
            Assert.AreEqual(ClubVenue.Look, hall.room.look);
            Assert.AreEqual((ClubVenue.Width, ClubVenue.Depth), (hall.room.w, hall.room.d));
            Assert.AreEqual(1, g.Value(Building.RentTimes), "eski ev sahibinin zammı buraya gelmez");
        }

        [Test] public void The_player_picks_who_comes()
        {
            BackRoom();
            Ready();
            var all = Staff.All.ToArray();
            var coming = new[] { all[0], all[2] };
            int table = all[1].table, wages = coming.Sum(w => Staff.WageFor(w, w.skill, Two.tier)), candidate = Staff.Pool(Role.Dealer)[0].id;
            Assert.AreNotEqual(0, all[0].table);
            Assert.IsTrue(Map.Buy(Two, coming));

            CollectionAssert.AreEqual(coming, Staff.All);
            Assert.IsTrue(Staff.All.All(w => w.table == 0), "eski masanın numarası yeni salonda başka eşyanın olurdu");
            Assert.AreEqual(wages, Staff.Wages, "kalanların maaşı işlemez");
            CollectionAssert.AreEqual(new[] { all[1], all[3] }, Moving.PastOf(1).people);
            Assert.AreEqual(table, all[1].table, "kalan krupiye masasının başında");
            Assert.IsFalse(Staff.Pool(Role.Dealer).Any(w => w.id == candidate), "yeni mahallenin adayları");

            // yeni salonun ilk masası, gelen çırağın masası sanılmasın
            Put("blackjack", 0, 0);
            Assert.AreEqual("No dealer", g.OutOfUse(Last));
            Staff.Assign(all[0], Last.id);
            Assert.IsNull(g.OutOfUse(Last));
        }

        [Test] public void Everything_in_the_old_venue_stays_as_it_was()
        {
            BackRoom();
            Ready();
            var old = g.Venue;
            string hall = Json(old.hall);
            int items = old.hall.items.Count, night = g.Night;
            Map.Buy(Two, new[] { Staff.All[0] });

            Assert.AreSame(old, Moving.PastOf(1));
            Assert.AreEqual(hall, Json(old.hall));
            Assert.AreEqual(items, old.hall.items.Count);
            Assert.AreEqual(64, old.hall.items.Find(i => i.type == "jukebox").wear);
            Assert.IsTrue(old.hall.items.Find(i => i.type == "tv").broken);
            Assert.AreEqual(2, old.hall.items.Find(i => i.type == "barbut").rule);
            CollectionAssert.AreEqual(new[] { nameof(RoomKind.Toilet) }, old.hall.rooms.Select(r => r.room));
            CollectionAssert.AreEquivalent(new[] { "Water", "Paint" }, old.hall.works);
            Assert.AreEqual(1.2f, g.Find<Building>().RentTimesOf(1), 1e-4f);
            Assert.AreEqual((1, 1, night), (old.moved, old.opened, old.left));
            Assert.AreEqual(1, old.last.night, "oradaki son gecenin raporu");

            // kulüpte geçen geceler eski mekâna dokunmaz
            string stored = Json(old);
            for (int i = 0; i < 3; i++) { g.SkipNight(); g.NextDay(); }
            Assert.AreEqual(stored, Json(old));
        }

        // ---------- kayıt ----------
        [Test] public void From_the_back_room_to_the_club_saved_and_opened_again()
        {
            BackRoom();
            Ready();
            Map.Buy(Two, new[] { Staff.All[0], Staff.All[3] });
            g.Set(Stat.Cash, 9000, "test");
            Put("blackjack", -4, 1);
            Staff.Assign(Staff.All[0], Last.id);
            g.SkipNight();
            g.NextDay();
            string venue = Json(g.Venue), past = Json(g.Core.past[0]), people = string.Join("|", Staff.All.Select(Json));
            int cash = g.Cash, night = g.Night;

            Reload();
            Assert.AreEqual((2, night, cash, Phase.Day), (g.Venue.tier, g.Night, g.Cash, g.Phase));
            Assert.AreEqual(venue, Json(g.Venue));
            Assert.AreEqual(1, Moving.Past.Count);
            Assert.AreEqual(past, Json(Moving.PastOf(1)));
            Assert.AreEqual(people, string.Join("|", Staff.All.Select(Json)));
            Assert.AreEqual(2, Moving.PastOf(1).people.Count);
            g.Find<Events>().Data.waiting.Clear(); // o sabaha rastgele bir kart düşebilir
            Assert.IsNull(g.WhyClosed());
            g.SkipNight();
            Assert.AreEqual(Phase.Report, g.Phase);
        }

        [Test] public void Two_old_venues_are_kept_in_order()
        {
            BackRoom();
            Ready();
            Map.Buy(Two, Staff.All);
            Put("slot", 0, 0);
            g.Find<Goals>().ReadyForNext();
            g.OpenMap();
            Assert.IsTrue(Map.Buy(VenueDefs.Of(3), Staff.All.Take(2)));
            Assert.AreEqual(60, g.Get(Stat.Reputation));
            Reload();
            CollectionAssert.AreEqual(new[] { 1, 2 }, Moving.Past.Select(v => v.tier));
            Assert.AreEqual(0, Moving.PastOf(1).people.Count);
            Assert.AreEqual(2, Moving.PastOf(2).people.Count);
            Assert.AreEqual(1, Moving.PastOf(2).hall.items.Count);
            Assert.IsNull(Moving.PastOf(3), "içinde oturulan mekân eski değildir");
        }

        // bu işten önceki kayıt dosyasının biçimi
        [Serializable] class OldVenue { public int tier; public string name; public LayoutData hall; }
        [Serializable] class OldCore { public int night, startedDay, seed; public string phase; public float[] stats; public OldVenue venue; public NightReport today = new(), report = new(); public Career career = new(); }
        [Serializable] class OldFile { public int version = 1; public OldCore core; public List<SystemSave> systems = new(); }

        void WriteOld(int tier, LayoutData hall)
        {
            Directory.CreateDirectory(Saves.Dir);
            var core = new OldCore { night = 9, startedDay = 9, seed = 5, phase = "Day", stats = new float[] { 4200, 38, 12, 60, 55 }, venue = new OldVenue { tier = tier, name = VenueDefs.Of(tier).name, hall = hall } };
            core.report.night = 8;
            core.today.night = 9;
            File.WriteAllText(Saves.FilePath, Json(new OldFile { core = core }));
        }

        [Test] public void A_save_from_before_the_club_opens_in_the_back_room()
        {
            var hall = StoryHall.BackRoom();
            WriteOld(1, hall);
            string Things(LayoutData l) => string.Join("|", l.items.Select(i => $"{i.id} {i.type} {i.x} {i.z} {i.rot} {i.host} {i.u} {i.h}"));
            string before = Things(hall), look = Json(hall.room);
            Reload();
            Assert.AreEqual((1, 9, 4200), (g.Venue.tier, g.Night, g.Cash));
            Assert.AreEqual((before, look), (Things(g.Venue.hall), Json(g.Venue.hall.room)), "eşyalar yerinde");
            Assert.IsEmpty(Moving.Past);
            g.SkipNight();
            Assert.IsFalse(Moving.OpeningNight);
            g.NextDay();
            Ready();
            g.OpenMap();
            Assert.IsTrue(Map.Buy(Two, Staff.All));
            Assert.AreEqual(9, Moving.PastOf(1).last.night);
        }

        [Test] public void A_save_from_the_placeholder_club_becomes_the_club()
        {
            var hall = new LayoutData { nextId = 4 };
            hall.items.Add(new ItemData { id = 1, type = "slot", len = 3, x = -5, z = 5.3f, wear = 12 });
            hall.items.Add(new ItemData { id = 2, type = "blackjack", len = 2.2f, wid = 1.3f, x = 2, z = -1 });
            hall.items.Add(new ItemData { id = 3, type = "neon", len = 1.6f, host = -2, u = 2, h = 2 });
            hall.works.Add("Floor");
            hall.room.wall = 5;
            WriteOld(2, hall);
            hall.items[1].seats = FixedSize.AllSeats; // masa yüklenirken alabildiği kadar koltuk alır (#411)
            string things = string.Join("|", hall.items.Select(Json));
            Reload();
            var room = g.Venue.hall.room;
            Assert.AreEqual((2, ClubVenue.Look), (g.Venue.tier, room.look));
            Assert.AreEqual((ClubVenue.Width, ClubVenue.Depth), (room.w, room.d));
            Assert.AreEqual((5, ClubVenue.DanceFloor), (room.wall, room.floor), "seçilen duvar kalır, yenilenen zemin kulübünki olur");
            Assert.AreEqual(things, string.Join("|", g.Venue.hall.items.Select(Json)));
            Assert.IsEmpty(Moving.Past, "o zamanki eski mekân kayıtta yoktu");
            Assert.AreEqual(9, g.Venue.opened, "açılış gecesi çoktan geçti");
            g.Set(Stat.Cash, 9000, "test");
            g.SkipNight();
            Assert.AreEqual(Phase.Report, g.Phase);

            string once = Json(g.Venue.hall.room);
            Reload();
            Assert.AreEqual(once, Json(g.Venue.hall.room), "ikinci açılışta bir şey değişmez");
        }

        // ---------- öbür sistemler ----------
        [Test] public void The_opening_night_is_known_until_the_morning()
        {
            BackRoom();
            Ready();
            Map.Buy(Two, Staff.All);
            int night = g.Night;
            Assert.IsFalse(Moving.OpeningNight);
            g.SkipNight();
            Assert.IsTrue(Moving.OpeningNight);
            Assert.AreEqual(night, g.Venue.opened);
            g.NextDay();
            Assert.IsFalse(Moving.OpeningNight);
            g.SkipNight();
            Assert.AreEqual(night, g.Venue.opened);
        }

        [Test] public void The_new_landlord_does_not_ask_for_more_on_the_first_day()
        {
            BackRoom();
            g.Report.lines.Add(new ReportLine { stat = Stat.Cash, why = "Hi-Lo", amount = 5000 });
            Ready();
            Map.Buy(Two, Staff.All);
            var rent = (RentEvent)g.Find<Events>().Find("2.8");
            Assert.IsFalse(rent.CanHappen(), "o kâr eski mekânındı");
            g.SkipNight();
            g.Report.lines.Add(new ReportLine { stat = Stat.Cash, why = "Hi-Lo", amount = 5000 });
            g.NextDay();
            Assert.IsTrue(rent.CanHappen());
        }

        [Test] public void There_is_no_patrol_and_no_light_switch_in_the_club()
        {
            BackRoom();
            Ready();
            Map.Buy(Two, Staff.All);
            var patrol = g.Find<Patrol>();
            Assert.IsFalse(patrol.Here);
            for (int i = 0; i < 5; i++)
            {
                g.Set(Stat.Cash, 5000, "test");
                g.Set(Stat.Heat, 0, "test");
                Assert.IsTrue(g.WhyClosed() == null || g.WhyClosed() == "Answer the card first", g.WhyClosed());
                g.Find<Events>().Data.waiting.Clear();
                g.OpenNight();
                Assert.IsEmpty(patrol.Plan);
                patrol.Switch();
                Assert.IsFalse(g.LightsOff);
                g.SkipNight();
                g.NextDay();
            }
        }

        [Test] public void Hasan_working_in_the_old_venue_does_not_come_as_a_guest()
        {
            BackRoom();
            var hasan = Staff.HireHasan();
            Ready();
            Map.Buy(Two, Staff.All.Where(w => w != hasan).ToArray());
            Assert.IsFalse(g.Find<Events>().Find("6.1") is CardEvent { } e && e.CanHappen());
            Moving.PastOf(1).people.Remove(hasan);
            Assert.IsTrue(((CardEvent)g.Find<Events>().Find("6.1")).CanHappen());
        }

        [Test] public void Six_rooms_and_fourteen_guests_are_the_clubs_numbers()
        {
            BackRoom();
            Ready();
            Map.Buy(Two);
            Assert.AreEqual(10, Rooms.Limit, "altı oda, güvenlik (#993), sayım odası (#1004), yükleme kapısı (#1007) ve teras (#1006)");
            Assert.AreEqual(14, NightNumbers.Demand(2, 50, 0, 1, 100), "itibar 50, cazibe yok: taban");
        }

        [Test] public void The_club_brings_new_floors_and_walls_and_old_modes_do_not_see_them()
        {
            int floors = Mats.FloorNames.Length, walls = Palette.RoomWalls.Length;
            Assert.AreEqual(floors, Mats.FloorKeys.Length);
            foreach (var i in Enumerable.Range(0, floors)) Assert.IsNotNull(Mats.Floor(i).GetTexture("_BaseMap"), Mats.FloorKeys[i]);
            CollectionAssert.AreEqual(Palette.Walls, Palette.RoomWalls.Take(8), "kayıtlardaki sıra değişmez");
            Assert.AreEqual((8, 8), (GameMode.FloorChoices.Length, GameMode.WallChoices.Length), "eski modlar");
            BackRoom();
            Assert.AreEqual((8, 8), (GameMode.FloorChoices.Length, GameMode.WallChoices.Length), "arka oda");
            Ready();
            Map.Buy(Two);
            Assert.AreEqual((21, 11), (GameMode.FloorChoices.Length, GameMode.WallChoices.Length), "kumarhaneninkiler burada yok");
            Assert.IsFalse(GameMode.FloorIds.Contains(CasinoVenue.Carpet));
            Assert.AreEqual((22, 13), (floors, walls));
        }

        [Test] public void One_button_goes_to_the_club_from_a_new_game()
        {
            g = Game.Open(Systems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(2));
            Assert.AreEqual((2, Phase.Day), (g.Venue.tier, g.Phase));
            Assert.AreEqual(1, Staff.All.Count, "çırak da gelir");
            Assert.AreEqual(GuideStep.None, g.Find<FirstNight>().Step);
            Assert.GreaterOrEqual(g.Cash, 5000);
        }

        // ---------- taşınma ekranı ----------
        /// Kişileri, seçimi ve ödemeyi ClubGallery oyunun içinde dener: yüzler sahnesiz çekilemez.
        [Test] public void The_moving_screen_shows_what_changes()
        {
            BackRoom();
            Ready();
            foreach (var w in Staff.All.ToArray()) Staff.Fire(w);
            var page = new VisualElement();
            MoveView.Open(page, Map, Two);
            var texts = page.Query<Label>().ToList().Select(l => l.text).ToList();
            CollectionAssert.IsSubsetOf(new[] { "Move to the nightclub", "Nobody works for you now.", "0 of 0 come, wages $0 a night", "$6,000  →  $0", "45  →  35", "40  →  20", "The nightclub starts empty. What stands in the hall and your rooms stay behind. The cheapest table costs $400, so you will need a loan. After moving you will have $0. A raid bribe there costs $2,700.", "Pay $6,000 and move in" }, texts);
            Assert.AreEqual(1, g.Venue.tier, "ekran açmak bir şey almaz");
        }
    }

    /// Kulübün salonu gerçekten kurulur: altı oyun konur, oynanır, para hesabı tutar.
    public class ClubHallTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(2));
            g.Core.seed = 331;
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
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        static readonly string[] Six = { "slot", "fortune", "roulette", "blackjack", "rocket", "mines" };

        [Test] public void The_shop_sells_the_six_games_and_locks_tier_three_games()
        {
            foreach (var type in Six) { var d = Catalog.Get(type); Assert.IsTrue(GameMode.InShop(d) && !GameMode.Locked(d), type); }
            Assert.IsTrue(GameMode.Locked(Catalog.Get("poker")), "3. mekânın oyunu");
            Assert.IsTrue(GameMode.Locked(Catalog.Get("videopoker")), "3. mekânın oyunu");
        }

        [Test] public void All_six_games_are_placed_played_and_counted()
        {
            g.Set(Stat.Cash, 30000, "test");
            g.Set(Stat.Reputation, 80, "test");
            g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Electricity));
            var staff = g.Find<Staff>();
            float x = -7;
            foreach (var type in Six)
            {
                var d = Catalog.Get(type).NewData();
                (d.x, d.z) = (x, 1);
                x += 2.9f;
                Assert.IsTrue(world.CanPlace(d, out var why), $"{type}: {why}");
                int cash = g.Cash;
                var p = world.Add(d);
                Assert.AreEqual(cash - ItemStats.Price(d), g.Cash, type + " fiyatı");
                Assert.Greater(g.Find<NightFloor>().Seats(p.data), 0, type + ": müşteri ulaşamıyor");
                if (Staff.NeedsDealer(d)) staff.Assign(staff.ForceHire(Role.Dealer), p.data.id);
                Assert.IsNull(g.OutOfUse(p.data), type);
            }
            Assert.IsNull(g.WhyClosed());

            var hands = new Dictionary<string, int>();
            var take = new Dictionary<string, float>();
            for (int night = 0; night < 3; night++)
            {
                float before = g.Cash;
                g.SkipNight();
                var sim = g.Find<NightShift>().Sim;
                foreach (var t in sim.Plan.tables)
                {
                    hands[t.type] = hands.GetValueOrDefault(t.type) + t.hands;
                    take[t.type] = take.GetValueOrDefault(t.type) + t.take;
                    Assert.AreEqual(t.take, g.Report.lines.Where(l => l.stat == Stat.Cash && !l.day && l.why == HouseEdge.Of(t.type).name).Sum(l => l.amount), .01f, $"{t.type}: raporda yazan ile masanın kazancı");
                }
                Assert.AreEqual(g.Cash - before, g.Report.Total(Stat.Cash, false), .01f, "kasadaki değişim raporla aynı");
                g.NextDay();
                g.Set(Stat.Cash, 30000, "test");
            }
            foreach (var type in Six) Assert.Greater(hands[type], 0, type + " oynanmadı");
            TestContext.Out.WriteLine(string.Join(", ", Six.Select(t => $"{t} {hands[t]} el, {take[t]:0}")));
        }

        [Test] public void The_crowded_club_of_the_dev_menu_fits()
        {
            Assert.AreEqual(0, ClubVenue.Furnish(g), string.Join(", ", world.data.items.Select(i => i.type)));
            int seats = g.Find<NightShift>().Plan().tables.Where(t => t.open).Sum(t => t.seats);
            TestContext.Out.WriteLine($"{world.data.items.Count} eşya, {seats} yer, {g.Find<NightShift>().Plan().guests} müşteri");
            Assert.GreaterOrEqual(seats, 60);
            foreach (var p in world.items.Values) foreach (var s in p.seats) Assert.IsTrue(Agent.Reachable(s), $"{p.data.type} ({p.data.x}, {p.data.z}) {s.spec.kind}");
        }

        [Test] public void The_shell_has_neon_and_the_colour_the_player_picks()
        {
            Assert.IsTrue(world.room.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Neon"));
            Assert.Greater(world.room.GetComponentsInChildren<Light>(true).Length, 3);
            Assert.IsFalse(GameMode.HasStreet, "sokak yalnız ilk mekânda");
            Assert.IsEmpty(world.room.GetComponentsInChildren<Collider>(true));
            foreach (int wall in Enumerable.Range(0, Palette.RoomWalls.Length)) foreach (int floor in new[] { 8, 9, 10 })
            {
                world.SetRoom(new RoomData { w = 20, d = 12, look = ClubVenue.Look, wall = wall, wood = 4, floor = floor }, false);
                Assert.AreSame(Mats.Floor(floor), world.room.transform.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Floor").sharedMaterial);
            }
        }
        [Test] public void A_new_floor_is_the_dance_floor()
        {
            Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Floor)));
            Assert.AreEqual(ClubVenue.DanceFloor, world.data.room.floor);
        }
    }
}
