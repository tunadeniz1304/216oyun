using System;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Oyundaki dokuz oda türü. Kayıtta sırası değil adı durur.
    public enum RoomKind { Hall, Front, Toilet, Bar, SlotHall, Vault, SecretEntrance, Vip, Stage }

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

        // görünüş: Mats.FloorNames sırası, duvar boyası ve ahşabı
        public int floor = 4;
        public Pal paint = Pal.WallCream, wood = Pal.WoodMid;
    }

    /// Mekânın ön kenarında bir odaya ayrılan yer. Genişlik duvarların içi, metre.
    public struct RoomLot
    {
        public RoomKind room;
        public float width;
        public RoomLot(RoomKind room, float width) { this.room = room; this.width = width; }
    }

    /// Oda tablosu. Bir oda, mekânın yerleri arasında (VenueDef.lots) varsa orada satıştadır.
    /// Yeni odayı satışa açmak için: buradaki satırını tamamla, VenueDefs'te mekânına yer ekle.
    public static class RoomDefs
    {
        public static readonly RoomDef[] All =
        {
            new() { kind = RoomKind.Hall, name = "Main hall" }, // mekânla gelir
            // 2. ve 3. mekânın ön yüzü başka bir iş ve başka bir fiyat ($1.500 ve $3.000): #332 ve #338
            new()
            {
                kind = RoomKind.Front, name = "Coffee house", price = 500, rent = 10, floor = 6, paint = Pal.WallCream, wood = Pal.WoodMid,
                about = "The front of the business, on the street side. A better cover for what goes on in the back.",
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
            // Aşağıdakiler #332 ve #338 ile satışa çıkar.
            new() { kind = RoomKind.SlotHall, name = "Slot hall", venue = 2, price = 2500, rent = 80 },
            new() { kind = RoomKind.Vault, name = "Vault", venue = 2, price = 2000, rent = 30 },
            new() { kind = RoomKind.SecretEntrance, name = "Secret entrance", venue = 2, price = 1800, rent = 20 },
            new() { kind = RoomKind.Vip, name = "VIP room", venue = 2, price = 6000, rent = 200 },
            new() { kind = RoomKind.Stage, name = "Stage", venue = 3, price = 4000, rent = 120 },
        };

        public static RoomDef Of(RoomKind kind) => Array.Find(All, r => r.kind == kind);
        /// Kayıttaki oda. Bu sürümün tanımadığı oda için null.
        public static RoomDef Of(RoomZone zone) => Enum.TryParse(zone.room, out RoomKind k) ? Of(k) : null;
    }
}
