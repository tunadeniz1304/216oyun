using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kapıdan görünen yer (#934): yol üstündeki masa daha sık, gizli köşedeki daha seyrek seçilir.
    public class DoorViewTests
    {
        Game g;
        LayoutData Hall => g.Venue.hall;
        [TearDown] public void Down() => Game.Close();

        /// 27 x 14 salon, odalar ön kenarda: x kapının ve odanın ortası. Giriş solda, (-13, 0).
        void Open(params (RoomKind kind, float x)[] rooms)
        {
            g = Game.Open(new Rooms(), new NightShift(), new Staff(), new EdgePanel());
            g.NewGame(934);
            var v = Make.Room(3);
            (v.hall.room.w, v.hall.room.d) = (27, 14);
            foreach (var (kind, x) in rooms) v.hall.rooms.Add(new RoomZone { room = kind.ToString(), x = x, z = -9.2f, w = 4, d = 4, door = x });
            g.MoveIn(v, 0);
        }
        ItemData Put(string type, float x, float z, float rot = 0)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.x, d.z, d.rot) = (Hall.nextId++, x, z, rot);
            Hall.items.Add(d);
            return d;
        }
        DoorView.Place Where(ItemData d) => DoorView.Of(Hall, d);
        GameTable Table(ItemData d) => g.Find<NightShift>().Plan().tables.Single(t => t.id == d.id);

        [Test] public void Guests_walk_toward_the_stage_then_the_vip_room_then_the_bar()
        {
            Open((RoomKind.Bar, -6), (RoomKind.Vip, 0), (RoomKind.Stage, 6), (RoomKind.Toilet, 11));
            Assert.AreEqual("Stage", DoorView.Anchor(Hall).room);
            Hall.rooms.Find(z => z.room == "Stage").opens = g.Night + 1;
            Assert.AreEqual("Vip", DoorView.Anchor(Hall).room, "yapımı süren sahne çekmez");
            Hall.rooms.RemoveAll(z => z.room is "Stage" or "Vip");
            Assert.AreEqual("Bar", DoorView.Anchor(Hall).room);
            Hall.rooms.RemoveAll(z => z.room == "Bar");
            Assert.IsNull(DoorView.Anchor(Hall), "tuvalet kimseyi çekmez");
        }

        [Test] public void Tables_on_the_way_pull_more_and_the_far_corner_less()
        {
            Open((RoomKind.Stage, 4), (RoomKind.Vip, -9));
            var way = Put("roulette", -4, -3.5f);
            var plain = Put("blackjack", 0, 4);
            var corner = Put("hilo", 11, 5);
            var vip = Put("blackjack", -9, -9);
            var plant = Put("plant", -4, -3.5f);
            Assert.AreEqual(DoorView.Place.Plain, Where(Put("poker", 7.4f, 3.6f)), "duvardan altı metre uzakta köşe olmaz");
            Assert.AreEqual(DoorView.Place.HiddenCorner, Where(Put("hilo", 11.8f, 3)));
            Assert.AreEqual(DoorView.Place.OnTheWay, Where(way));
            Assert.AreEqual(DoorView.Place.Plain, Where(plain));
            Assert.AreEqual(DoorView.Place.HiddenCorner, Where(corner));
            Assert.AreEqual(DoorView.Place.Plain, Where(vip), "odanın kendi müşterisi var");
            Assert.AreEqual(DoorView.Place.Plain, Where(plant), "yalnız oyunlar");
            Assert.AreEqual(1.2f, Table(way).sight);
            Assert.AreEqual(1, Table(plain).sight);
            Assert.AreEqual(.8f, Table(corner).sight);
            Assert.AreEqual(1, Table(vip).sight);

            Hall.rooms.Clear();
            foreach (var d in new[] { way, plain, corner }) Assert.AreEqual(1, Table(d).sight, "oda yoksa hepsi eşit");
        }

        [Test] public void The_corner_beside_the_entrance_is_not_hidden()
        {
            Open((RoomKind.Bar, 10));
            Assert.AreEqual(DoorView.Place.Plain, Where(Put("hilo", -11, 5.5f)));
            Assert.AreEqual(DoorView.Place.OnTheWay, Where(Put("hilo", 9, -5)), "yol köşeye varıyorsa orası köşe değildir");
        }

        [Test] public void Only_a_full_wall_hides_a_table()
        {
            Open((RoomKind.Stage, 4));
            var table = Put("roulette", -4, -2.2f);
            var behind = Put("hilo", -8, 4);
            Assert.AreEqual(DoorView.Place.OnTheWay, Where(table));
            Assert.AreEqual(DoorView.Place.Plain, Where(behind));
            var wall = Put("wall", -9.5f, 2.5f, 60);
            Assert.AreEqual(DoorView.Place.HiddenCorner, Where(behind));
            wall.variant = 1;
            Assert.AreEqual(DoorView.Place.Plain, Where(behind), "alçak bölmenin üstünden görünür");
            wall.variant = 0;
            wall.type = "glass";
            Assert.AreEqual(DoorView.Place.Plain, Where(behind), "camın arkası görünür");
        }

        [Test] public void Changing_places_with_another_room_changes_the_way()
        {
            Open((RoomKind.Stage, 9), (RoomKind.Toilet, -9));
            var near = Put("hilo", 5, -4);
            Assert.AreEqual(DoorView.Place.OnTheWay, Where(near));
            var (stage, toilet) = (Hall.rooms[0], Hall.rooms[1]);
            (stage.x, stage.door, toilet.x, toilet.door) = (toilet.x, toilet.door, stage.x, stage.door);
            Assert.AreEqual(DoorView.Place.Plain, Where(near));
        }

        // ---------- masa seçimi ----------
        /// Tek müşteri, üç masa: hangi masaya kaç kere oturdu?
        static int[] Seated(GuestType kind, params (string type, float sight)[] tables)
        {
            var count = new int[tables.Length];
            for (int seed = 0; seed < 6000; seed++)
            {
                var plan = new NightPlan { seed = seed, tier = 3 };
                for (int i = 0; i < tables.Length; i++) plan.tables.Add(new GameTable { id = i, type = tables[i].type, seats = 4, edge = .02f, sight = tables[i].sight });
                var sim = new NightSim(plan);
                var guest = sim.Bring(kind, 1)[0];
                sim.Run(.5f);
                count[guest.table.id]++;
            }
            return count;
        }

        [Test] public void The_way_and_the_corner_move_the_choice_by_a_fifth()
        {
            var n = Seated(GuestType.Tourist, ("hilo", 1.2f), ("hilo", 1), ("hilo", .8f));
            Assert.AreEqual(.4, n[0] / 6000.0, .02);
            Assert.AreEqual(.333, n[1] / 6000.0, .02);
            Assert.AreEqual(.267, n[2] / 6000.0, .02);
        }

        [Test] public void The_game_they_love_still_comes_first()
        {
            // turist rulet sever: gizli köşedeki rulet, yol üstündeki Hi-Lo'dan önce gelir
            var n = Seated(GuestType.Tourist, ("roulette", .8f), ("hilo", 1.2f));
            Assert.Greater(n[0], n[1]);
            CollectionAssert.AreEqual(Seated(GuestType.Tourist, ("roulette", 1), ("hilo", 1.2f)), n, "sevdiği oyunu köşede de arar");
        }

        // ---------- yazılar ----------
        [Test] public void The_card_says_where_the_table_stands()
        {
            Open((RoomKind.Stage, 4));
            string way = DoorView.Say(Hall, Put("roulette", -4, -3.5f)), corner = DoorView.Say(Hall, Put("hilo", 11, 5));
            Assert.AreEqual("On the way", ItemCard.Brief(way));
            Assert.AreEqual("Hidden corner", ItemCard.Brief(corner));
            Assert.IsNull(DoorView.Say(Hall, Put("blackjack", 0, 4)));
            foreach (string text in new[] { way, corner, DoorView.Hint }) Assert.Less(text.Length, 75);
        }

        // ---------- ölçüm ----------
        /// Dolu kumarhane, sahne salonun başında, ortasında ve sonunda: kasa ve müşteri sayısı en çok yüzde birkaç oynar, tek doğru yer yoktur.
        [Test] public void No_single_place_for_the_stage_wins()
        {
            var takes = new List<double>();
            double plain = 0;
            foreach (float x in new[] { -9f, 0, 9f })
            {
                Open((RoomKind.Stage, x));
                foreach (var c in CasinoVenue.Crowded)
                    if (HouseEdge.Of(c.type) != null)
                    {
                        var d = Put(c.type, c.x, c.z, c.rot);
                        if (c.len > 0) d.len = c.len;
                    }
                var games = Hall.items.FindAll(d => HouseEdge.Of(d.type) != null);
                double Play(bool sight, out double way, out double corner, out string full)
                {
                    var taken = new Dictionary<DoorView.Place, List<int>>();
                    double take = 0; int wayTaken = 0, waySeats = 0, cornerTaken = 0, cornerSeats = 0;
                    for (int seed = 0; seed < 60; seed++)
                    {
                        var plan = new NightPlan { seed = seed, guests = 60, tier = 3 };
                        foreach (var d in games) plan.tables.Add(new GameTable { id = d.id, type = d.type, edge = HouseEdge.Edge(d), seats = Catalog.Build(d).seats.Count(s => s.kind is SeatKind.Table or SeatKind.Slot), sight = sight ? DoorView.Pull(Hall, d) : 1 });
                        var sim = new NightSim(plan);
                        var sat = new Dictionary<int, int>();
                        sim.Seated += guest => sat[guest.table.id] = sat.GetValueOrDefault(guest.table.id) + 1;
                        sim.Run(Tuning.NightLength);
                        sim.Close();
                        take += plan.tables.Sum(t => (double)t.bets * t.edge); // şansa bağlı olmasın diye beklenen kazanç
                        foreach (var d in games)
                        {
                            if (!taken.TryGetValue(Where(d), out var list)) taken[Where(d)] = list = new();
                            list.Add(plan.tables.Find(t => t.id == d.id).Occupancy);
                            int n = sat.GetValueOrDefault(d.id);
                            if (Where(d) == DoorView.Place.OnTheWay) { wayTaken += n; waySeats++; }
                            if (Where(d) == DoorView.Place.HiddenCorner) { cornerTaken += n; cornerSeats++; }
                        }
                    }
                    full = string.Join(", ", taken.OrderBy(x => x.Key).Select(x => $"{x.Key} %{x.Value.Average():0.0}"));
                    way = waySeats > 0 ? wayTaken / (double)waySeats : 0;
                    corner = cornerSeats > 0 ? cornerTaken / (double)cornerSeats : 0;
                    return take / 60;
                }
                plain = Play(false, out double way0, out double corner0, out string full0);
                double with = Play(true, out double way1, out double corner1, out string full1);
                takes.Add(with);
                TestContext.Out.WriteLine($"sahne {x}: {games.Count} oyun, yol üstü {games.Count(d => Where(d) == DoorView.Place.OnTheWay)}, köşe {games.Count(d => Where(d) == DoorView.Place.HiddenCorner)}; kasa {plain:0} → {with:0}; yol üstü masaya oturan {way0:0.00} → {way1:0.00}, köşeye {corner0:0.00} → {corner1:0.00}\n   doluluk {full0} → {full1}");
                Assert.Greater(way1, way0);
                Assert.Less(corner1, corner0);
                Assert.AreEqual(1, with / plain, .03);
                Game.Close();
            }
            Assert.Less(takes.Max() / takes.Min(), 1.04);
        }
    }
}
