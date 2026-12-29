using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tycoon
{
    /// Mutfağın sayıları (#1005): öneri, botla ölçüldü (docs/DENGE.md).
    public static class KitchenNumbers
    {
        /// Bir gecede çıkan en çok tabak.
        public const int Meals = 14;
        /// Kalkmak üzere olan oyuncunun yemeğe kalma ihtimali ve bunun için kaldığı süre, saniye.
        public const float Share = .5f, Stay = 9;
        /// Mutfak varken herkesin kalış süresi. Açık büfeyle üst üste binmez, büyüğü sayılır (Service.StayTimes, #1164).
        public const float FoodStay = 1.03f;
        /// Garson yoldaysa tabağını en çok bu kadar bekler, yemek gelince en az bu kadar daha oturur, saniye.
        public const float Wait = 30, Eat = 3;
        /// Tabağın fiyatı.
        public const int PriceMin = 30, PriceMax = 60;
        /// Üst katta, deniz gören lokantada yiyen zenginin ödediği kat.
        public const int Upstairs = 2;
    }

    /// Mutfak (#1005): kalkmak üzere olan oyuncu yemek söyler, garson kapaklı tepsiyle masasına getirir, oyuncu yiyip oynamayı sürdürür.
    /// Yemekten para yalnız buradan gelir: deniz gören lokanta (#935) varsa zenginlerin yemeği de bu mutfaktan çıkar, aynı satıra yazılır.
    public class Kitchen : GameSystem
    {
        public const string Income = "Food";
        /// Oda bitmiş ve su basmamış.
        public static bool Open => Rooms.Works(RoomKind.Kitchen);

        /// Bu gece kaç tabak çıkar, zenginler yukarıda mı yer?
        internal static void Plan(NightPlan p)
        {
            p.meals = Open ? KitchenNumbers.Meals : 0;
            p.dinner = Restaurant.Serving;
        }

        // ---------- aşçı: yalnız görüntü, odayla gelir, maaşı ve kaydı yoktur ----------
        PersonBody cook;
        bool night;
        public PersonBody Cook => cook;

        public override void NightStart() { Clear(); night = true; }
        public override void NightEnd(NightReport report) => Clear();
        public override void MovingOut(VenueData old) => Clear();
        void Clear()
        {
            night = false;
            Drop();
        }
        void Drop()
        {
            if (cook) { if (Application.isPlaying) Object.Destroy(cook.gameObject); else Object.DestroyImmediate(cook.gameObject); }
            cook = null;
            (leg, called, passing) = (0, null, false);
            foreach (var p in plates) if (p) Kill(p.gameObject);
            plates.Clear();
        }
        static void Kill(GameObject go) { if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go); }

        public override void Tick(float dt)
        {
            if (!night || G.Skipping || !World.I) return;
            if (Open && !cook) cook = Stand();
            else if (!Open && cook) Drop();
            if (cook) Serve(dt);
        }

        // ---------- tabak elden ele (#1172) ----------
        const float CookPace = 1.5f, Pass = .55f, Patience = 7;
        /// Aşçının yolu: tezgâhın arkası, tezgâhın yanından geçiş, servis penceresinin içi.
        readonly List<Vector2> way = new();
        readonly List<TablePlate> plates = new();
        Vector2 at; float yaw, since; int leg;
        Agent called; bool passing;

        /// Garson yemek almaya geliyor: aşçı kapaklı tabağı pencereye götürür.
        internal void Call(Agent waiter) { if (cook) called = waiter; }

        /// Pencerenin önündeki garson tabağını aldı mı? Aşçı yolda ya da veriyorsa false: garson bekler. Aşçı gelemiyorsa tabak hemen geçer.
        internal bool HandTo(Agent waiter, float waited)
        {
            if (!cook || waited > Patience) return true;
            if (called != waiter) { if (!called) called = waiter; return false; } // öndeki garson alsın
            if (passing) return false;
            if (waiter.body.Covered) { called = null; return true; }
            if (leg < way.Count - 1 || !cook.Covered) return false;
            passing = true;
            cook.Play(Gesture.Give, Pass * 1.6f); waiter.body.Play(Gesture.Give, Pass * 1.6f);
            Tray(TablePlate.Between(cook, waiter.body, Pass, () => { passing = false; if (StaffFloor.FetchesFood(waiter)) waiter.body.Cover(true); }));
            cook.Cover(false);
            return false;
        }

        /// Garson masada kapağı kaldırır, tabak müşterinin önünde kalır. Müşteri makinedeyse ya da ayaktaysa tabağı elden alır, masaya bir şey konmaz.
        internal void Lay(Agent waiter, Agent guest, float seconds)
        {
            Debug.Log($"MUTFAK servis masa: {guest?.seat?.item?.data.type} oturuyor {guest?.Seated} yer {guest?.seat?.item?.PlateSpot(guest)}");
            if (guest && guest.Seated && guest.seat.item is { } item && item && item.PlateSpot(guest) is { } spot) Tray(TablePlate.On(waiter.body, guest, spot, item.data.scale, seconds));
        }
        void Tray(TablePlate p) { plates.RemoveAll(x => !x); plates.Add(p); }

        void Serve(float dt)
        {
            if (called && !StaffFloor.FetchesFood(called)) (called, passing) = (null, false); // sipariş düştü
            if (called && leg == 0 && !cook.Covered) cook.Cover(true);
            int to = Mathf.Clamp(leg + (called && cook.Covered ? 1 : passing ? 0 : -1), 0, way.Count - 1);
            var d = way[to] - at; float step = Mathf.Min(d.magnitude, CookPace * dt);
            if (step > .0001f) at += d.normalized * step;
            if ((way[to] - at).sqrMagnitude < .0004f) leg = to;
            bool walks = d.magnitude > .02f;
            // Eli boşsa önce tezgâha döner. Tezgâhta ve pencerede yüzü salona dönük.
            yaw = Mathf.LerpAngle(yaw, walks ? Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg : 0, 1 - Mathf.Exp(-9 * dt));
            if (!walks && leg == 0 && !cook.Covered && (since += dt) > .8f) cook.Cover(true); // yeni tabak
            if (walks) since = 0;
            (cook.act, cook.walkSpeed) = (walks ? Act.Walk : leg == 0 ? Act.Tend : Act.Idle, CookPace);
            if (walks) cook.Step(step, 0);
            cook.transform.SetPositionAndRotation(new Vector3(at.x, 0, at.y), Quaternion.Euler(0, yaw, 0));
        }
        /// Aşçı pencerede tabakla bekliyor (testler ve galeri).
        public bool AtWindow => cook && leg == way.Count - 1;

        PersonBody Stand()
        {
            var zone = World.I.data.rooms.Find(z => z.Is(RoomKind.Kitchen));
            if (zone == null) return null;
            var bench = RoomFixtures.KitchenBench(zone);
            var window = RoomFixtures.AtWindow(zone, 0, -.42f);
            float side = bench.xMax + .4f;
            at = RoomFixtures.KitchenCook(zone); (yaw, leg) = (0, 0);
            way.Clear(); way.AddRange(new[] { at, new Vector2(side, at.y), new Vector2(side, window.y), window });
            var go = new GameObject("Cook");
            go.transform.SetParent(World.I.transform, false);
            go.transform.position = new Vector3(at.x, 0, at.y);
            go.transform.localScale = Vector3.one * World.I.data.people.height;
            var body = go.AddComponent<PersonBody>();
            body.Init(Dress);
            body.act = Act.Tend;
            var (mesh, subs) = PersonMesh.Get("toque", Shapes.Toque);
            var toque = Mats.Spawn("Toque", mesh, subs, go.transform.Find("Rig/Hips/Torso/Head")).transform;
            if (PersonCast.On) toque.localScale = Vector3.one * .62f; // hazır çizilmiş kişinin başı daha küçük
            body.Cover(true); // elindeki tepside servise hazır tabak
            return body;
        }
        /// Beyaz gömlek ve aşçı şapkası.
        static Look Dress => new()
        {
            role = Role.Waiter, figure = "bartender_kerem", skin = Pal.Skin2, hair = Pal.Hair1, style = Hair.Short, mustache = true,
            top = Pal.White, bottom = Pal.Charcoal, accent = Pal.White, shoe = Pal.Black, sleeves = true, gear = Gear.Apron, hat = Hat.Pillbox,
        };

        public override void Dev(DevMenu m)
        {
            if (G.Venue?.tier != RoomDefs.Of(RoomKind.Kitchen).venue) return;
            if (!Open) m.Button("Open the kitchen", () => { if (G.Find<Rooms>()?.OpenFree(RoomKind.Kitchen) != true) Hud.I.Toast(G.Phase != Phase.Day ? "Only by day" : RoomOrder.NoSpace); });
            m.Button("Order a meal", () => { if (G.Find<NightShift>()?.Sim?.OrderMeal() != true) Hud.I.Toast("Needs a kitchen and a guest at a table tonight"); });
            m.Row("Meals tonight", () => G.Find<NightShift>()?.Sim is { } s ? $"{s.Meals} / {s.Plan.meals}, {Lang.Money(s.Food)}" : "none");
        }
    }
}

