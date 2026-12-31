using System;
using System.Collections.Generic;

namespace Casino.Tycoon
{
    /// Gecenin başında bilinen her şey.
    public class NightPlan
    {
        internal float edgeTimes = 1;
        public int seed, guests, tier = 1; public float trust = 50, comfort; /* müşterinin hissettiği konfor, mekânın sınırına kadar */ public float FeltComfort => Math.Min(comfort, NightNumbers.ComfortCeiling(tier)); public List<GameTable> tables = new();
        /// Tezgâh ve barmen hazır mı? Garson satışı katlar.
        public bool bar; public float drinkTimes = 1;
        /// Servis eşyaları (Service, #1003): VIP masasındaki kadehe eklenen puro payı, büyük kazançta şampanya, yemeğin uzattığı kalış, döner kapının kısalttığı saniye.
        public float cigars, foodStay = 1, doorSaves; public bool champagne;
        /// Çalışan tezgâhların önündeki tabureler: çekilişe bardan katılan bunlardan çok olamaz (Keno, #973).
        public int stools;
        /// Bar masalara yakınsa 1'den küçük: içki daha sık gelir (#989).
        public float drinkInterval = 1;
        /// Gişe başındaki kasiyerlerin yeteneği (PayLine).
        public List<int> tellers = new();
        /// Mutfaktan bu gece çıkacak en çok tabak (#1005), 0: mutfak yok. dinner: zenginler üst kattaki lokantada yer.
        public int meals; public bool dinner;
        /// Makineden kalkan kaç oyuncudan biri parasını kasaya gitmeden alır (SlotFloor)? 0: hiçbiri.
        public int machineCash;
        /// Kapı dedektörü gecenin müşterilerini kapıda bu kadar saniye tutar (StaffHelp). Sonradan çağrılanı tutmaz.
        public float doorWait;
        /// VIP odaya gelen zengin müşteriler, guests'in üstüne.
        public int vips, capacity;
        /// VIP odadaki açık masaların yerleri.
        public int VipSeats { get { int n = 0; foreach (var t in tables) if (t.vip && t.open) n += t.seats; return n; } }
        /// Bu gece salonda dolaşan fedailer: fedaiden çekinen müşteri daha az kalır (GuestMind).
        public int guards;
        public int Total => guests + vips;
        /// Ünlü şarkıcı gecesi (#427): yer bulamayan sahneyi seyreder, küsmez.
        public bool show;
        /// Karaya çıkan denizciler, guests'in üstüne (#915).
        public int crew;
        /// Gece vardiyasından çıkanlar, guests'in üstüne (#916).
        public int late;
        /// Gemi gününde gelen turistler, guests'in üstüne (#940).
        public int cruise;
        /// Müşteri karışımının dışında gelen gruplar.
        public int Groups => crew + late + cruise + friends.Count;
        /// Veda gecesine gelen eski tanıdıklar, guests'in üstüne (#942).
        public List<OldFriend> friends = new();
        /// Müşterinin gidip dinlediği ya da baktığı süsler (#914).
        public List<PlacedDecor> decor = new();
        /// Terasta bu gece en çok kaç kişi hava alır (#1006)? Teras yoksa ya da kapalıysa 0.
        public int air;
        /// Yer bekleyenin oyalandığı oyunlar ve banklar (#995).
        public List<PlacedPastime> pastimes = new();
        /// Tip başına çarpan. Boşsa ya da tip yoksa 1.
        public Dictionary<GuestType, float> pull;
    }

    /// Veda gecesine gelen eski tanıdık (#942). Kayda girmez.
    public class OldFriend
    {
        /// past: kartında adının altında yazar.
        public string name, past;
        /// Hasan Amca oyuna oturmaz: kahvehanesini masada kaybetti. Bakar, kapanışa kadar kalır.
        public bool hasan;
        Look? look;
        /// Sahnede ve salonda aynı kişi görünür.
        public Look Dress() => look ??= hasan ? Look.Of(Who.Hasan) : Look.For(GuestType.Local);
        /// "Hasan Amca, Ece and Ali"
        public static string List(List<OldFriend> all)
        {
            var names = all.ConvertAll(f => f.name); int last = names.Count - 1;
            return last < 1 ? string.Concat(names) : string.Join(", ", names.GetRange(0, last)) + " and " + names[last];
        }
    }

    /// Hesaptaki kullanılabilir süs. open: çalışıyor ve önüne gidilebiliyor.
    public class PlacedDecor
    {
        public int id; public string type; public bool open = true;
        /// VIP odadaki süse yalnız zengin müşteri gider.
        public bool vip;
        internal int visits; internal float next;
    }

    /// Hesaptaki bir oyun masası ya da makine.
    public class GameTable
    {
        internal float setting;
        internal float? raisedSetting;
        internal float previousEdgeCorrection;
        internal float PlayedEdgeSum => hands * edge + previousEdgeCorrection;
        public int id, seats, skill = NightNumbers.DealerSkill; public string type; public float edge; public bool open = true;
        /// Kasa payının bu masada oynayanlara el el yazdığı keyif, toplam (HarshTable).
        internal double edgeMood;
        /// VIP odadaki masa: yalnız zengin müşteri oturur.
        public bool vip;
        /// Yakındaki klima ve kanepenin burada oynayanın keyfine kattığı (Zones).
        public float near;
        /// Gürültülü makine ya da müziğin dibindeki masa (GuestMind.Loud).
        public bool loud;
        /// Kapıdan görünen yerin çekimi: yol üstünde 1'den büyük, gizli köşede küçük (DoorView, #934).
        public float sight = 1;
        /// Burada oynayan ne kadar uzun kalır? Yanında koltuk takımı varsa 1'den büyük (Zones).
        public float stay = 1;
        /// Bu geceki kazanç, el sayısı ve oynanan para.
        public int take, hands, bets; public readonly List<Guest> players = new(); double behind, last;
        /// Usta krupiye daha hızlı oynatır; makinede ve çarkta krupiye yoktur.
        public float Speed => (HouseEdge.NeedsDealer(type) ? NightNumbers.Speed(skill) : 1) * haste;
        /// Kart karıştırıcı eli hızlandırır (StaffHelp). 1: karıştırıcı yok.
        public float haste = 1;
        /// Müşterinin hissettiği kasa payı (HouseEdge.Felt).
        public float Felt => HouseEdge.Felt(type, edge);
        public bool HasSeat => open && players.Count < seats;

