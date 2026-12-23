using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Tadilatlar: satın alma, etkileri ve başka sistemlerin sorusu (Renovation.Has).
    /// Yapılanlar salonun kendi kaydında durur (LayoutData.works): yeni mekân kendi tadilatsız salonuyla başlar, geri almayla bozulmaz.
    public partial class Renovation : GameSystem, IPlumbing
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
            WaterForToilet();
            known = Off();
        }
        /// Tuvaleti olan binanın suyu da vardır. Tadilattan önceki kayıtlarda tuvalet susuz alınabiliyordu: parası ödenmişti, tesisatı da bağlı sayılır.
        public void WaterForToilet()
        {
            if (Rooms.Has(RoomKind.Toilet)) Do(RenovationKind.Water);
        }
        public override void MovedIn() => known = Off();

        // ---------- satın alma ----------
        public int Price(RenovationDef r) => Mathf.RoundToInt(r.price * G.Value(PriceTimes));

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

        /// Parasını öder ve yapar. Yapılamıyorsa hiçbir şey değişmez.
        public bool Buy(RenovationDef r)
        {
            if (WhyNot(r) != null) return false;
            G.Add(Stat.Cash, -Price(r), r.name);
            Do(r.kind);
            G.Count(Counter); // fiyat sorulduktan sonra: ödülün bittiğini sayaçtan anlayan sistem bu alışı da indirimli görür
            G.Find<Goals>()?.Reach(VenueDefs.FirstRenovation);
            return true;
        }

        void Do(RenovationKind kind)
        {
            if (Has(kind)) return;
            Hall.works.Add(kind.ToString());
            if (kind == RenovationKind.Floor && Hall.room.floor == OldPlanks) Hall.room.floor = VenueDefs.Of(G.Venue.tier).newFloor; // başka zemin seçilmişse o kalır, yalnız yenilenir
            Redraw();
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
                m.Add(Mod.Appeal, r.appeal, r.name);
                m.Add(Mod.Comfort, r.comfort, r.name);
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
        public static bool IsMachine(string type) => HouseEdge.Of(type) != null && !HouseEdge.NeedsDealer(type);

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
        public void DoAll() { if (G.Phase == Phase.Day) foreach (var r in VenueNumbers.Renovations) Do(r.kind); }

        public override void Dev(DevMenu m)
        {
            m.Button("Do every renovation", DoAll);
            m.Button("Back to the old building", () => { if (G.Phase != Phase.Day) return; Hall.works.Clear(); Hall.room.floor = VenueDefs.Of(G.Venue.tier).hall().room.floor; WaterForToilet(); Redraw(); });
            m.Row("Pipe bursts", () => "x" + G.Value(PipeBurst).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            m.Row("Neighbour complaints", () => "x" + G.Value(Complaints).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
