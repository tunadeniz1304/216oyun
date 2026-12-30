using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Isı, devriye, baskın ve soygunun bütün sayıları ve şansları. Denge işi (#343) yalnız burayı ayarlar.
    /// "Öneri" yazanlar kararlarda ve dökümanlarda yok; başlangıç değeridir.
    public static class PoliceNumbers
    {
        // ---------- ısı: BALANCE bölüm 7 ----------
        public static readonly float[] Venue = { 2, 4, 6 };                    // mekâna göre, bir gecede
        public const float ProfitStep = 1000, CalmNight = 3;                   // her $1.000 kâra 1 ısı; sakin gece −3
        /// Haksız oyun (#652): o gece oynanan ellerin ortalama kasa payı bu sınırı geçerse her puanı ısı getirir, itibar götürür.
        /// Sınır, ayarı değiştirilmemiş oyunların hepsinin üstündedir: yalnız payı bilerek yükselten öder.
        public const float UnfairFrom = .1f;
        /// Puan başına, mekâna göre. Arka odada kimsenin umurunda değildir: orada itibar düşseydi oyuncu 2. mekâna hiç geçemezdi (#652'de ölçüldü).
        public static readonly float[] UnfairHeat = { 0, .3f, .5f }, UnfairReputation = { 0, .25f, 1 };
        public const string Unfair = "Unfair games";
        /// Sınırın kaç puan üstünde? .14 pay: 4.
        public static float UnfairPoints(float edge) => Mathf.Max(0, (edge - UnfairFrom) * 100);
        /// Öneri (#432), mekâna göre: gizlilik puanı başına ne kadar, en çok ne kadar keser.
        /// Kumarhanenin puanı küçük: bina ve ön cephe 35 veriyor, gizli girişin 8'i de tavanın altında kalsın.
        public static readonly float[] PrivacyCut = { .02f, .02f, .016f }, PrivacyMost = { .5f, .6f, .7f };
        /// Gizlilik ısı artışının kaçta kaçını bırakır?
        public static float Unseen(int tier, float privacy) => 1 - Mathf.Min(PrivacyMost[tier - 1], privacy * PrivacyCut[tier - 1]);
        public static float Of(District d) => d switch { District.Harbor => 1.5f, District.Coast => .8f, _ => 1 };

        // ---------- baskın: KARARLAR "Baskın ve soygun şansı" ----------
        /// Baskın riski eşikleri: üst çubuk çizgileri ve risk tablosu aynı sabitleri kullanır (#674).
        public const float RaidWarn = 30, RaidHot = 60, RaidDanger = 80;
        public static readonly float[] RaidThresholds = { RaidWarn, RaidHot, RaidDanger };
        static readonly (float heat, float raid, float bribe)[] Table = { (100, .35f, .5f), (RaidDanger, .18f, .5f), (RaidHot, .08f, .7f), (RaidWarn, .03f, .9f), (0, 0, .9f) };
        static (float heat, float raid, float bribe) Row(float heat) => System.Array.Find(Table, r => heat >= r.heat);
        /// Bir gecede baskın gelme şansı.
        public static float RaidChance(float heat) => Row(heat).raid;
        /// Rüşvetin tutma şansı.
        public static float BribeChance(float heat) => Row(heat).bribe;
        public const int SafeNights = 3;                                       // öneri: soyguncu da bu gecelerde gelmez
        /// Rüşvet kasaya bakmaz: o mekânın avukat ücretinin üçte biri, ısı BribeHot ve üstündeyken yarısı (KARARLAR).
        public const float BribeShare = 1 / 3f, BribeHotShare = .5f, BribeHot = 80;
        public static int Bribe(int tier, float heat) =>
            Mathf.RoundToInt(StaffEventTuning.ByTier(Lawyer, tier) * (heat >= BribeHot ? BribeHotShare : BribeShare) / 50) * 50;
        public const float RaidFrom = 20, RaidTo = 55;                         // öneri: gecenin saniyesi
        public const float DoorChance = .8f;                                   // öneri: gizli çıkış ne kadar tutar
        public const int DoorReputation = 5;                                   // BALANCE
        /// Gecelik kârın ~2 katı (docs/DENGE.md #1010 dengeli bot: $850 / $4.122 / $18.918); rüşvet bunun 1/3'ü ya da ısı 80+ iken 1/2'si (#414, #494, #1162).
        public static readonly int[] Lawyer = { 1800, 8100, 40500 };            // mekâna göre sabit
        /// BALANCE bunu gizli giriş için verir. Öneri: rüşvetle ya da gizli çıkışla kurtulunca ısı buna iner, yoksa ertesi gece yine aynı şans.
        public const float HeatAfterRaid = 60;
        /// Öneri (#688): avukat dosyayı da kapatır, ısı daha çok düşer. Pahalı ama kesin yolun bir üstünlüğü daha olsun.
        public const float HeatAfterLawyer = 40;
        /// Öneri (#688): tutmayan her deneme (rüşvet, gizli çıkış) itibar götürür ve baskından sonra kalan ısıyı artırır. Eskiden denemek bedavaydı.
        public const int FailedReputation = 5, FailedHeat = 10;
        /// Öneri (#933): balina tünelden geldiyse o gece bir kez bu kadar ısı düşer.
        public const int DiscreetHeat = 1;
        public const string Discreet = "Discreet arrival";

        // ---------- 5.1 komiser ----------
        public static readonly int[] Haydar = { 180, 800, 4000 };              // mekâna göre; üç mekânda da gecelik kârın yaklaşık beşte biri (#439, #547, #1162)
        /// Mekâna göre düşen ısı. Ödenen paraya bağlı değildir (#439): bedel artınca etkisi büyümesin.
        static readonly int[] HaydarHeat = { 5, 10, 20 };
        /// BALANCE'taki 5'e 7 oranı: komiserle ara iyiyse ("5 gece baskınsız" hedefinin ödülü) daha çok düşer.
        public static float BribeHeat(int tier, bool friend = false) => StaffEventTuning.ByTier(HaydarHeat, tier) * (friend ? 7 / 5f : 1);
        /// Muhasebeci rüşveti gizler (#403, öneri): Haydar'a ödenen ısıyı bu kadar fazla düşürür, tutan vergi rüşveti ısı getirmez.
        public const float HiddenBribe = 1.2f;
        public static bool Hides(Game g) => g.Find<Staff>()?.Has(Role.Accountant) == true;
        /// Haydar'a şimdi ödenirse düşecek ısı.
        public static float BribeHeat(Game g) => BribeHeat(g.Venue.tier, Goals.Has(VenueDefs.FiveQuietNights)) * (Hides(g) ? HiddenBribe : 1);
        /// Haydar'a şimdi ödenirse göstergenin gerçekten ineceği kadar: ısı sıfırın altına inmez (#1167).
        public static float BribeDrop(Game g) => Mathf.Min(g.Get(Stat.Heat), BribeHeat(g));
        public const int RefuseHeat = 8, RefuseTrust = 4;                      // öneri

        // ---------- 5.3 baskın söylentisi ----------
        public const float RumourTimes = 2, RumourPaid = .25f;                 // öneri: haber gelince ve komisere ödeyince şansın çarpanı
        public const float RumourUntil = 50;                                   // öneri: bundan geç söylenti gelmez
        public const float RumourSoonest = 6, RumourLast = 65;                 // öneri: söylentiyle gelen baskın en erken kaç saniye sonra, en geç kaçıncı saniyede

        /// Söylenti ne kadar kesin konuşsun? Haber gelince o geceki gerçek şans: %6 belki (0), %16-36 olabilir (1), %70 kesin (2).
        public static int RumourLevel(float heat) => RaidChance(heat) * RumourTimes is var chance && chance < .1f ? 0 : chance < .5f ? 1 : 2;

        // ---------- 5.5 vergi müfettişi ----------
        /// Gecelik kârın ~%20'si (docs/DENGE.md #1010 dengeli bot: $850 / $4.122 / $18.918); vergi rüşveti yarısı (#494, #1162).
        public static readonly int[] TaxFine = { 180, 800, 4000 };            // mekâna göre sabit
        public const float TaxBribeShare = .5f;                                // öneri: rüşvet cezanın yarısı
        public const int TaxBribeHeat = 4;                                     // öneri
        public const float TaxBribeChance = .7f;                               // öneri (#418): tutmazsa ceza da ısı da gelir
        public const int TaxRefusedHeat = 8;                                   // öneri (#418)

        /// Öneri (#1167): muhasebeci defteri 1. seviyede %55, 5. seviyede %90 ihtimalle düzeltir; tutmazsa ceza ve bu kadar ısı gelir.
        /// Tutmayan defter tutmayan rüşvetten pahalıdır (#1235): ceza iki katına çıkar. Acemi muhasebecide rüşvet, iyisinde defter daha kârlıdır.
        public static float BooksChance(int skill) => Mathf.Lerp(.55f, .9f, (skill - 1) / (StaffTuning.MaxLevel - 1f));
        public const int BooksHeat = 8, BooksFine = 2;

        // ---------- 4.3 soygun ----------
        /// KARARLAR: güvenlik yoksa %10, her fedai +%25, kamera ve kasa odası +%10, en çok %85.
        public const float BlockBase = .1f, BlockPerGuard = .25f, BlockPerRoom = .1f, BlockMost = .85f;
        public static float BlockChance(int guards, bool camera, bool vault, float power = 1) =>
            Mathf.Min(BlockMost, BlockBase + guards * BlockPerGuard + (camera ? BlockPerRoom * power : 0) + (vault ? BlockPerRoom : 0));
        public const float RobberyShare = .3f, SafeShare = .5f;                // çelik kasa kaybı yarıya indirir
        /// Öneri (#742): soyguncu en çok bu kadar taşır, üç gecelik kâr (docs/DENGE.md #1010 dengeli bot: $850 / $4.122 / $18.918; #1162). Kasa büyüdükçe kayıp sınırsız artmasın; çelik kasa bunu da yarıya indirir.
        public static readonly int[] RobberyMost = { 2500, 12500, 57000 };
        public static int RobberyLoss(int tier, float cash, bool safe) =>
            Mathf.RoundToInt(Mathf.Min(Mathf.Max(0, cash) * RobberyShare, StaffEventTuning.ByTier(RobberyMost, tier)) * (safe ? SafeShare : 1));
        /// BALANCE kasada bundan azı varken gelmez diyordu. Keskin sınır kasayı bilerek altına indirtiyordu (#688): artık sınırın altında şans parayla birlikte azalır.
        public const int RobberyCash = 1000;
        /// Öneri: bir gecede soyguncu gelme şansı. Güvenlik caydırır ama hiç bitirmez.
        public static float RobberyChance(float security) => Mathf.Clamp(.1f - security * .003f, .02f, .1f);
        public static float RobberyChance(float security, float cash) => RobberyChance(security) * Mathf.Clamp01(cash / RobberyCash);
        public const float RobberySeconds = 18, RobberyWork = 1.5f;

        // ---------- devriye: yalnız 1. mekân ----------
        public const int FirstPatrol = 2;                                      // öneri: yönlendirmeli ilk gecede yok
        public const float SightSeconds = .85f;                                // ışığı bu kadar görürse yeter (eski Arka Oda)
        public const int PatrolHeat = 8, PatrolMissed = 3;                     // öneri; karanlıkta geçerse düşen eskisi gibi 3
        public const float SecondPatrol = .4f, PlainCar = .5f;                 // öneri: ikinci devriye ve sıradan araba ihtimali
        public const float PatrolSpeed = 2.4f, CarSpeed = 3.4f;
    }

    /// Gece sonunda ısı: mekân ve kâr artırır, sakin gece ve erken kapatmak düşürür. Kavga, şikâyet ve devriye kendi ısısını olduğu an yazar.
    public class Heat : GameSystem
    {
        int fights;

        /// Kira, maaş ve öteki giderlerden sonra: kâr net olsun.
        public override int Order => 50;

        public override void NightStart() => fights = G.CountOf("fights");

        public override void NightEnd(NightReport report)
        {
            var venue = VenueDefs.Of(G.Venue.tier);
            float slow = PoliceNumbers.Unseen(venue.tier, G.Value(Mod.Privacy)) * G.Value(Mod.HeatGain);
            // ısı 100'deyken kavganın ısısı rapora yazılmaz, o yüzden sayacına da bakılır
            float unfair = Tenth(PoliceNumbers.UnfairPoints(PlayedEdge)); // sakin geceyi bozmaz: kavga ya da olay değil
            bool calm = fights == G.CountOf("fights") && !report.lines.Exists(l => l.stat == Stat.Heat && !l.day && l.amount > 0 && l.why != NightMoves.Raised); // yüksek limit sakin geceyi bozmaz: düğmede yazandan çok ısı getirmesin

            G.Add(Stat.Heat, G.Find<OldVenues>()?.HeatTonight ?? 0, "Old venue"); // sakin gece sorulduktan sonra: onu bozmaz
            if (G.OnBoat) return; // polis gemiye binemez: ısı artmaz, azalmaz da
            if (!G.ClosedEarly) G.Add(Stat.Heat, Tenth(PoliceNumbers.Venue[venue.tier - 1] * PoliceNumbers.Of(venue.district) * slow), "Police interest");
            G.Add(Stat.Heat, Tenth(Mathf.Max(0, report.Profit - (G.Find<ClubTable>()?.Income ?? 0)) / PoliceNumbers.ProfitStep * slow), "Big profit");
            float angry = Tenth(unfair * PoliceNumbers.UnfairHeat[venue.tier - 1]), shame = Tenth(unfair * PoliceNumbers.UnfairReputation[venue.tier - 1]);
            if (angry > 0 || shame > 0)
            {
                G.Add(Stat.Heat, angry, PoliceNumbers.Unfair);
                G.Add(Stat.Reputation, -shame, PoliceNumbers.Unfair);
                report.notes.Add($"Word is out that your games are unfair. The house kept {EdgePanel.Percent(PlayedEdge)} of the bets, people accept {EdgePanel.Percent(PoliceNumbers.UnfairFrom)}.");
            }
            // erken kapatılan gece olay çıksa da sakin sayılır
            if (calm || G.ClosedEarly) G.Add(Stat.Heat, -PoliceNumbers.CalmNight, G.ClosedEarly ? "Closed early" : "Calm night");
            if (G.Find<Whales>()?.CameUnseen == true) G.Add(Stat.Heat, -PoliceNumbers.DiscreetHeat, PoliceNumbers.Discreet);
        }
        public override void Dev(DevMenu m)
        {
            if (G.Venue == null) return;
            m.Button("Harshest house rules", () =>
            {
                foreach (var d in G.Venue.hall.items)
                    if (HouseEdge.Of(d.type) is { } game)
                        if (game.machine) HouseEdge.SetPayout(d, game.minPayout);
                        else HouseEdge.SetRule(d, System.Array.FindIndex(game.rules, r => r.edge >= game.rules.Max(x => x.edge)));
            });
        }

        /// Bu gece oynanan ellerin ortalama kasa payı. Boş duran masa sayılmaz.
        public float PlayedEdge
        {
            get
            {
                float edge = 0; int hands = 0;
                if (G.Find<NightShift>()?.Sim is { } sim) foreach (var t in sim.Plan.tables) { edge += t.PlayedEdgeSum; hands += t.hands; }
                return hands > 0 ? edge / hands : 0;
            }
        }
        static float Tenth(float v) => Mathf.Round(v * 10) / 10;
    }
}