        // Boş geçen adımlar da gecenin ortalamasına girer.
        int taken, capacity;
        internal void CountSeats() { taken += players.Count; capacity += seats; }
        public int Occupancy => capacity > 0 ? (int)Math.Round(100.0 * taken / capacity) : 0;

        /// Bir el oynanır, kasanın kazancı döner. Beceriksiz krupiye kasanın payından yedirir.
        public int Hand(int bet, Random dice) => Hand(bet, dice, null);

        // Ortak atış (#971): aynı andaki bütün bahisler tek sonucu paylaşır.
        float rolledAt = -1, nextRoll;
        int sharedGain;
        /// Son ortak yarışın sonucu (GamePack.SharedRace); yarış yoksa -1.
        public int Result { get; private set; } = -1;
        internal bool ReadyAt(float time) => time == rolledAt || time >= nextRoll;

        internal int Hand(int bet, Random dice, float? rollTime)
        {
            var game = HouseEdge.Of(type);
            float keep = HouseEdge.NeedsDealer(type) ? edge * (1 - (5 - skill) * NightNumbers.LossPerSkill) : edge, pull = (float)Math.Clamp(behind / (bet * game.leash), -NightNumbers.LeashMost, NightNumbers.LeashMost);
            int gain;
            if (GamePacks.Of(type) is { SharedRace: true } race)
            {
                if (rollTime == null || rollTime != rolledAt)
                {
                    Result = race.DrawResult(dice);
                    if (rollTime is float start) (rolledAt, nextRoll) = (start, start + game.pace / Speed);
                }
                gain = race.Settle(Result, bet, keep + pull, dice);
            }
            else if (rollTime == rolledAt) gain = sharedGain * bet;
            else
            {
                gain = HouseEdge.Deal(game, bet, keep + pull, dice, edge, raisedSetting);
                if (rollTime is float now)
                {
                    // Ortak atışta ödeme katı aynı, bahisler farklı.
                    rolledAt = now;
                    nextRoll = now + game.pace / Speed;
                    sharedGain = gain / bet;
                }
            }
            last = bet * keep - gain; behind += last; hands++; bets += bet; take += gain; return gain;
        }
        /// Son el oynanmamış sayılır: kasa ödeyemedi.
        public void Cancel(int bet, int gain) { behind -= last; last = 0; hands--; bets -= bet; take -= gain; }
    }

    /// Müşteri neden gitti?
    public enum Leave { None, Done, Broke, Angry, NoSeat, NotPaid, SentAway, Closing }

    public class Guest
    {
        public int no, budget, wallet, bet, hands; public GuestType kind; public float mood; public GameTable table; public Leave why;
        /// VIP odanın müşterisi: cebi derin, önce VIP masalara bakar.
        public bool vip;
        /// Karaya çıkan tayfadan mı? Az oynar, 23:00'e kadar kalır.
        public bool crew;
        /// Gemiden gelen turist (#940).
        public bool cruise;
        /// Veda gecesine gelen eski tanıdık (#942), yoksa null.
        public OldFriend old;
        /// Yer bulamayınca küsmeyenler: tayfa, gemi turisti, eski tanıdık ve gece vardiyası. Barda ya da ayakta bekler.
        public bool Patient => crew || cruise || old != null || kind == GuestType.NightShift;
        /// Müşterinin kazancı (+) ya da kaybı (-).
        public int Net => wallet - budget;
        public GuestRow Type => NightNumbers.Of(kind);
        /// İsteği, korkusu ve alışkanlığı. Kapıdan girerken belli olur.
        public Nature nature;
        /// Oynadığı masanın kasa payı keyfini ne kadar değiştirdi?
        public float edgeMood;
        /// Çıkarken çabuk ödendiği için kazandığı keyif ve sıranın bundan aldığı pay, 0-1 (PayLine).
        public float paid, lineShare;
        /// Son el oynadığı oyun ve parasını kioskta ya da bozuk para makinesinde alıp almadığı (#1000).
        internal string lastGame;
        internal bool paidAtMachine;
        /// Bu gece uğradığı süsün türü ve keyfine kattığı. Uğramadıysa null ve 0.
        public string decor; public float decorMood;
        /// Terasta hava alanın keyfine kattığı (#1006). Çıkmadıysa 0.
        public float air;
        /// Masasına gelen şampanyanın keyfine kattığı (#1003).
        public float treat;
        /// Yer beklerken oyalandığı oyun ya da bank (#995). Beklemiyorsa null.
        public PlacedPastime pastime;
        /// Yer beklerken barda oturuyor ve oradan çekilişe katılıyor (Keno, #973). Masa açılınca kalkar.
        public bool atBar;
        internal float arrive, stay, next, waited, thirst, kept;
        /// Masası belli ama yolu uzun: bu kadar saniye daha oynamaz, kalma süresi de azalmaz (tünelden gelen balina, #933).
        internal float walk;
        internal GameTable avoidOnce;
        /// Bu gece yemek söyledi (#1005). Gecede bir kez.
        internal bool ate;
        /// Söylediği yemek yolda: bu saniyeye kadar masasından kalkmaz.
        internal float plateBy;
        /// Müşterinin bu geceki görünüşü ve adı (kayda girmez).
        internal Look? look;
        internal string name;
    }

