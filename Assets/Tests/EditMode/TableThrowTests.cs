using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Hi-Lo ve barbutun eli (#507): bahis, atış, sonuç ve ödeme sırayla gelir, kart ve zar herkesin sonucuna uyar.
    public class TableThrowTests
    {
        const float Pay = TableThrow.Seconds + TableBets.Seconds + .1f, Whole = TableThrow.Seconds + TableThrow.Rest + .1f;
        GameObject root; TableBets b; Built built; bool[] taken;

        [TearDown] public void Down() { if (root) Object.DestroyImmediate(root); }

        void Table(string type, float len = 0, float wid = 0, int seed = 3)
        {
            var d = Catalog.Get(type).NewData(); if (len > 0) d.len = len; if (wid > 0) d.wid = wid; d.seats = 12;
            Down(); built = Catalog.Build(d); root = new GameObject(type);
            foreach (var p in built.partMeshes) { var g = new GameObject(p.kind); g.transform.SetParent(root.transform, false); g.transform.localPosition = p.pos; }
            b = TableBets.Of(root.transform, built, seed); taken = new bool[b.Count];
        }
        void Run(float seconds, float dt = .02f) { for (float t = 0; t < seconds; t += dt) b.Step(dt, taken, true); }
        Transform Part(string name) => root.transform.Find(name);
        bool On(string name) => Part(name).gameObject.activeSelf;
        Vector3 Bet(int i) => Part(TableBets.Bet(i)).localPosition;
        bool In(int side, Vector3 p) => TableThrow.Side(built.layout, Dice, side).Contains(new Vector2(p.x, p.z));
        bool Dice => Part("die0");
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        [TestCase("hilo")] [TestCase("barbut")] public void Every_player_seat_has_its_own_chips_and_bet(string type)
        {
            Table(type); Assert.AreEqual(built.seats.Count(s => s.kind == SeatKind.Table), b.Count); Assert.Greater(b.Count, 2);
            for (int i = 0; i < b.Count; i++)
            {
                Assert.AreEqual(SeatKind.Table, built.seats[i].kind); var s = Part(TableBets.Stack(i)).localPosition;
                for (int j = 0; j < b.Count; j++) if (j != i) Assert.Less(Flat(s - built.seats[i].pos), Flat(s - built.seats[j].pos), "kendi önünde");
                Assert.IsFalse(b.Shown(i));
            }
            taken[1] = true; Run(.1f); Assert.IsTrue(On(TableBets.Stack(1)) && On(TableBets.Bet(1))); Assert.IsFalse(On(TableBets.Stack(0)));
            Assert.IsFalse(In(-1, Bet(1)) || In(1, Bet(1)), "el başlamadan bahis bir tarafa konmaz");
        }

        [TestCase("hilo")] [TestCase("barbut")] public void Nothing_moves_until_a_hand_is_played(string type)
        {
            Table(type); taken[0] = taken[1] = true; var all = root.transform.Cast<Transform>().ToList(); Run(.1f);
            var at = all.Select(t => (t.localPosition, t.localRotation, t.gameObject.activeSelf)).ToList(); Run(12);
            Assert.AreEqual(at, all.Select(t => (t.localPosition, t.localRotation, t.gameObject.activeSelf)).ToList()); Assert.IsFalse(b.Toss.Playing);
        }

        [TestCase("hilo")] [TestCase("barbut")] public void Bet_throw_and_payment_follow_each_other(string type)
        {
            Table(type); taken[0] = taken[1] = true; Run(.1f); int win = b.Chips(0), lose = b.Chips(1); var line = Bet(0);
            b.Played(0, -20); b.Played(1, 20); Run(TableThrow.Push + .02f);
            Assert.IsTrue(b.InHand(0) && b.InHand(1)); Assert.IsFalse(b.Toss.Landed); int side = In(-1, Bet(0)) ? -1 : 1; Assert.IsTrue(In(side, Bet(0)) && In(-side, Bet(1)), "bahisler iki ayrı tarafta"); Assert.IsFalse(On(TableThrow.Mark));
            Run(TableThrow.Land - TableThrow.Push + .02f); Assert.IsTrue(b.Toss.Landed); Assert.AreEqual(side, System.Math.Sign(b.Toss.Number - 7), "kazananın tarafı geldi");
            Assert.AreEqual((win, lose), (b.Chips(0), b.Chips(1)), "daha ödenmedi"); Assert.IsTrue(On(TableThrow.Mark)); var m = Part(TableThrow.Mark).localPosition; Assert.IsTrue(In(side, m));
            Run(Pay - TableThrow.Land); Assert.AreEqual((win + 2, lose - 1), (b.Chips(0), b.Chips(1))); Assert.Less((Bet(0) - line).magnitude, .001f, "yeni bahis"); Assert.IsFalse(b.Moving(0));
        }

        /// Kazanan ve kaybeden her karışımda, her tohumda.
        [TestCase("hilo")] [TestCase("barbut")] public void The_result_is_true_for_everyone(string type)
        {
            Table(type); var numbers = new HashSet<int>(); var pick = new System.Random(5); for (int i = 0; i < taken.Length; i++) taken[i] = true; Run(.1f);
            for (int hand = 0; hand < 150; hand++)
            {
                b.SevenToHouse = hand % 2 == 0; var play = Enumerable.Range(0, b.Count).Where(_ => pick.Next(3) > 0).ToList(); foreach (int i in play) b.Played(i, pick.Next(2) == 0 ? -9 : 9);
                Run(TableThrow.Land + .05f); if (play.Count == 0) continue; int n = b.Toss.Number; numbers.Add(n);
                Assert.AreEqual(n != 7, On(TableThrow.Mark)); if (Dice) Assert.AreEqual(n == 7, On(TableThrow.SevenMark));
                for (int i = 0; i < b.Count; i++)
                {
                    Assert.AreEqual(play.Contains(i), b.InHand(i)); if (!b.InHand(i)) continue;
                    if (n == 7) { Assert.IsTrue(b.SevenToHouse, "kural 7'yi kasaya vermiyor"); Assert.IsFalse(b.Won(i)); }
                    else Assert.AreEqual(b.Won(i), In(System.Math.Sign(n - 7), Bet(i)), $"{n}, {i}. oyuncu");
                    for (int j = 0; j < i; j++) if (b.InHand(j)) Assert.Greater(Flat(Bet(i) - Bet(j)), .06f, "bahisler üst üste");
                }
                Run(Whole);
            }
            Assert.IsTrue(numbers.Contains(7)); Assert.Greater(numbers.Count, 5);
        }

        [Test] public void The_dice_show_the_total()
        {
            Table("barbut"); taken[0] = true; Run(.1f); var up = new int[2];
            for (int hand = 0; hand < 40; hand++)
            {
                b.Played(0, hand % 2 == 0 ? -9 : 9); Run(TableThrow.Land + .05f);
                for (int i = 0; i < 2; i++) { up[i] = Pips(i); Assert.AreEqual(b.Toss.Face(i), up[i]); }
                Assert.AreEqual(b.Toss.Number, up[0] + up[1]); Assert.Greater(Flat(Part("die0").localPosition - Part("die1").localPosition), .1f, "zarlar iç içe"); Run(Whole);
            }
        }
        /// Zarın modelinde üste bakan noktaların sayısı.
        int Pips(int die)
        {
            var m = built.partMeshes.Find(p => p.kind == "die" + die).mesh; var black = Palette.UV(Pal.Black); var q = Part("die" + die).localRotation; var v = m.vertices; var uv = m.uv;
            var spots = new List<Vector3>(); for (int i = 0; i < v.Length; i++) if ((uv[i] - black).sqrMagnitude < 1e-8f) { var p = q * v[i]; if (p.y > TableThrow.DieHalf * .95f && !spots.Exists(s => (s - p).magnitude < TableThrow.DieHalf * .45f)) spots.Add(p); }
            return spots.Count;
        }

        [Test] public void The_card_lies_face_up_beside_the_open_seven()
        {
            Table("hilo"); Assert.IsTrue(On("flip")); taken[0] = true; Run(.1f); Assert.IsFalse(TableThrow.Cards.Any(n => On(TableThrow.Card(n))), "daha kart açılmadı");
            for (int hand = 0; hand < 20; hand++)
            {
                b.Played(0, -9); Run(TableThrow.Land + .05f); var card = Part(TableThrow.Card(b.Toss.Number)); Assert.AreEqual(1, TableThrow.Cards.Count(n => On(TableThrow.Card(n)))); Assert.IsTrue(card.gameObject.activeSelf);
                Assert.Greater((card.localRotation * Vector3.up).y, .999f); Assert.Less(Part("flip").localPosition.x, card.localPosition.x - .08f, "yan yana"); Run(Whole);
            }
            taken[0] = false; Run(.02f); Assert.IsFalse(TableThrow.Cards.Any(n => On(TableThrow.Card(n))) || On(TableThrow.Mark)); Assert.IsTrue(On("flip"));
        }

        [TestCase("hilo")] [TestCase("barbut")] public void Leaving_in_the_middle_of_a_hand_is_safe(string type)
        {
            Table(type); taken[0] = taken[1] = true; Run(.1f); int n = b.Chips(1); b.Played(0, -9); b.Played(1, -9); Run(.7f); taken[0] = false; Run(.02f); Assert.IsFalse(b.Shown(0)); Run(Pay); Assert.AreEqual(n + 2, b.Chips(1));
            Run(Whole); b.Played(1, 9); Run(.7f); taken[1] = false; Run(.02f); Assert.IsFalse(b.Shown(1)); Assert.IsTrue(b.Toss.Playing && On(TableBets.Bet(1)), "kalkanın bahsi elin sonunu bekler"); float far = Flat(Bet(1) - built.bank); Run(TableThrow.Seconds - .7f + .3f); Assert.IsTrue(On(TableBets.Bet(1))); Assert.Less(Flat(Bet(1) - built.bank), far * .7f, "kasaya gidiyor"); Run(.4f); Assert.IsFalse(On(TableBets.Bet(1)) || On(TableThrow.Mark)); taken[0] = true; b.Step(.02f, taken, true); b.Played(0, -9); n = b.Chips(0); Run(Pay); Assert.AreEqual(Mathf.Min(n + 2, TableBets.Most), b.Chips(0));
        }

        [Test] public void Results_that_come_during_a_throw_wait_for_the_next()
        {
            Table("barbut"); taken[0] = true; Run(.1f); int n = b.Chips(0); b.Played(0, 9); Run(.6f); b.Played(0, -30); Run(Pay - .6f); Assert.AreEqual(n - 1, b.Chips(0)); Run(Whole + TableBets.Seconds); Assert.AreEqual(n + 1, b.Chips(0));
        }

        /// 3x hızda ve takılan karede de aynı yere varır; duraklatınca kımıldamaz.
        [TestCase("hilo", .5f)] [TestCase("barbut", .5f)] [TestCase("barbut", .15f)] [TestCase("hilo", .004f)] public void Speed_and_pause_do_not_break_it(string type, float dt)
        {
            Table(type); taken[0] = true; Run(.1f); int n = b.Chips(0); var line = Bet(0); b.Played(0, -9); b.Step(dt, taken, true); var all = root.transform.Cast<Transform>().ToList(); var at = all.Select(t => (t.localPosition, t.localRotation)).ToList();
            for (int i = 0; i < 50; i++) b.Step(0, taken, true); Assert.AreEqual(at, all.Select(t => (t.localPosition, t.localRotation)).ToList());
            Run(4, dt); Assert.AreEqual(n + 2, b.Chips(0)); Assert.Less((Bet(0) - line).magnitude, .001f); Assert.IsTrue(b.Toss.Landed);
        }

        /// Fişler, zarlar ve kartlar en küçük ve en büyük masada da masanın içinde.
        [TestCase("hilo", 1.4f, .9f)] [TestCase("hilo", 2.6f, 1.4f)] [TestCase("barbut", 1.6f, 1f)] [TestCase("barbut", 3.2f, 1.2f)] [TestCase("barbut", 3f, 1.5f)] public void It_fits_every_size(string type, float len, float wid)
        {
            Table(type, len, wid); for (int i = 0; i < taken.Length; i++) taken[i] = true; Run(.1f);
            bool Inside(Vector3 p, float r) => Mathf.Abs(p.x) <= len / 2 - r && Mathf.Abs(p.z) <= wid / 2 - r;
            for (int hand = 0; hand < 10; hand++)
            {
                for (int i = 0; i < b.Count; i++) b.Played(i, i % 2 * 2 - 1); Run(TableThrow.Land + .02f);
                for (int i = 0; i < b.Count; i++) { Assert.IsTrue(Inside(Part(TableBets.Stack(i)).localPosition, .03f) && Inside(Bet(i), .1f)); for (int j = 0; j < i; j++) { Assert.Greater(Flat(Bet(i) - Bet(j)), .064f); } }
                if (type == "barbut") for (int i = 0; i < 2; i++) { Assert.IsTrue(Inside(Part("die" + i).localPosition, .13f)); for (int j = 0; j < b.Count; j++) Assert.Greater(Flat(Bet(j) - Part("die" + i).localPosition), .07f, "zar bahsin üstünde"); }
                Run(Whole);
            }
        }

        [TestCase("hilo")] [TestCase("barbut")] public void Old_modes_and_thumbnails_keep_the_old_table(string type)
        {
            var parts = Catalog.Build(Catalog.Get(type).NewData()).partMeshes; Assert.AreEqual(1, parts.Count(p => p.kind == TableBets.Still));
            CollectionAssert.AreEquivalent(type == "hilo" ? new[] { "flip" } : new[] { "die0", "die1" }, parts.Where(p => p.kind != TableBets.Still && !TableBets.IsLive(p.kind)).Select(p => p.kind));
        }

        /// Eski modda konan masa: fişler yerinde, oyuncuların parçaları yok, kart ve zar zamanlayıcının.
        [TestCase("hilo")] [TestCase("barbut")] public void A_table_in_the_old_modes_has_no_live_parts(string type)
        {
            Game.Close(); bool menu = GameMode.OldMenu; GameMode.OldMenu = false; var old = World.I; var world = World.I = new GameObject("TestWorld").AddComponent<World>();
            try
            {
                world.data.room.w = 12; world.data.room.d = 10; world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
                var d = Catalog.Get(type).NewData(); Assert.IsTrue(ItemShop.FindSpot(world, d)); var p = world.Add(d); Assert.IsNull(p.Bets); p.Hand();
                var names = p.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToList(); Assert.IsTrue(names.Contains(TableBets.Still)); Assert.IsFalse(names.Any(TableBets.IsLive));
            }
            finally { Object.DestroyImmediate(world.gameObject); World.I = old; GameMode.OldMenu = menu; }
        }

        /// Raflar: dolu çay, kutu ve tabak öbekleri; iki raf aynı değil.
        [TestCase(1.2f)] [TestCase(1.6f)] [TestCase(2.4f)] public void The_tea_shelves_are_full_and_different(float len)
        {
            var d = Catalog.Get("tea").NewData(); d.len = len; var m = Catalog.Build(d).mesh; var v = m.vertices; var uv = m.uv;
            HashSet<Pal> On(float y) { var set = new HashSet<Pal>(); foreach (Pal c in new[] { Pal.Red, Pal.RedDark, Pal.Teal, Pal.Blue, Pal.Yellow, Pal.GreenDark, Pal.Orange, Pal.Copper, Pal.Cream, Pal.Zinc }) { var u = Palette.UV(c); for (int i = 0; i < v.Length; i++) if (v[i].y > y && v[i].y < y + .16f && v[i].z > .24f && (uv[i] - u).sqrMagnitude < 1e-8f) { set.Add(c); break; } } return set; }
            var low = On(1.036f); var high = On(1.376f); Assert.GreaterOrEqual(low.Count, 5, "renkli öbekler"); Assert.GreaterOrEqual(high.Count, 5); Assert.IsFalse(low.SetEquals(high)); Assert.IsTrue(low.Contains(Pal.RedDark) || high.Contains(Pal.RedDark), "dolu çay");
            Assert.IsTrue(On(.85f).Contains(Pal.Zinc) && On(1.22f).Contains(Pal.Zinc), "rafın altında destek");
        }
    }
}
