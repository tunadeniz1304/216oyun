using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Krupiyenin oyuna özel hareketleri (görev D, yalnız House Edge). Yalnız görüntüdür.
    public partial class PersonBody
    {
        // ---------- masa bilgisi ----------
        string tableKind; bool tableKnown, tableBusy; float tableTime, tableResultAt, tableTopWorld; Vector3? tableAim;
        float tableEdge, tableScale = 1f;
        Transform dealerDeck, dealerRake, dealerStick, tableStep;
        Vector3 stickAt, stickNow; Quaternion stickRot = Quaternion.identity, stickNowRot = Quaternion.identity;
        float stickLen = 1f, stickNowLen = 1f, stickLastT = -100f; bool stickSnap, stickLive;
        Tycoon.HandReach dealerReach;
        Agent dealerAgent; bool dealerAgentChecked;
        PlacedItem dealerItem; Transform dealerWheel;
        float dealerFront; bool dealerFrontReady;
        Act seenAct = (Act)(-1); float nodAt = -100f;
        bool dealerIdleReady; float dealerPeriod, dealerOffset; int dealerOrder;
        // yükselme (krupiye ve barbutta ayakta oynayan müşteri): standLift gövde ölçüsünde, FigureLift'e eklenir
        float standLift, liftFrom, liftGoal, liftT0 = -10f, liftNow;
        bool guestLift; float guestEdge = -1f, guestScale = 1f, guestMax = .16f;
        bool headCap;
        // o karenin masa ölçüleri (gövde ölçüsünde)
        float poseS = 1f, poseTop, poseEz, poseTS = 1f;
        const float HandAbove = .03f; // eller tezgâhın bu kadar üstünde durur

        /// Masanın krupiye tarafındaki en yüksek kenarı (masa ölçüsünde, metre).
        public static float EdgeHeight(string type) => type switch { "barbut" => .8325f, "hilo" or "fortune" or "overunder" => .672f, _ => .715f };

        /// Krupiyenin masası: tür, el oynanıyor mu, elin saniyesi, sonucun göründüğü an, tezgâh yüksekliği (dünya),
        /// bakılacak yer, krupiye tarafındaki kenarın dünya yüksekliği ve masa ölçeği.
        public void Table(string type, bool busy, float time, float shown, float top, Vector3? aim = null, float edge = -1f, float scale = 1f)
        {
            tableKind = type; tableBusy = busy; tableTime = time; tableResultAt = shown; tableTopWorld = top; tableAim = aim;
            tableScale = scale > 0f ? scale : top > 0f ? top / .66f : 1f;
            tableEdge = type == null ? -1f : edge >= 0f ? edge : top + (EdgeHeight(type) - .66f) * tableScale;
            tableKnown = type != null;
        }
        /// Ayakta oynayan müşteri (barbut) için kenar yüksekliği ve en çok yükselme (dünya).
        public void TableLift(float edge, float scale, float max) { guestEdge = edge; guestScale = scale > 0f ? scale : 1f; guestMax = max; guestLift = edge >= 0f; }
        /// Krupiyeye masa bilgisi geldi mi?
        public bool DealerAtTable => tableKnown;
        /// Çarklı oyunda krupiye şu an çarkı çeviriyor mu (testler ve galeri).
        public bool WheelTurning => tableKnown && act == Act.Deal && tableBusy
            && (tableKind == "roulette" && tableTime < .54f || tableKind == "fortune" && tableTime < FortuneTurn);
        /// Yükselme basamağı görünüyor mu (testler ve galeri).
        public bool StepShown => tableStep && tableStep.gameObject.activeSelf;
        /// Gövdenin o anki yükselmesi (gövde ölçüsünde).
        public float StandLift => standLift;
        /// Deste elde görünüyor mu (testler ve galeri).
        public bool DeckShown => dealerDeck && dealerDeck.gameObject.activeSelf;
        /// Tırmık (raket) elde görünüyor mu?
        public bool RakeShown => dealerRake && dealerRake.gameObject.activeSelf;
        /// Barbut sopası elde görünüyor mu?
        public bool StickShown => dealerStick && dealerStick.gameObject.activeSelf;
        /// Barbut sopasının kıvrık ucu (dünya; testler ve galeri).
        public Vector3 StickTip => dealerStick ? dealerStick.TransformPoint(new Vector3(0f, 0f, 1f)) : transform.position;

        void EnsureDeck()
        {
            if (dealerDeck) return;
            var (m, s) = PersonMesh.Get("dealer deck", DealerDeckMesh);
            dealerDeck = Mats.Spawn("Deck", m, s, transform).transform;
            dealerDeck.gameObject.SetActive(false);
        }
        void EnsureRake()
        {
            if (dealerRake) return;
            var (m, s) = PersonMesh.Get("dealer rake", DealerRakeMesh);
            dealerRake = Mats.Spawn("Rake", m, s, elR).transform;
            dealerRake.localPosition = Palm; dealerRake.localRotation = Quaternion.identity;
            dealerRake.gameObject.SetActive(false);
        }
        void EnsureStick()
        {
            if (dealerStick) return;
            var (m, s) = PersonMesh.Get("dealer stick", DealerStickMesh);
            dealerStick = Mats.Spawn("Stick", m, s, transform).transform;
            dealerStick.localPosition = Vector3.zero; dealerStick.localRotation = Quaternion.identity;
            dealerStick.gameObject.SetActive(false);
        }
        bool ReachBusy()
        {
            if (!dealerReach) dealerReach = GetComponent<Tycoon.HandReach>();
            return dealerReach && dealerReach.Reaching;
        }
        /// Sopayı elden hedefe doğrultur; birim boy sopa gövde ölçeğinde gereken boya uzar (en çok 75 cm).
        void StickAt(Vector3 handLocal, Vector3 tipLocal)
        {
            Vector3 d = tipLocal - handLocal; float len = d.magnitude, max = .75f / Max(.01f, poseS);
            if (len > max) { len = max; d = d * (max / Max(.0001f, d.magnitude)); }
            stickAt = handLocal; stickLen = Max(.02f, len);
            stickRot = len > 1e-4f ? Quaternion.LookRotation(d / len, Vector3.up) : Quaternion.identity;
        }
        void HideDealerProps()
        {
            if (dealerDeck && dealerDeck.gameObject.activeSelf) dealerDeck.gameObject.SetActive(false);
            mixing = false; PlaceHalves();
            if (dealerRake && dealerRake.gameObject.activeSelf) dealerRake.gameObject.SetActive(false);
            if (dealerStick && dealerStick.gameObject.activeSelf) dealerStick.gameObject.SetActive(false);
            stickLive = false; ShowBall(false);
        }
        void ShowDealerProps(bool deckOn, Vector3 deckAt, Quaternion deckRot, bool rakeOn, bool stickOn)
        {
            if (deckOn)
            {
                EnsureDeck(); if (!dealerDeck.gameObject.activeSelf) dealerDeck.gameObject.SetActive(true);
                dealerDeck.localPosition = deckAt; dealerDeck.localRotation = deckRot;
            }
            else if (dealerDeck && dealerDeck.gameObject.activeSelf) dealerDeck.gameObject.SetActive(false);
            PlaceHalves(); ShowBall(ballUp);
            if (rakeOn) EnsureRake();
            if (dealerRake && dealerRake.gameObject.activeSelf != rakeOn) dealerRake.gameObject.SetActive(rakeOn);
            if (stickOn)
            {
                EnsureStick(); if (!dealerStick.gameObject.activeSelf) dealerStick.gameObject.SetActive(true);
                float dt = t - stickLastT;
                if (stickSnap || !stickLive || dt <= 0f || dt > .1f) { stickNow = stickAt; stickNowRot = stickRot; stickNowLen = stickLen; }
                else
                {
                    // Elden ele geçiş yumuşar; süpürmede stickSnap açık, uç hemen masada başlar.
                    float k = 1f - Exp(-16f * dt);
                    stickNow = Vector3.Lerp(stickNow, stickAt, k); stickNowRot = Quaternion.Slerp(stickNowRot, stickRot, k); stickNowLen = Lerp(stickNowLen, stickLen, k);
                }
                stickLastT = t; stickLive = true;
                dealerStick.localPosition = stickNow; dealerStick.localRotation = stickNowRot;
                dealerStick.localScale = new Vector3(1f / poseS, 1f / poseS, stickNowLen);
            }
            else if (dealerStick && dealerStick.gameObject.activeSelf) { dealerStick.gameObject.SetActive(false); stickLive = false; }
        }

        // ---------- yükselme ----------
        float LiftAt(float now) => Lerp(liftFrom, liftGoal, SmoothStep(0f, 1f, Clamp01((now - liftT0) / .25f)));

        void UpdateStandLift()
        {
            float s = Max(.3f, transform.lossyScale.y);
            float goal = 0f;
            if (look.role == Role.Dealer)
            {
                if (tableKnown && tableEdge >= 0f && act is Act.Deal or Act.Idle)
                    goal = Clamp(tableEdge + .20f * s - transform.position.y - s * figure.joints[4].y, 0f, .26f);
            }
            else if (look.role == Role.Cashier && act == Act.Tend)
            {
                // Kısa kasiyerde gerçek omuz/baş eklemi varsayılan .3/.4 değil; eller banko üstünde kalırken
                // başın en az .10 altında kalması için yükselme .35'e kadar çıkabilir.
                float shoulder = figure.joints[4].y;
                goal = Clamp(DeskTop + .16f * s - transform.position.y - s * shoulder, 0f, .35f * s);
            }
            else if (guestLift && !seated && act is Act.PlayTable or Act.Cheer or Act.Sad)
                goal = Clamp(guestEdge + .20f * s - transform.position.y - s * figure.joints[4].y, 0f, guestMax);
            if (Abs(goal - liftGoal) > .0005f) { liftFrom = LiftAt(t); liftGoal = goal; liftT0 = t; }
            liftNow = LiftAt(t);
            standLift = liftNow / s;
            if (liftNow > .004f)
            {
                if (!tableStep)
                {
                    var (m, sub) = PersonMesh.Get("table step", TableStepMesh);
                    tableStep = Mats.Spawn("Step", m, sub, transform).transform;
                }
                if (!tableStep.gameObject.activeSelf) tableStep.gameObject.SetActive(true);
                tableStep.localPosition = Vector3.zero;
                tableStep.localScale = new Vector3(1f / s, liftNow / (.26f * s), 1f / s);
            }
            else if (tableStep && tableStep.gameObject.activeSelf) tableStep.gameObject.SetActive(false);
        }
        static void TableStepMesh(MeshKit k)
        {
            // Süssüz kutu yerine dört ayaklı, kaymaz üstlü ve pirinç çıtalı ahşap basamak.
            const float w = .38f, d = .30f, h = .26f, z = .03f;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    k.Box(new Vector3(sx * (w * .5f - .03f), (h - .04f) * .5f, z + sz * (d * .5f - .03f)), new Vector3(.045f, h - .04f, .045f), Pal.WoodBlack, .006f);
            k.Box(new Vector3(0f, h - .025f, z), new Vector3(w, .045f, d), Pal.WoodMid, .01f);
            k.Box(new Vector3(0f, h - .002f, z), new Vector3(w - .05f, .012f, d - .05f), Pal.Charcoal, .004f);
            k.Box(new Vector3(0f, h - .025f, z - d * .5f + .004f), new Vector3(w - .02f, .014f, .012f), Pal.GoldDark, .003f);
            k.Box(new Vector3(0f, .08f, z), new Vector3(w - .06f, .035f, d - .06f), Pal.WoodDark, .006f);
        }

        /// Gövdenin kendi ölçüsünde nokta: yandan wx (dünya), ileri wz (dünya, gövdenin önü), masa üstünden yukarılık.
        Vector3 P(float wx, float wz, float above) => new Vector3(wx / poseS, poseTop + above / poseS, wz / poseS);

        /// Kolu hedefe götürür; dirsek dışa ve hafif yukarı bakar, ön kol kenarın üstünden aşağı iner.
        void Arm(ref Pose o, bool right, Vector3 at, float side = .9f, float rise = .35f)
        {
            var sh = right ? shR : shL; var el = right ? elR : elL;
            // Çizilmiş iskelette omuz ve dirsek eklem yerleri kişiye göre değişir: kemiğin kendi boyu ve yönü kullanılır.
            Vector3 upLocal = el.localPosition; float upper = Max(.05f, upLocal.magnitude);
            Vector3 palmLocal = Palm; float lower = palmLocal.magnitude;
            var hipsAt = new Vector3(0f, HipHeight + o.y + FigureLift(o), o.z);
            var torsoR = Quaternion.Euler(o.hips) * Quaternion.Euler(o.torso);
            Vector3 shoulder = hipsAt + torsoR * sh.localPosition;
            Vector3 d = at - shoulder; float far = Max(.01f, d.magnitude);
            float r = Clamp(far, Abs(upper - lower) + .01f, upper + lower - .004f);
            Vector3 way = d / far;
            Vector3 pole = new Vector3(right ? side : -side, rise, 0f); // dirseğin baktığı yön
            pole -= way * Vector3.Dot(pole, way);
            if (pole.sqrMagnitude < 1e-5f) pole = Vector3.up - way * way.y;
            if (pole.sqrMagnitude < 1e-5f) pole = Vector3.right - way * way.x;
            pole.Normalize();
            float cosA = Clamp((upper * upper + r * r - lower * lower) / (2f * upper * r), -1f, 1f);
            Vector3 elbowDir = way * cosA + pole * Sqrt(1f - cosA * cosA);
            Vector3 elbowPos = shoulder + elbowDir * upper;
            Vector3 target = shoulder + way * r;
            Vector3 foreDir = target - elbowPos;
            if (foreDir.sqrMagnitude < 1e-8f) foreDir = way; else foreDir.Normalize();
            Quaternion qSh = Quaternion.FromToRotation(upLocal.normalized, Quaternion.Inverse(torsoR) * elbowDir);
            Quaternion qEl = Quaternion.FromToRotation(palmLocal.normalized, Quaternion.Inverse(torsoR * qSh) * foreDir);
            Vector3 es = Signed(qSh.eulerAngles), ee = Signed(qEl.eulerAngles);
            if (right) { o.shR = es; o.elR = ee; }
            else { o.shL = es; o.elL = ee; }
        }
        static Vector3 Signed(Vector3 e) => new Vector3(e.x > 180f ? e.x - 360f : e.x, e.y > 180f ? e.y - 360f : e.y, e.z > 180f ? e.z - 360f : e.z);

        void EnsureDealerIdle()
        {
            if (dealerIdleReady) return;
            dealerIdleReady = true;
            uint h = GaitHashOf((look.figure ?? "") + "~dealer") | 1u;
            dealerPeriod = 8f + Next01(ref h) * 6f; // 8-14 saniyede bir
            dealerOffset = Next01(ref h) * dealerPeriod;
            dealerOrder = (int)(Next01(ref h) * 3f) % 3;
        }

        void RestHands(ref Pose o, Vector3 l, Vector3 r, float lean, float slow)
        {
            o.z = 0f; o.torso = new Vector3(lean, slow * 2f, 0f); o.head = new Vector3(Min(lean, 10f), slow * 14f, 0f);
            Arm(ref o, false, l); Arm(ref o, true, r);
            askL = HandShape.Relaxed; askR = HandShape.Relaxed;
        }

        partial void DealerMoves(ref Pose o, float cyc)
        {
            if (!GameMode.HouseEdge || figure == null) { HideDealerProps(); return; }
            UpdateStandLift(); // krupiye ve barbutta ayakta oynayan müşteri masaya göre yükselir
            if (look.role != Role.Dealer) return;
            bool deal = act == Act.Deal, idle = act == Act.Idle;
            if (!tableKnown) { HideDealerProps(); return; }
            if (gesture != Gesture.None || !(deal || idle)) { HideDealerProps(); seenAct = act; return; }
            bool card = tableKind == "blackjack" || tableKind == "poker" || tableKind == "hilo";
            bool roulette = tableKind == "roulette", barbut = tableKind == "barbut", fortune = tableKind == "fortune";
            bool dice = tableKind is "overunder" or "sicbo", bingo = tableKind == "bingo";
            if (!card && !roulette && !barbut && !fortune && !dice && !bingo) { HideDealerProps(); seenAct = act; return; }
            if (deal && seenAct == Act.Idle && !tableBusy) nodAt = t; // müşteri gelince baş selamı

            poseS = Max(.3f, transform.lossyScale.y); poseTop = (tableTopWorld - transform.position.y) / poseS;
            poseTS = tableScale > 0f ? tableScale : 1f; poseEz = .26f * poseTS;
            float ty = poseTop + HandAbove / poseS;
            Vector3 aim = tableAim is { } aw ? transform.InverseTransformPoint(aw) : P(0f, poseEz + .45f * poseTS, HandAbove);
            if (aim.y < ty) aim.y = ty;

            bool deckOn = false, rakeOn = false, stickOn = false; Vector3 deckAt = default; Quaternion deckRot = Quaternion.identity;
            headCap = ballUp = false;
            if (bingo) BingoDealer(ref o);
            else if (barbut) BarbutDealer(ref o, ty, aim, ref stickOn);
            else if (idle) IdleDealer(ref o, card, false, ref deckAt, ref deckRot, ref deckOn);
            else if (roulette) RouletteDealer(ref o, ty, aim, ref rakeOn);
            else if (fortune) FortuneDealer(ref o);
            else if (dice) DiceDealer(ref o, ty, aim);
            else DealerDeal(ref o, ty, aim, ref deckAt, ref deckRot, ref deckOn);

            float nod = Bump(t - nodAt, 0f, .12f, .34f, .52f);
            if (nod > 0f) { o.head.x += 9f * nod; o.torso.x = Min(14f, o.torso.x + 2f * nod); }
            if (headCap) { float sum = o.torso.x + o.head.x; if (sum > 12f) o.head.x = Max(0f, 12f - o.torso.x); }
            if (o.torso.x > 14f) o.torso.x = 14f;
            ShowDealerProps(deckOn, deckAt, deckRot, rakeOn, stickOn);
            seenAct = act;
        }

        // ---------- oyuncu yokken ----------
        void IdleDealer(ref Pose o, bool card, bool barbut, ref Vector3 deckAt, ref Quaternion deckRot, ref bool deckOn)
        {
            EnsureDealerIdle(); mixing = false;
            float u = (t + dealerOffset) / dealerPeriod; int slot = FloorToInt(u); float local = (u - slot) * dealerPeriod;
            int which = ((slot + dealerOrder) % 3 + 3) % 3;
            if (!card && which == 2) which = slot & 1;
            if (alert > .5f) which = 1; // gergin gecede hep fişlerini düzeltir (#924)
            float k = Bump(local, .05f, .35f, 1.75f, 2.15f);
            float slow = Sin(t * .4f + seed);
            // Eller kenarın biraz gerisinde durur: ön kol korkuluktan/kenardan geçmesin.
            float zb = poseEz - .015f * poseTS;
            float idleUp = barbut ? .08f : .032f;
            o.z = 0f; o.torso = new Vector3(2f, slow * 2f, 0f); o.head = new Vector3(8f, slow * 14f, 0f);
            var l = P(-.17f, zb, idleUp); var r = P(.17f, zb, idleUp);
            var hl = HandShape.Flat; var hr = HandShape.Flat;
            if (k > 0f)
            {
                if (which == 0) // örtüyü eliyle siler
                {
                    float sw = SmoothStep(0f, 1f, Clamp01((local - .25f) / 1.3f));
                    r = Vector3.Lerp(r, P(Lerp(-.20f, .20f, sw), zb + Sin(sw * PI) * .008f * poseTS, idleUp + .002f), k);
                    o.torso = new Vector3(4f, Lerp(-5f, 5f, sw) * k, 0f);
                    o.head = new Vector3(8f, Lerp(-8f, 8f, sw) * k, 0f);
                }
                else if (which == 1) // fişlerini düzeltir
                {
                    float wob = Sin(local * 4.5f);
                    r = Vector3.Lerp(r, P(.10f + wob * .025f, zb + (wob * .006f + .004f) * poseTS, idleUp + .002f), k);
                    l = Vector3.Lerp(l, P(-.12f, zb, idleUp), k);
                    hr = HandShape.Pinch; hl = HandShape.Pinch;
                    o.torso = new Vector3(5f, 5f * k, 0f); o.head = new Vector3(7f, 7f * k, 0f);
                }
                else // kart masasında desteyi yelpaze gibi açıp toplar
                {
                    deckOn = true;
                    float f = SmoothStep(0f, 1f, Clamp01((local - .3f) / 1.2f));
                    float arc = Sin(f * PI);
                    l = Vector3.Lerp(l, P(-.105f, zb, .044f), k);
                    r = Vector3.Lerp(r, P(Lerp(-.065f, .16f, f), zb + arc * .008f * poseTS, .05f + arc * .012f), k);
                    hl = HandShape.Pinch; hr = HandShape.Pinch;
                    deckAt = P(-.10f, zb, .06f) + new Vector3(0f, .012f / poseS, 0f); deckRot = Quaternion.Euler(0f, Lerp(-6f, 14f, f), 0f);
                    o.torso = new Vector3(5f * k, Lerp(-4f, 8f, f) * k, 0f); o.head = new Vector3(7f, Lerp(-4f, 10f, f) * k, 0f);
                }
            }
            o.torso.x = Min(14f, o.torso.x);
            Arm(ref o, false, l); Arm(ref o, true, r);
            askL = hl; askR = hr;
        }

        // ---------- rulet ve çarkıfelek ----------
        /// Figürün gövde ön kalınlığı (yerel); masaya yaklaşırken gövde kenara girmesin diye bir kez ölçülür.
        float DealerBodyFront()
        {
            if (!dealerFrontReady)
            {
                dealerFrontReady = true; float most = 0f;
                if (figure != null)
                    for (int i = 0; i < 6; i++) { float f = figure.Front(0f, .05f + i * .06f); if (f > most) most = f; }
                dealerFront = most > .04f ? most : .12f;
            }
            return dealerFront;
        }

        /// Masadaki gerçek çark parçasını bir kez bulur.
        Transform DealerWheelTransform(string part)
        {
            if (!dealerAgent && !dealerAgentChecked) { dealerAgent = GetComponent<Agent>(); dealerAgentChecked = true; }
            var item = dealerAgent && dealerAgent.seat != null ? dealerAgent.seat.item : null;
            if (item != dealerItem)
            {
                dealerItem = item; dealerWheel = null;
                if (item)
                {
                    var model = item.transform.Find("Model");
                    if (model) dealerWheel = model.Find(part);
                }
            }
            return dealerWheel;
        }

        static Vector3 RouletteRim(Vector3 wc, float rimR, float rimY, float deg)
        {
            float rad = deg * Deg2Rad;
            return new Vector3(wc.x - Sin(rad) * rimR, rimY, wc.z - Cos(rad) * rimR);
        }

        /// Dikey çarkın kenarında bir nokta: 0 derece krupiyeye en yakın yan, eksi aşağısı.
        static Vector3 FortuneRim(Vector3 wc, float rimR, float gap, float deg)
        {
            float rad = deg * Deg2Rad;
            return new Vector3(wc.x - (wc.x >= 0f ? 1f : -1f) * Cos(rad) * rimR, wc.y + Sin(rad) * rimR, wc.z + gap);
        }

        void RouletteDealer(ref Pose o, float ty, Vector3 aim, ref bool rakeOn)
        {
            float age = tableTime - tableResultAt; bool result = tableTime < 1e6f && age >= 0f;
            float slow = Sin(t * .5f + seed);
            var restL = P(-.16f, poseEz - .015f * poseTS, .035f); var restR = P(.16f, poseEz - .015f * poseTS, .035f);
            if (tableBusy)
            {
                if (tableTime < .54f)
                {
                    // Çarkı çevirme: sağ el dış çembere uzanır, çarkın gerçek (+Y) dönüş yönünde kısa bir yay sürer ve bırakır.
                    var w = DealerWheelTransform("wheel");
                    Vector3 wc = w ? transform.InverseTransformPoint(w.position)
                        : new Vector3(.22f * poseTS / poseS, poseTop + .035f * poseTS / poseS, (poseEz + .65f * poseTS) / poseS);
                    float rimR = .378f * poseTS / poseS, rimY = poseTop + .085f * poseTS / poseS;

                    float uTurn = SmoothStep(0f, 1f, Clamp01((tableTime - .10f) / .26f));
                    float kSpin = Bump(tableTime, 0f, .10f, .36f, .52f);
                    float deg = Lerp(2f, 30f, uTurn);
                    Vector3 handR;
                    if (tableTime < .10f)
                    {
                        float kIn = SmoothStep(0f, 1f, Clamp01(tableTime / .10f));
                        handR = Vector3.Lerp(restR, RouletteRim(wc, rimR, rimY, 2f), kIn) + new Vector3(0f, Sin(kIn * PI) * .025f / poseS, 0f);
                    }
                    else if (tableTime <= .36f)
                    {
                        handR = RouletteRim(wc, rimR, rimY, deg);
                    }
                    else
                    {
                        float kOut = SmoothStep(0f, 1f, Clamp01((tableTime - .36f) / .18f));
                        handR = Vector3.Lerp(RouletteRim(wc, rimR, rimY, 30f), restR, kOut) + new Vector3(0f, Sin(kOut * PI) * .035f / poseS, 0f);
                    }

                    // Masanın kenarından en az 2.5 cm geride kalarak sağ omzu çarka döndürür.
                    float zStep = Clamp(poseEz - DealerBodyFront() * poseS - .025f, .03f, .105f);
                    o.z = Lerp(.03f, zStep, kSpin) / poseS;
                    // kolu kısa olan çarka yetişmek için belden de eğilir; bacaklar yerinde kalır
                    float bend = 11f * Clamp01((.35f - elR.localPosition.magnitude - Palm.magnitude) / .035f) * kSpin;
                    o.hips = new Vector3(bend, Lerp(0f, -12f, kSpin), 0f);
                    o.legL.x -= bend; o.legR.x -= bend;
                    o.torso = new Vector3(Lerp(8f, 13.5f, kSpin), Lerp(4f, Lerp(-18f, -2f, uTurn), kSpin), 0f);
                    o.head = new Vector3(12f, Lerp(10f, Lerp(16f, 2f, uTurn), kSpin), 0f);
                    Arm(ref o, false, restL); Arm(ref o, true, handR);
                    askL = HandShape.Relaxed;
                    askR = tableTime >= .08f && tableTime <= .38f ? HandShape.Pinch : HandShape.Relaxed;
                }
                else if (tableTime >= .55f && tableTime <= 1.32f)
                {
                    // bahisler kapandı: düz sağ el, avuç aşağı, soldan sağa bir kez
                    float u = SmoothStep(0f, 1f, Clamp01((tableTime - .70f) / .50f));
                    var at = P(Lerp(-.24f, .24f, u), poseEz + (.04f + Sin(u * PI) * .02f) * poseTS, .075f + Sin(u * PI) * .005f);
                    o.z = .03f / poseS; o.torso = new Vector3(10f, Lerp(-8f, 8f, u), 0f); o.head = new Vector3(12f, Lerp(-10f, 10f, u) * .6f, 0f);
                    Arm(ref o, false, restL); Arm(ref o, true, at);
                    askL = HandShape.Relaxed; askR = HandShape.Flat;
                }
                else
                {
                    o.z = .03f / poseS; o.torso = new Vector3(8f, 4f, 0f); o.head = new Vector3(12f, 14f + slow * 5f, 0f);
                    Arm(ref o, false, restL); Arm(ref o, true, restR);
                    askL = HandShape.Relaxed; askR = HandShape.Relaxed;
                }
                return;
            }
            if (result)
            {
                if (age <= 1.1f)
                {
                    float pk = Bump(age, 0f, .15f, .9f, 1.1f);
                    float yaw = Clamp(Atan2(aim.x, aim.z) * Rad2Deg, -18f, 18f);
                    o.z = .035f / poseS; o.torso = new Vector3(Lerp(5f, 10f, pk), yaw * .5f, 0f); o.head = new Vector3(Lerp(12f, 10f, pk), yaw * .6f, 0f);
                    Arm(ref o, false, Vector3.Lerp(restL, aim, pk)); askL = HandShape.Point;
                    bool rake = age <= .62f; if (rake) rakeOn = true;
                    float rk = Bump(age, .0f, .12f, .48f, .62f);
                    Arm(ref o, true, Vector3.Lerp(restR, P(.17f, poseEz + .08f * poseTS, .06f), rk));
                    askR = rake ? HandShape.Fist : HandShape.Relaxed;
                }
                else RestHands(ref o, restL, restR, 5f, slow);
                return;
            }
            RestHands(ref o, restL, restR, 5f, slow);
        }

        /// Çarkı itip yeniden müşterilere dönmesi bu kadar sürer.
        const float FortuneTurn = 1f;

        void FortuneDealer(ref Pose o)
        {
            float slow = Sin(t * .5f + seed);
            var restL = P(-.16f, poseEz - .02f * poseTS, .035f); var restR = P(.16f, poseEz - .02f * poseTS, .035f);
            if (!tableBusy || tableTime >= FortuneTurn) { RestHands(ref o, restL, restR, 4f, slow); return; }

            // Çark krupiyenin arkasındadır: ona döner, yakın kenarını yukarı iter, dönme başlayınca (FortuneWheel.Push) bırakır.
            var w = DealerWheelTransform(FortuneWheel.Part);
            Vector3 wc = w ? transform.InverseTransformPoint(w.position)
                : new Vector3(.7f * poseTS, 1.32f * poseTS, -.39f * poseTS) / poseS;
            float rimR = .62f * poseTS / poseS, gap = .05f / poseS, way = wc.x >= 0f ? 1f : -1f;
            float u = SmoothStep(0f, 1f, Clamp01((tableTime - .2f) / .28f));
            float k = Bump(tableTime, 0f, .2f, .5f, FortuneTurn);
            Vector3 rim = FortuneRim(wc, rimR, gap, Lerp(-45f, -15f, u));
            o.z = 0f;
            o.hips = new Vector3(0f, way * 95f * k, 0f);
            o.torso = new Vector3(Lerp(4f, 8f, k), way * 20f * k, 0f);
            o.head = new Vector3(Lerp(8f, -12f, k), way * 14f * k, 0f);
            bool right = way > 0f; // çarka dönünce ona yakın kalan el
            Arm(ref o, right, Vector3.Lerp(right ? restR : restL, rim, k));
            // öteki el gövdeyle birlikte döner, tezgâhta kalmaya çalışıp gövdenin içinden geçmez
            Arm(ref o, !right, Quaternion.Euler(0f, way * 95f * k, 0f) * (right ? restL : restR));
            var hold = tableTime >= .14f && tableTime <= .5f ? HandShape.Pinch : HandShape.Relaxed;
            askL = right ? HandShape.Relaxed : hold; askR = right ? hold : HandShape.Relaxed;
        }

        // ---------- zar bardağı ve fanus (Under and over 7, Sic Bo; #1172) ----------
        /// Bardağı ya da fanusu sağ el tutup sallar (HandReach götürür), fanusa sol el de yandan destek olur; zarlar durunca açık el sonucu gösterir.
        void DiceDealer(ref Pose o, float ty, Vector3 aim)
        {
            float age = tableTime - tableResultAt, slow = Sin(t * .5f + seed); bool result = tableTime < 1e6f && age >= 0f;
            var restL = P(-.16f, poseEz - .015f * poseTS, .035f); var restR = P(.16f, poseEz - .015f * poseTS, .035f);
            if (tableBusy && !result)
            {
                bool dome = tableKind == "sicbo"; float k = SmoothStep(0f, 1f, Clamp01(tableTime / .12f));
                var part = DealerWheelTransform(dome ? SicBoTable.DomePart : OverUnderBoard.Cup);
                var at = part ? transform.InverseTransformPoint(part.TransformPoint(new Vector3(0f, dome ? SicBoTable.Knob : OverUnderBoard.CupH * .8f, 0f))) : P(0f, poseEz + .3f * poseTS, .2f);
                o.z = .03f / poseS; o.torso = new Vector3(12f, 0f, 0f); o.head = new Vector3(12f, Clamp(at.x * 40f, -20f, 20f), 0f);
                Arm(ref o, false, dome ? Vector3.Lerp(restL, at + new Vector3(-.11f, -.07f, -.1f) / poseS, k) : restL); Arm(ref o, true, Vector3.Lerp(restR, at, k));
                askL = dome ? HandShape.Flat : HandShape.Relaxed; askR = HandShape.Pinch;
                return;
            }
            if (result && age <= .45f)
            {
                float k = Bump(age, 0f, .12f, .33f, .45f), yaw = Clamp(Atan2(aim.x, aim.z) * Rad2Deg, -20f, 20f);
                Vector3 at = aim; at.y = ty;
                o.z = .02f / poseS; o.torso = new Vector3(Lerp(5f, 9f, k), yaw * .45f, 0f); o.head = new Vector3(10f, yaw * .6f, 0f);
                Arm(ref o, false, restL); Arm(ref o, true, Vector3.Lerp(restR, at, k));
                askL = HandShape.Relaxed; askR = HandShape.Flat;
                return;
            }
            RestHands(ref o, restL, restR, 5f, slow);
        }

        // ---------- bingo çağırıcısı (#1172) ----------
        Transform dealerBall; bool ballUp;
        /// Çağırıcının elindeki top görünüyor mu (testler ve galeri).
        public bool BallShown => dealerBall && dealerBall.gameObject.activeSelf;
        void ShowBall(bool on)
        {
            if (on && !dealerBall)
            {
                var (m, s) = PersonMesh.Get("bingo ball", k => k.Ellipsoid(Vector3.zero, Vector3.one * .045f, Pal.Yellow, 14, 10));
                dealerBall = Mats.Spawn("BingoBall", m, s, elR).transform; dealerBall.localPosition = Palm + new Vector3(0f, -.04f, .02f);
            }
            if (dealerBall && dealerBall.gameObject.activeSelf != on) dealerBall.gameObject.SetActive(on);
        }
        /// Küreyi sol eliyle kolundan çevirir, sonra çekilen topu salona kaldırıp okur. El yokken salona bakar.
        void BingoDealer(ref Pose o)
        {
            float slow = Sin(t * .45f + seed);
            Vector3 restL = new(-.09f, .43f, .19f), restR = new(.09f, .43f, .19f);
            o.z = 0f; o.torso = new Vector3(2f, slow * 4f, 0f); o.head = new Vector3(4f, slow * 18f, 0f);
            askL = askR = HandShape.Relaxed;
            float turn = tableBusy && !Tycoon.Effects.Fewer ? Bump(tableTime, 0f, TombalaRound.Grab, TombalaRound.Turned, TombalaRound.Turned + .2f) : 0f;
            float call = tableBusy ? Bump(tableTime, TombalaRound.Turned + .1f, TombalaRound.Turned + .3f, 2.3f, 2.55f) : 0f;
            if (turn > 0f && DealerWheelTransform(TombalaRound.Cage) is { } cage)
            {
                var grip = transform.InverseTransformPoint(cage.TransformPoint(TombalaRound.BingoGrip));
                o.torso = new Vector3(4f, -28f * turn, 0f); o.head = new Vector3(6f, -30f * turn, 0f);
                Arm(ref o, false, Vector3.Lerp(restL, grip, turn)); Arm(ref o, true, restR);
                if (turn > .5f) askL = HandShape.Fist;
                return;
            }
            if (call > 0f)
            {
                ballUp = true; askR = HandShape.Pinch;
                o.torso = new Vector3(0f, 6f * call, 0f); o.head = new Vector3(-4f * call, slow * 10f, 0f);
            }
            Arm(ref o, false, restL); Arm(ref o, true, Vector3.Lerp(restR, new Vector3(.2f, .86f, .16f), call));
        }

        // ---------- barbut ----------
        /// Sopanın ucu zarların üstünde uçtan süpürülürken son noktanın öne uzaklığı (masa ölçüsünde).
        float BarbutTipEnd(Vector3 aim) => Clamp(aim.z * poseS, poseEz + .28f * poseTS, poseEz + .48f * poseTS);
        void BarbutDealer(ref Pose o, float ty, Vector3 aim, ref bool stickOn)
        {
            bool reachBusy = ReachBusy();
            bool idle = act == Act.Idle;
            float age = tableTime - tableResultAt; bool result = tableTime < 1e6f && age >= 0f;
            // Sol el korkulukta; sağ el kenarın gerisinde durur, ön kol korkuluğa girmez.
            var railL = P(-.18f, poseEz - .02f * poseTS, .175f);
            var railR = P(.16f, poseEz - .05f * poseTS, .08f);
            if (!idle && result && age <= .47f) // sonuç: sağ açık el zarları gösterir, sopa sol elde yukarı çekilir
            {
                float k = Bump(age, 0f, .12f, .33f, .45f), pull = SmoothStep(0f, 1f, Clamp01((age - .10f) / .30f));
                float yaw = Clamp(Atan2(aim.x, aim.z) * Rad2Deg, -18f, 18f);
                var held = Vector3.Lerp(P(-.06f, poseEz + .07f * poseTS, .23f + Sin(t * 1.3f + seed) * .004f), P(-.20f, poseEz - .12f * poseTS, .20f), pull);
                var tip = Vector3.Lerp(P(.19f, BarbutTipEnd(aim), HandAbove), P(-.44f, poseEz - .01f * poseTS, .46f), pull);
                var far = P(.10f, poseEz - .055f * poseTS, HandAbove); far.y = ty;
                o.z = .035f / poseS; o.torso = new Vector3(Lerp(5f, 9f, k), yaw * .5f, 0f); o.head = new Vector3(Lerp(12f, 10f, k), yaw * .6f, 0f);
                Arm(ref o, false, held); Arm(ref o, true, Vector3.Lerp(railR, far, k));
                askL = HandShape.Fist; askR = HandShape.Flat;
                StickAt(held, tip); stickSnap = false; stickOn = true;
                return;
            }
            if (!idle && tableBusy && !result) // zar atılırken: sopa sol elde korkuluğun üstünden masaya uzanır, ucu soldan sağa süpürür
            {
                float u = SmoothStep(0f, 1f, Clamp01(tableTime / 1.35f)), yaw = Lerp(-8f, 8f, u);
                float tipZ = Lerp(poseEz + .22f * poseTS, BarbutTipEnd(aim), u);
                var hand = P(-.10f + .04f * u, poseEz + .07f * poseTS, .23f + Sin(t * 1.3f + seed) * .004f);
                var tip = P(Lerp(-.19f, .19f, u), tipZ, HandAbove);
                o.z = .03f / poseS; o.hips = new Vector3(0f, yaw * .2f, 0f); o.torso = new Vector3(10f, yaw, 0f); o.head = new Vector3(10f, yaw * 1.3f - 4f, 0f);
                Arm(ref o, false, hand); Arm(ref o, true, railR);
                askL = HandShape.Fist; askR = HandShape.Relaxed;
                StickAt(hand, tip); stickSnap = true; stickOn = true; // sopa sol elde: HandReach sağ kolu alsa da kalır
                return;
            }
            // El aralarında / boşta: sopa sağ elde, ucu dışa-yana ve yukarı eğik; ağırlık yana döner, baş masayı soldan sağa süzer.
            float sway = Sin(t * .85f + seed), sway2 = Sin(t * .55f + seed * 1.7f), scan = Sin(t * .62f + seed * .6f);
            o.z = (.015f + sway2 * .004f) / poseS; o.hips = new Vector3(0f, 0f, sway * 2.2f);
            o.torso = new Vector3(4f + sway2 * 1.2f, scan * 5f, -sway * 1.4f);
            o.head = new Vector3(8f, scan * 26f, 0f);
            if (reachBusy) // HandReach sağ eli fişe uzatıyor: sopa sol elde, gövdenin solunda ucu dışa-yukarı eğik durur; iki iş çakışmaz.
            {
                var held = P(-.20f, poseEz - .12f * poseTS, .20f);
                Arm(ref o, false, held); Arm(ref o, true, railR);
                askL = HandShape.Fist; askR = HandShape.Relaxed;
                // Tutamak sol avucun o anki yerinde: HandReach gövdeyi eğse de sopa elden kaymaz; uç dışa-yukarı bakar.
                StickAt(transform.InverseTransformPoint(elL.TransformPoint(Palm)), P(-.44f, poseEz - .01f * poseTS, .46f));
                stickSnap = false; stickOn = true;
                return;
            }
            float hx = .14f + sway * .04f, hz = poseEz - .07f * poseTS + sway2 * .015f, hAbove = .12f + Sin(t * 1.15f + seed * .3f) * .006f;
            var rh = P(hx, hz, hAbove);
            Arm(ref o, false, railL); Arm(ref o, true, rh);
            askL = HandShape.Relaxed; askR = HandShape.Fist;
            StickAt(rh, P(hx + .28f + sway * .02f, hz + .14f * poseTS, hAbove + .32f)); stickSnap = false; stickOn = true;
        }

        // ---------- kart masaları (blackjack, poker, Hi-Lo) ----------
        void DealerDeal(ref Pose o, float ty, Vector3 aim, ref Vector3 deckAt, ref Quaternion deckRot, ref bool deckOn)
        {
            float age = tableTime - tableResultAt; bool result = tableTime < 1e6f && age >= 0f;
            bool hilo = tableKind == "hilo";
            bool hiloShow = hilo && result && age <= .45f;
            float chipAge = (tableKind == "poker" ? TablePoker.Seconds - TablePoker.Land : tableKind == "blackjack" ? TableCards.Seconds - TableCards.Land : TableThrow.Seconds - TableThrow.Land) + .46f;
            bool shuffle = !tableBusy && !hiloShow && (!result || age > chipAge); if (!shuffle) mixing = false;
            headCap = true; deckOn = true;
            float chestZ = Max(poseEz - .04f * poseTS, .215f);
            float chestRZ = Max(poseEz - .03f * poseTS, .225f);
            if (shuffle) // el aralarında: önce desteyi düzeltir, masa beklerse karar
            {
                if (!mixing || t < mixAt) mixAt = t;
                mixing = true; Shuffle(ref o, t - mixAt, chestZ, ref deckAt, ref deckRot);
            }
            else if (hiloShow) // Hi-Lo: açık elle kazanan tarafı gösterir
            {
                float k = Bump(age, 0f, .12f, .33f, .45f);
                float yaw = Clamp(Atan2(aim.x, aim.z) * Rad2Deg, -20f, 20f);
                var holdL = P(-.09f, chestZ, .044f); var holdR = P(-.02f, chestRZ, .054f);
                // Açık el masaya doğru hafif aşağı bakar: avuç yüzün altında kalsın, ön kol kenarın üstünden geçsin.
                Vector3 at = aim; at.y = ty - .12f / poseS;
                o.z = .02f / poseS; o.torso = new Vector3(Lerp(4f, 5f, k), yaw * .45f, 0f); o.head = new Vector3(7f, yaw * .6f, 0f);
                Arm(ref o, false, holdL); Arm(ref o, true, Vector3.Lerp(holdR, at, k));
                askL = HandShape.Flat; askR = HandShape.Flat;
                deckAt = holdL + new Vector3(.012f / poseS, .012f / poseS, 0f); deckRot = Quaternion.Euler(0f, -8f, 0f);
            }
            else // elde deste: sol el göğüs-masa arasında yatay tutar, sağ el destede (işi HandReach götürür)
            {
                float slow = Sin(t * .5f + seed);
                var hold = P(-.09f, chestZ, .044f); var deckHand = P(-.02f, chestRZ, .052f);
                o.z = .02f / poseS; o.torso = new Vector3(4f, 0f, 0f); o.head = new Vector3(7f, slow * 5f, 0f);
                Arm(ref o, false, hold); Arm(ref o, true, deckHand);
                askL = HandShape.Flat; askR = HandShape.Pinch;
                deckAt = hold + new Vector3(.015f / poseS, .012f / poseS, 0f); deckRot = Quaternion.Euler(0f, -8f, 0f);
            }
        }

        // ---------- karma ----------
        /// İki elin arası kısadır: krupiye bu sürede desteyi yalnız toplayıp düzeltir (saniye).
        const float SquareFor = .75f;
        /// Bir karmanın süresi. Video ağır çekim olduğu için ondan yalnız bölünüş alındı (#771).
        const float MixFor = 2.6f;
        /// Karmanın bölümlerinin bittiği paylar, gerçek krupiye videosundan (kare 50-465): desteyi ikiye ayırır (98 kare), köşeleri birbirine akıtır (64),
        /// iki yarıyı iter (128), köprü kurar (24), köprü akar (72), düzeltir (29).
        const float MixSplit = .236f, MixRiffle = .39f, MixPush = .699f, MixArch = .757f, MixFall = .93f;
        float mixAt = -100f; bool mixing; Transform dealerHalf; float packGap, packTilt;

        /// Destenin iki yarısı arasındaki açıklık (metre; testler okur). Bütünken 0.
        public float PackGap => dealerHalf && dealerHalf.gameObject.activeSelf ? packGap : 0;

        /// Deste masanın üstünde karılır; iki el hep kendi yarısındadır.
        void Shuffle(ref Pose o, float at, float chestZ, ref Vector3 deckAt, ref Quaternion deckRot)
        {
            float gap = 0f, tilt = 0f, up = 0f, grip = 1f;
            if (at < SquareFor) // desteyi iki kez masaya vurup düzeltir
            {
                float k = at / SquareFor; up = Abs(Sin(k * PI * 2f)) * .028f * (1f - k * .4f);
            }
            else
            {
                float u = Repeat(at - SquareFor, MixFor) / MixFor; float Part(float a, float b) => SmoothStep(0f, 1f, Clamp01((u - a) / (b - a)));
                float split = Part(0f, MixSplit * .7f), lift = Part(MixSplit * .55f, MixSplit), fall = Clamp01((u - MixSplit) / (MixRiffle - MixSplit));
                float push = Part(MixRiffle, Lerp(MixRiffle, MixPush, .75f)), arch = Part(MixPush, MixArch), flow = Clamp01((u - MixArch) / (MixFall - MixArch));
                gap = .036f * split - .008f * Part(MixSplit, MixRiffle) - .028f * push + .023f * arch * (1f - flow); // akarken köşeler üst üste biner; köprüde iç kenarlar çatı gibi buluşur
                tilt = 16f * lift * (1f - fall) + 20f * arch * (1f - flow);
                bool runs = fall > 0f && fall < 1f || flow > 0f && flow < 1f;
                if (runs) tilt += Sin(t * 55f) * 1.6f; // kartlar parmaktan tek tek kaçar
                up = .010f * lift * (1f - fall) + .024f * arch * (1f - flow);
                grip = 1f + .25f * (split - push) - .15f * arch * (1f - flow);
            }
            float z = Max(poseEz + .055f * poseTS, chestZ), x = .042f * grip + gap;
            o.z = .03f / poseS; o.torso = new Vector3(7f, 0f, 0f); o.head = new Vector3(5f, 0f, 0f);
            // deste kenar yastığının üstünde durur, içine gömülmez
            float rest = Max(.012f, EdgeHeight(tableKind) - .66f) * poseTS + .008f, hand = Max(.045f, rest);
            Arm(ref o, false, P(-x, z, hand + up * .55f)); Arm(ref o, true, P(x, z, hand + .002f + up * .55f));
            askL = askR = HandShape.Pinch;
            packGap = gap; packTilt = tilt;
            deckAt = P(0f, z, rest + up); deckRot = Quaternion.identity;
        }

        /// Karılırken deste iki ince yarıdır: sol yarı destenin kendisi, sağ yarı eşi.
        void PlaceHalves()
        {
            bool two = mixing && dealerDeck && dealerDeck.gameObject.activeSelf && (packGap > .0005f || Abs(packTilt) > .05f);
            if (two && !dealerHalf)
            {
                var (m, s) = PersonMesh.Get("dealer deck", DealerDeckMesh);
                dealerHalf = Mats.Spawn("DeckHalf", m, s, transform).transform;
            }
            if (dealerHalf && dealerHalf.gameObject.activeSelf != two) dealerHalf.gameObject.SetActive(two);
            if (!dealerDeck) return;
            dealerDeck.localScale = Vector3.one;
            if (!two) return;
            // yarılar ayrıkken masaya iner, birleşince üst üstedir; iç kenarları kalkar
            float apart = Clamp01(packGap / .029f), thick = .0058f * (1f - apart), rise = Sin(packTilt * Deg2Rad) * .029f;
            var at = dealerDeck.localPosition; float side = packGap / poseS;
            dealerDeck.localScale = dealerHalf.localScale = new Vector3(1f, .5f, 1f);
            dealerDeck.localPosition = at + new Vector3(-side, (rise - thick) / poseS, 0f); dealerDeck.localRotation = Quaternion.Euler(0f, 5f * apart, packTilt);
            dealerHalf.localPosition = at + new Vector3(side, (rise + thick) / poseS, 0f); dealerHalf.localRotation = Quaternion.Euler(0f, -5f * apart, -packTilt);
        }

        // ---------- modeller (bir kez üretilir) ----------
        static void DealerDeckMesh(MeshKit k)
        {
            k.Box(Vector3.zero, new Vector3(.058f, .018f, .086f), Pal.White, .004f);
            k.Box(new Vector3(0f, .0095f, 0f), new Vector3(.056f, .004f, .084f), Pal.Red, .0015f);
            k.Box(new Vector3(0f, -.0095f, 0f), new Vector3(.056f, .004f, .084f), Pal.RedDark, .0015f);
        }
        static void DealerRakeMesh(MeshKit k)
        {
            k.Rod(new Vector3(0f, .02f, 0f), new Vector3(0f, -.42f, -.004f), .006f, Pal.WoodMid, 6);
            k.Box(new Vector3(0f, -.425f, 0f), new Vector3(.085f, .012f, .018f), Pal.Steel, .004f);
            for (int i = -1; i <= 1; i++) k.Rod(new Vector3(i * .035f, -.43f, 0f), new Vector3(i * .035f, -.455f, .012f), .0035f, Pal.Steel, 5);
        }
        static void DealerStickMesh(MeshKit k)
        {
            // Birim boy +z ekseninde, avuçta z=0'dan başlar; uç (0,0,1). Tepesi kıvrık ince tahta sopa.
            k.Tube(new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, .25f), new Vector3(0f, 0f, .6f), new Vector3(0f, 0f, .84f), new Vector3(0f, .012f, .9f), new Vector3(0f, .022f, .94f), new Vector3(0f, .012f, .98f), new Vector3(0f, 0f, 1f) }, .0065f, Pal.WoodLight, 6);
        }
    }
}
