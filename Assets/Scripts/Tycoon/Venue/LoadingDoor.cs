using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Yükleme kapısı (#1007): 2. ve 3. mekânda. Her sabah bir kamyonet binanın dışından geri geri yanaşır, hamal üç kasayı içeri taşır.
    /// Tek etkisi küçük bir gizliliktir (VenueNumbers); gelen mal yalnız görüntüdür. Rampası, paleti ve kepengi odayla gelir.
    public class LoadingDoor : GameSystem
    {
        /// Bir sabahta gelen kasa.
        public const int Load = 3;

        public static RoomZone Zone => Rooms.Ready(RoomKind.LoadingDoor) && !Building.IsFlooded(RoomKind.LoadingDoor) ? Game.I.Venue.hall.rooms.Find(z => z.Is(RoomKind.LoadingDoor)) : null;

        public override void Dev(DevMenu m)
        {
            m.Button("Add the loading door", () =>
            {
                if (G.Find<Rooms>().OpenFree(RoomKind.LoadingDoor)) return;
                Hud.I.Toast(Rooms.Has(RoomKind.LoadingDoor) ? "Already yours" : G.Phase != Phase.Day ? "Only by day" : (G.Venue?.tier ?? 1) < 2 ? "Opens at venue 2" : RoomOrder.NoSpace);
            });
            m.Button("Call the van", () => { if (Object.FindAnyObjectByType<StreetLife>()?.CallVan() == true) m.Toggle(); else Hud.I.Toast(Zone == null ? "Needs a loading door" : "The van is already here"); });
        }
    }

    /// Dış duvardaki kepenkli kapı ve içerideki paletin kasaları. Salonla birlikte kurulur (RoomView).
    public class LoadingShutter : MonoBehaviour
    {
        public static LoadingShutter I;
        /// Paletteki kasa sayısı; salon yeniden çizilince değişmez.
        public static int Stock = LoadingDoor.Load;
        static bool wanted;
        /// Kepenk açık mı kalsın? Değişince kepenk sesi bir kez çalar (#1173).
        public static bool Wanted
        {
            get => wanted;
            set
            {
                if (wanted == value) return;
                wanted = value;
                if (I) I.Slide();
            }
        }
        const float Seconds = 1.1f, SlideLoud = .34f;

        Transform shutter;
        GameObject dark;
        readonly GameObject[] crates = new GameObject[LoadingDoor.Load];
        float open;
        /// 0 kapalı, 1 açık.
        public float Open => open;

        public static void Of(Transform root, LayoutData l)
        {
            if (l.rooms.Find(z => z.Is(RoomKind.LoadingDoor)) is not { edge: HallPlan.AtFront } zone) return;
            var r = HallPlan.Of(zone);
            var g = new GameObject("LoadingDoor");
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3(r.center.x, 0, r.yMin - RoomView.T / 2);
            var d = g.AddComponent<LoadingShutter>();
            Transform Part(string name, System.Action<MeshKit> draw, Vector3 at) { var k = new MeshKit(); draw(k); return Mats.Spawn(name, k, g.transform, at).transform; }
            Part("Frame", Shapes.LoadingFrame, default);
            d.shutter = Part("Shutter", Shapes.LoadingShutter, new Vector3(0, Shapes.LoadingTop, 0));
            d.dark = Part("Dark", k => k.Box(new Vector3(0, Shapes.LoadingTop / 2, 0), new Vector3(Shapes.LoadingWide, Shapes.LoadingTop, RoomView.T + .03f), Pal.Black, 0), default).gameObject;
            for (int i = 0; i < d.crates.Length; i++) { d.crates[i] = Part("Crate", Shapes.StockCrate, default).gameObject; d.crates[i].transform.position = Slot(zone, i); }
            d.open = Wanted ? 1 : 0;
            d.Show();
            I = d;
        }

        /// Paletteki i. kasanın yeri: iki altta, biri üstte.
        public static Vector3 Slot(RoomZone zone, int i)
        {
            var p = RoomFixtures.Pallet(zone).center;
            return new Vector3(p.x, i == 2 ? .52f : .14f, p.y + (i == 2 ? 0 : i == 0 ? -.21f : .21f));
        }

        void Update()
        {
            open = Mathf.MoveTowards(open, Wanted ? 1 : 0, Sim.Dt / Seconds);
            Show();
        }
        void Slide() => Sfx.Now("shutter", transform.position, SlideLoud);
        void Show()
        {
            shutter.localScale = new Vector3(1, Mathf.Lerp(1, .1f, Mathf.SmoothStep(0, 1, open)), 1);
            // duvar bu yandan yüksekken kapının arkası duvar görünmesin
            bool deep = open > .02f && World.I && World.I.room && World.I.room.IsHigh(2);
            if (dark.activeSelf != deep) dark.SetActive(deep);
            for (int i = 0; i < crates.Length; i++) if (crates[i].activeSelf != i < Stock) crates[i].SetActive(i < Stock);
        }
        void OnDestroy() { if (I == this) I = null; }
    }

    /// Sabah gelen kamyonet: bina boyunca gelir, kapıyı geçer, geri geri yanaşır. Boşalınca geldiği yöne gider.
    public partial class StreetLife
    {
        enum VanStep { Come, Back, Unload, Pull, Go }
        const float VanRadius = 1, VanLane = 2.6f, VanFar = 15, VanPace = 3.4f, VanBack = 1.1f, PorterPace = 1.35f, CrateLoud = .28f;
        /// Kamyonetin tabanı ve duvarın üstündeki geçit levhası.
        const float DockHigh = .33f;

        class Van
        {
            public Ride r; public RoomZone zone; public VanStep step; public float u;
            public PersonBody porter; public GameObject crate; public Vector2 at; public float yaw; public int brought, leg; public bool carries;
        }
        Van van;
        int vanDay = -1;
        float vanWait = 2.5f;

        /// Galeri ve testler: kamyonet yolda ya da kapıda; kapıya tam yanaştı mı.
        public bool VanHere => van != null;
        public bool VanDocked => van is { step: VanStep.Unload };
        public Vector3 VanAt => van.r.t.position;

        /// Kapısı olan mekânda kamyoneti çağırır. Zaten geldiyse ya da kapı çalışmıyorsa false.
        public bool CallVan()
        {
            if (van != null || site.road == null || LoadingDoor.Zone is not { edge: HallPlan.AtFront } zone) return false;
            van = new Van { zone = zone, r = NewRide(CarKind.Van, Pal.White, -1, 0), u = VanFar };
            van.r.t.name = "Van";
            van.r.sound = EngineSound.On(van.r.t, .3f);
            LoadingShutter.Stock = 0;
            PlaceVan();
            return true;
        }

        float DockX => HallPlan.Of(van.zone).center.x;
        float VanZ => site.front - VanLane;

        void Delivery(float dt)
        {
            var g = Game.I;
            if (van == null)
            {
                if (g?.Phase != Phase.Day || g.Skipping || vanDay == g.Night || LoadingDoor.Zone == null) return;
                if ((vanWait -= dt) > 0) return;
                (vanDay, vanWait) = (g.Night, 2.5f);
                CallVan();
                return;
            }
            // oda bu arada başka yere taşındıysa ya da gece atlandıysa kamyonet iz bırakmadan kalkar
            if (g == null || g.Skipping || LoadingDoor.Zone is not { } now || !ReferenceEquals(now, van.zone) && Mathf.Abs(HallPlan.Of(now).center.x - DockX) > .01f) { EndVan(); return; }
            var v = van;
            float moved = 0, quarter = Mathf.PI / 2 * VanRadius;
            switch (v.step)
            {
                case VanStep.Come:
                    moved = Mathf.Min(v.u + VanRadius, Mathf.Clamp(v.u + VanRadius, .5f, VanPace) * dt);
                    if ((v.u -= moved) <= -VanRadius + .01f) (v.step, v.u) = (VanStep.Back, 0);
                    break;
                case VanStep.Back:
                    moved = -VanBack * dt;
                    if ((v.u += VanBack * dt) >= quarter) (v.step, v.u) = (VanStep.Unload, 0);
                    LoadingShutter.Wanted = v.step == VanStep.Unload;
                    break;
                case VanStep.Unload:
                    v.u += dt;
                    if (v.u > 1.2f && Porter(v, dt)) { LoadingShutter.Wanted = false; (v.step, v.u) = (VanStep.Pull, 0); }
                    break;
                case VanStep.Pull:
                    moved = VanBack * 1.4f * dt;
                    if ((v.u += moved) >= quarter) (v.step, v.u) = (VanStep.Go, VanRadius);
                    break;
                case VanStep.Go:
                    moved = Mathf.Clamp(v.u, .8f, VanPace) * dt;
                    if ((v.u += moved) >= VanFar) { EndVan(); return; }
                    break;
            }
            if (v.r.sound) v.r.sound.Speed = dt > 0 ? Mathf.Abs(moved) / dt : 0;
            foreach (var w in v.r.wheels) w.Rotate(-moved / v.r.radius * Mathf.Rad2Deg, 0, 0, Space.Self);
            PlaceVan();
        }

        void PlaceVan()
        {
            var v = van; float x = DockX, z = VanZ, r = VanRadius, a = v.u / VanRadius;
            var (at, nose) = v.step switch
            {
                VanStep.Come => (new Vector3(x + v.u, 0, z), Vector3.left),
                VanStep.Back => (new Vector3(x - r + Mathf.Sin(a) * r, 0, z + r - Mathf.Cos(a) * r), new Vector3(-Mathf.Cos(a), 0, -Mathf.Sin(a))),
                VanStep.Unload => (new Vector3(x, 0, z + r), Vector3.back),
                VanStep.Pull => (new Vector3(x + r - Mathf.Cos(a) * r, 0, z + r - Mathf.Sin(a) * r), new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a))),
                _ => (new Vector3(x + v.u, 0, z), Vector3.right)
            };
            float far = v.step is VanStep.Come or VanStep.Go ? VanFar - v.u : VanFar;
            v.r.t.localPosition = at + Vector3.up * (Pavement - CarShapes.Ground);
            v.r.t.localRotation = Quaternion.LookRotation(-nose);
            v.r.t.localScale = Vector3.one * Mathf.Clamp01(far / 1.5f + .02f);
        }
        const float Pavement = -.05f;

        void EndVan()
        {
            if (van.porter) Kill(van.porter.gameObject);
            Kill(van.r.t.gameObject);
            van = null;
            LoadingShutter.Wanted = false;
            LoadingShutter.Stock = LoadingDoor.Load;
        }

        // ---------- hamal ----------
        /// Kasayı kamyonetten palete taşır, boş döner. true: işi bitti.
        bool Porter(Van v, float dt)
        {
            if (!v.porter)
            {
                var dice = Random.state;
                Random.InitState(1007);
                v.porter = new GameObject("Porter").AddComponent<PersonBody>();
                v.porter.transform.SetParent(transform, false);
                v.porter.Init(Look.For(Role.Technician));
                Random.state = dice;
                if (v.porter.transform.Find("Wrench") is { } wrench) Kill(wrench.gameObject); // iki eli de kasada
                var k = new MeshKit();
                Shapes.StockCrate(k);
                v.crate = Mats.Spawn("Carried", k, v.porter.transform, new Vector3(0, .47f, .31f), false);
                v.crate.transform.localScale = Vector3.one * .85f;
                (v.at, v.yaw, v.carries) = (Way(v)[0], 0, true);
            }
            var way = Way(v);
            int to = v.carries ? v.leg + 1 : v.leg - 1;
            var d = way[to] - v.at;
            float step = Mathf.Min(d.magnitude, PorterPace * dt);
            if (d.magnitude > .001f) { v.at += d.normalized * step; v.yaw = Mathf.LerpAngle(v.yaw, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 1 - Mathf.Exp(-9 * dt)); }
            if ((way[to] - v.at).sqrMagnitude < .0004f)
            {
                v.leg = to;
                if (v.carries && to == way.Count - 1)
                {
                    v.carries = false;
                    int slot = v.brought;
                    LoadingShutter.Stock = ++v.brought;
                    Sfx.Now("crate", LoadingShutter.Slot(v.zone, slot), CrateLoud);
                }
                else if (!v.carries && to == 0)
                {
                    if (v.brought >= LoadingDoor.Load) { Kill(v.porter.gameObject); v.porter = null; return true; }
                    v.carries = true;
                }
            }
            (v.porter.act, v.porter.walkSpeed) = (Act.Walk, PorterPace);
            v.porter.carries = v.carries;
            v.porter.Step(step, 0);
            if (v.crate.activeSelf != v.carries) v.crate.SetActive(v.carries);
            float wall = HallPlan.Of(v.zone).yMin, high = Mathf.Lerp(DockHigh, .01f, Mathf.InverseLerp(wall, wall + Shapes.RampLong, v.at.y));
            v.porter.transform.SetPositionAndRotation(new Vector3(v.at.x, high, v.at.y), Quaternion.Euler(0, v.yaw, 0));
            v.porter.transform.localScale = Vector3.one * (World.I.data.people.height * Mathf.Clamp01((v.at - way[0]).magnitude / .35f + .05f));
            return false;
        }
        /// Kamyonetin arkası, geçit, rampanın sonu, paletin önü.
        List<Vector2> Way(Van v)
        {
            var r = HallPlan.Of(v.zone);
            var pallet = RoomFixtures.Pallet(v.zone);
            float x = r.center.x;
            return new() { new(x, site.front - .5f), new(x, r.yMin + .1f), new(x, r.yMin + Shapes.RampLong + .1f), new(pallet.xMax + .32f, pallet.center.y) };
        }

        /// Bina boyunca yürüyen, kamyonet yakındayken kenara çekilir.
        float Aside(Vector2 p) => van == null ? 0 : Mathf.Clamp01(2.6f - Mathf.Abs(p.x - van.r.t.localPosition.x)) * .8f;
    }
}

