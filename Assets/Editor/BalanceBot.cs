using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEngine;

namespace Casino.EditorTools
{
    /// Bir oyuncu tipi: ne kadar para ayırır, hangi masayı kurar, kartta neyi seçer, geceye ne kadar dikkat eder.
    public class BotStyle
    {
        public string key, name;
        /// Alışverişten sonra kasada kalması istenen para: kaç gecelik gider ve kaç müşterinin cebi (büyük kazanç ödenebilsin).
        public float reserveNights, bank;
        /// Kendini bu kadar gecede çıkarmayan alışveriş yapılmaz.
        public float payback;
        /// Seçtiği kasa payının üstü. Uygun kural yoksa en düşüğü.
        public float edge;
        /// Gece çıkan ikona ve devriyeye yetişme ihtimali.
        public float attention;
        /// Kartta aradığı huylar, en sevdiğinden başlayarak. Boşsa kartı okumadan seçer.
        public Trait[] traits = Array.Empty<Trait>();
        /// Kart için kasasının en çok bu kadarını verir.
        public float cardShare = .5f;
        public int guards; public bool technician, cleaner, repairs, loans, shark, random;
        /// Büyük bir alışverişin eksiğini bankadan tamamlar: limitin en çok bu kadarı.
        public float invest;
        /// Taşındıktan sonra kasada kalması gereken para (mekân fiyatının payı).
        public float moveSpare;
        /// Isı bunu geçince polise karşı oda ve ön yüz alır.
        public float heatWorry = 101;
        public int fund;
        /// Kumarhanede VIP masasını balinanın oturacağı kasa payıyla kurar.
        public bool whales;
        /// Isı bunu geçince kapıları erken kapatır ("Close early", #432).
        public float closeHeat = 101;
        /// Isı baskın getirecek kadar yüksekse kasada kurtuluş parası tutar.
        public bool raidMoney;
        /// Bu kadar masa çalışana kadar yalnız bir gecelik gideri yedekte tutar: tek masayla bekleyen oyun yerinde sayar (#500).
        public int firstTables;
        /// Kumarhanede biriken parayla ünlü şarkıcı tutar (#427): ücreti boştaki paranın en çok bu kadarı olabilir. 0: hiç tutmaz.
        public float star;
        /// Boşta duran parayla salonu genişletir (#449) ve kalan odaları açar (#421).
        public bool grows;
    }

    /// Tek oyunun gecelik eğri noktası (#1288).
    public readonly struct NightPoint
    {
        public readonly int night, tier, cash;
        public readonly float reputation, heat, trust;
        public NightPoint(int night, int tier, int cash, float reputation, float heat, float trust) =>
            (this.night, this.tier, this.cash, this.reputation, this.heat, this.trust) = (night, tier, cash, reputation, heat, trust);
    }

    /// Tek oyunun sonucu.
    public class BotResult
    {
        public readonly List<NightPoint> curve = new();
        public int seed, nights, raids, cash, best; public string ending;
        /// Mekâna girilen gece, 0: girilmedi. Sıra basamaktır.
        public int[] entered = new int[4];
        /// Basamak başına gece sayısı ve toplam gece kârı.
        public int[] at = new int[4], profit = new int[4];
        /// Basamak başına toplam müşteri ve gece sonundaki Appeal toplamı.
        public int[] guests = new int[4];
        public float[] appeal = new float[4];
        /// "basamak/olay" başına salonda çıkan simge sayısı.
        public Dictionary<string, int> icons = new();
        public float reputation, heat, trust;
        /// "basamak/oyun" başına kasanın kazancı, masa-gece sayısı ve masaya yatırılan para.
        public Dictionary<string, (long take, int nights, long price)> games = new();
        /// Sahnede sanatçının olduğu gece, gelen balina ve balinaların kasaya bıraktığı (kazandılarsa eksi).
        public int shows, whales, whaleTake;
        /// Şehrin bir numarası olduğu gece, 0: olamadı.
        public int king;
        /// Erken kapatılan gece, ünlü şarkıcılı gece ve onların bilet geliri, salonun genişletildiği gece (0: hiç).
        public int early, stars, tickets, wider;
        /// Oyun bittiğinde bitmiş hedefler.
        public List<string> goals = new();
        /// Gala gecesi, gala giriş geliri, toplam geç hedef adımı, son 15 gecedeki geç hedef/gala sayıları ve son 15 gecede geç hedef açılıp açılmadığı.
        public int galas, galaCover, lateSteps, lateLast15, galasLast15;
        public bool lateActive;
        /// Alınan parsel ve oda basamakları, "basamak/ad" başına alındığı gece (#696).
        public Dictionary<string, int> grown = new();
        /// Afiş asılan geceler ve gece hamleleri, ad başına kaç kez.
        public Dictionary<string, int> played = new();
        /// Her gecenin sonunda sıradaki mekân için eksik olan şart, "basamak/şart" başına gece sayısı ve son gecedeki eksikler (#746, 1. mekân #1131). "Spare": şartlar tamam, masa ve rüşvet payı yok.
        public Dictionary<string, int> waits = new();
        public string lastWait = "";
        /// İtibarı sebep sebep değiştiren toplam, "basamak/sebep".
        public Dictionary<string, float> fame = new();
        /// Müşteri güvenini sebep sebep değiştiren toplam, "basamak/sebep" (#1010).
        public Dictionary<string, float> faith = new();
        /// Gemi gecelerinin ve olağan salon gecelerinin kârı, basamak başına (#844).
        /// Araba çekilişi (#987): hangi araba, tuttu mu, kaç gece salonda durdu, rapora göre ne getirdi.
        public (RaffleCar car, bool hit) car; public int carNights, carTook;
        /// Arabanın çektiği hırsızların beklenen zararı (#1235): eklenen soygun şansı, engellenmeme payı ve götürülecek para.
        public float carLost;
        public int packed, unpacked;
        /// Bu turda paketle gelen eşya ve oyunlar, "basamak/ad" başına ilk alındığı gece (#1010).
        public Dictionary<string, int> bought = new();
        public bool Finished => ending == Game.NightsDone;
        public int Profit => profit.Sum();
    }

    /// Bir oyunu baştan sona kendisi oynar (#343). Ekran yoktur ama oyun gerçektir: bütün sistemler çalışır, bot yalnız oyuncunun yapabildiklerini yapar.
    /// Mekân, oda, oyun, eşya ve kart listesi oyunun tablolarından okunur; yenisi gelince bot onu da görür.
    public class BotPlayer
    {
        public static readonly BotStyle[] Styles =
        {
            new() { key = "careful", name = "Temkinli", reserveNights = 1.5f, bank = 1, payback = 25, edge = .085f, attention = .95f, traits = new[] { Trait.Fair, Trait.Careful, Trait.Generous }, cardShare = .15f, guards = 2, technician = true, cleaner = true, repairs = true, moveSpare = .25f, loans = true, invest = .5f, firstTables = 4, heatWorry = 20, fund = 1, whales = true, raidMoney = true, closeHeat = 60, star = .75f, grows = true },
            new() { key = "nodebt", name = "Borçsuz temkinli", reserveNights = 1.5f, bank = 1, payback = 25, edge = .085f, attention = .95f, traits = new[] { Trait.Fair, Trait.Careful, Trait.Generous }, cardShare = .15f, guards = 2, technician = true, cleaner = true, repairs = true, moveSpare = .25f, loans = false, invest = 0, firstTables = 4, heatWorry = 20, fund = 1, whales = true, raidMoney = true, closeHeat = 60, star = .75f, grows = true },
            new() { key = "balanced", name = "Dengeli", reserveNights = 1, bank = .8f, payback = 25, invest = .5f, edge = .085f, attention = .85f, traits = new[] { Trait.Fair, Trait.Generous, Trait.Careful, Trait.Bold }, cardShare = .15f, guards = 1, technician = true, cleaner = true, repairs = true, loans = true, moveSpare = .25f, firstTables = 4, heatWorry = 35, fund = 1, whales = true, raidMoney = true, closeHeat = 62, star = .85f, grows = true },
            new() { key = "greedy", name = "Açgözlü", reserveNights = .5f, bank = .5f, payback = 30, invest = 1, edge = .17f, attention = .8f, traits = new[] { Trait.Greedy, Trait.Bold }, cardShare = .5f, repairs = true, loans = true, moveSpare = .1f, star = .8f, grows = true },
            new() { key = "careless", name = "Dikkatsiz", payback = 1000, edge = 1, attention = .3f, cardShare = 1, loans = true, shark = true, random = true },
        };
        public static BotStyle Style(string key) => Array.Find(Styles, s => s.key == key);

        /// Botun oynamayacağı yeni sistemler: "parcels", "steps", "posters", "moves"; paketle gelen oyunlar için "games" (#1131); tek hamle için "round", "raise", "quiet". Hepsi kapalıyken bot #688 ölçümündeki gibi oynar.
        public static readonly HashSet<string> Off = new();
        /// Evin tarzı hep bu olur ("high", "full", "back"); null: huyuna göre seçer.
        public static string Way;
        /// 2. mekândan sonra kasada kaç kasiyer dursun (#850)? 0: bot kasiyer tutmaz.
        public static int Tellers;
        /// Araba çekilişinde hep bu seçilir ("city", "classic", "sport", "no"); null: huyuna göre seçer (#987).
        public static string Car;
        /// Doluysa kumarhanede her üç gecede bir aynı akşam mutfaklı ve mutfaksız, aynı tohumla oynanır (#1005).
        public static List<(int with, int without, int food, int meals, int hands, int handsWithout)> Meals;
        /// Kulübün masa kartında hep bu seçilir ("lease", "no"); null: huyuna göre seçer (#938).
        public static string Club;
        /// Doluysa 2. mekândan sonra her üç gecede bir, her uygun masa için sorulur: o gece kirada olsaydı ev ne kaybederdi (#938)?
        public static List<(int tier, string type, int with, int without)> Leases;
        /// Doluysa 2. mekândan sonra her üç gecede bir sorulur: o gece gemi gelseydi, 3'ten 5'e her sayı için, ev ne kazanırdı (#940)?
        public static List<(int tier, int guests, int with, int without)> Cruises;
        /// Taşınmadan önce salondaki her şeyi kutuya koyar, yeni mekânda sığanı geri çıkarır: bedava taşımanın etkisi böyle ölçülür (#985).
        public static bool Packs;
        /// Doluysa her on gecede bir, dükkândaki her yeni eşya için sorulur: o gece salonda olsaydı ev ne kazanırdı (#1010)?
        public static List<(int tier, string type, int price, float with, float without)> Worths;
        /// Worths ile dolar: salonda ve VIP odada tek masanın yerine sırayla her oyun konsaydı, maaşı ve elektriği düşünce gecede ne getirirdi (#1010)?
        public static List<(int tier, bool vip, string type, int price, float gain)> Tables;
        /// Oyunun zorluğu.
        public Level level = Level.Harbor;

