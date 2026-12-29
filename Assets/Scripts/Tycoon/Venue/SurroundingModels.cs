using System.Collections.Generic;
using UnityEngine;
using static Casino.Tycoon.SurroundingShapes;

namespace Casino.Tycoon
{
    static class SurroundingModels
    {
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        /// Küçük yük konteyneri: oluklu yanlar, iki kanatlı kapı.
        internal static void Container(MeshKit k, Vector3 at, float yaw, Pal p)
        {
            const float l = 2.45f, h = 1, w = 1.05f;
            k.Push(at, yaw);
            k.Box(V(0, h / 2, 0), V(l - .06f, h - .04f, w - .06f), p, 0);
            foreach (float y in new[] { .04f, h - .04f }) foreach (float z in new[] { -w / 2 + .03f, w / 2 - .03f }) k.Box(V(0, y, z), V(l, .08f, .08f), p, 0);
            foreach (float x in new[] { -l / 2 + .04f, l / 2 - .04f }) foreach (float z in new[] { -w / 2 + .04f, w / 2 - .04f }) k.Box(V(x, h / 2, z), V(.09f, h, .09f), p, 0);
            for (int i = 0; i < 7; i++) k.Box(V((i - 3) * .32f, h / 2 + .045f, 0), V(.12f, h - .075f, w - .01f), p, 0);
            foreach (float z in new[] { -.2f, .2f }) { k.Box(V(l / 2 - .02f, h / 2, z), V(.03f, h - .2f, .36f), p, 0); k.Box(V(l / 2 + .01f, h / 2, z * .45f), V(.03f, h - .24f, .03f), Pal.LightGray, 0); }
            k.Pop();
        }

        internal static void Pier(MeshKit k, float x, float z, float yaw, float length)
        {
            k.Push(V(x, 0, z), yaw);
            for (float p = .2f; p < length; p += .4f) k.Box(V(0, -.09f, p), V(1.7f, .07f, .36f), (int)(p / .4f) % 3 == 0 ? Pal.WoodMid : Pal.WoodLight, 0);
            foreach (float e in new[] { -.72f, .72f })
            {
                k.Box(V(e, -.18f, length / 2), V(.12f, .12f, length), Pal.WoodDark, 0);
                for (float p = .9f; p <= length; p += 1.5f)
                {
                    k.Push(V(e * 1.18f, 0, p));
                    k.Lathe(new Vector2[] { new(.1f, -1.1f), new(.1f, .06f), new(.125f, .07f), new(.125f, .16f), new(.1f, .17f), new(.1f, .25f), new(0, .25f) },
                        6, (i, _) => i == 2 ? Pal.Charcoal : Pal.WoodDark);
                    k.Pop();
                }
                Ring(k, V(e * 1.25f, -.3f, length - .8f), .2f, Pal.Black, 90);
                k.Box(V(e * .32f, -.34f, length + .04f), V(.05f, 1.1f, .06f), Pal.Steel, 0);
            }
            for (int i = 0; i < 4; i++) k.Box(V(0, -.16f - i * .2f, length + .04f), V(.45f, .05f, .05f), Pal.Steel, 0);
            k.Box(V(-.6f, .5f, length - .3f), V(.09f, 1.2f, .09f), Pal.WoodMid, 0);
            Ring(k, V(-.6f, .72f, length - .4f), .28f, Pal.Orange);
            k.Cylinder(V(.6f, -.1f, length - .3f), .06f, 1.45f, Pal.Iron, 6, 0);
            var old = k.S;
            k.S = Sub.Glow;
            k.Box(V(.6f, 1.44f, length - .3f), V(.18f, .22f, .18f), Pal.GlowWarm, 0);
            k.S = old;
            k.Box(V(.6f, 1.58f, length - .3f), V(.26f, .06f, .26f), Pal.Iron, 0);
            k.Pop();
        }

