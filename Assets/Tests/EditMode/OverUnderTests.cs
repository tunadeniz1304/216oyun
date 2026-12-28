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
            Assert.AreEqual(500, ItemStats.Price(def.NewData()));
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
            Assert.AreEqual("3 seats, keeps 8.3%", ItemShop.Gist(d));
            var details = ItemShop.Details(d);
            Assert.AreEqual("Bet under or over 7. On a 7, half the bet comes back.", details[0]);
            CollectionAssert.Contains(details, "3 seats. House keeps 8.3%.");
            CollectionAssert.Contains(details, "Needs a dealer.");
            CollectionAssert.Contains(details, "Can break down. Repairs cost money.");
            Assert.AreEqual(1 / 12f, HouseEdge.Edge(d), 1e-5f);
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
            Assert.AreEqual(1 / 12f, share, .01f);
        }

        [Test] public void The_rule_pays_one_to_one_and_a_seven_gives_half_back()
        {
            var info = HouseEdge.Of(OverUnder.Id);
            Assert.IsFalse(info.machine);
            Assert.AreEqual(1, info.rules.Length);
            Assert.AreEqual(1 / 12f, info.rules[0].edge, 1e-5f);
            var pack = new OverUnder();
            var dice = new Random(7);
            for (int i = 0; i < 5000; i++)
            {
                int sum = pack.DrawResult(dice), gain = pack.Settle(sum, 12, info.rules[0].edge, dice);
                Assert.That(sum, Is.InRange(2, 12));
                if (sum == 7) Assert.AreEqual(6, gain, "yarısı müşteride kalır"); else Assert.AreEqual(12, Math.Abs(gain));
                Assert.AreEqual(3, pack.Settle(7, 7, info.rules[0].edge, dice), "küsur müşterinin");
            }
        }

        /// Bahsin büyüklüğü tek de olsa pay değişmez.
        [TestCase(3)] [TestCase(7)] public void Odd_bets_keep_the_same_share(int bet)
        {
            var info = HouseEdge.Of(OverUnder.Id); var dice = new Random(1126); const int hands = 100000; long take = 0;
            for (int i = 0; i < hands; i++) take += HouseEdge.Deal(info, bet, OverUnder.HouseShare, dice);
            Assert.AreEqual(1 / 12f, take / (float)(hands * bet), .01f);
        }

        /// Street craps'in ilk ayarıyla aynı pay, aynı tepki: 1. mekânda yalnız turist biraz fazla bulur.
        [Test] public void The_back_room_minds_it_no_more_than_street_craps()
        {
            var d = Catalog.Get(OverUnder.Id).NewData();
            Assert.AreEqual(HouseEdge.Edge(d), HouseEdge.Felt(d.type, HouseEdge.Edge(d)), 1e-6f);
            Assert.AreEqual(EdgePanel.Say(Catalog.Get("barbut").NewData(), 1), EdgePanel.Say(d, 1));
            StringAssert.DoesNotContain("too much for all", ItemCard.Brief(EdgePanel.Say(d, 1)));
        }

        /// En ucuz masa Hi-Lo kalır.
        [Test] public void Hi_Lo_stays_the_cheapest_table() =>
            Assert.Greater(ItemStats.Price(Catalog.Get(OverUnder.Id).NewData()), ItemStats.Price(Catalog.Get("hilo").NewData()));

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

        /// 7'de bahsin yarısı yığına döner, yarısı kasaya gider; el bitince masa eski hâlindedir.
        [Test] public void A_seven_splits_the_bet_between_the_guest_and_the_house()
        {
            bool was = Effects.Fewer; Effects.Fewer = false;
            try
            {
                BuildRoot();
                var bets = TableBets.Of(root.transform, built, 1126, null, new OverUnder());
                var taken = new bool[bets.Count]; taken[0] = true;
                for (int i = 0; i < 30; i++) bets.Step(.1f, taken);
                int chips = bets.Chips(0); Transform bet = Part(TableBets.Bet(0));
                bets.Expect(7); bets.Played(0, 5);
                bets.Step(.02f, taken); Assert.IsTrue(bets.InHand(0));
                for (int i = 0; i < 100 && bets.InHand(0); i++) bets.Step(.02f, taken);
                var rest = Part(TableBets.Bet(0) + "half");
                Assert.IsNotNull(rest); Assert.IsTrue(rest.gameObject.activeSelf); Assert.IsFalse(bets.Won(0));
                Assert.AreEqual(.5f, bet.localScale.y, 1e-4f); Assert.AreEqual(.5f, rest.localScale.y, 1e-4f);
                Vector3 house = rest.localPosition; float toBank = float.MaxValue;
                for (int i = 0; i < 100 && rest.gameObject.activeSelf; i++)
                {
                    toBank = Mathf.Min(toBank, Vector3.Distance(rest.localPosition, built.bank));
                    bets.Step(.02f, taken);
                }
                Assert.IsFalse(rest.gameObject.activeSelf); Assert.Less(toBank, Vector3.Distance(house, built.bank) * .2f, "yarısı kasaya gider");
                Assert.AreEqual(1, bet.localScale.y, 1e-4f); Assert.AreEqual(chips - 1, bets.Chips(0));

                // 7 gelmeyen kayıpta bölünme yok
                for (int i = 0; i < 40; i++) bets.Step(.1f, taken);
                bets.Expect(4); bets.Played(0, 10);
                for (int i = 0; i < 200; i++) { bets.Step(.02f, taken); Assert.IsFalse(rest.gameObject.activeSelf); }
            }
            finally { Effects.Fewer = was; }
        }

        /// Masadaki zar hesabın attığı zardır.
        [Test] public void The_table_shows_the_roll_that_was_counted()
        {
            BuildRoot();
            var round = new OverUnderRound(root.transform, built, 3); var pack = new OverUnder(); var dice = new Random(3);
            for (int i = 0; i < 500; i++)
            {
                int sum = pack.DrawResult(dice), gain = pack.Settle(sum, 10, OverUnder.HouseShare, dice);
                round.Expect(sum); round.Begin(new int?[] { -Math.Sign(gain), null, null }, dice);
                Assert.AreEqual(sum, round.Total); Assert.AreEqual(sum == 7, round.HalfBack);
            }
        }

        [Test] public void Losing_hands_do_not_always_show_seven()
        {
            bool was = Effects.Fewer;
            try
            {
                BuildRoot();
                Effects.Fewer = true;
                var round = new OverUnderRound(root.transform, built, 3);
                var dice = new Random(965);
                int hands = 6000, sevens = 0, opposite = 0;
                for (int i = 0; i < hands; i++)
                {
                    bool won = dice.NextDouble() < 5 / 12.0; // hesap yok: yalnız kazandı ya da kaybetti bilgisi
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