namespace Casino
{
    public static partial class Shapes
    {
        internal const float LoadingWide = 1.1f, LoadingTop = 1.8f, RampLong = 1.15f;

        /// Kepenkli kapının kasası; ortası duvarın ortasıdır, -z sokak.
        internal static void LoadingFrame(MeshKit k)
        {
            const float deep = RoomView.T + .1f;
            foreach (int e in new[] { -1, 1 })
            {
                float x = e * (LoadingWide / 2 + .07f);
                k.Box(V(x, LoadingTop / 2, 0), V(.14f, LoadingTop, deep), Pal.SteelDark, .012f);
                // sarı siyah uyarı şeridi ve lastik tampon
                for (int i = 0; i < 5; i++) k.Box(V(x, .09f + i * .15f, -deep / 2 - .008f), V(.13f, .15f, .02f), i % 2 == 0 ? Pal.Yellow : Pal.Black, 0);
                k.Box(V(x, .42f, -deep / 2 - .06f), V(.13f, .3f, .1f), Pal.Black, .03f);
            }
            k.Box(V(0, LoadingTop + .17f, 0), V(LoadingWide + .34f, .34f, deep + .06f), Pal.Steel, .02f); // kepengin sarıldığı kutu
            Letters(k, "LOADING", V(0, LoadingTop + .17f, -deep / 2 - .04f), LoadingWide - .2f, .13f, 0, Pal.GlowWarm);
            k.Box(V(0, RoomView.LowH + .015f, 0), V(LoadingWide, .03f, deep + .3f), Pal.SteelBright, .004f); // geçit levhası
            // kapının üstündeki lamba
            var old = k.S; k.S = Sub.Glow; k.Ellipsoid(V(LoadingWide / 2 + .07f, LoadingTop + .42f, 0), V(.07f, .06f, .07f), Pal.GlowRed, 12, 8); k.S = old;
        }

