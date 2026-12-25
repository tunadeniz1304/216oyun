using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Eşya tablosunu dükkâna bağlar: House Edge'de fiyat ve açıldığı mekân ItemStats'tan gelir.
    public class ItemShop : GameSystem
    {
        public override float? PriceOf(ItemData d) => ItemStats.Of(d.type) != null ? ItemStats.Price(d) : null;
        public override int? TierOf(ItemDef d) => ItemStats.Of(d.key)?.venue;

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            m.Button("Place the new items", () => { if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; } int left = 0; foreach (var def in Catalog.All) if (def.houseEdge && !Gift(def)) left++; if (left > 0) Hud.I.Toast($"No room for {left} of them"); });
            m.Button("Place a poker table", () => { m.Toggle(); if (TryPoker() is { } why) Hud.I.Toast(why); });
            m.Button("Drop litter", () => Litter.Drop(Random.Range(0, Litter.Kinds))); m.Button("Clean the floor", Litter.Clear);
        }

        /// Poker masasını dener: oyun varsa gündüz kurar, yer bulursa koyar ve krupiye atar.
        public string TryPoker()
        {
            if (G.Phase == Phase.Report) G.NextDay();
            if ((G.Venue?.tier ?? 0) < 3 && G.Find<Moving>()?.Jump(3) is { } why) return why;
            if (G.Phase != Phase.Day) return "Only by day";
            if (IntroStage.I) IntroStage.I.End();
            var def = Catalog.Get("poker");
            var d = VenueColours.Dress(def.NewData());
            if (World.I && World.I.data == G.Venue.hall)
            {
                if (!FindOpenSpot(World.I, d)) return "No room for a poker table";
                G.Add(Stat.Cash, ItemStats.Price(d), "Dev menu");
                var placed = World.I.Add(d);
                d = placed.data;
                if (BuildController.I) BuildController.I.Select(placed);
            }
            else
            {
                G.Add(Stat.Cash, ItemStats.Price(d), "Dev menu");
                d.id = G.Venue.hall.nextId++;
                G.Venue.hall.items.Add(d);
                G.Find<Shop>()?.Settle();
            }
            if (G.Find<Staff>() is { } staff && staff.DealerOf(d.id) == null)
            {
                var dealer = staff.All.FirstOrDefault(w => w.Role == Role.Dealer && w.table == 0) ?? staff.ForceHire(Role.Dealer);
                staff.Assign(dealer, d.id);
            }
            return null;
        }

        /// Eşyayı bedava koyar: parasını önce kasaya yazar, dükkân geri alır.
        public bool Gift(ItemDef def)
        {
            var d = def.NewData(); if (!FindSpot(World.I, d)) return false; G.Add(Stat.Cash, ItemStats.Price(d), "Dev menu"); World.I.Add(d); return true;
        }

        /// Çevresinde oturulan masa için duvarlardan açık bir yer arar; bulamazsa genel aramaya düşer.
        static bool FindOpenSpot(World w, ItemData d)
        {
            var hall = HallPlan.Hall(w.data);
            const float pad = 1.4f;
            float x0 = hall.xMin + pad, x1 = hall.xMax - pad, z0 = hall.yMin + pad, z1 = hall.yMax - pad;
            d.x = hall.center.x; d.z = hall.center.y;
            if (w.CanPlace(d, out _)) return true;
            for (float z = z1; z >= z0; z -= .5f)
                for (float x = x0; x <= x1; x += .5f)
                {
                    d.x = x; d.z = z;
                    if (w.CanPlace(d, out _)) return true;
                }
            return FindSpot(w, d);
        }

        /// Eşyaya boş bir yer bulur ve konumunu yazar. Yerdekiler arka duvardan öne doğru, duvardakiler iki arka duvarda aranır.
        public static bool FindSpot(World w, ItemData d)
        {
            if (Catalog.Get(d.type).flat) { d.x = d.z = 0; w.ClampToRoom(d); if (w.CanPlace(d, out _)) return true; } // halı ve avize önce ortaya, orada kendi cinsi varsa aşağıda aranır
            if (Catalog.Get(d.type).wall)
            {
                foreach (int host in new[] { -1, -2 }) for (float u = -w.WallLength(-host - 1) / 2; u <= w.WallLength(-host - 1) / 2; u += .25f) { d.host = host; d.u = u; if (w.CanPlace(d, out _)) return true; } return false;
            }
            var all = HallPlan.All(w.data); for (float z = all.yMax; z >= all.yMin; z -= .25f) for (float x = all.xMin; x <= all.xMax; x += .25f) { d.x = x; d.z = z; w.ClampToRoom(d); if (w.CanPlace(d, out _)) return true; } return false;
        }
    }
}
