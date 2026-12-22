using System.Collections.Generic;

namespace Casino
{
    public enum Who { Necmi, Baron, Inspector, Rich, Winner, Haydar, Riza, Hasan, Harac }

    /// Oyundaki bütün hikâye yazıları. Kural: bir balon, bir kısa cümle.
    public static class StoryText
    {
        public static string Name(Who w) => w switch { Who.Necmi => "Kara Necmi", Who.Baron => "Baron", Who.Inspector => "Müfettiş", Who.Rich => "Beyaz Takımlı", Who.Haydar => "Komiser Haydar", Who.Riza => "Tefeci Rıza", Who.Hasan => "Hasan Amca", Who.Harac => "Limandan biri", _ => "Emekli Öğretmen" };

        /// Sabah konuşmaları (gece numarasına göre).
        public static readonly Dictionary<int, (Who, string)[]> Day = new()
        {
            [1] = new[] { (Who.Necmi, "Dayın bu salonu sana bıraktı. Borcunu da."), (Who.Baron, "Yedi gece. On bin dolar. Yoksa anahtarlar benim."), (Who.Necmi, "Kapıyı aç patron, gerisi gelir.") },
            [2] = new[] { (Who.Necmi, "Rulet tekerine bir mıknatıs sığar. Ben görmedim, sen de duymadın."), (Who.Necmi, "Bir de şu duvardaki saat... Saate bakan eve gider.") },
            [3] = new[] { (Who.Necmi, "Bu gece müfettiş gelecek. Elinde defter olur."), (Who.Necmi, "Deftere yazılmadan hileyi kapat.") },
            [4] = new[] { (Who.Baron, "Bugün devret, borcu unutalım.") },
            [5] = new[] { (Who.Necmi, "Kasayı dibe koy. Parasını almaya giden slotların önünden geçsin.") },
            [6] = new[] { (Who.Necmi, "Baron sinirli. Bu gece kapıya iyi bak.") },
            [7] = new[] { (Who.Baron, "Son gece. Kahvemi senin salonunda içeceğim."), (Who.Necmi, "Dayın görse gurur duyardı. Aç kapıyı.") },
        };

        /// Gazetenin altındaki merak satırı: yarın ne var?
        public static readonly string[] Next = { "", "Kara Necmi sabah erkenden tornavida istemiş.", "Belediyenin önünde defterli biri görüldü.", "Baron’un arabası sokağın başında bekliyor.", "Slotlardan biri iki gündür garip sesler çıkarıyor.", "Baron’un adamları spor salonunda.", "Yarın son gece.", "" };

        public const string Counter = "Bir masa durmadan kaybediyor. Kart sayanı bul.", CounterOut = "Matematiği kuvvetliymiş.", WrongMan = "Yanlış adam. Bu da duyulur.", FightHint = "Kavga var! Üstüne tıkla.", NoGuard = "Güvenlik yok ki, kimi yollayalım?", RichAsk = "Masada sınır sevmem.", JackpotAsk = "Yedi, yedi, yedi! 1.200 dolar!", Caught1 = "Bu ne? Hile mi? İhtar bir.", Clean = "Defter boş. İyi geceler.", InspectorIn = "Defterli birini gördüm.", Broke = "Kasa ekside. Bir gece daha böyle giderse biteriz.", NeedGame = "Oynayacak masa yok patron.";

        public static (string title, string line) End(string k) => k switch
        {
            "honest" => ("Dürüst Patron", "Borç bitti. Defterde tek leke yok."),
            "wolf" => ("Şehrin Kurdu", "Borç bitti. Nasıl bittiğini Kara Necmi’yle sen biliyorsunuz."),
            "license" => ("Lisans Gitti", "İkinci ihtar. Kapıda artık mühür var."),
            "sold" => ("Anahtarlar Baron’da", "Borç silindi. Tabela da."),
            "bankrupt" => ("Kasa Boş", "Son fişi de Kara Necmi süpürdü."),
            _ => ("Yedinci Sabah", "Para yetmedi. Baron kahvesini bitirdi ve anahtarı aldı."),
        };
    }
}
