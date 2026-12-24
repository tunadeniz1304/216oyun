using System;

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
        public static bool OnlyFixed(string id) => id is "8.4" or "9.4" || Array.IndexOf(Story, id) >= 0;

        // ---------- kahvehanenin hikâyesi (#426) ----------
        /// İlk mekânın ikinci yarısı boş kalmasın: üç kart, sırayla.
        public static readonly string[] Story = { "10.1", "10.2", "10.3" };
        /// İlk kart bu geceden önce gelmez, sonrakiler öncekinden bu kadar gece sonra gelir: 12, 15, 18.
        public const int StoryFirst = 12, StoryGap = 3;

        /// Bu gece sıradaki hikâye kartı, yoksa null. Taşınan oyuncuda kalanı gelmez; sabit olayın gecesine denk gelirse bir gece kayar.
        /// seen: kartın geldiği gece, 0: gelmedi.
        public static string StoryOn(int night, int tier, Func<string, int> seen)
        {
            if (tier != 1 || night < StoryFirst || Fixed(night) != null) return null;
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
