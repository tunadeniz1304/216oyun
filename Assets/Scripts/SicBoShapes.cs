using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Sic Bo masasının ölçüleri ve cam fanustaki zarların yeri (#967).
    /// Kural SicBo.cs içinde; model de kısa canlandırma da buradaki sayıları okur.
    public static class SicBoTable
    {
        public const string Key = "sicbo";
        public const string DomePart = "sicbodome";
        public const int DiceCount = 3;
        /// Zarın yarı kenarı; üçü cam fanusa sığar.
        public const float DiceHalf = .032f;
        /// Fanusun oturduğu altlığın boyu.
        public const float BaseHeight = .036f, BaseRadius = .2f;
        /// Fanusun ve zarların masadaki yeri (y = çuha yüksekliği).
        public static readonly Vector3 DomeBase = new(0, .66f, .25f);
        public static readonly Vector3 DomeHome = DomeBase + new Vector3(0, BaseHeight, 0);
        public static Vector3 DieHome(int i) => DomeHome + new Vector3((i - 1) * .066f, DiceHalf + .003f, i == 1 ? -.012f : .014f);
        public static string DiePart(int i) => $"sicbodice{i}";
        /// Fanusun topuzunun yüksekliği.
        public const float Knob = .238f;
        /// Elin süresi: zarlar karışır (Land), sonuç okunur, ödeme ve yeni bahis.
        public const float Land = .55f, Seconds = 1f, Rest = 1f;
        /// Fewer effects açıkken fanusun ve zıplamanın kalan payı.
        public const float Calm = .3f;
    }

    public static partial class Shapes
    {
        /// Sic Bo masası: siyah cilalı iki kaide, kumaş kaplı dörtgen çuha, altın çizgiler,
        /// büyük/küçük ve sayı kutuları, üstte üç zarlı cam fanus. Ön yüz -z; krupiye +z tarafında.
        public static void SicBo(Shape s)
        {
            var k = s.k; float L = s.L, W = s.W, y = Felt; Pal wood = s.B, grain = Palette.Grain(wood), felt = s.A;

            // ---------- iki kaide ----------
            foreach (int e in new[] { -1, 1 })
            {
                float px = e * Min(L * .28f, .55f);
                k.Push(V(px, 0, .02f));
                k.Lathe(new[] { P(0, 0), P(.16f, 0), P(.17f, .018f), P(.145f, .034f), P(.085f, .055f), P(.068f, .1f), P(.066f, .17f), P(.08f, .28f), P(.115f, .4f), P(.125f, .48f), P(0, .5f) }, 18,
                    (i, _) => i is 0 or 1 ? Pal.Gold : i == 2 ? Pal.GoldDark : i == 8 ? grain : wood);
                k.Pop();
            }

            // ---------- gövde: etek, altın kuşak, yuvarlak kenar, çuha ----------
            var o = MeshKit.RoundRect(L, W, .13f, 7);
            k.Loft(o, new[] { P(-.22f, y - .16f), P(-.11f, y - .135f), P(-.068f, y - .1f), P(-.064f, y - .04f) }, i => i == 1 ? grain : wood, true, false);
            k.Loft(o, new[] { P(-.066f, y - .048f), P(-.068f, y - .018f) }, Pal.Gold, false, false);
            k.Loft(o, new[] { P(-.064f, y - .028f), P(-.03f, y - .002f), P(-.004f, y + .012f), P(-.028f, y + .03f), P(-.064f, y + .03f), P(-.072f, y + .012f), P(-.066f, y - .01f) },
                i => i == 3 ? grain : wood, false, false, 60);
            k.Loft(o, new[] { P(-.072f, y + .012f), P(-.072f, y) }, felt); // iç duvar ve çuha yüzeyi

            // ---------- çuha üstü altın çerçeve ----------
            var ring = MeshKit.RoundRect(L - .17f, W - .17f, .11f, 6);
            var loop = new Vector3[ring.Length + 1];
            for (int i = 0; i <= ring.Length; i++) { var q = ring[i % ring.Length]; loop[i] = V(q.x, y + .0012f, q.y); }
            k.Tube(loop, .0045f, Pal.Gold, 5, false);

            // ---------- büyük / küçük kutuları ----------
            float sideX = L * .5f - .24f, boxZ = .03f;
            SicBoPanel(k, -sideX, boxZ, .24f, .30f, Pal.Gold, Pal.Navy, "SMALL", Pal.Cream, y);
            SicBoPanel(k, sideX, boxZ, .24f, .30f, Pal.Gold, Pal.Navy, "BIG", Pal.Cream, y);

            // ---------- ön sıradaki altı sayı kutusu ----------
            float span = Min(.86f, L - .44f);
            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * (span / 5f);
                bool red = i % 2 == 0;
                SicBoPanel(k, x, -.29f, .13f, .105f, Pal.Gold, red ? Pal.RedDark : Pal.Cream, (i + 1).ToString(), red ? Pal.Cream : Pal.DarkGray, y);
            }

            // ---------- ortadaki zar tablosu: dört sütun, üç sıra ----------
            float gw = Min(.44f, L - 1.04f), gd = .19f, gz = -.055f;
            k.Box(V(0, y + .0025f, gz), V(gw + .012f, .003f, gd + .012f), Pal.Gold, .004f);
            k.Box(V(0, y + .0042f, gz), V(gw, .002f, gd), Pal.Cream, .002f);
            for (int c = 1; c < 4; c++) k.Box(V(-gw / 2f + c * gw / 4f, y + .0056f, gz), V(.005f, .0016f, gd), Pal.DarkGray, .0005f);
            for (int r = 1; r < 3; r++) k.Box(V(0, y + .0056f, gz - gd / 2f + r * gd / 3f), V(gw, .0016f, .005f), Pal.DarkGray, .0005f);

            // ---------- arka köşelerde fişler ----------
            float chipX = L * .5f - .17f, chipZ = W * .5f - .16f;
            Chips(k, -chipX, y + .002f, chipZ, 5, HouseChip(Pal.Red));
            Chips(k, chipX, y + .002f, chipZ, 4, HouseChip(Pal.Blue));
            Chips(k, -chipX + .08f, y + .002f, chipZ - .07f, 2, HouseChip(Pal.Green));

            // ---------- fanusun kırmızı altlığı ----------
            k.Push(SicBoTable.DomeBase);
            k.Lathe(new[] { P(0, 0), P(SicBoTable.BaseRadius * .97f, 0), P(SicBoTable.BaseRadius, .012f), P(SicBoTable.BaseRadius * .92f, .024f), P(SicBoTable.BaseRadius * .84f, SicBoTable.BaseHeight), P(0, SicBoTable.BaseHeight) }, 28,
                (i, _) => i switch { 0 => Pal.GoldDark, 1 => Pal.Gold, 2 => Pal.RedDark, 3 => Pal.Gold, _ => Pal.RedDark });
            k.Pop();

            // ---------- cam fanus: ayrı parça, el başlayınca sallanır ----------
            var dome = s.Part(SicBoTable.DomePart, SicBoTable.DomeHome);
            dome.S = Sub.Glass;
            dome.Lathe(new[] { P(.152f, 0), P(.152f, .025f), P(.146f, .07f), P(.128f, .12f), P(.098f, .17f), P(.058f, .21f), P(0, .228f) }, 26, Pal.GlassClear, 1, 1, 80);
            dome.S = Sub.Palette;
            dome.Cylinder(V(0, .22f, 0), .018f, .015f, Pal.Gold, 12, .003f);
            dome.Ellipsoid(V(0, .238f, 0), Vector3.one * .018f, Pal.Gold, 10, 8);

            // ---------- üç zar: parçalar kendi ekseninde döner ----------
            for (int i = 0; i < SicBoTable.DiceCount; i++) Die(s.Part(SicBoTable.DiePart(i), SicBoTable.DieHome(i)), SicBoTable.DiceHalf);

            // ---------- koltuklar: önde üç tabure ya da sandalye, arkada krupiye ----------
            int n = s.SeatCount(3, 3);
            float spanSeat = Min(1.12f, L - .5f), bz = -W / 2 + .13f;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * (spanSeat / Max(1, n - 1));
                bool chair = s.d.variant == 0;
                SeatAt(s, V(x, chair ? .002f : 0f, -W / 2 - .22f), 0, s.FabricOf(), chair, SeatKind.Table);
                Bets(s, i, V(x - .045f, y + .002f, bz), V(x + .045f, y + .002f, bz));
            }
            s.Seat(V(0, 0, W / 2 + .26f), 180, 0, SeatKind.Dealer);
            s.o.bank = V(-L * .5f + .22f, y + .02f, W * .5f - .18f);
            s.o.layout = new Rect(-(L - .15f) / 2f, -(W - .15f) / 2f, L - .15f, W - .15f);
            s.Foot(L + .84f, W + 1f, 0, .02f); s.o.height = .96f;
        }

        /// Çuhaya basılmış çerçeveli kutu ve üstündeki yazı.
        static void SicBoPanel(MeshKit k, float cx, float cz, float w, float d, Pal edge, Pal fill, string label, Pal ink, float y)
        {
            k.Box(V(cx, y + .0025f, cz), V(w, .003f, d), edge, .004f);
            k.Box(V(cx, y + .0042f, cz), V(w - .022f, .002f, d - .022f), fill, .003f);
            SicBoText(k, label, cx, cz, w - .045f, ink, y + .0062f);
        }

        /// Çuhaya yazı: 5 pikselli harfler yatay düzlemde, önden okunacak gibi.
        static void SicBoText(MeshKit k, string text, float cx, float cz, float wide, Pal ink, float y)
        {
            float w = ScreenCanvas.Width(text), px = Min(.015f, wide / Max(1f, w)), x = cx - w * px / 2f;
            foreach (char ch in text)
            {
                if (ch == ' ') { x += 2 * px; continue; }
                var g = PixelFont.Of(ch);
                for (int r = 0; r < g.Length; r++)
                    for (int i = 0; i < g[r].Length;)
                    {
                        int j = i; while (j < g[r].Length && g[r][j] == g[r][i]) j++;
                        if (g[r][i] == '#')
                            k.Box(V(x + (i + j) * .5f * px, y, cz + (g.Length / 2f - r - .5f) * px), V((j - i) * px, .0022f, px), ink, .0008f);
                        i = j;
                    }
                x += (g[0].Length + 1) * px;
            }
        }
    }
}
