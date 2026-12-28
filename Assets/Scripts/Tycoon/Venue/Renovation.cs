using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Binaya alınanlar için gerçekten ödenen para, indirim düşülmüş hâliyle. Yalnız içinde oturulan mekânınki tutulur.
    /// Eski kayıtta ve bedava gelende satır yoktur: bedeli bilinmez, ekrana yazılmaz.
    [Serializable] public class PaidList
    {
        [Serializable] public class Line { public string what; public int price; }
        public List<Line> lines = new();
        /// Bugün alınan tadilatlar (#962): ertesi sabaha kadar yarım görünür. Yalnız görüntüdür, etkileri hemen başlar.
        public List<string> half = new();

        public void Add(string what, int price) => lines.Add(new Line { what = what, price = price });
        public int? Of(string what) => lines.Find(l => l.what == what)?.price;
        public int Total { get { int sum = 0; foreach (var l in lines) sum += l.price; return sum; } }
    }

    /// Tadilatlar: satın alma, etkileri ve başka sistemlerin sorusu (Renovation.Has).
    /// Yapılanlar salonun kendi kaydında durur (LayoutData.works): yeni mekân kendi tadilatsız salonuyla başlar, geri almayla bozulmaz.
    public partial class Renovation : GameSystem<PaidList>, IPlumbing
    {
        // ---------- başka sistemlerin okuduğu ----------
        /// Boru patlamasının sıklığı (#324): ihtimali bununla çarp. Eski tesisatta 1'den büyük.
        public static readonly Mod PipeBurst = new("Pipe burst", 1);
        /// Komşu şikâyetinin sıklığı (#324): ihtimali bununla çarp. Duvar onarılınca 1'den küçük.
        public static readonly Mod Complaints = new("Neighbour complaints", 1);
        /// Tadilat bedelinin çarpanı. Hedef ödülü (#326) buraya yazar: m.Times(Renovation.PriceTimes, .5f, "First renovation")
        public static readonly Mod PriceTimes = new("Renovation price", 1);
        /// Satın alınan tadilatların oyun boyu sayacı: G.CountOf(Renovation.Counter). Kariyer özeti ve "ilk tadilat" hedefi okur.
        public const string Counter = "renovations";

        public const string NoPower = "No power", NoWater = "No water";

        static LayoutData Hall => Game.I?.Venue?.hall;

        /// Bu mekânda yapıldı mı?
        public static bool Has(RenovationKind kind) => Hall != null && Hall.works.Contains(kind.ToString());
        public static RenovationDef Of(RenovationKind kind) => Array.Find(VenueNumbers.Renovations, r => r.kind == kind);
        /// Bugün alındı, işçiler daha toplanmadı: duvar yarın biter (#962).
        public static bool Half(RenovationKind kind) => Game.I?.Find<Renovation>() is { } r && r.home == r.G.Venue && r.Data.half.Contains(kind.ToString()) && Has(kind);
        VenueData home; // rakibin salonu çizilirken açık mekân onunkidir (RivalHall), bizim yarım işimiz orada görünmez
        /// Bu mekânda yapılanların sayısı.
        public static int Done
        {
            get
            {
                int n = 0;
                foreach (var r in VenueNumbers.Renovations) if (Has(r.kind)) n++;
                return n;
            }
        }

        /// Tuvalet odası bunu sorar (Rooms).
        public bool HasPlumbing => Has(RenovationKind.Water);

        // ---------- akış ----------
        public override void Loaded()
        {
            home = G.Venue;
            WaterForToilet();
            known = Off();
        }
        /// Tuvaleti olan binanın suyu da vardır. Tadilattan önceki kayıtlarda tuvalet susuz alınabiliyordu: parası ödenmişti, tesisatı da bağlı sayılır.
        public void WaterForToilet()
        {
            if (Rooms.Has(RoomKind.Toilet)) Do(RenovationKind.Water);
        }
        public override void MovedIn() { home = G.Venue; known = Off(); Data.lines.Clear(); Data.half.Clear(); Forget(); }

        // ---------- yarım iş (#962) ----------
        GameObject tools;
        /// Merdivenin, kutuların ve takım çantasının zeminde kapladığı yerler. Yalnız görüntüdür, yürüme haritasına girmez.
        public List<Obb> ToolSpots { get; } = new();

        /// Sabah olur: işçiler gitmiş, duvar bitmiştir.
        public override void DayStart()
        {
            if (Data.half.Count == 0) return;
            Data.half.Clear();
            if (World.I && World.I.data == Hall) World.I.Extend(_ => { }); // yalnız yeniden çizer, geri alma listesi kalır
        }

        /// Salon her değiştiğinde takımlar yeniden yer bulur: oyuncu merdivenin yerine masa koyabilir.
        public void PlaceTools()
        {
            if (tools) { if (Application.isPlaying) UnityEngine.Object.Destroy(tools); else UnityEngine.Object.DestroyImmediate(tools); }
            tools = null;
            ToolSpots.Clear();
            var w = World.I;
            if (Game.I != G) { if (w) w.Changed -= PlaceTools; return; }
            if (!w || G.OnBoat || w.data == null || w.data != Hall) return;
            var kinds = Array.FindAll(VenueNumbers.Renovations, r => Half(r.kind));
            if (kinds.Length > 0) tools = IntroProps.Works(w, Array.ConvertAll(kinds, r => r.kind), ToolSpots);
        }

        // ---------- satın alma ----------
        /// İndirimsiz bedel: mekân büyüdükçe artar.
        public int FullPrice(RenovationDef r) => VenueNumbers.RenovationPrice(r, G.Venue?.tier ?? 1);
        public int Price(RenovationDef r) => Mathf.RoundToInt(FullPrice(r) * G.Value(PriceTimes));
        /// Bu mekânda kattığı puanlar.
        public (int appeal, int comfort) Gives(RenovationDef r)
        {
            int tier = G.Venue?.tier ?? 1;
            return (VenueNumbers.RenovationPoints(r.appeal, tier), VenueNumbers.RenovationPoints(r.comfort, tier));
        }

        /// Neden yapılamıyor? Yapılabiliyorsa null.
        public string WhyNot(RenovationDef r)
        {
            if (Hall == null) return "Buy a venue first";
            if (Has(r.kind)) return "Already done";
            if (G.Phase != Phase.Day) return "Only by day";
            if (G.Find<FirstNight>()?.Guiding == true) return FirstNight.Later;
            if (r.kind == RenovationKind.Electricity && NoMachines) return "Useful from venue 2";
            int price = Price(r);
            return G.Cash < price ? $"{Lang.Money(price - G.Cash)} short" : null;
        }

        /// Tadilat geri alınmaz: pencerede ilk basış sorar, aynı karta ikinci basış alır (Rooms.Press ile aynı).
        RenovationKind? asked;
        public bool Asked(RenovationDef r) => asked == r.kind;
        public void Forget() => asked = null;
        /// true: yapıldı. false: soruldu (Asked) ya da yapılamıyor (WhyNot). Öteki karta basınca soru ona geçer.
        public bool Press(RenovationDef r)
        {
            bool sure = Asked(r);
            Forget();
            if (WhyNot(r) != null) return false;
            if (sure) return Buy(r);
            asked = r.kind;
            return false;
        }

        /// Bu mekânda tadilata ödenen: tek tek (bilinmiyorsa null) ve toplam.
        public int? Paid(RenovationKind kind) => Has(kind) ? Data.Of(kind.ToString()) : null;
        public int PaidTotal => Data.Total;

        /// Parasını öder ve yapar. Yapılamıyorsa hiçbir şey değişmez.
        public bool Buy(RenovationDef r)
        {
            if (WhyNot(r) != null) return false;
            int price = Price(r);
            Data.Add(r.kind.ToString(), price);
            Data.half.Add(r.kind.ToString()); // salon çizilmeden önce
            G.Add(Stat.Cash, -price, r.name);
            Do(r.kind);
            G.Count(Counter); // fiyat sorulduktan sonra: ödülün bittiğini sayaçtan anlayan sistem bu alışı da indirimli görür
            G.Find<Goals>()?.Reach(VenueDefs.FirstRenovation);
            return true;
        }

        void Do(RenovationKind kind)
        {
            if (Has(kind)) return;
            void Add(LayoutData l)
            {
                l.works.Add(kind.ToString());
                if (kind == RenovationKind.Floor && l.room.floor == OldPlanks) l.room.floor = VenueDefs.Of(G.Venue.tier).newFloor; // başka zemin seçilmişse o kalır, yalnız yenilenir
            }
            if (BuildController.I) BuildController.I.Cancel();
            if (World.I && World.I.data == Hall) World.I.Extend(Add); // önceki hamleler geri alınabilir kalır
            else Add(Hall);
        }

        /// Mats.FloorNames sırası.
        const int OldPlanks = 7;

        static void Redraw()
        {
            if (BuildController.I) BuildController.I.Cancel();
            if (World.I && World.I.data == Hall) World.I.Rebuild();
        }

        // ---------- etkiler ----------
        public override void Mods(ModSheet m)
        {
            if (Hall == null) return;
            foreach (var r in VenueNumbers.Renovations)
            {
                if (!Has(r.kind)) continue;
                var (appeal, comfort) = Gives(r);
                m.Add(Mod.Appeal, appeal, r.name);
                m.Add(Mod.Comfort, comfort, r.name);
            }
            if (!Has(RenovationKind.Water)) m.Times(PipeBurst, VenueNumbers.BurstsWithOldPipes, "Old pipes");
            if (Has(RenovationKind.Walls)) m.Times(Complaints, VenueNumbers.ComplaintsWithNewWalls, Of(RenovationKind.Walls).name);
        }

        public override string OutOfUse(ItemData d) =>
            NeedsWater(d.type) && !HasPlumbing ? NoWater :
            IsMachine(d.type) && !Powered(d) ? NoPower : null;

        /// Yalnız tuvalete konan eşyalar (lavabo, klozet).
        static bool NeedsWater(string type) => Array.IndexOf(RoomDefs.Of(RoomKind.Toilet).only, type) >= 0;

        // ---------- elektrik ----------
        /// Bu mekânda makine satılmıyor ve hiç makine yok: yeni elektrik parası boşa gider.
        static bool NoMachines => !Hall.items.Exists(d => IsMachine(d.type)) && !Catalog.All.Exists(d => IsMachine(d.key) && GameMode.InShop(d) && !GameMode.Locked(d));

        /// Makine: krupiyesiz oynanan oyun. Listesi yok, yeni makine kendiliğinden girer. Dükkânın "Machines" sekmesindekilerin hepsi (ItemDef.Machine)
        /// ve çarkıfelek: BALANCE bölüm 2.1 çarkı da makine sayar.
        public static bool IsMachine(string type) => HouseEdge.Of(type) != null && (GamePacks.Of(type)?.Machine ?? !HouseEdge.NeedsDealer(type));

        /// Eşyada kaç makine var? Makine değilse 0. Sıra halinde konanlarda uzunluk makine sayısıdır (ölçüsü birer birer artar).
        public static int Machines(ItemData d) => !IsMachine(d.type) ? 0 : Catalog.Get(d.type)?.len is { step: >= 1 } ? Mathf.Max(1, Mathf.RoundToInt(d.len)) : 1;

        /// Elektrik konuş sırasıyla dağılır: ilk konan çalışır. Kalan güce sığmayan sıra hiç çalışmaz, arkasındaki sığarsa o çalışır.
        /// Daha konmamış eşyada (id 0): konsa çalışır mıydı?
        public static bool Powered(ItemData d)
        {
            if (Hall == null || Has(RenovationKind.Electricity)) return true;
            int left = VenueNumbers.MachineLimit;
            foreach (var i in Hall.items)
            {
                bool me = ReferenceEquals(i, d) || d.id != 0 && i.id == d.id; // panel kopyasını sorabilir, onun boyu geçerli
                int n = Machines(me ? d : i);
                bool on = n > 0 && n <= left;
                if (me) return on;
                if (on) left -= n;
            }
            return Machines(d) <= left;
        }

        /// Elektriksiz kalan makineler.
        static HashSet<int> Off()
        {
            var off = new HashSet<int>();
            if (Hall != null) foreach (var i in Hall.items) if (IsMachine(i.type) && !Powered(i)) off.Add(i.id);
            return off;
        }

        /// Hiçbir oyun açılamıyorsa ve nedenlerden biri elektrikse. Yalnız krupiye eksikse Staff söyler.
        public override string WhyClosed()
        {
            bool dark = false, other = false, broken = false;
            if (Hall != null)
                foreach (var i in Hall.items)
                {
                    if (HouseEdge.Of(i.type) == null) continue;
                    string why = G.OutOfUse(i);
                    if (why == null) return null;
                    if (why == NoPower) dark = true; else if (why == Wear.Broken) broken = true; else other = true;
                }
            return !dark ? null : other ? "Your games need power or a dealer" : broken ? "Your machines need power or a repair" : "Your machines have no power";
        }

        // ---------- deneme ----------
        /// Yapılmış tadilatları yeni alınmış gibi gösterir.
        public void HalfAll()
        {
            Data.half.Clear();
            foreach (var r in VenueNumbers.Renovations) if (Has(r.kind)) Data.half.Add(r.kind.ToString());
            Redraw();
        }
        public void DoAll() { if (G.Phase == Phase.Day) foreach (var r in VenueNumbers.Renovations) Do(r.kind); }

        public override void Dev(DevMenu m)
        {
            m.Button("Do every renovation", DoAll);
            m.Button("Show repairs half done", HalfAll);
            m.Button("Back to the old building", () => { if (G.Phase != Phase.Day) return; Hall.works.Clear(); Data.lines.Clear(); Data.half.Clear(); Hall.room.floor = VenueDefs.Of(G.Venue.tier).hall().room.floor; WaterForToilet(); Redraw(); });
            m.Row("Renovation points", () => string.Join(", ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(VenueNumbers.Renovations, r => r.appeal + r.comfort > 0), r => $"{r.name} +{Gives(r).appeal + Gives(r).comfort}")));
            m.Row("Renovation price scale", () => $"x{Lang.Dec(VenueNumbers.RenovationScale[Mathf.Clamp(G.Venue?.tier ?? 1, 1, 3) - 1], "0.#")}");
            m.Row("Pipe bursts", () => "x" + G.Value(PipeBurst).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            m.Row("Neighbour complaints", () => "x" + G.Value(Complaints).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
