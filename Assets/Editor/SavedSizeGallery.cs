using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Dolu kulüp ve kumarhane kaydedilip sürdürülünce her eşya aynı yerde ve aynı boydadır (#728). Resimler Builds/size_*.png.
    public static class SavedSizeGallery
    {
        [MenuItem("Casino/Kayıtta Eşya Boyu Galerisi")]
        public static void Run() => PlayGallery.Run("KAYITBOY", Walk);

        static string[] Items() => World.I.data.items.OrderBy(d => d.id)
            .Select(d => $"{d.type}#{d.id} {d.len:0.##}x{d.wid:0.##} s{d.scale:0.##} ({d.x:0.##},{d.z:0.##}) {d.rot:0}° {d.seats}").ToArray();

        static IEnumerator Walk()
        {
            yield return 10;
            foreach (int tier in new[] { 2, 3 })
            {
                GameRunner.I.StartNewSlot(1, Level.Harbor); yield return 10;
                Check(Game.I.Find<Moving>().Jump(tier) == null, "taşınmadı"); yield return 20;
                IntroStage.I.End(); Game.I.Find<FirstNight>().EndTour(); yield return 10;
                int left = tier == 2 ? ClubVenue.Furnish(Game.I) : CasinoVenue.Furnish(Game.I); yield return 20;
                Check(left == 0, left + " eşya sığmadı");
                var was = Items(); int cash = Game.I.Cash;
                Shot($"size_{tier}_before");
                for (int i = 1; i <= 2; i++)
                {
                    GameRunner.I.ToMenu(); yield return 10;
                    GameRunner.I.Continue(); yield return 30;
                    var now = Items();
                    var gone = was.Except(now).Take(4).ToArray();
                    Check(gone.Length == 0 && now.Length == was.Length, $"{tier}. mekân, {i}. açılış: {was.Length} eşyadan {now.Length}; değişen: {string.Join(" | ", gone)}");
                    Check(Game.I.Cash == cash, $"{tier}. mekân, {i}. açılış: kasa {cash} iken {Game.I.Cash}");
                }
                Shot($"size_{tier}_after");
                GameRunner.I.ToMenu(); yield return 10;
            }
        }
    }
}
