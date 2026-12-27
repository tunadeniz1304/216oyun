using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Yeni arayüzün parçaları oyunun içinde, dört ekran boyunda ve büyük yazıda (#817). Üç mekânın kenarı alt alta.
    /// Resimler Builds/uikit_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class UiKitGallery
    {
        [MenuItem("Casino/Arayüz Parçaları Galerisi")]
        public static void Run() => PlayGallery.Run("PARCA", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 10;
            Click(Root.Q(className: "map-buy")); yield return 2;
            IntroStage.I.End(); Game.I.Find<FirstNight>().Again(false); yield return 40;
            Shot("uikit_hud"); // eski arayüz değişmedi
            foreach (var (w, h) in new[] { (1280, 720), (1600, 900), (1920, 1080), (1440, 1080), (3840, 2160) })
                foreach (var text in new[] { TextSize.Normal, TextSize.Large })
                {
                    if (text == TextSize.Large && w is 1600 or 3840) continue;
                    Size(w, h); Settings.Text = text; TycoonHud.I.CloseWindow(); TycoonHud.I.Sheet("UiKit", UiKit.Fill); yield return 30;
                    Look($"{w}x{h}_{text}"); Shot($"uikit_{w}x{h}_{text}");
                }
            var close = Root.Q(className: "kit-show-close"); Click(close); yield return 10;
            Check(Root.Q(className: "kit-show") == null, "Close sayfayı kapatmadı");
        }

        static void Look(string name)
        {
            var show = Root.Q(className: "kit-show");
            Check(show != null, name + ": sayfa açılmadı"); if (show == null) return;
            var all = Root.Query().Where(e => e.GetClasses().Any(c => c is "kit-capsule" or "kit-tray" or "kit-card" or "kit-button" or "kit-chip")).ToList();
            Check(all.Count > 30, $"{name}: yalnız {all.Count} parça var");
            foreach (var e in all)
            {
                string who = $"{name}: {string.Join(".", e.GetClasses())}";
                var s = e.resolvedStyle.backgroundImage.sprite;
                if (s == null) { Problems.Add(who + " görselsiz"); continue; }
                bool chip = e.ClassListContains("kit-chip");
                if (e != show && !show.worldBound.Contains(e.worldBound.center)) Problems.Add(who + " tepsinin dışında");
                if (!chip && (e.worldBound.width < s.border.x || e.resolvedStyle.unitySliceLeft < 0)) Problems.Add(who + " köşesi sığmıyor");
                foreach (var l in e.Children().OfType<Label>()) if (l.worldBound.width > e.worldBound.width - 4 || l.worldBound.height > e.worldBound.height) Problems.Add($"{who} yazısı taşıyor: {l.text}");
            }
            var edges = Root.Query(className: "kit-capsule").ToList().Where(e => !e.ClassListContains("kit-on")).Select(e => e.resolvedStyle.unityBackgroundImageTintColor).Distinct().ToList();
            Check(edges.Count == 3, $"{name}: üç mekân yerine {edges.Count} kenar rengi");
            var r = show.worldBound; var all_ = Root.worldBound;
            Check(r.xMin >= all_.xMin && r.xMax <= all_.xMax && r.yMin >= all_.yMin && r.yMax <= all_.yMax, $"{name}: sayfa ekrana sığmıyor {r}");
        }
    }
}
