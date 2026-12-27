using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Büyük ikramiye gecesi (#842): duvardaki sayaç, gazete ve ikramiyenin düştüğü an. Resimler Builds/pot_*.png.
    public static class PotGallery
    {
        [MenuItem("Casino/İkramiye Galerisi")]
        public static void Run() => PlayGallery.Run("IKRAMIYE", Walk);

        static Game G => Game.I;
        static GameObject Board => World.I.transform.Find("Jackpot") is { } t ? t.gameObject : null;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            foreach (int tier in new[] { 2, 3 })
            {
                G.Find<Moving>().Jump(tier); yield return 5; IntroStage.I.End();
                G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll();
                if (tier == 2) ClubVenue.Furnish(G); else CasinoVenue.Furnish(G);
                yield return 30;
                var pot = G.Find<BigPot>().Data; pot.amount = tier == 2 ? 4200 : 18000; pot.tonight = false; yield return 10;
                Check(Board, tier + ": tabela yok"); if (!Board) continue;
                foreach (var e in Look(tier + "_day")) yield return e;
            }
            var d = G.Find<BigPot>().Data; d.nights = d.target - 1;
            KeepStory = true; G.SkipNight(); yield return 20; G.NextDay(); yield return 40;
            Check(d.tonight, "sayaç dolmadı"); Check(G.Find<Press>().Data.page?.head == "Tonight it must fall.", "manşet: " + G.Find<Press>().Data.page?.head);
            Shot("pot_paper"); KeepStory = false; yield return 30;
            if (TycoonHud.I.WindowOpen) TycoonHud.I.CloseWindow();
            G.OpenNight(); int amount = d.amount; float until = 60;
            while (d.tonight && G.Clock < until) yield return 1;
            Check(!d.tonight && d.last == G.Night, "ikramiye düşmedi"); yield return 20; Shot("pot_fell"); yield return 2;
        }

        static IEnumerable Look(string name)
        {
            Root.style.display = UnityEngine.UIElements.DisplayStyle.None;
            var at = Board.transform.position; var f = IsoCamera.I.cam.transform.forward; at -= f * (at.y / f.y);
            foreach (var (size, tag) in new[] { (9f, ""), (3f, "_near") }) { IsoCamera.I.target = at; IsoCamera.I.size = size; yield return 60; Shot("pot_" + name + tag); yield return 2; }
            G.Find<BigPot>().Data.tonight = true; yield return 10; Shot("pot_" + name + "_tonight"); yield return 2;
            G.Find<BigPot>().Data.tonight = false; Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
        }
    }
}