        const float Dt = NightSim.Step;
        readonly BotStyle style; readonly int seed, last; readonly System.Random mind;
        /// Doluysa onlyAt numaralı mekânda yalnız bu krupiyeli oyunu alır: "hep barbut" denemesi.
        readonly string only;
        public int onlyAt = 1;
        Game g; Staff staff; Tycoon.Events events; Costs costs; CityMap map;
        readonly BotResult result = new();
        public Game Game => g;
        /// Doluysa her gecenin defteri buraya yazılır: bot neden böyle yaptı?
        public System.Text.StringBuilder diary;
        /// Test ve deneme: oyun kurulunca bir kere çağrılır, bot oradan sürdürür.
        public Action<Game> begin;

        public BotPlayer(BotStyle style, int seed, int nights = Tuning.Nights, string only = null)
        {
            (this.style, this.seed, last, this.only) = (style, seed, nights, only);
            mind = new System.Random(seed * 7919 + style.key.Length);
        }

        /// Oyunu oynar. Oyuncunun kaydına ve ayarlarına dokunmaz: kayıt bağlanmaz, zar ve bekletme bayrağı eski hâline döner.
        public BotResult Play()
        {
            var random = UnityEngine.Random.state; bool hold = Sim.Hold;
            UnityEngine.Random.InitState(seed);
            try
            {
                g = Game.Open(Game.FindSystems());
                g.NewGame(seed, level);
                (staff, events, costs, map) = (g.Find<Staff>(), g.Find<Tycoon.Events>(), g.Find<Costs>(), g.Find<CityMap>());
                result.seed = seed;
                g.Changed += (stat, by, why) => { if (g.Venue == null || stat is not (Stat.Reputation or Stat.Trust)) return; var into = stat == Stat.Trust ? result.faith : result.fame; string key = $"{Tier}/{why ?? "-"}"; into[key] = into.GetValueOrDefault(key) + by; };
                if (!map.Buy(VenueDefs.Of(1))) throw new InvalidOperationException("ilk mekân alınamadı");
                result.entered[1] = 1;
                begin?.Invoke(g);
                while (g.Phase != Phase.Over && g.Night <= last)
                {
                    dayTime.Start(); Day(); dayTime.Stop();
                    if (g.Phase == Phase.Over) break;
                    nightTime.Start(); bool open = Night(); nightTime.Stop();
                    if (!open) break;
                    if (g.Night >= last && last < Tuning.Nights) break;
                    g.NextDay();
                }
                result.nights = g.Night; result.ending = g.Ending ?? "-"; result.cash = g.Cash; result.raids = g.CountOf(Police.Counter);
                foreach (var goal in Tycoon.Goals.All) if (g.Find<Goals>().IsDone(goal.key)) result.goals.Add(goal.key);
                result.lateSteps = g.Find<LateGoals>()?.Step ?? 0;
                (result.reputation, result.heat, result.trust) = (g.Get(Stat.Reputation), g.Get(Stat.Heat), g.Get(Stat.Trust));
                return result;
            }
            finally { Game.Close(); Sim.Hold = hold; UnityEngine.Random.state = random; }
        }

        /// Oyunu doğrudan bu mekânda, masalarını kuracak parayla başlatır. İtibarı ve güveni oraya kendisi gelen botunki kadardır.
        public BotPlayer StartAt(int tier)
        {
            onlyAt = tier;
            if (tier > 1) begin = g =>
            {
                g.Add(Stat.Cash, 100000, "Bot");
                if (g.Find<Moving>().Jump(tier) is { } why) throw new InvalidOperationException(why);
                g.Set(Stat.Cash, tier == 2 ? 6000 : 20000, "Bot"); g.Set(Stat.Reputation, tier == 2 ? 48 : 68, "Bot"); g.Set(Stat.Trust, tier == 2 ? 60 : 80, "Bot");
                foreach (var v in g.Core.past.ToArray()) g.Find<OldVenues>().Sell(v);
                g.Set(Stat.Cash, tier == 2 ? 6000 : 20000, "Bot");
            };
            return this;
        }

        bool Chance(float p) => mind.NextDouble() < p;
        LayoutData Hall => g.Venue.hall;
        int Tier => g.Venue.tier;
        int Left => Tuning.Nights - g.Night + 1;

        // ---------- kartlar ----------
        void Cards()
        {
            for (int i = 0; events.Card is { } card && i < 50; i++)
            {
                if (card.result == null && !card.stuck) events.Pick(Choose(card).key);
                if (events.Card == card && (card.result != null || card.stuck)) events.Continue();
            }
            if (events.Card != null) throw new InvalidOperationException($"kart kapanmadı: {events.Card.what.Id}");
        }

        Choice Choose(OpenCard card)
        {
            var open = card.choices.FindAll(c => c.why == null);
            if (Way != null && card.what is WayEvent) return open.Find(c => c.key == Way);
            if (Car != null && card.what is CarEvent && open.Find(c => c.key == Car) is { } car) return car;
            if (Club != null && card.what is ClubEvent && open.Find(c => c.key == Club) is { } club) return club;
            if (card.asking != null) return open[0]; // kim? Listenin başı; yalnız "Back" kaldıysa o
            if (style.random) return open[mind.Next(open.Count)];
            if (card.what is RaidEvent) return open.OrderBy(c => c.key == "backdoor" ? -1 : c.cost).First(); // önce bedava yol, sonra ucuzu
            // kasayı boşaltan seçenek ancak başka yol yoksa
            var fit = open.FindAll(c => c.cost <= Mathf.Max(0, g.Cash) * style.cardShare);
            if (fit.Count == 0) return open.OrderBy(c => c.cost).First();
            int Rank(Choice c) => CareerNumbers.Of(card.what.Id, c.key) is { } t && Array.IndexOf(style.traits, t) is var k and >= 0 ? k : 99;
            return fit.OrderBy(Rank).ThenBy(c => c.cost).First();
        }

        // ---------- gece ----------
        readonly HashSet<Live> seen = new(), counted = new();
        readonly List<float> patrols = new();
        float darkUntil;

        /// Ölçüm nerede vakit geçiriyor? Yalnız -diary yazar.
        public readonly System.Diagnostics.Stopwatch dayTime = new(), nightTime = new(), findTime = new();

        /// Aynı akşamın gemili ve gemisiz planı, ikisi de aynı tohumla. Oyuna dokunmaz.
        void MeasureCruises()
        {
            if (Cruises == null || Tier < BoatNumbers.MinTier || g.Night % 3 != 0) return;
            // masanın şansı turistlerin etkisini örter: kazanılan yerine bahislerin kasa payı toplanır, on tohumla
            int With(int n)
            {
                double sum = 0; const int seeds = 10;
                for (int i = 0; i < seeds; i++)
                {
                    var p = g.Find<NightShift>().Plan(); p.cruise = n; p.seed += i * 7919;
                    var sim = new NightSim(p) { Till = () => int.MaxValue };
                    sim.Run(Tuning.NightLength); sim.Close(); sum += p.tables.Sum(t => (double)t.bets * t.edge) + sim.Drinks + sim.Food;
                }
                return (int)Math.Round(sum / seeds);
            }
            int without = With(0);
            for (int n = BoatNumbers.Least; n <= BoatNumbers.Most; n++) Cruises.Add((Tier, n, With(n), without));
        }

        /// Bu akşamın beklenen kazancı: on tohumla oynanır, masanın şansı karışmasın diye kazanılan yerine bahislerin kasa payı toplanır (#1010).
        /// open: bu numaralı masa, ikinci krupiyesi ya da elektriği eksik olsa da açık sayılır.
        float Earned(int open = 0)
        {
            double sum = 0; const int seeds = 10;
            bool cash = Hall.items.Exists(d => d.type == "cashmachine" && g.OutOfUse(d) == null);
            for (int i = 0; i < seeds; i++)
            {
                var p = g.Find<NightShift>().Plan(); p.seed += i * 7919;
                if (open != 0) Open(p, open);
                var sim = new NightSim(p) { Till = () => int.MaxValue };
                // para çekme makinesi hesabın dışında, ClubMoney'de işler: aynı kural
                var dice = new System.Random(i); var withdrew = new HashSet<Guest>();
                if (cash) sim.Played += (who, _, _) =>
                {
                    if (who.why != Leave.None || who.wallet >= 2 || who.kind == GuestType.Whale || withdrew.Contains(who) || dice.NextDouble() >= ClubMoneyNumbers.WithdrawChance) return;
                    withdrew.Add(who);
                    who.wallet += Mathf.Clamp(Mathf.RoundToInt(who.budget * ClubMoneyNumbers.WithdrawShare), ClubMoneyNumbers.WithdrawMin, ClubMoneyNumbers.WithdrawMost);
                    sum += ClubMoneyNumbers.CashFee;
                };
                sim.Run(Tuning.NightLength); sim.Close();
                sum += p.tables.Sum(t => (double)t.bets * t.edge) + sim.Drinks + sim.Food;
                float full = Mathf.Clamp01(sim.Guests.Count / (11f - Tier));
                foreach (var type in ClubMoneyNumbers.Types)
                {
                    int count = 0, most = ItemStats.Of(type) is { most: > 0 } stat ? stat.most : ClubMoneyNumbers.Most;
                    foreach (var d in Hall.items)
                    {
                        if (d.type != type || g.OutOfUse(d) != null) continue;
                        if (++count >= most) break;
                    }
                    sum += count * ClubMoneyNumbers.Income(type) * full;
                }
            }
            return (float)(sum / seeds) - Service.FoodDue(g);
        }