namespace Casino.Tycoon
{
    /// Tepsiden pencereye, tepsiden masaya geçen tabak (#1172). Yalnız görüntüdür.
    public class TablePlate : MonoBehaviour
    {
        /// Masadaki tabak en çok bu kadar kalır, müşteri kalkınca da gider (saniye). Boyu masaya sığsın diye küçülür.
        const float Stay = 25, Small = .66f;
        PersonBody from, to; Agent guest; Seat seat;
        Transform lid; Vector3 start, spot; float t, seconds, size; Action done;
        /// Kapak açıldı, tabak masada (testler ve galeri).
        public bool Laid => guest && t >= seconds;

        static TablePlate Make(string name, Action<MeshKit> make, PersonBody from)
        {
            var (m, s) = PersonMesh.Get(name, make);
            var p = Mats.Spawn(name, m, s, World.I.transform).AddComponent<TablePlate>();
            (p.from, p.start, p.size) = (from, from.PlateAt, from.transform.lossyScale.y);
            p.transform.position = p.start; p.transform.localScale = Vector3.one * p.size;
            return p;
        }
        /// Kapalı tabak bir tepsiden ötekine geçer.
        internal static TablePlate Between(PersonBody from, PersonBody to, float seconds, Action done)
        {
            var p = Make("cloche", Shapes.Cloche, from);
            (p.to, p.seconds, p.done) = (to, seconds, done);
            return p;
        }
        /// Tabak masaya iner, kapak kalkıp tepsiye döner, tabak müşterinin önünde kalır.
        internal static TablePlate On(PersonBody from, Agent guest, Vector3 spot, float scale, float seconds)
        {
            var p = Make("meal", Shapes.Meal, from);
            var (m, s) = PersonMesh.Get("lid", Shapes.Lid);
            p.lid = Mats.Spawn("Lid", m, s, p.transform).transform;
            (p.guest, p.seat, p.spot, p.seconds) = (guest, guest.seat, spot, seconds);
            from.HideCover();
            return p;
        }

