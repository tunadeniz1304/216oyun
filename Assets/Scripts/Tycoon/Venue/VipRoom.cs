using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// VIP oda: içindeki masalar yalnız zengin müşterinindir. Odada açık masa varsa her gece birkaç tanesi gelir (Guest.vip).
    /// Kimin nereye oturacağını NightSim, sayıları NightNumbers bilir.
    public class VipRoom : GameSystem
    {
        /// Bu gece gelmek isteyen zengin müşteri; itibar ve odadaki yer sayısı son sözü söyler.
        /// Olaylar (#336) ve balina (#339) buraya ekler: m.Add(VipRoom.Guests, 1, "Famous guest")
        public static readonly Mod Guests = new("VIP guests");

        /// Oyun boyunca gelen zengin müşteri: G.CountOf(VipRoom.Counter).
        public const string Counter = "vip guests";

        /// Eşya VIP masası mı?
        public static bool Holds(ItemData d) => HouseEdge.Of(d.type) != null && Rooms.At(new Vector2(d.x, d.z)) == RoomKind.Vip;

        /// Bu müşteri salonun şu noktasına gidebilir mi? Kasa odasına ve gizli girişe kimse, VIP odaya yalnız zengin müşteri girer.
        public static bool MayEnter(Guest g, Vector2 p) => !Rooms.IsShut(p) || g is { vip: true } && Rooms.At(p) == RoomKind.Vip && !Rooms.Unfinished(RoomKind.Vip);

        /// Camın salondaki önünde durulabilecek yerler (#1002): kapının iki yanında, duvarın ortasından ahead kadar önde.
        public static System.Collections.Generic.IEnumerable<Vector2> GlassSpots(RoomZone zone, float ahead)
        {
            var plain = HallPlan.Plain(zone);
            var (left, right) = RoomFixtures.Sides(HallPlan.Of(plain), plain.door);
            foreach (var (a, b) in new[] { left, right })
                for (float x = a + .3f; x <= b - .3f; x += .4f) yield return RoomFixtures.FrontAt(zone, x, ahead);
        }

        public override void Mods(ModSheet m)
        {
            if (Rooms.Ready(RoomKind.Vip) && !Building.IsFlooded(RoomKind.Vip)) m.Add(Guests, NightNumbers.VipGuests, "VIP room");
        }

        public override void NightEnd(NightReport report)
        {
            int n = G.Find<NightShift>()?.Sim?.Guests.FindAll(g => g.vip).Count ?? 0;
            if (n > 0) G.Count(Counter, n);
        }

        /// Zengin müşterinin görünüşü: kumarbazın yüzü ve zinciri, koyu takım elbise.
        public static Look Dress()
        {
            var l = Look.For(GuestType.Gambler);
            l.top = l.bottom = Random.value < .5f ? Pal.Black : Pal.Navy;
            l.accent = Pal.White;
            l.gear = Gear.Chain | Gear.Tie | Gear.Buttons;
            return l;
        }

        // ---------- ekran ve deneme ----------
        /// Masaya kim oturur, tek cümlede (#1236). whales: bu mekâna balina gelebiliyor.
        public static string TableLine(bool whales) => whales
            ? $"VIP table: VIP guests and whales sit here. Whales come if guests feel {NightNumbers.Of(GuestType.Whale).tolerance}% or less and trust you."
            : "VIP table: only VIP guests sit here.";
        public override void ItemPanel(ItemData d, VisualElement panel)
        {
            if (!Holds(d)) return;
            var line = Hud.Text(TableLine(G.Find<Whales>()?.Comes == true), "vs-adds");
            line.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/VenueStats"));
            panel.Add(line);
        }

        public override void Dev(DevMenu m)
        {
            if (!Rooms.Has(RoomKind.Vip)) return;
            m.Row("VIP guests tonight", () => (G.Phase == Phase.Day ? G.Find<NightShift>().Plan().vips : G.Find<NightShift>().Sim?.Plan.vips ?? 0).ToString());
        }
    }
}