        /// Kapalı masayı yalnız bu planda açar; salonun yeri ve gelecek müşteri NightShift.Plan'daki gibi yeniden sayılır.
        void Open(NightPlan p, int id)
        {
            var table = p.tables.Find(t => t.id == id);
            if (table == null || table.open) return;
            table.open = true;
            if (table.vip) p.vips = NightNumbers.Vips(g.Value(VipRoom.Guests), g.Get(Stat.Reputation), p.tables.Where(t => t.open && t.vip).Sum(t => t.seats));
            int seats = p.tables.Where(t => t.open && !t.vip).Sum(t => t.seats);
            p.capacity = NightNumbers.Capacity(seats);
            p.guests = NightNumbers.Demand(p.tier, g.Get(Stat.Reputation), g.Value(Mod.Appeal), g.Value(Mod.Demand), seats);
        }

        /// Salondaki (ya da VIP odadaki) ilk krupiyeli masanın yerine sırayla o mekânda satılan her oyun konur: yer ve gece aynı, yalnız oyun değişir (#1010). Salon eski hâline döner.
        void MeasureTables(bool vip)
        {
            int at = Hall.items.FindIndex(d => HouseEdge.NeedsDealer(d.type) && Runs(d) && Rooms.At(new Vector2(d.x, d.z)) == (vip ? RoomKind.Vip : RoomKind.Hall));
            if (at < 0) return;
            var old = Hall.items[at];
            try
            {
                Hall.items.RemoveAt(at);
                float without = Earned();
                foreach (var game in HouseEdge.Games)
                {
                    if (Catalog.Get(game.key) is not { } def || !OnSale(def) || RoomDefs.All.Any(r => r.only.Contains(game.key)) || vip && !HouseEdge.NeedsDealer(game.key)) continue;
                    var d = def.NewData(); (d.id, d.x, d.z, d.rot) = (old.id, old.x, old.z, old.rot);
                    Hall.items.Insert(at, d);
                    try { Tables.Add((Tier, vip, d.type, ItemStats.Price(d), Earned(d.id) - without - DealerWage(d.type) - ItemStats.Nightly(d))); }
                    finally { Hall.items.RemoveAt(at); }
                }
            }
            finally { Hall.items.Insert(at, old); }
        }

        /// Dükkândaki her yeni eşya ile ve eşyasız aynı akşam, aynı tohumlarla (#1010). Salon eski hâline döner.
        void MeasureWorths()
        {
            if (Worths == null || g.Night % 10 != 5) return;
            MeasureTables(false); MeasureTables(true);
            float without = Earned();
            foreach (var pack in ItemPacks.All)
            {
                if (Catalog.Get(pack.Key) is not { } def || HouseEdge.Of(pack.Key) != null || !OnSale(def) || RoomDefs.All.Any(r => r.only.Contains(pack.Key)) || Hall.items.Exists(i => i.type == pack.Key)) continue;
                var d = def.NewData();
                if (!Spot(d)) continue;
                d.id = Hall.nextId;
                Hall.items.Add(d);
                try { Worths.Add((Tier, d.type, ItemStats.Price(d), Earned() - ItemStats.Nightly(d), without)); }
                finally { Hall.items.Remove(d); }
            }
        }

        /// Mutfaklı ve mutfaksız aynı gece. Oyuna dokunmaz.
        void MeasureMeals()
        {
            if (Meals == null || Tier < 3 || g.Night % 3 != 0) return;
            var shift = g.Find<NightShift>();
            NightSim Played(int meals)
            {
                var p = shift.Plan(); p.meals = meals; p.dinner = meals > 0 && Restaurant.Open; if (meals == 0) p.foodStay = Service.Has(g, Service.Buffet) ? Service.FoodStay : 1;
                var sim = new NightSim(p) { Till = () => int.MaxValue }; sim.Run(Tuning.NightLength); sim.Close(); return sim;
            }
            var (a, b) = (Played(KitchenNumbers.Meals), Played(0));
            Meals.Add((a.Take + a.Drinks + a.Food, b.Take + b.Drinks, a.Food, a.Meals, a.Guests.Sum(x => x.hands), b.Guests.Sum(x => x.hands)));
        }

        /// Aynı akşamın masalı ve masasız planı, ikisi de aynı tohumla. Oyuna dokunmaz.
        void MeasureLeases()
        {
            if (Leases == null || Tier < ClubNumbers.MinTier || g.Night % 3 != 0 || g.Find<ClubTable>() is not { Active: false } club) return;
            var shift = g.Find<NightShift>();
            int Earned(NightPlan p) { var sim = new NightSim(p) { Till = () => int.MaxValue }; sim.Run(Tuning.NightLength); sim.Close(); return sim.Take + sim.Drinks; }
            int last = club.Data.last;
            foreach (var d in club.Wanted())
            {
                club.Data.last = g.Night;
                var (before, after) = shift.Compare(ref club.Data.table, 0, d.id);
                club.Data.last = last;
                Leases.Add((Tier, d.type, Earned(before), Earned(after)));
            }
        }

        bool Night()
        {
            MeasureMeals();
            MeasureLeases();
            MeasureCruises();
            MeasureWorths();
            seen.Clear(); counted.Clear(); patrols.Clear(); darkUntil = -1; tried.Clear();
            if (g.Find<CarRaffle>() is { OnShow: true } show) result.carLost += show.ThievesCost();
            if (!g.OpenNight()) throw new InvalidOperationException($"gece {g.Night} açılmadı: {g.WhyClosed()}");
            var patrol = g.Find<Patrol>();
            foreach (var (at, cop) in patrol.Plan) if (cop) patrols.Add(at);
            var sim = g.Find<NightShift>().Sim;
            var late = g.Find<LateGoals>(); int lateBefore = late?.Step ?? 0;
            for (int i = 0; g.Phase is Phase.Night or Phase.Closing; i++)
            {
                if (i > 2000) throw new InvalidOperationException("gece bitmiyor");
                Cards();
                if (g.Phase == Phase.Night) { Icons(); Street(patrol); Moves(sim); Early(); }
                g.Tick(Dt);
            }
            if (g.Phase != Phase.Report) return false;

            int t = Tier, profit = g.Report.Profit;
            if (g.Find<CarRaffle>() is { Tonight: { } brought } raffle) { result.carNights++; result.carTook += brought; result.car = raffle.Last; }
            if (g.ClosedEarly) result.early++;
            if (g.Find<StarNight>().Booked) { result.stars++; result.tickets += Mathf.RoundToInt(g.Report.lines.Where(l => l.why == StarNight.Tickets).Sum(l => l.amount)); }
            if (late != null)
            {
                if (late.Active && g.Night >= LateGoalNumbers.OpenNight) result.lateActive = true;
                if (late.GalaBooked)
                {
                    result.galas++;
                    if (g.Night >= LateGoalNumbers.OpenNight) result.galasLast15++;
                    result.galaCover += Mathf.RoundToInt(g.Report.lines.Where(l => l.why == LateGoals.GalaCoverName).Sum(l => l.amount));
                }
                if (late.Step > lateBefore && g.Night >= LateGoalNumbers.OpenNight) result.lateLast15 += late.Step - lateBefore;
            }
            if (Next is { } goal)
            {
                var missing = map.CanBuy(goal).terms.Where(n => !n.done).Select(n => n.need.ToString()).DefaultIfEmpty("Spare").ToList();
                foreach (var need in missing) result.waits[t + "/" + need] = result.waits.GetValueOrDefault(t + "/" + need) + 1;
                result.lastWait = string.Join("+", missing);
            }
            diary?.AppendLine($"G{g.Night} m{t} kasa {g.Cash} kâr {profit} itb {g.Get(Stat.Reputation):0} ısı {g.Get(Stat.Heat):0} güv {g.Get(Stat.Trust):0} mem {g.Get(Stat.Satisfaction):0} müş {sim.Guests.Count} (hedef {sim.Plan.guests}/kap {sim.Plan.capacity}, vip {sim.Plan.vips}, grup {sim.Plan.Groups}, appeal {g.Value(Mod.Appeal):0}, talep {DemandWhy()}) ödenmeyen {sim.Unpaid}{NightFlags(late)}{ClosedTables()}{Missing()} | {string.Join(", ", Hall.items.Where(i => HouseEdge.Of(i.type) != null).Select(i => i.type))} | {string.Join("; ", g.Report.lines.Where(l => l.stat == Stat.Cash).Select(l => (l.day ? "*" : "") + l.why + " " + l.amount.ToString("0")))} | itibar {string.Join("; ", g.Report.lines.Where(l => l.stat == Stat.Reputation).Select(l => l.why + " " + l.amount.ToString("0.0")))}");
            result.curve.Add(new NightPoint(g.Night, t, g.Cash, g.Get(Stat.Reputation), g.Get(Stat.Heat), g.Get(Stat.Trust)));
            result.at[t]++; result.profit[t] += profit; result.guests[t] += sim.Guests.Count; result.appeal[t] += g.Value(Mod.Appeal); result.best = Mathf.Max(result.best, profit);
            if (StageRoom.On) result.shows++;
            if (result.king == 0 && g.Find<Goals>().IsDone(Tycoon.Goals.NumberOne)) result.king = g.Night;
            foreach (var w in sim.Guests) if (w.kind == GuestType.Whale && w.hands > 0) { result.whales++; result.whaleTake -= w.Net; }
            foreach (var table in sim.Plan.tables)
            {
                if (table.hands == 0) continue;
                string key = t + "/" + table.type;
                result.games.TryGetValue(key, out var sum);
                int price = Hall.items.Find(d => d.id == table.id) is { } d ? ItemStats.Price(d) : 0;
                result.games[key] = (sum.take + table.take, sum.nights + 1, sum.price + price);
            }
            return true;
        }

