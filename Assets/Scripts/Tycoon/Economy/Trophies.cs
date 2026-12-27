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
            if (g.Find<Memories>()?.HasPhoto == true && !hall.items.Exists(i => i.type == Memories)) return Memories;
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

        static int full = -1; // duvarda yer bulunamayan salonun sürümü

        /// Bekleyen kupayı arka duvarlardan birine asar. Yer yoksa salon değişene kadar yeniden denemez.
        public static bool Hang(Game g)
        {
            if (Waiting(g) is not { } type || !World.I || World.I.data != g.Venue.hall || World.I.NavVersion == full) return false;
            if (BuildController.I && BuildController.I.mode != BuildController.Mode.Idle) return false; // elindeki eşyanın yerini kapmasın
            var d = Catalog.Get(type).NewData();
            if (!ItemShop.FindSpot(World.I, d))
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
