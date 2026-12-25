using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Yönlendirmenin adımları. None: yönlendirme bitti ya da daha mekân alınmadı.
    public enum GuideStep { None, Table, Dealer, Reach, Open }

    /// Yeni mekânın ilk günündeki adımlar. Rest: kalanlara para yetmiyor. Done: hepsi yapıldı. None: rehber yok.
    public enum TourStep { None, Table, Wiring, Room, Machine, Stage, Singer, Rest, Done }

    /// Yönlendirmeli ilk gece: masa al, çırağı masaya ver, kapıları aç. İlk gece açılana kadar başka harcama yapılmaz.
    /// 2. ve 3. mekânın ilk gününde de üç adımlık rehber (Tour) vardır: hiçbir şeyi kapatmaz, atlanabilir, kapılar açılınca biter.
    /// Adım kaydedilmez, salona bakarak bulunur: oyuncu ne satarsa satsın, oyunu nerede kapatırsa kapatsın hep doğru adımda kalır.
    public class FirstNight : GameSystem<FirstNight.Save>
    {
        [Serializable] public class Save
        {
            public bool done;
            /// Rehberi süren yeni mekânın basamağı. 0: yok; eski kayıtlarda alan olmadığı için taşınmış oyuncuya rehber çıkmaz.
            public int tour;
        }

        /// Kapalı harcamanın nedeni.
        public const string Later = "Opens after your first night";
        /// Dükkânın üstündeki not: gizli duran eşyaları adıyla söyler. Yanında duran kilitli oyunlar için değildir, onlar 2. mekânda açılır.
        public const string LaterItems = "Seating, bar and decor open after your first night";

        /// Önce burası cevap versin: hem dükkâna hem "gece neden açılamıyor" sorusuna.
        public override int Order => -10;

        /// Yönlendirme sürüyor mu? Başka sistem harcamasını kapatmak için sorabilir: G.Find<FirstNight>()?.Guiding == true
        public bool Guiding => !Data.done && G.Venue != null;

        // ---------- akış ----------
        /// Bu sistemden önceki kayıtta ilk gece geçmişse yönlendirme hiç başlamaz.
        public override void Loaded() { if (G.Night > 1 || G.Report != null) Data.done = true; }
        public override void NightStart() { Data.done = true; Data.tour = 0; }
        public override void MovedIn() => Data.tour = G.Venue.tier > 1 ? G.Venue.tier : 0;

        // ---------- hangi adım ----------
        public GuideStep Step
        {
            get
            {
                if (!Guiding) return GuideStep.None;
                bool any = false, dealt = false;
                foreach (var d in G.Venue.hall.items)
                {
                    if (HouseEdge.Of(d.type) == null) continue;
                    any = true;
                    if (G.OutOfUse(d) != null) continue;
                    dealt = true;
                    if (Seats(d) > 0) return GuideStep.Open;
                }
                return dealt ? GuideStep.Reach : any ? GuideStep.Dealer : GuideStep.Table;
            }
        }

        /// Müşterinin ulaşabildiği yer sayısı. Ekran yoksa bütün yerler sayılır.
        int Seats(ItemData d)
        {
            if (G.Find<NightFloor>()?.Seats(d) is { } reachable) return reachable;
            int n = 0;
            foreach (var s in Catalog.Build(d).seats) if (s.kind is SeatKind.Table or SeatKind.Slot) n++;
            return n;
        }

        /// Oyuncunun bakması gereken masa: önce krupiyesi olmayan ama müşterinin ulaşabildiği. Hepsi çalışıyorsa null.
        public ItemData Problem
        {
            get
            {
                ItemData closed = null, far = null;
                foreach (var d in G.Venue?.hall.items ?? new List<ItemData>())
                {
                    if (HouseEdge.Of(d.type) == null) continue;
                    bool near = Seats(d) > 0;
                    if (G.OutOfUse(d) == null) { if (!near) far ??= d; }
                    else if (closed == null || near && Seats(closed) == 0) closed = d;
                }
                return Step == GuideStep.Reach ? far : closed;
            }
        }

        public override string WhyClosed() => Step switch
        {
            GuideStep.Table => "Buy a game table first",
            GuideStep.Dealer => "Your table needs a dealer",
            GuideStep.Reach => "Guests cannot reach your table",
            _ => null
        };

        // ---------- harcama ----------
        /// İlk gece açılana kadar dükkânda yalnız oyunlar durur. Kilitli oyunların mekânını ItemShop söyler.
        public override int? TierOf(ItemDef d) => Guiding && HouseEdge.Of(d.key) == null ? 0 : null;

        /// Bu eşyaya şimdi para harcanabilir mi? Harcanabiliyorsa null. old: değişmeden önceki hâli, yeni alınıyorsa null.
        /// Oyunlardan yalnız biri alınır: hangisiyle açacağı oyuncunun ilk kararıdır (DECISIONS D-30 Ek 4), ikincisi ilk geceyi bekler.
        public static string WhyNot(ItemData old, ItemData now)
        {
            if (Game.I?.Find<FirstNight>() is not { Guiding: true } first) return null;
            if (HouseEdge.Of(now.type) != null) return old == null && first.HasTable ? Later : null;
            return old == null || Economy.Worth(now) > Economy.Worth(old) ? Later : null;
        }

        bool HasTable => G.Venue.hall.items.Exists(d => HouseEdge.Of(d.type) != null);

        /// Bu mekânda alınabilen en ucuz oyun.
        public ItemDef Cheapest
        {
            get
            {
                ItemDef best = null;
                foreach (var d in Catalog.All)
                    if (HouseEdge.Of(d.key) != null && GameMode.InShop(d) && !GameMode.Locked(d) && (best == null || Economy.Price(d.NewData()) < Economy.Price(best.NewData()))) best = d;
                return best;
            }
        }

        /// Parası yeten ikinci oyun: rehber en ucuzuyla birlikte çerçeveler, oyuncu ikisini karşılaştırsın (#675). Yoksa null.
        public ItemDef Second => Cheapest is { } first ? Catalog.All.Where(d => d != first && HouseEdge.Of(d.key) != null && GameMode.InShop(d) && !GameMode.Locked(d) && Economy.Price(d.NewData()) <= G.Cash)
            .OrderBy(d => Economy.Price(d.NewData())).FirstOrDefault() : null;

        /// Oyuncu masasız ve masa alamayacak kadar parasız kalamaz: eksiği açılış avansı tamamlar (DECISIONS D-30 D).
        /// Harcamalar kapalı olduğu için olağan oyunda gerekmez; olay kartı, eski kayıt gibi yollar için durur. Verilen parayı döner.
        public int Advance()
        {
            if (G.Phase != Phase.Day || Step != GuideStep.Table || Cheapest is not { } table) return 0;
            int missing = Mathf.CeilToInt(Economy.Price(table.NewData())) - G.Cash;
            if (missing <= 0) return 0;
            G.Add(Stat.Cash, missing, "Opening advance");
            return missing;
        }

        // ---------- yeni mekânın ilk günü ----------
        /// Kulüp: para kazandıracak masa, makineler için elektrik, ilk oda.
        /// Kumarhane: yalnız orada olan şeyler. Makine krupiyesiz çalışır, sahne şarkıcısız işe yaramaz.
        public static TourStep[] StepsOf(int tier) => tier switch
        {
            2 => new[] { TourStep.Table, TourStep.Wiring, TourStep.Room },
            3 => new[] { TourStep.Machine, TourStep.Stage, TourStep.Singer },
            _ => Array.Empty<TourStep>()
        };
        public const string Machine = "videopoker";

        public bool Touring => Data.tour > 1 && G.Venue?.tier == Data.tour && G.Phase == Phase.Day;

        /// Sıradaki adım: yapılmamış ve şu an yapılabilen ilk adım. Parası yetmeyen atlanır, para gelince geri döner.
        public TourStep Tour
        {
            get
            {
                if (!Touring) return TourStep.None;
                bool all = true;
                foreach (var s in StepsOf(Data.tour))
                {
                    if (Did(s)) continue;
                    if (Can(s)) return s;
                    if (!HasTable) return TourStep.Rest; // oyunu yokken kalan parayı tadilata harcatma
                    all = false;
                }
                return all ? TourStep.Done : TourStep.Rest;
            }
        }

        public bool Did(TourStep s) => s switch
        {
            TourStep.Table => G.Venue.hall.items.Exists(d => Staff.NeedsDealer(d) && Crew?.DealerOf(d.id) != null),
            TourStep.Wiring => Renovation.Has(RenovationKind.Electricity),
            TourStep.Room => G.Venue.hall.rooms.Count > 0,
            TourStep.Machine => G.Venue.hall.items.Exists(d => d.type == Machine),
            TourStep.Stage => Rooms.Has(RoomKind.Stage),
            TourStep.Singer => Crew?.Has(Role.Singer) == true,
            _ => false
        };

        bool Can(TourStep s) => s switch
        {
            TourStep.Table => NoDealer != null ? Crew?.WhyLocked(Role.Dealer) == null || Crew.Count(Role.Dealer) > 0 : Affords(Cheapest),
            TourStep.Wiring => G.Find<Renovation>() is { } works && works.WhyNot(Renovation.Of(RenovationKind.Electricity)) == null,
            TourStep.Room => FirstRoom != null,
            TourStep.Machine => Affords(Catalog.Get(Machine)),
            TourStep.Stage => Sells(Rooms.Def(RoomKind.Stage)),
            TourStep.Singer => Crew is { } c && c.WhyLocked(Role.Singer) == null,
            _ => false
        };

        Staff Crew => G.Find<Staff>();
        bool Affords(ItemDef d) => d != null && Economy.Price(d.NewData()) <= G.Cash;
        bool Sells(RoomDef r) => G.Find<Rooms>() is { } rooms && Array.Exists(Rooms.Sizes(r.kind), w => rooms.WhyNot(r, w) == null);

        /// Krupiyesi olmayan ilk masa.
        public ItemData NoDealer => G.Venue.hall.items.Find(d => Staff.NeedsDealer(d) && Crew?.DealerOf(d.id) == null);

        /// Şu an alınabilen en ucuz oda. Ön yüz oda sayılmaz.
        public RoomDef FirstRoom
        {
            get
            {
                RoomDef best = null;
                int least = int.MaxValue;
                foreach (var r in Rooms.OnSale)
                {
                    if (r.outside || !Sells(r)) continue;
                    int price = Rooms.PriceOf(r, Rooms.Sizes(r.kind)[0]);
                    if (price >= least) continue;
                    (best, least) = (r, price);
                }
                return best;
            }
        }

        /// Oyunu da oyuna parası da yok ama borç alabilir.
        public bool NeedsLoan => !HasTable && G.Find<Debt>() is { } debt &&
            Array.Exists(new[] { Lender.Bank, Lender.Shark }, l => Array.Exists(debt.Offers(l), n => debt.WhyNot(l, n) == null));

        /// Atlama düğmesi: bu mekânın rehberi bir daha çıkmaz.
        public void EndTour() => Data.tour = 0;

        /// F1 menüsü: gerekirse o mekâna taşınır ve rehberini baştan başlatır. Olmadıysa nedeni.
        public string TryTour(int tier)
        {
            if ((G.Venue?.tier ?? 0) < tier && G.Find<Moving>()?.Jump(tier) is { } why) return why;
            if (G.Phase != Phase.Day) return "Only by day";
            if (G.Venue.tier != tier) return "You already left that venue";
            Data.done = true;
            Data.tour = tier;
            return null;
        }

        // ---------- ekran ve deneme ----------
        public override void BuildUI(TycoonHud hud) => GuideView.Attach(hud, this, G);

        public override void Dev(DevMenu m)
        {
            m.Row("Guide", () => Step.ToString(), ("−", () => Again(false)), ("+", () => Again(true)));
            m.Row("New venue guide", () => Tour.ToString());
            foreach (var v in VenueDefs.All)
                if (v.tier > 1) m.Button($"First day guide: {v.name.ToLowerInvariant()}", () => { m.Toggle(); if (TryTour(v.tier) is { } why) Hud.I.Toast(why); });
        }

        /// F1 menüsü: yönlendirmeyi bitirir ya da yeniden başlatır.
        public void Again(bool on)
        {
            Data.done = !on;
            if (Hud.I) Hud.I.ModeChanged(); // dükkândaki kartlar yenilensin
        }
    }
}
