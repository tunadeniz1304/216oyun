using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Eşyanın yeri (#447). Konfor alanları masaların keyfini artırır, kamera gördüğü yeri korur.
    /// Kamera yalnız baktığı yönü görür (#780): açısı Arc, yönü eşyanın yön seçeneği.
    /// Mekâna kattıkları (ItemStats) bundan ayrıdır, nereye konursa konsun aynıdır. Bütün sayılar öneri.
    public static class Zones
    {
        // ---------- odanın yeri (#989) ----------
        // Öneri: en yakın oda kenarından metreyle, kapıda salon enine göre.
        public const float TableReach = 4.5f, DoorShare = .65f, PlaceBonus = .06f;
        public static float HallReach(int tier) => tier switch { 1 => 5f, 2 => 7.5f, _ => 9f };

        static float Distance(Rect room, Vector2 point)
        {
            var edge = new Vector2(Mathf.Clamp(point.x, room.xMin, room.xMax), Mathf.Clamp(point.y, room.yMin, room.yMax));
            return Vector2.Distance(edge, point);
        }

        /// Bar bir masaya, tuvalet salonun ortasına yakınsa, kasa odası kapıdan uzaksa yeri iyidir.
        public static bool GoodPlace(Game g, RoomKind kind, Rect room)
        {
            if (g?.Venue?.hall is not { } l) return false;
            var hall = HallPlan.Hall(l);
            switch (kind)
            {
                case RoomKind.Vault:
                    return g.Venue.tier >= 2 && Distance(room, new Vector2(hall.xMin, hall.center.y)) >= hall.width * DoorShare;
                case RoomKind.Toilet:
                    return Distance(room, hall.center) <= HallReach(g.Venue.tier);
                case RoomKind.Bar:
                    foreach (var d in l.items)
                    {
                        var p = new Vector2(d.x, d.z);
                        if (hall.Contains(p) && HouseEdge.NeedsDealer(d.type) && !d.broken &&
                            Distance(room, p) <= TableReach && g.OutOfUse(d) == null) return true;
                    }
                    break;
            }
            return false;
        }

        /// Alanın yarıçapı, metre. 0: eşyanın alanı yok.
        public static float Radius(string type) => type switch { "aircon" => 4.5f, "ceilingfan" => 2.5f, "sofa" => 3, Service.Piano => 4, "camera" => 7, StaffHelp.Air => StaffHelpNumbers.AirReach, StaffHelp.Cabinet => StaffHelpNumbers.CabinetReach, _ => 0 };
        /// Alanın açısı, derece. 360: her yan.
        public static float Arc(string type) => type == "camera" ? 100 : 360;
        /// Kameranın yön seçeneği gövdeyi kaç derece çevirir? Modeli de bununla döner: 0 düz, 1 sola, 2 sağa.
        public static float Yaw(int variant) => variant switch { 1 => 38, 2 => -38, _ => 0 };
        /// Alandaki masada oynayanın keyfine eklenen puan. Aynı eşyanın ikincisi eklemez, klimayla kanepe birlikte sayılır.
        public static float Mood(string type) => type switch { "aircon" => 4, "ceilingfan" or "samovar" => 2, "sofa" or Service.Piano => 3, StaffHelp.Air => StaffHelpNumbers.AirMood, _ => 0 };
        /// Koltuk takımının yanındaki masada oynayan bu kadar uzun kalır (#404, öneri).
        public const float SofaStay = 1.1f;
        /// Paranın durduğu eşyalar, soyguncunun baktığı sırayla.
        public static readonly string[] Tills = { "safe", "cashier", "register", "bar", Bars.Glass };

        // ---------- alan ----------
        /// Asılı eşyanın duvarı kaç derece dönük? Bölmenin iki yüzü vardır.
        static float Facing(LayoutData l, ItemData d) => d.host < 0 ? (-d.host - 1) * 90 : (l.items.Find(i => i.id == d.host)?.rot ?? 0) + (d.side == 1 ? 180 : 0);
        /// Alanın çıktığı yer. Bölmedeki kamera asıldığı noktadan ve yüzden bakar.
        public static Vector2 From(LayoutData l, ItemData d)
        {
            var at = HallPlan.Spot(l, d);
            if (d.type != "camera" || d.host <= 0) return at;
            float a = Facing(l, d) * Mathf.Deg2Rad;
            return at + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * d.u - new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * .2f;
        }
        /// Kameranın baktığı yön, zeminde birim ok.
        public static Vector2 Look(LayoutData l, ItemData d)
        {
            float a = (Facing(l, d) + Yaw(d.variant)) * Mathf.Deg2Rad;
            return new Vector2(-Mathf.Sin(a), -Mathf.Cos(a));
        }
        /// at'taki eşya p'ye uzanıyor mu? Duvara bakmaz.
        static bool Within(LayoutData l, ItemData d, Vector2 at, Vector2 p)
        {
            float r = Radius(d.type), arc = Arc(d.type);
            var to = p - at;
            if (to.sqrMagnitude > r * r) return false;
            return arc >= 360 || to.sqrMagnitude < 1e-4f || Vector2.Angle(Look(l, d), to) <= arc / 2 + .05f;
        }

        /// d'nin alanı p'yi kapsıyor mu? Alan duvardan geçmez: odadaki klima salonu serinletmez.
        public static bool Covers(LayoutData l, ItemData d, Vector2 p)
        {
            if (Radius(d.type) <= 0) return false;
            var at = From(l, d);
            return Within(l, d, at, p) && HallPlan.At(l, p) == HallPlan.At(l, at);
        }
        public static bool Covers(LayoutData l, ItemData d, ItemData other) => Covers(l, d, HallPlan.Spot(l, other));

        /// Zeminde çizilecek sınır: duvarda kesilen çember, kamerada duvarda kesilen koni. İlk nokta merkezdir.
        /// Koninin ilk ve son yay noktası iki kenarıdır, aralarını merkez kapatır.
        public static List<Vector2> Outline(LayoutData l, ItemData d, int steps = 96)
        {
            var at = From(l, d);
            var area = HallPlan.At(l, at);
            var list = new List<Vector2> { at };
            float arc = Arc(d.type) * Mathf.Deg2Rad, first = 0, step = arc / steps;
            if (arc < 2 * Mathf.PI - .001f)
            {
                var look = Look(l, d);
                first = Mathf.Atan2(look.y, look.x) - arc / 2;
                step = arc / (steps - 1);
            }
            for (int i = 0; i < steps; i++)
            {
                float a = first + i * step, far = Radius(d.type);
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

        // ---------- kullanılan süsler (#914) ----------
        /// Müşteri bu süse uğrayabilir mi? Çalışmalı, müşterinin girdiği yerde olmalı ve önünde durulabilmeli.
        public static bool Usable(Game g, ItemData d) => ItemStats.Enjoyed(d.type) != null && !d.broken && !Hidden(d) && g.OutOfUse(d) == null && HasFront(d);
        /// Önünde duracak yer var mı? Salon ekranda yoksa var sayılır.
        static bool HasFront(ItemData d) => World.I is not { nav: not null } w || !w.items.TryGetValue(d.id, out var p) || !p || RoomVisits.Before(p) != null;

        // ---------- keyif ----------
        // Semaver ocağa en çok 2 m uzakta olmalı. Keyif ocağın çevresine yayılır.
        static bool TeaNearby(Game g, ItemData table)
        {
            var l = g.Venue.hall;
            foreach (var stove in l.items)
            {
                if (stove.type != "tea" || stove.broken || g.OutOfUse(stove) != null) continue;
                var at = From(l, stove);
                var seat = From(l, table);
                if ((at - seat).sqrMagnitude > 9 || HallPlan.At(l, at) != HallPlan.At(l, seat)) continue;
                foreach (var d in l.items)
                {
                    if (d.type != "samovar" || d.broken || g.OutOfUse(d) != null) continue;
                    var pot = From(l, d);
                    if ((pot - at).sqrMagnitude <= 4 && HallPlan.At(l, pot) == HallPlan.At(l, at)) return true;
                }
            }
            return false;
        }

        /// Aynı masaya her türden tek katkı, soğutmada yalnız en güçlüsü.
        public static List<string> Near(Game g, ItemData table)
        {
            var near = new List<string>(3);
            if (ActiveNear(g, table, "aircon")) near.Add("aircon");
            else
            {
                if (ActiveNear(g, table, StaffHelp.Air)) near.Add(StaffHelp.Air); // klimayla üst üste binmez (#999)
                if (ActiveNear(g, table, "ceilingfan")) near.Add("ceilingfan");
            }
            if (ActiveNear(g, table, "sofa")) near.Add("sofa");
            if (ActiveNear(g, table, Service.Piano)) near.Add(Service.Piano);
            if (TeaNearby(g, table)) near.Add("samovar");
            return near;
        }
        public static float Mood(Game g, ItemData table) => Near(g, table).Sum(Mood);
        /// Bu masada oynayan ne kadar uzun kalır? 1: her zamanki kadar.
        public static float Stay(Game g, ItemData table) => ActiveNear(g, table, "sofa") ? SofaStay : 1;

        static bool ActiveNear(Game g, ItemData table, string type)
        {
            var l = g.Venue.hall;
            foreach (var d in l.items)
                if (d.type == type && !d.broken && Covers(l, d, table) && g.OutOfUse(d) == null && (type != StaffHelp.Air || StaffHelp.BarNear(g, d))) return true;
            return false;
        }

        // ---------- kamera ----------
        static bool Sees(Game g, ItemData target) => g.Venue.hall.items.Exists(i => i.type == "camera" && Covers(g.Venue.hall, i, target) && g.OutOfUse(i) == null);
        /// Çalışan bir kamera bu eşyayı görüyor mu? Eşya yoksa (0) çalışan herhangi bir kamera yeter.
        public static bool Sees(Game g, int id)
        {
            if (g.Venue == null) return false;
            return g.Venue.hall.items.Find(i => i.id == id) is { } target && id != 0 ? Sees(g, target) : g.Venue.hall.items.Exists(i => i.type == "camera" && g.OutOfUse(i) == null);
        }
        /// Kameraların gücü: güvenlik odası varken masasında kimse oturmuyorsa yarım (#993).
        public static float Power(Game g) => SecurityRoom.Power(g);
        /// Çalışan kameralardan biri paranın durduğu yerlerden birini görüyor mu?
        public static bool SeesCash(Game g) => g?.Venue?.hall is { } hall && hall.items.Exists(i => SeesCash(g, i));
        /// Bu kamera paranın durduğu bir yeri görüyor mu? Para yeri yoksa çalışan kamera yeter.
        public static bool SeesCash(Game g, ItemData camera)
        {
            if (g?.Venue?.hall == null || camera == null || camera.type != "camera" || g.OutOfUse(camera) != null) return false;
            var points = CashPoints(g);
            return points.Count == 0 || points.Exists(p => Covers(g.Venue.hall, camera, p));
        }
        /// Çalışan kasa, banko, yazar kasa ve barlar. Hiçbiri çalışmıyorsa hepsi: para yine orada durur.
        static List<ItemData> CashPoints(Game g)
        {
            var all = g.Venue.hall.items.FindAll(i => Tills.Contains(i.type));
            return all.FindAll(i => g.OutOfUse(i) == null) is { Count: > 0 } open ? open : all;
        }
        /// Paranın durduğu eşya (kasa, banko, yazar kasa ya da bar), yoksa null.
        public static ItemData Till(Game g)
        {
            if (g?.Venue?.hall == null) return null;
            return Tills.Select(t => g.Venue.hall.items.Find(i => i.type == t)).FirstOrDefault(i => i != null);
        }

        // ---------- panel ----------
        /// Alanın kapsadığı, işine yarayan eşyalar: masalar, kamerada para da.
        public static List<ItemData> Reached(LayoutData l, ItemData d) => l.items.FindAll(i => i.id != d.id && Wants(d.type, i.type) && Covers(l, d, i));
        static bool Wants(string type, string other) => type == StaffHelp.Cabinet ? ItemStats.Breaks(other) : HouseEdge.Of(other) != null || type == "camera" && Tills.Contains(other);

        // ---------- satın almadan önce (#675) ----------
        /// Daha alınmamış eşya nereye konursa en çok işe yarar? fits: orası boş mu. Boş yer yoksa null.
        public static ItemData Best(LayoutData l, ItemData item, System.Func<ItemData, bool> fits, float step = .5f)
        {
            if (Radius(item.type) <= 0) return null;
            var targets = l.items.Where(i => Wants(item.type, i.type)).Select(i => HallPlan.Spot(l, i)).Select(p => (p, area: HallPlan.At(l, p))).ToList();
            ItemData best = null;
            int most = -1;
            foreach (var d in Spots(l, item, step))
            {
                var at = From(l, d);
                var area = HallPlan.At(l, at);
                int n = targets.Count(t => t.area == area && Within(l, d, at, t.p));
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
        public static bool Wasted(Game g, ItemData d) => g.Venue != null && d.id != 0 && (Useless(d) || ItemStats.Enjoyed(d.type) != null && !HasFront(d) || Radius(d.type) > 0 && Reached(g.Venue.hall, d).Count == 0 || d.type == StaffHelp.Air && !StaffHelp.BarNear(g, d));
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
                var good = Near(g, d).Select(t =>
                {
                    string name = VenueStats.Name(t, 1);
                    float m = Mood(t);
                    if (t == "sofa") return $"{name} (Mood +{m:0.#}, Stay +10%)";
                    return m > 0 ? $"{name} (Mood +{m:0.#})" : name;
                }).ToList();
                if (Sees(g, d)) good.Add(VenueStats.Name("camera", 1));
                return good.Count > 0 ? "Close to this table: " + string.Join(", ", good) + "." : null;
            }
            if (ItemStats.Enjoyed(d.type) is { } enjoy) return d.id == 0 || HasFront(d) ? $"Some guests stop by: Mood +{enjoy}." : "Guests cannot stand in front of it.";
            if (Radius(d.type) <= 0) return null;
            if (d.type == StaffHelp.Cabinet)
            {
                if (d.id == 0) return "Put it close to things that break down.";
                int near = Reached(l, d).Count;
                return near == 0 ? "Nothing that breaks down is close enough." : near == 1 ? "1 thing close to it is repaired faster." : $"{near} things close to it are repaired faster.";
            }
            if (d.type == StaffHelp.Air && d.id != 0 && !StaffHelp.BarNear(g, d)) return "No bar is close enough.";
            bool camera = d.type == "camera";
            float mood = Mood(d.type);
            string feel = d.type == "sofa" ? $"Mood +{mood:0.#}, Stay +{Mathf.RoundToInt((SofaStay - 1) * 100)}%." : mood > 0 ? $"Mood +{mood:0.#}." : "are happier.";
            if (d.id == 0) return camera ? $"Protects only what it sees. Press {Keymap.Hint(KeyAct.RotateRight)} to turn it." : "Guests at nearby tables: " + feel;
            var reached = Reached(l, d);
            int tables = reached.Count(i => HouseEdge.Of(i.type) != null);
            string many = tables == 1 ? "1 table" : $"{tables} tables";
            if (camera) return $"Watches {many}{(reached.Count > tables ? " and the cash" : "")}.{(SecurityRoom.Power(g) < 1 ? " " + SecurityRoom.Alone : "")}";
            return tables > 0 ? $"Guests at {many} close to it: {feel}" : "No table is close enough to feel it.";
        }
    }
}
