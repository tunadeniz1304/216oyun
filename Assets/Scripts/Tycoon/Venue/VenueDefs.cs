using System;
using System.Collections.Generic;

namespace Casino.Tycoon
{
    public enum District { Harbor, Market, Coast }

    /// Bir mekânı almak için bitmesi gereken hedef. key kodda sorulan ad, text oyuncunun okuduğu cümle.
    public class VenueGoal { public string key, text; }

    /// Satın alınabilen bir mekân. Sayılar KARARLAR.md ve MASTER "Mekan basamakları" tablosundan.
    public class VenueDef
    {
        /// rooms: salona sığan en çok oda, RoomDefs.Lots'ta satılanlar kadar. Binanın dışındaki ön yüz ayrıca satılır.
        public int tier, price, rooms;
        /// Gereken itibar. 0: itibar sorulmaz.
        public int reputation;
        public string name, about;
        /// Mekânı alana verilen unvan; ara sahnenin sonunda, haritadaki kartta ve mekânı açma hedefinin ödülünde (Goals) yazar.
        public string title;
        public District district;
        public VenueGoal[] goals = Array.Empty<VenueGoal>();
        /// Bu mekânla açılan oyunlar (HouseEdge anahtarı) ve diğer yenilikler (yazı).
        string[] initial = Array.Empty<string>(), unlocked, own;
        int version = -1;
        public string[] games
        {
            get
            {
                if (Catalog.OldMode) return initial;
                Refresh();
                return unlocked;
            }
            set { initial = value; version = -1; }
        }
        /// games içinden yalnız bu mekânda satılanlar (GamePack.OnlyHere, #1009). Oyun paketi eklendikçe kendiliğinden dolar.
        public string[] only
        {
            get
            {
                if (Catalog.OldMode) return Array.Empty<string>();
                Refresh();
                return own;
            }
        }
        void Refresh()
        {
            if (version == ItemPacks.Version) return;
            List<string> keys = new(initial), mine = new();
            foreach (var item in ItemPacks.All)
            {
                if (item is not GamePack game || game.Venue != tier) continue;
                keys.Add(game.Key);
                if (game.OnlyHere) mine.Add(game.Key);
            }
            (unlocked, own) = (keys.ToArray(), mine.ToArray());
            version = ItemPacks.Version;
        }
        public string[] extras = Array.Empty<string>();
        public CityDrawing.Place place;
        /// Zemin tadilatından çıkan zemin (Mats.FloorNames sırası).
        public int newFloor = 4;
        /// İlk girişteki salon. Yeni mekân boş başlar.
        public Func<LayoutData> hall;

        /// Haritadaki oda sayısı: "Up to 7 + hotel front". 1. mekânda ön yüz zaten sayının içindedir.
        public string RoomsText => $"Up to {rooms}" + (RoomDefs.FrontOf(tier) is { outside: true } front ? " + " + front.name.ToLowerInvariant() : "");

        public VenueData Make() => new() { tier = tier, name = name, hall = hall() };
    }

    public static class VenueDefs
    {
        /// Hedeflerin adları. Hedef sistemi (#326) IVenueGoals.IsDone içinde bunlara cevap verir.
        public const string FirstRenovation = "first-renovation", SecondTable = "second-table", FiveQuietNights = "five-quiet-nights";

        public static readonly VenueDef[] All =
        {
            new()
            {
                tier = 1, name = "Back room", title = "Back Room Owner", about = "The back room of a coffee house.", district = District.Harbor, price = 1500, rooms = 3,
                games = new[] { "hilo", "barbut" },
                place = CityDrawing.Place.BackRoom, hall = BackRoom,
            },
            new()
            {
                tier = 2, name = "Nightclub", title = "Club Boss", about = "An old warehouse behind a nightclub.", district = District.Market, price = 6000, rooms = 10, reputation = 45,
                goals = new VenueGoal[] { new() { key = FirstRenovation, text = "Do your first renovation" }, new() { key = SecondTable, text = "Place a second game table" } },
                games = new[] { "slot", "fortune", "roulette", "blackjack", "rocket", "mines", "plinko" }, extras = new[] { "VIP room" },
                place = CityDrawing.Place.Nightclub, hall = ClubVenue.Hall, newFloor = ClubVenue.DanceFloor,
            },
            new()
            {
                tier = 3, name = "Casino", title = "Casino Baron", about = "The basement of a seaside hotel.", district = District.Coast, price = 15000, rooms = 12, reputation = 70,
                goals = new VenueGoal[] { new() { key = FiveQuietNights, text = "5 nights in a row without a raid" } },
                games = new[] { "videopoker", "poker" }, extras = new[] { "Stage", "Whales" },
                place = CityDrawing.Place.Casino, hall = CasinoVenue.Hall, newFloor = CasinoVenue.Carpet,
            },
        };

