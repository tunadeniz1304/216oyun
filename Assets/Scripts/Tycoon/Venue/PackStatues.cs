namespace Casino.Tycoon
{
    // Kumarhanenin heykelleri, çiçeği ve saati (#983). Solma, erime ve saat başı ShortLived.cs'te.

    /// Altın aslan. Tek satılır; kapının iki yanına iki tane alınır.
    public class GoldenLionPack : ItemPack
    {
        public override string Key => "goldenlion";
        public override string EnglishName => "Golden lion";
        public override int Venue => 3;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.GoldenLion };
        public override ItemStat MakeStats() => new() { price = 2500, appeal = 6 };
    }

    /// Çiçek kulesi: yedi gecede solar, gündüz yenilenir.
    public class FlowerTowerPack : ItemPack
    {
        public override string Key => ShortLived.Flowers;
        public override string EnglishName => "Flower tower";
        public override int Venue => 3;
        public override string Does => $"Wilts after {ShortLived.FreshNights} nights. Fresh flowers cost {Lang.Money(ShortLived.FreshPrice)}.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.FlowerTower };
        public override ItemStat MakeStats() => new() { price = 600, appeal = 4 };
    }

    public class MarbleBustPack : ItemPack
    {
        public override string Key => "marblebust";
        public override string EnglishName => "Marble bust";
        public override int Venue => 3;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.MarbleBust };
        public override ItemStat MakeStats() => new() { price = 900, appeal = 3 };
    }

    /// Ayaklı saat: oyunun saatini gösterir, gece saat başı çalar.
    public class GrandClockPack : ItemPack
    {
        public override string Key => ShortLived.Clock;
        public override string EnglishName => "Grand clock";
        public override int Venue => 3;
        public override string Does => "Shows the time and chimes every hour.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.GrandClock };
        public override ItemStat MakeStats() => new() { price = 800, appeal = 3 };
    }

    /// Buz kuğu: bir gecelik.
    public class IceSwanPack : ItemPack
    {
        public override string Key => ShortLived.Swan;
        public override string EnglishName => "Ice swan";
        public override int Venue => 3;
        public override string Does => "Lasts one night. It melts by morning.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.IceSwan };
        public override ItemStat MakeStats() => new() { price = 500, appeal = 8 };
    }
}
