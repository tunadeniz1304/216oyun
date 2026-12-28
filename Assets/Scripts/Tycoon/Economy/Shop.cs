using System.Collections.Generic;
using System.Linq;

namespace Casino.Tycoon
{
    /// Dükkân: eşya alınınca, büyütülünce, satılınca ve geri alınınca kasayı günceller.
    /// Fiyat ve mekân bilgisi 04. işin (#310) tablosu gelene kadar eski tablodan okunur; o sistem cevap verince burası susar.
    public class Shop : GameSystem
    {
        public override int Order => 100;
        /// Eşyanın kademesi türünden gelir; poker de diğer eşyalar gibi bölümüne göre satılır.
        public override int? TierOf(ItemDef d) => Economy.Chapter(d);

        readonly Dictionary<int, (float worth, string type)> known = new();
        int decor; // zemine ve duvara verilen, kasadan düşülmüş para
        LayoutData Hall => G.Venue?.hall;
        /// Salondakiler ve kutudakiler: kutuya giren eşya satılmış sayılmaz, çıkan yeniden ödenmez (#974).
        IEnumerable<ItemData> Owned => Hall.items.Concat(Hall.box);

        public override void Loaded()
        {
            if (Hall != null) { Trophies.Repair(Hall); foreach (var i in Owned) ItemStats.Reprice(i); } // eski kayıt; deftere yazılmadan önce
            Count();
        }
        public override void MovedIn() => Count();
        /// Gece başlayınca bugün alınanlar eskir: satınca artık yarısı geri gelir.
        public override void NightStart() { if (Hall == null || G.OnBoat) return; /* gemi bizim değil, defter salonundur */ Economy.Age(Hall); Count(); }

        void Count() { known.Clear(); decor = Hall?.decor ?? 0; if (Hall != null) foreach (var i in Owned) known[i.id] = (Economy.Worth(i), i.type); }

        /// Haczedilen eşya: parası ödenmeden defterden silinir.
        public void Forget(int id) => known.Remove(id);

        /// Salon değişti: her eşyanın değer farkı kasadan düşer ya da kasaya döner.
        public void Settle()
        {
            if (Hall == null) return; if (Hall.decor != decor) { int was = decor; decor = Hall.decor; G.Add(Stat.Cash, was - decor, "Floor and walls"); } var seen = new HashSet<int>();
            foreach (var i in Owned) { if (!seen.Add(i.id)) continue; /* aynı numara iki kez sayılmaz */ float now = Economy.Worth(i), was = known.TryGetValue(i.id, out var k) ? k.worth : 0; if (now != was) { known[i.id] = (now, i.type); Pay(was - now, i.type); } }
            foreach (var id in new List<int>(known.Keys)) if (!seen.Contains(id)) { var k = known[id]; known.Remove(id); Pay(k.worth, k.type); }
        }
        void Pay(float amount, string type) => G.Add(Stat.Cash, amount, Lang.T(Catalog.Get(type).name));
    }
}
