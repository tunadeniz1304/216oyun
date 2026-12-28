using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace Casino.Tests
{
    public class BaccaratTests
    {
        const string Key = "baccarat";
        GameObject root;
        bool fewer, oldMenu;

        [SetUp] public void Up()
        {
            Game.Close();
            oldMenu = GameMode.OldMenu;
            GameMode.OldMenu = false;
            fewer = Effects.Fewer;
            ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            if (root) Object.DestroyImmediate(root);
            GameMode.OldMenu = oldMenu;
            if (Effects.Fewer != fewer) Effects.Fewer = fewer;
        }

        [TestCase(5)]
        [TestCase(1)]
        public void Hundred_thousand_hands_follow_the_dealer_adjusted_edge(int skill)
        {
            var d = Catalog.Get(Key).NewData();
            var table = new GameTable { type = Key, edge = HouseEdge.Edge(d), skill = skill };
            Assert.AreEqual(.0115f, table.edge, .000001f);
            StringAssert.Contains("1.15%", EdgePanel.Say(d, 3));
            var dice = new Random(970);
            int ties = 0, banker = 0, player = 0;
            for (int i = 0; i < 100000; i++)
            {
                switch (table.Hand(100, dice))
                {
                    case 0: ties++; break;
                    case -95: banker++; break;
                    case -100: player++; break;
                    case 100: break;
                    default: Assert.Fail(); break;
                }
            }
            Assert.That(ties, Is.InRange(9000, 10000));
            Assert.Greater(banker, 20000);
            Assert.Greater(player, 20000);
            float keep = table.edge * (1 - (5 - skill) * NightNumbers.LossPerSkill);
            Assert.AreEqual(keep, table.take / (float)table.bets, .0002f);
        }

        [Test] public void Whale_sits_at_the_vip_table()
        {
            var plan = new NightPlan { tier = 3, seed = 970 };
            var table = new GameTable { type = Key, seats = 7, edge = HouseEdge.Edge(Catalog.Get(Key).NewData()) };
            Assert.IsFalse(Whales.Likes(table));
            table.vip = true;
            plan.tables.Add(table);
            var sim = new NightSim(plan);
            var whale = sim.Bring(GuestType.Whale, 1, true).Single();
            sim.Run(.5f);
            Assert.AreSame(table, whale.table);
        }

        [Test] public void Casino_table_needs_a_dealer_and_survives_a_save()
        {
            var staff = new Staff();
            var shift = new NightShift();
            var g = Game.Open(shift, new ItemShop(), staff);
            g.NewGame(970);
            Assert.IsTrue(g.MoveIn(Make.Room(3), 0));
            g.Set(Stat.Cash, 60000, "test");
            var def = Catalog.Get(Key);
            Assert.IsTrue(GameMode.InShop(def));
            for (int tier = 1; tier <= 3; tier++)
            {
                g.Venue.tier = tier;
                Assert.AreEqual(tier < 3, GameMode.Locked(def));
                Assert.AreEqual(tier == 3, VenueDefs.Of(tier).games.Contains(Key));
            }
            var d = def.NewData();
            Assert.AreEqual(3000, ItemStats.Price(d));
            Assert.AreEqual(ItemStats.Breaks("poker"), ItemStats.Breaks(Key));
            Assert.AreEqual("Baccarat", HouseEdge.Of(Key).name);
            Assert.IsTrue(HouseEdge.NeedsDealer(Key));
            d.id = 970;
            g.Venue.hall.items.Add(d);
            Assert.AreEqual("No dealer", g.OutOfUse(d));
            staff.Assign(staff.ForceHire(Role.Dealer), d.id);
            Make.PlayNight(g);
            var table = shift.Sim.Plan.tables.Single();
            Assert.Greater(table.hands, 0);
            Assert.AreEqual(table.take, g.Report.lines.Single(r => !r.day && r.stat == Stat.Cash && r.why == "Baccarat").amount);
            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var loaded = Game.Open(new NightShift(), new ItemShop(), new Staff());
            loaded.Load(save);
            var again = loaded.Venue.hall.items.Single();
            Assert.AreEqual(Key, again.type);
            Assert.AreEqual(BaccaratPack.Edge, HouseEdge.Edge(again));
            Assert.IsNull(loaded.OutOfUse(again));
        }

        Built Build()
        {
            var built = Catalog.Build(Catalog.Get(Key).NewData());
            Assert.AreEqual(7, built.seats.Count(s => s.kind == SeatKind.Table));
            Assert.AreEqual(1, built.seats.Count(s => s.kind == SeatKind.Dealer));
            root = new GameObject("Baccarat");
            foreach (var part in built.partMeshes)
            {
                var obj = new GameObject(part.kind);
                obj.transform.SetParent(root.transform, false);
                obj.transform.localPosition = part.pos;
                obj.AddComponent<MeshFilter>().sharedMesh = part.mesh;
            }
            return built;
        }

        Transform Card(int i) => root.transform.Find(TablePoker.Board(i));
        int Points(int i)
        {
            var mesh = Card(i).GetComponent<MeshFilter>().sharedMesh;
            int f = Enumerable.Range(0, TableCards.Faces).Single(j =>
                root.transform.Find(TableCards.Face(j)).GetComponent<MeshFilter>().sharedMesh == mesh);
            return f == 0 ? 1 : f == 2 ? 7 : 0;
        }

        [TestCase(1, -1, 1)]
        [TestCase(-1, 1, -1)]
        [TestCase(-1, -1, -1)]
        [TestCase(0, 0, 0)]
        public void Printed_totals_match_the_first_winner(int first, int second, int sign)
        {
            Effects.Fewer = false;
            var built = Build();
            var round = GamePacks.Of(Key).MakeRound(root.transform, built, 7);
            var dice = new Random(970);
            for (int i = 0; i < 40; i++)
            {
                round.Begin(new int?[] { first, second, null }, dice);
                round.Step(.35f);
                Assert.IsTrue(round.Hand.HasValue);
                Assert.IsFalse(round.Landed);
                round.Step(1.75f);
                Assert.IsTrue(round.Landed);
                int player = (Points(0) + Points(2)) % 10, banker = (Points(1) + Points(3)) % 10;
                Assert.AreEqual(sign, System.Math.Sign(player - banker));
                round.Step(HouseEdge.Of(Key).pace - 2.1f);
                Assert.IsTrue(round.Ready);
                Assert.IsFalse(Card(0).gameObject.activeSelf);
            }
        }

        [Test] public void Fewer_effects_keeps_cards_at_rest_and_tie_returns_chips()
        {
            Effects.Fewer = true;
            var built = Build();
            var bets = TableBets.Of(root.transform, built, 970, pack: GamePacks.Of(Key));
            var taken = new[] { true };
            bets.Step(0, taken);
            int chips = bets.Chips(0);
            bets.Played(0, 0);
            bool seen = false;
            for (int i = 0; i < 80; i++)
            {
                bets.Step(.05f, taken);
                if (!Card(0).gameObject.activeSelf) continue;
                seen = true;
                Assert.AreEqual(built.partMeshes.Single(p => p.kind == TablePoker.Board(0)).pos, Card(0).localPosition);
                Assert.AreEqual(Quaternion.identity, Card(0).localRotation);
            }
            Assert.IsTrue(seen);
            Assert.AreEqual(chips, bets.Chips(0));
            bets.Preview();
            bets.Step(.1f, taken);
            Assert.IsTrue(bets.InHand(0));
        }
    }
}
