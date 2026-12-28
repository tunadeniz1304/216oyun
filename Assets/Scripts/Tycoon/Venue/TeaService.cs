using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Kahvehane çay ocağı: görevli, tepsideki bardaklar, müşteriye servis ve doldurma.
    /// Yalnız House Edge'de çalışır; eski modlarda eski görünüm korunur.
    public class TeaService : GameSystem
    {
        public override int Order => 22; // bedenler (10) ve oda uğramaları (20) sonrası

        public const int TrayCapacity = 6;
        public const string KeeperName = "TeaKeeper";
        public const string ServedCupName = "TeaServedCup";
        public static string CupPart(int index) => "tea_cup_" + index;
        /// Servisin anları (saniye): bardak tepsiden alınır, eller buluşur, bardak geçer. Müşterisizse aynı anda tabağa konur.
        const float PickAt = .4f, PassAt = 1.15f, PassFor = .16f, HandoffDuration = PassAt + PassFor;
        /// Müşterinin bardağı tabağa bırakması ve çaycının boşu toplaması (saniye).
        const float PutBack = 1f, ClearFor = .9f;
        /// Bardağın ölçeği ve tutulduğu yükseklik (metre). İzometrik uzaklıktan seçilsin diye biraz büyüktür.
        const float CupScale = 1.35f, Grip = .055f;
        public const string SaucerName = "TeaSaucer", StepName = "TeaStep";

        class GuestRef { public Agent agent; public Action<Agent> mind; }
        class Visit
        {
            public Agent agent;
            public Action<Agent> mind, next;
            public Vector2 spot;
            public bool started, arrived;
            public float stayLeft;
        }

        readonly Dictionary<Guest, GuestRef> bodies = new();
        System.Random rng = new(19);
        PlacedItem teaItem;
        PersonBody keeper;
        Vector3 pickedFrom; // tepsideki yeri, ocağın ölçüsünde
        float handedBack = -1; // müşteri bardağı bırakalı geçen süre; -1 bırakmadı
        GameObject servedCup, saucer, step;
        Visit activeVisit;
        Agent servingGuest;
        World hookedWorld;
        int cupsOnTray = TrayCapacity, servedCount, visitsTonight;
        bool refilling;
        float refillWait, refillStep, serveAnim, serveElapsed, servedCupTimer, nextVisitIn = 3f, idleServeIn = 7f, lookCycle;

        public int CupsOnTray => cupsOnTray;
        public bool Refilling => refilling;
        public int ServedCount => servedCount;
        public int VisitsTonight => visitsTonight;
        public bool HasKeeper => keeper != null && keeper;
        public PersonBody Keeper => keeper;
        /// Çaycının personel listesindeki durumu: çay verirken ya da tepsiyi doldururken Busy, yoksa Idle. Gece değilse null.
        public StaffFloor.Doing? KeeperDoing => !HasKeeper || G.Phase != Phase.Night ? null : refilling || activeVisit is { arrived: true } || serveAnim > 0 ? StaffFloor.Doing.Busy : StaffFloor.Doing.Idle;
        /// Çaycının görünüşü; listedeki resmi de budur.
        public static Look KeeperLook() => new()
        {
            role = Role.Bartender, skin = Pal.Skin2, hair = Pal.Hair2, style = Hair.Short,
            top = Pal.Charcoal, bottom = Pal.Charcoal, accent = Pal.White, shoe = Pal.Black,
            sleeves = true, mustache = true, gear = Gear.Apron, build = Build.Normal
        };
        public bool GuestAtCounter => activeVisit != null && activeVisit.agent && activeVisit.arrived;
        public bool ServedCupVisible => servedCup && servedCup.activeSelf;
        public Vector3 KeeperLocalPos => keeper ? keeper.transform.localPosition : Vector3.zero;
        public bool CupInKeeperHand => ServedCupVisible && serveElapsed < HandoffDuration;
        public bool CupInGuestHand => ServedCupVisible && servingGuest != null && servingGuest && serveElapsed >= HandoffDuration;
        public Agent DrinkingGuest => CupInGuestHand ? servingGuest : null;
        public Vector3 ServedCupWorldPos => servedCup ? servedCup.transform.position : Vector3.zero;

        /// Çaycının samovarın uzağında, açık tepsinin arkasındaki çalışma noktası (eşya yerel x'i).
        public static float KeeperX(PlacedItem tea) => KeeperX(Length(tea));
        static float Length(PlacedItem tea) => tea && tea.data != null && tea.data.len > 0 ? tea.data.len : 1.6f;
        internal const float CounterTop = .8425f;
        internal static Vector3 SamovarAt(float L) => new(-L / 2 + .22f, CounterTop, -.22f);
        // Dar tezgâhta lavabo ortaya geçer, tepsi ocakçının önünde kalır.
        internal static Vector3 SinkAt(float L) => L <= 1.45f
            ? new(-L / 2 + .6f, CounterTop, -.17f) : new(L / 2 - .2f, CounterTop, -.205f);
        internal static Vector3 TrayAt(float L) => new(L <= 1.45f ? -L / 2 + .96f : Mathf.Min(KeeperX(L), L / 2 - .58f), CounterTop, -.21f);
        internal static Vector3 CupAt(float L, int i)
        {
            float angle = i * 2 * Mathf.PI / TrayCapacity;
            return TrayAt(L) + new Vector3(Mathf.Sin(angle) * .104f, .008f, Mathf.Cos(angle) * .104f);
        }

        static float KeeperX(float L)
        {
            if (L > 1.45f) return Mathf.Clamp(-L * .5f + 1.06f, .18f, L * .5f - .36f);
            return Mathf.Min(L * .5f - .24f, -L * .5f + .92f);
        }

        static Vector2 P(float r, float y) => new(r, y);

        static PlacedItem FindTea()
        {
            var w = World.I;
            if (!w || w.items == null) return null;
            foreach (var p in w.items.Values)
                if (p && p.data != null && p.data.type == "tea") return p;
            return null;
        }

        // ---------- mekân olayları ----------
        public override void MovedIn() { HookWorld(); Sync(); }
        public override void Loaded() { HookWorld(); Sync(); }
        public override void DayStart() { HookWorld(); Sync(); }
        public override void MovingOut(VenueData old) { UnhookWorld(); ClearVisuals(); }

        void HookWorld()
        {
            if (World.I == null || hookedWorld == World.I) return;
            UnhookWorld();
            hookedWorld = World.I;
            hookedWorld.Changed += OnWorldChanged;
        }

        void UnhookWorld()
        {
            if (hookedWorld) hookedWorld.Changed -= OnWorldChanged;
            hookedWorld = null;
        }

        void OnWorldChanged()
        {
            if (Game.I != G) { UnhookWorld(); return; }
            Sync();
        }

        // ---------- gece ----------
        public override void NightStart()
        {
            rng = new System.Random(G.Night * 37 + 19);
            bodies.Clear();
            activeVisit = null;
            servingGuest = null;
            cupsOnTray = TrayCapacity;
            refilling = false;
            refillWait = refillStep = serveAnim = serveElapsed = servedCupTimer = 0;
            servedCount = visitsTonight = 0;
            nextVisitIn = 3.0f;
            idleServeIn = 7.0f;
            lookCycle = 0;
            HookWorld();
            Sync();
            if (G.Skipping || World.I == null) return;
            if (G.Find<NightShift>()?.Sim is { } sim)
            {
                sim.Arrived += Arrived;
                sim.Left += Left;
            }
        }

        public override void NightEnd(NightReport report)
        {
            bodies.Clear();
            activeVisit = null;
            servingGuest = null;
            servedCupTimer = 0;
            serveElapsed = 0f;
            refilling = false;
            cupsOnTray = TrayCapacity;
            Sync();
        }

        void Arrived(Guest g)
        {
            if (G.Find<NightFloor>()?.BodyOf(g) is { } a)
                bodies[g] = new GuestRef { agent = a, mind = a.brain };
        }

        void Left(Guest g)
        {
            if (!bodies.Remove(g, out var b)) return;
            if (!b.agent || g.why != Leave.Done || activeVisit != null || refilling || cupsOnTray <= 0 || !Reaches(b.agent)) return;
            if (rng.NextDouble() >= .45) return;
            StartVisit(b.agent, Out);
        }

        static void Out(Agent a) => a.SendOut();

        public override void Tick(float dt)
        {
            if (G.Skipping || World.I == null) return;
            var tea = FindTea();
            if (!tea) { ClearVisuals(); return; }
            if (!keeper || teaItem != tea) Sync();
            if (GameMode.Dark) { if (keeper) keeper.act = Act.Idle; return; }

            // Aktif ziyaret: müşteri tezgâha varınca çay servis edilir, süresi bitince eski işine döner.
            if (activeVisit != null)
            {
                var v = activeVisit;
                if (!v.agent || v.agent.brain != v.mind) FinishVisit(false);
                else
                {
                    var a = v.agent;
                    if (!v.arrived && v.started && (a.StateName == "Think" || (a.Pos - v.spot).sqrMagnitude < .04f))
                    {
                        v.arrived = true;
                        ServeCup(tea, a);
                    }
                    if (v.arrived)
                    {
                        v.stayLeft -= dt;
                        if (handedBack < 0 && v.stayLeft <= PutBack && CupInGuestHand) handedBack = 0;
                        if (v.stayLeft <= 0) FinishVisit(true);
                    }
                }
            }

            if (servedCupTimer > 0)
            {
                servedCupTimer -= dt;
                if (servedCupTimer <= 0 && !GuestAtCounter) SetServedCup(false);
            }
            if (!GuestAtCounter && servedCupTimer <= 0 && ServedCupVisible) SetServedCup(false);
            if (serveAnim > 0) serveAnim -= dt;
            if (ServedCupVisible)
            {
                serveElapsed += dt;
                if (handedBack >= 0) handedBack += dt;
                MoveHands(tea);
                // EditMode'da gövde pozu kendiliğinden ilerlemez; burada yürüt.
                if (!Application.isPlaying && dt > 0f)
                {
                    if (keeper) { keeper.Advance(dt); keeper.PoseAt(serveElapsed); }
                    if (servingGuest && servingGuest.body) { servingGuest.body.Advance(dt); servingGuest.body.PoseAt(serveElapsed); }
                }
                PositionServedCup(tea);
            }

            if (refilling)
            {
                refillStep -= dt;
                if (refillStep <= 0)
                {
                    cupsOnTray = Mathf.Min(TrayCapacity, cupsOnTray + 1);
                    ApplyTray(tea);
                    if (cupsOnTray % 2 == 1) speaker("pour", tea.transform.position, .26f, 1.18f); // altı bardağa üç dolum sesi
                    refillStep = .55f;
                    if (cupsOnTray >= TrayCapacity) refilling = false;
                }
            }
            else if (cupsOnTray <= 0)
            {
                refillWait -= dt;
                if (refillWait <= 0) { refilling = true; refillStep = .5f; }
            }
            else
            {
                nextVisitIn -= dt;
                if (nextVisitIn <= 0 && activeVisit == null)
                {
                    GuestRef pick = null;
                    foreach (var b in bodies.Values)
                        if (Free(b)) { pick = b; break; }
                    if (pick != null && StartVisit(pick.agent, pick.mind))
                    {
                        nextVisitIn = 5.5f + (float)rng.NextDouble() * 4f;
                        idleServeIn = 9f;
                    }
                    else nextVisitIn = 2f;
                }
                idleServeIn -= dt;
                if (idleServeIn <= 0 && activeVisit == null)
                {
                    ServeCup(tea, null);
                    idleServeIn = 6.5f + (float)rng.NextDouble() * 3f;
                }
            }

            if (keeper)
            {
                if (serveAnim > 0 || refilling) keeper.act = Act.Tend;
                else
                {
                    lookCycle += dt;
                    if (lookCycle >= 6f) lookCycle -= 6f;
                    keeper.act = lookCycle < 2f ? Act.Look : Act.Tend;
                }
            }
        }

        /// Çayın sesi: ses, yer, yükseklik, perde. Hareketle aynı anda çalar (#695). Testler kendi kulağını takar.
        public Action<string, Vector3, float, float> speaker = (sound, at, loud, pitch) => { if (Application.isPlaying) Sfx.Now(sound, at, loud, pitch); };

        /// Omzu bundan alçak olanın eli tezgâhın üstünden çaycıya yetişmez (metre); çaya çağrılmaz.
        public const float LowestShoulder = .63f;
        static bool Reaches(Agent a) => a.body && a.body.StandShoulder >= LowestShoulder;

        static bool Free(GuestRef b) => b.agent && Reaches(b.agent) && b.agent.brain == b.mind && !b.agent.wantsOut && b.agent.waitAt == null && b.agent.StateName is "Use" or "Think" && !b.agent.Awaited;

        // ---------- ziyaret ve servis ----------
        bool StartVisit(Agent a, Action<Agent> next)
        {
            var tea = FindTea();
            if (!tea || !World.I || World.I.nav == null) return false;
            var o = tea.Footprint;
            float kx = KeeperX(tea);
            var front = o.c + o.ax * kx - o.ay * (o.h.y + .22f);
            int region = Crowd.I ? Mathf.Max(1, World.I.nav.Region(Crowd.I.DoorInside)) : 1;
            if (!World.I.nav.Nearest(front, 1.5f, out var spot, region)) return false;
            var face = tea.transform.TransformPoint(new Vector3(kx, 0f, -.18f));
            var v = new Visit { agent = a, next = next, spot = spot, stayLeft = 4.2f + (float)rng.NextDouble() * 1.8f };
            v.mind = x =>
            {
                if (!v.started)
                {
                    v.started = true;
                    if (x.GoNear(v.spot, Act.Look, v.stayLeft + 1f, face)) return;
                }
                if (activeVisit == v) FinishVisit(true);
                else
                {
                    if (x.brain == v.mind) x.brain = v.next;
                    x.Halt(Act.Idle, 0);
                }
            };
            activeVisit = v;
            a.wantsOut = false;
            a.brain = v.mind;
            if (a.Using) a.StandUp(); else a.Halt(Act.Idle, 0);
            visitsTonight++;
            return true;
        }

        /// Ziyareti bitirir. restore: ajanın eski beyni geri verilir ve boşta bekletilir.
        void FinishVisit(bool restore)
        {
            var v = activeVisit;
            if (v == null) return;
            activeVisit = null;
            if (v.agent && v.agent.body) v.agent.body.LeaveTea();
            if (v.agent && v.agent.body) v.agent.body.ComeNear(0);
            if (servingGuest == v.agent)
            {
                bool left = handedBack >= PutBack * .6f; // bardak tabakta: çaycı toplar
                servingGuest = null;
                servedCupTimer = left ? ClearFor + .3f : 0f;
                if (!left) SetServedCup(false);
            }
            if (!restore) return;
            if (v.agent)
            {
                if (v.agent.brain == v.mind) v.agent.brain = v.next;
                v.agent.Halt(Act.Idle, 0);
            }
        }

        void ServeCup(PlacedItem tea, Agent guest)
        {
            if (cupsOnTray <= 0) return;
            cupsOnTray--;
            var taken = tea.transform.Find("Model/" + CupPart(cupsOnTray));
            pickedFrom = taken ? tea.transform.InverseTransformPoint(taken.position) : CupAt(Length(tea), cupsOnTray);
            servedCount++;
            servingGuest = guest;
            serveElapsed = 0f;
            handedBack = -1;
            serveAnim = 1.6f;
            servedCupTimer = guest ? 4.5f : 3.4f;
            ApplyTray(tea);
            if (!servedCup) EnsureServedCup(tea);
            SetServedCup(true);
            if (keeper) keeper.act = Act.Tend;
            MoveHands(tea);
            PositionServedCup(tea);
            if (cupsOnTray == 0) refillWait = 2.4f;
            if (guest && StoryUI.I) StoryUI.I.Bubble(guest.transform, 1.62f, Ico.Glass, 2.2f);
            if (guest) speaker("tea", tea.transform.position, .42f, 1); // müşterisiz hazırlanan bardak sessizdir
        }

        /// Tabağın tezgâhtaki yeri; bardak üstünde durur.
        /// Tepsinin üstüne binmez: uzun ocakta tepsiyle lavabonun arasında, kısada ocakla tepsinin arasındadır.
        static Vector3 SaucerSpot(PlacedItem tea) => Length(tea) > 1.45f
            ? new(KeeperX(tea) + .17f, CounterTop, -.455f) : new(KeeperX(tea) - .3f, CounterTop, -.415f);
        Vector3 OnSaucer(PlacedItem tea) => tea.transform.TransformPoint(SaucerSpot(tea) + Vector3.up * .008f);

        /// Müşteri tezgâhta ve bardak onun için mi.
        bool GuestHere => servingGuest && servingGuest.body && activeVisit != null && activeVisit.agent == servingGuest && activeVisit.arrived;

        /// Müşterinin tezgâha değmeden yanaşabileceği kadar (metre).
        float Near(PlacedItem tea) => Mathf.Clamp(-tea.transform.InverseTransformPoint(servingGuest.transform.position).z - .51f - .13f, 0, .16f);

        /// Ellerin buluştuğu yer: tezgâhın üstünde, ikisinin ortasında.
        Vector3 Meeting(PlacedItem tea)
        {
            var at = Vector3.Lerp(keeper.transform.position, servingGuest.transform.position, .58f);
            at.y = tea.transform.position.y + .96f - Mathf.Clamp((.7f - servingGuest.body.StandShoulder) * .9f, 0, .06f); // tepsideki bardakların üstünden geçer, kısaya biraz alçalır
            return at;
        }

        /// Bardak geçerken iki el arasındaki uzaklık (metre); testler ve galeri okur.
        public float HandGap { get; private set; }

        /// Çaycı toplamaya başlayalı geçen süre; başlamadıysa eksi.
        float Clearing => ClearFor - servedCupTimer;

        /// Ellere bu an nereye gideceklerini söyler; bardak sonra ele göre yerleşir.
        void MoveHands(PlacedItem tea)
        {
            var up = Vector3.up * Grip; var saucerAt = OnSaucer(tea) + up;
            var guest = GuestHere ? servingGuest.body : null;
            if (guest)
            {
                guest.ComeNear(serveElapsed < HandoffDuration || handedBack >= 0 && handedBack < PutBack * .6f ? Near(tea) : 0); // içerken biraz geridedir: eli tezgâha girmez
                if (serveElapsed < HandoffDuration) { if (serveElapsed > PickAt) guest.ReachTea(Meeting(tea)); }
                else if (handedBack >= PutBack * .6f) guest.LeaveTea();
                else if (handedBack >= 0) guest.ReachTea(saucerAt);
                else guest.HoldTea(Mathf.Clamp01(Mathf.Sin((serveElapsed - HandoffDuration - .35f) * 2.1f) * 1.4f));
            }
            if (!keeper) return;
            if (serveElapsed < PickAt) keeper.ReachTea(tea.transform.TransformPoint(pickedFrom) + up);
            else if (serveElapsed < HandoffDuration + .05f) keeper.ReachTea(guest ? Meeting(tea) : saucerAt);
            else if (!guest && Clearing > 0) keeper.ReachTea(Clearing < ClearFor * .5f ? saucerAt : tea.transform.TransformPoint(new Vector3(KeeperX(tea) + .1f, .7f, .06f)));
            else keeper.LeaveTea();
        }

        /// Bardak ya tepside, ya bir elde, ya tabaktadır; aradaki geçiş eller değerken olur.
        void PositionServedCup(PlacedItem tea)
        {
            if (!tea || !servedCup || !servedCup.activeSelf) return;
            var tray = tea.transform.TransformPoint(pickedFrom); var plate = OnSaucer(tea); var rot = tea.transform.rotation;
            var mine = keeper ? InHand(keeper) : plate;
            float Over(float from, float seconds) => Mathf.SmoothStep(0, 1, Mathf.Clamp01((serveElapsed - from) / seconds));
            if (servingGuest && !GuestHere) servingGuest = null;
            Vector3 at;
            if (serveElapsed < PassAt) at = Vector3.Lerp(tray, mine, Over(PickAt - .08f, .12f));
            else if (servingGuest)
            {
                var body = servingGuest.body;
                at = Vector3.Lerp(mine, InHand(body), Over(PassAt, PassFor));
                if (serveElapsed < PassAt + PassFor) HandGap = Vector3.Distance(mine, InHand(body));
                rot = body.transform.rotation * Quaternion.Euler(body.TeaTilt, 0, 0);
                if (handedBack >= 0) at = Vector3.Lerp(at, plate, Mathf.SmoothStep(0, 1, (handedBack - PutBack * .45f) / (PutBack * .15f)));
            }
            else
            {
                at = Vector3.Lerp(mine, plate, Over(PassAt, .12f));
                if (Clearing > 0) at = Vector3.Lerp(plate, mine, Mathf.SmoothStep(0, 1, (Clearing - ClearFor * .4f) / .1f));
            }
            servedCup.transform.SetPositionAndRotation(at, rot);
            // tepside ve tabakta gerçek boyundadır, eldeyken uzaktan seçilsin diye biraz büyür
            float held = Over(PickAt, .5f);
            if (!servingGuest) held *= 1 - Over(PassAt - .2f, .3f); else if (handedBack >= 0) held *= 1 - Mathf.Clamp01(handedBack / (PutBack * .5f));
            servedCup.transform.localScale = Vector3.one * Mathf.Lerp(1, CupScale, held);
        }

        /// Bardağın tabanı: tutulan yerin altında, eğilince onunla döner.
        static Vector3 InHand(PersonBody body) => body.TeaPalm - body.transform.rotation * Quaternion.Euler(body.TeaTilt, 0, 0) * new Vector3(0, Grip, 0);

        // ---------- görünürlük ----------
        /// Çay ocağının çocuklarını (çaycı, tepsi, servis bardağı) mevcut durumla eşitler.
        public void Sync()
        {
            var tea = FindTea();
            if (!tea || !GameMode.HouseEdge)
            {
                ClearVisuals();
                return;
            }
            if (teaItem != tea)
            {
                ClearVisuals();
                teaItem = tea;
            }
            EnsureKeeper(tea);
            ApplyTray(tea);
            EnsureServedCup(tea);
            SetServedCup(servedCupTimer > 0 || GuestAtCounter);
        }

        void ClearVisuals()
        {
            if (activeVisit != null) FinishVisit(true);
            servingGuest = null;
            serveElapsed = 0f;
            if (keeper) DestroyObject(keeper.gameObject);
            keeper = null;
            if (servedCup) DestroyObject(servedCup);
            if (saucer) DestroyObject(saucer);
            if (step) DestroyObject(step);
            servedCup = saucer = step = null;
            teaItem = null;
        }

        static void DestroyObject(GameObject go)
        {
            if (!go) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(go);
            else UnityEngine.Object.DestroyImmediate(go);
        }

        void EnsureKeeper(PlacedItem tea)
        {
            if (!keeper || keeper.transform.parent != tea.transform)
            {
                if (keeper) DestroyObject(keeper.gameObject);
                keeper = null;
                var existing = tea.transform.Find(KeeperName);
                if (existing) keeper = existing.GetComponent<PersonBody>();
                if (!keeper)
                {
                    if (existing) DestroyObject(existing.gameObject);
                    var go = new GameObject(KeeperName);
                    go.transform.SetParent(tea.transform, false);
                    go.transform.localPosition = new Vector3(KeeperX(tea), 0, .16f);
                    go.transform.localRotation = Quaternion.Euler(0, 180, 0);
                    go.transform.localScale = Vector3.one * World.I.data.people.height;
                    keeper = go.AddComponent<PersonBody>();
                    keeper.Init(KeeperLook());
                    keeper.act = Act.Tend;
                    keeper.PoseAt(0);
                }
            }
            // Omzu tezgâhın üstünde kalsın diye alçak bir basamakta durur; yoksa uzanırken yüzü tepsiye giriyor.
            float up = Mathf.Clamp(CounterTop + .15f - keeper.StandShoulder, 0, .16f);
            keeper.transform.localPosition = new Vector3(KeeperX(tea), up, .15f);
            if (!step)
            {
                var old = tea.transform.Find(StepName);
                var (mesh, subs) = PersonMesh.Get("tea step", k => k.Box(new Vector3(0, .5f, 0), new Vector3(.34f, 1, .24f), Pal.WoodDark, .012f));
                step = old ? old.gameObject : Mats.Spawn(StepName, mesh, subs, tea.transform, Vector3.zero);
            }
            step.SetActive(up > .01f);
            step.transform.localPosition = new Vector3(KeeperX(tea), 0, .15f);
            step.transform.localScale = new Vector3(1, Mathf.Max(.01f, up), 1);
            var stepGuard = step.GetComponent<TeaVisualGuard>();
            if (!stepGuard) stepGuard = step.AddComponent<TeaVisualGuard>();
            stepGuard.Setup(tea.transform.Find("Model"));
            keeper.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var guard = keeper.GetComponent<TeaVisualGuard>();
            if (!guard) guard = keeper.gameObject.AddComponent<TeaVisualGuard>();
            guard.Setup(tea.transform.Find("Model"));
        }

        void ApplyTray(PlacedItem tea)
        {
            if (!tea) return;
            var model = tea.transform.Find("Model");
            if (!model) return;
            for (int i = 0; i < TrayCapacity; i++)
            {
                var cup = model.Find(CupPart(i));
                if (cup) cup.gameObject.SetActive(i < cupsOnTray);
            }
        }

        /// Tezgâhın önünde bekleyen tabak.
        static void BuildSaucer(MeshKit k) => k.Lathe(new[] { P(0, 0), P(.04f, 0), P(.044f, .006f), P(0, .006f) }, 14, Pal.White);

        /// Elden ele geçen ince belli bardak (önbellekli).
        static void BuildServedCup(MeshKit k)
        {
            k.Lathe(new[] { P(0, 0), P(.017f, 0), P(.021f, .02f), P(.015f, .038f), P(.022f, .06f), P(0, .06f) }, 10, Pal.RedDark);
            k.S = Sub.Glass;
            k.Lathe(new[] { P(.019f, 0), P(.023f, .02f), P(.017f, .038f), P(.026f, .074f) }, 10, Pal.White);
        }

        void EnsureServedCup(PlacedItem tea)
        {
            if (!servedCup || servedCup.transform.parent != tea.transform)
            {
                if (servedCup) DestroyObject(servedCup);
                var existing = tea.transform.Find(ServedCupName);
                servedCup = existing ? existing.gameObject : null;
                if (!servedCup)
                {
                    var (mesh, subs) = PersonMesh.Get("tea_served_cup", BuildServedCup);
                    servedCup = Mats.Spawn(ServedCupName, mesh, subs, tea.transform, SaucerSpot(tea));
                    servedCup.SetActive(false);
                }
            }
            if (!saucer || saucer.transform.parent != tea.transform)
            {
                if (saucer) DestroyObject(saucer);
                var old = tea.transform.Find(SaucerName);
                var (mesh, subs) = PersonMesh.Get("tea_saucer", BuildSaucer);
                saucer = old ? old.gameObject : Mats.Spawn(SaucerName, mesh, subs, tea.transform, SaucerSpot(tea));
            }
            saucer.transform.localPosition = SaucerSpot(tea);
            var plateGuard = saucer.GetComponent<TeaVisualGuard>();
            if (!plateGuard) plateGuard = saucer.AddComponent<TeaVisualGuard>();
            plateGuard.Setup(tea.transform.Find("Model"));
            var guard = servedCup.GetComponent<TeaVisualGuard>();
            if (!guard) guard = servedCup.AddComponent<TeaVisualGuard>();
            guard.Setup(tea.transform.Find("Model"), LateSyncCup);
        }

        void LateSyncCup()
        {
            if (ServedCupVisible && teaItem) PositionServedCup(teaItem);
        }

        void SetServedCup(bool on)
        {
            if (!servedCup && teaItem != null) EnsureServedCup(teaItem);
            if (servedCup) servedCup.SetActive(on);
            if (on) return;
            if (keeper) keeper.LeaveTea();
            if (servingGuest && servingGuest.body) { servingGuest.body.LeaveTea(); servingGuest.body.ComeNear(0); }
            servingGuest = null; serveElapsed = 0f; handedBack = -1;
        }

        // ---------- test ve F1 menüsü ----------
        public void ForceServe()
        {
            var tea = FindTea();
            if (!tea) return;
            if (cupsOnTray == 0) { refilling = false; cupsOnTray = TrayCapacity; }
            ServeCup(tea, null);
        }

        /// Salondaki boş bir misafiri çay servisine çağırır; uygun misafir yoksa tezgâha çay koyar.
        public void ForceGuestVisit()
        {
            var tea = FindTea();
            if (!tea || !GameMode.HouseEdge) { ForceServe(); return; }
            Agent guest = null;
            Action<Agent> mind = null;
            if (Crowd.I)
            {
                foreach (var a in Crowd.I.all)
                {
                    if (!a || a.role != Role.Guest || !a.body || !Reaches(a) || a.wantsOut || a.waitAt != null) continue;
                    if (a.StateName != "Use" && a.StateName != "Think") continue;
                    guest = a;
                    mind = a.brain;
                    break;
                }
            }
            if (guest == null)
            {
                foreach (var b in bodies.Values)
                    if (Free(b)) { guest = b.agent; mind = b.mind; break; }
            }
            if (guest != null)
            {
                if (activeVisit != null) FinishVisit(true);
                if (StartVisit(guest, mind))
                {
                    idleServeIn = 9f;
                    return;
                }
            }
            ForceServe();
        }

        public void RefillNow()
        {
            var tea = FindTea();
            if (!tea) return;
            refilling = false;
            cupsOnTray = TrayCapacity;
            servedCupTimer = 0;
            servingGuest = null;
            serveElapsed = 0f;
            ApplyTray(tea);
            SetServedCup(false);
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Tea tray", () => $"{cupsOnTray}/{TrayCapacity}{(refilling ? " (refilling)" : "")}, served {servedCount}");
            m.Button("Serve a tea", ForceServe);
            m.Button("Refill tea tray", RefillNow);
            m.Button("Guest tea service", ForceGuestVisit);
        }

        /// Çay ocağı ek görsellerini eski modlarda temizler, eşya modeli gizliyken gizler.
        /// PersonBody'den sonra çalışıp bardağı kemikli ele aynı karede kilitler.
        [DefaultExecutionOrder(70)]
        class TeaVisualGuard : MonoBehaviour
        {
            Transform model;
            Renderer[] renderers;
            Action onLate;

            public void Setup(Transform teaModel, Action late = null)
            {
                model = teaModel;
                onLate = late;
                renderers = GetComponentsInChildren<Renderer>(true);
            }

            void Update()
            {
                if (!GameMode.HouseEdge) Destroy(gameObject);
            }

            void LateUpdate()
            {
                if (!GameMode.HouseEdge) { Destroy(gameObject); return; }
                onLate?.Invoke();
                if (!model && transform.parent) model = transform.parent.Find("Model");
                if (!model || renderers == null) return;
                bool on = model.gameObject.activeSelf;
                for (int i = 0; i < renderers.Length; i++)
                    if (renderers[i] && renderers[i].enabled != on) renderers[i].enabled = on;
            }
        }
    }
}