        /// Isı erken kapatma sınırına bu kadar yaklaşınca limit yükselmez, sakin saat başlar.
        const float Near = 15;
        readonly HashSet<NightMove> tried = new();
        /// Gece hamleleri (#689), saniyesi gelince: salon doluyken bahis yükselir, sonra ısı yüksekse sakin saat. Süren hamle kapanıştan önce biter.
        void Moves(NightSim sim)
        {
            if (Off.Contains("moves")) return;
            var moves = g.Find<NightMoves>();
            void Use(NightMove move, float from, Func<bool> wanted)
            {
                if (Off.Contains(move.ToString().ToLowerInvariant()) || g.Clock < from || g.Clock > from + 8 || tried.Contains(move) || moves.WhyNot(move) != null) return;
                tried.Add(move);
                if ((style.random ? Chance(.3f) : wanted() && Chance(style.attention)) && moves.Use(move)) Played(move.ToString());
            }
            Use(NightMove.Raise, 32, () => g.Cash >= Kept && g.Get(Stat.Heat) < style.closeHeat - Near); // büyük kazanç da büyür: kasa yetmeli; ısı getirir
            Use(NightMove.Round, 40, () => g.Get(Stat.Satisfaction) < 60 && moves.Cost * 10 < g.Cash - Kept);
            Use(NightMove.Quiet, 50, () => g.Get(Stat.Heat) >= style.closeHeat - Near); // geliri keser: yalnız kapatma sınırına yaklaşınca
        }
        void Played(string what) => result.played[what] = result.played.GetValueOrDefault(what) + 1;

        /// Isı yüksekse kapıları son anda kapatır: gelirin çoğu gelmiş olur, mekânın ısısı yine eklenmez. Parası ödenmiş gösteri yarıda kesilmez.
        void Early()
        {
            if (g.Clock < Tuning.EarlyUntil - 2 || g.Get(Stat.Heat) < style.closeHeat || g.Find<StarNight>().Booked || g.Find<LateGoals>()?.GalaBooked == true) return;
            g.Find<EarlyClose>().Close();
        }

        /// Defter için: sıradaki mekânın eksik şartları. Son mekânda açılmamış odalar.
        string Missing() => Next is { } v ? " eksik " + string.Join("+", map.CanBuy(v).terms.Where(n => !n.done).Select(n => n.need))
            : " kapalı oda " + string.Join("+", Rooms.OnSale.Where(r => !Rooms.Has(r.kind)).Select(r => r.kind));

        string DemandWhy()
        {
            var list = g.Explain(Mod.Demand).Where(l => Math.Abs(l.times - 1f) > 0.005f).Select(l => $"{l.why} x{l.times:0.00}").ToList();
            return list.Count == 0 ? $"x{g.Value(Mod.Demand):0.00}" : $"x{g.Value(Mod.Demand):0.00} [{string.Join(", ", list)}]";
        }

        string ClosedTables()
        {
            var off = Hall.items.Where(i => HouseEdge.Of(i.type) != null).Select(i => (i.type, why: g.OutOfUse(i))).Where(x => x.why != null).ToList();
            return off.Count == 0 ? "" : $" kapalı_oyun {off.Count} [{string.Join(", ", off.GroupBy(x => x.why).Select(grp => $"{grp.Key} x{grp.Count()}"))}]";
        }

        string NightFlags(LateGoals late)
        {
            var flags = new List<string>();
            if (g.ClosedEarly) flags.Add($"ERKEN_KAPANDI({g.Clock:0}s)");
            if (g.Find<StarNight>().Booked) flags.Add("YILDIZ");
            if (late?.GalaBooked == true) flags.Add("GALA");
            if (BoatNight.Tonight) flags.Add("GEMİ");
            if (g.Report.notes.Count > 0) flags.Add("notlar: " + string.Join(" / ", g.Report.notes));
            return flags.Count == 0 ? "" : " [" + string.Join(", ", flags) + "]";
        }

        /// Salondaki ikonlar. Personeli olan iş kendiliğinden biter; olmayana oyuncu yetişirse bakar.
        void Icons()
        {
            foreach (var e in events.Lives.ToArray())
            {
                if (counted.Add(e)) { string key = Tier + "/" + e.what.Id; result.icons[key] = result.icons.GetValueOrDefault(key) + 1; }
                if (!e.what.CanAttend || !events.Lives.Contains(e) || e.left > e.what.Seconds - 4) continue;
                if (!seen.Add(e)) continue;
                bool helped = e.what.Alone && e.what.Helpers.Any(staff.Has);
                if (helped || Chance(style.attention)) events.Attend(e);
            }
        }

        /// Sokak ekran işidir; bot arabanın geçişini aynı kuralla kendisi oynatır. Işığı kapatan karanlıkta beklediği sürede kazanmaz.
        void Street(Patrol patrol)
        {
            if (darkUntil >= 0)
            {
                if (g.Clock < darkUntil) return;
                patrol.Watch(Dt, false, true);
                if (g.LightsOff) patrol.Switch();
                darkUntil = -1;
                return;
            }
            if (patrols.Count == 0 || g.Clock < patrols[0]) return;
            patrols.RemoveAt(0);
            patrol.Watch(0, false, false);
            if (Chance(style.attention)) patrol.Switch();
            else patrol.Watch(PoliceNumbers.SightSeconds + Dt, true, false);
            darkUntil = g.Clock + 5;
        }

        // ---------- gündüz ----------
        void Day()
        {
            for (int i = 0; i < 20 && g.Phase == Phase.Day; i++) { events.Step(); if (events.Card == null) break; Cards(); }
            if (g.Phase != Phase.Day) return;
            ShowCar();
            Broke();
            PayRiza();
            OldVenues();
            if (Move()) for (int i = 0; i < 20; i++) { events.Step(); if (events.Card == null) break; Cards(); }
            if (Packs && Hall.box.Count > 0) Unpack();
            Repair();
            People();
            Shop();
            Extras();
            People();
            // hiçbir masa çalışmıyorsa ne pahasına olursa olsun bir tane
            if (!Hall.items.Exists(Runs)) { Rescue(); People(); }
            foreach (var w in staff.All.ToArray()) if (w.Role == Role.Dealer && w.table == 0) staff.Fire(w); // boşa maaş ödenmez
            // önce salon ve odalar: şarkıcı ve gala artan parayla tutulur; ısı yüksekken gala tercih edilir
            var star = g.Find<StarNight>();
            var late = g.Find<LateGoals>();
            bool canGala = late != null && (Rooms.Has(RoomKind.Stage) || g.Night >= LateGoalNumbers.OpenNight) && late.WhyNotGala() == null && late.GalaFee <= (g.Cash - Reserve) * style.star;
            bool grand = canGala && late.WhyNotGala(true) == null && late.FeeOf(true) <= (g.Cash - Reserve) * style.star;
            bool galaFirst = g.Get(Stat.Heat) >= 40;
            if (galaFirst && style.star > 0 && canGala) late.BookGala(grand);
            if (style.star > 0 && late?.GalaBooked != true && star.WhyNot() == null && StarNumbers.Fee <= (g.Cash - Reserve) * style.star) star.Book();
            if (!galaFirst && style.star > 0 && !star.Booked && canGala) late.BookGala(grand);
            Hang();
        }

        /// Gecenin afişi (#689): her biri asılıp tahmine sorulur, en çok kazandıran kalır. Üst üste asılanın zayıflaması tahminin içindedir.
        void Hang()
        {
            if (Off.Contains("posters")) return;
            var wall = g.Find<NightPoster>();
            if (style.random) { var any = (Poster)mind.Next(4); if (wall.Pick(any) && any != Poster.None) Played(any.ToString()); return; }
            drinkPrice = NightNumbers.DrinkPrice(Tier);
            var best = Poster.None; float most = float.MinValue, calm = g.Value(Mod.HeatGain), comfort = g.Value(Mod.Comfort);
            foreach (Poster p in Enum.GetValues(typeof(Poster)))
            {
                if (!wall.Pick(p)) break;
                bets = g.Value(NightPoster.Bets);
                Look();
                float worth = now + (g.Value(Mod.Comfort) - comfort) * Comfort;
                if (g.Value(Mod.HeatGain) > calm && g.Get(Stat.Heat) >= style.heatWorry) continue; // ısı yüksekken ısıtanı asmaz
                if (worth > most) (best, most) = (p, worth);
            }
            (bets, drinkPrice) = (1, 1);
            if (wall.Pick(best) && best != Poster.None) Played(best.ToString());
        }

        /// Kasa ekside: önce banka, olmazsa satış.
        void Broke()
        {
            for (int i = 0; costs.Short && i < 100; i++)
            {
                if (style.loans && Borrow(-g.Cash + 200)) continue;
                if (costs.ForSale.Count == 0) break;
                Forget();
                costs.Sell(style.random ? costs.ForSale[0] : costs.ForSale[^1]);
            }
        }

        /// Tefecinin faizi yüksektir: kasa rahatlayınca önce o kapanır (6.4'te gece alınan borç da buradan biter).
        void PayRiza()
        {
            var debt = g.Find<Debt>();
            if (!style.random && debt.Of(Lender.Shark).left > 0 && g.Cash > debt.Of(Lender.Shark).owed + Reserve) debt.PayOff(Lender.Shark);
        }

        bool Borrow(int need)
        {
            if (!style.loans) return false;
            var debt = g.Find<Debt>();
            foreach (var l in style.shark ? new[] { Lender.Shark, Lender.Bank } : new[] { Lender.Bank })
            {
                var offers = debt.Offers(l).Where(x => x >= need).ToArray();
                if (offers.Length > 0 && debt.Borrow(l, offers[0])) return true;
            }
            return false;
        }

        void OldVenues()
        {
            var old = g.Find<OldVenues>();
            foreach (var v in g.Core.past.ToArray())
                if (Tycoon.OldVenues.ManagerOf(v) == null || old.Asking == v && old.Of(v.tier).earned < old.Of(v.tier).cost) old.Sell(v);
        }

        // ---------- taşınma ----------
        VenueDef Next => VenueDefs.Of(Tier + 1);
        /// Sıradaki mekân için para biriktirme zamanı: öteki şartlar bitti ya da bitmek üzere.
        bool Saving()
        {
            if (Next is not { } v || style.random) return false;
            var c = map.CanBuy(v);
            return c[Need.Goals]?.done != false && g.Get(Stat.Reputation) >= v.reputation - 5 && g.Cash >= v.price * .5f;
        }

