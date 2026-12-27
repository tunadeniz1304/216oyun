using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino.Tycoon
{
    /// Nehir gemisinin yanından akan kıyı (#838): iskele, rıhtım evleri, park, depo, dere ağzındaki köprü, açıkta deniz feneri ve tekneler.
    /// Yol Count dilimdir ve başa sarar: gemi yolun sonunda aynı iskeleye döner. Yalnız çizer, RiverBoat akıtır.
    static class RiverShoreShapes
    {
        /// Bir dilimin boyu, dilim sayısı ve bütün yol, metre.
        public const float Step = 10; public const int Count = 15; public const float Route = Step * Count;
        /// Rıhtımın kenarı ve üstü. Kıyı +z yönündedir.
        public const float Edge = 13, Ground = -.35f;
        /// İskelenin ortası, yarı eni ve gemiye bakan ucu (gemi bağlıyken).
        public const float PierX = -4, PierHalf = 1.6f, PierEnd = 5.2f;
        const float Back = 62, Water = RiverBoatShapes.Waterline;
        const int Mouth = 6; // köprülü dere ağzı
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        static readonly Pal[] Walls = { Pal.Plaster, Pal.Brick, Pal.WallCream, Pal.WallBlush, Pal.Beige, Pal.WallTeal };
        static readonly Pal[] Cloths = { Pal.Red, Pal.GreenDark, Pal.Navy, Pal.Orange };

        public static void Slice(MeshKit k, int i)
        {
            var dice = new System.Random(838 + i); var site = new Site(new RoomData { w = 1, d = 1 }, 0); // itibarla yanan pencereler burada yoktur
            if (i == Mouth) { Bridge(k); return; }
            bool green = i is 3 or 5 or 9 or 11;
            k.Box(V(0, (Ground + Water - .4f) / 2, (Edge + Back) / 2), V(Step + .02f, Ground - Water + .4f, Back - Edge), green ? Pal.Green : Pal.SlabBrown, 0);
            k.Box(V(0, Ground + .03f, Edge + .22f), V(Step + .02f, .2f, .56f), Pal.Curb, 0);
            k.Box(V(0, Ground + .01f, Edge + 2), V(Step + .02f, .06f, 3), Pal.Beige, 0);
            k.Box(V(0, Ground + .01f, Edge + 5.4f), V(Step + .02f, .05f, 3.6f), Pal.Asphalt, 0);
            for (int n = 0; n < 4; n++) k.Box(V(-3.75f + n * 2.5f, Ground + .04f, Edge + 5.4f), V(1.1f, .02f, .1f), Pal.RoadLine, 0);
            foreach (float x in LampsAt) Lamp(k, V(x, Ground, Edge + .8f));
            k.Push(V(0, Ground, 0));
            if (green)
            {
                for (int n = 0; n < 5; n++) SurroundingShapes.Green(k, V(-4 + n * 2 + (float)dice.NextDouble(), 0, Edge + 9 + (float)dice.NextDouble() * 5), i * 5 + n, false);
                foreach (float x in new[] { -.1f, 4.6f }) SurroundingShapes.Bench(k, V(x, 0, Edge + 2.6f), 0);
            }
            else if (i is 4 or 10)
            {
                SurroundingShapes.Warehouse(site, 0, k, V(-.4f, 0, Edge + 12), 0, 7.6f, 6, 3.6f, i == 4 ? Pal.BrickDark : Pal.Zinc);
                if (i == 4) SurroundingShapes.Crane(k, V(3.4f, 0, Edge + 2), 180);
                else for (int n = 0; n < 3; n++) SurroundingShapes.Crate(k, V(3.2f + n % 2 * .9f, n / 2 * .8f, Edge + 2.4f), n * 20, .8f);
            }
            else for (int n = 0; n < 2; n++)
                SurroundingShapes.House(site, 0, k, V(-2.5f + n * 5, 0, Edge + 11 + n % 2 * .3f), 4.5f, 5, 1 + (i + n) % 2, Walls[(i * 2 + n) % Walls.Length], Cloths[(i + n * 3) % Cloths.Length], dice);
            k.Pop();
        }

        // ---------- açık taraf (-z) ----------
        /// Suda duranlar: deniz feneri, tekneler. Kıyıyla birlikte akar.
        public static void Offing(MeshKit k, int i)
        {
            if (i == 9)
            {
                for (int n = 0; n < 9; n++) { float a = n * 40 * Deg2Rad; k.Ellipsoid(V(Cos(a) * 1.9f, Water, -25 + Sin(a) * 1.9f), V(1 + n % 3 * .2f, .55f + n % 2 * .2f, 1), n % 2 == 0 ? Pal.Gray : Pal.DarkGray, 8, 5); }
                k.Cylinder(V(0, Water - .2f, -25), 2, .8f, Pal.Curb, 18); SurroundingShapes.Lighthouse(k, V(0, Water + .6f, -25), 0);
            }
            else if (i is 2 or 7 or 13) SurroundingShapes.Boat(k, V(1, Water, i == 7 ? -21 : -24), i == 2 ? 80 : -95, 5, i == 7 ? Pal.Navy : Pal.Red, Pal.White, true);
            else if (i is 4 or 11) SurroundingShapes.Boat(k, V(-2, Water, -20), 60, 2.8f, Pal.WoodLight, Pal.WoodDark, false);
            else if (i is 0 or 5 or 8 or 12) { k.Push(V(3, Water, -19)); SurroundingShapes.Built(k, "buoy"); k.Pop(); }
        }

        // ---------- iskele ----------
        public static void Pier(MeshKit k)
        {
            float len = Edge + .3f - PierEnd, mid = PierEnd + len / 2;
            for (float z = PierEnd + .2f; z < Edge + .2f; z += .4f) k.Box(V(PierX, -.1f, z), V(PierHalf * 2, .08f, .37f), (int)(z / .4f) % 3 == 0 ? Pal.WoodMid : Pal.WoodLight, .012f);
            foreach (int e in new[] { -1, 1 })
            {
                float x = PierX + e * (PierHalf - .14f);
                k.Box(V(x, -.22f, mid), V(.16f, .16f, len), Pal.WoodDark, .02f);
                for (float z = PierEnd + .5f; z < Edge; z += 2.2f) k.Cylinder(V(x, Water - .3f, z), .13f, 1.35f, Pal.WoodDark, 8);
                Lamp(k, V(x, -.06f, PierEnd + 3)); Lamp(k, V(x, -.06f, Edge - 2.5f));
                k.Cylinder(V(x, -.06f, PierEnd + .45f), .11f, .34f, Pal.Iron, 10); k.Ellipsoid(V(x, .3f, PierEnd + .45f), V(.16f, .08f, .16f), Pal.Iron, 10, 6);
            }
        }

        // ---------- dere ağzı ve köprü ----------
        /// Köprünün yolu ve kemeri, ortadan x metre ötede.
        static float Deck(float x) { float c = Cos(PI * x / Step); return Ground + 1.6f * c * c; }
        static float Arch(float x) => Water + .1f + 1.5f * Sqrt(Max(0, 1 - x * x / 16));
        static void Bridge(MeshKit k)
        {
            const int n = 20; const float w = Step / n, z = Edge + 5.4f, wide = 4.2f;
            for (int i = 0; i < n; i++)
            {
                float x = (i + .5f) * w - Step / 2, top = Deck(x), low = Abs(x) < 4 ? Arch(x) : Water - .4f;
                k.Box(V(x, (top + low) / 2, z), V(w + .01f, top - low, wide), i % 2 == 0 ? Pal.Curb : Pal.Plaster, 0);
                k.Box(V(x, top + .02f, z), V(w + .01f, .05f, wide - .7f), Pal.Asphalt, 0);
                foreach (int e in new[] { -1, 1 }) k.Box(V(x, top + .28f, z + e * (wide / 2 - .14f)), V(w + .01f, .56f, .28f), Pal.PlasterDark, 0);
            }
            foreach (float x in LampsAt) foreach (int e in new[] { -1, 1 }) Lamp(k, V(x, Deck(x) + .5f, z + e * (wide / 2 - .14f)));
        }

        // ---------- ışıklar ----------
        static readonly float[] LampsAt = { -2.5f, 2.5f };
        static void Lamp(MeshKit k, Vector3 at)
        {
            k.Cylinder(at, .1f, .18f, Pal.Iron, 8); k.Rod(at, at + V(0, 2.3f, 0), .045f, Pal.Iron, 8);
            var was = k.S; k.S = Sub.Glow; k.Ellipsoid(at + V(0, 2.45f, 0), V(.17f, .19f, .17f), Pal.GlowWarm, 10, 7); k.S = was;
            k.Cylinder(at + V(0, 2.6f, 0), .13f, .06f, Pal.Iron, 8);
        }
        /// Gece lambaların sudaki yansıması: rıhtımdan gemiye doğru seyrelen parıltılar.
        public static void Shine(MeshKit k, int i)
        {
            var dice = new System.Random(38 + i); k.S = Sub.Glow;
            foreach (float x in LampsAt)
                for (int n = 0; n < 7; n++)
                    k.Box(V(x + ((float)dice.NextDouble() - .5f) * .5f, Water + .014f, Edge - .5f - n * .62f), V(1.15f - n * .12f, .01f, .1f), i % 4 == 1 && n % 2 == 0 ? Pal.GlowPink : Pal.GlowWarm, .002f);
        }
    }
}