        void Update() => Step(Sim.Dt);
        internal void Step(float dt)
        {
            t += dt; float u = Mathf.Clamp01(t / seconds);
            if (to || done != null)
            {
                if (to) transform.position = Vector3.Lerp(start, to.PlateAt, Mathf.SmoothStep(0, 1, u)) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * .12f);
                if (u < 1) return;
                var end = done; done = null; end?.Invoke(); Gone();
                return;
            }
            if (!guest || guest.seat != seat || t > Stay) { Gone(); return; }
            float down = Mathf.SmoothStep(0, 1, u / .4f);
            transform.position = Vector3.Lerp(start, spot, down) + Vector3.up * (Mathf.Sin(down * Mathf.PI) * .06f);
            transform.localScale = Vector3.one * Mathf.Lerp(size, size * Small, down);
            if (!lid) return;
            float lift = Mathf.SmoothStep(0, 1, (u - .4f) / .25f), back = Mathf.SmoothStep(0, 1, (u - .65f) / .35f);
            lid.position = Vector3.Lerp(transform.position + Vector3.up * (lift * .16f), from ? from.PlateAt : spot, back);
            lid.localRotation = Quaternion.Euler(-35 * lift * (1 - back), 0, 0);
            if (u >= 1) { Kill(lid.gameObject); lid = null; }
        }
        void Gone() => Kill(gameObject);
        static void Kill(GameObject go) { go.SetActive(false); if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }
    }
}