        bool Move()
        {
            int raidNeed = style.raidMoney && Next is { } next ? Mathf.Max(RaidAt(next.tier), PoliceNumbers.Bribe(next.tier, 30)) : 0;
            // kumarhaneye geçerken hem başlangıç masaları hem ilk baskın rüşveti birlikte hazır olsun
            float extra = Next is { tier: 3 } ? Next.price * style.moveSpare + raidNeed : Next is { } n ? Mathf.Max(n.price * style.moveSpare, raidNeed) : 0;
            if (Next is not { } v || g.Cash < v.price + extra || !map.CanBuy(v).Ok || !map.Open()) return false;
            var old = g.Find<OldVenues>(); int from = Tier;
            if (Packs) Pack(g.Cash - v.price - extra); // boşalan salon müdürle az kazanır: aşağıdaki hesap bunu görür
            // eski mekân: müdürle kazandıracağı satış parasını geçiyorsa kalır
            var best = old.Candidates.OrderByDescending(w => old.EarnedBy(g.Venue, w.skill) - old.CostOf(g.Venue, w)).FirstOrDefault();
            if (!style.random && best != null && (old.EarnedBy(g.Venue, best.skill) - old.CostOf(g.Venue, best)) * Left > old.SalePrice(g.Venue)) old.Chosen = best;
            if (!map.Buy(v, staff.All.ToArray())) throw new InvalidOperationException($"{from}. mekândan taşınılamadı");
            result.entered[Tier] = g.Night;
            return true;
        }

        /// Oyuncunun yapabildiği kadar: kupa ve son çalışan oyun salonda kalır. En pahalıdan başlar, nakliyesine para yetmeyen kalır.
        void Pack(float spare)
        {
            foreach (var d in Hall.items.OrderByDescending(Economy.Price).ToArray())
            {
                if (MoveNumbers.CarryCost(g) + Hall.items.Where(i => i == d || i.host == d.id).Sum(Economy.Price) * MoveNumbers.Carry > spare) continue;
                if (!Hall.items.Contains(d) || Storage.WhyNot(d, Hall) != null) continue;
                foreach (var part in Hall.items.Where(i => i == d || i.host == d.id).ToArray()) { Hall.items.Remove(part); Hall.box.Add(part); result.packed++; }
            }
            Forget();
        }
        /// Kutudan önce en pahalı eşya çıkar. Sığmayan ya da burada satılmayan kutuda bekler.
        void Unpack()
        {
            foreach (var d in Hall.box.OrderByDescending(Economy.Worth).ToArray())
            {
                if (d.type == CarStand.Type || Catalog.Get(d.type) is not { } def || !OnSale(def) || !Fits(d)) continue;
                Hall.box.Remove(d); Hall.items.Add(d); result.unpacked++;
                g.Find<Shop>().Settle();
            }
        }

        // ---------- bakım ve personel ----------
        void Repair()
        {
            var wear = g.Find<Wear>();
            wear.SetFund(style.fund);
            foreach (var d in Hall.items.ToArray()) if (ShortLived.Wilted(d) && g.Cash > Reserve + ShortLived.FreshPrice) g.Find<ShortLived>().Refresh(d);
            foreach (var d in Hall.items.ToArray())
                if (Wear.IsBroken(d) && !staff.Has(Role.Technician) || style.repairs && Wear.Durability(d) < WearNumbers.BreaksUnder && g.Cash > Reserve + Wear.RepairPrice(d)) wear.Repair(d);
        }

        bool Runs(ItemData d) => HouseEdge.Of(d.type) != null && g.OutOfUse(d) == null;

        Worker Hire(Role r)
        {
            if (staff.WhyLocked(r) != null) return null;
            var pool = staff.Pool(r);
            int at = -1;
            // yetenek ancak kazandırdığı kadar maaş eder; sadakatsiz krupiye çalar; yalnız paranın yettiği aday seçilir
            float Worth(Worker w) => style.random ? 0 : style.key == "greedy" ? -w.wage : w.skill * 6 * Tier + w.loyalty * 8 * Tier - w.wage;
            for (int i = 0; i < pool.Count; i++)
                if (staff.WhyCannotHire(r, i) == null && (at < 0 || Worth(pool[i]) > Worth(pool[at]))) at = i;
            return at < 0 ? null : staff.Hire(r, at);
        }

        void People()
        {
            // satılan ya da bozuk masadaki krupiyeyi boşalt ki çalışan masaya geçebilsin
            foreach (var w in staff.All)
                if (w.Role == Role.Dealer && w.table != 0 && (Hall.items.Find(i => i.id == w.table) is not { } t || Wear.IsBroken(t)))
                    staff.Assign(w, 0);
            foreach (var d in Hall.items.ToArray())
            {
                if (!Staff.NeedsDealer(d) || Wear.IsBroken(d)) continue;
                // Craps iki krupiye ister (#971): biri eksikse masa kapalı kalır
                for (int left = Staff.MissingDealers(d, staff.All.ToList()); left > 0; left--)
                {
                    Worker free = null;
                    foreach (var w in staff.All) if (w.Role == Role.Dealer && w.table == 0 && (free == null || w.skill > free.skill)) free = w;
                    staff.Assign(free ?? Hire(Role.Dealer), d.id);
                }
            }
            // bütün masalar bozuksa en az birine krupiye ver ki gece kilitlenmesin
            if (!Hall.items.Exists(d => HouseEdge.Of(d.type) != null && staff.OutOfUse(d) == null))
                foreach (var d in Hall.items)
                    if (Staff.NeedsDealer(d) && staff.DealerOf(d.id) == null)
                    {
                        var free = staff.All.FirstOrDefault(w => w.Role == Role.Dealer && w.table == 0);
                        if ((free ?? Hire(Role.Dealer)) is { } who) { staff.Assign(who, d.id); break; }
                    }
            if (Hall.items.Exists(d => d.type == "bar") && !staff.Has(Role.Bartender)) Hire(Role.Bartender);
            if (g.Night <= PoliceNumbers.SafeNights || g.Cash < Reserve) return;
            int tables = Hall.items.Count(Runs);
            if (tables < (Tier > 1 ? 2 : style.guards > 1 ? 4 : 99)) return; // küçük salonda fedainin maaşı kârı yer
            int wantGuards = Tier == 1 ? Mathf.Min(style.guards, 1) : style.guards;
            // güvenlik odası varsa masasına ayrı bir fedai (#993); yeni alınan boş masaya kendisi oturur
            if (Tier > 1 && SecurityRoom.DeskOf(g) != null) wantGuards = Mathf.Min(wantGuards + 1, StaffTuning.Max(Role.Guard));
            if (staff.Count(Role.Guard) < wantGuards) Hire(Role.Guard);
            if (SecurityRoom.Missing(g) == SecurityRoom.NoGuard && staff.All.FirstOrDefault(w => w.Role == Role.Guard) is { } guard) staff.Assign(guard, SecurityRoom.DeskOf(g).id);
            if (Tier < 2) return;
            Performers();
            if (style.technician && !staff.Has(Role.Technician) && Hall.items.Count(d => ItemStats.Breaks(d.type)) >= 3) Hire(Role.Technician);
            if (style.cleaner && !staff.Has(Role.Janitor)) Hire(Role.Janitor);
            if (Hall.items.Exists(d => d.type == "bar") && !style.random && !staff.Has(Role.Waiter)) Hire(Role.Waiter);
            BarStaff();
            if (Tellers > 0 && (Hall.items.Exists(Staff.IsDesk) || Put(Catalog.Get("cashier").NewData()))) while (staff.Count(Role.Cashier) < Tellers && Hire(Role.Cashier) != null) { }
            if (style.guards > 1) { if (!staff.Has(Role.Doorman)) Hire(Role.Doorman); if (!staff.Has(Role.Accountant)) Hire(Role.Accountant); }
        }

        /// Barın öteki çalışanları (#786): getireceği içki parası maaşını geçtikçe alınır. Elle oynayan da böyle yapıyordu, bot tek garsonda kaldığı için ölçümde görünmüyordu.
        void BarStaff()
        {
            if (style.random || Off.Contains("barstaff")) return;
            Look();
            if (!plan.bar) return;
            float drinks = DrinksNow() / Mathf.Max(.01f, plan.drinkTimes);
            foreach (var r in new[] { Role.Waiter, Role.Bartender })
                while (staff.WhyLocked(r) == null)
                {
                    var pool = staff.Pool(r);
                    int at = -1; float most = 0, now = g.Value(Mod.DrinkIncome);
                    for (int i = 0; i < pool.Count; i++)
                    {
                        if (staff.WhyCannotHire(r, i) != null) continue;
                        staff.Data.workers.Add(pool[i]); // işe alınmış gibi sorulur: kuralı bot değil oyun bilir
                        float gain = drinks * (g.Value(Mod.DrinkIncome) - now) - pool[i].wage;
                        staff.Data.workers.RemoveAt(staff.Data.workers.Count - 1);
                        if (gain > most) (at, most) = (i, gain);
                    }
                    if (at < 0 || staff.Hire(r, at) == null) break;
                }
        }

        /// Sahneye çıkacak sanatçı, maaşından çok kazandıracaksa.
        void Performers()
        {
            if (style.random || !Rooms.Has(RoomKind.Stage) || staff.WhyLocked(Role.Singer) != null) return;
            for (int i = staff.Count(Role.Singer); i < StaffTuning.Max(Role.Singer); i++)
            {
                Look();
                var pool = staff.Pool(Role.Singer);
                int at = 0;
                for (int k = 1; k < pool.Count; k++) if (Draw(pool[k]) > Draw(pool[at])) at = k;
                if (Draw(pool[at]) <= 0 || staff.Hire(Role.Singer, at) == null) return;
            }
        }
        float Draw(Worker w) => Income(plan, ShowNumbers.Appeal(w.skill), times: ShowNumbers.Demand(w.skill)) - now - w.wage;

        // ---------- alışveriş ----------
        int Nightly => costs.RentDue + costs.PowerDue + costs.WagesDue;
        /// Baskın parası tutulurken tek bir büyük olay cezası (vergi/Haydar) kasayı rüşvetin altına düşürmesin.
        int RaidCushion => Raid > 0 ? StaffEventTuning.ByTier(PoliceNumbers.TaxFine, Tier) : 0;
        int Reserve => Mathf.RoundToInt(style.bank * Budget + style.reserveNights * Nightly) + Raid + RaidCushion;
        /// Alışverişte kasada bırakılan.
        int Kept => Hall.items.Count(Runs) < style.firstTables ? Nightly + Raid : Reserve;
        /// Baskına ayrılan: rüşvet sabit tutardır (#414), kasada yoksa verilemez. Isı 60'ı geçince avukatın parası da hazır durur.
        int Raid => RaidAt(Tier);
        /// Taşınırken yeni mekânın tutarı sorulur: taşınıp parasız kalan ilk baskında biter.
        int RaidAt(int tier)
        {
            float heat = tier == Tier ? g.Get(Stat.Heat) : MoveNumbers.HeatAfter(g.Get(Stat.Heat));
            float warn = tier == 3 ? 12 : 22;
            if (!style.raidMoney || heat < warn) return 0;
            if (PoliceNumbers.RaidChance(heat) <= 0) return PoliceNumbers.Bribe(tier, 30);
            // ilk 4 masa ve gizli çıkış kurulmadan avukat parası tutmak salonu dondurur; önce rüşvet tutulur
            bool setup = tier == Tier && tier > 1 && (Hall.items.Count(Runs) < 4 || !Rooms.Has(RoomKind.SecretEntrance));
            float worry = tier == 3 ? 45 : 55;
            if (heat < worry || setup) return PoliceNumbers.Bribe(tier, heat >= 50 ? PoliceNumbers.BribeHot : heat);
            return StaffEventTuning.ByTier(PoliceNumbers.Lawyer, tier);
        }
        const float RaidWorry = 60;