        internal static void Umbrella(MeshKit k, Vector3 at, Pal cloth)
        {
            k.Push(at);
            k.Rod(Vector3.zero, V(0, 1.95f, 0), .03f, Pal.White, 6);
            k.Lathe(new[] { new Vector2(0, 1.72f), new(1.05f, 1.44f), new(1.07f, 1.58f), new(.55f, 1.86f), new(0, 2) }, 16, (_, a) => (int)(a / (Mathf.PI / 4)) % 2 == 0 ? cloth : Pal.White);
            k.Cylinder(V(0, 1.96f, 0), .09f, .11f, cloth, 6, 0);
            k.Pop();
        }
        internal static void Lounger(MeshKit k, Vector3 at, float yaw, Pal cloth)
        {
            k.Push(at, yaw);
            k.Box(V(0, .24f, .2f), V(.55f, .07f, 1.15f), cloth, 0);
            k.Push(V(0, .27f, -.36f), Quaternion.Euler(38, 0, 0));
            k.Box(V(0, 0, -.28f), V(.55f, .07f, .62f), cloth, 0);
            k.Box(V(0, .07f, -.46f), V(.44f, .09f, .2f), Pal.Cream, 0);
            k.Pop();
            foreach (float x in new[] { -.24f, .24f }) foreach (float z in new[] { -.3f, .7f }) k.Box(V(x, .11f, z), V(.05f, .22f, .05f), Pal.WoodWhite, 0);
            k.Pop();
        }
        /// Otelin arka ve yan yüzlerindeki camlar: kamera dönünce buralar görünür (#1202). Her cam tek yüzdür.
        static void Rear(MeshKit k, float w, float d, int floors, float floor)
        {
            foreach (int turn in new[] { 90, 180, 270 })
            {
                float wide = turn == 180 ? w : d, z = -(turn == 180 ? d : w) / 2 - .02f; int n = Mathf.RoundToInt(wide / 2);
                k.Push(V(0, 0, d / 2), turn);
                for (int f = 0; f < floors; f++)
                {
                    float y = 1.45f + f * floor;
                    k.Box(V(0, y + floor / 2 + .1f, z), V(wide, .1f, .1f), Pal.Cream, 0);
                    for (int i = 0; i < n; i++)
                    {
                        float x = (i + .5f) * wide / n - wide / 2; bool lit = (i * 5 + f * 3 + turn) % 7 == 0;
                        var old = k.S;
                        for (int part = 0; part < 2; part++) // çerçeve, cam
                        {
                            float a = part == 0 ? .5f : .4f, b = part == 0 ? .72f : .62f, at = z - part * .015f; var uv = Palette.UV(part == 0 ? Pal.Cream : lit ? Pal.GlowWarm : Pal.FeltBlue);
                            if (part == 1 && lit) k.S = Sub.Glow;
                            k.Raw(new List<Vector3> { V(x - a, y - b, at), V(x - a, y + b, at), V(x + a, y + b, at), V(x + a, y - b, at) }, new List<Vector2> { uv, uv, uv, uv }, new List<int> { 0, 1, 2, 0, 2, 3 }, Vector3.back);
                        }
                        k.S = old;
                    }
                }
                k.Pop();
            }
        }