    /// Gecenin hesap motoru. Ekrandan habersizdir: aynı plan ve aynı tohum hep aynı geceyi verir.
    /// Salondaki insanlar bu hesabın görüntüsüdür (NightFloor).
    public class NightSim
    {
        /// Zaman hep bu adımlarla işler, bu yüzden hız ve kare sayısı sonucu değiştirmez.
        public const float Step = .25f;

        public double TrustSum { get; private set; }
        public float BetMultiplier = 1;
        public readonly NightPlan Plan; public readonly List<Guest> Guests = new(), Inside = new(); public float Time { get; private set; }
        public int Take { get; private set; } public int Drinks { get; private set; } public int Unpaid { get; private set; } public int BigWins { get; private set; }
        /// Gelen müşterilerin ortalama keyfi (0-100). Kimse gelmediyse 0.
        public float Mood { get { float s = 0; foreach (var g in Guests) s += g.mood; return Guests.Count > 0 ? s / Guests.Count : 0; } }

        public event Action<Guest> Arrived, Seated, Left; public event Action<Guest, GameTable, int> Played; public event Action<Guest, int> Drank, NotPaid;
        /// Müşteri bir süse uğradı (eşyanın numarası).
        public event Action<Guest, int> Enjoyed;
        /// Kaybeden müşteri terasa çıktı (#1006).
        public event Action<Guest> Aired;
        /// Kasadaki para. Yetmezse kazanan parasını alamaz.
        public Func<int> Till;
        /// Kasa bir kazanca yetmedi: true dönen parayı kendisi öder, müşteri kalır (balina, 6.4 kartı).
        public Func<Guest, int, bool> Owe;
        /// İçki siparişi verildi: true dönen servisi üstlenir ve teslim anında ServeDrink çağırır; null ya da false ise hemen satılır.
        public Func<Guest, int, bool> OrderDrink;
        /// Bekleyen içki siparişi teslim edildi (garson misafirin yanına vardı).
        public void ServeDrink(Guest g, int pay) { if (closed || pay <= 0) return; Drinks += pay; Drank?.Invoke(g, pay); }

        // ---------- mutfak (#1005) ----------
        /// Yemekten gelen para ve çıkan tabak.
        public int Food { get; private set; } public int Meals { get; private set; }
        /// Yemek masaya geldi: kim, ne ödedi.
        public event Action<Guest, int> Ate;
        /// Yemek siparişi verildi: true dönen servisi üstlenir ve teslim anında ServeFood çağırır.
        public Func<Guest, int, bool> OrderFood;
        /// Kendi zarı vardır: mutfaksız gecenin zarları değişmez.
        Random chef;
        /// Kalkmak üzere olan oyuncu acıktı mı? Yemek söyler, masasında kalır.
        bool Hungry(Guest g)
        {
            if (Plan.meals == 0 || !MayEat(g) || Time > Tuning.NightLength - KitchenNumbers.Stay) return false;
            chef ??= new Random(Plan.seed ^ 0x1005);
            if (chef.NextDouble() >= KitchenNumbers.Share) return false;
            Order(g);
            return true;
        }
        bool MayEat(Guest g) => Meals < Plan.meals && !g.ate && g.hands > 0 && !g.crew && g.table is { open: true } && g.why == Leave.None && g.kind is not (GuestType.Whale or GuestType.Cheat or GuestType.Undercover);
        void Order(Guest g)
        {
            int pay = Price();
            (g.ate, g.stay) = (true, KitchenNumbers.Stay);
            Meals++;
            if (OrderFood?.Invoke(g, pay) == true) g.plateBy = Time + KitchenNumbers.Wait; else ServeFood(g, pay);
        }
        int Price() => (chef ??= new Random(Plan.seed ^ 0x1005)).Next(KitchenNumbers.PriceMin, KitchenNumbers.PriceMax + 1);
        public void ServeFood(Guest g, int pay)
        {
            if (closed || pay <= 0) return;
            if (g.plateBy > 0) (g.plateBy, g.stay) = (0, Math.Max(g.stay, KitchenNumbers.Eat));
            Food += pay; Ate?.Invoke(g, pay);
        }
        /// Lokantanın bu geceki müşterisi: yalnız gerçekten tabağı çıkan sayılır (#1164, #1234).
        public int Dined { get; private set; }
        /// Zengin müşteri aşağı inmeden üst katta yedi: tabağı bu mutfaktan çıkar, salonda ikinci kez yemez.
        void Dine(Guest g)
        {
            if (!Plan.dinner || !g.vip || g.kind == GuestType.Whale) return;
            if (Meals >= Plan.meals) return;
            g.ate = true;
            Dined++;
            Meals++;
            ServeFood(g, Price() * KitchenNumbers.Upstairs);
        }
        /// Deneme menüsü: masadaki biri şimdi yemek söylesin.
        internal bool OrderMeal()
        {
            if (Inside.Find(MayEat) is not { } g) return false;
            Order(g);
            return true;
        }

        /// Büyük kazanan bara tur ısmarladı: kim, ne ödedi (#931). Para cüzdanından çıkar, bara girer. Played'den önce gelir.
        public event Action<Guest, int> Rounded;
        /// Turu ısmarlayan; bu gece yoksa null. Toke: masadaki krupiyelere bıraktığı.
        public Guest RoundBy { get; private set; }
        public int Toke { get; private set; }
        /// Zar atmaz: tur gecenin sıradaki ellerini değiştirmez.
        internal bool BuyRound(Guest g, int won)
        {
            if (RoundBy != null || closed || !Plan.bar) return false;
            float glass = (NightNumbers.DrinkMin + NightNumbers.DrinkMax) / 2f * NightNumbers.DrinkPrice(Plan.tier) * Plan.drinkTimes;
            int pay = (int)Math.Min(Math.Min(glass * Math.Min(Inside.Count, NightNumbers.RoundGlasses), won * NightNumbers.RoundShare), g.wallet);
            if (pay <= 0) return false;
            RoundBy = g;
            g.wallet -= pay;
            Drinks += pay;
            if (Plan.tables.Exists(t => t.hands > 0 && HouseEdge.NeedsDealer(t.type))) g.wallet -= Toke = Math.Min((int)(won * NightNumbers.TokeShare), g.wallet);
            Rounded?.Invoke(g, pay);
            return true;
        }

