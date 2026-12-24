using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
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
            public List<Worker> workers = new();
            public List<Candidates> pools = new();
        }

        [Serializable] public class Candidates { public string role; public List<Worker> list = new(); }

        /// Kasa odası (Rooms yazar): değeri 0'dan büyükse vardır.
        public static readonly Mod SafeRoom = new("Safe room");

        public event Action Changed;

        public IReadOnlyList<Worker> All => Data.workers;
        public bool Has(Role r) => Count(r) > 0;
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
            if (who != null) coming.AddRange(who);
        }

        /// Seçilmeyen, eski mekânda masasının başında kalır. Gelenin masası yoktur: numarası eski salonun masasıydı.
        public override void MovingOut(VenueData old)
        {
            old.people.AddRange(Data.workers.FindAll(w => !coming.Contains(w)));
            Data.workers.RemoveAll(w => !coming.Contains(w));
            foreach (var w in Data.workers) w.table = 0;
            coming.Clear();
        }

        public override void MovedIn()
        {
            Data.pools.Clear(); // adaylar yeniden çekilir
            GiveApprentice();
            Changed?.Invoke();
        }

        public override void DayStart()
        {
            Data.pools.Clear();
            foreach (var r in StaffTuning.Roles) Pool(r);
            Changed?.Invoke();
        }

        void GiveApprentice()
        {
            if (Data.gotApprentice || G.Venue == null) return;
            var w = NewWorker(Role.Dealer, 1);
            w.apprentice = true;
            w.wage = StaffTuning.ApprenticeWage;
            w.loyalty = StaffTuning.ApprenticeLoyalty;
            w.hired = G.Night;
            Data.workers.Add(w);
            Data.gotApprentice = true;
        }

        // ---------- adaylar ----------
        public IReadOnlyList<Worker> Pool(Role r) => PoolOf(r).list;

        Candidates PoolOf(Role r)
        {
            var pool = Data.pools.Find(p => p.role == r.ToString());
            if (pool == null) Data.pools.Add(pool = new Candidates { role = r.ToString() });
            if (r == Role.Singer) pool.list.RemoveAll(w => w.pianist != NeedsPianist); // şarkıcı varsa adaylar piyanisttir
            while (pool.list.Count < StaffTuning.Candidates) pool.list.Add(NewWorker(r, FreeSkill(pool)));
            return pool;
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
            var w = new Worker { id = Data.nextId++, role = r.ToString(), skill = skill, wage = StaffTuning.Wage(r, skill), pianist = r == Role.Singer && NeedsPianist };
            w.loyalty = dice.Next(StaffTuning.HireLoyaltyMin, StaffTuning.HireLoyaltyMax + 1);
            w.look = dice.Next();
            w.name = FreeName(dice);
            return w;
        }

        bool Taken(string name) => Data.workers.Exists(w => w.name == name) || G.Core.past.Exists(v => v.people.Exists(w => w.name == name)) || Data.pools.Exists(p => p.list.Exists(w => w.name == name));

        string FreeName(System.Random dice)
        {
            var free = new List<string>();
            foreach (var n in StaffTuning.Names) if (!Taken(n)) free.Add(n);
            if (free.Count > 0) return free[dice.Next(free.Count)];

            // adlar biterse numara eklenir
            string name = StaffTuning.Names[dice.Next(StaffTuning.Names.Length)];
            int i = 2;
            while (Taken($"{name} {i}")) i++;
            return $"{name} {i}";
        }

        /// Yeni adaylar. Para yetmezse hiçbir şey değişmez.
        public bool Refresh(Role r)
        {
            if (G.Cash < StaffTuning.RefreshPrice) return false;
            G.Add(Stat.Cash, -StaffTuning.RefreshPrice, "Job ad");
            PoolOf(r).list.Clear();
            PoolOf(r); // boşalan havuz yeniden dolar
            Changed?.Invoke();
            return true;
        }

        // ---------- işe alma, atama ----------
        /// null: işe alınabilir.
        public string WhyLocked(Role r)
        {
            var hall = G.Venue?.hall;
            int bars = hall?.items.FindAll(i => i.type == "bar").Count ?? 0;
            if (r is Role.Doorman or Role.Manager && (G.Venue?.tier ?? 1) < 2) return "Opens at venue 2";
            if (r == Role.Bartender && bars == 0) return "Needs a bar";
            if (r == Role.Singer && (hall == null || !hall.items.Exists(i => i.type == "stage"))) return "Needs a stage";
            if (r == Role.Accountant && G.Value(SafeRoom) <= 0) return "Needs a vault";
            int max = r == Role.Bartender ? bars : StaffTuning.Max(r);
            return Count(r) >= max ? "You have enough" : null;
        }

        /// İşe alma ücretsizdir. Alınamıyorsa null. Yeni krupiye boş masa varsa hemen oturur.
        public Worker Hire(Role r, int index) => WhyLocked(r) == null ? Take(r, index, true) : null;

        /// Kilitleri yok sayar, kimseyi masaya oturtmaz; F1 menüsü ve testler için.
        public Worker ForceHire(Role r) => Take(r, 0);

        /// Hasan Amca garson olarak işe girer. Garson alınamıyorsa null.
        public Worker HireHasan()
        {
            if (WhyLocked(Role.Waiter) != null) return null;
            var w = NewWorker(Role.Waiter, HasanTuning.Skill);
            w.who = Worker.Hasan;
            w.name = "Hasan Amca";
            w.loyalty = HasanTuning.Loyalty;
            w.hired = G.Night;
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
            Data.workers.Add(w);
            pool.list.Insert(index, NewWorker(r, FreeSkill(pool)));
            Changed?.Invoke();
            return w;
        }

        public void Fire(Worker w)
        {
            if (Data.workers.Remove(w)) Changed?.Invoke();
        }

        /// itemId 0: masadan al. Masadaki eski krupiye boşa çıkar.
        public void Assign(Worker dealer, int itemId)
        {
            if (dealer == null || dealer.Role != Role.Dealer) return;
            if (itemId != 0) foreach (var w in Data.workers) if (w.table == itemId) w.table = 0;
            dealer.table = itemId;
            Changed?.Invoke();
        }

        public Worker DealerOf(int itemId) => itemId == 0 ? null : Data.workers.Find(w => w.Role == Role.Dealer && w.table == itemId);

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

        /// Başında kimse olmayan masalar.
        public List<ItemData> EmptyTables() => Tables().FindAll(d => DealerOf(d.id) == null);

        /// Boştaki krupiyeleri boş masalara oturtur, en yeteneklisi önce. Kimsenin masası değişmez. Oturanların sayısını döner.
        public int FillTables()
        {
            var tables = Tables();
            var empty = EmptyTables();
            var free = Data.workers.FindAll(w => w.Role == Role.Dealer && !tables.Exists(d => d.id == w.table)); // satılan masanın krupiyesi de boştadır
            free.Sort((a, b) => a.skill != b.skill ? b.skill.CompareTo(a.skill) : a.id.CompareTo(b.id));
            int n = Mathf.Min(empty.Count, free.Count);
            for (int i = 0; i < n; i++) free[i].table = empty[i].id;
            if (n > 0) Changed?.Invoke();
            return n;
        }

        /// Eşya neden kapalı? null: çalışıyor. Gece hesabı da bunu okur.
        public override string OutOfUse(ItemData d) =>
            NeedsDealer(d) && DealerOf(d.id) == null ? "No dealer" :
            d.type == "bar" && !Has(Role.Bartender) ? "No bartender" : null;

        public override int? DealerSkill(ItemData d) => NeedsDealer(d) ? DealerOf(d.id)?.skill : null;

        public override string WhyClosed()
        {
            var hall = G.Venue?.hall;
            if (hall == null) return null;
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
        public void AddLoyalty(Worker w, int by)
        {
            w.loyalty = Mathf.Clamp(w.loyalty + by, 1, StaffTuning.MaxLevel);
            Changed?.Invoke();
        }

        public void AddSkill(Worker w, int by)
        {
            w.skill = Mathf.Clamp(w.skill + by, 1, StaffTuning.MaxLevel);
            if (!w.apprentice) w.wage = StaffTuning.Wage(w.Role, w.skill) + w.raise;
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
            if (least != null && least.loyalty == 1 && G.Dice("quit").NextDouble() < StaffTuning.QuitChance) Data.workers.Remove(least);
            else least = null;
            Changed?.Invoke();
            return least;
        }

        public override void Mods(ModSheet m)
        {
            foreach (var w in Data.workers)
            {
                var r = w.Role;
                string why = StaffTuning.Title(r);
                switch (r)
                {
                    case Role.Waiter: m.Times(Mod.DrinkIncome, 1 + StaffTuning.WaiterDrinks * w.skill, why); break;
                    case Role.Bartender: m.Times(Mod.DrinkIncome, 1 + StaffTuning.BartenderDrinks * w.skill, why); break;
                    case Role.Janitor: m.Add(Mod.Comfort, StaffTuning.CleanerComfort + StaffTuning.PerSkill * w.skill, why); break;
                    case Role.Guard: m.Add(Mod.Security, StaffTuning.GuardSecurity + StaffTuning.PerSkill * w.skill, why); break;
                    case Role.Doorman: m.Add(Mod.Security, StaffTuning.DoormanSecurity + StaffTuning.PerSkill * w.skill, why); break;
                    case Role.Singer when StageRoom.Ready(w):
                        m.Add(Mod.Appeal, ShowNumbers.Appeal(w.skill), StaffTuning.Title(w));
                        m.Times(Mod.Demand, ShowNumbers.Demand(w.skill), StaffTuning.Title(w));
                        break;
                    case Role.Accountant: m.Times(Mod.Costs, 1 - StaffTuning.AccountantCosts * w.skill, why); break;
                }
            }
        }
    }
}
