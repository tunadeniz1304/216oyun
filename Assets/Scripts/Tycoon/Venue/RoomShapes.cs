using System;
using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    /// Odaların salona açılan kapıları, tabelaları ve kahvehanenin vitrini.
    public static partial class Shapes
    {
        /// Kapı kasası ve tabelası. Merkez duvarın ortasında, zeminde; iki yüzü de aynıdır.
        public static void RoomDoor(MeshKit k, float gap, float wall, Pal frame, RoomKind kind)
        {
            const float h = 1.96f;
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * (gap / 2 + .025f), h / 2, 0), V(.07f, h, wall + .04f), frame, .01f);
            k.Box(V(0, h + .035f, 0), V(gap + .16f, .08f, wall + .05f), frame, .01f);
            RoomSign(k, h + .06f, kind);
        }

        /// Kapının ya da vitrinin üstünde, iki yüzü de okunan tabela. y: durduğu yer.
        static void RoomSign(MeshKit k, float y, RoomKind kind)
        {
            Action<MeshKit> draw = kind switch { RoomKind.Bar => BarSign, RoomKind.Toilet => ToiletSign, RoomKind.Front => CoffeeSign, RoomKind.SlotHall => SlotSign, RoomKind.Vip => VipSign, RoomKind.Vault => VaultSign, RoomKind.Stage => StageSign, _ => null }; // gizli girişin tabelası olmaz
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

        /// Kahvehanenin vitrini: alçak duvarın üstünde ahşap doğrama ve cam. Dış duvar alçalınca da ayakta kalır, içerisi camdan görünür.
        /// Merkez duvarın iç yüzünde; +z sokak.
        public static void ShopWindow(MeshKit k, float w, float sill, float wall, Pal frame)
        {
            const float h = 2.16f;
            float z = wall / 2;
            k.Box(V(0, sill + .03f, z), V(w + .1f, .07f, wall + .1f), frame, .012f);
            k.Box(V(0, h + .06f, z), V(w + .16f, .14f, wall + .06f), frame, .012f);
            for (int i = 0; i < 4; i++) k.Box(V((i - 1.5f) * (w - .06f) / 3, (sill + h) / 2, z), V(i is 0 or 3 ? .08f : .045f, h - sill, .1f), frame, .01f);
            k.Box(V(0, h - .42f, z), V(w, .04f, .07f), frame, .008f);
            float y = (sill + h) / 2 + .03f;
            k.GlassPane(V(0, y, z), V(w - .1f, 0, 0), V(0, h - sill - .08f, 0));
            k.GlassPane(V(0, y, z + .004f), V(-w + .1f, 0, 0), V(0, h - sill - .08f, 0));
            k.Push(V(0, 0, z));
            RoomSign(k, h + .13f, RoomKind.Front);
            k.Pop();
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
