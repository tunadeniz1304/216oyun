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
        GameObject servedCup;
        Visit activeVisit;
        World hookedWorld;
        int cupsOnTray = TrayCapacity, servedCount, visitsTonight;
        bool refilling;
        float refillWait, refillStep, serveAnim, servedCupTimer, nextVisitIn = 3f, idleServeIn = 7f, lookCycle;

        public int CupsOnTray => cupsOnTray;
        public bool Refilling => refilling;
        public int ServedCount => servedCount;
        public int VisitsTonight => visitsTonight;
        public bool HasKeeper => keeper != null && keeper;
        public PersonBody Keeper => keeper;
        public bool GuestAtCounter => activeVisit != null && activeVisit.agent && activeVisit.arrived;
        public bool ServedCupVisible => servedCup && servedCup.activeSelf;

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
            cupsOnTray = TrayCapacity;
            refilling = false;
            refillWait = refillStep = serveAnim = servedCupTimer = 0;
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
            servedCupTimer = 0;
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

            if (refilling)
            {
                refillStep -= dt;
                if (refillStep <= 0)
                {
                    cupsOnTray = Mathf.Min(TrayCapacity, cupsOnTray + 1);
                    ApplyTray(tea);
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

        static bool Free(GuestRef b) => b.agent && b.agent.brain == b.mind && !b.agent.wantsOut && b.agent.waitAt == null && b.agent.StateName is "Use" or "Think";

        // ---------- ziyaret ve servis ----------
        bool StartVisit(Agent a, Action<Agent> next)
        {
            var tea = FindTea();
            if (!tea || !World.I || World.I.nav == null) return false;
            var o = tea.Footprint;
            var front = o.c - o.ay * (o.h.y + .28f);
            int region = Crowd.I ? Mathf.Max(1, World.I.nav.Region(Crowd.I.DoorInside)) : 1;
            if (!World.I.nav.Nearest(front, 1.5f, out var spot, region)) return false;
            var face = tea.transform.position;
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
            serveAnim = 1.6f;
            servedCupTimer = guest ? 4.5f : 2.6f;
            ApplyTray(tea);
            if (!servedCup) EnsureServedCup(tea);
            SetServedCup(true);
            if (cupsOnTray == 0) refillWait = 2.4f;
            if (guest && StoryUI.I) StoryUI.I.Bubble(guest.transform, 1.62f, Ico.Glass, 2.2f);
            if (Application.isPlaying) Sfx.At("glass", tea.transform.position, .35f);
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
            if (keeper) DestroyObject(keeper.gameObject);
            keeper = null;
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
                    go.transform.localPosition = new Vector3(0, 0, .16f);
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
            if (servedCup && servedCup.transform.parent == tea.transform) return;
            if (servedCup) DestroyObject(servedCup);
            var existing = tea.transform.Find(ServedCupName);
            servedCup = existing ? existing.gameObject : null;
            if (!servedCup)
            {
                var (mesh, subs) = PersonMesh.Get("tea_served_cup", BuildServedCup);
                servedCup = Mats.Spawn(ServedCupName, mesh, subs, tea.transform, new Vector3(0f, .8425f, -.40f));
                servedCup.SetActive(false);
            }
            var guard = servedCup.GetComponent<TeaVisualGuard>();
            if (!guard) guard = servedCup.AddComponent<TeaVisualGuard>();
            guard.Setup(tea.transform.Find("Model"));
        }

        void SetServedCup(bool on)
        {
            if (!servedCup && teaItem != null) EnsureServedCup(teaItem);
            if (servedCup) servedCup.SetActive(on);
        }

        // ---------- test ve F1 menüsü ----------
        public void ForceServe()
        {
            var tea = FindTea();
            if (!tea) return;
            if (cupsOnTray == 0) { refilling = false; cupsOnTray = TrayCapacity; }
            ServeCup(tea, null);
        }

        public void RefillNow()
        {
            var tea = FindTea();
            if (!tea) return;
            refilling = false;
            cupsOnTray = TrayCapacity;
            servedCupTimer = 0;
            ApplyTray(tea);
            SetServedCup(false);
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Tea tray", () => $"{cupsOnTray}/{TrayCapacity}{(refilling ? " (refilling)" : "")}, served {servedCount}");
            m.Button("Serve a tea", ForceServe);
            m.Button("Refill tea tray", RefillNow);
        }

        /// Çay ocağı ek görsellerini eski modlarda temizler, eşya modeli gizliyken gizler.
        class TeaVisualGuard : MonoBehaviour
        {
            Transform model;
            Renderer[] renderers;

            public void Setup(Transform teaModel)
            {
                model = teaModel;
                renderers = GetComponentsInChildren<Renderer>(true);
            }

            void Update()
            {
                if (!GameMode.HouseEdge) Destroy(gameObject);
            }

            void LateUpdate()
            {
                if (!GameMode.HouseEdge) { Destroy(gameObject); return; }
                if (!model && transform.parent) model = transform.parent.Find("Model");
                if (!model || renderers == null) return;
                bool on = model.gameObject.activeSelf;
                for (int i = 0; i < renderers.Length; i++)
                    if (renderers[i] && renderers[i].enabled != on) renderers[i].enabled = on;
            }
        }
    }
}
