using System.Collections.Generic;

namespace Casino
{
    /// "Arka Odadan Saraya" yazıları. Kural aynı: bir balon, bir kısa cümle.
    public static class RiseText
    {
        public static readonly Dictionary<int, (Who, string)[]> Day = new()
        {
            [1] = new[] { (Who.Riza, "Arka oda senin. Yedi gece sonra dört bin dolarımı isterim."), (Who.Necmi, "Para bir masaya ancak yeter. Hi-Lo ucuz, barbut kalabalık çeker. Birini seç.") },
            [2] = new[] { (Who.Necmi, "Masanın kuralını sen koyarsın. Cömert masa sevilir, sert masa kazandırır.") },
            [3] = new[] { (Who.Necmi, "Haydar bu gece uğrar. Komiserdir, çayı sever. Zarfı daha çok sever.") },
            [4] = new[] { (Who.Necmi, "Maaş günü. İçen çok olur, gözün salonda olsun.") },
            [5] = new[] { (Who.Necmi, "Bu gece derbi var. Televizyonu olan kazanır.") },
            [6] = new[] { (Who.Necmi, "Limandan birileri bizi soruyormuş. Kapıda bir adamımız olsa iyi olur.") },
            [7] = new[] { (Who.Riza, "Yarın sabah gelirim. Kahve içmeye değil."), (Who.Necmi, "Son gece. Aç kapıyı.") },
        };

        public const string Patrol = "Devriye! Araba kapının önündeyken ışık yanmasın.", PatrolOk = "Tamam", Passed = "Geçti. Aç ışığı.", Well = "Aferin. Kimse nefes almadı.", Seen = "Işığı gördüler!", Taxi = "Taksiymiş.", Bored = "Karanlıkta para dönmez, ışığı aç.",
            HaydarAsk = "Sokak bu ara sakin. Sakin kalması için bir zarf yeter.", HaydarYes = "Çay güzelmiş.", HaydarNo = "Şekeri azdı.",
            HasanIntro = "Hasan Amca bu. Her akşam gelir, hiç kazanmaz.", Hasan2 = "Bir el, sonra eve. Söz.", Hasan4 = "Evde ses yok. Burada var.", Hasan4Ring = "Nakit bitti. Alyans olur mu?", Hasan6 = "Bu sefer kesin dönecek.", HasanYes = "Sağ ol evladım.", HasanNo = "Peki. İyi geceler evladım.", HasanJob = "Demli mi olsun, açık mı?", HasanOut = "İyi ettin. Eve gitsin.",
            Drunk = "Şişeli adama dikkat. Üstüne tıkla, çıkaralım.", DrunkOut = "Paltosunu giydirdik, yolladık.", NoTv = "Herkes maçta. Televizyonumuz yok.", WithTv = "Maçı burada izliyorlar. Kasa bayram etti.",
            HaracAsk = "Bu sokakta her ışığın bir bedeli var. 400 dolar.", HaracKick = "Bizim çocuk kapıyı gösterdi.", HaracBroke = "Bardakları kırıp gittiler. Kapıda adam yok ki.", RizaIn = "Rıza geldi. Bakma o tarafa.",
            RaidAsk = "Kapıyı kırmadım, kıymetini bil.", DebtAsk = "Yedi gece doldu.", DebtPaid = "Seninle iş yapılır.", DebtShort = "O zaman kasayla masayı alıyorum.", Broke = "Kasa ekside. Bir gece daha böyle giderse Rıza anahtarı alır.", NoStove = "Çay ocağını satmışız, iş yok.";

        public static string HasanEnd(int h) => h switch { 3 => "Hasan Amca çay ocağında. Kartlara dönüp bakmıyor.", 4 => "Hasan Amca’nın alyansı hâlâ çekmecede.", 2 => "Hasan Amca iki akşamdır gelmiyor. İyi haber bu.", _ => "Hasan Amca dün akşam yine geldi." };
        public static (string title, string line) End(string k) => k switch { "muhur" => ("Kapıda Mühür", "İkinci baskından sonra ışığı artık kimse açmadı."), _ => ("Kasa Boş", "Rıza anahtarı aldı. Kahvehane yine kahvehane.") };
    }
}
