namespace Casino.Tycoon
{
    // Küçük parçaların yeni çeşitleri (#958). Hepsi eskisinin yanında ayrı kart; sayıları eskisiyle aynı.

    public class TulipSconcePack : ItemPack
    {
        public override string Key => "tulipsconce";
        public override string EnglishName => "Tulip sconce";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.WallDecor, wall = true, hDef = 1.85f, build = Shapes.TulipSconce };
        public override ItemStat MakeStats() => new() { price = 100, comfort = 1 };
    }

    public class MarbleTablePack : ItemPack
    {
        public override string Key => "marbletable";
        public override string EnglishName => "Marble table";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.Seating, a = new Swatch(PackWords.Cloth, Palette.Fabrics), b = new Swatch(PackWords.Wood, Palette.Woods, 1), seatsAdjustable = true, build = Shapes.MarbleTable };
        public override ItemStat MakeStats() => new() { price = 300, comfort = 3 };
    }

    public class RedRugPack : ItemPack
    {
        public override string Key => "redrug";
        public override string EnglishName => "Plain red rug";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, flat = true, len = new Dim(PackWords.Length, 1f, 12f, .5f, 3f), wid = new Dim(PackWords.Width, 1f, 10f, .5f, 1f), build = Shapes.RedRug };
        public override ItemStat MakeStats() => new() { price = 300, appeal = 3 };
    }

    public class SunsetPaintingPack : ItemPack
    {
        public override string Key => "sunsetpainting";
        public override string EnglishName => "Sunset painting";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.WallDecor, wall = true, hDef = 1.8f, build = Shapes.SunsetPainting };
        public override ItemStat MakeStats() => new() { price = 200, appeal = 2 };
    }

    public class SunburstClockPack : ItemPack
    {
        public override string Key => "sunburstclock";
        public override string EnglishName => "Sunburst clock";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.WallDecor, wall = true, hDef = 2.05f, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.SunburstClock };
        public override ItemStat MakeStats() => new() { price = 100, comfort = 1 };
    }

    public class ZigzagLedPack : ItemPack
    {
        public override string Key => "zigzagled";
        public override string EnglishName => "Zigzag light";
        public override int Venue => 2;
        public override ItemDef MakeCard() => new() { cat = PackWords.WallDecor, wall = true, hDef = 2.4f, len = new Dim(PackWords.Length, .6f, 8f, .2f, 2f), a = new Swatch(PackWords.Light, Palette.Glows, 3), b = new Swatch(PackWords.Frame, Palette.Frames, 3), build = Shapes.ZigzagLed };
        public override ItemStat MakeStats() => new() { price = 150, nightly = 5, appeal = 1 };
    }

    /// Yalnız süs: şarkıcı sahnedeki eski mikrofonu kullanır.
    public class RetroMicPack : ItemPack
    {
        public override string Key => "retromic";
        public override string EnglishName => "Retro microphone";
        public override int Venue => 3;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.RetroMic };
        public override ItemStat MakeStats() => new() { price = 150, appeal = 1 };
    }

    public class TravelTrunkPack : ItemPack
    {
        public override string Key => "traveltrunk";
        public override string EnglishName => "Travel trunk";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.TravelTrunk };
        public override ItemStat MakeStats() => new() { price = 50 };
    }

    /// Ayaklı cam paravan: yolu tam kapatmaz, duvar yerine geçmez.
    public class GlassScreenPack : ItemPack
    {
        public override string Key => "glassscreen";
        public override string EnglishName => "Glass screen";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.GlassScreen };
        public override ItemStat MakeStats() => new() { price = 200, appeal = 1 };
    }
}
