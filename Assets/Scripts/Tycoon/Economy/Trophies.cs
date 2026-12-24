using System;

namespace Casino.Tycoon
{
    /// Hedef ödülü olan kupalar: salonun duvarına kendiliğinden asılır. Satılmaz, kopyalanmaz, silinmez; yalnız yeri değişir.
    /// Ayrı kaydı yoktur: hedefi bitmiş ama salonda durmayan kupa asılmayı bekliyordur.
    public static class Trophies
    {
        public const string Cup = "trophycup", Whale = "trophywhale", Key = "trophykey";
        public const string Only = "There is only one of these", Stays = "You earned this. Move it instead.", NoSpace = "Clear some wall for your trophy";

        public static bool Is(string item) => Array.Exists(Goals.All, g => g.trophy == item && item != null);

        /// Sıradaki asılacak kupa, yoksa null.
        public static string Waiting(Game g)
        {
            if (g?.Venue?.hall is not { } hall || g.Find<Goals>() is not { } goals) return null;
            foreach (var x in Goals.All) if (x.trophy != null && goals.IsDone(x.key) && !hall.items.Exists(i => i.type == x.trophy)) return x.trophy;
            return null;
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
            World.I.Extend(l =>
            {
                d.id = l.nextId++;
                l.items.Add(d);
            });
            World.I.ClearUndo(); // eski hâllerde aynı yerde başka bir süs olabilir
            return true;
        }
    }
}