        readonly List<Guest> coming = new(); readonly Random dice; float debt; bool closed; int brought;

        public NightSim(NightPlan plan)
        {
            Plan = plan; Line = new PayLine(plan.tellers); dice = new Random(plan.seed); float last = Tuning.NightLength * NightNumbers.ArriveUntil, pocket = NightNumbers.Pocket(plan.tier, plan.trust);
            bool officer = false;
            for (int i = 0; i < plan.guests; i++)
            {
                var t = Pick();
                if (t.kind == GuestType.Undercover)
                {
                    // Fazla polisi mekânda daha sık gelen tipe dağıt.
                    if (officer) t = NightNumbers.Of(plan.tier == 2 ? GuestType.Local : GuestType.Tourist);
                    officer = true;
                }
                int budget = (int)Math.Round((t.minBudget + dice.NextDouble() * (t.maxBudget - t.minBudget)) * t.risk * pocket); float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
                coming.Add(new Guest { no = i + 1, kind = t.kind, budget = budget, wallet = budget, mood = Base, arrive = i == 0 ? 1 : last * (i + R(0, .8f)) / plan.guests, stay = R(NightNumbers.StayMin, NightNumbers.StayMax), thirst = R(8, 30) });
            }
            AddVips(last, pocket);
            AddCrew(pocket);
            AddLate(pocket);
            AddCruise(pocket);
            AddFriends(pocket);
            if (Plan.doorWait > 0) foreach (var g in coming) g.arrive += Plan.doorWait; // çağrılan (Bring) beklemez: hemen içeridedir
        }
        /// Zengin müşterilerin kendi zarı vardır: gelişleri öbürlerinin kim olduğunu ve ne zaman geldiğini değiştirmez.
        void AddVips(float last, float pocket)
        {
            if (Plan.vips <= 0) return;
            var own = new Random(Plan.seed ^ 0x332); var t = NightNumbers.Of(GuestType.Gambler);
            for (int i = 0; i < Plan.vips; i++)
            {
                float R(float a, float b) => a + (float)own.NextDouble() * (b - a);
                int budget = (int)Math.Round(R(t.minBudget, t.maxBudget) * t.risk * pocket * NightNumbers.VipPocket);
                coming.Add(new Guest { no = Plan.guests + i + 1, kind = t.kind, vip = true, budget = budget, wallet = budget, mood = Base, arrive = last * (i + R(.1f, .9f)) / Plan.vips, stay = R(NightNumbers.StayMin, NightNumbers.StayMax), thirst = R(8, 30) });
            }
            coming.Sort((a, b) => a.arrive.CompareTo(b.arrive));
        }
        /// Tayfanın da kendi zarı vardır.
        void AddCrew(float pocket)
        {
            if (Plan.crew <= 0) return;
            sailors = new Random(Plan.seed ^ 0x915);
            var t = NightNumbers.Of(GuestType.Gambler);
            for (int i = 0; i < Plan.crew; i++)
            {
                int budget = (int)Math.Round((t.minBudget + sailors.NextDouble() * (t.maxBudget - t.minBudget)) * t.risk * pocket);
                coming.Add(new Guest { no = Plan.Total + i + 1, kind = t.kind, crew = true, budget = budget, wallet = budget, mood = Base, arrive = NightNumbers.CrewFrom + i * NightNumbers.CrewGap, stay = float.MaxValue, thirst = float.MaxValue });
            }
            coming.Sort((a, b) => a.arrive.CompareTo(b.arrive));
        }
        /// Gece vardiyasının da kendi zarı vardır. Kapanışa kadar kalır, bir kez içki söyler.
        void AddLate(float pocket)
        {
            if (Plan.late <= 0) return;
            var own = new Random(Plan.seed ^ 0x916);
            for (int i = 0; i < Plan.late; i++)
                coming.Add(Late(own, Plan.Total + Plan.crew + i + 1, pocket, Tuning.NightLength * NightNumbers.LateFrom + i * NightNumbers.LateGap));
            coming.Sort((a, b) => a.arrive.CompareTo(b.arrive));
        }
        /// Gemiden gelen turistlerin de kendi zarı vardır. Oyunları sıradan turistinki gibidir.
        void AddCruise(float pocket)
        {
            if (Plan.cruise <= 0) return;
            var own = new Random(Plan.seed ^ 0x940); var t = NightNumbers.Of(GuestType.Tourist);
            for (int i = 0; i < Plan.cruise; i++)
            {
                float R(float a, float b) => a + (float)own.NextDouble() * (b - a);
                int budget = (int)Math.Round(R(t.minBudget, t.maxBudget) * t.risk * pocket);
                coming.Add(new Guest { no = Plan.Total + Plan.crew + Plan.late + i + 1, kind = t.kind, cruise = true, budget = budget, wallet = budget, mood = Base, arrive = BoatNumbers.From + i * BoatNumbers.Gap, stay = R(NightNumbers.StayMin, NightNumbers.StayMax), thirst = R(8, 30) });
            }
            coming.Sort((a, b) => a.arrive.CompareTo(b.arrive));
        }
        /// Eski tanıdıkların da kendi zarı vardır. İlk onlar gelir, parası bitmeyen kapanışa kadar kalır.
        void AddFriends(float pocket)
        {
            if (Plan.friends.Count == 0) return;
            var own = new Random(Plan.seed ^ 0x942); var t = NightNumbers.Of(GuestType.Local);
            for (int i = 0; i < Plan.friends.Count; i++)
            {
                var f = Plan.friends[i];
                int budget = (int)Math.Round((t.minBudget + own.NextDouble() * (t.maxBudget - t.minBudget)) * t.risk * pocket);
                coming.Add(new Guest { no = Plan.Total + Plan.crew + Plan.late + Plan.cruise + i + 1, kind = t.kind, old = f, budget = budget, wallet = budget, mood = Base, arrive = 2 + i * 1.5f, stay = float.MaxValue, thirst = f.hasan ? float.MaxValue : 8 + (float)own.NextDouble() * 22 });
            }
            coming.Sort((a, b) => a.arrive.CompareTo(b.arrive));
        }
        Guest Late(Random own, int no, float pocket, float arrive)
        {
            var t = NightNumbers.Of(GuestType.NightShift);
            int budget = (int)Math.Round((t.minBudget + own.NextDouble() * (t.maxBudget - t.minBudget)) * t.risk * pocket);
            return new Guest { no = no, kind = t.kind, budget = budget, wallet = budget, mood = Base, arrive = arrive, stay = float.MaxValue, thirst = NightNumbers.WalkTime + (float)own.NextDouble() * 4 };
        }
        Random sailors; bool treated;
        /// Çıkmadan önce biri hepsine birer içki ısmarlar.
        void Treat()
        {
            if (Plan.crew <= 0 || treated || !Plan.bar || Time < NightNumbers.CrewLeaves(Plan.tier) - NightNumbers.CrewRound) return;
            treated = true;
            var crew = Inside.FindAll(g => g.crew && !Kept(g));
            if (crew.Count > 1) foreach (var g in crew) ServeDrink(g, DrinkPay(sailors));
        }
        int DrinkPay(Random dice) => (int)Math.Round((NightNumbers.DrinkMin + dice.NextDouble() * (NightNumbers.DrinkMax - NightNumbers.DrinkMin)) * NightNumbers.DrinkPrice(Plan.tier) * Plan.drinkTimes);
        /// Aynı masanın en çok yarısını doldururlar: dağılsınlar, başkasına da yer kalsın.
        static bool Spreads(Guest g, GameTable t) => !g.crew || t.players.FindAll(p => p.crew).Count < Math.Max(1, t.seats / 2);

