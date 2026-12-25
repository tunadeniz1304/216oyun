using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Masada oynayanın tepkisi gördüğü elindir, oynayan masasından kalkmaz, masada olmayanın eli görünmez, blackjack'in 21'i büyük kazançtır; salondaki kısa efektler sınırlıdır (#694).
    public class TableLifeTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI; bool oldFewer;
        Game g; Staff staff; NightShift shift; NightFloor floor; Effects effects;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; StaffFloor.DropErrands();
            (oldWorld, oldCrowd, oldUI, oldFewer) = (World.I, Crowd.I, StoryUI.I, Effects.Fewer);
            Effects.Fewer = false;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            (staff, shift, floor, effects) = (new Staff(), new NightShift(), new NightFloor(), new Effects());
            g = Make.Map(staff, shift, floor, effects); g.Core.seed = 1;
            Assert.IsTrue(g.MoveIn(Make.Room(), 1500));
            world.data = g.Venue.hall; (world.data.room.w, world.data.room.d) = (14, 12); Rebuild();
            Random.InitState(1);
        }
        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false; WinSpark.HideAll(); Effects.Fewer = oldFewer;
            Game.Close(); StaffFloor.DropErrands();
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        // ---------- yardımcılar ----------
        void Rebuild() => world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
        PlacedItem Put(string type, int id, float x, float z)
        {
            var d = Catalog.Get(type).NewData(); (d.id, d.x, d.z) = (id, x, z); world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[id] = p; Rebuild(); return p;
        }
        (PlacedItem item, Agent a) Player(string type)
        {
            var item = Put(type, 1, 0, 0); var a = new GameObject("Guest").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
            a.Init(Role.Guest, Vector2.zero, true); a.StartAt(item.seats.First(s => s.spec.kind is SeatKind.Table or SeatKind.Slot)); a.Stay(1000); crowd.all.Add(a); return (item, a);
        }
        static List<bool> Taken(PlacedItem item) => item.seats.Select(s => !s.IsStaff && s.user).ToList();
        void OpenNight(string type, int tables = 1)
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Crowd.Gone Destroy hata yazar
            for (int i = 0; i < tables; i++) Put(type, i + 1, -3.5f + i * 3.5f, 1);
            if (HouseEdge.NeedsDealer(type)) for (int i = 0; i < tables; i++) staff.Assign(i == 0 ? staff.All[0] : staff.ForceHire(Role.Dealer), i + 1);
            StaffFloor.Sync(true);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
        }
        void Frame()
        {
            g.Tick(.05f);
            foreach (var a in crowd.all.ToArray()) if (a) a.Step(.05f);
            foreach (var p in world.items.Values) { p.Ball?.Step(.05f, true); p.Bets?.Step(.05f, Taken(p)); }
        }

        // ---------- tepki, görünen elin sonucudur ----------
        /// Eller masadakinden hızlı oynanır: sıradaki sonuç hep bekler, yine de görünen her elin tepkisi olur.
        [TestCase("roulette", 1.3f)] [TestCase("blackjack", 1.2f)] [TestCase("poker", 2f)] [TestCase("hilo", 2.4f)]
        public void Everyone_reacts_to_the_hand_they_see(string type, float pace)
        {
            var (item, a) = Player(type); var cheer = new HallCheer(); var dice = new System.Random(3); int seat = item.seats.IndexOf(a.seat), seen = 0; var before = Gesture.None; float next = 0;
            for (float t = 0; t < 40; t += .05f)
            {
                item.Ball?.Step(.05f, true); item.Bets.Step(.05f, Taken(item));
                if ((next -= .05f) <= 0) { next = pace; int gain = dice.Next(2) == 0 ? 20 : -20; item.Hand(); item.Bets.Played(seat, gain); cheer.Small(a, item, gain < 0, false, t); }
                cheer.Tick(t); var now = a.body.Doing;
                if (now != before && now != Gesture.None) { seen++; Assert.AreEqual(item.Bets.Won(seat) ? Gesture.Win : Gesture.Lose, now, $"{t:0.0}. saniye"); }
                before = now; a.body.Advance(.05f);
            }
            Assert.That(seen, Is.InRange(6, 13), "kırk saniyede görünen el kadar tepki");
        }

        [Test] public void A_waiting_result_does_not_hide_the_one_on_the_table()
        {
            var (item, a) = Player("blackjack"); int seat = item.seats.IndexOf(a.seat); var b = item.Bets; b.Step(.05f, Taken(item));
            b.Played(seat, 20); int hand = b.Due(seat); Assert.IsFalse(b.Told(seat, hand)); b.Step(.05f, Taken(item)); b.Played(seat, -20);
            for (float t = 0; t < TableCards.Land; t += .05f) b.Step(.05f, Taken(item));
            Assert.IsTrue(b.Told(seat, hand), "masadaki el göründü"); Assert.IsFalse(b.Told(seat, b.Due(seat)), "sıradaki daha gelmedi"); Assert.IsFalse(b.Won(seat));
        }

        [Test] public void A_big_win_is_seen_even_among_losses([Values("blackjack", "roulette", "poker")] string type)
        {
            var (item, a) = Player(type); int seat = item.seats.IndexOf(a.seat); var cheer = new HallCheer(); bool started = false; cheer.Started = _ => started = true;
            item.Bets.Step(.05f, Taken(item)); item.Hand(); item.Bets.Played(seat, 40); item.Bets.Played(seat, -30, true); cheer.Won(a, item, 0); item.Bets.Played(seat, 40);
            for (float t = .05f; t < HallCheer.Latest - 1 && !started; t += .05f) { item.Ball?.Step(.05f, true); item.Bets.Step(.05f, Taken(item)); cheer.Tick(t); }
            Assert.IsTrue(started); Assert.IsTrue(item.Bets.Won(seat), "kaybettiği ele sevinmez");
        }

        // ---------- blackjack ----------
        [Test] public void The_natural_is_an_ace_and_a_ten()
        {
            var built = Catalog.Build(Catalog.Get("blackjack").NewData()); var root = new GameObject("cards");
            foreach (var p in built.partMeshes) { var o = new GameObject(p.kind); o.transform.SetParent(root.transform, false); o.transform.localPosition = p.pos; o.AddComponent<MeshFilter>().sharedMesh = p.mesh; }
            var cards = TableCards.Of(root.transform, built, 3); var dice = new System.Random(5);
            for (int i = 0; i < 60; i++)
            {
                cards.Deal(new int?[] { TableCards.Natural, 1, -1 }, dice); for (float t = 0; t < TableCards.Land; t += .1f) cards.Step(.1f);
                Assert.AreEqual(21, cards.Sum(0)); Assert.Less(cards.Sum(1), 21, "sıradan kazanç 21 değildir"); Assert.Greater(cards.Sum(1), cards.DealerSum); Assert.Less(cards.Sum(2), cards.DealerSum);
                for (float t = 0; t < 3; t += .1f) cards.Step(.1f);
            }
            Object.DestroyImmediate(root);
        }

        [TestCase(0, 100, 150)] [TestCase(0, 7, 11)] [TestCase(1, 100, 120)] [TestCase(1, 7, 9)]
        public void The_table_pays_what_its_rule_says(int rule, int bet, int pays)
        {
            var bj = HouseEdge.Of("blackjack"); float edge = bj.rules[rule].edge; var dice = new System.Random(8); double take = 0; int naturals = 0; const int n = 400000;
            for (int i = 0; i < n; i++)
            {
                int gain = HouseEdge.Deal(bj, bet, edge, dice, edge); take += gain;
                if (gain != bet && gain != -bet) { Assert.AreEqual(-pays, gain); naturals++; Assert.IsTrue(HouseEdge.Big("blackjack", bet, gain)); } else Assert.IsFalse(HouseEdge.Big("blackjack", bet, gain));
            }
            Assert.That(naturals / (float)n, Is.InRange(.008f, .016f)); Assert.AreEqual(edge, take / bet / n, .006f, "kasanın payı değişmedi");
        }
        [Test] public void Luck_does_not_change_the_rule_on_the_cloth()
        {
            var bj = HouseEdge.Of("blackjack"); var dice = new System.Random(2);
            foreach (float pull in new[] { -.3f, .3f }) for (int i = 0; i < 20000; i++) CollectionAssert.Contains(new[] { 100, -100, -150 }, HouseEdge.Deal(bj, 100, .005f + pull, dice, .005f));
        }
        [TestCase("hilo", 400, true)] [TestCase("hilo", 150, false)] [TestCase("roulette", 200, false)] [TestCase("blackjack", 100, false)] [TestCase("blackjack", 120, true)]
        public void Big_wins_are_four_times_the_bet_or_a_natural(string type, int won, bool big) => Assert.AreEqual(big, HouseEdge.Big(type, 100, -won));

        // ---------- masadan kalkmaz, uzaktayken oynadığı görünmez ----------
        [TestCase("hilo")] [TestCase("slot")] public void Nobody_leaves_a_seat_they_still_play_at(string type)
        {
            OpenNight(type, 2); int sat = 0;
            for (int i = 0; i < 2400 && g.Phase == Phase.Night; i++)
            {
                var playing = shift.Sim.Guests.Where(x => x.why == Leave.None && x.table != null && floor.BodyOf(x) is { Using: true } b && b.seat.item.data.id == x.table.id).Select(x => (x, x.table, floor.BodyOf(x), floor.BodyOf(x).seat)).ToList();
                sat += playing.Count; Frame();
                foreach (var (who, table, body, seat) in playing) if (who.why == Leave.None && who.table == table) Assert.AreSame(seat, body.seat, $"{who.no} oynarken kalktı: {body.StateName}");
            }
            Assert.Greater(sat, 1000);
        }

        [Test] public void Nothing_moves_on_a_table_whose_players_are_away()
        {
            OpenNight("roulette"); var table = world.items[1]; int hands = 0, silent = 0; shift.Sim.Played += (_, _, _) => hands++;
            for (int i = 0; i < 1200 && Taken(table).Count(x => x) < 2; i++) Frame();
            void Hold() { foreach (var a in crowd.all.Where(a => a.role == Role.Guest).ToList()) { a.brain = x => x.Halt(Act.Idle, 99); if (a.Using) a.StandUp(); else { if (a.StateName == "Walk" && a.seat != null) { a.seat.user = null; a.seat = null; } a.Halt(Act.Idle, 99); } } }
            for (float t = 0; t < RouletteBall.Seconds + 1; t += .05f) { Hold(); Frame(); } // oturmak üzere olan da kalksın, son atış bitsin
            hands = 0;
            for (int i = 0; i < 160 && !Taken(table).Any(x => x); i++) { Hold(); Frame(); silent++; Assert.IsFalse(table.Ball.Spinning, "boş masada top döndü"); }
            Assert.Greater(silent, 40); Assert.Greater(hands, 0, "hesap onları oynatmayı sürdürüyor");
        }

        // ---------- efektler ----------
        [Test] public void At_most_ten_pieces_fly([Values] bool fewer)
        {
            Effects.Fewer = fewer; int most = fewer ? WinSpark.Few : WinSpark.Most; Assert.AreEqual(10, WinSpark.Most);
            foreach (Spark kind in System.Enum.GetValues(typeof(Spark))) for (int i = 0; i < 4; i++)
            {
                WinSpark.Show(kind, new Vector3(i, 1, 0)); Assert.LessOrEqual(WinSpark.Flying, most);
                int seen = Object.FindObjectsByType<WinSpark>(FindObjectsSortMode.None).Where(s => s.On).Sum(s => s.GetComponentsInChildren<Transform>().Count(t => t.name == "Piece")); Assert.AreEqual(WinSpark.Flying, seen);
            }
            Assert.AreEqual(most, WinSpark.Flying); WinSpark.HideAll(); Assert.AreEqual(0, WinSpark.Flying);
        }
        [Test] public void Fewer_effects_is_remembered() { Effects.Fewer = true; Effects.Load(); Assert.IsTrue(Effects.Fewer); Effects.Fewer = false; Effects.Load(); Assert.IsFalse(Effects.Fewer); }

        [Test] public void Buying_repairing_a_room_and_training_have_their_own_effect()
        {
            Put("slot", 1, 0, 0); var d = world.data.items[0]; effects.Look(); Assert.AreEqual(0, WinSpark.Flying, "ilk bakışta yalnız ezberler");
            Put("plant", 2, 3, 3); effects.Look(); Assert.AreEqual((1, 0), (WinSpark.Running(Spark.Buy), WinSpark.Running(Spark.Repair)));
            (d.wear, d.broken) = (60, true); effects.Look(); Assert.AreEqual(0, WinSpark.Running(Spark.Repair)); (d.wear, d.broken) = (0, false); effects.Look(); Assert.AreEqual(1, WinSpark.Running(Spark.Repair));
            world.data.rooms.Add(new RoomZone { room = "Bar", w = 3, d = 3 }); effects.Look(); Assert.AreEqual(1, WinSpark.Running(Spark.Room));
            StaffFloor.Sync(true); staff.All[0].skill++; effects.Look(); Assert.AreEqual(1, WinSpark.Running(Spark.Level));
            effects.Look(); Assert.AreEqual((1, 1, 1, 1), (WinSpark.Running(Spark.Buy), WinSpark.Running(Spark.Repair), WinSpark.Running(Spark.Room), WinSpark.Running(Spark.Level)), "bir kez");
        }
        [Test] public void Many_repairs_at_once_do_not_flood_the_hall()
        {
            for (int i = 0; i < 6; i++) { Put("slot", i + 1, -5 + i * 2, 0); world.data.items[i].wear = 50; }
            effects.Look(); foreach (var d in world.data.items) d.wear = 0; effects.Look(); Assert.AreEqual(Effects.MostAtOnce, WinSpark.Running(Spark.Repair));
        }

        [Test] public void The_ring_shows_who_is_running_out_of_patience()
        {
            OpenNight("hilo"); bool ring = false;
            for (int i = 0; i < 2400 && g.Phase == Phase.Night; i++)
            {
                Frame(); int want = shift.Sim.Inside.Count(x => shift.Sim.Used(x) >= Effects.RingFrom && floor.BodyOf(x) != null);
                if (g.Phase == Phase.Night) Assert.AreEqual(want, effects.Waiting); ring |= want > 0;
            }
            Assert.IsTrue(ring, "dört koltuklu tek masada bekleyen olur");
            Assert.AreEqual(0, world.transform.Cast<Transform>().Count(t => t.name == "Patience" && t.gameObject.activeSelf && g.Phase != Phase.Night));
        }
        [Test] public void The_hot_table_glows_unless_fewer_effects()
        {
            OpenNight("hilo", 2); for (int i = 0; i < 1600 && g.Phase == Phase.Night && effects.HotTable == 0; i++) Frame();
            Assert.AreNotEqual(0, effects.HotTable); Frame(); var glow = world.transform.Find("HotTable"); Assert.IsTrue(glow && glow.gameObject.activeSelf);
            Effects.Fewer = true; Frame(); Assert.IsFalse(glow.gameObject.activeSelf);
        }
    }
}