namespace Casino
{
    public static partial class Shapes
    {
        /// Tepsiyi örten kapak ve altındaki tabak. Dibi y = 0.
        internal static void Cloche(MeshKit k) { Dish(k); Lid(k); }
        /// Boş tabak.
        internal static void Dish(MeshKit k) =>
            k.Lathe(new Vector2[] { new(0, .004f), new(.1f, .004f), new(.135f, .016f), new(.128f, .02f), new(0, .012f) }, 24, Pal.White);
        /// Kapağın altındaki yemek: et, patates ve bezelye.
        internal static void Meal(MeshKit k)
        {
            Dish(k);
            k.Ellipsoid(V(-.02f, .026f, .012f), V(.055f, .016f, .04f), Pal.WoodDark, 14, 8);
            foreach (var (x, z) in new[] { (.045f, .035f), (.062f, .008f), (.04f, -.018f) }) k.Ellipsoid(V(x, .026f, z), Vector3.one * .017f, Pal.Yellow, 10, 6);
            for (int i = 0; i < 9; i++) k.Ellipsoid(V(-.045f + i % 5 * .014f, .022f, -.045f - i / 5 * .013f), Vector3.one * .008f, Pal.Green, 8, 5);
        }
        internal static void Lid(MeshKit k)
        {
            k.Lathe(new Vector2[] { new(.118f, .02f), new(.116f, .05f), new(.098f, .082f), new(.062f, .106f), new(.02f, .116f), new(0, .117f) }, 24, Pal.SteelBright);
            k.Ellipsoid(new Vector3(0, .128f, 0), Vector3.one * .014f, Pal.Gold, 10, 6);
        }

        /// Aşçı şapkası: başın çocuğu.
        internal static void Toque(MeshKit k)
        {
            k.Lathe(new Vector2[] { new(.18f, .3f), new(.18f, .44f), new(.235f, .49f), new(.24f, .56f), new(.17f, .62f), new(0, .63f) }, 20, Pal.White);
        }