        float Base => NightNumbers.MoodStart + Plan.FeltComfort * NightNumbers.ComfortPerPoint;
        GuestRow Pick()
        {
            float all = 0; foreach (var t in NightNumbers.Types) all += Share(t); bool none = all <= 0; if (none) foreach (var t in NightNumbers.Types) all += NightNumbers.Share(t, Plan.tier);
            double p = dice.NextDouble() * all; foreach (var t in NightNumbers.Types) { p -= none ? NightNumbers.Share(t, Plan.tier) : Share(t); if (p < 0) return t; } return NightNumbers.Types[0];
        }
        float Share(GuestRow t) => NightNumbers.Share(t, Plan.tier) * (Plan.pull != null && Plan.pull.TryGetValue(t.kind, out var k) ? k : 1);

        public void Run(float dt) { if (closed) return; debt += dt; while (debt >= Step - .0001f && Time < Tuning.NightLength) { debt -= Step; Next(); } }

        void Next()
        {
            Time += Step; LetIn();
            foreach (var g in Inside.ToArray()) if (g.why == Leave.None) Live(g);
            LookAround();
            TakeAir();
            Treat();
            foreach (var t in Plan.tables) t.CountSeats();
        }

        // ---------- bekleyeni oyalayanlar (#995) ----------
        /// Kendi zarı vardır, gecenin öbür zarlarını değiştirmez.
        Random idle; int pastimeVisits;
        public int PastimeVisits => pastimeVisits;
        static void StopPastime(Guest g) { g.pastime?.users.Remove(g); g.pastime = null; }
        /// Yer bekleyeni boş bir oyuna ya da banka yerleştirir. Sabrının azalma hızı döner: oyalanan ne kadar eşya olursa olsun aynı hızda bekler.
        float PassTime(Guest g)
        {
            if (g.pastime is { open: false }) StopPastime(g);
            if (g.pastime == null && !g.atBar && Plan.pastimes.Count > 0 && !g.Patient && g.kind != GuestType.Whale) StartPastime(g);
            return g.pastime == null ? 1 : Pastimes.PatienceRate;
        }
        /// Önce tek başına oynayanın yanı, sonra boş oyun, en son bank.
        void StartPastime(Guest g)
        {
            static int Rank(PlacedPastime p) => !Pastimes.IsGame(p.type) ? 0 : p.users.Count == 0 ? 1 : 2;
            int best = -1, n = 0; PlacedPastime pick = null;
            idle ??= new Random(Plan.seed ^ 0x995);
            foreach (var p in Plan.pastimes)
            {
                if (!p.HasPlace || p.vip && !g.vip || Rank(p) < best) continue;
                if (Rank(p) > best) { best = Rank(p); n = 0; }
                if (idle.Next(++n) == 0) pick = p;
            }
            if (pick == null) return;
            g.pastime = pick; pick.users.Add(g); pick.visits++; pastimeVisits++;
        }

