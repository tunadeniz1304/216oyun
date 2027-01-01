namespace Casino.Tycoon
{
    /// Çekirdeğin sayıları. Her sistem kendi sayılarını kendi dosyasında tutar, buraya eklemez.
    public static class Tuning
    {
        public const int StartCash = 3000, Nights = 60;
        public const float StartReputation = 20, StartHeat = 0, StartSatisfaction = 50, StartTrust = 50;

        /// Bir gecenin uzunluğu (saniye, 1x hızda). Karar: 60-90 arası.
        public const float NightLength = 75;
        /// Bir mevsim kaç gece sürer (#918). Oyun sonbaharda başlar; mevsim yalnız sokağın görüntüsünü ve sesini değiştirir.
        public const int SeasonNights = 15;
        /// Ekrandaki saat: gece 21:00'de başlar, ilk mekân 03:00'te, sonrakiler 05:30'da kapanır (#831). Gecenin gerçek süresi aynıdır.
        public const int Opens = 21 * 60;
        public static int MinutesOpen(int tier) => tier > 1 ? 510 : 360;
        /// Şafağın sökmesi gecenin son kaç saniyesini alır? İlk mekânda şafak yoktur.
        public const float DawnSeconds = 12;
        /// Öneri: gecenin altıda beşi, ilk mekânda 02:00. Bundan sonra kapatmak erken sayılmaz, yoksa son anda kapatan hem parayı hem ısıyı kazanırdı.
        public const float EarlyFrom = NightLength * 2 / 3;
        public const float EarlyUntil = NightLength * 5 / 6;
        /// Kapanışta son müşteri takılırsa sabah en çok bu kadar bekler.
        public const float ClosingLimit = 7;

        /// Müşteri güveninin üç basamağı: bunun altı düşük, bunun üstü yüksek.
        public const float TrustLow = 34, TrustHigh = 67;
    }
}
