using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    /// Köprü: salon, müşteri, kamera ve arayüz kodu "şu an ne oynanıyor?" sorusunu yalnız buraya sorar.
    /// House Edge açıksa cevap Game'den, değilse eski modlardan (Story) gelir. Eski modların davranışı değişmez.
    public static class GameMode
    {
        static Game G => Game.I;
        public static bool HouseEdge => G != null;
        /// Eski modların menüsü mü açık? (F1 menüsünden girilir)
        public static bool OldMenu;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => OldMenu = false;

        // ---------- durum ----------
        /// Serbest Mod ve menü dışında, yani para ve gece olan bir oyun açık mı?
        public static bool Playing => HouseEdge || Story.On;
        public static bool Building => HouseEdge ? G.Phase == Phase.Day : Story.Building;
        public static bool InNight => HouseEdge ? G.Phase == Phase.Night : Story.InNight;
        public static bool Dark => HouseEdge ? G.LightsOff : Story.Dark;
        /// Salonun önünden geçen sokak yalnız ilk mekânda var.
        public static bool HasStreet => World.I.data.room.look == 1 && (HouseEdge ? G.Venue?.tier == 1 : Story.Rise);
        /// Menü, harita ya da rapor açık: salon düğmeleri gizlenir.
        public static bool FullScreen => HouseEdge ? G.Phase is Phase.Map or Phase.Report or Phase.Over : Story.I && Story.I.phase is Story.Phase.Title or Story.Phase.End;
        /// Oyuncu odanın ölçüsünü değiştirebilir mi?
        public static bool CanResizeRoom => !HouseEdge && !Story.Rise;
        /// Salon panelindeki zemin ve duvar renkleri. Kulübünkiler 2., kumarhaneninkiler 3. mekânla gelir; eski modlar yalnız kendi renklerini görür.
        public static string[] FloorChoices => FloorIds.Select(i => Mats.FloorNames[i]).ToArray();
        /// Bu mekânda satılan zeminlerin Mats.FloorNames sırası. Kumarhane halısı (11) yalnız 3. mekânda, desenli halılar (12 ve sonrası) 2. ve 3. mekânda.
        public static IEnumerable<int> FloorIds => Enumerable.Range(0, Mats.FloorNames.Length).Where(i => i < 8 || Looks >= 3 || Looks == 2 && i != 11);
        public static Pal[] WallChoices => Looks >= 3 ? Palette.RoomWalls : Looks == 2 ? Palette.RoomWalls[..11] : Palette.Walls;
        static int Looks => HouseEdge ? G.Venue?.tier ?? 0 : 0;

        // ---------- para ve dükkân ----------
        public static float Cash => HouseEdge ? G.Cash : Story.I ? Story.I.Cash : 0;
        public static bool Afford(ItemData old, ItemData now)
        {
            if (!HouseEdge) return !Story.I || Story.I.Afford(old, now); float cost = Economy.Worth(now) - (old == null ? 0 : Economy.Worth(old)); return cost <= 0 || cost <= Cash;
        }
        public static bool InShop(ItemDef d) => HouseEdge ? G.TierOf(d) > 0 : Economy.InShop(d);
        public static bool Locked(ItemDef d) => HouseEdge ? G.TierOf(d) > (G.Venue?.tier ?? 1) || ItemShop.ConditionLocked(d) : Economy.Locked(d);
        /// Kilitli kartın üstündeki kısa yazı ve tıklayınca çıkan cümle.
        public static string LockLabel(ItemDef d) => HouseEdge ? ItemShop.UnlockText(d) ?? "Venue " + G.TierOf(d) : Economy.Chapter(d) + ". bölüm";
        public static string LockReason(ItemDef d) => HouseEdge ? ItemShop.UnlockText(d) ?? $"Opens at venue {G.TierOf(d)}" : Economy.Chapter(d) + ". bölümde açılır";
        public static bool ShowsLocked => HouseEdge || Story.Rise;

        // ---------- müşteriler ----------
        /// Şu an salonda olması gereken müşteri sayısı. free: Serbest Mod'da oyuncunun seçtiği sayı.
        public static int GuestTarget(int free) => HouseEdge ? InNight ? G.Guests() ?? 0 : 0 : Story.On ? Story.I.GuestTarget : free;
        public static float GuestBet()
        {
            if (HouseEdge) return Mathf.Round(Random.Range(3, 10) * 5 * (.8f + G.Get(Stat.Trust) / 250));
            return Story.Rise ? Mathf.Round(Random.Range(3, 9) * 5 * (.75f + Story.I.d.trust / 170)) : Mathf.Round(Random.Range(3, 10) * 5 * (Story.On ? .8f + Story.I.d.trust / 250 : 1));
        }
        /// House Edge'de elleri hesap motoru oynatır (NightSim), salondaki insan yalnız gösterir.
        public static void Bet(Agent a, PlacedItem item) { if (!HouseEdge) Story.I.Bet(a, item); }

        // ---------- kayıt ----------
        /// Eski modların dosyaları oyunun eski adındaki klasörde durur. Oyunun adı değişti, dosyaların yeri değişmedi.
        public static string OldSave(string file) { var dir = Path.Combine(Path.GetDirectoryName(Application.persistentDataPath), "Casino Salonu"); Directory.CreateDirectory(dir); return Path.Combine(dir, file); }
    }
}