        // ---------- süsler (#914) ----------
        /// Kendi zarı vardır: süs, gecenin öbür zarlarını değiştirmez.
        Random taste; int enjoyed;
        public int DecorVisits => enjoyed;
        /// Deneme menüsü: süslerin sırası hemen gelsin.
        internal void HurryDecor() { foreach (var d in Plan.decor) d.next = Time - NightNumbers.DecorPatience; }
        void LookAround()
        {
            if (Plan.decor.Count == 0) return;
            float Gap() => NightNumbers.DecorFrom + (float)taste.NextDouble() * (NightNumbers.DecorTo - NightNumbers.DecorFrom);
            if (taste == null) { taste = new Random(Plan.seed ^ 0x914); foreach (var d in Plan.decor) d.next = Gap(); }
            foreach (var d in Plan.decor)
            {
                if (enjoyed >= NightNumbers.DecorVisits) return;
                if (!d.open || d.visits >= NightNumbers.VisitsPerDecor || Time < d.next) continue;
                var who = Inside.FindAll(g => g.table == null && g.pastime == null && !g.atBar && g.waited >= NightNumbers.DecorIdle && g.waited <= NightNumbers.Patience - NightNumbers.DecorSpare && Fancies(g, d));
                if (who.Count == 0 && Time >= d.next + NightNumbers.DecorPatience) who = Inside.FindAll(g => g.table is { vip: false } && g.hands > 0 && g.stay >= NightNumbers.DecorStay && Fancies(g, d));
                if (who.Count == 0) continue;
                var guest = who[taste.Next(who.Count)];
                (guest.decor, guest.decorMood) = (d.type, ItemStats.EnjoyMood(d.type));
                guest.mood = Math.Min(100, guest.mood + guest.decorMood);
                d.visits++; enjoyed++; d.next = Time + Gap();
                Enjoyed?.Invoke(guest, d.id);
            }
        }
        /// Gecede bir kez uğrar. Gürültüden kaçan müziğe, köşesini seven hiçbirine gitmez.
        bool Fancies(Guest g, PlacedDecor d) => g.decor == null && !g.crew && g.why == Leave.None && !Kept(g) && g.kind != GuestType.Whale && (!d.vip || g.vip)
            && g.nature?.habit != Habit.Corner && !(g.nature?.fear == Fear.Noise && ItemStats.Plays(d.type));

        // ---------- teras (#1006) ----------
        /// Kendi zarı vardır, gecenin öbür zarlarını değiştirmez. Çıkan masasında oynuyor sayılır, süse uğrayan gibi: dışarıda geçen birkaç saniye hesaba girmez.
        Random breeze; float nextAir; int aired;
        public int AirVisits => aired;
        void TakeAir()
        {
            if (aired >= Plan.air) return;
            float Gap() => TerraceNumbers.From + (float)breeze.NextDouble() * (TerraceNumbers.To - TerraceNumbers.From);
            if (breeze == null) { breeze = new Random(Plan.seed ^ 0x1006); nextAir = Gap(); }
            if (Time >= nextAir && SendOut()) nextAir = Time + Gap();
        }
        /// Deneme menüsü: sırası gelmeden biri çıksın. false: çıkacak kimse yok.
        internal bool HurryAir() => aired < Plan.air && SendOut();
        /// Kaybedenlerden keyfi en düşük olan çıkar.
        bool SendOut()
        {
            Guest who = null;
            foreach (var g in Inside) if (NeedsAir(g) && (who == null || g.mood < who.mood)) who = g;
            if (who == null) return false;
            who.air = TerraceNumbers.Mood;
            who.mood = Math.Min(100, who.mood + who.air);
            aired++;
            Aired?.Invoke(who);
            return true;
        }
        /// Gecede bir kez çıkar. VIP masasındakiler, balina, tayfa ve hileci çıkmaz.
        bool NeedsAir(Guest g) => g.air == 0 && g.why == Leave.None && !g.vip && !g.crew && g.kind is not (GuestType.Whale or GuestType.Cheat) && g.table is { vip: false } && g.hands > 0 && g.walk <= 0 && !Kept(g)
            && g.stay >= TerraceNumbers.Stay && -g.Net >= g.budget * TerraceNumbers.LostShare;

        void LetIn() { while (coming.Count > 0 && coming[0].arrive <= Time) { var g = coming[0]; coming.RemoveAt(0); g.nature ??= GuestMind.Born(g, Plan); Guests.Add(g); Inside.Add(g); Arrived?.Invoke(g); Dine(g); } }

        void Live(Guest g)
        {
            if (Kept(g)) return;
            if (g.crew && Time >= NightNumbers.CrewLeaves(Plan.tier)) { Go(g, Leave.Closing); return; }
            if (Plan.bar && (g.thirst -= Step / Plan.drinkInterval) <= 0) { g.thirst = 25 + (float)dice.NextDouble() * 20; if (g.kind == GuestType.NightShift) g.thirst = float.MaxValue; int pay = DrinkPay(dice); if (g.table is { vip: true }) pay += (int)Math.Round(pay * Plan.cigars); if (OrderDrink?.Invoke(g, pay) != true) ServeDrink(g, pay); }
            if (g.old is { hasan: true }) return;
            if (g.table is { open: false }) Stand(g);
            if (g.table == null)
            {
                if (Choose(g) is { } t) { StopPastime(g); g.atBar = false; g.table = t; t.players.Add(g); g.waited = 0; g.next = NightNumbers.WalkTime - (g.hands == 0 ? Plan.doorSaves : 0); g.bet = Bet(g, t); Seated?.Invoke(g); return; }
                float pass = PassTime(g);
                FromBar(g);
                if (g.why == Leave.None && (g.waited += Step * pass) > NightNumbers.Patience && !g.Patient) Go(g, g.hands > 0 || Plan.show ? Leave.Done : Leave.NoSeat);
                return;
            }
            if (g.walk > 0) { g.walk -= Step; return; }
            if ((g.next -= Step) <= 0 && Ready(g.table)) { Hand(g, g.table); if (g.why != Leave.None) return; }
            if ((g.stay -= Step / (g.table.stay * Plan.foodStay * GuestMind.Stay(g, Plan))) <= 0 && g.plateBy <= Time && !Hungry(g)) Go(g, Leave.Done);
        }

