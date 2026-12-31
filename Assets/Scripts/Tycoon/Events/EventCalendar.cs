using System;

namespace Casino.Tycoon
{
    /// Sabit geceler (docs/OLAYLAR.md başındaki tablo). Haftalık sıralama ekranı ayrı iştir (#336).
    public static class EventCalendar
    {
        // ---------- orta ve son oyunun durakları (öneri, #743) ----------
        /// Bir kere: kulüpte ünlü konuk, kumarhanede iki kat iddia ve rakibin gösterisi.
        public const int ClubStar = 24, BigBet = 42, RivalShow = 50;
        /// Küçük bayramlar: kaybeden oyuncu da bir bayram görsün diye büyüğünden önce de gelir.
        public static bool SmallHoliday(int night) => night == 20;
        /// Bu geceki haftalık iddia iki katı mı?
        public static bool IsBigBet(int night, int tier) => night == BigBet && tier >= 3;

        /// Bu gecenin sabit olayı, yoksa null.
        public static string Fixed(int night, int tier = 0) =>
            night switch
            {
                2 => "6.1",
                3 => "5.1",
                5 => "9.1",
                6 => "7.1",
                7 or 21 or 35 or 42 or 56 => "8.4",
                14 => tier <= 2 ? "8.5" : "8.4",
                20 or 30 or 60 => "9.4",
                ClubStar when tier == 2 => "6.5",
                28 => tier >= 2 ? "8.6" : "8.4",
                45 => tier >= 2 ? "9.2" : "8.5",
                49 => tier >= 2 ? "8.1" : "8.4",
                RivalShow when tier >= 3 => "8.7",
                53 when tier >= 3 => "9.11",
                58 when tier >= 3 => "9.12",
                _ => night > 60 && night % 7 == 0 ? "8.4" : null
            };

        /// Sabit olayın ilk geldiği gece; sabit değilse 0. Daha önce rastgele de gelmez.
        public static int FirstNight(string id) =>
            id switch { "6.1" => 2, "5.1" => 3, "9.1" => 5, "7.1" => 6, "8.4" => 7, "9.4" => 20, _ => 0 };

        /// Yalnız kendi gecelerinde gelenler.
        public static bool OnlyFixed(string id) => id is "8.4" or "9.4" or "9.11" or "9.12" or HouseWay.Card || Array.IndexOf(Story, id) >= 0;

        // ---------- kahvehanenin hikâyesi (#426) ----------
        /// Üç kart her mekânda sırayla gelir.
        public static readonly string[] Story = { "10.1", "10.2", "10.3" };
        /// İlk kart bu geceden önce gelmez, sonrakiler öncekinden bu kadar gece sonra gelir: 12, 15, 18.
        public const int StoryFirst = 12, StoryGap = 3;

        /// Bu gece sıradaki hikâye kartı, yoksa null. Sabit olayın gecesine denk gelirse bir gece kayar.
        /// seen: kartın geldiği gece, 0: gelmedi.
        public static string StoryOn(int night, int tier, Func<string, int> seen)
        {
            if (tier < 1 || night < StoryFirst || Fixed(night, tier) != null) return null;
            int before = 0;
            foreach (var id in Story)
            {
                int at = seen(id);
                if (at == 0) return before == 0 || night >= before + StoryGap ? id : null;
                before = at;
            }
            return null;
        }
    }
}
