using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    public class TrialTable : GamePack
    {
        public override string Key => "trialtable";
        public override string EnglishName => "Trial table";
        public override int Venue => 1;
        public override string HandSound => "card";
        public override HouseEdge.GameInfo MakeGame() => new()
        {
            pace = 2, stake = .12f,
            rules = new HouseEdge.Rule[] { new() { name = "Standard", edge = .05f } },
            wins = new HouseEdge.Win[] { new() { share = 1, pays = 1 } }
        };
    }

    public class TrialMachine : GamePack
    {
        public override string Key => "trialmachine";
        public override string EnglishName => "Trial machine";
        public override int Venue => 1;
        public override bool NeedsDealer => false;
        public override string WinSound => "slot";
        public override float? BigPay => 4;
        public override HouseEdge.GameInfo MakeGame() => new()
        {
            machine = true, pace = 1, stake = .1f, minPayout = 90, maxPayout = 96, start = 94,
            play = (bet, edge, setting, dice) => dice.NextDouble() < (1 - edge) / 5 ? -4 * bet : bet
        };
    }

    public class GamePackTests
    {
        static readonly string[] keys = { "hilo", "barbut", "fortune", "roulette", "blackjack", "poker", "videopoker", "slot", "rocket", "mines", "plinko" };
        static readonly float[] edges = { .05f, 1 / 12f, .1f, 1 / 37f, .02f, .05f, .0501f, .1f, .05f, .05f, 10 / 128f };
        World previous, world;

        [SetUp] public void Up()
        {
            previous = World.I;
            Game.Close();
            GameMode.OldMenu = false;
            ItemPacks.Use(new TrialTable(), new TrialMachine());
            ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = previous;
            GameMode.OldMenu = false;
            ItemPacks.Reset();
            ItemNames.Register();
        }

        [Test] public void Packs_follow_the_original_games_and_refresh_with_items()
        {
            var found = ItemPacks.Discover(typeof(GamePackTests).Assembly);
            Assert.IsTrue(found.Any(p => p is TrialTable));
            Assert.IsTrue(found.Any(p => p is TrialMachine));
            ItemPacks.Use(new TrialTable(), new TrialStoolPack(), new TrialMachine());
            CollectionAssert.AreEqual(keys.Concat(new[] { "trialmachine", "trialtable" }), HouseEdge.Games.Select(g => g.key));
            Assert.AreSame(HouseEdge.Games, HouseEdge.Games);
            CollectionAssert.Contains(Machines.Keys, "trialmachine");
            CollectionAssert.DoesNotContain(Machines.Keys, "trialtable");
            CollectionAssert.Contains(VenueDefs.Of(1).games, "trialtable");
            CollectionAssert.DoesNotContain(VenueDefs.Of(2).games, "trialtable");
            Assert.AreEqual("card", TableSounds.Of("trialtable"));
            Assert.AreEqual("slot", WinSignature.Sound("trialmachine"));
            Assert.AreEqual(4, CostNumbers.BigPay(HouseEdge.Of("trialmachine")));
            Assert.AreEqual(1, CostNumbers.BigPay(HouseEdge.Of("trialtable")));
            Assert.Throws<InvalidOperationException>(() => ItemPacks.Use(new TrialTable(), new TrialTable()));
            ItemPacks.Use();
            CollectionAssert.AreEqual(keys, HouseEdge.Games.Select(g => g.key));
            CollectionAssert.DoesNotContain(Machines.Keys, "trialmachine");
            CollectionAssert.DoesNotContain(VenueDefs.Of(1).games, "trialtable");
        }

        static NightSim OriginalNight()
        {
            var plan = new NightPlan { seed = 952, guests = 80, tier = 3 };
            for (int i = 0; i < keys.Length; i++)
            {
                Assert.AreEqual(keys[i], HouseEdge.Games[i].key);
                float edge = HouseEdge.Edge(new ItemData { type = keys[i] });
                Assert.AreEqual(edges[i], edge);
                plan.tables.Add(new GameTable { id = i + 1, type = keys[i], edge = edge, seats = 3 });
            }
            var sim = new NightSim(plan);
            sim.Run(Tuning.NightLength);
            sim.Close();
            return sim;
        }

        [Test] public void Original_night_keeps_the_same_rolls()
        {
            var withPacks = OriginalNight();
            ItemPacks.Use();
            var plain = OriginalNight();
            Assert.AreEqual(plain.Take, withPacks.Take);
            Assert.AreEqual(plain.Mood, withPacks.Mood);
            Assert.IsTrue(plain.Plan.tables.All(t => t.hands > 0));
            CollectionAssert.AreEqual(plain.Plan.tables.Select(t => (t.take, t.hands, t.bets)),
                withPacks.Plan.tables.Select(t => (t.take, t.hands, t.bets)));
        }

        [Test] public void Chips_are_paid_even_without_a_table_animation()
        {
            var root = new GameObject("Chips");
            try
            {
                var built = new Built();
                built.seats.Add(new SeatSpec { kind = SeatKind.Table });
                foreach (string part in new[] { TableBets.Stack(0), TableBets.Bet(0) })
                {
                    new GameObject(part).transform.SetParent(root.transform);
                    built.partMeshes.Add((part, null, null, Vector3.zero));
                }
                var bets = TableBets.Of(root.transform, built, 952, pack: new TrialTable());
                var taken = new[] { true };
                bets.Step(0, taken);
                int before = bets.Chips(0);
                bets.Played(0, -1);
                bets.Step(.1f, taken);
                Assert.IsTrue(bets.InHand(0));
                for (int i = 0; i < 20; i++) bets.Step(.1f, taken);
                Assert.IsFalse(bets.InHand(0));
                Assert.Greater(bets.Chips(0), before);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase("trialtable", true, .05f)]
        [TestCase("trialmachine", false, .06f)]
        public void Pack_plays_wears_and_returns_from_save(string key, bool dealer, float edge)
        {
            var shift = new NightShift();
            var staff = new Staff();
            var g = Game.Open(shift, new Wear(), new ItemShop(), new Machines(), staff);
            g.NewGame(952);
            g.MoveIn(Make.Room(), 1500);
            var def = Catalog.Get(key);
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsFalse(GameMode.Locked(def));
            Assert.AreEqual(dealer, HouseEdge.NeedsDealer(key));
            Assert.AreEqual(!dealer, def.Machine);
            Assert.IsTrue(SoundKit.All.Any(s => s.name == HallSounds.SoundOf(key)));
            Assert.IsTrue(SoundKit.All.Any(s => s.name == WinSignature.Sound(key)));
            var info = HouseEdge.Of(key);
            Assert.AreEqual(def.name, info.name);
            var dice = new System.Random(952);
            int take = 0;
            for (int i = 0; i < 100000; i++) take += HouseEdge.Deal(info, 10, edge, dice);
            Assert.AreEqual(edge, take / 1000000f, .02f);

            world = World.I = new GameObject("GamePackWorld").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("GamePackRoom").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(g.Venue.hall, false);
            var d = def.NewData();
            Assert.AreEqual(edge, HouseEdge.Edge(d));
            Assert.IsTrue(ItemShop.FindSpot(world, d));
            var item = world.Add(d);
            int cash = g.Cash;
            Assert.IsTrue(Machines.Preview(key));
            if (dealer)
            {
                Assert.AreEqual("No dealer", staff.OutOfUse(item.data));
                staff.Assign(staff.ForceHire(Role.Dealer), item.data.id);
                Assert.IsNotNull(item.Bets.Toss);
                item.Bets.Step(.1f, Array.Empty<bool>());
                Assert.IsTrue(item.Bets.InHand(0));
                for (int i = 0; i < 100; i++) item.Bets.Step(.1f, Array.Empty<bool>());
                Assert.IsFalse(item.Bets.Shown(0));
            }
            else
            {
                Assert.IsTrue(item.Screen.Round.Won);
                Assert.IsFalse(Machines.Sample(item.data, false, dice).Won);
                HouseEdge.SetPayout(item.data, 92);
            }
            Assert.IsNull(staff.OutOfUse(item.data));
            Assert.AreEqual(cash, g.Cash);
            Make.PlayNight(g);
            var table = shift.Sim.Plan.tables.Single();
            Assert.Greater(table.hands, 0);
            Assert.AreEqual(table.take, g.Report.lines.Single(r => r.why == info.name && !r.day && r.stat == Stat.Cash).amount);
            // Rapor toplamı sıfır olan satırı gizler.
            var income = new ReportSheet(g.Report).income;
            Assert.AreEqual(table.take, income.SingleOrDefault(r => r.name == info.name)?.amount ?? 0);
            Assert.Greater(item.data.wear, 0);
            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var loaded = Game.Open(new NightShift(), new Wear(), new ItemShop(), new Staff());
            loaded.Load(save);
            var again = loaded.Venue.hall.items.Single();
            Assert.AreEqual(key, again.type);
            Assert.AreEqual(item.data.wear, again.wear);
            Assert.IsNull(loaded.OutOfUse(again));
            Assert.AreEqual(HouseEdge.Edge(item.data), HouseEdge.Edge(again));
            Game.Close();
            GameMode.OldMenu = true;
            Assert.IsNull(HouseEdge.Of(key));
            Assert.IsFalse(Catalog.All.Exists(card => card.key == key));
        }
    }
}
