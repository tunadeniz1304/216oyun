using UnityEngine;

namespace Casino.Tycoon
{
    /// Deniz gören lokantanın sayıları (#935): öneri, botla ölçüldü (docs/DENGE.md).
    public static class RestaurantNumbers
    {
        /// VIP odaya gelmek isteyen zengin müşterinin katı.
        public const float Guests = 1.4f;
        /// Yukarıda yiyen her zenginin masa parası (#1164). Tabağın parası mutfağındır.
        public const int Cover = 40;
        /// Zengin müşterinin geldiği gecenin itibarı.
        public const int Reputation = 2;
    }

    /// Deniz gören lokanta (#935): 3. mekânın üst katında, salonda yer tutmaz (RoomDef.outside). Girişin yanında kapısı ve tabelası vardır (RestaurantDoor).
    /// Yemeği mutfak çıkarır: mutfak yoksa ya da su bastıysa kapalı sayılır, hiçbir şey getirmez (#1164).
    /// Yemeğe gelen zenginler aşağıda, VIP odada oynar. O gece hiç zengin gelmediyse lokanta boştur: itibar gelmez, yalnız kirası ödenir.
    public class Restaurant : GameSystem
    {
        public const string FullNight = "Dined upstairs, played below.";
        public static bool Open => Rooms.Has(RoomKind.Restaurant);
        /// Yemek çıkıyor mu? Bütün etkileri buna bağlıdır.
        public static bool Serving => Open && Kitchen.Open;
        static string Name => RoomDefs.Of(RoomKind.Restaurant).name;

        public override void Mods(ModSheet m) { if (Serving) m.Times(VipRoom.Guests, RestaurantNumbers.Guests, Name); }

        public override void NightEnd(NightReport report)
        {
            int diners = G.Find<NightShift>()?.Sim?.Dined ?? 0;
            if (diners == 0) return;
            G.Add(Stat.Cash, diners * RestaurantNumbers.Cover, Name);
            G.Add(Stat.Reputation, RestaurantNumbers.Reputation, Name);
            report.good.Add(FullNight);
        }

        // ---------- tahmin ----------
        /// Lokanta bu akşam kaç zengin müşteri fazla getirir? VIP masalarındaki yer ve itibar son sözü söyler.
        public static int Extra(Game g)
        {
            if (g.Find<NightShift>() is not { } night) return 0;
            float want = g.Value(VipRoom.Guests), plain = Serving ? want / RestaurantNumbers.Guests : want, rep = g.Get(Stat.Reputation);
            int seats = night.Plan().VipSeats;
            return NightNumbers.Vips(plain * RestaurantNumbers.Guests, rep, seats) - NightNumbers.Vips(plain, rep, seats);
        }

        /// Oda kartındaki tahmin: ne getirir, gecede kaça.
        public static string Estimate(Game g, int cost)
        {
            string costs = $" Costs {Lang.Money(cost)} a night.";
            if (!Kitchen.Open) return (Rooms.Has(RoomKind.Kitchen) ? "Closed until the kitchen works." : "Closed without a kitchen.") + costs;
            if (g.Find<NightShift>()?.Plan().VipSeats is null or 0) return "VIP guests need an open table in the VIP room." + costs;
            int n = Extra(g);
            return Words(n, g.Find<NightShift>().Plan().vips + (Serving ? 0 : n)) + costs;
        }
        /// Bir gecenin tahmini: rich zenginden yalnız tabağı yetenler para bırakır (#1234).
        internal static string Words(int n, int rich)
        {
            int diners = Mathf.Min(rich, KitchenNumbers.Meals), left = rich - diners;
            return $"About {(n > 0 ? $"+{n} VIP guest{(n == 1 ? "" : "s")}, " : "")}+{Lang.Money(diners * RestaurantNumbers.Cover)} and +{RestaurantNumbers.Reputation} reputation a night.{(left > 0 ? $" {left} VIP guest{(left == 1 ? " gets" : "s get")} no plate." : "")}";
        }

