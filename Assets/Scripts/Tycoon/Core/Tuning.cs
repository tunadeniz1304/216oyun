namespace Casino.Tycoon
{
    /// Çekirdeğin sayıları. Her sistem kendi sayılarını kendi dosyasında tutar, buraya eklemez.
    public static class Tuning
    {
        public const int StartCash = 3000, Nights = 60;
        public const float StartReputation = 20, StartHeat = 0, StartSatisfaction = 50, StartTrust = 50;

        /// Bir gecenin uzunluğu (saniye, 1x hızda). Karar: 60-90 arası.
        public const float NightLength = 75;
        /// Öneri: 02:00. Bundan sonra kapatmak erken sayılmaz, yoksa son anda kapatan hem parayı hem ısıyı kazanırdı.
        public const float EarlyUntil = NightLength * 5 / 6;
        /// Kapanışta son müşteri takılırsa sabah en çok bu kadar bekler.
        public const float ClosingLimit = 7;

        /// Müşteri güveninin üç basamağı: bunun altı düşük, bunun üstü yüksek.
        public const float TrustLow = 34, TrustHigh = 67;
    }
}
