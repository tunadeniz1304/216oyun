using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Eşyanın yeri (#447). Yalnız klima, kanepe ve kameranın çevresinde bir alanı vardır: ilk ikisi alandaki masaların keyfini artırır, kamera gördüğü yeri korur.
    /// Mekâna kattıkları (ItemStats) bundan ayrıdır, nereye konursa konsun aynıdır. Bütün sayılar öneri.
    public static class Zones
    {
        /// Alanın yarıçapı, metre. 0: eşyanın alanı yok.
        public static float Radius(string type) => type switch { "aircon" => 4.5f, "sofa" => 3, "camera" => 7, _ => 0 };
        /// Alandaki masada oynayanın keyfine eklenen puan. Aynı eşyanın ikincisi eklemez, klimayla kanepe birlikte sayılır.
        public static float Mood(string type) => type switch { "aircon" => 4, "sofa" => 3, _ => 0 };
        /// Koltuk takımının yanındaki masada oynayan bu kadar uzun kalır (#404, öneri).
        public const float SofaStay = 1.1f;
        static readonly string[] pleasant = { "aircon", "sofa" };
        /// Paranın durduğu eşyalar, soyguncunun baktığı sırayla.
        public static readonly string[] Tills = { "safe", "cashier", "register", "bar" };

        // ---------- alan ----------
        /// d'nin alanı p'yi kapsıyor mu? Alan duvardan geçmez: odadaki klima salonu serinletmez.
        public static bool Covers(LayoutData l, ItemData d, Vector2 p)
        {
            float r = Radius(d.type);
            if (r <= 0) return false;
            var at = HallPlan.Spot(l, d);
            return (p - at).sqrMagnitude <= r * r && HallPlan.At(l, p) == HallPlan.At(l, at);
        }
        public static bool Covers(LayoutData l, ItemData d, ItemData other) => Covers(l, d, HallPlan.Spot(l, other));

        /// Zeminde çizilecek sınır: duvarda kesilen çember. İlk nokta merkezdir.
        public static List<Vector2> Outline(LayoutData l, ItemData d, int steps = 96)
        {
            var at = HallPlan.Spot(l, d);
            var area = HallPlan.At(l, at);
            var list = new List<Vector2> { at };
            for (int i = 0; i < steps; i++)
            {
                float a = i * 2 * Mathf.PI / steps, far = Radius(d.type);
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (way.x > 1e-4f) far = Mathf.Min(far, (area.xMax - at.x) / way.x); else if (way.x < -1e-4f) far = Mathf.Min(far, (area.xMin - at.x) / way.x);
                if (way.y > 1e-4f) far = Mathf.Min(far, (area.yMax - at.y) / way.y); else if (way.y < -1e-4f) far = Mathf.Min(far, (area.yMin - at.y) / way.y);
                list.Add(at + way * Mathf.Max(0, far));
            }
            return list;
        }

        // ---------- kapalı oda ----------
        /// Eşya, müşterinin hiç girmediği bir odada mı (kasa odası, gizli giriş)? VIP odaya zengin müşteri girer.
        public static bool Hidden(ItemData d) =>
            Game.I?.Venue?.hall is { } l && l.rooms.Count > 0 && Rooms.At(HallPlan.Spot(l, d)) is { } room && room != RoomKind.Vip && RoomDefs.Of(room).shut;

        // ---------- keyif ----------
        /// Bu masanın yakınında çalışan klima ve kanepe türleri.
        public static List<string> Near(Game g, ItemData table)
        {
            var l = g.Venue.hall;
            return pleasant.Where(type => l.items.Exists(i => i.type == type && Covers(l, i, table) && g.OutOfUse(i) == null)).ToList();
        }
        public static float Mood(Game g, ItemData table) => Near(g, table).Sum(Mood);
        /// Bu masada oynayan ne kadar uzun kalır? 1: her zamanki kadar.
        public static float Stay(Game g, ItemData table) => Near(g, table).Contains("sofa") ? SofaStay : 1;

        // ---------- kamera ----------
        static bool Sees(Game g, ItemData target) => g.Venue.hall.items.Exists(i => i.type == "camera" && Covers(g.Venue.hall, i, target) && g.OutOfUse(i) == null);
        /// Çalışan bir kamera bu eşyayı görüyor mu? Eşya yoksa (0) çalışan herhangi bir kamera yeter.
        public static bool Sees(Game g, int id)
        {
            if (g.Venue == null) return false;
            return g.Venue.hall.items.Find(i => i.id == id) is { } target && id != 0 ? Sees(g, target) : g.Venue.hall.items.Exists(i => i.type == "camera" && g.OutOfUse(i) == null);
        }
        /// Kamera paranın durduğu yeri görüyor mu?
        public static bool SeesCash(Game g) => Sees(g, Till(g)?.id ?? 0);
        static ItemData Till(Game g) => Tills.Select(t => g.Venue?.hall.items.Find(i => i.type == t)).FirstOrDefault(i => i != null);

        // ---------- panel ----------
        /// Alanın kapsadığı, işine yarayan eşyalar: masalar, kamerada para da.
        public static List<ItemData> Reached(LayoutData l, ItemData d) => l.items.FindAll(i => i.id != d.id && Wants(d.type, i.type) && Covers(l, d, i));
        static bool Wants(string type, string other) => HouseEdge.Of(other) != null || type == "camera" && Tills.Contains(other);

        // ---------- satın almadan önce (#675) ----------
        /// Daha alınmamış eşya nereye konursa en çok işe yarar? fits: orası boş mu. Boş yer yoksa null.
        public static ItemData Best(LayoutData l, ItemData item, System.Func<ItemData, bool> fits, float step = .5f)
        {
            float r = Radius(item.type);
            if (r <= 0) return null;
            var targets = l.items.Where(i => Wants(item.type, i.type)).Select(i => HallPlan.Spot(l, i)).Select(p => (p, area: HallPlan.At(l, p))).ToList();
            ItemData best = null;
            int most = -1;
            foreach (var d in Spots(l, item, step))
            {
                var at = HallPlan.Spot(l, d);
                var area = HallPlan.At(l, at);
                int n = targets.Count(t => (t.p - at).sqrMagnitude <= r * r && t.area == area);
                if (n <= most || !fits(d)) continue; // yer bakmak pahalı: yalnız daha iyisine bakılır
                (best, most) = (d, n);
                if (n == targets.Count) break;
            }
            return best;
        }
        /// Denenecek yerler: duvar eşyası iki arka duvarda, ötekiler zeminde arkadan öne.
        static IEnumerable<ItemData> Spots(LayoutData l, ItemData item, float step)
        {
            if (Catalog.Get(item.type).wall)
            {
                foreach (int host in new[] { -1, -2 })
                {
                    float half = (host == -1 ? l.room.w : l.room.d) / 2;
                    for (float u = -half; u <= half; u += step) { var d = item.Clone(); (d.host, d.u) = (host, u); yield return d; }
                }
                yield break;
            }
            var all = HallPlan.All(l);
            for (float z = all.yMax; z >= all.yMin; z -= step)
                for (float x = all.xMin; x <= all.xMax; x += step) { var d = item.Clone(); (d.x, d.z) = (x, z); yield return d; }
        }

        /// Eşya koyulduğu yerde boşa mı duruyor? Paneldeki cümle o zaman uyarı rengindedir.
        public static bool Wasted(Game g, ItemData d) => g.Venue != null && d.id != 0 && (Useless(d) || Radius(d.type) > 0 && Reached(g.Venue.hall, d).Count == 0);
        /// Kapalı odada sayılmayan süs ya da konfor.
        static bool Useless(ItemData d) => Hidden(d) && ItemStats.Value(d, Mod.Appeal) + ItemStats.Value(d, Mod.Comfort) > 0;

        /// Seçili eşyanın panelindeki cümle. Söylenecek bir şey yoksa null.
        public static string Note(Game g, ItemData d)
        {
            var l = g.Venue?.hall;
            if (l == null) return null;
            if (d.id != 0 && Useless(d)) return "Guests never come in here: no Appeal, no Comfort.";
            if (HouseEdge.Of(d.type) != null)
            {
                if (d.id == 0) return null;
                var good = Near(g, d).Select(t => VenueStats.Name(t, 1)).ToList();
                if (Sees(g, d)) good.Add(VenueStats.Name("camera", 1));
                return good.Count > 0 ? "Close to this table: " + string.Join(", ", good) + "." : null;
            }
            if (Radius(d.type) <= 0) return null;
            bool camera = d.type == "camera";
            string feel = d.type == "sofa" ? "are happier and stay longer." : "are happier.";
            if (d.id == 0) return camera ? "Protects only what it sees." : "Guests at tables close to it " + feel;
            var reached = Reached(l, d);
            int tables = reached.Count(i => HouseEdge.Of(i.type) != null);
            string many = tables == 1 ? "1 table" : $"{tables} tables";
            if (camera) return $"Watches {many}{(reached.Count > tables ? " and the cash" : "")}.";
            return tables > 0 ? $"Guests at {many} close to it {feel}" : "No table is close enough to feel it.";
        }
    }
}