        /// Büyük alışverişi beklerken alınanlar en geç bu kadar gecede bedelini çıkarmalı.
        const float Quick = 6;
        /// Yeni bir oyunun gecelik değeri, mekân basamağıyla çarpılır.
        const float Curious = 60;

        /// Bir alışveriş: bedeli, gecede kattığı tahmini para ve kendisi.
        class Deal { public int price; public float gain; public Func<bool> buy; public bool must; }

        void Shop()
        {
            if (g.Find<FirstNight>()?.Guiding == true) { Rescue(); return; }
            if (style.shark && g.Night > 2 && Chance(.15f)) Borrow(500);
            bool saving = Saving();
            for (int i = 0; i < (style.random ? 2 : 8); i++)
            {
                var deals = Deals();
                Deal pick;
                if (style.random)
                {
                    deals.RemoveAll(d => d.price > g.Cash);
                    pick = deals.Count == 0 || Chance(.4f) ? null : deals[mind.Next(deals.Count)];
                }
                else
                {
                    int free = g.Cash - Kept;
                    float horizon = Mathf.Min(style.payback, Left - 1);
                    deals.RemoveAll(d => !d.must && (saving || d.gain <= 0 || d.price > d.gain * horizon));
                    pick = deals.Where(d => d.must).OrderBy(d => d.price).FirstOrDefault();
                    if (pick != null && pick.price > free && Invest(pick.price - free)) free = g.Cash - Kept;
                    if (pick != null && pick.price > free) break; // hedef için biriktir
                    // en çok kazandıracak olan; ona para yetmiyorsa ancak bedelini hemen çıkaran küçük bir şey
                    pick ??= deals.OrderByDescending(d => d.gain * horizon - d.price).FirstOrDefault();
                    if (pick != null && pick.price > free && Invest(pick.price - free)) free = g.Cash - Kept;
                    bool early = Hall.items.Count(Runs) < style.firstTables;
                    if (pick != null && pick.price > free) pick = deals.Where(d => d.price <= free && d.price < d.gain * Quick && (early ? d.price < pick.price : d.price * 4 <= pick.price)).OrderBy(d => d.price / d.gain).FirstOrDefault();
                }
                if (pick == null || !pick.buy()) break;
                People(); // yeni masa krupiyesiz kalmasın, sıradaki hesap onu da saysın
            }
        }

        bool Invest(int need)
        {
            if (!style.loans || style.invest <= 0) return false;
            var debt = g.Find<Debt>();
            return need <= debt.BankLimit * style.invest && debt.Offers(Lender.Bank).FirstOrDefault(x => x >= need) is var amount and > 0 && debt.Borrow(Lender.Bank, amount);
        }

        /// Çalışan masa yok: alınabilen en ucuz oyun, gerekirse borçla.
        void Rescue()
        {
            var cheap = Games().OrderBy(x => x.price).FirstOrDefault();
            if (cheap == null) return;
            if (cheap.price > g.Cash && !Borrow(cheap.price - Mathf.Max(0, g.Cash))) return;
            cheap.buy();
        }

        // ---------- tahmin ----------
        float Pocket => NightNumbers.Pocket(Tier, g.Get(Stat.Trust));
        /// Ortalama müşterinin cebi.
        float Budget { get { float sum = 0, all = 0; foreach (var t in NightNumbers.Types) { float s = NightNumbers.Share(t, Tier); all += s; sum += s * (t.minBudget + t.maxBudget) / 2 * t.risk; } return sum / all * Pocket; } }
        /// Erken biten, kapanışa yetişmeyen ve beceriksiz krupiyeye giden eller: tahmin ölçülen gelire bununla oturdu.
        const float Wasted = .75f, Ahead = .4f;
        /// Bir müşteri bu oyunda gecede kasaya ne bırakır?
        static float PerGuest(string type, float edge, float budget)
        {
            var game = HouseEdge.Of(type);
            float hands = ((NightNumbers.StayMin + NightNumbers.StayMax) / 2 - NightNumbers.WalkTime) / game.pace;
            return budget * Mathf.Min(.5f, hands * game.stake * edge * Wasted);
        }

        /// Bugünkü hâl: alışveriş listesi kurulurken bir kere sorulur.
        NightPlan plan; float appealNow, demandNow, budgetNow, now;
        /// Afişin bahislere katı; yalnız afiş seçilirken 1'den başka.
        float bets = 1;
        /// İçkinin mekândaki fiyatı; yalnız afiş ve oda basamağı tartılırken 1'den başka. Alışveriş hesabı eski ölçümlerle aynı kalsın diye bunu bilmez.
        float drinkPrice = 1;
        void Look()
        {
            plan = g.Find<NightShift>().Plan();
            (appealNow, demandNow, budgetNow) = (g.Value(Mod.Appeal), g.Value(Mod.Demand), Budget);
            now = Income(plan, 0);
        }

        /// Gecelik tahmini oyun ve içki geliri. Var olan masalara extra ve appeal eklenince, gelmek isteyenler times katına çıkınca ne olur?
        float Income(NightPlan p, float appeal, ItemData extra = null, bool bar = false, float times = 1)
        {
            float seats = 0, each = 0, budget = budgetNow;
            void Count(string type, float edge, int n) { seats += n; each += n * PerGuest(type, edge, budget); }
            foreach (var t in p.tables) if (t.open && !t.vip) Count(t.type, t.edge, t.seats);
            if (extra != null) { Count(extra.type, HouseEdge.Edge(extra), Seats(extra)); appeal += NightNumbers.GameAppeal; }
            if (seats == 0) return 0;
            int want = NightNumbers.Demand(Tier, g.Get(Stat.Reputation), appealNow + appeal, demandNow * times, 1000), room = NightNumbers.Demand(3, 100, 100, 100, Mathf.RoundToInt(seats));
            // yer ile çekicilik birbirini bekler: şimdilik işe yaramayan fazlalığa da pay verilmezse bot ikisini de hiç büyütmez
            int least = Mathf.Min(want, room);
            float guests = least + Ahead * (Mathf.Min(Mathf.Max(want, room), least * 1.5f) - least);
            float drinks = bar || p.bar ? 1.2f * (NightNumbers.DrinkMin + NightNumbers.DrinkMax) / 2 * (bar ? 1.3f : p.drinkTimes) * drinkPrice : 0;
            return guests * (each * bets / seats + drinks);
        }
        static int Seats(ItemData d) => Catalog.Build(d).seats.Count(s => s.kind is SeatKind.Table or SeatKind.Slot);

        // ---------- seçenekler ----------
        /// most: masada hissedilecek en yüksek pay (balina sınırı), HouseEdge.Felt.
        ItemData New(ItemDef def, float most = 1)
        {
            var d = def.NewData();
            if (HouseEdge.Of(def.key) is { } game)
            {
                if (game.machine) HouseEdge.SetPayout(d, Mathf.RoundToInt(100 - Mathf.Min(style.edge, most) * 100));
                else
                {
                    int best = 0;
                    bool Ok(int i) => game.rules[i].edge <= style.edge && HouseEdge.Felt(def.key, game.rules[i].edge) <= most + .0001f;
                    for (int i = 1; i < game.rules.Length; i++) if (Ok(i) && game.rules[i].edge > game.rules[best].edge || !Ok(best) && game.rules[i].edge < game.rules[best].edge) best = i;
                    HouseEdge.SetRule(d, best);
                }
            }
            return d;
        }

        /// Bu salona sığmadığı görülenler. Eşya eklendikçe yer açılmaz; bir şey satılınca ya da bina değişince unutulur.
        readonly HashSet<string> full = new();
        /// Sığanların bulunan yeri. full ile birlikte unutulur.
        readonly Dictionary<string, Vector3> spots = new();
        void Forget() { full.Clear(); spots.Clear(); }
        bool Fits(ItemData d, RoomKind? room = null)
        {
            string key = $"{Tier}{Hall.rooms.Count}{d.type}{d.len}{room}";
            if (full.Contains(key)) return false;
            findTime.Start();
            bool found = spots.TryGetValue(key, out var spot) && BotHall.Still(Hall, d, spot, room) || BotHall.Find(Hall, d, room);
            findTime.Stop();
            if (found) spots[key] = new Vector3(d.x, d.z, d.rot);
            else full.Add(key);
            return found;
        }

        /// Çekiliş arabasının standı kutudan salona çıkar.
        void ShowCar()
        {
            if (g.Find<CarRaffle>()?.Running != true || Hall.box.Find(i => i.type == CarStand.Type) is not { } d || !Fits(d)) return;
            Hall.box.Remove(d);
            Hall.items.Add(d);
        }

