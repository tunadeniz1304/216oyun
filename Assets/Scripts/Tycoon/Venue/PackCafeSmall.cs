namespace Casino.Tycoon
{
    // Kahvehanenin sekiz küçük süsü (#979): ucuz, yalnız görünüş. Modelleri Tools/item_models/cafe.py'de.

    public class TransistorRadioPack : ItemPack
    {
        public override string Key => "transistorradio";
        public override string EnglishName => "Transistor radio";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.TransistorRadio };
        public override ItemStat MakeStats() => new() { price = 80, appeal = 1 };
    }

    public class BeadCurtainPack : ItemPack
    {
        public override string Key => "beadcurtain";
        public override string EnglishName => "Bead curtain";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.WallDecor, wall = true, hDef = 1.25f, b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.BeadCurtain };
        public override ItemStat MakeStats() => new() { price = 90, appeal = 1 };
    }

    public class BeadHooksPack : ItemPack
    {
        public override string Key => "beadhooks";
        public override string EnglishName => "Prayer beads and keys";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.WallDecor, wall = true, hDef = 1.7f, b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.BeadHooks };
        public override ItemStat MakeStats() => new() { price = 60, appeal = 1 };
    }

    public class NewsStandPack : ItemPack
    {
        public override string Key => "newsstand";
        public override string EnglishName => "Newspaper table";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.NewsStand };
        public override ItemStat MakeStats() => new() { price = 90, appeal = 1 };
    }

    /// Yalnız süs: üstünde oynanmaz.
    public class BackgammonBoxPack : ItemPack
    {
        public override string Key => "backgammonbox";
        public override string EnglishName => "Backgammon box";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.BackgammonBox };
        public override ItemStat MakeStats() => new() { price = 80, appeal = 1 };
    }

    public class CoalBucketPack : ItemPack
    {
        public override string Key => "coalbucket";
        public override string EnglishName => "Coal bucket";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.CoalBucket };
        public override ItemStat MakeStats() => new() { price = 40, appeal = 1 };
    }

    public class FishCratePack : ItemPack
    {
        public override string Key => "fishcrate";
        public override string EnglishName => "Fish crate";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.FishCrate };
        public override ItemStat MakeStats() => new() { price = 50, appeal = 1 };
    }

    public class DoorTrayPack : ItemPack
    {
        public override string Key => "doortray";
        public override string EnglishName => "Tea tray stool";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.DoorTray };
        public override ItemStat MakeStats() => new() { price = 60, appeal = 1 };
    }
}