        /// Boş yeri olan masalardan biri; payı hoşgörüsünü aşan masa daha az, sevdiği oyun ve yol üstündeki masa daha çok seçilir. Sevdiği oyunu gizli köşede de arar (#934). VIP masasına yalnız zengin müşteri oturur; orada yer varken başka masaya bakmaz. Balina yalnız beğendiği VIP masasına oturur.
        GameTable Choose(Guest g)
        {
            // Kuraldan kalkan önce başka bir masa arar.
            var avoid = g.avoidOnce;
            g.avoidOnce = null;
            bool own = g.vip && Plan.tables.Exists(t => t != avoid && t.vip && t.HasSeat);
            double W(GameTable t) => t != avoid && t.HasSeat && Spreads(g, t) && (g.kind == GuestType.Whale ? Whales.Likes(t, g) : t.vip ? g.vip : !own) ? (g.Type.Likes(t.type) ? NightNumbers.LikedWeight * Math.Max(1, t.sight) : t.sight) * GuestMind.Pull(g, t) / (1 + Math.Max(0, t.Felt * 100 - g.Type.tolerance)) : 0; double all = 0; foreach (var t in Plan.tables) all += W(t); if (all <= 0) return null; double p = dice.NextDouble() * all; GameTable last = null;
            foreach (var t in Plan.tables) { double w = W(t); if (w <= 0) continue; last = t; if ((p -= w) < 0) break; } return last;
        }
        static int Bet(Guest g, GameTable t) => Math.Max(2, (int)Math.Round(g.budget * HouseEdge.Of(t.type).stake * (g.crew ? NightNumbers.CrewStake : 1)));

        /// Sıradaki el şimdi oynanabilir mi? Çekilişli oyunda yalnız saat o dakikaya gelince.
        bool Ready(GameTable t) => GamePacks.Of(t.type) is { DrawMinutes: > 0 } pack ? Draws(pack.DrawMinutes) : t.ReadyAt(Time);
        /// Ekrandaki saat bu adımda çekiliş dakikasına geldi mi (Game.Minutes)?
        bool Draws(int minutes)
        {
            float every = Tuning.NightLength * minutes / Tuning.MinutesOpen(Plan.tier);
            return (int)(Time / every + .001f) > (int)((Time - Step) / every + .001f);
        }
        /// Oyalanacak eşya bulamayan bekleyen bara oturur, çekilişe oradan katılır. Sırası ve sabrı değişmez. Balina kendi masasını bekler, hileci masada çalar.
        void FromBar(Guest g)
        {
            if (!Plan.bar || g.pastime != null || g.kind is GuestType.Whale or GuestType.Cheat) return;
            barGames ??= Plan.tables.FindAll(t => GamePacks.Of(t.type)?.FromBar == true);
            if (barGames.Count == 0 || barGames.Find(t => t.open && (!t.vip || g.vip)) is not { } game) return;
            if (!g.atBar) g.atBar = Inside.FindAll(o => o.atBar).Count < Plan.stools;
            if (!g.atBar || g.waited < NightNumbers.WalkTime || !Ready(game)) return;
            g.bet = Bet(g, game);
            Hand(g, game);
        }
        List<GameTable> barGames;

        void Hand(Guest g, GameTable t)
        {
            var game = HouseEdge.Of(t.type);
            bool shared = GamePacks.Of(t.type) is { SharedRoll: true } or { SharedRace: true };
            g.next = shared || GamePacks.Of(t.type)?.DrawMinutes > 0 ? 0 : game.pace * (.8f + (float)dice.NextDouble() * .4f) / t.Speed;
            int bet = Math.Min(BetMultiplier == 1 ? g.bet : Math.Max(1, (int)Math.Round(g.bet * BetMultiplier)), g.wallet), gain = t.Hand(bet, dice, shared ? Time : null);
            if (gain < 0 && Till != null && -gain > Till()) { t.Cancel(bet, gain); if (Owe?.Invoke(g, -gain) == true) { g.hands++; return; } Unpaid++; g.mood = NightNumbers.MoodNotPaid; NotPaid?.Invoke(g, -gain); Go(g, Leave.NotPaid); return; }
            g.lastGame = t.type;
            TrustSum += g.Type.tolerance - t.Felt * 100;
            g.wallet -= gain; g.hands++; Take += gain; if (HouseEdge.Big(t.type, bet, gain)) { BigWins++; Champagne(g, t); } g.edgeMood = NightNumbers.EdgeMood(g.Type, t.Felt); t.edgeMood += g.edgeMood;
            if (NightNumbers.BuysRound(Plan.tier, bet, -gain) && g.kind != GuestType.Cheat) BuyRound(g, -gain);
            float want = Math.Clamp(Base + t.near + g.edgeMood + (g.Type.Likes(t.type) ? NightNumbers.LikedMood : 0) + g.decorMood + g.treat + g.air, 0, 100); g.mood += (want - g.mood) * .35f; Played?.Invoke(g, t, gain);
            if (g.why != Leave.None) return; if (g.wallet < 2) Go(g, Leave.Broke); else if (g.mood < NightNumbers.MoodLeave) Go(g, Leave.Angry);
        }

        /// Büyük kazançta masaya şampanya çıktı: kazanan ve masa (#1003).
        public event Action<Guest, GameTable> Toasted;
        /// Gece içinde güven düşünce masadan kalkan ya da salondan ayrılan müşteri (#1288).
        public event Action<Guest> Distrusted;
        public int DistrustReacted { get; private set; }

        /// Güven düşünce masadaki müşterilerden birkaçı keyifsizce kalkar ya da salonu terk eder.
        internal int ReactToTrustDrop(float drop, bool lowTrust)
        {
            if (closed || drop < NightNumbers.TrustDropMin) return 0;
            var seated = new List<Guest>();
            foreach (var g in Inside)
                if (g.table != null && g.why == Leave.None && !Kept(g) && g.old == null
                    && g.kind is not (GuestType.Cheat or GuestType.Undercover or GuestType.Whale))
                    seated.Add(g);
            if (seated.Count == 0) return 0;
            int want = Math.Min(seated.Count, Math.Clamp((int)Math.Ceiling(drop / 4f), 1, NightNumbers.TrustDropLeaveMax));
            float hit = Math.Min(24f, NightNumbers.TrustDropMoodHit + drop);
            int count = 0;
            for (int i = seated.Count - 1; i >= 0 && count < want; i--)
            {
                var g = seated[i];
                g.mood = Math.Max(0, g.mood - hit);
                if (lowTrust || g.mood < NightNumbers.MoodLeave || DistrustReacted % 2 == 1)
                    Go(g, Leave.Angry);
                else
                {
                    g.avoidOnce = g.table;
                    Stand(g);
                }
                DistrustReacted++;
                count++;
                Distrusted?.Invoke(g);
            }
            return count;
        }
        float toastFrom;
        void Champagne(Guest g, GameTable t)
        {
            if (!Plan.champagne || Time < toastFrom) return;
            toastFrom = Time + Service.ToastRest;
            foreach (var p in t.players)
            {
                if (p.treat > 0) continue;
                p.treat = Service.ToastMood;
                p.mood = Math.Min(100, p.mood + Service.ToastMood);
            }
            Toasted?.Invoke(g, t);
        }

