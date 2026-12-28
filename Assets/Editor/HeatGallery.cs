using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// "Close early" düğmesi ve kumarhanede üç gecelik ısı (#432). Resimler Builds/heat_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class HeatGallery
    {
        [MenuItem("Casino/Isı Galerisi")]
        public static void Run() => PlayGallery.Run("ISI", Walk);

        const int Quiet = 40;
        static Game G => Game.I;
        static World W => World.I;
        static VisualElement Button => Root.Q(className: "early-btn");
        static string Sub => Button?.Q<Label>(className: "rig-state")?.text;

        static bool Visible(VisualElement e)
        {
            for (var x = e; x != null; x = x.parent) if (x.resolvedStyle.display == DisplayStyle.None) return false;
            return e != null;
        }
        static void Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            d.x = x; d.z = z;
            W.ClampToRoom(d);
            if (!W.CanPlace(d, out var why)) { Problems.Add($"{type} ({x}, {z}) konamadı: {why}"); return; }
            W.Add(d);
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            G.Set(Stat.Cash, 9000, "Test");
            Put("hilo", -1.6f, 1.2f);
            var staff = G.Find<Staff>();
            staff.Assign(staff.All[0], World.I.data.items.First(i => i.type == "hilo").id);
            yield return Quiet;
            Check(!Visible(Button), "düğme gündüz görünüyor");
            Check(G.OpenNight(), "ilk gece açılmadı: " + G.WhyClosed());
            yield return Quiet;
            Check(!Visible(Button), "düğme ilk gecede görünüyor");
            Shot("heat_first_night");
            G.SkipNight();
            G.NextDay();
            yield return Quiet;
            Check(G.OpenNight(), "ikinci gece açılmadı: " + G.WhyClosed());
            yield return Quiet;
            Check(Visible(Button) && Sub == EarlyClose.ShortText, $"ikinci gecede düğme yok ya da yazısı yanlış: {Sub}");
            Shot("heat_button");
            Check(HoverStep.On(Button), "kapatma düğmesine fare değmedi");
            yield return 8;
            Check(TycoonHud.I.ShownTip == EarlyClose.CalmText(G.Venue.tier), $"kapatma ipucu: {TycoonHud.I.ShownTip}");
            Shot("heat_button_tip"); yield return 2;
            HoverStep.Off(); yield return 4;
            Check(TycoonHud.I.ShownTip == null, "kapatma ipucu kalkmadı");

            G.SkipNight();
            G.NextDay();
            G.OpenMap();
            yield return 5;
            G.Set(Stat.Cash, 90000, "Test");
            G.MoveIn(VenueDefs.Of(3).Make(), 6000);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            yield return Quiet;

            foreach (bool early in new[] { false, true })
            {
                G.Set(Stat.Heat, 50, "Test");
                string nights = "";
                for (int i = 0; i < 3; i++)
                {
                    G.Set(Stat.Cash, 60000, "Test");
                    if (early) G.Find<EarlyClose>().SkipHalf(); else G.SkipNight();
                    Check(G.Phase == Phase.Report, $"gece bitmedi: {G.Phase}");
                    var lines = string.Join(", ", G.Report.lines.Where(l => l.stat == Stat.Heat && !l.day).Select(l => $"{l.why} {l.amount:+0.0;-0.0}"));
                    nights += $"\nISI   gece {i + 1}: ısı {G.Get(Stat.Heat):0.0}, kâr ${G.Report.Profit} ({lines})";
                    if (early && i == 0) { yield return Quiet; Shot("heat_report"); }
                    G.NextDay();
                    yield return 5;
                }
                Debug.Log($"ISI {(early ? "ERKEN" : "TAM")} gizlilik {G.Value(Mod.Privacy)}, üç gecede 50 → {G.Get(Stat.Heat):0.0}{nights}");
                if (early) Check(G.Get(Stat.Heat) < 46, $"üç erken gecede ısı yeterince düşmedi: {G.Get(Stat.Heat)}");
            }

            // düğmenin kendisi: ilk tık sorar, ikincisi kapatır
            Check(G.OpenNight(), "kumarhane açılmadı: " + G.WhyClosed());
            while (G.Clock < 6 && G.Phase == Phase.Night) yield return 1;
            Click(Button);
            yield return 5;
            Check(G.Phase == Phase.Night && Sub == "Click again to close", $"ilk tık sormadı: {G.Phase}, {Sub}");
            Shot("heat_ask");
            Click(Button);
            yield return 5;
            Check(G.Phase == Phase.Closing && G.ClosedEarly && !Visible(Button), $"ikinci tık kapatmadı: {G.Phase}");
            Shot("heat_closing");
        }
    }
}
