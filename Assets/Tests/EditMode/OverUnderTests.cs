using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Casino.Tests
{
    /// Under and over 7: kural, kart, hisedilen pay ve masa (#965).
    public class OverUnderTests
    {
        [SetUp] public void Up() { Game.Close(); GameMode.OldMenu = false; ItemPacks.Reset(); ItemNames.Register(); }
        [TearDown] public void Down() { Game.Close(); GameMode.OldMenu = false; ItemPacks.Reset(); ItemNames.Register(); }

        [Test] public void The_pack_brings_its_own_name_place_and_price()
        {
            var def = Catalog.Get(OverUnder.Id);
            Assert.IsNotNull(def);
            Assert.AreEqual("Under and over 7", def.name);
            Assert.AreEqual("Under and over 7", HouseEdge.Of(OverUnder.Id).name);
            Assert.AreEqual(1500, ItemStats.Price(def.NewData()));
            Assert.AreEqual(1, ItemStats.Of(OverUnder.Id).venue);
            Assert.IsTrue(ItemStats.Breaks(OverUnder.Id));
            Assert.IsTrue(HouseEdge.NeedsDealer(OverUnder.Id));
            Assert.IsFalse(HouseEdge.Of(OverUnder.Id).machine);
            Assert.IsTrue(Catalog.All.Any(x => x.key == OverUnder.Id && x.houseEdge));
            Assert.IsFalse(Catalog.Get(def.key).variants == null || Catalog.Get(def.key).variants.Length == 0);
            GameMode.OldMenu = true;
            Assert.IsNull(HouseEdge.Of(OverUnder.Id));
            Assert.IsFalse(Catalog.All.Exists(x => x.key == OverUnder.Id));
        }

        [Test] public void The_card_shows_the_house_share_and_the_dealer()
        {
            var d = Catalog.Get(OverUnder.Id).NewData();
            Assert.AreEqual("3 seats, keeps 16.7%", ItemShop.Gist(d));
            var details = ItemShop.Details(d);
            Assert.AreEqual("Bet under or over 7. A 7 wins for the house.", details[0]);
            CollectionAssert.Contains(details, "3 seats. House keeps 16.7%.");
            CollectionAssert.Contains(details, "Needs a dealer.");
            CollectionAssert.Contains(details, "Can break down. Repairs cost money.");
            Assert.AreEqual(1 / 6f, HouseEdge.Edge(d), 1e-5f);
        }

        [Test] public void A_hundred_thousand_hands_keep_the_share_on_the_card()
        {
            var info = HouseEdge.Of(OverUnder.Id);
            var dice = new Random(965);
            const int hands = 100000, bet = 10;
            long take = 0;
            for (int i = 0; i < hands; i++) take += HouseEdge.Deal(info, bet, HouseEdge.Edge(Catalog.Get(OverUnder.Id).NewData()), dice);
            float share = take / (float)(hands * bet);
            TestContext.Out.WriteLine($"Under and over 7: {hands} el, kasa payı {share:0.0000}");
            Assert.AreEqual(1 / 6f, share, .005f);
        }

        [Test] public void The_rule_only_pays_one_to_one_and_seven_wins_for_the_house()
        {
            var info = HouseEdge.Of(OverUnder.Id);
            Assert.IsFalse(info.machine);
            Assert.AreEqual(1, info.rules.Length);
            Assert.AreEqual(1 / 6f, info.rules[0].edge, 1e-5f);
            var dice = new Random(7);
            for (int i = 0; i < 5000; i++)
            {
                int gain = HouseEdge.Deal(info, 12, info.rules[0].edge, dice);
                Assert.IsTrue(gain == 12 || gain == -12, gain.ToString());
            }
        }

        [Test] public void The_strict_share_feels_harder_through_HouseEdge_Felt()
        {
            var d = Catalog.Get(OverUnder.Id).NewData(); var info = HouseEdge.Of(OverUnder.Id);
            float edge = HouseEdge.Edge(d), felt = HouseEdge.Felt(d.type, edge);
            Assert.IsFalse(float.IsNaN(felt));
            Assert.Greater(felt, edge + .01f);
            Assert.AreEqual(edge + info.strict, felt, 1e-5f);
            StringAssert.Contains("House keeps 16.7%", EdgePanel.Say(d, 1));
            StringAssert.Contains("guests feel " + EdgePanel.Percent(felt), EdgePanel.Say(d, 1));
        }

        [Test] public void The_model_is_a_dealer_table_with_three_player_seats_and_its_live_parts()
        {
            var def = Catalog.Get(OverUnder.Id); var d = def.NewData(); d.id = 1; d.seats = FixedSize.AllSeats;
            var b = Catalog.Build(d);
            Assert.AreEqual(3, b.seats.Count(s => s.kind == SeatKind.Table));
            Assert.AreEqual(1, b.seats.Count(s => s.kind == SeatKind.Dealer));
            Assert.AreEqual(3, b.maxSeats);
            var parts = b.partMeshes.Select(p => p.kind).ToList();
            foreach (string kind in new[] { OverUnderBoard.Cup, OverUnderBoard.Die0, OverUnderBoard.Die1, OverUnderBoard.GlowUnder, OverUnderBoard.GlowOver, OverUnderBoard.Glow7, TableBets.Stack(0), TableBets.Bet(0) })
                CollectionAssert.Contains(parts, kind);
            Assert.IsFalse(parts.Contains(OverUnder.Id));
            var m = b.mesh.bounds;
            Assert.Less(m.min.y, .011f); Assert.GreaterOrEqual(m.min.y, -.001f);
            float x = Mathf.Max(m.max.x - b.footC.x, b.footC.x - m.min.x), z = Mathf.Max(m.max.z - b.footC.y, b.footC.y - m.min.z);
            Assert.LessOrEqual(x, b.footS.x / 2 + .08f);
            Assert.LessOrEqual(z, b.footS.y / 2 + .08f);
            Assert.LessOrEqual(m.max.y, b.height + .02f);
            foreach (var s in b.seats) Assert.IsNotNull(s.kind);
        }
    }

    /// Masa canlandırması, Fewer effects, F1 önizlemesi, gece raporu ve kayıt.
    public class OverUnderHallTests
    {
        World oldWorld, world; GameObject root; Built built;

        [SetUp]
        public void Up()
        {
            oldWorld = World.I; Game.Close(); GameMode.OldMenu = false; ItemPacks.Reset(); ItemNames.Register();
        }

        [TearDown]
        public void Down()
        {
            if (root) Object.DestroyImmediate(root);
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Game.Close(); GameMode.OldMenu = false; Effects.Load();
            ItemPacks.Reset(); ItemNames.Register();
        }

        Transform Part(string name) => root.transform.Find(name);

        void BuildRoot()
        {
            if (root) Object.DestroyImmediate(root);
            var d = Catalog.Get(OverUnder.Id).NewData(); d.seats = FixedSize.AllSeats;
            built = Catalog.Build(d); root = new GameObject("OverUnder");
            foreach (var p in built.partMeshes)
            {
                var g = new GameObject(p.kind); g.transform.SetParent(root.transform, false);
                g.transform.localPosition = p.pos; g.AddComponent<MeshFilter>().sharedMesh = p.mesh;
            }
        }

        [Test] public void The_round_rolls_dice_and_lights_the_winning_side()
        {
            bool was = Effects.Fewer; Effects.Fewer = false;
            try
            {
                BuildRoot();
                var round = new OverUnderRound(root.transform, built, 3);
                round.Begin(new int?[] { 1, -1 }, new Random(21));
                Assert.That(round.Face(0), Is.InRange(1, 6)); Assert.That(round.Face(1), Is.InRange(1, 6));
                Assert.AreNotEqual(7, round.Total, "bir kazanan varken 7 gelmez");
                Assert.IsTrue(Part(OverUnderBoard.GlowUnder).gameObject.activeSelf == false);
                Assert.IsTrue(Part(OverUnderBoard.GlowOver).gameObject.activeSelf == false);
                Assert.IsTrue(Part(OverUnderBoard.Glow7).gameObject.activeSelf == false);
                round.Step(.05f);
                Assert.AreNotEqual(Quaternion.identity, Part(OverUnderBoard.Cup).localRotation, "bardak sallanır");
                round.Step(OverUnderRound.LandTime);
                Assert.IsTrue(round.Landed);
                Assert.AreEqual(built.partMeshes.Find(p => p.kind == OverUnderBoard.Die0).pos, Part(OverUnderBoard.Die0).localPosition);
                Assert.AreEqual(built.partMeshes.Find(p => p.kind == OverUnderBoard.Die1).pos, Part(OverUnderBoard.Die1).localPosition);
                Assert.IsTrue(Part(OverUnderBoard.Die0).gameObject.activeSelf && Part(OverUnderBoard.Die1).gameObject.activeSelf);
                bool under = Part(OverUnderBoard.GlowUnder).gameObject.activeSelf, over = Part(OverUnderBoard.GlowOver).gameObject.activeSelf, seven = Part(OverUnderBoard.Glow7).gameObject.activeSelf;
                Assert.AreEqual(round.Side < 0, under); Assert.AreEqual(round.Side > 0, over); Assert.AreEqual(round.Side == 0, seven);
                Assert.IsTrue(under || over);
                Assert.IsNull(round.Hand);
            }
            finally { Effects.Fewer = was; }
        }

        [Test] public void Fewer_effects_skips_the_roll_and_shortens_the_hand()
        {
            bool was = Effects.Fewer;
            try
            {
                BuildRoot();
                Effects.Fewer = false;
                var loud = new OverUnderRound(root.transform, built, 3);
                loud.Begin(new int?[] { 1 }, new Random(5)); float loudLand = loud.ResultAt;

                Effects.Fewer = true;
                var calm = new OverUnderRound(root.transform, built, 3);
                calm.Begin(new int?[] { -1 }, new Random(5));
                Assert.IsTrue(calm.Calm); Assert.Less(calm.ResultAt, loudLand);
                Assert.That(calm.Total, Is.InRange(2, 12));
                Assert.AreEqual(built.partMeshes.Find(p => p.kind == OverUnderBoard.Die0).pos, Part(OverUnderBoard.Die0).localPosition);
                Assert.AreEqual(built.partMeshes.Find(p => p.kind == OverUnderBoard.Cup).pos, Part(OverUnderBoard.Cup).localPosition);
                calm.Step(.02f);
                Assert.AreEqual(built.partMeshes.Find(p => p.kind == OverUnderBoard.Cup).pos, Part(OverUnderBoard.Cup).localPosition, "sallanmaz");
                calm.Step(OverUnderRound.CalmLand);
                Assert.AreEqual(calm.Side == 0, Part(OverUnderBoard.Glow7).gameObject.activeSelf);
                Assert.AreEqual(calm.Side < 0, Part(OverUnderBoard.GlowUnder).gameObject.activeSelf);
                Assert.AreEqual(calm.Side > 0, Part(OverUnderBoard.GlowOver).gameObject.activeSelf);
                Assert.IsTrue(calm.Landed);
            }
            finally { Effects.Fewer = was; }
        }

        [Test] public void Losing_hands_do_not_always_show_seven()
        {
            bool was = Effects.Fewer;
            try
            {
                BuildRoot();
                Effects.Fewer = true;
                var round = new OverUnderRound(root.transform, built, 3);
                var info = HouseEdge.Of(OverUnder.Id);
                var dice = new Random(965);
                int hands = 6000, sevens = 0, opposite = 0;
                for (int i = 0; i < hands; i++)
                {
                    bool won = OverUnder.Play(10, info.rules[0].edge, info.rules[0].edge, dice) < 0;
                    round.Begin(new int?[] { won ? 1 : -1 }, dice);
                    if (won) Assert.AreNotEqual(7, round.Total, "kazanan varken 7 gelmez");
                    else if (round.Total == 7) sevens++;
                    else opposite++;
                }
                float rate = sevens / (float)hands;
                TestContext.Out.WriteLine($"Under and over 7: {hands} elde 7 görünme payı {rate:0.000}");
                Assert.AreEqual(1 / 6f, rate, .025f, "7 ellerin yaklaşık altıda birinde gelir");
                Assert.Greater(opposite, hands * .3f, "kaybedenin ters tarafı da gelir");
            }
            finally { Effects.Fewer = was; }
        }

        [Test] public void Table_bets_run_the_custom_round_and_preview()
        {
            BuildRoot();
            var bets = TableBets.Of(root.transform, built, 965, null, new OverUnder());
            Assert.AreEqual(3, bets.Count);
            bets.Preview();
            Assert.IsTrue(bets.ResultAt > 0f);
            bets.Step(.1f, new bool[bets.Count]);
            Assert.IsTrue(bets.InHand(0));
            Assert.IsTrue(bets.Won(0));
            for (int i = 0; i < 100; i++) bets.Step(.1f, new bool[bets.Count]);
            Assert.IsFalse(bets.InHand(0));
        }

        [Test] public void It_plays_a_night_writes_its_name_and_returns_from_save()
        {
            var shift = new NightShift(); var staff = new Staff();
            var g = Game.Open(shift, new Wear(), new ItemShop(), new Machines(), staff);
            g.NewGame(965);
            g.MoveIn(Make.Room(), 1500);
            var def = Catalog.Get(OverUnder.Id); var info = HouseEdge.Of(OverUnder.Id);
            Assert.IsTrue(GameMode.InShop(def)); Assert.IsFalse(GameMode.Locked(def));
            Assert.IsTrue(SoundKit.All.Any(s => s.name == HallSounds.SoundOf(OverUnder.Id)));
            Assert.IsTrue(SoundKit.All.Any(s => s.name == WinSignature.Sound(OverUnder.Id)));
            world = World.I = new GameObject("OverUnderWorld").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("OverUnderRoom").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(g.Venue.hall, false);
            var d = def.NewData();
            Assert.IsTrue(ItemShop.FindSpot(world, d));
            var item = world.Add(d);
            int cash = g.Cash;
            Assert.IsTrue(Machines.Preview(OverUnder.Id));
            Assert.AreEqual(cash, g.Cash, "F1 önizlemesi kasaya dokunmaz");
            Assert.IsNotNull(item.Bets);
            item.Bets.Step(.1f, Array.Empty<bool>()); Assert.IsTrue(item.Bets.InHand(0));
            for (int i = 0; i < 100; i++) item.Bets.Step(.1f, Array.Empty<bool>());
            Assert.IsFalse(item.Bets.InHand(0));
            Assert.AreEqual("No dealer", staff.OutOfUse(item.data));
            staff.Assign(staff.ForceHire(Role.Dealer), item.data.id);
            Assert.IsNull(staff.OutOfUse(item.data));
            Make.PlayNight(g);
            var table = shift.Sim.Plan.tables.Single();
            Assert.Greater(table.hands, 0);
            var line = g.Report.lines.Single(r => r.why == info.name && !r.day && r.stat == Stat.Cash);
            Assert.AreEqual(table.take, line.amount);
            if (table.take != 0) Assert.AreEqual(table.take, new ReportSheet(g.Report).income.Single(r => r.name == info.name).amount);
            Assert.Greater(item.data.wear, 0);
            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var loaded = Game.Open(new NightShift(), new Wear(), new ItemShop(), new Staff());
            loaded.Load(save);
            var again = loaded.Venue.hall.items.Single();
            Assert.AreEqual(OverUnder.Id, again.type);
            Assert.AreEqual(item.data.wear, again.wear);
            Assert.IsNull(loaded.OutOfUse(again));
            Assert.AreEqual(HouseEdge.Edge(item.data), HouseEdge.Edge(again), 1e-6f);
            Game.Close(); GameMode.OldMenu = true;
            Assert.IsNull(HouseEdge.Of(OverUnder.Id));
            CollectionAssert.DoesNotContain(Catalog.All.Select(x => x.key).ToList(), OverUnder.Id);
        }
    }
}
