namespace Casino
{
    /// Kulübün küçük gelir makineleri (#981). Kartları PackClubMoney.cs'te.
    public static partial class Shapes
    {
        public static void CashMachine(Shape s) { FromFile(s, "atm"); s.Seat(V(0, 0, -.55f), 0, 0, SeatKind.Stand); s.Foot(.64f, .68f, 0, -.05f); s.o.height = 1.68f; }

        public static void PhotoBooth(Shape s)
        {
            FromFile(s, "photobooth"); s.Seat(V(0, 0, -.62f), 0, 0, SeatKind.Stand); s.Foot(1.56f, .86f, 0, -.02f); s.o.height = 2.24f;
            s.Light(V(.2f, 1.7f, -.95f), Pal.GlowWarm, 3f, 1.2f); // tabelaya yakın olursa yazıyı yakıyor
        }

        public static void CigaretteMachine(Shape s) { FromFile(s, "cigmachine"); s.Seat(V(0, 0, -.48f), 0, 0, SeatKind.Stand); s.Foot(.84f, .55f, 0, -.05f); s.o.height = 1.54f; }

        public static void PopcornCart(Shape s) { FromFile(s, "popcorn"); s.Seat(V(0, 0, -.55f), 0, 0, SeatKind.Stand); s.Foot(1.02f, .72f, -.02f, 0); s.o.height = 1.66f; }

        public static void Karaoke(Shape s) { FromFile(s, "karaoke"); s.Seat(V(0, 0, -.75f), 0, 0, SeatKind.Stand); s.Foot(1.92f, 1.16f, 0, .08f); s.o.height = 1.42f; }
    }
}
