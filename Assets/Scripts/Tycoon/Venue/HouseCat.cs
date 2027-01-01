using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    public static partial class Shapes
    {
        /// Kahvenin kedisi (#978): uyurken yatakta, gezerken ve otururken ayrı çizilir.
        public static void HouseCat(Shape s)
        {
            s.k.Model(ModelFile.Get("housecat"), name => ModelColour(s, name));
            s.Foot(.84f, .84f);
            s.o.nav = new List<Rect>(); // yolu kapatmaz
            s.o.height = .36f;
        }
    }
}

namespace Casino.Tycoon
{
    /// Kahvenin kedisi (#978): salonda gezer, sobanın yanında uyur, bazen kucağa çıkar. Puanı ve bakımı yoktur.
    public class HouseCatPack : ItemPack
    {
        public const string Id = "housecat";
        public const int Cost = 80;
        public override string Key => Id;
        public override string EnglishName => "House cat";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.HouseCat };
        public override ItemStat MakeStats() => new() { price = Cost };
    }

    /// Kedinin hareketleri ve seçtiği yerler. Kayda bir şey yazmaz: kedi eşyası salonda durur, gece baştan yaşar.
    public class HouseCat : GameSystem
    {
        public enum CatState { Sleep, Walk, Sit, Lap }
        public const float WalkSpeed = .85f;

        public sealed class Cat
        {
            public int Id;
            public CatState State { get; internal set; }
            public Vector2 Pos { get; internal set; }
            public bool AtStove { get; internal set; }
            public Seat LapSeat { get; internal set; }
            public Agent LapGuest { get; internal set; }
            public PlacedItem Item { get; internal set; }
            public bool InBed => State == CatState.Sleep && !AtStove;
            public bool OnLap => State == CatState.Lap && LapSeat != null;
            internal System.Random rng;
            internal Transform Model;
            internal Renderer BuiltRenderer;
            internal GameObject Bed;
            internal HouseCatRig Rig;
            internal readonly List<Vector2> Path = new();
            internal int PathIndex, Stage;
            internal float Timer, Yaw, YawTarget, WalkPhase, SleepYaw = -1f, Speed = WalkSpeed;
            internal Action Arrive;
            internal bool FirstWake = true;
            internal int NavSeen;
            internal Vector2 WalkTarget;
        }

        readonly List<Cat> cats = new();
        public IReadOnlyList<Cat> Cats => cats;
        public bool HasCat => cats.Count > 0;
        public Cat FirstCat => cats.Count > 0 ? cats[0] : null;

        World hooked;
        World world;

        // ---------- akış ----------
        public override void NightStart() { Hook(); Sync(); }
        public override void NightEnd(NightReport report) => ClearRuntime();
        public override void DayStart() { Hook(); ClearRuntime(); }
        public override void Loaded() { Hook(); if (G.Phase == Phase.Night) Sync(); else ClearRuntime(); }
        public override void MovedIn() { Hook(); if (G.Phase == Phase.Night) Sync(); else ClearRuntime(); }
        public override void MovingOut(VenueData old) { Unhook(); ClearRuntime(); }

        void Hook()
        {
            if (World.I == null || hooked == World.I) return;
            Unhook();
            hooked = World.I;
            hooked.Changed += OnWorldChanged;
        }
        void Unhook()
        {
            if (hooked) hooked.Changed -= OnWorldChanged;
            hooked = null;
        }
        void OnWorldChanged()
        {
            if (Game.I != G) { ClearRuntime(); Unhook(); return; }
            if (G.Phase != Phase.Night) { ClearRuntime(); return; }
            Sync();
        }

        readonly HashSet<int> seen = new();

        void Sync()
        {
            world = World.I;
            if (!world || G == null || G.Phase != Phase.Night) { ClearRuntime(); return; }
            Hook();
            seen.Clear();
            foreach (var p in world.items.Values)
            {
                if (!p || p.data == null || p.data.type != HouseCatPack.Id) continue;
                seen.Add(p.data.id);
                if (!TryGet(p.data.id, out var cat) || cat.Item != p) { RemoveCat(p.data.id); cat = MakeCat(p); cats.Add(cat); }
                EnsureVisual(cat);
            }
            for (int i = cats.Count - 1; i >= 0; i--) if (!seen.Contains(cats[i].Id)) RemoveCat(cats[i].Id);
        }

        Cat MakeCat(PlacedItem p)
        {
            var rng = new System.Random(978 * 31 + p.data.id * 131 + (G?.Night ?? 0) * 17);
            return new Cat
            {
                Id = p.data.id, Item = p, State = CatState.Sleep, Pos = new Vector2(p.data.x, p.data.z),
                rng = rng, Timer = 2.2f + (float)rng.NextDouble() * 1.2f, Stage = 0,
                Yaw = p.data.rot, YawTarget = p.data.rot, Speed = .8f + (float)rng.NextDouble() * .18f, NavSeen = world.NavVersion
            };
        }

        bool TryGet(int id, out Cat cat)
        {
            foreach (var c in cats) if (c.Id == id) { cat = c; return true; }
            cat = null; return false;
        }

        void RemoveCat(int id)
        {
            for (int i = cats.Count - 1; i >= 0; i--) if (cats[i].Id == id) { DestroyVisual(cats[i]); cats.RemoveAt(i); }
        }

        void EnsureVisual(Cat cat)
        {
            if (!cat.Item) return;
            var model = cat.Item.transform.Find("Model");
            if (!model) return;
            HouseCatModel.Ensure();
            if (cat.Model != model)
            {
                if (cat.Bed) Destroy(cat.Bed);
                cat.Model = model;
                cat.BuiltRenderer = cat.Item.Body ?? (model.childCount > 0 ? model.GetChild(0).GetComponent<MeshRenderer>() : null);
                cat.Bed = Mats.Spawn("HouseCatBed", HouseCatModel.BedMesh, HouseCatModel.BedSubs, model);
            }
            if (cat.BuiltRenderer) cat.BuiltRenderer.enabled = false;
            if (cat.Rig == null) cat.Rig = new HouseCatRig(world.transform, "HouseCat_" + cat.Id);
        }

        void ClearRuntime()
        {
            for (int i = cats.Count - 1; i >= 0; i--) DestroyVisual(cats[i]);
            cats.Clear();
        }

        static void Destroy(UnityEngine.Object o)
        {
            if (!o) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(o);
            else UnityEngine.Object.DestroyImmediate(o);
        }

        static void DestroyVisual(Cat cat)
        {
            if (cat.BuiltRenderer) cat.BuiltRenderer.enabled = true;
            if (cat.Bed) Destroy(cat.Bed);
            if (cat.Rig != null) { Destroy(cat.Rig.Root); cat.Rig = null; }
            cat.Bed = null; cat.Model = null; cat.BuiltRenderer = null;
        }

        // ---------- gece ----------
        public override void Tick(float dt)
        {
            if (G == null || G.Skipping || !World.I) return;
            if (world != World.I || hooked != World.I) Sync();
            if (dt <= 0) return;
            for (int i = 0; i < cats.Count; i++) Step(cats[i], dt);
        }

        void Step(Cat cat, float dt)
        {
            if (!cat.Item) return;
            var w = World.I;
            if (cat.NavSeen != w.NavVersion && cat.State != CatState.Lap)
            {
                cat.NavSeen = w.NavVersion;
                if (!w.nav.IsFree(cat.Pos) && w.nav.Nearest(cat.Pos, 4f, out var near)) cat.Pos = near;
                if (cat.State == CatState.Walk && w.nav.FindPath(cat.Pos, cat.WalkTarget, cat.Path)) cat.PathIndex = 0;
            }

            if (cat.State == CatState.Lap)
            {
                if (!LapStill(cat)) { LeaveLap(cat, true); return; }
                var lap = LapPoint(cat.LapSeat);
                cat.Pos = new Vector2(lap.x, lap.z);
                cat.Yaw = cat.YawTarget = cat.LapSeat.Yaw;
                cat.Timer -= dt;
                if (cat.Timer <= 0) { LeaveLap(cat, true); return; }
            }
            else if (cat.State == CatState.Walk)
            {
                float remain = cat.Speed * dt;
                while (remain > 0 && cat.PathIndex < cat.Path.Count)
                {
                    var to = cat.Path[cat.PathIndex] - cat.Pos; float dist = to.magnitude;
                    var dir = dist > 1e-4f ? to / dist : Vector2.zero;
                    if (dir != Vector2.zero) cat.YawTarget = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                    if (dist <= remain) { cat.Pos = cat.Path[cat.PathIndex]; remain -= dist; cat.PathIndex++; }
                    else { cat.Pos += dir * remain; remain = 0; }
                }
                cat.Yaw = Mathf.MoveTowardsAngle(cat.Yaw, cat.YawTarget, 420f * dt);
                cat.WalkPhase += dt;
                if (cat.PathIndex >= cat.Path.Count)
                {
                    var arrive = cat.Arrive; cat.Arrive = null;
                    if (arrive != null) arrive();
                }
            }
            else
            {
                cat.Timer -= dt;
                if (cat.Timer <= 0)
                {
                    if (cat == null) return;
                    if (cat.FirstWake)
                    {
                        cat.FirstWake = false;
                        cat.Stage = StoveSpot(w, cat, out _, out _) != null ? 0 : 1;
                        BeginStage(cat);
                    }
                    else { cat.Stage = (cat.Stage + 1) % 4; BeginStage(cat); }
                }
            }

            if (cat.Rig == null) return;
            var rig = cat.Rig;
            if (cat.State == CatState.Sleep)
            {
                if (cat.AtStove)
                {
                    var p = new Vector3(cat.Pos.x, FloorY(cat.Pos), cat.Pos.y);
                    rig.SetWorld(p, cat.SleepYaw);
                }
                else
                {
                    rig.SetWorld(cat.Item.transform.TransformPoint(HouseCatModel.RestCenter), cat.Item.transform.rotation.eulerAngles.y);
                }
                rig.Rest(dt);
            }
            else if (cat.State == CatState.Walk)
            {
                rig.SetWorld(new Vector3(cat.Pos.x, FloorY(cat.Pos), cat.Pos.y), cat.Yaw);
                rig.Walk(dt);
            }
            else if (cat.State == CatState.Sit)
            {
                rig.SetWorld(new Vector3(cat.Pos.x, FloorY(cat.Pos), cat.Pos.y), cat.Yaw);
                rig.Sit(dt);
            }
            else
            {
                var lap = LapPoint(cat.LapSeat);
                rig.SetWorld(lap, cat.LapSeat.Yaw);
                rig.Sit(dt);
            }
        }

        // ---------- hareket seçimi ----------
        void BeginStage(Cat cat)
        {
            cat.SleepYaw = -1f;
            if (cat.Stage == 0)
            {
                if (GoSleep(cat)) return;
                cat.Timer = 4f; cat.State = CatState.Sit; return;
            }
            if (cat.Stage == 2 || !TryLap(cat))
            {
                if (GoSit(cat)) return;
                cat.Timer = 3f; cat.State = CatState.Sit;
            }
        }

        bool GoSleep(Cat cat)
        {
            var w = World.I;
            var stove = StoveSpot(w, cat, out var atStove, out var sleepYaw);
            var target = stove ?? new Vector2(cat.Item.data.x, cat.Item.data.z);
            if ((cat.Pos - target).sqrMagnitude < .04f)
            {
                cat.Pos = target; cat.AtStove = atStove; cat.SleepYaw = atStove ? sleepYaw : -1f;
                cat.State = CatState.Sleep; cat.Timer = 10f + (float)cat.rng.NextDouble() * 5f; return true;
            }
            if (!BeginWalk(cat, target, () =>
                {
                    cat.Pos = target; cat.AtStove = atStove; cat.SleepYaw = atStove ? sleepYaw : -1f;
                    cat.State = CatState.Sleep; cat.Timer = 10f + (float)cat.rng.NextDouble() * 5f;
                })) return false;
            return true;
        }

        bool GoSit(Cat cat)
        {
            var w = World.I;
            var bounds = HallPlan.All(w.data);
            for (int i = 0; i < 24; i++)
            {
                float x = Mathf.Lerp(bounds.xMin + .25f, bounds.xMax - .25f, (float)cat.rng.NextDouble());
                float z = Mathf.Lerp(bounds.yMin + .25f, bounds.yMax - .25f, (float)cat.rng.NextDouble());
                var p = new Vector2(x, z);
                if (!Free(w, p) || OnTable(w, p) || (p - cat.Pos).sqrMagnitude < .09f) continue;
                if (!BeginWalk(cat, p, () => { cat.State = CatState.Sit; cat.Timer = 4.5f + (float)cat.rng.NextDouble() * 4f; })) continue;
                return true;
            }
            cat.Timer = 3f; cat.YawTarget = cat.Yaw = cat.rng.Next(0, 360); cat.State = CatState.Sit;
            return false;
        }

        bool TryLap(Cat cat)
        {
            var w = World.I; if (!w) return false;
            var choices = new List<(Seat seat, Agent guest, Vector2 approach)>();
            foreach (var p in w.items.Values)
            {
                if (!p || p.data == null) continue;
                foreach (var s in p.seats)
                {
                    var a = s.user;
                    if (!a || !a.Using || !a.Seated || a.worker != null) continue;
                    if (a.role is not (Role.Guest or Role.Rich)) continue;
                    if (s.spec.kind is SeatKind.Dealer or SeatKind.Bar or SeatKind.Cashier or SeatKind.Bartender or SeatKind.Pianist or SeatKind.Singer or SeatKind.Slot) continue;
                    var lap = LapPoint(s); var at = new Vector2(lap.x, lap.z);
                    if (OnTable(w, at)) continue;
                    if (!w.nav.Nearest(new Vector2(s.Pos.x, s.Pos.z), 1.3f, out var approach)) continue;
                    if (OnTable(w, approach) || !Free(w, approach)) continue;
                    choices.Add((s, a, approach));
                }
            }
            if (choices.Count == 0) return false;
            var pick = choices[cat.rng.Next(choices.Count)];
            return BeginWalk(cat, pick.approach, () =>
            {
                cat.LapSeat = pick.seat; cat.LapGuest = pick.guest;
                var lap = LapPoint(pick.seat);
                cat.Pos = new Vector2(lap.x, lap.z); cat.Yaw = cat.YawTarget = pick.seat.Yaw;
                cat.State = CatState.Lap; cat.Timer = 6f + (float)cat.rng.NextDouble() * 4f;
            });
        }

        bool BeginWalk(Cat cat, Vector2 target, Action onArrive)
        {
            var w = World.I;
            if (!w.nav.FindPath(cat.Pos, target, cat.Path) || cat.Path.Count == 0) return false;
            cat.PathIndex = 0; cat.WalkTarget = target; cat.Arrive = onArrive; cat.State = CatState.Walk; cat.NavSeen = w.NavVersion;
            return true;
        }

        bool LapStill(Cat cat)
        {
            var a = cat.LapGuest; var s = cat.LapSeat;
            if (s == null || !a || !a.Using || !a.Seated || a.seat != s || s.user != a) return false;
            return true;
        }

        void LeaveLap(Cat cat, bool next)
        {
            var w = World.I;
            var from = cat.Pos;
            cat.LapSeat = null; cat.LapGuest = null;
            if (w && w.nav.Nearest(from, 2.5f, out var floor)) cat.Pos = floor;
            else if (cat.Item) cat.Pos = new Vector2(cat.Item.data.x, cat.Item.data.z);
            if (next) { cat.Stage = (cat.Stage + 1) % 4; BeginStage(cat); }
            else { cat.State = CatState.Sit; cat.Timer = 2f; }
        }

        // ---------- yer sorguları ----------
        static bool Free(World w, Vector2 p) => w.nav.IsFree(p) && !Rooms.IsShut(p);

        static bool IsTable(string type)
        {
            if (type is "coffee" or "round") return true;
            var d = Catalog.Get(type);
            return d != null && d.cat == Catalog.Categories[0];
        }

        static bool OnTable(World w, Vector2 p)
        {
            foreach (var it in w.items.Values)
            {
                if (!it || it.data == null || !IsTable(it.data.type)) continue;
                if (it.Footprint.Contains(p, .04f)) return true;
            }
            return false;
        }

        float FloorY(Vector2 p)
        {
            var w = World.I; if (!w) return 0;
            foreach (var it in w.items.Values)
                if (it && it.data != null && it.data.type == "stage" && it.Footprint.Contains(p, -.05f)) return .28f * it.data.scale;
            return 0f;
        }

        Vector2? StoveSpot(World w, Cat cat, out bool atStove, out float yaw)
        {
            atStove = false; yaw = 0f;
            if (!w) return null;
            PlacedItem stove = null;
            foreach (var p in w.items.Values) if (p && p.data != null && p.data.type == "soba") { stove = p; break; }
            if (!stove) return null;
            var o = stove.Footprint; var e = o.Extents; var from = new Vector2(cat.Item.data.x, cat.Item.data.z);
            Vector2 best = default; float near = float.MaxValue;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f; var dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                float r = Mathf.Abs(dir.x) * e.x + Mathf.Abs(dir.y) * e.y + .26f;
                var raw = o.c + dir * r;
                if (!Free(w, raw) || OnTable(w, raw)) continue;
                float d = (raw - from).sqrMagnitude;
                if (d < near) { near = d; best = raw; yaw = Mathf.Atan2(raw.x - o.c.x, raw.y - o.c.y) * Mathf.Rad2Deg; }
            }
            if (near == float.MaxValue) return null;
            atStove = true;
            return best;
        }

        /// Kedinin kucağa oturduğu dünya noktası.
        public static Vector3 LapPoint(Seat seat)
        {
            var rot = Quaternion.Euler(0, seat.Yaw, 0);
            var p = seat.Pos + rot * Vector3.forward * .15f;
            p.y = seat.Pos.y + seat.Height + .13f;
            return p;
        }

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            m.Button("Place a house cat", () =>
            {
                if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; }
                if (World.I == null || Game.I?.Find<ItemShop>() is not { } shop || !shop.Gift(Catalog.Get(HouseCatPack.Id))) Hud.I.Toast("No room for the cat");
            });
            m.Row("House cat", () => FirstCat is { } c ? $"{c.State}{(c.AtStove ? " by stove" : "")} {c.Pos.x:0.0}, {c.Pos.y:0.0}" : "none");
        }
    }

    /// Kedinin model dosyasındaki yatak ve uyuyan gövde parçaları, bir kez kurulur.
    internal static class HouseCatModel
    {
        public static Mesh BedMesh, RestMesh;
        public static int[] BedSubs, RestSubs;
        public static Vector3 RestCenter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { BedMesh = RestMesh = null; BedSubs = RestSubs = null; }

        static bool IsBed(string slot) => slot is "RedDark" or "Cream";
        static Pal Colour(string name) => name switch { "A" => Pal.Brick, "B" => Pal.WoodMid, "B2" => Pal.WoodDark, _ => (Pal)Enum.Parse(typeof(Pal), name) };

        static ModelFile Subset(ModelFile m, bool bed)
        {
            int n = m.colours.Length, kept = 0;
            bool[] keep = new bool[m.slots.Length];
            for (int i = 0; i < keep.Length; i++) keep[i] = IsBed(m.slots[i]) == bed;
            for (int i = 0; i < n; i++) if (keep[m.colours[i]]) kept++;
            var r = new ModelFile { points = m.points, normals = m.normals, slots = m.slots, corners = new int[kept * 3], colours = new byte[kept] };
            int c = 0;
            for (int i = 0; i < n; i++)
                if (keep[m.colours[i]])
                {
                    r.colours[c] = m.colours[i]; r.corners[c * 3] = m.corners[i * 3]; r.corners[c * 3 + 1] = m.corners[i * 3 + 1]; r.corners[c * 3 + 2] = m.corners[i * 3 + 2]; c++;
                }
            return r;
        }

        public static void Ensure()
        {
            if (BedMesh && RestMesh) return;
            var file = ModelFile.Get("housecat"); if (file == null) return;
            var bk = new MeshKit(); bk.Model(Subset(file, true), Colour); BedMesh = bk.ToMesh("HouseCatBed", out BedSubs);
            var rk = new MeshKit(); rk.Model(Subset(file, false), Colour); RestMesh = rk.ToMesh("HouseCatRest", out RestSubs);
            var b = RestMesh.bounds; RestCenter = new Vector3(b.center.x, b.min.y, b.center.z);
        }
    }

    /// Gezen ve oturan kedinin eklemli basit gövdesi; uyurken dosyadaki yataklı model kullanılır.
    internal sealed class HouseCatRig
    {
        public GameObject Root { get; }
        readonly GameObject active, rest;
        readonly Transform torso, head, tail, frontL, frontR, backL, backR, restBody;
        float phase, t;

        static Mesh bodyMesh, headMesh, tailMesh, legMesh;
        static int[] bodySubs, headSubs, tailSubs, legSubs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { bodyMesh = headMesh = tailMesh = legMesh = null; bodySubs = headSubs = tailSubs = legSubs = null; }

        static void EnsureMeshes()
        {
            if (bodyMesh) return;
            var k = new MeshKit();
            k.Ellipsoid(Vector3.zero, new Vector3(.105f, .095f, .19f), Pal.Brick, 16, 10);
            k.Ellipsoid(new Vector3(0, -.028f, .045f), new Vector3(.085f, .072f, .115f), Pal.Beige, 12, 8);
            bodyMesh = k.ToMesh("HouseCatBody", out bodySubs);

            k = new MeshKit();
            k.Ellipsoid(new Vector3(0, .025f, .035f), new Vector3(.08f, .075f, .075f), Pal.Brick, 16, 10);
            k.Ellipsoid(new Vector3(0, -.005f, .09f), new Vector3(.05f, .036f, .044f), Pal.Beige, 12, 8);
            k.Ellipsoid(new Vector3(0, .005f, .132f), new Vector3(.016f, .012f, .012f), Pal.Pink, 8, 6);
            for (int e = -1; e <= 1; e += 2)
            {
                k.Ellipsoid(new Vector3(e * .04f, .048f, .098f), new Vector3(.013f, .016f, .011f), Pal.Black, 10, 6);
                k.Push(new Vector3(e * .056f, .082f, -.002f), Quaternion.Euler(-8f, 0f, -e * 18f));
                k.Lathe(new[] { new Vector2(.044f, 0f), new Vector2(.026f, .04f), new Vector2(.002f, .058f) }, 4, Pal.Brick);
                k.Push(new Vector3(0f, .008f, .012f)); k.Lathe(new[] { new Vector2(.026f, 0f), new Vector2(.015f, .028f), new Vector2(.001f, .04f) }, 4, Pal.Skin2); k.Pop();
                k.Pop();
                k.Rod(new Vector3(e * .026f, -.002f, .12f), new Vector3(e * .095f, .012f, .142f), .0022f, Pal.White, 4);
                k.Rod(new Vector3(e * .027f, -.012f, .118f), new Vector3(e * .09f, -.018f, .142f), .0022f, Pal.White, 4);
            }
            headMesh = k.ToMesh("HouseCatHead", out headSubs);

            k = new MeshKit();
            k.Tube(new[] { new Vector3(0, 0, 0), new Vector3(0, .03f, -.11f), new Vector3(.05f, .10f, -.16f), new Vector3(.11f, .14f, -.10f), new Vector3(.12f, .12f, -.02f) }, .026f, Pal.Brick, 8);
            k.Ellipsoid(new Vector3(.12f, .12f, -.01f), new Vector3(.029f, .029f, .029f), Pal.BrickDark, 8, 6);
            tailMesh = k.ToMesh("HouseCatTail", out tailSubs);

            k = new MeshKit();
            k.Cylinder(new Vector3(0, -.15f, 0), .03f, .15f, Pal.Brick, 8);
            k.Ellipsoid(new Vector3(0, -.143f, .024f), new Vector3(.035f, .026f, .046f), Pal.Beige, 10, 6);
            legMesh = k.ToMesh("HouseCatLeg", out legSubs);
        }

        static Transform Joint(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = at; return t;
        }

        public HouseCatRig(Transform parent, string name)
        {
            EnsureMeshes(); HouseCatModel.Ensure();
            Root = new GameObject(name); Root.transform.SetParent(parent, false);
            active = new GameObject("Cat"); active.transform.SetParent(Root.transform, false);
            torso = Joint(active.transform, "Torso", new Vector3(0, .17f, 0));
            Mats.Spawn("Body", bodyMesh, bodySubs, torso);
            head = Joint(torso, "Head", new Vector3(0, .07f, .16f));
            Mats.Spawn("Head", headMesh, headSubs, head);
            tail = Joint(torso, "Tail", new Vector3(0, .01f, -.18f));
            Mats.Spawn("Tail", tailMesh, tailSubs, tail);
            frontL = Joint(active.transform, "LegFL", new Vector3(-.062f, .16f, .10f));
            frontR = Joint(active.transform, "LegFR", new Vector3(.062f, .16f, .10f));
            backL = Joint(active.transform, "LegBL", new Vector3(-.07f, .16f, -.10f));
            backR = Joint(active.transform, "LegBR", new Vector3(.07f, .16f, -.10f));
            foreach (var l in new[] { frontL, frontR, backL, backR }) Mats.Spawn(l.name, legMesh, legSubs, l);
            var r = Mats.Spawn("SleepingCat", HouseCatModel.RestMesh, HouseCatModel.RestSubs, Root.transform).transform;
            r.localPosition = -HouseCatModel.RestCenter; restBody = r; rest = r.gameObject;
        }

        public void SetWorld(Vector3 pos, float yaw)
        {
            Root.transform.position = pos; Root.transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        void ResetLegs()
        {
            frontL.localPosition = new Vector3(-.062f, .16f, .10f); frontR.localPosition = new Vector3(.062f, .16f, .10f);
            backL.localPosition = new Vector3(-.07f, .16f, -.10f); backR.localPosition = new Vector3(.07f, .16f, -.10f);
            foreach (var l in new[] { frontL, frontR, backL, backR }) l.localScale = Vector3.one;
        }

        public void Rest(float dt)
        {
            if (active.activeSelf) active.SetActive(false);
            if (!rest.activeSelf) rest.SetActive(true);
            t += dt;
            restBody.localScale = new Vector3(1f, 1f + .025f * Mathf.Sin(t * 2.2f), 1f);
        }

        public void Walk(float dt)
        {
            if (!active.activeSelf) active.SetActive(true);
            if (rest.activeSelf) rest.SetActive(false);
            t += dt; phase += dt * 11f;
            ResetLegs();
            float s = Mathf.Sin(phase), bob = Mathf.Abs(s) * .012f;
            torso.localPosition = new Vector3(0, .17f + bob, 0);
            torso.localRotation = Quaternion.Euler(3f + Mathf.Sin(phase * 2f) * 1.5f, 0, s * 2f);
            head.localRotation = Quaternion.Euler(-3f + Mathf.Sin(phase * 2f) * 2f, 0, 0);
            frontL.localRotation = Quaternion.Euler(s * 28f, 0, 0);
            frontR.localRotation = Quaternion.Euler(-s * 28f, 0, 0);
            backL.localRotation = Quaternion.Euler(-s * 23f, 0, 0);
            backR.localRotation = Quaternion.Euler(s * 23f, 0, 0);
            tail.localRotation = Quaternion.Euler(-12f, Mathf.Sin(t * 3f) * 18f, 0);
        }

        public void Sit(float dt)
        {
            if (!active.activeSelf) active.SetActive(true);
            if (rest.activeSelf) rest.SetActive(false);
            t += dt;
            ResetLegs();
            torso.localPosition = new Vector3(0, .13f, -.02f);
            torso.localRotation = Quaternion.Euler(-52f, 0, 0);
            head.localRotation = Quaternion.Euler(34f + Mathf.Sin(t * 1.2f) * 3f, Mathf.Sin(t * .7f) * 14f, 0);
            frontL.localPosition = new Vector3(-.056f, .15f, .10f); frontR.localPosition = new Vector3(.056f, .15f, .10f);
            frontL.localRotation = frontR.localRotation = Quaternion.identity;
            backL.localPosition = new Vector3(-.07f, .085f, -.02f); backR.localPosition = new Vector3(.07f, .085f, -.02f);
            backL.localRotation = backR.localRotation = Quaternion.Euler(-58f, 0, 0);
            backL.localScale = backR.localScale = new Vector3(1f, .62f, 1f);
            tail.localRotation = Quaternion.Euler(-10f, 118f + Mathf.Sin(t * 1.5f) * 24f, 0);
        }
    }
}
