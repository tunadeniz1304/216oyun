using UnityEngine;

namespace Casino.Tycoon
{
    /// Personelin bütün sayıları tek yerde.
    public static class StaffTuning
    {
        /// İşe alınabilen roller, ekrandaki sırayla.
        public static readonly Role[] Roles = { Role.Dealer, Role.Guard, Role.Waiter, Role.Janitor, Role.Technician, Role.Bartender, Role.Doorman, Role.Manager, Role.Accountant, Role.Singer };

        public const int Candidates = 3, RefreshPrice = 20, MaxLevel = 5;
        public const int ApprenticeWage = 15, ApprenticeLoyalty = 5;
        public const int HireLoyaltyMin = 2, HireLoyaltyMax = 4;
        public const float QuitChance = .5f;
        public const int HireFeeMin = 20, TrainNights = 5;
        public const float HireFeeShare = .5f;

        // ---------- rollerin etkisi: Staff.Mods ve işe alma ekranı aynı sayıyı okur ----------
        public const float WaiterDrinks = .04f, BartenderDrinks = .1f, AccountantCosts = .03f;
        /// Yetenekten bağımsız pay ve yetenek puanı başına eklenen.
        public const int CleanerComfort = 2, GuardSecurity = 5, DoormanSecurity = 3, PerSkill = 1;

        /// Her iki cinsiyete de uyan adlar.
        public static readonly string[] Names =
        {
            "Deniz", "Umut", "Evren", "Ozan", "Derya", "Yağmur", "Güneş", "Toprak", "Rüzgar", "Ekin", "Ege", "Ada", "Aksel", "Alaz", "Aydın", "Bahar", "Barış", "Bilge", "Can", "Cemre",
            "Çağrı", "Çınar", "Devrim", "Doğa", "Duru", "Eren", "Esen", "Evrim", "Ferah", "Gökçe", "Görkem", "Güven", "Hayat", "Işık", "İlkay", "İlke", "İnci", "Kamer", "Kıvanç", "Koray",
            "Mutlu", "Nehir", "Nur", "Olcay", "Onur", "Özgür", "Özge", "Pınar", "Sezer", "Sezgin", "Su", "Suat", "Şafak", "Şans", "Tan", "Tunç", "Uğur", "Ufuk", "Yaşar", "Yüksel",
            "Zafer", "Arda", "Aras", "Birgül", "Cihan", "Ender", "Fikret", "Hikmet", "İsmet", "Muzaffer", "Nedim", "Nevzat", "Rahmet", "Sami", "Seçkin", "Selçuk", "Şenay", "Tuğçe", "Ümit", "Volkan"
        };

        /// Ekrandaki rol adı.
        public static string Title(Role r) => r switch { Role.Guard => "Bouncer", Role.Janitor => "Cleaner", Role.Singer => "Performer", _ => r.ToString() };

        /// Kişinin işi: sanatçının şarkıcısı ve piyanisti ayrı yazılır.
        public static string Title(Worker w) => w.Role == Role.Singer ? w.pianist ? "Pianist" : "Singer" : Title(w.Role);

        /// Rol ne işe yarar? İşe alma ekranında adayların üstünde durur.
        public static string About(Role r) => Title(r) + ": " + r switch
        {
            Role.Dealer => "opens one game table.",
            Role.Guard => "fewer fights and robberies.",
            Role.Waiter => "earns more from drinks when the bar is open.",
            Role.Janitor => "keeps the hall clean, so guests enjoy the night more.",
            Role.Technician => "repairs broken items after their first night and keeps them from breaking.",
            Role.Bartender => "opens the bar and sells drinks.",
            Role.Doorman => "turns away cheats and undercover police.",
            Role.Manager => "keeps your old venue open and earning.",
            Role.Accountant => $"lowers rent and electricity. Paying Haydar lowers Heat {Percent(PoliceNumbers.HiddenBribe - 1)} more; tax bribes add no Heat.",
            _ => "draws guests to your stage."
        };

