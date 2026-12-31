using System;

namespace Casino.Tycoon
{
    /// Bir müşteri tipi: cebindeki para, risk iştahı, katlandığı kasa payı.
    public class GuestRow
    {
        public GuestType kind; public string name; public int minBudget, maxBudget; public float risk;
        /// Katlandığı en yüksek kasa payı (yüzde) ve üstündeki her puanın keyfinden götürdüğü.
        public float tolerance, dislike;
        /// 1., 2. ve 3. mekânda gelenler içindeki payı.
        public float[] mix;
        /// Sevdiği iki oyun (HouseEdge.Games): o masayı daha sık seçer, orada daha keyifli oynar (#641).
        public string[] likes;
        public bool Likes(string type) => Array.IndexOf(likes, type) >= 0;
        /// Hissedilen pay (GameTable.Felt) ona fazla mı gelir? Balina kesindir: sınırının üstündeki masaya hiç oturmaz.
        public bool Minds(float felt) => felt * 100 > tolerance + (kind == GuestType.Whale ? .01f : .5f);
    }

    /// Gecenin bütün sayıları. Denge işi (#343) yalnız bu dosyayı ve HouseEdge.Games tablosunu ayarlar.
    public static class NightNumbers
    {
        /// Sevilen oyunlar her mekânda en az bir tipi ayrı masaya çeker: Hi-Lo esnafa, barbut kumarbaza, rulet turiste. Oyun türleri öneridir (#641).
        public static readonly GuestRow[] Types =
        {
            new() { kind = GuestType.Local, name = "Shopkeepers", minBudget = 50, maxBudget = 150, risk = 1, tolerance = 8, dislike = 3.5f, mix = new[] { .35f, .27f, .18f }, likes = new[] { "hilo", "slot" } },
            new() { kind = GuestType.Tourist, name = "Tourists", minBudget = 100, maxBudget = 300, risk = 1.5f, tolerance = 6, dislike = 5, mix = new[] { .25f, .23f, .26f }, likes = new[] { "roulette", "blackjack" } },
            new() { kind = GuestType.Gambler, name = "Gamblers", minBudget = 100, maxBudget = 400, risk = 2, tolerance = 12, dislike = 2.5f, mix = new[] { .40f, .50f, .56f }, likes = new[] { "barbut", "poker" } },
            // Hileci ve sivil polis 2. mekândan gelir (#334, kuralları HiddenGuests'te; paylar öneri). Balina karışıma girmez: ne zaman geleceğini Whales söyler (#339).
            // Kumarhanede hileci payı yarıya indi (#435): simgesi gecede ikiyi buluyordu.
            new() { kind = GuestType.Cheat, name = "Cheaters", minBudget = 200, maxBudget = 400, risk = 1, tolerance = 8, dislike = 3, mix = new[] { 0, .05f, .02f }, likes = new[] { "blackjack", "poker" } },
            new() { kind = GuestType.Undercover, name = "Undercover cops", minBudget = 100, maxBudget = 200, risk = .5f, tolerance = 6, dislike = 4, mix = new[] { 0, .02f, .03f }, likes = new[] { "roulette", "slot" } },
            new() { kind = GuestType.Whale, name = "Whales", minBudget = 2000, maxBudget = 6000, risk = 1.5f, tolerance = 5, dislike = 6, mix = new float[3], likes = new[] { "roulette", "blackjack" } },
            // Karışıma girmez: kapanışa doğru ayrı bir grup olarak gelir (#916). Az parayla, küçük oynar.
            new() { kind = GuestType.NightShift, name = "Night shift", minBudget = 40, maxBudget = 100, risk = 1, tolerance = 8, dislike = 3, mix = new float[3], likes = new[] { "slot", "blackjack" } },
        };
        public static GuestRow Of(GuestType k) => Array.Find(Types, t => t.kind == k);

        // ---------- gelen müşteri ----------
        // #562: 1. mekânda tek masa sınırından ilk gece kârı korunur; 2. ve 3. mekânda taban 14/15 kalır, zenginlik #547 giderlerini dengeler.
        static readonly int[] BaseGuests = { 11, 14, 15 }; static readonly float[] Wealth = { 1.4f, 2.25f, 2.5f }; // #786: 2. mekânda 2 ve 2,1 denendi, dengeliyi yavaşlatmadan temkinliyi batırdı (docs/DENGE.md)
        // Appeal mekân büyüdükçe daha çok sayılır (#431): ilk 10 puan müşteriyi %12'şer artırır, 16'ya kadar pay yavaşça %2'ye iner (#740: 13'te birden altıda bire düşüyordu), mekânın tavanına kadar %2 kalır.
        // Sonrası da %12 olsaydı dolu kumarhane müşteriye boğulurdu (docs/DENGE.md, eski AppealMost).
        static readonly int[] AppealCeilings = { 13, 30, 50 };
        const float AppealStep = .12f, AppealFull = 10, AppealSlow = 16, AppealBeyond = .02f, GuestsPerSeat = 1.5f;
        /// Açık her oyun masası ve makine salonu çekici yapar. Eşya tablosunun (#310) masa cazibesi yerine geçer, 12. iş (#318) masaları ayrıca saymasın.
        public const float GameAppeal = 2;
        /// Bu mekânda müşteri getirmeye devam eden en çok Appeal.
        public static int AppealCeiling(int tier) => AppealCeilings[At(tier)];
        static float Drawn(int tier, float appeal)
        {
            float a = Math.Min(appeal, AppealCeiling(tier)), bend = Math.Clamp(a - AppealFull, 0, AppealSlow - AppealFull);
            float lost = (AppealStep - AppealBeyond) * bend * bend / (2 * (AppealSlow - AppealFull)); // dönemeçte payın azalması
            return 1 + Math.Min(a, AppealSlow) * AppealStep - lost + Math.Max(0, a - AppealSlow) * AppealBeyond;
        }
        static int At(int tier) => Math.Clamp(tier, 1, 3) - 1;