        internal bool RuleRaised { get; private set; }
        internal void GiveBackRaise() => RuleRaised = false;

        internal (float setting, float edge, int count)? PreviewRaise(GameTable t)
        {
            float current = t.raisedSetting ?? t.setting;
            if (HouseEdge.NextRule(t.type, current) is not float next) return null;
            // İndirimi ve gece içinde eklenen payı koru.
            float edge = next * Plan.edgeTimes + (t.edge - current * Plan.edgeTimes);
            float before = t.Felt, after = HouseEdge.Felt(t.type, edge);
            int count = 0;
            foreach (var g in t.players) if (NewlyUpset(g, before, after)) count++;
            return (next, edge, count);
        }

        static bool NewlyUpset(Guest g, float before, float after) => !g.Type.Minds(before) && g.Type.Minds(after);

        internal void RaiseRule(GameTable t, float setting, float edge)
        {
            RuleRaised = true;
            float before = t.Felt;
            // Eski ellerin payı değişmez.
            t.previousEdgeCorrection += (t.edge - edge) * t.hands;
            t.raisedSetting = setting;
            t.edge = edge;
            float after = t.Felt;
            var own = new Random(Plan.seed ^ 0x843);
            foreach (var g in t.players.ToArray())
                if (NewlyUpset(g, before, after) && own.NextDouble() < RaiseNumbers.StandChance)
                {
                    g.avoidOnce = t;
                    Stand(g);
                }
        }

        static void Stand(Guest g) { StopPastime(g); g.table?.players.Remove(g); g.table = null; g.atBar = false; }
        /// Kasadaki sıra. Balina sıraya girmez, parası ayağına gelir.
        public PayLine Line { get; }
        int cashedOut; // parasıyla kalkan makine oyuncuları
        void Go(Guest g, Leave why)
        {
            Stand(g); g.why = why;
            if (why == Leave.NoSeat) g.mood = NightNumbers.MoodNoSeat;
            if (why == Leave.Done && g.hands > 0 && g.wallet > 0 && g.kind != GuestType.Whale)
            {
                g.paidAtMachine = Plan.machineCash > 0 && g.lastGame != null && Renovation.IsMachine(g.lastGame) && cashedOut++ % Plan.machineCash == 0;
                if (!g.paidAtMachine) g.lineShare = Line.Join(Time);
                g.paid = Line.Mood(g.lineShare);
                g.mood = Math.Min(100, g.mood + g.paid);
            }
            Inside.Remove(g); Left?.Invoke(g);
        }

        /// Olaylar için: gece ortasında peş peşe giren müşteriler, ilki hemen. Kendi zarları vardır: gelecek olanları değiştirmez.
        public List<Guest> Bring(GuestType kind, int count, bool vip = false, float gap = .5f)
        {
            var list = new List<Guest>(); if (closed) return list; var own = new Random(Plan.seed ^ 0x336 ^ brought * 7919); var t = NightNumbers.Of(kind); float pocket = NightNumbers.Pocket(Plan.tier, Plan.trust) * (kind == GuestType.Whale ? WhaleNumbers.Pocket : vip ? NightNumbers.VipPocket : 1); float R(float a, float b) => a + (float)own.NextDouble() * (b - a);
            for (int i = 0; i < count; i++)
            {
                int budget = (int)Math.Round(R(t.minBudget, t.maxBudget) * t.risk * pocket); var g = new Guest { no = Plan.Total + Plan.Groups + ++brought, kind = kind, vip = vip, budget = budget, wallet = budget, mood = Base, arrive = Time + i * gap, stay = R(NightNumbers.StayMin, NightNumbers.StayMax), thirst = R(8, 30) };
                int at = coming.FindIndex(x => x.arrive > g.arrive); coming.Insert(at < 0 ? coming.Count : at, g); list.Add(g);
            }
            LetIn(); return list;
        }
        /// Deneme menüsü: bu tipten geleceklerin hepsi şimdi girsin.
        internal void Hurry(GuestType kind)
        {
            float at = Time;
            foreach (var g in coming) if (g.kind == kind && g.arrive > at) { g.arrive = at; at += NightNumbers.LateGap; }
            coming.Sort((a, b) => a.arrive.CompareTo(b.arrive));
        }
        /// Olaylar için: müşteri bu kadar saniye bekler; yer aramaz, oynamaz, gitmez.
        public void Keep(Guest g, float seconds) => g.kept = Time + seconds;
        public bool Kept(Guest g) => g.kept > Time;
        /// Yer bekleyenin sabrının ne kadarı bitti (0-1)? Oynayanda ve bekletilende 0.
        public float Used(Guest g) => g.table != null || g.why != Leave.None || Kept(g) ? 0 : Math.Clamp(g.waited / NightNumbers.Patience, 0, 1);

        /// Olaylar için: fedai kapıya kadar götürdü, polis aldı...
        public void SendAway(Guest g, Leave why = Leave.SentAway) { if (g.why == Leave.None && Inside.Contains(g)) Go(g, why); }
        /// Kapanış: içeride kalan herkes gider.
        public void Close() { if (closed) return; closed = true; foreach (var g in Inside.ToArray()) Go(g, Leave.Closing); }
    }
}
