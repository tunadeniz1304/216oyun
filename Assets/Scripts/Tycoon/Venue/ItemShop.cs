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
            m.Button("Drop litter", () => Litter.Drop(Random.Range(0, Litter.Kinds))); m.Button("Clean the floor", Litter.Clear);
        }

        /// Eşyayı bedava koyar: parasını önce kasaya yazar, dükkân geri alır.
        public bool Gift(ItemDef def)
        {
            var d = def.NewData(); if (!FindSpot(World.I, d)) return false; G.Add(Stat.Cash, ItemStats.Price(d), "Dev menu"); World.I.Add(d); return true;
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
