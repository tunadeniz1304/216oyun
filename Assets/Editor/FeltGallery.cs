using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Masa panelinde hissedilen pay, balina sınırı ve sevenler satırı (#641): salondaki ve VIP odadaki masa, gece kartı.
    /// Resimler Builds/felt_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class FeltGallery
    {
        [MenuItem("Casino/Hissedilen Pay Galerisi")]
        public static void Run() => PlayGallery.Run("HISSEDILEN", Walk);

        static Game G => Game.I;
        static void Shot(string name) => PlayGallery.Shot("felt_" + name);
        static ItemData Table(string type, bool vip) => World.I.data.items.FirstOrDefault(i => i.type == type && VipRoom.Holds(i) == vip);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Click(Root.Q(className: "map-buy")); yield return 3;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 5;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            G.Set(Stat.Cash, 200000, "Test"); G.Find<Rooms>().OpenAll(); yield return 5;
            CasinoVenue.Furnish(G); yield return 5;
            G.SkipNight(); yield return 20; G.NextDay(); yield return 200;

            foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
            {
                Size(w, h); yield return 10;
                foreach (var (type, vip, rule, want) in new[]
                {
                    ("blackjack", false, 1, "House keeps 2%, guests feel 7%. Too much for tourists."),
                    ("poker", false, 0, "House keeps 3%. Everyone is fine with this."),
                    ("poker", false, 1, "House keeps 5%, guests feel 6.6%. Too much for tourists."),
                    ("roulette", false, 1, "House keeps 5.3%, guests feel 8.3%. Too much for tourists."),
                    ("blackjack", true, 1, "House keeps 2%, guests feel 7%. Too much for whales."),
                })
                {
                    string name = $"{type}{(vip ? "_vip" : "")}_{rule}_{w}"; var d = Table(type, vip); Check(d != null, name + ": masa yok"); if (d == null) continue;
                    BuildController.I.Select(null); BuildController.I.Select(World.I.items[d.id]); yield return 70;
                    Click(Root.Query(className: "edge-rule").ToList()[rule]); yield return 20;
                    var box = Root.Q(className: "edge"); var said = box.Query<Label>(className: "edge-say").ToList();
                    Check(said.Any(l => ItemCard.Full(l) == want), $"{name}: '{string.Join(" | ", said.Select(l => l.text))}'");
                    Check(said.Any(l => ItemCard.Full(l).StartsWith("Guests who like this: ")), name + ": sevenler satırı yok");
                    var side = Root.Q(className: "side").worldBound; Debug.Log($"HISSEDILEN OLCU {name}: panel {side.yMin:0}-{side.yMax:0} / ekran {Root.worldBound.yMax:0}"); Check(side.yMax <= Root.worldBound.yMax, name + ": panel taşıyor");
                    foreach (var l in said) { var need = l.MeasureTextSize(l.text, l.contentRect.width + 1, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined); Check(l.worldBound.xMax <= side.xMax && need.y <= l.contentRect.height + 1, $"{name}: '{l.text}' kesiliyor"); }
                    Shot(name);
                }
                BuildController.I.Select(null);
            }

            // ---------- gece kartı ----------
            Size(1280, 720); foreach (var t in G.Venue.hall.items.Where(Staff.NeedsDealer).ToList()) if (G.Find<Staff>().DealerOf(t.id) == null) G.Find<Staff>().Assign(G.Find<Staff>().ForceHire(Role.Dealer), t.id);
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); while (G.Clock < 20 && G.Phase == Phase.Night) yield return 1;
            G.Find<EdgePanel>().Clicked(World.I.items[Table("blackjack", false).id]); yield return 10;
            Check(Root.Q(className: "edge-card")?.Query<Label>().ToList().Any(l => l.text == "Guests feel") == true, "gece kartında hissedilen pay yok");
            Shot("night");
        }
    }
}
