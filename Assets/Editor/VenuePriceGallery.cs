using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kulüpte ve kumarhanede aynı üç ekran (#685): dükkânın masaları, tadilatın ve odaların puanı. Resimleri Builds/price_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class VenuePriceGallery
    {
        [MenuItem("Casino/Mekân Fiyatları Galerisi")]
        public static void Run() => PlayGallery.Run("FIYAT", Walk);

        static Game G => Game.I;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            foreach (int tier in new[] { 2, 3 })
            {
                Check(G.Find<Moving>().Jump(tier) == null, tier + ". mekâna geçilemedi");
                IntroStage.I.End();
                G.Set(Stat.Cash, 90000, "Test");
                G.Find<FirstNight>().Again(false);
                G.Find<FirstNight>().EndTour();
                Size(1280, 720);
                yield return 30;
                foreach (var type in new[] { "hilo", "barbut", "fortune", "roulette" })
                {
                    string price = Lang.Money(ItemStats.Price(Catalog.Get(type).NewData(), tier));
                    var card = Root.Query(className: "card").ToList().Find(c => (string)c.userData == type);
                    Check(card != null && card.Query<Label>().ToList().Any(l => l.text == price), $"{tier}. mekânda {type} kartında {price} yazmıyor");
                }
                PlayGallery.Shot($"price_{tier}_shop");
                yield return 3;

                Click(MenuButton("Venue"));
                yield return 20;
                var gains = Root.Query<Label>(className: "vs-gain").ToList().Select(l => l.text).ToList();
                Check(gains.Contains($"Comfort +{5 * tier}") && gains.Contains($"Appeal +{4 * tier}") && gains.Contains($"Appeal +{3 * tier}"), tier + ". mekânda tadilat puanı yanlış");
                PlayGallery.Shot($"price_{tier}_venue");
                yield return 3;

                Click(MenuButton("Rooms"));
                yield return 20;
                var toilet = Root.Query(className: "rooms-card").ToList().Single(c => c.Q<Label>(className: "rooms-name").text == Rooms.Def(RoomKind.Toilet).name);
                Check(toilet.Q<Label>(className: "rooms-about").text.Contains($"Comfort\u00A0+{4 * tier}"), tier + ". mekânda tuvaletin puanı yanlış");
                PlayGallery.Shot($"price_{tier}_rooms");
                yield return 3;
                TycoonHud.I.CloseWindow();
            }
        }
    }
}
