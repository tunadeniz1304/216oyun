using System;
using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    /// Odaların salona açılan kapıları, tabelaları ve kahvehanenin vitrini.
    public static partial class Shapes
    {
        /// Kapı kasası, odaya özgü pervaz/malzeme detayı ve tabelası (#733). Merkez duvarın ortasında, zeminde; iki yüzü de okunur.
        public static void RoomDoor(MeshKit k, float gap, float wall, Pal frame, RoomKind kind)
        {
            const float h = 1.96f;
            bool gold = kind is RoomKind.Vip or RoomKind.Stage && frame == Pal.Gold;
            Pal plinth = gold ? Pal.GoldDark : kind is RoomKind.Vault or RoomKind.Toilet or RoomKind.SlotHall ? Pal.Charcoal : Pal.WoodBlack;
            Pal trim = gold ? Pal.GoldDark : kind == RoomKind.Bar ? Pal.GoldDark : kind == RoomKind.Vault ? Pal.SteelDark : Pal.Charcoal;
            for (int e = -1; e <= 1; e += 2)
            {
                float x = e * (gap / 2 + .03f);
                k.Box(V(x, h / 2, 0), V(.072f, h, wall + .04f), frame, .01f);
                k.Box(V(x, .075f, 0), V(.094f, .15f, wall + .064f), plinth, .01f); // süpürgelik kaidesi
                k.Box(V(e * (gap / 2 + .004f), h / 2, 0), V(.022f, h - .04f, wall + .056f), trim, .006f); // iç pervaz çıtası
            }
            k.Box(V(0, h + .035f, 0), V(gap + .17f, .08f, wall + .052f), frame, .01f);
            k.Box(V(0, h + .085f, 0), V(gap + .22f, .036f, wall + .078f), gold ? Pal.Gold : plinth, .008f); // üst korniş
            if (gold) k.Box(V(0, h + .055f, 0), V(.18f, .11f, wall + .086f), Pal.Gold, .012f); // VIP ve sahne taç kilidi
            else if (kind == RoomKind.Vault)
            {
                // kasa kapısında perçinli çelik köşe plakaları
                for (int e = -1; e <= 1; e += 2)
                    foreach (float y in new[] { .45f, 1.15f, 1.85f })
                        k.Box(V(e * (gap / 2 + .03f), y, 0), V(.086f, .06f, wall + .066f), Pal.Charcoal, .006f);
            }
            else if (kind == RoomKind.Toilet) ToiletPrivacy(k, gap, wall, frame);
            RoomSign(k, h + .06f, kind);
        }

        /// Yapımı süren odanın perdesi (#992): kapıyı örten boya bezi. Merkez kapının önünde zeminde, +z salon.
        public static void WorkCurtain(MeshKit k, float gap) => k.Cloth(-gap / 2 - .06f, gap / 2 + .06f, 2.02f, t => .03f + .02f * Mathf.Abs(Mathf.Sin(t * 9)), .1f, .035f, .13f, Pal.Cream, Pal.BeigeDark);

        /// Perdenin asıldığı küçük iskele: iki yanda direk, üstte kalaslar ve boya kutusu. Kapının önündeki boş yere sığar.
        public static void WorkScaffold(MeshKit k, float gap)
        {
            float x = gap / 2 - .02f;
            foreach (int e in new[] { -1, 1 })
            {
                foreach (float z in new[] { .1f, .44f }) { k.Rod(V(e * x, 0, z), V(e * x, 2.3f, z), .022f, Pal.Yellow, 8); k.Box(V(e * x, .012f, z), V(.1f, .024f, .1f), Pal.Iron, .004f); }
                foreach (float y in new[] { .35f, 2.04f }) k.Rod(V(e * x, y, .1f), V(e * x, y, .44f), .016f, Pal.GoldDark, 6);
                k.Rod(V(e * x, .35f, .1f), V(e * x, 2.04f, .44f), .013f, Pal.GoldDark, 6);
            }
            foreach (float z in new[] { .1f, .44f }) k.Rod(V(-x, 2.04f, z), V(x, 2.04f, z), .018f, Pal.GoldDark, 6);
            for (int i = 0; i < 2; i++) k.Box(V(i * .03f, 2.075f, .19f + i * .17f), V(gap + .16f, .03f, .155f), i == 0 ? Pal.WoodMid : Pal.WoodDark, .006f);
            k.Rod(V(.3f, 2.09f, .27f), V(.3f, 2.26f, .27f), .075f, Pal.Zinc, 14);
            k.Rod(V(.3f, 2.262f, .27f), V(.3f, 2.268f, .27f), .062f, Pal.Cream, 14);
        }

        /// Tuvalet girişi mahremiyet kapısı ve lavabo tarafı L-paravanı (#733): +z salon, -z tuvalet içi. Yürümeyi kapatmaz, lavaboyu salondan perdeler.
        static void ToiletPrivacy(MeshKit k, float gap, float wall, Pal frame)
        {
            Pal panel = frame is Pal.WoodDark or Pal.WoodMid ? Pal.WoodDark : Pal.SteelDark;
            Pal accent = frame is Pal.WoodDark or Pal.WoodMid ? Pal.WoodMid : Pal.Steel;
            // üst buzlu camlı alınlık
            k.Box(V(0, 1.78f, 0), V(gap - .02f, .036f, .05f), panel, .006f);
            var was = k.S; k.S = Sub.Glass;
            k.Box(V(0, 1.87f, 0), V(gap - .06f, .14f, .014f), Pal.GlassClear, .002f);
            k.S = was;
            // sağ (lavabo tarafı) iç paravan bölmesi
            float bx = gap / 2 + .01f, bz = -wall / 2 - .22f;
            k.Box(V(bx, .58f, bz), V(.055f, 1.16f, .44f), panel, .008f);
            k.Box(V(bx, 1.18f, bz), V(.062f, .036f, .45f), accent, .006f);
            k.Box(V(bx, 1.88f, bz), V(.062f, .04f, .45f), panel, .006f);
            k.Box(V(bx, 1.53f, -wall / 2 - .425f), V(.055f, .68f, .04f), panel, .006f);
            k.S = Sub.Glass;
            k.Box(V(bx, 1.53f, bz), V(.016f, .66f, .38f), Pal.GlassClear, .002f);
            k.S = was;
            // içeri (-z) aralık duran tuvalet mahremiyet kapısı kanadı
            const float dw = .52f, dh = 1.74f;
            k.Push(V(gap / 2 - .015f, 0, -wall / 2), -55);
            k.Box(V(-dw / 2, dh / 2, 0), V(dw, dh, .034f), panel, .006f);
            k.Box(V(-dw / 2, .12f, 0), V(dw - .04f, .18f, .04f), accent, .004f); // alt çelik tekme plakası
            k.Box(V(-dw / 2, .68f, 0), V(dw - .1f, .52f, .04f), accent, .004f);
            k.S = Sub.Glass;
            k.Box(V(-dw / 2, 1.34f, 0), V(dw - .12f, .46f, .014f), Pal.GlassClear, .002f);
            k.S = was;
            k.Box(V(-dw + .07f, .96f, 0), V(.028f, .14f, .056f), Pal.SteelBright, .005f); // kapı kolu
            k.Pop();
        }

        /// Kapının ya da vitrinin üstünde, iki yüzü de okunan tabela. y: durduğu yer.
        static void RoomSign(MeshKit k, float y, RoomKind kind)
        {
            Action<MeshKit> draw = kind switch { RoomKind.Bar => BarSign, RoomKind.Toilet => ToiletSign, RoomKind.Front => CoffeeSign, RoomKind.SlotHall => SlotSign, RoomKind.Vip => VipSign, RoomKind.Vault => VaultSign, RoomKind.Stage => StageSign, RoomKind.Office => OfficeSign, RoomKind.Security => SecuritySign, RoomKind.CountRoom => CountSign, RoomKind.LoadingDoor => LoadingSign, RoomKind.Kitchen => KitchenSign, RoomKind.RaceBook => RaceSign, RoomKind.Terrace => TerraceSign, _ => null }; // gizli girişin tabelası olmaz
            if (draw == null) return;
            for (int e = -1; e <= 1; e += 2) k.Rod(V(e * .2f, y, 0), V(e * .2f, y + .12f, 0), .016f, Pal.Iron, 6);
            for (int e = 0; e < 2; e++)
            {
                k.Push(V(0, y + .34f, 0), e * 180);
                draw(k);
                k.Pop();
            }
        }

        /// Boya ve tabela tadilatının tabelası: giriş kapısının üstünde, iki yüzü de okunur. y: kapı kasasının üstü, z: duvarın ortası.
        /// Kahvehanede fincan; öbür mekânlarda dört kart sembolü.
        public static void DoorSign(MeshKit k, float y, float z, bool cafe)
        {
            const float size = 1.75f;
            for (int e = -1; e <= 1; e += 2) k.Rod(V(e * .4f, y, z), V(e * .4f, y + .14f, z), .022f, Pal.Iron, 6);
            for (int e = 0; e < 2; e++)
            {
                k.Push(Matrix4x4.TRS(V(0, y + .12f + .24f * size, z), Quaternion.Euler(0, e * 180, 0), Vector3.one * size));
                if (cafe) CoffeeSign(k); else SuitsSign(k);
                k.Pop();
            }
        }

        /// Duvar dibinde çay kazanı ve bardaklar.
        public static void TeaCounter(MeshKit k, Rect area)
        {
            k.Push(V(area.center.x, 0, area.center.y));
            k.Box(V(0, .36f, 0), V(area.width - .04f, .72f, area.height - .04f), Pal.WoodMid, .015f);
            k.Box(V(0, .75f, 0), V(area.width, .06f, area.height), Pal.WoodDark, .01f);
            k.Cylinder(V(0, .94f, -.36f), .14f, .32f, Pal.Zinc, 12, .015f);
            k.Cylinder(V(0, 1.12f, -.36f), .1f, .04f, Pal.WoodBlack, 12, .008f);
            for (int i = 0; i < 3; i++)
            {
                float z = .08f + i * .21f;
                k.Cylinder(V(0, .79f, z), .08f, .02f, Pal.White, 10);
                k.Cylinder(V(0, .85f, z), .04f, .1f, Pal.RedDark, 10);
            }
            k.Pop();
        }

        /// Vitrinin merkezi duvarın iç yüzünde, +z sokak.
        public static void ShopWindow(MeshKit k, float w, float sill, float wall, Pal frame, bool small = false)
        {
            float h = small ? 1.42f : 2.16f, z = wall / 2;
            k.Box(V(0, sill + .03f, z), V(w + .1f, .07f, wall + .1f), frame, .012f);
            k.Box(V(0, h + .06f, z), V(w + .16f, .14f, wall + .06f), frame, .012f);
            for (int i = 0; i < 4; i++) k.Box(V((i - 1.5f) * (w - .06f) / 3, (sill + h) / 2, z), V(i is 0 or 3 ? .08f : .045f, h - sill, .1f), frame, .01f);
            k.Box(V(0, h - .42f, z), V(w, .04f, .07f), frame, .008f);
            float y = (sill + h) / 2 + .03f;
            k.GlassPane(V(0, y, z), V(w - .1f, 0, 0), V(0, h - sill - .08f, 0));
            k.GlassPane(V(0, y, z + .004f), V(-w + .1f, 0, 0), V(0, h - sill - .08f, 0));
            if (small) return;
            k.Push(V(0, 0, z));
            RoomSign(k, h + .13f, RoomKind.Front);
            k.Pop();
        }

        // Odaların salona bakan yüzü (#990). Merkez duvarın ortasında, zeminde; sill alçak duvarın üstü.
        public const float HatchCounter = 1.02f, GlassTop = 1.5f, ClosedTop = 1.15f;

        /// Barın servis penceresi: tezgâh, ince çerçeve ve üstte asılı bardaklar. Arkası görünür.
        /// food: mutfağın penceresi (#1005): bardak yerine sıcak ışık ve kapaklı tabaklar.
        public static void ServingHatch(MeshKit k, float w, float sill, float wall, Pal frame, bool food = false)
        {
            const float h = 1.96f;
            k.Box(V(0, (sill + HatchCounter) / 2, 0), V(w, HatchCounter - sill, wall - .04f), Pal.WoodDark, .008f);
            int n = Mathf.Max(2, Mathf.RoundToInt(w / .6f));
            for (int i = 0; i < n; i++)
                foreach (int e in new[] { -1, 1 })
                    k.Box(V((i + .5f - n / 2f) * w / n, (sill + HatchCounter) / 2, e * (wall / 2 - .016f)), V(w / n - .12f, HatchCounter - sill - .16f, .02f), food ? Pal.WallTeal : Pal.RedDark, .005f);
            k.Box(V(0, HatchCounter + .025f, 0), V(w + .08f, .05f, wall + .16f), Pal.WoodBlack, .012f);
            k.Box(V(0, HatchCounter - .012f, 0), V(w + .04f, .02f, wall + .1f), Pal.Gold, .004f);
            foreach (int e in new[] { -1, 1 }) k.Box(V(e * (w / 2 - .035f), (HatchCounter + h) / 2, 0), V(.07f, h - HatchCounter, .1f), frame, .01f);
            k.Box(V(0, h, 0), V(w + .06f, .07f, .24f), frame, .01f);
            if (food)
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    k.Rod(V(e * w * .22f, h, 0), V(e * w * .22f, h - .3f, 0), .008f, Pal.Iron, 6);
                    k.Lathe(new Vector2[] { new(.03f, h - .3f), new(.1f, h - .4f), new(.092f, h - .4f), new(.022f, h - .31f) }, 18, Pal.Copper, 1, 1);
                }
                return;
            }
            int glasses = Mathf.FloorToInt((w - .4f) / .16f);
            for (int i = 0; i < glasses; i++)
            {
                k.Push(V((i - (glasses - 1) / 2f) * .16f, h - .035f, 0));
                k.Cylinder(V(0, -.09f, 0), .006f, .09f, Pal.SteelBright, 6, .001f);
                k.S = Sub.Glass; k.Cylinder(V(0, -.17f, 0), .034f, .08f, Pal.GlassClear, 10, .004f); k.S = Sub.Palette;
                k.Pop();
            }
        }

        /// VIP odanın camı: alçak duvarın üstünde ince çerçeve.
        public static void GlassFront(MeshKit k, float w, float sill, float wall, Pal frame)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(w / 1.3f));
            for (int i = 0; i <= n; i++) k.Box(V((i / (float)n - .5f) * (w - .05f), (sill + GlassTop) / 2, 0), V(.045f, GlassTop - sill, .06f), frame, .008f);
            k.Box(V(0, GlassTop, 0), V(w, .05f, .08f), frame, .01f);
            k.Box(V(0, sill + .03f, 0), V(w, .04f, wall - .04f), frame, .008f);
            float y = (sill + GlassTop) / 2 + .01f, h = GlassTop - sill - .06f;
            k.GlassPane(V(0, y, 0), V(w - .06f, 0, 0), V(0, h, 0));
            k.GlassPane(V(0, y, .004f), V(.06f - w, 0, 0), V(0, h, 0));
        }

        /// Kasa odasının ve gizli girişin dolu duvarı: içerisi salondan görünmez.
        public static void ClosedFront(MeshKit k, float w, float sill, float wall, Pal body, Pal cap)
        {
            k.Box(V(0, (sill + ClosedTop) / 2, 0), V(w, ClosedTop - sill, wall), body, .008f);
            k.Box(V(0, ClosedTop + .012f, 0), V(w + .02f, .03f, wall + .03f), cap, .006f);
        }

        static void Board(MeshKit k, float w, float h, Pal back, Pal edge)
        {
            k.Box(V(0, 0, -.02f), V(w, h, .04f), edge, .01f);
            k.Box(V(0, 0, -.026f), V(w - .05f, h - .05f, .04f), back, .006f);
        }

        static void BarSign(MeshKit k)
        {
            Board(k, .92f, .48f, Pal.Black, Pal.Gold);
            k.Print("neon3", V(0, 0, -.0475f), V(.86f, 0, 0), V(0, .42f, 0), Vector3.back, Sub.Screen);
        }

        /// Pirinç anahtar: patronun odası.
        static void OfficeSign(MeshKit k)
        {
            Board(k, .66f, .36f, Pal.GreenDark, Pal.Gold);
            k.Rod(V(-.08f, 0, -.055f), V(.2f, 0, -.055f), .02f, Pal.Gold, 8);
            Facing(k, -.15f, 0, -.045f); k.Cylinder(Vector3.zero, .085f, .016f, Pal.Gold, 18, .003f); k.Cylinder(V(0, .016f, 0), .038f, .004f, Pal.GreenDark, 14, .001f); k.Pop();
            for (int i = 0; i < 2; i++) k.Box(V(.11f + i * .07f, -.045f, -.055f), V(.03f, .07f, .02f), Pal.Gold, .003f);
        }

        /// Duvar kamerası: gövde, mercek ve kırmızı ışığı.
        static void SecuritySign(MeshKit k)
        {
            Board(k, .62f, .4f, Pal.Navy, Pal.Steel);
            k.Box(V(.05f, .03f, -.06f), V(.26f, .13f, .03f), Pal.White, .02f);
            Facing(k, -.12f, .03f, -.05f); k.Cylinder(Vector3.zero, .07f, .03f, Pal.Charcoal, 18, .004f); k.Cylinder(V(0, .03f, 0), .042f, .006f, Pal.MirrorBlue, 16, .002f); k.Pop();
            k.Box(V(.1f, -.08f, -.055f), V(.03f, .12f, .02f), Pal.Steel, .004f);
            k.Box(V(.1f, -.14f, -.055f), V(.16f, .025f, .02f), Pal.Steel, .004f);
            Facing(k, .15f, .06f, -.075f); k.Cylinder(Vector3.zero, .014f, .006f, Pal.Red, 10, .001f); k.Pop();
        }

        /// Koşan at.
        static void RaceSign(MeshKit k)
        {
            Board(k, .62f, .4f, Pal.GreenDark, Pal.Gold);
            void Limb(float x0, float y0, float x1, float y1, float r) => k.Rod(V(x0, y0, -.055f), V(x1, y1, -.055f), r, Pal.Cream, 8);
            k.Ellipsoid(V(0, .01f, -.055f), V(.13f, .055f, .03f), Pal.Cream, 14, 8);
            Limb(.1f, .03f, .17f, .11f, .03f); Limb(.17f, .115f, .23f, .08f, .022f); // boyun ve baş
            Limb(.08f, -.01f, .17f, -.06f, .015f); Limb(.17f, -.06f, .2f, -.12f, .012f); Limb(.06f, -.02f, .11f, -.12f, .014f);
            Limb(-.09f, -.01f, -.15f, -.07f, .016f); Limb(-.15f, -.07f, -.22f, -.09f, .012f); Limb(-.07f, -.02f, -.1f, -.12f, .014f);
            Limb(-.12f, .03f, -.21f, .05f, .014f); // kuyruk
        }

        /// Kasa ve içeri giren ok.
        static void LoadingSign(MeshKit k)
        {
            Board(k, .62f, .4f, Pal.Yellow, Pal.Charcoal);
            k.Box(V(.12f, -.02f, -.055f), V(.2f, .2f, .025f), Pal.WoodMid, .006f);
            foreach (int e in new[] { -1, 1 }) k.Box(V(.12f, -.02f + e * .08f, -.06f), V(.21f, .035f, .025f), Pal.WoodDark, .004f);
            k.Rod(V(-.24f, -.02f, -.055f), V(-.08f, -.02f, -.055f), .018f, Pal.Charcoal, 8);
            foreach (int e in new[] { -1, 1 }) k.Rod(V(-.12f, -.02f + e * .06f, -.055f), V(-.05f, -.02f, -.055f), .018f, Pal.Charcoal, 8);
        }

        /// Bantlı deste ve yanında bozukluk.
        static void CountSign(MeshKit k)
        {
            Board(k, .62f, .4f, Pal.Charcoal, Pal.SteelBright);
            for (int i = 0; i < 3; i++) k.Box(V(-.06f + i * .012f, -.09f + i * .075f, -.055f), V(.3f, .06f, .025f), Pal.Green, .006f);
            k.Box(V(-.05f, -.015f, -.06f), V(.05f, .22f, .024f), Pal.Cream, .004f);
            Facing(k, .2f, -.06f, -.05f); k.Cylinder(Vector3.zero, .06f, .02f, Pal.Gold, 18, .004f); k.Pop();
        }

        /// Kadın ve erkek figürü.
        static void ToiletSign(MeshKit k)
        {
            Board(k, .66f, .48f, Pal.WallTeal, Pal.White);
            k.Box(V(0, 0, -.048f), V(.014f, .32f, .01f), Pal.White, .002f);
            for (int e = -1; e <= 1; e += 2)
            {
                float x = e * .15f;
                Facing(k, x, .13f, -.045f); k.Cylinder(Vector3.zero, .038f, .014f, Pal.White, 16, .003f); k.Pop();
                Facing(k, x, 0, -.045f);
                if (e < 0) k.Slab(new[] { new Vector2(-.045f, .075f), new(.045f, .075f), new(.1f, -.09f), new(-.1f, -.09f) }, 0, .014f, Pal.White, .003f);
                else k.Slab(new[] { new Vector2(-.07f, .075f), new(.07f, .075f), new(.055f, -.06f), new(-.055f, -.06f) }, 0, .014f, Pal.White, .003f);
                k.Pop();
                for (int f = -1; f <= 1; f += 2) k.Box(V(x + f * .028f, e < 0 ? -.13f : -.12f, -.052f), V(.034f, e < 0 ? .1f : .14f, .014f), Pal.White, .003f);
            }
        }

        /// Karo, kupa, sinek, maça.
        static void SuitsSign(MeshKit k)
        {
            Board(k, .92f, .36f, Pal.Black, Pal.Gold);
            for (int i = 0; i < 4; i++)
            {
                var c = i % 2 == 0 ? Pal.Red : Pal.White;
                Facing(k, -.3f + i * .2f, 0, -.045f);
                Suit(k, i, c);
                k.Pop();
            }
        }
        /// Düz duran kart sembolü: x sağ, z yukarı.
        static void Suit(MeshKit k, int kind, Pal c)
        {
            void Dot(float x, float z, float r) { k.Cylinder(V(x, 0, z), r, .014f, c, 18, .003f); }
            void Flat(params Vector2[] o) => k.Slab(o, 0, .014f, c, .003f);
            if (kind == 0) { Flat(new(0, .085f), new(.06f, 0), new(0, -.085f), new(-.06f, 0)); return; }
            if (kind == 1) { Dot(-.03f, .025f, .036f); Dot(.03f, .025f, .036f); Flat(new(-.062f, .01f), new(.062f, .01f), new(0, -.08f)); return; }
            Flat(new(-.012f, 0), new(.012f, 0), new(.03f, -.08f), new(-.03f, -.08f));
            if (kind == 2) { Dot(-.036f, -.008f, .034f); Dot(.036f, -.008f, .034f); Dot(0, .045f, .034f); return; }
            Dot(-.03f, -.012f, .036f); Dot(.03f, -.012f, .036f); Flat(new(-.062f, 0), new(0, .085f), new(.062f, 0));
        }

        /// Dumanı tüten fincan.
        static void CoffeeSign(MeshKit k)
        {
            Board(k, .66f, .48f, Pal.WoodDark, Pal.Gold);
            Facing(k, -.02f, -.045f, -.045f);
            k.Slab(new[] { new Vector2(-.12f, .07f), new(.12f, .07f), new(.09f, -.06f), new(.05f, -.09f), new(-.05f, -.09f), new(-.09f, -.06f) }, 0, .02f, Pal.White, .004f);
            k.Pop();
            k.Tube(new[] { V(.095f, 0, -.055f), V(.155f, .005f, -.055f), V(.165f, -.045f, -.055f), V(.125f, -.09f, -.055f), V(.07f, -.09f, -.055f) }, .011f, Pal.White, 6);
            k.Box(V(-.02f, -.155f, -.055f), V(.32f, .022f, .02f), Pal.White, .006f);
            for (int i = -1; i <= 1; i++) k.Tube(new[] { V(-.02f + i * .06f, .06f, -.052f), V(-.005f + i * .06f, .09f, -.052f), V(-.035f + i * .06f, .125f, -.052f), V(-.015f + i * .06f, .165f, -.052f) }, .008f, Pal.Cream, 6);
        }
    }
}