        /// Kepenk: üstü sıfırdadır, aşağı iner; açılınca boyu kısalır.
        internal static void LoadingShutter(MeshKit k)
        {
            float h = LoadingTop - RoomView.LowH - .03f; const int n = 11;
            for (int i = 0; i < n; i++) k.Box(V(0, -(i + .5f) * h / n, 0), V(LoadingWide, h / n - .012f, .05f), i == n - 1 ? Pal.SteelDark : Pal.LightGray, .012f);
            k.Box(V(0, -h / 2, 0), V(LoadingWide - .02f, h, .02f), Pal.DarkGray, 0);
        }

        /// Odanın içindekiler: rampa, palet ve duvardaki el arabası.
        internal static void LoadingInside(MeshKit k, RoomZone z)
        {
            var r = HallPlan.Of(z);
            float x = r.center.x, top = RoomView.LowH + .02f;
            k.Push(V(x, top / 2, r.yMin + RampLong / 2), Quaternion.Euler(Mathf.Atan2(top, RampLong) * Mathf.Rad2Deg, 0, 0));
            k.Box(Vector3.zero, V(LoadingWide - .1f, .04f, RampLong), Pal.WoodMid, .006f);
            for (int i = 0; i < 6; i++) k.Box(V(0, .025f, (i - 2.5f) * .17f), V(LoadingWide - .16f, .014f, .03f), Pal.WoodDark, .003f);
            k.Pop();
            var p = RoomFixtures.Pallet(z);
            for (int i = 0; i < 3; i++) k.Box(V(p.center.x, .035f, p.center.y + (i - 1) * p.height * .4f), V(p.width, .07f, .09f), Pal.WoodDark, .004f);
            for (int i = 0; i < 5; i++) k.Box(V(p.center.x + (i - 2) * p.width / 5, .1f, p.center.y), V(p.width / 5 - .02f, .03f, p.height), Pal.WoodLight, .004f);
            // el arabası, sağ duvara yaslı
            var c = RoomFixtures.HandTruck(z);
            k.Push(V(c.center.x, 0, c.center.y), 270);
            foreach (int e in new[] { -1, 1 })
            {
                k.Rod(V(e * .16f, .1f, -.06f), V(e * .16f, 1.1f, .1f), .018f, Pal.Red, 8);
                k.Rod(V(e * .2f, .1f, 0), V(e * .26f, .1f, 0), .1f, Pal.Black, 16);
            }
            foreach (float y in new[] { .35f, .65f, .95f }) k.Rod(V(-.16f, y, -.06f + (y - .1f) * .16f), V(.16f, y, -.06f + (y - .1f) * .16f), .014f, Pal.Red, 8);
            k.Box(V(0, .03f, -.14f), V(.4f, .02f, .18f), Pal.SteelDark, .004f);
            k.Pop();
        }

        /// Mal kasası, dibi sıfırda.
        internal static void StockCrate(MeshKit k)
        {
            const float w = .4f, h = .36f;
            k.Box(V(0, h / 2, 0), V(w - .04f, h - .02f, w - .04f), Pal.WoodMid, .006f);
            foreach (int e in new[] { -1, 1 })
            {
                foreach (int f in new[] { -1, 1 }) k.Box(V(e * (w / 2 - .02f), h / 2, f * (w / 2 - .02f)), V(.05f, h, .05f), Pal.WoodDark, .004f);
                foreach (float y in new[] { .05f, h - .05f })
                {
                    k.Box(V(0, y, e * (w / 2 - .01f)), V(w - .08f, .06f, .025f), Pal.WoodLight, .003f);
                    k.Box(V(e * (w / 2 - .01f), y, 0), V(.025f, .06f, w - .08f), Pal.WoodLight, .003f);
                }
            }
        }
    }
}