        /// Cazibe ve konfor vermeyen yeni eşyalar (#1010): gelir makineleri, bekleyeni oyalayanlar, kiosk, arka oda, personelin yardımcıları.
        /// Masalar kurulunca, boştaki paranın yanında küçük kalıyorsa her birinden bir tane alınır.
        void Extras()
        {
            if (Off.Contains("extras") || Saving() || Hall.items.Count(Runs) < 4) return;
            foreach (var pack in ItemPacks.All)
                if (IsExtra(pack.Key) && !Hall.items.Exists(i => i.type == pack.Key) && OnSale(Catalog.Get(pack.Key))
                    && Catalog.Get(pack.Key).NewData() is var d && ItemStats.Price(d) * 5 <= g.Cash - Reserve && Spot(d)) Take(d);
        }
        /// Odayla birlikte gelen masa (güvenlik, bahis gişesi) burada alınmaz.
        static bool IsExtra(string key) => ItemStats.Of(key) is { venue: > 0 } row && row.appeal + row.comfort <= 0 && HouseEdge.Of(key) == null && !RoomDefs.All.Any(r => r.only.Contains(key));
        /// Eşyaya işe yaradığı bir yer bulur: puro dolabı yalnız VIP odada çalışır, yardımcıların yeri Helpful'dadır.
        bool Spot(ItemData d) => Array.IndexOf(StaffHelp.All, d.type) >= 0 ? Helpful(d) : d.type == Service.Cigars ? Rooms.Has(RoomKind.Vip) && Fits(d, RoomKind.Vip) : Fits(d);
        /// Karıştırıcı masanın üstüne, pano, dolap ve hava temizleyici işe yaradığı eşyanın yanına.
        bool Helpful(ItemData d)
        {
            if (d.type is StaffHelp.Cart or StaffHelp.Scanner) return Fits(d);
            foreach (var to in Hall.items.ToArray())
            {
                if (d.type == StaffHelp.Shuffler)
                {
                    if (!StaffHelp.Holds(to.type) || !Runs(to)) continue;
                    (d.x, d.z) = (to.x, to.z); StaffHelp.Snap(Hall, d);
                    if (StaffHelp.WhyNot(Hall, d) == null) return true;
                    continue;
                }
                if (!(d.type == StaffHelp.Board ? Wear.IsWheel(to) : d.type == StaffHelp.Air ? Bars.Is(to.type) : ItemStats.Breaks(to.type))) continue;
                for (float r = 1; r <= 3.5f; r += .5f)
                    for (int a = 0; a < 360; a += 45)
                        if (BotHall.Still(Hall, d, new Vector3(to.x + Mathf.Sin(a * Mathf.Deg2Rad) * r, to.z + Mathf.Cos(a * Mathf.Deg2Rad) * r))) return true;
            }
            return false;
        }

        bool Put(ItemData d, RoomKind? room = null)
        {
            if (!Fits(d, room)) return false;
            Take(d);
            return true;
        }
        void Take(ItemData d)
        {
            d.id = Hall.nextId++;
            Hall.items.Add(d);
            g.Find<Shop>().Settle();
            if (Array.Exists(ItemPacks.All, p => p.Key == d.type)) result.bought.TryAdd($"{Tier}/{d.type}", g.Night);
        }

        bool OnSale(ItemDef def) => g.TierOf(def) is var t && t > 0 && t <= Tier;

        /// Alınabilecek oyunlar.
        List<Deal> Games()
        {
            var list = new List<Deal>();
            Look();
            tableWaits = default;
            foreach (var game in HouseEdge.Games)
            {
                var def = Catalog.Get(game.key);
                if (def == null || !OnSale(def) || Off.Contains("games") && GamePacks.Of(game.key) != null || only != null && HouseEdge.NeedsDealer(game.key) && game.key != only && Tier == onlyAt) continue;
                var d = New(def);
                if (Renovation.IsMachine(d.type) && !Renovation.Powered(d)) continue;
                if (!Fits(d))
                {
                    float more = Income(plan, 0, d) - now - DealerWage(d.type) - ItemStats.Nightly(d);
                    if (more > tableWaits.gain) tableWaits = (more, ItemStats.Price(d));
                    Swap(list, d);
                    continue;
                }
                float gain = Income(plan, 0, d) - now - DealerWage(d.type) - ItemStats.Nightly(d);
                // salonda olmayan oyun merak uyandırır: oyuncu aynı masadan dördüncüyü değil, yenisini dener
                if (!Hall.items.Exists(i => i.type == d.type)) gain += Curious * Tier;
                list.Add(new Deal { price = ItemStats.Price(d), gain = gain, buy = () => Put(d) });
            }
            return list;
        }

        float DealerWage(string type) => HouseEdge.NeedsDealer(type) ? (GamePacks.Of(type)?.Dealers ?? 1) * StaffTuning.Wage(Role.Dealer, 3, Tier) : 0;

        /// Yer bulamayan en iyi oyun: gecede katacağı ve fiyatı. Parselin değeri buradan çıkar.
        (float gain, int price) tableWaits;

        /// Salon dolu: en az kazandıran oyun satılır, yerine d konur.
        void Swap(List<Deal> list, ItemData d)
        {
            float Value(ItemData i) => Seats(i) * PerGuest(i.type, HouseEdge.Edge(i), budgetNow);
            var old = Hall.items.Where(i => HouseEdge.Of(i.type) != null && i.type != d.type && Rooms.At(new Vector2(i.x, i.z)) == RoomKind.Hall).OrderBy(Value).FirstOrDefault();
            if (old == null || Value(old) >= Value(d)) return;
            int at = Hall.items.IndexOf(old);
            Hall.items.RemoveAt(at);
            bool fits = BotHall.Find(Hall, d);
            float then = 0;
            if (fits)
            {
                // satılan masa plandan çıkarılıp yeniden sorulur
                var table = plan.tables.Find(t => t.id == old.id);
                plan.tables.Remove(table);
                then = Income(plan, 0, d);
                plan.tables.Add(table);
            }
            Hall.items.Insert(at, old);
            if (!fits) return;
            list.Add(new Deal
            {
                price = ItemStats.Price(d) - Costs.SalePrice(old), gain = then - now - ItemStats.Nightly(d),
                buy = () => { Forget(); Hall.items.Remove(old); g.Find<Shop>().Settle(); return Put(d); },
            });
        }

        List<Deal> Deals()
        {
            var list = Games();
            Goals(list);
            foreach (var r in VenueNumbers.Renovations) Renovate(list, r);
            foreach (var r in Rooms.OnSale) Room(list, r);
            Furnish(list);
            Spare(list);
            foreach (var p in Rooms.Parcels) Parcel(list, p);
            foreach (var r in Rooms.Owned) Step(list, r);
            return list;
        }

        /// Sıradaki mekânın hedefleri: kazandırmasa da yapılır.
        void Goals(List<Deal> list)
        {
            var goals = g.Find<Goals>();
            if (Next == null || style.random) return;
            foreach (var goal in Next.goals)
            {
                if (goals.IsDone(goal.key) || g.Get(Stat.Reputation) < Next.reputation - 10) continue;
                if (goal.key == VenueDefs.SecondTable && Hall.items.Count(d => HouseEdge.NeedsDealer(d.type)) < GoalNumbers.Tables)
                {
                    foreach (var key in HouseEdge.Games.Where(x => HouseEdge.NeedsDealer(x.key)).Select(x => x.key))
                    {
                        var def = Catalog.Get(key);
                        if (!OnSale(def) || only != null && key != only && Tier == onlyAt) continue;
                        var d = New(def);
                        if (Fits(d)) list.Add(new Deal { price = ItemStats.Price(d), must = true, buy = () => Put(d) });
                    }
                }
            }
        }

        /// Kumarhanede para boşta durunca alınanlar: bedelini çıkarması beklenmez, kasanın payına dokunmaması yeter. Oyun 60. geceden sonra da sürdüğü için son gecelerde de alınır.
        void Spare(List<Deal> list)
        {
            if (!style.grows || Next != null) return;
            int free = g.Cash - Reserve;
            var rooms = g.Find<Rooms>();
            if (Tier == 3 && Rooms.WiderPrice <= free && rooms.WhyNotWider() == null)
                list.Add(new Deal { price = Rooms.WiderPrice, must = true, buy = () => { if (!rooms.BuyWider()) return false; Forget(); result.wider = g.Night; return true; } });
        }
        /// Son mekânda bu bedel boştaki paranın yanında küçük mü?
        bool Rich(int price) => style.grows && Next == null && price * 5 < g.Cash - Reserve;

        /// Parsel (#684): açılan yere sığacak iki masanın kazancı kirasını geçiyorsa. Kumarhanede boşta para varsa da alınır.
        void Parcel(List<Deal> list, ParcelDef p)
        {
            var rooms = g.Find<Rooms>();
            if (Off.Contains("parcels") || rooms.WhyNot(p.kind) is { } why && !why.EndsWith("short")) return;
            bool shop = p.kind == Tycoon.Parcel.Shop;
            var waits = shop ? tableWaits : default;
            int price = Rooms.PriceOf(p, Tier), tier = Tier;
            bool must = !shop && Rich(price); // kumarhanede komşu dükkânı Spare alır
            if (waits.gain <= 0 && !must && !style.random) return;
            list.Add(new Deal
            {
                price = price + waits.price, gain = waits.gain * (shop ? 2 : 1) - Rooms.RentOf(p, Tier), must = must,
                buy = () =>
                {
                    if (!rooms.Buy(p.kind)) return false;
                    Forget();
                    result.grown[$"{tier}/{p.name}"] = g.Night;
                    if (shop && tier == 3) result.wider = g.Night;
                    return true;
                },
            });
        }

        /// Odanın sıradaki basamağı (#684): kazancı kirasını geçiyorsa; güvenlik basamağı ısı yükselince; hepsi kumarhanede boşta para varsa.
        void Step(List<Deal> list, RoomDef r)
        {
            var rooms = g.Find<Rooms>();
            if (Off.Contains("steps") || Rooms.NextStep(r.kind) is not { } step || rooms.WhyNotStep(r.kind) is { } why && !why.EndsWith("short")) return;
            float gain = -Rooms.StepRentOf(r.kind), appeal = 0, demand = 1;
            foreach (var (mod, add, times) in step.gives)
                if (mod == Mod.Appeal) appeal += add;
                else if (mod == Mod.Demand) demand *= times;
                else if (mod == Mod.Comfort) gain += add * Comfort;
                else if (mod == Mod.DrinkIncome) gain += DrinksNow() * (times - 1);
                else if (mod == VipRoom.Guests && plan.tables.Find(t => t.vip) is { } table)
                {
                    var t = NightNumbers.Of(GuestType.Gambler);
                    gain += add * PerGuest(table.type, table.edge, (t.minBudget + t.maxBudget) / 2f * t.risk * Pocket * NightNumbers.VipPocket);
                }
            if (appeal > 0 || demand != 1) gain += Income(plan, appeal, times: demand) - now;
            int price = Rooms.StepPriceOf(r.kind), tier = Tier, to = Rooms.LevelOf(r.kind) + 1;
            bool safety = r.kind is RoomKind.Vault or RoomKind.SecretEntrance && !style.random && g.Get(Stat.Heat) >= style.heatWorry && price * 5 < g.Cash - Reserve;
            list.Add(new Deal
            {
                price = price, gain = gain, must = safety || Rich(price),
                buy = () => { if (!rooms.BuyStep(r.kind)) return false; result.grown[$"{tier}/{r.name} {to}"] = g.Night; return true; },
            });
        }
        /// Bugünkü tahminin içkiden gelen parçası.
        float DrinksNow()
        {
            if (!plan.bar) return 0;
            drinkPrice = NightNumbers.DrinkPrice(Tier);
            float wet = Income(plan, 0);
            plan.bar = false;
            float dry = Income(plan, 0);
            (plan.bar, drinkPrice) = (true, 1);
            return wet - dry;
        }

