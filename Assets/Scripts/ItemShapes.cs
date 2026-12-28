using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Zemindeki eşyaların modelleri. Ön yüz her zaman -z tarafıdır.
    public static partial class Shapes
    {
        const float Felt = .66f;
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Vector2 P(float r, float y) => new(r, y);
        static readonly Pal[] ChipCols = { Pal.Red, Pal.Blue, Pal.Green, Pal.Black, Pal.Yellow, Pal.Purple };

        // ---------- ortak parçalar ----------

        /// look: aynı taburenin üç biçimi (Look). Oturma yüksekliği ve kapladığı yer hepsinde aynıdır.
        public static void Stool(MeshKit k, Vector3 p, float yaw, Pal fabric, float h = .44f, bool back = true, int look = 0)
        {
            if (GameMode.HouseEdge) { NewStool(k, p, yaw, fabric, h, back, look); return; }
            k.Push(p, yaw); var foot = look == 2 ? Pal.Charcoal : Pal.Gold;
            k.Lathe(new[] { P(0, 0), P(.17f, 0), P(.175f, .015f), P(.15f, .035f), P(.04f, .05f), P(.028f, .08f), P(.028f, h - .1f), P(.07f, h - .07f), P(0, h - .07f) }, 16, foot);
            k.Lathe(new[] { P(0, h - .075f), P(.17f, h - .07f), P(.195f, h - .045f), P(.19f, h - .01f), P(.15f, h + .01f), P(0, h + .015f) }, 18, fabric, 1, 1, 70);
            if (look > 0) // ayak halkası ve kolları
            {
                Ring(k, V(0, .16f, 0), .115f, .115f, .011f, Pal.Gold);
                for (int i = 0; i < 3; i++) { float a = i * 2 * PI / 3; k.Rod(V(0, .16f, 0), V(Sin(a) * .115f, .16f, Cos(a) * .115f), .009f, Pal.Gold, 3); }
            }
            if (back)
            {
                for (int s = -1; s <= 1; s += 2) k.Rod(V(s * .11f, h - .05f, -.15f), V(s * .12f, h + (look == 1 ? .16f : .2f), -.2f), .014f, foot == Pal.Gold ? Pal.Gold : Pal.Charcoal, 6);
                k.Push(V(0, h + .24f, -.2f), Quaternion.Euler(-8, 0, 0));
                if (look == 1) // yuvarlak sırt, pirinç çerçeve
                {
                    k.Ellipsoid(Vector3.zero, V(.168f, .125f, .034f), fabric, 14, 6);
                    k.Push(Vector3.zero, Quaternion.Euler(90, 0, 0)); Ring(k, Vector3.zero, .168f, .125f, .012f, Pal.Gold); k.Pop();
                }
                else if (look == 2) // alçak sırt, üstünde pirinç tutamak
                {
                    k.Box(V(0, -.015f, 0), V(.36f, .15f, .055f), fabric, .026f);
                    k.Tube(new[] { V(-.155f, .05f, 0), V(-.145f, .1f, 0), V(.145f, .1f, 0), V(.155f, .05f, 0) }, .012f, Pal.Gold, 5);
                }
                else k.Box(Vector3.zero, V(.34f, .2f, .06f), fabric, .028f);
                k.Pop();
            }
            k.Pop();
        }

        public static void Chair(MeshKit k, Vector3 p, float yaw, Pal fabric, Pal wood, int look = 0)
        {
            if (GameMode.HouseEdge) { NewChair(k, p, yaw, fabric, wood, look); return; }
            k.Push(p, yaw);
            for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) k.Rod(V(x * .17f, 0, z * .16f), V(x * .155f, .36f, z * .145f), .02f, wood, 6);
            k.Box(V(0, .36f, 0), V(.4f, .05f, .38f), wood, .015f); k.Box(V(0, .4f, .005f), V(.37f, .07f, .35f), fabric, .03f);
            k.Push(V(0, .62f, -.19f), Quaternion.Euler(-8, 0, 0));
            if (look == 1) // dik çıtalı sırt
            {
                for (int e = -1; e <= 1; e += 2) k.Box(V(e * .18f, 0, 0), V(.04f, .46f, .04f), wood, .014f);
                k.Box(V(0, .2f, 0), V(.4f, .07f, .045f), wood, .018f); k.Box(V(0, -.15f, 0), V(.34f, .035f, .03f), wood, .01f);
                for (int i = -1; i <= 1; i++) k.Box(V(i * .085f, .02f, 0), V(.034f, .32f, .02f), wood, .008f);
            }
            else if (look == 2) // oval sırt, pirinç çerçeve
            {
                for (int e = -1; e <= 1; e += 2) k.Rod(V(e * .13f, -.23f, 0), V(e * .11f, -.06f, 0), .018f, wood, 6);
                k.Ellipsoid(V(0, .05f, -.004f), V(.2f, .19f, .026f), wood, 14, 6); k.Ellipsoid(V(0, .05f, .012f), V(.155f, .145f, .03f), fabric, 12, 6);
                k.Push(V(0, .05f, .018f), Quaternion.Euler(90, 0, 0)); Ring(k, Vector3.zero, .16f, .15f, .009f, Pal.Gold); k.Pop();
            }
            else { k.Box(Vector3.zero, V(.4f, .46f, .04f), wood, .018f); k.Box(V(0, .01f, .028f), V(.32f, .36f, .04f), fabric, .02f); }
            k.Pop();
            k.Pop();
        }

        /// Yatay oval halka.
        static void Ring(MeshKit k, Vector3 c, float rx, float rz, float r, Pal p, int seg = 14, int sides = 4)
        {
            var ring = new Vector3[seg + 1]; for (int i = 0; i <= seg; i++) { float a = i * 2 * PI / seg; ring[i] = c + V(Sin(a) * rx, 0, Cos(a) * rz); }
            k.Tube(ring, r, p, sides, false);
        }

        static void SeatAt(Shape s, Vector3 p, float yaw, Pal fabric, bool chair, SeatKind kind)
        {
            if (chair) Chair(s.k, p, yaw, fabric, Pal.WoodDark, Look(s.d)); else Stool(s.k, p, yaw, fabric, look: Look(s.d));
            s.Seat(p, yaw, chair ? .43f : .45f, kind);
        }

        /// Sandalye ya da taburenin (tüm Look çeşitleriyle) gerçek zemin sınırlarını kutuya katar.
        static void CoverSeat(ref Vector2 lo, ref Vector2 hi, Vector2 at, float yaw)
        {
            float a = yaw * Deg2Rad, cs = Cos(a), sn = Sin(a);
            lo = Vector2.Min(lo, at - Vector2.one * .195f); hi = Vector2.Max(hi, at + Vector2.one * .195f);
            foreach (var p in SeatCorners)
                for (int e = -1; e <= 1; e += 2)
                {
                    var q = new Vector2(at.x + e * p.x * cs + p.y * sn, at.y - e * p.x * sn + p.y * cs);
                    lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q);
                }
        }
        /// Sandalye ile taburenin birlikte kapladığı köşeler: iki oturma çeşidi aynı yeri kaplar.
        static readonly Vector2[] SeatCorners = { new(.2f, .19f), new(.2f, -.226f), new(.185f, -.245f) };

        static void Chips(MeshKit k, float x, float y, float z, int count, Pal c)
        {
            for (int i = 0; i < count; i++) k.Cylinder(V(x + (i % 2) * .002f, y + i * .013f, z), .032f, .012f, i % 4 == 3 ? Pal.White : c, 10, .003f);
            if (count > 0 && Tycoon.Branding.Current.emblem is > 0 and var mark) { k.Push(V(x + (count - 1) % 2 * .002f, y + (count - 1) * .013f + .012f, z)); EmblemPart(k, mark, .021f, .0008f, (count - 1) % 4 == 3 ? Pal.RedDark : Pal.White, 8); k.Pop(); }
        }

        /// Bir oyuncunun yığını ve bahsi. Parçalar kendi yerinde durur, TableBets oynatır.
        static void Bets(Shape s, int seat, Vector3 stack, Vector3 bet)
        {
            Chips(s.Part(Tycoon.TableBets.Stack(seat), stack), 0, 0, 0, Tycoon.TableBets.Most, ChipCols[seat % 6]);
            Chips(s.Part(Tycoon.TableBets.Bet(seat), bet), 0, 0, 0, 3, ChipCols[seat % 6]);
        }

        static void Card(MeshKit k, float x, float y, float z, float yaw, int face)
        {
            k.Push(V(x, y, z), yaw); k.Box(V(0, .003f, 0), V(.075f, .005f, .11f), Pal.White, .001f); k.Decal(face < 0 ? "cardback" : "card" + face % 4, 0, .0065f, 0, .07f, .105f); if (face < 0) BackMark(k, 0, .0068f, 0); k.Pop();
        }

        /// Dağıtılan tek kart, ortasından döner: üstü yüz, altı sırt. Yönünü ve yüzünü TableCards verir.
        static void LiveCard(Shape s, string kind, Vector3 at, int face)
        {
            var k = s.Part(kind, at); k.Box(Vector3.zero, V(.075f, .005f, .11f), Pal.White, .001f); k.Decal("card" + face, 0, .0035f, 0, .07f, .105f);
            k.Print("cardback", V(0, -.0035f, 0), V(-.07f, 0, 0), V(0, 0, .105f), Vector3.down); BackMark(k, 0, -.0038f, 0, true);
        }

        static void Glass(MeshKit k, float x, float y, float z, Pal drink)
        {
            k.Lathe(new[] { P(0, 0), P(.026f, 0), P(.03f, .055f), P(0, .055f) }.Shift(x, y, z, k), 10, Palette.Bottle(drink)); EndShift(k);
            var old = k.S; k.S = Sub.Glass; k.Push(V(x, y, z)); k.Lathe(new[] { P(.028f, 0), P(.036f, .1f) }, 10, Pal.White); k.Pop(); k.S = old;
        }
        static Vector2[] Shift(this Vector2[] p, float x, float y, float z, MeshKit k) { k.Push(V(x, y, z)); return p; }
        static void EndShift(MeshKit k) => k.Pop();

        /// İçki dolu cam: fill yüksekliğine kadar parlak içki, üstü saydam cam.
        static void Vessel(MeshKit k, Vector2[] pr, float fill, int seg, Pal drink)
        {
            int i = 1; while (pr[i].y < fill) i++;
            var line = P(Lerp(pr[i - 1].x, pr[i].x, InverseLerp(pr[i - 1].y, pr[i].y, fill)), fill);
            var low = new List<Vector2>(); for (int j = 0; j < i; j++) low.Add(pr[j]); low.Add(line); low.Add(P(0, fill)); k.Lathe(low.ToArray(), seg, drink);
            var high = new List<Vector2> { line }; for (int j = i; j < pr.Length; j++) high.Add(pr[j]);
            var old = k.S; k.S = Sub.Glass; k.Lathe(high.ToArray(), seg, Pal.White); k.S = old;
        }

        /// kind: 0 düz, 1 kısa ve geniş, 2 uzun boyunlu, 3 köşeli sürahi. gold: altın kapak (kumarhane).
        static void Bottle(MeshKit k, float x, float y, float z, Pal c, float s = 1, int kind = 0, bool gold = false)
        {
            k.Push(V(x, y, z), 0, s); float top; c = Palette.Bottle(c);
            switch (kind)
            {
                case 1:
                    Vessel(k, new[] { P(0, 0), P(.047f, 0), P(.051f, .012f), P(.05f, .075f), P(.034f, .112f), P(.016f, .13f), P(.016f, .155f) }, .118f, 12, c);
                    k.Lathe(new[] { P(.0515f, .026f), P(.0515f, .064f) }, 12, Pal.White); top = .155f; break;
                case 2:
                    Vessel(k, new[] { P(0, 0), P(.028f, 0), P(.031f, .01f), P(.031f, .12f), P(.012f, .172f), P(.011f, .275f) }, .215f, 10, c);
                    k.Lathe(new[] { P(.032f, .035f), P(.032f, .085f) }, 10, Pal.Cream); top = .275f; break;
                case 3:
                    k.Box(V(0, .039f, 0), V(.082f, .078f, .082f), c, .01f);
                    var clear = k.S; k.S = Sub.Glass; k.Box(V(0, .096f, 0), V(.082f, .04f, .082f), c, .01f); k.Lathe(new[] { P(.028f, .114f), P(.015f, .13f), P(.017f, .158f), P(0, .158f) }, 8, c); k.S = clear;
                    k.Box(V(0, .055f, -.0415f), V(.044f, .044f, .004f), Pal.Cream, .001f); top = .158f; break;
                default:
                    Vessel(k, new[] { P(0, 0), P(.036f, 0), P(.038f, .01f), P(.038f, .14f), P(.014f, .19f), P(.014f, .25f) }, .2f, 10, c);
                    k.Lathe(new[] { P(.039f, .05f), P(.039f, .11f) }, 10, Pal.Cream); top = .25f; break;
            }
            if (kind == 3) k.Ellipsoid(V(0, top + .016f, 0), Vector3.one * .023f, gold ? Pal.Gold : Pal.GlassClear, 8, 6);
            else k.Lathe(new[] { P(.019f, top - .028f), P(.019f, top + .006f), P(0, top + .006f) }, 8, gold || kind == 0 ? Pal.Gold : kind == 1 ? Pal.WoodDark : Pal.Black);
            k.Pop();
        }

        /// Boş viski bardağı: camı saydam, dibi ve ağzı açık renk ki uzaktan da seçilsin.
        static void Tumbler(MeshKit k, float x, float y, float z)
        {
            k.Push(V(x, y, z)); k.Lathe(new[] { P(.025f, 0), P(.025f, .012f), P(0, .012f) }, 10, Pal.GlassClear); k.Lathe(new[] { P(.03f, .076f), P(.034f, .08f), P(.031f, .082f) }, 10, Pal.GlassClear);
            var old = k.S; k.S = Sub.Glass; k.Lathe(new[] { P(.026f, 0), P(.032f, .08f) }, 10, Pal.White); k.S = old; k.Pop();
        }
        /// Ayaklı kadeh.
        static void Goblet(MeshKit k, float x, float y, float z)
        {
            k.Push(V(x, y, z)); k.Lathe(new[] { P(.026f, 0), P(.026f, .005f), P(.005f, .01f), P(.004f, .07f), P(.018f, .08f), P(0, .08f) }, 10, Pal.GlassClear); k.Lathe(new[] { P(.026f, .143f), P(.029f, .147f), P(.026f, .149f) }, 10, Pal.GlassClear);
            var old = k.S; k.S = Sub.Glass; k.Lathe(new[] { P(.012f, .078f), P(.03f, .1f), P(.027f, .147f) }, 10, Pal.White); k.S = old; k.Pop();
        }
        static void IceBucket(MeshKit k, float x, float y, float z, Pal metal)
        {
            k.Push(V(x, y, z)); k.Lathe(new[] { P(0, 0), P(.045f, 0), P(.05f, .008f), P(.062f, .11f), P(.067f, .114f), P(.062f, .118f), P(.056f, .1f), P(0, .1f) }, 16, metal);
            for (int i = 0; i < 5; i++) { k.Push(V(Sin(i * 1.26f) * .03f, .108f + i % 2 * .008f, Cos(i * 1.26f) * .03f), i * 37); k.Box(Vector3.zero, V(.028f, .026f, .028f), i % 2 == 0 ? Pal.White : Pal.MirrorBlue, .004f); k.Pop(); }
            for (int e = -1; e <= 1; e += 2) k.Ellipsoid(V(e * .063f, .085f, 0), V(.01f, .014f, .014f), metal, 6, 4); k.Pop();
        }
        /// Katlanmış havlu, ortasında renkli şerit.
        static void Towel(MeshKit k, float x, float y, float z, Pal stripe)
        {
            for (int i = 0; i < 2; i++) k.Box(V(x + i * .004f, y + .014f + i * .026f, z), V(.13f, .026f, .1f), Pal.White, .01f); k.Box(V(x + .004f, y + .0405f, z), V(.024f, .028f, .103f), stripe, .01f);
        }

        /// Modeli bulunduğu yere göre değişen eşya: içki rafı kumarhanede aynalı ve altın kapaklıdır. Ayrı ürün değildir, fiyatı ve etkisi aynı. Slot sırasının üç gövdesi ve kasa bankosunun her gişesine bir kasiyer yalnız House Edge'dedir. Model önbelleğinin anahtarına eklenir.
        static readonly HashSet<string> withSeats = new() { "Masalar", "Makineler", "Oturma" };
        public static string Local(ItemData d)
        {
            string core = d.type == "barshelf" && InCasino ? "|casino"
                : d.type is "chandelier" or "pendant" && GameMode.HouseEdge ? "|off"
                : (Bars.Is(d.type) || d.type is "slot" or "cashier" or "safe" or "tea" or "soba" or "piano" or "mic") && GameMode.HouseEdge ? "|he" + SlotStart(d)
                : d.type == "wc" ? WashKey
                : d.type == Tycoon.Trophies.Board ? "|" + Tycoon.Badges.Mask(Tycoon.Game.I)
                : d.type == Tycoon.Trophies.Memories ? "|" + Tycoon.Memories.Key(Tycoon.Game.I)
                : ScreenLook(d) is > 0 and var screen ? "|screen" + screen
                : Look(d) is > 0 and var look ? "|look" + look : "";
            if (GameMode.HouseEdge)
            {
                if (Tycoon.GamePacks.ModelOf(d.type) == "blackjack" && Tycoon.HouseEdge.Of(d.type) is { machine: false }) core += "|bj" + Tycoon.HouseEdge.RuleOf(d);
                else if (Tycoon.GamePacks.ModelOf(d.type) is "roulette" or "column" or "poster") core += "|he";
<<<<<<< HEAD
                else if (Bars.Is(d.type) && HasBeerTaps) core += "|taps";
=======
                else if (d.type == "bar" && HasBeerTaps) core += "|taps";
                if (d.type is "roulette" or "blackjack" or "poker" or "hilo") core += "|new";
>>>>>>> is-976-kahvehane-tezgah
                if (!core.Contains("|he") && withSeats.Contains(Catalog.Get(d.type)?.cat)) core += "|he"; // sandalye ve tabure bu eşyaların içinde (NewSeats)
            }
            return core + Tycoon.Branding.ItemKey(d);
        }

        /// Yan yana duran aynı eşyalar birebir kopya görünmesin (#553): süs, ayak, koltuk biçimi ve fiş yığını üç çeşittir. Ölçü, oturma yeri ve fiyat aynıdır.
        /// Çeşit eşyanın salondaki numarasından gelir: kayıttan açılınca, taşıyınca ve geri alınca değişmez, art arda alınanlar farklı olur.
        /// Yalnız House Edge'de; dükkân resmi ve daha konmamış eşya (id 0) ilk çeşittir.
        public const int Looks = 3;
        static readonly HashSet<string> varied = new() { "roulette", "blackjack", "hilo", "fortune", "round", "stool", "chair" };
        public static int Look(ItemData d) => GameMode.HouseEdge && d.id > 0 && varied.Contains(Tycoon.GamePacks.ModelOf(d.type)) ? d.id % Looks : 0;
        /// Yan yana duran roket, mayın ve video poker bekleme ekranında aynı resmi göstermesin (#605): altı resim, makinenin numarasından. Dükkânda, eski modlarda ve id 0'da 0, yani ilk resim.
        public const int Screens = 6;
        public static int ScreenLook(ItemData d) => GameMode.HouseEdge && d.id > 0 && Tycoon.GamePacks.ModelOf(d.type) is "rocket" or "mines" or "videopoker" ? 1 + d.id % Screens : 0;
        static bool InCasino => GameMode.HouseEdge && Tycoon.Game.I?.Venue is { } v && v.hall.room.look == Tycoon.CasinoVenue.Look;

        /// Kumaş yüzeyli masa gövdesi: ayak, etek, yastıklı kenar, çuha.
        /// look 1: siyah deri yastık, eteğin altında ve ayakta pirinç kuşak. look 2: eteğin altında ters renk ahşap kuşak, yastığın dışında pirinç çiviler.
        static void TableBody(MeshKit k, Vector2[] o, Vector2[] foot, Pal felt, Pal wood, Pal rail, float railW, int look = 0)
        {
            if (look == 1)
            {
                rail = wood == Pal.WoodBlack ? Pal.LeatherDark : Pal.Black;
                k.Loft(o, new[] { P(-.05f, Felt - .125f), P(-.018f, Felt - .118f), P(-.014f, Felt - .1f), P(-.018f, Felt - .082f), P(-.032f, Felt - .076f) }, Pal.Gold, false, false);
                k.Loft(foot, new[] { P(.04f, .055f), P(.064f, .062f), P(.068f, .08f), P(.056f, .096f), P(-.01f, .1f) }, Pal.Gold, false, false);
            }
            else if (look == 2)
            {
                var other = wood is Pal.WoodMid or Pal.WoodLight or Pal.WoodWhite ? Pal.WoodDark : Pal.WoodMid;
                k.Loft(o, new[] { P(-.06f, Felt - .14f), P(-.018f, Felt - .132f), P(-.012f, Felt - .105f), P(-.018f, Felt - .07f), P(-.032f, Felt - .064f) }, other, false, false);
                k.Loft(foot, new[] { P(.04f, .055f), P(.066f, .062f), P(.07f, .1f), P(.05f, .12f), P(-.02f, .125f) }, other, false, false);
                foreach (var q in Along(o, .17f)) k.Ellipsoid(V(q.x, Felt, q.y), Vector3.one * .014f, Pal.Gold, 5, 3);
            }
            k.Loft(foot, new[] { P(.05f, 0), P(.06f, .03f), P(.05f, .06f), P(0, .09f), P(-.03f, .3f), P(.02f, Felt - .12f) }, i => i is 1 or 3 ? Palette.Grain(wood) : wood, false, false);
            k.Loft(o, new[] { P(-.16f, Felt - .16f), P(-.05f, Felt - .13f), P(-.03f, Felt - .1f), P(-.03f, Felt - .02f) }, i => i == 1 ? Palette.Grain(wood) : wood, true, false);
            k.Loft(o, new[] { P(-.03f, Felt - .035f), P(0, Felt - .02f), P(.005f, Felt + .015f), P(-.015f, Felt + .045f), P(-railW * .5f, Felt + .055f), P(-railW + .015f, Felt + .04f), P(-railW, Felt + .005f), P(-railW, Felt - .01f) }, i => i == 0 ? Pal.Gold : rail, false, false, 80);
            k.Loft(o, new[] { P(-railW + .004f, Felt - .01f), P(-railW + .003f, Felt) }, felt);
        }

        /// Kapalı dış hat üstünde eşit aralıklı noktalar.
        static IEnumerable<Vector2> Along(Vector2[] o, float step)
        {
            float all = 0; int c = o.Length; for (int i = 0; i < c; i++) all += (o[(i + 1) % c] - o[i]).magnitude;
            float gap = all / Max(1, RoundToInt(all / step)), next = 0, at = 0;
            for (int i = 0; i < c; i++)
            {
                var a = o[i]; var b = o[(i + 1) % c]; float m = (b - a).magnitude;
                for (; next < at + m - 1e-4f; next += gap) yield return Vector2.Lerp(a, b, (next - at) / m);
                at += m;
            }
        }

        // ---------- masalar ----------

        public static void Roulette(Shape s)
        {
            if (GameMode.HouseEdge) { NewRoulette(s); return; }
            var k = s.k; float L = s.L, W = s.W, y = Felt; int look = Look(s.d);
            TableBody(k, MeshKit.RoundRect(L, W, .36f, 8), MeshKit.RoundRect(L - .75f, W - .55f, .2f), s.A, s.B, s.B, .12f, look);
            float wx = -L / 2 + .5f;
            k.Push(V(wx, 0, 0));
            k.Lathe(new[] { P(.36f, y), P(.385f, y + .03f), P(.38f, y + .075f), P(.35f, y + .085f), P(.32f, y + .06f), P(.3f, y + .03f), P(0, y + .03f) }, 32, (i, _) => i < 4 ? Pal.WoodMid : Pal.WoodDark, 1, 1, 60);
            k.Pop();
            var w = s.Part("wheel", V(wx, y + .035f, 0));
            w.Lathe(new[] { P(.3f, .012f), P(.29f, .03f), P(.2f, .008f), P(.17f, .02f), P(.05f, .045f), P(.03f, .05f), P(.022f, .1f), P(.034f, .115f), P(.02f, .135f), P(0, .137f) }, 36,
                (i, a) => i == 1 ? (a < .18f ? Pal.FeltGreen : (int)(a / (2 * PI) * 36) % 2 == 0 ? Pal.WheelRed : Pal.WheelBlack) : i == 0 || i > 3 ? Pal.Gold : Pal.WoodMid, 1, 1, 60);
            for (int i = 0; i < 4; i++) { float a = i * PI / 2; w.Rod(V(Sin(a) * .02f, .08f, Cos(a) * .02f), V(Sin(a) * .085f, .085f, Cos(a) * .085f), .008f, Pal.Gold, 6); }
            s.Part("ball", V(wx, y + .035f, 0) + V(.24f, .035f, .05f)).Ellipsoid(Vector3.zero, Vector3.one * .014f, Pal.White, 8, 6); // çarktan ayrı döner (RouletteBall)
            float x0 = wx + .46f, x1 = L / 2 - .2f, lw = x1 - x0, ld = Min(W - .42f, lw * .56f);
            k.Decal("roulette", (x0 + x1) / 2, y + .002f, -.04f, lw, ld);
            for (int i = 0; i < 6; i++) Chips(k, wx + .36f + i % 3 * .075f, y, W / 2 - .19f - i / 3 * .075f, 3 + (i * 5 + look * 3) % 7, HouseChip(ChipCols[(i + look * 2) % 6]));
            var still = s.Part(Tycoon.TableBets.Still, Vector3.zero); // eski modların hiç değişmeyen fişleri; House Edge'de oyuncularınki (TableBets)
            for (int i = 0; i < 5; i++) Chips(still, x0 + lw * (.15f + .17f * i), y + .002f, -.04f + ld * (.3f - (i * 7 % 5) * .13f), 1 + i % 3, ChipCols[(i * 2 + 1) % 6]);
            int max = Max(1, FloorToInt((L - .95f) / .5f)) + 1, n = s.SeatCount(FloorToInt((L - .8f) / .62f), max);
            // House Edge'de koltuk aralığı açılır ki yan yana oturanların omuzları iç içe girmesin (#733).
            float seatL = GameMode.HouseEdge ? (W >= 1.25f ? -L / 2 + .44f : wx + .25f) : x0 + .1f;
            float seatR = GameMode.HouseEdge ? L / 2 - .22f : L / 2 - .25f;
            for (int i = 0; i < n; i++)
            {
                float x = Lerp(seatL, seatR, n == 1 ? .5f : i / (n - 1f)); SeatAt(s, V(x, 0, -W / 2 - .2f), 0, s.FabricOf(), s.d.variant == 1, SeatKind.Table);
                Bets(s, i, V(x, y, -W / 2 + .18f), V(x + .075f, y, -W / 2 + .18f));
            }
            s.o.bank = V(wx + .43f, y, W / 2 - .3f); s.o.layout = Rect.MinMaxRect(x0 + .08f, -.04f - ld * .28f, x1 - .08f, -.04f + ld * .4f);
            s.Seat(V(wx + .75f, 0, W / 2 + .26f), 180, 0, SeatKind.Dealer);
            s.Foot(L, W + 1f, 0, .02f); s.o.height = .8f;
        }

        public static void Blackjack(Shape s)
        {
            if (GameMode.HouseEdge) { NewBlackjack(s); return; }
            var k = s.k; float L = s.L, W = s.W, back = W * .34f, front = W * .66f, y = Felt; int look = Look(s.d);
            TableBody(k, MeshKit.DShape(L, back, front), MeshKit.RoundRect(L * .55f, W * .45f, .15f).Move(0, -W * .08f), s.A, s.B, s.B, .1f, look);
            // Çuha baskısı seçili kurala uyar: 6'ya 5 seçiliyken 6 TO 5, 3'e 2 iken 3 TO 2 (#733).
            string decal = GameMode.HouseEdge && Tycoon.HouseEdge.Of(s.d.type) is { machine: false } && Tycoon.HouseEdge.RuleOf(s.d) == 1 ? "blackjack65" : "blackjack";
            k.Decal(decal, 0, y + .002f, -W * .1f, L * .82f, L * .41f);
            // fiş tepsisi, kart kutusu, ekran
            k.Box(V(0, y + .015f, back - .17f), V(.5f, .03f, .14f), Pal.Charcoal, .008f);
            for (int i = 0; i < 6; i++) { k.Push(V(-.2f + i * .08f, y + .035f, back - .22f), Quaternion.Euler(90, 0, 0)); k.Cylinder(Vector3.zero, .03f, .1f - (i + look) % 3 * .02f, HouseChip(ChipCols[(i + look * 2) % 6]), 10, .004f); k.Pop(); }
            k.Push(V(-L * .36f, y, back - .2f), 25); k.Box(V(0, .05f, 0), V(.13f, .1f, .2f), Pal.Black, .015f); k.Box(V(0, .04f, -.11f), V(.09f, .05f, .02f), Pal.White, .004f); k.Pop();
            k.Push(V(L * .36f, y, back - .16f), Quaternion.Euler(0, -25, 0)); k.Box(V(0, .02f, 0), V(.08f, .04f, .06f), Pal.DarkGray); k.Push(V(0, .14f, 0), Quaternion.Euler(12, 0, 0)); k.Box(Vector3.zero, V(.2f, .16f, .02f), Pal.Charcoal, .008f); k.Print("belly0", V(0, 0, -.0115f), V(.17f, 0, 0), V(0, .13f, 0), Vector3.back, Sub.Screen); k.Pop(); k.Pop();
            // eski modlarda kart ve fişler hep aynı durur; House Edge'de oyuncularla gelir gider (TableBets)
            var still = s.Part(Tycoon.TableBets.Still, Vector3.zero); Card(still, -.05f, y + .002f, back - .36f, 4, 1); Card(still, .045f, y + .002f, back - .36f, -3, -1);
            for (int c = 0; c < 2; c++) LiveCard(s, Tycoon.TableBets.Dealer + c, V(-.05f + c * .095f, y + .005f, back - .36f), 0); for (int f = 0; f < Tycoon.TableCards.Faces; f++) LiveCard(s, Tycoon.TableCards.Face(f), V(0, y, 0), f);
            s.o.bank = V(0, y + .02f, back - .2f); s.o.shoe = V(-L * .36f, y + .04f, back - .3f);
            int max = Max(2, FloorToInt(L / .42f)), n = s.SeatCount(RoundToInt(L / .55f), max);
            var lo = new Vector2(-L / 2 - .05f, -front - .52f); var hi = new Vector2(L / 2 + .05f, back + .48f);
            for (int i = 0; i < n; i++)
            {
                float a = (n == 1 ? 270 : Lerp(202, 338, i / (n - 1f))) * Deg2Rad, c = Cos(a), sn = Sin(a);
                var e = new Vector2(Sign(c) * Pow(Abs(c), .8f) * L / 2, -Pow(Abs(sn), .8f) * front); var dir = (e - new Vector2(0, back * .4f)).normalized;
                var st = e + dir * .2f; float yaw = Atan2(-dir.x, -dir.y) * Rad2Deg; bool chair = s.d.variant == 1;
                SeatAt(s, V(st.x, 0, st.y), yaw, s.FabricOf(), chair, SeatKind.Table);
                CoverSeat(ref lo, ref hi, st, yaw);
                var sp = e - dir * .24f; k.Decal("spot", sp.x, y + .003f, sp.y, .13f, .13f, yaw);
                if (i % 2 == 0) Chips(still, sp.x, y, sp.y, 2 + i, ChipCols[i % 6]);
                var cp = e - dir * .4f; if (i % 3 != 2) { Card(still, cp.x - .02f, y + .003f, cp.y, yaw + 6, i); Card(still, cp.x + .035f, y + .008f, cp.y + .01f, yaw - 6, i + 2); }
                var by = sp + new Vector2(-dir.y, dir.x) * .1f; Bets(s, i, V(by.x, y, by.y), V(sp.x, y + .004f, sp.y));
                for (int h = 0; h < 2; h++) LiveCard(s, Tycoon.TableBets.Cards(i, h), V(cp.x - .02f + h * .055f, y + .006f + h * .005f, cp.y + h * .01f), 0);
            }
            s.Seat(V(0, 0, back + .26f), 180, 0, SeatKind.Dealer);
            // Yerleşim kutusu sandalyeleri de kapsar; yürüme engeli yalnız masanın kendi gövdesidir.
            s.Foot(hi.x - lo.x, hi.y - lo.y, (lo.x + hi.x) / 2, (lo.y + hi.y) / 2);
            s.o.nav = new List<Rect> { new(-L / 2, -front, L, W) }; s.o.height = .85f;
        }

        public static void Poker(Shape s)
        {
            if (GameMode.HouseEdge) { NewPoker(s); return; }
            var k = s.k; float L = s.L, W = s.W, y = Felt;
            var o = MeshKit.RoundRect(L, W, W / 2 - .01f, 12);
            TableBody(k, o, MeshKit.RoundRect(L * .55f, W * .5f, W * .24f, 8), s.A, s.B, s.B == Pal.WoodBlack ? Pal.LeatherDark : Pal.Black, .15f);
            k.Loft(MeshKit.RoundRect(L - .75f, W - .75f, (W - .75f) / 2 - .01f, 12), new[] { P(0, y), P(0, y + .003f), P(-.018f, y + .003f) }, Pal.Gold, false, false);
            k.Loft(MeshKit.RoundRect(L - .75f, W - .75f, (W - .75f) / 2 - .01f, 12), new[] { P(-.018f, y), P(-.018f, y + .002f) }, s.A);
            // eski modlarda kartlar ve fişler hep aynı durur; House Edge'de her el yeniden dağıtılır (TableBets, TablePoker)
            var still = s.Part(Tycoon.TableBets.Still, Vector3.zero);
            for (int i = 0; i < 5; i++) { Card(still, -.2f + i * .1f, y + .003f, -.02f, 0, i < 4 ? i : -1); LiveCard(s, Tycoon.TablePoker.Board(i), V(-.2f + i * .1f, y + .006f, -.02f), 0); }
            for (int f = 0; f < Tycoon.TableCards.Faces; f++) LiveCard(s, Tycoon.TableCards.Face(f), V(0, y, 0), f);
            var deck = s.Part(Tycoon.TablePoker.Deck, V(-.268f, y, W / 2 - .25f)); deck.Box(V(0, .015f, 0), V(.075f, .03f, .11f), Pal.White, .002f); deck.Decal("cardback", 0, .0315f, 0, .07f, .105f); BackMark(deck, 0, .0318f, 0);
            s.o.bank = V(0, y + .035f, W / 2 - .27f); s.o.shoe = V(-.268f, y + .035f, W / 2 - .25f);
            for (int i = 0; i < 9; i++) Chips(still, -.22f + i % 5 * .08f + (i / 5) * .03f, y + .003f, -.19f - i / 5 * .07f, 2 + i * 3 % 6, ChipCols[i % 6]);
            k.Box(V(0, y + .015f, W / 2 - .23f), V(.42f, .03f, .11f), Pal.Charcoal, .008f);
            for (int i = 0; i < 5; i++) { k.Push(V(-.16f + i * .08f, y + .032f, W / 2 - .27f), Quaternion.Euler(90, 0, 0)); k.Cylinder(Vector3.zero, .028f, .08f, ChipCols[i], 10, .004f); k.Pop(); }
            // koltuklar: çevre boyunca eşit aralık, krupiyenin yeri boş
            var ring = MeshKit.RoundRect(L + .42f, W + .42f, (W + .42f) / 2 - .01f, 14); float per = 0; int c = ring.Length;
            for (int i = 0; i < c; i++) per += (ring[(i + 1) % c] - ring[i]).magnitude;
            Vector2 At(float t)
            {
                // başlangıç: +z tarafının ortası; ring sağ üstten başlayıp saat yönünün tersine gider
                float want = t * per - (L - W) / 2; if (want < 0) want += per; int i0 = 14;
                for (int i = 0; i < c * 2; i++) { var a = ring[(i0 + i) % c]; var b = ring[(i0 + i + 1) % c]; float m = (b - a).magnitude; if (want <= m) return Vector2.Lerp(a, b, m < 1e-5f ? 0 : want / m); want -= m; }
                return ring[0];
            }
            int max = Max(3, FloorToInt((per - 1.64f) / .58f) + 1), n = s.SeatCount(FloorToInt((per - 1.64f) / .85f) + 1, max);
            var lo = new Vector2(-L / 2 - .425f, -W / 2 - .475f); var hi = new Vector2(L / 2 + .425f, W / 2 + .475f);
            for (int i = 0; i < n; i++)
            {
                float edge = .82f / per; var p = At(Lerp(edge, 1 - edge, n == 1 ? .5f : i / (n - 1f)));
                var near = new Vector2(Clamp(p.x, -(L - W) / 2, (L - W) / 2), 0); var dir = (p - near).normalized; float yaw = Atan2(-dir.x, -dir.y) * Rad2Deg; bool chair = s.d.variant != 1;
                SeatAt(s, V(p.x, 0, p.y), yaw, s.FabricOf(), chair, SeatKind.Table);
                CoverSeat(ref lo, ref hi, p, yaw);
                var q = p - dir * .5f; Card(still, q.x, y + .003f, q.y, yaw + 5, -1); Card(still, q.x + .03f, y + .008f, q.y, yaw - 7, -1);
                var side = new Vector2(-dir.y, dir.x); var r = q + side * .14f; Chips(still, r.x, y, r.y, 3 + i * 2 % 5, ChipCols[(i + 2) % 6]);
                var b = q - dir * .1f; Bets(s, i, V(r.x, y, r.y), V(b.x, y, b.y)); // bahis kartların önünde, ortaya doğru
                for (int h = 0; h < 2; h++) { var at = q - side * ((h * 2 - 1) * .0275f); LiveCard(s, Tycoon.TableBets.Cards(i, h), V(at.x, y + .006f + h * .006f, at.y), 0); }
            }
            s.o.layout = new Rect(-n * .018f, -.11f, n * .036f, .18f); // pot: ortadaki kartların iki yanında birer sıra fiş
            s.Seat(V(0, 0, W / 2 + .26f), 180, 0, SeatKind.Dealer);
            s.Foot(hi.x - lo.x, hi.y - lo.y, (lo.x + hi.x) / 2, (lo.y + hi.y) / 2);
            s.o.nav = new List<Rect> { new(-L / 2, -W / 2, L, W) }; s.o.height = .85f;
        }

        public static Pal FabricOf(this Shape s) => s.A switch { Pal.FeltRed => Pal.Charcoal, Pal.FeltBlue => Pal.Navy, Pal.FeltPurple => Pal.Purple, Pal.FeltTeal => Pal.Teal, _ => Pal.Red };
        static Vector2[] Move(this Vector2[] o, float x, float z) { for (int i = 0; i < o.Length; i++) o[i] += new Vector2(x, z); return o; }

        // ---------- slotlar ----------

        /// Gövdeler soldan sağa sırayla döner: kuleli, kemerli, düğmeli. Dükkânın sırası üç makinedir (FixedSize), yan yana iki sıra da düzeni sürdürür. Eski modlarda hepsi kulelidir.
        static int SlotBody(int i) => GameMode.HouseEdge ? i % 3 : 0;

        /// Karışık sıra kaçıncı makineden başlar (#647)? Art arda alınan sıralar yedişer kayar: gövdeler üçte, oyunlar dörtte bir döndüğü için on iki sıra boyunca ikiz çıkmaz.
        /// Look gibi eşyanın numarasından gelir: kayıttan açılınca ve taşıyınca değişmez. Salonun ilk eşyası, dükkân resmi ve eski modlar baştan başlar.
        static int SlotStart(ItemData d) => GameMode.HouseEdge && d.id > 0 && d.type == "slot" && d.variant == 4 ? (d.id - 1) * 7 % 12 : 0;
        /// Sıradaki i. makinenin oyunu: rengi, resimleri ve canlı ekranının çerçevesi.
        public static int SlotGame(ItemData d, int i) => d.variant == 4 ? (SlotStart(d) + i) % 4 : d.variant;

        public static void Slots(Shape s)
        {
            int n = RoundToInt(s.L); const float gap = .74f; bool mixed = s.d.variant == 4;
            Pal[] mix = { Pal.Blue, Pal.Purple, Pal.Orange, Pal.Red };
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * gap; int v = SlotGame(s.d, i);
                Slot(s.k, V(x, 0, .25f), mixed ? mix[v] : s.A, v, s.Part(Tycoon.TableBets.Still, V(x, 0, .25f)), SlotBody(SlotStart(s.d) + i));
                var c = new ScreenCanvas(ScreenArt.Frame("slot")); ScreenArt.Draw(c, "slot", null, 0, v); c.Into(s.Part(MachineScreen.Reels(i), V(x, 0, .25f)));
                if (GameMode.HouseEdge)
                {
                    int st = (SlotStart(s.d) + i) % 3;
                    Pal sf = st == 1 ? Pal.Charcoal : st == 2 ? Pal.Navy : Pal.Red;
                    float syaw = i > 0 && i < n - 1 ? (st - 1) * 4f : 0f;
                    SlotStool(s.k, V(x, 0, -.5f), syaw, sf, st);
                }
                else Stool(s.k, V(x, 0, -.5f), 0, Pal.Red, .44f);
                s.Seat(V(x, 0, -.5f), 0, .45f, SeatKind.Slot);
            }
            s.Foot(n * gap, 1.32f, 0, -.08f); s.o.height = 1.6f;
            s.Light(V(0, 2.1f, -.7f), Pal.GlowWarm, 2.6f + n * .2f, 1f);
        }

        /// Slot sırası taburesi: renk, ayak ve sırt biçimi dönüşür; dış kutu ve köşe sayısı eski tabureyi geçmez (#733).
        static void SlotStool(MeshKit k, Vector3 p, float yaw, Pal fabric, int style)
        {
            const float h = .44f;
            k.Push(p, yaw); var foot = style == 1 ? Pal.Charcoal : Pal.Gold;
            k.Lathe(new[] { P(0, 0), P(.17f, 0), P(.175f, .015f), P(.15f, .035f), P(.04f, .05f), P(.028f, .08f), P(.028f, h - .1f), P(.07f, h - .07f), P(0, h - .07f) }, 10, foot);
            k.Lathe(new[] { P(0, h - .075f), P(.17f, h - .07f), P(.195f, h - .045f), P(.19f, h - .01f), P(.15f, h + .01f), P(0, h + .015f) }, 12, fabric, 1, 1, 70);
            float bz = -.18f; // hafif dönen sırt ve şerit eski dış kutudan taşmasın
            for (int s = -1; s <= 1; s += 2) k.Rod(V(s * .11f, h - .05f, -.145f), V(s * .115f, h + (style == 1 ? .16f : .195f), bz), .014f, foot, 5);
            k.Push(V(0, h + .23f, bz), Quaternion.Euler(-8, 0, 0));
            if (style == 1)
            {
                k.Box(V(0, -.02f, 0), V(.32f, .135f, .052f), fabric, .024f);
                k.Rod(V(-.145f, .068f, 0), V(.145f, .068f, 0), .011f, Pal.Gold, 5);
            }
            else if (style == 2)
            {
                k.Box(V(0, -.005f, 0), V(.27f, .195f, .052f), fabric, .026f);
                k.Rod(V(0, -.075f, -.018f), V(0, .065f, -.018f), .012f, Pal.Gold, 4);
            }
            else k.Box(Vector3.zero, V(.33f, .195f, .055f), fabric, .026f);
            k.Pop();
            k.Pop();
        }

        /// still: eski modların basılı makaraları; House Edge'de yerinde canlı ekran durur (MachineScreen).
        /// body: 0 üst kuleli, 1 kulesiz kemerli, 2 kol yerine düğme panelli. Ekran üçünde de aynı yerde, dış ölçüyü kuleli olan belirler.
        static void Slot(MeshKit k, Vector3 at, Pal c, int v, MeshKit still, int body)
        {
            k.Push(at);
            if (body == 2) SlotDesk(k, c, v);
            else
            {
                k.Box(V(0, .3f, .06f), V(.62f, .6f, .48f), body == 1 ? c : Pal.Charcoal, .025f);
                k.Box(V(0, .31f, -.185f), V(.54f, .42f, .02f), Pal.Gold, .008f); k.Print("belly" + v, V(0, .31f, -.1965f), V(.49f, 0, 0), V(0, .37f, 0), Vector3.back, Sub.Screen);
                k.Box(V(0, .025f, .04f), V(.65f, .05f, .52f), Pal.Black, .01f);
                k.Push(V(0, .64f, -.1f), Quaternion.Euler(-14, 0, 0));
                k.Box(V(0, 0, 0), V(.62f, .08f, .38f), c, .025f); k.Box(V(0, .042f, -.02f), V(.52f, .012f, .24f), Pal.Charcoal, .005f);
                Pal[] btn = { Pal.Red, Pal.Yellow, Pal.Green, Pal.Blue, Pal.White };
                for (int i = 0; i < 5; i++) k.Cylinder(V(-.2f + i * .1f, .046f, -.06f), i == 4 ? .036f : .028f, .018f, btn[i], 10, .005f);
                k.Pop();
            }
            k.Push(V(0, .66f, .08f), Quaternion.Euler(5, 0, 0));
            if (body == 1) SlotArch(k, c, v); else k.Box(V(0, .31f, .02f), V(body == 2 ? .57f : .62f, .62f, .38f), c, .03f);
            k.Box(V(0, .33f, -.172f), V(.54f, .5f, .02f), Pal.Gold, .008f);
            var f = ScreenArt.Frame("slot"); still.Print("reel" + v, f.at, V(f.w, 0, 0), f.Rot * V(0, f.h, 0), f.Out, Sub.Screen);
            if (body == 0) SlotTower(k, c, v); else if (body == 2) SlotDisc(k, c, v);
            k.Pop();
            if (body != 2)
            {
                k.Push(V(.33f, .86f, .04f)); k.Push(Vector3.zero, Quaternion.Euler(0, 0, -90)); k.Cylinder(Vector3.zero, .05f, .03f, Pal.Gold, 12); k.Pop();
                k.Rod(V(.03f, 0, 0), V(.045f, .27f, -.07f), .013f, Pal.Steel, 6); k.Ellipsoid(V(.045f, .3f, -.078f), Vector3.one * .042f, Pal.Red, 12, 8); k.Pop();
            }
            if (GameMode.HouseEdge)
            {
                // Arka yüz çıplak kalmasın: ince koyu servis paneli, havalandırma çubukları ve kablo kapağı (#733).
                float zb = body == 2 ? .292f : .302f;
                k.Box(V(0, .32f, zb), V(.46f, .44f, .012f), Pal.Charcoal, .004f);
                for (int i = 0; i < 3; i++) k.Rod(V(-.16f, .44f - i * .06f, zb + .008f), V(.16f, .44f - i * .06f, zb + .008f), .008f, Pal.Black, 4);
                k.Box(V(0, .16f, zb + .006f), V(.16f, .09f, .01f), Pal.SteelDark, .003f);
            }
            k.Pop();
        }
        /// Işıklı tabela ve tepe lambası.
        static void SlotTower(MeshKit k, Pal c, int v)
        {
            k.Box(V(0, .73f, .03f), V(.66f, .24f, .34f), Pal.Charcoal, .035f); k.Box(V(0, .73f, -.142f), V(.6f, .2f, .02f), Pal.Gold, .008f);
            k.Print("marquee" + v, V(0, .73f, -.154f), V(.55f, 0, 0), V(0, .165f, 0), Vector3.back, Sub.Screen);
            k.Box(V(0, .87f, .03f), V(.5f, .05f, .26f), c, .02f); k.Cylinder(V(0, .89f, .03f), .055f, .03f, Pal.Gold, 12);
            var old = k.S; k.S = Sub.Glow; k.Lathe(new[] { P(.045f, .92f), P(.045f, .97f), P(.03f, .995f), P(0, 1f) }.Shift(0, 0, .03f, k), 12, Pal.GlowRed); EndShift(k); k.S = old;
        }
        /// Tepesi yuvarlak dolap, önünde kemeri dolanan ışıklı boru.
        static void SlotArch(MeshKit k, Pal c, int v)
        {
            const int n = 10; var o = new Vector2[n + 3]; var tube = new Vector3[n + 3];
            for (int i = 0; i <= n; i++) { float a = i * PI / n; o[i] = new(Cos(a) * .31f, .58f + Sin(a) * .23f); tube[i + 1] = V(Cos(a) * .287f, .58f + Sin(a) * .205f, -.176f); }
            o[n + 1] = new(-.31f, 0); o[n + 2] = new(.31f, 0); tube[0] = V(.287f, .08f, -.176f); tube[n + 2] = V(-.287f, .08f, -.176f);
            k.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0)); k.Slab(o, -.2f, .17f, c, .025f); k.Pop();
            var old = k.S; k.S = Sub.Glow; k.Tube(tube, .012f, Pal.GlowWarm, 6); k.S = old;
            k.Box(V(0, .67f, -.17f), V(.4f, .12f, .02f), Pal.Gold, .008f); k.Print("marquee" + v, V(0, .67f, -.1815f), V(.37f, 0, 0), V(0, .095f, 0), Vector3.back, Sub.Screen, new Rect(.12f, .3f, .76f, .4f));
        }
        /// İnce ayak, iki yanı saran levhalar ve öne uzanan geniş düğme paneli.
        static void SlotDesk(MeshKit k, Pal c, int v)
        {
            k.Box(V(0, .025f, .06f), V(.6f, .05f, .5f), Pal.Black, .01f); k.Box(V(0, .3f, .1f), V(.46f, .56f, .38f), Pal.Charcoal, .025f);
            k.Box(V(0, .34f, -.095f), V(.42f, .23f, .02f), Pal.Gold, .008f); k.Print("marquee" + v, V(0, .34f, -.1065f), V(.38f, 0, 0), V(0, .19f, 0), Vector3.back, Sub.Screen);
            foreach (int e in new[] { -1, 1 }) SidePanel(k, e * .3f, .05f, c, new(.53f, .28f), new(.53f, -.2f), new(.59f, -.35f), new(.625f, -.385f), new(.69f, -.39f), new(.735f, -.355f), new(.85f, -.19f), new(1.27f, -.1f), new(1.29f, -.08f), new(1.29f, .28f));
            k.Push(V(0, .65f, -.21f), Quaternion.Euler(-12, 0, 0)); k.Box(Vector3.zero, V(.56f, .08f, .36f), c, .02f); k.Box(V(0, .041f, 0), V(.53f, .012f, .32f), Pal.Charcoal, .005f);
            k.Cylinder(V(.16f, .045f, -.01f), .082f, .014f, Pal.Gold, 16, .005f); var old = k.S; k.S = Sub.Glow; k.Cylinder(V(.16f, .055f, -.01f), .064f, .026f, Pal.GlowRed, 16, .01f);
            for (int i = 0; i < 6; i++) k.Box(V(-.2f + i % 3 * .1f, .053f, i < 3 ? .055f : -.055f), V(.078f, .022f, .078f), i < 3 ? Pal.GlowWarm : Pal.GlowBlue, .008f);
            k.S = old; k.Pop();
        }
        /// Tepedeki yuvarlak tabela: oyunun simgesi, çevresinde ışıklı halka.
        static void SlotDisc(MeshKit k, Pal c, int v)
        {
            k.Box(V(0, .625f, .02f), V(.26f, .04f, .16f), Pal.Gold, .012f);
            k.Push(V(0, .803f, .02f), Quaternion.Euler(-90, 0, 0)); k.Lathe(new[] { P(0, -.05f), P(.17f, -.05f), P(.182f, -.035f), P(.182f, .035f), P(.17f, .05f), P(0, .05f) }, 20, (i, _) => i is 0 ? c : Pal.Gold);
            var old = k.S; k.S = Sub.Glow; k.Lathe(new[] { P(.17f, .052f), P(.148f, .054f) }, 20, Pal.GlowWarm); k.S = Sub.Screen;
            // belly resminin ortası (simge) yuvarlak kesilir; resim eni boyunun iki katı
            var r = PrintAtlas.Get("belly" + v); var p = new List<Vector3> { V(0, .056f, 0) }; var uv = new List<Vector2> { r.center }; var tri = new List<int>();
            for (int i = 0; i < 20; i++) { float a = i * PI / 10; p.Add(V(Sin(a) * .15f, .056f, Cos(a) * .15f)); uv.Add(r.center + new Vector2(Sin(a) * r.width * .245f, Cos(a) * r.height * .49f)); tri.AddRange(new[] { 0, i + 1, (i + 1) % 20 + 1 }); }
            k.Raw(p, uv, tri, Vector3.up); k.S = old; k.Pop();
        }

        // ---------- oturma ----------

        public static void StoolItem(Shape s) { Stool(s.k, Vector3.zero, 0, s.A, look: Look(s.d)); s.Seat(Vector3.zero, 0, .45f, SeatKind.Lounge); s.Foot(.42f, .48f, 0, -.02f); s.o.height = .7f; }
        public static void ChairItem(Shape s) { Chair(s.k, Vector3.zero, 0, s.A, s.B, Look(s.d)); s.Seat(Vector3.zero, 0, .43f, SeatKind.Lounge); s.Foot(.42f, .46f, 0, -.02f); s.o.height = .85f; }

        // Koltuk ve kanepenin oturan yüzü -z tarafına bakar.
        public static void Sofa(Shape s)
        {
            if (GameMode.HouseEdge && s.d.type == "armchair") { NewArmchair(s); return; }
            var k = s.k; float L = Max(s.L, .8f); int n = Max(1, RoundToInt((L - .3f) / .58f)); float inner = L - .3f, one = inner / n; Pal seam = Palette.Seam(s.A), grain = Palette.Grain(s.B);
            k.Box(V(0, .18f, 0), V(L - .06f, .17f, .68f), s.A, .05f); k.Box(V(0, .4f, .27f), V(L - .1f, .56f, .2f), s.A, .08f); Piping(k, V(0, .4f, .334f), Quaternion.identity, L - .16f, .5f, .06f, seam);
            // ahşap kasa: altta kuşak, kolçağın üstünde kapak, önünde çıta
            k.Box(V(0, .1f, 0), V(L - .03f, .035f, .7f), s.B, .01f);
            for (int e = -1; e <= 1; e += 2)
            {
                float x = e * (L / 2 - .08f); k.Box(V(x, .3f, -.01f), V(.17f, .4f, .68f), s.A, .07f); Piping(k, V(x, .3f, -.33f), Quaternion.identity, .13f, .36f, .05f, seam);
                k.Box(V(x, .508f, -.03f), V(.105f, .03f, .6f), s.B, .012f); k.Box(V(x, .305f, -.352f), V(.05f, .4f, .022f), s.B, .008f); k.Box(V(x, .305f, -.364f), V(.022f, .32f, .006f), grain, .002f);
            }
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * one; k.Box(V(x, .3f, -.07f), V(one - .015f, .14f, .56f), s.A, .05f); Piping(k, V(x, .345f, -.07f), Quaternion.Euler(90, 0, 0), one - .065f, .51f, .05f, seam);
                k.Push(V(x, .52f, .16f), Quaternion.Euler(10, 0, 0)); k.Box(Vector3.zero, V(one - .03f, .34f, .12f), s.A, .05f); Piping(k, V(0, 0, -.036f), Quaternion.identity, one - .08f, .29f, .04f, seam); Tufts(k, one - .13f, .15f, -.0605f, seam); k.Pop();
                s.Seat(V(x, 0, -.08f), 180, .38f, SeatKind.Lounge);
            }
            for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) { k.Lathe(new[] { P(0, 0), P(.021f, 0), P(.024f, .02f), P(.024f, .022f), P(.042f, .07f), P(.042f, .09f) }.Shift(x * (L / 2 - .09f), 0, z * .28f, k), 10, (i, _) => i < 3 ? Pal.Gold : s.B); EndShift(k); }
            s.Foot(L, .74f, 0, 0); s.o.height = .7f;
        }

        /// Biye: köşeleri yuvarlak dikdörtgen kordon. rot verilmezse -z'ye bakan yüzde durur.
        static void Piping(MeshKit k, Vector3 at, Quaternion rot, float w, float h, float corner, Pal c)
        {
            var o = MeshKit.RoundRect(w, h, corner, 3); var p = new Vector3[o.Length + 1]; for (int i = 0; i < p.Length; i++) p[i] = V(o[i % o.Length].x, o[i % o.Length].y, 0);
            k.Push(at, rot); k.Tube(p, .0065f, c, 5, false); k.Pop();
        }
        /// Kapitone sırt: üstte ve altta düğmeler, aralarında çapraz dikiş. w, h: düğmelerin yayıldığı alan, z: minderin ön yüzü.
        static void Tufts(MeshKit k, float w, float h, float z, Pal c)
        {
            int n = Max(2, RoundToInt(w / .17f)); float gap = w / n;
            for (int i = 0; i <= n; i++) k.Ellipsoid(V(-w / 2 + i * gap, h / 2, z), V(.013f, .013f, .007f), c, 8, 4);
            for (int i = 0; i < n; i++)
            {
                var low = V(-w / 2 + (i + .5f) * gap, -h / 2, z); k.Ellipsoid(low, V(.013f, .013f, .007f), c, 8, 4);
                for (int e = -1; e <= 1; e += 2) k.Rod(low, V(low.x + e * gap / 2, h / 2, z), .0028f, c, 4);
            }
        }

        public static void RoundTable(Shape s)
        {
            var k = s.k; float r = s.L / 2, h = .56f;
            k.Lathe(new[] { P(0, 0), P(r * .55f, 0), P(r * .56f, .02f), P(.06f, .06f), P(.04f, .12f), P(.04f, h - .1f), P(r * .5f, h - .05f), P(r - .02f, h - .045f), P(r, h - .025f), P(r - .015f, h), P(r * .74f, h), P(r * .66f, h), P(0, h) }, 28, (i, _) => i == 7 ? Pal.Gold : i is 2 or 10 ? Palette.Grain(s.B) : s.B);
            k.Lathe(new[] { P(0, h), P(.05f, h), P(.045f, h + .02f), P(.012f, h + .03f), P(.012f, h + .07f), P(0, h + .07f) }, 12, Pal.Gold);
            k.S = Sub.Glow; k.Lathe(new[] { P(.055f, h + .06f), P(.035f, h + .15f), P(0, h + .15f) }, 12, Pal.GlowWarm); k.S = Sub.Palette;
            s.Light(V(0, h + .3f, 0), Pal.GlowWarm, 2f, 1.1f); Glass(k, r * .5f, h, r * .2f, Pal.Orange); Glass(k, -r * .45f, h, -r * .25f, Pal.Red);
            int max = Max(2, FloorToInt(2 * PI * (r + .2f) / .55f)), n = s.SeatCount(3, max);
            for (int i = 0; i < n; i++) { float a = i * 2 * PI / n + PI; var p = V(Sin(a), 0, Cos(a)) * (r + .22f); SeatAt(s, p, a * Rad2Deg + 180, s.A, s.d.variant == 1, SeatKind.Lounge); }
            float f = 2 * r + (n > 0 ? .85f : 0); s.Foot(f, f); s.o.height = .75f;
        }

        public static void CoffeeTable(Shape s)
        {
            var k = s.k; float L = s.L, W = s.W;
            k.Slab(MeshKit.RoundRect(L, W, .08f), .26f, .32f, s.B); k.Slab(MeshKit.RoundRect(L - .12f, W - .12f, .05f), .318f, .326f, s.A, .002f);
            for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) k.Rod(V(x * (L / 2 - .07f), 0, z * (W / 2 - .07f)), V(x * (L / 2 - .1f), .27f, z * (W / 2 - .1f)), .022f, s.B, 8);
            Glass(k, -L * .25f, .326f, 0, Pal.Orange); Chips(k, L * .2f, .326f, .05f, 5, HouseChip(Pal.Red)); Chips(k, L * .2f + .07f, .326f, -.02f, 3, HouseChip(Pal.Blue)); Card(k, 0, .327f, -.04f, 20, 0);
            s.Foot(L, W); s.o.height = .45f;
        }

        // ---------- bar, kasa ----------

        /// House Edge'de bar tezgâhının ve taburesinin yüksekliği, metre (#690). Barmenin elleri ve basamağı da buradan okur (PersonReach). Eski modlar .82 ve .56 kalır.
        public const float BarTop = 1.08f, BarSeat = .74f;

        public static void Bar(Shape s)
        {
            if (GameMode.HouseEdge) { NewBar(s); return; }
            bool he = GameMode.HouseEdge; var k = s.k; float L = s.L, h = he ? BarTop : .82f, seat = he ? BarSeat : .56f, mid = h / 2 + .02f;
            if (he) UnderBar(k, L, h, s.B); else k.Box(V(0, h / 2, .1f), V(L - .06f, h - .04f, .46f), s.B, .02f);
            k.Slab(MeshKit.RoundRect(L, .66f, .08f).Move(0, .06f), h - .05f, h, Pal.WoodBlack, .012f);
            k.Box(V(0, .05f, .1f), V(L - .02f, .1f, .5f), Pal.WoodBlack, .015f); int p = Max(2, RoundToInt(L / .6f));
            for (int i = 0; i < p; i++) { float x = (i - (p - 1) / 2f) * (L - .12f) / p; k.Box(V(x, mid, -.135f), V((L - .12f) / p - .08f, h - .32f, .02f), s.A, .012f); }
            for (int i = 0; i <= p; i++) k.Box(V((i - p / 2f) * (L - .12f) / p, mid, -.132f), V(.034f, h - .2f, .012f), Palette.Grain(s.B), .004f); // panoların arasında açık çıtalar
            float rest = he ? .3f : .16f; k.Rod(V(-L / 2 + .05f, rest, -.22f), V(L / 2 - .05f, rest, -.22f), .018f, Pal.Gold); for (int i = 0; i <= p; i++) { float x = -L / 2 + .1f + i * (L - .2f) / p; k.Rod(V(x, rest, -.22f), V(x, rest - .03f, -.13f), .012f, Pal.Gold, 6); }
            float on = he ? BarMat(k, L, h) : h; Pal[] bc = { Pal.GreenDark, Pal.Orange, Pal.RedDark, Pal.Teal }; for (int i = 0; i < 3; i++) Bottle(k, -L / 2 + .22f + i * .11f, on, .24f, bc[i], 1, i + 1);
            if (HasBeerTaps) BeerTaps(k, L, h);
            else { k.Cylinder(V(L * .22f, h, .2f), .05f, .02f, Pal.Gold); k.Rod(V(L * .22f, h, .2f), V(L * .22f, h + .2f, .2f), .02f, Pal.Gold); k.Rod(V(L * .22f, h + .19f, .2f), V(L * .22f, h + .19f, .08f), .014f, Pal.Gold, 6); k.Rod(V(L * .22f, h + .2f, .2f), V(L * .22f, h + .31f, .23f), .016f, Pal.Red, 6); }
            int max = Max(1, FloorToInt(L / .5f)), n = s.SeatCount(FloorToInt(L / .72f), max);
            for (int i = 0; i < n; i++) { float x = (i - (n - 1) / 2f) * L / n; Stool(k, V(x, 0, -.52f), 0, s.A, seat); if (he) Ring(k, V(x, .3f, -.52f), .13f, .13f, .012f, Pal.Gold); s.Seat(V(x, 0, -.52f), 0, seat + .01f, SeatKind.Bar); if (i % 2 == 0) Glass(k, x + .08f, h, -.1f, i % 4 == 0 ? Pal.Orange : Pal.Red); }
            if (he) BarTopProps(k, L, h, n);
            s.Seat(V(0, 0, .72f), 180, 0, SeatKind.Bartender); s.Foot(L, 1.75f, 0, .1f); s.o.height = h + .23f;
        }

        /// Siyah bar tezgâhının üstündeki servis gereçleri: pirinç kenar şeridi, musluk damlama matı, bardak altlıkları, shaker ve limon kabı (#733).
        static void BarTopProps(MeshKit k, float L, float h, int seats)
        {
            // ön kenar pirinç şeridi
            k.Box(V(0, h - .025f, -.272f), V(L - .14f, .016f, .01f), Pal.Gold, .003f);
            // musluk önü siyah lastik damlama matı ve paslanmaz ızgara
            if (!HasBeerTaps)
            {
                float tx = L * .22f;
                k.Box(V(tx, h + .005f, .08f), V(.24f, .01f, .16f), Pal.Black, .004f);
                for (int i = 0; i < 4; i++) k.Box(V(tx - .084f + i * .056f, h + .011f, .08f), V(.016f, .005f, .13f), Pal.Steel, .002f);
                Glass(k, tx - .17f, h, .08f, Pal.Yellow);
            }
            // müşteri tarafında bardak altlıkları
            for (int i = 0; i < seats; i++)
            {
                float x = (i - (seats - 1) / 2f) * L / seats;
                float cx = i % 2 == 0 ? x + .08f : x;
                k.Box(V(cx, h + .003f, -.12f), V(.095f, .006f, .095f), Pal.Gold, .002f);
                k.Box(V(cx, h + .005f, -.12f), V(.082f, .005f, .082f), Pal.RedDark, .002f);
            }
            // ortada shaker ve limon-misket kabı
            if (L >= 2f)
            {
                float mx = -.04f;
                k.Box(V(mx + .08f, h + .022f, .18f), V(.22f, .042f, .11f), Pal.Charcoal, .008f);
                for (int i = 0; i < 3; i++) k.Box(V(mx + .01f + i * .07f, h + .042f, .18f), V(.055f, .022f, .078f), i == 1 ? Pal.Green : Pal.Yellow, .006f);
                k.Push(V(mx - .11f, h, .18f));
                k.Lathe(new[] { P(0, 0), P(.03f, 0), P(.04f, .12f), P(.032f, .165f), P(.022f, .19f), P(0, .195f) }, 12, Pal.SteelBright);
                k.Pop();
            }
            // sağ uçta küçük menü / peçete standı
            if (L >= 2.4f)
            {
                float rx = L / 2 - .24f;
                k.Box(V(rx, h + .01f, .14f), V(.14f, .02f, .08f), Pal.WoodDark, .004f);
                k.Push(V(rx, h + .085f, .14f), Quaternion.Euler(14, 0, 0));
                k.Box(Vector3.zero, V(.12f, .14f, .012f), Pal.Cream, .003f);
                k.Box(V(0, .035f, -.007f), V(.08f, .016f, .004f), Pal.RedDark, .001f);
                k.Pop();
            }
        }

        /// Şişelerin altındaki oluklu lastik mat, yanında peçetelik ve pipetler. Şişelerin duracağı yüksekliği döner.
        static float BarMat(MeshKit k, float L, float h)
        {
            float x = -L / 2 + .33f; k.Box(V(x, h + .006f, .24f), V(.4f, .012f, .2f), Pal.Black, .005f);
            for (int i = 0; i < 7; i++) k.Box(V(x - .165f + i * .055f, h + .013f, .24f), V(.018f, .006f, .18f), Pal.Charcoal, .002f);
            float nx = x + .31f; k.Box(V(nx, h + .012f, .25f), V(.13f, .024f, .13f), Pal.Steel, .005f);
            for (int i = 0; i < 4; i++) k.Box(V(nx, h + .03f + i * .011f, .25f), V(.105f, .009f, .105f), i % 2 == 0 ? Pal.White : Pal.Cream, .002f);
            float px = nx + .13f; k.Cylinder(V(px, h, .27f), .028f, .07f, Pal.SteelDark, 10, .004f);
            for (int i = 0; i < 4; i++) { float a = i * PI / 2 + .4f; k.Rod(V(px + Cos(a) * .008f, h + .04f, .27f + Sin(a) * .008f), V(px + Cos(a) * .026f, h + .135f, .27f + Sin(a) * .026f), .0045f, i % 2 == 0 ? Pal.Red : Pal.White, 5); }
            return h + .015f;
        }

        /// Barmenin çalıştığı arka yüz: açık niş, buz haznesi, lavabo ve damlalık, bardak rafı, önde şişe rayı. Arkadan ve kamera dönünce görünür.
        static void UnderBar(MeshKit k, float L, float h, Pal wood)
        {
            // ön yüz, iki yan ve nişin rafı
            k.Box(V(0, h / 2, -.045f), V(L - .06f, h - .04f, .17f), wood, .02f);
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * (L / 2 - .065f), h / 2, .15f), V(.07f, h - .04f, .36f), wood, .016f);
            float inner = L - .22f, top = h - .1f; k.Box(V(0, .33f, .17f), V(inner, .025f, .29f), Pal.Steel, .005f);
            // paslanmaz tezgâh: gözlerin çevresi dolu, içi koyu
            float ice = -inner * .31f, sink = inner * .08f, drain = inner * .36f, z = .27f;
            k.Box(V(0, top - .1f, z), V(inner, .2f, .32f), Pal.Steel, .01f);
            foreach (float x in new[] { -inner / 2 + .03f, inner / 2 - .03f }) k.Rod(V(x, .1f, .4f), V(x, top - .18f, .4f), .014f, Pal.SteelDark, 6);
            void Well(float x, float w, float d, Pal inside) { k.Box(V(x, top + .004f, z + .03f), V(w + .03f, .014f, d + .03f), Pal.LightGray, .004f); k.Box(V(x, top + .008f, z + .03f), V(w, .012f, d), inside, .002f); }
            float iw = Min(.5f, inner * .26f); Well(ice, iw, .2f, Pal.SteelDark);
            int cubes = RoundToInt(iw / .05f); // buz küpleri: her biri biraz dönük
            for (int i = 0; i < cubes; i++) for (int r = 0; r < 3; r++) { k.Push(V(ice - iw / 2 + .03f + i * (iw - .06f) / (cubes - 1), top + .018f + (i * 3 + r) % 3 * .007f, z - .035f + r * .065f), Quaternion.Euler((i * 31 + r * 17) % 40 - 20, (i * 47 + r * 71) % 90, 0)); k.Box(Vector3.zero, Vector3.one * .042f, (i + r) % 3 == 0 ? Pal.White : Pal.MirrorBlue, .006f); k.Pop(); }
            k.Push(V(ice + iw * .2f, top + .05f, z + .03f), Quaternion.Euler(0, 35, 18)); k.Cylinder(V(0, 0, 0), .035f, .045f, Pal.LightGray, 10, .004f); k.Rod(V(.03f, .025f, 0), V(.15f, .035f, 0), .009f, Pal.LightGray, 6); k.Pop(); // kürek
            float sw = Min(.2f, inner * .1f); foreach (float x in new[] { sink - sw * .62f, sink + sw * .62f }) Well(x, sw, .19f, Pal.DarkGray);
            k.Tube(new[] { V(sink, top, z - .1f), V(sink, top + .1f, z - .1f), V(sink, top + .125f, z - .06f), V(sink, top + .1f, z - .01f) }, .011f, Pal.LightGray, 7);
            float dw = Min(.42f, inner * .22f); for (int i = 0; i < 8; i++) k.Box(V(drain - dw / 2 + i * dw / 7, top + .004f, z + .03f), V(.014f, .01f, .2f), Pal.LightGray, .002f); // oluklu damlalık
            for (int i = 0; i < 4; i++) Goblet(k, V(drain - dw * .36f + i * dw * .24f, top + .008f, z + .01f + i % 2 * .07f));
            // rafta ters duran bardaklar ve kasa
            int glasses = Max(4, FloorToInt(inner / .11f)); for (int i = 0; i < glasses; i++) Goblet(k, V(-inner / 2 + .07f + i * (inner - .14f) / (glasses - 1), .343f, .2f + i % 2 * .07f));
            // şişe rayı: dizin önünde, boğazlar yukarı
            float rail = Min(1.1f, inner * .46f), ry = top - .3f, rz = .47f; Pal[] c = { Pal.GreenDark, Pal.Orange, Pal.Yellow, Pal.RedDark, Pal.Teal, Pal.Purple, Pal.Navy };
            k.Box(V(ice, ry, rz), V(rail, .015f, .11f), Pal.SteelDark, .004f); k.Box(V(ice, ry + .055f, rz + .05f), V(rail, .02f, .012f), Pal.LightGray, .004f); foreach (int e in new[] { -1, 1 }) k.Box(V(ice + e * (rail / 2 - .006f), ry + .035f, rz), V(.012f, .085f, .11f), Pal.LightGray, .004f);
            int b = Max(3, FloorToInt(rail / .115f)); for (int i = 0; i < b; i++) Bottle(k, ice - rail / 2 + .06f + i * (rail - .12f) / (b - 1), ry + .008f, rz - .005f, c[i % c.Length], .92f, 1 + i % 3);
        }
        /// Ağzı aşağı duran küçük bardak.
        static void Goblet(MeshKit k, Vector3 at) { var old = k.S; k.S = Sub.Glass; k.Push(at); k.Lathe(new[] { P(.033f, 0), P(.027f, .085f), P(0, .088f) }, 9, Pal.White); k.Pop(); k.S = old; }

        public static void BarShelf(Shape s)
        {
            var k = s.k; float L = s.L; k.Box(V(0, 1f, .13f), V(L, 2f, .06f), s.B, .015f); k.Box(V(0, .4f, 0), V(L, .8f, .32f), s.B, .02f); k.Box(V(0, .82f, -.01f), V(L + .04f, .04f, .36f), Pal.WoodBlack, .01f); k.Box(V(0, 2.02f, .02f), V(L + .06f, .08f, .3f), s.B, .02f);
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * (L / 2 - .03f), 1.4f, .02f), V(.06f, 1.2f, .26f), s.B, .012f);
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * L / 4, .42f, -.165f), V(L / 2 - .1f, .6f, .02f), Pal.WoodMid, .012f);
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * L / 4, .42f, -.174f), V(L / 2 - .2f, .5f, .008f), Pal.GrainMid, .003f);
            bool gold = InCasino;
            if (gold)
            {
                k.Box(V(0, 1.41f, .095f), V(L - .14f, 1.1f, .012f), Pal.MirrorBlue, .003f); // ayna
                for (int e = -1; e <= 1; e += 2) k.Box(V(e * (L / 2 - .064f), 1.41f, .085f), V(.018f, 1.12f, .016f), Pal.Gold, .004f);
                k.Box(V(0, 2.02f, -.133f), V(L + .064f, .03f, .012f), Pal.Gold, .004f);
            }
            else { int planks = Max(2, RoundToInt(L / .4f)); float one = (L - .14f) / planks; for (int i = 0; i < planks; i += 2) k.Box(V((i - (planks - 1) / 2f) * one, 1.41f, .098f), V(one - .006f, 1.1f, .008f), Palette.Grain(s.B), .002f); }
            Pal[] c = { Pal.GreenDark, Pal.Orange, Pal.RedDark, Pal.Teal, Pal.Yellow, Pal.Navy, Pal.Purple };
            for (int r = 0; r < 3; r++)
            {
                float y = .84f + r * .38f, end = L / 2 - .1f; if (r > 0) k.Box(V(0, y - .01f, .02f), V(L - .1f, .025f, .22f), Pal.WoodLight, .006f);
                if (r > 0 && gold) k.Box(V(0, y - .01f, -.094f), V(L - .1f, .029f, .01f), Pal.Gold, .003f);
                k.S = Sub.Glow; k.Box(V(0, y + .33f, gold ? .078f : .095f), V(L - .14f, .012f, .01f), Pal.GlowWarm, .002f); k.S = Sub.Palette;
                if (r == 0) { BarGlasses(k, -end, end, y, gold); continue; }
                // aynı biçimden iki ya da üç şişe yan yana, sonra bir boşluk
                float x = -end;
                for (int g = r; ; g++)
                {
                    int kind = (g * 3 + r) % 4, count = 2 + (g + r) % 2; float step = kind == 1 ? .115f : kind == 3 ? .1f : kind == 2 ? .078f : .09f;
                    if (x + count * step > end + .02f) { if (x + step <= end + .02f) Bottle(k, x + step / 2, y, .02f, c[(g * 3 + r) % 7], 1, 2, gold); break; }
                    for (int i = 0; i < count; i++) Bottle(k, x + (i + .5f) * step, y, .02f + (i % 2) * .025f, c[(g * 3 + r * 2 + i / 2 * 2) % 7], .97f + (g * 5 + i) % 3 * .05f, kind, gold);
                    x += count * step + .045f;
                }
            }
            s.Light(V(0, 1.4f, -.35f), Pal.GlowWarm, 2.4f, 1.2f); s.Foot(L + .04f, .36f); s.o.height = 2.05f;
        }

        /// Rafın altı: bardaklar öbek öbek, aralarında buzluk ve havlu.
        static void BarGlasses(MeshKit k, float from, float to, float y, bool gold)
        {
            const float wide = .27f; int n = Max(1, FloorToInt((to - from + .06f) / wide));
            for (int i = 0; i < n; i++)
            {
                float x = from + (to - from) * (i + .5f) / n;
                switch (i % 4)
                {
                    case 0: for (int a = 0; a < 6; a++) Tumbler(k, x + (a % 3 - 1) * .072f, y, .055f - a / 3 * .078f); break;
                    case 1: IceBucket(k, x - .03f, y, .01f, gold ? Pal.Gold : Pal.Steel); Tumbler(k, x + .075f, y, -.02f); break;
                    case 2: for (int a = 0; a < 5; a++) Goblet(k, x + (a - 2) * .056f, y, a % 2 == 0 ? .05f : -.025f); break;
                    default: Towel(k, x - .02f, y, .02f, gold ? Pal.Gold : Pal.RedDark); break;
                }
            }
        }

        public static void Cashier(Shape s)
        {
            if (GameMode.HouseEdge) { NewCashier(s); return; }
            var k = s.k; float L = s.L, h = .84f;
            k.Box(V(0, h / 2, 0), V(L, h, .3f), s.B, .02f); k.Box(V(0, .06f, 0), V(L + .03f, .12f, .34f), Pal.WoodBlack, .015f); k.Box(V(0, h + .02f, -.04f), V(L + .06f, .05f, .46f), Pal.WoodMid, .015f);
            int p = Max(2, RoundToInt(L / .75f)); for (int i = 0; i < p; i++) { float x = (i - (p - 1) / 2f) * L / p; k.Box(V(x, .46f, -.155f), V(L / p - .14f, .5f, .02f), Pal.WoodMid, .012f); k.Box(V(x, .46f, -.165f), V(L / p - .24f, .38f, .02f), Palette.Grain(s.B), .01f); }
            float y0 = h + .04f, y1 = 1.52f; k.Rod(V(-L / 2, y1, 0), V(L / 2, y1, 0), .024f, Pal.Gold); k.Rod(V(-L / 2, y0 + .02f, 0), V(L / 2, y0 + .02f, 0), .016f, Pal.Gold);
            int win = Max(1, RoundToInt(L / 1.4f)); var open = new List<float>(); for (int i = 0; i < win; i++) open.Add((i - (win - 1) / 2f) * L / win);
            int bars = Max(6, RoundToInt(L / .11f)); for (int i = 0; i <= bars; i++) { float x = -L / 2 + i * L / bars; float low = y0; foreach (var o in open) if (Abs(x - o) < .24f) low = y0 + .26f + .0f; k.Rod(V(x, low, 0), V(x, y1, 0), i % 6 == 0 && low == y0 ? .02f : .011f, Pal.Gold, 6); }
            for (int w = 0; w < open.Count; w++)
            {
                float o = open[w];
                var arc = new Vector3[11]; for (int i = 0; i < 11; i++) { float a = PI * i / 10; arc[i] = V(o - Cos(a) * .25f, y0 + .06f + Sin(a) * .22f, 0); } k.Tube(arc, .018f, Pal.Gold);
                k.Rod(V(o - .25f, y0, 0), V(o - .25f, y0 + .07f, 0), .018f, Pal.Gold); k.Rod(V(o + .25f, y0, 0), V(o + .25f, y0 + .07f, 0), .018f, Pal.Gold);
                Chips(k, o + .12f, y0, -.17f, 6, HouseChip(Pal.Red)); Chips(k, o + .19f, y0, -.15f, 4, HouseChip(Pal.Blue));
                if (GameMode.HouseEdge || w % 2 == 0) s.Seat(V(o, 0, .42f), 180, 0, SeatKind.Cashier); s.Seat(V(o, 0, -.6f), 0, 0, SeatKind.Stand);
            }
            // güvenlik camı: pencere kemerlerinin üstünden korkuluğa kadar, parmaklığın önünde
            k.S = Sub.Glass; k.Box(V(0, (y0 + .32f + y1) / 2, -.028f), V(L - .08f, y1 - y0 - .34f, .006f), Pal.GlassClear, .002f); k.S = Sub.Palette;
            foreach (float o in open) TellerDesk(k, o, y0);
            k.Box(V(0, y1 + .17f, 0), V(1f, .3f, .05f), Pal.Gold, .015f);
            foreach (int e in new[] { -1, 1 }) k.Print("cashier", V(0, y1 + .17f, e * .027f), V(-e * .94f, 0, 0), V(0, .24f, 0), Vector3.forward * e); // kamera bankoyu arkadan görür
            CashierSides(s, h, y0, y1);
        }

        static void CashierSides(Shape s, float h, float y0, float y1)
        {
            var k = s.k; float L = s.L;
            for (int e = -1; e <= 1; e += 2)
            {
                k.Rod(V(e * L / 2, y0, 0), V(e * L / 2, y1 + .06f, 0), .035f, Pal.Gold);
                // İki uçta kabin derinliği veren yan paneller: kasiyere, ön cama ve misafir tarafına girmez.
                k.Box(V(e * (L / 2 - .03f), h / 2, .33f), V(.06f, h, .62f), s.B, .016f);
                k.Box(V(e * (L / 2 - .025f), .06f, .405f), V(.08f, .12f, .5f), Pal.WoodBlack, .014f);
                k.Box(V(e * (L / 2 - .025f), h + .02f, .42f), V(.11f, .05f, .48f), Pal.WoodMid, .014f);
                k.Box(V(e * (L / 2 + .005f), .46f, .39f), V(.016f, .5f, .4f), Pal.WoodMid, .01f);
                k.Box(V(e * (L / 2 + .011f), .46f, .39f), V(.012f, .38f, .3f), Palette.Grain(s.B), .008f);
                k.Rod(V(e * L / 2, y0, .64f), V(e * L / 2, y1 + .06f, .64f), .03f, Pal.Gold);
                k.Rod(V(e * L / 2, y1, 0), V(e * L / 2, y1, .64f), .024f, Pal.Gold);
                k.Rod(V(e * L / 2, y0 + .02f, 0), V(e * L / 2, y0 + .02f, .64f), .016f, Pal.Gold);
                for (int i = 1; i <= 4; i++) k.Rod(V(e * L / 2, y0, i * .128f), V(e * L / 2, y1, i * .128f), .011f, Pal.Gold, 6);
                k.S = Sub.Glass; k.Box(V(e * (L / 2 - .026f), (y0 + .06f + y1 - .02f) / 2, .33f), V(.006f, y1 - y0 - .08f, .54f), Pal.GlassClear, .002f); k.S = Sub.Palette;
            }
            s.Foot(L + .06f, 1.5f, 0, .02f); s.o.nav = new List<Rect> { new(-L / 2, -.25f, L, .45f) }; s.o.height = 1.85f;
        }

        /// Bir pencerenin tezgâhı: kasiyere bakan yazar kasa, banknot ve bozukluk çekmecesi, camın altından geçen para kabı.
        static void TellerDesk(MeshKit k, float o, float y, bool compact = false)
        {
            k.Push(V(o - .36f, y, .1f));
            k.Box(V(0, .045f, 0), V(.25f, .09f, .17f), Pal.Charcoal, .012f); k.Box(V(0, .03f, .086f), V(.22f, .045f, .008f), Pal.SteelDark, compact ? 0 : .003f);
            for (int i = 0; i < 12; i++) k.Box(V(-.075f + i % 4 * .036f, .094f, .055f - i / 4 * .03f), V(.026f, .012f, .02f), i % 4 == 3 ? Pal.Orange : Pal.Cream, compact ? 0 : .003f);
            k.Rod(V(0, .08f, -.05f), V(0, .16f, -.05f), .014f, Pal.SteelDark, 6);
            k.Push(V(0, .2f, -.045f), Quaternion.Euler(-14, 0, 0)); k.Box(Vector3.zero, V(.24f, .15f, .022f), Pal.Black, compact ? 0 : .008f); k.S = Sub.Glow; k.Box(V(0, 0, .012f), V(.2f, .11f, .004f), Pal.GlowGreen, compact ? 0 : .001f); k.S = Sub.Palette; k.Pop();
            k.Pop();
            k.Push(V(o + .36f, y, .1f));
            k.Box(V(0, .012f, 0), V(.27f, .024f, .17f), Pal.WoodBlack, compact ? 0 : .005f);
            for (int i = 0; i < 4; i++) k.Box(V(-.09f + i * .06f, .024f + (3 + i * 2 % 5) * .004f, .02f), V(.05f, (3 + i * 2 % 5) * .008f, .1f), i % 2 == 0 ? Pal.FeltGreen : Pal.Leaf, compact ? 0 : .002f);
            for (int i = 0; i < 4; i++) k.Cylinder(V(-.09f + i * .06f, .024f, -.06f), .02f, .016f + i % 3 * .008f, i % 2 == 0 ? Pal.Gold : Pal.Steel, compact ? 6 : 10, compact ? 0 : .002f);
            k.Pop();
            if (compact) { CashTray(k, o); return; }
            k.Box(V(o - .06f, y + .004f, -.03f), V(.2f, .008f, .2f), Pal.Steel, .003f); foreach (float e in new[] { -.1f, .1f }) k.Box(V(o - .06f + e, y + .012f, -.03f), V(.012f, .024f, .2f), Pal.Steel, .003f);
        }

        /// Kasa odasında kamera kasanın arkasını ve menteşe yanını görür: dört yüzün dördü de çerçeveli ve perçinlidir.
        public static void Safe(Shape s)
        {
            if (GameMode.HouseEdge) { NewSafe(s); return; }
            var k = s.k; const float H = 1.16f, low = .12f, front = -.27f; Pal c = s.A, dk = c == Pal.SteelDark ? Pal.Charcoal : Pal.SteelDark, trim = c == Pal.Gold ? Pal.Steel : Pal.Gold; float mid = (low + H) / 2, tall = H - low;
            // ayaklar, kaide, gövde ve kapak taşı
            for (int x = -1; x <= 1; x += 2) for (int z = 0; z < 2; z++) k.Cylinder(V(x * .33f, 0, z == 0 ? front + .07f : .28f), .055f, .07f, trim, 12, .012f);
            k.Box(V(0, .09f, .04f), V(.84f, .07f, .66f), Pal.Charcoal, .015f); k.Box(V(0, mid, .04f), V(.78f, tall, .62f), c, .03f);
            k.Box(V(0, H + .02f, .04f), V(.84f, .05f, .66f), dk, .018f); k.Box(V(0, H - .012f, .04f), V(.8f, .014f, .635f), trim, .004f);
            // iki yan ve arka: gömme pano, kalın çerçeve, köşelerde perçin
            for (int f = 0; f < 3; f++)
            {
                float yaw = f == 0 ? 90 : f == 1 ? 180 : 270, w = f == 1 ? .78f : .62f, d = f == 1 ? .31f : .39f;
                k.Push(V(0, mid, .04f), yaw); SafeFrame(k, w - .02f, tall - .03f, -d, dk, trim);
                if (f == 1) { k.Box(V(0, .22f, -d - .006f), V(.3f, .12f, .012f), trim, .004f); k.Box(V(0, .22f, -d - .013f), V(.26f, .085f, .006f), dk, .002f); }
                else for (int e = -1; e <= 1; e += 2) k.Box(V(e * .12f, 0, -d - .004f), V(.03f, tall - .24f, .012f), dk, .004f);
                Gleam(k, c, f == 1 ? -.2f : 0, -.1f, -d - .0005f); k.Pop();
            }
            // kapı: kasadan taşan kalın levha, çerçevesi ve içinde gömme pano
            k.Push(V(0, mid, 0)); SafeFrame(k, .76f, tall - .03f, front, dk, trim); k.Pop();
            k.Box(V(0, mid, front - .045f), V(.6f, tall - .15f, .09f), c, .022f); k.Box(V(0, mid, front - .091f), V(.5f, tall - .25f, .012f), dk, .005f); k.Box(V(0, mid, front - .097f), V(.47f, tall - .28f, .012f), c, .005f);
            k.Push(V(0, mid, 0)); Gleam(k, c, -.13f, -.2f, front - .1035f); k.Pop();
            // çevirme kolu
            k.Push(V(.03f, mid - .06f, front - .1f), Quaternion.Euler(-90, 0, 0)); k.Lathe(new[] { P(0, 0), P(.075f, 0), P(.075f, .012f), P(.04f, .02f), P(.04f, .05f), P(.03f, .066f), P(0, .07f) }, 16, trim);
            Ring(k, V(0, .045f, 0), .15f, .15f, .015f, trim, 24, 8); for (int i = 0; i < 5; i++) { float a = i * 2 * PI / 5; k.Rod(V(0, .045f, 0), V(Sin(a) * .15f, .045f, Cos(a) * .15f), .011f, trim, 6); k.Ellipsoid(V(Sin(a) * .165f, .045f, Cos(a) * .165f), Vector3.one * .02f, Pal.Black, 8, 6); } k.Pop();
            // şifre kadranı: beyaz çizgili siyah disk, üstünde işaret
            SafeDial(k, mid, front, trim);
            // menteşeler yandan da görünür
            for (int i = -1; i <= 1; i++) { float y = mid + i * .36f; k.Cylinder(V(-.365f, y - .08f, front - .045f), .034f, .16f, dk, 12); k.Cylinder(V(-.365f, y - .095f, front - .045f), .022f, .19f, trim, 10); k.Box(V(-.3f, y, front - .07f), V(.13f, .09f, .05f), dk, .01f); }
            s.Foot(.84f, .78f, 0, -.02f); s.o.height = 1.2f;
        }

        static void SafeDial(MeshKit k, float mid, float front, Pal trim)
        {
            k.Push(V(.03f, mid + .29f, front - .1f), Quaternion.Euler(-90, 0, 0)); k.Lathe(new[] { P(0, 0), P(.075f, 0), P(.075f, .014f), P(.062f, .02f) }, 20, trim); k.Lathe(new[] { P(.062f, .012f), P(.06f, .03f), P(.03f, .034f), P(.026f, .055f), P(0, .057f) }, 20, Pal.Black);
            for (int i = 0; i < 12; i++) { k.Push(Vector3.zero, i * 30); k.Box(V(0, .0325f, .047f), V(.006f, .004f, i % 3 == 0 ? .022f : .012f), Pal.White, .001f); k.Pop(); } k.Pop(); k.Box(V(.03f, mid + .38f, front - .102f), V(.014f, .03f, .01f), Pal.Red, .003f);
        }

        /// Cilalı çelikteki parıltı: eğik iki açık çizgi, aynadakiler gibi. Boyalı kasada yoktur.
        static void Gleam(MeshKit k, Pal metal, float x, float y, float z)
        {
            if (metal is not (Pal.Steel or Pal.SteelDark)) return;
            k.Push(V(x, y, z), Quaternion.Euler(0, 0, -35)); k.Box(Vector3.zero, V(.036f, .26f, .003f), Pal.SteelBright, .0008f); k.Box(V(.05f, 0, 0), V(.014f, .2f, .003f), Pal.SteelBright, .0008f); k.Pop();
        }

        /// Kasanın bir yüzü: dört kalın çıta ve köşelerde perçinler. z: yüzün düzlemi, ön -z.
        static void SafeFrame(MeshKit k, float w, float h, float z, Pal bar, Pal rivet)
        {
            const float b = .07f;
            for (int e = -1; e <= 1; e += 2)
            {
                k.Box(V(e * (w - b) / 2, 0, z - .008f), V(b, h, .028f), bar, .009f); k.Box(V(0, e * (h - b) / 2, z - .008f), V(w - b, b, .028f), bar, .009f);
                for (int y = -1; y <= 1; y++) k.Ellipsoid(V(e * (w - b) / 2, y * (h - b) / 2, z - .022f), V(.016f, .016f, .009f), rivet, 8, 5);
            }
        }

        // ---------- sahne ----------

        public static void Stage(Shape s)
        {
            var k = s.k; float L = s.L, W = s.W, c = Min(L * .22f, W * .4f), h = .28f;
            var o = new[] { new Vector2(L / 2, W / 2), new(-L / 2, W / 2), new(-L / 2, -W / 2 + c), new(-L / 2 + c, -W / 2), new(L / 2 - c, -W / 2), new(L / 2, -W / 2 + c) };
            k.Loft(o, new[] { P(0, 0), P(0, h - .05f), P(.03f, h - .045f), P(.03f, h - .005f), P(.02f, h) }, i => i < 1 ? Pal.WoodDark : i < 4 ? Pal.Gold : s.B, false, true, 20);
            int planks = Max(3, RoundToInt(W / .3f)); for (int i = 1; i < planks; i++) { float z = -W / 2 + i * W / planks, inset = z < -W / 2 + c ? c - (z + W / 2) : 0; k.Box(V(0, h + .0005f, z), V(L - 2 * inset - .02f, .003f, .012f), Pal.WoodMid, .0005f); }
            int n = Max(3, RoundToInt((L - 2 * c) / .5f)); for (int i = 0; i < n; i++) { float x = Lerp(-L / 2 + c + .1f, L / 2 - c - .1f, n == 1 ? .5f : i / (n - 1f)); k.Push(V(x, h, -W / 2 + .1f), Quaternion.Euler(-30, 0, 0)); k.Cylinder(V(0, 0, 0), .05f, .05f, Pal.Charcoal, 10); k.S = Sub.Glow; k.Cylinder(V(0, .05f, 0), .038f, .006f, Pal.GlowWarm, 10, .001f); k.S = Sub.Palette; k.Pop(); }
            // basamaklar kesik ön köşelerin boşluğundadır: platformun kapladığı yerden taşmaz, önüne konan eşyayla iç içe geçmez
            // basamağın üstü ters renk ahşaptır, uzaktan da seçilsin
            float tread = Min(.24f, c * .3f); var step = s.B is Pal.WoodDark or Pal.WoodBlack or Pal.WoodRed ? Pal.WoodLight : Pal.WoodDark;
            for (int e = -1; e <= 1; e += 2) for (int i = 2; i >= 1; i--)
            {
                float d = tread * i * Sqrt(2), top = h * (3 - i) / 3; var a = new Vector2(e * L / 2, -W / 2 + c); var b = new Vector2(e * (L / 2 - c), -W / 2);
                k.Loft(new[] { a, a + new Vector2(0, -d), b + new Vector2(e * d, 0), b }, new[] { P(-.004f, 0), P(-.004f, top - .03f), P(0, top - .026f), P(0, top - .006f), P(-.008f, top) }, x => x < 1 ? Pal.WoodBlack : x < 4 ? Pal.Gold : step, false, true, 20);
            }
            s.Light(V(0, 1.7f, 0), Pal.GlowWarm, Max(L, W) * .9f, 3.5f); s.Foot(L, W); s.o.height = h;
        }

        public static void StageCurtain(Shape s)
        {
            var k = s.k; float L = s.L, H = 2.9f; Pal a = s.A, b = a == Pal.Red ? Pal.RedDark : a;
            for (int e = -1; e <= 1; e += 2) { k.Box(V(e * (L / 2 - .12f), H / 2, 0), V(.24f, H, .3f), s.B, .03f); k.Box(V(e * (L / 2 - .12f), .1f, 0), V(.32f, .2f, .38f), s.B, .03f); k.Box(V(e * (L / 2 - .12f), H - .1f, 0), V(.32f, .12f, .38f), s.B, .03f); }
            k.Box(V(0, H + .1f, 0), V(L + .1f, .3f, .36f), s.B, .04f); k.Box(V(0, H + .28f, 0), V(L * .5f, .12f, .3f), s.B, .04f); float i0 = L / 2 - .24f;
            k.Cloth(-i0, i0, H, _ => .02f, .06f, .035f, .2f, b, Pal.RedDark); k.Cloth(-i0, -i0 + L * .2f, H, t => .05f + .35f * t, -.06f, .05f, .16f, a, b); k.Cloth(i0 - L * .2f, i0, H, t => .4f - .35f * t, -.06f, .05f, .16f, a, b);
            int sw = Max(2, RoundToInt(L / 1.2f)); k.Cloth(-i0, i0, H, t => H - .32f - .3f * Abs(Sin(t * PI * sw)), -.11f, .03f, .14f, a, b);
            for (int i = 0; i <= sw * 8; i++) { float t = i / (sw * 8f); k.Ellipsoid(V(Lerp(-i0, i0, t), H - .33f - .3f * Abs(Sin(t * PI * sw)), -.12f), Vector3.one * .025f, Pal.Gold, 6, 5); }
            // hoparlörler direklerde, baş hizasının üstünde: sahnede ve önünde yer kaplamaz
            for (int e = -1; e <= 1; e += 2) Speaker(k, V(e * (L / 2 - .12f), 2.12f, -.16f), -e * 14);
            s.Foot(L, .4f); s.o.height = 3.2f;
        }

        /// Direğe asılı hoparlör: iki bas konisi, tiz ve pirinç köşeler. at: arkasının ortası, ön -z. Hafifçe aşağı ve sahnenin ortasına bakar.
        static void Speaker(MeshKit k, Vector3 at, float yaw)
        {
            for (int y = -1; y <= 1; y += 2) k.Rod(at + V(0, y * .16f, .02f), at + V(0, y * .16f, -.06f), .016f, Pal.SteelDark, 6);
            k.Push(at + V(0, 0, -.17f), Quaternion.Euler(-8, yaw, 0));
            k.Box(Vector3.zero, V(.3f, .66f, .22f), Pal.Charcoal, .02f); k.Box(V(0, 0, -.107f), V(.26f, .62f, .012f), Pal.Black, .006f);
            for (int i = 0; i < 3; i++)
            {
                float r = i == 2 ? .045f : .1f; k.Push(V(0, i == 2 ? .25f : -.19f + i * .24f, -.112f), Quaternion.Euler(-90, 0, 0));
                k.Lathe(new[] { P(r + .014f, 0), P(r + .012f, .012f), P(r, .012f), P(r * .45f, -.012f), P(r * .38f, .006f), P(0, .012f) }, 16, (x, _) => x < 2 ? Pal.Steel : x < 3 ? Pal.DarkGray : Pal.Gray); k.Pop();
            }
            for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) k.Box(V(x * .135f, y * .315f, -.1f), V(.04f, .04f, .03f), Pal.Gold, .006f);
            k.Pop();
        }

        /// Blender modelinin renk adları (Tools/make_stage_props.py): A kumaş, B ahşap, B2 ahşabın bir ton farklısı, ötekiler Palette adı.
        static Pal ModelColour(Shape s, string name) => name switch { "A" => s.A, "B" => s.B, "B2" => Palette.Grain(s.B), _ => Enum.Parse<Pal>(name) };

        public static void Piano(Shape s)
        {
            if (GameMode.HouseEdge)
            {
                s.k.Model(ModelFile.Get("piano"), name => ModelColour(s, name));
                s.Seat(V(0, 0, -.48f), 0, .4f, SeatKind.Pianist); s.Foot(1.28f, 1.1f, 0, -.13f); s.o.height = 1.19f; return;
            }
            var k = s.k; Pal c = s.B; k.Box(V(0, .5f, .22f), V(1.2f, 1f, .34f), c, .025f); k.Box(V(0, 1.02f, .21f), V(1.26f, .05f, .4f), c, .015f); k.Box(V(0, .5f, -.07f), V(1.2f, .09f, .3f), c, .02f);
            k.Print("keys", V(0, .5485f, -.12f), V(1.06f, 0, 0), V(0, 0, .15f), Vector3.up); for (int e = -1; e <= 1; e += 2) { k.Box(V(e * .56f, .56f, -.08f), V(.08f, .1f, .3f), c, .02f); k.Box(V(e * .55f, .24f, -.13f), V(.08f, .48f, .09f), c, .02f); }
            k.Push(V(0, .74f, .02f), Quaternion.Euler(12, 0, 0)); k.Box(Vector3.zero, V(.5f, .26f, .015f), Pal.WoodMid, .004f); k.Box(V(-.09f, .01f, -.012f), V(.16f, .2f, .006f), Pal.White, .001f); k.Box(V(.09f, .01f, -.012f), V(.16f, .2f, .006f), Pal.White, .001f); k.Pop();
            k.Box(V(0, .36f, -.5f), V(.6f, .08f, .3f), s.A, .03f); for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) k.Rod(V(x * .25f, 0, -.5f + z * .1f), V(x * .25f, .33f, -.5f + z * .1f), .02f, c, 6);
            s.Seat(V(0, 0, -.48f), 0, .4f, SeatKind.Pianist); s.Foot(1.28f, 1.1f, 0, -.13f); s.o.height = 1.05f;
        }

        public static void Mic(Shape s)
        {
            if (GameMode.HouseEdge)
            {
                s.k.Model(ModelFile.Get("mic"), name => ModelColour(s, name));
                s.Seat(V(0, 0, .3f), 180, 0, SeatKind.Singer); s.Foot(.36f, .36f); s.o.height = 1.14f; return;
            }
            var k = s.k; k.Cylinder(Vector3.zero, .14f, .025f, Pal.Charcoal, 16); k.Rod(V(0, .02f, 0), V(0, .98f, 0), .011f, Pal.Steel, 6); k.Rod(V(0, .97f, 0), V(0, 1.03f, .05f), .014f, Pal.Charcoal, 8); k.Ellipsoid(V(0, 1.045f, .065f), Vector3.one * .034f, Pal.SteelDark, 10, 8);
            s.Seat(V(0, 0, .3f), 180, 0, SeatKind.Singer); s.Foot(.36f, .36f); s.o.height = 1.1f;
        }

        // ---------- dekor ----------

        public static void Plant(Shape s)
        {
            var k = s.k; k.Lathe(new[] { P(0, 0), P(.13f, 0), P(.15f, .03f), P(.2f, .27f), P(.215f, .29f), P(.21f, .32f), P(.18f, .32f), P(.17f, .28f), P(0, .28f) }, 18, (i, _) => i == 7 ? Pal.LeatherDark : s.A, 1, 1, 60);
            if (s.d.variant == 0) { k.Tube(new[] { V(0, .25f, 0), V(.02f, .5f, .01f), V(-.01f, .78f, 0) }, .028f, Pal.WoodMid); for (int i = 0; i < 13; i++) k.Leaf(V(-.01f, .77f, 0), i * 137.5f, .44f + (i % 4) * .05f, .06f, .3f - (i % 3) * .1f, .36f + (i % 3) * .14f, Pal.Leaf, Pal.LeafDark); s.o.height = 1.2f; }
            else if (s.d.variant == 1) { k.Rod(V(0, .25f, 0), V(0, .6f, 0), .025f, Pal.WoodMid); float R(float y, float p) => 1 + .06f * Sin(y * .13f) * Cos(p * .16f); k.Ellipsoid(V(0, .8f, 0), V(.3f, .3f, .3f), (_, p) => p > -10 ? Pal.Leaf : Pal.LeafDark, R, 16, 12, 30); s.o.height = 1.1f; }
            else { for (int i = 0; i < 11; i++) { float a = i * 137.5f * Deg2Rad, r = .03f + i * .009f; k.Push(V(Cos(a) * r, .27f, Sin(a) * r), Quaternion.Euler(Sin(a) * 10, i * 50, -Cos(a) * 10)); float h = .85f - i * .035f; k.Lathe(new[] { P(.035f, 0), P(.045f, h * .4f), P(.03f, h * .75f), P(0, h) }, 6, i % 2 == 0 ? Pal.Leaf : Pal.LeafDark, 1, .28f, 30); k.Pop(); } s.o.height = 1.1f; }
            s.Foot(.44f, .44f);
        }

        public static void Rope(Shape s)
        {
            var k = s.k; float L = s.L; int n = Max(1, RoundToInt(L / 1.15f));
            for (int i = 0; i <= n; i++) { k.Push(V(-L / 2 + i * L / n, 0, 0)); k.Lathe(new[] { P(0, 0), P(.13f, 0), P(.135f, .015f), P(.05f, .035f), P(.02f, .06f), P(.02f, .6f), P(.035f, .62f), P(.035f, .65f), P(.018f, .665f), P(.032f, .7f), P(.022f, .735f), P(0, .745f) }, 14, Pal.Gold, 1, 1, 60); k.Pop(); }
            for (int i = 0; i < n; i++) { float x0 = -L / 2 + i * L / n, x1 = x0 + L / n; var p = new Vector3[11]; for (int j = 0; j < 11; j++) { float t = j / 10f; p[j] = V(Lerp(x0, x1, t), .63f - .2f * 4 * t * (1 - t), 0); } k.Tube(p, .022f, s.A, 8); }
            s.Foot(L + .27f, .28f); s.o.nav = new List<Rect> { new(-L / 2 - .1f, -.08f, L + .2f, .16f) }; s.o.height = .75f;
        }

        public static void FloorLamp(Shape s)
        {
            var k = s.k; k.Lathe(new[] { P(0, 0), P(.15f, 0), P(.155f, .02f), P(.05f, .04f), P(.018f, .07f), P(.018f, 1.02f), P(0, 1.02f) }, 16, s.B); k.S = Sub.Glow; k.Lathe(new[] { P(.2f, 1f), P(.13f, 1.28f) }, 20, s.A); k.Lathe(new[] { P(.13f, 1.279f), P(0, 1.27f) }, 20, s.A); k.S = Sub.Palette;
            k.Lathe(new[] { P(.202f, .985f), P(.204f, 1.005f) }, 20, s.B); k.Lathe(new[] { P(.134f, 1.27f), P(.132f, 1.29f), P(.12f, 1.285f) }, 20, s.B); s.Light(V(0, 1.1f, 0), s.A, 4f, 3f); s.Foot(.42f, .42f); s.o.height = 1.3f;
        }

        public static void ChipStand(Shape s)
        {
            var k = s.k; k.Box(V(0, .28f, 0), V(.9f, .5f, .4f), s.B, .02f); k.Box(V(0, .03f, 0), V(.94f, .06f, .44f), Pal.WoodBlack, .01f); k.Box(V(0, .545f, 0), V(.96f, .04f, .46f), Pal.WoodMid, .012f); for (int e = -1; e <= 1; e += 2) k.Box(V(e * .215f, .3f, -.2f), V(.36f, .34f, .02f), Pal.WoodMid, .01f);
            for (int i = 0; i < 24; i++) Chips(k, -.36f + i % 8 * .1f + (i / 8 % 2) * .03f, .565f, -.12f + i / 8 * .11f, 4 + i * 7 % 8, HouseChip(ChipCols[i * 5 % 6]));
            // cam kapak: pirinç kenarlı, önünde kilidi
            const float y0 = .567f, y1 = .742f; k.S = Sub.Glass; k.Box(V(0, (y0 + y1) / 2, 0), V(.9f, y1 - y0, .4f), Pal.GlassClear, .006f); k.S = Sub.Palette;
            for (int x = -1; x <= 1; x += 2) { k.Rod(V(x * .45f, y1, -.2f), V(x * .45f, y1, .2f), .008f, Pal.Gold, 6); k.Rod(V(-.45f, y1, x * .2f), V(.45f, y1, x * .2f), .008f, Pal.Gold, 6); k.Rod(V(-.45f, y0 + .004f, x * .2f), V(.45f, y0 + .004f, x * .2f), .008f, Pal.Gold, 6); for (int z = -1; z <= 1; z += 2) k.Rod(V(x * .45f, y0, z * .2f), V(x * .45f, y1, z * .2f), .008f, Pal.Gold, 6); }
            k.Box(V(0, y0 + .02f, -.207f), V(.05f, .04f, .014f), Pal.Gold, .004f);
            s.Foot(.96f, .46f); s.o.height = .75f;
        }

        public static void Rug(Shape s)
        {
            float L = s.L, W = s.W, r = s.d.variant == 1 ? Min(L, W) / 2 - .005f : .04f; int seg = s.d.variant == 1 ? 16 : 3; var o = MeshKit.RoundRect(L, W, r, seg);
            s.k.Loft(o, new[] { P(0, 0), P(0, .008f), P(-.09f, .01f) }, s.B, false, false); s.k.Loft(o, new[] { P(-.09f, .01f), P(-.09f, .012f), P(-.13f, .012f) }, s.A, false, false); s.k.Loft(o, new[] { P(-.13f, .012f), P(-.16f, .0125f) }, s.B, false, false); s.k.Loft(o, new[] { P(-.16f, .012f), P(-.16f, .0125f) }, s.A);
            s.Foot(L, W); s.o.nav = new List<Rect>(); s.o.height = .02f;
        }

        public static void Column(Shape s)
        {
            var k = s.k;
            if (GameMode.HouseEdge)
            {
                // House Edge'de daha alçak, ince dekoratif sütun: varsayılan kamera açısından masaları örtmez (#733).
                const float h = 1.65f;
                k.Box(V(0, .09f, 0), V(.48f, .18f, .48f), s.B, .022f);
                k.Box(V(0, .21f, 0), V(.4f, .06f, .4f), Pal.Gold, .016f);
                k.Lathe(new[] { P(.155f, .24f), P(.14f, .44f), P(.125f, h - .24f), P(.145f, h - .2f) }, 22, s.B, 1, 1, 60);
                k.Box(V(0, h - .17f, 0), V(.36f, .06f, .36f), Pal.Gold, .016f);
                k.Box(V(0, h - .07f, 0), V(.44f, .14f, .44f), s.B, .022f);
                s.Foot(.52f, .52f); s.o.height = h;
                return;
            }
            float H = 2.9f; k.Box(V(0, .1f, 0), V(.52f, .2f, .52f), s.B, .025f); k.Box(V(0, .24f, 0), V(.44f, .08f, .44f), Pal.Gold, .02f); k.Lathe(new[] { P(.19f, .27f), P(.175f, .5f), P(.16f, H - .3f), P(.18f, H - .26f) }, 24, s.B, 1, 1, 60); k.Box(V(0, H - .22f, 0), V(.42f, .08f, .42f), Pal.Gold, .02f); k.Box(V(0, H - .09f, 0), V(.52f, .18f, .52f), s.B, .025f); s.Foot(.52f, .52f); s.o.height = H;
        }

        public static void Dice(Shape s)
        {
            void Die(Vector3 p, Quaternion q, float z, Pal c)
            {
                s.k.Push(p, q); s.k.Box(Vector3.zero, Vector3.one * z, c, z * .13f); float e = z / 2 + .001f, g = z * .25f, r = z * .075f;
                void Pip(Vector3 n, float a, float b) { var t = Abs(n.y) > .5f ? Vector3.right : Vector3.up; var bt = Vector3.Cross(n, t); s.k.Push(n * e + t * a + bt * b, Quaternion.FromToRotation(Vector3.up, n)); s.k.Cylinder(V(0, -.004f, 0), r, .006f, c == Pal.White ? Pal.Red : Pal.White, 12, .001f); s.k.Pop(); }
                void Face(Vector3 n, int v) { if (v % 2 == 1) Pip(n, 0, 0); if (v > 1) { Pip(n, g, g); Pip(n, -g, -g); } if (v > 3) { Pip(n, g, -g); Pip(n, -g, g); } if (v == 6) { Pip(n, 0, g); Pip(n, 0, -g); } }
                Face(Vector3.up, 5); Face(Vector3.down, 2); Face(Vector3.right, 3); Face(Vector3.left, 4); Face(Vector3.forward, 1); Face(Vector3.back, 6); s.k.Pop();
            }
            Die(V(-.22f, .25f, .05f), Quaternion.Euler(0, 18, 0), .5f, s.A); Die(V(.3f, .19f, -.12f), Quaternion.Euler(0, -28, 0), .38f, Pal.White); s.Foot(1.05f, .72f); s.o.height = .5f;
        }

        // ---------- bölmeler ----------

        public const float PartitionH = 2.2f;

        /// Alçak bölme (variant 1, #690): kesit duvarlı odada arkasındakini saklamasın diye göğüs hizasında, üstü buzlu cam. Hazır düzenin tuvaleti kullanır; üstüne süs asılmaz.
        public const float LowPartitionH = 1.4f;
        public static bool IsLow(ItemData d) => d.type == "wall" && d.variant == 1;

        static void LowPartition(Shape s)
        {
            var k = s.k; float L = s.L, solid = .86f; const float H = LowPartitionH; Pal rail = s.B == Pal.WoodBlack ? Pal.Steel : Pal.Gold;
            k.Box(V(0, .06f, 0), V(L, .12f, .13f), Pal.WoodBlack, .012f); k.Box(V(0, solid / 2 + .04f, 0), V(L, solid - .08f, .1f), s.A, .01f); k.Box(V(0, solid, 0), V(L + .02f, .04f, .13f), s.B, .01f);
            int n = Max(1, RoundToInt(L / .5f)); for (int i = 0; i < n; i++) for (int e = -1; e <= 1; e += 2) k.Box(V((i - (n - 1) / 2f) * L / n, .5f, e * .054f), V(L / n - .1f, .56f, .012f), s.B, .006f);
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * (L / 2 - .02f), H / 2, 0), V(.05f, H, .1f), s.B, .012f);
            k.Box(V(0, H - .015f, 0), V(L + .02f, .035f, .08f), rail, .01f); for (int i = 1; i < n; i++) k.Box(V((i - n / 2f) * L / n, (solid + H) / 2, 0), V(.025f, H - solid, .05f), rail, .006f);
            k.GlassPane(V(0, (solid + H) / 2, 0), V(L - .08f, 0, 0), V(0, H - solid - .05f, 0)); k.GlassPane(V(0, (solid + H) / 2, .004f), V(-L + .08f, 0, 0), V(0, H - solid - .05f, 0));
            s.Foot(L, .2f); s.o.height = H;
        }

        public static void Partition(Shape s)
        {
            if (IsLow(s.d)) { LowPartition(s); return; }
            var k = s.k; float L = s.L, H = PartitionH;
            k.Box(V(0, H / 2, 0), V(L, H, .14f), s.A, .008f); k.Box(V(0, H + .02f, 0), V(L + .04f, .05f, .2f), Pal.Beige, .012f); k.Box(V(0, .36f, 0), V(L + .004f, .72f, .165f), s.B, .008f); k.Box(V(0, .745f, 0), V(L + .01f, .04f, .19f), Pal.Gold, .01f); k.Box(V(0, .06f, 0), V(L + .01f, .12f, .19f), Pal.WoodBlack, .012f);
            int n = Max(1, RoundToInt(L / .7f)); for (int i = 0; i < n; i++) for (int e = -1; e <= 1; e += 2) k.Box(V((i - (n - 1) / 2f) * L / n, .42f, e * .084f), V(L / n - .14f, .44f, .016f), s.B == Pal.WoodDark ? Pal.WoodMid : s.B, .008f);
            s.Foot(L, .2f); s.o.height = H;
        }

        public static void GlassWall(Shape s)
        {
            var k = s.k; float L = s.L, H = PartitionH; int n = Max(1, RoundToInt(L / 1f)); k.Box(V(0, .06f, 0), V(L, .12f, .12f), s.B, .015f); k.Box(V(0, H - .04f, 0), V(L, .08f, .1f), s.B, .015f);
            for (int i = 0; i <= n; i++) k.Box(V(-L / 2 + .04f + i * (L - .08f) / n, H / 2, 0), V(.07f, H, .1f), s.B, .015f); k.GlassPane(V(0, H / 2, 0), V(L - .1f, 0, 0), V(0, H - .2f, 0)); k.GlassPane(V(0, H / 2, .004f), V(-L + .1f, 0, 0), V(0, H - .2f, 0));
            s.Foot(L, .14f); s.o.height = H;
        }

        public static void Arch(Shape s)
        {
            var k = s.k; float L = s.L, H = PartitionH; for (int e = -1; e <= 1; e += 2) { k.Box(V(e * (L / 2 - .1f), H / 2, 0), V(.2f, H, .24f), s.A, .015f); k.Box(V(e * (L / 2 - .1f), .36f, 0), V(.22f, .72f, .26f), s.B, .012f); k.Box(V(e * (L / 2 - .21f), H / 2, 0), V(.04f, H, .28f), Pal.Gold, .012f); }
            k.Box(V(0, H - .14f, 0), V(L - .02f, .3f, .24f), s.A, .015f); k.Box(V(0, H - .3f, 0), V(L - .38f, .04f, .28f), Pal.Gold, .012f); k.Box(V(0, H + .03f, 0), V(L + .06f, .06f, .3f), Pal.Beige, .015f);
            s.Foot(L, .28f); s.o.nav = new List<Rect> { new(-L / 2, -.14f, .24f, .28f), new(L / 2 - .24f, -.14f, .24f, .28f) }; s.o.height = H;
        }
    }
}
