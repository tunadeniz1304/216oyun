using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Masa el teması erişimi, Çarkıfelek gerçek sonucu ve çay ocağı görünür servisi (#608).
    public class TableReachFortuneTeaTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI;
        GameObject root; TableBets bets; RouletteBall ball; Built built; bool[] taken;

        [SetUp]
        public void Up()
        {
            Game.Close(); GameMode.OldMenu = false;
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
        }

        [TearDown]
        public void Down()
        {
            if (root) Object.DestroyImmediate(root);
            Game.Close(); StaffFloor.DropErrands();
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
            world = null; crowd = null; root = null;
        }

        void MakeScene()
        {
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
        }

        void Table(string type, float len = 0, float wid = 0, int seed = 5)
        {
            var d = Catalog.Get(type).NewData();
            if (len > 0) d.len = len;
            if (wid > 0) d.wid = wid;
            d.seats = 12;
            if (root) Object.DestroyImmediate(root);
            built = Catalog.Build(d);
            root = new GameObject(type);
            foreach (var p in built.partMeshes)
            {
                if (p.kind == TableBets.Still) continue;
                var g = new GameObject(p.kind);
                g.transform.SetParent(root.transform, false);
                g.transform.localPosition = p.pos;
                g.AddComponent<MeshFilter>().sharedMesh = p.mesh;
            }
            ball = Part("wheel") ? new RouletteBall(Part("wheel"), Part("ball"), seed) : null;
            bets = TableBets.Of(root.transform, built, seed, ball);
            taken = new bool[bets.Count];
        }

        Transform Part(string name) => root.transform.Find(name);
        void Step(float dt) { ball?.Step(dt, true); bets.Step(dt, taken); }
        void Run(float seconds, float dt = .02f) { for (float t = 0; t < seconds; t += dt) Step(dt); }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // ---------- 1. El teması ve erişim ----------

        [TestCase(0f, .68f, .36f, false)]
        [TestCase(-.3f, .70f, .30f, false)]
        [TestCase(0f, .70f, .40f, true)]
        public void HandReach_palm_really_reaches_near_table_targets_and_resets(float x, float y, float z, bool seated)
        {
            MakeScene();
            world.data = new LayoutData();
            var a = new GameObject("Person").AddComponent<Agent>();
            a.transform.SetParent(world.transform);
            a.Init(seated ? Role.Guest : Role.Dealer, Vector2.zero, true);
            a.transform.localScale = Vector3.one;
            a.body.seated = seated;
            a.body.act = seated ? Act.PlayTable : Act.Deal;
            a.body.PoseAt(0);

            var arm = a.transform.Find("Rig/Hips/Torso/ShR");
            var uarm = arm.Find("uarm");
            var elbow = arm.Find("ElR");
            var elbowBase = elbow.localPosition;
            var uarmBase = uarm.localScale;
            var worldTarget = a.transform.TransformPoint(new Vector3(x, y, z));

            HandReach h = null;
            for (int i = 0; i < 25; i++)
            {
                a.body.PoseAt(0);
                h = HandReach.To(a, worldTarget);
                h.Step(.04f);
            }
            Assert.Less((h.Palm - worldTarget).magnitude, .05f, $"avuç hedefe ulaşmalı: {a.transform.InverseTransformPoint(h.Palm)}");
            Assert.AreEqual(uarmBase.x, uarm.localScale.x, .001f, "kol kalınlaşmadan uzamalı");

            for (int i = 0; i < 15 && h.enabled; i++) { a.body.PoseAt(0); h.Step(.04f); }
            Assert.IsFalse(h.enabled, "bırakılınca kapanmalı");
            Assert.AreEqual(1f, arm.localScale.x, .001f);
            Assert.AreEqual(elbowBase, elbow.localPosition);
            Assert.AreEqual(uarmBase, uarm.localScale);
        }

        [TestCase(0f, .68f, 1.15f, false)]
        [TestCase(.80f, .68f, .88f, false)]
        [TestCase(0f, .70f, 1.05f, true)]
        public void HandReach_palm_stops_toward_far_table_targets_at_its_reach(float x, float y, float z, bool seated)
        {
            MakeScene();
            world.data = new LayoutData();
            var a = new GameObject("Person").AddComponent<Agent>();
            a.transform.SetParent(world.transform);
            a.Init(seated ? Role.Guest : Role.Dealer, Vector2.zero, true);
            a.transform.localScale = Vector3.one;
            a.body.seated = seated;
            a.body.act = seated ? Act.PlayTable : Act.Deal;
            a.body.PoseAt(0);

            var hips = a.transform.Find("Rig/Hips");
            var torso = hips.Find("Torso");
            var arm = torso.Find("ShR");
            var uarm = arm.Find("uarm");
            var elbow = arm.Find("ElR");
            var elbowBase = elbow.localPosition;
            var uarmBase = uarm.localScale;
            float restX = hips.localPosition.x, restZ = hips.localPosition.z, maxX = 0, maxZ = 0, maxLean = 0;
            var worldTarget = a.transform.TransformPoint(new Vector3(x, y, z));

            HandReach h = null;
            for (int i = 0; i < 25; i++)
            {
                a.body.PoseAt(0);
                h = HandReach.To(a, worldTarget);
                h.Step(.04f);
                maxX = Mathf.Max(maxX, Mathf.Abs(hips.localPosition.x - restX));
                maxZ = Mathf.Max(maxZ, hips.localPosition.z - restZ);
                maxLean = Mathf.Max(maxLean, Mathf.Abs(Mathf.DeltaAngle(0, torso.localEulerAngles.x)));
            }
            var palm = a.transform.InverseTransformPoint(h.Palm);
            var dir = new Vector2(palm.x, palm.z); var want = new Vector2(x, z);
            Assert.Greater((h.Palm - worldTarget).magnitude, .2f, "uzak hedefe el uzanamaz");
            Assert.Greater(Vector2.Dot(dir.normalized, want.normalized), .95f, "avuç hedefin yönünde, erişim sınırında durur");
            Assert.AreEqual(1.18f, uarm.localScale.y / uarmBase.y, .01f, "kol en çok 1.18 kat uzar");
            Assert.AreEqual(uarmBase.x, uarm.localScale.x, .001f, "kol esnerken kalınlaşmaz");
            Assert.LessOrEqual(maxZ, (seated ? .05f : .07f) + .001f, "kalça öne en çok kayar");
            Assert.LessOrEqual(maxX, .12f + .001f, "kalça yana en çok .12 m kayar");
            Assert.LessOrEqual(maxLean, (seated ? 18f : 24f) + .5f, "eğilme sınırı");

            for (int i = 0; i < 15 && h.enabled; i++) { a.body.PoseAt(0); h.Step(.04f); }
            Assert.IsFalse(h.enabled, "bırakılınca kapanmalı");
            Assert.AreEqual(1f, arm.localScale.x, .001f);
            Assert.AreEqual(elbowBase, elbow.localPosition);
            Assert.AreEqual(uarmBase, uarm.localScale);
        }

        [Test]
        public void Drawn_hand_reach_elbow_points_out_and_slightly_up()
        {
            MakeScene(); Make.Map(); world.data = new LayoutData();
            var a = new GameObject("Dealer").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
            a.Init(Role.Dealer, Vector2.zero, true); a.transform.localScale = Vector3.one; a.body.act = Act.Idle; a.body.PoseAt(0f);
            var shoulder = a.transform.Find("Rig/Hips/Torso/ShR"); var elbow = shoulder.Find("ElR");
            var target = shoulder.position + a.transform.forward * .5f + Vector3.up * .02f;
            HandReach h = null;
            for (int i = 0; i < 25; i++) { a.body.PoseAt(0f); h = HandReach.To(a, target); h.Step(.05f); }
            Vector3 palm = h.Palm, sh = shoulder.position, el = elbow.position, line = palm - sh;
            float k = Vector3.Dot(el - sh, line) / line.sqrMagnitude; Vector3 off = el - (sh + line * k);
            // Ajan 90 derece dönük doğar: dış ve yukarı yön gövdenin kendi eksenlerinden okunur.
            Assert.Greater(Vector3.Dot(off, a.transform.right), .004f, "dirsek dışa bakar");
            Assert.Greater(Vector3.Dot(off, a.transform.up), .002f, "dirsek hafif yukarı bakar");
        }

        [Test]
        public void Blackjack_dealer_hand_reaches_shoe_and_stops_toward_far_cards_at_reach_limit()
        {
            Table("blackjack");
            for (int i = 0; i < taken.Length; i++) taken[i] = true;
            Run(.1f);
            for (int i = 0; i < taken.Length; i++) bets.Played(i, i % 2 == 0 ? -10 : 10);
            var dealer = TableBets.Placed(built, built.seats.Find(s => s.kind == SeatKind.Dealer)).pos;
            var shoePoint = HandReach.Near(dealer, built.shoe, HandReach.Standing * .92f);
            Assert.LessOrEqual(Flat(shoePoint - dealer), HandReach.Standing + .001f, "kart kutusu elin yetiştiği yere gelir");

            float closestToShoe = float.MaxValue, closestToShoePoint = float.MaxValue;
            int capped = 0;
            for (float t = 0; t < TableCards.Land; t += .02f)
            {
                Step(.02f);
                var hand = bets.DealerHand;
                Assert.LessOrEqual(Flat(hand - dealer), HandReach.Standing + .001f, "krupiye eli erişim sınırını aşmaz");
                if (bets.Deal.Hand is { } target)
                {
                    Assert.Less(Flat(hand - HandReach.Near(dealer, target, HandReach.Standing)), .002f, "el hedefe yönelir, sınırda durur");
                    if (Flat(target - dealer) > HandReach.Standing + .02f)
                    {
                        Assert.AreEqual(HandReach.Standing, Flat(hand - dealer), .002f, "uzak hedefte erişim sınırında");
                        Assert.Greater(Flat(hand - target), .01f, "kart elden uzakta, kendisi kayar"); capped++;
                    }
                }
                closestToShoe = Mathf.Min(closestToShoe, Flat(hand - built.shoe));
                closestToShoePoint = Mathf.Min(closestToShoePoint, Flat(hand - shoePoint));
            }
            Assert.Less(closestToShoePoint, .03f, "krupiyenin eli kart kutusunun el noktasını tutar");
            Assert.Less(closestToShoe, Flat(built.shoe - dealer) - HandReach.Standing * .92f + .03f, "el gerçek kutuya değil, eriştiği el noktasına varır");
            Assert.Greater(capped, 10, "uzak kartlarda el sınırda kalır, kart kayarak gider");
        }

        [Test]
        public void HiLo_dealer_hand_reaches_toward_opened_card_at_reach_limit()
        {
            Table("hilo");
            taken[0] = true; Run(.1f);
            bets.Played(0, -10);
            Run(TableThrow.Land - .04f);
            var card = Part(TableThrow.Card(bets.Toss.Number));
            Assert.IsTrue(card.gameObject.activeSelf);
            var dealer = TableBets.Placed(built, built.seats.Find(s => s.kind == SeatKind.Dealer)).pos;
            var hand = bets.DealerHand;
            Assert.Greater(Flat(card.localPosition - dealer), HandReach.Standing + .02f, "Hi-Lo kartı elin erişimi dışında");
            Assert.Less(Flat(hand - HandReach.Near(dealer, card.localPosition, HandReach.Standing)), .002f, "Hi-Lo krupiye eli açılan karta yönelir");
            Assert.AreEqual(HandReach.Standing, Flat(hand - dealer), .002f, "el erişim sınırında durur");
        }

        [Test]
        public void Roulette_player_hand_reaches_numbers_and_dealer_tracks_ball_from_pocket()
        {
            Table("roulette");
            for (int i = 0; i < taken.Length; i++) taken[i] = true;
            Run(.1f);
            // Eski gözde duran topun yerinden alınıp atış kenarına götürülmesini izle.
            ball.Throw(18);
            for (int i = 0; i < bets.Count; i++) bets.Played(i, i % 2 == 0 ? -10 : 10);

            var dealer = TableBets.Placed(built, built.seats.Find(s => s.kind == SeatKind.Dealer)).pos;
            float maxBallGap = 0f, maxBetGap = 0f;
            int ballSamples = 0, betSamples = 0, nearBetSamples = 0, farBetSamples = 0;
            float elapsed = 0f;
            for (int step = 0; step < 24; step++)
            {
                Step(.02f);
                elapsed += .02f;
                if (elapsed < RouletteBall.Grab - .01f)
                {
                    var ballPos = Part("ball").localPosition; var hand = bets.DealerHand;
                    maxBallGap = Mathf.Max(maxBallGap, Flat(hand - HandReach.Near(dealer, ballPos, HandReach.Standing)));
                    if (Flat(ballPos - dealer) > HandReach.Standing + .02f) Assert.AreEqual(HandReach.Standing, Flat(hand - dealer), .002f, "top erişimin dışında: el sınırda");
                    ballSamples++;
                }
                // Bahis örtüye sürülürken (push < 0.5 sn) oyuncuların elleri fişe gider; uzakta erişim sınırında durur.
                if (elapsed >= .10f && elapsed < .48f)
                {
                    for (int i = 0; i < bets.Count; i++)
                    {
                        if (!bets.InHand(i)) continue;
                        var seat = built.seats[i].pos; var betPos = Part(TableBets.Bet(i)).localPosition; var hand = bets.HandOf(i);
                        Assert.Less(Flat(hand - HandReach.Near(seat, betPos, HandReach.Sitting)), .002f, "el fişe yönelir, erişim sınırında durur");
                        if (Flat(betPos - seat) > HandReach.Sitting + .01f)
                        {
                            Assert.AreEqual(HandReach.Sitting, Flat(hand - seat), .002f, "uzak fişte el erişim sınırında");
                            Assert.Greater(Vector2.Dot(new Vector2(hand.x - seat.x, hand.z - seat.z).normalized, new Vector2(betPos.x - seat.x, betPos.z - seat.z).normalized), .999f, "avuç fişin yönünde");
                            farBetSamples++;
                        }
                        else { maxBetGap = Mathf.Max(maxBetGap, Flat(hand - betPos)); nearBetSamples++; }
                        betSamples++;
                    }
                }
            }
            Assert.Greater(ballSamples, 5);
            Assert.Less(maxBallGap, .002f, "krupiye eli topa erişim sınırına kadar eşlik eder");
            Assert.Greater(betSamples, 5);
            Assert.Greater(nearBetSamples, 0, "yakın hedef"); Assert.Greater(farBetSamples, 5, "uzak hedef");
            Assert.Less(maxBetGap, .03f, "rulet oyuncusunun eli yakındaki fişi bırakmadan götürmeli");
        }

        [Test]
        public void Barbut_shooter_tracks_dice_from_start_and_dealer_does_not_reach_for_dice()
        {
            Table("barbut");
            for (int i = 0; i < taken.Length; i++) taken[i] = true;
            Run(.1f);
            for (int i = 0; i < bets.Count; i++) bets.Played(i, i % 2 == 0 ? -10 : 10);

            Step(.02f);
            Assert.IsNull(bets.Toss.Hand, "barbutta krupiye eli zara uzanmamalı");
            Assert.IsNotNull(bets.Toss.Thrower, "atanın eli ilk andan itibaren zarda olmalı");
            Assert.Less(Flat(bets.Toss.Thrower.Value - Part("die0").localPosition), .001f);

            // Push boyunca ve fırlatma başlangıcında atan zarı takip eder; krupiye hâlâ zara uzanmaz.
            for (float t = .04f; t < TableThrow.Push + .18f; t += .04f)
            {
                Step(.04f);
                Assert.IsNull(bets.Toss.Hand);
                Assert.IsNotNull(bets.Toss.Thrower);
                Assert.Less(Flat(bets.Toss.Thrower.Value - Part("die0").localPosition), .001f);
            }
            Run(.1f);
            Assert.IsNull(bets.Toss.Thrower, "zarlar bırakılınca atanın eli geri çekilmeli");
        }

        [Test]
        public void PlacedItem_Hands_does_not_override_Gesture_Lose()
        {
            MakeScene();
            Make.Map();
            world.data = new LayoutData(); world.data.room.w = 14; world.data.room.d = 12;
            var d = Catalog.Get("hilo").NewData(); d.id = 1;
            var item = new GameObject("hilo").AddComponent<PlacedItem>();
            item.transform.SetParent(world.transform);
            item.Set(d, Vector3.zero, Quaternion.identity, false);

            var seat = item.seats.First(s => !s.IsStaff);
            var a = new GameObject("Guest").AddComponent<Agent>();
            a.transform.SetParent(crowd.transform);
            a.Init(Role.Guest, Vector2.zero, true);
            a.StartAt(seat);
            a.body.Play(Gesture.Lose, 1.3f);

            var handsMethod = typeof(PlacedItem).GetMethod("Hands", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(handsMethod);
            handsMethod.Invoke(item, null);
            Assert.IsNull(a.GetComponent<HandReach>(), "Gesture.Lose sürerken HandReach gövdeyi ve başı ezmemeli");

            // Jest bitince el, bahsini sürerken yeniden uzanır; işi yokken boştadır (#770).
            a.body.Play(Gesture.None, 0f);
            int at = item.seats.IndexOf(seat);
            var taken = item.seats.Select(s => s == seat).ToList();
            for (int i = 0; i < 100; i++) item.Bets.Step(.02f, taken); item.Bets.Played(at, -20);
            for (int i = 0; i < 400 && !item.Bets.PlayerReach(at); i++) item.Bets.Step(.02f, taken);
            Assert.IsTrue(item.Bets.PlayerReach(at), "oyuncu bahsini sürmeli");
            handsMethod.Invoke(item, null);
            Assert.IsNotNull(a.GetComponent<HandReach>(), "normal oyunda el masaya uzanmalı");
        }

        // ---------- 2. Çarkıfelek gerçek sonucu ----------

        [Test]
        public void Fortune_wheel_stops_on_real_result_lights_winning_slice_and_gates_guest_reaction()
        {
            MakeScene();
            Make.Map();
            world.data = new LayoutData(); world.data.room.w = 14; world.data.room.d = 12;
            var d = Catalog.Get("fortune").NewData(); d.id = 1;
            world.data.items.Add(d);
            var item = new GameObject("fortune").AddComponent<PlacedItem>();
            item.transform.SetParent(world.transform);
            item.Set(d, Vector3.zero, Quaternion.identity, false);
            world.items[d.id] = item;
            world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));

            Assert.IsNotNull(item.Bets, "House Edge'de Çarkıfelek canlı bahislere sahip olmalı");
            Assert.IsNotNull(item.Bets.Wheel, "House Edge'de FortuneWheel kurulmalı");

            var seats = item.seats.Where(s => !s.IsStaff).ToList();
            var guests = new List<Agent>();
            foreach (var s in seats)
            {
                var g = new GameObject("Guest").AddComponent<Agent>();
                g.transform.SetParent(crowd.transform);
                g.Init(Role.Guest, Vector2.zero, true);
                g.StartAt(s);
                crowd.all.Add(g);
                guests.Add(g);
            }

            var model = item.transform.Find("Model");
            var wheelTf = model.Find(FortuneWheel.Part);
            var sliceGlow = model.Find(FortuneWheel.SliceGlow);
            var boxGlow = model.Find(FortuneWheel.BoxGlow);
            Assert.IsNotNull(wheelTf);
            Assert.IsNotNull(sliceGlow);
            Assert.IsNotNull(boxGlow);

            var occ = item.seats.Select(s => !s.IsStaff && s.user && s.user.Seated).ToList();
            // El oynanmadan önce çark dönmez, ışıklar yanmaz.
            var startRot = wheelTf.localRotation;
            for (int i = 0; i < 40; i++) item.Bets.Step(.05f, occ);
            Assert.AreEqual(startRot, wheelTf.localRotation, "el olmadan çark rastgele dönmemeli");
            Assert.IsFalse(sliceGlow.gameObject.activeSelf);
            Assert.IsFalse(boxGlow.gameObject.activeSelf);

            // Gerçek el sonuçlarını ver: 0. koltuk kazanır, 1. koltuk kaybeder; tepki çark durunca başlamalı.
            var cheer = new HallCheer();
            bool started = false;
            cheer.Started = _ => started = true;
            item.Bets.Played(0, -100);
            item.Bets.Played(1, 20);
            cheer.Won(guests[0], item, 0f);

            // Çark dönerken tepki başlamaz ve ışık yanmaz.
            float now = 0f;
            for (; now < FortuneWheel.Land - .1f; now += .05f)
            {
                item.Bets.Step(.05f, occ);
                cheer.Tick(now);
                Assert.IsFalse(started, "çark durmadan kazanan sevinmemeli");
                Assert.IsFalse(sliceGlow.gameObject.activeSelf, "çark dönerken kazanan dilim ışığı yanmamalı");
            }

            // Çark durduğunda tam hedef dilimde durur, ışıklar yanar, kazanan kutuda olur ve tepki başlar.
            for (int i = 0; i < 17 && !started; i++) // sonra salonun kısa nefesi (#921)
            {
                now += .05f;
                item.Bets.Step(.05f, occ);
                cheer.Tick(now);
            }
            Assert.IsTrue(item.Bets.Wheel.Landed);
            Assert.IsTrue(started, "çark durunca misafir tepkisi başlamalı");
            Assert.IsTrue(sliceGlow.gameObject.activeSelf, "kazanan dilim ışığı yanmalı");
            Assert.IsTrue(boxGlow.gameObject.activeSelf, "kazanan bahis kutusu ışığı yanmalı");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(wheelTf.localEulerAngles.z, FortuneWheel.AngleOf(item.Bets.Wheel.Slice))), .2f, "çark tam kazanan dilimin altında durmalı");

            int winBox = item.Bets.Wheel.WinBox;
            var winRect = FortuneWheel.Box(item.built.layout, winBox);
            var winBet = model.Find(TableBets.Bet(0)).localPosition;
            var loseBet = model.Find(TableBets.Bet(1)).localPosition;
            Assert.IsTrue(winRect.Contains(new Vector2(winBet.x, winBet.z)), "kazananın bahsi kazanan dilimin kutusunda olmalı");
            Assert.IsFalse(winRect.Contains(new Vector2(loseBet.x, loseBet.z)), "kaybedenin bahsi başka bir kutuda olmalı");
            Assert.Less(Flat(boxGlow.localPosition - new Vector3(winRect.center.x, boxGlow.localPosition.y, winRect.center.y)), .01f);

            // Duraklatma testi ve eski mod koruması.
            var frozen = wheelTf.localRotation;
            for (int i = 0; i < 20; i++) item.Bets.Step(0f, occ);
            Assert.AreEqual(frozen, wheelTf.localRotation);
        }

        [Test]
        public void Fortune_old_modes_keep_still_chips_and_no_live_parts()
        {
            Game.Close();
            MakeScene();
            world.data = new LayoutData(); world.data.room.w = 12; world.data.room.d = 10;
            var d = Catalog.Get("fortune").NewData(); d.id = 1;
            var item = new GameObject("fortune").AddComponent<PlacedItem>();
            item.transform.SetParent(world.transform);
            item.Set(d, Vector3.zero, Quaternion.identity, false);

            Assert.IsNull(item.Bets);
            var names = item.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToList();
            Assert.IsTrue(names.Contains(TableBets.Still), "eski modlarda sabit fişler kalmalı");
            Assert.IsFalse(names.Any(TableBets.IsLive), "eski modlarda canlı parça olmamalı");
        }

        // ---------- 3. Çay ocağı görünür servisi ----------

        [Test]
        public void Tea_keeper_stands_clear_of_samovar_and_hands_cup_to_drinking_guest()
        {
            MakeScene();
            var teaService = new TeaService();
            var staff = new Staff();
            var g = Game.Open(teaService, new Rooms(), staff, new NightShift(), new NightFloor());
            g.NewGame(608);
            g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            world.Apply(g.Venue.hall, false);

            var tea = world.items.Values.Single(p => p.data.type == "tea");
            Assert.IsTrue(teaService.HasKeeper);
            // Semaver x=-0.14'te, tepsi x=+0.19'da: çaycı semaverden uzakta (+x tarafında) görünür olmalı.
            Assert.Greater(teaService.KeeperLocalPos.x, .18f, "çaycı semaverin arkasında değil açık tepsi tarafında olmalı");
            Assert.AreEqual(.16f, teaService.KeeperLocalPos.z, .02f);

            // Salonda bir oyun masası aç ve geceyi başlat.
            var hilo = Catalog.Get("hilo").NewData(); hilo.x = 0; hilo.z = 0;
            world.Add(hilo);
            staff.Assign(staff.All[0], world.data.items[^1].id);
            StaffFloor.Sync(true);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());

            // Bir misafir oluşturup çay servisine çağır.
            var guest = new GameObject("TeaGuest").AddComponent<Agent>();
            guest.transform.SetParent(crowd.transform);
            guest.Init(Role.Guest, new Vector2(tea.data.x, tea.data.z - 1.2f), true);
            guest.Halt(Act.Look, 20f);
            crowd.all.Add(guest);

            Tall(guest, .7f); // boy rastgeledir, çok kısası çağrılmaz
            teaService.ForceGuestVisit();

            bool sawKeeperHand = false, sawGuestHand = false;
            float minCupY = float.MaxValue, maxCupY = float.MinValue;
            for (int i = 0; i < 160 && g.Phase == Phase.Night; i++)
            {
                g.Tick(.05f);
                foreach (var a in crowd.all.ToArray()) if (a) a.Step(.05f);
                if (teaService.CupInKeeperHand) sawKeeperHand = true;
                if (teaService.CupInGuestHand && teaService.DrinkingGuest == guest)
                {
                    sawGuestHand = true;
                    float y = teaService.ServedCupWorldPos.y;
                    minCupY = Mathf.Min(minCupY, y);
                    maxCupY = Mathf.Max(maxCupY, y);
                }
                if (sawKeeperHand && sawGuestHand && maxCupY - minCupY > .12f) break;
            }

            Assert.IsTrue(sawKeeperHand, "çaycı bardağı elinde tutup uzatmalı");
            Assert.IsTrue(sawGuestHand, "misafir bardağı eline almalı");
            Assert.Greater(maxCupY - minCupY, .12f, "misafir bardağı göğüsten ağza kaldırıp içmeli");
            Assert.Less(maxCupY, 1.15f, "bardak başın üstüne değil ağız hizasına kalkmalı");
        }

        /// #768: bardak hep ya tepside, ya bir elde, ya tabaktadır; geçerken eller değer.
        [Test] public void Tea_glass_never_floats_and_hands_meet([Values("local_huseyin", "guest_ece", "regular", "tourist_lale")] string who, [Values] bool shortest)
        {
            MakeScene();
            var service = new TeaService(); var staff = new Staff();
            var g = Game.Open(service, new Rooms(), staff, new NightShift(), new NightFloor());
            g.NewGame(768); g.MoveIn(VenueDefs.Of(1).Make(), 1500); world.Apply(g.Venue.hall, false);
            var tea = world.items.Values.Single(p => p.data.type == "tea");
            var hilo = Catalog.Get("hilo").NewData(); hilo.x = 0; hilo.z = 0; world.Add(hilo);
            staff.Assign(staff.All[0], world.data.items[^1].id); StaffFloor.Sync(true);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            var look = Look.For(Role.Guest); look.figure = who;
            var guest = new GameObject("TeaGuest").AddComponent<Agent>(); guest.transform.SetParent(crowd.transform);
            guest.Init(Role.Guest, new Vector2(tea.data.x, tea.data.z - 1.2f), true, look); guest.Halt(Act.Look, 20f); crowd.all.Insert(0, guest);
            Tall(guest, shortest ? TeaService.LowestShoulder + .002f : .7f); service.ForceGuestVisit();

            // yüzü tezgâha dönük olsun: dönüş yalnız oyunda, LateUpdate'te olur
            var turned = tea.transform.rotation; bool drank = false, returned = false; Vector3 last = default; bool had = false; float fastest = 0; string when = "";
            for (int i = 0; i < 700 && g.Phase == Phase.Night && !returned; i++)
            {
                if (service.GuestAtCounter) guest.transform.rotation = turned;
                g.Tick(.02f); foreach (var a in crowd.all.ToArray()) if (a) a.Step(.02f);
                if (!service.ServedCupVisible || !service.GuestAtCounter) { had = false; if (drank) returned = true; continue; }
                var at = service.ServedCupWorldPos;
                if (had && (at - last).magnitude / .02f is var speed && speed > fastest) { fastest = speed; when = $"{i}: {tea.transform.InverseTransformPoint(last)} > {tea.transform.InverseTransformPoint(at)}, çaycıda {service.CupInKeeperHand}"; }
                (last, had) = (at, true);
                var spot = tea.transform.InverseTransformPoint(at);
                float hand = Mathf.Min(Vector3.Distance(at, service.Keeper.TeaPalm), Vector3.Distance(at, guest.body.TeaPalm));
                bool rests = Mathf.Abs(spot.y - .85f) < .03f && spot.z > -.52f && spot.z < 0;
                Assert.IsTrue(rests || hand < .085f, $"bardak havada: {spot}, en yakın el {hand * 100:0.0} cm");
                if (service.CupInGuestHand && at.y > guest.body.StandShoulder + .08f) drank = true;
            }
            Assert.IsTrue(drank, "müşteri çayı ağzına götürmeli");
            Assert.IsTrue(returned, "ziyaret bitmeli");
            Assert.Less(service.HandGap, .06f, "bardak geçerken eller buluşmalı");
            Assert.Less(fastest, 3f, "bardak sıçramamalı (m/sn), " + when);
        }

        /// Omzu bu yükseklikte olacak boya getirir; boy rastgele kalırsa sonuç her koşuda değişir.
        internal static void Tall(Agent a, float shoulder)
        {
            var vary = typeof(Agent).GetField("vary", BindingFlags.NonPublic | BindingFlags.Instance);
            a.Step(1); vary.SetValue(a, (float)vary.GetValue(a) * shoulder / a.body.StandShoulder); a.Step(.001f);
            Assert.AreEqual(shoulder, a.body.StandShoulder, .001f);
        }

        [Test] public void Guest_too_short_for_the_counter_is_not_called_to_tea()
        {
            MakeScene();
            var service = new TeaService();
            var g = Game.Open(service, new Rooms(), new Staff(), new NightShift(), new NightFloor());
            g.NewGame(768); g.MoveIn(VenueDefs.Of(1).Make(), 1500); world.Apply(g.Venue.hall, false);
            var tea = world.items.Values.Single(p => p.data.type == "tea");
            var guest = new GameObject("TeaGuest").AddComponent<Agent>(); guest.transform.SetParent(crowd.transform);
            guest.Init(Role.Guest, new Vector2(tea.data.x, tea.data.z - 1.2f), true, Look.For(Role.Guest)); crowd.all.Insert(0, guest);
            Tall(guest, TeaService.LowestShoulder - .02f); guest.Halt(Act.Look, 20f); var mind = guest.brain;
            service.ForceGuestVisit();
            Assert.AreEqual(mind, guest.brain, "eli yetişmeyen çağrılmamalı");
            Tall(guest, TeaService.LowestShoulder + .02f); guest.Halt(Act.Look, 20f);
            service.ForceGuestVisit();
            Assert.AreNotEqual(mind, guest.brain, "eli yetişen çağrılmalı");
        }

        [Test] public void Guest_with_tea_does_not_turn_away_to_look_at_others()
        {
            MakeScene();
            var guest = new GameObject("TeaGuest").AddComponent<Agent>(); guest.transform.SetParent(crowd.transform);
            var look = Look.For(Role.Guest); look.figure = "tourist_lale"; guest.Init(Role.Guest, Vector2.zero, true, look);
            var glance = Glance.At(guest, guest.transform.position + guest.transform.right * 3, 0, 5, true);
            glance.Step(.2f); Assert.IsTrue(glance.On);
            guest.body.HoldTea(0); guest.body.Advance(.3f);
            for (int i = 0; i < 4; i++) glance.Step(.1f);
            Assert.IsFalse(glance.On, "çay elindeyken bakış bırakılmalı");
        }
    }
}
