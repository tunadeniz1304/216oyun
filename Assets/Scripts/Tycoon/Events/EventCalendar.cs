namespace Casino.Tycoon
{
    /// Sabit geceler (docs/OLAYLAR.md başındaki tablo). Haftalık sıralama ekranı ayrı iştir (#336).
    public static class EventCalendar
    {
        /// Bu gecenin sabit olayı, yoksa null.
        public static string Fixed(int night) =>
            night switch
            {
                2 => "6.1",
                3 => "5.1",
                5 => "9.1",
                6 => "7.1",
                30 or 60 => "9.4",
                _ => night > 0 && night % 7 == 0 ? "8.4" : null
            };

        /// Sabit olayın ilk geldiği gece; sabit değilse 0. Daha önce rastgele de gelmez.
        public static int FirstNight(string id) =>
            id switch { "6.1" => 2, "5.1" => 3, "9.1" => 5, "7.1" => 6, "8.4" => 7, "9.4" => 30, _ => 0 };

        /// Yalnız kendi gecelerinde gelenler.
        public static bool OnlyFixed(string id) => id is "8.4" or "9.4";
    }
}
