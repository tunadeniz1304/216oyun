using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Data
{
    /// <summary>
    /// Katalog girdisi: eşya tanımı DTO'su + sprite stem'i. Stem, Items
    /// klasöründeki itm_&lt;stem&gt;_... dosya ailesinin adıdır; çoğunlukla
    /// Id ile aynıdır, eşanlamlı eşyalarda ayrılır (painting →
    /// wall_painting, seat_set → sofa_set). ContentAssetGenerator bu tabloyu
    /// SO asset'lerine çevirir; testler de kataloğun Unity olmadan
    /// doğrulanması için aynı tabloyu kullanır (tek kaynak).
    /// </summary>
    public sealed class ItemCatalogEntry
    {
        public ItemDefinitionData Data;
        public string SpriteStem;
    }

    /// <summary>
    /// Eşya katalog varsayılanları (tek kaynak tablo).
    ///
    /// Değer kaynakları:
    /// - İlk 21 eşya: BALANCE.md Bölüm 4 / MASTER eşya tablosu (standart
    ///   kalite fiyatları; ayak izleri BALANCE tablosundaki gibidir).
    /// - Yeni satış eşyaları (bar_stool, chair, coat_rack, toilet_sink,
    ///   cash_register, payphone, crt_tv, cassette_radio, vip_lounge_table,
    ///   stage_platform): BALANCE'da karşılıkları yoktur; değerler BALANCE
    ///   aralıklarına göre türetildi (anahtar notu BALANCE.md Bölüm 4.1):
    ///   düşük cazibeli dönem detayları ucuz zümresi (plant 150 / painting
    ///   300 ölçeği), vip_lounge_table VIP oda (6000$) ve saray teması
    ///   ölçeğinde, stage_platform sahne odası (4000$, cazibe +10) altında.
    ///   Ayak izleri ART_REQUESTS Batch 1E/2E tablolarındaki tile'lardır.
    /// - Prop aileleri (broken_furniture, cardboard_boxes, toolbox,
    ///   trash_pile, table_props_sheet): Category=None katalog girdileridir;
    ///   Plan panelinde satış listesine girmezler (balans etkisi sıfır
    ///   kabul edilir; trash_pile'ın asıl hâli BlockedCells üzerinden
    ///   tadilat çöpüdür, bu girdi v1/v2 sprite ailesinin katalog kaydıdır;
    ///   table_props_sheet kırpılacak masa üstü prop sayfasıdır).
    ///
    /// Oyun eşyalarında handleFactor/handleCap burada taşınmaz (1/0
    /// yer tutucu); ContentAssetGenerator oyun eşyalarında
    /// EconomyBalanceDefaults ile BALANCE Bölüm 4 değerlerini yazar.
    /// </summary>
    public static class ItemCatalogDefaults
    {
        public static List<ItemCatalogEntry> CreateAll()
        {
            var list = new List<ItemCatalogEntry>();

            // MASTER / BALANCE Bölüm 4 (standart kalite).
            // BAL18-07 ROI dengesi: Barbut $300→$1.200, Slot $800/$15→$1.000/$45,
            // Çarkıfelek $1.000→$2.200, Crash $1.200→$900, Mines $1.000→$800;
            // T1 tam kapasite geri ödemeleri 6-12 gece bandında. Hi-Lo/Rulet/
            // Blackjack/Video Poker bantta kalır (D-03 ve BALANCE §10 varsayılanları).
            // BAL18-09: bar tezgâhı gideri $10→$5.
            Add(list, "hilo_table", "Hi-Lo Table", ItemCategory.Game, GameKind.HiLo, 400, 0, 2, 2, 4, 2, 0, 0, 0, false, false, true, 1, 1, ThemeKind.None, "hilo_table");
            Add(list, "street_craps_table", "Barbut Table", ItemCategory.Game, GameKind.StreetCraps, 1200, 0, 2, 2, 6, 2, 0, 0, 0, false, false, true, 1, 2, ThemeKind.None, "craps_table");
            Add(list, "slot_machine", "Slot Machine", ItemCategory.Game, GameKind.Slot, 1000, 45, 1, 1, 1, 2, 0, 0, 0, true, true, false, 1, 1, ThemeKind.None, "slot_machine");
            Add(list, "wheel_of_fortune", "Prize Wheel", ItemCategory.Game, GameKind.Wheel, 2200, 5, 2, 2, 4, 3, 0, 0, 0, true, true, false, 1, 2, ThemeKind.None, "wheel_of_fortune");
            Add(list, "roulette_table", "Roulette Table", ItemCategory.Game, GameKind.Roulette, 3000, 0, 2, 2, 6, 6, 0, 0, 0, true, false, true, 1, 1, ThemeKind.None, "roulette_table");
            Add(list, "blackjack_table", "Blackjack Table", ItemCategory.Game, GameKind.Blackjack, 1500, 0, 2, 2, 5, 4, 0, 0, 0, false, false, true, 1, 1, ThemeKind.None, "blackjack_table");
            Add(list, "crash_machine", "Rocket (Crash Machine)", ItemCategory.Game, GameKind.Crash, 900, 20, 1, 1, 1, 4, 0, 0, 0, true, true, false, 2, 2, ThemeKind.None, "crash_arcade");
            Add(list, "mines_machine", "Mines Machine", ItemCategory.Game, GameKind.Mines, 800, 15, 1, 1, 1, 3, 0, 0, 0, true, true, false, 2, 2, ThemeKind.None, "mines_machine");
            Add(list, "video_poker_machine", "Video Poker Machine", ItemCategory.Game, GameKind.VideoPoker, 900, 15, 1, 1, 1, 2, 0, 0, 0, true, true, false, 3, 2, ThemeKind.None, "video_poker_machine");
            Add(list, "bar_counter", "Bar Counter", ItemCategory.Service, GameKind.None, 900, 5, 2, 1, 0, 1, 5, 0, 0, false, false, false, 1, 1, ThemeKind.None, "bar_counter");
            Add(list, "air_conditioner", "Air Conditioner", ItemCategory.Comfort, GameKind.None, 700, 25, 1, 1, 0, 0, 6, 0, 0, true, false, false, 1, 1, ThemeKind.None, "air_conditioner");
            // seat_set ("Koltuk takımı", MASTER/BALANCE) ART sofa_set ailesidir:
            // ayak izi 2x1 BALANCE ile aynı; chair ayrı tekil eşyadır (aşağıda).
            Add(list, "seat_set", "Seat Set", ItemCategory.Comfort, GameKind.None, 400, 0, 2, 1, 0, 0, 3, 0, 0, false, false, false, 1, 1, ThemeKind.None, "sofa_set");
            Add(list, "chandelier", "Chandelier", ItemCategory.Decor, GameKind.None, 1200, 10, 1, 1, 0, 5, 1, 0, 0, false, false, false, 1, 1, ThemeKind.PalaceLuxury, "chandelier");
            Add(list, "neon_sign", "Neon Sign", ItemCategory.Decor, GameKind.None, 600, 10, 1, 1, 0, 6, 0, 0, -4, true, false, false, 1, 1, ThemeKind.NeonClub, "neon_sign");
            Add(list, "plant", "Plant", ItemCategory.Decor, GameKind.None, 150, 0, 1, 1, 0, 1, 1, 0, 0, false, false, false, 1, 1, ThemeKind.Coffeehouse, "plant");
            Add(list, "painting", "Painting", ItemCategory.Decor, GameKind.None, 300, 0, 1, 1, 0, 2, 1, 0, 0, false, false, false, 1, 1, ThemeKind.RetroLasVegas, "wall_painting");
            Add(list, "rug", "Rug", ItemCategory.Decor, GameKind.None, 500, 0, 1, 1, 0, 3, 2, 0, 0, false, false, false, 1, 1, ThemeKind.PalaceLuxury, "rug");
            Add(list, "security_camera", "Security Camera", ItemCategory.Security, GameKind.None, 900, 10, 1, 1, 0, 0, 0, 5, 0, true, false, false, 1, 1, ThemeKind.None, "security_camera");
            Add(list, "steel_safe", "Steel Safe", ItemCategory.Security, GameKind.None, 1500, 0, 1, 1, 0, 0, 0, 3, 0, false, false, false, 1, 1, ThemeKind.None, "steel_safe");
            Add(list, "generator", "Generator", ItemCategory.Infrastructure, GameKind.None, 1200, 15, 1, 1, 0, 0, 0, 0, 0, true, false, false, 1, 1, ThemeKind.None, "generator");
            Add(list, "jukebox", "Jukebox", ItemCategory.Entertainment, GameKind.None, 800, 10, 1, 1, 0, 3, 2, 0, 0, true, false, false, 1, 1, ThemeKind.NeonClub, "jukebox");

            // Batch 1E yeni eşyalar (BALANCE Bölüm 4.1 notuyla).
            Add(list, "bar_stool", "Bar Stool", ItemCategory.Comfort, GameKind.None, 150, 0, 1, 1, 0, 0, 1, 0, 0, false, false, false, 1, 1, ThemeKind.None, "bar_stool");
            Add(list, "chair", "Chair", ItemCategory.Comfort, GameKind.None, 100, 0, 1, 1, 0, 0, 1, 0, 0, false, false, false, 1, 1, ThemeKind.None, "chair");

            // Batch 2E ikinci dalga hizmet/dönem eşyaları (BALANCE Bölüm 4.1).
            Add(list, "stage_platform", "Stage Platform", ItemCategory.Entertainment, GameKind.None, 2500, 20, 2, 2, 0, 8, 0, 0, 0, false, false, false, 3, 2, ThemeKind.None, "stage_platform");
            Add(list, "vip_lounge_table", "VIP Lounge Table", ItemCategory.Decor, GameKind.None, 900, 0, 1, 1, 0, 3, 2, 0, 0, false, false, false, 2, 2, ThemeKind.PalaceLuxury, "vip_lounge_table");
            Add(list, "coat_rack", "Coat Rack", ItemCategory.Comfort, GameKind.None, 200, 0, 1, 1, 0, 1, 1, 0, 0, false, false, false, 1, 2, ThemeKind.None, "coat_rack");
            Add(list, "toilet_sink", "Toilet & Sink", ItemCategory.Comfort, GameKind.None, 350, 5, 1, 1, 0, 0, 2, 0, 0, true, false, false, 1, 2, ThemeKind.None, "toilet_sink");
            Add(list, "cash_register", "Cash Register", ItemCategory.Service, GameKind.None, 450, 0, 1, 1, 0, 0, 0, 2, 0, false, false, false, 1, 2, ThemeKind.None, "cash_register");
            Add(list, "payphone", "Payphone", ItemCategory.Decor, GameKind.None, 250, 5, 1, 1, 0, 1, 0, 0, 1, true, false, false, 1, 2, ThemeKind.None, "payphone");
            Add(list, "crt_tv", "CRT TV", ItemCategory.Entertainment, GameKind.None, 400, 10, 1, 1, 0, 2, 1, 0, 0, true, false, false, 1, 2, ThemeKind.None, "crt_tv");
            Add(list, "cassette_radio", "Cassette Radio", ItemCategory.Entertainment, GameKind.None, 200, 5, 1, 1, 0, 1, 1, 0, 0, true, false, false, 1, 2, ThemeKind.None, "cassette_radio");

            // Tadilat/çöp prop aileleri: katalog kaydı + sprite bağı, Plan
            // satış listesinde yok (Category=None). Değerler yerleştirilirse
            // BALANCE'a aykırı etki üretmemek için sıfır/negatif tutulur;
            // asıl çöp hâli BlockedCells (trash_cleanup tadilatı) ile yaşar.
            Add(list, "broken_furniture", "Broken Furniture", ItemCategory.None, GameKind.None, 0, 0, 1, 1, 0, -1, -1, 0, 0, false, false, false, 1, 1, ThemeKind.None, "broken_furniture");
            Add(list, "cardboard_boxes", "Cardboard Boxes", ItemCategory.None, GameKind.None, 0, 0, 1, 1, 0, 0, -1, 0, 0, false, false, false, 1, 1, ThemeKind.None, "cardboard_boxes");
            Add(list, "toolbox", "Toolbox", ItemCategory.None, GameKind.None, 0, 0, 1, 1, 0, 0, 0, 0, 0, false, false, false, 1, 1, ThemeKind.None, "toolbox");
            Add(list, "trash_pile", "Trash Pile", ItemCategory.None, GameKind.None, 0, 0, 2, 2, 0, -2, -2, 0, 0, false, false, false, 1, 1, ThemeKind.None, "trash_pile");
            Add(list, "table_props_sheet", "Table Props Sheet", ItemCategory.None, GameKind.None, 0, 0, 1, 1, 0, 0, 0, 0, 0, false, false, false, 1, 1, ThemeKind.None, "table_props_sheet");
            // P11C mekân arka plan dekorları (VenueDecorPlanner): satılık eşya
            // değildir, yalnız bar/podyum dekor sprite ailelerinin katalog kaydıdır.
            Add(list, "bar_shelf_bottles", "Bar Shelf Bottles", ItemCategory.None, GameKind.None, 0, 0, 2, 1, 0, 0, 0, 0, 0, false, false, false, 1, 1, ThemeKind.None, "bar_shelf_bottles");
            Add(list, "stage_podium_decor", "Stage Podium Decor", ItemCategory.None, GameKind.None, 0, 0, 2, 1, 0, 0, 0, 0, 0, false, false, false, 1, 1, ThemeKind.None, "stage_podium_decor");

            return list;
        }

        private static void Add(List<ItemCatalogEntry> list, string id, string displayNameEn, ItemCategory category,
            GameKind gameKind, int price, int upkeep, int width, int height, int capacity,
            int attraction, int comfort, int security, int concealment,
            bool canBreak, bool isMachine, bool requiresDealer, int minTier, int wave, ThemeKind theme,
            string spriteStem)
        {
            list.Add(new ItemCatalogEntry
            {
                SpriteStem = spriteStem,
                Data = new ItemDefinitionData
                {
                    Id = id,
                    DisplayNameEn = displayNameEn,
                    Category = category,
                    GameKind = gameKind,
                    PriceStandard = price,
                    NightlyUpkeep = upkeep,
                    WidthCells = width,
                    HeightCells = height,
                    Capacity = capacity,
                    Attraction = attraction,
                    Comfort = comfort,
                    Security = security,
                    Concealment = concealment,
                    CanBreak = canBreak,
                    IsMachine = isMachine,
                    RequiresDealer = requiresDealer,
                    DurabilityLossPerNight = 4f,
                    HandleFactor = 1.0f,
                    HandleCapPerCustomer = 0,
                    JackpotAmount = 0,
                    MinTier = minTier,
                    Wave = wave,
                    Theme = theme
                }
            });
        }
    }
}
