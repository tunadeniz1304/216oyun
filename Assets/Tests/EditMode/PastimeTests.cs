using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Yer bekleyeni oyalayan sekiz eşya (#995).
    public class PastimeTests
    {
        static readonly (string key, string name, int price, int venue, int places)[] Items =
        {
            ("pooltable", "Pool table", 700, 1, 2), ("foosball", "Foosball", 420, 1, 4), ("airhockey", "Air hockey", 850, 2, 4),
            ("arcade", "Arcade cabinet", 450, 2, 2), ("pinball", "Pinball", 700, 2, 1), ("cocktailarcade", "Table arcade", 520, 2, 2),
            ("queuebench", "Waiting bench", 200, 2, 3), ("borne", "Lobby settee", 1200, 3, 10),
        };

        [SetUp] public void Up() { Game.Close(); GameMode.OldMenu = false; Lang.English = true; ItemPacks.Reset(); ItemNames.Register(); }
        [TearDown] public void Down() { Game.Close(); Lang.English = true; }

        static PlacedPastime Fun(string type, int places, int id = 50) => new() { id = id, type = type, places = places };
        /// Tek yerli tek masa, çok müşteri: çoğu yer bekler.
        static NightSim Full(params PlacedPastime[] fun)
        {
            var p = new NightPlan { seed = 7, guests = 16, tier = 2, trust = 50 };
            p.tables.Add(new GameTable { id = 1, type = "blackjack", edge = .03f, seats = 1 });
            p.pastimes.AddRange(fun);
            return new NightSim(p);
        }
        static void Run(NightSim s, System.Action each = null) { for (float t = 0; t < Tuning.NightLength; t += .25f) { s.Run(.25f); each?.Invoke(); } }

        [Test] public void Eight_items_are_in_the_shop_and_none_is_a_game_of_chance()
        {
            foreach (var (key, name, price, venue, places) in Items)
            {
                var pack = ItemPacks.All.Single(p => p.Key == key);
                Assert.AreEqual(name, pack.EnglishName); Assert.AreEqual(venue, pack.Venue, name); Assert.AreEqual(price, pack.MakeStats().price, name);
                Assert.IsNotEmpty(pack.Does); Assert.IsTrue(Pastimes.Is(key)); Assert.IsNull(HouseEdge.Of(key), name);
                var seats = Catalog.Build(Catalog.Get(key).NewData()).seats;
                Assert.AreEqual(places, seats.Count, name); Assert.IsTrue(seats.All(s => s.kind == SeatKind.Lounge), name);
            }
        }

        [Test] public void Waiting_guests_play_and_lose_patience_at_half_speed()
        {
            var sim = Full(Fun("foosball", 4));
            var before = new Dictionary<Guest, float>(); int half = 0, whole = 0;
            Run(sim, () =>
            {
                foreach (var g in sim.Inside)
                {
                    if (g.table != null) Assert.IsNull(g.pastime, "masada oynayan oyunun başında olmaz");
                    float used = sim.Used(g);
                    if (g.table == null && before.TryGetValue(g, out var was) && used > was)
                    {
                        float step = (used - was) * NightNumbers.Patience / NightSim.Step;
                        if (g.pastime != null) { Assert.AreEqual(.5f, step, .01f); half++; } else { Assert.AreEqual(1, step, .01f); whole++; }
                    }
                    before[g] = used;
                }
                Assert.LessOrEqual(sim.Plan.pastimes[0].users.Count, 4);
            });
            Assert.Greater(half, 0); Assert.Greater(whole, 0, "dört yer herkese yetmez");
        }

        [Test] public void More_items_help_more_guests_but_never_the_same_guest_twice()
        {
            float Least(params PlacedPastime[] fun)
            {
                var sim = Full(fun); var since = new Dictionary<Guest, float>(); float longest = 0;
                sim.Arrived += g => since[g] = sim.Time;
                sim.Left += g => { if (g.why == Leave.NoSeat) longest = System.Math.Max(longest, sim.Time - since[g]); };
                Run(sim); return longest;
            }
            Assert.AreEqual(NightNumbers.Patience, Least(), 1);
            Assert.AreEqual(NightNumbers.Patience * 2, Least(Fun("pinball", 1)), 1);
            Assert.AreEqual(NightNumbers.Patience * 2, Least(Fun("pinball", 1), Fun("foosball", 4, 51), Fun("borne", 10, 52)), 1);
        }

        [Test] public void A_free_seat_at_a_table_always_comes_first()
        {
            var p = new NightPlan { seed = 3, guests = 12, tier = 2, trust = 50 };
            p.tables.Add(new GameTable { id = 1, type = "blackjack", edge = .03f, seats = 40 });
            p.pastimes.Add(Fun("borne", 10));
            var sim = new NightSim(p);
            Run(sim);
            Assert.AreEqual(0, sim.PastimeVisits);
        }

        [Test] public void They_stand_up_as_soon_as_a_seat_opens()
        {
            var sim = Full(Fun("pooltable", 2));
            sim.Run(30);
            var table = sim.Plan.tables[0]; var fun = sim.Plan.pastimes[0];
            Assert.Greater(fun.users.Count, 0);
            table.seats = 30; sim.Run(.25f);
            Assert.AreEqual(0, fun.users.Count); Assert.IsTrue(sim.Inside.All(g => g.table != null && g.pastime == null));
        }

        [Test] public void Lone_players_get_company_and_benches_come_last()
        {
            var sim = Full(Fun("queuebench", 3), Fun("pooltable", 2, 51), Fun("airhockey", 2, 52));
            Run(sim, () =>
            {
                var (bench, pool, hockey) = (sim.Plan.pastimes[0], sim.Plan.pastimes[1], sim.Plan.pastimes[2]);
                if (sim.Time < 12 && bench.users.Count > 0) Assert.AreEqual(4, pool.users.Count + hockey.users.Count);
            });
            Assert.Greater(sim.PastimeVisits, 4);
        }

        [Test] public void A_broken_item_lets_its_guests_go()
        {
            var sim = Full(Fun("arcade", 2));
            sim.Run(30);
            var fun = sim.Plan.pastimes[0];
            Assert.Greater(fun.users.Count, 0);
            fun.open = false; sim.Run(.25f);
            Assert.AreEqual(0, fun.users.Count); Assert.IsTrue(sim.Inside.All(g => g.pastime == null));
        }

        [Test] public void Nights_without_the_items_stay_the_same()
        {
            string Story(NightSim s) { Run(s); return string.Join(",", s.Guests.Select(g => $"{g.no}:{g.why}:{g.hands}:{g.wallet}")); }
            Assert.AreEqual(Story(Full()), Story(Full(Fun("arcade", 0))));
        }

        [Test] public void Players_stand_watchers_look_and_benches_seat()
        {
            Assert.AreEqual(Act.PlayTable, Pastimes.ActOf("airhockey", 1)); Assert.AreEqual(Act.Look, Pastimes.ActOf("airhockey", 2));
            Assert.AreEqual(Act.Sit, Pastimes.ActOf("borne", 0)); Assert.AreEqual(Act.Sit, Pastimes.ActOf("sofa", 0));
        }

        [Test] public void The_night_plan_counts_places_and_the_save_keeps_the_item()
        {
            var g = Make.Map(new NightShift(), new PastimeNight());
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 0));
            var d = Catalog.Get("foosball").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d);
            var fun = g.Find<NightShift>().Plan().pastimes.Single(x => x.id == d.id);
            Assert.AreEqual(4, fun.places); Assert.IsTrue(fun.open);
            d.broken = true;
            Assert.IsFalse(g.Find<NightShift>().Plan().pastimes.Single(x => x.id == d.id).open);
            Assert.AreEqual("foosball", UnityEngine.JsonUtility.FromJson<ItemData>(UnityEngine.JsonUtility.ToJson(d)).type);
        }
    }
}
