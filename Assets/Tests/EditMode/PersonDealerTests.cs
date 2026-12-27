using System.Linq;
using System.Reflection;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Krupiyenin oyuna özel hareketleri: eller masada kalır, deste yalnız kart masasında, işaret hareketi el başına bir kez (görev D).
    public class PersonDealerTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI; GameObject root; TableBets bets; Built built; bool[] taken; Random.State dice;

        [SetUp] public void Up()
        {
            PersonCast.Off = false; Game.Close(); GameMode.OldMenu = false; StaffFloor.DropErrands();
            dice = Random.state; (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            Make.Map();
            world.data = new LayoutData(); world.data.room.w = 14; world.data.room.d = 12;
        }

        [TearDown] public void Down()
        {
            PersonCast.Off = false; Game.Close(); StaffFloor.DropErrands(); Random.state = dice;
            if (root) Object.DestroyImmediate(root);
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        static Look DealerLook()
        {
            var l = Look.For(Role.Dealer); l.role = Role.Dealer; l.figure = "dealer_kerem"; l.build = Build.None;
            l.style = Hair.Short; l.hair = Pal.Hair1; l.beard = false; l.mustache = false; l.glasses = false; l.hat = Hat.None; l.skirt = false;
            return l;
        }

        PersonBody Body(string figure = "dealer_kerem")
        {
            var l = DealerLook(); l.figure = figure;
            var b = new GameObject("DealerBody").AddComponent<PersonBody>();
            b.transform.SetParent(crowd.transform);
            b.Init(l); b.PoseAt(0f); return b;
        }

        Transform Joint(PersonBody b, string path) => b.transform.Find("Rig/Hips/Torso/" + path);
        static Vector3 HandAt(Transform t) => t.TransformPoint(new Vector3(0f, -.175f, .012f));
        static float Lean(PersonBody b) => Mathf.Abs(Mathf.DeltaAngle(0f, b.transform.Find("Rig/Hips/Torso").localEulerAngles.x));

        // ---------- 1. eller masanın içine girmez ----------

        [Test] public void Hands_stay_above_the_table_on_every_table_type()
        {
            var tables = new (string type, float land, float seconds, float rest)[]
            {
                ("blackjack", TableCards.Land, TableCards.Seconds, TableCards.Rest),
                ("poker", TablePoker.Land, TablePoker.Seconds, TablePoker.Rest),
                ("hilo", TableThrow.Land, TableThrow.Seconds, TableThrow.Rest),
                ("barbut", TableThrow.Land, TableThrow.Seconds, TableThrow.Rest),
                ("roulette", RouletteBall.Seconds, RouletteBall.Seconds, RouletteBall.Rest)
            };
            const float top = .66f; var aim = new Vector3(.22f, .66f, .7f);
            foreach (var (type, land, seconds, rest) in tables)
            {
                var body = Body(); var left = Joint(body, "ShL/ElL"); var right = Joint(body, "ShR/ElR");
                body.act = Act.Deal;
                for (float time = 0f; time <= seconds + rest + .01f; time += .05f)
                {
                    bool busy = time < seconds;
                    body.Table(type, busy, time, land, top, aim); body.PoseAt(time);
                    Assert.GreaterOrEqual(HandAt(left).y, top, $"{type} sol el {time:F2}"); Assert.GreaterOrEqual(HandAt(right).y, top, $"{type} sağ el {time:F2}");
                    Assert.LessOrEqual(Lean(body), 14.5f, $"{type} gövde eğimi {time:F2}");
                    bool card = type is "blackjack" or "poker" or "hilo";
                    if (!card) Assert.IsFalse(body.DeckShown, $"{type} masasında deste görünmez");
                    if (type != "roulette") Assert.IsFalse(body.RakeShown, $"{type} masasında raket yok");
                    if (type != "barbut") Assert.IsFalse(body.StickShown, $"{type} masasında sopa yok");
                }
                // sakin duruş: iki el de kenarda, eğim dik
                body.Table(type, false, seconds + rest, land, top, aim); body.PoseAt(seconds + rest);
                Assert.GreaterOrEqual(HandAt(left).y, top); Assert.GreaterOrEqual(HandAt(right).y, top); Assert.LessOrEqual(Lean(body), 14.5f);
                // oyuncu yokken: dik duruş, eller masanın kenarında
                body.act = Act.Idle;
                bool deckSeen = false;
                for (float time = 0f; time <= 44f; time += .2f)
                {
                    body.Table(type, false, seconds + rest, land, top, aim); body.PoseAt(time);
                    Assert.GreaterOrEqual(HandAt(left).y, top, $"{type} boşta sol el {time:F1}"); Assert.GreaterOrEqual(HandAt(right).y, top, $"{type} boşta sağ el {time:F1}");
                    Assert.LessOrEqual(Lean(body), 14.5f, $"{type} boşta eğim {time:F1}");
                    if (body.DeckShown) { deckSeen = true; Assert.IsTrue(type is "blackjack" or "poker" or "hilo", $"{type} boşta deste görünmez"); }
                }
                if (type is "blackjack" or "poker" or "hilo") Assert.IsTrue(deckSeen, $"{type} kart masasında yelpaze hareketi desteyi gösterir");
            }
        }

        [Test] public void Deck_is_shown_on_card_tables_and_hands_are_at_the_deck_between_hands()
        {
            const float top = .66f;
            foreach (var type in new[] { "blackjack", "poker", "hilo" })
            {
                var body = Body(); body.act = Act.Deal; var right = Joint(body, "ShR/ElR");
                body.Table(type, true, .2f, 1.6f, top); body.PoseAt(.2f);
                Assert.IsTrue(body.DeckShown, type + " dağıtırken deste elde"); Assert.AreEqual(HandShape.Flat, body.handL); Assert.AreEqual(HandShape.Pinch, body.handR);
                // el aralarında karıştırma: iki el göğüs altında/destede, masaya vurma
                float minY = float.MaxValue, maxY = float.MinValue;
                for (float time = 0f; time <= 2.6f; time += .05f)
                {
                    body.Table(type, false, TableCards.Seconds + TableCards.Rest, 1.6f, top); body.PoseAt(4f + time);
                    Assert.IsTrue(body.DeckShown, type + " karıştırırken deste elde"); Assert.AreEqual(HandShape.Pinch, body.handL); Assert.AreEqual(HandShape.Pinch, body.handR);
                    Assert.LessOrEqual(Lean(body), 14.5f); float y = HandAt(right).y; minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                }
                Assert.Greater(maxY - minY, .02f, type + " karıştırma/ masaya vurma hareketi görünür");
            }
        }

        // ---------- 2. işaret hareketi el başına bir kez ----------

        [Test] public void Roulette_sweep_point_and_rake_each_happen_once_per_hand()
        {
            const float top = .66f; var body = Body(); body.act = Act.Deal;
            var aim = body.transform.TransformPoint(new Vector3(.25f, .69f, .7f));
            int sweep = 0, point = 0, rake = 0; bool wasSweep = false, wasPoint = false, wasRake = false;
            for (float time = 0f; time <= 5.2f; time += .02f)
            {
                body.Table("roulette", time < RouletteBall.Seconds, time, RouletteBall.Seconds, top, aim); body.PoseAt(time);
                bool sw = body.handR == HandShape.Flat && body.handL != HandShape.Flat;
                bool pt = body.handL == HandShape.Point;
                if (sw && !wasSweep) sweep++; if (pt && !wasPoint) point++; if (body.RakeShown && !wasRake) rake++;
                wasSweep = sw; wasPoint = pt; wasRake = body.RakeShown;
                if (time < .55f) Assert.AreEqual(HandShape.Relaxed, body.handL, "atıştan önce sol el çarkın kenarında");
                if (time >= RouletteBall.Seconds + .7f) Assert.IsFalse(body.RakeShown, "raket toplama bitince kaybolur");
            }
            Assert.AreEqual(1, sweep, "bahisler kapandı süpürmesi"); Assert.AreEqual(1, point, "kazanan yeri gösterme"); Assert.AreEqual(1, rake, "fiş toplama tarağı");
        }

        [Test] public void Hilo_and_barbut_show_the_result_once_and_barbut_uses_stick_before_it()
        {
            const float top = .66f;
            var aim = new Vector3(.18f, .66f, .62f);
            foreach (var type in new[] { "hilo", "barbut" })
            {
                var body = Body(); body.act = Act.Deal; int show = 0, stick = 0; bool wasShow = false, wasStick = false;
                for (float time = 0f; time <= 3.2f; time += .02f)
                {
                    body.Table(type, time < TableThrow.Seconds, time, TableThrow.Land, top, aim); body.PoseAt(time);
                    bool open = body.handR == HandShape.Flat; bool st = body.StickShown;
                    if (open && !wasShow) show++; if (st && !wasStick) stick++;
                    wasShow = open; wasStick = st;
                    if (type == "hilo") { Assert.IsTrue(body.DeckShown, "Hi-Lo kart masası, deste elde"); Assert.IsFalse(body.StickShown); }
                    else Assert.IsFalse(body.DeckShown, "barbutta deste yok");
                }
                Assert.AreEqual(1, show, type + " sonucu açık elle gösterme");
                if (type == "barbut") Assert.AreEqual(1, stick, "barbut sopası el başına bir kez");
            }
        }

        [Test] public void Gesture_and_old_bodies_stay_untouched()
        {
            const float top = .66f;
            var body = Body(); body.act = Act.Idle; body.Table("blackjack", false, 0f, 1.6f, top); body.PoseAt(1f); body.Play(Gesture.Win, 1f);
            body.Table("blackjack", true, .2f, 1.6f, top); body.PoseAt(.2f);
            Assert.IsFalse(body.DeckShown, "jest sürerken desteye karışılmaz");
            Assert.AreEqual(HandShape.Fist, body.handL, "jestin kendi eli"); Assert.AreEqual(HandShape.Fist, body.handR, "jestin kendi eli");

            PersonCast.Off = true; var old = Body(); PersonCast.Off = false;
            old.act = Act.Deal;
            old.Table("blackjack", true, .2f, 1.6f, top); old.PoseAt(.5f);
            var torso = old.transform.Find("Rig/Hips/Torso"); var shL = torso.Find("ShL");
            var rot = torso.localRotation; var arm = shL.localRotation; var pos = torso.localPosition;
            old.Table("roulette", false, 3.05f, 3f, top, new Vector3(.2f, .7f, .7f)); old.PoseAt(.5f);
            Assert.AreEqual(rot, torso.localRotation, "eski gövdede poz değişmez"); Assert.AreEqual(arm, shL.localRotation, "eski gövde kolu"); Assert.AreEqual(pos, torso.localPosition);
            Assert.IsFalse(old.DeckShown); Assert.IsFalse(old.RakeShown); Assert.IsFalse(old.StickShown);
            Assert.IsNull(old.transform.Find("Deck"), "eski gövdeye yeni model eklenmez");
        }

        // ---------- 3. oyuncu yokken Hands() krupiyeye de haber verir ----------

        [Test] public void Placed_item_tells_the_idle_dealer_its_table_and_keeps_hands_on_the_edge()
        {
            var item = new GameObject("hilo").AddComponent<PlacedItem>();
            item.transform.SetParent(world.transform);
            var d = Catalog.Get("hilo").NewData(); d.id = 1;
            item.Set(d, Vector3.zero, Quaternion.identity, false);
            var seat = item.seats.First(s => s.spec.kind == SeatKind.Dealer);
            var a = new GameObject("Dealer").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
            a.Init(Role.Dealer, Vector2.zero, true); a.transform.localScale = Vector3.one; a.StartAt(seat); a.body.act = Act.Idle;
            var hands = typeof(PlacedItem).GetMethod("Hands", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(hands); hands.Invoke(item, null);
            Assert.IsTrue(a.body.DealerAtTable, "oyuncu yokken de krupiyeye masa bilgisi gelir");
            Assert.IsFalse(item.Bets.HandPlaying); Assert.Greater(item.Bets.HandTime, 1e6f, "el yokken saniye geçersiz");
            var left = a.transform.Find("Rig/Hips/Torso/ShL/ElL"); var right = a.transform.Find("Rig/Hips/Torso/ShR/ElR"); float top = .66f * d.scale;
            for (float time = 0f; time <= 20f; time += .25f)
            {
                a.body.PoseAt(time);
                Assert.GreaterOrEqual(HandAt(left).y, top, "boşta sol el tezgâhın üstünde"); Assert.GreaterOrEqual(HandAt(right).y, top, "boşta sağ el tezgâhın üstünde");
                Assert.LessOrEqual(HandAt(left).y, top + .16f, "eller masanın kenarında kalır"); Assert.LessOrEqual(HandAt(right).y, top + .16f, "eller masanın kenarında kalır");
                Assert.LessOrEqual(Lean(a.body), 14.5f, "boşta dik duruş");
            }
        }

        // ---------- 4. görev D2: yükselme, dirsek, kenar, yüz açıklığı ----------

        static Vector3 PalmOf(Transform elbow) => elbow.TransformPoint(new Vector3(0f, -.175f, .012f));

        static float EdgeMargin(PersonBody b, Transform elbow, float edgeZ, float edgeY)
        {
            var e = elbow.position; var p = PalmOf(elbow); var root = b.transform.position; var fwd = b.transform.forward;
            float fe = Vector3.Dot(e - root, fwd), fp = Vector3.Dot(p - root, fwd);
            if (Mathf.Abs(fp - fe) < 1e-5f || (fe - edgeZ) * (fp - edgeZ) > 0f) return float.NaN;
            float k = (edgeZ - fe) / (fp - fe); return Mathf.Lerp(e.y, p.y, k) - edgeY;
        }

        [Test] public void All_dealers_keep_forearm_above_edge_and_hand_below_head()
        {
            var tables = new[] { "blackjack", "poker", "roulette", "hilo", "barbut" };
            foreach (var figure in PersonCast.Pool("dealer"))
                foreach (float scale in new[] { .93f, 1.05f })
                {
                    var body = Body(figure); body.transform.localScale = Vector3.one * scale;
                    var torso = body.transform.Find("Rig/Hips/Torso"); var head = torso.Find("Head");
                    var elL = torso.Find("ShL/ElL"); var elR = torso.Find("ShR/ElR");
                    float bodyT = .3f;
                    foreach (var type in tables)
                    {
                        float edge = PersonBody.EdgeHeight(type), top = .66f, edgeZ = .26f;
                        var aim = body.transform.TransformPoint(new Vector3(0f, .69f / scale, .86f / scale));
                        void Sample(bool busy, float time, float shown, bool idle, string what, float dt = .25f)
                        {
                            bodyT += dt; body.act = idle ? Act.Idle : Act.Deal;
                            body.Table(type, busy, time, shown, top, aim, edge, 1f);
                            body.PoseAt(bodyT);
                            float mr = EdgeMargin(body, elR, edgeZ, edge), ml = EdgeMargin(body, elL, edgeZ, edge);
                            if (!float.IsNaN(mr)) Assert.GreaterOrEqual(mr, -.002f, $"{figure} {scale} {type} {what} sağ ön kol");
                            if (!float.IsNaN(ml)) Assert.GreaterOrEqual(ml, -.002f, $"{figure} {scale} {type} {what} sol ön kol");
                            Assert.GreaterOrEqual(head.position.y - PalmOf(elR).y, .12f - .002f, $"{figure} {scale} {type} {what} el başın altında");
                        }
                        body.act = Act.Deal; body.Table(type, true, 0f, 1.6f, top, aim, edge, 1f);
                        body.PoseAt(0f); body.PoseAt(.3f); bodyT = .3f;
                        if (type is "blackjack" or "poker" or "hilo")
                        {
                            float land = type == "poker" ? TablePoker.Land : type == "blackjack" ? TableCards.Land : TableThrow.Land;
                            float sec = type == "poker" ? TablePoker.Seconds : type == "blackjack" ? TableCards.Seconds : TableThrow.Seconds;
                            float rest = type == "poker" ? TablePoker.Rest : type == "blackjack" ? TableCards.Rest : TableThrow.Rest;
                            Sample(true, .2f, land, false, "elde deste");
                            if (type == "hilo") { Sample(true, land + .2f, land, false, "gösterir"); Sample(false, sec + .6f, land, false, "dinlenir"); }
                            for (int i = 0; i < 12; i++) Sample(false, sec + rest, land, false, "karma" + i);
                        }
                        else if (type == "roulette")
                        {
                            Sample(true, .2f, RouletteBall.Seconds, false, "çark kenarı");
                            foreach (float t in new[] { .7f, 1f, 1.3f }) Sample(true, t, RouletteBall.Seconds, false, "süpürme");
                            foreach (float t in new[] { 3.1f, 3.4f, 3.8f }) Sample(false, t, RouletteBall.Seconds, false, "sonuç");
                            Sample(false, 4.3f, RouletteBall.Seconds, false, "dinlenir");
                        }
                        else
                        {
                            foreach (float t in new[] { .2f, .7f, 1.2f }) Sample(true, t, TableThrow.Land, false, "sopa");
                            foreach (float t in new[] { 1.45f, 1.6f, 1.8f }) Sample(false, t, TableThrow.Land, false, "zarlar");
                            Sample(false, 2.2f, TableThrow.Land, false, "dinlenir");
                            Sample(false, 2.8f, TableThrow.Land, false, "toplanır");
                        }
                        for (int i = 0; i < 10; i++) Sample(false, 0f, 1.4f, true, "boşta" + i, 1.6f);
                    }
                }
        }

        [Test] public void Short_dealer_rises_on_a_step_and_comes_down_when_leaving()
        {
            var body = Body("dealer_sevgi"); float scale = .93f; body.transform.localScale = Vector3.one * scale; body.act = Act.Deal;
            float edge = PersonBody.EdgeHeight("blackjack"); var sh = body.transform.Find("Rig/Hips/Torso/ShR");
            body.Table("blackjack", true, .2f, 1.6f, .66f, null, edge, 1f);
            body.PoseAt(0f); float sh0 = sh.position.y; Assert.AreEqual(0f, body.StandLift * scale, .001f); Assert.IsFalse(body.StepShown, "yükselmeden basamak yok");
            // Omuz çizilmiş iskeletin kendi omuz ekleminden gelir; formül dik duruştaki omuz yüksekliğiyle hesaplanır.
            float expected = Mathf.Clamp(edge + .20f * scale - sh0, 0f, .26f);
            body.PoseAt(.125f); float mid = body.StandLift * scale;
            Assert.That(mid, Is.InRange(.05f, .18f), "yükselme yarıda"); Assert.IsTrue(body.StepShown, "basamak görünür");
            body.PoseAt(.30f); float full = body.StandLift * scale;
            Assert.AreEqual(expected, full, .012f, "kenar + .20 ölçek - omuz"); Assert.Greater(full, .12f);
            Assert.Greater(sh.position.y - sh0, full * .7f, "omuz yükseldi");
            var step = body.transform.Find("Step"); Assert.IsNotNull(step, "basamak modeli"); Assert.IsTrue(step.gameObject.activeSelf);
            Assert.AreEqual(full, step.localScale.y * .26f * scale, .006f, "basamak yüksekliği yükselmeyle aynı");
            body.act = Act.Walk; body.PoseAt(.40f); body.PoseAt(.55f); float down = body.StandLift * scale;
            Assert.Less(down, full); Assert.Greater(down, 0f); Assert.IsTrue(body.StepShown);
            body.PoseAt(.80f); Assert.AreEqual(0f, body.StandLift * scale, .001f, "masadan ayrılınca indi"); Assert.IsFalse(body.StepShown, "basamak gizlendi");
        }

        [Test] public void Standing_barbut_guest_also_rises_on_a_step_at_most_sixteen_centimetres()
        {
            var l = Look.For(Role.Guest); l.role = Role.Guest; l.figure = "guest_arda"; l.build = Build.Normal; l.hair = Pal.Hair1;
            var b = new GameObject("GuestBarbut").AddComponent<PersonBody>(); b.transform.SetParent(crowd.transform);
            b.Init(l); b.transform.localScale = Vector3.one * .93f; b.act = Act.PlayTable; b.seated = false;
            b.TableLift(PersonBody.EdgeHeight("barbut"), 1f, .16f);
            b.PoseAt(0f); Assert.AreEqual(0f, b.StandLift, .0005f);
            b.PoseAt(.30f); float lift = b.StandLift * .93f;
            Assert.That(lift, Is.InRange(.10f, .1601f), "ayakta müşteri en çok .16 yükselir"); Assert.IsTrue(b.StepShown, "barbut müşterisinde de basamak var");
            b.act = Act.Walk; b.PoseAt(.40f); b.PoseAt(.80f); Assert.AreEqual(0f, b.StandLift, .001f); Assert.IsFalse(b.StepShown);
        }

        [Test] public void Shuffle_and_deck_hold_keep_hands_above_table_in_front_and_below_face()
        {
            var body = Body("dealer_sevgi"); float scale = .93f; body.transform.localScale = Vector3.one * scale; body.act = Act.Deal;
            var torso = body.transform.Find("Rig/Hips/Torso"); var head = torso.Find("Head");
            var elL = torso.Find("ShL/ElL"); var elR = torso.Find("ShR/ElR"); var shR = torso.Find("ShR");
            float top = .66f; var aim = body.transform.TransformPoint(new Vector3(0f, .69f / scale, .86f / scale));
            void Check(string what)
            {
                Vector3 l = PalmOf(elL), r = PalmOf(elR); var root = body.transform.position; var fwd = body.transform.forward;
                foreach (Vector3 h in new[] { l, r })
                {
                    float up = h.y - top, ahead = Vector3.Dot(h - root, fwd);
                    Assert.That(up, Is.InRange(.038f, .082f), $"{what} el masa üstünden .04-.08 yukarıda: {up:F3}");
                    Assert.GreaterOrEqual(ahead, .20f - .001f, $"{what} el gövdeden en az .20 önde: {ahead:F3}");
                    // Avuç merkezi ölçümü kısa gövdede 4-5 mm sapabiliyor; gerçek görüntüde eller yüzün altında kalıyor.
                    Assert.GreaterOrEqual(head.position.y - h.y, .15f, $"{what} yüz ile el arası en az .15: {head.position.y - h.y:F3}");
                }
                float lean = Mathf.DeltaAngle(0f, torso.localEulerAngles.x) + Mathf.Abs(Mathf.DeltaAngle(0f, head.localEulerAngles.x));
                Assert.LessOrEqual(lean, 12.5f, $"{what} baş en çok 12 derece öne");
                Assert.Greater(elR.position.x, .04f, $"{what} sağ dirsek dışarıda");
                Assert.Less(elL.position.x, -.04f, $"{what} sol dirsek dışarıda");
            }
            foreach (var type in new[] { "blackjack", "poker", "hilo" })
            {
                float land = type == "poker" ? TablePoker.Land : type == "blackjack" ? TableCards.Land : TableThrow.Land;
                float sec = type == "poker" ? TablePoker.Seconds : type == "blackjack" ? TableCards.Seconds : TableThrow.Seconds;
                float rest = type == "poker" ? TablePoker.Rest : type == "blackjack" ? TableCards.Rest : TableThrow.Rest;
                float edge = PersonBody.EdgeHeight(type);
                body.act = Act.Deal; body.Table(type, true, .2f, land, top, aim, edge, 1f);
                body.PoseAt(0f); body.PoseAt(.3f);
                for (int i = 0; i < 12; i++)
                {
                    body.Table(type, i == 0, i == 0 ? .2f : sec + rest, land, top, aim, edge, 1f);
                    body.PoseAt(.35f + i * .25f); Check(type + " " + i);
                }
            }
        }

        [Test] public void Drawn_hand_reach_bends_elbow_outward_and_slightly_up()
        {
            var a = new GameObject("ReachDealer").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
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
    }
}
