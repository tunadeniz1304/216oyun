using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Konfor sınırı ve çelik kasa (#545): dükkân kartı, eşya paneli ve Venue penceresi, sınırdan önce ve sonra.
    /// Resimler Builds/comfort_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class ComfortGallery
    {
        [MenuItem("Casino/Konfor Galerisi")]
        public static void Run() => PlayGallery.Run("KONFOR", Walk);

        const int Quiet = 30;
        static Game G => Game.I;
        static World W => World.I;
        static BuildController B => BuildController.I;
        static void Shot(string name) => PlayGallery.Shot("comfort_" + name);
        static bool Written(string text) => Root.Query<Label>().ToList().Any(l => l.text == text);

        static IEnumerator Walk()
        {
            CheckText = true;
            GameRunner.I.StartNew();
            yield return 5;
            G.Core.seed = 7;
            Click(Root.Q(className: "map-buy"));
            yield return 3;
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 90000, "Test");
            yield return Quiet;

            // ---------- çelik kasa ----------
            Click(Root.Query(className: "tab").ToList().Find(t => t is Label { text: "Bar and cashier" }));
            yield return Quiet;
            Check(Written("Robbery loss −50%"), "dükkân kartında kasanın işi yazmıyor");
            Shot("shop_safe");
            for (var e = Offer("safe"); e.MoveNext();) yield return e.Current;

            // ---------- konfor ----------
            for (var e = Venue("venue_before"); e.MoveNext();) yield return e.Current;
            Click(Root.Query(className: "tab").ToList().Find(t => t is Label { text: "Seating" }));
            yield return Quiet;
            Shot("shop_seating");
            for (var e = Offer("armchair"); e.MoveNext();) yield return e.Current;
            Check(!Written("Comfort is at its limit of 48. More adds nothing."), "sınırdan önce uyarı yazdı");

            var shop = G.Find<ItemShop>();
            for (int i = 0; i < 30 && G.Value(Mod.Comfort) < 48; i++) { shop.Gift(Catalog.Get(i % 2 == 0 ? "armchair" : "aircon")); yield return 2; }
            Check(G.Value(Mod.Comfort) >= 48, "konfor sınıra ulaşmadı: " + G.Value(Mod.Comfort));
            B.Cancel();
            B.Select(null);
            for (var e = Offer("stool"); e.MoveNext();) yield return e.Current;
            Shot("offer_stool_full");
            for (var e = Venue("venue_full"); e.MoveNext();) yield return e.Current;
        }

        /// Alınmadan önceki panel.
        static IEnumerator Offer(string type)
        {
            B.BeginPlace(Catalog.Get(type));
            yield return Quiet;
            if (type == "stool") Check(Written("Comfort is at its limit of 48. More adds nothing."), "sınırda uyarı yok");
            Shot("offer_" + type);
            if (type != "stool") B.Cancel();
        }

        static IEnumerator Venue(string name)
        {
            B.Cancel();
            B.Select(null);
            Click(MenuButton("Venue"));
            yield return Quiet;
            Check(Root.Query<Label>(className: "vs-total").ToList().Any(l => l.text.EndsWith("/ 48")), name + ": sınır yazmıyor");
            Shot(name);
            Click(MenuButton("Venue"));
            yield return Quiet;
        }
    }
}
