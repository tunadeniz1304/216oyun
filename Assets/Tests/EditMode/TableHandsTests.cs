using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Masada görünen sonuç gerçek sonuçtur, elleri de insanlar oynatır (#557): ruletin rengi, blackjack'in toplamı, fişe ve karta uzanan kol, makinenin ekranı.
    public class TableHandsTests
    {
        GameObject root; TableBets b; RouletteBall ball; Built built; bool[] taken; World old;

        [SetUp] public void Up() => old = World.I;
        [TearDown] public void Down() { if (root) Object.DestroyImmediate(root); if (World.I && World.I != old) Object.DestroyImmediate(World.I.gameObject); World.I = old; Game.Close(); }

        void Table(string type, float len = 0, float wid = 0, int seed = 3)
        {
            var d = Catalog.Get(type).NewData(); if (len > 0) d.len = len; if (wid > 0) d.wid = wid; d.seats = 12;
            if (root) Object.DestroyImmediate(root); built = Catalog.Build(d); root = new GameObject(type);
            foreach (var p in built.partMeshes) { var g = new GameObject(p.kind); g.transform.SetParent(root.transform, false); g.transform.localPosition = p.pos; g.AddComponent<MeshFilter>().sharedMesh = p.mesh; }
            ball = Part("wheel") ? new RouletteBall(Part("wheel"), Part("ball"), seed) : null; b = TableBets.Of(root.transform, built, seed, ball); taken = new bool[b.Count];
        }
        Transform Part(string name) => root.transform.Find(name);
        void Run(float seconds, float dt = .02f) { for (float t = 0; t < seconds; t += dt) Step(dt); }
        void Step(float dt) { ball?.Step(dt, true); b.Step(dt, taken); }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        /// Bahsin altındaki sayı.
        int Under(Vector3 p) => Enumerable.Range(0, 37).OrderBy(n => (TableBets.Number(built.layout, n) - new Vector2(p.x, p.z)).sqrMagnitude).First();

        // ---------- rulet ----------
        [Test] public void The_pocket_has_the_colour_of_the_model()
        {
            var w = Catalog.Build(Catalog.Get("roulette").NewData()).partMeshes.Find(p => p.kind == "wheel").mesh; var v = w.vertices; var uv = w.uv;
            Vector2 red = Palette.UV(Pal.WheelRed), black = Palette.UV(Pal.WheelBlack), green = Palette.UV(Pal.FeltGreen); int seen = 0;
            for (int i = 0; i < v.Length; i++)
            {
                var c = (uv[i] - red).sqrMagnitude < 1e-8f ? RouletteBall.Colour.Red : (uv[i] - black).sqrMagnitude < 1e-8f ? RouletteBall.Colour.Black : (uv[i] - green).sqrMagnitude < 1e-8f ? RouletteBall.Colour.Green : (RouletteBall.Colour?)null;
                if (c == null) continue;
                float a = Mathf.Repeat(Mathf.Atan2(v[i].x, v[i].z) * Mathf.Rad2Deg, 360); int near = Mathf.RoundToInt(a / 10); seen++; // köşe iki gözün arasındadır
                Assert.IsTrue(RouletteBall.ColourOf(near % 36) == c || RouletteBall.ColourOf((near + 35) % 36) == c, $"{a}: {c}");
            }
            Assert.Greater(seen, 100);
        }

        /// Kazananın bahsi topun düştüğü renkte, kaybedeninki değil; bahisler üst üste gelmez.
        [TestCase(2.2f, 1.1f)] [TestCase(2.8f, 1.3f)] [TestCase(4.4f, 1.8f)] public void The_ball_lands_on_the_winners_colour(float len, float wid)
        {
            Table("roulette", len, wid); var pick = new System.Random(4); for (int i = 0; i < taken.Length; i++) taken[i] = true; Run(.1f); var came = new HashSet<RouletteBall.Colour>();
            for (int hand = 0; hand < 120; hand++)
            {
                var play = Enumerable.Range(0, b.Count).Where(_ => pick.Next(3) > 0).ToList(); if (play.Count == 0) continue; ball.Throw(pick.Next(36));
                foreach (int i in play) b.Played(i, pick.Next(hand % 4 == 0 ? 1 : 3) == 0 ? 9 : -9); Run(RouletteBall.Seconds - .1f); Assert.IsTrue(ball.Spinning);
                var colour = RouletteBall.ColourOf(ball.Number); came.Add(colour);
                foreach (int i in play)
                {
                    Assert.IsTrue(b.InHand(i)); var at = Part(TableBets.Bet(i)).localPosition; Assert.AreEqual(b.Won(i), TableBets.ColourOf(Under(at)) == colour, $"{colour}, {Under(at)}");
                    foreach (int j in play) if (j < i) Assert.Greater(Flat(at - Part(TableBets.Bet(j)).localPosition), .06f, "bahisler üst üste");
                }
                foreach (int i in Enumerable.Range(0, b.Count).Except(play)) Assert.IsFalse(b.InHand(i), "oynamayanın bahsi örtüde değil");
                Run(RouletteBall.Rest + .2f);
            }
            Assert.AreEqual(3, came.Count);
        }

        [Test] public void A_late_result_waits_for_the_next_ball()
        {
            Table("roulette"); taken[0] = taken[1] = true; Run(.1f); ball.Throw(3); b.Played(0, 5); Run(2.5f); int n = b.Chips(1); b.Played(1, -9); Run(.4f); Assert.IsFalse(b.InHand(1)); Assert.IsFalse(b.Told(1));
            Run(1.2f); Assert.AreEqual(n, b.Chips(1)); Assert.IsFalse(b.Told(1)); Run(RouletteBall.Seconds + 1.5f); Assert.AreEqual(n + 2, b.Chips(1), "top kendiliğinden yeniden atılır"); Assert.IsTrue(b.Told(1));
        }

        [Test] public void The_ball_leaves_from_the_dealers_hand()
        {
            Table("roulette"); taken[0] = true; Run(2); ball.Throw(3); b.Played(0, 5); Assert.IsNotNull(ball.Hand); Run(RouletteBall.Grab - .01f);
            Assert.Less(Flat(b.DealerHand - Part("ball").localPosition), .07f, "top elinde"); var dealer = TableBets.Placed(built, built.seats.Find(s => s.kind == SeatKind.Dealer)).pos; Assert.LessOrEqual(Flat(b.DealerHand - dealer), HandReach.Standing + .001f);
            Run(.5f); Assert.IsNull(ball.Hand); Assert.Greater(Flat(b.DealerHand - Part("ball").localPosition), .1f);
        }

        // ---------- blackjack ----------
        /// Görünen kartların yüzü, modelinden.
        int Shown(string name) { var m = Part(name).GetComponent<MeshFilter>().sharedMesh; return Enumerable.Range(0, TableCards.Faces).First(f => built.partMeshes.Find(p => p.kind == TableCards.Face(f)).mesh == m); }
        int Sum(string a, string c) => TableCards.Total(Shown(a), Shown(c));

        [Test] public void Cards_add_up_to_the_real_result()
        {
            Table("blackjack"); var pick = new System.Random(6); for (int i = 0; i < taken.Length; i++) taken[i] = true; Run(.1f); var sums = new HashSet<int>();
            for (int hand = 0; hand < 150; hand++)
            {
                var gain = Enumerable.Range(0, b.Count).ToDictionary(i => i, _ => (pick.Next(4) - 1) * 10); var play = gain.Keys.Where(_ => pick.Next(4) > 0).ToList(); if (play.Count == 0) continue;
                foreach (int i in play) b.Played(i, gain[i]); Run(TableCards.Land + .05f); Assert.IsTrue(b.Deal.Landed);
                int dealer = Sum(TableBets.Dealer + 0, TableBets.Dealer + 1); sums.Add(dealer); Assert.AreEqual(dealer, b.Deal.DealerSum);
                foreach (int i in play)
                {
                    int sum = Sum(TableBets.Cards(i, 0), TableBets.Cards(i, 1)); Assert.AreEqual(sum, b.Deal.Sum(i)); Assert.LessOrEqual(sum, 21);
                    Assert.AreEqual(System.Math.Sign(-gain[i]), System.Math.Sign(sum - dealer), $"{sum} ile {dealer}, kasanın kazancı {gain[i]}"); Assert.AreEqual(sum > dealer, b.Won(i));
                }
                Run(TableCards.Seconds + TableCards.Rest);
            }
            CollectionAssert.AreEquivalent(new[] { 17, 18, 20 }, sums);
        }

        [Test] public void The_dealers_second_card_is_opened_last()
        {
            Table("blackjack"); taken[0] = taken[1] = true; Run(.1f); b.Played(0, 5); b.Played(1, -5); Run(TableCards.Dealt - .05f);
            Assert.Less((Part(TableBets.Dealer + 1).localRotation * Vector3.up).y, -.9f, "kapalı"); Assert.IsFalse(b.Told(0)); Assert.Greater((Part(TableBets.Cards(0, 1)).localRotation * Vector3.up).y, .9f);
            Run(TableCards.Land - TableCards.Dealt + .1f); Assert.Greater((Part(TableBets.Dealer + 1).localRotation * Vector3.up).y, .999f); Assert.IsTrue(b.Told(0));
        }

        /// #771: gerçek krupiye videosundaki gibi: kart gider, el üstünde durur, boş döner.
        [Test] public void Dealer_carries_the_card_rests_on_it_and_goes_back_empty()
        {
            Table("blackjack"); taken[0] = taken[1] = true; Run(.1f); b.Played(0, 5); b.Played(1, -5);
            float one = (TableCards.Dealt - TableCards.Sweep) / 6;
            while (b.Deal == null || b.Deal.Time > 1e6f || b.Deal.Time < TableCards.Sweep + one * (TableCards.Carry + TableCards.Press) - .01f) Run(.005f);
            var card = Part(TableBets.Cards(0, 0)); var spot = card.localPosition;
            Assert.Greater((card.localRotation * Vector3.up).y, .99f, "yerine varan kart açıktır");
            Assert.Less(Flat(b.Deal.Hand.Value - spot), .01f, "el kartın üstünde");
            while (b.Deal.Time < TableCards.Sweep + one * .97f) Run(.005f);
            Assert.AreEqual(0, (card.localPosition - spot).magnitude, .001f, "kart yerinde kalır");
            Assert.Greater(Flat(b.Deal.Hand.Value - spot), .1f, "el kutuya döndü");
        }

        // ---------- eller ----------
        /// Fiş elden ele kendi kendine gitmez: yakında el fişin üstündedir, uzaktaki hedefe erişim sınırında uzanır.
        [TestCase("hilo")] [TestCase("barbut")] [TestCase("roulette")] [TestCase("blackjack")] public void The_hand_is_on_the_chips_it_moves(string type)
        {
            Table(type); for (int i = 0; i < taken.Length; i++) taken[i] = true; Run(.1f); int moved = 0, dealt = 0, aimed = 0; var dealer = TableBets.Placed(built, built.seats.Find(s => s.kind == SeatKind.Dealer)).pos;
            for (int hand = 0; hand < 6; hand++)
            {
                for (int i = 0; i < b.Count; i++) b.Played(i, (i + hand) % 2 == 0 ? 9 : -9);
                for (float t = 0; t < 4.6f; t += .02f)
                {
                    var before = Enumerable.Range(0, b.Count).Select(i => Part(TableBets.Bet(i)).localPosition).ToList(); Step(.02f);
                    Assert.LessOrEqual(Flat(b.DealerHand - dealer), HandReach.Standing + .001f); if (Flat(b.DealerHand - dealer) > .45f) dealt++;
                    for (int i = 0; i < b.Count; i++)
                    {
                        var seat = built.seats[i].pos; var at = Part(TableBets.Bet(i)).localPosition; var palm = b.HandOf(i); Assert.LessOrEqual(Flat(palm - seat), HandReach.Sitting + .001f, "kolundan uzağa uzanmaz");
                        if (!Part(TableBets.Bet(i)).gameObject.activeSelf || (at - before[i]).magnitude < .004f) continue;
                        var off = new Vector2(at.x - seat.x, at.z - seat.z);
                        var reach = new Vector2(palm.x - seat.x, palm.z - seat.z);
                        if (off.magnitude > HandReach.Sitting + .01f && Flat(palm - HandReach.Near(seat, at, HandReach.Sitting)) < .01f && !(type == "barbut" && b.InHand(i)))
                        {
                            Assert.AreEqual(HandReach.Sitting, reach.magnitude, .002f, "uzak hedefte el erişim sınırında");
                            Assert.Greater(Vector2.Dot(reach.normalized, off.normalized), .999f, "avuç hedefin yönünde"); aimed++;
                        }
                        if (Flat(at - seat) > HandReach.Sitting) continue;
                        if (!b.InHand(i) && !b.Won(i) && Flat(at - built.partMeshes.Find(p => p.kind == TableBets.Bet(i)).pos) > .08f) continue; // kasaya giden fişi krupiye çeker
                        if (type == "barbut" && b.InHand(i)) continue; // atanın eli zardadır
                        if (Flat(palm - at) < .02f) moved++;
                    }
                }
            }
            Assert.Greater(moved, 30, "oyuncunun eli"); Assert.Greater(dealt, 30, "krupiyenin eli");
            // Blackjack masası sığdır: bütün bahisler oturanın erişimi içindedir, uzak hedef sayacı 0 kalabilir.
            if (type != "blackjack") Assert.Greater(aimed, 30, "uzak hedefe erişim sınırında uzanma");
        }

        static Agent Dealer()
        {
            World.I = new GameObject("TestWorld").AddComponent<World>(); World.I.data = new LayoutData();
            var a = new GameObject("Dealer").AddComponent<Agent>(); a.transform.SetParent(World.I.transform); a.Init(Role.Dealer, Vector2.zero, true); a.transform.localScale = Vector3.one; return a;
        }

        /// Gerçek gövde: yakın hedefe kol 5 cm içinde varır; söylenmeyince eski pozuna döner.
        [TestCase(0, .36f)] [TestCase(-.3f, .3f)] [TestCase(.25f, .42f)] public void The_arm_really_gets_there(float x, float z)
        {
            var a = Dealer();
            a.body.act = Act.Idle; var arm = a.transform.Find("Rig/Hips/Torso/ShR"); a.body.PoseAt(0); var rest = arm.localRotation;
            var p = new Vector3(x, .72f, z); HandReach h = null; for (int i = 0; i < 20; i++) { a.body.PoseAt(0); h = HandReach.To(a, a.transform.TransformPoint(p)); h.Step(.05f); }
            Assert.Less((h.Palm - a.transform.TransformPoint(p)).magnitude, .05f, $"avuç {a.transform.InverseTransformPoint(h.Palm)}");
            for (int i = 0; i < 10 && h.enabled; i++) { a.body.PoseAt(0); h.Step(.05f); }
            Assert.IsFalse(h.enabled); a.body.PoseAt(0); Assert.Less(Quaternion.Angle(rest, arm.localRotation), .1f); Assert.AreEqual(1, arm.localScale.x, .001f);
        }

        /// Uzak hedefe kol erişim sınırında, hedefin yönünde uzanır; gövde masanın kenarında kalır.
        [TestCase(0, .58f)] [TestCase(0, 1.15f)] public void The_arm_stops_toward_a_far_target_at_its_reach(float x, float z)
        {
            var a = Dealer(); a.body.act = Act.Idle;
            var hips = a.transform.Find("Rig/Hips"); var torso = hips.Find("Torso"); var arm = torso.Find("ShR"); var elbow = arm.Find("ElR"); var uarm = arm.Find("uarm"); var farm = elbow.Find("farm");
            a.body.PoseAt(0); var restHips = hips.localPosition; float restZ = hips.localPosition.z, restX = hips.localPosition.x, restArmX = arm.localScale.x, uarmBaseY = uarm.localScale.y;
            var target = a.transform.TransformPoint(new Vector3(x, .72f, z)); HandReach h = null;
            float upperBase = elbow.localPosition.magnitude;
            for (int i = 0; i < 20; i++) { a.body.PoseAt(0); h = HandReach.To(a, target); h.Step(.05f); }
            var to = target - arm.position; var palm = h.Palm - arm.position;
            Assert.Greater(Vector3.Dot(to.normalized, palm.normalized), .98f, "avuç hedefin yönünde");
            float reach = (upperBase + .16f) * a.transform.lossyScale.y;
            Assert.Greater(palm.magnitude, reach * 1.15f, "kol sonuna kadar uzanır");
            Assert.LessOrEqual(palm.magnitude, reach * 1.18f + .01f, "kol en çok 1.18 kat uzar");
            Assert.LessOrEqual(hips.localPosition.z - restZ, .07f + .001f, "kalça öne en çok .07 m kayar");
            Assert.LessOrEqual(Mathf.Abs(hips.localPosition.x - restX), .12f + .001f, "kalça yana en çok .12 m kayar");
            Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(0, torso.localEulerAngles.x)), 24.5f, "eğilme en çok 24 derece");
            Assert.AreEqual(restArmX, arm.localScale.x, .001f, "omuz büyümez"); Assert.AreEqual(uarmBaseY * 1.18f, uarm.localScale.y, .01f, "kol 1.18 kat uzar");
            Assert.Greater(hips.localPosition.z, restZ, "gövde hedefe doğru hafifçe öne gelir");
            for (int i = 0; i < 10 && h.enabled; i++) { a.body.PoseAt(0); h.Step(.05f); }
            Assert.IsFalse(h.enabled); a.body.PoseAt(0); Assert.AreEqual(restHips, hips.localPosition); Assert.AreEqual(1, arm.localScale.x, .001f);
        }

        /// Hazır çizilmiş krupiye 1.15 m uzaktaki hedefe uzanırken kalça kenarda kalır, omuz büyümez, eğilme 25 dereceyi geçmez.
        [Test] public void Drawn_dealer_reaches_a_far_target_without_growing_or_leaving_the_edge()
        {
            Game.Open(); PersonCast.Off = false;
            var a = Dealer(); a.body.act = Act.Idle;
            var hips = a.transform.Find("Rig/Hips"); var torso = hips.Find("Torso"); var arm = torso.Find("ShR"); var elbow = arm.Find("ElR");
            Assert.IsNull(arm.Find("uarm"), "hazır çizilmiş kişide parça kol yok");
            a.body.PoseAt(0); float restZ = hips.localPosition.z;
            var target = a.transform.TransformPoint(new Vector3(0, .72f, 1.15f)); HandReach h = null; float lean = 0;
            for (int i = 0; i < 20; i++)
            {
                a.body.PoseAt(0); h = HandReach.To(a, target); h.Step(.05f);
                lean = Mathf.Max(lean, Mathf.Abs(Mathf.DeltaAngle(0, torso.localEulerAngles.x)));
            }
            var to = target - arm.position; var palm = h.Palm - arm.position;
            Assert.Greater((h.Palm - target).magnitude, .3f, "hedef kolun erişimi dışında");
            Assert.Greater(Vector3.Dot(to.normalized, palm.normalized), .95f, "avuç hedefin yönünde");
            float reach = (elbow.localPosition.magnitude + .16f) * a.transform.lossyScale.y;
            Assert.AreEqual(reach, palm.magnitude, .02f, "kol gerçek eklem boyuyla sonuna kadar uzanır, esnemez");
            Assert.LessOrEqual(hips.localPosition.z - restZ, .08f, "kalça kenarda kalır");
            Assert.LessOrEqual(hips.localPosition.z - restZ, .07f + .001f, "kalça öne en çok .07 m kayar");
            Assert.AreEqual(1f, arm.localScale.x, .001f, "omuz ölçeği 1 kalır"); Assert.AreEqual(1f, arm.localScale.y, .001f, "omuz ölçeği 1 kalır");
            Assert.LessOrEqual(lean, 24.5f, "eğilme en çok 24 derece");
        }

        [Test] public void A_paused_night_freezes_the_arm()
        {
            var a = Dealer(); a.body.PoseAt(0);
            var h = HandReach.To(a, a.transform.TransformPoint(new Vector3(0, .7f, .4f))); h.Step(.2f); var palm = h.Palm; for (int i = 0; i < 10; i++) h.Step(0); Assert.AreEqual(palm, h.Palm);
        }

        // ---------- makineler ----------
        static MachineScreen Screen(string type) { var g = new GameObject("screen", typeof(MeshFilter)); g.AddComponent<MachineScreen>().type = type; return g.GetComponent<MachineScreen>(); }

        /// Ekran sonucu gösterince belli olur, sabit bir sürede değil.
        [Test] public void Each_machine_tells_the_result_when_its_screen_ends()
        {
            var dice = new System.Random(2); var ends = new HashSet<float>();
            foreach (var type in new[] { "slot", "rocket", "mines", "videopoker", "rocket", "mines" })
            {
                var round = type == "slot" ? MachineGames.Reels(9, dice) : Machines.Sample(Catalog.Get(type).NewData(), true, dice);
                var s = Screen(type); try
                {
                    Assert.IsTrue(s.Told, "boş ekran"); s.Play(round); float t = 0; while (!s.Told && t < 6) { s.Step(.02f); t += .02f; }
                    Assert.AreEqual(ScreenArt.End(round), t, .03f, type); ends.Add(ScreenArt.End(round));
                }
                finally { Object.DestroyImmediate(s.gameObject); }
            }
            Assert.Greater(ends.Count, 2, "süreler farklı");
        }

        [Test] public void A_big_win_in_the_queue_is_waited_for()
        {
            var s = Screen("slot"); try
            {
                var dice = new System.Random(2); var small = MachineGames.Reels(0, dice); var big = MachineGames.Reels(9, dice); s.Play(small); s.Step(.2f); s.Play(big); s.Step(ScreenArt.End(small)); Assert.IsFalse(s.Told, "önceki elin sonucu");
                float t = 0; while (!s.Told && t < 6) { s.Step(.02f); t += .02f; } Assert.AreSame(big, s.Round); Assert.Less(t, HallCheer.Latest);
            }
            finally { Object.DestroyImmediate(s.gameObject); }
        }
    }
}
