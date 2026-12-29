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

        /// Zar bardağı, fanus ve bingo çağırıcısı kart dağıtmaz (#1172).
        [Test] public void Dice_and_bingo_dealers_never_hold_cards()
        {
            foreach (var type in new[] { "overunder", "sicbo", "bingo" })
            {
                var body = Body(); body.act = Act.Deal; bool ball = false;
                for (float time = 0; time <= 4; time += .05f)
                {
                    body.Table(type, time < 2.6f, time, 1.2f, .66f, new Vector3(0, .66f, .7f)); body.PoseAt(time);
                    Assert.IsFalse(body.DeckShown, type + " deste"); Assert.IsFalse(body.RakeShown, type + " raket"); Assert.IsFalse(body.StickShown, type + " sopa");
                    Assert.LessOrEqual(Lean(body), 14.5f, type + " eğim"); ball |= body.BallShown;
                }
                Assert.AreEqual(type == "bingo", ball, type + " çekilen topu gösterir"); Assert.IsFalse(body.BallShown, type + " topu bırakır");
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
                Bounds way = default;
                for (float time = 0f; time <= 2.6f; time += .05f)
                {
                    body.Table(type, false, TableCards.Seconds + TableCards.Rest, 1.6f, top); body.PoseAt(4f + time);
                    Assert.IsTrue(body.DeckShown, type + " karıştırırken deste elde"); Assert.AreEqual(HandShape.Pinch, body.handL); Assert.AreEqual(HandShape.Pinch, body.handR);
                    Assert.LessOrEqual(Lean(body), 14.5f); if (time == 0f) way = new Bounds(HandAt(right), Vector3.zero); else way.Encapsulate(HandAt(right));
                }
                Assert.Greater(way.size.y, .008f, type + " desteyi masaya vurur"); Assert.Greater(way.size.magnitude, .04f, type + " karıştırma/ masaya vurma hareketi görünür");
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
                            Assert.GreaterOrEqual(head.position.y - PalmOf(elR).y, (what == "çark kenarı" ? .09f : .12f) - .002f, $"{figure} {scale} {type} {what} el başın altında");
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

        /// #771: iki el arasındaki kısa boşlukta deste bütündür, masa beklerse ayrılır, köşeleri biner ve yeniden birleşir.
        [Test] public void Dealer_squares_the_deck_first_and_shuffles_only_when_the_table_waits()
        {
            var body = Body(); body.act = Act.Deal; const float top = .66f;
            body.Table("blackjack", true, .2f, TableCards.Land, top); body.PoseAt(0f); body.PoseAt(.3f); Assert.AreEqual(0f, body.PackGap);
            float shut = 0, widest = 0; int splits = 0; bool open = false;
            for (float at = 0f; at < .75f + 2 * 2.6f - .02f; at += .02f)
            {
                body.Table("blackjack", false, TableCards.Seconds + TableCards.Rest, TableCards.Land, top); body.PoseAt(.4f + at);
                Assert.IsTrue(body.DeckShown);
                bool now = body.PackGap > .025f; /* köprüde de biraz aralanır */ if (now && !open) { splits++; if (splits == 1) shut = at; }
                open = now; widest = Mathf.Max(widest, body.PackGap);
            }
            Assert.Greater(shut, .69f, "iki el arasında (0,69 sn) deste ayrılmaz"); Assert.AreEqual(2, splits, "her karmada bir kez ayrılır");
            Assert.Greater(widest, .03f); Assert.IsFalse(open, "sonunda bütündür");
            body.Table("blackjack", true, .2f, TableCards.Land, top); body.PoseAt(9f); Assert.AreEqual(0f, body.PackGap, "yeni elde deste bütün");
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

        // ---------- 5. görev D3: barbut sopası ----------

        static float SegDistance(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a; float len2 = ab.sqrMagnitude;
            float k = len2 < 1e-9f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2);
            return (p - (a + ab * k)).magnitude;
        }

        /// Sopa korkuluğun z aralığından geçiyorsa en alçak noktası (dünya y); geçmiyorsa NaN.
        static float StickOverRail(PersonBody b, float z0, float z1, out bool over)
        {
            over = false; var st = b.transform.Find("Stick"); if (!st) return float.NaN;
            Vector3 fwd = b.transform.forward, root = b.transform.position, a = st.position, t = b.StickTip;
            float az = Vector3.Dot(a - root, fwd), tz = Vector3.Dot(t - root, fwd), low = float.NaN;
            foreach (float z in new[] { z0, z1 })
                if (Mathf.Abs(tz - az) > 1e-6f)
                {
                    float k = (z - az) / (tz - az);
                    if (k >= 0f && k <= 1f) { float y = Mathf.Lerp(a.y, t.y, k); low = float.IsNaN(low) ? y : Mathf.Min(low, y); over = true; }
                }
            if (az >= z0 && az <= z1) { low = float.IsNaN(low) ? a.y : Mathf.Min(low, a.y); over = true; }
            if (tz >= z0 && tz <= z1) { low = float.IsNaN(low) ? t.y : Mathf.Min(low, t.y); over = true; }
            return low;
        }

        static Vector3 HeadCenter(PersonBody b, Transform head) => head.position + b.transform.up * .06f * b.transform.lossyScale.y;

        void StickChecks(PersonBody body, Transform head, float railTop, float top, string what)
        {
            Assert.IsTrue(body.StickShown, what + " sopa görünür");
            var stick = body.transform.Find("Stick"); Assert.IsNotNull(stick, what + " sopa modeli");
            Vector3 tip = body.StickTip, baseAt = stick.position, hd = head.position;
            Assert.GreaterOrEqual(tip.y, top, what + " sopa ucu masa yüzünün üstünde");
            Assert.GreaterOrEqual(SegDistance(baseAt, tip, hd), .14f, what + " sopa baş eklemine 14 cm'den yakın");
            Assert.GreaterOrEqual(SegDistance(baseAt, tip, HeadCenter(body, head)), .14f, what + " sopa baş merkezine 14 cm'den yakın");
            float low = StickOverRail(body, .2425f, .3375f, out bool over);
            if (over) Assert.GreaterOrEqual(low, railTop + .004f, what + " sopa korkuluğun üstünden geçer");
        }

        [Test]
        public void Barbut_stick_sweeps_over_the_rail_across_the_table_and_pulls_back()
        {
            const float top = .66f, land = TableThrow.Land, sec = TableThrow.Seconds, rest = TableThrow.Rest, edge = .8325f;
            var body = Body("dealer_kerem"); body.act = Act.Deal;
            var aim = new Vector3(0f, top + .03f, .86f);
            var torso = body.transform.Find("Rig/Hips/Torso"); var head = torso.Find("Head");
            var elR = torso.Find("ShR/ElR");
            float minX = float.MaxValue, maxX = float.MinValue, yawMin = float.MaxValue, yawMax = float.MinValue;
            for (int i = 0; i <= 68; i++) // zar atılırken: 0 - 1.36 s
            {
                float time = i * .02f;
                body.Table("barbut", true, time, land, top, aim); body.PoseAt(time);
                StickChecks(body, head, edge, top, $"süpürme {time:F2}");
                Vector3 tip = body.StickTip;
                Assert.That(tip.y - top, Is.InRange(0f, .06f), $"uç masa yüzünün 0-6 cm üstünde {time:F2}");
                float mr = EdgeMargin(body, elR, .26f, edge);
                if (!float.IsNaN(mr)) Assert.GreaterOrEqual(mr, -.002f, $"sağ ön kol korkuluğun üstünde {time:F2}");
                if (time >= TableThrow.Push)
                {
                    minX = Mathf.Min(minX, tip.x); maxX = Mathf.Max(maxX, tip.x);
                    float yaw = Mathf.DeltaAngle(0f, torso.localEulerAngles.y);
                    yawMin = Mathf.Min(yawMin, yaw); yawMax = Mathf.Max(yawMax, yaw);
                }
            }
            Assert.That(maxX - minX, Is.GreaterThanOrEqualTo(.25f), "sopa ucu soldan sağa en az 25 cm süpürür");
            Assert.That(yawMax - yawMin, Is.GreaterThanOrEqualTo(8f), "zar atılırken gövde hafif döner");

            // Sonuç: sağ açık el zarları gösterir, sopa masada kalır; sonra sol elde geri çekilir.
            body.Table("barbut", true, land, land, top, aim); body.PoseAt(land);
            Assert.AreEqual(HandShape.Flat, body.handR, "sonucu açık elle gösterir"); Assert.IsTrue(body.StickShown, "gösterirken sopa elde");
            Vector3 shownTip = body.StickTip;
            Assert.Greater(Vector3.Dot(shownTip - body.transform.position, body.transform.forward), .6f, "sopa ucu masada zarların yanında");
            for (int i = 1; i <= 22; i++)
            {
                float time = land + i * .02f;
                body.Table("barbut", i * .02f <= sec - land + .001f, time, land, top, aim); body.PoseAt(time);
                StickChecks(body, head, edge, top, $"sonuç {time:F2}");
            }
            body.Table("barbut", false, sec, land, top, aim); body.PoseAt(sec);
            Vector3 backTip = body.StickTip;
            Assert.Less(Vector3.Dot(backTip - body.transform.position, body.transform.forward), .40f, "sonuçtan sonra sopa geri çekilir");
            Assert.Greater(backTip.y - top, .40f, "sopa geri çekilince yukarı kalkar");
        }

        [Test]
        public void Barbut_idle_dealer_holds_stick_and_keeps_moving_and_scanning()
        {
            const float top = .66f, land = TableThrow.Land, sec = TableThrow.Seconds, rest = TableThrow.Rest, edge = .8325f;
            var body = Body(); body.act = Act.Idle;
            var aim = new Vector3(0f, top + .03f, .86f);
            var torso = body.transform.Find("Rig/Hips/Torso"); var head = torso.Find("Head");
            var right = torso.Find("ShR/ElR"); var left = torso.Find("ShL/ElL");
            Vector3 first = Vector3.zero, firstTip = Vector3.zero; float moved = 0f, tipMoved = 0f, yawMin = float.MaxValue, yawMax = float.MinValue, headMin = float.MaxValue, headMax = float.MinValue;
            for (int i = 0; i <= 100; i++) // 10 saniye boşta
            {
                float time = i * .1f;
                body.Table("barbut", false, sec + rest, land, top, aim); body.PoseAt(time);
                Assert.IsTrue(body.StickShown, $"boşta sopa görünür {time:F1}");
                Assert.AreEqual(HandShape.Fist, body.handR, "sopa sağ elde");
                Vector3 palm = PalmOf(right), tip = body.StickTip;
                if (i == 0) { first = palm; firstTip = tip; }
                moved = Mathf.Max(moved, (palm - first).magnitude); tipMoved = Mathf.Max(tipMoved, (tip - firstTip).magnitude);
                Assert.GreaterOrEqual(PalmOf(left).y, top, "sol el korkulukta, masa üstünde");
                Assert.LessOrEqual(Lean(body), 14.5f, "boşta dik duruş");
                StickChecks(body, head, edge, top, $"boşta {time:F1}");
                float yaw = Mathf.DeltaAngle(0f, torso.localEulerAngles.y);
                yawMin = Mathf.Min(yawMin, yaw); yawMax = Mathf.Max(yawMax, yaw);
                float headYaw = Mathf.DeltaAngle(0f, head.localEulerAngles.y);
                headMin = Mathf.Min(headMin, headYaw); headMax = Mathf.Max(headMax, headYaw);
            }
            Assert.GreaterOrEqual(moved, .03f, "sağ el 10 saniyede kıpırdar");
            Assert.GreaterOrEqual(tipMoved, .05f, "sopa ucu da kıpırdar");
            Assert.GreaterOrEqual(yawMax - yawMin, 8f, "gövde ağırlık değiştirir");
            Assert.GreaterOrEqual(headMax - headMin, 25f, "baş masayı soldan sağa süzer");
        }

        [Test]
        public void All_dealers_swing_barbut_stick_over_the_rail_clear_of_head()
        {
            const float top = .66f, edge = .8325f;
            foreach (var figure in PersonCast.Pool("dealer"))
                foreach (float scale in new[] { .93f, 1.05f })
                {
                    var body = Body(figure); body.transform.localScale = Vector3.one * scale;
                    var torso = body.transform.Find("Rig/Hips/Torso"); var head = torso.Find("Head");
                    var elL = torso.Find("ShL/ElL"); var elR = torso.Find("ShR/ElR");
                    var aim = body.transform.TransformPoint(new Vector3(0f, .69f / scale, .86f / scale));
                    // Basamak önce çıkar: ilk örnekte gövde henüz yükselmiş olsun (el başın altında kuralı).
                    body.act = Act.Deal; body.Table("barbut", false, 2.5f, TableThrow.Land, top, aim, edge, 1f); body.PoseAt(.3f);
                    float bodyT = .3f;
                    void Sample(bool busy, float time, bool idle, string what, float dt = .25f)
                    {
                        bodyT += dt; body.act = idle ? Act.Idle : Act.Deal;
                        body.Table("barbut", busy, time, TableThrow.Land, top, aim, edge, 1f); body.PoseAt(bodyT);
                        StickChecks(body, head, edge, top, $"{figure} {scale} {what}");
                        float mr = EdgeMargin(body, elR, .26f, edge), ml = EdgeMargin(body, elL, .26f, edge);
                        if (!float.IsNaN(mr)) Assert.GreaterOrEqual(mr, -.002f, $"{figure} {scale} {what} sağ ön kol korkuluğun üstünde");
                        if (!float.IsNaN(ml)) Assert.GreaterOrEqual(ml, -.002f, $"{figure} {scale} {what} sol ön kol korkuluğun üstünde");
                        Assert.GreaterOrEqual(head.position.y - PalmOf(elR).y, .12f - .002f, $"{figure} {scale} {what} sağ el başın altında");
                    }
                    Sample(true, .2f, false, "süpürür"); Sample(true, .7f, false, "süpürür orta"); Sample(true, 1.2f, false, "süpürür son");
                    Sample(false, 1.45f, false, "gösterir"); Sample(false, 1.7f, false, "gösterir orta"); Sample(false, 1.83f, false, "geri çeker");
                    Sample(false, 2.2f, false, "dinlenir"); Sample(false, 2.8f, false, "el arası");
                    for (int i = 0; i < 8; i++) Sample(false, 0f, true, "boşta" + i, 1.3f);
                }
        }

        [Test]
        public void HandReach_taking_right_hand_leaves_barbut_stick_in_left_hand()
        {
            const float top = .66f, edge = .8325f;
            var a = new GameObject("ReachBarbutDealer").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
            a.Init(Role.Dealer, Vector2.zero, true); a.transform.localScale = Vector3.one; a.body.act = Act.Deal;
            var aim = new Vector3(0f, top + .03f, .86f);
            var target = a.transform.position + a.transform.forward * .25f + Vector3.up * (top + .06f);
            HandReach h = null; bool took = false;
            var elL = a.transform.Find("Rig/Hips/Torso/ShL/ElL");
            // El aralarında: HandReach sağ eli fişe alınca sopa sol elde dik durur, kaybolmaz.
            for (int i = 0; i < 30; i++)
            {
                a.body.Table("barbut", false, 2.5f, TableThrow.Land, top, aim, edge, 1f);
                a.body.PoseAt(2.5f + i * .02f);
                h = HandReach.To(a, target); took |= h.enabled; h.Step(.02f);
            }
            Assert.IsTrue(took && h.enabled, "HandReach sağ eli aldı");
            var stick = a.transform.Find("Stick");
            Assert.IsTrue(a.body.StickShown, "sopa kaybolmaz, sol elde durur"); Assert.AreEqual(HandShape.Fist, a.body.handL, "sol el sopayı tutar");
            Assert.Less((stick.position - HandAt(elL)).magnitude, .03f, "sopa sol avuçta kalır");

            // Zar atılırken de sağ el HandReach'te olsa sopa sol elde süpürmeye devam eder.
            for (int i = 0; i < 24; i++)
            {
                a.body.Table("barbut", true, .7f, TableThrow.Land, top, aim, edge, 1f);
                a.body.PoseAt(.7f + i * .02f);
                h = HandReach.To(a, target); h.Step(.02f);
            }
            Assert.IsTrue(a.body.StickShown, "süpürürken sopa elde"); Assert.AreEqual(HandShape.Fist, a.body.handL, "süpürürken sol el sopada");
            Assert.That(a.body.StickTip.y - top, Is.InRange(0f, .06f), "süpürürken uç masa yüzünde");
        }

        [Test]
        public void Barbut_real_flow_releases_hand_reach_between_hands_and_keeps_stick_away_from_head()
        {
            const float top = .66f; float edge = PersonBody.EdgeHeight("barbut"); const float dt = .02f;
            var item = new GameObject("barbut").AddComponent<PlacedItem>(); item.transform.SetParent(world.transform);
            var d = Catalog.Get("barbut").NewData(); d.id = 7; item.Set(d, Vector3.zero, Quaternion.identity, false);
            var seat = item.seats.First(s => s.spec.kind == SeatKind.Dealer);
            var a = new GameObject("Dealer").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
            a.Init(Role.Dealer, Vector2.zero, true); a.transform.localScale = Vector3.one; a.StartAt(seat); a.body.act = Act.Deal;
            var bets = item.Bets; Assert.IsNotNull(bets, "barbut masası fişleri");
            var hands = typeof(PlacedItem).GetMethod("Hands", BindingFlags.Instance | BindingFlags.NonPublic); Assert.IsNotNull(hands);
            var taken = new bool[bets.Count];
            var head = a.transform.Find("Rig/Hips/Torso/Head");
            var elR = a.transform.Find("Rig/Hips/Torso/ShR/ElR");
            float time = 0f, minHead = float.MaxValue; HandReach hr = null; bool reached = false; Transform stick = null;
            void Frame(int n = 1)
            {
                for (int i = 0; i < n; i++)
                {
                    time += dt; bets.Step(dt, taken); hands.Invoke(item, null); a.body.PoseAt(time);
                    hr = a.GetComponent<HandReach>(); if (hr) { hr.Step(dt); reached |= hr.Reaching; }
                    Assert.IsTrue(a.body.StickShown, $"sopa görünür {time:F2}");
                    stick = a.transform.Find("Stick"); Assert.IsNotNull(stick, $"sopa modeli {time:F2}");
                    Vector3 baseAt = stick.position, tip = a.body.StickTip;
                    float gap = SegDistance(baseAt, tip, HeadCenter(a.body, head));
                    minHead = Mathf.Min(minHead, gap);
                    Assert.GreaterOrEqual(gap, .14f, $"sopa baş merkezine 14 cm'den yakın {time:F2} ({gap:F3})");
                    Assert.GreaterOrEqual(SegDistance(baseAt, tip, head.position), .14f, $"sopa baş eklemine yakın {time:F2}");
                }
            }
            Frame(20); // el arası, oyuncu yokken: sopa sağ elde, ucu dışa-yukarı eğik
            Assert.IsTrue(hr == null || !hr.Reaching, "el arasında HandReach uzanmıyor");
            Assert.AreEqual(HandShape.Fist, a.body.handR, "el arasında sopa sağ elde");
            Assert.Less((stick.position - HandAt(elR)).magnitude, .03f, "sopa sağ avuçta");
            Vector3 p0 = a.transform.InverseTransformPoint(HandAt(elR)), t0 = a.transform.InverseTransformPoint(a.body.StickTip);
            Assert.Greater(t0.x, p0.x + .15f, "boşta sopa ucu dışa eğik"); Assert.Greater(t0.y, p0.y + .20f, "boşta sopa ucu yukarı eğik");

            taken[0] = true; Frame(3);
            Assert.IsFalse(bets.InHand(0), "oyuncu oturdu, el daha başlamadı");
            Assert.IsFalse(bets.DealerReach, "boş masada krupiyenin eli uzanmaz");
            bets.Played(0, 9); // yeni el: kasa kazandı, oyuncu kaybetti → bahis kasaya çekilir
            bool sawBusy = false, sawResult = false, sawCollect = false;
            for (int i = 0; i < 160; i++)
            {
                bool reaching = hr && hr.Reaching; Frame();
                if (bets.HandPlaying && bets.HandTime > TableThrow.Push + .1f && bets.HandTime < TableThrow.Land)
                {
                    sawBusy = true;
                    Assert.IsFalse(hr && hr.Reaching, "zar atılırken krupiyenin eli zara gitmez");
                    Assert.AreEqual(HandShape.Fist, a.body.handL, "süpürürken sopa sol elde");
                }
                if (bets.HandPlaying && bets.HandTime >= TableThrow.Land && bets.HandTime < TableThrow.Seconds)
                {
                    sawResult = true; Assert.AreEqual(HandShape.Flat, a.body.handR, "sonucu açık elle gösterir");
                }
                if (!bets.HandPlaying && bets.DealerReach) // toplama penceresi: el fişlere gider, sopa sol elde dışa eğik
                {
                    Assert.IsNotNull(hr, "fiş toplarken HandReach var"); Assert.IsTrue(hr.Reaching, "fiş toplarken el gerçekten uzanıyor");
                    if (reaching) { sawCollect = true; Assert.AreEqual(HandShape.Fist, a.body.handL, "fiş toplarken sopa sol elde"); }
                }
            }
            Assert.IsTrue(sawBusy, "zar atışı görüldü"); Assert.IsTrue(sawResult, "sonuç gösterildi"); Assert.IsTrue(sawCollect, "fiş toplama görüldü");
            Frame(30); // el arası (tur dinlenmesi)
            Assert.IsFalse(bets.DealerReach, "el arasında krupiyenin uzanacak işi yok");
            Assert.IsFalse(hr && hr.Reaching, "el arasında HandReach bırakmış");
            Assert.AreEqual(HandShape.Fist, a.body.handR, "el arasında sopa yine sağ elde");
            Assert.IsTrue(a.body.StickShown, "el arasında sopa görünür");
            Assert.Less((stick.position - HandAt(elR)).magnitude, .04f, "sopa sağ avuçta");
            Vector3 lp = a.transform.InverseTransformPoint(HandAt(elR)), lt = a.transform.InverseTransformPoint(a.body.StickTip);
            Assert.Greater(lt.x, lp.x + .15f, "el arasında sopa ucu dışa eğik"); Assert.Greater(lt.y, lp.y + .20f, "el arasında sopa ucu yukarı eğik");
            Assert.GreaterOrEqual(minHead, .14f, "bütün akışta sopa baş merkezine 14 cm'den uzak");
            Assert.IsTrue(reached, "HandReach gerçekten uzandı");
        }
    }
}
