using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Hazır ekibin sayıları (#941, #1162), hepsi öneri. Paket tek tek almaktan ucuzdur, maaşlara ek yoktur.
    public static class CrewNumbers
    {
        public static readonly Role[] Roles = { Role.Dealer, Role.Waiter, Role.Bartender };
        /// İlk hangi geceden sonra gelir, iki teklif arasında en az kaç gece geçer, o sabahlarda gelme ihtimali.
        public const int From = 5, Wait = 7;
        public const float Chance = .35f;
        public const int SkillMin = 2, SkillMax = 4, LoyaltyMin = 4, LoyaltyMax = 5;
        /// Peşin bedelin tek tek almaya göre katı (0.8: %20 indirim); maaşlara eklenen pay (0: ek yok).
        public const float Fee = .8f, Raise = 0f;
    }

    /// Hazır ekip (#941): krupiye, garson ve barmen birlikte gelir. Biri giderse üçü de gider.
    public partial class Staff
    {
        /// Bugünkü teklif; yoksa boş.
        public IReadOnlyList<Worker> Crew => Data.crew ??= new();
        public int CrewFee => Mathf.RoundToInt(Crew.Sum(w => StaffTuning.HireFee(w.Role, w.skill, Tier)) * CrewNumbers.Fee);
        public int CrewWages => Crew.Sum(w => w.wage);

        /// Aynı ekipten hâlâ burada çalışanlar, kendisi hariç.
        public List<Worker> Mates(Worker w) => w == null || w.crew == 0 ? new() : Data.workers.FindAll(x => x != w && x.crew == w.crew);
        /// Kişi ve ekip arkadaşları: taşınırken birlikte seçilir.
        public List<Worker> Together(Worker w) { var all = Mates(w); all.Insert(0, w); return all; }

        /// Kartlarda, kişinin gittiği seçeneğin yanında: "Ada and Can leave too". Ekipten değilse null.
        public string MatesNote(Worker w) => Mates(w) is { Count: > 0 } mates ? $"{Names(mates)} leave{(mates.Count == 1 ? "s" : "")} too" : null;
        static string Names(List<Worker> who) => string.Join(" and ", who.Select(x => x.name));

        /// Sabah: dünkü teklif gider, ara sıra yenisi gelir.
        void CrewMorning()
        {
            Data.crew = new();
            if (G.Night < CrewNumbers.From || Data.crewNight > 0 && G.Night - Data.crewNight < CrewNumbers.Wait) return;
            if (G.Find<FirstNight>()?.Guiding == true || WhyLocked(Role.Bartender) == "Needs a bar") return;
            if (G.Dice("crew").NextDouble() < CrewNumbers.Chance) CallCrew();
        }

        /// Ekip bugün gelir. Yer varsa haber verir: dolu kadroda boşuna çağırmaz.
        internal void CallCrew()
        {
            Data.crew = new();
            Data.crewNight = G.Night;
            var dice = G.Dice("crew people");
            foreach (var r in CrewNumbers.Roles)
            {
                var w = NewWorker(r, dice.Next(CrewNumbers.SkillMin, CrewNumbers.SkillMax + 1));
                w.loyalty = dice.Next(CrewNumbers.LoyaltyMin, CrewNumbers.LoyaltyMax + 1);
                // Yeni teklifte maaş zammı yok (#1162); eski kayıtlardaki raise değeri olduğu gibi kalır.
                w.raise = Mathf.RoundToInt(w.wage * CrewNumbers.Raise);
                w.wage += w.raise;
                Data.crew.Add(w); // adı hemen tutulur, sıradaki aynı adı almaz
            }
            foreach (var w in Data.crew) w.crew = Data.crew[0].id;
            if (CrewLocked == null) Hud.I?.Toast("A crew of three wants to work here today. See Staff, Hire.", true);
            Changed?.Invoke();
        }

        /// Üçüne de yer var mı? null: var.
        string CrewLocked
        {
            get
            {
                foreach (var r in CrewNumbers.Roles)
                    if (WhyLocked(r) is { } why) return why == "You have enough" ? $"You have enough {StaffPanel.RolePlural(r).ToLowerInvariant()}" : why;
                return null;
            }
        }

        /// null: ekip işe alınabilir.
        public string WhyCannotHireCrew() => Crew.Count == 0 ? "No crew today" : CrewLocked ?? (G.Cash < CrewFee ? "Not enough cash" : null);

        /// Üçünü birden alır. Krupiye boş masa varsa hemen oturur.
        public bool HireCrew()
        {
            if (WhyCannotHireCrew() != null) return false;
            G.Add(Stat.Cash, -CrewFee, "Hiring fee");
            foreach (var w in Data.crew)
            {
                w.hired = G.Night;
                if (w.Role == Role.Dealer && EmptyTables() is { Count: > 0 } empty) w.table = empty[0].id;
            }
            Data.workers.AddRange(Data.crew);
            Data.crew = new();
            Changed?.Invoke();
            return true;
        }

        /// Son ayrılanla birlikte giden ekip arkadaşları.
        List<Worker> followed = new();

        /// Bütün ayrılışlar buradan geçer (taşınma hariç, orada ekip birlikte seçilir): biri çıkınca ekibi de çıkar.
        /// Ekipten giden krupiye, maaşsız kalıp giden gibi rakibe geçer.
        bool Leave(Worker w)
        {
            if (!Data.workers.Contains(w)) return false;
            followed = Mates(w);
            Data.workers.Remove(w);
            Remember(w);
            foreach (var mate in followed)
            {
                Data.workers.Remove(mate);
                if (mate.hired < G.Night) G.Find<Rivals>()?.TakeIn(mate);
            }
            return true;
        }

        /// Maaşsız gecenin raporunda: "Ada quit. Can and Su left too."
        public string QuitText(Worker gone) => $"{gone.name} quit." + (followed.Count > 0 ? $" {Names(followed)} left too." : "");
    }
}