        public override void Dev(DevMenu m)
        {
            if (G.Venue?.tier != RoomDefs.Of(RoomKind.Restaurant).venue) return;
            if (!Open) m.Button("Open the sea-view restaurant", () => { if (!G.Find<Rooms>().OpenRestaurant()) Hud.I.Toast("Only by day"); });
            m.Row("Restaurant tonight", () => Open ? Estimate(G, G.Find<Rooms>().DueOf(RoomDefs.Of(RoomKind.Restaurant).rent)) : "Not yours");
        }
    }

    /// Lokantanın sokaktaki kapısı: otelin kapısının yanında, vitrinin öbür ucunda. Yalnız görüntüdür, kimse girip çıkmaz.
    public static class RestaurantDoor
    {
        /// Kapının ortası, salonun ortasından.
        public const float At = -5.75f;
        /// Bu salonun lokantası var mı?
        public static bool On(LayoutData l) => l.works.Contains(nameof(RoomKind.Restaurant));
        public static GameObject Of(Transform root, LayoutData l)
        {
            if (!On(l)) return null;
            var k = new MeshKit();
            Shapes.RestaurantDoor(k);
            var g = Mats.Spawn("RestaurantDoor", k, root, new Vector3(HallPlan.DoorX(l) - RoomView.T, 0, At));
            g.transform.localRotation = Quaternion.Euler(0, 90, 0);
            return g;
        }
    }
}

namespace Casino
{
    public static partial class Shapes
    {
        /// Eksenler: duvarın dış yüzü z = 0, -z sokak.
        internal static void RestaurantDoor(MeshKit k)
        {
            const float w = 1.7f, d = .5f, top = 2.2f;
            // basamak, arka pano ve iki sütun
            k.Box(V(0, .04f, -d / 2 - .08f), V(w + .1f, .08f, d + .16f), Pal.Cream, .012f);
            k.Box(V(0, top / 2, -.05f), V(w, top, .1f), Pal.Navy, .012f);
            foreach (int e in new[] { -1, 1 })
            {
                float x = e * (w / 2 - .12f);
                k.Box(V(x, .17f, -d + .14f), V(.24f, .18f, .24f), Pal.Gold, .015f);
                k.Cylinder(V(x, .24f, -d + .14f), .075f, top - .34f, Pal.Cream, 14, .008f);
                k.Box(V(x, top - .06f, -d + .14f), V(.24f, .1f, .24f), Pal.Gold, .02f);
            }
            // iki kanatlı kapı, gemi lombozu gibi yuvarlak camlarıyla
            foreach (int e in new[] { -1, 1 })
            {
                float x = e * .25f;
                k.Box(V(x, 1, -.12f), V(.48f, 1.84f, .05f), Pal.WoodRed, .012f);
                k.Box(V(x, .32f, -.15f), V(.34f, .32f, .02f), Pal.WoodDark, .01f);
                k.Rod(V(x, 1.42f, -.14f), V(x, 1.42f, -.17f), .17f, Pal.Gold, 24);
                k.Rod(V(e * .05f, .85f, -.18f), V(e * .05f, 1.13f, -.18f), .014f, Pal.Gold, 8);
            }
            // tabela
            k.Box(V(0, top + .23f, -d / 2), V(w + .12f, .46f, d), Pal.Navy, .02f);
            foreach (int e in new[] { -1, 1 }) k.Box(V(0, top + .23f + e * .23f, -d / 2), V(w + .2f, .045f, d + .08f), Pal.Gold, .012f);
            Letters(k, "SEA VIEW", V(0, top + .3f, -d - .02f), w - .25f, .17f, 0, Pal.GlowWarm);
            Letters(k, "RESTAURANT", V(0, top + .11f, -d - .02f), w - .5f, .08f, 0, Pal.GlowBlue);
            var old = k.S; k.S = Sub.Glow;
            foreach (int e in new[] { -1, 1 }) k.Rod(V(e * .25f, 1.42f, -.171f), V(e * .25f, 1.42f, -.178f), .135f, Pal.GlowWarm, 24);
            k.S = old;
            // çizgili tente: lomboz camlarını örtmemesi için kapı üst sınırına yakın konur
            Tycoon.SurroundingShapes.Awning(k, V(0, top - .02f, -d + .04f), w, .32f, Pal.Teal);
        }
    }
}
