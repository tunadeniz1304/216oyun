using System;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Oyundaki oda türleri. Kayıtta sırası değil adı durur.
    public enum RoomKind { Hall, Front, Toilet, Bar, SlotHall, Vault, SecretEntrance, Vip, Stage, Office, Security, Restaurant, CountRoom, LoadingDoor, Kitchen, RaceBook, Terrace }

    /// Odaya hangi oyunlar konabilir? Tables: krupiyeli masalar.
    public enum RoomGames { Any, Tables, None }

    /// Bir oda türü. Fiyat ve kira MASTER "Odalar" tablosundan.
    public class RoomDef
    {
        public RoomKind kind;
        /// about: ne açtığı, tek cümle. next: alınınca çıkan yazının sonu.
        public string name, about = "", next = "";
        /// En erken hangi mekânda.
        public int venue = 1;
        public int price, rent;
        /// Yalnız bu odaya konan eşyalar.
        public string[] only = Array.Empty<string>();
        public RoomGames games;
        /// İşi olmayan giremez: gezen müşteri ve personel buraya uğramaz, koltuklarına rastgele oturulmaz.
        public bool shut;
        /// Salonda yer tutmaz: binanın sokağa bakan yüzü ya da üst kattaki lokanta (#935). Planda yeri, oda sayısında ve "bütün odalar" hedefinde payı ayrıdır (Rooms.OnSale).
        public bool outside;
        /// Satıştan kalktı (#960): yeni alınmaz. Eski kayıtta alınmışsa durur, istenirse satılır (Rooms.Sell).
        public bool retired;

        // görünüş: Mats.FloorNames sırası, duvar boyası ve ahşabı
        public int floor = 4;
        public Pal paint = Pal.WallCream, wood = Pal.WoodMid;
    }

    /// Mekânın ön kenarında bir odaya ayrılan yer. Genişlikler duvarların içi, metre.
    public struct RoomLot
    {
        public RoomKind room;
        /// width: ölçü. Fiyat ve kira buna göredir; eski kayıtların, F1 menüsünün ve testlerin odası budur.
        /// small ve large: oyuncunun seçtiği iki boy (#444). Büyüğün işe yaramadığı odada ikisi de width'tir.
        public float width, small, large;
        public RoomLot(RoomKind room, float width, float small = 0, float large = 0) { this.room = room; this.width = width; this.small = small > 0 ? small : width; this.large = large > 0 ? large : width; }
        public float[] Sizes => large > small ? new[] { small, large } : new[] { small };
    }

    /// Oda tablosu. Bir oda, mekânın yerleri arasında (Lots) varsa orada satıştadır.
    /// Yeni odayı satışa açmak için: satırını tamamla (ne açtığı, görünüşü) ve mekânın yerlerine ekle.
    public static class RoomDefs
    {
        public static readonly RoomDef[] All =
        {
            new() { kind = RoomKind.Hall, name = "Main hall" }, // mekânla gelir
            new()
            {
                kind = RoomKind.Front, name = "Coffee house", price = 500, rent = 10, floor = 6, paint = Pal.WallCream, wood = Pal.WoodMid,
                about = "The front of the business, on the street side. A better cover for what goes on in the back, and raises your bank loan limit by 25%.",
            },
            new()
            {
                kind = RoomKind.Toilet, name = "Toilet", price = 600, rent = 15, only = new[] { "wc" }, floor = 5, paint = Pal.WallTeal, wood = Pal.WoodWhite,
                about = "Opens the sink and the WC. Guests stop here during the night.", next = "Place a sink or a WC in it.",
            },
            new()
            {
                kind = RoomKind.Bar, name = "Bar", price = 1200, rent = 40, only = new[] { "bar" }, floor = 4, paint = Pal.WallRed, wood = Pal.WoodDark,
                about = "Opens the bar counter. With a bartender behind it, guests buy drinks.", next = "Place a bar counter in it.",
            },
            new()
            {
                kind = RoomKind.SlotHall, name = "Slot hall", venue = 2, price = 2500, rent = 80, retired = true, floor = 2, paint = Pal.WallMagenta, wood = Pal.WoodBlack,
                about = "Machines can stand anywhere now, so this room is no longer sold.",
            },
            new()
            {
                kind = RoomKind.Vault, name = "Vault", venue = 2, price = 2000, rent = 30, games = RoomGames.None, shut = true, floor = 3, paint = Pal.SteelDark, wood = Pal.Charcoal,
                about = "A steel room for the money. +10% chance to stop a robber, and you can hire an accountant.", next = "You can hire an accountant now.",
            },
            new()
            {
                kind = RoomKind.SecretEntrance, name = "Secret entrance", venue = 2, price = 1800, rent = 20, games = RoomGames.None, shut = true, floor = 7, paint = Pal.WoodMid, wood = Pal.WoodDark,
                about = "An old smugglers' tunnel behind a bookcase. In a raid your guests can run out through it. With a boss's office and a manager, whales arrive by it, less often in the nightclub.", next = "It opens when the police come.",
            },
            new()
            {
                kind = RoomKind.Vip, name = "VIP room", venue = 2, price = 6000, rent = 200, games = RoomGames.Tables, shut = true, floor = 1, paint = Pal.GoldDark, wood = Pal.WoodBlack,
                about = "VIP guests come for the tables in this room. Nobody else may enter.", next = "Place a table in it.",
            },
            new()
            {
                kind = RoomKind.Stage, name = "Stage", venue = 3, price = 9500, rent = 350, only = StageRoom.Kit, games = RoomGames.None, floor = 1, paint = Pal.RedDark, wood = Pal.WoodBlack,
                about = "Comes with a platform, a curtain, a piano and a microphone. Performers fill the house.", next = "You can hire performers now.",
            },
            new()
            {
                // öneri: bedel ve kira. Masa, koltuk, dolap ve kasa odayla gelir (RoomFixtures), müşteri giremez
                kind = RoomKind.Office, name = "Boss's office", venue = 2, price = 1500, rent = 20, games = RoomGames.None, shut = true, floor = 10, paint = Pal.WallGreen, wood = Pal.WoodDark,
                about = $"Your own office. A manager sits at the desk. Event cards give you {OfficeSeconds} more seconds.", next = "Event cards wait longer for you now.",
            },
            new()
            {
                // bedel kararı #993; kira öneri. Müşteri giremez, içine yalnız kamera masası konur (SecurityRoom)
                kind = RoomKind.Security, name = "Security room", venue = 2, price = 2500, rent = 20, only = new[] { SecurityRoom.Desk }, games = RoomGames.None, shut = true, floor = 3, paint = Pal.Navy, wood = Pal.Charcoal,
                about = "Cameras need this room, a camera desk in it and a bouncer at the desk.", next = "Place a camera desk in it.",
            },
            new()
            {
                // öneri: bedel ve kira. Masa, makineler ve bant odayla gelir (CountRoom), müşteri giremez
                kind = RoomKind.CountRoom, name = "Count room", venue = 2, price = 800, rent = 0, games = RoomGames.None, shut = true, floor = 3, paint = Pal.GreenDark, wood = Pal.Charcoal,
                about = "The night's money is counted here at closing. Cash goes missing half as often.", next = "The money is counted here from now on.",
            },
            new()
            {
                // öneri: bedel ve kira. Rampa, palet ve kepenk odayla gelir (LoadingDoor), müşteri giremez
                kind = RoomKind.LoadingDoor, name = "Loading door", venue = 2, price = 650, rent = 0, games = RoomGames.None, shut = true, floor = 3, paint = Pal.Plaster, wood = Pal.Charcoal,
                about = "A van unloads here every morning, away from the street.", next = "The van comes in the morning.",
            },
            new()
            {
                // bedel gişesiyle birlikte $4.500 (#1008), kira öneri. İçine yalnız kendi gişesi konur (RaceBookPack)
                kind = RoomKind.RaceBook, name = "Race book", venue = 3, price = 3000, rent = 50, only = new[] { RaceBookPack.Id }, games = RoomGames.None, floor = 1, paint = Pal.GreenDark, wood = Pal.WoodDark,
                about = "Guests bet on the races in here. On derby nights you can take bets on the match too.", next = "Place a race book desk in it.",
            },
            new()
            {
                // öneri: bedel ve kira. Dış kenarı korkuluktur, yağmurda kapalıdır (Terrace)
                kind = RoomKind.Terrace, name = "Terrace", venue = 2, price = 750, rent = 10, games = RoomGames.None, floor = 10, paint = Pal.WallMidnight, wood = Pal.WoodDark,
                about = "Losing guests step out for air and come back calmer. Closed in rain and snow.", next = "Guests can step out for air now.",
            },
            new()
            {
                // bedel öneri; kira issue'dan. Üst kattadır, salonda yer tutmaz: ne getirdiğini Restaurant yazar (#935)
                kind = RoomKind.Restaurant, name = "Sea-view restaurant", venue = 3, price = 6000, rent = 350, games = RoomGames.None, outside = true, paint = Pal.Teal,
                about = "VIP guests dine upstairs, then play in the VIP room. It needs a kitchen.",
            },
            new()
            {
                // öneri: bedel ve kira (#1005). Ocak, tezgâh ve aşçı odayla gelir (RoomFixtures, Kitchen); müşteri giremez, garson tabağı pencereden alır
                kind = RoomKind.Kitchen, name = "Kitchen", venue = 3, price = 7000, rent = 250, games = RoomGames.None, shut = true, floor = 5, paint = Pal.WallCream, wood = Pal.WoodWhite,
                about = "Guests who are about to leave order food, eat at the table and keep playing.", next = "Waiters carry the plates tonight.",
            },
        };

        /// Müdür odasının tek etkisi (#845): olay kartında bu kadar saniye fazla düşünme süresi.
        public const int OfficeSeconds = 15;

        /// 1. mekânda ön yüz bir odadır (kahvehane). Sonrakilerde binanın sokağa bakan yüzü yenilenir; fiyatı ve kirası BALANCE bölüm 5.
        static readonly RoomDef[] fronts =
        {
            new()
            {
                kind = RoomKind.Front, name = "Club front", venue = 2, price = 2500, rent = 60, outside = true, paint = Pal.Purple,
                about = "A real-looking nightclub on the street side: better cover, and the bank lends you more.",
            },
            new()
            {
                kind = RoomKind.Front, name = "Hotel front", venue = 3, price = 9000, rent = 200, outside = true, paint = Pal.Gold,
                about = "A real hotel on the seafront: better cover, and the bank lends you more.",
            },
        };
        /// O mekânın ön yüzü. Satılmıyorsa null.
        public static RoomDef FrontOf(int tier) => tier == 1 ? Of(RoomKind.Front) : Array.Find(fronts, r => r.venue == tier);

        /// Odanın çıktığı mekândan daha büyük bir mekânda alınırken fiyat ve kira çarpanı (#547).
        /// 0: odanın kendi mekânı, 1: bir üst mekân, 2: iki üst mekân.
        public static readonly float[] PriceScale = { 1f, 2.5f, 6f };
        public static readonly float[] RentScale = { 1f, 3f, 8f };

        /// Odanın bu mekândaki ölçülü taban fiyatı (küçük/büyük boy payı hariç).
        public static int PriceAt(RoomDef r, int tier)
        {
            if (r == null) return 0;
            if (r.outside) return r.price;
            // İsteğe bağlı destek odaları 3. mekânda 6 kat pahalılaşmasın (#1363).
            if (r.kind is RoomKind.CountRoom or RoomKind.LoadingDoor or RoomKind.Terrace) return r.price;
            int step = Mathf.Clamp(tier - r.venue, 0, PriceScale.Length - 1);
            return Mathf.RoundToInt(r.price * PriceScale[step] / 50f) * 50;
        }

        /// Odanın bu mekândaki ölçülü taban kirası (küçük/büyük boy payı hariç).
        public static int RentAt(RoomDef r, int tier)
        {
            if (r == null) return 0;
            if (r.outside) return r.rent;
            int step = Mathf.Clamp(tier - r.venue, 0, RentScale.Length - 1);
            return Mathf.RoundToInt(r.rent * RentScale[step] / 5f) * 5;
        }

        /// Odaların yeri: salonun ön kenarında, sokak tarafından başlayarak yan yana. Ölçüler (width) duvarlarla birlikte salonun enine tam sığar.
        /// Küçüklerin hepsi rahat sığar, büyüklerin hepsi sığmaz: oyuncu hangisine yer ayıracağını seçer.
        /// Slot salonu satılmaz (#960), satırı eski kayıttaki odanın boyu ve kirası için durur; bıraktığı yere öteki odalar açılır.
        /// Müdür odası (#845), güvenlik odası (#993), sayım odası (#1004), yükleme kapısı (#1007), mutfak (#1005), bahis salonu (#1008) ve teras (#1006) tablonun dışında, en sondadır (Extra): öteki odalar tablodaki ölçüyle salonu doldurur, onlar slot salonundan kalan yere açılır.
        public static RoomLot[] Lots(int tier) => tier switch
        {
            1 => new RoomLot[] { new(RoomKind.Front, HallPlan.ShopWidth), new(RoomKind.Toilet, 2.2f, 2, 2.8f), new(RoomKind.Bar, 3.6f, 3, 3.8f) },
            2 => new RoomLot[] { new(RoomKind.Toilet, 2, 2, 2.8f), new(RoomKind.Bar, 3.6f, 3, 4.4f), new(RoomKind.SlotHall, 4.4f, 3.6f, 5.4f), new(RoomKind.Vault, 2), new(RoomKind.Vip, 5.2f, 4, 6.4f), new(RoomKind.SecretEntrance, 1.8f), new(RoomKind.Office, 2.2f), new(RoomKind.Security, 2), new(RoomKind.CountRoom, 2), new(RoomKind.LoadingDoor, 2), new(RoomKind.Terrace, 2.4f) }, // son beşi dışında toplam 20 m
            3 => new RoomLot[] { new(RoomKind.Vip, 5.4f, 4.4f, 6.8f), new(RoomKind.Bar, 3.6f, 3, 4.6f), new(RoomKind.Toilet, 2.2f, 2, 3), new(RoomKind.Stage, 5.6f, 4.6f, 6.4f), new(RoomKind.SlotHall, 5, 4, 6), new(RoomKind.Vault, 2.2f), new(RoomKind.SecretEntrance, 1.8f), new(RoomKind.Office, 2.2f), new(RoomKind.Security, 2.2f), new(RoomKind.CountRoom, 2.2f), new(RoomKind.LoadingDoor, 2.2f), new(RoomKind.Kitchen, 2.6f), new(RoomKind.RaceBook, 3.4f), new(RoomKind.Terrace, 2.4f) }, // son yedisi dışında toplam 27 m; VIP kapıya yakın, tuvalet ondan uzak (Rooms.Neighbour)
            _ => Array.Empty<RoomLot>()
        };

        /// Tablodaki ölçüyle ötekilerin yanına sığmayan, boş kalan yere açılan odalar.
        public static bool Extra(RoomKind kind) => kind is RoomKind.Office or RoomKind.Security or RoomKind.CountRoom or RoomKind.LoadingDoor or RoomKind.Kitchen or RoomKind.RaceBook or RoomKind.Terrace;

        public static RoomDef Of(RoomKind kind) => Array.Find(All, r => r.kind == kind);
        /// Kayıttaki oda. Bu sürümün tanımadığı oda için null.
        public static RoomDef Of(RoomZone zone) => Enum.TryParse(zone.room, out RoomKind k) ? Of(k) : null;
    }
}
