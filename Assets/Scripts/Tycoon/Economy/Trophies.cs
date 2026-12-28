using System;

namespace Casino.Tycoon
{
    /// Hedef ödülü olan kupalar: salonun duvarına kendiliğinden asılır. Satılmaz, kopyalanmaz, silinmez; yalnız yeri değişir.
    /// Ayrı kaydı yoktur: hedefi bitmiş ama salonda durmayan kupa asılmayı bekliyordur.
    public static class Trophies
    {
        public const string Cup = "trophycup", Whale = "trophywhale", Key = "trophykey";
        /// Rozet çerçevesi (Badges): hedefin değil, 60 geceyi bitirmenin ödülü.
        public const string Board = "badgeboard";
        /// İlk gece fotoğrafı ve büyük olay plaketleri (Memories).
        public const string Memories = "memories";
        public const string Only = "There is only one of these", Stays = "You earned this. Move it instead.", NoSpace = "Clear some wall for your trophy";

        public static bool Is(string item) => item == Board || item == Memories || Array.Exists(Goals.All, g => g.trophy == item && item != null);

        /// Sıradaki asılacak kupa, yoksa null.
        public static string Waiting(Game g)
        {
            if (g?.Venue?.hall is not { } hall) return null;
            if (g.Find<Goals>() is { } goals)
                foreach (var x in Goals.All) if (x.trophy != null && goals.IsDone(x.key) && !hall.items.Exists(i => i.type == x.trophy)) return x.trophy;
            if (g.Find<CareerBook>()?.Data.badges.Count > 0 && !hall.items.Exists(i => i.type == Board)) return Board;
            if (g.Find<Memories>() is { } wall && (wall.HasPhoto || wall.Data.lastCall > 0) && !hall.items.Exists(i => i.type == Memories)) return Memories;
            return null;
        }

        /// Salonda kimsenin kullanmadığı numara.
        static int FreshId(LayoutData l)
        {
            foreach (var i in l.items) l.nextId = Math.Max(l.nextId, i.id + 1);
            return l.nextId++;
        }

        /// #542'den önceki kayıtlarda kupa başka bir eşyanın numarasını taşıyabiliyordu: duvarda görünmüyor, seçince öteki eşya açılıyordu.
        /// Kupaya yeni numara verir, öteki eşyaya dokunmaz. true: onarıldı.
        public static bool Repair(LayoutData l)
        {
            bool any = false;
            foreach (var t in l.items)
            {
                if (!Is(t.type) || !l.items.Exists(i => i != t && i.id == t.id)) continue;
                t.id = FreshId(l);
                any = true;
            }
            return any;
        }

        /// Hatıralar okunsun diye duvarın ortasına en yakın, önü boş yer: orada bir saksı durabiliyorsa önünde eşya da tezgâh da yoktur.
        static bool OpenWall(World w, ItemData d)
        {
            var probe = Catalog.Get("plant").NewData();
            float half = Math.Max(w.WallLength(0), w.WallLength(1)) / 2;
            for (float far = 0; far <= half; far += .25f)
                foreach (int host in new[] { -1, -2 })
                    foreach (float u in new[] { far, -far })
                    {
                        (d.host, d.u) = (host, u);
                        if (!w.CanPlace(d, out _) || !w.HostFrame(d, out var pos, out var rot, out _, out _)) continue;
                        var front = pos + rot * new UnityEngine.Vector3(u, 0, -.6f);
                        (probe.x, probe.z) = (front.x, front.z);
                        if (w.CanPlace(probe, out _)) return true;
                    }
            return false;
        }

        static int full = -1; // duvarda yer bulunamayan salonun sürümü

        /// Bekleyen kupayı arka duvarlardan birine asar. Yer yoksa salon değişene kadar yeniden denemez.
        public static bool Hang(Game g)
        {
            if (Waiting(g) is not { } type || !World.I || World.I.data != g.Venue.hall || g.OnBoat || World.I.NavVersion == full) return false;
            if (BuildController.I && BuildController.I.mode != BuildController.Mode.Idle) return false; // elindeki eşyanın yerini kapmasın
            var d = Catalog.Get(type).NewData();
            if (!(type == Memories && OpenWall(World.I, d)) && !ItemShop.FindSpot(World.I, d))
            {
                full = World.I.NavVersion;
                if (Hud.I) Hud.I.Toast(NoSpace, true);
                return false;
            }
            // Eski hâllerde aynı yerde başka bir süs olabilir. Önce silinir: Extend eski hâllere de aynı işi yapar, kupanın numarası orada değişiyordu.
            World.I.ClearUndo();
            World.I.Extend(l =>
            {
                d.id = FreshId(l);
                l.items.Add(d);
            });
            return true;
        }
    }
}
