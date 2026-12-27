using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Rakip patronların ziyareti (#833): üç mekânda masada, tıklanınca adı, ertesi sabahın gazetesi. Resimler Builds/boss_*.png.
    public static class RivalVisitGallery
    {
        static Game G => Game.I;
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part));

        [MenuItem("Casino/Rakip Patron Ziyareti Galerisi")]
        public static void Run() => PlayGallery.Run("PATRON", Walk);

        static IEnumerator Walk()
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                KeepStory = false; GameRunner.I.StartNew(); yield return 5;
                if (tier == 1) { G.MoveIn(VenueDefs.Of(1).Make(), 1500); World.I.Add(Catalog.Get("hilo").NewData()); }
                else Check(G.Find<Moving>().Jump(tier) == null, "mekâna geçilemedi: " + tier);
                yield return 3; IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
                if (tier == 2) ClubVenue.Furnish(G); else if (tier == 3) CasinoVenue.Furnish(G);
                G.Core.night = 12; G.Venue.opened = 5; G.Set(Stat.Cash, 20000, "Test"); G.Set(Stat.Reputation, 60, "Test"); G.Find<Staff>().FillTables(); Size(1280, 720); yield return 10;
                if (tier == 3) Settings.Text = TextSize.Large; // son mekânda büyük yazı
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 5;
                Check(G.Find<Rivals>().CallBoss(), "patron gelmedi"); yield return 5;
                var guests = G.Find<Guests>(); var boss = Crowd.I.all.FirstOrDefault(a => guests.BossName(a) != null);
                Check(boss, "patron salonda yok"); if (!boss) yield break;
                for (int f = 0; f < 2400 && boss && !boss.Using; f++) yield return 1;
                Check(boss && boss.Using && boss.Seated, tier + ". mekânda patron masaya oturmadı"); if (!boss) yield break;
                yield return 20;
                Check(G.Find<GuestPanel>().Clicked(boss), "patrona tıklanmıyor"); yield return 10;
                Check(Says(guests.BossName(boss)), "adı yazmıyor");
                IsoCamera.I.target = new Vector3(boss.Pos.x, 0, boss.Pos.y); IsoCamera.I.size = 3.2f; yield return 40;
                Shot("boss_" + tier); yield return 3;
                for (int f = 0; f < 4000 && boss && !boss.wantsOut; f++) yield return 1;
                Check(!boss || boss.wantsOut, "patron kalkmadı");
                KeepStory = true; G.SkipNight(); yield return 5; if (G.Phase == Phase.Report) G.NextDay(); yield return 240;
                Check(Says("boss of " + Rivals.Name(G.Find<Rivals>().Visitor.Value)), tier + ". mekânda gazetede patronun cümlesi yok");
                Shot("boss_paper_" + tier); yield return 3;
                KeepStory = false; yield return 10;
            }
        }
    }
}
