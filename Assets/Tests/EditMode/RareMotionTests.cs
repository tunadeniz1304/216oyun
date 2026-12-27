using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Nadir görülen hareketler (#770): kartına bakma, rulet/çark krupiyesi ve salonda teknisyen tamiri.
    public class RareMotionTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI; Random.State dice;
        readonly List<GameObject> spawned = new();
        static readonly MethodInfo HandsMethod = typeof(PlacedItem).GetMethod("Hands", BindingFlags.Instance | BindingFlags.NonPublic);

        [SetUp] public void Up()
        {
            PersonCast.Off = false; Game.Close(); GameMode.OldMenu = false; StaffFloor.DropErrands();
            dice = Random.state; (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            Make.Map();
            world.data = new LayoutData(); world.data.room.w = 14; world.data.room.d = 12;
            Random.InitState(77);
        }

        [TearDown] public void Down()
        {
            PersonCast.Off = false; Game.Close(); StaffFloor.DropErrands(); Random.state = dice;
            for (int i = 0; i < spawned.Count; i++) if (spawned[i]) Object.DestroyImmediate(spawned[i]);
            spawned.Clear();
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        PlacedItem SpawnItem(string type, int id, Vector3 pos, float rot = 0f)
        {
            var go = new GameObject(type + "_" + id); go.transform.SetParent(world.transform); spawned.Add(go);
            var item = go.AddComponent<PlacedItem>();
            var d = Catalog.Get(type).NewData(); d.id = id; d.x = pos.x; d.z = pos.z; d.rot = rot;
            item.Set(d, pos, Quaternion.Euler(0f, rot, 0f), false);
            world.items[id] = item;
            return item;
        }

        Agent SpawnAgent(Role role, Vector2 pos, string figure = null, float scale = 1f)
        {
            var go = new GameObject(role + "_" + spawned.Count); go.transform.SetParent(crowd.transform); spawned.Add(go);
            var a = go.AddComponent<Agent>();
            Look l = Look.For(role); l.role = role; l.build = role == Role.Guest ? Build.Normal : Build.None;
            if (figure != null) l.figure = figure;
            a.Init(role, pos, true, l);
            a.transform.localScale = Vector3.one * scale;
            crowd.all.Add(a);
            return a;
        }

        /// StartAt yalnız yerini verir; oyunda yüzünü Agent.Step çevirir, burada hemen döner.
        static void Sit(Agent a, Seat s) { a.StartAt(s); a.transform.rotation = Quaternion.Euler(0f, s.Yaw, 0f); }

        static Transform Joint(PersonBody b, string name) => b.GetComponentsInChildren<Transform>().First(t => t.name == name);
        static Vector3 PalmAt(Transform el) => el.TransformPoint(new Vector3(0f, -.175f, .012f));
        static Vector2 XZ(Vector3 v) => new(v.x, v.z);

        /// Eşyanın gövdesi: sandalyeler sayılmaz.
        static bool Inside(PlacedItem item, Vector2 p) => item.NavBlocks().Any(b => b.Contains(p));

        static void StepTable(PlacedItem item, List<Agent> people, float dt, float poseT)
        {
            item.Ball?.Step(dt, true);
            var taken = new List<bool>(item.seats.Count);
            for (int i = 0; i < item.seats.Count; i++)
            {
                var s = item.seats[i];
                taken.Add(!s.IsStaff && s.user && s.user.Seated);
            }
            item.Bets.Step(dt, taken);
            HandsMethod.Invoke(item, null);
            for (int i = 0; i < people.Count; i++)
            {
                var a = people[i];
                a.body.PoseAt(poseT);
                if (a.TryGetComponent(out HandReach hr) && hr.enabled) hr.Step(dt);
            }
        }

        // ---------- 1. kartına bakma (blackjack ve poker) ----------

        [TestCase("blackjack")]
        [TestCase("poker")]
        public void Card_peek_happens_within_four_hands_through_real_phases(string tableType)
        {
            var item = SpawnItem(tableType, 10, Vector3.zero);
            Assert.IsNotNull(item.Bets, tableType + " masasında TableBets olmalı");
            var guestSeats = new List<int>();
            for (int i = 0; i < item.seats.Count; i++) if (!item.seats[i].IsStaff) guestSeats.Add(i);
            int seatCount = Mathf.Min(3, guestSeats.Count);
            Assert.GreaterOrEqual(seatCount, 2);

            var figures = new[] { "guest_arda", "guest_ece", "guest_onur" };
            var scales = new[] { .88f, 1.0f, 1.10f };
            var guests = new List<Agent>();
            for (int i = 0; i < seatCount; i++)
            {
                var a = SpawnAgent(Role.Guest, Vector2.zero, figures[i % figures.Length], scales[i % scales.Length]);
                Sit(a, item.seats[guestSeats[i]]);
                a.body.PoseAt(0f);
                guests.Add(a);
                Assert.AreEqual(tableType, a.body.tableType, "oturan müşteri masa türünü doğrudan görmeli");
            }

            float top = item.transform.position.y + .66f * item.data.scale;
            float handSeconds = tableType == "poker" ? TablePoker.Seconds : TableCards.Seconds;
            var peekCount = new int[seatCount];
            var firstPeekHand = new float[seatCount];
            for (int i = 0; i < seatCount; i++) firstPeekHand[i] = -1f;
            var wasPeeking = new bool[seatCount];
            var peekStartTimes = new List<float>();

            float poseT = 0f;
            const float dt = .04f;
            int handsDealt = 0;
            bool wasPlaying = false;
            float maxWait = 4f * (handSeconds + 4.5f) + 6f;

            // İlk oturma ve ilk bahislerin oturması
            for (float s = 0f; s < 3.5f; s += dt)
            {
                poseT += dt;
                StepTable(item, guests, dt, poseT);
            }

            for (float sim = 0f; sim < maxWait && handsDealt < 5; sim += dt)
            {
                bool ready = tableType == "poker" ? item.Bets.Poker.Ready : item.Bets.Deal.Ready;
                if (!item.Bets.HandPlaying && ready)
                {
                    for (int i = 0; i < seatCount; i++) item.Bets.Played(guestSeats[i], (i + handsDealt) % 2 == 0 ? -20 : 20);
                }
                poseT += dt;
                StepTable(item, guests, dt, poseT);
                bool playing = item.Bets.HandPlaying;
                if (playing && !wasPlaying) handsDealt++;
                wasPlaying = playing;

                for (int i = 0; i < seatCount; i++)
                {
                    var a = guests[i];
                    bool peeking = a.body.LifeNow == PersonBody.LifeCardCheck;
                    if (peeking && !wasPeeking[i])
                    {
                        peekCount[i]++;
                        if (firstPeekHand[i] < 0f) firstPeekHand[i] = handsDealt;
                        peekStartTimes.Add(item.Bets.HandTime);
                        Assert.IsTrue(item.Bets.HandPlaying, $"{tableType}: kartına bakma el sürerken başlamalı");
                        Assert.Less(item.Bets.HandTime, handSeconds, $"{tableType}: kartına bakma el bitmeden başlamalı");
                        var model = item.transform.Find("Model");
                        var c0 = model.Find(TableBets.Cards(guestSeats[i], 0));
                        var c1 = model.Find(TableBets.Cards(guestSeats[i], 1));
                        Assert.IsTrue(c0 && c0.gameObject.activeSelf && c1 && c1.gameObject.activeSelf, $"{tableType}: kartlar dağılmadan bakılmamalı");
                    }
                    if (peeking)
                    {
                        var elL = Joint(a.body, "ElL"); var elR = Joint(a.body, "ElR");
                        var head = Joint(a.body, "Head"); var torso = Joint(a.body, "Torso");
                        Vector3 pl = PalmAt(elL), pr = PalmAt(elR);
                        // Tek el kartı kaldırır (Pinch), öteki el masada sakin (Flat)
                        bool rightPeek = a.body.handR == HandShape.Pinch && a.body.handL == HandShape.Flat;
                        bool leftPeek = a.body.handL == HandShape.Pinch && a.body.handR == HandShape.Flat;
                        Assert.IsTrue(rightPeek || leftPeek, $"{tableType}: yalnız bir el kartı kaldırmalı (L={a.body.handL}, R={a.body.handR})");
                        Vector3 peekPalm = rightPeek ? pr : pl;
                        // Eller masanın üstünde, çuhadan geçmez
                        Assert.GreaterOrEqual(pl.y, top + .03f, $"{tableType}: sol el masa üstünde olmalı");
                        Assert.GreaterOrEqual(pr.y, top + .03f, $"{tableType}: sağ el masa üstünde olmalı");
                        Assert.LessOrEqual(peekPalm.y, top + .14f, $"{tableType}: kart kaldıran el masaya yakın olmalı");
                        Vector3 peekLocal = a.transform.InverseTransformPoint(peekPalm);
                        Assert.Greater(peekLocal.z * a.transform.lossyScale.z, .20f, $"{tableType}: kart kaldıran el masanın üstünde olmalı");
                        // Baş ve gövde masa kutusuna girmez
                        Vector3 torsoLocal = a.transform.InverseTransformPoint(torso.position);
                        Assert.Less(torsoLocal.z * a.transform.lossyScale.z, .19f, $"{tableType}: gövde masaya girmemeli");
                        Assert.Greater(head.position.y, top + .12f, $"{tableType}: baş masanın üstünde olmalı");
                    }
                    wasPeeking[i] = peeking;
                }
            }

            Assert.GreaterOrEqual(handsDealt, 3, $"{tableType}: en az 3 gerçek el oynanmalı");
            for (int i = 0; i < seatCount; i++)
            {
                Assert.Greater(peekCount[i], 0, $"{tableType}: sandalye {i} (scale {scales[i]}) 4 el içinde kartına hiç bakmadı");
                Assert.LessOrEqual(firstPeekHand[i], 4f, $"{tableType}: sandalye {i} ilk 4 elde bakmalı");
            }
            // Herkes aynı karede başlamasın
            if (peekStartTimes.Count >= 2)
            {
                float spread = peekStartTimes.Max() - peekStartTimes.Min();
                Assert.Greater(spread, .01f, $"{tableType}: oyuncuların kart bakışları aynı ana yığılmamalı");
            }
        }

        // ---------- 2. çark krupiyesi (rulet ve çarkıfelek) ----------

        [TestCase("dealer_sevgi", .93f)]
        [TestCase("dealer_kerem", 1.05f)]
        public void Roulette_dealer_turns_wheel_rim_in_spin_direction_without_clipping(string figure, float scale)
        {
            var item = SpawnItem("roulette", 20, Vector3.zero);
            Assert.IsNotNull(item.Ball, "rulet masasında RouletteBall olmalı");
            var dealerSeat = item.seats.First(s => s.spec.kind == SeatKind.Dealer);
            int guestIdx = item.seats.FindIndex(s => !s.IsStaff);

            var dealer = SpawnAgent(Role.Dealer, Vector2.zero, figure, scale);
            Sit(dealer, dealerSeat); dealer.body.act = Act.Deal; dealer.body.PoseAt(0f);
            var guest = SpawnAgent(Role.Guest, Vector2.zero, "guest_arda", 1f);
            Sit(guest, item.seats[guestIdx]); guest.body.PoseAt(0f);
            var people = new List<Agent> { dealer, guest };

            var wheel = item.transform.Find("Model/wheel");
            Assert.IsNotNull(wheel, "rulet çarkı bulunmalı");
            var elL = Joint(dealer.body, "ElL"); var elR = Joint(dealer.body, "ElR");
            var hips = Joint(dealer.body, "Hips"); var torso = Joint(dealer.body, "Torso"); var head = Joint(dealer.body, "Head");

            // Basamağın oturması için kısa ısınma, sonra gerçek el ve atış
            float poseT = 0f; const float dt = .02f;
            for (int i = 0; i < 20; i++) { poseT += dt; StepTable(item, people, dt, poseT); }
            item.Hand();
            item.Bets.Played(guestIdx, -15);
            for (int i = 0; i < 6 && !item.Ball.Spinning; i++) { poseT += dt; StepTable(item, people, dt, poseT); }
            Assert.IsTrue(item.Ball.Spinning, "rulet çarkı dönmeye başlamalı");

            float top = item.transform.position.y + .66f * item.data.scale;
            float edgeY = item.transform.position.y + PersonBody.EdgeHeight("roulette") * item.data.scale;
            const float rimRadius = .378f;

            bool sawTurning = false;
            float bestRimErr = float.MaxValue;
            Vector3 palmEarly = Vector3.zero, palmMid = Vector3.zero, palmLate = Vector3.zero;
            bool gotEarly = false, gotMid = false, gotLate = false;
            float wheelYaw0 = wheel.localEulerAngles.y, wheelYaw1 = wheelYaw0;
            bool releasedAfterSpin = false;

            for (float sim = 0f; sim < 1.2f; sim += dt)
            {
                poseT += dt;
                StepTable(item, people, dt, poseT);
                float bt = item.Ball.Time;
                Vector3 wc = wheel.position;
                Vector3 pr = PalmAt(elR), pl = PalmAt(elL);

                if (dealer.body.WheelTurning) sawTurning = true;
                if (bt >= .12f && bt <= .36f)
                {
                    float rDist = Vector2.Distance(XZ(pr), XZ(wc));
                    float rimErr = Mathf.Abs(rDist - rimRadius);
                    if (rimErr < bestRimErr) bestRimErr = rimErr;
                    if (!gotEarly && bt >= .14f) { palmEarly = pr; wheelYaw0 = wheel.localEulerAngles.y; gotEarly = true; }
                    if (!gotMid && bt >= .22f) { palmMid = pr; gotMid = true; }
                    if (!gotLate && bt >= .32f) { palmLate = pr; wheelYaw1 = wheel.localEulerAngles.y; gotLate = true; }
                }
                if (bt >= .46f && bt <= .54f && dealer.body.handR == HandShape.Relaxed) releasedAfterSpin = true;

                // Masa kutusu (z >= .26 ve y < edgeY) ve çark gövdesi (r < .34 ve y < .735) içine hiçbir eklem girmez
                foreach (var jt in new[] { hips.position, torso.position, head.position, elL.position, elR.position, pl, pr })
                {
                    float ahead = Vector3.Dot(jt - dealer.transform.position, dealer.transform.forward);
                    if (ahead > .265f) Assert.GreaterOrEqual(jt.y, top - .005f, $"{figure}({scale}) t={bt:F2}: eklem masanın içine girdi");
                    float rW = Vector2.Distance(XZ(jt), XZ(wc));
                    if (rW < .33f) Assert.GreaterOrEqual(jt.y, top + .05f, $"{figure}({scale}) t={bt:F2}: eklem çarkın içine girdi");
                }
                float hipAhead = Vector3.Dot(hips.position - dealer.transform.position, dealer.transform.forward);
                Assert.Less(hipAhead, .20f, $"{figure}({scale}) t={bt:F2}: kalça masa kenarından geride kalmalı");
                Assert.GreaterOrEqual(head.position.y, edgeY + .13f, $"{figure}({scale}) t={bt:F2}: baş masanın üstünde olmalı");
            }

            Assert.IsTrue(sawTurning, "çark çevirme evresi görülmeli");
            Assert.IsTrue(gotEarly && gotMid && gotLate, "temas anları örneklenmeli");
            Assert.LessOrEqual(bestRimErr, scale < .95f ? .08f : .03f, $"{figure}({scale}): el temas anında çark kenarına birkaç cm içinde olmalı ({bestRimErr:F3}m)");
            Assert.IsTrue(releasedAfterSpin, "dönüş başlayınca el bırakmalı");

            // Gerçek çark dönüş yönü: wheel.localRotation +Y yönünde artar; elin hareketi aynı teğet yönde olmalı
            float wheelDelta = Mathf.DeltaAngle(wheelYaw0, wheelYaw1);
            Assert.Greater(wheelDelta, 1f, "rulet çarkı +Y yönünde dönmeli");
            Vector3 radial = palmMid - wheel.position; radial.y = 0f;
            Vector3 spinTangent = Vector3.Cross(Vector3.up, radial).normalized;
            Vector3 handMove = palmLate - palmEarly; handMove.y = 0f;
            Assert.Greater(Vector3.Dot(handMove, spinTangent), .02f, $"{figure}({scale}): el çarkın döndüğü yönde ilerlemeli (dot={Vector3.Dot(handMove, spinTangent):F3})");
        }

        [TestCase("dealer_sevgi", .93f)]
        [TestCase("dealer_kerem", 1.05f)]
        public void Fortune_dealer_turns_to_the_wheel_and_pushes_its_rim_up(string figure, float scale)
        {
            var item = SpawnItem("fortune", 21, Vector3.zero);
            var dealer = SpawnAgent(Role.Dealer, Vector2.zero, figure, scale);
            Sit(dealer, item.seats.First(s => s.spec.kind == SeatKind.Dealer)); dealer.body.act = Act.Deal; dealer.body.PoseAt(0f);
            int guestIdx = item.seats.FindIndex(s => !s.IsStaff);
            var guest = SpawnAgent(Role.Guest, Vector2.zero, "guest_arda", 1f);
            Sit(guest, item.seats[guestIdx]); guest.body.PoseAt(0f);
            var people = new List<Agent> { dealer, guest };
            var wheel = item.transform.Find("Model/" + FortuneWheel.Part);
            var elL = Joint(dealer.body, "ElL"); var elR = Joint(dealer.body, "ElR"); var hips = Joint(dealer.body, "Hips");

            float poseT = 0f; const float dt = .02f;
            for (int i = 0; i < 20; i++) { poseT += dt; StepTable(item, people, dt, poseT); }
            item.Hand();
            item.Bets.Played(guestIdx, -15);
            for (int i = 0; i < 300 && !item.Bets.HandPlaying; i++) { poseT += dt; StepTable(item, people, dt, poseT); }
            Assert.IsTrue(item.Bets.HandPlaying, "çarkıfelek eli başlamalı");

            float yStart = float.NaN, yEnd = float.NaN, worst = 0f; bool released = false;
            Vector3 front = dealer.transform.forward;
            while (item.Bets.HandTime < 1.3f)
            {
                poseT += dt; StepTable(item, people, dt, poseT);
                float bt = item.Bets.HandTime; Vector3 pr = PalmAt(elR), pl = PalmAt(elL);
                if (bt is >= .2f and <= .48f)
                {
                    float gap = Mathf.Abs(new Vector2(pr.x - wheel.position.x, pr.y - wheel.position.y).magnitude - .62f);
                    worst = Mathf.Max(worst, Mathf.Max(gap, Mathf.Abs(pr.z - wheel.position.z) - .05f));
                    if (float.IsNaN(yStart)) yStart = pr.y;
                    yEnd = pr.y;
                    Assert.Greater(Vector3.Dot(hips.forward, wheel.position - hips.position), 0f, $"t={bt:F2}: gövde çarka dönük olmalı");
                    // çarkın düzleminin arkasına hiçbir eklem geçmez
                    foreach (var j in new[] { hips.position, elL.position, elR.position, pl, pr })
                        if (new Vector2(j.x - wheel.position.x, j.y - wheel.position.y).magnitude < .6f) Assert.Less(j.z, wheel.position.z, $"t={bt:F2}: eklem çarkın içine girdi");
                }
                if (bt is >= .52f and <= .6f && dealer.body.handR == HandShape.Relaxed) released = true;
            }
            Assert.LessOrEqual(worst, .08f, $"{figure}({scale}): el itiş boyunca çarkın kenarında kalmalı");
            Assert.Greater(yEnd - yStart, .15f, "kenar yukarı itilmeli");
            Assert.IsTrue(released, "dönüş başlayınca el bırakmalı");
            Assert.Greater(Vector3.Dot(hips.forward, front), .98f, "sonra yine müşterilere dönmeli");
        }

        // ---------- 3. teknisyen tamiri (bozulabilen eşyalar + gerçek olay yolu) ----------

        [TestCase("slot", .88f)]
        [TestCase("slot", 1.10f)]
        [TestCase("videopoker", 1.0f)]
        [TestCase("roulette", .88f)]
        [TestCase("roulette", 1.10f)]
        [TestCase("wc", 1.0f)]
        public void Technician_kneels_faces_item_and_works_outside_item_box(string itemType, float scale)
        {
            var item = SpawnItem(itemType, 30, Vector3.zero);
            item.data.broken = true;
            world.nav.Rebuild(world.data.room, item.NavBlocks());
            Assert.IsTrue(world.nav.Nearest(Vector2.zero, 2.5f, out var stand), itemType + " önünde durulacak boş yer olmalı");

            var tech = SpawnAgent(Role.Technician, stand, "technician_onur", scale);
            // Başlangıçta ters yöne baksın: Act.Fix kendi yüzünü eşyaya çevirmeli
            Vector2 edge2 = PersonBody.FixEdge(item, stand);
            Vector2 toEdge = (edge2 - stand).normalized;
            float awayYaw = Mathf.Atan2(-toEdge.x, -toEdge.y) * Mathf.Rad2Deg;
            tech.transform.SetPositionAndRotation(new Vector3(stand.x, 0f, stand.y), Quaternion.Euler(0f, awayYaw, 0f));
            tech.body.act = Act.Fix;

            var knL = Joint(tech.body, "KnL"); var knR = Joint(tech.body, "KnR");
            var elR = Joint(tech.body, "ElR"); var torso = Joint(tech.body, "Torso"); var head = Joint(tech.body, "Head");

            for (float tm = 0f; tm <= 1.2f; tm += .05f) tech.body.PoseAt(tm);

            Assert.AreEqual(item, tech.body.FixTarget, itemType + ": teknisyen onardığı eşyayı tanımalı");
            // Yüzü eşyaya dönük
            float facingDot = Vector3.Dot(tech.transform.forward, new Vector3(toEdge.x, 0f, toEdge.y));
            Assert.Greater(facingDot, .95f, $"{itemType}({scale}): teknisyen eşyaya dönük olmalı (dot={facingDot:F2})");
            // Çömelmiş
            Assert.Greater(Quaternion.Angle(Quaternion.identity, knL.localRotation), 85f, $"{itemType}({scale}): sol diz çökmeli");
            Assert.Less(knL.position.y, .10f, $"{itemType}({scale}): sol diz yere yakın olmalı");

            // Alet eli eşyanın ön yüzüne yakın ama kutusunun içinde değil
            Vector3 palmR = PalmAt(elR);
            Vector2 p2 = XZ(palmR);
            Assert.IsFalse(Inside(item, p2), $"{itemType}({scale}): alet eli eşyanın içine girmemeli");
            float distToFront = Vector2.Distance(p2, PersonBody.FixEdge(item, p2));
            Assert.LessOrEqual(distToFront, .18f, $"{itemType}({scale}): alet eli eşyanın ön yüzüne yakın olmalı ({distToFront:F3}m)");
            Assert.That(palmR.y, Is.InRange(.20f, .55f), $"{itemType}({scale}): alet eli tamir yüksekliğinde olmalı");

            // Sağ diz, gövde ve baş eşyanın kutusuna girmez
            Assert.IsFalse(Inside(item, XZ(knR.position)), $"{itemType}({scale}): sağ diz eşyaya girmemeli");
            Assert.IsFalse(Inside(item, XZ(torso.position)), $"{itemType}({scale}): gövde eşyaya girmemeli");
            Assert.IsFalse(Inside(item, XZ(head.position)), $"{itemType}({scale}): baş eşyaya girmemeli");
        }

        [Test]
        public void Technician_repair_through_real_event_targets_broken_item()
        {
            var g = Make.Day(new Staff(), new Wear(), new Events());
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
            var slot = SpawnItem("slot", 40, new Vector3(1f, 0f, 0f));
            slot.data.wear = 40;
            g.Venue.hall.items.Add(slot.data);
            world.nav.Rebuild(world.data.room, slot.NavBlocks());
            g.Set(Stat.Cash, 10000, "Test");
            g.Find<Staff>().ForceHire(Role.Technician);
            Assert.IsTrue(g.OpenNight(), "gece açılmalı");
            StaffFloor.Sync(true);

            var tech = crowd.all.Find(a => a && a.role == Role.Technician);
            Assert.IsNotNull(tech, "teknisyen salonda doğmalı");

            var events = g.Find<Events>();
            var live = events.Start("2.1");
            Assert.IsNotNull(live, "2.1 arıza olayı başlamalı");
            Assert.AreEqual(slot.data.id, live.item);
            events.Attend(live);
            Assert.AreEqual(tech, live.helper, "teknisyen işi üstlenmeli");

            // Teknisyen gerçekten yürüyüp Act.Fix'e geçene kadar ilerlet
            float poseT = 0f;
            for (int i = 0; i < 400 && tech.body.act != Act.Fix; i++)
            {
                poseT += .05f;
                tech.Step(.05f);
                tech.body.PoseAt(poseT);
            }
            Assert.AreEqual(Act.Fix, tech.body.act, "teknisyen bozuk makinenin önüne varıp tamire başlamalı");
            for (int i = 0; i < 20; i++) { poseT += .05f; tech.body.PoseAt(poseT); }
            Assert.AreEqual(slot, tech.body.FixTarget);
            Vector2 me = XZ(tech.transform.position);
            Vector2 toEdge = (PersonBody.FixEdge(slot, me) - me).normalized;
            Assert.Greater(Vector3.Dot(tech.transform.forward, new Vector3(toEdge.x, 0f, toEdge.y)), .95f);
            Assert.IsFalse(Inside(slot, XZ(PalmAt(Joint(tech.body, "ElR")))));
        }

        // ---------- 4. süreler ve eski gövdeler değişmez ----------

        [Test]
        public void Durations_and_old_bodies_are_unchanged()
        {
            Assert.AreEqual(2.05f, TableCards.Seconds, .0001f);
            Assert.AreEqual(1.6f, TableCards.Land, .0001f);
            Assert.AreEqual(1.15f, TableCards.Rest, .0001f);
            Assert.AreEqual(2.85f, TablePoker.Seconds, .0001f);
            Assert.AreEqual(2.2f, TablePoker.Land, .0001f);
            Assert.AreEqual(1.1f, TablePoker.Rest, .0001f);
            Assert.AreEqual(3f, RouletteBall.Seconds, .0001f);
            Assert.AreEqual(1.1f, RouletteBall.Rest, .0001f);
            Assert.AreEqual(3.4f, FortuneWheel.Seconds, .0001f);
            Assert.AreEqual(.5f, FortuneWheel.Push, .0001f);
            Assert.AreEqual(5f, WearNumbers.SlowRepair, .0001f);
            Assert.AreEqual(2.5f, WearNumbers.FastRepair, .0001f);

            PersonCast.Off = true;
            var guest = SpawnAgent(Role.Guest, Vector2.zero);
            guest.body.act = Act.PlayTable; guest.body.seated = true; guest.body.tableType = "blackjack";
            guest.body.PoseAt(2f);
            Assert.IsNull(guest.body.LifeNow, "eski gövdede GuestLife çalışmaz");

            var dealer = SpawnAgent(Role.Dealer, Vector2.zero);
            dealer.body.act = Act.Deal; dealer.body.Table("roulette", true, .2f, RouletteBall.Seconds, .66f);
            dealer.body.PoseAt(.2f);
            Assert.IsNull(dealer.body.look.figure);

            var tech = SpawnAgent(Role.Technician, Vector2.zero);
            tech.body.act = Act.Fix;
            var knL = Joint(tech.body, "KnL");
            for (float tm = 0f; tm <= 2f; tm += .2f) tech.body.PoseAt(tm);
            Assert.IsNull(tech.body.FixTarget, "eski gövdede teknisyen tamir hedefi değişmez");
            Assert.Less(Quaternion.Angle(Quaternion.identity, knL.localRotation), 1f, "eski gövdede teknisyen çömelmez");
        }
    }
}
