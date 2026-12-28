namespace Casino.Tycoon
{
    /// Araba çekilişinin standı (#987). Dükkânda yoktur: CarRaffle kutuya koyar. Üstündeki arabayı ItemData.variant söyler (RaffleCar), 0: boş.
    /// Modelleri Tools/item_models/car.py'de.
    public class CarStand : ItemPack
    {
        public const string Type = "carstand";
        public override string Key => Type;
        public override string EnglishName => "Car stand";
        public override int Venue => 0;
        public override string Does => "Draws guests while a raffle car is on it.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.CarStand };
        public override ItemStat MakeStats() => new() { price = 0 };
    }
}

namespace Casino
{
    public static partial class Shapes
    {
        static readonly string[] raffleCars = { null, "carcity", "carclassic", "carsport" };

        public static void CarStand(Shape s)
        {
            FromFile(s, "carstand");
            string car = raffleCars[UnityEngine.Mathf.Clamp(s.d.variant, 0, raffleCars.Length - 1)];
            if (car != null)
            {
                s.k.Push(V(0, .155f, -.08f), 0);
                FromFile(s, car);
                s.k.Pop();
            }
            s.Light(V(0, 1.7f, -.6f), Pal.GlowWarm, 3.6f, car != null ? 1.6f : .8f);
            s.Foot(3.34f, 1.8f);
            s.o.height = car != null ? 1.4f : .82f;
        }
    }
}
