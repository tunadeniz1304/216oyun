using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Aynı mobilya iki mekânda aynı görünmesin (#555): dükkândan alınan eşya bulunduğu mekânın renginde gelir.
    /// Kulüp mor kumaş, siyah ahşap ve çelik; kumarhane kırmızı ve krem kumaş, kızıl ahşap, altın ve mermer. Kahvehane ilk renkleriyle kalır.
    /// Yalnız başlangıç rengidir: oyuncu panelden istediğini seçer, fiyat değişmez, eski kayıttaki eşyaya dokunulmaz.
    public static class VenueColours
    {
        // Palette sıraları. Çuha: 0 yeşil, 1 mavi, 2 kırmızı, 3 mor, 5 siyah. Kumaş: 0 kırmızı, 2 koyu yeşil, 3 mor, 6 krem.
        // Ahşap: 3 kızıl, 4 siyah. Çerçeve: 0 altın, 1 çelik. Işık: 0 sıcak, 3 pembe, 4 mavi
        const int BlackWood = 4, RedWood = 3, Gold = 0, Steel = 1;

        static readonly Dictionary<string, (int a, int b)> club = new()
        {
            ["roulette"] = (3, BlackWood), ["blackjack"] = (1, BlackWood), ["hilo"] = (3, BlackWood), ["barbut"] = (1, BlackWood), ["fortune"] = (3, BlackWood), ["rocket"] = (3, BlackWood),
            ["stool"] = (3, 0), ["chair"] = (3, BlackWood), ["armchair"] = (3, BlackWood), ["sofa"] = (3, BlackWood), ["round"] = (3, BlackWood), ["coffee"] = (5, BlackWood),
            ["bar"] = (3, BlackWood), ["barshelf"] = (0, BlackWood), ["cashier"] = (0, BlackWood), ["chips"] = (0, BlackWood), ["coats"] = (0, BlackWood), ["register"] = (4, BlackWood), ["jukebox"] = (3, BlackWood),
            ["rug"] = (3, 3), ["rope"] = (3, 0), ["dice"] = (3, 0), ["column"] = (0, 4), ["pendant"] = (3, 0), ["lamp"] = (3, Steel), ["sconce"] = (3, Steel), ["chandelier"] = (3, Steel), ["led"] = (3, Steel),
            ["painting"] = (0, Steel), ["mirror"] = (0, Steel), ["clock"] = (0, Steel), ["neon"] = (0, Steel), ["drape"] = (3, Steel),
        };
        static readonly Dictionary<string, (int a, int b)> casino = new()
        {
            ["roulette"] = (0, RedWood), ["blackjack"] = (0, RedWood), ["hilo"] = (0, RedWood), ["barbut"] = (0, RedWood), ["fortune"] = (2, RedWood), ["rocket"] = (0, RedWood),
            ["stool"] = (0, 0), ["chair"] = (0, RedWood), ["armchair"] = (6, RedWood), ["sofa"] = (6, RedWood), ["loca"] = (0, RedWood), ["round"] = (0, RedWood), ["coffee"] = (2, RedWood),
            ["bar"] = (0, RedWood), ["barshelf"] = (0, RedWood), ["cashier"] = (0, RedWood), ["chips"] = (0, RedWood), ["coats"] = (0, RedWood), ["register"] = (1, RedWood), ["jukebox"] = (0, RedWood),
            ["rug"] = (2, Gold), ["rope"] = (0, 0), ["column"] = (0, 0), ["lamp"] = (0, Gold), ["sconce"] = (0, Gold), ["chandelier"] = (0, Gold), ["painting"] = (0, Gold), ["mirror"] = (0, Gold), ["drape"] = (0, Gold),
        };

        /// Eşyaların şu anki rengi: 2 kulüp, 3 kumarhane, 1 kahvehane, menü ve eski modlar.
        public static int Look => GameMode.HouseEdge && Game.I?.Venue is { tier: 2 or 3 } v ? v.tier : 1;

        /// Yeni alınan eşya: rengi hiç seçilmemişse mekânınkini alır.
        public static ItemData Dress(ItemData d)
        {
            var colours = Look switch { 2 => club, 3 => casino, _ => null };
            if (colours == null || !colours.TryGetValue(d.type, out var c)) return d;
            var def = Catalog.Get(d.type);
            if (def.a != null && d.colA == def.a.def && c.a < def.a.options.Length) d.colA = c.a;
            if (def.b != null && d.colB == def.b.def && c.b < def.b.options.Length) d.colB = c.b;
            return d;
        }

        /// Hazır düzenin (VenueKit.Furnish) koyduğu eşyaları mekânın rengine boyar.
        public static void DressAll()
        {
            if (!World.I) return;
            var items = World.I.data.items;
            if (!Application.isPlaying) { foreach (var d in items) Dress(d); return; } // testte model yeniden kurulamaz, rengi yeter
            World.I.ReplaceAll(items.Select(d => (old: d, now: Dress(d.Clone()))).Where(x => !x.now.Same(x.old)).Select(x => x.now).ToList());
        }

        /// Hazır düzene duvar eşyası asar. host: -1 arka, -2 sağ, -3 ön, -4 kapı duvarı; u: duvarın ortasından. Konamadıysa 1.
        internal static int Hang(Game g, string type, int host, float u, int variant = 0)
        {
            if (!World.I) return 1;
            var d = Dress(Catalog.Get(type).NewData());
            (d.host, d.u, d.variant) = (host, u, variant);
            if (!World.I.CanPlace(d, out _)) return 1;
            g.Add(Stat.Cash, ItemStats.Price(d), "Dev menu");
            World.I.Add(d);
            return 0;
        }
    }
}