        /// Mutfağın eşyası: dış duvarda ocak ve buzdolabı, aşçının önü açık kalsın diye dolap uçta; ortada hazırlık tezgâhı.
        internal static void KitchenFurniture(MeshKit k, RoomZone z)
        {
            var line = RoomFixtures.KitchenLine(z); var bench = RoomFixtures.KitchenBench(z);
            float x0 = line.xMin, mz = line.center.y, d = line.height;
            // buzdolabı: kameraya uzak uçta
            const float cold = .62f;
            float fx = line.xMax - cold / 2;
            k.Box(V(fx, .9f, mz), V(cold - .02f, 1.8f, d), Pal.Steel, .02f);
            k.Box(V(fx, 1.23f, line.yMax + .008f), V(cold - .08f, 1.02f, .02f), Pal.SteelBright, .01f);
            k.Box(V(fx, .38f, line.yMax + .008f), V(cold - .08f, .6f, .02f), Pal.SteelBright, .01f);
            foreach (float y in new[] { 1f, .5f }) k.Rod(V(fx - cold / 2 + .12f, y - .1f, line.yMax + .04f), V(fx - cold / 2 + .12f, y + .16f, line.yMax + .04f), .014f, Pal.SteelDark, 8);
            // ocak
            float a = x0, w = line.xMax - cold - .02f - a, c = a + w / 2;
            k.Box(V(c, .05f, mz - .02f), V(w - .04f, .1f, d - .1f), Pal.Charcoal, .01f);
            k.Box(V(c, .48f, mz), V(w, .78f, d), Pal.Steel, .015f);
            k.Box(V(c, .885f, mz), V(w + .01f, .04f, d + .02f), Pal.SteelBright, .008f);
            int doors = Mathf.Max(1, Mathf.RoundToInt(w / .62f));
            for (int i = 0; i < doors; i++)
            {
                float x = a + (i + .5f) * w / doors;
                k.Box(V(x, .45f, line.yMax + .006f), V(w / doors - .1f, .5f, .02f), Pal.Charcoal, .01f);
                k.Rod(V(x - .16f, .73f, line.yMax + .035f), V(x + .16f, .73f, line.yMax + .035f), .012f, Pal.SteelBright, 8);
                for (int e = -1; e <= 1; e += 2)
                {
                    k.Cylinder(V(x + e * .15f, .905f, mz), .1f, .014f, Pal.Iron, 16, .003f);
                    k.Rod(V(x + e * .15f, .81f, line.yMax + .01f), V(x + e * .15f, .81f, line.yMax + .035f), .02f, Pal.Black, 10);
                }
            }
            // tencere, tava ve altındaki ateş
            float pot = a + .5f * w / doors - .15f, pan = a + w - .5f * w / doors + .1f;
            k.Cylinder(V(pot, .925f, mz), .115f, .17f, Pal.SteelBright, 20, .01f);
            k.Cylinder(V(pot, 1.095f, mz), .1f, .006f, Pal.Orange, 18, .002f);
            for (int e = -1; e <= 1; e += 2) k.Box(V(pot + e * .135f, 1.04f, mz), V(.05f, .02f, .06f), Pal.Black, .006f);
            k.Cylinder(V(pan, .925f, mz), .125f, .035f, Pal.Black, 20, .008f);
            k.Rod(V(pan, .95f, mz + .12f), V(pan, .97f, mz + .3f), .014f, Pal.Black, 8);
            var old = k.S; k.S = Sub.Glow;
            foreach (float x in new[] { pot, pan }) k.Cylinder(V(x, .917f, mz), .085f, .008f, Pal.GlowBlue, 16, .001f);
            k.S = old;
            // hazırlık tezgâhı: tabaklar, kesme tahtası ve servise hazır kapaklar
            var m = bench.center;
            k.Box(V(m.x, .42f, m.y), V(bench.width - .06f, .8f, bench.height - .06f), Pal.Teal, .015f);
            k.Box(V(m.x, .85f, m.y), V(bench.width, .05f, bench.height), Pal.SteelBright, .01f);
            float left = bench.xMin;
            k.Box(V(left + .24f, .885f, m.y - .02f), V(.32f, .025f, .22f), Pal.WoodLight, .008f);
            foreach (var (dx, tint) in new[] { (.16f, Pal.Red), (.24f, Pal.Green), (.31f, Pal.Orange) }) k.Ellipsoid(V(left + dx, .925f, m.y - .02f), Vector3.one * .03f, tint, 12, 8);
            for (int i = 0; i < 5; i++) k.Cylinder(V(left + .55f, .876f + i * .014f, m.y), .1f, .012f, Pal.White, 20, .003f);
            for (float x = left + .84f; x < bench.xMax - .12f; x += .3f) { k.Push(V(x, .875f, m.y)); Cloche(k); k.Pop(); }
        }

        /// Çatal, bıçak ve kapak.
        static void KitchenSign(MeshKit k)
        {
            Board(k, .7f, .44f, Pal.WallCream, Pal.WoodRed);
            k.Box(V(0, -.075f, -.055f), V(.3f, .025f, .02f), Pal.Steel, .006f);
            for (int i = 0; i < 5; i++) { float w = .25f * Mathf.Cos(i * .3f); k.Box(V(0, -.05f + i * .032f, -.055f), V(w, .034f, .02f), Pal.Steel, .008f); }
            k.Box(V(0, .12f, -.055f), V(.03f, .03f, .02f), Pal.Gold, .008f);
            k.Box(V(-.24f, 0, -.055f), V(.022f, .28f, .016f), Pal.SteelDark, .004f);
            for (int e = -1; e <= 1; e++) k.Box(V(-.24f + e * .024f, .13f, -.055f), V(.01f, .1f, .016f), Pal.SteelDark, .002f);
            k.Box(V(.24f, 0, -.055f), V(.03f, .32f, .016f), Pal.SteelDark, .006f);
        }
    }
}