        /// at: ön yüzünün ortası. Yüzü -z'ye bakar.
        internal static void Hotel(Site s, int wall, MeshKit k, Vector3 at, float yaw, float w, int floors, bool sign)
        {
            const float floor = 2.3f, d = 6; float h = floors * floor + .5f;
            k.Push(at, yaw);
            k.Box(V(0, h / 2, d / 2), V(w, h, d), Pal.WallIvory, 0);
            k.Box(V(0, h + .06f, d / 2), V(w + .4f, .22f, d + .4f), Pal.Cream, 0);
            k.Box(V(0, .14f, -.03f), V(w + .08f, .28f, .1f), Pal.Cream, 0);
            foreach (int e in new[] { -1, 1 }) k.Box(V(e * (w / 2 - .08f), h / 2, -.04f), V(.18f, h, .1f), Pal.Cream, 0);
            Rear(k, w, d, floors, floor);
            int n = Mathf.RoundToInt(w / 2.3f);
            if (sign) HotelFront(k, w, h, w / n);
            for (float x = -w / 2 + .25f; x < w / 2; x += .48f)
                k.Box(V(x, h - .12f, -.1f), V(.19f, .2f, .22f), Pal.Cream, 0);
            for (int f = 0; f < floors; f++)
            {
                float y = .3f + f * floor;
                k.Box(V(0, y + floor - .12f, -.03f), V(w, .1f, .12f), Pal.Cream, 0);
                for (int i = 0; i < n; i++)
                {
                    float x = (i + .5f - n / 2f) * w / n;
                    bool tower = sign && (i == 0 || i == n - 1);
                    if (tower) k.Push(V(0, 0, -.2f));
                    if (f == 0)
                    {
                        k.Box(V(x, 1.29f, -.02f), V(1.85f, 2.12f, .08f), Pal.Cream, 0);
                        Pane(s, wall, k, V(x, 1.29f, -.055f), 1.6f, 1.94f, i % 3 != 0, 0);
                        Arch(k, V(x, 1.46f, -.1f), .8f);
                        k.Box(V(x, 1.29f, -.1f), V(.055f, 1.94f, .05f), Pal.WoodWhite, 0);
                        k.Box(V(x, 1.46f, -.1f), V(1.6f, .06f, .05f), Pal.WoodWhite, 0);
                        if (tower) k.Pop();
                        continue;
                    }
                    if (!tower && (i + 2 * f) % 5 == 0) Awning(k, V(x, y + 2, 0), 1.65f, .88f, Pal.Teal, 0);
                    k.Box(V(x, y + 1, -.025f), V(1.24f, 1.74f, .09f), Pal.Cream, 0);
                    k.Box(V(x, y + 1.88f, -.06f), V(1.34f, .09f, .12f), Pal.Cream, 0);
                    k.Box(V(x, y + .12f, -.065f), V(1.32f, .08f, .13f), Pal.BeigeDark, 0);
                    Pane(s, wall, k, V(x, y + 1, -.055f), 1, 1.5f, (i * 7 + f * 5) % 3 != 0, 0);
                    // ince pencere kayıtları ve iç perdeler
                    k.Box(V(x, y + 1, -.08f), V(.038f, 1.5f, .025f), Pal.WoodWhite, 0);
                    k.Box(V(x, y + 1.32f, -.08f), V(1f, .038f, .025f), Pal.WoodWhite, 0);
                    Pal drape = (i + f) % 2 == 0 ? Pal.WallVelvet : Pal.BeigeDark;
                    foreach (int e in new[] { -1, 1 }) k.Box(V(x + e * .38f, y + 1.02f, -.072f), V(.17f, 1.44f, .02f), drape, 0);

                    k.Box(V(x, y + .06f, -.38f), V(1.7f, .1f, .74f), Pal.White, 0);
                    k.Box(V(x, y + .66f, -.73f), V(1.7f, .06f, .05f), Pal.Gold, 0);
                    for (int r = 0; r < 5; r++) k.Box(V(x + (r - 2) * .4f, y + .36f, -.73f), V(.035f, .56f, .035f), Pal.White, 0);
                    foreach (int e in new[] { -1, 1 })
                    {
                        k.Box(V(x + e * .83f, y + .66f, -.38f), V(.05f, .06f, .74f), Pal.Gold, 0);
                        k.Box(V(x + e * .83f, y + .36f, -.38f), V(.035f, .56f, .035f), Pal.White, 0);
                    }
                    if (tower) k.Pop();
                }
            }
            // çatı parapeti, koyu kaplama ve havalandırma üniteleri
            foreach (float pz in new[] { .11f, d - .11f }) k.Box(V(0, h + .26f, pz), V(w + .16f, .24f, .22f), Pal.Cream, 0);
            foreach (int e in new[] { -1, 1 }) k.Box(V(e * (w / 2 - .03f), h + .26f, d / 2), V(.22f, .24f, d - .22f), Pal.Cream, 0);
            k.Box(V(0, h + .16f, d / 2), V(w - .32f, .04f, d - .32f), Pal.PlasterDark, 0);
            RooftopHvac(k, V(w * .24f, h + .18f, 3.6f), 1.45f, .76f, 1.15f);
            RooftopHvac(k, V(w * .06f, h + .18f, 4.1f), 1.05f, .58f, .9f);
            if (w >= 14f)
            {
                k.Box(V(-w * .32f, h + .8f, 3.7f), V(2.4f, 1.25f, 2f), Pal.WallIvory, 0);
                k.Box(V(-w * .32f, h + 1.46f, 3.7f), V(2.58f, .1f, 2.18f), Pal.Cream, 0);
                k.Box(V(-w * .32f, h + .68f, 2.69f), V(.74f, 1f, .04f), Pal.SteelDark, 0);
            }
            if (w >= 18f) RooftopHvac(k, V(-w * .14f, h + .18f, 3.9f), 1.2f, .64f, .95f);
            if (sign)
            {
                var old = k.S; k.S = Sub.Glow;
                Shapes.HotelLetters(k, V(0, h + .5f, .4f), 1.5f, .07f);
                k.S = old;
                for (int i = -3; i <= 3; i++) k.Rod(V(i * 1.1f, h, .5f), V(i * 1.1f, h + 2.1f, .5f), .04f, Pal.SteelDark, 6);
                foreach (float y in new[] { .45f, 2.1f }) k.Rod(V(-3.6f, h + y, .5f), V(3.6f, h + y, .5f), .04f, Pal.SteelDark, 6);
                foreach (float lx in new[] { -2.8f, -.95f, .95f, 2.8f })
                {
                    k.Box(V(lx, h + .42f, .16f), V(.28f, .14f, .2f), Pal.SteelDark, 0);
                    k.S = Sub.Glow;
                    k.Box(V(lx, h + .49f, .2f), V(.2f, .04f, .12f), Pal.GlowWarm, 0);
                    k.S = old;
                }
            }
            k.Pop();
        }

        /// Otel çatısındaki havalandırma/klima ünitesi.
        static void RooftopHvac(MeshKit k, Vector3 at, float w, float h, float d)
        {
            k.Box(at + V(0, h / 2, 0), V(w, h, d), Pal.LightGray, 0);
            k.Box(at + V(0, h + .03f, 0), V(w + .06f, .06f, d + .06f), Pal.Steel, 0);
            k.Box(at + V(0, h * .52f, -d / 2 - .01f), V(w * .74f, h * .56f, .03f), Pal.Charcoal, 0);
            k.Cylinder(at + V(w * .18f, h + .06f, 0), Mathf.Min(w, d) * .22f, .14f, Pal.SteelDark, 8, 0);
        }


        static void Ring(MeshKit k, Vector3 at, float r, Pal p, float yaw = 0)
        {
            k.Push(at, Quaternion.Euler(90, yaw, 0));
            k.Lathe(new Vector2[] { new(r * .6f, -r * .2f), new(r, -r * .2f), new(r, r * .2f), new(r * .6f, r * .2f), new(r * .6f, -r * .2f) },
                12, (_, a) => p == Pal.Orange && Mathf.Cos(4 * a) > .4f ? Pal.White : p);
            k.Pop();
        }