        public static int Capacity(int seats) => (int)Math.Ceiling(seats * GuestsPerSeat);
        public static bool BusyOpening(int tier, int guests) => guests * 2 >= BaseGuests[At(tier)];

        /// Bu gece kaç müşteri gelir? Boş yer yoksa ün bir işe yaramaz.
        public static int Demand(int tier, float reputation, float appeal, float times, int seats)
        {
            double want = BaseGuests[At(tier)] * (.5 + reputation / 100) * Drawn(tier, appeal) * times; return Math.Min((int)Math.Round(want, MidpointRounding.AwayFromZero), Capacity(seats));
        }
        /// Mahallenin zenginliği. Güvenilen yerde herkes biraz daha büyük oynar.
        public static float Pocket(int tier, float trust) => Wealth[At(tier)] * (.85f + .3f * trust / 100);
        public static float Share(GuestRow t, int tier) => t.mix[At(tier)];

        // ---------- VIP oda (#332) ----------
        /// Öneri: itibar 50 iken bir gecede gelen zengin müşteri ve cebinin aynı mahalledeki kumarbazınkine oranı. Balina (#339) bundan ayrıdır.
        public const float VipGuests = 4, VipPocket = 3;
        /// want: gelmek isteyenler (VipRoom.Guests), seats: VIP odadaki açık yerler. Masası olmayan odaya kimse gelmez.
        public static int Vips(float want, float reputation, int seats) => Math.Min((int)Math.Round(want * (.5 + reputation / 100), MidpointRounding.AwayFromZero), Capacity(seats));

        // ---------- gecenin akışı (saniye) ----------
        /// Gelişler gecenin bu kadarlık ilk bölümüne yayılır.
        public const float ArriveUntil = .58f;
        /// Kapıdan masaya yürüme süresi: ilk el bundan sonra oynanır.
        public const float WalkTime = 6.5f, StayMin = 26, StayMax = 46, Patience = 18;

        // ---------- keyif ----------
        /// Keyfi bunun altındaki müşteri homurdanır, kalkarken içini çeker (#926). Yalnız ses ve harekettir.
        public const float MoodUnhappy = 30;
        public const float MoodStart = 68, MoodLeave = 25, MoodNoSeat = 30, MoodNotPaid = 5;
        public const float KindPerPoint = 1.5f, KindMost = 8, ComfortPerPoint = .25f;
        /// Müşterinin keyfini artırmaya devam eden en çok Comfort. Mekânla büyür (#740): koltuk kumarhanede de işe yarasın.
        static readonly int[] ComfortCeilings = { 32, 48, 72 };
        public static int ComfortCeiling(int tier) => ComfortCeilings[At(tier)];
        /// Kasa payının keyfe etkisi: hoşgörünün altındaysa artı, üstündeyse hızla eksi. Masanın hissedilen payı verilir (GameTable.Felt).
        public static float EdgeMood(GuestRow t, float edge) { float room = t.tolerance - edge * 100; return room >= 0 ? Math.Min(room * KindPerPoint, KindMost) : room * t.dislike; }

        /// Sevdiği oyunu seçme ağırlığı ve orada keyfine eklenen (#641).
        public const float LikedWeight = 1.5f, LikedMood = 4;

        /// Dün gecenin memnuniyeti bu gecenin müşterisini değiştirir (#446). Botlarla ölçüldü: sıradan gece 74-76, kasa payı yüksek salon 49-67.
        /// İkisinin arası ne artı ne eksi: artı yalnız konforlu salonun olsun.
        public const float JoyLow = 60, JoyHigh = 78, JoyFewer = .9f, JoyMore = 1.1f;
        public static float JoyDemand(float joy) => joy < JoyLow ? JoyFewer : joy > JoyHigh ? JoyMore : 1;

