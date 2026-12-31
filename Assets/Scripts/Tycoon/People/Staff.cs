using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Son beş farklı kişi. Kart her gelişinde sıradaki adı anar.
    [Serializable]
    public class RememberedName
    {
        public string name;
        public int night;

        public static void Add(List<RememberedName> list, string name, int night)
        {
            if (string.IsNullOrEmpty(name)) return;
            list.RemoveAll(x => x.name == name);
            list.Add(new RememberedName { name = name, night = night });
            if (list.Count > 5) list.RemoveAt(0);
        }

        public static string Pick(List<RememberedName> list, int times) =>
            list is not { Count: > 0 } || list.Count == 1 && times % 2 == 1
                ? null : list[list.Count - 1 - times % list.Count].name;
    }

    /// Tek bir çalışan ya da aday.
    [Serializable]
    public class Worker
    {
        public int id;
        public string name, role;
        public int skill, loyalty, wage, look, hired, table;
        public bool apprentice;
        /// Maaşa sonradan eklenen zam; eğitimle maaş yeniden hesaplanınca korunur.
        public int raise;
        /// Hikâyesi olan çalışan: Hasan. Sıradan çalışanda ve eski kayıtta boş.
        public string who;
        /// Hazır ekiple geldiyse ekibin numarası (#941). Tek gelende ve eski kayıtta 0.
        public int crew;
        /// Sanatçının piyano çalanı; değilse şarkı söyler.
        public bool pianist;

        public const string Hasan = "Hasan";

        /// Kayıtta rolün adı durur, enum sırası değişse de bozulmaz.
        public Role Role => Enum.TryParse(role, out Role r) ? r : Role.Dealer;

        /// Aynı tohum hep aynı görünüşü verir; oyunun zarına dokunmaz.
        public Look MakeLook()
        {
            if (who == StarNight.Name) return StarNight.Dress();
            if (who == Hasan)
            {
                var face = Look.Of(Who.Hasan); // müşteriyken gelen yüz, işinin tepsisiyle
                face.role = Role;
                return face;
            }
            var before = UnityEngine.Random.state;
            UnityEngine.Random.InitState(look);
            var l = Look.For(pianist ? Role.Pianist : Role);
            UnityEngine.Random.state = before;
            return l;
        }
    }

    /// Personel kuralları: adaylar, işe alma, masaya atama, sadakat ve etkiler. Ekransız çalışır.
    public partial class Staff : GameSystem<Staff.Save>
    {
        [Serializable]
        public class Save
        {
            public int nextId = 1;
            public bool gotApprentice;
            public List<RememberedName> fired = new();
            public List<Worker> workers = new();
            public List<Candidates> pools = new();
            /// Hasan Amca'nın ayrılırkenki hâli (#593). who boşsa hiç ayrılmadı; eski kayıtta da boştur.
            public Worker hasan = new();
            /// Bugünkü hazır ekip teklifi ve son teklifin gecesi (#941).
            public List<Worker> crew = new();
            public int crewNight;
        }

        [Serializable] public class Candidates { public string role; public List<Worker> list = new(); public bool filled; }

        /// Kasa odası (Rooms yazar): değeri 0'dan büyükse vardır.
        public static readonly Mod SafeRoom = new("Safe room");

        public event Action Changed;
        /// Çalışanın sadakati değişti: kişi ve gerçek fark.
        public event Action<Worker, int> LoyaltyChanged;

        int Tier => G.Venue?.tier ?? 1;
        static int CurrentTier => Game.I?.Venue?.tier ?? 1;

        public IReadOnlyList<Worker> All => Data.workers;
        public bool Has(Role r) => Count(r) > 0;
        /// En az bir gece çalışmış (bugün işe alınmamış) bu rolde çalışan var mı?
        public bool HasSettled(Role r) => Data.workers.Exists(w => w.Role == r && w.hired < G.Night);
        /// Bu kişi hâlâ çalışıyor mu?
        public bool Holds(Worker w) => Data.workers.Contains(w);

        public int Count(Role r)
        {
            int n = 0;
            foreach (var w in Data.workers) if (w.Role == r) n++;
            return n;
        }

        /// O roldeki en yüksek yetenek, kimse yoksa 0.
        public int Best(Role r)
        {
            int best = 0;
            foreach (var w in Data.workers) if (w.Role == r) best = Mathf.Max(best, w.skill);
            return best;
        }

        public int Wages
        {
            get
            {
                int sum = 0;
                foreach (var w in Data.workers) sum += w.wage;
                return sum;
            }
        }

        // ---------- akış ----------
        public override void Loaded() => GiveApprentice();

        // ---------- taşınma ----------
        /// Yeni mekâna gelecekler. Taşınmadan hemen önce seçilir (CityMap.Buy), kaydedilmez.
        readonly List<Worker> coming = new();
        public void Bring(IEnumerable<Worker> who)
        {
            coming.Clear();
            if (who != null) foreach (var w in who) foreach (var x in Together(w)) if (!coming.Contains(x)) coming.Add(x); // ekip bölünmez (#941)
        }

        /// Seçilmeyen, eski mekânda masasının başında kalır. Gelenin masası yoktur: numarası eski salonun masasıydı.
        public override void MovingOut(VenueData old)
        {
            Remember(Data.workers.Find(w => w.who == Worker.Hasan));
            old.people.AddRange(Data.workers.FindAll(w => !coming.Contains(w)));
            Data.workers.RemoveAll(w => !coming.Contains(w));
            foreach (var w in Data.workers) w.table = 0;
            coming.Clear();
        }

        public override void MovedIn()
        {
            Data.pools.Clear(); // adaylar yeniden çekilir
            Data.crew = new(); // teklifin maaşı eski mekâna göreydi
            foreach (var w in Data.workers) w.wage = WageFor(w, w.skill, Tier);
            GiveApprentice();
            Changed?.Invoke();
        }

        public override void DayStart()
        {
            foreach (var r in StaffTuning.Roles) if (r != Role.Cashier || Desks().Count > 0) Morning(r); // bankosuz salonda kasiyer aranmaz
            CrewMorning();
            Changed?.Invoke();
        }

        void GiveApprentice()
        {
            if (Data.gotApprentice || G.Venue == null) return;
            var w = NewWorker(Role.Dealer, 1);
            w.apprentice = true;
            w.wage = StaffTuning.ApprenticeWageOf(Tier);
            w.loyalty = StaffTuning.ApprenticeLoyalty;
            w.hired = G.Night;
            Data.workers.Add(w);
            Data.gotApprentice = true;
        }

        // ---------- adaylar ----------
        public IReadOnlyList<Worker> Pool(Role r) => PoolOf(r).list;

        string KeyOf(Role r) => r == Role.Singer && NeedsPianist ? "Pianist" : r.ToString();

        Candidates PoolOf(Role r)
        {
            string key = KeyOf(r);
            var pool = Data.pools.Find(p => p.role == key);
            if (pool == null)
            {
                pool = new Candidates { role = key };
                Data.pools.Add(pool);
                Refill(pool, r);
            }
            else if (!pool.filled && pool.list.Count < StaffTuning.Candidates) Refill(pool, r);
            return pool;
        }

        /// Sabah boş yerler dolar. Boş yer yoksa yalnız en eski aday gider, yerine yenisi gelir: iyi aday bedavaya her gün aranmasın,
        /// ama hızlı büyüyen salon da krupiyesiz kalmasın (#593). Hepsini değiştirmek ilan ister.
        void Morning(Role r)
        {
            var old = Data.pools.Find(p => p.role == KeyOf(r));
            if (old != null)
            {
                if (old.list.Count >= StaffTuning.Candidates) old.list.RemoveAt(0);
                old.filled = false;
            }
            Pool(r);
        }

        void Refill(Candidates pool, Role r)
        {
            if (r == Role.Singer) pool.list.RemoveAll(w => w.pianist != NeedsPianist);
            while (pool.list.Count < StaffTuning.Candidates) pool.list.Add(NewWorker(r, FreeSkill(pool)));
            pool.filled = true;
        }

        /// Sahnede şarkıcı var, piyanist aranıyor.
        bool NeedsPianist => Data.workers.Exists(w => w.Role == Role.Singer && !w.pianist);

        /// Havuzdaki diğer adaylarda olmayan bir yetenek.
        int FreeSkill(Candidates pool)
        {
            var free = new List<int>();
            for (int s = 1; s <= StaffTuning.MaxLevel; s++) if (!pool.list.Exists(w => w.skill == s)) free.Add(s);
            return free[G.Dice("skill" + Data.nextId).Next(free.Count)];
        }

        Worker NewWorker(Role r, int skill)
        {
            var dice = G.Dice("hire" + Data.nextId);
            var w = new Worker { id = Data.nextId++, role = r.ToString(), skill = skill, wage = StaffTuning.Wage(r, skill, Tier), pianist = r == Role.Singer && NeedsPianist };
            w.loyalty = dice.Next(StaffTuning.HireLoyaltyMin, StaffTuning.HireLoyaltyMax + 1);
            w.look = dice.Next();
            FreeFace(w);
            w.name = FreeName(dice, w.MakeLook());
            return w;
        }

        /// Çakışan yüz kendi zarıyla değişir (#1143): yetenek, sadakat, maaş ve ad aynı kalır. Kadrosu küçük işte herkes başka olamaz;
        /// o zaman ekipten birine benzeyebilir ama aynı listedeki adaya benzemez. O da bulunmazsa son çıkan kalır.
        void FreeFace(Worker w)
        {
            static string Face(Worker x) => PersonCast.Of(x.MakeLook());
            var list = Data.pools.Find(p => p.role == KeyOf(w.Role))?.list.Select(Face).ToList() ?? new();
            var team = Data.workers.Concat(Data.crew ?? new()).Where(x => x.role == w.role).Select(Face).ToList();
            var dice = G.Dice("face" + w.id);
            int? spare = null;
            for (int i = 0; i < FaceTries; i++)
            {
                string face = Face(w);
                if (!list.Contains(face)) { if (!team.Contains(face)) return; spare ??= w.look; }
                w.look = dice.Next();
            }
            if (spare is { } look) w.look = look;
        }
        const int FaceTries = 40;

        bool Taken(string name) => Data.workers.Exists(w => w.name == name) || Data.crew?.Exists(w => w.name == name) == true || G.Core.past.Exists(v => v.people.Exists(w => w.name == name)) || G.Find<OldVenues>()?.Data.bought.Exists(v => v.people.Exists(w => w.name == name)) == true || Data.pools.Exists(p => p.list.Exists(w => w.name == name));

        string FreeName(System.Random dice, Look look)
        {
            var (gender, age) = PersonCast.ProfileOf(look);
            var pool = StaffTuning.NamesFor(gender, age);
            var free = new List<string>();
            foreach (var n in pool) if (!Taken(n)) free.Add(n);
            if (free.Count == 0)
            {
                pool = StaffTuning.NamesFor(gender);
                foreach (var n in pool) if (!Taken(n)) free.Add(n);
            }
            if (free.Count > 0) return free[dice.Next(free.Count)];

            // aynı cinsiyetteki adlar biterse numara eklenir
            var basePool = StaffTuning.NamesFor(gender, age);
            string name = basePool[dice.Next(basePool.Length)];
            int i = 2;
            while (Taken($"{name} {i}")) i++;
            return $"{name} {i}";
        }

        /// Yeni adaylar. Para yetmezse hiçbir şey değişmez.
        public bool Refresh(Role r)
        {
            int price = StaffTuning.RefreshPriceOf(Tier);
            if (G.Cash < price) return false;
            G.Add(Stat.Cash, -price, "Job ad");
            var pool = PoolOf(r);
            pool.list.Clear();
            pool.filled = false;
            Refill(pool, r);
            Changed?.Invoke();
            return true;
        }

        // ---------- işe alma, atama ----------
        /// null: işe alınabilir.
        public string WhyLocked(Role r)
        {
            var hall = G.Venue?.hall;
            int bars = hall?.items.FindAll(i => Bars.Is(i.type)).Count ?? 0;
            if (r is Role.Doorman or Role.Manager && (G.Venue?.tier ?? 1) < 2) return "Opens at venue 2";
            if (r == Role.Bartender && bars == 0) return "Needs a bar";
            if (r == Role.Singer)
            {
                var stages = hall?.items.FindAll(i => i.type == "stage");
                if (stages is not { Count: > 0 }) return "Needs a stage";
                if (stages.TrueForAll(i => G.OutOfUse(i) == Rooms.OpensLater)) return Rooms.OpensLater; // yapılan sahnede bu gece kimse çıkmaz, maaşı boşa gider (#1236)
            }
            if (r == Role.Accountant && G.Value(SafeRoom) <= 0) return Rooms.Unfinished(RoomKind.Vault) ? Rooms.OpensLater : "Needs a vault";
            if (r == Role.Cashier && Desks().Count == 0) return "Needs a cash desk";
            int max = r == Role.Bartender ? bars : r == Role.Cashier ? AllWindows() : StaffTuning.Max(r);
            return Count(r) >= max ? "You have enough" : null;
        }

        /// Havuzdaki en ucuz krupiye adayının bedeli; havuz yoksa 1. seviye krupiye bedeli.
        int CheapestDealerFee()
        {
            var pool = Data.pools.Find(p => p.role == KeyOf(Role.Dealer));
            if (pool == null || pool.list.Count == 0) return StaffTuning.HireFee(Role.Dealer, 1, Tier);
            int min = int.MaxValue;
            foreach (var c in pool.list) min = Mathf.Min(min, StaffTuning.HireFee(Role.Dealer, c.skill, Tier));
            return min;
        }

        /// Hiç krupiye yokken ve kasa en ucuz krupiyeye (ilk gece rehberinde bu adaya) yetmezken krupiye bedavadır:
        /// parasız oyuncu kilitlenmez ama parası varken tüm krupiyeleri kovup bedava aday çekme açığı kapanır.
        bool FreeEmergencyDealer(int fee) => Count(Role.Dealer) == 0 && G != null &&
            (G.Cash < CheapestDealerFee() || G.Find<FirstNight>()?.Guiding == true && G.Cash < fee);

        /// İşe alım bedeli. Hiç krupiye yokken yalnız kasa yetmiyorsa bedavadır.
        public int HireFee(Worker w)
        {
            if (w == null) return 0;
            int fee = StaffTuning.HireFee(w.Role, w.skill, Tier);
            return w.Role == Role.Dealer && FreeEmergencyDealer(fee) ? 0 : fee;
        }

        /// null: bu aday işe alınabilir.
        public string WhyCannotHire(Role r, int index)
        {
            if (WhyLocked(r) is { } why) return why;
            var pool = PoolOf(r);
            if (index < 0 || index >= pool.list.Count) return "No candidate";
            int fee = HireFee(pool.list[index]);
            return fee > 0 && G.Cash < fee ? "Not enough cash" : null;
        }

        /// Başlangıç bedelini ödeyerek adayı işe alır. Alınamıyorsa null. Yeni krupiye boş masa varsa hemen oturur.
        public Worker Hire(Role r, int index)
        {
            if (WhyCannotHire(r, index) != null) return null;
            int fee = HireFee(PoolOf(r).list[index]);
            if (fee > 0) G.Add(Stat.Cash, -fee, "Hiring fee");
            return Take(r, index, true);
        }

        /// Boş masalar için toplu 1. seviye krupiye alımının özeti: masa sayısı, toplam başlangıç bedeli ve gecelik toplam maaş.
        public (int count, int cost, int wages) BulkDealerSummary()
        {
            int count = DealerVacancies().Count;
            if (count <= 0) return (0, 0, 0);
            int fee = StaffTuning.HireFee(Role.Dealer, 1, Tier);
            bool firstFree = Count(Role.Dealer) == 0 && G != null && G.Cash < fee;
            int cost = firstFree ? (count - 1) * fee : count * fee;
            int wages = count * StaffTuning.Wage(Role.Dealer, 1, Tier);
            return (count, cost, wages);
        }

        /// Boş masalara toplu krupiye neden alınamaz; alınabilirse null.
        public string WhyCannotHireDealers()
        {
            if (WhyLocked(Role.Dealer) is { } why) return why;
            var (count, cost, _) = BulkDealerSummary();
            if (count <= 0) return "No empty tables";
            return cost > 0 && G.Cash < cost ? "Not enough cash" : null;
        }

        /// Eksik her yer için havuz dışından bir krupiye alır.
        public int HireDealersForEmptyTables()
        {
            if (WhyCannotHireDealers() != null) return 0;
            var empty = DealerVacancies();
            var (_, cost, _) = BulkDealerSummary();
            if (cost > 0) G.Add(Stat.Cash, -cost, "Hiring fee");
            foreach (var table in empty)
            {
                var w = NewWorker(Role.Dealer, 1);
                w.hired = G.Night;
                w.table = table.id;
                Data.workers.Add(w);
            }
            Changed?.Invoke();
            return empty.Count;
        }

        /// Kilitleri ve bedeli yok sayar, kimseyi masaya oturtmaz; F1 menüsü ve testler için.
        public Worker ForceHire(Role r)
        {
            var pool = PoolOf(r);
            if (pool.list.Count > 0) return Take(r, 0);
            var w = NewWorker(r, G.Dice("skill" + Data.nextId).Next(1, StaffTuning.MaxLevel + 1));
            w.hired = G.Night;
            Data.workers.Add(w);
            Changed?.Invoke();
            return w;
        }

        /// Hasan Amca ayrılırken yeteneği, zammı ve sadakati saklanır: dönünce kaldığı yerden sürer (#593).
        void Remember(Worker w)
        {
            if (w?.who == Worker.Hasan) Data.hasan = new Worker { who = w.who, role = w.role, skill = w.skill, loyalty = w.loyalty, raise = w.raise };
        }
        Worker OldHasan => Data.hasan?.who == Worker.Hasan ? Data.hasan : null;

        /// Hasan Amca bugün işe girse gecelik maaşı.
        public int HasanWage => OldHasan is { } old ? WageFor(old, old.skill, Tier) : StaffTuning.Wage(Role.Waiter, HasanTuning.Skill, Tier);

        /// Hasan Amca garson olarak işe girer. Daha önce çalıştıysa kaldığı yerden başlar. Garson alınamıyorsa null.
        public Worker HireHasan()
        {
            if (WhyLocked(Role.Waiter) != null) return null;
            var old = OldHasan;
            var w = NewWorker(Role.Waiter, old?.skill ?? HasanTuning.Skill);
            w.who = Worker.Hasan;
            w.name = "Hasan Amca";
            w.loyalty = old?.loyalty ?? HasanTuning.Loyalty;
            w.raise = old?.raise ?? 0;
            w.wage = HasanWage;
            w.hired = G.Night;
            Data.workers.Add(w);
            Changed?.Invoke();
            return w;
        }

        /// Rakipten ayartılan krupiye (#939): adı ve yüzüyle gelir, boş masa varsa oturur.
        internal Worker TakeStar(string name, int look, int skill, int loyalty, int raise)
        {
            var w = NewWorker(Role.Dealer, skill);
            (w.name, w.look, w.loyalty, w.raise, w.hired) = (name, look, loyalty, raise, G.Night);
            w.wage = WageFor(w, skill, Tier);
            if (EmptyTables() is { Count: > 0 } empty) w.table = empty[0].id;
            Data.workers.Add(w);
            Changed?.Invoke();
            return w;
        }

        Worker Take(Role r, int index, bool seat = false)
        {
            var pool = PoolOf(r);
            if (index < 0 || index >= pool.list.Count) return null;
            var w = pool.list[index];
            pool.list.RemoveAt(index);
            w.hired = G.Night;
            if (seat && r == Role.Dealer && EmptyTables() is { Count: > 0 } empty) w.table = empty[0].id;
            if (seat && r == Role.Cashier && OpenDesk() is { } desk) w.table = desk.id;
            if (seat && r == Role.Guard && SecurityRoom.DeskOf(G) is { } cameras && WatcherOf(cameras.id) == null) w.table = cameras.id;
            Data.workers.Add(w);
            Changed?.Invoke();
            return w;
        }

        public void Fire(Worker w) => Remove(w, true);

        internal void RecordFiring(Worker w)
        {
            if (w.who != Worker.Hasan) RememberedName.Add(Data.fired ??= new(), w.name, G.Night);
            if (w.hired < G.Night) G.Find<Rivals>()?.TakeIn(w); // bir gece bile çalışmayan rakibe geçmez (#840)
        }

        internal void Remove(Worker w, bool fired = false)
        {
            if (!Leave(w)) return;
            if (fired) RecordFiring(w);
            if (followed.Count > 0) Hud.I?.Toast($"{Names(followed)} left with {w.name}");
            if (w.Role != Role.Dealer && followed.Find(x => x.Role == Role.Dealer) is { } dealer) w = dealer; // aşağıdaki kilit giden krupiyeye bakar
            // Son krupiye aynı gün kovulup havuz boşaldıysa aynı kişi geri konur: yeni aday üretmeden kilitlenme önlenir.
            if (!w.apprentice && w.hired == G.Night && w.Role == Role.Dealer && Count(Role.Dealer) == 0)
            {
                var pool = PoolOf(Role.Dealer);
                if (pool.list.Count == 0)
                {
                    w.table = 0;
                    if (w.crew != 0) (w.crew, w.raise, w.wage) = (0, 0, StaffTuning.Wage(w.Role, w.skill, Tier)); // artık tek başına bir aday
                    pool.list.Add(w);
                }
            }
            Changed?.Invoke();
        }

        /// itemId 0: masadan al. Masadaki eski krupiye boşa çıkar.
        public void Assign(Worker dealer, int itemId)
        {
            if (dealer?.Role == Role.Cashier) { SeatAtDesk(dealer, itemId); return; }
            if (dealer?.Role == Role.Guard) { SeatAtCameras(dealer, itemId); return; }
            if (dealer == null || dealer.Role != Role.Dealer) return;
            SetDealer(dealer, itemId);
            Changed?.Invoke();
        }

        void SetDealer(Worker dealer, int itemId)
        {
            if (itemId != 0 && dealer.table != itemId)
            {
                var d = G.Venue?.hall.items.Find(x => x.id == itemId);
                var there = DealersOf(itemId);
                int slots = d == null ? 1 : DealerSlots(d);
                if (there.Count >= slots) there[0].table = 0;
                // Kayıtta masadaki atama sırasını koru.
                if (slots > 1 && there.Count > 0)
                {
                    var workers = Data.workers;
                    int i = workers.IndexOf(dealer), j = workers.IndexOf(there[^1]);
                    if (i >= 0 && i < j) (workers[i], workers[j]) = (workers[j], workers[i]);
                }
            }
            dealer.table = itemId;
        }

        static int DealerSlots(ItemData d) => GamePacks.Of(d.type)?.Dealers ?? 1;
        public List<Worker> DealersOf(int id) => id == 0 ? new() : Data.workers.FindAll(w => w.Role == Role.Dealer && w.table == id);
        public static int MissingDealers(ItemData d, List<Worker> workers)
        {
            if (!NeedsDealer(d)) return 0;
            int left = DealerSlots(d);
            if (d.id == 0) return left;
            foreach (var w in workers)
            {
                if (w.table != d.id || w.Role != Role.Dealer) continue;
                if (--left == 0) break;
            }
            return left;
        }
        public bool HasDealers(ItemData d) => MissingDealers(d, Data.workers) == 0;

        public Worker DealerOf(int itemId) => itemId == 0 ? null : Data.workers.Find(w => w.Role == Role.Dealer && w.table == itemId);

        // ---------- kamera masası (#993) ----------
        /// Kamera masasındaki fedai. Krupiye gibi Worker.table masanın numarasıdır.
        public Worker WatcherOf(int desk) => desk == 0 ? null : Data.workers.Find(w => w.Role == Role.Guard && w.table == desk);
        /// Ekranların başında mı? Öyleyse kapıda durmaz: kavgaya, hileciye ve soyguncuya koşmaz. Güvenlik puanı sürer.
        public bool Watching(Worker w) => w != null && w.Role == Role.Guard && w.table != 0 && G.Venue?.hall.items.Exists(d => d.id == w.table && SecurityRoom.IsDesk(d)) == true;
        /// Salondaki fedailer: masadaki sayılmaz.
        public int FloorGuards => Data.workers.FindAll(w => w.Role == Role.Guard && !Watching(w)).Count;
        /// O roldeki biri salondaki bir işe gidebilir mi?
        public bool OnFloor(Role r) => r == Role.Guard ? FloorGuards > 0 : Has(r);
        void SeatAtCameras(Worker w, int desk)
        {
            if (desk != 0) foreach (var o in Data.workers) if (o != w && o.Role == Role.Guard && o.table == desk) o.table = 0;
            w.table = desk;
            Changed?.Invoke();
        }

        // ---------- masalar ----------
        /// Krupiyesiz açılmayan masa mı? Hangi oyunların krupiye istediğini hesap tablosu söyler.
        public static bool NeedsDealer(ItemData d) => HouseEdge.NeedsDealer(d.type);

        /// Salondaki krupiyeli masalar, alınış sırasıyla.
        public List<ItemData> Tables()
        {
            var list = G.Venue?.hall.items.FindAll(NeedsDealer) ?? new List<ItemData>();
            list.Sort((a, b) => a.id.CompareTo(b.id));
            return list;
        }

        /// Krupiyesi eksik masalar.
        public List<ItemData> EmptyTables() => Tables().FindAll(d => !HasDealers(d));

        List<ItemData> DealerVacancies()
        {
            var list = new List<ItemData>();
            foreach (var d in Tables())
                for (int left = MissingDealers(d, Data.workers); left > 0; left--) list.Add(d);
            return list;
        }

        /// Boştaki krupiyeleri boş masalara oturtur, en yeteneklisi önce. Kimsenin masası değişmez. Oturanların sayısını döner.
        public int FillTables()
        {
            var tables = Tables();
            var empty = DealerVacancies();
            var free = Data.workers.FindAll(w => w.Role == Role.Dealer && !tables.Exists(d => d.id == w.table)); // satılan masanın krupiyesi de boştadır
            free.Sort((a, b) => a.skill != b.skill ? b.skill.CompareTo(a.skill) : a.id.CompareTo(b.id));
            int n = Mathf.Min(empty.Count, free.Count);
            for (int i = 0; i < n; i++) SetDealer(free[i], empty[i].id);
            if (n > 0) Changed?.Invoke();
            return n;
        }

        /// Eşya neden kapalı? null: çalışıyor. Gece hesabı da bunu okur.
        public override string OutOfUse(ItemData d) =>
            !HasDealers(d) ? (DealerOf(d.id) == null ? "No dealer" : "Needs 2 dealers") :
            Bars.Is(d.type) && !Has(Role.Bartender) ? "No bartender" : null;

        public override int? DealerSkill(ItemData d)
        {
            if (!NeedsDealer(d) || d.id == 0) return null;
            int sum = 0, count = 0;
            foreach (var w in Data.workers)
                if (w.table == d.id && w.Role == Role.Dealer) { sum += w.skill; count++; }
            return count == 0 ? null : Mathf.RoundToInt((float)sum / count);
        }

        public override string WhyClosed()
        {
            var hall = G.Venue?.hall;
            if (hall == null || BoatNight.Tonight) return null;
            bool closed = false;
            foreach (var i in hall.items)
            {
                if (HouseEdge.Of(i.type) == null) continue;
                if (OutOfUse(i) == null) return null; // açık masa ya da slot var
                closed = true;
            }
            return closed ? "Assign a dealer to a table" : null;
        }

        // ---------- sadakat ve yetenek ----------
        public static float Pace(Worker w) => w.Role == Role.Dealer ? 1 : w.loyalty switch
        {
            1 or 2 => .9f,
            5 => 1.05f,
            _ => 1
        };

        public void AddLoyalty(Worker w, int by)
        {
            int before = w.loyalty;
            w.loyalty = Mathf.Clamp(w.loyalty + by, 1, StaffTuning.MaxLevel);
            int diff = w.loyalty - before;
            if (diff != 0) LoyaltyChanged?.Invoke(w, diff);
            Changed?.Invoke();
        }

        /// Çalışanın verilen yetenekteki gecelik maaşı. Çırak 1. yetenekte indirimli başlar, geliştikçe diğerleriyle eşitlenir.
        public static int WageFor(Worker w, int skill) => WageFor(w, skill, CurrentTier);
        public static int WageFor(Worker w, int skill, int tier) =>
            (w.apprentice && skill <= 1 ? StaffTuning.ApprenticeWageOf(tier) : StaffTuning.Wage(w.Role, skill, tier)) + w.raise;

        /// Bir üst yetenekteki gecelik maaş.
        public static int NextWage(Worker w) => w.skill >= StaffTuning.MaxLevel ? w.wage : WageFor(w, w.skill + 1);

        /// Bir yetenek puanı eğitimin bedeli.
        public static int TrainPrice(Worker w) => StaffTuning.TrainPrice(w.Role, w.skill, CurrentTier);

        /// null: çalışan bugün eğitilebilir.
        public string WhyNotTrain(Worker w)
        {
            if (w == null || !Holds(w)) return "Not on your team";
            if (G.Phase != Phase.Day) return "Only by day";
            if (G.Find<FirstNight>()?.Guiding == true) return FirstNight.Later;
            if (w.skill >= StaffTuning.MaxLevel) return "Already at max skill";
            int price = TrainPrice(w);
            return G.Cash < price ? $"{Lang.Money(price - G.Cash)} short" : null;
        }

        /// Çalışanı eğitir: bedeli kasadan düşer, yeteneği ve maaşı artar.
        public bool Train(Worker w)
        {
            if (WhyNotTrain(w) != null) return false;
            G.Add(Stat.Cash, -TrainPrice(w), "Staff training");
            AddSkill(w, 1);
            AddLoyalty(w, StaffTuning.TrainLoyalty);
            return true;
        }

        public void AddSkill(Worker w, int by)
        {
            w.skill = Mathf.Clamp(w.skill + by, 1, StaffTuning.MaxLevel);
            w.wage = WageFor(w, w.skill);
            Changed?.Invoke();
        }

        public void Raise(Worker w, int by)
        {
            w.raise += by;
            w.wage += by;
            Changed?.Invoke();
        }

        /// Maaş ödenemeyen gece: herkes küser, en küskün kişi ayrılabilir. Ayrılanı ya da null döner.
        public Worker Unpaid()
        {
            Worker least = null;
            foreach (var w in Data.workers)
            {
                w.loyalty = Mathf.Max(1, w.loyalty - 1);
                if (least == null || w.loyalty < least.loyalty) least = w;
            }
            if (least != null && least.loyalty == 1 && G.Dice("quit").NextDouble() < StaffTuning.QuitChance)
            {
                Leave(least);
                G.Find<Rivals>()?.TakeIn(least);
            }
            else least = null;
            Changed?.Invoke();
            return least;
        }

        /// Bar çalışanlarının içki gelirine kattığı pay, sınıra kadar. all: sınır olmasaydı.
        public float DrinkBonus(out float all) { all = 0; foreach (var w in Data.workers) all += StaffTuning.DrinkShare(w.Role, w.skill) * Pace(w); return Mathf.Min(all, StaffTuning.DrinksMost); }

        /// İşe alma ekranında, garson ve barmenin altında: şimdi ne kadar ekliyorlar, daha ne kadar ekleyebilirler?
        public string BarNote
        {
            get
            {
                int now = Mathf.RoundToInt(DrinkBonus(out float all) * 100), most = Mathf.RoundToInt(StaffTuning.DrinksMost * 100);
                return all >= StaffTuning.DrinksMost ? $"Your bar staff adds {most}% to drinks. More people will not raise it." : $"Your bar staff adds {now}% to drinks now, {most}% at most.";
            }
        }

        public override void Mods(ModSheet m)
        {
            m.Times(Mod.DrinkIncome, 1 + DrinkBonus(out _), "Bar staff");
            foreach (var w in Data.workers)
            {
                var r = w.Role;
                string why = StaffTuning.Title(r);
                float pace = Pace(w);
                switch (r)
                {
                    case Role.Janitor: m.Add(Mod.Comfort, (StaffTuning.CleanerComfort + StaffTuning.PerSkill * w.skill) * pace, why); break;
                    case Role.Cashier when AtDesk(w): m.Add(Mod.Comfort, (StaffTuning.CashierComfort + StaffTuning.PerSkill * w.skill) * pace, why); break;
                    case Role.Guard: m.Add(Mod.Security, (StaffTuning.GuardSecurity + StaffTuning.PerSkill * w.skill) * pace, why); break;
                    case Role.Doorman: m.Add(Mod.Security, (StaffTuning.DoormanSecurity + StaffTuning.PerSkill * w.skill) * pace, why); break;
                    case Role.Singer when StageRoom.Ready(w):
                        m.Add(Mod.Appeal, ShowNumbers.Appeal(w.skill) * pace, StaffTuning.Title(w));
                        m.Times(Mod.Demand, 1 + (ShowNumbers.Demand(w.skill) - 1) * pace, StaffTuning.Title(w));
                        break;
                    case Role.Accountant: m.Times(Mod.Costs, 1 - StaffTuning.AccountantCosts * w.skill * pace, why); break;
                }
            }
        }
    }
}
