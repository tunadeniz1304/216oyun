using System.Collections.Generic;

namespace Casino.Tycoon
{
    /// Gergin gecede salon sıkılaşır (#924): ısı yüksekken, baskın söylentisi varken ya da polis yoldayken personel sessizce toparlanır, geçince eski düzene döner.
    /// Yalnız görüntüdür: iş, ceza ve para değişmez. Herkes kendi küçük gecikmesiyle geçer.
    public class StaffAlert : GameSystem
    {
        /// En geç toparlananın gecikmesi, saniye. Öneri.
        public const float Slowest = 5;

        readonly HashSet<int> ready = new();
        bool tense;
        float since;

        /// Bu gece gergin mi?
        public static bool Tense(Game g) => g is { Venue: not null, Phase: Phase.Night or Phase.Closing } &&
            (g.Get(Stat.Heat) >= PoliceNumbers.RaidHot || g.Find<Police>() is { } p && (p.Rumoured > 1 || p.Coming || p.Raiding));

        /// Bu çalışan şu an sıkı düzende mi?
        public static bool On(Worker w) => w != null && Game.I is { Phase: Phase.Night or Phase.Closing } g && g.Find<StaffAlert>()?.ready.Contains(w.id) == true;

        /// Çalışanın gecikmesi: kimliğinden, yarım saniye ile Slowest arası.
        public static float Delay(Worker w) => .5f + (Slowest - .5f) * (w.id * 37 % 11 / 10f);

        /// Isı göstergesinin ipucuna eklenen kısa cümle.
        public static string Note(Game g) => Tense(g) && g.Find<Staff>()?.All.Count > 0 ? " Staff on alert." : "";

        public override void NightStart() => Calm();
        public override void NightEnd(NightReport report) => Calm();
        public override void MovedIn() => Calm();
        void Calm() { ready.Clear(); tense = false; since = 0; }

        public override void Tick(float dt)
        {
            bool now = Tense(G);
            if (now != tense) { tense = now; since = G.Clock; }
            if (!tense && ready.Count == 0 || G.Find<Staff>() is not { } staff) return;
            foreach (var w in staff.All)
                if (G.Clock - since >= Delay(w)) { if (tense) ready.Add(w.id); else ready.Remove(w.id); }
            if (!tense && G.Clock - since > Slowest) ready.Clear(); // bu arada işten ayrılan kalmasın
        }
    }
}
