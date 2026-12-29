using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Fiyatlar mekânla birlikte (#685): pahalı masanın karşılığı var mı, odanın ve tadilatın puanı bedeline değiyor mu?
    public class VenuePriceTests
    {
        [TearDown] public void Down() => Game.Close();

        /// Eşit koşul: salonda yalnız bu masa var, kapıda yeri dolduracak kadar müşteri. Krupiye maaşı ve gecelik gider düşülür.
        static readonly Dictionary<(string, int), float> known = new();
        public static float Net(string type, int tier)
        {
            if (known.TryGetValue((type, tier), out float n)) return n;
            var d = Catalog.Get(type).NewData();
            int seats = Catalog.Build(d).seats.Count(s => s.kind is SeatKind.Table or SeatKind.Slot);
            double take = 0;
            const int nights = 400;
            for (int seed = 0; seed < nights; seed++)
            {
                var sim = new NightSim(new NightPlan
                {
                    seed = seed, tier = tier, trust = 60, comfort = 20, guests = NightNumbers.Capacity(seats),
                    tables = { new GameTable { id = 1, type = type, seats = seats, edge = HouseEdge.Edge(d) } }
                });
                sim.Run(Tuning.NightLength);
                sim.Close();
                take += sim.Take;
            }
            float wage = HouseEdge.NeedsDealer(type) ? StaffTuning.Wage(Role.Dealer, NightNumbers.DealerSkill, tier) : 0;
            return known[(type, tier)] = (float)(take / nights) - wage - ItemStats.Nightly(d);
        }

        static float Price(string type, int tier) => ItemStats.Price(Catalog.Get(type).NewData(), tier);
        /// Masa bedelini kaç gecede çıkarır?
        static float Nights(string type, int tier) => Price(type, tier) / Net(type, tier);

        // ---------- masalar ----------
        [Test] public void The_first_venue_stays_cheap()
        {
            Assert.AreEqual((400, 600), ((int)Price("hilo", 1), (int)Price("barbut", 1)));
            Assert.AreEqual(400, ItemStats.CheapestTable(1));
            Assert.Less(Price("hilo", 1) + Price("barbut", 1), 1500, "başlangıç parası ikisine yeter");
        }

        [Test] public void No_casino_table_pays_for_itself_in_two_nights()
        {
            foreach (var type in new[] { "hilo", "barbut", "fortune", "blackjack", "poker" })
            {
                float nights = Nights(type, 3);
                TestContext.Out.WriteLine($"kumarhane {type}: {Price(type, 3):0} dolar, {nights:0.0} gece");
                Assert.That(nights, Is.InRange(2.1f, 6.5f), type);
            }
        }

        /// Kulübe taşınanın kasası boştur: ilk masalarını ucuz oyunlarla kurar. Bunlar orada pahalıyken borçsuz bot tek masayla takılıp kalıyordu (docs/DENGE.md).
        [Test] public void Starter_tables_stay_cheap_until_the_casino()
        {
            foreach (var r in ItemStats.All) Assert.AreEqual(Price(r.key, 1), Price(r.key, 2), r.key);
            Assert.AreEqual(ItemStats.CheapestTable(1), ItemStats.CheapestTable(2));
        }

        [Test] public void The_casino_changes_only_five_prices()
        {
            CollectionAssert.AreEquivalent(new[] { ("hilo", 800f), ("barbut", 1500f), ("fortune", 1500f), ("roulette", 2250f), (Bars.Glass, 6000f) },
                ItemStats.All.Where(r => r.venue > 0 && Price(r.key, 3) != Price(r.key, 1)).Select(r => (r.key, Price(r.key, 3))));
            Assert.Less(Price("barbut", 3), Price("roulette", 3), "ucuz oyun yine ucuz oyundur");
        }

        static Game At(int tier, int cash = 20000, params GameSystem[] more)
        {
            var g = Make.Map(new GameSystem[] { new Shop(), new ItemShop() }.Concat(more).ToArray());
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, cash, "test");
            return g;
        }
        static ItemData Put(Game g, string type)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            g.Find<Shop>().Settle();
            return d;
        }

        [Test] public void The_till_pays_and_returns_the_price_of_this_venue([Values(1, 2, 3)] int tier)
        {
            var g = At(tier);
            int price = (int)Price("barbut", tier);
            var d = Put(g, "barbut");
            Assert.AreEqual(20000 - price, g.Cash);
            Assert.AreEqual(price, Costs.SalePrice(d), "aldığı gün tam fiyatına döner");
            Economy.Age(g.Venue.hall);
            Assert.AreEqual(price / 2, Costs.SalePrice(d), "ertesi gün yarısı");
        }

        /// #685'ten önceki kayıt: kumarhanedeki barbut 600 dolara alınmış, defterde 300 dolar.
        [Test] public void An_old_save_sells_its_tables_for_what_they_were_worth()
        {
            var g = At(3);
            var d = Put(g, "barbut");
            (d.book, d.basis) = (300, 600);
            var today = Put(g, "roulette");
            (today.book, today.basis) = (1500, 3000);
            g.Find<Shop>().Loaded();
            Assert.AreEqual(300, Costs.SalePrice(d));
            Assert.AreEqual(1500, Costs.SalePrice(today), "ucuzlayan rulet de değer kaybetmez");
            int cash = g.Cash;
            g.Venue.hall.items.Remove(d);
            g.Find<Shop>().Settle();
            Assert.AreEqual(cash + 300, g.Cash);
            // ikinci açılışta bir şey değişmez
            var again = Put(g, "hilo");
            Economy.Age(g.Venue.hall);
            float worth = Economy.Worth(again);
            g.Find<Shop>().Loaded();
            Assert.AreEqual(worth, Economy.Worth(again));
        }

        // ---------- odalar ve tadilat ----------
        /// Eşyanın bir puanı: konfor 100, cazibe 100 dolar (tabure, bitki; ItemStats).
        const float ItemPoint = 100;

        [Test] public void Renovation_points_stay_within_reach_of_furniture([Values(1, 2, 3)] int tier)
        {
            foreach (var r in VenueNumbers.Renovations.Where(r => r.appeal + r.comfort > 0))
            {
                float point = VenueNumbers.RenovationPrice(r, tier) / (float)VenueNumbers.RenovationPoints(r.appeal + r.comfort, tier);
                TestContext.Out.WriteLine($"{tier}. mekân {r.name}: puanı {point:0} dolar");
                Assert.LessOrEqual(point, ItemPoint * 2.7f, r.name);
            }
        }

        [Test] public void The_toilet_gives_more_where_it_costs_more([Values(1, 2, 3)] int tier)
        {
            int comfort = VenueNumbers.Rooms(tier).Single(r => r.room == RoomKind.Toilet).amount;
            Assert.AreEqual(new[] { 4, 8, 12 }[tier - 1], comfort);
            Assert.LessOrEqual(RoomDefs.PriceAt(RoomDefs.Of(RoomKind.Toilet), tier) / (float)comfort, ItemPoint * 3);
        }

        /// Büyük boyun farkı içine sığandır: tuvalette daha çok kabin, barda daha uzun tezgâh yeri. Aynı şeyi alsaydı pahası boşa giderdi.
        [Test] public void A_bigger_room_holds_more([Values(1, 2, 3)] int tier)
        {
            int Holds(float width)
            {
                var g = Game.Open(Game.FindSystems());
                g.NewGame();
                g.MoveIn(VenueDefs.Of(tier).Make(), 0);
                g.Venue.hall.items.Clear();
                g.Set(Stat.Cash, 900000, "test");
                g.Find<FirstNight>().Again(false); // ilk gecenin rehberi alışverişi bekletir
                Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water)), g.Find<Renovation>().WhyNot(Renovation.Of(RenovationKind.Water)));
                Assert.IsTrue(g.Find<Rooms>().Buy(RoomDefs.Of(RoomKind.Toilet), width), g.Find<Rooms>().WhyNot(RoomDefs.Of(RoomKind.Toilet), width));
                int n = 0;
                for (var d = Catalog.Get("wc").NewData(); n < 40 && EditorTools.BotHall.Find(g.Venue.hall, d, RoomKind.Toilet); d = Catalog.Get("wc").NewData())
                {
                    d.id = g.Venue.hall.nextId++;
                    g.Venue.hall.items.Add(d);
                    n++;
                }
                return n;
            }
            var sizes = System.Array.Find(RoomDefs.Lots(tier), l => l.room == RoomKind.Toilet).Sizes;
            int small = Holds(sizes[0]), large = Holds(sizes[^1]);
            TestContext.Out.WriteLine($"{tier}. mekân tuvalet: küçüğe {small}, büyüğe {large} kabin sığar");
            Assert.Greater(large, small);
        }

        [Test] public void Rooms_nothing_else_replaces_keep_their_points()
        {
            foreach (int tier in new[] { 1, 2, 3 })
                CollectionAssert.AreEquivalent(new[] { (RoomKind.Vault, 5), (RoomKind.SecretEntrance, 8), (RoomKind.Stage, 10) },
                    VenueNumbers.Rooms(tier).Where(r => r.room is RoomKind.Vault or RoomKind.SecretEntrance or RoomKind.Stage).Select(r => (r.room, r.amount)));
        }

        [Test] public void The_points_of_this_venue_are_counted_and_shown([Values(1, 2, 3)] int tier)
        {
            var works = new Renovation();
            var g = At(tier, 100000, works, new VenueStats());
            float comfort = g.Value(Mod.Comfort), appeal = g.Value(Mod.Appeal);
            Assert.IsTrue(works.Buy(Renovation.Of(RenovationKind.Walls)));
            Assert.IsTrue(works.Buy(Renovation.Of(RenovationKind.Floor)));
            Assert.AreEqual(comfort + 5 * tier, g.Value(Mod.Comfort));
            Assert.AreEqual(appeal + 4 * tier, g.Value(Mod.Appeal));
            Assert.AreEqual((0, 5 * tier), works.Gives(Renovation.Of(RenovationKind.Walls)));
        }
    }
}
