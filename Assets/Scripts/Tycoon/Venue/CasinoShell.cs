using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Kumarhanenin kabuğu: RoomView'un yaldızlı duvarı, üstüne altın başlıklı sütunlar, kırmızı kadife saçak, sıcak aplikler ve altın kordonlu giriş.
    /// RoomView kurar (RoomData.look = CasinoVenue.Look). Süsler duvar onarılıp boyanınca gelir; öncesi WornParts'ın dökük hâlidir.
    static class CasinoShell
    {
        const float T = RoomView.T, H = World.WallH, Low = RoomView.LowH, Rail = .82f;
        /// Aplikler yerden bu yükseklikte; sütunların aralığı yaklaşık bu kadar.
        const float Sconce = 1.95f, Span = 3.3f;
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static bool Done(HallState fix) => fix == null || fix.walls && fix.paint;

        // ---------- duvar ----------
        /// Bir dış duvar; kapı duvarında kapının iki yanı ve üstü.
        public static void Side(MeshKit k, int wall, float e, bool hi, Pal paint, Pal wood, bool end0, bool end1, HallState fix)
        {
            float g = World.DoorWidth / 2;
            if (wall != World.DoorWall) { Run(k, wall, -e, e, hi, paint, wood, end0, end1, fix); return; }
            Run(k, wall, -e, -g, hi, paint, wood, end0, false, fix);
            Run(k, wall + 10, g, e, hi, paint, wood, false, end1, fix);
            if (!hi) return;
            RoomView.Lintel(k, paint, World.DoorWidth, fix);
            if (!Done(fix)) return;
            k.Box(V(0, H + .08f, T / 2), V(World.DoorWidth, .025f, T + .08f), Pal.Gold, .008f);
            foreach (int side in new[] { -1, 1 }) Drape(k, side * (g + .42f), side);
        }

        public static void Run(MeshKit k, int seed, float x0, float x1, bool hi, Pal paint, Pal wood, bool end0, bool end1, HallState fix)
        {
            RoomView.Run(k, x0, x1, hi, paint, wood, end0, end1, fix, seed);
            float l = x1 - x0, c = (x0 + x1) / 2, a = x0 - (end0 ? T : 0), b = x1 + (end1 ? T : 0);
            if (!hi)
            {
                k.Box(V((a + b) / 2, Low + .008f, T / 2), V(b - a, .02f, T), Done(fix) ? Pal.Gold : Pal.PlasterDark, .006f);
                return;
            }
            if (!Done(fix)) return;
            k.Box(V((a + b) / 2, H + .08f, T / 2), V(b - a + .06f, .025f, T + .08f), Pal.Gold, .008f);

            var posts = new List<float>(Posts(x0, x1));
            foreach (float x in posts) Pilaster(k, x);
            // sütunların arasında: duvarda altın çerçeve, tepede dilimli kadife saçak
            for (int i = 0; i + 1 < posts.Count; i++)
            {
                float p = posts[i] + .24f, q = posts[i + 1] - .24f, mid = (p + q) / 2, w = q - p;
                if (w < .5f) continue;
                const float y0 = Rail + .2f, y1 = H - .62f;
                foreach (float y in new[] { y0, y1 }) k.Box(V(mid, y, -.012f), V(w - .14f, .028f, .016f), Pal.GoldDark, .004f);
                foreach (float x in new[] { p + .07f, q - .07f }) k.Box(V(x, (y0 + y1) / 2, -.012f), V(.028f, y1 - y0, .016f), Pal.GoldDark, .004f);
                int swags = Max(1, RoundToInt(w / .9f));
                k.Cloth(p - .06f, q + .06f, H - .08f, t => H - .26f - .17f * Abs(Sin(t * PI * swags)), -.06f, .022f, .09f, Pal.Red, Pal.RedDark);
            }
            k.Box(V(c, H - .07f, -.085f), V(l, .045f, .03f), Pal.Gold, .01f);
        }

        /// Sütunların yerleri: parçanın iki ucu ve arası.
        static IEnumerable<float> Posts(float x0, float x1)
        {
            float l = x1 - x0;
            if (l < .7f) yield break;
            int n = Max(1, RoundToInt(l / Span));
            for (int i = 0; i <= n; i++) yield return Clamp(x0 + i * l / n, x0 + .17f, x1 - .17f);
        }

        /// Duvara yarı gömülü fildişi sütun: koyu kaide, altın bilezik ve basamaklı altın başlık, üstünde apliğin kolu.
        static void Pilaster(MeshKit k, float x)
        {
            k.Box(V(x, .13f, -.045f), V(.32f, .26f, .09f), Pal.WoodBlack, .012f);
            k.Box(V(x, .29f, -.05f), V(.28f, .05f, .1f), Pal.Gold, .012f);
            k.Rod(V(x, .3f, -.015f), V(x, H - .34f, -.015f), .085f, Pal.Cream, 12);
            foreach (float q in new[] { -.045f, 0, .045f }) k.Rod(V(x + q, .4f, -.093f + Abs(q) * .3f), V(x + q, H - .42f, -.093f + Abs(q) * .3f), .009f, Pal.BeigeDark, 5); // yivler
            k.Box(V(x, H - .32f, -.055f), V(.24f, .05f, .11f), Pal.Gold, .012f);
            k.Box(V(x, H - .23f, -.065f), V(.31f, .11f, .13f), Pal.Gold, .03f);
            k.Box(V(x, H - .14f, -.07f), V(.38f, .05f, .14f), Pal.GoldDark, .01f);
            // aplik: rozet, kol ve çanak
            k.Box(V(x, Sconce - .12f, -.11f), V(.09f, .2f, .02f), Pal.Gold, .02f);
            k.Tube(new[] { V(x, Sconce - .14f, -.11f), V(x, Sconce - .17f, -.17f), V(x, Sconce - .09f, -.18f) }, .014f, Pal.Gold, 6);
            k.Cylinder(V(x, Sconce - .09f, -.18f), .05f, .03f, Pal.Gold, 10, .006f);
        }

        /// Kapının yanında yere inen, ortadan bağlanmış kırmızı perde. side: -1 kapının solu.
        static void Drape(MeshKit k, float x, int side)
        {
            const float top = 2.45f, tie = 1.05f, w = .52f;
            k.Cloth(x - w / 2, x + w / 2, top, t => tie - .02f, -.14f, .028f, .1f, Pal.Red, Pal.RedDark);
            float a = x + (side < 0 ? -w / 2 : w / 2 - .3f);
            k.Cloth(a, a + .3f, tie + .04f, t => .04f, -.14f, .028f, .08f, Pal.Red, Pal.RedDark);
            k.Box(V(a + .15f, tie, -.15f), V(.34f, .07f, .09f), Pal.Gold, .02f);
            k.Rod(V(x - w / 2 - .06f, top + .02f, -.14f), V(x + w / 2 + .06f, top + .02f, -.14f), .025f, Pal.Gold, 8);
        }

        // ---------- ışıklar ----------
        /// Duvarın aplikleri ve altın ışık çizgisi, kulübün borularıyla aynı malzemeden: gece yanar, gündüz sönüktür (ClubGlow).
        public static void Glow(Transform wall, int index, float e, bool hi, HallState fix)
        {
            if (!Done(fix)) return;
            var k = new MeshKit { S = Sub.Glow };
            float g = World.DoorWidth / 2;
            void Line(float x0, float x1)
            {
                if (!hi) { k.Rod(V(x0, Low + .032f, T / 2), V(x1, Low + .032f, T / 2), .014f, Pal.GlowWarm, 6); return; }
                k.Rod(V(x0 + .06f, H - .015f, -.04f), V(x1 - .06f, H - .015f, -.04f), .016f, Pal.GlowWarm, 6);
                foreach (float x in Posts(x0, x1)) k.Ellipsoid(V(x, Sconce + .04f, -.18f), V(.058f, .1f, .058f), Pal.GlowWarm, 12, 8);
            }
            if (index == World.DoorWall) { Line(-e, -g); Line(g, e); } else Line(-e, e);
            if (!k.Empty) ClubShell.Lit(Mats.Spawn("Neon", k, wall, default, false));
        }

        /// Kapıyı çeviren ışık: dışarıda ve içeride.
        public static void DoorGlow(Transform door, HallState fix)
        {
            if (fix is { paint: false }) return;
            var k = new MeshKit { S = Sub.Glow };
            float x = World.DoorWidth / 2 + .04f, y = 2.29f;
            foreach (float z in new[] { T + .07f, -.06f }) k.Tube(new[] { V(-x, .06f, z), V(-x, y, z), V(x, y, z), V(x, .06f, z) }, .018f, Pal.GlowWarm, 6);
            ClubShell.Lit(Mats.Spawn("DoorNeon", k, door, default, false));
        }

        /// Sıcak ışıklar, yalnız gece: arka iki duvarın dibinde, kapıda ve odalarda.
        public static void Lights(Transform root, LayoutData l)
        {
            float w = l.room.w / 2, d = l.room.d / 2;
            var glow = root.gameObject.AddComponent<ClubGlow>();
            void At(float x, float y, float z, Pal colour, float range, float power)
            {
                var g = new GameObject("NeonLight");
                g.transform.SetParent(root, false);
                g.transform.localPosition = V(x, y, z);
                var light = g.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = Palette.Get(colour);
                light.range = range;
                light.intensity = 0;
                light.shadows = LightShadows.None;
                glow.lights.Add((light, power));
            }
            int along = Max(2, RoundToInt(w * 2 / 5)), side = Max(1, RoundToInt(d * 2 / 6));
            for (int i = 0; i < along; i++) At(-w + (i + .5f) * w * 2 / along, 2.1f, d - .8f, Pal.GlowWarm, 4.8f, 2.4f);
            for (int i = 0; i < side; i++) At(w - .8f, 2.1f, -d + (i + .5f) * d * 2 / side, Pal.GlowWarm, 4.8f, 2.4f);
            At(-w - .6f, 2.1f, 0, Pal.GlowWarm, 4.5f, 3);
            foreach (var z in l.rooms)
            {
                if (z.Is(RoomKind.Bar)) At(z.x, 2, z.z, Pal.GlowWarm, 4.5f, 2.5f);
                if (z.Is(RoomKind.Stage)) At(z.x, 2, z.z, Pal.GlowRed, 5.5f, 4);
                if (z.Is(RoomKind.SlotHall)) At(z.x, 1.9f, z.z, Pal.GlowRed, 5, 3);
                if (z.Is(RoomKind.Vip)) At(z.x, 2, z.z - .6f, Pal.GlowWarm, 5.5f, 4);
                if (z.Is(RoomKind.Vault)) At(z.x - .2f, 1.9f, z.z, Pal.GlowWhite, 3.8f, 2.4f);
                if (z.Is(RoomKind.SecretEntrance)) At(z.x, 1.5f, z.z - .9f, Pal.GlowWarm, 3.2f, 3);
                if (z.Is(RoomKind.Office)) { At(z.x - .2f, 1.6f, z.z - .8f, Pal.GlowWarm, 3.4f, 3); glow.office = glow.lights.Count; }
                if (z.Is(RoomKind.Kitchen)) At(z.x, 1.7f, z.z - .5f, Pal.GlowWhite, 4, 2.6f);
                if (z.Is(RoomKind.Security)) At(z.x, 1.6f, z.z - .4f, Pal.GlowBlue, 3.4f, 2.6f);
                if (z.Is(RoomKind.RaceBook)) At(z.x, 1.9f, z.z, Pal.GlowWarm, 4.4f, 2.6f);
                if (z.Is(RoomKind.LoadingDoor)) At(z.x, 1.9f, z.z, Pal.GlowWarm, 3.6f, 2.4f);
                if (z.Is(RoomKind.Terrace)) At(z.x, 1.8f, z.z - .9f, Pal.GlowWarm, 3.8f, 2.6f);
                if (z.Is(RoomKind.CountRoom)) At(z.x, 1.8f, z.z - .4f, Pal.GlowWhite, 3.6f, 2.4f);
            }
        }

        // ---------- giriş ----------
        /// Kapının önü: kırmızı halı ve altın kordon. x: dış duvarın dış yüzü.
        public static void Step(MeshKit k, float x) => ClubShell.Step(k, x, Pal.Gold, Pal.Red, Pal.RedDark);
    }
}
