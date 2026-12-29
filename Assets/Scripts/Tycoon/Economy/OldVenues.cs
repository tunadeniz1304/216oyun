using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Eski mekânın bütün sayıları. Denge işi (#343) burayı ayarlar.
    public static class OldVenueNumbers
    {
        /// Brüt gelir, oradayken son bu kadar gecenin ortalamasıdır.
        public const int Nights = 7;
        /// Müdürle gelen brüt payı: Share + PerSkill × yetenek. 3 yetenekte BALANCE'ın %60'ı.
        public const float Share = .45f, PerSkill = .05f;
        /// KARARLAR: satışta bedelin %60'ı.
        public const float SaleShare = .6f;
        /// Öneri: 1. mekânın küçük salonunda müdür maaşının bu kadarını alır.
        public const float FirstVenueWage = .4f;
        /// Üst üste bu kadar zararlı gecede sorulur.
        public const int Losses = 3;
        /// Krupiyesiz masaya müdürün tuttuğu krupiyenin yeteneği.
        public const int FillSkill = 1;
        /// Açık eski mekân kendi taban ısısının bu kadarını ekler.
        public const float HeatShare = .5f;

        // ---------- satın alınan rakip binası (#848), öneri: Liman, Çarşı, Sahil ----------
        /// Bedel ve gecelik brüt. 3 yetenekli müdürle net $180, $1.350, $4.500: bina kendini 13-14 gecede öder. Kirası yoktur.
        public static readonly int[] BuildingPrice = { 2500, 18000, 60000 }, BuildingGross = { 400, 2500, 8000 };
    }

    /// Arkada kalan bir mekânın hesabı. Salonu ve personeli Core.past'taki VenueData'dadır.
    [Serializable]
    public class OldVenue
    {
        public int tier;
        /// Oradayken son 7 gecenin ortalama brüt geliri.
        public int gross;
        /// Son gece; üst üste zarar.
        public int earned, cost, losses;
        /// Sabah sorulacak.
        public bool ask;
        /// earned ve cost hangi gecenin? 0: sizsiz daha gece geçmedi.
        public int night;
    }

    /// Eski mekânlar: müdürle işletme, satış ve ısı. Ekransız çalışır; ekranı OldVenuesView gösterir.
    public class OldVenues : GameSystem<OldVenues.Save>
    {
        [Serializable]
        public class Save
        {
            /// Oturulan mekânın son gecelerdeki brüt geliri.
            public List<int> days = new();
            /// Aynı gecelerde salondaki eşyanın ve oyunların fiyat toplamı (#985). Eski kayıtta boştur: eksilme sayılmaz.
            public List<int> stock = new(), games = new();
            public List<OldVenue> venues = new();
            /// Satılan mekânların basamağı: haritada "Sold" yazar.
            public List<int> sold = new();
            /// Rakipten alınan binalar (#848). tier: mahallenin basamağı. İçi düzenlenmez: hall boştur, people'da yalnız müdür durur.
            public List<VenueData> bought = new();
            public List<OldVenue> boughtNights = new();
        }

        /// Borç taksiti (38) ve maaştan (40) önce.
        public override int Order => 36;

        /// Müdür tutuldu, çıkarıldı ya da mekân satıldı.
        public event Action Changed;
        /// Taşınma ekranındaki seçim; null: sat. Kayda girmez.
        public Worker Chosen { get; set; }
        /// Taşınma ekranında seçim yapıldı mı? Satmanın geri dönüşü yok: ekran seçilmeden ödetmez (#1140).
        public bool Picked { get; private set; }
        /// Seçim değişti: taşınma ekranı kasayı yeniden yazar.
        public event Action PickChanged;
        public void Pick(Worker manager)
        {
            (Chosen, Picked) = (manager, true);
            PickChanged?.Invoke();
        }
        public void Unpick() => (Chosen, Picked) = (null, false);

        /// Bu kişiler gelirse mekânda kalan kendi müdürünüz. Varsa o yürütür, seçim gerekmez (MovedIn).
        public Worker Stayer(ICollection<Worker> coming)
        {
            if (G.Find<Staff>()?.All is { } all) foreach (var w in all) if (w.Role == Role.Manager && !coming.Contains(w)) return w;
            return null;
        }
        /// Bu kişilerle taşınınca satıştan gelecek para. Satılmıyorsa ya da daha seçilmediyse 0.
        public int SaleOnMove(ICollection<Worker> coming) => Picked && Chosen == null && Stayer(coming) == null ? SalePrice(G.Venue) : 0;
        /// Açık eski mekânların bu geceki ısısı. Heat okur.
        public float HeatTonight { get; private set; }

        /// Müdür adayları. Mekâna göre ödeyeceği maaş: WageAt.
        public IReadOnlyList<Worker> Candidates => G.Find<Staff>()?.Pool(Role.Manager) ?? Array.Empty<Worker>();
        public static Worker ManagerOf(VenueData v) => v.people.Find(w => w.Role == Role.Manager);
        /// Müdür işlettiği mekânın maaşını alır, işe alındığı mekânınkini değil (#592).
        public static int WageAt(VenueData v, Worker manager) =>
            Mathf.RoundToInt(StaffTuning.Wage(Role.Manager, manager.skill, v.tier) * (v.tier == 1 ? OldVenueNumbers.FirstVenueWage : 1));

        public OldVenue Of(int tier) => Data.venues.Find(x => x.tier == tier);
        OldVenue Record(VenueData v)
        {
            var r = Of(v.tier);
            if (r == null) Data.venues.Add(r = new OldVenue { tier = v.tier });
            return r;
        }

        /// Sabah sorulacak ilk mekân. Yoksa null.
        public VenueData Asking => G.Core.past.Find(v => Of(v.tier)?.ask == true);

        /// Haritadaki durum yazısı. Bu basamakta eski mekân hiç yoksa null.
        public string Status(int tier) =>
            Moving.PastOf(tier) is { } v ? ManagerOf(v) != null ? "Runs without you" : "Closed" :
            Data.sold.Contains(tier) ? "Sold" : null;

        // ---------- rakibin binası (#848) ----------
        public VenueData Bought(District d) => Data.bought.Find(v => v.tier == (int)d + 1);
        public OldVenue NightOf(VenueData bought) => Data.boughtNights.Find(x => x.tier == bought.tier);
        public static string StateOf(VenueData v) => ManagerOf(v) != null ? "Runs without you" : "Closed";
        public static int PriceOf(District d) => OldVenueNumbers.BuildingPrice[(int)d];
        public static int BuildingEarns(VenueData v, Worker w) =>
            Mathf.Max(0, Mathf.RoundToInt(OldVenueNumbers.BuildingGross[v.tier - 1] * (OldVenueNumbers.Share + OldVenueNumbers.PerSkill * w.skill) * Staff.Pace(w)));

        /// Neden alınamıyor? null: alınabilir.
        public string WhyNotBuilding(District d) =>
            G.Phase is not (Phase.Day or Phase.Map) || G.Find<Rivals>()?.ForSale(d) != true ? "Not for sale" :
            G.Cash < PriceOf(d) ? $"{Lang.Money(PriceOf(d) - G.Cash)} short" : null;

        public bool BuyBuilding(District d)
        {
            if (WhyNotBuilding(d) != null) return false;
            G.Add(Stat.Cash, -PriceOf(d), Rivals.Name(d));
            G.Find<Rivals>().Leave(d);
            Data.bought.Add(new VenueData { tier = (int)d + 1, name = Rivals.Name(d), moved = G.Night });
            Done();
            return true;
        }

        void RunBuildings(NightReport report, ref float heat)
        {
            foreach (var v in Data.bought)
            {
                var r = NightOf(v);
                if (r == null) Data.boughtNights.Add(r = new OldVenue { tier = v.tier });
                var manager = ManagerOf(v);
                (r.earned, r.cost, r.night) = manager == null ? (0, 0, G.Night) : (BuildingEarns(v, manager), WageAt(v, manager), G.Night);
                if (manager == null) continue;
                G.Add(Stat.Cash, r.earned - r.cost, v.name);
                heat += HeatOf(v);
                if (G.Cash < 0) Unhappy(v, manager, report);
            }
        }

        static float HeatOf(VenueData v) => PoliceNumbers.Venue[v.tier - 1] * PoliceNumbers.Of(VenueDefs.Of(v.tier).district) * OldVenueNumbers.HeatShare;

        // ---------- hesap ----------
        static int Income(NightReport r) => new ReportSheet(r).income.Sum(x => x.amount);
        static int Average(List<int> days) => days.Count == 0 ? 0 : Mathf.RoundToInt((float)days.Average());

        /// Oradayken son gecelerin ortalaması. Oturulan mekânda sayaç boşsa son rapordan, salonda kalan eşya payıyla.
        public int GrossOf(VenueData v)
        {
            if (v != G.Venue) return Of(v.tier)?.gross ?? 0;
            int usual = Data.days.Count > 0 ? Average(Data.days) : G.Report is { } r && r.night >= v.moved ? Income(r) : 0;
            return Mathf.RoundToInt(usual * LeftIn(v.hall));
        }

        /// Salonda kalan pay, 0-1 (#985): son gecelere göre eksilen eşya eski mekânın gelirini aynı oranda düşürür.
        /// Eşyanın ve oyunların payından küçüğü geçerlidir: masaları alıp süsü bırakmak kurtarmaz.
        public float LeftIn(LayoutData hall)
        {
            var (all, games) = PricesOf(hall);
            return Mathf.Min(Part(all, Data.stock), Part(games, Data.games));
        }
        static float Part(int now, List<int> nights) => Average(nights) is > 0 and var usual ? Mathf.Clamp01((float)now / usual) : 1;
        static (int all, int games) PricesOf(LayoutData hall)
        {
            float all = 0, games = 0;
            foreach (var d in hall.items) { float p = Economy.Price(d); all += p; if (HouseEdge.Of(d.type) != null) games += p; }
            return (Mathf.RoundToInt(all), Mathf.RoundToInt(games));
        }
        static void Keep(List<int> nights, int value) { nights.Add(value); if (nights.Count > OldVenueNumbers.Nights) nights.RemoveAt(0); }

        public int EarnedBy(VenueData v, Worker manager) => EarnedBy(v, manager.skill, Staff.Pace(manager));
        public int EarnedBy(VenueData v, int skill, float pace = 1) =>
            Mathf.Max(0, Mathf.RoundToInt(GrossOf(v) * (OldVenueNumbers.Share + OldVenueNumbers.PerSkill * skill) * pace));

        /// Gecelik gider. Müdür yoksa mekân kapalıdır: yalnız kira işler.
        public int CostOf(VenueData v, Worker manager)
        {
            int rent = CostNumbers.Rent[Mathf.Clamp(v.tier, 1, 3) - 1];
            rent += Rooms.RentOfAll(v.hall, v.tier);
            foreach (var r in Rooms.OutsideOf(v.hall, v.tier)) rent += r.rent; // odası olmayan ön yüz (#332) ve lokanta (#935)
            int sum = Mathf.RoundToInt(rent * (G.Find<Building>()?.RentTimesOf(v.tier) ?? 1) * Difficulty.Of(G.Core).rent);
            if (manager == null) return sum;

            sum += WageAt(v, manager);
            foreach (var w in v.people) if (w != manager) sum += w.wage;
            foreach (var d in v.hall.items)
            {
                if (!(d.broken && ItemStats.Breaks(d.type))) sum += ItemStats.Nightly(d);
                for (int left = Staff.MissingDealers(d, v.people); left > 0; left--)
                    sum += StaffTuning.Wage(Role.Dealer, OldVenueNumbers.FillSkill, v.tier);
            }
            return sum;
        }

        public int SalePrice(VenueData v)
        {
            float value = VenueDefs.Of(v.tier).price;
            if (G.Find<Building>()?.RentTimesOf(v.tier) == 0) value += BuildingNumbers.ByTier(BuildingNumbers.BuildingPrice, v.tier);
            return Mathf.RoundToInt(value * OldVenueNumbers.SaleShare);
        }

        // ---------- oyuncunun yaptıkları: yalnız gündüz ya da haritada ----------
        bool CanAct(VenueData v) => G.Phase is Phase.Day or Phase.Map && (G.Core.past.Contains(v) || Data.bought.Contains(v));

        public bool Sell(VenueData v)
        {
            if (!CanAct(v) || Data.bought.Contains(v)) return false;
            Remove(v);
            Done();
            return true;
        }

        /// Müdürsüz mekâna müdür. Aday ya da şimdiki mekândaki müdürünüz.
        public bool Hire(VenueData v, Worker manager)
        {
            if (!CanAct(v) || manager == null || manager.Role != Role.Manager || ManagerOf(v) != null) return false;
            Appoint(v, manager);
            if (Data.bought.Contains(v)) { Done(); return true; }
            var r = Record(v);
            r.losses = 0;
            r.ask = false;
            Done();
            return true;
        }

        /// Müdürü işten çıkar: mekân kapanır.
        public void Dismiss(VenueData v)
        {
            if (!CanAct(v) || ManagerOf(v) is not { } manager) return;
            v.people.Remove(manager);
            G.Find<Staff>()?.RecordFiring(manager);
            Done();
        }

        /// Sabah sorusunun cevabı: kalsın.
        public void Keep(VenueData v)
        {
            var r = Record(v);
            r.losses = 0;
            r.ask = false;
            Done();
        }

        void Done()
        {
            G.Save();
            Changed?.Invoke();
        }

        void Appoint(VenueData v, Worker w)
        {
            if (G.Find<Staff>() is { } staff)
            {
                if (staff.Holds(w)) staff.Remove(w);
                else
                {
                    // aday havuzdan çıkar, aynı kişi ikinci kez tutulamaz
                    foreach (var pool in staff.Data.pools) pool.list.RemoveAll(x => x.id == w.id);
                    w.hired = G.Night;
                }
            }
            w.table = 0;
            v.people.Add(w);
        }

        /// Listeden önce çıkar, sonra para girer: ekran yenilenirken mekân artık yoktur.
        void Remove(VenueData v)
        {
            int price = SalePrice(v);
            G.Core.past.Remove(v);
            Data.venues.RemoveAll(x => x.tier == v.tier);
            if (!Data.sold.Contains(v.tier)) Data.sold.Add(v.tier);
            G.Add(Stat.Cash, price, $"Sold the {v.name.ToLowerInvariant()}");
        }

        // ---------- akış ----------
        public override void NewGame() => Forget();

        /// Bu sistemden önce arkada bırakılmış mekân: kaydı açılır ve ne yapılacağı sorulur.
        public override void Loaded()
        {
            Forget();
            foreach (var v in G.Core.past)
                if (Of(v.tier) == null)
                    Data.venues.Add(new OldVenue { tier = v.tier, gross = v.last is { night: > 0 } last ? Income(last) : 0, ask = true });
        }

        void Forget()
        {
            Unpick();
            HeatTonight = 0;
        }

        public override void MovingOut(VenueData old)
        {
            int gross = GrossOf(old);
            Data.venues.RemoveAll(x => x.tier == old.tier);
            Data.venues.Add(new OldVenue { tier = old.tier, gross = gross });
            Data.sold.Remove(old.tier);
            Data.days.Clear();
            Data.stock.Clear();
            Data.games.Clear();
        }

        /// Az önce bırakılan mekân: kendi müdürünüz kaldıysa o, yoksa seçilen aday, o da yoksa satılır.
        public override void MovedIn()
        {
            var past = G.Core.past;
            if (past.Count > 0 && past[^1].left == G.Night && ManagerOf(past[^1]) == null)
            {
                if (Chosen != null) Appoint(past[^1], Chosen);
                else Remove(past[^1]);
            }
            Unpick();
        }

        public override void NightEnd(NightReport report)
        {
            Keep(Data.days, Income(report));
            if (G.Venue is { } here) { var (all, games) = PricesOf(here.hall); Keep(Data.stock, all); Keep(Data.games, games); }

            float heat = 0;
            foreach (var v in G.Core.past)
            {
                var r = Record(v);
                var manager = ManagerOf(v);
                r.earned = manager == null ? 0 : EarnedBy(v, manager);
                r.cost = CostOf(v, manager);
                r.night = G.Night;
                int net = r.earned - r.cost;
                G.Add(Stat.Cash, net, v.name);
                r.losses = net < 0 ? r.losses + 1 : 0; // binası bizimse kapalı mekân bir şey yitirmez, sorusu da gelmez (#592)
                if (r.losses > 0 && r.losses % OldVenueNumbers.Losses == 0) r.ask = true;
                if (manager == null) continue;

                heat += HeatOf(v);
                if (G.Cash < 0) Unhappy(v, manager, report);
            }
            RunBuildings(report, ref heat);
            HeatTonight = Mathf.Round(heat * Difficulty.Of(G.Core).heat * 10) / 10;
        }

        /// Kasa ekside: müdür küser, zaten en küskünse ayrılır.
        void Unhappy(VenueData v, Worker manager, NightReport report)
        {
            // rakibin binası özel adıyla yazılır
            string at = Data.bought.Contains(v) ? v.name : $"the {v.name.ToLowerInvariant()}";
            if (manager.loyalty > 1)
            {
                manager.loyalty--;
                report.notes.Add($"{manager.name} at {at} lost loyalty, now {manager.loyalty} of {StaffTuning.MaxLevel}. The till was empty.");
                return;
            }
            v.people.Remove(manager);
            report.notes.Add($"{manager.name} quit. {char.ToUpperInvariant(at[0]) + at[1..]} is closed.");
        }

        // ---------- ekran ve deneme ----------
        public override void BuildUI(TycoonHud hud) => OldVenuesView.Attach(hud, this, G);
        public override void MovePanel(VenueDef to, UnityEngine.UIElements.VisualElement panel) => OldVenuesView.MovePanel(this, G, panel);

        public override void Dev(DevMenu m)
        {
            m.Button("Hire a manager for the old venue", () =>
            {
                var v = G.Core.past.Find(x => ManagerOf(x) == null);
                if (v == null || Candidates.Count == 0 || !Hire(v, Candidates[0])) Hud.I.Toast("No closed venue, or not by day");
            });
            m.Button("Let the old manager go", () =>
            {
                var v = G.Core.past.Find(x => ManagerOf(x) != null);
                if (v != null) Dismiss(v);
            });
            m.Button("Three losing nights", () =>
            {
                foreach (var v in G.Core.past)
                {
                    var r = Record(v);
                    r.losses = OldVenueNumbers.Losses;
                    r.ask = true;
                }
            });
        }
    }
}
