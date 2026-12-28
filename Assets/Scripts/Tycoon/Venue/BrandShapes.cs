using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Neon harfler: her harf bir ya da iki çizgi, eni 4 boyu 6 olan karelerin üstünde. Tabela ve penceredeki örnek aynı çizgileri kullanır.
    public static class Glyphs
    {
        const string All =
            "A 00 04 26 44 40/02 42|B 00 06 36 45 44 33 03/33 42 41 30 00|C 45 36 16 05 01 10 30 41|D 00 06 26 44 42 20 00|E 46 06 00 40/03 33|F 46 06 00/03 33|G 45 36 16 05 01 10 30 41 43 23|" +
            "H 00 06/40 46/03 43|I 20 26|J 46 41 30 10 01|K 00 06/46 03 40|L 06 00 40|M 00 06 23 46 40|N 00 06 40 46|O 10 01 05 16 36 45 41 30 10|P 00 06 36 45 44 33 03|Q 10 01 05 16 36 45 41 30 10/22 40|" +
            "R 00 06 36 45 44 33 03/23 40|S 45 36 16 05 04 13 33 42 41 30 10 01|T 06 46/26 20|U 06 01 10 30 41 46|V 06 20 46|W 06 10 23 30 46|X 00 46/06 40|Y 06 23 46/23 20|Z 06 46 00 40|" +
            "0 10 01 05 16 36 45 41 30 10/11 35|1 14 26 20/10 30|2 05 16 36 45 44 00 40|3 06 46 23 33 42 41 30 10 01|4 30 36 02 42|5 46 06 03 33 42 41 30 10 01|6 45 36 16 05 01 10 30 41 42 33 03|" +
            "7 06 46 10|8 13 04 05 16 36 45 44 33 13 02 01 10 30 41 42 33|9 01 10 30 41 45 36 16 05 04 13 43|& 40 05 16 26 35 01 10 20 42|' 26 24|- 13 33|. 20 21|! 26 23/21 20";
        static readonly Dictionary<char, Vector2[][]> map = Read();
        static Dictionary<char, Vector2[][]> Read()
        {
            var d = new Dictionary<char, Vector2[][]>();
            foreach (var g in All.Split('|'))
                d[g[0]] = g.Substring(2).Split('/').Select(line => line.Split(' ').Select(p => new Vector2((p[0] - '0') / 4f, (p[1] - '0') / 6f)).ToArray()).ToArray();
            return d;
        }
        public static bool Has(char c) => map.ContainsKey(char.ToUpperInvariant(c));
        /// Harfin çizgileri, 0-1 kutuda. Boşluk için boş.
        public static Vector2[][] Of(char c) => map.TryGetValue(char.ToUpperInvariant(c), out var g) ? g : Array.Empty<Vector2[]>();
    }

    /// İşletmenin amblemi: dışbükey parçalar ve daireler, -1..1 kutuda. Üç boyutlu parçalar ve penceredeki düğme aynı çizimi kullanır.
    public static class Emblem
    {
        public static readonly string[] Names = { "None", "Spade", "Heart", "Diamond", "Club", "Star", "Crown", "Seven", "Horseshoe" };
        public static string Name(int kind) => Names[Clamp(kind, 0, Names.Length - 1)];

        public class Drawing { public readonly List<Vector2[]> flats = new(); public readonly List<Vector3> dots = new(); }
        static readonly Drawing[] drawn = new Drawing[Names.Length];
        public static Drawing Of(int kind) => drawn[kind = Clamp(kind, 0, Names.Length - 1)] ??= Make(kind);

        static Drawing Make(int kind)
        {
            var d = new Drawing();
            void Flat(params float[] p) { var o = new Vector2[p.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = new Vector2(p[i * 2], p[i * 2 + 1]); d.flats.Add(o); }
            void Dot(float x, float y, float r) => d.dots.Add(new Vector3(x, y, r));
            void Stem() => Flat(-.12f, .05f, .12f, .05f, .36f, -.95f, -.36f, -.95f);
            switch (kind)
            {
                case 1: Dot(-.37f, -.14f, .42f); Dot(.37f, -.14f, .42f); Flat(-.75f, .02f, 0, 1, .75f, .02f); Stem(); break;
                case 2: Dot(-.37f, .32f, .43f); Dot(.37f, .32f, .43f); Flat(-.76f, .14f, .76f, .14f, 0, -.95f); break;
                case 3: Flat(0, 1, .72f, 0, 0, -1, -.72f, 0); break;
                case 4: Dot(-.44f, -.1f, .41f); Dot(.44f, -.1f, .41f); Dot(0, .55f, .41f); Dot(0, .1f, .25f); Stem(); break;
                case 5:
                    Vector2 P(int i, float r) { float a = i * PI / 5; return new Vector2(Sin(a) * r, Cos(a) * r); }
                    d.flats.Add(new[] { P(1, .42f), P(3, .42f), P(5, .42f), P(7, .42f), P(9, .42f) });
                    for (int i = 0; i < 5; i++) d.flats.Add(new[] { P(i * 2 - 1, .42f), P(i * 2, 1), P(i * 2 + 1, .42f) });
                    break;
                case 6:
                    Flat(-.85f, -.42f, .85f, -.42f, .85f, -.8f, -.85f, -.8f);
                    Flat(-.85f, .5f, -.05f, -.45f, -.85f, -.45f); Flat(0, .72f, .55f, -.45f, -.55f, -.45f); Flat(.85f, .5f, .85f, -.45f, .05f, -.45f);
                    Dot(-.85f, .58f, .15f); Dot(0, .82f, .16f); Dot(.85f, .58f, .15f);
                    break;
                case 7: Flat(-.62f, .95f, .68f, .95f, .68f, .52f, -.62f, .52f); Flat(.2f, .56f, .68f, .56f, .05f, -.95f, -.42f, -.95f); break;
                case 8:
                    const int n = 9;
                    for (int i = 0; i < n; i++)
                    {
                        float a = Lerp(-140, 140, i / (float)n) * Deg2Rad, b = Lerp(-140, 140, (i + 1f) / n) * Deg2Rad;
                        Vector2 Q(float t, float r) => new(Sin(t) * r * .92f, Cos(t) * r);
                        d.flats.Add(new[] { Q(a, .95f), Q(b, .95f), Q(b, .55f), Q(a, .55f) });
                    }
                    foreach (int e in new[] { -1, 1 }) Dot(e * .5f, -.66f, .24f);
                    break;
            }
            return d;
        }
    }

    /// Oyuncunun seçtiği tabela, amblem ve bina önü süsleri (#683). Hangisinin çizileceğini RoomView sorar.
    public static partial class Shapes
    {
        // ---------- amblem ----------
        /// Yatık amblem: x sağ, z yukarı, yüzü +y. size: ortasından kenarına, h: kalınlığı.
        internal static void EmblemPart(MeshKit k, int kind, float size, float h, Pal c, int seg = 18)
        {
            var d = Emblem.Of(kind);
            float bevel = Min(.004f, Min(size * .03f, h * .3f));
            foreach (var o in d.flats) k.Slab(Array.ConvertAll(o, p => p * size), 0, h, c, bevel);
            foreach (var p in d.dots) k.Cylinder(V(p.x * size, 0, p.y * size), p.z * size, h, c, seg, bevel);
        }
        /// Kartın sırtındaki amblem: beyaz yuvarlağın içinde. Kartın ortası (x, y, z), under: sırt altta.
        static void BackMark(MeshKit k, float x, float y, float z, bool under = false)
        {
            if (Branding.Current.emblem is not (> 0 and var kind)) return;
            k.Push(V(x, y, z), Quaternion.Euler(under ? 180 : 0, 0, 0));
            k.Cylinder(Vector3.zero, .027f, .0006f, Pal.White, 14, .0001f);
            k.Push(V(0, .0006f, 0));
            EmblemPart(k, kind, .02f, .0006f, Pal.RedDark, 10);
            k.Pop();
            k.Pop();
        }
        /// Kasanın fişleri tek renktir; oyuncuların fişi yerini belli etsin diye kendi renginde kalır.
        static Pal HouseChip(Pal usual) => Branding.Current.chips is > 0 and var i ? Branding.At(Branding.ChipColours, i).colour : usual;

        /// Personelin göğsündeki rozet. Gövdenin ekseninde: +z öne.
        internal static void Badge(MeshKit k, int kind)
        {
            k.Push(V(-.07f, .222f, .1f), Quaternion.Euler(0, 180 - 24, 0) * Quaternion.Euler(-90, 0, 0));
            k.Cylinder(Vector3.zero, .043f, .009f, Pal.Gold, 18, .002f);
            k.Cylinder(V(0, .007f, 0), .037f, .004f, Pal.White, 18, .001f);
            k.Push(V(0, .011f, 0));
            EmblemPart(k, kind, .031f, .004f, Pal.RedDark, 10);
            k.Pop();
            k.Pop();
        }

        // ---------- tabela ----------
        /// Neon yazı. at: yazının ortası; -z'den bakan düz okur. most: bir harfin en geniş yeri, width: yazının sığacağı en.
        internal static float Letters(MeshKit k, string text, Vector3 at, float width, float most, int font, Pal colour)
        {
            float step = Min(most, width / Max(1, text.Length)), w = step * .66f, h = step * 1.08f, r = Clamp(step * .062f, .009f, .021f);
            var old = k.S;
            k.S = Sub.Glow;
            for (int i = 0; i < text.Length; i++)
            {
                var corner = at + V((i - (text.Length - 1) / 2f) * step - w / 2, -h / 2, 0);
                foreach (var line in Glyphs.Of(text[i]))
                {
                    var p = Array.ConvertAll(line, q => corner + V(q.x * w, q.y * h, 0));
                    if (font == 0) { k.Tube(p, r, colour, 6); continue; }
                    for (int s = 0; s + 1 < p.Length; s++)
                    {
                        int n = Max(1, RoundToInt((p[s + 1] - p[s]).magnitude / (r * 3.1f)));
                        for (int j = s == 0 ? 0 : 1; j <= n; j++) k.Ellipsoid(Vector3.Lerp(p[s], p[s + 1], j / (float)n), Vector3.one * (r * 1.25f), colour, 6, 4);
                    }
                }
            }
            k.S = old;
            return step * text.Length;
        }

        /// Oyuncunun adını taşıyan tabela: kapının üstünde, iki yüzü de okunur. Eksenler DoorSign ile aynı.
        public static void NameSign(MeshKit k, float y, float z, HouseStyle style)
        {
            float step = Min(.34f, 2.5f / style.sign.Length), w = Max(1f, step * style.sign.Length + .22f), h = step * 1.08f + .24f;
            for (int e = -1; e <= 1; e += 2) k.Rod(V(e * w * .3f, y, z), V(e * w * .3f, y + .14f, z), .022f, Pal.Iron, 6);
            for (int e = 0; e < 2; e++)
            {
                k.Push(V(0, y + .12f + h / 2, z), e * 180);
                Board(k, w, h, Pal.Black, Pal.Gold);
                Letters(k, style.sign, V(0, 0, -.064f), w - .2f, step, style.font, Branding.At(Branding.Neons, style.neon).colour);
                k.Pop();
            }
        }
        /// Ön yüzün saçağındaki ad: "CLUB" ya da "CASINO" yazısının yerine. at: yazının ortası, z saçağın yüzü. most: harfler saçağın kenarındaki neonun ve ampullerin altında kalsın.
        static void FrontName(MeshKit k, Vector3 at, float width, float most, HouseStyle style)
        {
            k.Push(at, 180);
            Letters(k, style.sign, Vector3.zero, width, most, style.font, Branding.At(Branding.Neons, style.neon).colour);
            k.Pop();
        }
        /// Kumarhane ön kapı tentesinin yazısı: oyuncu özel ad yazmadıysa "HOTEL" yerine "CASINO" yazar.
        internal static void CasinoFrontSign(MeshKit k, Vector3 at, float width, float most)
        {
            if (Branding.Current is { sign: not "" } named) { FrontName(k, at, width, most, named); return; }
            k.Push(at, 180);
            Letters(k, "CASINO", Vector3.zero, width, most, 0, Pal.GlowWarm);
            k.Pop();
        }

        // ---------- bina önü ----------
        /// Kapının üstünde öne eğik, çizgili tente. Kapı duvarının ekseninde: +z sokak. front: önünde saçak var.
        /// Kısadır: uzun olsaydı girişin arkasındaki masaları örterdi.
        public static void Awning(MeshKit k, float t, bool front, Pal colour)
        {
            const float w = 2.5f, deep = .62f, drop = .3f; const int strips = 9;
            float z = t + (front ? .5f : .05f), y = 2.3f, slope = Atan2(drop, deep) * Rad2Deg, long_ = Sqrt(drop * drop + deep * deep);
            for (int i = 0; i < strips; i++)
            {
                var c = i % 2 == 0 ? colour : Pal.Cream;
                float x = (i - (strips - 1) / 2f) * w / strips;
                k.Push(V(x, y - drop / 2, z + deep / 2), Quaternion.Euler(slope, 0, 0));
                k.Box(Vector3.zero, V(w / strips, .03f, long_), c, .004f);
                k.Pop();
                k.Ellipsoid(V(x, y - drop - .02f, z + deep), V(w / strips / 2, .075f, .016f), c, 10, 6);
            }
            for (int e = -1; e <= 1; e += 2) k.Rod(V(e * (w / 2 - .04f), y - drop - .22f, z), V(e * (w / 2 - .04f), y - drop - .02f, z + deep - .04f), .014f, Pal.Iron, 6);
        }

        /// Kapının önü: halı, kordon, saksılar ve paspastaki amblem. x: dış duvarın dış yüzü. Oyuncu bir şey seçmediyse false: RoomView kendi önünü çizer.
        public static bool Doorstep(MeshKit k, float x, int look, HouseStyle s)
        {
            bool cafe = look == 1, casino = look == CasinoVenue.Look;
            if (s.emblem + s.mat + s.rope == 0 && !s.pots) return false;
            var post = cafe || casino ? Pal.Gold : Pal.Steel;
            var mat = s.mat > 0 ? Branding.At(Branding.MatColours, s.mat).colour : casino ? Pal.Red : Pal.WallViolet;
            bool plank = cafe && s.mat == 0, ropes = s.rope == 1 || s.rope == 0 && !cafe;
            if (plank) k.Box(V(x - .6f, .006f, 0), V(.7f, .02f, 1.3f), Pal.WoodBlack, .004f);
            ClubShell.Step(k, x, post, mat, cafe || casino ? Pal.RedDark : Pal.Purple, !plank, ropes);
            if (s.emblem > 0)
            {
                k.Push(V(x - (plank ? .6f : .72f), plank ? .016f : .022f, 0), 90);
                EmblemPart(k, s.emblem, plank ? .26f : .42f, .008f, Pal.Gold, 24);
                k.Pop();
            }
            if (s.pots) for (int e = -1; e <= 1; e += 2) Topiary(k, V(x - (cafe ? .62f : .3f), 0, e * 1.55f)); // kahvehanede camekânın önünde durur
            return true;
        }
        /// Saksıda yuvarlak budanmış iki katlı şimşir.
        static void Topiary(MeshKit k, Vector3 at)
        {
            k.Push(at);
            k.Lathe(new[] { P(0, 0), P(.13f, 0), P(.17f, .26f), P(.19f, .27f), P(.19f, .31f), P(.15f, .31f), P(.15f, .28f), P(0, .28f) }, 16, Pal.White);
            k.Rod(V(0, .28f, 0), V(0, .9f, 0), .022f, Pal.WoodDark, 6);
            k.Ellipsoid(V(0, .52f, 0), V(.2f, .19f, .2f), Pal.LeafDark, 12, 8);
            k.Ellipsoid(V(0, .9f, 0), V(.145f, .14f, .145f), Pal.Leaf, 12, 8);
            k.Pop();
        }
    }
}
