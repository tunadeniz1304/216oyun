using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Bakım fonunun bir seçeneği. share: bozulabilen eşyaların fiyatından her gece ödenen pay. times: arıza ihtimalinin çarpanı.
    /// wear: eşyanın bir gecede yıprandığı puan. Fon yeni eşyada da işe yarasın diye yıpranmayı da yavaşlatır (#541).
    public class FundLevel { public string name; public float share, times; public int wear; }

    /// Yıpranmanın bütün sayıları. Denge işi (#343) yalnız burayı ayarlar.
    /// "Öneri" yazanlar MASTER'da ve kararlarda yok; en küçük makul başlangıç değeridir.
    public static class WearNumbers
    {
        /// Öneri, BALANCE bölüm 4 (standart kalite): eşya her gece bu kadar yıpranır.
        public const int PerNight = 4;
        /// MASTER: dayanıklılık bunun altına inince arıza ihtimali başlar.
        public const int BreaksUnder = 30;
        /// MASTER: bozuk eşyanın tamir bedeli, fiyatın payı. Çalışan eşyada yalnız eksilen kısmı ödenir.
        public const float RepairShare = .2f;
        /// Öneri: bir gecede arıza ihtimali, eşiğin hemen altında ve dayanıklılık sıfırken. Arası düz artar.
        public const float ChanceAtEdge = .1f, ChanceAtZero = .6f;
        /// Eşiğin üstünde de küçük bir pay kalır: düzenli tamir eden oyuncu da ara sıra duran makine ya da kayan çark görsün (#638).
        /// Çark ayrı tutulur, çünkü salonda makineden çok daha az rulet vardır.
        public const float SmallChance = .006f, SmallWheelChance = .02f;
        /// İlk gecelerde bakımlı eşya bozulmaz, oyuncu daha yeni öğreniyor.
        public const int SmallFromNight = 4;
        /// Öneri: arıza gecenin bu saniyeleri arasında gelir. LastStart'tan sonra yenisi başlamaz: bakmaya vakit kalsın.
        public const float From = 6, Until = 50, LastStart = 55;
        /// Öneri: teknisyenin her yetenek puanı arızayı bu kadar azaltır (3 yetenek x0.64, 5 yetenek x0.4).
        public const float TechnicianPerSkill = .12f;
        /// Öneri: teknisyenin tamir süresi, 1 ve 5 yetenekle.
        public const float SlowRepair = 5, FastRepair = 2.5f;
        /// Bakım fonu. Tekil tamirde puan başına fiyatın %0,20'si ödenir. Fon ve tamir birlikte bir gecede fiyatın payı olarak:
        /// None %0,80, Basic %0,70, Full %0,75. Basic en ucuzudur, Full biraz daha pahalıya arızayı yarıya indirir (#638).
        public static readonly FundLevel[] Fund =
        {
            new() { name = "None", share = 0, times = 1, wear = PerNight },
            new() { name = "Basic", share = .001f, times = .6f, wear = PerNight - 1 },
            new() { name = "Full", share = .0035f, times = .3f, wear = PerNight - 2 },
        };
    }

    /// Dayanıklılık: bozulabilen eşya (ItemStats.breaks) her gece yıpranır, eskiyince bozulur, tamir ister. Yıpranma eşyanın kendi kaydındadır (ItemData.wear).
    /// Hangi eşyanın ne zaman duracağına burası karar verir; ikonu, süreyi ve bedeli olaylar gösterir (2.1 ve 2.2, BuildingEvents.cs).
    public partial class Wear : GameSystem<Wear.Save>
    {
        /// fund: WearNumbers.Fund içindeki sıra. night: aşağıdakilerin ölçüldüğü gece. loss: o gece kaç puan yıprandılar. worst, left: en yıpranmış eşya ve kalan dayanıklılığı.
        [Serializable] public class Save { public int fund, night, loss, left; public string worst = ""; }

        public const string Broken = "Broken";
        internal readonly WearLook Look = new();
        public override void MovingOut(VenueData old) => Look.Clear();

        /// Gecenin planından (NightShift) önce: teknisyenin tamir ettiği eşya o geceye yetişsin. Tıklama da masanın kartından (EdgePanel) önce buraya sorulur.
        public override int Order => -5;

        static LayoutData Hall => Game.I?.Venue?.hall;
        /// Ekran eşyanın kopyasını sorabilir; yıpranan, salondaki kaydıdır.
        static ItemData Real(ItemData d) => d.id == 0 ? d : Hall?.items.Find(i => i.id == d.id) ?? d;

        // ---------- sorular ----------
        /// Rulet durmaz, çarkının ayarı kayar.
        public static bool IsWheel(ItemData d) => d.type == "roulette";
        /// 0-100. Bozulmayan eşyada hep 100.
        public static int Durability(ItemData d) => ItemStats.Breaks(d.type) ? 100 - Mathf.Clamp(Real(d).wear, 0, 100) : 100;
        public static bool IsBroken(ItemData d) => ItemStats.Breaks(d.type) && Real(d).broken;
        /// Bozuk eşya çalışmaz: oynanmaz, kapasiteye ve mekânın değerlerine sayılmaz.
        public override string OutOfUse(ItemData d) => IsBroken(d) ? Broken : null;

        /// Bu gece bozulma ihtimali (0-1). Rulette çarkın kayma ihtimali.
        public float Chance(ItemData d)
        {
            int left = Durability(d);
            if (!ItemStats.Breaks(d.type)) return 0;
            if (left >= WearNumbers.BreaksUnder) return G.Night < WearNumbers.SmallFromNight ? 0 : (IsWheel(d) ? WearNumbers.SmallWheelChance : WearNumbers.SmallChance) * G.Value(Mod.Breakdown);
            float worn = (WearNumbers.BreaksUnder - left) / (float)WearNumbers.BreaksUnder;
            return Mathf.Clamp01(Mathf.Lerp(WearNumbers.ChanceAtEdge, WearNumbers.ChanceAtZero, worn) * G.Value(Mod.Breakdown));
        }

        // ---------- tamir ----------
        /// Eşyanın dün geceki boyu geçerlidir (basis): sırayı kısaltıp ucuza tamir etmek, sonra uzatmak olmasın.
        /// Bozuksa tam bedel, çalışıyorsa yıprandığı kadar: %96 durumdaki $3.000'lık rulet $24.
        public static int RepairPrice(ItemData d)
        {
            float worn = IsBroken(d) ? 1 : (100 - Durability(d)) / 100f;
            return Mathf.CeilToInt(Mathf.Max(ItemStats.Price(Real(d)), Real(d).basis) * WearNumbers.RepairShare * worn - .001f);
        }

        /// Gündüz neden tamir edilemiyor? Edilebiliyorsa null.
        public string WhyNot(ItemData d)
        {
            if (G.Phase != Phase.Day) return "Only by day";
            if (G.Find<FirstNight>()?.Guiding == true) return FirstNight.Later;
            if (Durability(d) >= 100 && !IsBroken(d)) return "Nothing to repair";
            int price = RepairPrice(d);
            return G.Cash < price ? $"{Lang.Money(price - G.Cash)} short" : null;
        }

        /// Parasını öder, eşya yeni gibi olur. Yapılamıyorsa hiçbir şey değişmez.
        /// Tamir geri alma listesindeki eski hâllere de işlenir: önceki hamleler geri alınır, parası ödenen tamir kalır.
        public bool Repair(ItemData d)
        {
            if (d.id == 0 || WhyNot(d) != null) return false;
            if (BuildController.I) BuildController.I.Cancel(); // elde taşınan eşya eski hâliyle geri konmasın
            d = Real(d);
            int price = RepairPrice(d);
            int id = d.id;
            if (World.I && World.I.data == Hall) World.I.Extend(l => { if (l.items.Find(i => i.id == id) is { } old) Mend(old); });
            else Mend(d);
            G.Add(Stat.Cash, -price, "Repairs");
            return true;
        }

        /// Tamir bekleyen bozuk ya da yıpranmış eşyalar. Yerleşmiş teknisyen bozukları bedava onardığı için o varsa bozuklar hariç tutulur.
        public List<ItemData> Repairable()
        {
            var list = new List<ItemData>();
            if (Hall == null) return list;
            bool tech = HasTechnician;
            foreach (var d in Hall.items)
            {
                if (!ItemStats.Breaks(d.type)) continue;
                bool broken = IsBroken(d);
                if (broken && tech) continue;
                if (broken || Durability(d) < 100) list.Add(d);
            }
            return list;
        }

        /// Toplu tamirin toplam bedeli.
        public int RepairAllPrice() => RepairAllPrice(Repairable());
        static int RepairAllPrice(List<ItemData> list) { int total = 0; foreach (var d in list) total += RepairPrice(d); return total; }

        /// Gündüz toplu tamir neden yapılamıyor? Yapılabiliyorsa null.
        public string WhyNotRepairAll()
        {
            if (G.Phase != Phase.Day) return "Only by day";
            if (G.Find<FirstNight>()?.Guiding == true) return FirstNight.Later;
            var list = Repairable();
            if (list.Count == 0) return "Nothing to repair";
            int price = RepairAllPrice(list);
            return G.Cash < price ? $"{Lang.Money(price - G.Cash)} short" : null;
        }

        /// Bozuk ve yıpranmış tüm eşyaları tek seferde tamir eder. Geri alma geçmişi korunur, tamir geri alınmaz. Tamir edilen eşya sayısını döner.
        public int RepairAll()
        {
            if (WhyNotRepairAll() != null) return 0;
            var list = Repairable();
            int price = RepairAllPrice(list);
            var ids = new HashSet<int>();
            foreach (var d in list) ids.Add(d.id);
            if (BuildController.I) BuildController.I.Cancel();
            if (World.I && World.I.data == Hall) World.I.Extend(l => { foreach (var old in l.items) if (ids.Contains(old.id)) Mend(old); });
            else foreach (var d in list) Mend(d);
            G.Add(Stat.Cash, -price, "Repairs");
            return list.Count;
        }

        static void Mend(ItemData d)
        {
            d.wear = 0;
            d.broken = false;
        }

        /// Gece sürerken: eşya durur ya da yeniden çalışır, gecenin hesabı da bunu görür.
        internal void Stop(ItemData d) => VenueStats.DuringNight(G, () => d.broken = true);
        internal void Fix(ItemData d) => VenueStats.DuringNight(G, () => Mend(d));

        // ---------- teknisyen ----------
        /// En az bir gece çalışmış teknisyen var mı? Gündüz yeni alınan bütün salonu bedava tamir edemesin (#546).
        bool HasTechnician => G.Find<Staff>()?.HasSettled(Role.Technician) == true;

        /// Teknisyen kalan bozuklara kapılar açılmadan bakar. Tamir ettiklerini döndürür.
        List<ItemData> RepairsLeft()
        {
            var done = new List<ItemData>();
            if (Hall == null || !HasTechnician) return done;
            foreach (var d in Hall.items)
            {
                if (!IsBroken(d)) continue;
                Mend(d);
                done.Add(d);
            }
            return done;
        }

        /// Teknisyenin bir tamiri kaç saniye sürer? En usta olana göre.
        public static float WorkSeconds(Game g)
        {
            float best = float.PositiveInfinity;
            if (g.Find<Staff>() is { } staff)
                foreach (var w in staff.All)
                    if (w.Role == Role.Technician)
                    {
                        float seconds = Mathf.Lerp(WearNumbers.SlowRepair, WearNumbers.FastRepair, (w.skill - 1) / (StaffTuning.MaxLevel - 1f));
                        best = Mathf.Min(best, seconds / Staff.Pace(w));
                    }
            return float.IsPositiveInfinity(best) ? WearNumbers.SlowRepair : best;
        }

        static readonly List<Vector2> path = new();
        /// Boşta ve oraya yürüyebilen bir teknisyen var mı? Varsa iş bedavadır: maaşı zaten ödeniyor. Ekransız oyunda (test, denge botu) işe alınmış olması yeter.
        public static bool TechnicianCanGo(Game g, Live e) => CanGo(g, Role.Technician, e);
        /// Bu işten biri boşta mı, olayın yanına yürüyebilir mi? Ekran yoksa çalışıyor olması yeter.
        public static bool CanGo(Game g, Role role, Live e)
        {
            if (g.Find<Staff>() is not { } staff) return false;
            if (!Crowd.I || !World.I) return staff.OnFloor(role);
            var nav = World.I.nav;
            var to = new Vector2(e.At.x, e.At.z);
            return staff.Nearest(role, to) is { } a && a && nav.Nearest(to, 2.5f, out var at, Mathf.Max(1, nav.Region(Crowd.I.DoorInside))) && nav.FindPath(a.Pos, at, path);
        }

        // ---------- bakım fonu ----------
        public int Level => Mathf.Clamp(Data.fund, 0, WearNumbers.Fund.Length - 1);
        /// Bir seçeneğin gecelik bedeli: bozulabilen eşyaların fiyatı kadar büyür.
        public static int FundCost(FundLevel level)
        {
            int sum = 0;
            if (Hall != null) foreach (var d in Hall.items) if (ItemStats.Breaks(d.type)) sum += ItemStats.Price(d);
            return sum == 0 || level.share == 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(sum * level.share));
        }
        /// Eşyalar bu gece kaç puan yıpranır?
        public int NightlyWear => WearNumbers.Fund[Level].wear;
        /// Bu gece ödenecek bakım fonu. Giderleri toplayan iş (#316) buradan okur.
        public int FundTonight => BoatNight.Tonight ? 0 : FundCost(WearNumbers.Fund[Level]);

        /// Ayarlanamıyorsa nedeni, ayarlandıysa null.
        public string SetFund(int level)
        {
            if (G.Phase != Phase.Day) return "Only by day";
            if (G.Find<FirstNight>()?.Guiding == true) return FirstNight.Later;
            Data.fund = Mathf.Clamp(level, 0, WearNumbers.Fund.Length - 1);
            return null;
        }

        /// Arıza ihtimalini azaltanlar. Yedek parçanın payını StaffTrouble yazar (3.5).
        public override void Mods(ModSheet m)
        {
            m.Times(Mod.Breakdown, WearNumbers.Fund[Level].times, "Maintenance fund");
            if (G.Find<Staff>() is not { } staff) return;
            foreach (var w in staff.All) if (w.Role == Role.Technician) m.Times(Mod.Breakdown, 1 - WearNumbers.TechnicianPerSkill * w.skill * Staff.Pace(w), StaffTuning.Title(w.Role));
        }

        // ---------- akış ----------
        /// Bu gece bozulacaklar: saniye, eşya ve kapılar açılırkenki yıpranması.
        readonly List<(float at, int id, int wear)> planned = new();
        /// Şu an başlatılan arızanın eşyası; olay (2.1, 2.2) yerini buradan öğrenir. F1'den gelen olayda 0.
        internal int Due { get; private set; }

        public override void DayStart()
        {
            planned.Clear();
            Say(RepairsLeft());
        }

        public override void NightStart()
        {
            planned.Clear();
            RepairsLeft(); // en az bir gece çalışmış teknisyen kalan bozuklara bakar
            if (G.Skipping || Hall == null || G.OnBoat) return; // atlanan gecede kimse bakamaz: arıza çıkmaz, yalnız yıpranır
            foreach (var d in Hall.items)
            {
                if (IsBroken(d)) continue;
                float chance = Chance(d);
                if (chance <= 0) continue;
                var dice = G.Dice("wear" + d.id);
                double pick = dice.NextDouble();
                float at = Mathf.Lerp(WearNumbers.From, WearNumbers.Until, (float)dice.NextDouble());
                if (pick < Fatigue.Odds(chance, at)) planned.Add((at, d.id, d.wear));
            }
            planned.Sort((a, b) => a.at.CompareTo(b.at));
        }

        public override void Tick(float dt)
        {
            if (planned.Count == 0) return;
            if (G.Skipping || G.Clock > WearNumbers.LastStart) { planned.Clear(); return; }
            var events = G.Find<Events>();
            if (events == null) return;
            for (int i = 0; i < planned.Count && planned[i].at <= G.Clock; i++)
            {
                var d = Hall.items.Find(x => x.id == planned[i].id);
                if (d == null || G.OutOfUse(d) != null || d.wear < planned[i].wear) { planned.RemoveAt(i--); continue; } // çalışmayan ve bu gece yenilenen bozulmaz
                Due = d.id;
                bool started = events.Start(IsWheel(d) ? "2.2" : "2.1") != null;
                Due = 0;
                if (started) planned.RemoveAt(i--); // başlamadıysa aynı olay sürüyordur, sırasını bekler
            }
        }

        public override void NightEnd(NightReport report)
        {
            planned.Clear();
            if (Hall == null || G.OnBoat) return; // salon kapalıydı, yıpranmadı
            if (FundTonight is var cost && cost > 0) G.Add(Stat.Cash, -cost, "Maintenance");
            var tired = new List<ItemData>(); // arıza sınırının altına bu gece inenler
            foreach (var d in Hall.items)
            {
                if (!ItemStats.Breaks(d.type) || d.broken) continue;
                bool fine = Durability(d) >= WearNumbers.BreaksUnder;
                d.wear = Mathf.Min(100, d.wear + NightlyWear);
                if (fine && Durability(d) < WearNumbers.BreaksUnder) tired.Add(d);
            }
            if (tired.Count == 1) report.notes.Add($"The {ItemNames.InText(tired[0])} is worn out and can break down. Repair it by day.");
            else if (tired.Count > 1) report.notes.Add($"{tired.Count} things are worn out and can break down. Repair them by day.");
            var worst = Worst(d => true);
            (Data.night, Data.loss, Data.left, Data.worst) = (report.night, NightlyWear, worst == null ? 0 : Durability(worst), worst == null ? "" : ItemNames.InText(worst));
        }

        /// Raporda Upkeep'in altındaki satır: o gece ne kadar yıprandılar, en kötüsü hangisi? Başka gecenin raporuysa ya da yıpranan yoksa null.
        public string ReportLine(NightReport r) =>
            Data.night == r.night && !string.IsNullOrEmpty(Data.worst) ? $"Durability -{Data.loss}% tonight. Most worn: {Data.worst}, {Data.left}%" : null;

        /// Gece duran eşyaya tıklandı. Süren olayı yoksa sıradaki sistem bakar.
        public override bool Clicked(PlacedItem item)
        {
            if (G.Find<Events>() is not { } events || LiveOn(item.data.id) is not { } e) return false;
            events.Attend(e);
            return true;
        }
        static Live LiveOn(int id)
        {
            if (id != 0 && Game.I?.Find<Events>() is { } events) foreach (var e in events.Lives) if (e.item == id && e.what is WearEvent) return e;
            return null;
        }
        /// Gece salonda tıklanabilen eşya: oyunlar ve şu an tamir bekleyenler.
        public static bool Clickable(ItemData d) => HouseEdge.Of(d.type) != null || LiveOn(d.id) != null;

        // ---------- deneme ----------
        internal void SetBroken(bool broken)
        {
            if (Hall == null) return;
            VenueStats.DuringNight(G, () =>
            {
                foreach (var d in Hall.items)
                    if (!broken) Mend(d);
                    else if (ItemStats.Breaks(d.type)) d.broken = true;
            });
            Refresh();
        }

        public override void Dev(DevMenu m)
        {
            void Set(int left) { if (Hall == null) return; foreach (var d in Hall.items) if (ItemStats.Breaks(d.type)) d.wear = 100 - left; Refresh(); }
            m.Button("Wear everything to 20", () => Set(20));
            m.Button("Everything like new", () => SetBroken(false));
            m.Button("Repair all", () => { if (WhyNotRepairAll() is { } why) { Hud.I?.Toast(why); return; } int n = RepairAll(); Hud.I?.Toast(n == 1 ? "Repaired 1 item" : $"Repaired {n} items", true); });
            m.Row("Breakdown chance", () => "x" + VenueStats.Number(G.Value(Mod.Breakdown)));
            m.Row("Most worn", () => Worst(d => true) is { } d ? $"{ItemNames.InText(d)} {Durability(d)}%" : "-");
        }
        static void Refresh() { if (World.I && World.I.data == Hall) World.I.ClearUndo(); }

        /// Çalışan ve bozulabilen eşyalardan en yıpranmışı, yoksa null. F1'den gelen arıza buna çıkar.
        internal ItemData Worst(Predicate<ItemData> also)
        {
            ItemData worst = null;
            if (Hall != null)
                foreach (var d in Hall.items)
                    if (ItemStats.Breaks(d.type) && also(d) && G.OutOfUse(d) == null && (worst == null || Durability(d) < Durability(worst))) worst = d;
            return worst;
        }
    }
}
