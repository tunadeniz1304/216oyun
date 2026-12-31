using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Rakiplerin bütün sayıları. Denge işi (#343) burayı ayarlar. Dökümanlarda rakip sayısı yoktur: hepsi öneri.
    public static class RivalNumbers
    {
        // ---------- başlangıç: Liman, Çarşı, Sahil ----------
        /// Öneri. Başlangıçta haftalık kazanç sırayla yaklaşık $2,000, $16,000 ve $50,000 eder (#743'te ölçüldü):
        /// her mekânda iyi kurulmuş salonun ölçülen haftalık kârının biraz altında.
        public static readonly float[] Reputation = { 40, 55, 70 }, Appeal = { 8, 14, 16 };
        /// Öneri: bir müşterinin bıraktığı para ve gecelik sabit gider, mahalleye göre.
        public static readonly int[] Spend = { 20, 95, 240 }, Fixed = { 90, 1200, 4200 };

        // ---------- pazar (öneri) ----------
        /// Hiçbir yere gitmeyen müşteri, oradaki rakibin başlangıçtaki çekim gücünün katı. Havuz = rakip + dışarıda kalan.
        /// Liman'ınki büyük: yoksa 3. mekândayken küçük Liman pazarı komşumuzdan çok etkilenirdi.
        public static readonly float[] Outside = { 8, 3, 3 };
        /// Bizim çekim gücümüz kendi mahallemizde ve öteki mahallelerde ne kadar sayılır?
        public const float Near = 1, Far = .3f;
        /// Günlük oynama: müşteri sayısı en çok bu kadar aşağı ya da yukarı.
        public const float Noise = .08f;

        // ---------- ekonomi (öneri) ----------
        /// Kazancın cazibeye giden payı. Lastik bant (D-15): çok öndeki az, çok gerideki çok yatırır.
        public const float Invest = .3f, Careful = .25f, Bold = .36f, Ahead = 1.5f, Behind = .6f;
        /// Cazibenin her gece eskiyen payı, tavanı ve başlangıca göre tabanı.
        public const float Ageing = .05f, AppealMost = 18, AppealLeast = .5f;
        /// Yatırımdaki değişimin cazibeye ne kadarı yansır? 1 olursa küçülen rakip kendi kendine hızla erir.
        public const float Response = .4f;
        /// İtibar pazar payındaki değişime göre yavaşça yer değiştirir.
        public const float ReputationSwing = 20, ReputationStep = .05f, ReputationLeast = 10, ReputationMost = 95;

        /// Öneri (#743): kumarhaneye taşındığımız ilk gecelerde sahildeki rakip yerini savunur, haftalık kazancı artar.
        /// Yalnız sıralamaya ve iddiaya yazılır; pazarı ve bizim müşterimizi değiştirmez.
        public const int DefendTier = 3, DefendNights = 7;
        public const float Defend = 1.6f;

        // ---------- bizim talebimiz (öneri) ----------
        public const float DemandLeast = .8f, DemandMost = 1.25f;

        // ---------- kartlar (öneri), bedeller mekâna göre: docs/DENGE.md #1010 gecelik kârıyla orantılı (#1234) ----------
        /// Biz mahallemizdeki rakipten çok kazanınca 8.1 ve 8.3 daha sık gelir (D-15).
        public const float EnviedWeight = 1.5f;
        // 8.1 fiyat kırma. 8.1 reklamı (3 gece, rakip cazibesi -2, ısı yok) üç mekânda da günlük kampanyanın bedelinin 2 katıdır.
        public static readonly int[] Cut = { 90, 400, 2050 }, Advertise = { 360, 1600, 8000 };
        /// Fiyat indirilen gece: gelen müşteri ve bütün oyunların kasa payı.
        public const float CutDemand = 1.1f, CutEdge = .95f;
        public const int AdvertNights = 3, SabotageHeat = 10;
        public const float AdvertDemand = 1.15f, AdvertAppeal = -2, SabotageReputation = -8, SabotageAppeal = -3;
        // oyuncunun kendi başlattığı reklam (#548): taktiksel bir kaldıraçtır; yalnız bu gece +%15 talep ve +6 ısı verir, her gün kâr bastıran garanti bir makine değildir.
        public static readonly int[] Campaign = { 180, 800, 4000 };
        public const int CampaignHeat = 6;
        // 8.2 "orası hileli"
        public static readonly int[] Notice = { 105, 480, 2400 };
        /// Karşı söylenti rakibi vurur ama kendi adımızı da kirletir; susmak yalnız güven götürür (#688). Eskiden susmak her bakımdan kötüydü.
        public const float NoticeTrust = 2, RumourTrust = -2, RumourReputation = -6, RumourShame = -4, IgnoreTrust = -5;
        /// 8.2 "Prove it" (#840, öneri): rakip, bize güvenildiği ölçüde yalancı çıkar. Yalansa onun itibarı, doğruysa bizimki düşer.
        public static float ProveChance(float trust) => Mathf.Clamp(trust / 100, .2f, .8f);
        public const float ProveReputation = -8, ProveShame = -6;
        // 8.3 krupiye ayartma
        public const int PoachSkill = 2, PoachLoyalty = 1, ThreatHeat = 8;
        public const float PoachAppeal = 2;
        // 8.8 rakibin krupiyesini ayartma (#939): büyük teklif her zaman tutar, sessiz teklif ucuzdur ama patron duyabilir
        public static readonly int[] StarSign = { 300, 900, 3600 }, StarQuiet = { 120, 350, 1400 };
        public const float StarChance = .45f, StarReputation = -4, StarAppeal = -3;
        /// Paraya gelen paraya gider: sadakati düşük başlar, 8.3 ile kolay geri istenir.
        public const int StarLoyalty = 2, StarQuietLoyalty = 1;
        /// Rakibin ilk krupiyesinin en düşük yeteneği ve ayartılınca yerine gelenin yeteneği.
        public const int StarSkill = 4, StarNext = 3;
        // 8.4 haftanın iddiası
        public static readonly int[] Stake = { 260, 1250, 5700 };
        public const int BetWon = 4, BetLost = -3;
        // 8.5 bedava çay: küçük kahve kumarhanenin müşterisini çekemez, son mekânı 2. Gece kulübünde çay değil kokteyl dağıtır (#742)
        public const int TeaUntil = 2;
        public static readonly int[] Treat = { 80, 400 };
        public const float TeaDemand = .75f;
        // 8.7 gösteri gecesi: çayın 3. mekândaki karşılığı
        public const int ShowTier = 3, ShowCost = 2050;
        public const float ShowDemand = .8f;
        // 8.6 rakibe baskın
        public const float RaidReputation = -8, RaidGuests = .5f, CrowdDemand = 1.4f;
        public const int CrowdHeat = 10;

        // 8.9 liderlik sonrası rakiplerin ortak kampanyası (#1287)
        public const int CoalitionNights = 3, CoalitionUndercutTrust = 2;
        public const float CoalitionDemand = .82f, CoalitionCounterDemand = 1.08f, CoalitionCounterAppeal = -2f;
        public const float CoalitionUndercutDemand = 1.05f, CoalitionUndercutEdge = .88f;
        public static readonly int[] CoalitionCounter = { 250, 1100, 5200 };

        // ---------- patronun ziyareti (#833), öneri ----------
        /// İlk ziyaret bu gece ya da bir sonraki. Sonra her VisitEvery gecede bir, VisitSpread kadar oynar: ara 8-10 gece.
        public const int VisitFirst = 8, VisitEvery = 9, VisitSpread = 2;
        /// Gecenin bu saniyeleri arasında gelir, VisitStay saniye oynar. Latest'e kadar boş yer yoksa o gece gelmez.
        public const float VisitFrom = 8, VisitUntil = 30, VisitLatest = 45, VisitStay = 20;
        /// Salonun keyfi en az buysa ve ödenmeyen kazanç yoksa gece iyi sayılır.
        public const float VisitGoodMood = 60;
        /// İyi gecede kuralımızı kopyalama şansı ve rakibin o gece müşteri payının çarpanı.
        public const float CopyChance = .4f, CopyShare = 1.08f;

        // ---------- satılık bina (#848), öneri ----------
        /// İtibarı başlangıcının en az LowGap altında üst üste LowNights gece kalan rakibin binası satılığa çıkar.
        public const float LowGap = 8;
        public const int LowNights = 7;

        // ---------- rakip hatırlar (#840), öneri ----------
        /// Rakip, bizden giden krupiyenin adını bu kadar gece anar. En çok DealersKept kişi hatırlanır.
        public const int MentionNights = 14, DealersKept = 5;
    }

    /// Rakibin bize karşı tavrı: yalnız kartının ilk cümlesinden anlaşılır, sayıları değiştirmez (#840).
    public enum Feeling { Hostile = -1, Cold = 0, Friendly = 1 }

    /// Bizden ayrılıp rakibin salonunda çalışan krupiye. look: yüzünün tohumu.
    [Serializable]
    public class FormerDealer
    {
        public string name, rival;
        public int look, night;
    }

    /// Tek rakibin kayıtlı hali.
    [Serializable]
    public class RivalState
    {
        public string key;
        public float reputation, appeal;
        /// Artık hesaplanmaz (#493). Eski kayıtlar için duruyor.
        public float money;
        /// Son gecenin müşterisi.
        public int guests;
        /// Son 7 gecenin kazancı.
        public List<int> days = new();
        /// Son davranışımıza göre tavrı: Feeling (#840). Eski kayıtta soğuk.
        public int feeling;
        /// Adı belli krupiyesi (#939): adı, yüzünün tohumu, yeteneği. Eski kayıtta boştur, ilk soran doldurur. lost: kaçını biz ayarttık.
        public string dealer;
        public int face, skill, lost;
        public Feeling Feeling => (Feeling)Math.Sign(feeling);
        /// Üst üste dipte geçen gece (#848).
        public int low;
        /// Binası satılık; bizim olunca gone: rakip oyundan çekilir, sayıları son hâlinde kalır.
        public bool sale, gone;
        public int Week => days.Sum();
    }

    /// Sıralamanın tek satırı. was 0: geçen haftası yok.
    [Serializable]
    public class RankRow
    {
        public string key;
        public int rank, week, guests, was;
    }

    /// Haftanın iddiası. rival boş: hiç oynanmadı.
    [Serializable]
    public class Bet
    {
        public string rival;
        /// Bahis ve iddianın son gecesi.
        public int stake, last;
        /// over: sonuçlandı. news: sonucu daha gösterilmedi.
        public bool over, won, news;
        public int ours, theirs;
    }

    /// Üç rakip, ortak müşteri pazarı ve haftalık sıralama. Ekransız çalışır; ekranı RankingView gösterir.
    public class Rivals : GameSystem<Rivals.Save>, IRivalSource
    {
        [Serializable]
        public class Save
        {
            public List<RivalState> list = new();
            /// Bizim son 7 gecemizin kârı ve son gecenin müşterisi.
            public List<int> ourDays = new();
            public int ourGuests;
            /// Pazarın bizim talebimize çarpanı. Gece sonunda hesaplanır: Mods içinde G.Value sorulamaz.
            public float demand = 1;
            public List<RankRow> ranking = new();
            /// Sıralama daha gösterilmedi.
            public bool news;
            public Bet bet = new();
            /// Kartların süreli etkileri: etkinin (son) gecesi, 0: yok.
            public int advertsUntil, teaNight, crowdNight, raidNight, cutNight, showNight;
            /// raidNight gecesi basılan rakip.
            public string raided;
            /// Oyuncunun reklam verdiği gece, 0: yok (#548).
            public int campaignNight;
            /// Aynı gün alınan kampanyada ödenen para ve eklenen ısı: gece açılmadan taşınılırsa iade edilir (#595).
            public int campaignPaid;
            public float campaignHeat;
            /// Rakibin kendini savunduğu son gece, 0: yok (#743).
            public int defendUntil;
            /// Rakiplerde çalışan eski krupiyelerimiz, en eskiden (#840).
            public List<FormerDealer> dealers = new();
            /// Liderlik sonrası rakiplerin ortak kampanyası (#1287).
            public int coalitionUntil, coalitionCounterNight, coalitionUndercutNight;
        }

        /// Bu gece bütün oyunların kasa payı kaçla çarpılır? Gecenin planı okur (NightShift).
        public static readonly Mod EdgeTimes = new("House edge", 1);

        /// Sıralamada bizim satırımızın anahtarı.
        public const string Us = "us";
        const int Week = 7;
        /// Çekim gücü hesabında "bol yer".
        const int Room = 1000;
        static readonly string[] keys = { "harbor", "market", "coast" };

        /// LateGoals'tan (70) sonra: gala girişi ve geç hedef ödülü de gecenin kârında olsun (#548).
        public override int Order => 75;

        public RivalState Of(District d) => Data.list.Find(r => r.key == keys[(int)d]);
        public int OurWeek => Data.ourDays.Sum();
        public List<RankRow> Ranking => Data.ranking;
        /// Şu anki yerimiz, son 7 geceye göre. Eşitlikte biz alttayız.
        public int Standing => 1 + Active.Count(r => r.Week >= OurWeek);
        /// Sıradaki sıralamanın gecesi, bu gece dahil.
        public int NextRanking => (G.Night + Week - 1) / Week * Week;

        /// Oyunda kalan rakipler: binası alınan sayılmaz (#848).
        public List<RivalState> Active => Data.list.FindAll(r => !r.gone);
        public bool Gone(District d) => Of(d)?.gone == true;

        public static string Name(District d) => Array.Find(RivalInfo.Waiting, r => r.district == d).name;
        public static District DistrictOf(string key) => (District)Array.IndexOf(keys, key);
        /// Sıralamada yazan ad.
        public string NameOf(string key) => key == Us ? G.Venue?.Shown : Name(DistrictOf(key));

        /// Haritadaki güncel sayılar. Sınıfın adıyla aynı olduğu için yalnız arayüzden sorulur.
        IReadOnlyList<RivalInfo> IRivalSource.Rivals => RivalInfo.Waiting.Select(w =>
        {
            var r = Of(w.district);
            return new RivalInfo { name = w.name, district = w.district, reputation = r.reputation, guests = r.guests, week = r.Week, sale = ForSale(w.district), gone = r.gone };
        }).ToList();

        // ---------- çekim gücü ----------
        /// Herkes için aynı formül: boş yeri bol bir salonda bu itibar ve cazibeye kaç kişi gelir?
        static float Pull(District d, float reputation, float appeal) => NightNumbers.Demand((int)d + 1, reputation, appeal, 1, Room);
        static float StartPull(District d) => Pull(d, RivalNumbers.Reputation[(int)d], RivalNumbers.Appeal[(int)d]);
        /// Mahallemiz. Mekân yoksa null.
        District? Home => G.Venue == null ? null : VenueDefs.Of(G.Venue.tier)?.district;

        // ---------- akış ----------
        public override void NewGame()
        {
            ForgetVisit();
            called = 0;
            ForgetCampaign();
            Data.list.Clear();
            Data.dealers.Clear();
            foreach (var w in RivalInfo.Waiting)
                Data.list.Add(new RivalState { key = keys[(int)w.district], reputation = RivalNumbers.Reputation[(int)w.district], appeal = RivalNumbers.Appeal[(int)w.district] });
            // harita ilk günden anlamlı görünsün: rakiplerin geçmiş haftası biz yokken işlemiş gibi dolar
            var dice = G.Dice("rivals start");
            for (int i = 0; i < Week; i++) Trade(dice, 0);
            // o hafta yalnız geçmişi doldurur: güçleri kaymasın, ilk gecenin müşterisi her oyunda aynı olsun
            foreach (var r in Data.list)
            {
                int i = (int)DistrictOf(r.key);
                r.reputation = RivalNumbers.Reputation[i];
                r.appeal = RivalNumbers.Appeal[i];
            }
            Compare();
        }

        public override void Loaded()
        {
            ForgetVisit();
            ForgetCampaign();
        }

        public override void NightStart()
        {
            PlanVisit();
            ForgetCampaign();
            // Kapılar açılınca bu gecenin kampanyası kullanılmış sayılır, taşınma iadesi kapanır.
            Data.campaignPaid = 0;
            Data.campaignHeat = 0;
        }

        /// Kart etkileri eski mekânda kalır, iddia sürer.
        public override void MovedIn()
        {
            RefundCampaign();
            Data.advertsUntil = Data.teaNight = Data.crowdNight = Data.raidNight = Data.cutNight = Data.showNight = Data.campaignNight = 0;
            Data.coalitionUntil = Data.coalitionCounterNight = Data.coalitionUndercutNight = 0;
            Data.campaignPaid = 0;
            Data.campaignHeat = 0;
            Data.defendUntil = G.Venue?.tier >= RivalNumbers.DefendTier ? G.Night + RivalNumbers.DefendNights - 1 : 0;
            Compare();
        }

        /// Mahallemizdeki rakip bu gece yerini savunuyor mu?
        public bool Defending(District d) => d == Home && G.Night <= Data.defendUntil;

        public override void NightEnd(NightReport report)
        {
            ForgetCampaign();
            G.Find<Costs>()?.PayWages(); // geç hedef ikramiyesiyle tamamlanan maaş bu gecenin kârından düşsün
            Keep(Data.ourDays, report.Profit);
            Data.ourGuests = G.Find<NightShift>()?.Sim?.Guests.Count ?? 0;
            var home = Home;
            float ours = home is { } h ? Pull(h, G.Get(Stat.Reputation), G.Value(Mod.Appeal)) : 0;
            Trade(G.Dice("rivals"), ours, EndVisit());
            Decline();
            Compare();
            if (Betting && G.Night >= Data.bet.last) Settle();
            G.Find<Goals>()?.FirstTonight(Standing == 1); // sıralamadan önce: birinci olunan gece sayılmaz
            if (G.Night % Week == 0) Rank();
        }

        static void Keep(List<int> days, int amount)
        {
            days.Add(amount);
            if (days.Count > Week) days.RemoveAt(0);
        }

        /// Bir gecelik ticaret: pazar bölüşülür, rakip kazanır, yatırır, itibarı yer değiştirir.
        void Trade(System.Random dice, float ours, string copier = null)
        {
            var home = Home;
            foreach (var r in Active)
            {
                var d = DistrictOf(r.key);
                int i = (int)d;
                float start = StartPull(d), outside = start * RivalNumbers.Outside[i], pool = start + outside;
                float pull = Pull(d, r.reputation, r.appeal), near = d == home ? RivalNumbers.Near : RivalNumbers.Far;
                float share = pull / (pull + near * ours + outside);
                float noise = 1 + ((float)dice.NextDouble() * 2 - 1) * RivalNumbers.Noise;
                if (Data.raidNight == G.Night && Data.raided == r.key) noise *= RivalNumbers.RaidGuests;
                if (r.key == copier) noise *= RivalNumbers.CopyShare;
                r.guests = Math.Max(1, Mathf.RoundToInt(pool * share * noise));

                int income = Math.Max(0, r.guests * RivalNumbers.Spend[i] - RivalNumbers.Fixed[i]);
                float spent = income * Investment(r);
                Keep(r.days, Defending(d) ? Mathf.RoundToInt(income * RivalNumbers.Defend) : income);

                // başlangıç kazancının olağan payını yatıran rakibin cazibesi başlangıçta kalır
                float usual = (start * RivalNumbers.Spend[i] - RivalNumbers.Fixed[i]) * RivalNumbers.Invest;
                float target = RivalNumbers.Appeal[i] * (1 + RivalNumbers.Response * (spent / usual - 1));
                float appeal = Mathf.Lerp(r.appeal, target, RivalNumbers.Ageing);
                r.appeal = Mathf.Clamp(appeal, RivalNumbers.Appeal[i] * RivalNumbers.AppealLeast, RivalNumbers.AppealMost);

                float startShare = start / (start + outside);
                float deserved = RivalNumbers.Reputation[i] + RivalNumbers.ReputationSwing * (share / startShare - 1);
                SetReputation(r, Mathf.Lerp(r.reputation, deserved, RivalNumbers.ReputationStep));
            }
        }

        /// Lastik bant gecelik ortalamayla bakar: ilk gecelerde yarım haftamız tam haftayla kıyaslanmasın.
        float Investment(RivalState r)
        {
            if (Data.ourDays.Count == 0 || r.days.Count == 0) return RivalNumbers.Invest;
            double mine = Data.ourDays.Average(), theirs = r.days.Average();
            if (theirs > mine * RivalNumbers.Ahead) return RivalNumbers.Careful;
            return theirs < mine * RivalNumbers.Behind ? RivalNumbers.Bold : RivalNumbers.Invest;
        }

        static void SetReputation(RivalState r, float value) => r.reputation = Mathf.Clamp(value, RivalNumbers.ReputationLeast, RivalNumbers.ReputationMost);

        /// Bizim talebimiz yalnız mahallemizdeki rakibe bakar: başlangıçtaki gücündeyken tam 1.
        void Compare()
        {
            Data.demand = 1;
            if (Home is not { } h) return;
            var r = Of(h);
            Data.demand = Mathf.Clamp(StartPull(h) / Pull(h, r.reputation, r.appeal), RivalNumbers.DemandLeast, RivalNumbers.DemandMost);
        }

        public override void Mods(ModSheet m)
        {
            m.Times(Mod.Demand, Data.demand, "Rivals");
            if (Advertised) m.Times(Mod.Demand, RivalNumbers.AdvertDemand, "Adverts");
            if (Data.teaNight == G.Night) m.Times(Mod.Demand, RivalNumbers.TeaDemand, G.Venue?.tier == 1 ? "Free tea next door" : "Free drinks at Liman");
            if (Data.crowdNight == G.Night) m.Times(Mod.Demand, RivalNumbers.CrowdDemand, "Police at the rival");
            if (Data.showNight == G.Night) m.Times(Mod.Demand, RivalNumbers.ShowDemand, "Show at the rival");
            if (Data.coalitionCounterNight == G.Night) m.Times(Mod.Demand, RivalNumbers.CoalitionCounterDemand, "Counter campaign");
            else if (Data.coalitionUndercutNight == G.Night)
            {
                m.Times(Mod.Demand, RivalNumbers.CoalitionUndercutDemand, "Fair table odds");
                m.Times(EdgeTimes, RivalNumbers.CoalitionUndercutEdge, "Fair table odds");
            }
            else if (Data.coalitionUntil >= G.Night) m.Times(Mod.Demand, RivalNumbers.CoalitionDemand, "Rivals' joint campaign");
            if (Data.cutNight != G.Night) return;
            m.Times(Mod.Demand, RivalNumbers.CutDemand, "Lower prices");
            m.Times(EdgeTimes, RivalNumbers.CutEdge, "Lower prices");
        }

        // ---------- patronun ziyareti (#833) ----------
        // Patron hesaba müşteri olarak girmez: para, müşteri sayısı ve keyif değişmez. Salondaki bedenini Guests gösterir.
        // Ziyaret geceleri tohumdan hesaplanır, kayda bir şey yazılmaz: o akşamdan sürülen gecede yine gelir. Gazete cümlesi Press kaydındadır.
        /// Bu gece salona gelen patronun mahallesi; gelmediyse null. Sıradaki gece açılana kadar durur.
        public District? Visitor { get; private set; }
        /// Oturduğu masa ve kalkacağı saniye.
        public int VisitTable { get; private set; }
        public float VisitLeaves { get; private set; }
        /// Kaçıncı saniyede gelecek? -1: gelmeyecek ya da geldi.
        float due = -1;
        /// F1'den çağrılan gece.
        int called;

        NightSim Tonight => G.Phase == Phase.Night ? G.Find<NightShift>()?.Sim : null;

        /// Bu gece bir patron uğrar mı? Aynı tohum hep aynı geceleri verir.
        public static bool VisitNight(int seed, int night)
        {
            int since = night - RivalNumbers.VisitFirst;
            if (since < 0) return false;
            int block = since / RivalNumbers.VisitEvery;
            uint h = 2166136261;
            foreach (char c in $"{seed}/boss/{block}") h = (h ^ c) * 16777619;
            return since % RivalNumbers.VisitEvery == new System.Random((int)(h & 0x7fffffff)).Next(RivalNumbers.VisitSpread);
        }

        void ForgetVisit()
        {
            Visitor = null;
            due = -1;
        }

        void PlanVisit()
        {
            ForgetVisit();
            bool asked = called == G.Night;
            if (!asked && !VisitNight(G.Core.seed, G.Night)) return;
            if (Home is not { } h || Of(h) == null || Gone(h)) return;
            // o gece basılan rakibin patronu gelmez
            if (!asked && Data.raidNight == G.Night && Data.raided == Of(h).key) return;
            due = Mathf.Lerp(RivalNumbers.VisitFrom, RivalNumbers.VisitUntil, (float)G.Dice("boss").NextDouble());
        }

        public override void Tick(float dt)
        {
            if (due < 0 || Tonight is not { } sim || sim.Time < due) return;
            if (sim.Time > RivalNumbers.VisitLatest) due = -1;
            else if (!G.LightsOff && G.Find<SecretExit>()?.Running != true) Enter(sim);
        }

        /// Krupiyeli masalardan ve çarktan boş yeri olana oturur. Yer yoksa false.
        bool Enter(NightSim sim)
        {
            if (Visitor != null || Home is not { } h || Gone(h)) return false;
            var free = sim.Plan.tables.FindAll(t => t.HasSeat && !t.vip && (HouseEdge.NeedsDealer(t.type) || t.type == "fortune"));
            if (free.Count == 0) return false;
            due = -1;
            Visitor = h;
            VisitTable = free[G.Dice("boss table").Next(free.Count)].id;
            VisitLeaves = sim.Time + RivalNumbers.VisitStay;
            G.Find<Guests>()?.BossIn(h);
            return true;
        }

        /// Gazeteye cümlesini yollar. Kuralımızı kopyaladıysa o rakibin anahtarı döner.
        string EndVisit()
        {
            due = -1;
            if (Visitor is not { } d || G.Find<NightShift>()?.Sim is not { } sim) return null;
            bool good = sim.Mood >= RivalNumbers.VisitGoodMood && sim.Unpaid == 0;
            bool copied = good && G.Dice("boss copy").NextDouble() < RivalNumbers.CopyChance;
            G.Find<Press>()?.Tell(NewsTexts.Visit(d, good, copied), Name(d));
            return copied ? Of(d).key : null;
        }

        /// F1: patron bu gece gelsin. Gündüz sıraya girer, gece hemen girer. false: boş masa yok.
        public bool CallBoss()
        {
            called = G.Night;
            if (Tonight is not { } sim) return true;
            return Visitor != null || Enter(sim);
        }

        // ---------- reklam (#548) ----------
        bool askedCampaign;
        public bool CampaignAsked => askedCampaign && WhyNoCampaign() == null;
        public void ForgetCampaign() => askedCampaign = false;

        /// İki tık onay: ilk basış sorar (CampaignAsked), ikinci basış kampanyayı açar (#595).
        public bool PressCampaign()
        {
            bool sure = CampaignAsked;
            ForgetCampaign();
            if (WhyNoCampaign() != null) return false;
            if (sure) return Campaign();
            askedCampaign = true;
            return false;
        }

        /// Bu gece reklam var mı? 8.1 kartından ya da oyuncudan; ikisi üst üste binmez.
        public bool Advertised => Data.advertsUntil >= G.Night || Data.campaignNight == G.Night;
        public int CampaignCost => G.Venue == null ? 0 : StaffEventTuning.ByTier(RivalNumbers.Campaign, G.Venue.tier);

        /// Bu gece beklenen müşteri, reklamsız ve reklamla. Gecenin kendi hesabıdır: boş koltuk yoksa ikisi aynı çıkar.
        public (int now, int then) CampaignGuests()
        {
            if (G.Venue == null || G.Find<NightShift>() is not { } shift) return (0, 0);
            var (now, then) = shift.Compare(ref Data.campaignNight, Data.campaignNight, G.Night);
            return (now.guests, then.guests);
        }

        /// Reklam neden verilemiyor? null: verilebilir.
        public string WhyNoCampaign()
        {
            if (G.Phase != Phase.Day || G.Venue == null) return "Only during the day";
            if (Advertised) return "Your adverts are out tonight";
            var (now, then) = CampaignGuests();
            if (then <= now) return "No free seats for more guests";
            return G.Cash < CampaignCost ? "Not enough cash" : null;
        }

        public bool Campaign()
        {
            if (WhyNoCampaign() != null) return false;
            ForgetCampaign();
            int cost = CampaignCost;
            float beforeHeat = G.Get(Stat.Heat);
            G.Add(Stat.Cash, -cost, "Adverts");
            G.Add(Stat.Heat, RivalNumbers.CampaignHeat, "Adverts");
            Data.campaignNight = G.Night;
            Data.campaignPaid = cost;
            Data.campaignHeat = Mathf.Max(0, G.Get(Stat.Heat) - beforeHeat);
            return true;
        }

        /// Aynı gün alınan reklam kampanyası gece açılmadan taşınılırsa parasını ve eklenen ısıyı iade eder (#595).
        public void RefundCampaign()
        {
            ForgetCampaign();
            if (Data.campaignNight != G.Night) return;
            int paid = Data.campaignPaid;
            float heat = Data.campaignHeat;
            Data.campaignNight = 0;
            Data.campaignPaid = 0;
            Data.campaignHeat = 0;
            if (paid > 0) G.Add(Stat.Cash, paid, "Adverts");
            if (heat > 0) G.Add(Stat.Heat, -heat, "Adverts");
        }

        // ---------- kartların dokunduğu ----------
        /// Rakibin itibarı ve cazibesi değişir, sınırların içinde kalır.
        public void Hit(District d, float reputation, float appeal = 0)
        {
            var r = Of(d);
            SetReputation(r, r.reputation + reputation);
            int i = (int)d;
            r.appeal = Mathf.Clamp(r.appeal + appeal, RivalNumbers.Appeal[i] * RivalNumbers.AppealLeast, RivalNumbers.AppealMost);
        }

        // ---------- satılık bina (#848) ----------
        /// En çok kazanan rakibin binası hiç satılmaz: sıralamada geçilecek biri ve oyunda en az bir rakip hep kalır.
        bool Leads(RivalState r) => Active.OrderByDescending(x => x.Week).ThenByDescending(x => DistrictOf(x.key)).First() == r;
        /// Haritada satılık mı? Müdürler 2. mekânda açılır, bina da o zamandan beri satılır.
        public bool ForSale(District d) => Of(d) is { sale: true, gone: false } r && G.Venue?.tier >= 2 && !Leads(r);

        /// Gece sonu: uzun süre dipte kalanın binası satılığa çıkar ve gazete yazar. İtibarı düzelse de satılıkta kalır.
        void Decline()
        {
            foreach (var r in Active)
            {
                var d = DistrictOf(r.key);
                r.low = r.reputation <= RivalNumbers.Reputation[(int)d] - RivalNumbers.LowGap ? r.low + 1 : 0;
                if (!r.sale && r.low >= RivalNumbers.LowNights && G.Venue?.tier >= 2 && !Leads(r)) Offer(d);
            }
        }

        void Offer(District d)
        {
            Of(d).sale = true;
            G.Find<Press>()?.Tell(NewsTexts.ForSale, Name(d));
        }

        /// Bina alındı (OldVenues.BuyBuilding): rakip çekilir. Müşterisi bize geçmez, pazar o günkü hâlinde kalır.
        internal void Leave(District d)
        {
            var r = Of(d);
            (r.sale, r.gone) = (false, true);
            // onunla süren iddia kendi haftasıyla biter: sayıları son hâlinde durur
            if (Visitor == d) ForgetVisit();
            Data.ranking.RemoveAll(x => x.key == r.key);
            for (int i = 0; i < Data.ranking.Count; i++) Data.ranking[i].rank = i + 1;
        }

        // ---------- rakip hatırlar (#840) ----------
        /// Son davranış kalır: iyiyse dost, kötüyse düşman. Etkisiz seçimler çağırmaz.
        public void Remember(District d, bool kind) => Of(d).feeling = (int)(kind ? Feeling.Friendly : Feeling.Hostile);

        /// Kovulan, ayartılan ya da maaşsız kalıp giden krupiye mahallemizdeki rakibin salonunda işe başlar.
        public void TakeIn(Worker w)
        {
            if (w is not { Role: Role.Dealer } || string.IsNullOrEmpty(w.name) || Home is not { } h) return;
            if (Gone(h)) h = Closest(); // binası bizimse oyunda kalan en yakın rakibe gider (#848)
            Data.dealers.RemoveAll(x => x.name == w.name);
            Data.dealers.Add(new FormerDealer { name = w.name, look = w.look, rival = keys[(int)h], night = G.Night });
            if (Data.dealers.Count > RivalNumbers.DealersKept) Data.dealers.RemoveAt(0);
            G.Find<Press>()?.Tell(NewsTexts.Dealer, Name(h), w.name);
        }

        /// Bu rakipte çalışan eski krupiyelerimiz. Aynı adla yeniden bizde çalışan sayılmaz.
        public List<FormerDealer> DealersAt(District d) => Data.dealers.FindAll(x => x.rival == keys[(int)d] &&
            G.Find<Staff>()?.All.Any(w => w.name == x.name) != true && !G.Core.past.Exists(v => v.people.Exists(w => w.name == x.name)));

        // ---------- rakibin krupiyesi (#939) ----------
        /// Personelin ad havuzunda (StaffTuning.Names) olmayan adlar: iki kişi aynı adı taşımaz.
        internal static readonly string[] StarNames = { "Meriç", "Ülkü", "Ilgaz", "Sonat", "Dicle", "Sefa", "Nefes", "Tayga", "Dilhan", "Yücel", "Ülgen", "Songur" };

        /// Rakibin krupiyesi. Çekilmiş rakipte null.
        public RivalState StarOf(District d)
        {
            if (Of(d) is not { gone: false } r) return null;
            if (string.IsNullOrEmpty(r.dealer)) NewStar(r);
            return r;
        }

        void NewStar(RivalState r)
        {
            var dice = G.Dice($"star {r.key} {r.lost}");
            var free = StarNames.Where(n => !Known(n)).ToList();
            r.dealer = free.Count > 0 ? free[dice.Next(free.Count)] : $"{StarNames[dice.Next(StarNames.Length)]} {r.lost + 1}";
            r.face = dice.Next();
            r.skill = r.lost == 0 ? RivalNumbers.StarSkill + dice.Next(StaffTuning.MaxLevel - RivalNumbers.StarSkill + 1) : RivalNumbers.StarNext;
        }
        bool Known(string name) => Data.list.Exists(r => r.dealer == name) || Data.dealers.Exists(x => x.name == name) ||
            G.Find<Staff>()?.All.Any(w => w.name == name) == true || G.Core.past.Exists(v => v.people.Exists(w => w.name == name));

        /// Krupiyesi bize geçti: rakip zayıflar, yerine daha acemi birini alır.
        internal void LoseStar(District d)
        {
            var r = Of(d);
            r.lost++;
            r.dealer = null;
            Hit(d, RivalNumbers.StarReputation, RivalNumbers.StarAppeal);
            StarOf(d);
        }

        /// Rakibin kartında anacağı ad; yakında giden yoksa null.
        public string Gossip(District d, int times)
        {
            var list = DealersAt(d).FindAll(x => G.Night - x.night < RivalNumbers.MentionNights);
            return list.Count == 0 ? null : list[list.Count - 1 - times % list.Count].name;
        }

        // ---------- haftanın iddiası ----------
        public bool Betting => !string.IsNullOrEmpty(Data.bet.rival) && !Data.bet.over;
        public int BetNightsLeft => Data.bet.last - G.Night + 1;
        /// Haftalık kazancı bizimkine en yakın rakip.
        public District Closest() => DistrictOf(Active.OrderBy(r => Math.Abs(r.Week - OurWeek)).First().key);
        /// Bu gece dahil 7 gece. Para ancak sonunda el değiştirir.
        public void TakeBet(District d, int stake) => Data.bet = new Bet { rival = keys[(int)d], stake = stake, last = G.Night + Week - 1 };

        /// Son gecenin sonu: iki taraf da son 7 geceyle yarışır, eşitlikte biz kaybederiz. Bahis parası bu haftaya sayılmaz.
        void Settle()
        {
            var bet = Data.bet;
            bet.ours = OurWeek;
            bet.theirs = Of(DistrictOf(bet.rival)).Week;
            bet.won = bet.ours > bet.theirs;
            bet.over = bet.news = true;
            string why = EventTexts.Get("8.4").title;
            G.Add(Stat.Cash, bet.won ? bet.stake : -bet.stake, why);
            G.Add(Stat.Reputation, bet.won ? RivalNumbers.BetWon : RivalNumbers.BetLost, why);
        }

        // ---------- sıralama (D-14) ----------
        /// Dört mekân, haftalık kazanca göre. Eşitlikte biz alttayız: geçmek gerekir.
        public void Rank()
        {
            if (G.Venue == null) return;
            var rows = Active.Select(r => new RankRow { key = r.key, week = r.Week, guests = r.guests }).ToList();
            rows.Add(new RankRow { key = Us, week = OurWeek, guests = Data.ourGuests });
            rows = rows.OrderByDescending(r => r.week).ToList(); // sıralama kararlıdır, biz listenin sonundaydık
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].rank = i + 1;
                rows[i].was = Data.ranking.Find(x => x.key == rows[i].key)?.rank ?? 0;
            }
            Data.ranking = rows;
            Data.news = true;
            if (rows[0].key == Us) G.Find<Goals>()?.Reach(Goals.NumberOne);
        }

        // ---------- ekran ve deneme ----------
        public override void BuildUI(TycoonHud hud) => RankingView.Attach(hud, this, G);

        public override void Dev(DevMenu m)
        {
            foreach (var w in RivalInfo.Waiting)
            {
                var d = w.district;
                m.Row(w.name + " reputation", () => Of(d).reputation.ToString("0"),
                    ("−", () => SetReputation(Of(d), Of(d).reputation - 5)), ("+", () => SetReputation(Of(d), Of(d).reputation + 5)));
                m.Row(w.name + " week", () => Lang.Money(Of(d).Week), ("−", () => Scale(Of(d), .8f)), ("+", () => Scale(Of(d), 1.25f)));
                m.Row(w.name + " dealer", () => StarOf(d) is { } s ? $"{s.dealer}, skill {s.skill}" : "none");
                m.Row(w.name + " feels", () => Of(d).Feeling.ToString(), ("Hostile", () => Remember(d, false)), ("Cold", () => Of(d).feeling = 0), ("Friendly", () => Remember(d, true)));
            }
            m.Button("Ranking now", Rank);
            m.Button("Become #1 in standing", () =>
            {
                int top = Active.Count == 0 ? 0 : Active.Max(r => r.Week);
                while (OurWeek <= top) Keep(Data.ourDays, top - OurWeek + 100);
                Rank();
            });
            m.Button("Adverts tonight, free", () => Data.campaignNight = G.Night);
            m.Button("Put a rival up for sale", () =>
            {
                if (G.Venue?.tier >= 2 && Active.Find(r => !r.sale && !Leads(r)) is { } weak) Offer(DistrictOf(weak.key));
                else if (Hud.I) Hud.I.Toast(G.Venue?.tier >= 2 ? "No other rival can be sold" : "Opens at venue 2");
            });
            m.Button("Our dealer moves to the rival", () =>
            {
                if (G.Find<Staff>() is not { } staff || staff.All.LastOrDefault(w => w.Role == Role.Dealer) is not { } dealer) return;
                staff.Remove(dealer);
                TakeIn(dealer);
            });
            m.Button("Rival boss tonight", () => { if (!CallBoss() && Hud.I) Hud.I.Toast("No free seat at a table"); });
        }

        static void Scale(RivalState r, float times)
        {
            for (int i = 0; i < r.days.Count; i++) r.days[i] = Mathf.RoundToInt(r.days[i] * times);
        }
    }
}
