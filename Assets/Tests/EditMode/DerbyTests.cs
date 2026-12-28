using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Casino.Tests
{
    /// At yarışı makinesi (#932): ödeme, ortak yarış, makinedeki koşu, gece, arıza ve kayıt.
    public class DerbyTests
    {
        const string Key = DerbyPack.Id;
        World previous, world;
        bool fewer;

        [SetUp] public void Up() { previous = World.I; fewer = Effects.Fewer; Effects.Fewer = false; Game.Close(); GameMode.OldMenu = false; }
        [TearDown] public void Down()
        {
            Game.Close();
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = previous; Effects.Fewer = fewer; GameMode.OldMenu = false;
        }

        Game Open(out Staff staff, out NightShift shift)
        {
            shift = new NightShift(); staff = new Staff();
            var g = Game.Open(shift, new Wear(), new ItemShop(), new Machines(), staff);
            g.NewGame(932); g.MoveIn(Make.Room(), 3000);
            world = World.I = new GameObject("DerbyWorld").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("DerbyRoom").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(g.Venue.hall, false);
            return g;
        }

        PlacedItem Place()
        {
            var d = Catalog.Get(Key).NewData();
            Assert.IsTrue(ItemShop.FindSpot(world, d));
            return world.Add(d);
        }

        [Test] public void Sold_from_the_club_on_without_a_dealer_or_a_setting()
        {
            var info = HouseEdge.Of(Key);
            Assert.AreEqual("Derby machine", info.name);
            Assert.AreEqual(1, info.rules.Length, "kural düğmesi yok");
            Assert.IsNull(HouseEdge.NextRule(Key, DerbyPack.Edge));
            CollectionAssert.Contains(VenueDefs.Of(2).games, Key);
            CollectionAssert.DoesNotContain(VenueDefs.Of(1).games, Key);
            Assert.IsFalse(HouseEdge.NeedsDealer(Key));
            Assert.IsTrue(Renovation.IsMachine(Key));
            Assert.IsTrue(ItemStats.Of(Key).breaks);
            var built = Catalog.Build(Catalog.Get(Key).NewData());
            Assert.AreEqual(5, built.seats.Count);
            static int Triangles(Built b) => b.mesh.triangles.Length / 3 + b.partMeshes.Sum(p => p.mesh.triangles.Length / 3);
            int own = Triangles(built), roulette = Triangles(Catalog.Build(Catalog.Get("roulette").NewData()));
            TestContext.Out.WriteLine($"{own} üçgen, rulet {roulette}, blackjack {Triangles(Catalog.Build(Catalog.Get("blackjack").NewData()))}");
            Assert.Less(own, 18000, "model ağır değil"); // yarısı beş oyuncunun taburesi ve fişleri
        }

        [Test] public void Every_pair_costs_the_guest_the_same()
        {
            Assert.AreEqual(10, DerbyPack.Pairs.Distinct().Count());
            Assert.IsTrue(DerbyPack.Pairs.All(p => p.a < p.b && p.b < DerbyPack.Horses));
            Assert.AreEqual(1, Enumerable.Range(0, 10).Sum(DerbyPack.Chance), 1e-9);
            for (int i = 0; i < 10; i++) Assert.AreEqual(1 - DerbyPack.Edge, DerbyPack.Chance(i) * DerbyPack.Odds[i], 1e-6);
            Assert.That(DerbyPack.Edge, Is.InRange(.07f, .08f));
        }

        [Test] public void The_house_keeps_what_the_card_says()
        {
            var info = HouseEdge.Of(Key); var dice = new Random(932); long take = 0;
            const int n = 1000000;
            for (int i = 0; i < n; i++) take += HouseEdge.Deal(info, 10, DerbyPack.Edge, dice);
            Assert.AreEqual(DerbyPack.Edge, take / (10.0 * n), .012, "kuralın kendisi");
            var table = new GameTable { type = Key, edge = DerbyPack.Edge };
            for (int i = 0; i < 100000; i++) table.Hand(10, dice);
            Assert.AreEqual(DerbyPack.Edge, (double)table.take / table.bets, .002, "gece hesabı");
        }

        /// Aynı anda oynayanlar aynı yarışı görür: kazananların hepsi aynı katı alır, ama herkes birden kazanmak zorunda değildir.
        [Test] public void Guests_watch_one_race_but_bet_on_their_own()
        {
            var plan = new NightPlan { seed = 932, tier = 2 };
            plan.tables.Add(new GameTable { type = Key, seats = 5, edge = DerbyPack.Edge });
            var sim = new NightSim(plan);
            sim.Bring(GuestType.Local, 5, gap: 0);
            var races = new Dictionary<float, List<(int result, int bet, int gain)>>();
            sim.Played += (g, t, gain) =>
            {
                if (!races.TryGetValue(sim.Time, out var list)) races[sim.Time] = list = new();
                list.Add((t.Result, g.bet, gain));
            };
            sim.Run(Tuning.NightLength);
            Assert.Greater(races.Count, 5);
            bool mixed = false;
            foreach (var race in races.Values)
            {
                Assert.AreEqual(1, race.Select(r => r.result).Distinct().Count());
                foreach (var r in race) if (r.gain < 0) Assert.AreEqual(-r.bet * (DerbyPack.Odds[r.result] - 1), r.gain);
                mixed |= race.Any(r => r.gain < 0) && race.Any(r => r.gain > 0);
            }
            Assert.IsTrue(mixed);
            var times = races.Keys.OrderBy(x => x).ToList();
            for (int i = 1; i < times.Count; i++) Assert.GreaterOrEqual(times[i] - times[i - 1], HouseEdge.Of(Key).pace);
        }

        /// Hesabın çektiği ikili hangisiyse çizgiyi ilk geçen iki at odur.
        [Test] public void The_two_horses_the_house_paid_for_finish_first([Values(false, true)] bool still)
        {
            Effects.Fewer = still;
            Open(out _, out _);
            var item = Place(); var visual = item.transform.GetChild(0);
            var round = new DerbyRound(visual, 5); var dice = new Random(5);
            for (int pair = 0; pair < 10; pair++)
            {
                round.Expect(pair);
                round.Begin(new int?[] { 1, -1, null, null, null }, dice);
                Assert.AreEqual(pair, round.Pair);
                while (!round.Landed)
                {
                    Assert.IsFalse(Lit(visual, DerbyRound.Lamp(0)));
                    round.Step(.05f);
                }
                var (a, b) = DerbyPack.Pairs[pair];
                for (int h = 0; h < DerbyPack.Horses; h++)
                {
                    Assert.AreEqual(h == a || h == b, round.Lap(h) > 1, $"ikili {pair}, at {h}");
                    Assert.AreEqual(h == a || h == b, Lit(visual, DerbyRound.Lamp(h)));
                }
                Assert.IsTrue(Lit(visual, DerbyRound.Glow(0)));
                Assert.IsFalse(Lit(visual, DerbyRound.Glow(1)));
                while (!round.Ready) round.Step(.05f);
            }
            Assert.Less(DerbyRound.Run, 3); Assert.Greater(DerbyRound.Run, 2);
            round.Clear();
            Assert.IsFalse(Lit(visual, DerbyRound.Lamp(0)));
        }
        static bool Lit(Transform visual, string part) => visual.Find(part).gameObject.activeSelf;

        /// Atlar geri gitmez, sıçramaz, kulvarından çıkmaz; yarış bitince sıradaki oradan başlar.
        [Test] public void Horses_run_smoothly_from_race_to_race()
        {
            Open(out _, out _);
            var item = Place(); var visual = item.transform.GetChild(0);
            var round = new DerbyRound(visual, 5); var dice = new Random(7);
            round.Begin(new int?[] { -1 }, dice);
            for (int race = 0; race < 20; race++)
            {
                var last = Enumerable.Range(0, 5).Select(i => visual.Find(DerbyRound.Horse(i)).localPosition).ToArray();
                if (round.Ready) round.Begin(new int?[] { -1 }, dice);
                while (!round.Ready)
                {
                    round.Step(1 / 60f);
                    for (int i = 0; i < 5; i++)
                    {
                        var now = visual.Find(DerbyRound.Horse(i)).localPosition;
                        Assert.Less(Vector3.Distance(now, last[i]), .09f, $"yarış {race}, at {i}, an {round.Time}");
                        last[i] = now;
                    }
                }
            }
            for (int lane = 0; lane < 5; lane++)
                for (int i = 0; i < 200; i++)
                {
                    var (p, _) = DerbyRound.At(lane, i / 200f);
                    var (q, _) = DerbyRound.At(lane, (i + 1) / 200f);
                    Assert.Less(Vector3.Distance(p, q), .04f);
                }
        }

        [Test] public void A_night_is_played_reported_and_saved()
        {
            var g = Open(out var staff, out var shift);
            var item = Place();
            int cash = g.Cash;
            Assert.IsNull(staff.OutOfUse(item.data));
            Assert.IsTrue(Machines.Preview(Key));
            for (int i = 0; i < 100; i++) item.Bets.Step(.1f, Array.Empty<bool>());
            Assert.AreEqual(cash, g.Cash, "deneme kasaya yazılmaz");
            Make.PlayNight(g);
            var table = shift.Sim.Plan.tables.Single();
            Assert.Greater(table.hands, 0);
            Assert.AreEqual(table.take, g.Report.lines.Single(r => r.why == "Derby machine" && !r.day && r.stat == Stat.Cash).amount);
            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var loaded = Game.Open(new NightShift(), new Wear(), new ItemShop(), new Staff());
            loaded.Load(save);
            Assert.AreEqual(Key, loaded.Venue.hall.items.Single().type);
        }

        [Test] public void Old_modes_do_not_have_it()
        {
            GameMode.OldMenu = true;
            Assert.IsFalse(Catalog.All.Exists(c => c.key == Key));
        }

        /// Bot ölçümü: öteki makinelerle yan yana, dolu bir gecede koltuk başına ne bırakır?
        [Test] public void A_full_night_earns_a_fair_amount()
        {
            float Night(string key, int seats)
            {
                long sum = 0; const int nights = 120;
                for (int seed = 0; seed < nights; seed++)
                {
                    var plan = new NightPlan { seed = seed, tier = 2 };
                    plan.tables.Add(new GameTable { type = key, seats = seats, edge = HouseEdge.Edge(Catalog.Get(key).NewData()) });
                    var sim = new NightSim(plan);
                    sim.Bring(GuestType.Local, seats * 2, gap: 1);
                    sim.Run(Tuning.NightLength);
                    sum += sim.Take;
                }
                return sum / (float)nights;
            }
            float derby = Night(Key, 5), slot = Night("slot", 1), pusher = Night("coinpusher", 1);
            TestContext.Out.WriteLine($"gece: at yarışı {derby:0}, slot {slot:0}, jeton itici {pusher:0}");
            Assert.Greater(derby, pusher);
            Assert.Less(derby, slot * 5, "küçük bahisli oyun, beş slotun yerini tutmaz");
        }
    }
}
