namespace Casino.Tycoon
{
    /// Üst çubuktaki beş gösterge. Yalnız Game.I.Add ile değişir.
    public enum Stat { Cash, Reputation, Heat, Satisfaction, Trust }

    public enum TrustLevel { Low, Medium, High }

    /// Oyunun içinde bulunduğu bölüm. Sıra: Map → Day → Night → Closing → Report → Day ...
    public enum Phase
    {
        /// Şehir haritası. Yeni oyun burada başlar, gündüzden de açılır.
        Map,
        /// Gündüz: eşya alınır, personel tutulur. Zaman işlemez.
        Day,
        /// Kapılar açık, saat işliyor.
        Night,
        /// Saat doldu, müşteriler çıkıyor.
        Closing,
        /// Gecenin raporu.
        Report,
        /// Oyun bitti ya da 60. gece doldu.
        Over
    }
}