        void Renovate(List<Deal> list, RenovationDef r)
        {
            var ren = g.Find<Renovation>();
            if (Renovation.Has(r.kind) || ren.WhyNot(r) is { } why && !why.EndsWith("short")) return;
            var gives = ren.Gives(r);
            float gain = Income(plan, gives.appeal) - now + gives.comfort * Comfort;
            if (r.kind == RenovationKind.Electricity && Hall.items.Exists(d => g.OutOfUse(d) == Renovation.NoPower)) gain += now * .2f;
            else if (r.kind == RenovationKind.Electricity && Tier > 1) gain += now * .08f;
            bool goal = !style.random && g.CountOf(Renovation.Counter) == 0;
            goal |= r.kind == RenovationKind.Water && Rich(ren.Price(r)); // tuvalet odası tesisat ister
            list.Add(new Deal { price = ren.Price(r), gain = gain, must = goal, buy = () => ren.Buy(r) });
        }

        /// Konforun bir puanı: keyif, oradan itibar. Mekân büyüdükçe değeri artar.
        float Comfort => 1.5f * Tier * Tier;

        void Room(List<Deal> list, RoomDef r)
        {
            if (r.kind == RoomKind.Security && Off.Contains("security")) return; // kamerasız ölçüm (#993)
            if (r.kind == RoomKind.Restaurant && Off.Contains("restaurant")) return; // lokantasız ölçüm (#935)
            if (r.kind == RoomKind.Kitchen && Off.Contains("kitchen")) return; // mutfaksız ölçüm (#1005)
            if (r.kind == RoomKind.RaceBook && Off.Contains("racebook")) return; // bahis salonsuz ölçüm (#1008)
            if (r.kind == RoomKind.Terrace && Off.Contains("terrace")) return; // terassız ölçüm (#1006)
            var rooms = g.Find<Rooms>();
            // hep küçük boyu alır: ucuzdur ve bütün odalar sığar (#444)
            float size = Rooms.Sizes(r.kind) is { Length: > 0 } s ? s[0] : 0;
            int rent = Rooms.RentOf(r, size), cost = Rooms.PriceOf(r, size);
            if (Rooms.Has(r.kind) || rooms.WhyNot(r, size) is { } why && !why.EndsWith("short")) return;
            float gain = -rent; int extra = 0; string item = null;
            foreach (var (room, mod, amount) in VenueNumbers.Rooms(Tier))
                if (room == r.kind) gain += mod == Mod.Appeal ? Income(plan, amount) - now : mod == Mod.Comfort ? amount * Comfort : 0;
            if (r.kind == RoomKind.Stage)
            {
                // sahne eşyasıyla gelir, sanatçısıyla değerlenir: hepsi birlikte sorulur
                int pair = StaffTuning.Max(Role.Singer);
                float appeal = pair * ShowNumbers.Appeal(3);
                foreach (var (room, mod, amount) in VenueNumbers.Rooms(Tier)) if (room == r.kind && mod == Mod.Appeal) appeal += amount;
                gain = Income(plan, appeal, times: Mathf.Pow(ShowNumbers.Demand(3), pair)) - now - rent - pair * StaffTuning.Wage(Role.Singer, 3, Tier);
            }
            else if (r.only.Length > 0)
            {
                item = r.only[0];
                var d = Catalog.Get(item).NewData();
                extra = ItemStats.Price(d);
                gain += ItemStats.Value(d, Mod.Comfort) * Comfort - ItemStats.Nightly(d);
                if (item == RaceBookPack.Id) gain += Income(plan, 0, d) - now;
                if (item == "bar") gain += Income(plan, 0, null, true) - now - StaffTuning.Wage(Role.Bartender, 3, Tier);
            }
            ItemDef table = null;
            // balina bekleyen, VIP masasının payını onun sevdiğinin üstüne çıkarmaz
            float most = style.whales && Tier >= WhaleNumbers.Tier ? NightNumbers.Of(GuestType.Whale).tolerance / 100 : 1;
            if (r.kind == RoomKind.Vip)
            {
                // odaya konacak masa: zengin müşteriden en çok kazandıran
                table = HouseEdge.Games.Where(x => HouseEdge.NeedsDealer(x.key)).Select(x => Catalog.Get(x.key)).Where(OnSale)
                    .Where(x => HouseEdge.Felt(x.key, HouseEdge.Edge(New(x, most))) <= most + .0001f).OrderByDescending(x => PerGuest(x.key, HouseEdge.Edge(New(x, most)), 1)).First();
                var d = New(table, most);
                extra = ItemStats.Price(d);
                var t = NightNumbers.Of(GuestType.Gambler);
                float budget = (t.minBudget + t.maxBudget) / 2f * t.risk * Pocket * NightNumbers.VipPocket;
                gain += NightNumbers.Vips(NightNumbers.VipGuests, g.Get(Stat.Reputation), Seats(d)) * PerGuest(d.type, HouseEdge.Edge(d), budget) - DealerWage(d.type);
                // balina için kasa payını düşüren bot, balinanın beklenen kazancını da hesaba katar (#547)
                if (style.whales && g.Find<Whales>() is { Chance: > 0 } whales)
                {
                    var w = NightNumbers.Of(GuestType.Whale);
                    float whaleBudget = (w.minBudget + w.maxBudget) / 2f * w.risk * Pocket * WhaleNumbers.Pocket;
                    gain += whales.Chance * PerGuest(d.type, HouseEdge.Edge(d), whaleBudget);
                }
            }
            if (r.kind == RoomKind.Kitchen) gain += KitchenNumbers.Meals * (KitchenNumbers.PriceMin + KitchenNumbers.PriceMax) / 2f; // yemeğin parası; uzayan oyun üstüne kalır
            if (r.kind == RoomKind.Restaurant && !Kitchen.Open) return; // mutfaksız lokanta kapalıdır (#1164)
            if (r.kind == RoomKind.Restaurant && plan.tables.Find(t => t.vip && t.open) is { } own)
            {
                var t = NightNumbers.Of(GuestType.Gambler);
                gain += Restaurant.Extra(g) * PerGuest(own.type, own.edge, (t.minBudget + t.maxBudget) / 2f * t.risk * Pocket * NightNumbers.VipPocket) + (plan.vips + Restaurant.Extra(g)) * RestaurantNumbers.Cover;
            }
            // polise ve soyguna karşı alınanlar kazandırmaz: önce en az 4 masa kurulsun, sonra ısı yükselince alınır
            // müdür odası polise karşı bir şey yapmaz (#845): yalnız bol parayla alınır
            bool safety = r.shut && r.games == RoomGames.None && r.kind is not (RoomKind.Office or RoomKind.Security or RoomKind.CountRoom or RoomKind.LoadingDoor or RoomKind.Kitchen) || r.kind == RoomKind.Front; // güvenlik odası da (#993): erken alınırsa kazandıran odanın yerini kapatır
            bool enough = Hall.items.Count(Runs) >= 4;
            bool secret = r.kind == RoomKind.SecretEntrance && style.raidMoney && Tier > 1 && enough && g.Get(Stat.Heat) >= (Tier == 3 ? 15 : style.heatWorry);
            bool must = secret || safety && !style.random && Tier > 1 && enough && g.Get(Stat.Heat) >= style.heatWorry && cost < g.Cash * .4f;
            // "Open all rooms that fit" hedefi: boşta para varsa
            must |= Rich(cost + extra);
            list.Add(new Deal
            {
                price = cost + extra, gain = gain, must = must,
                buy = () =>
                {
                    if (!rooms.Buy(r, size)) return false;
                    if (item != null) return Put(Catalog.Get(item).NewData(), r.kind);
                    return table == null || Put(New(table, most), r.kind);
                },
            });
        }

        /// Süs ve rahatlık: türünden en çok ikişer tane.
        void Furnish(List<Deal> list)
        {
            foreach (var row in ItemStats.All)
            {
                var def = Catalog.Get(row.key);
                if (def == null || row.venue == 0 || HouseEdge.Of(row.key) != null || row.key is "bar" or "wc" || def.partition || !OnSale(def)) continue;
                bool camera = row.key == "camera" && style.guards > 0 && Tier > 1;
                if (row.appeal + row.comfort <= 0 && !camera || Hall.items.Count(i => i.type == row.key) >= (camera || row.most == 1 ? 1 : 2)) continue;
                if (Off.Contains("extras") && Array.Exists(ItemPacks.All, p => p.Key == row.key)) continue;
                var d = def.NewData();
                float gain = Income(plan, ItemStats.Value(d, Mod.Appeal)) - now + ItemStats.Value(d, Mod.Comfort) * Comfort - ItemStats.Nightly(d);
                // kısa ömürlüler (#983) ve servis (#1003): kuğu her gece yeniden alınır, çiçek haftada bir yenilenir, büfenin malzemesi her gece ödenir
                if (row.key == ShortLived.Swan) gain -= ItemStats.Price(d);
                else if (row.key == ShortLived.Flowers) gain -= ShortLived.FreshPrice / (float)ShortLived.FreshNights;
                else if (row.key == Service.Buffet) gain += now * (Service.FoodStay - 1) - Service.FoodCost;
                if (!camera && gain <= 0 && !style.random) continue;
                if (!Spot(d)) continue;
                list.Add(new Deal { price = ItemStats.Price(d), gain = gain, must = camera && g.Cash > 4000, buy = () => { if (!Spot(d)) return false; Take(d); return true; } });
            }
        }
    }
}
