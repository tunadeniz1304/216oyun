using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Müşterinin küçük hareketleri (görev E, PersonGuest).
    public class PersonGuestTests
    {
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd; Random.State dice;

        [SetUp] public void Up()
        {
            PersonCast.Off = false; Game.Close(); dice = Random.state; oldWorld = World.I; oldCrowd = Crowd.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            var g = Make.Day(new Staff());
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
        }

        [TearDown] public void Down()
        {
            PersonCast.Off = false; Game.Close(); Random.state = dice;
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        static Look LookFor(string figure, Role role = Role.Guest, Build build = Build.Normal)
        {
            var l = Look.For(role);
            l.role = role; l.figure = figure; l.hair = Pal.Hair1; l.build = build;
            l.style = Hair.Short; l.beard = false; l.mustache = false; l.glasses = false; l.hat = Hat.None; l.skirt = false;
            return l;
        }

        PersonBody Body(Look l, string name = "Body")
        {
            var b = new GameObject(name).AddComponent<PersonBody>();
            b.transform.SetParent(crowd.transform);
            b.Init(l); b.PoseAt(0f); return b;
        }

        static Transform Joint(PersonBody b, string name) => b.GetComponentsInChildren<Transform>().First(t => t.name == name);

        /// Masanın türünü yazar (PersonGuest.tableType).
        static void SetTable(PersonBody b, string type) => b.tableType = type;

        [Test] public void Ten_minutes_has_quiet_calm_and_varied_small_moves()
        {
            var table = Body(LookFor("guest_onur")); table.act = Act.PlayTable; table.seated = true; table.seatHeight = .45f; SetTable(table, "blackjack");
            var slot = Body(LookFor("guest_ece")); slot.act = Act.PlaySlot; slot.seated = true; slot.seatHeight = .45f;
            var stand = Body(LookFor("guest_arda")); stand.act = Act.Idle;
            var bar = Body(LookFor("guest_emir")); bar.act = Act.Drink; bar.seated = true; bar.seatHeight = .68f;
            var lounge = Body(LookFor("guest_buse")); lounge.act = Act.Sit; lounge.seated = true; lounge.seatHeight = .42f;
            var line = Body(LookFor("guest_defne"), "InLine"); line.act = Act.Idle;

            var bodies = new[] { table, slot, stand, bar, lounge, line };
            var seen = bodies.Select(_ => new HashSet<string>()).ToArray();
            var calm = new int[bodies.Length]; int total = 0;
            const float step = .2f;
            for (float t = 0f; t < 600f; t += step)
            {
                total++;
                string busy = null;
                for (int i = 0; i < bodies.Length; i++)
                {
                    var b = bodies[i]; b.PoseAt(t);
                    var now = b.LifeNow;
                    if (now == null) calm[i]++; else { seen[i].Add(now); Assert.AreNotEqual(busy, now, $"iki kişi aynı anda aynı harekette: {now} ({t:0.0})"); busy = now; }
                }
            }
            for (int i = 0; i < bodies.Length; i++)
            {
                Assert.Greater(calm[i], total * .5f, bodies[i].look.figure + " çoğu zaman sakin değil");
                Assert.GreaterOrEqual(seen[i].Count, 4, bodies[i].look.figure + " az hareket çeşidi: " + string.Join(",", seen[i]));
            }
            Assert.IsTrue(seen[0].Contains(PersonBody.LifeCardCheck), "blackjack masasında kartının ucuna bakma yok");
            Assert.IsFalse(stand.LifeNow != null && seen[2].Contains(PersonBody.LifeCardCheck), "ayakta kart bakma olmaz");
        }

        [Test] public void Table_moves_keep_hands_on_table_and_chips_only_show_while_playing()
        {
            var b = Body(LookFor("guest_ferit"));
            b.act = Act.PlayTable; b.seated = true; b.seatHeight = .45f; SetTable(b, "blackjack");
            var elL = Joint(b, "ElL"); var elR = Joint(b, "ElR");
            var palm = new Vector3(0f, -.175f, .012f);
            bool chipsSeen = false;
            for (float t = 0f; t < 180f; t += .1f)
            {
                b.PoseAt(t);
                var now = b.LifeNow;
                if (now == PersonBody.LifeChips) chipsSeen = true;
                Assert.AreEqual(now == PersonBody.LifeChips, b.ChipsShown, $"fiş yalnız hareket sürerken görünür ({t:0.0})");
                var l = b.transform.InverseTransformPoint(elL.TransformPoint(palm));
                var r = b.transform.InverseTransformPoint(elR.TransformPoint(palm));
                if (now == PersonBody.LifeLeanBack)
                {
                    // niyet değişmedi: eller gövdenin içine ya da sandalyenin altına girmez; tepe noktada kucakta (yeni test ölçer)
                    Assert.Greater(l.y, .50f, $"LeanBack sol el sandalyenin altında ({t:0.0})");
                    Assert.Greater(r.y, .50f, $"LeanBack sağ el sandalyenin altında ({t:0.0})");
                }
                else
                {
                    Assert.GreaterOrEqual(l.y, .70f, $"sol el masanın altında ({t:0.0}, {now})");
                    Assert.GreaterOrEqual(r.y, .70f, $"sağ el masanın altında ({t:0.0}, {now})");
                }
                Assert.Greater(l.z, .05f, $"sol el gövdenin içinde ({t:0.0}, {now})");
                Assert.Greater(r.z, .05f, $"sağ el gövdenin içinde ({t:0.0}, {now})");
                if (now != PersonBody.LifeLeanBack) Forearm(b, l, r, elL, elR, .2f, .66f, $"{t:0.0} {now}");
            }
            Assert.IsTrue(chipsSeen, "fişle oynama hiç gelmedi");
        }

        static Vector3 PalmAt(PersonBody b, bool right) => (right ? Joint(b, "ElR") : Joint(b, "ElL")).TransformPoint(new Vector3(0f, -.175f, .012f));

        /// Ön kol masa/tezgâh kenarını geçiyorsa kenar hizasında üstten geçmeli, alttan değil.
        static void Forearm(PersonBody b, Vector3 palmL, Vector3 palmR, Transform elL, Transform elR, float edge, float top, string msg, bool both = true)
        {
            void One(Transform el, string side)
            {
                Vector3 e = b.transform.InverseTransformPoint(el.position);
                Vector3 p = b.transform.InverseTransformPoint(el.TransformPoint(new Vector3(0f, -.175f, .012f)));
                if ((e.z < edge && p.z > edge) || (e.z > edge && p.z < edge))
                {
                    float u = (edge - e.z) / (p.z - e.z), y = e.y + (p.y - e.y) * u;
                    Assert.GreaterOrEqual(y, top - .002f, $"{msg} {side}: ön kol kenardan aşağıda geçiyor ({y - top:0.000})");
                }
            }
            One(elL, "sol"); if (both) One(elR, "sağ");
        }

        [Test] public void Bar_stool_lifts_guest_and_forearms_pass_above_counter()
        {
            var figs = PersonCast.Everyone.Where(f => f.StartsWith("guest_") || f.StartsWith("local_") || f.StartsWith("gambler_") || f.StartsWith("tourist_") || f.StartsWith("whale_") || f.StartsWith("vip_")).Take(20).ToArray();
            Assert.GreaterOrEqual(figs.Length, 20, "yeterince figür yok");
            for (int i = 0; i < 20; i++)
            {
                float bs = .93f + (i % 5) * .03f, isc = .93f + ((i * 2) % 5) * .03f;
                var b = Body(LookFor(figs[i]));
                b.transform.localScale = Vector3.one * bs;
                b.seatHeight = .75f * isc / bs; b.barTop = Shapes.BarTop * isc; b.act = Act.Drink; b.seated = true;
                float top = b.barTop / b.transform.lossyScale.y, edge = .25f * isc / bs;
                var hip = Joint(b, "Hips"); var sh = Joint(b, "ShR"); var head = Joint(b, "Head");
                float baseHip = b.seatHeight + .085f, minMouth = 9f;
                for (float t = 0f; t < 14f; t += .2f)
                {
                    b.PoseAt(t);
                    float margin = b.transform.InverseTransformPoint(sh.position).y - top;
                    float lift = b.transform.InverseTransformPoint(hip.position).y - baseHip;
                    // Hareketin sırası her koşuda değişir; sınırlarda gözle seçilmeyen yarım santim pay var.
                    Assert.That(margin, Is.GreaterThanOrEqualTo(.135f), $"{figs[i]} {bs}/{isc} t={t:0.0}: omuz tezgâhın üstünde değil ({margin:0.000})");
                    // kısa çizilmiş figürlerde omuz .14 kalsın diye yükselme sınırı .22 (3. tur kararı)
                    Assert.That(lift, Is.InRange(-.002f, .221f), $"{figs[i]} t={t:0.0}: yükselme {lift:0.000}");
                    foreach (var name in new[] { "ElL", "ElR" })
                    {
                        Vector3 e = b.transform.InverseTransformPoint(Joint(b, name).position);
                        Assert.GreaterOrEqual(e.y, top - .008f, $"{figs[i]} {bs}/{isc} t={t:0.0} {name}: dirsek tezgâhın altında ({e.y - top:0.000})");
                    }
                    Vector3 pr = b.transform.InverseTransformPoint(PalmAt(b, true)), pl = b.transform.InverseTransformPoint(PalmAt(b, false));
                    Vector3 mouth = head.TransformPoint(new Vector3(0f, .109f, .174f));
                    float md = (b.GlassAt - mouth).magnitude; if (md < minMouth) minMouth = md;
                    var elL = Joint(b, "ElL"); var elR = Joint(b, "ElR");
                    Forearm(b, pl, pr, elL, elR, edge, top, $"{figs[i]} {bs}/{isc} t={t:0.0} {b.LifeNow}");
                    if (pr.y < top + .12f) // bardak tezgâhta: kenardan .10-.16 içeride ve üstte
                    {
                        Assert.That(pr.z - edge, Is.InRange(.08f, .175f), $"{figs[i]} {bs}/{isc} t={t:0.0}: bardak kenardan içeride değil ({pr.z - edge:0.000})");
                        Assert.Greater(pr.y, top, $"{figs[i]} t={t:0.0}: bardak tezgâhın üstünde değil");
                        Vector3 e = b.transform.InverseTransformPoint(elR.position);
                        Assert.Less(e.z, edge, $"{figs[i]} t={t:0.0}: dirsek kenarın dışında değil");
                    }
                    if (pl.y < top + .12f)
                    {
                        Vector3 e = b.transform.InverseTransformPoint(elL.position);
                        Assert.Less(e.z, edge, $"{figs[i]} t={t:0.0}: sol dirsek kenarın dışında değil");
                        Assert.Greater(pl.z, edge, $"{figs[i]} t={t:0.0}: sol el tezgâhta değil");
                    }
                }
                Assert.Less(minMouth, .13f, $"{figs[i]}: içerken bardak ağza .13 m'den yakın gelmedi ({minMouth:0.000})");
            }
        }

        [Test] public void Table_idle_hands_stay_above_table_edge()
        {
            var b = Body(LookFor("guest_onur"));
            b.act = Act.PlayTable; b.seated = true; b.seatHeight = .45f;
            const float top = .66f, edge = .2f;
            for (float t = 0f; t < 90f; t += .1f)
            {
                b.PoseAt(t);
                Vector3 l = b.transform.InverseTransformPoint(PalmAt(b, false)), r = b.transform.InverseTransformPoint(PalmAt(b, true));
                if (b.LifeNow == PersonBody.LifeLeanBack)
                {
                    // LeanBack'te niyet değişti: eller kucakta/kenarın gerisinde, masa hacminin içinde ya da sandalyenin altında değil
                    Assert.Greater(l.y, .50f, $"t={t:0.0}: LeanBack sol el sandalyenin altında");
                    Assert.Greater(r.y, .50f, $"t={t:0.0}: LeanBack sağ el sandalyenin altında");
                    Assert.Greater(l.z, .05f, $"t={t:0.0}: LeanBack sol el gövdenin içinde");
                    Assert.Greater(r.z, .05f, $"t={t:0.0}: LeanBack sağ el gövdenin içinde");
                    Assert.IsFalse(l.y < top - .02f && l.z > edge, $"t={t:0.0}: LeanBack sol el masanın içinde");
                    Assert.IsFalse(r.y < top - .02f && r.z > edge, $"t={t:0.0}: LeanBack sağ el masanın içinde");
                    continue;
                }
                Assert.Greater(l.y, top + .01f, $"t={t:0.0} {b.LifeNow}: sol el masa üstünde değil");
                Assert.Greater(r.y, top + .01f, $"t={t:0.0} {b.LifeNow}: sağ el masa üstünde değil");
                Assert.Greater(l.z, edge, $"t={t:0.0} {b.LifeNow}: sol el masa kenarının içinde değil");
                Assert.Greater(r.z, edge, $"t={t:0.0} {b.LifeNow}: sağ el masa kenarının içinde değil");
                var elL = Joint(b, "ElL"); var elR = Joint(b, "ElR");
                Vector3 eL = b.transform.InverseTransformPoint(elL.position), eR = b.transform.InverseTransformPoint(elR.position);
                Assert.Greater(eL.y, top, $"t={t:0.0} {b.LifeNow}: sol dirsek masanın altında");
                Assert.Greater(eR.y, top, $"t={t:0.0} {b.LifeNow}: sağ dirsek masanın altında");
                Vector3 tmpL = l, tmpR = r;
                Forearm(b, tmpL, tmpR, elL, elR, edge, top, $"t={t:0.0} {b.LifeNow}");
            }
        }

        [Test] public void Agent_gives_bar_counter_height_to_seated_guest()
        {
            var d = Catalog.Get("bar").NewData(); d.id = 77; d.x = 0f; d.z = 0f;
            var bar = new GameObject("bar").AddComponent<PlacedItem>(); bar.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); bar.Set(d, pos, rot, false);
            var seat = bar.seats.First(s => s.spec.kind == SeatKind.Bar);
            var a = new GameObject("BarGuest").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
            a.Init(Role.Guest, Vector2.zero, true, LookFor("guest_onur"));
            a.transform.localScale = Vector3.one * .97f; a.StartAt(seat);
            Assert.AreEqual(Act.Drink, a.body.act);
            Assert.AreEqual(Shapes.BarTop * bar.data.scale, a.body.barTop, .001f, "barTop tezgâhın üstü olmalı");
        }

        [Test] public void Card_lift_is_only_for_blackjack_and_poker()
        {
            var roulette = Body(LookFor("guest_leyla"));
            roulette.act = Act.PlayTable; roulette.seated = true; roulette.seatHeight = .45f; SetTable(roulette, "roulette");
            bool card = false;
            for (float t = 0f; t < 180f; t += .2f) { roulette.PoseAt(t); card |= roulette.LifeNow == PersonBody.LifeCardCheck; }
            Assert.IsFalse(card, "rulet masasında kart bakma olmaz");

            var poker = Body(LookFor("guest_murat"));
            poker.act = Act.PlayTable; poker.seated = true; poker.seatHeight = .45f; SetTable(poker, "poker");
            for (float t = 0f; t < 180f && !card; t += .2f) { poker.PoseAt(t); card |= poker.LifeNow == PersonBody.LifeCardCheck; }
            Assert.IsTrue(card, "poker masasında kart bakma yok");
        }

        [Test] public void Gesture_glass_and_hand_reach_stop_the_small_move_at_once()
        {
            var b = Body(LookFor("guest_seda"));
            b.act = Act.PlaySlot; b.seated = true; b.seatHeight = .45f;
            float t = 0f; bool seen = false;
            for (; t < 40f && !seen; t += .1f) { b.PoseAt(t); seen = b.LifeNow != null; }
            Assert.IsTrue(seen, "küçük hareket hiç başlamadı");

            b.Play(Gesture.Win, 2f);
            b.PoseAt(t + .02f);
            Assert.IsNull(b.LifeNow, "jest başlayınca küçük hareket sönmeli");
            b.PoseAt(t + .3f);
            Assert.IsNull(b.LifeNow);
            b.PoseAt(t + .6f);
            Assert.IsNull(b.LifeNow, "jest sürerken yeni küçük hareket başlamaz");
            b.Advance(3f); // jest bitti

            b.PoseAt(0f); // sıfırdan yeni gün: hareketi yakala
            t = 0f; seen = false;
            for (; t < 40f && !seen; t += .1f) { b.PoseAt(t); seen = b.LifeNow != null; }
            Assert.IsTrue(seen);
            var reach = b.gameObject.AddComponent<HandReach>(); reach.enabled = true;
            b.PoseAt(t + .02f);
            Assert.IsNull(b.LifeNow, "HandReach sürerken küçük hareket sönmeli");
            reach.enabled = false;
            Object.DestroyImmediate(reach);

            var g = Body(LookFor("guest_selin"));
            g.act = Act.PlayTable; g.seated = true; g.seatHeight = .45f; SetTable(g, "blackjack");
            g.GiveGlass(60f, 0);
            for (float u = 0f; u < 120f; u += .2f) { g.PoseAt(u); Assert.IsNull(g.LifeNow, "elde bardak varken karışmaz"); }
        }

        [Test] public void Tourist_takes_photos_and_phone_shows_only_while_looking()
        {
            var b = Body(LookFor("tourist_can"));
            b.act = Act.Idle;
            bool photo = false, phone = false;
            for (float t = 0f; t < 600f; t += .2f)
            {
                b.PoseAt(t);
                bool looking = b.LifeNow == PersonBody.LifePhoneLook;
                Assert.AreEqual(looking, b.GuestPhoneShown, $"telefon yalnız telefona bakarken görünür ({t:0.0}, {b.LifeNow})");
                photo |= b.LifeNow == PersonBody.LifePhoto;
                phone |= b.LifeNow == PersonBody.LifePhoneLook;
            }
            Assert.IsTrue(photo, "turist fotoğraf çekmedi");
            Assert.IsTrue(phone, "telefona bakma yok");
        }

        [Test] public void Old_body_without_figure_has_no_small_moves()
        {
            PersonCast.Off = true;
            var b = Body(LookFor(null, Role.Guest, Build.None));
            Assert.IsNull(b.look.figure);
            b.act = Act.Idle;
            for (float t = 0f; t < 120f; t += .2f)
            {
                b.PoseAt(t);
                Assert.IsNull(b.LifeNow, "eski gövdede küçük hareket olmaz");
            }
            Assert.IsFalse(b.ChipsShown); Assert.IsFalse(b.GuestPhoneShown);
            Assert.IsFalse(b.GetComponentsInChildren<Transform>(true).Any(x => x.name == "Chips" || x.name == "Phone"), "eski gövdeye eşya eklenmedi");
        }

        /// Hareketi bulduğu karede durur; aynı gövdeden küçük adımla ilerlenir (zaman çizelgesi yeniden kurulmaz).
        static float FindMove(PersonBody b, string name, float max = 180f, float step = .2f)
        {
            for (float t = 0f; t <= max; t += step)
            {
                b.PoseAt(t);
                if (b.LifeNow == name) return t;
            }
            Assert.Fail($"{b.look.figure}: {name} hareketi hiç gelmedi");
            return -1f;
        }

        /// Bulunduğu andan ileriye küçük adımlarla ilerler; yeni gövde yaratmaz, geriye sıçramaz.
        static float Advance(PersonBody b, float from, float seconds, float step = .05f)
        {
            int n = Mathf.CeilToInt(seconds / step);
            for (int i = 1; i <= n; i++) b.PoseAt(from + i * step);
            return from + n * step;
        }

        /// Noktanın telefonun kutusuna uzaklığı: eller uçlardan tuttuğu için ortasına değil, en yakın yerine bakılır.
        static float ToPhone(Transform phone, Vector3 at)
        {
            var box = phone.GetComponent<MeshFilter>().sharedMesh.bounds;
            return (phone.TransformPoint(box.ClosestPoint(phone.InverseTransformPoint(at))) - at).magnitude;
        }

        static List<Vector3> PhoneCornersTorso(PersonBody b, Transform phone)
        {
            var mb = phone.GetComponent<MeshFilter>().sharedMesh.bounds; var torso = Joint(b, "Torso"); var list = new List<Vector3>(8);
            for (int i = 0; i < 8; i++)
            {
                var p = mb.center + new Vector3((i & 1) == 0 ? -mb.extents.x : mb.extents.x, (i & 2) == 0 ? -mb.extents.y : mb.extents.y, (i & 4) == 0 ? -mb.extents.z : mb.extents.z);
                list.Add(torso.InverseTransformPoint(phone.TransformPoint(p)));
            }
            return list;
        }

        [Test] public void Table_moves_are_visible_measured_and_last_long_enough()
        {
            var b = Body(LookFor("guest_onur"));
            b.act = Act.PlayTable; b.seated = true; b.seatHeight = .45f; SetTable(b, "blackjack");
            const float top = .66f, edge = .2f;
            bool leanSeen = false, chinSeen = false, crossSeen = false, chipsSeen = false, tapSeen = false;
            float leanTorso = 0f, leanHeadFwd = 1f, leanLY = 9f, leanRY = 9f, leanLZ = 9f, leanRZ = 9f;
            float chinTorso = 0f, chinDist = 9f, chinPalmY = 9f, chinY = 9f, chinElbowY = 9f, chinHeadRoll = 0f;
            float crossTorso = 0f, crossElbowMin = 9f; bool crossOk = false; Vector3 crossL = default, crossR = default;
            float chipsMin = 9f, chipsMax = -9f, tapMin = 9f, tapMax = -9f; bool chipsAllShown = true;
            var dur = new Dictionary<string, float>(); string cur = null; float curStart = 0f;
            for (float t = 0f; t < 420f; t += .05f)
            {
                b.PoseAt(t);
                string now = b.LifeNow;
                if (now != cur) { if (cur != null) dur[cur] = t - curStart; cur = now; curStart = t; }
                var torso = Joint(b, "Torso"); var head = Joint(b, "Head");
                float tx = Mathf.DeltaAngle(0f, torso.localEulerAngles.x);
                Vector3 pl = b.transform.InverseTransformPoint(PalmAt(b, false)), pr = b.transform.InverseTransformPoint(PalmAt(b, true));
                Vector3 elL = b.transform.InverseTransformPoint(Joint(b, "ElL").position);
                if (now == PersonBody.LifeLeanBack)
                {
                    leanSeen = true;
                    if (tx < leanTorso || leanHeadFwd == 1f) { leanTorso = tx; leanHeadFwd = head.forward.y; }
                    float local = t - curStart;
                    if (local >= .9f && local <= 2.8f && pl.y < leanLY) { leanLY = pl.y; leanRY = pr.y; leanLZ = pl.z; leanRZ = pr.z; }
                }
                else if (now == PersonBody.LifeChinRest)
                {
                    chinSeen = true; if (tx > chinTorso) chinTorso = tx;
                    float d = (PalmAt(b, false) - head.TransformPoint(new Vector3(0f, .02f, .155f))).magnitude;
                    if (d < chinDist) { chinDist = d; chinPalmY = pl.y; chinY = b.transform.InverseTransformPoint(head.TransformPoint(new Vector3(0f, .02f, .155f))).y; }
                    if (elL.y < chinElbowY) chinElbowY = elL.y;
                    float roll = Mathf.Abs(Mathf.DeltaAngle(0f, head.localEulerAngles.z)); if (roll > chinHeadRoll) chinHeadRoll = roll;
                }
                else if (now == PersonBody.LifeCrossArms)
                {
                    crossSeen = true; if (tx > crossTorso) crossTorso = tx;
                    if (pl.x > pr.x + .15f && pl.y > top + .01f && pr.y > top + .01f && pl.z > edge && pr.z > edge) { crossOk = true; crossL = pl; crossR = pr; }
                    if (elL.y < crossElbowMin) crossElbowMin = elL.y;
                }
                else if (now == PersonBody.LifeChips)
                {
                    chipsSeen = true; chipsAllShown &= b.ChipsShown;
                    if (pr.y < chipsMin) chipsMin = pr.y; if (pr.y > chipsMax) chipsMax = pr.y;
                }
                else if (now == PersonBody.LifeTableTap)
                {
                    tapSeen = true;
                    if (pr.y < tapMin) tapMin = pr.y; if (pr.y > tapMax) tapMax = pr.y;
                }
            }
            Assert.IsTrue(leanSeen && chinSeen && crossSeen && chipsSeen && tapSeen, "beş masa hareketi de gelmedi");
            Assert.That(leanTorso, Is.InRange(-14.5f, -11.5f), $"LeanBack gövde 12-14 derece geri değil ({leanTorso:0.0})");
            Assert.Less(Mathf.Abs(leanHeadFwd), .12f, $"LeanBack baş dik değil ({leanHeadFwd:0.000})");
            Assert.Less(leanLY, top, "LeanBack sol el masadan çekilmedi"); Assert.Less(leanRY, top, "LeanBack sağ el masadan çekilmedi");
            Assert.LessOrEqual(leanLZ, edge - .03f, $"LeanBack sol el kenarın en az 3 cm gerisinde değil ({leanLZ - edge:0.000})");
            Assert.LessOrEqual(leanRZ, edge - .03f, $"LeanBack sağ el kenarın en az 3 cm gerisinde değil ({leanRZ - edge:0.000})");
            Assert.GreaterOrEqual(chinTorso, 16f, $"ChinRest gövde öne eğilmiyor ({chinTorso:0.0})");
            Assert.Less(chinDist, .06f, $"ChinRest eli çenenin altında değil ({chinDist:0.000})");
            Assert.LessOrEqual(chinPalmY, chinY + .005f, "ChinRest eli çenenin altında değil");
            Assert.Greater(chinElbowY, top + .005f, $"ChinRest dirseği masa kenarının üstünde değil ({chinElbowY - top:0.000})");
            Assert.GreaterOrEqual(chinHeadRoll, 5f, $"ChinRest baş ele yatık değil ({chinHeadRoll:0.0})");
            Assert.GreaterOrEqual(crossTorso, 16f, $"CrossArms gövde öne eğilmiyor ({crossTorso:0.0})");
            Assert.IsTrue(crossOk, "CrossArms ön kollar kenarın üstünde üst üste değil");
            Assert.Greater(crossL.x, crossR.x + .15f, "CrossArms sol el sağ elin öbür yanında değil");
            Assert.Greater(crossL.y, top + .01f); Assert.Greater(crossR.y, top + .01f);
            Assert.Greater(crossL.z, edge); Assert.Greater(crossR.z, edge);
            Assert.Greater(crossElbowMin, top, $"CrossArms dirseği masanın altında ({crossElbowMin - top:0.000})");
            Assert.IsTrue(chipsAllShown, "Chips süresince fişler görünmüyor");
            Assert.GreaterOrEqual(chipsMax - chipsMin, .05f, $"Chips eli 5 cm inip kalkmıyor ({chipsMax - chipsMin:0.000})");
            Assert.GreaterOrEqual(tapMax - tapMin, .04f, $"TableTap vuruşu 4 cm değil ({tapMax - tapMin:0.000})");
            Assert.Less(tapMin, top + .08f, "TableTap masaya değmiyor");
            dur.TryGetValue(PersonBody.LifeLeanBack, out float dLean); dur.TryGetValue(PersonBody.LifeChinRest, out float dChin);
            dur.TryGetValue(PersonBody.LifeCrossArms, out float dCross); dur.TryGetValue(PersonBody.LifeChips, out float dChips); dur.TryGetValue(PersonBody.LifeTableTap, out float dTap);
            Assert.GreaterOrEqual(dLean, 3.6f, "LeanBack süresi 1 sn uzamadı");
            Assert.GreaterOrEqual(dChin, 3.8f, "ChinRest süresi 1 sn uzamadı");
            Assert.GreaterOrEqual(dCross, 3.8f, "CrossArms süresi 1 sn uzamadı");
            Assert.GreaterOrEqual(dChips, 3.6f, "Chips süresi 1 sn uzamadı");
            Assert.GreaterOrEqual(dTap, 3.2f, "TableTap süresi 1 sn uzamadı");
        }

        [Test] public void LeanBack_hands_clear_the_table_on_every_frame()
        {
            const float top = .66f, edge = .2f, dt = 1f / 30f; float keep = 1f - Mathf.Exp(-9f * dt);
            var b = Body(LookFor("guest_onur"));
            b.act = Act.PlayTable; b.seated = true; b.seatHeight = .45f; SetTable(b, "blackjack");
            float s = FindMove(b, PersonBody.LifeLeanBack);
            Vector3 smL = b.transform.InverseTransformPoint(PalmAt(b, false)), smR = b.transform.InverseTransformPoint(PalmAt(b, true));
            bool Inside(Vector3 p) => p.y < top - .002f && p.z > edge && p.z < edge + .65f;
            for (int i = 1; i <= 126; i++)
            {
                float t = s + i * dt; b.PoseAt(t);
                Vector3 tl = b.transform.InverseTransformPoint(PalmAt(b, false)), tr = b.transform.InverseTransformPoint(PalmAt(b, true));
                smL = Vector3.Lerp(smL, tl, keep); smR = Vector3.Lerp(smR, tr, keep);
                Assert.IsFalse(Inside(tl) || Inside(tr), $"t={t - s:0.00}: avuç masa hacminin içinde (ham) {tl} {tr}");
                Assert.IsFalse(Inside(smL) || Inside(smR), $"t={t - s:0.00}: avuç masa hacminin içinde (yumuşatılmış) {smL} {smR}");
                if (b.LifeNow == PersonBody.LifeLeanBack)
                {
                    if (tl.z > edge - .005f) Assert.GreaterOrEqual(tl.y, top + .035f, $"t={t - s:0.00}: sol el kenarın üstünden geçmiyor ({tl.y - top:0.000})");
                    if (tr.z > edge - .005f) Assert.GreaterOrEqual(tr.y, top + .035f, $"t={t - s:0.00}: sağ el kenarın üstünden geçmiyor ({tr.y - top:0.000})");
                }
            }
            // HandReach ile iptal: eller masaya girmeden dönmeli.
            var c = Body(LookFor("guest_onur"));
            c.act = Act.PlayTable; c.seated = true; c.seatHeight = .45f; SetTable(c, "blackjack");
            float cs = FindMove(c, PersonBody.LifeLeanBack); Advance(c, cs, 1.5f);
            var reach = c.gameObject.AddComponent<HandReach>(); reach.enabled = true;
            Vector3 cL = c.transform.InverseTransformPoint(PalmAt(c, false)), cR = c.transform.InverseTransformPoint(PalmAt(c, true));
            for (int i = 1; i <= 12; i++)
            {
                c.PoseAt(cs + 1.5f + i * dt);
                Vector3 tl = c.transform.InverseTransformPoint(PalmAt(c, false)), tr = c.transform.InverseTransformPoint(PalmAt(c, true));
                cL = Vector3.Lerp(cL, tl, keep); cR = Vector3.Lerp(cR, tr, keep);
                Assert.IsFalse(Inside(tl) || Inside(tr), $"iptal {i}: avuç masa hacminin içinde (ham)");
                Assert.IsFalse(Inside(cL) || Inside(cR), $"iptal {i}: avuç masa hacminin içinde (yumuşatılmış)");
            }
            reach.enabled = false; Object.DestroyImmediate(reach);
        }

        [Test] public void HandReach_cancels_table_moves_immediately()
        {
            var b = Body(LookFor("guest_onur"));
            b.act = Act.PlayTable; b.seated = true; b.seatHeight = .45f; SetTable(b, "blackjack");
            float t = 0f; bool seen = false;
            for (; t < 160f && !seen; t += .1f)
            {
                b.PoseAt(t);
                seen = b.LifeNow == PersonBody.LifeLeanBack || b.LifeNow == PersonBody.LifeChinRest || b.LifeNow == PersonBody.LifeCrossArms
                    || b.LifeNow == PersonBody.LifeChips || b.LifeNow == PersonBody.LifeTableTap;
            }
            Assert.IsTrue(seen, "masa hareketi başlamadı");
            var reach = b.gameObject.AddComponent<HandReach>(); reach.enabled = true;
            b.PoseAt(t + .02f);
            Assert.IsNull(b.LifeNow, "HandReach başlayınca masa hareketi hemen bırakılmalı");
            for (float u = t + .1f; u < t + .8f; u += .1f) { b.PoseAt(u); Assert.IsNull(b.LifeNow, "HandReach sürerken masa hareketi başlamaz"); }
            reach.enabled = false; Object.DestroyImmediate(reach);
        }
    }
}