        // Makara, lastikler, kasalar ve kürekler gövde modelinde.
        internal static void Rig(MeshKit k, float length, bool cabin, int rig, Pal trim)
        {
            k.Push(Vector3.zero, 0, length / (cabin ? 4.4f : 2.6f));
            if (cabin)
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    var tip = V(e * (1.65f - rig * .19f), 1.25f + rig * .23f, -1.2f);
                    k.Rod(V(e * .76f, .49f, -.9f), tip, .035f, Pal.WoodMid, 5);
                    k.Rod(V(0, 2.36f, -.92f), tip, .012f, Pal.Charcoal, 3);
                    k.Rod(tip, tip + Vector3.down * .34f, .012f, Pal.Iron, 3);
                    k.Ellipsoid(tip + Vector3.down * .36f, Vector3.one * .09f, Pal.Orange, 6, 4);
                }
                for (int i = 0; i <= rig; i++)
                    k.Ellipsoid(V((i - rig * .5f) * .24f, .55f, .6f), Vector3.one * .13f, i % 2 == 0 ? Pal.Orange : trim, 7, 4);
            }
            else if (rig < 0)
            {
                k.Cylinder(V(0, .1f, .13f), .028f, 2.36f, Pal.WoodMid, 6, 0);
                k.Push(V(0, 0, .13f), Quaternion.Euler(0, 0, 90));
                k.Slab(new Vector2[] { new(.52f, -1.15f), new(2.38f, -.04f), new(.58f, -.04f) }, -.01f, .01f, Pal.Cream, 0);
                k.Slab(new Vector2[] { new(.6f, .05f), new(2.16f, .05f), new(.5f, 1) }, -.01f, .01f, trim, 0);
                k.Pop();
            }
            else
            {
                k.Box(V(0, .16f, -1.37f), V(.12f, .54f, .14f), Pal.Iron, 0);
                k.Box(V(0, .45f, -1.35f), V(.26f, .22f, .31f), Pal.Charcoal, 0);
                k.Box(V(0, .49f, -1.35f), V(.27f, .04f, .32f), Pal.Red, 0);
            }
            k.Pop();
        }

        // İlk şemsiye soldan 7,1 m batıda, palmiyeler kumun deniz tarafında.
        internal static void Beach(MeshKit k, float left, float sand)
        {
            k.Push(V(left - 11, -.12f, sand - 2));
            for (int e = -1; e <= 1; e += 2)
            {
                for (int j = -1; j <= 1; j += 2) k.Box(V(e * .65f, 1.24f, j * .55f), V(.09f, 2.48f, .09f), Pal.WoodWhite, 0);
                k.Rod(V(e * .28f, 0, -1.15f), V(e * .28f, 1.4f, -.68f), .04f, Pal.WoodMid, 4);
            }
            for (int i = 1; i <= 5; i++) k.Box(V(0, i * .25f, -1.15f + i * .084f), V(.58f, .06f, .1f), Pal.WoodMid, 0);
            k.Box(V(0, 1.36f, 0), V(1.6f, .12f, 1.4f), Pal.WoodWhite, 0);
            k.Box(V(0, 1.66f, .16f), V(1.4f, .54f, .98f), Pal.RedDark, 0);
            k.Box(V(0, 2.53f, 0), V(1.85f, .12f, 1.65f), Pal.White, 0);
            Ring(k, V(0, 1.67f, -.4f), .25f, Pal.Orange);
            k.Pop();

            k.Push(V(left - 16, -.12f, sand - 2));
            k.Box(V(0, .5f, 0), V(2.4f, 1, 1.3f), Pal.Teal, 0);
            k.Box(V(0, 1.04f, 0), V(2.55f, .09f, 1.55f), Pal.WoodLight, 0);
            k.Box(V(0, 1.67f, -.58f), V(2.4f, 1.24f, .14f), Pal.WoodWhite, 0);
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * 1.14f, 1.65f, .55f), V(.09f, 1.3f, .09f), Pal.White, 0);
            for (int i = 0; i < 5; i++) k.Cylinder(V(i * .25f - .5f, 1.09f, .35f), .08f, .28f, i % 2 == 0 ? Pal.Orange : Pal.Red, 5, 0);
            k.Box(V(0, 2.32f, 0), V(2.7f, .14f, 1.6f), Pal.Teal, 0);
            k.Push(V(0, 2.35f, .76f), 180);
            Awning(k, Vector3.zero, 2.7f, .55f, Pal.Teal, 0);
            k.Pop();
            k.Pop();
        }

        // Kesiti x-y düzleminde çizip bina boyunca uzatır.
        static void Roof(MeshKit k, Vector3 at, float d, Pal p, params Vector2[] outline)
        {
            k.Push(at, Quaternion.Euler(-90, 0, 0));
            k.Slab(outline, -d / 2, d / 2, p, 0);
            k.Pop();
        }

        internal static void Warehouse(Site s, int wall, Vector3 at, float yaw, float w, float d, float h, Pal brick, int seed)
        {
            // çatı metal renkli değil: güneşi alan açıda bembeyaz parlıyordu (#1170). Gri de değil: puslu havada denizle aynı renge düşüyordu (#1239)
            const Pal tile = Pal.Brick, seam = Pal.BrickDark;
            var k = s.tall[wall];
            k.Push(at, yaw);
            k.Box(V(0, h / 2, 0), V(w, h, d), brick, 0);
            float z = -d / 2, rise = w * .24f;
            int style = seed % 3;
            if (style == 2)
            {
                for (int i = -1; i <= 1; i++)
                {
                    float x = i * w / 3, a = w / 6;
                    Roof(k, V(x, h, 0), d, brick, new(-a, 0), new(a, rise), new(a, 0));
                    Roof(k, V(x, h, 0), d + .24f, tile, new(-a, 0), new(a, rise), new(a, rise + .1f), new(-a, .1f));
                    k.Box(V(x + a, h + rise + .1f, 0), V(.2f, .12f, d + .3f), seam, 0);
                    foreach (float c in new[] { -.25f, .25f }) k.Cylinder(V(x - a * .3f, h + rise * .3f, c * d), .15f, .62f, Pal.SteelDark, 8, 0); // havalandırma
                }
            }
            else
            {
                Gable(k, w, h, rise, z, brick);
                Gable(k, w, h, rise, -z, brick);
                for (int e = -1; e <= 1; e += 2)
                {
                    k.Push(V(e * w / 4, h + rise / 2, 0), Quaternion.Euler(0, 0, -e * Mathf.Atan2(rise, w / 2) * Mathf.Rad2Deg));
                    float run = Mathf.Sqrt(w * w / 4 + rise * rise) + .2f;
                    k.Box(V(0, .05f, 0), V(run, .12f, d + .34f), tile, 0);
                    for (int i = -3; i <= 3; i++) k.Box(V(0, .13f, i * .76f), V(run, .05f, .05f), seam, 0);
                    foreach (float c in new[] { -.25f, .25f }) // tepe camları
                    {
                        k.Box(V(e * .1f, .13f, c * d), V(run * .42f, .16f, 1.02f), Pal.Cream, 0);
                        k.Box(V(e * .1f, .15f, c * d), V(run * .42f - .16f, .16f, .84f), Pal.Navy, 0);
                    }
                    k.Pop();
                    if (style == 1) k.Cylinder(V(e * .82f, h + rise - .5f, .8f), .22f, 1.5f, Pal.BrickDark, 8, 0);
                }
                if (style == 1) k.Box(V(0, h + rise + .1f, 0), V(.5f, .16f, d + .4f), seam, 0); // mahya
                if (style == 0)
                {
                    foreach (float c in new[] { -.4f, .4f }) k.Cylinder(V(w * .3f, h + rise * .3f, c * d), .2f, 1.5f, Pal.PlasterDark, 8, 0);
                    k.Box(V(0, h + rise, 0), V(1.15f, .84f, d * .7f), Pal.SteelDark, 0);
                    Roof(k, V(0, h + rise + .4f, 0), d * .75f, seam, new(-.8f, 0), new(0, .34f), new(.8f, 0));
                }
            }
            k.Push(V(0, 0, z));
            k.Box(V(0, .21f, 0), V(w, .42f, .2f), Pal.PlasterDark, 0);
            k.Push(V(0, .13f, -.46f), Quaternion.Euler(-12, 0, 0));
            k.Box(Vector3.zero, V(2.75f, .12f, .92f), Pal.Curb, 0);
            k.Pop();
            k.Box(V(0, 1.23f, -.02f), V(2.34f, 2.45f, .08f), Pal.WoodDark, 0);
            k.Box(V(0, 2.56f, -.14f), V(3.3f, .09f, .1f), Pal.Iron, 0);
            k.Box(V(0, 2.7f, -.38f), V(3.1f, .1f, .76f), Pal.SteelDark, 0);
            for (int e = -1; e <= 1; e += 2)
            {
                float x = e * (w / 4 + .5f);
                k.Box(V(e * (w / 2 - .14f), h / 2, 0), V(.25f, h, .32f), Pal.Brick, 0);
                k.Box(V(e * 1.24f, h / 2, 0), V(.14f, h, .24f), Pal.BrickDark, 0);
                k.Box(V(e * .57f, 1.38f, -.08f), V(1.1f, 2.24f, .15f), Pal.GreenDark, 0);
                k.Push(V(e * .57f, 1.38f, -.18f), Quaternion.Euler(0, 0, e * 24));
                k.Box(Vector3.zero, V(.1f, 2.36f, .06f), Pal.WoodMid, 0);
                k.Pop();
                float width = Mathf.Min(.95f, w / 2 - 1.65f);
                Pane(s, wall, k, V(x, 1.94f, -.03f), width, .76f, e < 0, 0);
                k.Box(V(x, 1.94f, -.07f), V(width, .055f, .06f), Pal.Cream, 0);
                k.Box(V(x, 1.94f, -.07f), V(.05f, .76f, .06f), Pal.Cream, 0);
                k.Box(V(e * w / 2, h - .06f, d / 2), V(.18f, .15f, d + .4f), Pal.SteelDark, 0);
            }
            k.Pop();
            k.Box(V(w / 2 - .04f, h / 2, z - .16f), V(.13f, h, .14f), Pal.SteelDark, 0);
            float eye = h + rise * (style == 2 ? .28f : .53f);
            Pane(s, wall, k, V(0, eye, z - .03f), .46f, .46f, false, 0);
            Ring(k, V(0, eye, z - .07f), .34f, Pal.Cream);
            k.Box(V(0, h - .06f, z - .47f), V(.14f, .15f, .94f), Pal.WoodDark, 0);
            Ring(k, V(0, h - .24f, z - .85f), .12f, Pal.Iron, 90);
            k.Tube(new[] { V(0, h - .31f, z - .86f), V(0, 2.46f, z - .95f), V(.1f, 2.4f, z - .95f), V(.16f, 2.5f, z - .95f) }, .022f, Pal.Iron, 4);
            k.Pop();
        }

        internal static int Variant(int index) => index % 5;

        internal static void House(Site s, int wall, MeshKit k, Vector3 at, float w, float d, int floors,
            Pal paint, Pal cloth, System.Random dice, int index, bool fishing)
        {
            int style = Variant(index);
            float h = 2.4f + floors * 2.1f;
            k.Push(at);
            // Kapı girintisi için zemin katın ön şeridini ikiye ayır.
            k.Box(V(0, h / 2, .12f), V(w, h, d - .24f), paint, 0);
            k.Push(V(0, 0, -d / 2));
            k.Box(V(-.56f, 1.05f, .12f), V(w - 1.12f, 2.1f, .24f), paint, 0);
            k.Box(V(w / 2 - .09f, 1.05f, .12f), V(.18f, 2.1f, .24f), paint, 0);
            k.Box(V(0, (h + 2.1f) / 2, .12f), V(w, h - 2.1f, .24f), paint, 0);
            k.Box(V(w / 2 - .65f, 1, .21f), V(.9f, 2, .08f), Pal.WoodDark, 0);
            k.Box(V(w / 2 - .65f, .07f, 0), V(1, .14f, .54f), Pal.Curb, 0);
            Pane(s, wall, k, V(-.52f, 1.14f, -.03f), w - 1.6f, 1.52f, dice.Next(4) > 0, 0);
            k.Box(V(-.52f, .4f, -.12f), V(w - 1.45f, .1f, .3f), Pal.WoodMid, 0);
            for (int i = -1; i <= 1; i++)
            {
                float height = i == 0 ? .44f : .29f;
                k.Box(V(-.52f + i * .39f, .45f + height / 2, -.14f), V(.26f, height, .16f), i == 0 ? cloth : Pal.Orange, 0);
            }
            k.Box(V(0, 2.51f, -.06f), V(w - .12f, .5f, .15f), Pal.WoodDark, 0);
            Emblem(k, fishing ? 2 : style);
            if (index % 3 == 0) Awning(k, V(0, 2.27f, 0), w - .25f, .92f, cloth, 0);
            else if (index % 3 == 1) k.Box(V(0, 2.18f, -.43f), V(w - .25f, .15f, .86f), cloth, 0);
            else
            {
                k.Push(V(0, 1.91f, 0), Quaternion.Euler(0, 0, 90));
                k.Slab(new Vector2[] { new(0, 0), new(.36f, 0), new(.31f, -.41f), new(.18f, -.7f), new(0, -.82f) }, -w / 2 + .12f, w / 2 - .12f, cloth, 0);
                k.Pop();
            }
            k.Box(V(-w / 2 + .34f, .2f, -.35f), V(.45f, .4f, .46f), Pal.WoodMid, 0);
            if (fishing)
            {
                for (int i = -2; i <= 2; i++)
                {
                    k.Rod(V(-.5f + i * .23f, 1.9f, -.08f), V(-.25f + i * .23f, 1.23f, -.1f), .014f, Pal.Teal, 3);
                    k.Rod(V(-.5f + i * .23f, 1.9f, -.08f), V(-.75f + i * .23f, 1.23f, -.1f), .014f, Pal.Teal, 3);
                }
            }

            int n = Mathf.Max(2, Mathf.RoundToInt(w / 1.35f));
            if (style == 3)
            {
                k.Box(V(0, 3.69f, -.28f), V(w - .82f, 1.68f, .56f), Pal.WoodMid, 0);
                k.Box(V(0, 4.55f, -.32f), V(w - .76f, .12f, .66f), Pal.WoodDark, 0);
                for (int e = -1; e <= 1; e += 2)
                    k.Rod(V(e * .24f * w, 2.62f, 0), V(e * .24f * w, 2.88f, -.52f), .065f, Pal.WoodDark, 4);
            }
            for (int f = 0; f < floors; f++)
                for (int i = 0; i < n; i++)
                {
                    float x = (i / (n - 1f) - .5f) * (w - 1.76f);
                    k.Push(V(x, 3.65f + f * 2.1f, style == 3 && f == 0 ? -.56f : 0));
                    k.Box(V(0, 0, -.02f), V(.69f, 1.22f, .06f), Pal.Cream, 0);
                    Pane(s, wall, k, V(0, 0, -.04f), .56f, 1.04f, dice.Next(3) == 0, 0);
                    k.Box(V(0, -.63f, -.07f), V(.76f, .08f, .17f), Pal.Cream, 0);
                    if (style == 1 && (i == 0 || i == n - 1))
                    {
                        float side = i == 0 ? -.413f : .413f;
                        k.Box(V(side, 0, -.06f), V(.12f, 1.09f, .09f), Pal.GreenDark, 0);
                        if (w > 3.78f) k.Box(V(-side, 0, -.06f), V(.12f, 1.09f, .09f), Pal.GreenDark, 0);
                    }
                    if (style == 2) Arch(k, V(0, .24f, -.07f), .28f);
                    if (style == 4 || style == 3)
                    {
                        k.Box(V(0, -.49f, -.15f), V(.66f, .19f, .21f), Pal.Brick, 0);
                        k.Box(V(0, -.37f, -.15f), V(.59f, .1f, .16f), Pal.Leaf, 0);
                        k.Box(V(.12f, -.29f, -.15f), V(.17f, .09f, .12f), cloth, 0);
                    }
                    k.Pop();
                }
            if (style == 0)
            {
                k.Box(V(0, 2.98f, -.27f), V(w - .8f, .12f, .56f), Pal.Cream, 0);
                Rail(k, w - .88f, 3.05f, -.51f);
            }
            k.Pop();
            dice.Next(2); // Eski çatının çekilişi sonraki dükkânın enini belirler.
            k.Box(V(0, h + .04f, 0), V(w, .12f, d + .12f), Pal.Cream, 0);
            if (style == 0)
            {
                Rail(k, w - .14f, h + .09f, -d / 2);
                k.Cylinder(V(w * .2f, h + .09f, .35f), .54f, 1.04f, Pal.SteelDark, 10, 0);
                k.Cylinder(V(w * .2f, h + 1.13f, .35f), .59f, .09f, Pal.Zinc, 10, 0);
            }
            else if (style == 1)
                Roof(k, V(0, h + .1f, 0), d + .22f, Pal.BrickDark, new(-w / 2, 0), new(0, 1.36f), new(w / 2, 0));
            else if (style == 2)
                for (int j = 0; j < 3; j++) k.Box(V(0, h + .27f + j * .35f, -d / 2 + .12f), V(w * (1 - j * .32f), .36f, .32f), paint, 0);
            else if (style == 4)
            {
                k.Push(V(0, h + .1f, 0), 90);
                Roof(k, Vector3.zero, w, Pal.SteelDark, new(-d / 2, 0), new(-d / 2 + .6f, 1.22f), new(d / 2 - .6f, 1.22f), new(d / 2, 0));
                k.Pop();
                for (int e = -1; e <= 1; e += 2)
                {
                    k.Box(V(e * .8f, h + .48f, -d / 2 + .3f), V(.7f, .77f, .7f), Pal.Cream, 0);
                    Pane(s, wall, k, V(e * .8f, h + .48f, -d / 2 - .065f), .46f, .5f, false, 0);
                    k.Box(V(e * .8f, h + .89f, -d / 2 + .26f), V(.82f, .08f, .83f), Pal.Iron, 0);
                }
            }
            k.Pop();
        }

        static void Rail(MeshKit k, float width, float y, float z)
        {
            k.Box(V(0, y + .55f, z), V(width, .06f, .06f), Pal.Iron, 0);
            for (int i = -4; i <= 4; i++) k.Box(V(i * width / 8, y + .27f, z), V(.04f, .56f, .04f), Pal.Iron, 0);
        }

        static void Arch(MeshKit k, Vector3 at, float r)
        {
            k.Push(at);
            for (int e = -1; e <= 1; e += 2)
            {
                var mid = new Vector2(e * r * .71f, r * .71f);
                Roof(k, Vector3.zero, .07f, Pal.Cream, new(0, r), new(e*r, r), mid);
                Roof(k, Vector3.zero, .07f, Pal.Cream, mid, new(e*r, r), new(e*r, 0));
            }
            k.Pop();
        }

        static void Emblem(MeshKit k, int style)
        {
            k.Push(V(0, 2.51f, -.16f));
            if (style == 0 || style == 2)
            {
                k.Ellipsoid(Vector3.zero, V(.32f, .14f, .045f), Pal.Cream, 8, 4);
                if (style == 2) Roof(k, Vector3.zero, .06f, Pal.Cream, new(.2f, 0), new(.44f, .16f), new(.44f, -.16f));
                else for (int i = -1; i <= 1; i++) k.Rod(V(i * .12f, .1f, -.04f), V(i * .12f + .06f, 0, -.04f), .018f, Pal.WoodMid, 3);
            }
            else if (style == 4)
            {
                Ring(k, V(.17f, 0, 0), .1f, Pal.Cream);
                k.Box(Vector3.zero, V(.34f, .24f, .06f), Pal.Cream, 0);
                k.Box(V(0, -.15f, 0), V(.51f, .04f, .06f), Pal.Cream, 0);
            }
            else
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    Ring(k, style == 1 ? V(-.2f, e * .1f, 0) : V(e * .17f, 0, 0), style == 1 ? .09f : .13f, Pal.Cream);
                    if (style == 1) k.Rod(V(-.14f, e * .08f, 0), V(.31f, -e * .16f, 0), .027f, Pal.Cream, 4);
                }
                if (style == 3) k.Box(Vector3.zero, V(.14f, .045f, .05f), Pal.Cream, 0);
            }
            k.Pop();
        }


        internal static void Stall(MeshKit k, Vector3 at, float yaw, Pal cloth, int seed)
        {
            k.Push(at, yaw);
            k.Box(V(0, .42f, 0), V(2.2f, .84f, .9f), Pal.WoodMid, 0);
            k.Box(V(0, .86f, 0), V(2.35f, .07f, 1.05f), Pal.WoodLight, 0);
            for (int e = -1; e <= 1; e += 2)
            {
                k.Box(V(e * 1.1f, 1.2f, .5f), V(.07f, 2.4f, .07f), Pal.WoodDark, 0);
                k.Box(V(e * 1.1f, 1, -.55f), V(.07f, 2, .07f), Pal.WoodDark, 0);
            }
            Awning(k, V(0, 2.41f, .6f), 2.5f, 1.45f, cloth, 0);
            for (int i = -3; i <= 3; i++)
                k.Ellipsoid(V(i * .35f, 1.81f, -.72f), V(.19f, .13f, .04f), i % 2 == 0 ? cloth : Pal.White, 6, 3);
            k.Box(V(0, 2.34f, .5f), V(2.3f, .07f, .07f), Pal.WoodMid, 0);
            k.Rod(V(-.66f, 2.34f, .5f), V(-.66f, 1.74f, .5f), .02f, Pal.Iron, 4);
            k.Ellipsoid(V(-.66f, 1.59f, .5f), V(.16f, .24f, .15f), Pal.Beige, 6, 4);
            k.Rod(V(.51f, 2.34f, .5f), V(.51f, 1.78f, .5f), .02f, Pal.Iron, 4);
            k.Tube(new[] { V(.28f, 1.49f, .5f), V(.51f, 1.78f, .5f), V(.74f, 1.49f, .5f) }, .014f, Pal.Iron, 3);
            k.Cylinder(V(.51f, 1.45f, .5f), .24f, .05f, Pal.GoldDark, 8, 0);
            k.Push(V(0, .98f, -.1f), Quaternion.Euler(-14, 0, 0));
            for (int i = -1; i <= 1; i++)
            {
                float x = i * .7f;
                k.Box(V(x, 0, 0), V(.68f, .09f, .72f), Pal.WoodMid, 0);
                k.Box(V(x, .07f, -.34f), V(.68f, .14f, .05f), Pal.WoodLight, 0);
                for (int e = -1; e <= 1; e += 2) k.Box(V(x + e * .31f, .07f, 0), V(.05f, .14f, .68f), Pal.WoodLight, 0);
                Pal p = i == -1 ? Pal.Red : i == 0 ? Pal.Orange : Pal.Leaf;
                for (int j = -1; j <= 1; j++)
                {
                    float u = x + j * .18f;
                    if (seed % 3 == 0)
                        for (int a = -1; a <= 1; a++) k.Ellipsoid(V(u, .15f, a * .19f), Vector3.one * .095f, p, 5, 3);
                    else if (seed % 3 == 1)
                    {
                        k.Ellipsoid(V(u, .12f, 0), V(.075f, .068f, .23f), Pal.Steel, 6, 4);
                        k.Slab(new Vector2[] { new(u, .15f), new(u - .08f, .29f), new(u + .08f, .29f) }, .1f, .14f, Pal.Navy, 0);
                    }
                    else k.Rod(V(u, .15f, -.3f), V(u, .15f, .33f), .087f, j == 0 ? cloth : p, 7);
                }
            }
            k.Pop();
            k.Pop();
        }

        static void HotelFront(MeshKit k, float w, float h, float bay)
        {
            for (int i = 0; i < 3; i++)
                k.Box(V(0, .05f + i * .1f, -.38f + i * .055f), V(3.85f - i * .19f, .1f, .76f - i * .11f), Pal.Cream, 0);
            k.Box(V(0, 2.39f, -.37f), V(4, .21f, .74f), Pal.WallIvory, 0);
            k.Box(V(0, 2.52f, -.37f), V(4.1f, .06f, .76f), Pal.GoldDark, 0);
            for (int e = -1; e <= 1; e += 2)
            {
                k.Cylinder(V(e * 1.54f, .3f, -.43f), .13f, 2, Pal.White, 8, 0);
                k.Box(V(e * 1.54f, 2.22f, -.43f), V(.36f, .17f, .36f), Pal.Cream, 0);
                float x = e * (w - bay) / 2;
                k.Box(V(x, h / 2 + .32f, .98f), V(bay, h + .64f, 2.36f), Pal.WallCream, 0);
                k.Box(V(x, h + .65f, 1), V(bay + .12f, .16f, 2.6f), Pal.Cream, 0);
                k.Push(V(x, h + .73f, 1), 45);
                k.Lathe(new Vector2[] { new(1.74f, 0), new(0, 1.32f) }, 4, Pal.Teal, 1, 1, 0);
                k.Pop();
                float pole = e * w * .26f;
                k.Cylinder(V(pole, h, .72f), .04f, 2.5f, Pal.Iron, 6, 0);
                k.Box(V(pole + .46f, h + 2.14f, .72f), V(.92f, .57f, .04f), e < 0 ? Pal.RedDark : Pal.Teal, 0);
            }
        }
    }
}
