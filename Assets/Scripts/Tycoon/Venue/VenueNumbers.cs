namespace Casino.Tycoon
{
    /// Beş tadilat. Kayıtta sırası değil adı durur.
    public enum RenovationKind { Walls, Floor, Electricity, Water, Paint }

    /// Bir tadilat: bedeli ve mekânın değerlerine kattığı.
    public class RenovationDef
    {
        public RenovationKind kind;
        /// about: oyuncunun okuduğu etki. Puanı olanların puanı karta kendiliğinden yazılır.
        public string name, about = "";
        /// price: 1. mekândaki bedel, appeal ve comfort oradaki puan. Ötekilerde VenueNumbers.RenovationPrice ve RenovationPoints.
        public int price, appeal, comfort;
    }

    /// Mekânın beş değerine giren sayılar ve tadilatlar tek yerde. Denge işi (#343) burayı ve eşya tablosunu (ItemStats) ayarlar.
    /// "Öneri" yazanlar MASTER'da ve kararlarda yok; en küçük makul başlangıç değeridir.
    public static class VenueNumbers
    {
        // ---------- tadilat: MASTER "Başlangıç tadilatı" ----------
        public static readonly RenovationDef[] Renovations =
        {
            new() { kind = RenovationKind.Walls, name = "Wall repair", price = 300, comfort = 5, about = "Less noise gets out, so the neighbours complain less." },
            new() { kind = RenovationKind.Floor, name = "New floor", price = 400, appeal = 4, about = "No more loose boards and stains." },
            new() { kind = RenovationKind.Electricity, name = "New wiring", price = 600, about = "The old wiring runs only 2 machines. Every slot in a row counts as one, and so does the wheel. The new one runs them all." },
            new() { kind = RenovationKind.Water, name = "Plumbing", price = 500, about = "You can build a toilet, and pipes burst less often." },
            new() { kind = RenovationKind.Paint, name = "Paint and sign", price = 200, appeal = 3, about = "Fresh colours inside and a sign over the door." },
        };

        /// Tadilat bedelinin 1., 2. ve 3. mekândaki katı (#599): gecelik kârla büyür (docs/DENGE.md), beşi birden 3,3, 2,6 ve 1,6 gecelik kâr tutar. 3. mekânda 10 kat, temkinli oyuncunun sahneyi açmasını geciktiriyordu.
        public static readonly float[] RenovationScale = { 1, 4, 8 };
        /// Tadilatın bu mekândaki bedeli, indirimsiz.
        public static int RenovationPrice(RenovationDef r, int tier) => UnityEngine.Mathf.RoundToInt(r.price * RenovationScale[System.Math.Clamp(tier, 1, 3) - 1]);
        /// Tadilatın puanı da mekânla büyür (#685): bedel 4 ve 8 kat artarken puan sabitti, kumarhanede aynı puan eşyadan sekiz kat pahalıya geliyordu.
        public static readonly int[] PointScale = { 1, 2, 3 };
        public static int RenovationPoints(int points, int tier) => points * PointScale[System.Math.Clamp(tier, 1, 3) - 1];
        /// Zemin ve duvar birim fiyatının 1., 2. ve 3. mekândaki katı (#682): tadilat ölçeğiyle paralel büyür.
        /// Puanı da PointScale ile büyür (#740).
        public static readonly float[] DecorScale = { 1, 4, 8 };
        public static float DecorScaleOf(int tier) => DecorScale[System.Math.Clamp(tier, 1, 3) - 1];

        /// Eski tesisatla aynı anda çalışan makine sayısı (MASTER). Yukarıdaki cümlede de yazar.
        public const int MachineLimit = 2;
        /// Öneri: su tesisatı yenilenene kadar borular kaç kat sık patlar.
        public const float BurstsWithOldPipes = 2;
        /// Öneri: onarılmış duvarla komşu şikâyetinin kaçta kaçı kalır.
        public const float ComplaintsWithNewWalls = .5f;

        // ---------- bina ----------
        /// Öneri, BALANCE "venueBasePrivacy": 1., 2. ve 3. mekânın kendi gizliliği. Sıfırdan başlasaydı neonun götürdüğü gizlilik hissedilmezdi.
        /// Güvenliğin tabanı yok: fedaisi ve kamerası olmayan yer korumasızdır (KARARLAR "Soygunu engelleme şansı").
        public static readonly int[] BuildingPrivacy = { 5, 12, 20 };

        // ---------- odalar ----------
        /// Öneri, BALANCE bölüm 5: ön yüzün gizliliği 1., 2. ve 3. mekânda.
        public static readonly int[] FrontPrivacy = { 5, 10, 15 };
        /// Öneri, BALANCE bölüm 5. Barın konforu tezgâhtan (ItemStats), içkisi barmenden gelir; burada yeniden sayılmaz.
        /// VIP odanın puanı yok: getirdiği zengin müşteridir (NightNumbers.VipGuests).
        /// 1., 2. ve 3. mekândaki puan. Tuvalet ile slot salonununki fiyatlarıyla birlikte büyür (#685): eşyayla da alınabilen puan, mekân büyüdükçe kat kat pahalıya gelmesin.
        /// Kasanın, gizli girişin ve sahnenin puanını veren başka bir şey yok, onlar sabit.
        static readonly (RoomKind room, Mod mod, int[] amount)[] rooms =
        {
            (RoomKind.Toilet, Mod.Comfort, new[] { 4, 8, 12 }),
            (RoomKind.SlotHall, Mod.Appeal, new[] { 3, 5, 10 }),
            (RoomKind.Vault, Mod.Security, new[] { 5, 5, 5 }),
            (RoomKind.SecretEntrance, Mod.Privacy, new[] { 8, 8, 8 }),
            (RoomKind.LoadingDoor, Mod.Privacy, new[] { 3, 3, 3 }), // öneri (#1007)
            (RoomKind.Stage, Mod.Appeal, new[] { 10, 10, 10 }),
        };
        /// O mekânda bir odanın kattıkları.
        public static System.Collections.Generic.IEnumerable<(RoomKind room, Mod mod, int amount)> Rooms(int tier)
        {
            int at = System.Math.Clamp(tier, 1, 3) - 1;
            yield return (RoomKind.Front, Mod.Privacy, FrontPrivacy[at]);
            foreach (var r in rooms) yield return (r.room, r.mod, r.amount[at]);
        }
    }
}
