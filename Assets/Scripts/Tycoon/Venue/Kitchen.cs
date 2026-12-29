using System;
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
        }

        public override void Tick(float dt)
        {
            if (!night || G.Skipping || !World.I) return;
            if (Open && !cook) cook = Stand();
            else if (!Open && cook) Drop();
        }

        static PersonBody Stand()
        {
            var zone = World.I.data.rooms.Find(z => z.Is(RoomKind.Kitchen));
            if (zone == null) return null;
            var at = RoomFixtures.KitchenCook(zone);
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

namespace Casino
{
    public static partial class Shapes
    {
        /// Tepsiyi örten kapak ve altındaki tabak. Dibi y = 0.
        internal static void Cloche(MeshKit k)
        {
            k.Lathe(new Vector2[] { new(0, .004f), new(.1f, .004f), new(.135f, .016f), new(.128f, .02f), new(0, .012f) }, 24, Pal.White);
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