        /// Kendi mekânına ait bu oyun artık satılmıyor mu? Eşyanın kendisi oynanmaya devam eder, yalnız yenisi alınmaz (#1009).
        public static bool LeftBehind(string key, int tier) => GamePacks.Of(key) is { OnlyHere: true } game && game.Venue < tier;

        /// 1, 2, 3. Başka sayı için null.
        public static VenueDef Of(int tier) => Array.Find(All, v => v.tier == tier);

        /// Kahvehanenin arka odası, masasız: ortadaki çay masası da yok, ilk masayı oyuncu koyar.
        /// Sağ duvardaki saat ve afiş arka yarıdadır: bar odası öne açılır, ikisi de yerinde kalır (#986).
        static LayoutData BackRoom()
        {
            var l = StoryHall.BackRoom();
            l.items.RemoveAll(i => i.type == "round");
            foreach (var i in l.items) if (i.host == -2) i.u -= i.type == "clock" ? 1.6f : 4.2f;
            return l;
        }

        /// Mahalle kartta tek cümleyle anlatılır (MASTER "Mahalleler").
        public static string About(District d) => d switch
        {
            District.Harbor => "Cheap, but police pass by often and guests carry little money.",
            District.Market => "The middle of town. Ordinary guests, ordinary police.",
            _ => "Expensive, but it brings tourists and whales.",
        };

        /// Rakipler haritada mahallesinin rakip binasında görünür: her mahallede bir rakip.
        public static CityDrawing.Place RivalPlace(District d) => d switch
        {
            District.Harbor => CityDrawing.Place.HarborRival,
            District.Market => CityDrawing.Place.MarketRival,
            _ => CityDrawing.Place.CoastRival,
        };
    }

    // ---------- başka işlerin dolduracağı iki yer ----------

    /// Hedefler (#326). Hedef sistemi bunu da uygular (class Goals : GameSystem, IVenueGoals), harita onu kendisi bulur.
    public interface IVenueGoals { bool IsDone(string goal); }

    /// Rakipler (#327). Rakip sistemi bunu da uygular (class Rivals : GameSystem, IRivalSource); harita her açılışta yeniden sorar.
    public interface IRivalSource { IReadOnlyList<RivalInfo> Rivals { get; } }

    /// Haritadaki rakip kartında yazanlar.
    public struct RivalInfo
    {
        public string name;
        public District district;
        /// 0-100, bizim itibarımızla aynı ölçü.
        public float reputation;
        /// Bir gecede gelen müşteri.
        public int guests;
        /// Son 7 gecede kazandığı para.
        public int week;
        /// Binası satılık; gone: binası bizim, rakip çekildi (#848).
        public bool sale, gone;

        /// YER TUTUCU: dökümanlarda rakiplerin sayısı yok, #327 bekleniyor. Üçü bilerek aynı ve yuvarlak; denge sayısı değildir.
        /// Adlar MASTER ve #327'den. Mahalleler adlarına göre seçildi: her mahallede bir rakip.
        internal static readonly RivalInfo[] Waiting =
        {
            new() { name = "Liman Kahvesi", district = District.Harbor, reputation = 50, guests = 10, week = 1000 },
            new() { name = "Kadife Kulüp", district = District.Market, reputation = 50, guests = 10, week = 1000 },
            new() { name = "Altın Saray", district = District.Coast, reputation = 50, guests = 10, week = 1000 },
        };
    }
}
