using System.Collections.Generic;
using System.Linq;

namespace Casino.Tycoon
{
    /// Üst çubuktaki beş gösterge. Yalnız Game.I.Add ile değişir.
    public enum Stat { Cash, Reputation, Heat, Satisfaction, Trust }

    /// Göstergenin ekrandaki adı her yerde aynıdır: Trust tek başına değil "Customer trust" yazılır.
    public static class StatNames
    {
        public static string Of(Stat s) => s == Stat.Trust ? "Customer trust" : s.ToString();

        /// "Customer trust +4", "Deniz loyalty −1"
        public static string Say(StatChange c) => c.label != null ? c.ToString() : Of(c.stat) + c.ToString()[c.Name.Length..];

        /// Tek cümle: "Customer trust −2, reputation −1." Değişen yoksa boş.
        public static string Say(List<StatChange> list)
        {
            if (list.Count == 0) return "";
            string text = string.Join(", ", list.Select(Say)).ToLowerInvariant();
            return char.ToUpperInvariant(text[0]) + text[1..] + ".";
        }
    }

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