        /// Güveni düşük yere daha az müşteri gelir ve adı çıkar (#786). Göstergede "Low" yazdığı anda başlar, güven sıfırken en ağırdır. Öneri.
        public const float DistrustFewer = .2f;
        /// Gece başına itibar, mekâna göre. Arka odada kimsenin umurunda değildir (PoliceNumbers.UnfairReputation gibi).
        public static readonly float[] DistrustReputation = { 0, .4f, .8f };
        /// 0: güven yeterli, 1: hiç yok.
        public static float Distrust(float trust) => Math.Clamp((Tuning.TrustLow - trust) / Tuning.TrustLow, 0, 1);
        public static float TrustDemand(float trust) => 1 - DistrustFewer * Distrust(trust);
        /// Gece içinde güven en az bu kadar düşünce salondaki masalardan kalkanlar ve tepkiler başlar.
        public const float TrustDropMin = 1f, TrustDropMoodHit = 12f;
        public const int TrustDropLeaveMax = 4;

        // ---------- karaya çıkan tayfa (#915) ----------
        /// Kaç denizci gelir? Gazetedeki "Sailors are ashore" satırı doğruysa kapıdan peş peşe girerler, sayılar öneri.
        public const int CrewLeast = 6, CrewMost = 8;
        /// İlkinin gelişi ve aradaki saniye; bahislerinin sıradan kumarbazınkine oranı; çıkmadan kaç saniye önce biri bara tur ısmarlar.
        public const float CrewFrom = 1.5f, CrewGap = .6f, CrewStake = .5f, CrewRound = 9;
        /// 23:00'te hep birlikte kalkarlar: gecenin kaçıncı saniyesi?
        public static float CrewLeaves(int tier) => 120 * Tuning.NightLength / Tuning.MinutesOpen(tier);

        // ---------- kazananın turu (#931) ----------
        /// Bahsin en az bu kadar katını ve en az RoundLeast kadar parayı bir elde alan, gecede bir kez bara tur ısmarlar.
        /// Botla ölçüldü: kulüpte ve kumarhanede dört beş gecede bir olur.
        public const int RoundPays = 8;
        static readonly int[] RoundLeasts = { 200, 3000, 8000 };
        public static int RoundLeast(int tier) => RoundLeasts[At(tier)];
        /// Turda en çok kaç bardak; tur ve krupiyelere bahşiş kazancın en çok bu kadarı.
        public const int RoundGlasses = 12;
        public const float RoundShare = .25f, TokeShare = .1f;
        public static bool BuysRound(int tier, int bet, int paid) => paid >= RoundLeast(tier) && paid >= bet * RoundPays;

        // ---------- gece vardiyası (#916) ----------
        /// İşten çıkanlar 2. ve 3. mekânda gecenin son çeyreğinde peş peşe girer, kapanışa kadar kalır. Sayılar öneri.
        public const int LateTier = 2, LateLeast = 3, LateMost = 4;
        public const float LateFrom = .75f, LateGap = .8f;

        // ---------- süsler (#914) ----------
        /// Çalan ya da oynayan süsün ve bakılan süsün keyfe kattığı. Öneri.
        public const float ShowMood = 3, PictureMood = 2;
        /// Bir gecede en çok kaç müşteri süslere uğrar, bir süse kaç kişi gelir?
        public const int DecorVisits = 8, VisitsPerDecor = 3;
        /// Bir uğrayıştan ötekine en az ve en çok kaç saniye? İlkinden önce de bu kadar beklenir.
        public const float DecorFrom = 10, DecorTo = 16;
        /// Yer bekleyen bu kadar saniyedir boştaysa ve sabrı uğrayışa yetiyorsa gider.
        public const float DecorIdle = 1.5f, DecorSpare = 6;
        /// Boşta kimse yokken süs bu kadar daha bekler, sonra oynayanlardan biri kalkıp gelir. O kişinin en az DecorStay saniyesi kalmış olmalı.
        public const float DecorPatience = 6, DecorStay = 12;

        // ---------- masa ----------
        /// Krupiyenin yeteneği 1-5. Personel sistemi (#313) gelene kadar herkes 3.
        public const int DealerSkill = 3; public const float LossPerSkill = .04f;
        /// Öneri (#433): 3'ün üstündeki her yetenek puanı bu kadar daha çok el oynatır. Acemi yavaşlatmaz: ilk geceler zorlaşmasın.
        public const float HandsPerSkill = .08f;
        public static float Speed(int skill) => 1 + Math.Max(0, skill - DealerSkill) * HandsPerSkill;
        /// Şans uçlara kaçarsa yavaşça beklenene döner: küçük sayı = sakin gece.
        public const float Leash = 7, LeashMost = .4f;
        /// Bahsin bu kadar katı ya da fazlası büyük kazanç sayılır.
        public const int BigWin = 4;

        // ---------- içki ----------
        public const int DrinkMin = 8, DrinkMax = 18;
        /// İçkinin fiyatı mahalleyle büyür (#603): kira ve barmen maaşı büyürken bar geride kalmasın. $8-18, $12-27, $16-36.
        static readonly float[] DrinkPrices = { 1, 1.5f, 2 };
        public static float DrinkPrice(int tier) => DrinkPrices[At(tier)];

        // ---------- gece sonu ----------
        public const float ReputationStep = 8.5f, TrustPerPoint = .1f, TrustMost = 1.5f, TrustBigWin = .2f, TrustBigWinMost = .5f, TrustHighDamp = .5f, TrustNotPaid = 4, TrustNotPaidMost = 16;
    }
}
