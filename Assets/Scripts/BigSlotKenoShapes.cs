using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Dev slotun canlı yüzü (#973): üç büyük makara, yandaki kol ve tabelanın ampulleri.
    public static class GiantReels
    {
        public const string Lever = "giantlever", Bulbs = "giantbulbs";
        public static readonly ScreenFrame Glass = new() { at = new Vector3(0, 1.42f, -.305f), w = 1.38f, h = .69f, bulge = .02f, cols = 72, rows = 36 };
        /// Kolun mili ve topuzu (milden ölçülür), sol oyuncunun düğmesi.
        public static readonly Vector3 Pivot = new(.86f, .8f, -.28f), Knob = new(.1f, .42f, -.06f), Button = new(-.42f, .94f, -.41f);
        /// Elin kolda ve düğmede kaldığı süre.
        const float Grip = .55f, Press = .4f;
        const int Wide = 24, Cell = 18, Middle = 9;
        const float Speed = 9, Settle = .22f; // sembol/sn, durunca geri yaylanma

        /// İner, biraz durur, yavaş kalkar.
        static float Tilt(float t) => -65 * (t < .3f ? SmoothStep(0, 1, t / .3f) : 1 - SmoothStep(0, 1, (t - .5f) / .6f));
        public static Vector3 KnobAt(float t) => Pivot + Quaternion.Euler(Tilt(t), 0, 0) * Knob;

        public static void Draw(ScreenCanvas c, GiantRound r, float t, int look)
        {
            float late = r == null ? -1 : t - r.EndAt.Value;
            bool won = late >= 0 && r.Won, lit = won && (late > .7f || ScreenArt.Blink(r, late));
            for (int i = 0; i < 3; i++)
            {
                int x = i * Wide + 1, step = i == 1 ? -1 : 1, stop = r?.stops[i] ?? (look + i * 2) % ScreenArt.Symbols.Length;
                float left = r == null ? -1 : GiantRound.Stop(i) - t;
                bool spins = left > 0;
                c.Box(x, 0, Wide - 2, c.Rows, i == 1 ? Pal.LightGray : Pal.Cream, 0);
                if (spins && Effects.Fewer) continue; // az ışıkta makara akmaz, sembol yerine oturur
                if (lit) c.Box(x, Middle, Wide - 2, Cell, Pal.Leaf, 1);
                float way = spins ? left * Speed : r != null && -left < Settle && !Effects.Fewer ? -Sin(-left / Settle * PI) * .15f : 0;
                for (int n = CeilToInt(-way - 1.39f); n + way < 1.39f; n++)
                    c.Sprite(ScreenArt.Symbols[(int)Repeat(stop + n * step, ScreenArt.Symbols.Length)], x + 4, Middle + 2 + (n + way) * Cell, 2, ScreenArt.SlotInk, 2);
            }
            c.Box(0, Middle + Cell / 2f - .5f, c.Cols, 1, won ? Pal.GlowGreen : Pal.GlowRed, 4);
        }

        /// Kolu sağdaki oyuncu iki eliyle çeker, soldaki aynı anda düğmeye basar. Sağda kimse yoksa makine düğmeyle döner, kol durur.
        public static void Pose(Transform visual, PlacedItem item, GiantRound r, float t, float dt)
        {
            var lever = visual.Find(Lever);
            var bulbs = visual.Find(Bulbs);
            var left = Player(item, 0);
            var right = Player(item, 1);
            bool pulled = r != null && (right || !left);
            if (lever) lever.localRotation = Quaternion.Euler(pulled ? Tilt(t) : 0, 0, 0);
            float late = r == null ? -1 : t - r.EndAt.Value;
            bool dark = late >= 0 && r.Won && !WinSignature.Steady && Repeat(late, .24f) > .14f;
            if (bulbs && bulbs.gameObject.activeSelf == dark) bulbs.gameObject.SetActive(!dark);
            if (r == null || !item) return;

            if (right && t < Grip) HandReach.To(right, visual.TransformPoint(KnobAt(t)), true);
            if (left && t < Press) HandReach.To(left, visual.TransformPoint(Button));
            if (r.Won && late >= 0 && late - dt < 0) HallCheer.CelebrateTable(item); // ikisi birden kazanır
        }
        static Agent Player(PlacedItem item, int seat) => item && item.seats.Count > seat && item.seats[seat].user is { } a && a && a.Using ? a : null;
    }

    /// Keno panosunun ışıkları (#973): seksen kutu, çıkan yirmi sayı sırayla yanar.
    public static class KenoLights
    {
        public const int Columns = 10;
        public static readonly ScreenFrame Glass = new() { at = new Vector3(0, 1.62f, .172f), w = 1.56f, h = 1.0296f, cols = 100, rows = 66 };
        const int Wide = 9, High = 7;
        /// Duran panoda yanan sayılar (Berke'nin resmi).
        static readonly int[] idle = { 3, 11, 14, 22, 27, 33, 38, 41, 46, 52, 57, 60, 64, 69, 73, 78 };

        /// Sayının kutusu: sol alt köşe, piksel. Dördüncü sıradan sonra aralık var.
        public static Vector2 Corner(int number)
        {
            int i = number - 1, row = i / Columns;
            return new Vector2(i % Columns * 10 + .5f, 66 - 8 * (row + 1) - (row > 3 ? 2 : 0) + .5f);
        }
        static void Number(ScreenCanvas c, int number, Pal ink, int layer)
        {
            var at = Corner(number);
            string text = number.ToString();
            c.Text(text, at.x + 1, at.y + High / 2f, Wide - 2, 1, ink, layer);
        }

        public static void Draw(ScreenCanvas c, KenoRound r, float t)
        {
            var numbers = r?.numbers ?? idle;
            int lit = r?.Lit(t) ?? idle.Length;
            for (int i = 0; i < lit; i++)
            {
                var at = Corner(numbers[i]);
                bool newest = r != null && !Effects.Fewer && i == lit - 1 && t < r.EndAt;
                c.Box(at.x, at.y, Wide, High, newest ? Pal.White : Pal.Yellow, 1);
                Number(c, numbers[i], Pal.RedDark, 2);
            }
        }

        /// Sönük kutular ve sayıları eşyanın kendi modelindedir: oyunda yalnız yananlar çizilir.
        internal static void Still(MeshKit k)
        {
            var back = Glass;
            back.at.z += .004f;
            var c = new ScreenCanvas(back);
            float px = Glass.w / Glass.cols;
            for (int n = 1; n <= KenoPack.Numbers; n++)
            {
                var p = back.On(Corner(n).x + Wide / 2f, Corner(n).y + High / 2f, 0);
                k.Box(p + Vector3.forward * .011f, new Vector3(Wide * px, High * px, .02f), Pal.FeltBlue, .004f);
                Number(c, n, Pal.Gray, 1);
            }
            c.Into(k);
        }
    }

    public static partial class Shapes
    {
        /// Berke'nin dev slotu (docs/gorseller/atmosfer/giantslot.webp): boyalı kasa, üç pencere, ampullü tabela, yanda kol. Ön yüz -z.
        public static void GiantSlot(Shape s)
        {
            var k = s.k;
            Pal paint = s.A;
            const float half = .8f, top = 1.95f;
            var glass = GiantReels.Glass;

            // kaide ve yandan görünüşü verilen gövde
            k.Box(V(0, .08f, 0), V(1.7f, .16f, .9f), Pal.Black, .02f);
            var side = new Vector2[] { new(.16f, .42f), new(.16f, -.4f), new(.86f, -.4f), new(.99f, -.26f), new(top, -.26f), new(top, .42f) };
            SidePanel(k, 0, half * 2, paint, side);
            foreach (int e in new[] { -1, 1 })
            {
                var edge = new Vector3[4];
                for (int i = 0; i < 4; i++) edge[i] = V(e * half, side[i + 1].x, side[i + 1].y - .004f);
                k.Tube(edge, .018f, Pal.Gold, 8);
            }

            // makaraların penceresi
            k.Box(V(0, glass.at.y, -.275f), V(glass.w + .04f, glass.h + .04f, .05f), Pal.Black, .008f);
            k.Push(V(0, glass.at.y, -.29f));
            Frame(k, glass.w + .1f, glass.h + .1f, .05f, .05f, Pal.Gold);
            k.Pop();
            foreach (int e in new[] { -1, 1 }) k.Box(V(e * glass.w / 6, glass.at.y, -.325f), V(.034f, glass.h, .03f), Pal.Gold, .006f);
            var reels = new ScreenCanvas(glass);
            ScreenArt.Draw(reels, GiantSlotPack.Id, null, 0, ScreenLook(s.d));
            reels.Into(s.Part("screen", Vector3.zero));

            // kumanda rafı: solda büyük düğme
            k.Push(V(0, .92f, -.38f), Quaternion.Euler(-18, 0, 0));
            k.Box(Vector3.zero, V(1.52f, .04f, .26f), Pal.Steel, .012f);
            Knob(k, V(GiantReels.Button.x, .02f, 0), .06f, Pal.GlowWarm, true);
            Knob(k, V(0, .02f, 0), .045f, Pal.Red);
            Knob(k, V(.34f, .02f, 0), .045f, Pal.GlowGreen, true);
            k.Pop();

            // para tablası
            k.Box(V(0, .42f, -.405f), V(.92f, .26f, .04f), Pal.Gold, .014f);
            k.Box(V(0, .42f, -.424f), V(.8f, .16f, .02f), Pal.Black, .008f);
            Chips(k, -.14f, .345f, -.43f, 2, Pal.Gold);
            Chips(k, .1f, .345f, -.43f, 3, Pal.Gold);

            // tabela ve ampulleri
            k.Box(V(0, top + .22f, .01f), V(1.66f, .44f, .8f), paint, .04f);
            k.Box(V(0, top + .22f, -.395f), V(1.5f, .34f, .02f), Pal.Gold, .012f);
            k.Box(V(0, top + .22f, -.403f), V(1.46f, .3f, .02f), Pal.RedDark, .01f);
            NeonText(k, "GIANT 7", V(0, top + .225f, -.425f), 1.12f, .18f, Pal.GlowWarm, .021f);
            var bulbs = s.Part(GiantReels.Bulbs, Vector3.zero);
            for (int i = 0; i < 13; i++)
                foreach (int e in new[] { -1, 1 })
                {
                    var at = V((i - 6) * .127f, top + .22f + e * .2f, -.4f);
                    k.Ellipsoid(at, Vector3.one * .018f, Pal.Cream, 6, 4); // sönük ampul
                    bulbs.S = Sub.Glow;
                    bulbs.Ellipsoid(at, Vector3.one * .024f, Pal.GlowWarm, 8, 6);
                }

            // kol
            k.Push(V(half, GiantReels.Pivot.y, GiantReels.Pivot.z), Quaternion.Euler(0, 0, -90));
            k.Cylinder(Vector3.zero, .11f, .09f, Pal.Steel, 18, .012f);
            k.Pop();
            var arm = s.Part(GiantReels.Lever, GiantReels.Pivot);
            arm.Rod(V(.04f, 0, 0), GiantReels.Knob, .024f, Pal.SteelBright, 10);
            arm.Ellipsoid(V(.04f, 0, 0), Vector3.one * .045f, Pal.SteelDark, 12, 8);
            arm.Ellipsoid(GiantReels.Knob, Vector3.one * .075f, Pal.Red, 18, 12);

            MachineBackPanel(k, .22f, 1.88f, .42f, 1.1f);
            s.Light(V(0, 1.8f, -.75f), Pal.GlowWarm, 2.6f, 1);
            s.Seat(V(-.42f, 0, -.8f), 0, 0, SeatKind.Table);
            s.Seat(V(.62f, 0, -.82f), 12, 0, SeatKind.Table);
            s.Foot(1.96f, 1.5f, .1f, -.3f);
            s.o.nav = new List<Rect> { new(-.86f, -.5f, 1.9f, .95f) };
            s.o.height = top + .44f;
        }

        /// Berke'nin Keno panosu (kenoboard.webp): lacivert pano, altında ayakta kupon doldurulan raf. Sırtı duvara dayanır (WallBacked).
        public static void KenoBoard(Shape s)
        {
            var k = s.k;
            Pal frame = s.A;
            const float back = .3f, low = 1.03f, high = 2.37f, mid = (low + high) / 2;

            // pano
            k.Box(V(0, mid, (.18f + back) / 2), V(1.7f, high - low, back - .18f), Pal.Navy, .02f);
            k.Push(V(0, mid, .19f));
            Frame(k, 1.76f, high - low + .06f, .05f, .05f, frame);
            k.Pop();
            NeonText(k, "KENO", V(0, 2.235f, .165f), .5f, .13f, Pal.GlowWarm, .016f);
            KenoLights.Still(k);
            var lit = new ScreenCanvas(KenoLights.Glass);
            ScreenArt.Draw(lit, KenoPack.Id, null, 0);
            lit.Into(s.Part("screen", Vector3.zero));

            // raf
            k.Box(V(0, .05f, .16f), V(1.62f, .1f, .24f), Pal.Black, .01f);
            k.Box(V(0, .49f, .18f), V(1.68f, .8f, .24f), Pal.WoodDark, .014f);
            foreach (int e in new[] { -1, 0, 1 })
            {
                k.Box(V(e * .54f, .5f, .056f), V(.46f, .56f, .012f), Pal.Navy, .008f);
                k.Box(V(e * .54f, .5f, .062f), V(.5f, .6f, .012f), frame, .008f);
            }
            k.Box(V(0, .92f, .12f), V(1.76f, .05f, .36f), Pal.WoodDark, .014f);
            k.Box(V(0, .92f, -.064f), V(1.72f, .022f, .014f), frame, .005f);

            // kuponlar ve kalemler
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * .56f;
                k.Push(V(x - .05f, .947f, .06f), Quaternion.Euler(0, i * 23 - 19, 0));
                k.Box(Vector3.zero, V(.1f, .004f, .14f), Pal.Cream, 0);
                k.Box(V(0, .003f, .045f), V(.07f, .003f, .016f), Pal.Red, 0);
                k.Pop();
                k.Rod(V(x + .05f, .953f, .02f), V(x + .09f, .953f, .12f), .006f, Pal.Yellow, 6);
            }
            foreach (int e in new[] { -1, 1 })
            {
                k.Cylinder(V(e * .28f, .945f, .1f), .032f, .06f, frame, 12, .006f); // kalemlik
                for (int i = 0; i < 3; i++) k.Rod(V(e * .28f, .96f, .1f), V(e * .28f + (i - 1) * .022f, 1.06f, .1f - i % 2 * .02f), .006f, i == 1 ? Pal.Red : Pal.Yellow, 6);
            }

            s.Light(V(0, 1.8f, -.45f), Pal.GlowWarm, 2.2f, .8f);
            for (int i = 0; i < 3; i++) s.Seat(V((i - 1) * .56f, 0, -.36f), 0, 0, SeatKind.Table);
            s.Foot(1.8f, back + .8f, 0, (back - .8f) / 2);
            s.o.nav = new List<Rect> { new(-.88f, -.08f, 1.76f, back + .08f) }; // önü yürünür
            s.o.height = high + .03f;
        }
    }
}
