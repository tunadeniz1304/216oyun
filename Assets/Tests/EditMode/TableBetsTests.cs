using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Oyuncuların önündeki fiş ve kartlar (#441).
    public class TableBetsTests
    {
        GameObject root; TableBets b; RouletteBall ball; Built built; bool[] taken;
        /// Blackjack'te bir elin ödemesiyle birlikte süresi.
        const float Hand = TableCards.Seconds + TableBets.Seconds + .1f;

        [TearDown] public void Down() { if (root) Object.DestroyImmediate(root); }

        void Table(string type)
        {
            built = Catalog.Build(Catalog.Get(type).NewData()); root = new GameObject(type);
            foreach (var p in built.partMeshes) { var g = new GameObject(p.kind); g.transform.SetParent(root.transform, false); g.transform.localPosition = p.pos; }
            ball = Part("wheel") ? new RouletteBall(Part("wheel"), Part("ball"), 3) : null; b = TableBets.Of(root.transform, built, 3, ball); taken = new bool[b.Count];
        }
        void Run(float seconds, float dt = .02f) { for (float t = 0; t < seconds; t += dt) { ball?.Step(dt, true); b.Step(dt, taken); } }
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
            taken[1] = false; Run(.02f); Assert.AreEqual(0, LiveOn, "el oynamadan kalkınca hemen kaybolur");
            taken[1] = true; Run(.1f); b.Played(1, 5); Run(.7f); taken[1] = false; Run(.02f); Assert.IsFalse(On(TableBets.Stack(1))); Assert.IsTrue(On(TableBets.Bet(1)), "bahsi elin sonunu bekler"); Run(8); Assert.AreEqual(0, LiveOn);
        }

        [Test] public void The_winner_gains_chips_and_the_loser_loses_them()
        {
            Table("blackjack"); taken[0] = taken[1] = true; Run(.1f); int a = b.Chips(0), c = b.Chips(1); float high = Part(TableBets.Stack(0)).localPosition.y;
            b.Played(0, -20); b.Played(1, 20); Run(TableCards.Land); Assert.AreEqual((a, c), (b.Chips(0), b.Chips(1)), "sonuç görünmeden ödenmez"); Run(Hand - TableCards.Land);
            Assert.Greater(b.Chips(0), a); Assert.Less(b.Chips(1), c); Assert.Greater(Part(TableBets.Stack(0)).localPosition.y, high, "yığın yükseldi"); Assert.IsTrue(On(TableBets.Bet(0)) && On(TableBets.Bet(1)), "yeni bahis");
        }

        [Test] public void The_stack_never_runs_out_or_grows_past_its_model()
        {
            Table("blackjack"); taken[0] = taken[1] = true; Run(.1f);
            for (int i = 0; i < 15; i++) { b.Played(0, -9); b.Played(1, 9); Run(TableCards.Seconds + TableCards.Rest + .1f); }
            Assert.AreEqual(TableBets.Most, b.Chips(0)); Assert.AreEqual(TableBets.Least, b.Chips(1));
        }

        [Test] public void Cards_are_dealt_for_the_hand_and_lie_in_their_place()
        {
            Table("blackjack"); taken[2] = true; Run(.1f); Assert.IsFalse(On(TableBets.Cards(2, 0)) || On(TableBets.Dealer + 0), "el başlamadan kart yok");
            for (int hand = 0; hand < 3; hand++)
            {
                b.Played(2, 5); Run(TableCards.Land + .05f);
                for (int c = 0; c < 2; c++) foreach (var name in new[] { TableBets.Cards(2, c), TableBets.Dealer + c })
                {
                    Assert.IsTrue(On(name)); Assert.Less((Part(name).localPosition - built.partMeshes.Find(p => p.kind == name).pos).magnitude, .001f); Assert.Greater((Part(name).localRotation * Vector3.up).y, .999f, "yüzü açık");
                }
                Assert.IsFalse(On(TableBets.Cards(0, 0)), "oynamayana kart gelmez"); Run(TableCards.Seconds + TableCards.Rest);
            }
            Assert.IsFalse(Enumerable.Range(0, TableCards.Faces).Any(f => On(TableCards.Face(f))), "yüzlerin modelleri görünmez");
        }

        [Test] public void Hands_played_during_a_hand_wait_for_the_next()
        {
            Table("blackjack"); taken[0] = true; Run(.1f); int n = b.Chips(0); b.Played(0, 5); Run(.2f); b.Played(0, 5); b.Played(0, -30); Run(Hand - .2f); Assert.AreEqual(n - 1, b.Chips(0)); Assert.IsFalse(b.Moving(0));
            Run(Hand); Assert.AreEqual(n + 1, b.Chips(0), "ikisinin toplamı kazanç");
        }

        [Test] public void Roulette_waits_for_the_ball_and_bets_on_the_cloth()
        {
            Table("roulette"); taken[0] = true; Run(.1f); var line = Part(TableBets.Bet(0)).localPosition; int n = b.Chips(0);
            for (int i = 0; i < 20; i++)
            {
                bool wins = i % 3 == 0; n = b.Chips(0); ball.Throw(5); b.Played(0, wins ? -9 : 9); Run(2.6f); Assert.IsTrue(ball.Spinning && b.InHand(0)); Assert.AreEqual(n, b.Chips(0), "top dönüyor");
                var p = Part(TableBets.Bet(0)).localPosition; if (!wins || ball.Number != 0) Assert.IsTrue(built.layout.Contains(new Vector2(p.x, p.z)), $"{p}");
                Run(TableBets.Seconds + .6f); Assert.AreEqual(Mathf.Clamp(n + (wins ? 2 : -1), TableBets.Least, TableBets.Most), b.Chips(0)); Assert.Less((Part(TableBets.Bet(0)).localPosition - line).magnitude, .001f, "yeni bahis önünde"); Run(1);
            }
        }

        /// 3x hızda ve takılan karede de aynı yere varır; duraklatınca kımıldamaz.
        [TestCase(.5f)] [TestCase(.15f)] [TestCase(.004f)] public void Speed_and_pause_do_not_break_it(float dt)
        {
            Table("blackjack"); taken[0] = true; Run(.1f); int n = b.Chips(0); b.Played(0, -9); b.Step(dt, taken); var bet = Part(TableBets.Bet(0)); var at = bet.localPosition;
            for (int i = 0; i < 50; i++) b.Step(0, taken); Assert.AreEqual(at, bet.localPosition);
            Run(4, dt); Assert.AreEqual(n + 2, b.Chips(0)); Assert.Greater(b.Deal.Sum(0), b.Deal.DealerSum);
            Assert.Less((bet.localPosition - built.partMeshes.Find(p => p.kind == TableBets.Bet(0)).pos).magnitude, .001f);
        }

        [Test] public void Other_games_have_none_and_old_modes_keep_their_chips()
        {
            foreach (var type in new[] { "videopoker", "slot" }) { Assert.IsNull(TableBets.Of(null, Catalog.Build(Catalog.Get(type).NewData()), 1), type); }
            foreach (var type in new[] { "blackjack", "roulette" }) Assert.AreEqual(1, Catalog.Build(Catalog.Get(type).NewData()).partMeshes.Count(p => p.kind == TableBets.Still), type);
        }
    }
}
