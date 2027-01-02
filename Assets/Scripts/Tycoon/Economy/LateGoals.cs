using System;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    // Geç oyun hedeflerinin sayıları
    public static class LateGoalNumbers
    {
        public const int Tier = 3;
        /// Birinci olunmasa da zincir bu gece açılır: son 15 gece hedefsiz geçmesin (#543).
        public const int OpenNight = Events.LateFrom;
        /// Kumarhanede geçirilen bu kadar geceden sonra da açılır: erken taşınan oyuncu 45. geceyi hedefsiz beklemesin (#650).
        public const int SettleNights = 3;
        /// İlk hedef cirosu düşük salona göre: borçsuz oyuncunun gecelik kârıyla (docs/DENGE.md) iki üç gece. Sonrakiler hızla büyür, dolu salonu yine oyalar (#650).
        public const int FirstTarget = 8000, StepBase = 4000, StepGrow = 1000;
        public const int FirstBonus = 2500, BonusStep = 1000, HeatDrop = 10;
        /// Ünlü şarkıcıyla (StarNumbers.Fee) aynı: gece ortalama 9.800 dolar fazla kazandırır, kalanı itibar ve ısı içindir (#543).
        public const int GalaFee = 30000, GalaCover = 120, GalaRest = 4;
        public const float GalaDemand = 1.35f, GalaDrinks = 1.5f, GalaHeatTimes = .7f, GalaWhaleAt = 12f;
        public const int GalaAppeal = 10, GalaVips = 4, GalaReputation = 6, GalaHeatDrop = 8;
        /// Boş salonda gala parayı yakar: kumarhanede en az bu kadar oyun açık olmalı (#650).
        public const int GalaGames = 4;
        /// İlk kumarhane hedefinin ödülü: sıradaki gala bu oranla (#650).
        public const float GalaHalf = .5f;

        /// Büyük gala (#650): bir gala vermiş zengin kasanın tekrar tekrar harcayacağı yer. Kapı parası ücretini en dolu salonda bile çıkarmaz; karşılığı itibar ve ısıdır.
        public const int GrandFee = 75000, GrandCover = 200;
        public const float GrandDemand = 1.5f, GrandDrinks = 2, GrandHeatTimes = .5f;
        public const int GrandAppeal = 15, GrandVips = 8, GrandReputation = 10, GrandHeatDrop = 20;
        /// Kumarhanedeki ilk üç gala taban fiyattadır; sonra her iki galada bir gala ve büyük gala bir kademe büyür (#1162).
        public const int GalasBeforeScale = 3, GalaLevelEvery = 2, GalaMaxLevel = 5;
        public const int GalaFeeStep = 15000, GalaCoverStep = 30, GalaVipsStep = 1, GalaReputationStep = 1, GalaHeatDropStep = 2, GalaAppealStep = 2;
        public const float GalaDemandStep = .05f;
        public const int GrandFeeStep = 50000, GrandCoverStep = 100, GrandVipsStep = 2, GrandReputationStep = 2, GrandHeatDropStep = 5;
        public const float GrandDemandStep = .1f;

        // 1. mekân (kahvehane) ve 2. mekân (kulüp) hedef ve gala sayıları
        public const int MinTier = 1, ClubTier = 2;
        public const int CoffeeFirstTarget = 800, CoffeeStepBase = 350, CoffeeStepGrow = 50;
        public const int CoffeeFirstBonus = 250, CoffeeBonusStep = 100, CoffeeReputation = 2, CoffeeHeatDrop = 4;
        public const int ClubOpenNight = 35;
        public const int ClubFirstTarget = 3000, ClubStepBase = 1200, ClubStepGrow = 150;
        public const int ClubFirstBonus = 1200, ClubBonusStep = 300, ClubReputation = 2, ClubHeatDrop = 6;
        public const int FinalClubBonus = 4000, FinalClubReputation = 4;
        public const int FinalCasinoBonus = 15000, FinalCasinoReputation = 5;
        public const int ClubGalaFee = 6000, ClubGalaCover = 45;
        public const float ClubGalaDemand = 1.35f, ClubGalaDrinks = 1.5f, ClubGalaHeatTimes = .7f;
        public const int ClubGalaAppeal = 6, ClubGalaVips = 2, ClubGalaReputation = 4, ClubGalaHeatDrop = 6;

        public static int Target(int step) => Target(step, Tier);
        public static int Target(int step, int tier) => tier == 1
            ? CoffeeFirstTarget + step * CoffeeStepBase + step * (step + 1) / 2 * CoffeeStepGrow
            : tier < Tier
            ? ClubFirstTarget + step * ClubStepBase + step * (step + 1) / 2 * ClubStepGrow
            : FirstTarget + step * StepBase + step * (step + 1) / 2 * StepGrow;
        public static int Bonus(int step) => Bonus(step, Tier);
        public static int Bonus(int step, int tier) => tier == 1
            ? CoffeeFirstBonus + step * CoffeeBonusStep
            : tier < Tier
            ? ClubFirstBonus + step * ClubBonusStep
            : FirstBonus + step * BonusStep;

        static int ClampLevel(int level) => Mathf.Clamp(level, 0, GalaMaxLevel);
        /// Kaçıncı kumarhane galasından sonra hangi kademe? 0-2: taban, 3-4: 1, 5-6: 2, 7-8: 3, 9-10: 4, 11+: 5.
        public static int GalaLevel(int galas) =>
            galas < GalasBeforeScale ? 0 : Mathf.Clamp(1 + (galas - GalasBeforeScale) / GalaLevelEvery, 0, GalaMaxLevel);
        /// Bir kademenin ilk galası. 0. kademe satış için 1 gala sayar (büyük gala açılsın diye).
        public static int GalasForLevel(int level) =>
            level <= 0 ? 1 : GalasBeforeScale + (ClampLevel(level) - 1) * GalaLevelEvery;

        public static int GalaFeeFor(int tier, bool grand = false, int level = 0) =>
            tier < Tier ? ClubGalaFee : grand ? GrandFee + ClampLevel(level) * GrandFeeStep : GalaFee + ClampLevel(level) * GalaFeeStep;
        public static int GalaCoverFor(int tier, bool grand = false, int level = 0) =>
            tier < Tier ? ClubGalaCover : grand ? GrandCover + ClampLevel(level) * GrandCoverStep : GalaCover + ClampLevel(level) * GalaCoverStep;
        public static float GalaDemandFor(int tier, bool grand = false, int level = 0) =>
            tier < Tier ? ClubGalaDemand : grand ? GrandDemand + ClampLevel(level) * GrandDemandStep : GalaDemand + ClampLevel(level) * GalaDemandStep;
        public static float GalaDrinksFor(int tier, bool grand = false, int level = 0) => tier < Tier ? ClubGalaDrinks : grand ? GrandDrinks : GalaDrinks;
        public static float GalaHeatTimesFor(int tier, bool grand = false, int level = 0) => tier < Tier ? ClubGalaHeatTimes : grand ? GrandHeatTimes : GalaHeatTimes;
        public static int GalaAppealFor(int tier, bool grand = false, int level = 0) =>
            tier < Tier ? ClubGalaAppeal : grand ? GrandAppeal : GalaAppeal + ClampLevel(level) * GalaAppealStep;
        public static int GalaVipsFor(int tier, bool grand = false, int level = 0) =>
            tier < Tier ? ClubGalaVips : grand ? GrandVips + ClampLevel(level) * GrandVipsStep : GalaVips + ClampLevel(level) * GalaVipsStep;
        public static int GalaReputationFor(int tier, bool grand = false, int level = 0) =>
            tier < Tier ? ClubGalaReputation : grand ? GrandReputation + ClampLevel(level) * GrandReputationStep : GalaReputation + ClampLevel(level) * GalaReputationStep;
        public static int GalaHeatDropFor(int tier, bool grand = false, int level = 0) =>
            tier < Tier ? ClubGalaHeatDrop : grand ? GrandHeatDrop + ClampLevel(level) * GrandHeatDropStep : GalaHeatDrop + ClampLevel(level) * GalaHeatDropStep;
        public static int FinalBonusFor(int tier) => tier < Tier ? FinalClubBonus : FinalCasinoBonus;
        public static int FinalReputationFor(int tier) => tier < Tier ? FinalClubReputation : FinalCasinoReputation;
    }

    // Kumarhanede şehrin birincisi olunca ya da son 15 gecede açılan, büyüyerek tekrarlanan hedefler ve gala gecesi
    public class LateGoals : GameSystem<LateGoals.Save>
    {
        [Serializable]
        public class Save
        {
            public int step;
            public int earned;
            public int galaNight;
            public int clubStep;
            public int clubEarned;
            public int coffeeStep;
            public int coffeeEarned;
            public bool finalDone;
            public int galaPaid;
            /// Sıradaki kumarhane galası yarı fiyatına mı, tutulan gala büyük mü, kumarhanede kaç gala verildi? (#650)
            public bool galaHalf, galaGrand;
            public int galas;
        }

        public const string GalaName = "Gala night", GalaCoverName = "Gala entry", ClubNightName = "Club gala", GrandName = "Grand gala", FinalKey = "final-run", FinalReason = "60-night run";

        static string VipForecast(int extra)
        {
            var g = Game.I;
            if (g?.Venue == null || !Rooms.Has(RoomKind.Vip)) return "VIPs need a VIP room";
            if (Rooms.Unfinished(RoomKind.Vip)) return "The VIP room opens tomorrow";
            int seats = 0;
            if (g.Find<NightShift>() is { } shift)
                foreach (var table in shift.Plan().tables)
                    if (table.vip && table.open) seats += table.seats;
            float want = g.Value(VipRoom.Guests), reputation = g.Get(Stat.Reputation);
            if (g.Find<LateGoals>() is { GalaBooked: true } late)
                want -= late.VipsOf(late.Data.galaGrand);
            int more = NightNumbers.Vips(want + extra, reputation, seats) - NightNumbers.Vips(want, reputation, seats);
            return more == 0 ? "your VIP seats are full" : $"about {more} more VIPs";
        }

        /// Çarpanı işaretli yüzdeye çevirir: 1,5 → +50%, 0,7 → −30%.
        static string SignedPercent(float times) => times >= 1
            ? $"+{Mathf.RoundToInt((times - 1) * 100)}%"
            : $"−{Mathf.RoundToInt((1 - times) * 100)}%";

        /// Gala ipucunda yazan: ücretin karşılığı. Kademe büyüdükçe sayılar da büyür (#1162).
        public static string GalaAboutAt(int level) =>
            $"${LateGoalNumbers.GalaCoverFor(LateGoalNumbers.Tier, false, level)} entry, {SignedPercent(LateGoalNumbers.GalaDemandFor(LateGoalNumbers.Tier, false, level))} guests, {VipForecast(LateGoalNumbers.GalaVipsFor(LateGoalNumbers.Tier, false, level))}, {SignedPercent(LateGoalNumbers.GalaDrinksFor(LateGoalNumbers.Tier, false, level))} drinks. " +
            $"Appeal +{LateGoalNumbers.GalaAppealFor(LateGoalNumbers.Tier, false, level)}, Reputation +{LateGoalNumbers.GalaReputationFor(LateGoalNumbers.Tier, false, level)}, Heat −{LateGoalNumbers.GalaHeatDropFor(LateGoalNumbers.Tier, false, level)}, Heat gain {SignedPercent(LateGoalNumbers.GalaHeatTimesFor(LateGoalNumbers.Tier, false, level))}. " +
            $"Whale visits if a VIP table (guests feel {NightNumbers.Of(GuestType.Whale).tolerance:0}% edge or less) is open.";
        public static string GalaAbout => GalaAboutAt(0);

        /// Kulüp galası: balina sözü vermez.
        public static string ClubGalaAbout =>
            $"${LateGoalNumbers.ClubGalaCover} entry, {SignedPercent(LateGoalNumbers.ClubGalaDemand)} guests, {VipForecast(LateGoalNumbers.ClubGalaVips)}, {SignedPercent(LateGoalNumbers.ClubGalaDrinks)} drinks. " +
            $"Appeal +{LateGoalNumbers.ClubGalaAppeal}, Reputation +{LateGoalNumbers.ClubGalaReputation}, Heat −{LateGoalNumbers.ClubGalaHeatDrop}, Heat gain {SignedPercent(LateGoalNumbers.ClubGalaHeatTimes)}.";

        /// Büyük gala: yalnız paranın karşılığı, balina şartı öteki açıklamada yazar.
        public static string GrandAboutAt(int level) =>
            $"${LateGoalNumbers.GalaCoverFor(LateGoalNumbers.Tier, true, level)} entry, {SignedPercent(LateGoalNumbers.GalaDemandFor(LateGoalNumbers.Tier, true, level))} guests, {VipForecast(LateGoalNumbers.GalaVipsFor(LateGoalNumbers.Tier, true, level))}. " +
            $"Reputation +{LateGoalNumbers.GalaReputationFor(LateGoalNumbers.Tier, true, level)}, Heat −{LateGoalNumbers.GalaHeatDropFor(LateGoalNumbers.Tier, true, level)}, Heat gain {SignedPercent(LateGoalNumbers.GalaHeatTimesFor(LateGoalNumbers.Tier, true, level))}.";
        public static string GrandAbout => GrandAboutAt(0);

        /// Kademe eki: taban ada yazmaz, sonrakiler Roma rakamıyla büyür ("Grand gala II").
        static readonly string[] GalaSuffix = { "", " II", " III", " IV", " V", " VI" };
        public static string GrandNameAt(int level) => GrandName + GalaSuffix[Mathf.Clamp(level, 0, LateGoalNumbers.GalaMaxLevel)];
        public static string GalaNameAt(int level) => GalaName + GalaSuffix[Mathf.Clamp(level, 0, LateGoalNumbers.GalaMaxLevel)];

        public static string MilestoneReason(int step) => $"House milestone {step + 1}";
        public static string CoffeeMilestoneReason(int step) => $"Coffee house milestone {step + 1}";
        public static string ClubMilestoneReason(int step) => $"Club milestone {step + 1}";

        public override int Order => 70;

        public event Action<Goal> Reached;

        bool wasActive, galaPlayed, galaGrand, galaWhaleSent;
        int galaTier;

        int CurrentTier => G.Venue?.tier ?? 0;
        public bool IsCoffee => CurrentTier == 1;
        public bool IsClub => CurrentTier == LateGoalNumbers.ClubTier;

        public bool Active
        {
            get
            {
                if (G.Venue == null || G.Venue.tier < LateGoalNumbers.MinTier) return false;
                var goals = G.Find<Goals>();
                return goals != null ? goals.AllowsLateGoals(G.Venue.tier, G.Night) : G.Venue.tier >= LateGoalNumbers.Tier || G.Night >= LateGoalNumbers.ClubOpenNight;
            }
        }
        public int Step => Data.step + Data.clubStep + Data.coffeeStep;
        public int TierStep => IsCoffee ? Data.coffeeStep : IsClub ? Data.clubStep : Data.step;
        public int Earned => IsCoffee ? Data.coffeeEarned : IsClub ? Data.clubEarned : Data.earned;
        public int Target => LateGoalNumbers.Target(TierStep, CurrentTier >= LateGoalNumbers.MinTier ? CurrentTier : LateGoalNumbers.Tier);
        public int Percent => Target > 0 ? Mathf.Clamp(Mathf.FloorToInt(100f * Earned / Target), 0, 99) : 0;
        public string Progress => $"{Lang.Money(Earned)} / {Lang.Money(Target)}";
        public Goal Current => Active ? GoalOf(TierStep, CurrentTier) : null;
        public bool FinalActive => G.Venue != null && G.Venue.tier >= LateGoalNumbers.ClubTier && G.Night >= LateGoalNumbers.OpenNight && G.Night <= Tuning.Nights && !Data.finalDone && !G.Core.endless;
        public Goal FinalGoal => FinalActive ? FinalGoalOf(CurrentTier) : null;
        public string FinalProgress => $"{Mathf.Min(G.Night, Tuning.Nights)} / {Tuning.Nights}";

        public static Goal GoalOf(int step) => GoalOf(step, LateGoalNumbers.Tier);

        public static Goal GoalOf(int step, int tier) => tier == 1 ? new()
        {
            key = $"coffee-late-{step + 1}",
            tier = 1,
            text = $"Earn {Lang.Money(LateGoalNumbers.Target(step, 1))} profit",
            reward = $"{Lang.Money(LateGoalNumbers.Bonus(step, 1))}, reputation +{LateGoalNumbers.CoffeeReputation}, Heat −{LateGoalNumbers.CoffeeHeatDrop}"
        } : tier < LateGoalNumbers.Tier ? new()
        {
            key = $"club-late-{step + 1}",
            tier = LateGoalNumbers.ClubTier,
            text = $"Earn {Lang.Money(LateGoalNumbers.Target(step, LateGoalNumbers.ClubTier))} profit",
            reward = $"{Lang.Money(LateGoalNumbers.Bonus(step, LateGoalNumbers.ClubTier))}, reputation +{LateGoalNumbers.ClubReputation}, Heat −{LateGoalNumbers.ClubHeatDrop}"
        } : new()
        {
            key = $"late-{step + 1}",
            tier = LateGoalNumbers.Tier,
            text = $"Earn {Lang.Money(LateGoalNumbers.Target(step, LateGoalNumbers.Tier))} profit",
            reward = $"{Lang.Money(LateGoalNumbers.Bonus(step, LateGoalNumbers.Tier))}, Heat −{LateGoalNumbers.HeatDrop}" + (step == 0 ? ", next gala at half price" : "")
        };

        public static Goal FinalGoalOf(int tier)
        {
            tier = Mathf.Max(tier, LateGoalNumbers.ClubTier);
            return new()
            {
                key = FinalKey,
                tier = tier,
                text = $"Reach night {Tuning.Nights}",
                reward = $"{Lang.Money(LateGoalNumbers.FinalBonusFor(tier))}, reputation +{LateGoalNumbers.FinalReputationFor(tier)}"
            };
        }

        public static bool NothingLeftToBuy(Game g)
        {
            if (g?.Venue == null || VenueDefs.Of(g.Venue.tier + 1) != null) return false;
            if (Rooms.AnyForSale) return false;
            foreach (var p in Rooms.Parcels) if (!Rooms.Owns(p.kind)) return false;
            foreach (var r in Rooms.Owned) if (Rooms.NextStep(r.kind) != null) return false;
            foreach (var r in VenueNumbers.Renovations)
                if (!Renovation.Has(r.kind)) return false;
            return true;
        }

        int TierForGala => CurrentTier >= LateGoalNumbers.ClubTier ? CurrentTier : LateGoalNumbers.Tier;
        /// Kaçıncı gala kademesi? Kumarhane galaları sayısından gelir, kayda yeni alan eklemez (#1162).
        public int GalaLevel => LateGoalNumbers.GalaLevel(Data.galas);
        int FullFeeOf(bool grand) => LateGoalNumbers.GalaFeeFor(TierForGala, grand, GalaLevel);
        int CoverOf(bool grand) => LateGoalNumbers.GalaCoverFor(TierForGala, grand, GalaLevel);
        int VipsOf(bool grand) => LateGoalNumbers.GalaVipsFor(TierForGala, grand, GalaLevel);
        public bool CanShowGala => G.Venue != null && (G.Venue.tier >= LateGoalNumbers.Tier || G.Venue.tier >= LateGoalNumbers.ClubTier && Active);
        public int GalaFee => FeeOf(false);
        /// Büyük galanın yarı fiyatı yoktur, yarı fiyat yalnız ötekine geçer.
        public int FeeOf(bool grand)
        {
            int fee = FullFeeOf(grand);
            return !grand && HalfPrice ? Mathf.RoundToInt(fee * LateGoalNumbers.GalaHalf) : fee;
        }
        public bool HalfPrice => Data.galaHalf && CurrentTier >= LateGoalNumbers.Tier;
        /// Büyük gala ilk kumarhane galasından sonra sunulur.
        public bool SellsGrand => CurrentTier >= LateGoalNumbers.Tier && Data.galas > 0;
        public string GalaTitle => IsClub ? ClubNightName : GalaBooked && Data.galaGrand ? GrandNameAt(GalaLevel) : GalaBooked ? GalaNameAt(GalaLevel) : GalaName;
        public string GalaAboutText => IsClub ? ClubGalaAbout : GalaAboutAt(GalaLevel);
        public bool GalaBooked => CanShowGala && Data.galaNight == G.Night;
        public int GalaWait => Data.galaNight > 0 ? Mathf.Max(0, Data.galaNight + LateGoalNumbers.GalaRest + 1 - G.Night) : 0;

        /// Kumarhanede müşteri alan oyun sayısı: krupiyesiz, bozuk ya da kapalı odadaki sayılmaz.
        int OpenGames => G.Venue.hall.items.Count(d => HouseEdge.Of(d.type) != null && G.OutOfUse(d) == null);

        /// Bu gece gala verilse beklenen müşteri. Kartlar ve kavga bilinemez, o yüzden "about" diye yazılır.
        public int GalaGuests(bool grand = false)
        {
            if (G.Venue == null || G.Find<NightShift>() is not { } shift) return 0;
            var (night, was) = (Data.galaNight, Data.galaGrand);
            (Data.galaNight, Data.galaGrand) = (G.Night, grand);
            try { var plan = shift.Plan(); return plan.guests + plan.vips; }
            finally { (Data.galaNight, Data.galaGrand) = (night, was); }
        }
        /// İpucunda: ücret ödenmeden önce kapıdan ne gireceği (#650).
        public string GalaGuess(bool grand = false)
        {
            int guests = GalaGuests(grand);
            return $"About {guests} {(guests == 1 ? "guest pays" : "guests pay")} {Lang.Money(guests * CoverOf(grand))}.";
        }

        /// Gala kutusunun ilk satırı: şimdi ödenen ve kapıdan dönmesi beklenen (#901). Kademeli galada adı başta yazar (#1162).
        public string GalaDeal(bool grand = false)
        {
            string label = !IsClub && GalaLevel > 0 ? (grand ? GrandNameAt(GalaLevel) : GalaNameAt(GalaLevel)) + ": " : "";
            return $"{label}{Lang.Money(FeeOf(grand))} now, about {Lang.Money(GalaGuests(grand) * CoverOf(grand))} back at the door";
        }
        /// İkinci satırı: kazandırdıkları, sayısız. VIP gelemeyecekse sözü verilmez.
        public string GalaPerks(bool grand = false) =>
            VipForecast(VipsOf(grand)).StartsWith("about ") ? "More guests, more VIPs, less heat" : "More guests, less heat";
        /// Üstüne gelince: neden verilemediği, beklenen kapı parası ve bütün sayılar.
        public string GalaTip(bool grand = false) =>
            (WhyNotGala(grand) is { } why ? why + ".\n" : "") + GalaGuess(grand) + "\n" + (grand ? GrandAboutAt(GalaLevel) : GalaAboutText);

        public string WhyNotGala(bool grand = false)
        {
            if (GalaBooked) return "Already booked for tonight";
            if (!CanShowGala) return IsClub ? "Finish 5 quiet nights first" : $"Opens at venue {LateGoalNumbers.ClubTier}";
            if (G.Phase != Phase.Day) return "Only by day";
            if (BoatNight.Tonight) return "You are on the boat tonight";
            if (GalaWait > 0) return GalaWait == 1 ? "Ready tomorrow" : $"Ready in {GalaWait} nights";
            if (grand && !SellsGrand) return "Host a gala first";
            if (CurrentTier >= LateGoalNumbers.Tier && OpenGames is var games && games < LateGoalNumbers.GalaGames) return $"Needs {LateGoalNumbers.GalaGames} working games ({games} now)";
            return G.Cash < FeeOf(grand) ? "Not enough cash" : null;
        }

        // ilk basış sorar, ikincisi alır; soru o günle birlikte unutulur
        int askedNight;
        bool askedGrand;
        public bool GalaAsked(bool grand = false) => askedNight == G.Night && askedGrand == grand && WhyNotGala(grand) == null;

        /// true: tutuldu.
        public bool PressGala(bool grand = false)
        {
            bool sure = GalaAsked(grand);
            askedNight = 0;
            if (WhyNotGala(grand) != null) return false;
            if (sure) return BookGala(grand);
            (askedNight, askedGrand) = (G.Night, grand);
            return false;
        }

        public bool BookGala(bool grand = false)
        {
            if (WhyNotGala(grand) != null) return false;
            int fee = FeeOf(grand);
            if (!grand && HalfPrice) Data.galaHalf = false;
            askedNight = 0;
            Data.galaNight = G.Night;
            Data.galaGrand = grand;
            Data.galaPaid = fee;
            G.Add(Stat.Cash, -fee, GalaName);
            return true;
        }

        public bool CancelGala()
        {
            if (!GalaBooked || G.Phase is not (Phase.Day or Phase.Map)) return false;
            int refund = Data.galaPaid > 0 ? Data.galaPaid : FeeOf(Data.galaGrand);
            // yarı fiyat hakkı da geri gelir (kademeli tam ücretle karşılaştırılır)
            if (!Data.galaGrand && CurrentTier >= LateGoalNumbers.Tier && refund < FullFeeOf(false)) Data.galaHalf = true;
            Data.galaNight = 0;
            Data.galaPaid = 0;
            G.Add(Stat.Cash, refund, GalaName);
            return true;
        }

        public override void MovingOut(VenueData old) => CancelGala();

        public override void Mods(ModSheet m)
        {
            if (!GalaBooked) return;
            int tier = CurrentTier;
            bool grand = Data.galaGrand;
            int level = GalaLevel;
            m.Times(Mod.Demand, LateGoalNumbers.GalaDemandFor(tier, grand, level), GalaName);
            m.Add(VipRoom.Guests, LateGoalNumbers.GalaVipsFor(tier, grand, level), GalaName);
            m.Times(Mod.DrinkIncome, LateGoalNumbers.GalaDrinksFor(tier, grand, level), GalaName);
            m.Add(Mod.Appeal, LateGoalNumbers.GalaAppealFor(tier, grand, level), GalaName);
            m.Times(Mod.HeatGain, LateGoalNumbers.GalaHeatTimesFor(tier, grand, level), GalaName);
        }

        public override void NightStart()
        {
            wasActive = Active;
            galaPlayed = GalaBooked;
            galaTier = CurrentTier;
            galaGrand = galaPlayed && Data.galaGrand;
            galaWhaleSent = false;
            if (galaPlayed)
            {
                Data.galaPaid = 0;
                if (!G.Skipping && Hud.I) Hud.I.Toast($"{GalaTitle} begins", true);
            }
        }

        public override void Tick(float dt)
        {
            if (!galaPlayed || galaTier < LateGoalNumbers.Tier || galaWhaleSent || G.Find<NightShift>()?.Sim is not { } sim || sim.Time < LateGoalNumbers.GalaWhaleAt) return;
            galaWhaleSent = true;
            if (G.Find<Whales>() is { Here: null } whales && sim.Plan.tables.Any(t => Whales.Likes(t) && t.HasSeat)) whales.Enter();
        }

        public override void NightEnd(NightReport report)
        {
            bool hadGala = galaPlayed;
            int playedGalaTier = galaTier;
            galaPlayed = false;
            if (hadGala)
            {
                int guests = G.Find<NightShift>()?.Sim?.Guests.Count ?? 0;
                int level = GalaLevel;
                if (guests > 0) G.Add(Stat.Cash, guests * LateGoalNumbers.GalaCoverFor(playedGalaTier, galaGrand, level), GalaCoverName);
                G.Add(Stat.Reputation, LateGoalNumbers.GalaReputationFor(playedGalaTier, galaGrand, level), GalaName);
                G.Add(Stat.Heat, -LateGoalNumbers.GalaHeatDropFor(playedGalaTier, galaGrand, level), GalaName);
                string title = playedGalaTier < LateGoalNumbers.Tier ? ClubNightName : galaGrand ? GrandNameAt(level) : GalaNameAt(level);
                if (playedGalaTier >= LateGoalNumbers.Tier) Data.galas++;
                report.good.Add($"{title} drew {guests} guests.");
            }
            if (wasActive && G.Venue != null && G.Venue.tier >= LateGoalNumbers.MinTier)
            {
                // gala ücreti kasadan ve gecenin kârından düşer, hedeften düşmez
                if (report.GoalProfit > 0) RecordProfit(report.GoalProfit);
            }
            if (G.Venue != null && G.Venue.tier >= LateGoalNumbers.ClubTier && G.Night >= Tuning.Nights && !Data.finalDone && !G.Core.endless)
                CompleteFinal(G.Venue.tier);
        }

        void RecordProfit(int amount)
        {
            if (IsCoffee) Data.coffeeEarned += amount;
            else if (IsClub) Data.clubEarned += amount;
            else Data.earned += amount;
            if (Earned >= Target) CompleteCurrent();
        }

        void CompleteCurrent()
        {
            int tier = CurrentTier;
            var done = GoalOf(TierStep, tier);
            if (tier == 1)
            {
                int step = Data.coffeeStep;
                int bonus = LateGoalNumbers.Bonus(step, 1);
                string why = CoffeeMilestoneReason(step);
                Data.coffeeStep++;
                Data.coffeeEarned = 0;
                G.Add(Stat.Cash, bonus, why);
                G.Add(Stat.Reputation, LateGoalNumbers.CoffeeReputation, why);
                G.Add(Stat.Heat, -LateGoalNumbers.CoffeeHeatDrop, why);
                G.Core.today.solved.Add("Goal: " + done.text);
                G.Core.today.good.Add($"Coffee house milestone {step + 1} done: +{Lang.Money(bonus)}, reputation +{LateGoalNumbers.CoffeeReputation}, Heat −{LateGoalNumbers.CoffeeHeatDrop}.");
                G.Find<Goals>()?.Announce(done);
                Reached?.Invoke(done);
                return; // yoksa kumarhanenin ödülü de gelir (#1377)
            }
            if (tier < LateGoalNumbers.Tier)
            {
                int step = Data.clubStep;
                int bonus = LateGoalNumbers.Bonus(step, LateGoalNumbers.ClubTier);
                string why = ClubMilestoneReason(step);
                Data.clubStep++;
                Data.clubEarned = 0;
                G.Add(Stat.Cash, bonus, why);
                G.Add(Stat.Reputation, LateGoalNumbers.ClubReputation, why);
                G.Add(Stat.Heat, -LateGoalNumbers.ClubHeatDrop, why);
                G.Core.today.solved.Add("Goal: " + done.text);
                G.Core.today.good.Add($"Club milestone {step + 1} done: +{Lang.Money(bonus)}, reputation +{LateGoalNumbers.ClubReputation}, Heat −{LateGoalNumbers.ClubHeatDrop}.");
                G.Find<Goals>()?.Announce(done);
                Reached?.Invoke(done);
                return;
            }
            int houseStep = Data.step;
            int houseBonus = LateGoalNumbers.Bonus(houseStep, LateGoalNumbers.Tier);
            string houseWhy = MilestoneReason(houseStep);
            Data.step++;
            Data.earned = 0;
            if (houseStep == 0) Data.galaHalf = true;
            G.Add(Stat.Cash, houseBonus, houseWhy);
            G.Add(Stat.Heat, -LateGoalNumbers.HeatDrop, houseWhy);
            G.Core.today.solved.Add("Goal: " + done.text);
            G.Core.today.good.Add($"Milestone {houseStep + 1} done: +{Lang.Money(houseBonus)} and Heat −{LateGoalNumbers.HeatDrop}.{(houseStep == 0 ? " Next gala at half price." : "")}");
            G.Find<Goals>()?.Announce(done);
            Reached?.Invoke(done);
        }

        void CompleteFinal(int tier)
        {
            Data.finalDone = true;
            var done = FinalGoalOf(tier);
            int bonus = LateGoalNumbers.FinalBonusFor(tier);
            int rep = LateGoalNumbers.FinalReputationFor(tier);
            G.Add(Stat.Cash, bonus, FinalReason);
            G.Add(Stat.Reputation, rep, FinalReason);
            G.Core.today.solved.Add("Goal: " + done.text);
            G.Core.today.good.Add($"60-night run complete: +{Lang.Money(bonus)}, reputation +{rep}.");
            G.Find<Goals>()?.Announce(done);
            Reached?.Invoke(done);
        }

        public bool ForceStep()
        {
            if (!Active) return false;
            CompleteCurrent();
            return true;
        }

        // F1 menüsünden gala planlama
        public string BookGalaNow(bool grand = false)
        {
            if (!CanShowGala) return WhyNotGala();
            if (!GalaBooked) Data.galaNight = 0;
            if (grand && CurrentTier >= LateGoalNumbers.Tier) Data.galas = Mathf.Max(1, Data.galas);
            if (G.Cash < FeeOf(grand)) G.Add(Stat.Cash, FeeOf(grand), "Dev menu");
            return BookGala(grand) ? null : WhyNotGala(grand);
        }

        void SetGalaLevel(int level) => Data.galas = LateGoalNumbers.GalasForLevel(level);

        public override void Dev(DevMenu m)
        {
            m.Row("Late goal", () => Active ? $"{Current.text} ({Progress})" : IsClub ? $"Opens after 5 quiet nights or on night {LateGoalNumbers.ClubOpenNight}" : $"Opens after {LateGoalNumbers.SettleNights} nights here, when you are number one or on night {LateGoalNumbers.OpenNight}");
            m.Row("Final stretch", () => FinalActive ? $"{FinalGoal.text} ({FinalProgress})" : Data.finalDone ? "Done" : $"Opens on night {LateGoalNumbers.OpenNight}");
            m.Button("Finish late goal", () => { if (!ForceStep() && Hud.I) Hud.I.Toast("Late goals are not open yet"); });
            m.Button("Gala night tonight", () => { m.Toggle(); if (Hud.I) Hud.I.Toast(BookGalaNow() ?? $"{GalaTitle} booked", GalaBooked); else BookGalaNow(); });
            m.Button("Grand gala tonight", () => { m.Toggle(); string why = BookGalaNow(true); if (Hud.I) Hud.I.Toast(why ?? $"{GalaTitle} booked", why == null); });
            m.Button("Gala night can run again", () => { if (!GalaBooked) Data.galaNight = 0; });
            m.Row("Gala scale", () => $"Level {GalaLevel + 1} (gala {Lang.Money(FullFeeOf(false))}, grand gala {Lang.Money(FullFeeOf(true))})",
                ("−", () => SetGalaLevel(GalaLevel - 1)), ("+", () => SetGalaLevel(GalaLevel + 1)));
            m.Row("Next gala at half price", () => Data.galaHalf ? "Yes" : "No", ("−", () => Data.galaHalf = false), ("+", () => Data.galaHalf = true));
            m.Row("Gala night", () => GalaBooked ? "Tonight" : GalaWait > 0 ? $"Ready in {GalaWait} nights" : "Ready");
        }
    }
}
