using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Personelin bütün sayıları tek yerde.
    public static class StaffTuning
    {
        /// İşe alınabilen roller, ekrandaki sırayla.
        public static readonly Role[] Roles = { Role.Dealer, Role.Guard, Role.Waiter, Role.Janitor, Role.Technician, Role.Bartender, Role.Doorman, Role.Manager, Role.Accountant, Role.Singer, Role.Cashier };

        public const int Candidates = 3, RefreshPrice = 20, MaxLevel = 5;
        /// Mekâna göre yeni aday ilanı bedeli (#547).
        public static readonly int[] RefreshPrices = { 20, 100, 400 };
        public static int RefreshPriceOf(int tier) => StaffEventTuning.ByTier(RefreshPrices, tier);
        /// 1. mekândan gelen rollerin mekân basamağına göre maaş çarpanı (#547).
        /// Masa, bar ve garson geliri mekânla yalnız fiyat kadar büyür (içki fiyatı ×2, masa fiyatı sınırlı): bu roller eski çarpanında kalır (RulePriceTests, VenuePriceTests).
        public static readonly float[] WageScale = { 1f, 2f, 4f };
        /// #1162: masa/bar dışındaki roller mekânın güncel kârıyla birlikte büyür ($850/$4.122/$18.918, docs/DENGE.md #1010).
        public static readonly float[] ProfitWageScale = { 1f, 3f, 6f };
        public const int ApprenticeWage = 15, ApprenticeLoyalty = 5;
        public const int HireLoyaltyMin = 2, HireLoyaltyMax = 4;
        public const float QuitChance = .5f;
        /// Eğitim (#593): yeni adayın bedelinin iki katı kadar, ama kişi kalır ve sadakati de artar.
        public const int HireFeeMin = 20, TrainNights = 1, TrainLoyalty = 1;
        public const float HireFeeShare = .5f;

        // ---------- rollerin etkisi: Staff.Mods ve işe alma ekranı aynı sayıyı okur ----------
        public const float WaiterDrinks = .04f, BartenderDrinks = .1f, AccountantCosts = .03f;
        /// Garson ve barmenlerin payı toplanır, birbirinin üstüne çarpılmaz (#786): altı garson ve iki barmen içkiyi 7 katına çıkarıyordu. Hepsi birlikte en çok bu kadar ekler.
        public const float DrinksMost = 1.5f;
        /// Bir çalışanın içki gelirine ekleyeceği pay. Bar çalışanı değilse 0.
        public static float DrinkShare(Role r, int skill) => r switch { Role.Waiter => WaiterDrinks * skill, Role.Bartender => BartenderDrinks * skill, _ => 0 };
        /// Yetenekten bağımsız pay ve yetenek puanı başına eklenen.
        public const int CashierComfort = 1, CleanerComfort = 2, GuardSecurity = 5, DoormanSecurity = 3, PerSkill = 1;

        /// 1980'ler liman, kulüp ve kumarhane atmosferine uygun İngilizce ad havuzları (cinsiyet ve yaş grubuna göre).
        public static readonly string[] FemaleYoung =
        {
            "Cindy", "Debbie", "Brenda", "Tammy", "Tina", "Wendy", "Tracy", "Kelly", "Julie", "Paula",
            "Stacy", "Lisa", "Amy", "Robin", "Becky", "Kathy", "Holly", "Jill", "Gina", "Jenny"
        };
        public static readonly string[] FemaleMiddle =
        {
            "Linda", "Susan", "Karen", "Donna", "Sharon", "Sandra", "Diane", "Nancy", "Janet", "Cheryl",
            "Carol", "Pamela", "Laura", "Valerie", "Christine", "Denise", "Rita", "Gloria", "Marilyn", "Connie"
        };
        public static readonly string[] FemaleElder =
        {
            "Dorothy", "Betty", "Helen", "Margaret", "Ruth", "Virginia", "Mildred", "Evelyn",
            "Eleanor", "Doris", "Frances", "Martha", "Alice", "Edith", "Gladys", "Irene"
        };
        public static readonly string[] MaleYoung =
        {
            "Danny", "Tommy", "Bobby", "Ricky", "Johnny", "Billy", "Eddie", "Joey", "Tony", "Scott",
            "Kevin", "Jason", "Brian", "Mark", "Chris", "Jeff", "Eric", "Todd", "Greg", "Craig"
        };
        public static readonly string[] MaleMiddle =
        {
            "Frank", "Raymond", "Paul", "Gary", "Larry", "Dennis", "Steve", "Terry", "Wayne", "Bruce",
            "Jerry", "Keith", "Roger", "Carl", "Phil", "Victor", "Martin", "Nick", "Sam", "Vincent"
        };
        public static readonly string[] MaleElder =
        {
            "Arthur", "Walter", "Harold", "Albert", "George", "Henry", "Edward", "Ralph",
            "Norman", "Howard", "Eugene", "Clarence", "Stanley", "Ernest", "Leonard", "Bernard"
        };

        public static readonly string[] FemaleNames = FemaleYoung.Concat(FemaleMiddle).Concat(FemaleElder).ToArray();
        public static readonly string[] MaleNames = MaleYoung.Concat(MaleMiddle).Concat(MaleElder).ToArray();
        public static readonly string[] Names = FemaleNames.Concat(MaleNames).ToArray();

        static readonly Dictionary<string, (Gender gender, AgeGroup age)> nameProfiles = BuildNameProfiles();
        static Dictionary<string, (Gender, AgeGroup)> BuildNameProfiles()
        {
            var d = new Dictionary<string, (Gender, AgeGroup)>(StringComparer.Ordinal);
            void Add(Gender g, AgeGroup a, string[] pool) { foreach (var n in pool) d[n] = (g, a); }
            Add(Gender.Female, AgeGroup.Young, FemaleYoung);
            Add(Gender.Female, AgeGroup.Middle, FemaleMiddle);
            Add(Gender.Female, AgeGroup.Elder, FemaleElder);
            Add(Gender.Male, AgeGroup.Young, MaleYoung);
            Add(Gender.Male, AgeGroup.Middle, MaleMiddle);
            Add(Gender.Male, AgeGroup.Elder, MaleElder);
            return d;
        }

        public static string[] NamesFor(Gender gender, AgeGroup age) => (gender, age) switch
        {
            (Gender.Female, AgeGroup.Young) => FemaleYoung,
            (Gender.Female, AgeGroup.Middle) => FemaleMiddle,
            (Gender.Female, AgeGroup.Elder) => FemaleElder,
            (Gender.Male, AgeGroup.Young) => MaleYoung,
            (Gender.Male, AgeGroup.Middle) => MaleMiddle,
            _ => MaleElder
        };

        public static string[] NamesFor(Gender gender) => gender == Gender.Female ? FemaleNames : MaleNames;

        public static string[] NamesFor(in Look look)
        {
            var (gender, age) = PersonCast.ProfileOf(look);
            return NamesFor(gender, age);
        }

        /// Verilen adın hangi cinsiyet ve yaş grubu havuzundan geldiğini söyler.
        public static bool TryProfileOf(string name, out Gender gender, out AgeGroup age)
        {
            if (name != null && nameProfiles.TryGetValue(name, out var p)) { (gender, age) = p; return true; }
            (gender, age) = (default, default);
            return false;
        }

        /// Ekrandaki rol adı.
        public static string Title(Role r) => r switch { Role.Guard => "Bouncer", Role.Janitor => "Cleaner", Role.Singer => "Performer", _ => r.ToString() };

        /// Kişinin işi: sanatçının şarkıcısı ve piyanisti ayrı yazılır.
        public static string Title(Worker w) => w.Role == Role.Singer ? w.pianist ? "Pianist" : "Singer" : Title(w.Role);

        /// Rol ne işe yarar? İşe alma ekranında adayların üstünde durur.
        public static string About(Role r) => Title(r) + ": " + r switch
        {
            Role.Dealer => "opens one game table.",
            Role.Guard => $"fewer fights and robberies. Each one adds {Percent(PoliceNumbers.BlockPerGuard)} to the chance to stop a robber, up to {Percent(PoliceNumbers.BlockMost)}.",
            Role.Waiter => "earns more from drinks when the bar is open.",
            Role.Janitor => "keeps the hall clean, so guests enjoy the night more.",
            Role.Technician => "repairs broken items after their first night and keeps them from breaking.",
            Role.Bartender => "opens the bar and sells drinks.",
            Role.Doorman => "turns away cheats and undercover police.",
            Role.Manager => "keeps your old venue open and earning.",
            Role.Accountant => $"lowers rent and electricity a little. The big help is with bribes: paying Haydar lowers Heat {Percent(PoliceNumbers.HiddenBribe - 1)} more, tax bribes add no Heat. Also tidies up tax books: {Percent(PoliceNumbers.BooksChance(1))} chance at skill 1, {Percent(PoliceNumbers.BooksChance(MaxLevel))} at skill {MaxLevel}. If it fails, the fine doubles and Heat +{PoliceNumbers.BooksHeat}.",
            Role.Cashier => "pays leaving guests at the cash desk, one at each window. Guests like a short line.",
            _ => "draws guests to your stage."
        };

        /// Yeteneğin ne işe yaradığı, tek kısa cümle. Sayıları Gain yazar, üzerine gelince görünür (#910).
        public static string GainShort(Role r) => r switch
        {
            Role.Dealer => "Better dealers earn more",
            Role.Guard => "Better bouncers keep the venue safer",
            Role.Waiter => "Better waiters sell more drinks",
            Role.Janitor => "Better cleaners keep guests more comfortable",
            Role.Technician => "Better technicians prevent more breakdowns",
            Role.Bartender => "Better bartenders sell more drinks",
            Role.Doorman => "Better doormen turn away more trouble",
            Role.Manager => "Better managers earn more at your old venue",
            Role.Accountant => "Better accountants cut bills and tidy books",
            Role.Cashier => "Better cashiers keep guests more comfortable",
            _ => "Better performers draw more guests"
        };

        /// Sabit katkı ve yetenek puanının karşılığı. Sayılar kuralların kendisinden gelir, elle yazılmaz.
        public static string Gain(Role r) => r switch
        {
            Role.Dealer => $"Each skill point: Table profit +{Percent(NightNumbers.LossPerSkill)}. Above {NightNumbers.DealerSkill}, hands played +{Percent(NightNumbers.HandsPerSkill)}",
            Role.Guard => $"Security +{GuardSecurity}, +{PerSkill} per skill point",
            Role.Waiter => $"Each skill point: Drink income +{Percent(WaiterDrinks)}",
            Role.Janitor => $"Comfort +{CleanerComfort}, +{PerSkill} per skill point",
            Role.Technician => $"Each skill point: Breakdowns -{Percent(WearNumbers.TechnicianPerSkill)}, faster repairs",
            Role.Bartender => $"Each skill point: Drink income +{Percent(BartenderDrinks)}",
            Role.Doorman => $"Security +{DoormanSecurity}, +{PerSkill} per skill point. Turns away {Percent(HiddenNumbers.TurnAway)} per skill point",
            Role.Manager => $"Old venue income {Percent(OldVenueNumbers.Share)}, +{Percent(OldVenueNumbers.PerSkill)} per skill point",
            Role.Accountant => $"Each skill point: Rent and electricity -{Percent(AccountantCosts)}, tax books chance +9 points",
            Role.Cashier => $"Comfort +{CashierComfort}, +{PerSkill} per skill point while at a desk",
            _ => $"Each skill point: Appeal +{ShowNumbers.Appeal(2) - ShowNumbers.Appeal(1)}, guests +{Percent(ShowNumbers.Demand(2) - ShowNumbers.Demand(1))}"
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
            Role.Cashier => (20, 40),
            _ => (150, 400)
        };

        /// Rolün verilen mekândaki maaş çarpanı. 2. ve 3. mekânda açılan uzman roller kendi basamağından büyür.
        public static float WageScaleOf(Role r, int tier)
        {
            int i = Mathf.Clamp(tier, 1, 3) - 1;
            return r switch
            {
                Role.Accountant => i < 2 ? 1f : ProfitWageScale[2], // bütün odalar açıkken indirimi maaşını karşılasın (#593, #1162)
                Role.Manager => i < 2 ? 1f : 2f,
                Role.Singer => i < 2 ? 1f : 1.5f,
                Role.Dealer or Role.Bartender or Role.Waiter => WageScale[i], // masa ve bar geliriyle sınırlı (#1162)
                _ => ProfitWageScale[i]
            };
        }

        /// Çırağın verilen mekândaki 1. yetenek maaşı.
        public static int ApprenticeWageOf(int tier) => Mathf.RoundToInt(ApprenticeWage * WageScaleOf(Role.Dealer, tier));

        /// Bir gecelik maaş: yetenekle doğrusal artar, mekân basamağıyla ölçeklenir.
        public static int Wage(Role r, int skill) => Wage(r, skill, 1);
        public static int Wage(Role r, int skill, int tier)
        {
            var (min, max) = Range(r);
            return Mathf.RoundToInt(Mathf.Lerp(min, max, (skill - 1f) / (MaxLevel - 1)) * WageScaleOf(r, tier));
        }

        /// İşe alımda peşin ödenen başlangıç bedeli: yarım gecelik maaş, en az HireFeeMin.
        public static int HireFee(Role r, int skill) => HireFee(r, skill, 1);
        public static int HireFee(Role r, int skill, int tier) => Mathf.Max(HireFeeMin, Mathf.RoundToInt(Wage(r, skill, tier) * HireFeeShare));

        /// Bir çalışanı bir yetenek puanı eğitmenin bedeli.
        public static int TrainPrice(Role r, int skill) => TrainPrice(r, skill, 1);
        public static int TrainPrice(Role r, int skill, int tier) => skill >= MaxLevel ? 0 : Wage(r, skill + 1, tier) * TrainNights;

        /// En çok kaç kişi. Barmen salondaki bar, kasiyer gişe sayısıyla sınırlı, krupiye sınırsız.
        public static int Max(Role r) => r switch
        {
            Role.Waiter => 6,
            Role.Guard => 4, // üçüncüde soygun tavanı dolar, dördüncü biri meşgulken yetişir (#593)
            Role.Janitor => 4,
            Role.Technician => 3,
            Role.Doorman or Role.Manager or Role.Singer => 2, // sahnede bir şarkıcı, bir piyanist
            Role.Accountant => 1,
            _ => int.MaxValue
        };
    }
}