        /// Bir yetenek puanının karşılığı. Sayılar kuralların kendisinden gelir, elle yazılmaz.
        public static string Gain(Role r) => "Each skill point: " + r switch
        {
            Role.Dealer => $"Table profit +{Percent(NightNumbers.LossPerSkill)}. Above {NightNumbers.DealerSkill}, hands played +{Percent(NightNumbers.HandsPerSkill)}",
            Role.Guard => $"Security +{PerSkill}",
            Role.Waiter => $"Drink income +{Percent(WaiterDrinks)}",
            Role.Janitor => $"Comfort +{PerSkill}",
            Role.Technician => $"Breakdowns -{Percent(WearNumbers.TechnicianPerSkill)}, faster repairs",
            Role.Bartender => $"Drink income +{Percent(BartenderDrinks)}",
            Role.Doorman => $"Security +{PerSkill}, turns away {Percent(HiddenNumbers.TurnAway)} more of them",
            Role.Manager => $"Old venue income +{Percent(OldVenueNumbers.PerSkill)}",
            Role.Accountant => $"Rent and electricity -{Percent(AccountantCosts)}",
            _ => $"Appeal +{ShowNumbers.Appeal(2) - ShowNumbers.Appeal(1)}, guests +{Percent(ShowNumbers.Demand(2) - ShowNumbers.Demand(1))}"
        };

        /// Adayın kartındaki ek satır: müdürün bulunduğun mekânda işi yok, oyuncu bunu maaşı ödemeden bilsin.
        /// Ortalamadan iyi krupiyenin kartında maaşının karşılığı yazar.
        public static string CardNote(Role r, int skill) => r switch
        {
            Role.Manager => "Runs your old venue after you move.",
            Role.Dealer when skill > NightNumbers.DealerSkill => "Plays more hands and keeps more of every bet.",
            _ => null
        };

        /// Ünlü şarkıcının (StarNight) getirdiği, işe alma ekranında.
        public static string AboutStar => $"Up to {Percent(StarNumbers.Demand - 1)} more guests, {Lang.Money(StarNumbers.Ticket)} tickets, reputation +{StarNumbers.Reputation}, then {StarNumbers.Rest} nights away.";

        static string Percent(float share) => Mathf.RoundToInt(share * 100) + "%";

        static (int min, int max) Range(Role r) => r switch
        {
            Role.Dealer => (30, 80),
            Role.Guard => (40, 90),
            Role.Waiter => (20, 45),
            Role.Janitor => (15, 30),
            Role.Technician => (35, 70),
            Role.Bartender => (25, 60),
            Role.Doorman => (30, 60),
            Role.Manager => (100, 200),
            Role.Accountant => (60, 120),
            _ => (150, 400)
        };

        /// Bir gecelik maaş: yetenekle doğrusal artar.
        public static int Wage(Role r, int skill)
        {
            var (min, max) = Range(r);
            return Mathf.RoundToInt(Mathf.Lerp(min, max, (skill - 1f) / (MaxLevel - 1)));
        }

        /// İşe alımda peşin ödenen başlangıç bedeli: yarım gecelik maaş, en az HireFeeMin.
        public static int HireFee(Role r, int skill) => Mathf.Max(HireFeeMin, Mathf.RoundToInt(Wage(r, skill) * HireFeeShare));

        /// Bir çalışanı bir yetenek puanı eğitmenin bedeli.
        public static int TrainPrice(Role r, int skill) => skill >= MaxLevel ? 0 : Wage(r, skill + 1) * TrainNights;

        /// En çok kaç kişi. Barmen salondaki bar sayısıyla sınırlı, krupiye sınırsız.
        public static int Max(Role r) => r switch
        {
            Role.Guard or Role.Waiter => 6,
            Role.Janitor => 4,
            Role.Technician => 3,
            Role.Doorman or Role.Manager or Role.Singer => 2, // sahnede bir şarkıcı, bir piyanist
            Role.Accountant => 1,
            _ => int.MaxValue
        };
    }
}
