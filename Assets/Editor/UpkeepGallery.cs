using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Dolu kumarhanede toplu tamir çubuğu açıkken Venue penceresinin üç boyda kesilmediğine, tamir sorularının uyarısına ve
    /// 5.2'nin ipucuna bakar (#638). Resimler Builds/upkeep_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class UpkeepGallery
    {
        [MenuItem("Casino/Bakım Penceresi Galerisi")]
        public static void Run() => PlayGallery.Run("BAKIM", Walk);

        const string Warning = "This cannot be undone";
        static Game G => Game.I;
        static void Shot(string name) => PlayGallery.Shot("upkeep_" + name);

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

            foreach (var works in new[] { false, true })
            {
                if (works) foreach (var r in VenueNumbers.Renovations) G.Find<Renovation>().Buy(r);
                foreach (var (w, h) in new[] { (1920, 1080), (1600, 900), (1280, 720) })
                {
                    Size(w, h); yield return 10;
                    Click(MenuButton("Venue")); yield return 30;
                    string name = $"venue_{(works ? "done" : "open")}_{w}";
                    Shot(name); Look(name);
                    Click(Root.Q(className: "wear-repair-all")); yield return 20;
                    Shot(name + "_ask"); Look(name + "_ask");
                    Check(Root.Q(className: "wear-repair-bar").Query<Label>().ToList().Any(l => l.text == Warning), name + ": uyarı yok");
                    Click(MenuButton("Venue")); yield return 5;
                }
            }

            // ---------- tek eşya: geniş ve dar panel ----------
            foreach (var type in new[] { "slot", "roulette" })
            {
                BuildController.I.Select(null);
                BuildController.I.Select(World.I.items[World.I.data.items.First(i => i.type == type).id]); yield return 70;
                Click(Root.Q(className: "wear-repair")); yield return 15;
                var line = Root.Q(className: "wear-undo"); Check(line != null, type + ": uyarı yok");
                if (line != null) Check(line.worldBound.height > 10 && line.worldBound.xMax <= Root.Q(className: "side").worldBound.xMax, type + ": uyarı sığmıyor");
                Shot("panel_" + type);
            }
            BuildController.I.Select(null);

            // ---------- 5.2 ----------
            G.Find<Staff>().ForceHire(Role.Doorman);
            foreach (var t in G.Venue.hall.items.Where(Staff.NeedsDealer).ToList()) if (G.Find<Staff>().DealerOf(t.id) == null) G.Find<Staff>().Assign(G.Find<Staff>().ForceHire(Role.Dealer), t.id);
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            while (G.Clock < 25 && G.Phase == Phase.Night) yield return 1;
            if (!G.Find<Events>().Lives.Any(l => l.what.Id == "5.2")) Check(G.Find<Events>().Try("5.2") == null, "5.2 başlamadı");
            yield return 5;
            var hint = Root.Query<Label>(className: "ev-hint").ToList().Find(l => l.text.StartsWith("Your doorman knows")); Check(hint != null, "5.2 ipucu kapı görevlisini söylemiyor");
            hint?.AddToClassList("show"); yield return 10;
            Shot("officer");
        }

        /// Penceredeki hiçbir satır ötekinin altında kalmaz ve pencere ekranda biter.
        static void Look(string name)
        {
            var window = Root.Q(className: "he-window"); var box = window.worldBound; var fund = Root.Q(className: "wear-fund").worldBound; var bar = Root.Q(className: "wear-repair-bar").worldBound;
            Check(bar.height > 40, name + ": toplu tamir çubuğu yok");
            Check(box.yMin >= 0 && box.yMax <= Root.worldBound.yMax && bar.yMax <= box.yMax - 10, $"{name}: pencere taşıyor {box}, çubuk {bar}");
            Check(fund.yMax <= bar.yMin + 1, name + ": bakım fonu çubuğun altında");
            var parts = Root.Query(className: "vs-note").ToList().Concat(Root.Query(className: "vs-value").ToList()).Concat(Root.Query(className: "vs-work").ToList()).ToList();
            Check(parts.Count >= 12, name + ": satır eksik");
            foreach (var p in parts) Check(p.worldBound.yMax <= fund.yMin + 1, $"{name}: '{p.Q<Label>()?.text ?? (p as Label)?.text}' bakım fonunun altında kalıyor, {p.worldBound.yMax - fund.yMin:0} px");
            foreach (var l in window.Query<Label>().ToList().Where(l => l.worldBound.width > 1))
            {
                var need = l.MeasureTextSize(l.text, l.contentRect.width + 1, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                Check(need.y <= l.contentRect.height + 1, $"{name}: '{l.text}' kesiliyor");
            }
            Debug.Log($"BAKIM OLCU {name}: pencere {box.width:0}x{box.height:0}, notun altı {parts.Max(p => p.worldBound.yMax):0}, fon {fund.yMin:0}, çubuk altı {bar.yMax:0}");
        }
    }
}
