using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Personelin küçük hareketleri (görev F, yalnız House Edge, hazır çizilmiş kişiler). Yalnız görüntüdür.
    public partial class PersonBody
    {
        Transform staffCloth; bool staffClothOn; Vector3 staffBroomAt, staffBroomDir; Transform staffPiano;
        float staffBroomLow = .4f, staffBroomHigh = .45f; bool staffBroomSized, broomWiping;
        Agent techAgent; bool techAgentChecked, techFixing;
        float techFixStart, techLastT; PlacedItem techTarget; Vector2 techEdge;
        /// Süpürge şu an silme pozunda mı (testler).
        public bool BroomWiping => broomWiping;
        /// Teknisyenin şu an onardığı eşya (testler ve galeri).
        public PlacedItem FixTarget => techFixing ? techTarget : null;

        /// Çizilmiş kişide gerçek baş eklemi yerinden; eski gövdede genel ölçü.
        Vector3 StaffHeadPoint(in Pose o, Vector3 local)
        {
            var qh = Quaternion.Euler(o.head);
            Vector3 at = head ? head.localPosition : new Vector3(0, .4f, 0);
            return StaffTorsoPoint(o, at + qh * local);
        }

        /// Gövdenin kendi ölçüsünde gövde ekleminin bir noktası.
        Vector3 StaffTorsoPoint(in Pose o, Vector3 local)
        {
            var hipsAt = new Vector3(0, HipHeight + o.y + FigureLift(o), o.z);
            return hipsAt + Quaternion.Euler(o.hips) * Quaternion.Euler(o.torso) * local;
        }

        /// Çizilmiş kişinin gerçek omuz/dirsek kemik boyuyla hedefe el götürür; k>0 iken yumuşak geçiş yapar.
        void StaffAim(ref Pose o, bool right, Vector3 at, float k)
        {
            if (k >= .999f) { Arm(ref o, right, at); return; }
            var aim = o; Arm(ref aim, right, at);
            if (right) { o.shR = Vector3.Lerp(o.shR, aim.shR, k); o.elR = Vector3.Lerp(o.elR, aim.elR, k); }
            else { o.shL = Vector3.Lerp(o.shL, aim.shL, k); o.elL = Vector3.Lerp(o.elL, aim.elL, k); }
        }

        /// Süpürge mesh'inin tutma noktasından fırça altına ve sap üstüne boyu (bir kez okunur).
        void StaffBroomSize()
        {
            if (staffBroomSized) return;
            staffBroomSized = true;
            var (m, _) = PersonMesh.Get("Broom", PersonMesh.Broom);
            if (!m) return;
            staffBroomLow = Max(.05f, -m.bounds.min.y);
            staffBroomHigh = m.bounds.max.y;
        }

        /// Yerdeki süpürgenin sap yönü ve tutma noktası önce belirlenir; eller sonra sapa gider.
        /// Silmeye geçişte yer, yön, gövde ve eller wipe 0-1 arasında sürekli karışır; fırça hep yerde kalır.
        void StaffBroomPose(ref Pose o, float cyc, float wipe)
        {
            StaffBroomSize();
            broomWiping = wipe > 0f;
            float a = Sin(t * 2.6f), b = Cos(t * 2.6f);
            float s = Max(.001f, transform.lossyScale.y);
            float ground = -transform.position.y / s;

            // süpürme: fırça yerde sağa sola, fırça altı c noktasında
            Vector3 torso = new Vector3(10f + b * 3f, a * 18f, a * 2f);
            Vector3 head = new Vector3(12f, -a * 8f, 0f);
            Vector3 cSweep = new Vector3(a * .17f + .05f, ground, .34f);
            Vector3 top = new Vector3(a * .03f + .04f, ground + .62f, .19f);
            Vector3 dirSweep = (cSweep - top).normalized;
            if (dirSweep.y > -.75f) { dirSweep.y = -.75f; dirSweep.Normalize(); }

            // silme: süpürge dik, fırça sol önde yerde; sol el göğüs hizasında sapta
            Vector3 cWipe = new Vector3(-.22f, ground, .22f);
            Vector3 dirWipe = Vector3.down;
            if (wipe > 0f)
            {
                torso = Vector3.Lerp(torso, new Vector3(6f, 0f, 0f), wipe);
                head = Vector3.Lerp(head, new Vector3(28f, 0f, -4f), wipe);
            }
            o.torso = torso; o.head = head;

            Vector3 c = Vector3.Lerp(cSweep, cWipe, wipe);
            Vector3 dir = Vector3.Lerp(dirSweep, dirWipe, wipe);
            if (dir.sqrMagnitude < 1e-6f) dir = dirWipe; else dir.Normalize();
            staffBroomDir = dir;
            staffBroomAt = c - dir * staffBroomLow; // fırça altı c'de, yerde

            float leftY = .24f;
            if (wipe > 0f)
            {
                Vector3 shoulder = (StaffTorsoPoint(o, shL.localPosition) + StaffTorsoPoint(o, shR.localPosition)) * .5f;
                float chestY = shoulder.y - .13f;
                float chestLocal = (chestY - staffBroomAt.y) / Max(.05f, -dir.y);
                chestLocal = Clamp(chestLocal, -.28f, Min(.43f, staffBroomHigh - .02f));
                leftY = Lerp(leftY, chestLocal, wipe);
            }
            Vector3 leftPoint = staffBroomAt - dir * leftY;
            Vector3 upper = staffBroomAt - dir * .40f;

            if (wipe > 0f)
            {
                float rw = SmoothStep(0f, 1f, Clamp01(wipe / .75f));
                Vector3 brow = StaffHeadPoint(o, new Vector3(.02f, .25f, .16f));
                StaffAim(ref o, true, Vector3.Lerp(upper, brow, rw), 1f);
                askR = HandShape.Relaxed;
                if (rw > .1f) staffClothOn = true;
            }
            else StaffAim(ref o, true, upper, 1f);
            StaffAim(ref o, false, leftPoint, 1f);
        }

        partial void StaffLife(ref Pose o, float cyc)
        {
            if (figure == null || !GameMode.HouseEdge) return;
            staffClothOn = false; broomWiping = false;
            alert = MoveTowards(alert, gaitAgent && Tycoon.StaffAlert.On(gaitAgent.worker) ? 1 : 0, Max(0, t - alertAt) * 1.4f); alertAt = t;
            if (gesture != Gesture.None) return;
            switch (look.role)
            {
                case Role.Guard: StaffGuard(ref o, cyc); break;
                case Role.Doorman: StaffDoorman(ref o, cyc); break;
                case Role.Waiter: StaffWaiter(ref o, cyc); break;
                case Role.Janitor: StaffJanitor(ref o, cyc); break;
                case Role.Technician: StaffTechnician(ref o, cyc); break;
                case Role.Cashier: StaffCashier(ref o, cyc); break;
                case Role.Accountant: if (act is Act.Idle or Act.Look) StaffGlasses(ref o, cyc, 2.6f); break;
                case Role.Manager: StaffManager(ref o, cyc); break;
                case Role.Singer: StaffSinger(ref o, cyc); break;
                case Role.Pianist: StaffPianist(ref o, cyc); break;
            }
            if (look.role.IsStaff() && !Police && Tycoon.Fatigue.On) StaffTired(ref o, cyc); else Yawning = false;
        }

        float alert, alertAt;
        /// Gergin gecede sıkı duruş (#924): 0 her zamanki, 1 toparlanmış.
        internal float Alert => alert;

        bool Police => look.figure != null && (look.figure.StartsWith("police_") || look.Has(Gear.Badge));
        /// Esniyor mu (testler ve galeri)?
        public bool Yawning { get; private set; }

        /// Yorgunluk (#850): omuzlar düşer, arada esner. Eli boşsa ağzını eliyle kapatır.
        void StaffTired(ref Pose o, float cyc)
        {
            o.torso.x += 4f; o.head.x += 7f;
            float k = SmoothStep(0, 1, Bump(Repeat(cyc + seed * 5.7f, 12f), 0f, .7f, 2.4f, 3.2f));
            Yawning = k > .5f;
            if (k <= 0f || act is Act.Fight or Act.Fix or Act.Sing or Act.Piano) return;
            o.head.x -= 24f * k; o.torso.x -= 7f * k;
            if (act is not (Act.Idle or Act.Look or Act.Post) || look.role is Role.Janitor or Role.Technician || look.role == Role.Doorman && StaffGuestNear(1.9f)) return; // müşteriyi buyur ederken ağzını kapatmaz
            Reach(ref o, true, StaffHeadPoint(o, new Vector3(.015f, .07f, .17f)), k);
            askR = HandShape.Relaxed;
        }

        // ---------- güvenlik ----------
        void StaffGuard(ref Pose o, float cyc)
        {
            if (act is not (Act.Idle or Act.Look or Act.Post)) return;
            bool police = Police;
            if (police)
            {
                // polis: eller kemerde
                o.shL = new Vector3(30, 0, -45); o.elL = new Vector3(-95, 0, 35);
                o.shR = new Vector3(30, 0, 45); o.elR = new Vector3(-95, 0, -35);
            }

            float earp = 10f + Repeat(seed * 7.31f, 8f);
            float talk = Bump(Repeat(cyc, earp), .8f, 1.3f, 4.2f, 4.8f);
            if (talk > 0f)
            {
                // sağ el kulağa, baş hafif eğik; telsizle konuşurken küçük baş hareketleri
                o.head.z -= 7f * talk; o.head.x += 3f * talk; o.head.y -= 6f * talk * (1f + .25f * Sin(t * 5f));
                o.torso.x += 2f * talk;
                Vector3 ear = StaffHeadPoint(o, new Vector3(.155f, .105f, .025f));
                Reach(ref o, true, ear, talk);
                askR = HandShape.Pinch;
                return;
            }

            float cross = Bump(Repeat(cyc + 4.3f, 11.2f), 0f, .6f, 4.2f, 5f);
            if (cross > 0f && !police)
            {
                CrossArms(ref o, cross);
                return;
            }

            float scan = Bump(Repeat(cyc + 2.1f, 8.7f), 0f, .5f, 3.4f, 4.1f);
            if (scan > 0f)
            {
                // çevreyi tarar: baş ve gövde sağa sola döner
                float s = Max(0f, Repeat(cyc + 2.1f, 8.7f) - .5f);
                float yaw = Sin(s * 1.9f) * 46f * scan;
                o.head.y += yaw; o.torso.y += yaw * .18f;
                if (police) { o.torso.x += 1.5f * scan; }
            }
        }

        /// Ön kollar göğüste üst üste, eller karşı kolda. k: 0-1.
        void CrossArms(ref Pose o, float k)
        {
            o.torso.x += 1.5f * k;
            Reach(ref o, true, StaffTorsoPoint(o, new Vector3(-.075f, .19f, .105f)), k);
            Reach(ref o, false, StaffTorsoPoint(o, new Vector3(.07f, .175f, .12f)), k);
            askL = askR = HandShape.Relaxed;
        }

        // ---------- kapıcı ----------
        /// Durdurduğu müşteri, avucun yüksekliği ona göre.
        public PersonBody StoppedGuest { get; internal set; }

        void StopGuest(ref Pose o)
        {
            float k = SmoothStep(0, 1, Bump(gestureAt, 0, .2f, gestureFor - .5f, gestureFor - .15f));
            o.hips *= 1 - k; o.torso *= 1 - k;
            To(ref o.head, 6, 0, 0, k);
            // Bileğin üstündeki avuç karşıdakinin göğsüne gelsin.
            float height = -.08f;
            if (StoppedGuest)
            {
                var g = StoppedGuest;
                float chest = g.transform.TransformPoint(0, g.figure.joints[4].y - .06f, 0).y;
                height = (chest - transform.position.y) / transform.lossyScale.y - figure.joints[4].y - .035f;
            }
            var wrist = elR.localPosition + Quaternion.Euler(-24, 0, 0) * figure.Hand(true).wrist;
            float tilt = Asin(Clamp(height / new Vector2(wrist.y, wrist.z).magnitude, -.86f, .86f));
            float pitch = -90 + (Atan2(wrist.z, -wrist.y) - tilt) * Rad2Deg;
            To(ref o.shR, pitch, -18, 0, k); To(ref o.elR, -24, 0, 0, k);
            askR = HandShape.Flat;
        }

        // Müşteri gelince gövde en çok bir adım payı öne ya da geri gider, avuç göğsün önünde kalır.
        void PlaceStopHand()
        {
            if (gesture != Gesture.Stop) { StoppedGuest = null; return; }
            float k = SmoothStep(0, 1, Bump(gestureAt, 0, .32f, gestureFor - .55f, gestureFor));
            var hand = handGoR.transform;
            hand.rotation = Quaternion.Slerp(hand.rotation, Quaternion.LookRotation(-transform.right, Vector3.down), k);
            if (!StoppedGuest) return;
            var guest = StoppedGuest.transform;
            var target = guest.position - transform.forward * (.18f * guest.lossyScale.y + .055f);
            var d = target - hand.position;
            d.y = 0;
            if (d.magnitude < .3f) rig.position += d * k;
        }

        bool StaffGuestNear(float radius)
        {
            var c = Crowd.I;
            if (!c || c.all == null) return false;
            float r2 = radius * radius; Vector3 me = transform.position;
            for (int i = 0; i < c.all.Count; i++)
            {
                var a = c.all[i];
                if (!a || a.body == null || a.body == this) continue;
                if (a.body.look.role.IsStaff()) continue;
                if (a.body.act is not (Act.Walk or Act.Serve)) continue;
                Vector3 d = a.transform.position - me; d.y = 0f;
                if (d.sqrMagnitude < r2) return true;
            }
            return false;
        }

        void StaffDoorman(ref Pose o, float cyc)
        {
            if (act is not (Act.Post or Act.Idle or Act.Look)) return;
            float hp = Repeat(cyc + 1.7f, 16f + Repeat(seed * 5.1f, 5f));
            float hat = Bump(hp, 0f, .45f, 1.5f, 2.25f) * (1 - alert);
            if (hat > 0f)
            {
                // arada şapkasına dokunur, başını hafif eğer
                o.torso.z += 8f * hat; o.torso.x += 5f * hat;
                o.head.z -= 10f * hat; o.head.x += 8f * hat;
                Vector3 at = StaffHeadPoint(o, new Vector3(.20f, .28f, .03f));
                Reach(ref o, true, at, hat);
                askR = HandShape.Pinch;
                return;
            }
            bool near = StaffGuestNear(1.9f);
            float gp = Repeat(cyc + 6.5f, 13f + Repeat(seed * 3.7f, 5f));
            float wave = Bump(gp, 0f, .55f, 2.4f, 3.2f);
            float k = Max(near ? 1f : 0f, wave) * (1 - alert);
            if (alert > 0f)
            {
                // gergin gecede kollar kavuşuk, gelene yalnız başıyla selam verir (#924)
                CrossArms(ref o, SmoothStep(0, 1, alert));
                if (near) o.head.x += 7f * alert * Max(0, Sin(t * 2.2f));
            }
            if (k <= 0f) return;
            // müşteriyi buyur eder: kol omuzdan yana-öne 60 derece açılır, avuç açık, baş hafif eğik
            float sway = Sin(t * 1.9f + seed) * 2f;
            o.torso.x += 5f * k; o.torso.y -= 4f * k;
            o.head.x += 9f * k; o.head.y -= 6f * k;
            o.shR = Vector3.Lerp(o.shR, new Vector3(-57f, 0f, 37f + sway), k);
            o.elR = Vector3.Lerp(o.elR, new Vector3(-10f, 0f, 0f), k);
            askR = HandShape.Flat;
        }

        // ---------- garson ----------
        /// Sol avucun tepsiyi taşıdığı yer ve bardak alınırken tepsinin geldiği yer.
        static readonly Vector3 TrayHold = new(-.16f, .645f, .325f), TrayNear = new(-.03f, .635f, .30f);
        void StaffWaiter(ref Pose o, float cyc)
        {
            if (act == Act.Cheer) return;
            bool collect = false; float lift = 0f, env = 0f;
            float p = Repeat(cyc + 3.3f, alert > .5f ? 6f : 12f); // gergin gecede bardakları iki kat sık toplar (#924)
            float bend = 0f;
            if (act is Act.Idle or Act.Look && gesture != Gesture.Give)
            {
                bend = Bump(p, 0f, .6f, 1.6f, 2.4f);
                lift = SmoothStep(0f, 1f, Clamp01((p - 1.6f) / .7f));
                env = Bump(p, .1f, .5f, 2.7f, 3.2f);
                collect = env > 0f;
                if (collect)
                {
                    // yanındaki masadan boş bardağı alıp tepsiye koyar (yalnız görüntü)
                    o.torso.x += 16f * bend; o.head.x += 10f * bend; o.head.y += 10f * bend;
                }
            }
            if (act == Act.Serve)
            {
                float np = Repeat(cyc, 7f);
                float nod = Bump(np, .5f, 1f, 1.8f, 2.3f);
                o.head.x += nod * 9f; o.torso.x += nod * 2f;
            }
            // sol el tepsiyi göğüs hizasında, dirsek bükülü taşır
            Reach(ref o, false, TrayHold, 1f);
            if (collect)
            {
                Vector3 tablePoint = new Vector3(.18f, .56f, .30f);
                Vector3 trayPoint = new Vector3(-.03f, .71f, .25f);
                Vector3 at = Vector3.Lerp(tablePoint, trayPoint, lift);
                Reach(ref o, true, at, env);
                if (p < 2.25f) askR = HandShape.Pinch;
            }
        }

        // ---------- temizlikçi ----------
        void StaffJanitor(ref Pose o, float cyc)
        {
            if (act == Act.Sweep)
            {
                float wp = Repeat(cyc + 2.2f, 14f);
                float wipe = Bump(wp, 0f, .5f, 1.8f, 2.5f);
                StaffBroomPose(ref o, cyc, wipe);
                return;
            }
            if (act is not (Act.Idle or Act.Look)) return;
            // elinde bezle yüzeyi siler
            o.torso.x += 10f; o.torso.y += Sin(t * 1.3f) * 8f; o.head.x += 12f;
            Vector3 at = new Vector3(.06f + Sin(t * 4.4f) * .14f, .70f + Sin(t * 8.8f) * .01f, .30f);
            Reach(ref o, true, at, 1f);
            askR = HandShape.Flat;
            staffClothOn = true;
        }

        // ---------- teknisyen ----------
        static Vector2 ClosestOnObb(Obb b, Vector2 p)
        {
            Vector2 d = p - b.c;
            float x = Clamp(Vector2.Dot(d, b.ax), -b.h.x, b.h.x);
            float y = Clamp(Vector2.Dot(d, b.ay), -b.h.y, b.h.y);
            return b.c + b.ax * x + b.ay * y;
        }

        /// Eşyanın gövdesinde from'a en yakın nokta. Sandalyeler sayılmaz: yürüme engelleri yalnız makinenin ve masanın kendisidir.
        public static Vector2 FixEdge(PlacedItem item, Vector2 from)
        {
            if (item.def != null && item.def.wall) return new Vector2(item.transform.position.x, item.transform.position.z);
            Vector2 best = from; float most = float.MaxValue;
            foreach (var b in item.NavBlocks())
            {
                var at = ClosestOnObb(b, from); float d = (at - from).sqrMagnitude;
                if (d < most) (best, most) = (at, d);
            }
            return best;
        }

        /// Teknisyenin onardığı eşya: önce aktif olaydan, yoksa yakınındaki bozuk/tamirlik eşyadan.
        PlacedItem StaffFixItem()
        {
            var w = World.I;
            if (!w || w.items == null || w.items.Count == 0) return null;
            if (!techAgent && !techAgentChecked) { techAgent = GetComponent<Agent>(); techAgentChecked = true; }
            var g = Tycoon.Game.I;
            if (g != null && techAgent && g.Find<Tycoon.Events>() is { } ev)
            {
                var lives = ev.Lives;
                for (int i = 0; i < lives.Count; i++)
                {
                    var l = lives[i];
                    if (l.helper == techAgent && l.item != 0 && w.items.TryGetValue(l.item, out var pi) && pi) return pi;
                }
            }
            Vector2 me = new(transform.position.x, transform.position.z);
            PlacedItem best = null; float bestD = 2.2f * 2.2f; bool bestBroken = false;
            foreach (var it in w.items.Values)
            {
                if (!it || it.data == null || it.built == null) continue;
                bool broken = it.data.broken;
                if (!broken && bestBroken) continue;
                Vector2 edge = FixEdge(it, me);
                float d2 = (edge - me).sqrMagnitude;
                if (d2 > 2.2f * 2.2f) continue;
                if ((broken && !bestBroken) || d2 < bestD) { bestD = d2; best = it; bestBroken = broken; }
            }
            return best;
        }

        static float StaffFixWorkY(PlacedItem item, float s)
        {
            if (!item || item.data == null) return .33f;
            string k = Tycoon.GamePacks.ModelOf(item.data.type);
            float wy = k is "roulette" or "blackjack" or "poker" or "hilo" or "barbut" or "fortune" ? .40f
                : k is "slot" or "videopoker" or "rocket" or "mines" or "jukebox" or "radio" ? .36f
                : .33f;
            return Clamp(wy / s, .28f, .44f);
        }

        /// Çömelerek tamirde sağ el eşyanın ön yüzünde küçük bir daire çizer; sol el işi tutar.
        void StaffTechHands(ref Pose o, float k, bool holdLeft, float workY, float workZ, bool againstFront)
        {
            float a = t * 6.5f;
            Vector3 work = againstFront
                ? new Vector3(.06f + Sin(a) * .015f, workY + Cos(a) * .010f, workZ)
                : new Vector3(.06f + Sin(a) * .015f, workY, workZ + Cos(a) * .012f);
            StaffAim(ref o, true, work, k);
            askR = HandShape.Fist;
            if (holdLeft)
            {
                StaffAim(ref o, false, new Vector3(-.05f, workY - .02f, workZ - .01f), k);
                askL = HandShape.Relaxed;
            }
        }

        void StaffTechnician(ref Pose o, float cyc)
        {
            if (act != Act.Fix) { techFixing = false; techTarget = null; return; }
            bool fresh = !techFixing || t < techLastT - .0005f;
            if (fresh) techFixStart = t;
            float dt = techFixing ? Clamp(t - techLastT, 0f, .2f) : 0f;
            techLastT = t;
            // eşya ve kenarı tamir başlarken bir kez bulunur: teknisyen de eşya da yerinde durur
            if (fresh || !techTarget)
            {
                techTarget = StaffFixItem();
                if (techTarget) techEdge = FixEdge(techTarget, new Vector2(transform.position.x, transform.position.z));
            }

            float s = Max(.3f, transform.lossyScale.y);
            float crouch = SmoothStep(0f, 1f, Clamp01((t - techFixStart) / .45f));
            float zHips = .05f, workY = .33f, workZ = .33f;
            bool againstFront = false;

            if (techTarget)
            {
                bool wall = techTarget.def != null && techTarget.def.wall;
                Vector2 me = new(transform.position.x, transform.position.z);
                Vector2 toEdge = techEdge - me;
                float dist = toEdge.magnitude;
                if (dist < 1e-4f)
                {
                    toEdge = new Vector2(techTarget.transform.position.x - me.x, techTarget.transform.position.z - me.y);
                    dist = toEdge.magnitude;
                }
                if (toEdge.sqrMagnitude > 1e-6f)
                {
                    float wantYaw = Atan2(toEdge.x, toEdge.y) * Rad2Deg;
                    if (fresh || dt <= 0f) transform.rotation = Quaternion.Euler(0f, wantYaw, 0f);
                    else transform.rotation = Quaternion.Euler(0f, LerpAngle(transform.eulerAngles.y, wantYaw, 1f - Exp(-14f * dt)), 0f);
                }
                float frontZ = (wall ? Max(dist, .20f) : dist) / s;
                float handZ = frontZ - .03f / s;
                zHips = Clamp(handZ - .27f, -.26f, .18f);
                zHips = Min(zHips, frontZ - .24f);
                workZ = Clamp(handZ, zHips + .20f, zHips + .31f);
                workZ = Min(workZ, frontZ - .025f / s);
                workY = StaffFixWorkY(techTarget, s);
                againstFront = true;
            }
            techFixing = true;

            if (crouch > 0f)
            {
                // Sol diz yerde, sağ ayak önde yere basar; inişte ayaklar yere gömülmesin diye kalça yüksekliği düzeltilir.
                o.y += (-.185f + .34f * (1f - crouch)) * crouch;
                o.z += zHips * crouch;
                o.legL = Vector3.Lerp(o.legL, new Vector3(10f, 0f, 0f), crouch);
                o.legR = Vector3.Lerp(o.legR, new Vector3(-90f, 0f, 0f), crouch);
                o.knL = Vector3.Lerp(o.knL, new Vector3(95f, 0f, 0f), crouch);
                o.knR = Vector3.Lerp(o.knR, new Vector3(90f, 0f, 0f), crouch);
                o.torso.x += 12f * crouch; o.head.x += 8f * crouch;
            }
            float wp = Repeat(cyc + 7.7f, 11f);
            float wipe = Bump(wp, 0f, .4f, 1.4f, 2f);
            if (wipe > 0f)
            {
                // sol eliyle alnını siler; çömelmişse sağ el işin üstünde kalır
                o.torso.x += 8f * wipe; o.head.x += 16f * wipe; o.head.z -= 6f * wipe;
                Vector3 brow = StaffHeadPoint(o, new Vector3(-.03f, .26f, .16f));
                StaffAim(ref o, false, brow, wipe);
                askL = HandShape.Relaxed;
                StaffTechHands(ref o, 1f, false, workY, workZ, againstFront);
                return;
            }
            // el çömelmeden önce yerini bulur: inerken eşyaya girmesin
            StaffTechHands(ref o, 1f, true, workY, workZ, againstFront);
        }

        // ---------- kasiyer, muhasebeci ----------
        void StaffGlasses(ref Pose o, float cyc, float offset)
        {
            float gp = Repeat(cyc + offset, 10f);
            float g = Bump(gp, 0f, .5f, 1.7f, 2.3f);
            if (g <= 0f) return;
            // gözlüğünün kenarını düzeltir
            o.head.x += 5f * g; o.head.y -= 8f * g; o.head.z -= 4f * g;
            Vector3 at = StaffHeadPoint(o, new Vector3(.16f, .19f, .11f));
            Reach(ref o, true, at, g);
            askR = HandShape.Pinch;
        }

        void StaffCashier(ref Pose o, float cyc)
        {
            if (act is Act.Idle or Act.Look) { StaffGlasses(ref o, cyc, 2.6f); return; }
            if (act != Act.Tend) return;
            // tuşlara basar; bankonun üstünde, yüz hizasının altında kalır
            if (alert > .5f)
            {
                // gergin gecede eller bankoda durur, gözü salonda
                o.torso = new Vector3(4, 0, 0); o.head = new Vector3(3, Sin(t * .7f + seed) * 24f, 0);
                ReachWorld(ref o, false, OnDesk(-.1f, .24f, .03f), 1f); ReachWorld(ref o, true, OnDesk(.1f, .24f, .03f), 1f);
                askL = askR = HandShape.Flat;
                return;
            }
            float tap = Max(0f, Sin(t * 7f));
            o.torso = new Vector3(7, Sin(t * .5f) * 4f, 0);
            o.head = new Vector3(15 + Sin(t * 1.1f) * 3f, Sin(t * .6f) * 8f, 0);
            ReachWorld(ref o, false, OnDesk(-.06f, .24f, .03f), 1f);
            ReachWorld(ref o, true, OnDesk(.07f + Sin(t * 1.9f) * .035f, .27f - tap * .015f, .03f), 1f);
            askL = HandShape.Relaxed; askR = HandShape.Point;
        }

        // ---------- müdür ----------
        void StaffManager(ref Pose o, float cyc)
        {
            if (act is not (Act.Idle or Act.Look or Act.Walk)) return;
            // eller arkada, gezinir
            float sway = act == Act.Walk ? Sin(phase) * 3f : 0f;
            o.shL = new Vector3(18 + sway, 0, -14); o.shR = new Vector3(18 - sway, 0, 14);
            o.elL = new Vector3(-38, 0, 46); o.elR = new Vector3(-38, 0, -46);
            if (act == Act.Walk) { o.torso.x -= 1.5f; return; }
            float wp = Repeat(cyc + 5.2f, 15f);
            float watch = Bump(wp, 0f, .5f, 2f, 2.7f);
            if (watch > 0f)
            {
                // saatine bakar
                o.head.x += 18f * watch; o.head.y -= 12f * watch; o.torso.x += 3f * watch;
                Reach(ref o, false, new Vector3(-.05f, .84f, .17f), watch);
                askL = HandShape.Relaxed;
                return;
            }
            float np = Repeat(cyc + 8.1f, 12f);
            float nod = Bump(np, 0f, .4f, 1.7f, 2.1f);
            if (nod > 0f) o.head.x += nod * (6f + 4f * Sin(t * 9f)); // onaylayan baş
        }

        // ---------- şarkıcı ----------
        void StaffSinger(ref Pose o, float cyc)
        {
            if (act != Act.Sing) return;
            // yüz görünsün diye baş hafif kalkık ve salınır
            o.head = new Vector3(-6f + Sin(t * 3.2f) * 4f, Sin(t * .8f) * 12f, 0f);
            // mikrofon eli boyun/göğüs üstünde durur, yüzü kapatmaz
            Reach(ref o, true, new Vector3(.06f, .74f + o.y, .20f), 1f);
            askR = HandShape.Fist;
            // sol kol şarkıyla yana-aşağı açılıp kapanır, dirsek kıvrılmaz
            float open = .5f + .5f * Sin(t * 3f + seed);
            o.shL = new Vector3(-6f - 4f * open, 6f, -40f - 18f * open);
            o.elL = new Vector3(-10f - 6f * open, 0f, 0f);
            askL = HandShape.Flat;
        }

        // ---------- piyanist ----------
        Transform StaffPianoAt()
        {
            if (staffPiano) return staffPiano;
            if (GetComponent<Agent>() is { seat: { item: { } mine } } && mine.data != null && mine.data.type == "piano")
                return staffPiano = mine.transform;
            if (!World.I || World.I.items == null) return null;
            PlacedItem best = null; float near = 6.25f;
            Vector3 me = transform.position;
            foreach (var it in World.I.items.Values)
            {
                if (!it || it.data == null || it.data.type != "piano") continue;
                Vector3 d = it.transform.position - me; d.y = 0f;
                float q = d.sqrMagnitude;
                if (q < near) { near = q; best = it; }
            }
            return staffPiano = best ? best.transform : null;
        }

        void StaffPianist(ref Pose o, float cyc)
        {
            if (act != Act.Piano) return;
            // klavyeye yaklaşır, müzikle salınır
            o.z = .13f;
            o.torso = new Vector3(12f + Sin(t * 1.1f) * 2f, Sin(t * .8f) * 4f, Sin(t * 1.7f) * 4f);
            o.head = new Vector3(8f + Sin(t * 2.2f) * 4f, Sin(t * .8f) * 8f, Sin(t * 1.7f) * 4f);
            float wl = .10f + .03f * Sin(t * 1.3f + seed);
            float wr = .10f + .03f * Sin(t * 1.3f + seed + 1.9f);
            float liftL = Bump(Repeat(cyc + 4.9f, 7.6f), 6f, 6.3f, 6.9f, 7.3f);
            float liftR = Bump(Repeat(cyc + 1.3f, 7.6f), 6f, 6.3f, 6.9f, 7.3f);
            Vector3 kl, kr;
            var piano = StaffPianoAt();
            if (piano)
            {
                kl = transform.InverseTransformPoint(piano.TransformPoint(new Vector3(-wl, .57f + liftL * .02f, -.20f)));
                kr = transform.InverseTransformPoint(piano.TransformPoint(new Vector3(wr, .57f + liftR * .02f, -.20f)));
            }
            else
            {
                kl = new Vector3(-wl, .57f + liftL * .02f, .28f);
                kr = new Vector3(wr, .57f + liftR * .02f, .28f);
            }

            Reach(ref o, false, kl, 1f); Reach(ref o, true, kr, 1f);
            askL = askR = HandShape.Flat;
        }

        // ---------- bez ve tamir anahtarı ----------
        /// Temizlikçinin bezini ve tamirdeki teknisyenin anahtarını (yalnız görüntü) eline göre yerleştirir.
        void PlaceStaffProp()
        {
            if (look.role == Role.Technician && act == Act.Fix && figure != null && GameMode.HouseEdge && tray)
            {
                // Anahtar eşyanın ön yüzüne paralel döner, içine saplanmaz
                tray.position = elR.TransformPoint(new Vector3(0f, -.16f, .006f));
                tray.rotation = transform.rotation * Quaternion.Euler(0f, -86f, 0f) * Quaternion.Euler(Sin(t * 7f) * 35f, 0f, 0f);
            }
            bool on = staffClothOn && figure != null && GameMode.HouseEdge && look.role == Role.Janitor;
            if (on && !staffCloth)
            {
                var (m, s) = PersonMesh.Get("staff cloth", StaffClothMesh);
                staffCloth = Mats.Spawn("Cloth", m, s, transform).transform;
            }
            if (!staffCloth) return;
            if (staffCloth.gameObject.activeSelf != on) staffCloth.gameObject.SetActive(on);
            if (!on) return;
            staffCloth.position = elR.TransformPoint(new Vector3(0, -.18f, .024f));
            staffCloth.rotation = transform.rotation * Quaternion.Euler(0, 0, 14f);
        }

        static void StaffClothMesh(MeshKit k)
        {
            k.Box(Vector3.zero, new Vector3(.105f, .016f, .08f), Pal.White, .008f);
            k.Box(new Vector3(.012f, .012f, -.01f), new Vector3(.085f, .012f, .06f), Pal.LightGray, .006f);
        }
    }
}
