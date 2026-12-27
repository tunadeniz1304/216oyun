using System;
using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Nadir görülen hareketlerin yakın çekim galerisi (#770): kartına bakma, çark krupiyesi ve salonda teknisyen tamiri.
    /// Her durum hareketin başladığı anda başlar, 640x480 boyutunda 12 kare (.12 sn adımla) Builds/rare_<durum>_00..11.png yazar.
    public static class RareGallery
    {
        const int Frames = 12;
        const float StepSec = .12f;
        const float ZoomSize = 1.05f;

        static Game G => Game.I;

        [MenuItem("Casino/Nadir Hareket Galerisi")]
        public static void Run() => PlayGallery.Run("NADIRCEKIM", Walk);

        static void HideUi(bool hide)
        {
            if (Root != null) Root.style.display = hide ? DisplayStyle.None : DisplayStyle.Flex;
            if (Hud.I) Hud.I.SetPhotoHidden(hide);
            if (TycoonHud.I) TycoonHud.I.SetPhotoHidden(hide);
        }

        static void Focus(Vector3 at, float size = ZoomSize)
        {
            var cam = IsoCamera.I;
            if (!cam) return;
            var rot = Quaternion.Euler(IsoCamera.Pitch, cam.Yaw, 0f);
            var look = rot * Vector3.forward;
            var p = at + look * (at.y / -look.y); p.y = 0f; // yüksekteki nokta resmin ortasına gelsin diye yerdeki karşılığı
            cam.target = p;
            cam.size = size;
            cam.transform.SetPositionAndRotation(p - rot * Vector3.forward * IsoCamera.Dist, rot);
            if (cam.cam) cam.cam.orthographicSize = size;
        }

        static Transform Joint(Agent a, string name) => a ? a.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == name) : null;
        static Vector3 PalmAt(Transform el) => el ? el.TransformPoint(new Vector3(0f, -.175f, .012f)) : Vector3.zero;
        static Vector2 XZ(Vector3 v) => new(v.x, v.z);

        static bool Inside(PlacedItem item, Vector2 p) => item.NavBlocks().Any(b => b.Contains(p));

        /// Kamerayı kişinin yüzünü yandan gören köşeye çevirir: arkadan çekilen el görünmez.
        /// side: tamirde kamera yandan bakar (1 sağından, -1 solundan), makinenin arkasında kalmaz.
        static void TurnTo(Transform who, int side = 0)
        {
            var cam = IsoCamera.I;
            float best = float.MinValue; int turns = 0;
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0, cam.Yaw + i * 90, 0) * Vector3.forward;
                float ahead = Vector3.Dot(dir, who.forward), score = side != 0 ? (ahead > 0 ? 1 : 0) - .1f * side * Vector3.Dot(dir, who.right) : -ahead + .01f * Vector3.Dot(dir, who.right);
                if (score > best) (best, turns) = (score, i);
            }
            for (int i = 0; i < turns; i++) cam.Turn(1);
        }

        /// Sabit .12 sn Sim adımıyla 12 kare çeker; her karede kamera konuya yakın ve arayüz gizlidir.
        static IEnumerator Record(string situation, Func<Vector3> focus, Action<int> measure)
        {
            float t0 = Sim.Clock;
            for (int i = 0; i < Frames; i++)
            {
                if (i > 0)
                {
                    float want = t0 + i * StepSec;
                    int guard = 0;
                    while (Sim.Clock < want && guard++ < 180)
                    {
                        Focus(focus());
                        yield return 1;
                    }
                }
                Focus(focus());
                measure?.Invoke(i);
                PlayGallery.Shot($"rare_{situation}_{i:00}");
            }
        }

        static IEnumerator EnsureNight()
        {
            if (G.Phase == Phase.Night && G.Clock < Tuning.NightLength - 25f) yield break;
            if (G.Phase is Phase.Night or Phase.Closing) { G.SkipNight(); yield return 5; }
            if (G.Phase == Phase.Report) { G.NextDay(); yield return 5; }
            if (G.Phase == Phase.Day)
            {
                G.Find<Events>().Data.waiting.Clear();
                G.Find<CityNights>().Data.holiday = G.Night;
                Check(G.OpenNight(), "gece açılamadı: " + G.WhyClosed());
                Hud.I.SetSpeed(3);
                int guard = 0;
                while (G.Clock < 12f && G.Phase == Phase.Night && guard++ < 600) yield return 1;
                Hud.I.SetSpeed(1);
                yield return 5;
            }
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll();
            G.Set(Stat.Cash, 140000, "Test"); yield return 5;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");

            var staff = G.Find<Staff>();
            staff.HireDealersForEmptyTables();
            foreach (var r in new[] { Role.Technician, Role.Waiter, Role.Doorman })
                if (staff.All.All(w => w.Role != r)) Check(staff.ForceHire(r) != null, r + " işe alınamadı");
            G.Set(Stat.Reputation, 100, "Test");
            G.Find<Events>().Data.waiting.Clear();
            G.Find<CityNights>().Data.holiday = G.Night;
            yield return 15;

            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(3);
            int warm = 0;
            while (G.Clock < 14f && G.Phase == Phase.Night && warm++ < 800) yield return 1;
            Hud.I.SetSpeed(1);
            PlayGallery.Size(640, 480);
            HideUi(true);
            yield return 5;

            try
            {
                for (var e = ShootPeek("peek_blackjack", "blackjack"); e.MoveNext();) yield return e.Current;
                for (var e = ShootPeek("peek_poker", "poker"); e.MoveNext();) yield return e.Current;
                for (var e = ShootWheel(); e.MoveNext();) yield return e.Current;
                for (var e = ShootRepair("fix_slot", "2.1", false); e.MoveNext();) yield return e.Current;
                for (var e = ShootRepair("fix_table", "2.2", true); e.MoveNext();) yield return e.Current;
            }
            finally
            {
                HideUi(false);
            }

            if (G.Phase is Phase.Night or Phase.Closing) { G.SkipNight(); yield return 5; }
        }

        // ---------- 1-2. kartına bakma (blackjack ve poker) ----------

        static IEnumerator ShootPeek(string situation, string tableType)
        {
            for (var e = EnsureNight(); e.MoveNext();) yield return e.Current;
            Hud.I.SetSpeed(1);

            var table = World.I.items.Values.FirstOrDefault(it => it && it.data != null && it.data.type == tableType);
            if (table) Focus(table.transform.position);

            Agent subject = null;
            for (int f = 0; f < 1600 && !subject; f++)
            {
                if (G.Phase != Phase.Night)
                {
                    for (var e = EnsureNight(); e.MoveNext();) yield return e.Current;
                    Hud.I.SetSpeed(1);
                }
                subject = Crowd.I.all.Find(a => a && a.role == Role.Guest && a.Seated
                    && a.seat?.item?.data?.type == tableType
                    && a.body.LifeNow == PersonBody.LifeCardCheck);
                if (!subject) yield return 1;
            }
            Check(subject != null, $"{situation}: {tableType} masasında kartına bakan müşteri zaman sınırında gelmedi");
            if (!subject) yield break;

            var item = subject.seat.item;
            TurnTo(subject.transform);
            float top = item.transform.position.y + .66f * (item.data.scale > 0f ? item.data.scale : 1f);
            var elL = Joint(subject, "ElL"); var elR = Joint(subject, "ElR");
            float minHandY = float.MaxValue, maxHandZ = float.MinValue;
            bool singlePinch = false;

            for (var e = Record(situation,
                () => subject ? subject.transform.position + subject.transform.forward * .25f + Vector3.up * .7f : Vector3.zero,
                _ =>
                {
                    if (!subject || !elL || !elR || subject.body.LifeNow != PersonBody.LifeCardCheck) return; // bakış bitince el serbest
                    Vector3 pl = PalmAt(elL), pr = PalmAt(elR);
                    minHandY = Mathf.Min(minHandY, Mathf.Min(pl.y, pr.y));
                    Vector3 ll = subject.transform.InverseTransformPoint(pl), lr = subject.transform.InverseTransformPoint(pr);
                    float s = subject.transform.lossyScale.z;
                    maxHandZ = Mathf.Max(maxHandZ, Mathf.Max(ll.z, lr.z) * s);
                    bool rp = subject.body.handR == HandShape.Pinch && subject.body.handL == HandShape.Flat;
                    bool lp = subject.body.handL == HandShape.Pinch && subject.body.handR == HandShape.Flat;
                    if (rp || lp) singlePinch = true;
                }); e.MoveNext();) yield return e.Current;

            Check(minHandY >= top + .025f, $"{situation}: eller masa üstünde kalmalı (minY={minHandY:F3}, top={top:F3})");
            Check(maxHandZ > .20f, $"{situation}: kart kaldıran el masaya uzanmalı (maxZ={maxHandZ:F3})");
            Check(singlePinch, $"{situation}: yalnız bir el kartı tutmalı");
        }

        // ---------- 3. çark krupiyesi (rulet) ----------

        static IEnumerator ShootWheel()
        {
            for (var e = EnsureNight(); e.MoveNext();) yield return e.Current;
            Hud.I.SetSpeed(1);

            Agent dealer = null; PlacedItem item = null; Transform wheel = null;
            for (int f = 0; f < 1600 && !dealer; f++)
            {
                if (G.Phase != Phase.Night)
                {
                    for (var e = EnsureNight(); e.MoveNext();) yield return e.Current;
                    Hud.I.SetSpeed(1);
                }
                dealer = Crowd.I.all.Find(a => a && a.role == Role.Dealer && a.Using
                    && a.seat?.item?.data?.type == "roulette"
                    && a.body.WheelTurning);
                if (!dealer)
                {
                    var any = Crowd.I.all.Find(a => a && a.role == Role.Dealer && a.Using && a.seat?.item?.data?.type == "roulette");
                    if (any) Focus(any.transform.position);
                    yield return 1;
                }
            }
            Check(dealer != null, "wheel: rulet krupiyesi zaman sınırında çarkı çevirmeye başlamadı");
            if (!dealer) yield break;

            item = dealer.seat.item;
            wheel = item.transform.Find("Model/wheel");
            TurnTo(dealer.transform);
            var elR = Joint(dealer, "ElR"); var hips = Joint(dealer, "Hips"); var head = Joint(dealer, "Head");
            float top = item.transform.position.y + .66f * (item.data.scale > 0f ? item.data.scale : 1f);
            float bestRimErr = float.MaxValue, minHandY = float.MaxValue, maxHipAhead = float.MinValue, minHeadY = float.MaxValue;

            for (var e = Record("wheel",
                () => wheel && dealer ? Vector3.Lerp(dealer.transform.position + Vector3.up * .7f, wheel.position, .5f) : dealer.transform.position,
                _ =>
                {
                    if (!dealer || !elR || !wheel) return;
                    Vector3 pr = PalmAt(elR);
                    minHandY = Mathf.Min(minHandY, pr.y);
                    float r = Vector2.Distance(XZ(pr), XZ(wheel.position));
                    bestRimErr = Mathf.Min(bestRimErr, Mathf.Abs(r - .378f));
                    if (hips) maxHipAhead = Mathf.Max(maxHipAhead, Vector3.Dot(hips.position - dealer.transform.position, dealer.transform.forward));
                    if (head) minHeadY = Mathf.Min(minHeadY, head.position.y);
                }); e.MoveNext();) yield return e.Current;

            Check(bestRimErr <= .08f, $"wheel: el çark kenarına ulaşmalı (err={bestRimErr:F3}m)");
            Check(minHandY >= top, $"wheel: el masa üstünde kalmalı (minY={minHandY:F3})");
            Check(maxHipAhead < .22f, $"wheel: gövde masaya girmemeli (ahead={maxHipAhead:F3})");
            Check(minHeadY > top + .20f, $"wheel: baş masanın üstünde kalmalı (headY={minHeadY:F3})");
        }

        // ---------- 4-5. salonda teknisyen tamiri (slot ve masa) ----------

        static IEnumerator ShootRepair(string situation, string eventId, bool wheelTable)
        {
            for (var e = EnsureNight(); e.MoveNext();) yield return e.Current;
            Hud.I.SetSpeed(1);

            var events = G.Find<Events>();
            // Önceki tamir olayı varsa bitmesini bekle
            for (int f = 0; f < 400 && events.Lives.Any(l => l.what.Id is "2.1" or "2.2"); f++) yield return 1;

            // Hedef eşyayı en yıpranmış yap ki gerçek olay (2.1 / 2.2) onu seçsin
            PlacedItem target = null;
            foreach (var it in World.I.items.Values)
            {
                if (!it || it.data == null || it.data.broken) continue;
                bool fits = wheelTable ? Wear.IsWheel(it.data) : it.data.type == "slot";
                if (fits) { target = it; break; }
            }
            if (!target && !wheelTable)
                target = World.I.items.Values.FirstOrDefault(it => it && it.data != null && !it.data.broken && ItemStats.Breaks(it.data.type) && !Wear.IsWheel(it.data));

            Check(target != null, $"{situation}: bozulacak uygun eşya bulunamadı");
            if (!target) yield break;

            target.data.wear = 99;
            var live = events.Start(eventId);
            Check(live != null, $"{situation}: {eventId} olayı başlatılamadı");
            if (live == null) yield break;
            events.Attend(live);
            var tech = live.helper;
            Check(tech != null, $"{situation}: teknisyen işe gönderilemedi");
            if (!tech) yield break;

            if (World.I.items.TryGetValue(live.item, out var realTarget) && realTarget) target = realTarget;
            Focus(target.transform.position);

            for (int f = 0; f < 1600 && tech && tech.body.act != Act.Fix; f++)
            {
                Focus(Vector3.Lerp(tech.transform.position, target.transform.position, .5f));
                yield return 1;
            }
            Check(tech && tech.body.act == Act.Fix, $"{situation}: teknisyen zaman sınırında eşyanın önünde tamire başlamadı");
            if (!tech || tech.body.act != Act.Fix) yield break;

            TurnTo(tech.transform, wheelTable ? 0 : 1); // masanın yanında tabelalar önü kapatır, karşıdan bakılır
            var knL = Joint(tech, "KnL"); var elR = Joint(tech, "ElR");
            float maxKnee = 0f, maxFace = -1f, minFront = float.MaxValue;
            bool insideBox = false;

            for (var e = Record(situation,
                () => tech ? tech.transform.position + tech.transform.forward * .2f + Vector3.up * .45f : Vector3.zero,
                frame =>
                {
                    if (!tech || !target || frame < 2) return; // ilk çeyrek saniye yürüyüşten çömelmeye geçiş
                    if (knL) maxKnee = Mathf.Max(maxKnee, Quaternion.Angle(Quaternion.identity, knL.localRotation));
                    Vector2 me = XZ(tech.transform.position);
                    Vector2 edge = PersonBody.FixEdge(target, me);
                    Vector2 to = edge - me;
                    if (to.sqrMagnitude > 1e-6f)
                    {
                        to.Normalize();
                        maxFace = Mathf.Max(maxFace, Vector3.Dot(tech.transform.forward, new Vector3(to.x, 0f, to.y)));
                    }
                    if (elR)
                    {
                        Vector2 p2 = XZ(PalmAt(elR));
                        if (Inside(target, p2)) insideBox = true;
                        minFront = Mathf.Min(minFront, Vector2.Distance(p2, PersonBody.FixEdge(target, p2)));
                    }
                }); e.MoveNext();) yield return e.Current;

            Check(maxKnee > 75f, $"{situation}: teknisyen çömelmeli (diz={maxKnee:F1})");
            Check(maxFace > .90f, $"{situation}: teknisyen eşyaya dönük olmalı (dot={maxFace:F2})");
            Check(!insideBox, $"{situation}: alet eli eşyanın kutusuna girmemeli");
            Check(minFront <= .22f, $"{situation}: alet eli eşyanın ön yüzüne yakın olmalı ({minFront:F3}m)");
        }
    }
}
