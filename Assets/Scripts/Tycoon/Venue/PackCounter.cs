using UnityEngine;

namespace Casino.Tycoon
{
    public class SamovarPack : ItemPack
    {
        public override string Key => "samovar";
        public override string EnglishName => "Samovar";
        public override int Venue => 1;
        public override string Description => "Needs a working tea stove within 2 m to cheer guests around the stove.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Counter, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.Samovar };
        public override ItemStat MakeStats() => new() { price = 220 };
    }

    public class GumballPack : ItemPack
    {
        public override string Key => "gumball";
        public override string EnglishName => "Gumball machine";
        public override int Venue => 1;
        public override string Description => "Up to two machines earn cash from guests each night.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Counter, build = Shapes.Gumball };
        public override ItemStat MakeStats() => new() { price = 150 };
    }

    public class CeilingFanPack : ItemPack
    {
        public override string Key => "ceilingfan";
        public override string EnglishName => "Ceiling fan";
        public override int Venue => 1;
        public override string Description => "Cools nearby tables outside air conditioning range.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Equipment, flat = true, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.CeilingFan };
        public override ItemStat MakeStats() => new() { price = 200 };
    }

    public class TubeTvPack : ItemPack
    {
        public override string Key => "crttv";
        public override string EnglishName => "Tube TV";
        public override int Venue => 1;
        public override string Description => "Keeps guests coming on derby nights.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Equipment, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.TubeTv };
        public override ItemStat MakeStats() => new() { price = 280, nightly = 10, appeal = 2, comfort = 1, breaks = true };
    }

    public class SodaFridgePack : ItemPack
    {
        public override string Key => "sodafridge";
        public override string EnglishName => "Soda fridge";
        public override int Venue => 1;
        public override string Description => "Up to two fridges sell soda without a waiter.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Counter, build = Shapes.SodaFridge };
        public override ItemStat MakeStats() => new() { price = 340 };
    }

    public class Vending : GameSystem
    {
        public const string Income = "Vending";
        static readonly (string type, int limit)[] Rates = { ("gumball", 8), ("sodafridge", 20) };
        public override int Order => 1;

        public override void NightEnd(NightReport report)
        {
            if (BoatNight.Tonight || G.Find<NightShift>()?.Sim is not { } sim) return;
            // İlk mekânda 10, sonuncuda 8 müşteriyle tavana ulaşır.
            float share = Mathf.Clamp01(sim.Guests.Count / (11f - G.Venue.tier));
            int total = 0;
            foreach (var (type, limit) in Rates)
            {
                int count = 0;
                foreach (var d in G.Venue.hall.items)
                {
                    if (d.type != type || d.broken || G.OutOfUse(d) != null) continue;
                    if (++count == 2) break;
                }
                total += count * Mathf.RoundToInt(limit * share);
            }
            if (total > 0) G.Add(Stat.Cash, total, Income);
        }
    }
}

namespace Casino
{
    public static partial class Shapes
    {
        public static void Samovar(Shape s) { FromFile(s, "samovar"); s.Foot(.87f, .87f); s.o.height = 1.57f; }
        public static void Gumball(Shape s) { FromFile(s, "gumball"); s.Foot(.46f, .46f); s.o.height = 1.44f; }
        public static void TubeTv(Shape s)
        {
            FromFile(s, "crttv");
            s.k.Print("tv", V(-.09f, .765f, -.2295f), V(.46f, 0, 0), V(0, .37f, 0), Vector3.back, Sub.Screen, new Rect(.05f, 0, .9f, 1));
            s.Foot(1, .55f, 0, -.015f); s.o.height = 1.49f;
        }
        public static void SodaFridge(Shape s) { FromFile(s, "sodafridge"); s.Foot(.72f, .71f, 0, -.045f); s.o.height = 1.7f; }

        public static void CeilingFan(Shape s)
        {
            var model = ModelFile.Get("ceilingfan");
            var hub = V(0, 2.64f, 0);
            // Kanatlar ve bağlantıları döner, gövde ve zincir sabit kalır.
            bool Blade(int triangle)
            {
                for (int j = 0; j < 3; j++)
                    if (model.points[model.corners[triangle * 3 + j]].y is < .0005f or > .04f) return false;
                return true;
            }
            s.k.Push(hub);
            s.k.Model(model, name => ModelColour(s, name), i => !Blade(i));
            s.k.Pop();
            s.Part("fan", hub).Model(model, name => ModelColour(s, name), Blade);
            s.Foot(1.74f, 1.74f);
            s.o.nav = new();
            s.o.height = 3.05f;
        }
    }
}
