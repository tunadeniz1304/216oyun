using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Duvardaki hatıralar: ilk gecenin fotoğrafı ve plaketler (#824). Resimler Builds/memories_*.png.
    public static class MemoriesGallery
    {
        [MenuItem("Casino/Hatıra Galerisi")]
        public static void Run() => PlayGallery.Run("HATIRA", Walk);

        static Game G => Game.I;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            KeepCard = true; Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi"); yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Core.night = 14; G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 80000, "Test");
            ClubVenue.Furnish(G); G.Find<Events>().Data.waiting.Clear(); yield return 30;
            var m = G.Find<Memories>();
            m.SetPhoto(PressPhoto.ToJpgBase64(PressPhoto.Shoot(PressPhoto.BusiestTable(), 3.4f)), 1);
            Check(m.HasPhoto, "fotoğraf çekilmedi"); Check(m.Data.photo.Length < 28000, "fotoğraf büyük: " + m.Data.photo.Length);
            for (int i = 0; i < 120 && !Hung; i++) yield return 1;
            Check(Hung, "kendiliğinden asılmadı"); if (!Hung) yield break;
            yield return 5; foreach (var e in Look("photo")) yield return e;
            m.Remember(Memories.Raid); G.Core.night = 19; m.Remember(Memories.BurstPipe); G.Core.night = 23; m.Remember(Memories.Robbery); yield return 5;
            foreach (var e in Look("three")) yield return e;
            for (int n = 31; n < 36; n++) { G.Core.night = n; m.Remember(Memories.Raid); }
            Check(m.Plaques.Count == 6, "plaket sayısı " + m.Plaques.Count); yield return 5;
            foreach (var e in Look("six")) yield return e;
        }

        static PlacedItem Hung => World.I.items.Values.FirstOrDefault(i => i.data.type == Trophies.Memories);

        static IEnumerable Look(string name)
        {
            var at = Hung.transform.position;
            IsoCamera.I.target = at; IsoCamera.I.size = 6; yield return 60; Shot("memories_" + name); yield return 2;
            IsoCamera.I.target = at; IsoCamera.I.size = 2.2f; yield return 60; Shot("memories_" + name + "_near"); yield return 2;
        }
    }
}
