namespace Casino.Tycoon
{
    // Lamba, sütun ve piyanonun yeni modeli (#956). Eskilerin yerine geçmez, yanında satılır.

    /// Yelpaze başlıklı ayaklı lamba.
    public class FanLampPack : ItemPack
    {
        public override string Key => "fanlamp";
        public override string EnglishName => "Fan lamp";
        public override int Venue => 3;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.FanLamp };
        public override ItemStat MakeStats() => new() { price = 420, appeal = 2, comfort = 1 };
    }

    /// Aynalı sütun. Duvarlar indirilince o da alçalır (PlacedItem).
    public class MirrorColumnPack : ItemPack
    {
        public override string Key => "mirrorcolumn";
        public override string EnglishName => "Mirror column";
        public override int Venue => 3;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.MirrorColumn };
        public override ItemStat MakeStats() => new() { price = 700, appeal = 3 };
    }

    /// Kuyruklu piyano: gece kendisi çalar (Service.Play), yanındaki masalarda oynayan daha keyiflidir (Zones, #1003).
    public class GrandPianoPack : ItemPack
    {
        public override string Key => "grandpiano";
        public override string EnglishName => "Grand piano";
        public override int Venue => 3;
        public override string Does => "Plays by itself every night.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, a = new Swatch(PackWords.Cloth, Palette.Fabrics), build = Shapes.GrandPiano };
        public override ItemStat MakeStats() => new() { price = 1800, appeal = 5, comfort = 2 };
    }
}
