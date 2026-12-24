using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Mekânın odaları: satın alma, gecelik kira ve başka sistemlerin soruları (Rooms.Has, Rooms.Area).
    /// Alınan odalar salonun kendi kaydında durur (LayoutData.rooms): mekânla birlikte saklanır, geri almayla bozulmaz.
    public partial class Rooms : GameSystem
    {
        static LayoutData Hall => Game.I?.Venue?.hall;
        static int Tier => Game.I?.Venue?.tier ?? 0;
        static RoomLot[] Lots => RoomDefs.Lots(Tier);

        // ---------- sorular ----------
        /// Bu oda var mı? Ana salon her mekânda vardır. Ön yüz, 2. mekândan başlayarak odası olmadan da vardır (RoomDef.outside).
        public static bool Has(RoomKind kind) => Area(kind) != null || kind == RoomKind.Front && Front != null;

        /// Binanın yenilenmiş ön yüzü, yoksa null. Oda olmadığı için kaydı tadilatların yanında durur (LayoutData.works).
        static RoomDef Front => Hall != null && Hall.works.Contains(nameof(RoomKind.Front)) && RoomDefs.FrontOf(Tier) is { outside: true } r ? r : null;

        /// Odanın bu mekândaki tanımı: ön yüzün adı, fiyatı ve kirası her mekânda başkadır.
        public static RoomDef Def(RoomKind kind) => kind == RoomKind.Front && RoomDefs.FrontOf(Tier) is { } r ? r : RoomDefs.Of(kind);

        /// Odanın içi (x, z). Oda yoksa null.
        public static Rect? Area(RoomKind kind)
        {
            if (Hall == null) return null;
            if (kind == RoomKind.Hall) return HallPlan.Hall(Hall);
            return Hall.rooms.Find(z => z.room == kind.ToString()) is { } zone ? HallPlan.Of(zone) : null;
        }

        /// Salondaki bir nokta hangi odada? Duvarların ve kapıların üstünde null.
        public static RoomKind? At(Vector2 p)
        {
            foreach (var r in RoomDefs.All) if (Area(r.kind) is { } area && area.Contains(p)) return r.kind;
            return null;
        }

        /// p, işi olmayanın girmediği bir odada mı (VIP oda, kasa odası, gizli giriş)?
        public static bool IsShut(Vector2 p) => At(p) is { } kind && RoomDefs.Of(kind).shut;

        /// Satın alınmış odalar, alınış sırasıyla. Hepsinin yeri vardır: 2. mekânın ön yüzü burada değildir.
        public static List<RoomDef> Owned
        {
            get
            {
                var list = new List<RoomDef>();
                if (Hall != null) foreach (var z in Hall.rooms) if (RoomDefs.Of(z) is { } r) list.Add(r);
                return list;
            }
        }

        /// Odaların gecelik kirası. Mekânın kendi kirası bunun içinde değil.
        public static int Rent
        {
            get
            {
                int sum = Front?.rent ?? 0;
                if (Hall != null) foreach (var z in Hall.rooms) sum += RentOf(z, Tier);
                return sum;
            }
        }

        // ---------- boy ----------
        /// Oyuncunun seçebildiği genişlikler, küçükten büyüğe. Bu mekânda satılmıyorsa boş.
        public static float[] Sizes(RoomKind kind) => Array.Find(Lots, l => l.room == kind) is { width: > 0 } lot ? lot.Sizes : Array.Empty<float>();
        /// Fiyat ve kira genişlikle büyür. Tablodaki ölçüde ve ölçüsü bilinmeyen odada tablodaki sayının kendisi.
        static float Share(RoomKind kind, float width, int tier) => width > 0 && Array.Find(RoomDefs.Lots(tier), l => l.room == kind) is { width: > 0 } lot ? width / lot.width : 1;
        public static int PriceOf(RoomDef r, float width) => Round(r.price * Share(r.kind, width, Tier), r.price, 50);
        public static int RentOf(RoomDef r, float width) => Round(r.rent * Share(r.kind, width, Tier), r.rent, 5);
        /// Kayıttaki odanın kirası; eski mekân için de sorulur.
        public static int RentOf(RoomZone z, int tier) => RoomDefs.Of(z) is { } r ? Round(r.rent * Share(r.kind, z.w, tier), r.rent, 5) : 0;
        static int Round(float v, int plain, int step) => Mathf.Abs(v - plain) < .5f ? plain : Mathf.Max(step, Mathf.RoundToInt(v / step) * step);

        /// Bu mekânda en çok kaç oda alınabilir? Ana salon ve ön yüz yer tutmaz, o yüzden satılan yerlerle de sınırlı.
        public static int Limit => Mathf.Min(VenueDefs.Of(Tier)?.rooms ?? 0, Lots.Length);

        /// Bu mekânda satılan odalar; ön yüz binanın dışındaysa en başta.
        public static List<RoomDef> OnSale
        {
            get
            {
                var list = new List<RoomDef>();
                if (Hall != null && RoomDefs.FrontOf(Tier) is { outside: true } front) list.Add(front);
                foreach (var lot in Lots) list.Add(RoomDefs.Of(lot.room));
                return list;
            }
        }

        /// Eşya buraya konamıyorsa nedeni. Odası bu mekânda satılmıyorsa eşya serbesttir.
        /// Bar odasından önce salona konmuş tezgâh olduğu yerde kalır ve çalışır; taşınırsa yalnız bara konur.
        public static string WhyNotHere(string item, Vector2 at)
        {
            foreach (var r in OnSale)
            {
                if (Array.IndexOf(r.only, item) < 0) continue;
                string name = r.name.ToLowerInvariant();
                return !Has(r.kind) ? $"Buy the {name} room first" : At(at) != r.kind ? $"This goes in the {name}" : null;
            }
            if (HouseEdge.Of(item) == null || At(at) is not { } here) return null;
            return RoomDefs.Of(here).games switch
            {
                RoomGames.Tables when !HouseEdge.NeedsDealer(item) => $"Only tables go in the {InText(here)}",
                RoomGames.Machines when HouseEdge.NeedsDealer(item) => $"Only machines go in the {InText(here)}",
                RoomGames.None => $"No games in the {InText(here)}",
                _ => null
            };
        }
        /// Eşyanın kapladığı yerle birlikte: odanın sabit eşyasının ve tünel kapağının üstüne bir şey konmaz.
        public static string WhyNotHere(string item, Obb place) => WhyNotHere(item, place.c) ?? (Hall != null && HallPlan.OnFixture(Hall, place) ? "Something is already built in there" : null);

        /// Odanın cümle içindeki adı.
        public static string InText(RoomKind kind) { string name = Def(kind).name; return name.StartsWith("VIP") ? name : name.ToLowerInvariant(); }

        /// Oda geri satılmaz: pencerede ilk basış sorar, aynı odaya ikinci basış alır.
        (RoomKind room, float width)? asked;
        public bool Asked(RoomDef r) => asked?.room == r.kind;
        public bool Asked(RoomDef r, float width) => asked is { } a && a.room == r.kind && Mathf.Abs(a.width - width) < .01f;
        public void Forget() { asked = null; askedWider = false; }
        /// true: alındı. false: soruldu (Asked) ya da alınamıyor (WhyNot). Öteki boya basınca soru ona geçer.
        public bool Press(RoomDef r, float width = 0)
        {
            bool sure = Asked(r, width);
            Forget();
            if (WhyNot(r, width) != null) return false;
            if (sure) return Buy(r, width);
            asked = (r.kind, width);
            return false;
        }

        // ---------- bütün odalar (hedef) ----------
        /// Bu mekânda satılan odalardan kaçı açık, kaçı daha açılabilir? Büyük odalar alınınca sığmayanlar sayılmaz.
        public static int Opened => OnSale.FindAll(r => Has(r.kind)).Count;
        public static int Left => Hall == null ? -1 : OnSale.FindAll(r => !Has(r.kind) && (r.outside || Hall.rooms.Count < Limit && Sizes(r.kind) is { Length: > 0 } s && Find(r.kind, s[0]) != null)).Count;

        // ---------- satın alma ----------
        /// Odanın tablodaki yeri, duvarların içi; oradaki boşluğa bakmaz. Bu mekânda satılmıyorsa ya da salona sığmıyorsa null.
        public static Rect? Lot(RoomKind kind)
        {
            if (Hall == null) return null;
            var h = HallPlan.Hall(Hall);
            float at = h.xMin;
            foreach (var lot in Lots)
            {
                if (lot.room == kind) return at + lot.width > h.xMax + .01f ? null : new Rect(at, h.yMin - HallPlan.Wall - HallPlan.Depth, lot.width, HallPlan.Depth);
                at += lot.width + HallPlan.Wall;
            }
            return null;
        }

        /// Odanın açılacağı yer ve kayacak odalar. width 0: tablodaki ölçü, boşsa tablodaki yeri. Yer yoksa null.
        static (RoomOrder.Spot spot, float width)? Find(RoomKind kind, float width)
        {
            if (Hall == null || Lot(kind) is not { } lot) return null;
            float w = width > 0 ? width : lot.width;
            return RoomOrder.Find(Hall, kind.ToString(), w, width > 0 ? null : lot.xMin) is { } spot ? (spot, w) : null;
        }
        /// Alınırsa nerede duracak? Planda gösterilir. Yer yoksa null.
        public static Rect? Preview(RoomKind kind, float width) => Find(kind, width) is { } f ? Area(f.spot.left, f.width) : null;
        static Rect Area(float left, float width) => new(left, HallPlan.Hall(Hall).yMin - HallPlan.Wall - HallPlan.Depth, width, HallPlan.Depth);

        /// Oda neden alınamıyor? Alınabiliyorsa null. width: oyuncunun seçtiği boy (Sizes); 0: tablodaki ölçü (F1 menüsü, testler).
        public string WhyNot(RoomDef r, float width = 0)
        {
            if (Has(r.kind)) return "Already yours";
            if (r.outside ? r.venue != Tier : Lot(r.kind) == null) return r.venue > (G.Venue?.tier ?? 1) ? $"Opens at venue {r.venue}" : "Not for sale here";
            if (G.Phase != Phase.Day) return "Only by day";
            if (G.Find<FirstNight>()?.Guiding == true) return FirstNight.Later;
            if (!r.outside && Hall.rooms.Count >= Limit) return "No more rooms fit in this building";
            if (r.kind == RoomKind.Toilet && !HasPlumbing) return "Needs plumbing first";
            int price = PriceOf(r, width);
            if (G.Cash < price) return $"{Lang.Money(price - G.Cash)} short";
            if (r.outside) return null;
            if (Find(r.kind, width) is not { } place) return RoomOrder.NoSpace;
            // ön duvar ilk odayla birlikte kalkar, üstündekiler havada kalmasın
            if (Hall.rooms.Count == 0 && Hall.items.Exists(i => i.host == FrontWall)) return "Take down what hangs where the rooms open";
            return RoomOrder.WhyNot(Hall, place.spot.moves, out _, (r.kind.ToString(), place.spot.left, place.width));
        }
        /// Odaların açıldığı duvar (ItemData.host).
        const int FrontWall = -3;

        /// Cevabı tadilat verir (Renovation). Onu bilen bir sistem yokken şart aranmaz (bkz. IPlumbing).
        bool HasPlumbing
        {
            get
            {
                foreach (var s in G.Systems) if (s is IPlumbing p) return p.HasPlumbing;
                return true;
            }
        }

        /// Parasını öder ve odayı açar. Alınamıyorsa hiçbir şey değişmez.
        public bool Buy(RoomDef r, float width = 0)
        {
            if (WhyNot(r, width) != null) return false;
            G.Add(Stat.Cash, -PriceOf(r, width), r.name);
            Open(r, width);
            return true;
        }

        // ---------- yer değiştirme ----------
        /// Oda komşusuyla neden yer değiştiremiyor? side: 1 sağdaki, -1 sokak tarafındaki. Değiştirebiliyorsa null, komşusu yoksa "".
        public string WhyNotSwap(RoomKind kind, int side)
        {
            if (Hall == null || RoomOrder.Swap(Hall, kind.ToString(), side) is not { } moves) return "";
            return G.Phase != Phase.Day ? "Only by day" : RoomOrder.WhyNot(Hall, moves, out _);
        }
        /// Bedavadır. Eşya hamleleri eski yerlerine göre yazıldığı için geri alma listesi silinir; geri dönmek için yeniden değiştirilir.
        public bool Swap(RoomKind kind, int side)
        {
            if (WhyNotSwap(kind, side) != null) return false;
            Shift(RoomOrder.Swap(Hall, kind.ToString(), side));
            if (World.I && World.I.data == Hall) World.I.Rebuild();
            return true;
        }
        void Shift(Dictionary<string, float> moves)
        {
            if (moves.Count == 0) return;
            if (BuildController.I) { BuildController.I.Cancel(); BuildController.I.Select(null); }
            RoomOrder.WhyNot(Hall, moves, out var doors);
            RoomOrder.Apply(Hall, moves, doors);
        }

        /// width 0: tablodaki ölçü. at: denemede odanın yeri; verilmezse bulunan ilk yer, gerekirse ötekiler kayar.
        void Open(RoomDef r, float width = 0, Rect? at = null)
        {
            if (BuildController.I) BuildController.I.Cancel();
            Action<LayoutData> add;
            Predicate<LayoutData> fits = null;
            if (r.outside) add = d => d.works.Add(nameof(RoomKind.Front));
            else
            {
                if (at == null && Find(r.kind, width) is { } place)
                {
                    if (place.spot.moves.Count > 0) { if (World.I && World.I.data == Hall) World.I.ClearUndo(); Shift(place.spot.moves); }
                    at = Area(place.spot.left, place.width);
                }
                var lot = at ?? Lot(r.kind).Value;
                var zone = new RoomZone { room = r.kind.ToString(), x = lot.center.x, z = lot.center.y, w = lot.width, d = lot.height, door = HallPlan.FindDoor(Hall, lot) ?? lot.center.x };
                var kit = r.kind == RoomKind.Stage ? StageRoom.Delivery(Hall, zone) : new List<ItemData>();
                int next = Hall.nextId + kit.Count;
                add = d =>
                {
                    d.rooms.Add(zone);
                    foreach (var i in kit) d.items.Add(i.Clone());
                    d.nextId = Mathf.Max(d.nextId, next);
                };
                bool first = Hall.rooms.Count == 0;
                fits = d => Fits(d, zone, first);
            }
            if (World.I && World.I.data == Hall) World.I.Extend(add, fits);
            else add(Hall);
            G.Find<Goals>()?.Look();
        }

        /// Geri alınacak eski bir hâl yeni odayla da durabiliyor mu? İlk odayla açılan ön duvarda asılı şey ve kapının önünde eşya kalmaz.
        static bool Fits(LayoutData l, RoomZone z, bool first)
        {
            var way = HallPlan.Way(l, z);
            foreach (var i in l.items)
            {
                var def = Catalog.Get(i.type);
                if (def == null) continue;
                if (def.wall) { if (first && i.host == FrontWall) return false; }
                else if (!def.flat && PlacedItem.FootprintOf(i, Catalog.Build(i)).Overlaps(way, .02f)) return false;
            }
            return true;
        }

        /// Muhasebeci ancak kasa odası varsa işe alınır.
        public override void Mods(ModSheet m)
        {
            if (Has(RoomKind.Vault)) m.Add(Staff.SafeRoom, 1, "Vault");
        }

        // ---------- gece sonu ----------
        /// Odaların kirası gece sonunda kasadan düşer. #316 mekânın kendi kirasını da "Rent" adıyla yazarsa raporda tek satır olurlar;
        /// giderlerin hepsini orada toplamak isterse Rooms.Rent'i okuyup buradaki satırı siler.
        public override void NightEnd(NightReport report)
        {
            if (Due > 0) G.Add(Stat.Cash, -Due, "Rent");
        }
        /// Bu gece ödenecek oda kirası: ev sahibinin zammı (2.8) odaların kirasına da işler.
        int Due => Mathf.RoundToInt(Rent * G.Value(Building.RentTimes));

        // ---------- deneme ----------
        /// Bu mekânın bütün odalarını bedava açar.
        public void OpenAll()
        {
            foreach (var r in OnSale)
            {
                if (Has(r.kind) || G.Phase != Phase.Day) continue;
                // oyuncu büyük odalar aldıysa kalanlar küçük sığabilir
                float width = r.outside || Find(r.kind, 0) != null ? 0 : Sizes(r.kind)[0];
                if (r.outside || Find(r.kind, width) != null) Open(r, width);
            }
            G.Find<Renovation>()?.WaterForToilet();
        }

        public override void Dev(DevMenu m)
        {
            m.Button("Add every room", OpenAll);
            if (SellsWider && !IsWide) m.Button("Make the hall wider", () => { if (G.Phase == Phase.Day && G.Cash < WiderPrice) G.Set(Stat.Cash, WiderPrice, "Dev menu"); if (!BuyWider()) Hud.I.Toast(WhyNotWider()); });
            m.Row("Room rent", () => Lang.Money(Due));
        }
    }

    /// Binanın suyu var mı? Tadilat sistemi (Renovation) uygular; tuvalet su tesisatı ister.
    public interface IPlumbing { bool HasPlumbing { get; } }
}
