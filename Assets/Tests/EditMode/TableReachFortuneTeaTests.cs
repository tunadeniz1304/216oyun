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

        [TestCase(0f, .68f, 1.15f, false)]
        [TestCase(.80f, .68f, .88f, false)]
        [TestCase(0f, .70f, 1.05f, true)]
        public void HandReach_palm_really_reaches_far_table_targets_and_resets(float x, float y, float z, bool seated)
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

        [Test]
        public void Blackjack_dealer_hand_reaches_player_cards_and_shoe()
        {
            Table("blackjack");
            for (int i = 0; i < taken.Length; i++) taken[i] = true;
            Run(.1f);
            for (int i = 0; i < taken.Length; i++) bets.Played(i, i % 2 == 0 ? -10 : 10);

            float closestToPlayerCard = float.MaxValue;
            float closestToShoe = float.MaxValue;
            for (float t = 0; t < TableCards.Land; t += .02f)
            {
                Step(.02f);
                var hand = bets.DealerHand;
                closestToShoe = Mathf.Min(closestToShoe, Flat(hand - built.shoe));
                for (int i = 0; i < bets.Count; i++)
                {
                    var card = Part(TableBets.Cards(i, 0));
                    if (card.gameObject.activeSelf && Flat(card.localPosition - built.partMeshes.Find(p => p.kind == TableBets.Cards(i, 0)).pos) < .05f)
                        closestToPlayerCard = Mathf.Min(closestToPlayerCard, Flat(hand - card.localPosition));
                }
            }
            Assert.Less(closestToShoe, .12f, "krupiyenin eli gerçek kart kutusuna yaklaşmalı");
            Assert.Less(closestToPlayerCard, .08f, "krupiyenin eli oyuncu kart noktalarına kadar ulaşmalı");
        }

        [Test]
        public void HiLo_dealer_hand_reaches_opened_card()
        {
            Table("hilo");
            taken[0] = true; Run(.1f);
            bets.Played(0, -10);
            Run(TableThrow.Land - .04f);
            var card = Part(TableThrow.Card(bets.Toss.Number));
            Assert.IsTrue(card.gameObject.activeSelf);
            Assert.Less(Flat(bets.DealerHand - card.localPosition), .03f, "Hi-Lo krupiye eli açılan kartın üstünde olmalı");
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

            float maxBallGap = 0f;
            float maxBetGap = 0f;
            int ballSamples = 0, betSamples = 0;
            float elapsed = 0f;
            for (int step = 0; step < 24; step++)
            {
                Step(.02f);
                elapsed += .02f;
                if (elapsed < RouletteBall.Grab - .01f)
                {
                    var ballPos = Part("ball").localPosition;
                    maxBallGap = Mathf.Max(maxBallGap, Flat(bets.DealerHand - ballPos));
                    ballSamples++;
                }
                // Bahis örtüye sürülürken (push < 0.5 sn) oyuncuların elleri fişin üstünde olmalı.
                if (elapsed >= .10f && elapsed < .48f)
                {
                    for (int i = 0; i < bets.Count; i++)
                    {
                        if (!bets.InHand(i)) continue;
                        var betPos = Part(TableBets.Bet(i)).localPosition;
                        maxBetGap = Mathf.Max(maxBetGap, Flat(bets.HandOf(i) - betPos));
                        betSamples++;
                    }
                }
            }
            Assert.Greater(ballSamples, 5);
            Assert.Less(maxBallGap, .03f, "krupiye eli topu eski gözden alıp atış kenarına kadar takip etmeli");
            Assert.Greater(betSamples, 5);
            Assert.Less(maxBetGap, .03f, "rulet oyuncusunun eli örtüdeki bahis fişini bırakmadan götürmeli");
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

            // Jest bitince normal elde el uzanması yeniden çalışır.
            a.body.Play(Gesture.None, 0f);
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
            for (int i = 0; i < 8 && !started; i++)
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
    }
}
