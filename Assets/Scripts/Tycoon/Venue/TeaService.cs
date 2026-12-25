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
        const float HandoffDuration = .85f;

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
        Transform keeperHand;
        GameObject servedCup;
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
        public bool GuestAtCounter => activeVisit != null && activeVisit.agent && activeVisit.arrived;
        public bool ServedCupVisible => servedCup && servedCup.activeSelf;
        public Vector3 KeeperLocalPos => keeper ? keeper.transform.localPosition : Vector3.zero;
        public bool CupInKeeperHand => ServedCupVisible && serveElapsed < HandoffDuration;
        public bool CupInGuestHand => ServedCupVisible && servingGuest != null && servingGuest && serveElapsed >= HandoffDuration;
        public Agent DrinkingGuest => CupInGuestHand ? servingGuest : null;
        public Vector3 ServedCupWorldPos => servedCup ? servedCup.transform.position : Vector3.zero;

        /// Çaycının samovarın uzağında, açık tepsinin arkasındaki çalışma noktası (eşya yerel x'i).
        public static float KeeperX(PlacedItem tea)
        {
            float L = tea && tea.data != null && tea.data.len > 0 ? tea.data.len : 1.6f;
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
            if (!b.agent || g.why != Leave.Done || activeVisit != null || refilling || cupsOnTray <= 0) return;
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
                    if (!v.arrived && v.started && (a.StateName == "Think" || (a.Pos - v.spot).sqrMagnitude < .36f))
                    {
                        v.arrived = true;
                        ServeCup(tea, a);
                    }
                    if (v.arrived && (v.stayLeft -= dt) <= 0) FinishVisit(true);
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
                // EditMode'da gövde pozu kendiliğinden ilerlemez; jesti burada yürüt.
                if (keeper && !Application.isPlaying && dt > 0f && serveAnim > 0f)
                {
                    keeper.Advance(dt);
                    keeper.PoseAt(serveElapsed);
                }
                PositionServedCup(tea, dt);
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
                if (serveAnim > 0) keeper.act = Act.Deal;
                else if (refilling) keeper.act = Act.Tend;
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

        static bool Free(GuestRef b) => b.agent && b.agent.brain == b.mind && !b.agent.wantsOut && b.agent.waitAt == null && b.agent.StateName is "Use" or "Think";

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
            if (servingGuest == v.agent)
            {
                servingGuest = null;
                servedCupTimer = 0f;
                SetServedCup(false);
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
            servedCount++;
            servingGuest = guest;
            serveElapsed = 0f;
            serveAnim = 1.6f;
            servedCupTimer = guest ? 4.5f : 2.6f;
            ApplyTray(tea);
            if (!servedCup) EnsureServedCup(tea);
            SetServedCup(true);
            if (keeper) { keeper.act = Act.Deal; keeper.Play(Gesture.Give, 1.15f); }
            PositionServedCup(tea, 0f);
            if (cupsOnTray == 0) refillWait = 2.4f;
            if (guest && StoryUI.I) StoryUI.I.Bubble(guest.transform, 1.62f, Ico.Glass, 2.2f);
            if (guest) speaker("tea", tea.transform.position, .42f, 1); // müşterisiz hazırlanan bardak sessizdir
        }

        /// Servis edilen bardağı çaycının elinden müşterinin eline ve ağzına taşır.
        void PositionServedCup(PlacedItem tea, float dt)
        {
            if (!tea || !servedCup || !servedCup.activeSelf) return;
            float kx = KeeperX(tea);
            Vector3 counterEdge = tea.transform.TransformPoint(new Vector3(kx, .8425f, -.40f));
            if (serveElapsed < HandoffDuration)
            {
                float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(serveElapsed / HandoffDuration));
                Vector3 start = keeperHand ? keeperHand.TransformPoint(new Vector3(0f, -.165f, .015f)) : tea.transform.TransformPoint(new Vector3(kx, .88f, -.05f));
                start.y = Mathf.Max(start.y, tea.transform.position.y + .855f);
                Vector3 reachTarget = tea.transform.TransformPoint(new Vector3(kx, .89f, -.46f));
                if (servingGuest)
                {
                    var guestTake = servingGuest.transform.TransformPoint(new Vector3(.10f, .76f, .26f));
                    guestTake.y = Mathf.Max(guestTake.y, tea.transform.position.y + .855f);
                    reachTarget = Vector3.Lerp(reachTarget, guestTake, .45f);
                }
                Vector3 cupPos = Vector3.Lerp(start, reachTarget, p);
                servedCup.transform.position = cupPos;
                servedCup.transform.rotation = tea.transform.rotation;
                if (servingGuest && servingGuest.body && GuestAtCounter && activeVisit != null && activeVisit.agent == servingGuest)
                {
                    var h = HandReach.To(servingGuest, cupPos);
                    if (!Application.isPlaying && dt > 0f) h.Step(dt);
                }
                return;
            }

            bool guestHere = servingGuest && servingGuest.body && activeVisit != null && activeVisit.agent == servingGuest && activeVisit.arrived;
            if (guestHere)
            {
                float drinkT = serveElapsed - HandoffDuration;
                float sip = Mathf.Clamp01(Mathf.Sin(drinkT * 2.1f) * 1.4f);
                // PersonBody ölçüleri: omuz ~0.72, ağız ~0.90 (yerel yükseklikte)
                Vector3 holdPos = servingGuest.transform.TransformPoint(new Vector3(.12f, .68f, .24f));
                Vector3 sipPos = servingGuest.transform.TransformPoint(new Vector3(.04f, .91f, .17f));
                Vector3 cupTarget = Vector3.Lerp(holdPos, sipPos, sip);
                var hr = HandReach.To(servingGuest, cupTarget);
                if (!Application.isPlaying && dt > 0f) hr.Step(dt);
                servedCup.transform.position = cupTarget;
                servedCup.transform.rotation = servingGuest.transform.rotation * Quaternion.Euler(-18f * sip, 0f, 0f);
                return;
            }

            servedCup.transform.position = counterEdge;
            servedCup.transform.rotation = tea.transform.rotation;
            if (servingGuest) servingGuest = null;
        }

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
            keeperHand = null;
            if (servedCup) DestroyObject(servedCup);
            servedCup = null;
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
                    var look = new Look
                    {
                        role = Role.Bartender, skin = Pal.Skin2, hair = Pal.Hair2, style = Hair.Short,
                        top = Pal.Charcoal, bottom = Pal.Charcoal, accent = Pal.White, shoe = Pal.Black,
                        sleeves = true, mustache = true, gear = Gear.Apron, build = Build.Normal
                    };
                    keeper.Init(look);
                    keeper.act = Act.Tend;
                    keeper.PoseAt(0);
                }
            }
            keeper.transform.localPosition = new Vector3(KeeperX(tea), 0f, .16f);
            keeper.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            keeperHand = keeper.transform.Find("Rig/Hips/Torso/ShR/ElR");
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

        /// Tezgâh ön kenarında servis edilen ince belli bardak ve tabak modeli (önbellekli).
        static void BuildServedCup(MeshKit k)
        {
            k.Lathe(new[] { P(0, 0), P(.04f, 0), P(.044f, .006f), P(0, .006f) }, 12, Pal.White);
            k.Push(new Vector3(0, .006f, 0));
            k.Lathe(new[] { P(0, 0), P(.017f, 0), P(.021f, .02f), P(.015f, .038f), P(.022f, .06f), P(0, .06f) }, 10, Pal.RedDark);
            k.S = Sub.Glass;
            k.Lathe(new[] { P(.019f, 0), P(.023f, .02f), P(.017f, .038f), P(.026f, .074f) }, 10, Pal.White);
            k.Pop();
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
                    servedCup = Mats.Spawn(ServedCupName, mesh, subs, tea.transform, new Vector3(0f, .8425f, -.40f));
                    servedCup.SetActive(false);
                }
            }
            // İzometrik mesafeden ince belli bardak ve tabak seçilebilsin diye biraz büyütülür.
            servedCup.transform.localScale = Vector3.one * 1.35f;
            var guard = servedCup.GetComponent<TeaVisualGuard>();
            if (!guard) guard = servedCup.AddComponent<TeaVisualGuard>();
            guard.Setup(tea.transform.Find("Model"), LateSyncCup);
        }

        void LateSyncCup()
        {
            if (ServedCupVisible && teaItem) PositionServedCup(teaItem, 0f);
        }

        void SetServedCup(bool on)
        {
            if (!servedCup && teaItem != null) EnsureServedCup(teaItem);
            if (servedCup) servedCup.SetActive(on);
            if (!on) { servingGuest = null; serveElapsed = 0f; }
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
                    if (!a || a.role != Role.Guest || !a.body || a.wantsOut || a.waitAt != null) continue;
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
        /// PersonBody ve HandReach'ten sonra çalışıp bardağı kemikli ele aynı karede kilitler.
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
