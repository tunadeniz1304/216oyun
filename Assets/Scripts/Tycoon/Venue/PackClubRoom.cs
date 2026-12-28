using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino.Tycoon
{
    public abstract class ClubRoomPack : ItemPack
    {
        public const int MaxCopies = 3;
        public override int Venue => 2;
    }

    public class SpeakerStackPack : ClubRoomPack
    {
        public const string Id = "speakers";
        public override string Key => Id;
        public override string EnglishName => "Speaker stack";
        public override string Description => "Draws more dancers but makes nearby tables noisy.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.SpeakerStack };
        public override ItemStat MakeStats() => new() { price = 550, nightly = 5, breaks = true };
    }

    public class VinylWallPack : ClubRoomPack
    {
        public override string Key => "vinylwall";
        public override string EnglishName => "Vinyl wall";
        public override string Description => "Records on the wall add appeal.";
        public override ItemDef MakeCard() => new() { cat = PackWords.WallDecor, wall = true, hDef = 1.75f, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.VinylWall };
        public override ItemStat MakeStats() => new() { price = 350, appeal = 2 };
    }

    public class SynthStandPack : ClubRoomPack
    {
        public override string Key => "synth";
        public override string EnglishName => "Synth stand";
        public override string Description => "Adds appeal beside the DJ or anywhere on the floor.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.SynthStand };
        public override ItemStat MakeStats() => new() { price = 380, appeal = 2 };
    }

    public class SmokedMirrorPack : ClubRoomPack
    {
        public const string Id = "mirrorwall";
        public override string Key => Id;
        public override string EnglishName => "Smoked mirror";
        public override string Description => "Adds appeal against a wall.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.SmokedMirror };
        public override ItemStat MakeStats() => new() { price = 600, appeal = 3 };
    }

    public class RoundBoothPack : ClubRoomPack
    {
        public const string Id = "banquette";
        public override string Key => Id;
        public override string EnglishName => "Round booth";
        public override string Description => "Seats six guests together in comfort.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Seating, a = new Swatch(PackWords.Cloth, Palette.Fabrics), build = Shapes.RoundBooth };
        public override ItemStat MakeStats() => new() { price = 900, comfort = 5 };
    }

    public class GlassBlockBarPack : ClubRoomPack
    {
        public override string Key => Bars.Glass;
        public override string EnglishName => "Glass block bar";
        public override string Description => "A bartender can serve drinks here even in the main hall.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Counter, a = new Swatch(PackWords.Cloth, Palette.Fabrics), build = Shapes.GlassBlockBar };
        public override ItemStat MakeStats() => new() { price = 1900, nightly = 12, comfort = 5 };
    }
}

namespace Casino
{
    public static class Bars
    {
        public const string Glass = "glassblocks";
        public static bool Is(string type) => type is "bar" or Glass;
        // Musluk ve barmen kavisli tezgâhta aynı miktarda öne gelir.
        public const float TapOffset = -.16f;
        public static bool CanServe(ItemData d) => Is(d.type) && (d.type != Glass || Tycoon.Game.I?.OutOfUse(d) == null);
    }

    public static partial class Shapes
    {
        public static void SpeakerStack(Shape s)
        {
            FromFile(s, "speakers");
            s.Foot(1.36f, .55f); s.o.height = 1.67f;
        }

        public static void VinylWall(Shape s)
        {
            s.k.Push(V(0, -.015f, -.075f));
            FromFile(s, "vinylwall"); s.k.Pop();
            s.Foot(1.6f, 1.32f);
        }

        public static void SynthStand(Shape s)
        {
            s.k.Push(V(0, .012f, -.05f));
            FromFile(s, "synth"); s.k.Pop();
            s.Foot(1.2f, .48f); s.o.height = 1.07f;
        }

        public static void SmokedMirror(Shape s)
        {
            FromFile(s, "mirrorwall");
            s.Foot(1.69f, .32f, 0, -.09f); s.o.height = 1.94f;
        }

        public static void RoundBooth(Shape s)
        {
            FromFile(s, "banquette");
            s.Foot(2.42f, 1.62f, 0, .4f); s.o.height = .93f;
            // Ortadaki masa, arka yay ve iki kol. Giriş -z yönünde.
            s.o.nav = new()
            {
                new(-.36f, -.36f, .72f, .72f), new(-.75f, .58f, 1.5f, .63f),
                new(-1.21f, -.4f, .59f, 1.28f), new(.62f, -.4f, .59f, 1.28f)
            };
            for (int i = 0; i < 6; i++)
            {
                float yaw = (i - 2.5f) * 38;
                var p = V(Sin(yaw * Deg2Rad), 0, Cos(yaw * Deg2Rad)) * .80f;
                s.Seat(p, yaw + 180, .44f, SeatKind.Lounge);
            }
        }

        public static void GlassBlockBar(Shape s)
        {
            // Yay merkezi 210°; açık tarafı +z'ye çevir.
            const float centre = .99f;
            var k = s.k;
            k.Push(Matrix4x4.TRS(V(0, 0, centre), Quaternion.Euler(0, -60, 0), V(1, BarTop / 1.24f, 1)));
            FromFile(s, Bars.Glass); k.Pop();
            if (HasBeerTaps)
            {
                k.Push(V(0, 0, Bars.TapOffset));
                BeerTaps(k, s.L, BarTop); k.Pop();
            }
            for (int i = 0; i < 4; i++)
            {
                float yaw = (i - 1.5f) * 32;
                var p = V(0, 0, centre) - V(Sin(yaw * Deg2Rad), 0, Cos(yaw * Deg2Rad)) * 1.41f;
                k.Push(p, yaw); BarChair(k, Vector3.zero, s.A, 12); k.Pop();
                s.Seat(p, yaw, BarSeat + .01f, SeatKind.Bar);
            }
            s.Seat(V(0, 0, .72f + Bars.TapOffset), 180, 0, SeatKind.Bartender);
            s.Foot(2.7f, 1.55f, 0, .12f);
            s.o.height = HasBeerTaps ? BarTop + BeerTapHandleTopY : 1.18f;
            s.o.nav = new()
            {
                new(-.7f, -.65f, 1.4f, .85f),
                new(-1.35f, -.34f, .75f, .99f), new(.6f, -.34f, .75f, .99f)
            };
        }
    }
}
