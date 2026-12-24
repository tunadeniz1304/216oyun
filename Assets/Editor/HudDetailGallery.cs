using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Küçük ekran işleri (#538): ilk gece dükkân notu, ses düğmesi, dolu kumarhanede ekran kenarındaki olay simgeleri.
    /// Resimler Builds/detail_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class HudDetailGallery
    {
        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        static void Shot(string name) => PlayGallery.Shot("detail_" + name);

        [MenuItem("Casino/Küçük Ekran İşleri Galerisi")]
        public static void Run() => PlayGallery.Run("AYRINTI", Walk);

        static IEnumerator Walk()
        {
            // ---------- ilk gece dükkânı ----------
            GameRunner.I.StartNew(); yield return 10;
            Click(Root.Q(className: "map-buy")); yield return 2;
            IntroStage.I.End(); yield return 40;
            var note = Root.Q<Label>(className: "fn-note-text");
            Check(note?.text == FirstNight.LaterItems && note.worldBound.width > 1, "ilk gece notu yok");
            var tabs = Root.Q(className: "drawer").Q(className: "tabs");
            foreach (var t in tabs.Query(className: "tab").ToList())
                Check(t.resolvedStyle.display == DisplayStyle.None || !t.worldBound.Overlaps(note.parent.worldBound), "not sekmenin üstünde");
            Shot("1_first_shop");
            Click(Root.Query(className: "card").ToList().Find(c => (string)c.userData == "roulette")); yield return 5;
            Check(Root.Q<Label>(className: "toast-in").text == "Opens at venue 2", "2. mekân masası yanlış neden söylüyor");

            // ---------- ses ----------
            var (volume, muted) = (Settings.Volume, Settings.Muted);
            Settings.Sound = 10;
            Settings.Muted = true;
            Settings.Step(1);
            Check(Settings.Sound == 10, $"ses eski düzeye dönmedi: {Settings.Sound}");
            Settings.Sound = volume;
            Settings.Muted = muted;

            // ---------- dolu kumarhane ----------
            Check(G.Find<Moving>().Jump(3) == null && G.Venue.tier == 3, "kumarhaneye geçilemedi");
            IntroStage.I.End();
            G.Core.seed = 338;
            G.Set(Stat.Cash, 80000, "Test"); yield return 5;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Find<CityNights>().Data.holiday = G.Night;
            G.Set(Stat.Reputation, 90, "Test");
            Events.Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(1);
            while (G.Clock < 20 && G.Phase == Phase.Night) yield return 1;
            foreach (var id in new[] { "1.1", "1.5", "2.1", "2.2", "2.5", "4.1" }) Debug.Log($"AYRINTI {id}: {Events.Try(id) ?? "geldi"}");
            yield return 5;
            Look("bütün salon"); Shot("2_pins_whole");

            // kamera içeri ve dört yana: simgelerin noktası ekranın dışında kalır
            var middle = IsoCamera.I.target;
            foreach (var (name, by) in new[] { ("down", new Vector3(-6, 0, -6)), ("up", new Vector3(6, 0, 6)), ("left", new Vector3(-6, 0, 6)), ("right", new Vector3(6, 0, -6)) })
            {
                IsoCamera.I.size = 3.5f;
                IsoCamera.I.target = middle + by;
                yield return 40;
                Look(name); Shot("3_pins_" + name);
            }

            // kenardaki simge gerçekten tıklanıyor
            var pin = Pins().FirstOrDefault(p => !p.ClassListContains("busy"));
            if (pin != null)
            {
                Click(pin); yield return 3;
                Check(Events.Lives.Any(l => l.helper) || pin.panel == null, "kenardaki simgeye basılınca olay ele alınmadı");
            }
        }

        static List<VisualElement> Pins() => Root.Query(className: "ev-pin").ToList().Where(p => p.worldBound.width > 1).ToList();

        /// Bütün simgeler üst çubuğun altında, ekranın içinde ve farenin altında mı?
        static void Look(string when)
        {
            var bar = Root.Q(className: "he-stat").parent.worldBound;
            var screen = Root.worldBound;
            var pins = Pins();
            Check(pins.Count > 0, when + ": simge yok");
            foreach (var p in pins)
            {
                var r = p.worldBound;
                Check(r.yMin >= bar.yMax && r.xMin >= screen.xMin && r.xMax <= screen.xMax && r.yMax <= screen.yMax, $"{when}: simge taşıyor {r}");
                var top = Root.panel.Pick(r.center);
                Check(top != null && (p == top || p.Contains(top) || when == "bütün salon" && pins.Any(q => q == top || q.Contains(top))), $"{when}: simgeye basılamıyor, üstünde {top?.GetType().Name} {string.Join(".", top?.GetClasses() ?? new string[0])}");
            }
        }
    }
}
