using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    // Kumarhanenin servisi ve karşılaması (#1003): beş yeni eşya ve kuyruklu piyanonun çalması (kendisi PackSalon.cs'te).
    // Çalışmayan eşyanın etkisi yoktur, ikincisi bir şey eklemez.

    /// Servis eşyalarının etkisi ve sayıları. Hepsi öneri, denge işi (#1010) burayı ayarlar.
    public class Service : GameSystem
    {
        public const string Cigars = "cigarcabinet", Champagne = "champagne", Buffet = "buffet", Door = "revolvingdoor", Phone = "goldphone", Piano = "grandpiano";
        /// Rapordaki malzeme satırı ve bir gecelik tutarı.
        public const string Food = "Buffet food";
        public const int FoodCost = 150;
        /// Büfe varken müşteri bu kadar uzun kalır.
        public const float FoodStay = 1.05f;
        /// VIP masasında içilen her kadehin yanında satılan puro, içkinin fiyatının bu kadarı (1: aynı fiyat).
        public const float CigarShare = 1;
        /// Şampanya gelen masadakilerin keyfi gece boyunca bu kadar artar, kişi başına bir kez. İki servisin arası, saniye.
        public const float ToastMood = 5, ToastRest = 8;
        /// Döner kapı girenin masaya varışını bu kadar saniye kısaltır, kapı olayı bir kişi geç başlar.
        public const float DoorSaves = 1.5f;
        /// Telefon sabah çalar: balina gelecekse ya da düzgün bir VIP masa istiyorsa (karar için vakit olsun, #1162).
        public const string Booked = "Phone call: a whale books a table for tonight.";
        public const string NeedsTable = "Phone call: a whale wants a fair VIP table tonight.";
        /// Telefonun son aradığı haber ve kaç kez çaldığı (testler).
        internal string LastCall { get; private set; }
        internal int Calls { get; private set; }
        /// Piyano bu kadar saniyede bir cümle çalar.
        const float PhraseFrom = 5, PhraseTo = 8;
        /// Kendi zarı: salondaki insanların hareket sırası piyanodan etkilenmez.
        readonly System.Random tune = new(1003);

        /// NightFloor (10) ve balinadan (15) sonra.
        public override int Order => 16;

        public static bool Has(Game g, string type) => BackRoom.Has(g, type);

        // ---------- hesap ----------
        /// Yemeğin kalış süresine etkisi. Mutfak (#1005) da buradan geçer: ikisi birden varsa büyüğü sayılır, üst üste binmez.
        public static float StayTimes(Game g) => Mathf.Max(Has(g, Buffet) ? FoodStay : 1, Kitchen.Open ? KitchenNumbers.FoodStay : 1);
        /// Gecenin planına yazılır; gece içinde bozulan eşya da buradan düşer (NightShift.Look).
        public static void Fill(Game g, NightPlan p)
        {
            p.cigars = Has(g, Cigars) ? CigarShare : 0;
            p.champagne = Has(g, Champagne);
            p.foodStay = StayTimes(g);
            p.doorSaves = Has(g, Door) ? DoorSaves : 0;
        }

        /// Puro dolabı yalnız VIP odada satar.
        public override string OutOfUse(ItemData d) => d?.type == Cigars && Rooms.At(new Vector2(d.x, d.z)) != RoomKind.Vip ? "Works only in the VIP room" : null;

        /// Malzeme parası: büfe çalışıyorsa her gece aynı.
        public static int FoodDue(Game g) => Has(g, Buffet) && !g.OnBoat && !BoatNight.Tonight ? FoodCost : 0;
        public override void NightEnd(NightReport report)
        {
            serving.Clear();
            if (FoodDue(G) is > 0 and var cost) G.Add(Stat.Cash, -cost, Food);
        }

        // ---------- gün ----------
        /// Sabah balina haberi: oyuncu gün içinde VIP masanın kuralını, konumunu ya da tamirini ayarlayabilir.
        public override void DayStart()
        {
            if (!WhaleBooked) return;
            RingPhone(WhaleTableReady ? Booked : NeedsTable);
        }

        // ---------- gece ----------
        /// Kazancın masada görünmesini bekleyen servis.
        readonly List<(Guest winner, List<Guest> table, float latest)> serving = new();
        float phraseIn;
        /// Bu gece masaya çıkan servis sayısı.
        public int Served { get; private set; }

        NightSim Sim => G.Find<NightShift>()?.Sim;
        NightFloor Floor => G.Find<NightFloor>();

        public override void NightStart()
        {
            serving.Clear();
            (Served, phraseIn) = (0, 2);
            if (Sim is not { } sim) return;
            sim.Toasted += (winner, table) => { Served++; if (!G.Skipping) serving.Add((winner, table.players.ToList(), G.Clock + HallCheer.Latest)); };
            if (Floor is { } floor) floor.Cheer.Started += a => Serve(s => floor.BodyOf(s.winner) == a);
        }

        public override void Tick(float dt)
        {
            if (G.Phase != Phase.Night || G.Skipping) return;
            Serve(s => G.Clock >= s.latest);
            if ((phraseIn -= dt) <= 0) { phraseIn = Mathf.Lerp(PhraseFrom, PhraseTo, (float)tune.NextDouble()); Play(); }
        }

        /// Kadehler masaya gelir: yakındaki garson tepsiden verir, ötekiler kendi kadehini kaldırır.
        void Serve(System.Predicate<(Guest winner, List<Guest> table, float latest)> ready)
        {
            for (int i = serving.Count - 1; i >= 0; i--)
            {
                if (!ready(serving[i])) continue;
                Floor?.Round(serving[i].table);
                serving.RemoveAt(i);
                Pop();
            }
        }
        /// Kulenin üstünde şişe simgesi ve kadeh sesi.
        static void Pop()
        {
            if (!World.I || !StoryUI.I) return;
            foreach (var p in World.I.items.Values)
            {
                if (!p || p.data.type != Champagne) continue;
                StoryUI.I.Bubble(p.transform, p.built.height * p.data.scale + .2f, Ico.Bottle, 2);
                Sfx.At("glass", p.transform.position, .3f);
            }
        }

        // ---------- altın telefon ----------
        /// Bu gece balina geliyor mu? Gündüz aynı zarın sonucuna bakar, gece planlanan gelişi okur.
        public bool WhaleBooked => Has(G, Phone) && G.Find<Whales>() is { BookedTonight: true };
        /// Balinanın oturabileceği açık, kurallı bir VIP masası şu an düzende var mı?
        public bool WhaleTableReady => G.Find<Whales>() is { HasFairTable: true };
        void RingPhone(string text)
        {
            LastCall = text; Calls++;
            if (World.I && World.I.data == G.Venue?.hall) foreach (var p in World.I.items.Values) if (p.data.type == Phone) p.Ring();
            Sfx.Play("ring");
            if (Hud.I) Hud.I.Toast(text, true);
        }

        // ---------- piyano ----------
        void Play()
        {
            if (!World.I || !StoryUI.I || !Has(G, Piano)) return;
            foreach (var p in World.I.items.Values)
            {
                if (!p || p.data.type != Piano || G.OutOfUse(p.data) != null) continue;
                Sfx.Soft("piano", p.transform.position, .45f, tune.Next(4) switch { 0 => .84f, 1 => 1, 2 => 1.12f, _ => 1.26f });
                StoryUI.I.Bubble(p.transform, p.built.height * p.data.scale + .15f, Ico.Note, 1.6f);
                return;
            }
        }

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            m.Button("Place the service items", () =>
            {
                if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; }
                foreach (var key in new[] { Champagne, Buffet, Door, Phone, Piano }) if (G.Find<ItemShop>().Gift(Catalog.Get(key)) != true) Hud.I.Toast("No room for " + Catalog.Get(key).name);
                if (Rooms.Area(RoomKind.Vip) is { } vip) PlaceCigars(vip); else Hud.I.Toast("The cigar cabinet needs a VIP room");
            });
            m.Row("Whale call", () => G.Find<Whales>() is not { } w ? "-" : !w.BookedTonight ? "Not tonight" : WhaleTableReady ? "Booked" : "Needs a fair VIP table",
                ("ring", () => RingPhone(WhaleTableReady ? Booked : NeedsTable)));
            m.Row("Service", () => $"cigars {(Has(G, Cigars) ? "on" : "off")}, stay x{StayTimes(G):0.00}, food {Lang.Money(FoodDue(G))}, door {(Has(G, Door) ? $"-{DoorSaves:0.0} s" : "off")}, champagne {Served}",
                ("champagne", () =>
                {
                    if (Sim?.Plan.tables.Find(t => t.players.Count > 0) is not { } t) { Hud.I.Toast("Only at night, with guests at a table"); return; }
                    Floor?.Round(t.players);
                    Pop();
                }),
                ("phone", () => RingPhone(WhaleTableReady ? Booked : NeedsTable)), ("piano", Play));
        }
        static void PlaceCigars(Rect vip)
        {
            var d = Catalog.Get(Cigars).NewData();
            // Arka duvara dayanır, camlı yüzü odaya ve kameraya bakar (#1171).
            for (float z = vip.yMax - .3f; z > vip.yMin; z -= .2f)
                for (float x = vip.xMin + .55f; x < vip.xMax; x += .2f)
                {
                    (d.x, d.z, d.rot) = (x, z, 0);
                    if (!World.I.CanPlace(d, out _)) continue;
                    World.I.Add(d);
                    return;
                }
            Hud.I.Toast("No room for the cigar cabinet");
        }
    }

    /// Döner kapı girişin içinde durur, kanatlı kapının yerini alır (DoorLeaves). Yeri sabittir: nereye konursa kapıya oturur.
    public static class RevolvingDoor
    {
        /// Duvarın iç yüzünden içeri, metre.
        const float Inside = .3f;
        public const string Wings = "doorwings";
        /// Biri geçerken ve boşta dönüş hızı, derece/saniye.
        const float Fast = 210, Reach = 1.3f;

        public static Vector2 Spot(LayoutData l) => new(-l.room.w / 2 + Inside, 0);
        public static void Snap(LayoutData l, ItemData d) => (d.x, d.z, d.rot) = (Spot(l).x, 0, 0);

        /// Kapıda başka bir döner kapı ya da yolunu kesen bir eşya var mı?
        public static bool Fits(World w, ItemData d, out string why)
        {
            why = null;
            if (HallPlan.Spread(w.data)) why = "This entrance is too small";
            var o = PlacedItem.FootprintOf(d, Catalog.Build(d));
            foreach (var p in w.items.Values)
            {
                if (why != null) break;
                if (p.data.id == d.id || p.def.wall || p.def.flat) continue;
                if (p.data.type == Service.Door) why = "One revolving door is enough";
                else if (o.Overlaps(p.Footprint, .02f)) why = World.Overlap(p.def);
            }
            return why == null;
        }

        /// Girişte döner kapı var mı? Kanatlı kapı o zaman görünmez.
        public static bool Here
        {
            get
            {
                if (World.I && GameMode.HouseEdge) foreach (var d in World.I.data.items) if (d.type == Service.Door) return true;
                return false;
            }
        }

        static float speed;
        /// Döner kapının sesi bu saniyede bir çalar; kayda girmez.
        const float SoundEvery = 1.5f;
        static float soundIn;
        /// Biri yaklaşınca hızlanır, arkasından yavaşlayıp durur.
        public static void Turn(PlacedItem door, float dt)
        {
            if (dt <= 0 || !door.Part(Wings)) return;
            var at = new Vector2(door.transform.position.x, door.transform.position.z);
            bool someone = false;
            if (Crowd.I) foreach (var a in Crowd.I.all) if (a && !a.Unborn && (a.waitAt == null || a.wantsOut) && !a.Using && (a.Pos2 - at).sqrMagnitude < Reach * Reach) { someone = true; break; }
            speed = Mathf.MoveTowards(speed, someone ? Fast : 0, (someone ? 900 : 160) * dt);
            if (speed > 0) door.Part(Wings).Rotate(0, -speed * dt, 0, Space.Self);
            if (!someone) { soundIn = 0; return; }
            if ((soundIn -= dt) <= 0)
            {
                soundIn = SoundEvery;
                Sfx.Now("revolving", door.transform.position, .34f);
            }
        }
    }

    public class CigarCabinetPack : ItemPack
    {
        public override string Key => Service.Cigars;
        public override string EnglishName => "Cigar cabinet";
        public override int Venue => 3;
        public override string Does => "In the VIP room, guests buy a cigar with every drink.";
        public override ItemDef MakeCard() => new() { cat = PackWords.BarAndCash, b = new Swatch(PackWords.Wood, Palette.Woods, 3), build = Shapes.CigarCabinet };
        public override ItemStat MakeStats() => new() { price = 900, appeal = 2 };
    }

    public class ChampagneTowerPack : ItemPack
    {
        public override string Key => Service.Champagne;
        public override string EnglishName => "Champagne tower";
        public override int Venue => 3;
        public override string Does => "A big win brings champagne to the table and everyone there is happier.";
        public override ItemDef MakeCard() => new() { cat = PackWords.BarAndCash, a = new Swatch(PackWords.Cloth, Palette.Fabrics, 6), build = Shapes.ChampagneTower };
        public override ItemStat MakeStats() => new() { price = 600, appeal = 3 };
    }

    public class BuffetPack : ItemPack
    {
        public override string Key => Service.Buffet;
        public override string EnglishName => "Buffet";
        public override int Venue => 3;
        public override string Does => $"Guests stay a little longer. Food costs ${Service.FoodCost} every night.";
        public override ItemDef MakeCard() => new() { cat = PackWords.BarAndCash, a = new Swatch(PackWords.Cloth, Palette.Fabrics), build = Shapes.Buffet };
        public override ItemStat MakeStats() => new() { price = 1800, appeal = 3, comfort = 2 };
    }

    public class RevolvingDoorPack : ItemPack
    {
        public override string Key => Service.Door;
        public override string EnglishName => "Revolving door";
        public override int Venue => 3;
        public override string Does => "Goes into the entrance. Guests get to the tables faster.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, b = new Swatch(PackWords.Wood, Palette.Woods, 3), build = Shapes.RevolvingDoor };
        public override ItemStat MakeStats() => new() { price = 2200, appeal = 4 };
    }

    public class GoldPhonePack : ItemPack
    {
        public override string Key => Service.Phone;
        public override string EnglishName => "Gold phone";
        public override int Venue => 3;
        public override string Does => "Rings in the morning if a whale wants a table tonight.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.GoldPhone };
        public override ItemStat MakeStats() => new() { price = 500, appeal = 1 };
    }
}
