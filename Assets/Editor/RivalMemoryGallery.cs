using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Rakip hatırlar (#840): üç tavır, "Prove it", giden krupiye kartta, gazetede ve rakibin salonunda. Resimler Builds/memory_*.png.
    public static class RivalMemoryGallery
    {
        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        static Rivals Rivals => G.Find<Rivals>();
        static VisualElement Card => Root.Q(className: "ev-card");
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part));
        static void Drop() { Events.Data.waiting.Clear(); RivalGallery.Clear(); RivalGallery.Close(); }

        [MenuItem("Casino/Rakip Hatırlar Galerisi")]
        public static void Run() => PlayGallery.Run("HATIRA", Walk);

        static IEnumerator Walk()
        {
            KeepCard = CheckText = true;
            GameRunner.I.StartNew(); yield return 5;
            foreach (int tier in new[] { 2, 3 })
            {
                Drop();
                Check(G.Find<Moving>().Jump(tier) == null, "mekâna geçilemedi"); yield return 3;
                IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
                if (tier == 2) ClubVenue.Furnish(G); else CasinoVenue.Furnish(G);
                G.Core.night = tier * 10; G.Venue.opened = 5; G.Set(Stat.Cash, 20000, "Test"); Size(1280, 720); yield return 200;
                var home = VenueDefs.Of(tier).district;
                var staff = G.Find<Staff>();
                var dealer = staff.ForceHire(Role.Dealer); dealer.hired = 1; string name = dealer.name;

                foreach (var f in new[] { Feeling.Cold, Feeling.Friendly, Feeling.Hostile })
                {
                    if (f == Feeling.Hostile) staff.Fire(dealer); // son kartta adı da geçer: en uzun hali
                    Drop(); Rivals.Of(home).feeling = (int)f;
                    Check(Events.Try("8.2") == null, "8.2 açılmadı"); yield return 90;
                    Check(Says("Prove it"), "Prove it yok");
                    if (f == Feeling.Hostile) Check(Says(name), "kartta krupiyenin adı yok");
                    foreach (var size in new[] { TextSize.Normal, TextSize.Large })
                    {
                        Settings.Text = size; yield return 30;
                        Shot($"memory_{tier}_{f}_{size}"); RivalGallery.Fits(Card, $"{tier} {f} {size}"); yield return 3;
                    }
                    Settings.Text = TextSize.Normal; yield return 5;
                }
                Click(RivalGallery.Choice("Prove it")); yield return 60;
                Check(Events.Card?.result != null, "sonuç yazısı yok"); Shot($"memory_{tier}_proved"); yield return 3;
                Drop(); yield return 5;

                Drop(); Check(Events.Try("8.4") == null, "8.4 açılmadı"); yield return 60; RivalGallery.Fits(Card, "8.4"); Shot($"memory_{tier}_bet"); yield return 3; Drop(); yield return 5;

                Click(MenuButton("Ranking")); yield return 40;
                Click(Root.Query(className: "rank-hall").ToList().Find(b => b.Q<Label>().text == Tycoon.Rivals.Name(home))); yield return 60;
                Check(Says(name + " deals here now."), "salonda krupiyenin adı yok"); Shot($"memory_{tier}_hall"); yield return 3;
                System.IO.File.WriteAllBytes($"Builds/memory_{tier}_hall_full.png", RivalHall.Picture(home, Rivals.Of(home).guests, Rivals.DealersAt(home)).EncodeToPNG());
                Drop(); yield return 5;

                KeepStory = true; G.SkipNight(); yield return 5;
                var press = G.Find<Press>(); press.Data.heard.RemoveAll(h => h.key != NewsTexts.Dealer); press.Data.printed.Clear();
                if (G.Phase == Phase.Report) G.NextDay(); yield return 240;
                Check(Says(name), "gazetede krupiyenin adı yok"); Shot($"memory_{tier}_paper"); yield return 3;
                KeepStory = false; yield return 10;
            }
        }
    }
}
