using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace Casino.Tests
{
    public class CrapsTests
    {
        const string Key = "craps";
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

        [Test] public void Pass_line_pays_even_money_over_a_hundred_thousand_hands()
        {
            var d = Catalog.Get(Key).NewData();
            var table = new GameTable { type = Key, skill = 5, edge = HouseEdge.Edge(d) };
            Assert.AreEqual("Pass line", HouseEdge.Of(Key).rules.Single().name);
            Assert.AreEqual(1 / 12f, HouseEdge.Of(Key).rules.Single().edge, 1e-6f);
            StringAssert.Contains("8.3%", EdgePanel.Say(d, 3));
            var dice = new Random(971);
            for (int i = 0; i < 100000; i++)
                if (System.Math.Abs(table.Hand(100, dice)) != 100) Assert.Fail();
            Assert.AreEqual(1 / 12.0, (double)table.take / table.bets, .0002);
        }

        [Test] public void Late_arrivals_join_the_same_roll()
        {
            var plan = new NightPlan { seed = 971, tier = 3 };
            plan.tables.Add(new GameTable { type = Key, seats = 8, edge = 1 / 12f });
            var sim = new NightSim(plan);
            var players = sim.Bring(GuestType.Gambler, 8, gap: .25f);
            var rolls = new System.Collections.Generic.List<(float time, int sign)>();
            sim.Played += (g, t, gain) => rolls.Add((sim.Time, System.Math.Sign(gain)));
            sim.Run(15);
            var groups = rolls.GroupBy(r => r.time).ToList();
            Assert.GreaterOrEqual(groups.Count, 2);
            Assert.AreEqual(8, groups[1].Count());
            Assert.IsTrue(players.All(g => g.hands > 0));
            foreach (var group in groups) Assert.AreEqual(1, group.Select(r => r.sign).Distinct().Count());
        }

        [TestCase("barbut")]
        [TestCase("poker")]
        [TestCase("baccarat")]
        public void Independent_hands_keep_their_dice_sequence(string key)
        {
            Assert.IsFalse(GamePacks.Of(key)?.SharedRoll == true);
            var game = HouseEdge.Of(key);
            var table = new GameTable { type = key, skill = 5, edge = HouseEdge.Edge(Catalog.Get(key).NewData()) };
            var expected = new Random(971);
            var actual = new Random(971);
            double behind = 0;
            for (int i = 0; i < 100; i++)
            {
                float pull = Mathf.Clamp((float)(behind / (100 * game.leash)), -NightNumbers.LeashMost, NightNumbers.LeashMost);
                int gain = HouseEdge.Deal(game, 100, table.edge + pull, expected, table.edge);
                Assert.AreEqual(gain, table.Hand(100, actual));
                behind += 100 * table.edge - gain;
            }
            Assert.AreEqual(expected.Next(), actual.Next());
        }

        [Test] public void Casino_table_keeps_both_dealers_and_reports_its_own_income()
        {
            var staff = new Staff();
            var shift = new NightShift();
            var g = Game.Open(shift, new ItemShop(), staff);
            g.NewGame(971);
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
            d.id = 971;
            g.Venue.hall.items.Add(d);
            Assert.AreEqual("No dealer", g.OutOfUse(d));
            Assert.AreEqual(2, staff.BulkDealerSummary().count);
            var second = staff.ForceHire(Role.Dealer);
            var first = staff.ForceHire(Role.Dealer);
            staff.Assign(first, d.id);
            Assert.AreEqual("Needs 2 dealers", g.OutOfUse(d));
            CollectionAssert.Contains(staff.EmptyTables(), d);
            first.skill = 1;
            second.skill = 5;
            staff.Assign(second, d.id);
            Assert.IsNull(g.OutOfUse(d));
            Assert.AreEqual(3, staff.DealerSkill(d));
            Make.PlayNight(g);
            var table = shift.Sim.Plan.tables.Single();
            Assert.Greater(table.hands, 0);
            Assert.AreEqual(table.take, g.Report.lines.Single(r => !r.day && r.stat == Stat.Cash && r.why == "Craps").amount);
            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var crew = new Staff();
            var loaded = Game.Open(new NightShift(), new ItemShop(), crew);
            loaded.Load(save);
            var again = loaded.Venue.hall.items.Single();
            Assert.AreEqual(Key, again.type);
            Assert.IsNull(loaded.OutOfUse(again));
            Assert.AreEqual(2, crew.DealersOf(again.id).Count);
            crew.Assign(crew.ForceHire(Role.Dealer), again.id);
            Assert.AreEqual(0, crew.All.Single(w => w.id == first.id).table);
            Assert.AreEqual(second.id, crew.DealerOf(again.id).id);
        }

        [Test] public void Auto_assignment_fills_each_vacancy_once()
        {
            var staff = new Staff();
            var g = Game.Open(new ItemShop(), staff);
            g.NewGame(971);
            Assert.IsTrue(g.MoveIn(Make.Room(3), 0));
            var d = Catalog.Get(Key).NewData();
            d.id = 971;
            g.Venue.hall.items.Add(d);
            staff.ForceHire(Role.Dealer);
            staff.ForceHire(Role.Dealer);
            Assert.AreEqual(2, staff.FillTables());
            Assert.AreEqual(0, staff.FillTables());
            Assert.IsTrue(staff.HasDealers(d));
            staff.Assign(staff.DealerOf(d.id), 0);
            Assert.AreEqual(1, staff.BulkDealerSummary().count);
            Assert.AreEqual(1, staff.FillTables());
            Assert.IsEmpty(staff.EmptyTables());
        }

        [Test] public void Street_craps_still_takes_one_dealer()
        {
            var staff = new Staff();
            var g = Make.Day(new ItemShop(), staff);
            var d = Catalog.Get("barbut").NewData();
            d.id = 971;
            g.Venue.hall.items.Add(d);
            Assert.AreEqual("Street craps", HouseEdge.Of(d.type).name);
            Assert.AreEqual(1 / 12f, HouseEdge.Edge(d));
            Assert.IsNull(GamePacks.Of(d.type));
            var a = staff.ForceHire(Role.Dealer);
            staff.Assign(a, d.id);
            Assert.IsNull(g.OutOfUse(d));
            var b = staff.ForceHire(Role.Dealer);
            staff.Assign(b, d.id);
            Assert.AreEqual(0, a.table);
            Assert.AreSame(b, staff.DealersOf(d.id).Single());
        }

        Built Build()
        {
            var built = Catalog.Build(Catalog.Get(Key).NewData());
            Assert.AreEqual(8, built.seats.Count(s => s.kind == SeatKind.Table && s.height == 0));
            Assert.AreEqual(2, built.seats.Count(s => s.kind == SeatKind.Dealer));
            root = new GameObject("Craps");
            foreach (var part in built.partMeshes)
            {
                var obj = new GameObject(part.kind);
                obj.transform.SetParent(root.transform, false);
                obj.transform.localPosition = part.pos;
            }
            return built;
        }

        Transform Die(int i) => root.transform.Find(CrapsRound.Die(i));
        int Face(int i) => Enumerable.Range(1, 6).Single(n => Die(i).localRotation == TableThrow.Up(n));

        [Test] public void Shooter_rotates_and_faces_match_the_result()
        {
            Effects.Fewer = false;
            var built = Build();
            var round = GamePacks.Of(Key).MakeRound(root.transform, built, 8);
            var dice = new Random(971);
            for (int i = 0; i < 40; i++)
            {
                int sign = i % 2 == 0 ? 1 : -1;
                round.Begin(new int?[] { sign, null, sign }, dice);
                Assert.IsTrue(round.ThrowerHand(i % 2 * 2).HasValue);
                round.Step(1.5f);
                Assert.IsTrue(round.Landed);
                int total = Face(0) + Face(1);
                Assert.IsTrue(sign > 0 ? total is 7 or 11 : total is 2 or 3 or 12);
                round.Step(HouseEdge.Of(Key).pace - 1.5f);
                Assert.IsTrue(round.Ready);
            }
        }

        [Test] public void Craps_has_its_own_dice_sound_in_the_round()
        {
            Effects.Fewer = false;
            Assert.AreEqual("crapsdice", GamePacks.Of(Key).HandSound);
            Assert.AreEqual("crapsdice", HallSounds.SoundOf(Key));
            Assert.AreEqual("crapsdice", TableSounds.Of(Key));
            Assert.IsTrue(TableSounds.Main("crapsdice"));
            Assert.AreEqual("dice", WinSignature.Sound(Key));
            Assert.IsTrue(SoundKit.All.Any(s => s.name == "crapsdice"));
            var built = Build();
            var round = GamePacks.Of(Key).MakeRound(root.transform, built, 8);
            var said = new System.Collections.Generic.List<string>();
            round.Sounded = (sound, _) => said.Add(sound);
            round.Begin(new int?[] { 1 }, new Random(971));
            while (!round.Ready) round.Step(.05f);
            foreach (var sound in said) CollectionAssert.Contains(TableSounds.All, sound);
            CollectionAssert.Contains(said, "crapsdice", "zarlar duvara çarpınca kendi sesi duyulur");
            CollectionAssert.DoesNotContain(said, "dice");
        }

        [Test] public void Preview_with_fewer_effects_only_shows_settled_dice()
        {
            Effects.Fewer = true;
            var built = Build();
            var bets = TableBets.Of(root.transform, built, 971, pack: GamePacks.Of(Key));
            bets.Preview();
            var empty = new bool[8];
            bets.Step(.5f, empty);
            Assert.IsFalse(Die(0).gameObject.activeSelf);
            bets.Step(1f, empty);
            Assert.IsTrue(Die(0).gameObject.activeSelf);
            var position = Die(0).localPosition;
            Assert.IsTrue((Face(0) + Face(1)) is 7 or 11);
            bets.Step(.5f, empty);
            Assert.AreEqual(position, Die(0).localPosition);
        }
    }
}
