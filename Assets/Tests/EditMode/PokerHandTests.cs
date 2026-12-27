using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Poker masasının canlı eli (#651): dağıtım, ortadaki kartlar, bahis ve ödeme gerçek sonuca uyar; eller kartta ve fiştedir; eski modların masası aynı kalır. Çarkıfelek her elde döner.
    public class PokerHandTests
    {
        GameObject root; TableBets b; Built built; bool[] taken;

        [TearDown] public void Down() { if (root) Object.DestroyImmediate(root); }

        void Table(string type = "poker", float len = 0, float wid = 0, int seats = 30, int seed = 3)
        {
            var d = Catalog.Get(type).NewData(); if (len > 0) d.len = len; if (wid > 0) d.wid = wid; d.seats = seats;
            if (root) Object.DestroyImmediate(root); built = Catalog.Build(d); root = new GameObject(type);
            foreach (var p in built.partMeshes)
            {
                if (p.kind == TableBets.Still) continue;
                var g = new GameObject(p.kind); g.transform.SetParent(root.transform, false); g.transform.localPosition = p.pos; g.AddComponent<MeshFilter>().sharedMesh = p.mesh;
            }
            b = TableBets.Of(root.transform, built, seed); taken = new bool[b.Count];
        }
        Transform Part(string name) => root.transform.Find(name);
        Vector3 Bet(int i) => Part(TableBets.Bet(i)).localPosition;
        bool On(string name) => Part(name).gameObject.activeSelf;
        bool Open(string name) => On(name) && (Part(name).localRotation * Vector3.up).y > .99f;
        void Fill() { for (int i = 0; i < taken.Length; i++) taken[i] = true; Run(.1f); }
        void Run(float seconds, float dt = .02f) { for (float t = 0; t < seconds; t += dt) b.Step(dt, taken); }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        const float Whole = TablePoker.Seconds + TablePoker.Rest + .1f;
        /// Görünen kartın yüzü, modelinden.
        int Shown(string name) { var m = Part(name).GetComponent<MeshFilter>().sharedMesh; return Enumerable.Range(0, TableCards.Faces).First(f => built.partMeshes.Find(p => p.kind == TableCards.Face(f)).mesh == m); }

        // ---------- elin gücü ----------
        /// Yüzler: 0 as, 1 papaz, 2 yedi, 3 onlu. Ortadaki sayılar küçükten büyüğe: yedi, onlu, papaz, as.
        [Test] public void Hands_rank_like_real_poker()
        {
            var common = new[] { 2, 1, 1, 1 }; // 7 7 10 K A
            int pair = TablePoker.Rank(new[] { 2, 2, 1, 0 }, 0, 1); // iki papaz ile as: iki çift, papazlar ve onlular
            int sevens = TablePoker.Rank(common, 2, 0), aces = TablePoker.Rank(common, 0, 0), kings = TablePoker.Rank(common, 1, 1), two = TablePoker.Rank(common, 0, 1), low = TablePoker.Rank(common, 3, 1), four = TablePoker.Rank(common, 2, 2);
            Assert.Greater(four, aces); Assert.Greater(aces, kings, "aslı ful papazlıdan büyük"); Assert.Greater(kings, sevens, "papazlı ful, yedili fulden büyük"); Assert.Greater(sevens, two, "ful iki çiftten büyük");
            Assert.Greater(two, low, "as ve papaz, papaz ve onludan büyük"); Assert.Greater(pair, 0);
            Assert.AreEqual(TablePoker.Rank(common, 0, 1), TablePoker.Rank(common, 1, 0)); Assert.AreEqual(0, TablePoker.Rank(new[] { 4, 1, 0, 0 }, 2, 0), "bir değerden beş kart olmaz");
        }

        /// Kazananların eli aynı ve en iyisi, kaybedenlerinki daha kötü; masadaki kartlar da bunu söyler.
        [TestCase(1.8f, 1.2f)] [TestCase(2.6f, 1.4f)] [TestCase(4.4f, 1.8f)] public void Cards_tell_the_real_result(float len, float wid)
        {
            Table(len: len, wid: wid); Fill(); var pick = new System.Random(6); int shown = 0, folded = 0;
            for (int hand = 0; hand < 80; hand++)
            {
                var play = Enumerable.Range(0, b.Count).Where(_ => pick.Next(4) > 0).ToList(); if (play.Count == 0) continue;
                foreach (int i in play) b.Played(i, pick.Next(hand % 4 == 0 ? 1 : 3) == 0 ? 9 : -9);
                Run(TablePoker.Land + .05f); Assert.IsTrue(b.Poker.Landed); Assert.IsTrue(play.All(b.InHand));
                var count = new int[4]; for (int i = 0; i < TablePoker.OnBoard; i++) { Assert.IsTrue(Open(TablePoker.Board(i)), "ortadaki kart açık"); count[new[] { 3, 2, 0, 1 }[Shown(TablePoker.Board(i))]]++; }
                int Best(int i) => TablePoker.Rank(count, Shown(TableBets.Cards(i, 0)), Shown(TableBets.Cards(i, 1)));
                var won = play.Where(b.Won).ToList(); Assert.AreEqual(won.Count > 0, b.Poker.Shown);
                foreach (int i in play) { Assert.AreEqual(Best(i), b.Poker.Best(i)); Assert.Greater(Best(i), 0); Assert.AreEqual(won.Count > 0, Open(TableBets.Cards(i, 0)), "kazanan yoksa el kapalı kalır"); }
                foreach (int i in Enumerable.Range(0, b.Count).Except(play)) Assert.IsFalse(On(TableBets.Cards(i, 0)), "oynamayana kart verilmez");
                if (won.Count > 0) { shown++; Assert.AreEqual(1, won.Select(Best).Distinct().Count()); foreach (int i in play.Except(won)) Assert.Less(Best(i), Best(won[0])); } else folded++;
                Run(Whole - TablePoker.Land);
            }
            Assert.Greater(shown, 20); Assert.Greater(folded, 5);
        }

        /// Kapalı dağıtılır, ortaya üç, bir ve bir kart açılır, eller en son açılır; sonuç o ana kadar söylenmez.
        [Test] public void The_board_opens_first_and_hands_last()
        {
            Table(); Fill(); b.Played(0, -9); b.Played(1, 9); int Board() => Enumerable.Range(0, TablePoker.OnBoard).Count(i => On(TablePoker.Board(i)));
            Run(TablePoker.Dealt); Assert.IsTrue(On(TableBets.Cards(0, 0)) && On(TableBets.Cards(1, 1))); Assert.AreEqual(0, Board());
            Run(TablePoker.Flop - TablePoker.Dealt + .2f); Assert.AreEqual(3, Board()); Run(.2f); Assert.AreEqual(4, Board()); Run(.35f); Assert.AreEqual(5, Board());
            Assert.IsFalse(Open(TableBets.Cards(0, 0))); Assert.IsFalse(b.Told(0)); Run(.4f); Assert.IsTrue(Open(TableBets.Cards(0, 0)) && Open(TableBets.Cards(1, 0))); Assert.IsTrue(b.Told(0));
        }

        /// Bahisler ortada toplanır; kaybedeninki kazanana gider, kazanan yoksa kasaya.
        [Test] public void The_pot_goes_to_the_winner()
        {
            Table(); Fill(); int a = b.Chips(0), c = b.Chips(1); b.Played(0, -9); b.Played(1, 9); Run(TablePoker.Land);
            for (int i = 0; i < 2; i++) Assert.Less(Flat(Bet(i) - b.Poker.Spot(i)), .01f, "bahis ortada");
            Run(TablePoker.Seconds - TablePoker.Land + .36f); var win = Part(TableBets.Stack(0)).localPosition; Assert.Less(Flat(Bet(0) - win), .06f); Assert.Less(Flat(Bet(1) - win), .06f, "kaybedenin bahsi kazanana");
            Run(1); Assert.AreEqual(Mathf.Min(a + 2, TableBets.Most), b.Chips(0)); Assert.AreEqual(c - 1, b.Chips(1));
            b.Played(1, 9); Run(TablePoker.Seconds + .36f); Assert.Less(Flat(Bet(1) - built.bank), .08f, "kazanan yoksa kasaya");
        }

        /// En küçükten en büyüğe her masada kart kartın, fiş kartın, bahis bahsin üstünde durmaz.
        [TestCase(1.8f, 1.2f)] [TestCase(2.2f, 1.8f)] [TestCase(2.6f, 1.4f)] [TestCase(3.4f, 1.2f)] [TestCase(4.4f, 1.8f)] public void Nothing_lies_on_top_of_anything(float len, float wid)
        {
            Table(len: len, wid: wid); Assert.GreaterOrEqual(b.Count, 3); const float chip = .064f;
            float Gap(Vector3 card, float yaw, Vector3 p) { var v = Quaternion.Euler(0, -yaw, 0) * (p - card); return new Vector2(Mathf.Max(0, Mathf.Abs(v.x) - .0375f), Mathf.Max(0, Mathf.Abs(v.z) - .055f)).magnitude; }
            var chips = new List<(string name, Vector3 at)>(); for (int i = 0; i < b.Count; i++) { chips.Add(("yığın " + i, Part(TableBets.Stack(i)).localPosition)); chips.Add(("bahis " + i, Bet(i))); chips.Add(("pot " + i, b.Poker.Spot(i))); }
            for (int i = 0; i < chips.Count; i++) for (int j = 0; j < i; j++) Assert.Greater(Flat(chips[i].at - chips[j].at), chip, $"{chips[i].name} ile {chips[j].name}");
            foreach (var (name, at) in chips)
            {
                for (int i = 0; i < TablePoker.OnBoard; i++) Assert.Greater(Gap(Part(TablePoker.Board(i)).localPosition, 0, at), .03f, name + " ortadaki kartta");
                for (int i = 0; i < b.Count; i++) for (int h = 0; h < 2; h++) Assert.Greater(Gap(Part(TableBets.Cards(i, h)).localPosition, built.seats[i].yaw, at), .03f, $"{name}, {i}. oyuncunun kartında");
                Assert.Greater(Gap(Part(TablePoker.Deck).localPosition, 0, at), .03f, name + " destede");
            }
        }

        /// Masa dağıtırken krupiyenin eli kartta, oyuncunun eli sürdüğü fiştedir; uzak karta erişim sınırında uzanır.
        [Test] public void Hands_are_on_the_cards_and_chips()
        {
            Table(); Fill(); for (int i = 0; i < b.Count; i++) b.Played(i, i % 2 == 0 ? -9 : 9); int nearHand = 0, farHand = 0, pushed = 0;
            var dealer = TableBets.Placed(built, built.seats.Find(s => s.kind == SeatKind.Dealer)).pos;
            for (float t = 0; t < TablePoker.Seconds; t += .02f)
            {
                var before = Enumerable.Range(0, b.Count).Select(Bet).ToList(); b.Step(.02f, taken); var hand = b.DealerHand;
                if (b.Poker.Hand is { } target)
                {
                    var to = new Vector2(target.x - dealer.x, target.z - dealer.z);
                    var reach = new Vector2(hand.x - dealer.x, hand.z - dealer.z);
                    Assert.LessOrEqual(reach.magnitude, HandReach.Standing + .001f, "krupiye eli erişim sınırını aşmaz");
                    if (to.magnitude <= HandReach.Standing) { Assert.Less(Flat(hand - target), .02f, "hedef erişim içindeyken el üstünde"); nearHand++; }
                    else
                    {
                        Assert.GreaterOrEqual(Flat(hand - dealer), HandReach.Standing * .9f, "uzak hedefte el erişim sınırında");
                        Assert.Greater(Vector2.Dot(reach.normalized, to.normalized), .999f, "el hedefin yönünde"); farHand++;
                    }
                }
                for (int i = 0; i < b.Count; i++) if ((Bet(i) - before[i]).magnitude > .004f && Flat(b.HandOf(i) - Bet(i)) < .02f) pushed++;
            }
            Assert.Greater(nearHand, 30, "krupiyenin eli yakın hedefte"); Assert.Greater(farHand, 30, "krupiyenin eli uzak hedefe uzanır"); Assert.Greater(pushed, 30, "oyuncuların eli");
        }

        /// Kalkanın kartı ve fişi masada kalmaz; masa boşalınca ortadaki kartlar da kalkar.
        [Test] public void An_empty_seat_has_nothing_in_front()
        {
            Table(); Fill(); b.Played(0, -9); b.Played(1, 9); Run(1.4f); taken[1] = false; Run(.1f); Assert.IsTrue(On(TableBets.Cards(1, 0)), "el sürüyor"); Run(Whole);
            Assert.IsFalse(On(TableBets.Cards(1, 0))); Assert.IsFalse(On(TableBets.Bet(1))); Assert.IsFalse(On(TableBets.Stack(1))); Assert.IsTrue(On(TablePoker.Board(0)));
            for (int i = 0; i < taken.Length; i++) taken[i] = false; Run(Whole);
            CollectionAssert.IsEmpty(root.transform.Cast<Transform>().Where(t => t.gameObject.activeSelf && t.name != TablePoker.Deck).Select(t => t.name));
        }

        [Test] public void A_paused_table_is_still() { Table(); Fill(); b.Played(0, -9); Run(.5f); var at = Part(TableBets.Cards(0, 0)).localPosition; for (int i = 0; i < 20; i++) b.Step(0, taken); Assert.AreEqual(at, Part(TableBets.Cards(0, 0)).localPosition); }

        /// Eski modlarda masa eskisi gibi: 5 kart ortada, 9 yığın, her koltukta iki kart ve bir yığın, hepsi sabit parçada; canlı parça yok.
        [Test] public void Old_modes_keep_the_old_table()
        {
            Game.Close(); bool menu = GameMode.OldMenu; GameMode.OldMenu = false; var old = World.I; var world = World.I = new GameObject("TestWorld").AddComponent<World>();
            try
            {
                world.data.room.w = 12; world.data.room.d = 10; world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
                var d = Catalog.Get("poker").NewData(); Assert.IsTrue(ItemShop.FindSpot(world, d)); var p = world.Add(d); Assert.IsNull(p.Bets); p.Hand();
                var parts = p.GetComponentsInChildren<Transform>(true).ToList(); Assert.IsFalse(parts.Any(t => TableBets.IsLive(t.name)));
                var still = parts.Single(t => t.name == TableBets.Still).GetComponent<MeshFilter>().sharedMesh; Assert.Greater(still.bounds.size.x, d.len * .5f, "kart ve fişler çevre boyunca"); Assert.Greater(still.vertexCount, 1000);
            }
            finally { Object.DestroyImmediate(world.gameObject); World.I = old; GameMode.OldMenu = menu; }
        }

        // ---------- çarkıfelek ----------
        /// Gövde eşyanın türünün adını taşır (PlacedItem). Aynı adlı bir parça olursa arayan onun yerine gövdeyi bulur: çark durup masa dönüyordu.
        [Test] public void No_part_is_called_like_its_item() { foreach (var d in Catalog.All) Assert.IsFalse(Catalog.Build(d.NewData()).partMeshes.Any(p => p.kind == d.key), d.key); }

        /// Salondaki gerçek eşya: el oynanınca çark döner, masa ve sandalyeler yerinde durur.
        [Test] public void The_wheel_turns_and_the_table_stays()
        {
            Game.Close(); bool menu = GameMode.OldMenu; GameMode.OldMenu = false; var old = World.I; var world = World.I = new GameObject("TestWorld").AddComponent<World>(); var g = Game.Open(Game.FindSystems());
            try
            {
                g.NewGame(); var d = Catalog.Get("fortune").NewData(); d.id = 7; var p = new GameObject("item").AddComponent<PlacedItem>(); p.transform.SetParent(world.transform); p.Set(d, Vector3.zero, Quaternion.identity, false);
                var model = p.transform.Find("Model"); var body = model.Find("fortune"); var wheel = model.Find(FortuneWheel.Part); Assert.IsNotNull(body); Assert.IsNotNull(wheel);
                var sits = new bool[p.Bets.Count]; sits[0] = true; p.Bets.Step(.1f, sits); p.Bets.Played(0, -9); float turned = 0, z = wheel.localEulerAngles.z;
                for (float t = 0; t < FortuneWheel.Land + .1f; t += .02f) { p.Bets.Step(.02f, sits); turned += Mathf.Abs(Mathf.DeltaAngle(z, wheel.localEulerAngles.z)); z = wheel.localEulerAngles.z; Assert.AreEqual(Quaternion.identity, body.localRotation, "masa dönmez"); }
                Assert.GreaterOrEqual(turned, 1079); Assert.IsTrue(p.Bets.Wheel.Lit);
            }
            finally { Game.Close(); Object.DestroyImmediate(world.gameObject); World.I = old; GameMode.OldMenu = menu; }
        }

        /// Oturan varken gelen her sonuç çarkı döndürür: en az üç tur, kazanan dilimde durur, ışığı yanar. Aynı dilim arka arkaya gelmez.
        [TestCase(1.4f)] [TestCase(2.8f)] public void The_wheel_spins_on_every_hand(float len)
        {
            Table("fortune", len); Fill(); var wheel = Part(FortuneWheel.Part); int last = -1;
            for (int hand = 0; hand < 30; hand++)
            {
                b.Played(hand % b.Count, hand % 3 == 0 ? -9 : 9); float turned = 0, z = wheel.localEulerAngles.z;
                for (float t = 0; t < FortuneWheel.Land + .1f; t += .02f) { b.Step(.02f, taken); turned += Mathf.Abs(Mathf.DeltaAngle(z, wheel.localEulerAngles.z)); z = wheel.localEulerAngles.z; }
                Assert.GreaterOrEqual(turned, 1079); Assert.IsTrue(b.Wheel.Lit); Assert.IsTrue(On(FortuneWheel.SliceGlow)); Assert.AreNotEqual(last, b.Wheel.Slice); last = b.Wheel.Slice;
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(z, FortuneWheel.AngleOf(last))), .1f); Run(FortuneWheel.Seconds + FortuneWheel.Rest - FortuneWheel.Land);
            }
        }
    }
}
