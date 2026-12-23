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
