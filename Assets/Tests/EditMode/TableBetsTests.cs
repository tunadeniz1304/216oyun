using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Oyuncuların önündeki fiş ve kartlar (#441).
    public class TableBetsTests
    {
        GameObject root; TableBets b; Built built; bool[] taken;

        [TearDown] public void Down() { if (root) Object.DestroyImmediate(root); }

        void Table(string type)
        {
            built = Catalog.Build(Catalog.Get(type).NewData()); root = new GameObject(type);
            foreach (var p in built.partMeshes) { var g = new GameObject(p.kind); g.transform.SetParent(root.transform, false); g.transform.localPosition = p.pos; }
            b = TableBets.Of(root.transform, built, 3); taken = new bool[b.Count];
        }
        void Run(float seconds, bool ready = true, float dt = .02f) { for (float t = 0; t < seconds; t += dt) b.Step(dt, taken, ready); }
        Transform Part(string name) => root.transform.Find(name);
        bool On(string name) => Part(name).gameObject.activeSelf;
        int LiveOn => root.transform.Cast<Transform>().Count(t => TableBets.IsLive(t.name) && t.gameObject.activeSelf);

        [TestCase("blackjack")] [TestCase("roulette")] public void Every_player_seat_has_its_own_chips(string type)
        {
            Table(type); Assert.AreEqual(built.seats.Count(s => s.kind == SeatKind.Table), b.Count); Assert.Greater(b.Count, 1);
            for (int i = 0; i < b.Count; i++)
            {
                Assert.AreEqual(SeatKind.Table, built.seats[i].kind, "sandalye sırası fişlerle aynı"); var s = Part(TableBets.Stack(i)).localPosition;
                for (int j = 0; j < b.Count; j++) if (j != i) Assert.Less(Flat(s - built.seats[i].pos), Flat(s - built.seats[j].pos), "kendi önünde");
            }
        }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        [TestCase("blackjack")] [TestCase("roulette")] public void An_empty_seat_shows_nothing(string type)
        {
            Table(type); Assert.AreEqual(0, LiveOn); Run(3); Assert.AreEqual(0, LiveOn);
            taken[1] = true; Run(.1f); Assert.IsTrue(On(TableBets.Stack(1)) && On(TableBets.Bet(1))); Assert.IsFalse(On(TableBets.Stack(0)) || On(TableBets.Bet(0)));
            b.Played(1, 5); Run(.3f); taken[1] = false; Run(.02f); Assert.AreEqual(0, LiveOn, "kalkınca hemen kaybolur"); Run(3); Assert.AreEqual(0, LiveOn);
        }

        [Test] public void The_winner_gains_chips_and_the_loser_loses_them()
        {
            Table("blackjack"); taken[0] = taken[1] = true; Run(.1f); int a = b.Chips(0), c = b.Chips(1); float high = Part(TableBets.Stack(0)).localPosition.y;
            b.Played(0, -20); b.Played(1, 20); Run(TableBets.Seconds + .1f);
            Assert.Greater(b.Chips(0), a); Assert.Less(b.Chips(1), c); Assert.Greater(Part(TableBets.Stack(0)).localPosition.y, high, "yığın yükseldi"); Assert.IsTrue(On(TableBets.Bet(0)) && On(TableBets.Bet(1)), "yeni bahis");
        }

        [Test] public void The_stack_never_runs_out_or_grows_past_its_model()
        {
            Table("blackjack"); taken[0] = taken[1] = true; Run(.1f);
            for (int i = 0; i < 15; i++) { b.Played(0, -9); b.Played(1, 9); Run(TableBets.Rest + .1f); }
            Assert.AreEqual(TableBets.Most, b.Chips(0)); Assert.AreEqual(TableBets.Least, b.Chips(1));
        }

        [Test] public void Cards_change_with_every_hand_and_come_back_to_their_place()
        {
            Table("blackjack"); taken[2] = true; Run(.1f); int hand = b.HandOf(2); Assert.IsTrue(On(TableBets.Cards(2, hand))); Assert.IsFalse(On(TableBets.Cards(2, 1 - hand)));
            b.Played(2, 5); Run(TableBets.Seconds + .1f); Assert.AreEqual(1 - hand, b.HandOf(2)); Assert.IsFalse(On(TableBets.Cards(2, hand)));
            var at = built.partMeshes.Find(p => p.kind == TableBets.Cards(2, 1 - hand)).pos; Assert.Less((Part(TableBets.Cards(2, 1 - hand)).localPosition - at).magnitude, .001f);
        }

        [Test] public void Hands_played_during_a_move_count_together()
        {
            Table("blackjack"); taken[0] = true; Run(.1f); int n = b.Chips(0); b.Played(0, 5); Run(.2f); b.Played(0, 5); b.Played(0, -30); Run(1); Assert.AreEqual(n - 1, b.Chips(0)); Assert.IsFalse(b.Moving(0));
            Run(TableBets.Rest); Assert.AreEqual(n + 1, b.Chips(0), "ikisinin toplamı kazanç");
        }

        [Test] public void Roulette_waits_for_the_ball_and_bets_on_the_cloth()
        {
            Table("roulette"); taken[0] = true; Run(.1f, false); int n = b.Chips(0); b.Played(0, -9); Run(2, false); Assert.AreEqual(n, b.Chips(0), "top dönüyor"); Assert.IsFalse(b.Moving(0));
            Run(TableBets.Seconds + .1f); Assert.Greater(b.Chips(0), n);
            for (int i = 0; i < 20; i++) { b.Played(0, 1); Run(TableBets.Rest + .1f); var p = Part(TableBets.Bet(0)).localPosition; Assert.IsTrue(built.layout.Contains(new Vector2(p.x, p.z)), $"{p}"); }
        }

        /// 3x hızda ve takılan karede de aynı yere varır; duraklatınca kımıldamaz.
        [TestCase(.5f)] [TestCase(.15f)] [TestCase(.004f)] public void Speed_and_pause_do_not_break_it(float dt)
        {
            Table("blackjack"); taken[0] = true; Run(.1f); int n = b.Chips(0), hand = b.HandOf(0); b.Played(0, -9); b.Step(dt, taken, true); var bet = Part(TableBets.Bet(0)); var at = bet.localPosition;
            for (int i = 0; i < 50; i++) b.Step(0, taken, true); Assert.AreEqual(at, bet.localPosition);
            Run(2, true, dt); Assert.AreEqual(n + 2, b.Chips(0)); Assert.AreEqual(1 - hand, b.HandOf(0));
            Assert.Less((bet.localPosition - built.partMeshes.Find(p => p.kind == TableBets.Bet(0)).pos).magnitude, .001f);
        }

        [Test] public void Other_games_have_none_and_old_modes_keep_their_chips()
        {
            foreach (var type in new[] { "poker", "slot" }) { var x = Catalog.Build(Catalog.Get(type).NewData()); Assert.IsFalse(x.partMeshes.Exists(p => TableBets.IsLive(p.kind)), type); }
            foreach (var type in new[] { "blackjack", "roulette" }) Assert.AreEqual(1, Catalog.Build(Catalog.Get(type).NewData()).partMeshes.Count(p => p.kind == TableBets.Still), type);
        }
    }
}
