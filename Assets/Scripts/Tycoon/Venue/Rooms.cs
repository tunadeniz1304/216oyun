using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Mekânın odaları: satın alma, gecelik kira ve başka sistemlerin soruları (Rooms.Has, Rooms.Area).
    /// Alınan odalar salonun kendi kaydında durur (LayoutData.rooms): mekânla birlikte saklanır, geri almayla bozulmaz.
    public partial class Rooms : GameSystem<PaidList>
    {
        static LayoutData Hall => Game.I?.Venue?.hall;
        static int Tier => Game.I?.Venue?.tier ?? 0;
        static RoomLot[] Lots => RoomDefs.Lots(Tier);

        // ---------- sorular ----------
        /// Bu oda var mı? Ana salon her mekânda vardır. Ön yüz, 2. mekândan başlayarak odası olmadan da vardır (RoomDef.outside).
        public static bool Has(RoomKind kind) => Area(kind) != null || OutsideOf(Hall, Tier).Exists(r => r.kind == kind);

        /// Salonda yer tutmayan alınmışlar: yenilenmiş ön yüz ve üst kattaki lokanta. Oda olmadıkları için kayıtları tadilatların yanında durur (LayoutData.works).
        public static List<RoomDef> OutsideOf(LayoutData l, int tier)
        {
            var list = new List<RoomDef>();
            if (l != null) foreach (var r in OutsideSold(tier)) if (l.works.Contains(r.kind.ToString())) list.Add(r);
            return list;
        }
        static IEnumerable<RoomDef> OutsideSold(int tier)
        {
            if (RoomDefs.FrontOf(tier) is { outside: true } front) yield return front;
            foreach (var r in RoomDefs.All) if (r.outside && r.venue == tier) yield return r;
        }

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

        /// p, işi olmayanın girmediği bir odada mı (VIP oda, kasa odası, gizli giriş, yağmurda teras)?
        public static bool IsShut(Vector2 p) => At(p) is { } kind && (RoomDefs.Of(kind).shut || Unfinished(kind) || kind == RoomKind.Terrace && Terrace.Closed);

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

        /// Odaların ve parsellerin gecelik kirası. Mekânın kendi kirası bunun içinde değil.
        public static int Rent
        {
            get
            {
                int sum = 0;
                foreach (var r in OutsideOf(Hall, Tier)) sum += r.rent;
                if (Hall != null) sum += RentOfAll(Hall, Tier);
                return sum;
            }
        }

        // ---------- boy ----------
        /// Oyuncunun seçebildiği genişlikler, küçükten büyüğe. Bu mekânda satılmıyorsa boş.
        public static float[] Sizes(RoomKind kind) => Array.Find(Lots, l => l.room == kind) is { width: > 0 } lot ? lot.Sizes : Array.Empty<float>();
        /// Fiyat ve kira genişlikle büyür. Tablodaki ölçüde ve ölçüsü bilinmeyen odada tablodaki sayının kendisi.
        static float Share(RoomKind kind, float width, int tier) => width > 0 && kind != RoomKind.Front && Array.Find(RoomDefs.Lots(tier), l => l.room == kind) is { width: > 0 } lot ? width / lot.width : 1;
        public static int PriceOf(RoomDef r, float width) => PriceOf(r, width, Tier);
        public static int PriceOf(RoomDef r, float width, int tier)
        {
            int plain = RoomDefs.PriceAt(r, tier);
            return Round(plain * Share(r.kind, width, tier), plain, 50);
        }
        public static int RentOf(RoomDef r, float width) => RentOf(r, width, Tier);
        public static int RentOf(RoomDef r, float width, int tier)
        {
            int plain = RoomDefs.RentAt(r, tier);
            return Round(plain * Share(r.kind, width, tier), plain, 5);
        }
        /// Bir binanın odalarının ve parsellerinin kirası; ön yüzün ve lokantanınki içinde değil.
        public static int RentOfAll(LayoutData l, int tier)
        {
            int sum = ParcelRent(l, tier);
            foreach (var z in l.rooms) if (!Unfinished(z)) sum += RentOf(z, tier); // yapımı süren oda açıldığı sabaha kadar kira ödetmez (#1163)
            return sum;
        }
        /// Kayıttaki odanın kirası, basamağıyla birlikte; eski mekân için de sorulur.
        public static int RentOf(RoomZone z, int tier) => RentAt(z, LevelOf(z), tier);
        static int RentAt(RoomZone z, int level, int tier)
        {
            if (RoomDefs.Of(z) is not { } r) return 0;
            int plain = RoomDefs.RentAt(r, tier);
            return Round(plain * Share(r.kind, HallPlan.WidthOf(z), tier) * RentTimesAt(level), plain, 5);
        }
        static int Round(float v, int plain, int step) => Mathf.Abs(v - plain) < .5f ? plain : Mathf.Max(step, Mathf.RoundToInt(v / step) * step);

        /// Bu mekânda en çok kaç oda alınabilir? Ana salon ve ön yüz yer tutmaz, o yüzden satılan yerlerle de sınırlı.
        /// Eski kayıttan kalan slot salonu başka odanın yerini almaz.
        public static int Limit => Mathf.Min((VenueDefs.Of(Tier)?.rooms ?? 0) + Owned.FindAll(r => r.retired).Count, Lots.Length);

        /// Bu mekânda satılan odalar; ön yüz binanın dışındaysa en başta, lokanta en sonda. Satıştan kalkan oda yalnız alınmışsa listededir.
        public static List<RoomDef> OnSale
        {
            get
            {
                var list = new List<RoomDef>();
                if (Hall != null && RoomDefs.FrontOf(Tier) is { outside: true } front) list.Add(front);
                foreach (var lot in Lots) if (RoomDefs.Of(lot.room) is var r && (!r.retired || Has(r.kind))) list.Add(r);
                if (Hall != null) foreach (var r in OutsideSold(Tier)) if (!list.Contains(r)) list.Add(r);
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
                return !Has(r.kind) ? $"Buy the {name}{(name.EndsWith("room") ? "" : " room")} first" : At(at) != r.kind ? $"This goes in the {name}" : null;
            }
            if (At(at) is not { } here) return null;
            if (item == Bars.Glass && here is not (RoomKind.Hall or RoomKind.Bar)) return "Place this in the hall or the bar";
            if (item == "dancepad" && RoomDefs.Of(here).shut) return $"No dance floor in the {InText(here)}";
            if (HouseEdge.Of(item) == null) return null;
            return RoomDefs.Of(here).games switch
            {
                RoomGames.Tables when !HouseEdge.NeedsDealer(item) => $"Only tables go in the {InText(here)}",
                RoomGames.None => $"No games in the {InText(here)}",
                _ => null
            };
        }
        /// Eşyanın kapladığı yerle birlikte: odanın sabit eşyasının ve tünel kapağının üstüne bir şey konmaz.
        /// id: salondaki eşyanın numarası, yeni alınanda 0.
        public static string WhyNotHere(string item, Obb place, int id = 0) => WhyNotHere(item, place.c) ?? StageRoom.WhyNoMore(Hall, item, id) ?? SecurityRoom.WhyNoMore(Hall, item, id) ?? (Hall != null && HallPlan.OnFixture(Hall, place) ? "Something is already built in there" : null);

        /// Odanın cümle içindeki adı.
        public static string InText(RoomKind kind) { string name = Def(kind).name; return name.StartsWith("VIP") ? name : name.ToLowerInvariant(); }

        /// Oda geri satılmaz: pencerede ilk basış sorar, aynı odaya ikinci basış alır.
        (RoomKind room, float width)? asked;
        public bool Asked(RoomDef r) => asked?.room == r.kind;
        public bool Asked(RoomDef r, float width) => asked is { } a && a.room == r.kind && Mathf.Abs(a.width - width) < .01f;
        public void Forget() { asked = null; askedWider = false; askedParcel = null; askedStep = null; askedSale = null; }
        /// true: alındı. false: soruldu (Asked) ya da alınamıyor (WhyNot). Öteki boya basınca soru ona geçer.
        public bool Press(RoomDef r, float width = 0, RoomPlace here = null)
        {
            bool sure = Asked(r, width);
            Forget();
            if (WhyNot(r, width, here) != null) return false;
            if (sure) return Buy(r, width, here);
            asked = (r.kind, width);
            return false;
        }

        // ---------- bütün odalar (hedef) ----------
        /// Bu mekânda satılan odalardan kaçı açık, kaçı daha açılabilir? Büyük odalar alınınca sığmayanlar sayılmaz.
        /// Lokanta (#935), mutfak (#1005) ve teras (#1006) isteğe bağlıdır, hedefe girmez.
        static List<RoomDef> ForGoal(Predicate<RoomDef> also) => OnSale.FindAll(r => r.kind is not (RoomKind.Restaurant or RoomKind.Kitchen or RoomKind.Terrace) && also(r));
        public static int Opened => ForGoal(r => Has(r.kind)).Count;
        public static int Left => Hall == null ? -1 : ForGoal(CanOpen).Count;
        static bool CanOpen(RoomDef r) => !Has(r.kind) && (r.outside || Hall.rooms.Count < Limit && Sizes(r.kind) is { Length: > 0 } s && HasPlace(r.kind, s[0]));
        /// Satın alınabilecek oda kaldı mı? İsteğe bağlı olanlar da sayılır (#1365).
        public static bool AnyForSale => Hall != null && OnSale.Exists(r => !r.retired && CanOpen(r));

        // ---------- satın alma ----------
        public override void MovedIn() { Data.lines.Clear(); Forget(); }
        /// Bu mekânda odaya ödenen; bilinmiyorsa null.
        public int? Paid(RoomKind kind) => Has(kind) ? Data.Of(kind.ToString()) : null;
        /// Odalara ve salonu genişletmeye ödenen toplam.
        public int PaidTotal => Data.Total;

        /// Odanın tablodaki yeri, duvarların içi; oradaki boşluğa bakmaz. Bu mekânda satılmıyorsa ya da salona sığmıyorsa null.
        public static Rect? Lot(RoomKind kind)
        {
            if (Hall == null) return null;
            if (Spread) return Array.Find(Lots, l => l.room == kind) is { width: > 0 } own && RoomEdges.First(Hall, kind.ToString(), own.width, true) is { } first ? HallPlan.Of(first) : null;
            var h = HallPlan.Hall(Hall);
            float at = h.xMin;
            foreach (var lot in Lots)
            {
                // tablonun dışındaki odalar: yeri sığmasa da salonda boş yer varsa açılır (Find), o yüzden sağ uca yazılır
                float left = RoomDefs.Extra(kind) ? Mathf.Min(at, h.xMax - lot.width) : at;
                if (lot.room == kind) return left + lot.width > h.xMax + .01f ? null : new Rect(left, h.yMin - HallPlan.Wall - HallPlan.DepthOf(Hall), lot.width, HallPlan.DepthOf(Hall));
                at += lot.width + HallPlan.Wall;
            }
            return null;
        }

        /// Odanın açılacağı yer ve kayacak odalar. width 0: tablodaki ölçü, boşsa tablodaki yeri. Yer yoksa null.
        static (RoomOrder.Spot spot, float width)? Find(RoomKind kind, float width, RoomPlace here = null)
        {
            if (Hall == null || Lot(kind) is not { } lot) return null;
            float w = width > 0 ? width : lot.width;
            if (here != null) return w <= here.width + .01f ? (new RoomOrder.Spot { left = here.left }, w) : null;
            return RoomOrder.Find(Hall, kind.ToString(), w, width > 0 ? null : lot.xMin) is { } spot ? (spot, w) : null;
        }
        /// Odaya yer var mı? Kapısının önüne bakılmaz.
        static bool HasPlace(RoomKind kind, float width) => Spread ? Lot(kind) != null && RoomEdges.First(Hall, kind.ToString(), LotWidth(kind, width)) != null : Find(kind, width) != null;
        /// 1. mekânda yeni odanın yeri: uygun ilk yer, hiçbiri uymuyorsa kenarın başı.
        static RoomZone Plot(RoomKind kind, float width, RoomPlace here = null) => RoomEdges.Find(Hall, kind.ToString(), LotWidth(kind, width), out _, here?.edge) ?? RoomEdges.First(Hall, kind.ToString(), LotWidth(kind, width), false, here?.edge);
        /// Alınırsa nerede duracak? Planda gösterilir. Yer yoksa null.
        public static Rect? Preview(RoomKind kind, float width) => Spread ? Lot(kind) != null && Plot(kind, width) is { } z ? HallPlan.Of(z) : null : Find(kind, width) is { } f ? Area(f.spot.left, f.width) : null;
        static Rect Area(float left, float width) => new(left, HallPlan.Hall(Hall).yMin - HallPlan.Wall - HallPlan.DepthOf(Hall), width, HallPlan.DepthOf(Hall));

        /// Oda neden alınamıyor? Alınabiliyorsa null. width: oyuncunun seçtiği boy (Sizes); 0: tablodaki ölçü (F1 menüsü, testler).
        /// here: oyuncunun salonda bastığı boş yer (#991); verilmezse uygun ilk yer.
        public string WhyNot(RoomDef r, float width = 0, RoomPlace here = null)
        {
            if (Has(r.kind)) return "Already yours";
            if (r.retired) return "Not for sale";
            if (r.outside ? r.venue != Tier : Lot(r.kind) == null) return r.venue > (G.Venue?.tier ?? 1) ? $"Opens at venue {r.venue}" : "Not for sale here";
            if (G.Phase != Phase.Day) return "Only by day";
            if (G.Find<FirstNight>()?.Guiding == true) return FirstNight.Later;
            if (!r.outside && Hall.rooms.Count >= Limit) return "No more rooms fit in this building";
            if (r.kind == RoomKind.Toilet && !HasPlumbing) return NeedsPlumbing;
            int price = PriceOf(r, width);
            if (G.Cash < price) return $"{Lang.Money(price - G.Cash)} short";
            if (r.outside) return null;
            if (Spread) return RoomEdges.Find(Hall, r.kind.ToString(), LotWidth(r.kind, width), out string stop, here?.edge) != null ? null : stop;
            if (Find(r.kind, width, here) is not { } place) return RoomOrder.NoSpace;
            // ön duvar ilk odayla birlikte kalkar, üstündekiler havada kalmasın
            if (Hall.rooms.Count == 0 && Hall.items.Exists(i => i.host == FrontWall)) return "Take down what hangs where the rooms open";
            return RoomOrder.WhyNot(Hall, place.spot.moves, out _, (r.kind.ToString(), place.spot.left, place.width));
        }
        /// Bu engele basınca Venue penceresi açılır (RoomPanel).
        public const string NeedsPlumbing = "Buy Plumbing in Venue";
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
        public bool Buy(RoomDef r, float width = 0, RoomPlace here = null)
        {
            if (WhyNot(r, width, here) != null) return false;
            int price = PriceOf(r, width);
            Data.Add(r.kind.ToString(), price);
            G.Add(Stat.Cash, -price, r.name);
            Open(r, width, null, here, Waits(r) ? G.Night + 1 : 0);
            return true;
        }

        // ---------- satış ----------
        RoomKind? askedSale;
        public bool AskedSale(RoomKind kind) => askedSale == kind;
        /// Odaya ve basamaklarına ödenenin yarısı; ödenen bilinmiyorsa bugünkü bedelinin yarısı.
        public int SaleOf(RoomKind kind)
        {
            if (Zone(kind) is not { } z) return 0;
            int paid = 0;
            foreach (var line in Data.lines) if (PaidFor(line, kind)) paid += line.price;
            return (paid > 0 ? paid : PriceOf(RoomDefs.Of(kind), HallPlan.WidthOf(z))) / 2;
        }
        static bool PaidFor(PaidList.Line line, RoomKind kind) => line.what == kind.ToString() || line.what.StartsWith(kind + " ");

        /// Yalnız satıştan kalkan oda satılır. Satılamıyorsa nedeni.
        public string WhyNotSell(RoomKind kind) => WhyNotClose(kind, false);

        string WhyNotClose(RoomKind kind, bool dev)
        {
            if (!Has(kind)) return "Not yours yet";
            if (!dev && !RoomDefs.Of(kind).retired) return "A room stays with the building";
            if (G.Phase != Phase.Day) return "Only by day";
            var left = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(Hall));
            foreach (var d in Inside(kind))
            {
                if (Storage.WhyNot(d, left) is { } why) return why;
                left.items.RemoveAll(i => i.id == d.id);
            }
            return null;
        }
        /// İlk basış sorar, ikincisi satar. true: satıldı.
        public bool PressSell(RoomKind kind)
        {
            bool sure = AskedSale(kind);
            Forget();
            if (WhyNotSell(kind) != null) return false;
            if (sure) return Sell(kind);
            askedSale = kind;
            return false;
        }
        /// Oda kapanır, içindekiler karton kutuya girer. Para döndüğü için geri alınmaz.
        public bool Sell(RoomKind kind)
        {
            if (WhyNotSell(kind) != null) return false;
            CloseRoom(kind, SaleOf(kind));
            return true;
        }

        // F1: kutu ve yer kuralları aynı, para el değiştirmez.
        internal string ToggleRoom(RoomKind kind)
        {
            if (G.Phase != Phase.Day) return "Only by day";
            if (Has(kind))
            {
                if (WhyNotClose(kind, true) is { } why) return why;
                CloseRoom(kind, 0);
                return null;
            }
            var r = Def(kind);
            if (!OnSale.Exists(d => d.kind == kind) && !(r.retired && Lot(kind) != null)) return "Not available here";
            if (!OpenAvailable(r)) return RoomOrder.NoSpace;
            if (kind == RoomKind.Toilet) G.Find<Renovation>()?.WaterForToilet();
            return null;
        }

        internal void FinishBuilding()
        {
            if (Hall == null || G.Phase != Phase.Day) return;
            void Finish(LayoutData l) { foreach (var z in l.rooms) z.opens = 0; }
            if (World.I && World.I.data == Hall) World.I.Extend(Finish);
            else Finish(Hall);
        }

        void CloseRoom(RoomKind kind, int back)
        {
            if (BuildController.I) { BuildController.I.Cancel(); BuildController.I.Select(null); }
            bool shown = World.I && World.I.data == Hall;
            foreach (var d in Inside(kind))
                if (shown) World.I.PutInBox(d.id);
                else if (Hall.items.Remove(d)) Hall.box.Add(d);
            void Close(LayoutData l)
            {
                string room = kind.ToString();
                if (Def(kind).outside) l.works.Remove(room);
                else if (Spread) RoomEdges.KeepPaint(l, () => l.rooms.RemoveAll(z => z.room == room));
                else l.rooms.RemoveAll(z => z.room == room);
                l.tiles.RemoveAll(t => t.room == room);
                l.paints.RemoveAll(p => p.room == room);
            }
            if (shown) { World.I.Extend(Close); World.I.ClearUndo(); }
            else Close(Hall);
            Data.lines.RemoveAll(line => PaidFor(line, kind));
            if (back != 0) G.Add(Stat.Cash, back, RoomDefs.Of(kind).name);
        }
        /// Odadaki eşyalar, duvarındakilerle birlikte.
        static List<ItemData> Inside(RoomKind kind) => Area(kind) is { } area ? Hall.items.FindAll(d => area.Contains(HallPlan.Spot(Hall, d))) : new();

        // ---------- yer değiştirme ----------
        /// Oda komşusuyla neden yer değiştiremiyor? side: 1 sağdaki, -1 sokak tarafındaki. Değiştirebiliyorsa null, komşusu yoksa "".
        public string WhyNotSwap(RoomKind kind, int side)
        {
            if (Spread)
            {
                RoomEdges.Trade(Hall, kind.ToString(), side, out string stop);
                return stop == "" ? "" : G.Phase != Phase.Day ? "Only by day" : stop;
            }
            if (Hall == null || RoomOrder.Swap(Hall, kind.ToString(), side) is not { } moves) return "";
            return G.Phase != Phase.Day ? "Only by day" : RoomOrder.WhyNot(Hall, moves, out _);
        }
        /// Bedavadır. Önceki eşya hamleleri geri alınabilir kalır; odaların sırası geri alınmaz, yeniden değiştirilir.
        public bool Swap(RoomKind kind, int side)
        {
            if (WhyNotSwap(kind, side) != null) return false;
            if (Spread) { Trade(RoomEdges.Trade(Hall, kind.ToString(), side, out _)); return true; }
            Shift(RoomOrder.Swap(Hall, kind.ToString(), side));
            return true;
        }
        /// Odalar geri alma listesindeki eski hâllerde de aynı yere kayar: geri gelen eşya odasının yeni yerinde durur.
        void Shift(Dictionary<string, float> moves)
        {
            if (moves.Count == 0) return;
            if (BuildController.I) { BuildController.I.Cancel(); BuildController.I.Select(null); }
            RoomOrder.WhyNot(Hall, moves, out var doors);
            void Move(LayoutData l) => RoomOrder.Apply(l, moves, doors);
            if (World.I && World.I.data == Hall) World.I.Extend(Move, l => Fits(l, moves.Keys));
            else Move(Hall);
        }

        /// 1. mekânda iki oda kenar değiştirir. Geri alma listesinde, yeni açılan duvarda bir şeyin asılı olduğu hâller kalmaz.
        void Trade(List<RoomZone> goals)
        {
            if (BuildController.I) { BuildController.I.Cancel(); BuildController.I.Select(null); }
            bool clear = true;
            void Move(LayoutData l) { clear = goals.TrueForAll(z => HangsNothing(l, z)); RoomEdges.KeepPaint(l, () => RoomEdges.Carry(l, goals)); }
            if (World.I && World.I.data == Hall) World.I.Extend(Move, l => clear && Fits(l, goals.ConvertAll(z => z.room)));
            else Move(Hall);
        }
        /// Odanın geleceği yerde salonun duvarı boş mu? O kenarda şimdi duran odanın kendi duvarındakiler sayılmaz, onlar odayla gider.
        static bool HangsNothing(LayoutData l, RoomZone z)
        {
            var hall = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(l));
            hall.items.RemoveAll(d => d.host < 0 && HallPlan.Runs(l, -d.host - 1).Exists(r => r.room != "" && d.u >= r.a && d.u <= r.b));
            return RoomEdges.Clear(hall, z);
        }

        /// width 0: tablodaki ölçü. at: denemede odanın yeri; verilmezse bulunan ilk yer, gerekirse ötekiler kayar.
        void Open(RoomDef r, float width = 0, Rect? at = null, RoomPlace here = null, int opens = 0)
        {
            if (BuildController.I) BuildController.I.Cancel();
            Action<LayoutData> add;
            Predicate<LayoutData> fits = null;
            if (r.outside) add = d => d.works.Add(r.kind.ToString());
            else if (Spread)
            {
                var zone = Plot(r.kind, width, here);
                zone.opens = opens;
                bool clear = true;
                add = d =>
                {
                    clear = RoomEdges.Clear(d, zone);
                    RoomEdges.KeepPaint(d, () => d.rooms.Add(JsonUtility.FromJson<RoomZone>(JsonUtility.ToJson(zone))));
                };
                fits = d => clear && Fits(d, zone, false);
            }
            else
            {
                if (at == null && Find(r.kind, width, here) is { } place)
                {
                    Shift(place.spot.moves);
                    at = Area(place.spot.left, place.width);
                }
                var lot = at ?? Lot(r.kind).Value;
                var zone = new RoomZone { room = r.kind.ToString(), x = lot.center.x, z = lot.center.y, w = lot.width, d = lot.height, door = HallPlan.FindDoor(Hall, lot) ?? lot.center.x, opens = opens };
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

        /// Geri alınacak eski bir hâl, odalar kaydıktan sonra da durabiliyor mu? Yeni kapıların önünde, odanın sabit parçalarının üstünde
        /// ve artık olmayan duvarda bir şey kalmaz.
        static bool Fits(LayoutData l, ICollection<string> moved)
        {
            var ways = l.rooms.FindAll(z => moved.Contains(z.room)).ConvertAll(z => HallPlan.Way(l, z));
            foreach (var i in l.items)
            {
                if (Catalog.Get(i.type) is not { } def) continue;
                if (def.wall)
                {
                    float half = World.WallHalf(i).x - .02f;
                    if (i.host < 0 && !HallPlan.Spans(l, -i.host - 1).Exists(s => i.u - half >= s.a && i.u + half <= s.b)) return false;
                    continue;
                }
                var place = PlacedItem.FootprintOf(i, Catalog.Build(i));
                if (!def.flat && ways.Exists(w => place.Overlaps(w, .02f)) || HallPlan.OnFixture(l, place)) return false;
            }
            return true;
        }

        /// Oda iyi bir yerde ve çalışıyor mu (#989)? Kötü yerin cezası yoktur.
        public static bool PlaceActive(RoomKind kind)
        {
            if (Hall == null || Building.IsFlooded(kind) || Unfinished(kind)) return false;
            foreach (var zone in Hall.rooms)
            {
                if (!zone.Is(kind)) continue;
                var area = HallPlan.Of(zone);
                if (!Zones.GoodPlace(Game.I, kind, area)) return false;
                if (kind == RoomKind.Vault) return true;
                foreach (var d in Hall.items)
                    if ((kind == RoomKind.Bar ? Bars.Is(d.type) : d.type == "wc") &&
                        area.Contains(new Vector2(d.x, d.z)) && !d.broken && Game.I.OutOfUse(d) == null) return true;
            }
            return false;
        }

        /// İki içki arasındaki sürenin katı.
        public static float DrinkInterval => PlaceActive(RoomKind.Bar) ? 1 - Zones.PlaceBonus : 1;

        /// Muhasebeci ancak kasa odası varsa işe alınır.
        public override void Mods(ModSheet m)
        {
            if (PlaceActive(RoomKind.Vault)) m.Times(Tycoon.Press.RobberyTimes, 1 - Zones.PlaceBonus, "Vault far from the door");
            if (Ready(RoomKind.Vault)) m.Add(Staff.SafeRoom, 1, "Vault");
            if (Works(RoomKind.Office)) m.Add(CardTime, RoomDefs.OfficeSeconds, Def(RoomKind.Office).name);
            LevelMods(m);
        }

        // ---------- gece sonu ----------
        // Odaların kirasını mekânınkiyle birlikte Costs keser (Costs.RentDue): ikisi de borç taksidinden sonradır (#687).
        /// Bu gece ödenecek oda kirası: ev sahibinin zammı (2.8) ve muhasebecinin indirimi odaların kirasına da işler.
        int Due => DueOf(Rent);
        /// Tablodaki kiranın bu gece kasadan düşecek hâli. Costs.RentDue ile aynı çarpanlar.
        public int DueOf(int rent) => Mathf.RoundToInt(rent * G.Value(Building.RentTimes) * G.Value(Mod.Costs));
        /// Bina satın alındı: ne mekân ne oda kira öder.
        public bool NoRent => G.Value(Building.RentTimes) == 0;

        // ---------- deneme ----------
        /// Bu mekânın bütün odalarını bedava açar.
        public void OpenAll()
        {
            foreach (var r in OnSale)
                if (!Has(r.kind) && G.Phase == Phase.Day) OpenAvailable(r);
            G.Find<Renovation>()?.WaterForToilet();
        }

        bool OpenAvailable(RoomDef r)
        {
            float width = r.outside || HasPlace(r.kind, 0) ? 0 : Sizes(r.kind)[0];
            if (!r.outside && !HasPlace(r.kind, width)) return false;
            Open(r, width);
            return true;
        }
        /// Deneme: yalnız müdür odasını bedava açar. false: alınamıyor (mekân, gündüz ya da yer).
        public bool OpenOffice() => OpenFree(RoomKind.Office);
        public bool OpenRestaurant()
        {
            var r = RoomDefs.Of(RoomKind.Restaurant);
            if (Hall == null || Tier != r.venue || G.Phase != Phase.Day || Has(r.kind)) return false;
            Open(r);
            return true;
        }
        public bool OpenFree(RoomKind kind)
        {
            var r = RoomDefs.Of(kind);
            if (Hall == null || G.Phase != Phase.Day || Has(r.kind) || Find(r.kind, 0) == null) return false;
            Open(r);
            return true;
        }
        /// Deneme: satıştan kalkan slot salonunu, eski kayıttaki gibi bedava açar. false: açılamıyor.
        public bool OpenOldSlotHall(float width = 0)
        {
            var r = RoomDefs.Of(RoomKind.SlotHall);
            if (Hall == null || G.Phase != Phase.Day || Has(r.kind) || !HasPlace(r.kind, width)) return false;
            Open(r, width);
            return true;
        }
        /// Basamağı olan her odayı bedava bir basamak çıkarır. false: çıkacak oda yok.
        public bool RaiseAll()
        {
            if (Hall == null || G.Phase != Phase.Day) return false;
            var up = Hall.rooms.FindAll(z => RoomDefs.Of(z) is { } r && NextStep(r.kind) != null).ConvertAll(z => (z.room, to: LevelOf(z) + 1));
            if (up.Count == 0) return false;
            void Raise(LayoutData l) { foreach (var (room, to) in up) if (l.rooms.Find(z => z.room == room) is { } z) z.level = to; }
            if (World.I && World.I.data == Hall) World.I.Extend(Raise);
            else Raise(Hall);
            return true;
        }

        public override void Dev(DevMenu m)
        {
            m.Button("Add every room", OpenAll);
            m.Button("Build the last room tonight", () =>
            {
                if (G.Phase != Phase.Day || Hall is not { rooms: { Count: > 0 } }) { Hud.I.Toast("Buy a room first"); return; }
                string last = Hall.rooms[^1].room; int night = G.Night + 1;
                void Close(LayoutData l) { if (l.rooms.Find(z => z.room == last) is { } z) z.opens = night; }
                if (World.I && World.I.data == Hall) World.I.Extend(Close); else Close(Hall);
            });
            m.Button("Add the race book", () =>
            {
                if (OpenFree(RoomKind.RaceBook))
                {
                    var d = Catalog.Get(RaceBookPack.Id).NewData();
                    if (RaceBookPack.FindWall(World.I, d) || ItemShop.FindSpot(World.I, d)) World.I.Add(d);
                    return;
                }
                Hud.I.Toast(Has(RoomKind.RaceBook) ? "Already yours" : G.Phase != Phase.Day ? "Only by day" : Tier < 3 ? "Opens at venue 3" : RoomOrder.NoSpace);
            });
            m.Button("Add the boss's office", () => { if (!OpenOffice()) Hud.I.Toast(Has(RoomKind.Office) ? "Already yours" : G.Phase != Phase.Day ? "Only by day" : Tier < RoomDefs.Of(RoomKind.Office).venue ? "Opens at venue 2" : RoomOrder.NoSpace); });
            m.Button("Add an old slot hall", () => { if (!OpenOldSlotHall()) Hud.I.Toast(Has(RoomKind.SlotHall) ? "Already yours" : G.Phase != Phase.Day ? "Only by day" : Tier < 2 ? "Opens at venue 2" : RoomOrder.NoSpace); });
            foreach (var p in Parcels)
            {
                var parcel = p;
                if (Tier == 0 || Owns(p.kind)) continue;
                m.Button(p.name, () => { int price = PriceOf(parcel, Tier); if (G.Phase == Phase.Day && G.Cash < price) G.Set(Stat.Cash, price, "Dev menu"); if (!Buy(parcel.kind)) Hud.I.Toast(WhyNot(parcel.kind)); });
            }
            m.Button("Raise every room a level", () => { if (!RaiseAll()) Hud.I.Toast(G.Phase == Phase.Day ? "No room to raise" : "Only by day"); });
            m.Row("Room stars", () => Hall == null || Hall.rooms.Count == 0 ? "No rooms" : string.Join(", ", Hall.rooms.ConvertAll(z => RoomDefs.Of(z) is { } r ? $"{r.name} {Stars(r.kind)}" : "?")));
            m.Row("Room rent", () => Lang.Money(Due));
            m.Row("Well placed rooms", () => string.Join(", ", System.Array.FindAll(new[] { RoomKind.Bar, RoomKind.Vault, RoomKind.Toilet }, PlaceActive)) is { Length: > 0 } s ? s : "None");
            if (Tier > 0) m.Row("Room price scale", () => $"x{Lang.Dec(RoomDefs.PriceScale[Mathf.Clamp(Tier - 1, 0, RoomDefs.PriceScale.Length - 1)], "0.#")}");
            m.Button("Open Rooms", () => { m.Toggle(); TycoonHud.I.Press("Rooms"); });
            m.Button("Own the building (no rent)", () => G.Find<Building>()?.BuyBuilding());
        }
    }

    /// Binanın suyu var mı? Tadilat sistemi (Renovation) uygular; tuvalet su tesisatı ister.
    public interface IPlumbing { bool HasPlumbing { get; } }
}
