using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Haritanın resmi: deniz, kıyı, sokaklar, bloklar ve binalar. Yalnız çizer, oyunun durumunu bilmez.
    /// Yerler harita ızgarasındadır: u sağ aşağı, v sol aşağı, z yukarı. Burnun ucu (0, 0), kara eksi tarafta kalır.
    public static class CityDrawing
    {
        /// Resmin asıl ölçüsü. Kenarlarda daha fazlası çizilir ki başka oranlı ekranlarda boşluk kalmasın.
        public const float Width = 1920, Height = 1080;
        /// Bir ızgara adımının ekrandaki yarı genişliği.
        const float Unit = 28;
        static readonly Vector2 Tip = new(800, 1000);

        /// Izgaradaki yerin resimdeki yeri.
        public static Vector2 At(float u, float v, float z = 0) => new(Tip.x + (u - v) * Unit, Tip.y + (u + v) * Unit / 2 - z * Unit);

        // ---------- renkler: soğuk mavi ve gri ----------
        struct Tint { public Color top, left, right; }
        static Color Hex(int c, float a = 1) => new((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, a);
        static Tint T(int top, int left, int right) => new() { top = Hex(top), left = Hex(left), right = Hex(right) };

        static readonly Color Sea = Hex(0x2F4B63), Shallow = Hex(0x3B5B75), Foam = Hex(0x9DB8CB, .55f), Haze = Hex(0x8597A8);
        static readonly Color Street = Hex(0x6F8193), StreetLine = Hex(0xB9C6D1, .5f), Shade = Hex(0x1E3040, .26f), Sand = Hex(0xCFD2CC), Wood = Hex(0x8A8F93);
        static readonly Color Leaf = Hex(0x587C80), LeafLight = Hex(0x6E9494), Grass = Hex(0x7E9C9B), Pool = Hex(0x7DB6CC);
        /// Her mahallenin zemini ve binaları başka: liman koyu çelik, çarşı orta gri, sahil açık.
        static readonly Color HarborGround = Hex(0x5E7285), MarketGround = Hex(0x93A1AE), CoastGround = Hex(0xAFC0CC), OutskirtGround = Hex(0x8393A2);
        static readonly Tint[] HarborTints = { T(0x71879B, 0x4C6277, 0x3D5266), T(0x7E8E9C, 0x596B7B, 0x485968), T(0x64809A, 0x435E77, 0x365066) };
        static readonly Tint[] MarketTints = { T(0xB9C3CD, 0x8D9BA9, 0x748494), T(0xA6B4C2, 0x7D8FA1, 0x67798C), T(0xC6C8CB, 0x9A9EA5, 0x80868F), T(0x95A8BB, 0x6F859A, 0x5A7086) };
        static readonly Tint[] CoastTints = { T(0xF1F5F7, 0xC5D3DD, 0xA3B6C4), T(0xE3EBF0, 0xB4C7D4, 0x93AABA), T(0xE4E8EB, 0xBFC7CD, 0x9EA9B2) };
        static readonly Tint[] OutskirtTints = { T(0xA3B0BC, 0x82919F, 0x708090), T(0x97A6B4, 0x778897, 0x677888) };
        static readonly Tint[] Crates = { T(0x7F9DB8, 0x587995, 0x476681), T(0x9AA7B2, 0x73828F, 0x5F6E7B), T(0xA88F8C, 0x826A69, 0x6C5756), T(0x5F7C86, 0x43606A, 0x365059) };

        // ---------- ölçüler ----------
        const float Shore = 3.4f, Block = 4, Gap = .8f, Step = Block + Gap, Avenue = 1.7f;
        /// Kıyı bloklarının bittiği, çarşının başladığı çizgi.
        const float Inner = -(Shore + 3 * Step - Gap + Avenue);
        const float MarketBlock = 3.3f, MarketStep = 3.95f;

        /// Sahilin kıvrımı: kumun denize değdiği yer.
        static float Beach(float v) => .55f * Mathf.Sin(v * .32f) + .35f * Mathf.Sin(v * .83f + 1) - .1f;

        // ---------- çizim parçaları ----------
        static void Poly(Painter2D p, Color c, params Vector2[] a)
        {
            p.fillColor = c;
            p.BeginPath();
            p.MoveTo(a[0]);
            for (int i = 1; i < a.Length; i++) p.LineTo(a[i]);
            p.ClosePath();
            p.Fill();
        }

        static void Line(Painter2D p, Color c, float width, params Vector2[] a)
        {
            p.strokeColor = c;
            p.lineWidth = width;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(a[0]);
            for (int i = 1; i < a.Length; i++) p.LineTo(a[i]);
            p.Stroke();
        }

        static void Dot(Painter2D p, Color c, Vector2 at, float r)
        {
            p.fillColor = c;
            p.BeginPath();
            p.Arc(at, r, 0, 360);
            p.Fill();
        }

        static void Flat(Painter2D p, Color c, float u0, float v0, float u1, float v1, float z = 0) => Poly(p, c, At(u0, v0, z), At(u1, v0, z), At(u1, v1, z), At(u0, v1, z));
        /// Sola bakan yüzde (v en büyük) dikdörtgen.
        static void OnLeft(Painter2D p, Color c, float u0, float u1, float v, float z0, float z1) => Poly(p, c, At(u0, v, z0), At(u1, v, z0), At(u1, v, z1), At(u0, v, z1));
        /// Sağa bakan yüzde (u en büyük) dikdörtgen.
        static void OnRight(Painter2D p, Color c, float u, float v0, float v1, float z0, float z1) => Poly(p, c, At(u, v0, z0), At(u, v1, z0), At(u, v1, z1), At(u, v0, z1));

        static void Box(Painter2D p, Tint t, float u0, float v0, float u1, float v1, float z, float h)
        {
            OnLeft(p, t.left, u0, u1, v1, z, z + h);
            OnRight(p, t.right, u1, v0, v1, z, z + h);
            Flat(p, t.top, u0, v0, u1, v1, z + h);
        }

        static Tint Fade(Tint t, float u, float v)
        {
            float k = Far(u, v);
            return new Tint { top = Color.Lerp(t.top, Haze, k), left = Color.Lerp(t.left, Haze, k), right = Color.Lerp(t.right, Haze, k) };
        }
        /// Uzaklaştıkça şehir pusa karışır.
        static float Far(float u, float v) => .85f * Mathf.InverseLerp(-52, -78, u + v);

        static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);

        // ---------- plan ----------
        enum Kind { Harbor, Market, Coast, Park, Square, Outskirt, Special }
        struct Plot { public float u0, v0, u1, v1; public Kind kind; }

        /// Haritada üstüne tıklanan altı bina. Her biri bir bloğu tek başına kaplar.
        public enum Place { BackRoom, Nightclub, Casino, HarborRival, MarketRival, CoastRival }

        static readonly Dictionary<Place, (float u, float v, float size, float height)> Spots = new()
        {
            [Place.BackRoom] = (-Shore - 2 * Step - Block, -Shore - Block, Block, 1.9f),
            [Place.HarborRival] = (Inner - Step - Block, -Shore - Step - Block, Block, 2.1f),
            [Place.Nightclub] = (Inner - 2 * MarketStep - MarketBlock, Inner - MarketBlock, MarketBlock, 2.4f),
            [Place.MarketRival] = (Inner - MarketBlock, Inner - 2 * MarketStep - MarketBlock, MarketBlock, 2.4f),
            [Place.Casino] = (-Shore - Block, Inner - Block, Block, 5.1f),
            [Place.CoastRival] = (-Shore - Block, -Shore - Step - Block, Block, 4.1f),
        };

        /// Tabelanın ucunun değeceği yer: binanın çatısının üstü.
        public static Vector2 Top(Place at) { var s = Spots[at]; return At(s.u + s.size / 2, s.v + s.size / 2, s.height); }

        /// Haritadaki özel bir binanın son gece ve itibara göre ışık seviyesi (-1 kararmış, 0 olağan, +1 parlak).
        public static float LightOf(Place at, float reputation, float nightScore = 0)
        {
            float rep = Mathf.Clamp((reputation - 50f) / 50f, -1f, 1f);
            return Mathf.Clamp(rep * .45f + Mathf.Clamp(nightScore, -1f, 1f) * .55f, -1f, 1f);
        }

        /// Işık seviyesine göre bina vurgu/karartma rengi. Nötr aralıkta alfa 0 döner.
        public static Color MoodColor(Place at, float mood)
        {
            if (mood > .08f)
            {
                float a = Mathf.InverseLerp(.08f, 1f, mood);
                var baseColor = at switch
                {
                    Place.BackRoom => Lamp,
                    Place.Nightclub => Hex(0xC59CFF),
                    Place.Casino => Hex(0xF5CC60),
                    _ => Hex(0xF0A87A),
                };
                return new Color(baseColor.r, baseColor.g, baseColor.b, a);
            }
            if (mood < -.08f)
            {
                float a = Mathf.InverseLerp(-.08f, -1f, mood) * .6f;
                var dim = Hex(0x0E1824);
                return new Color(dim.r, dim.g, dim.b, a);
            }
            return new Color(0, 0, 0, 0);
        }

        static bool IsSpot(float u, float v)
        {
            foreach (var s in Spots.Values) if (Mathf.Abs(s.u - u) < .1f && Mathf.Abs(s.v - v) < .1f) return true;
            return false;
        }

        /// Arkadan öne sırayla çizilen parçalar.
        struct Part { public float depth; public Vector2 at; public Action<Painter2D> draw; }

        static List<Plot> plots;
        static List<Part> parts;
        static List<(float u0, float v0, float u1, float v1, float h)> shades;
        static System.Random dice;

        static float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        static X Pick<X>(X[] a) => a[dice.Next(a.Length)];
        static void Put(float u, float v, Action<Painter2D> draw) => parts.Add(new Part { depth = u + v, at = At(u, v), draw = draw });

        static void Plan()
        {
            if (plots != null) return;
            plots = new List<Plot>();
            parts = new List<Part>();
            shades = new List<(float, float, float, float, float)>();
            dice = new System.Random(312);

            // burun: solda liman, sağda sahil, ortada park
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    Add(-Shore - i * Step - Block, -Shore - j * Step - Block, Block, Block, i > j ? Kind.Harbor : i < j ? Kind.Coast : Kind.Park);
            // liman sola, sahil sağa uzanır
            for (int i = 0; i < 6; i++)
                for (int j = 0; j < 3; j++)
                {
                    Add(Inner - i * Step - Block, -Shore - j * Step - Block, Block, Block, i < 5 ? Kind.Harbor : Kind.Outskirt);
                    Add(-Shore - j * Step - Block, Inner - i * Step - Block, Block, Block, Kind.Coast);
                }
            // çarşı: daha sık sokak, daha küçük blok
            for (int i = 0; i < 16; i++)
                for (int j = 0; j < 16; j++)
                {
                    float u = Inner - i * MarketStep - MarketBlock, v = Inner - j * MarketStep - MarketBlock;
                    if (u + v < -96 || Mathf.Abs(u - v) > 52) continue;
                    Add(u, v, MarketBlock, MarketBlock, i == 0 && j == 0 ? Kind.Park : i == 1 && j == 1 ? Kind.Square : i < 5 && j < 5 ? Kind.Market : Kind.Outskirt);
                }

            foreach (var b in plots) Fill(b);
            foreach (var s in Spots) Landmark(s.Key, s.Value.u, s.Value.v, s.Value.size);
            Waterfront();
            parts.Sort((a, b) => a.depth.CompareTo(b.depth));
        }

        static void Add(float u, float v, float w, float d, Kind kind) => plots.Add(new Plot { u0 = u, v0 = v, u1 = u + w, v1 = v + d, kind = IsSpot(u, v) ? Kind.Special : kind });

        static void Fill(Plot b)
        {
            switch (b.kind)
            {
                case Kind.Harbor: HarborBlock(b); break;
                case Kind.Market: MarketBlockOf(b, MarketTints, .8f, 2.1f); break;
                case Kind.Outskirt: MarketBlockOf(b, OutskirtTints, .5f, 1.1f); break;
                case Kind.Coast: CoastBlock(b); break;
                case Kind.Park: ParkBlock(b); break;
                case Kind.Square: SquareBlock(b); break;
            }
        }

        static void Building(Tint t, float u0, float v0, float u1, float v1, float h, Action<Painter2D> more = null)
        {
            t = Fade(t, u0, v0);
            shades.Add((u0, v0, u1, v1, h));
            Put((u0 + u1) / 2, (v0 + v1) / 2, p => { Box(p, t, u0, v0, u1, v1, 0, h); more?.Invoke(p); });
        }

        // ---------- mahalleler ----------
        static void HarborBlock(Plot b)
        {
            const float m = .3f;
            if (dice.Next(4) == 0)
            {
                // konteyner sahası
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 4; j++)
                    {
                        float u = b.u0 + m + i * 1.2f, v = b.v0 + m + j * .9f;
                        int high = dice.Next(4);
                        for (int k = 0; k < high; k++) { var t = Fade(Pick(Crates), u, v); int z = k; Put(u + .5f, v + .3f + k * .001f, p => Box(p, t, u, v, u + 1.05f, v + .55f, z * .45f, .45f)); }
                        if (high > 0) shades.Add((u, v, u + 1.05f, v + .55f, high * .45f));
                    }
                return;
            }
            bool along = dice.Next(3) > 0;
            float half = (Block - 3 * m) / 2;
            for (int k = 0; k < 2; k++)
            {
                float a = m + k * (half + m), h = R(.7f, 1.15f);
                if (along) Shed(Pick(HarborTints), b.u0 + m, b.v0 + a, b.u1 - m, b.v0 + a + half, h, true);
                else Shed(Pick(HarborTints), b.u0 + a, b.v0 + m, b.u0 + a + half, b.v1 - m, h, false);
            }
        }

        /// Beşik çatılı uzun depo. along: çatı sırtı u yönünde.
        static void Shed(Tint t, float u0, float v0, float u1, float v1, float h, bool along)
        {
            t = Fade(t, u0, v0);
            float r = .5f, um = (u0 + u1) / 2, vm = (v0 + v1) / 2;
            Color lit = t.top, dim = Mix(t.top, t.right, .55f), door = Mix(t.left, Hex(0x1E2E3D), .5f), rib = Mix(t.top, t.left, .35f);
            shades.Add((u0, v0, u1, v1, h + r));
            Put(um, vm, p =>
            {
                OnLeft(p, t.left, u0, u1, v1, 0, h);
                OnRight(p, t.right, u1, v0, v1, 0, h);
                if (along)
                {
                    Poly(p, dim, At(u0, v0, h), At(u1, v0, h), At(u1, vm, h + r), At(u0, vm, h + r));
                    Poly(p, t.right, At(u1, v0, h), At(u1, v1, h), At(u1, vm, h + r));
                    Poly(p, lit, At(u0, v1, h), At(u1, v1, h), At(u1, vm, h + r), At(u0, vm, h + r));
                    for (float u = u0 + .5f; u < u1 - .2f; u += .5f) Line(p, rib, 1.2f, At(u, v1, h), At(u, vm, h + r));
                    for (float u = u0 + .5f; u < u1 - .5f; u += 1.15f) OnLeft(p, door, u, u + .5f, v1, 0, h * .62f);
                }
                else
                {
                    Poly(p, lit, At(u0, v0, h), At(u0, v1, h), At(um, v1, h + r), At(um, v0, h + r));
                    Poly(p, t.left, At(u0, v1, h), At(u1, v1, h), At(um, v1, h + r));
                    Poly(p, dim, At(u1, v0, h), At(u1, v1, h), At(um, v1, h + r), At(um, v0, h + r));
                    for (float v = v0 + .5f; v < v1 - .2f; v += .5f) Line(p, rib, 1.2f, At(u1, v, h), At(um, v, h + r));
                    OnLeft(p, door, um - .4f, um + .4f, v1, 0, h * .66f);
                }
            });
        }

        static void MarketBlockOf(Plot b, Tint[] tints, float low, float high)
        {
            bool near = Far(b.u0, b.v0) < .5f;
            float u = b.u0 + .12f, end = b.u1 - .12f;
            while (u < end - .3f)
            {
                float w = Mathf.Min(R(1, 1.6f), end - u);
                if (end - u - w < .8f) w = end - u;
                float v = b.v0 + .12f, last = b.v1 - .12f;
                while (v < last - .3f)
                {
                    float d = Mathf.Min(R(1, 1.7f), last - v);
                    if (last - v - d < .8f) d = last - v;
                    House(Pick(tints), u, v, u + w - .08f, v + d - .08f, R(low, high), near);
                    v += d;
                }
                u += w;
            }
        }

        static void House(Tint t, float u0, float v0, float u1, float v1, float h, bool detail)
        {
            var f = Fade(t, u0, v0);
            Color glass = Mix(f.right, Hex(0x2C4257), .5f), trim = Mix(f.top, f.left, .45f);
            int roof = detail ? dice.Next(3) : 0;
            Building(t, u0, v0, u1, v1, h, p =>
            {
                if (!detail) return;
                for (float z = .35f; z < h - .25f; z += .5f)
                {
                    for (float u = u0 + .16f; u < u1 - .25f; u += .4f) OnLeft(p, glass, u, u + .2f, v1, z, z + .24f);
                    for (float v = v0 + .16f; v < v1 - .25f; v += .4f) OnRight(p, glass, u1, v, v + .2f, z, z + .24f);
                }
                if (roof == 0) Flat(p, trim, u0 + .14f, v0 + .14f, u1 - .14f, v1 - .14f, h);
                else if (roof == 1) Hip(p, f, u0, v0, u1, v1, h, .45f);
                else Box(p, f, u0 + .2f, v0 + .2f, u0 + .6f, v0 + .6f, h, .28f);
            });
        }

        /// Dört yana eğimli çatı.
        static void Hip(Painter2D p, Tint t, float u0, float v0, float u1, float v1, float h, float r)
        {
            var top = At((u0 + u1) / 2, (v0 + v1) / 2, h + r);
            Color a = Mix(t.top, t.left, .3f), b = Mix(t.top, t.right, .75f);
            Poly(p, a, At(u0, v0, h), At(u0, v1, h), top);
            Poly(p, b, At(u0, v0, h), At(u1, v0, h), top);
            Poly(p, a, At(u0, v1, h), At(u1, v1, h), top);
            Poly(p, b, At(u1, v0, h), At(u1, v1, h), top);
        }

        static void CoastBlock(Plot b)
        {
            int plan = dice.Next(3);
            var t = Pick(CoastTints);
            if (plan == 0)
            {
                Hotel(t, b.u0 + .4f, b.v0 + .4f, b.u0 + 1.9f, b.v1 - .5f, R(2.4f, 3.6f));
                Flat2(Pool, b.u0 + 2.4f, b.v0 + .9f, b.u0 + 3.4f, b.v1 - 1.1f);
                Tree(b.u1 - .35f, b.v0 + .4f); Tree(b.u1 - .35f, b.v1 - .45f); Tree(b.u0 + 2.2f, b.v1 - .4f);
            }
            else if (plan == 1)
            {
                Hotel(t, b.u0 + .4f, b.v0 + .4f, b.u1 - .5f, b.v0 + 1.8f, R(1.8f, 2.8f));
                House(Pick(CoastTints), b.u0 + .5f, b.v0 + 2.4f, b.u0 + 1.8f, b.v1 - .4f, .8f, true);
                for (int i = 0; i < 3; i++) Tree(b.u0 + 2.3f + i * .6f, b.v1 - R(.4f, 1.1f));
            }
            else
            {
                for (int i = 0; i < 2; i++)
                    for (int j = 0; j < 2; j++)
                        House(Pick(CoastTints), b.u0 + .35f + i * 1.8f, b.v0 + .35f + j * 1.8f, b.u0 + 1.55f + i * 1.8f, b.v0 + 1.55f + j * 1.8f, R(.7f, 1.2f), true);
                Tree(b.u0 + 1.85f, b.v0 + 1.85f); Tree(b.u1 - .3f, b.v0 + 1.8f); Tree(b.u0 + 1.8f, b.v1 - .3f);
            }
        }

        /// Kat kat balkonlu otel.
        static void Hotel(Tint t, float u0, float v0, float u1, float v1, float h)
        {
            var f = Fade(t, u0, v0);
            Color l = Mix(f.left, Hex(0x35536C), .5f), r = Mix(f.right, Hex(0x2C4860), .5f), edge = Mix(f.top, f.left, .5f);
            Building(t, u0, v0, u1, v1, h, p =>
            {
                for (float z = .3f; z < h - .2f; z += .42f) { OnLeft(p, l, u0 + .12f, u1 - .12f, v1, z, z + .2f); OnRight(p, r, u1, v0 + .12f, v1 - .12f, z, z + .2f); }
                Flat(p, edge, u0 + .16f, v0 + .16f, u1 - .16f, v1 - .16f, h);
                Box(p, f, u0 + .3f, v0 + .3f, u0 + .85f, v0 + .85f, h, .3f);
            });
        }

        /// Yerdeki düz parça (havuz, çim).
        static void Flat2(Color c, float u0, float v0, float u1, float v1) => Put(u0 - 1, v0 - 1, p => { Flat(p, Mix(c, Color.white, .45f), u0 - .1f, v0 - .1f, u1 + .1f, v1 + .1f); Flat(p, c, u0, v0, u1, v1); });

        static void Tree(float u, float v, float size = 1)
        {
            float k = Far(u, v), r = 9.5f * size;
            Color dark = Mix(Leaf, Haze, k), light = Mix(LeafLight, Haze, k);
            Put(u, v, p =>
            {
                var a = At(u, v);
                Dot(p, Shade, a + new Vector2(6, 1), r * .8f);
                Dot(p, dark, a + new Vector2(0, -r * 1.1f), r);
                Dot(p, light, a + new Vector2(-r * .22f, -r * 1.35f), r * .66f);
            });
        }

        static void ParkBlock(Plot b)
        {
            float um = (b.u0 + b.u1) / 2, vm = (b.v0 + b.v1) / 2;
            Put(b.u0 - 2, b.v0 - 2, p =>
            {
                Flat(p, Grass, b.u0 + .15f, b.v0 + .15f, b.u1 - .15f, b.v1 - .15f);
                Flat(p, Hex(0xA9B6BD), um - .2f, b.v0, um + .2f, b.v1);
                Flat(p, Hex(0xA9B6BD), b.u0, vm - .2f, b.u1, vm + .2f);
            });
            foreach (var (su, sv) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                for (int i = 0; i < 4; i++) Tree(um + su * R(.55f, b.u1 - um - .35f), vm + sv * R(.55f, b.v1 - vm - .35f), R(.85f, 1.2f));
        }

        /// Çarşı meydanı: saat kulesi ve tezgâhlar.
        static void SquareBlock(Plot b)
        {
            Put(b.u0 - 2, b.v0 - 2, p => Flat(p, Hex(0xB7C1CA), b.u0, b.v0, b.u1, b.v1));
            var stone = T(0xD3DAE0, 0xA4B1BD, 0x8797A6);
            float u = b.u0 + 1.2f, v = b.v0 + 1.2f;
            Building(stone, u, v, u + .8f, v + .8f, 3, p =>
            {
                Hip(p, T(0x6F8598, 0x506678, 0x43586A), u - .08f, v - .08f, u + .88f, v + .88f, 3, .9f);
                Dot(p, Hex(0xF2F0E6), At(u + .4f, v + .8f, 2.5f), 7);
                Line(p, Hex(0x2E4257), 1.6f, At(u + .4f, v + .8f, 2.5f) + new Vector2(0, -4.5f), At(u + .4f, v + .8f, 2.5f), At(u + .4f, v + .8f, 2.5f) + new Vector2(3.5f, 1));
            });
            foreach (var (x, y) in new[] { (.2f, .2f), (2.3f, .3f), (.25f, 2.35f), (1.3f, 2.5f), (2.4f, 1.4f), (2.4f, 2.5f) }) Stall(b.u0 + x, b.v0 + y);
        }

        static void Stall(float u, float v)
        {
            Color a = Hex(0xE6ECF0), c = dice.Next(2) == 0 ? Hex(0x5C7F9F) : Hex(0x7E8FA0);
            Put(u + .35f, v + .3f, p =>
            {
                Flat(p, Shade, u + .1f, v - .1f, u + .85f, v + .5f);
                for (int i = 0; i < 4; i++) Poly(p, i % 2 == 0 ? a : c, At(u + i * .18f, v, .55f), At(u + i * .18f + .18f, v, .55f), At(u + i * .18f + .18f, v + .6f, .36f), At(u + i * .18f, v + .6f, .36f));
            });
        }

        // ---------- altı özel bina ----------
        static readonly Color Lamp = Hex(0xFFD98A), Purple = Hex(0xB98CFF), Gold = Hex(0xF2C45A), Flag = Hex(0xA33B4B);

        static void Landmark(Place at, float u, float v, float size)
        {
            float e = u + size, f = v + size;
            switch (at)
            {
                case Place.BackRoom:
                    // kahvehane: önde tente ve sarı ışıklı camlar, arkada basık bir ek oda
                    Building(T(0xAEBAC5, 0x7E8E9D, 0x66778A), u + .5f, v + .5f, u + 2.1f, v + 3.1f, .85f, p =>
                    {
                        OnLeft(p, Lamp, u + 1.05f, u + 1.5f, v + 3.1f, 0, .6f);
                        Box(p, T(0x8495A5, 0x66778A, 0x55667A), u + .8f, v + .9f, u + 1.2f, v + 1.3f, .85f, .35f);
                    });
                    Building(T(0xC9D2DA, 0x93A3B2, 0x7A8B9C), u + 2.1f, v + .6f, u + 3.6f, v + 3.5f, 1.35f, p =>
                    {
                        Hip(p, T(0x7E93A6, 0x5C7185, 0x4C6074), u + 2.05f, v + .55f, u + 3.65f, v + 3.55f, 1.35f, .5f);
                        OnRight(p, Lamp, u + 3.6f, v + .9f, v + 1.7f, .3f, .85f); OnRight(p, Lamp, u + 3.6f, v + 2.3f, v + 3.1f, .3f, .85f);
                        OnLeft(p, Lamp, u + 2.4f, u + 3.3f, v + 3.5f, .3f, .85f);
                        Awning(p, u + 2.1f, u + 3.6f, v + 3.5f, .95f, Hex(0xF1F4F6), Hex(0xC9973F));
                    });
                    break;

                case Place.Nightclub:
                    // eski depo: mor neon şerit ve kapı
                    Building(T(0x8A93A8, 0x4F5570, 0x41465E), u + .3f, v + .3f, e - .3f, f - .3f, 1.5f, p =>
                    {
                        Flat(p, Hex(0x6E7690), u + .5f, v + .5f, e - .5f, f - .5f, 1.5f);
                        Box(p, T(0x9AA3B8, 0x636A86, 0x535A74), u + .7f, v + .8f, u + 1.5f, v + 1.4f, 1.5f, .4f);
                        OnLeft(p, Purple, u + .3f, e - .3f, f - .3f, 1.2f, 1.32f); OnRight(p, Hex(0x9A6FE6), e - .3f, v + .3f, f - .3f, 1.2f, 1.32f);
                        OnLeft(p, Hex(0xE2CFFF), u + 1.2f, u + 1.9f, f - .3f, 0, .75f);
                        OnLeft(p, Hex(0x2D3048), u + .55f, u + .95f, f - .3f, .3f, .8f); OnLeft(p, Hex(0x2D3048), u + 2.2f, u + 2.6f, f - .3f, .3f, .8f);
                        Sign(p, u + 1.1f, u + 2.3f, f - .5f, 1.5f, Purple, Hex(0x3A2F5C));
                    });
                    break;

                case Place.Casino:
                    // otel: kademeli kule, altın tabela
                    Building(T(0xE6EBEF, 0xBCC9D3, 0x9DAFBD), u + .4f, v + .4f, e - .4f, f - .4f, 1, p =>
                    {
                        OnLeft(p, Gold, u + .6f, e - .6f, f - .4f, .25f, .6f); OnRight(p, Hex(0xD9A845), e - .4f, v + .6f, f - .6f, .25f, .6f);
                    });
                    Put(u + 2.02f, v + 2.02f, p =>
                    {
                        Tower(p, T(0xF4F6F8, 0xC9D5DE, 0xA7B8C5), u + .9f, v + .9f, u + 3, v + 3, 1, 2.6f);
                        Tower(p, T(0xF4F6F8, 0xCFDAE2, 0xADBDC9), u + 1.3f, v + 1.3f, u + 2.6f, v + 2.6f, 3.6f, .8f);
                        Sign(p, u + 1.35f, u + 2.55f, v + 2.4f, 4.4f, Gold, Hex(0x7A2E3A));
                    });
                    Tree(u + .5f, f - .15f, .8f); Tree(u + 1.6f, f - .15f, .8f); Tree(e - .15f, v + 1.2f, .8f); Tree(e - .15f, v + 2.4f, .8f);
                    break;

                case Place.HarborRival:
                    Building(T(0xB4B2B1, 0x857F81, 0x6F6A6E), u + .5f, v + .7f, e - .5f, f - .9f, 1.2f, p =>
                    {
                        Hip(p, T(0x8E6B6E, 0x74545A, 0x62464D), u + .4f, v + .6f, e - .4f, f - .8f, 1.2f, .6f);
                        OnLeft(p, Hex(0xE9D9B0), u + .8f, u + 1.5f, f - .9f, .3f, .8f); OnLeft(p, Hex(0xE9D9B0), u + 2.4f, u + 3.1f, f - .9f, .3f, .8f);
                        OnRight(p, Hex(0xCDBE98), e - .5f, v + 1.2f, v + 2.4f, .3f, .8f);
                        Awning(p, u + .5f, e - .5f, f - .9f, .95f, Hex(0xF1F4F6), Flag);
                    });
                    Mast(u + 2, v + 1.9f, 1.7f);
                    break;

                case Place.MarketRival:
                    Building(T(0xA9A7B0, 0x7A7583, 0x656070), u + .3f, v + .3f, e - .3f, f - .3f, 1.7f, p =>
                    {
                        Flat(p, Hex(0x8D8996), u + .5f, v + .5f, e - .5f, f - .5f, 1.7f);
                        OnLeft(p, Flag, u + .3f, e - .3f, f - .3f, 1.3f, 1.5f); OnRight(p, Hex(0x832E3D), e - .3f, v + .3f, f - .3f, 1.3f, 1.5f);
                        for (int i = 0; i < 3; i++) { OnLeft(p, Hex(0xE9D9B0), u + .6f + i * .8f, u + 1 + i * .8f, f - .3f, .35f, 1); OnRight(p, Hex(0xCDBE98), e - .3f, v + .6f + i * .8f, v + 1 + i * .8f, .35f, 1); }
                    });
                    Mast(u + 1.65f, v + 1.65f, 1.7f);
                    break;

                case Place.CoastRival:
                    Building(T(0xE9E4D8, 0xC5BFB4, 0xA8A49E), u + .4f, v + .4f, e - .4f, f - .4f, 1.5f, p =>
                    {
                        for (int i = 0; i < 4; i++) { OnLeft(p, Hex(0x8C8A8A), u + .7f + i * .72f, u + 1.05f + i * .72f, f - .4f, .2f, 1.05f); OnRight(p, Hex(0x7A797C), e - .4f, v + .7f + i * .72f, v + 1.05f + i * .72f, .2f, 1.05f); }
                        OnLeft(p, Hex(0xD3AE5A), u + .4f, e - .4f, f - .4f, 1.28f, 1.42f); OnRight(p, Hex(0xB4924A), e - .4f, v + .4f, f - .4f, 1.28f, 1.42f);
                        var gold = T(0xE3BD66, 0xC79C48, 0xA98238); var stone = T(0xEFEADF, 0xCFC9BD, 0xB1ACA5);
                        Turret(p, stone, gold, u + .4f, v + .4f, .8f, 1.5f, .5f);
                        Turret(p, stone, gold, e - 1.2f, v + .4f, .8f, 1.5f, .5f);
                        Turret(p, stone, gold, u + 1.25f, v + 1.25f, 1.5f, 1.5f, .75f);
                        Turret(p, stone, gold, u + .4f, f - 1.2f, .8f, 1.5f, .5f);
                        Turret(p, stone, gold, e - 1.2f, f - 1.2f, .8f, 1.5f, .5f);
                    });
                    Mast(u + 2, v + 2.02f, 2.6f);
                    Tree(u + 1.2f, f - .15f, .8f); Tree(u + 2.8f, f - .15f, .8f);
                    break;
            }
        }

        static void Tower(Painter2D p, Tint t, float u0, float v0, float u1, float v1, float z, float h)
        {
            Color l = Mix(t.left, Hex(0x35536C), .5f), r = Mix(t.right, Hex(0x2C4860), .5f);
            Box(p, t, u0, v0, u1, v1, z, h);
            for (float y = z + .22f; y < z + h - .2f; y += .42f) { OnLeft(p, l, u0 + .12f, u1 - .12f, v1, y, y + .2f); OnRight(p, r, u1, v0 + .12f, v1 - .12f, y, y + .2f); }
        }

        /// Çatıda duran ışıklı tabela.
        static void Sign(Painter2D p, float u0, float u1, float v, float z, Color frame, Color back)
        {
            Line(p, Hex(0x55677A), 2.5f, At(u0 + .2f, v, z), At(u0 + .2f, v, z + .3f)); Line(p, Hex(0x55677A), 2.5f, At(u1 - .2f, v, z), At(u1 - .2f, v, z + .3f));
            OnLeft(p, frame, u0, u1, v, z + .2f, z + .85f);
            OnLeft(p, back, u0 + .08f, u1 - .08f, v, z + .28f, z + .77f);
            for (int i = 0; i < 4; i++) Dot(p, frame, At(u0 + (u1 - u0) * (.2f + i * .2f), v, z + .52f), 3);
        }

        /// Çizgili tente.
        static void Awning(Painter2D p, float u0, float u1, float v, float z, Color a, Color b)
        {
            int n = Mathf.RoundToInt((u1 - u0) / .25f);
            float w = (u1 - u0) / n;
            for (int i = 0; i < n; i++) Poly(p, i % 2 == 0 ? a : b, At(u0 + i * w, v, z), At(u0 + i * w + w, v, z), At(u0 + i * w + w, v + .45f, z - .25f), At(u0 + i * w, v + .45f, z - .25f));
        }

        /// Çatıda duran, altın külahlı küçük kule.
        static void Turret(Painter2D p, Tint wall, Tint roof, float u, float v, float size, float z, float h)
        {
            Box(p, wall, u, v, u + size, v + size, z, h);
            Hip(p, roof, u - .06f, v - .06f, u + size + .06f, v + size + .06f, z + h, .45f);
        }

        /// Rakibin çatısındaki bayrak.
        static void Mast(float u, float v, float z) => Put(u + .03f, v + .03f, p =>
        {
            var a = At(u, v, z);
            Line(p, Hex(0xDCE4EA), 2.5f, a, a + new Vector2(0, -40));
            Poly(p, Flag, a + new Vector2(1, -40), a + new Vector2(26, -33), a + new Vector2(1, -24));
        });

        // ---------- kıyı ----------
        static void Waterfront()
        {
            // iskeleler, gemiler ve vinçler (sol kıyı)
            foreach (float u in new[] { -6.5f, -15f, -24f, -34f })
            {
                float a = u;
                Put(a, 2, p => Box(p, T(0x98A0A6, 0x6B747C, 0x59626A), a, 0, a + .9f, 4.6f, -.25f, .25f));
            }
            Ship(-13.4f, 1.2f, 5.6f, T(0x5C7386, 0x34475A, 0x2A3B4C));
            Ship(-32.2f, 1.1f, 6.6f, T(0x74706F, 0x5A4448, 0x4A383D));
            Crane(-4.6f); Crane(-20.2f); Crane(-29.6f);
            for (int i = 0; i < 9; i++)
            {
                float u = -4.5f - i * 3.9f + R(-.4f, .4f), v = -2.5f + R(0, .3f); var t = Pick(Crates);
                shades.Add((u, v, u + 1.1f, v + .55f, .45f));
                Put(u, v, p => Box(p, t, u, v, u + 1.1f, v + .55f, 0, .45f));
            }
            // burnun ucunda fener
            shades.Add((-2.1f, -2.1f, -1.5f, -1.5f, 2));
            Put(-1.6f, -1.6f, p =>
            {
                Flat(p, Hex(0xB9C4CD), -2.5f, -2.5f, -.9f, -.9f);
                Box(p, T(0xF1F5F7, 0xDCE4EA, 0xB4C3CF), -2, -2, -1.4f, -1.4f, 0, 1.9f);
                OnLeft(p, Hex(0xA9525C), -2, -1.4f, -1.4f, .6f, 1.05f); OnRight(p, Hex(0x87404A), -1.4f, -2, -1.4f, .6f, 1.05f);
                Box(p, T(0x53687B, 0xFFE3A0, 0xE9C67A), -1.9f, -1.9f, -1.5f, -1.5f, 1.9f, .4f);
            });
            // plaj: ağaçlar ve şemsiyeler (sağ kıyı)
            for (float v = -4.2f; v > -46; v -= 1.35f) Tree(-2.95f, v, .8f);
            for (int i = 0; i < 26; i++)
            {
                float v = -4.5f - i * 1.5f + R(-.4f, .4f), u = Mathf.Max(-2.35f, Beach(v) - R(.9f, 1.7f)); Color c = i % 3 == 0 ? Hex(0x5C8FB0) : i % 3 == 1 ? Hex(0xF3F6F8) : Hex(0xC98A90);
                Put(u, v, p => { var a = At(u, v); Dot(p, Shade, a + new Vector2(4, 2), 5.5f); Dot(p, c, a + new Vector2(0, -6), 6.5f); Dot(p, Hex(0xFFFFFF, .55f), a + new Vector2(0, -6), 2); });
            }
        }

        static void Ship(float u, float v, float length, Tint hull)
        {
            const float wide = 1.5f, h = .55f;
            Put(u + length / 2, v + wide, p =>
            {
                float e = u + length;
                Poly(p, Foam, At(u - .25f, v - .1f), At(e, v - .1f), At(e + 1.4f, v + wide / 2), At(e, v + wide + .22f), At(u - .25f, v + wide + .22f));
                Poly(p, hull.left, At(u, v + wide), At(e, v + wide), At(e + 1.1f, v + wide / 2, h), At(e, v + wide, h), At(u, v + wide, h));
                Poly(p, hull.right, At(e, v + wide), At(e + .7f, v + wide / 2), At(e + 1.1f, v + wide / 2, h), At(e, v + wide, h));
                Poly(p, hull.top, At(u, v, h), At(e, v, h), At(e + 1.1f, v + wide / 2, h), At(e, v + wide, h), At(u, v + wide, h));
                Box(p, T(0xEEF2F5, 0xC3CFD9, 0xA3B3C1), u + .2f, v + .25f, u + 1.1f, v + wide - .25f, h, .8f);
                Box(p, T(0x3E5469, 0x2E4257, 0x243648), u + .45f, v + .5f, u + .85f, v + .95f, h + .8f, .4f);
                for (int i = 0; i < (int)(length - 2); i++) Box(p, Crates[(i + (int)length) % Crates.Length], u + 1.5f + i, v + .25f, u + 2.4f + i, v + wide - .25f, h, .35f + i % 2 * .3f);
            });
        }

        static void Crane(float u)
        {
            Color c = Hex(0xC9D3DB), d = Hex(0x8496A6);
            Put(u + .5f, -.2f, p =>
            {
                Line(p, d, 4, At(u, -1.5f), At(u, -1.5f, 2.7f)); Line(p, d, 4, At(u + 1, -1.5f), At(u + 1, -1.5f, 2.7f));
                Line(p, c, 4, At(u, -.3f), At(u, -.3f, 2.7f)); Line(p, c, 4, At(u + 1, -.3f), At(u + 1, -.3f, 2.7f));
                Line(p, c, 5, At(u + .5f, -2.6f, 2.8f), At(u + .5f, 2.6f, 2.8f)); Line(p, d, 2, At(u + .5f, -2.4f, 2.8f), At(u + .5f, -.6f, 3.9f), At(u + .5f, 2.4f, 2.8f));
                Line(p, c, 3.5f, At(u, -.3f, 2.7f), At(u + 1, -.3f, 2.7f)); Line(p, d, 2, At(u + .5f, 1.7f, 2.8f), At(u + .5f, 1.7f, 1.7f));
            });
        }

        // ---------- ışık ve gölge ----------
        /// Binanın gerçek kutu ölçüleri (u0, v0, u1, v1, z, h); Landmark'taki koordinatlarla aynı.
        static (float u0, float v0, float u1, float v1, float z, float h)[] Silhouette(Place at, float u, float v, float size)
        {
            float e = u + size, f = v + size;
            return at switch
            {
                Place.BackRoom => new[]
                {
                    (u + .5f, v + .5f, u + 2.1f, v + 3.1f, 0f, .85f),
                    (u + 2.1f, v + .6f, u + 3.6f, v + 3.5f, 0f, 1.35f),
                },
                Place.Nightclub => new[] { (u + .3f, v + .3f, e - .3f, f - .3f, 0f, 1.55f) },
                Place.Casino => new[]
                {
                    (u + .4f, v + .4f, e - .4f, f - .4f, 0f, 1f),
                    (u + .9f, v + .9f, u + 3f, v + 3f, 1f, 2.6f),
                    (u + 1.3f, v + 1.3f, u + 2.6f, v + 2.6f, 3.6f, .8f),
                },
                Place.HarborRival => new[] { (u + .5f, v + .7f, e - .5f, f - .9f, 0f, 1.35f) },
                Place.MarketRival => new[] { (u + .3f, v + .3f, e - .3f, f - .3f, 0f, 1.7f) },
                _ => new[]
                {
                    (u + .4f, v + .4f, e - .4f, f - .4f, 0f, 1.55f),
                    (u + 1.25f, v + 1.25f, u + 2.75f, v + 2.75f, 1.5f, .85f),
                },
            };
        }

        /// Binanın altındaki zemin halkası: iyi gecede sıcak parıltı, zayıflamada koyu gölge.
        static void DrawMoodBase(Painter2D p, Place at, float mood)
        {
            var c = MoodColor(at, mood);
            var s = Spots[at];
            bool bright = mood > .08f;
            float intensity = bright ? c.a : Mathf.InverseLerp(-.08f, -1f, mood);
            float[] grow = bright ? new[] { .9f, .55f, .2f } : new[] { .75f, .35f };
            float[] alpha = bright ? new[] { .10f, .16f, .24f } : new[] { .10f, .16f };
            for (int i = 0; i < grow.Length; i++)
            {
                float o = grow[i], ch = o * .45f;
                float u0 = s.u - o, v0 = s.v - o, u1 = s.u + s.size + o, v1 = s.v + s.size + o;
                Poly(p, new Color(c.r, c.g, c.b, alpha[i] * intensity),
                    At(u0 + ch, v0), At(u1 - ch, v0),
                    At(u1, v0 + ch), At(u1, v1 - ch),
                    At(u1 - ch, v1), At(u0 + ch, v1),
                    At(u0, v1 - ch), At(u0, v0 + ch));
            }
        }

        /// Binanın üstüne ışık veya gölge örtüsü: iyi gecede sıcak yüzler ve çatı çerçevesi, kötü gecede koyu örtü.
        static void DrawMoodTop(Painter2D p, Place at, float mood)
        {
            var s = Spots[at];
            var boxes = Silhouette(at, s.u, s.v, s.size);
            if (mood > .08f)
            {
                float a = Mathf.InverseLerp(.08f, 1f, mood);
                var glow = MoodColor(at, mood);
                // Düşük alfa sıcak yüz ışığı.
                Color warm = new(glow.r, glow.g, glow.b, .18f * a);
                var faces = new Tint { top = warm, left = warm, right = warm };
                Color edge = new(Mathf.Lerp(glow.r, 1f, .45f), Mathf.Lerp(glow.g, 1f, .45f), Mathf.Lerp(glow.b, 1f, .45f), Mathf.Clamp01(a * 1.6f));
                Color lamp = new(glow.r, glow.g, glow.b, Mathf.Clamp01(a * 1.4f));
                for (int i = 0; i < boxes.Length; i++)
                {
                    var b = boxes[i];
                    Box(p, faces, b.u0, b.v0, b.u1, b.v1, b.z, b.h);
                    // Çatının çevresinde parlak çerçeve.
                    Line(p, edge, 2.2f,
                        At(b.u0, b.v0, b.z + b.h), At(b.u1, b.v0, b.z + b.h),
                        At(b.u1, b.v1, b.z + b.h), At(b.u0, b.v1, b.z + b.h),
                        At(b.u0, b.v0, b.z + b.h));
                    // İki-üç küçük sıcak pencere ışığı.
                    float w = b.u1 - b.u0, d = b.v1 - b.v0, zc = b.z + b.h * .45f, r = 2.4f + a * 1.3f;
                    Dot(p, lamp, At(b.u0 + w * .24f, b.v1, zc), r);
                    if (i == 0) Dot(p, lamp, At(b.u0 + w * .68f, b.v1, zc), r);
                    Dot(p, lamp, At(b.u1, b.v0 + d * .5f, zc), r);
                }
                return;
            }
            if (mood < -.08f)
            {
                var dim = MoodColor(at, mood);
                // Soğuk koyu örtü; sağ yüz bir tık daha koyu.
                var cover = new Tint
                {
                    top = new Color(dim.r, dim.g, dim.b, dim.a * .8f),
                    left = new Color(dim.r, dim.g, dim.b, dim.a),
                    right = new Color(dim.r * .65f, dim.g * .65f, dim.b * .65f, Mathf.Min(1f, dim.a * 1.15f)),
                };
                foreach (var b in boxes) Box(p, cover, b.u0, b.v0, b.u1, b.v1, b.z, b.h);
            }
        }

        // ---------- dışarıdan çağrılanlar ----------
        /// Binaların altında kalan her şey.
        public static void Ground(Painter2D p, Rect view)
        {
            Plan();
            Poly(p, Sea, new Vector2(-500, -400), new Vector2(2500, -400), new Vector2(2500, 1500), new Vector2(-500, 1500));

            // kıyıya yakın sığ su, iki kat
            Poly(p, Hex(0x35536C), Coast(-70, 5.6f, 6.2f)); Poly(p, Shallow, Coast(-70, 2.6f, 2.6f));
            dice = new System.Random(5);
            for (int i = 0; i < 70; i++)
            {
                var a = new Vector2(R(-350, 2300), R(560, 1400)); float w = R(14, 34);
                Line(p, Hex(0x6D8CA3, .35f), 2, a, a + new Vector2(w * .5f, -3), a + new Vector2(w, 0));
            }

            // rıhtım duvarı, kara ve kum
            OnLeft(p, Hex(0x4A5D6F), -70, -.6f, 0, -.35f, 0);
            Line(p, Foam, 2.5f, At(-70, 0, -.38f), At(-.6f, 0, -.38f));
            var shore = new List<Vector2>();
            for (float v = -70; v <= -.4f; v += .4f) shore.Add(At(Beach(v) * Mathf.InverseLerp(0, -4, v) + .18f, v));
            Line(p, Hex(0xE8F1F6, .7f), 7, shore.ToArray());
            Poly(p, Sand, Coast(-70, 0, 0));
            Poly(p, Street, At(-70, -70), At(-2.6f, -70), At(-2.6f, -.9f), At(-2.9f, 0), At(-70, 0));
            Flat(p, Hex(0x75889A), -70, -2.7f, -2.9f, 0);
            for (float u = -5; u > -60; u -= 1.6f) Line(p, Hex(0x9AAAB8, .5f), 1.5f, At(u, -.25f), At(u, -2.4f));
            Flat(p, Wood, -3.2f, -70, -2.6f, -2.9f);

            // cadde çizgileri
            float mid = Inner + Avenue / 2;
            for (float s = -3.5f; s > -66; s -= 1.4f) { Line(p, StreetLine, 2, At(s, mid), At(s - .7f, mid)); Line(p, StreetLine, 2, At(mid, s), At(mid, s - .7f)); }

            foreach (var b in plots)
            {
                if (!Seen(At(b.u0, b.v0), view)) continue;
                if (b.kind == Kind.Special) { Flat(p, Hex(0xC2CDD6), b.u0, b.v0, b.u1, b.v1); continue; }
                var c = b.kind switch { Kind.Harbor => HarborGround, Kind.Coast => CoastGround, Kind.Outskirt => OutskirtGround, Kind.Park => Hex(0x9FB0B6), _ => MarketGround };
                Flat(p, Mix(c, Haze, Far(b.u0, b.v0)), b.u0, b.v0, b.u1, b.v1);
            }
            foreach (var (u0, v0, u1, v1, h) in shades)
            {
                if (!Seen(At(u0, v0), view)) continue;
                float s = h * .5f;
                Poly(p, Shade, At(u0, v0), At(u0 + s, v0 - s), At(u1 + s, v0 - s), At(u1 + s, v1 - s), At(u1, v1), At(u0, v1));
            }
        }

        public static void Buildings(Painter2D p, Rect view) => Buildings(p, view, null);

        public static void Buildings(Painter2D p, Rect view, IReadOnlyDictionary<Place, float> moods)
        {
            Plan();
            if (moods != null)
                foreach (var kv in moods)
                    if (Mathf.Abs(kv.Value) > .08f && Seen(At(Spots[kv.Key].u + Spots[kv.Key].size / 2, Spots[kv.Key].v + Spots[kv.Key].size / 2), view))
                        DrawMoodBase(p, kv.Key, kv.Value);
            foreach (var x in parts) if (Seen(x.at, view)) x.draw(p);
            if (moods != null)
                foreach (var kv in moods)
                    if (Mathf.Abs(kv.Value) > .08f && Seen(At(Spots[kv.Key].u + Spots[kv.Key].size / 2, Spots[kv.Key].v + Spots[kv.Key].size / 2), view))
                        DrawMoodTop(p, kv.Key, kv.Value);
        }

        /// Ekrana değmeyen parçayı çizme. En yüksek bina 6, en geniş parça 8 adım.
        static bool Seen(Vector2 at, Rect view) => at.x > view.xMin - 8 * Unit && at.x < view.xMax + 8 * Unit && at.y > view.yMin - 5 * Unit && at.y < view.yMax + 7 * Unit;

        /// Seçili binanın bloğunu çevreler. Zeminle binaların arasında çizilir.
        public static void Ring(Painter2D p, Place at, Color c)
        {
            var s = Spots[at];
            const float o = .3f;
            var a = new[] { At(s.u - o, s.v - o), At(s.u + s.size + o, s.v - o), At(s.u + s.size + o, s.v + s.size + o), At(s.u - o, s.v + s.size + o) };
            Poly(p, new Color(c.r, c.g, c.b, .55f), a);
            Line(p, Color.white, 5, a[0], a[1], a[2], a[3], a[0]);
        }

        /// Karanın denize bakan sınırı. left ve right: kıyıdan ne kadar taşsın.
        static Vector2[] Coast(float far, float left, float right)
        {
            var a = new List<Vector2> { At(far, far), At(far, left) };
            a.Add(At(-.6f, left));
            for (float v = -.4f + left * .5f; v >= far; v -= .5f) a.Add(At(Beach(v) * Mathf.InverseLerp(0, -4, v) + right, v));
            return a.ToArray();
        }
    }
}
