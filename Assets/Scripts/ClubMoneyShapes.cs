namespace Casino
{
    /// Kulübün küçük gelir makineleri (#981). Kartları PackClubMoney.cs'te.
    public static partial class Shapes
    {
        public static void CashMachine(Shape s) { FromFile(s, "atm"); s.Foot(.64f, .68f, 0, -.05f); s.o.height = 1.64f; }

        public static void PhotoBooth(Shape s)
        {
            FromFile(s, "photobooth"); s.Foot(1.56f, .86f, 0, -.02f); s.o.height = 2.24f;
            s.Light(V(0, 2.05f, -.5f), Pal.GlowWarm, 3f, 1.2f);
        }

        public static void CigaretteMachine(Shape s) { FromFile(s, "cigmachine"); s.Foot(.84f, .53f, 0, -.045f); s.o.height = 1.52f; }

        public static void PopcornCart(Shape s) { FromFile(s, "popcorn"); s.Foot(1.02f, .72f, -.02f, 0); s.o.height = 1.66f; }

        public static void Karaoke(Shape s) { FromFile(s, "karaoke"); s.Foot(1.92f, 1.16f, 0, .08f); s.o.height = 1.42f; }
    }
}
