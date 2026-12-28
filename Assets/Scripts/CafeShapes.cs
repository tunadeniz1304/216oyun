namespace Casino
{
    /// Kahvehanenin küçük süsleri (#979). Kartları PackCafeSmall.cs'te.
    public static partial class Shapes
    {
        static void Small(Shape s, string file, float w, float d, float height = 0, float cx = 0, float cz = 0) { FromFile(s, file); s.Foot(w, d, cx, cz); if (height > 0) s.o.height = height; }

        public static void TransistorRadio(Shape s) => Small(s, "transistorradio", .64f, .38f, 1.02f, .03f);
        public static void BeadCurtain(Shape s) => Small(s, "beadcurtain", 1.2f, 2f);
        public static void BeadHooks(Shape s) => Small(s, "beadhooks", .8f, .66f);
        public static void NewsStand(Shape s) => Small(s, "newsstand", .8f, .56f, .52f);
        public static void BackgammonBox(Shape s) => Small(s, "backgammonbox", .6f, .6f, .8f);
        public static void CoalBucket(Shape s) => Small(s, "coalbucket", .64f, .46f, .56f, .11f);
        public static void FishCrate(Shape s) => Small(s, "fishcrate", .78f, .54f, .42f);
        public static void DoorTray(Shape s) => Small(s, "doortray", .5f, .5f, .84f);
    }
}
