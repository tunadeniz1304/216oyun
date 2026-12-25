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
    /// Parlayan göstergelerin ve kapalı reklam düğmesinin kontrastını resmin piksellerinden ölçer, bildirimin açık pencerenin önünde kaldığına,
    /// dolu kumarhane gecesinde balonların ve gelir yazılarının birbirine ve bildirime binmediğine bakar (#637).
    /// Resimler Builds/toast_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class HudToastGallery
    {
        [MenuItem("Casino/Bildirim ve Gösterge Galerisi")]
        public static void Run() => PlayGallery.Run("BILDIRIM", Walk);

        const float Least = 4.5f;
        static readonly (int w, int h)[] Sizes = { (1600, 900), (1280, 720) };
        static Game G => Game.I;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Click(Root.Q(className: "map-buy")); yield return 3;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            yield return 200;

            // ---------- parlayan göstergeler ----------
            foreach (var (w, h) in Sizes)
            {
                Size(w, h); yield return 25;
                foreach (var good in new[] { true, false })
                {
                    G.Set(Stat.Trust, good ? 20 : 30, "Test"); yield return 90;
                    int by = good ? 5 : -5;
                    float until = Time.unscaledTime + .6f;
                    G.Add(Stat.Cash, by * 10, "Test"); G.Add(Stat.Reputation, by, "Test"); G.Add(Stat.Satisfaction, by, "Test"); G.Add(Stat.Heat, -by, "Test"); G.Add(Stat.Trust, by, "Test");
                    while (Time.unscaledTime < until) yield return 1; // renk yerine otursun
                    string name = (good ? "flash_good_" : "flash_bad_") + w, cls = good ? "flash-good" : "flash-bad";
                    var lit = Root.Query(className: cls).ToList();
                    Check(lit.Count >= 4, $"{name}: yalnız {lit.Count} gösterge parlıyor");
                    Read(name, w, lit.SelectMany(e => e.Query<Label>().ToList()));
                    until = Time.unscaledTime + 1.5f; while (Time.unscaledTime < until) yield return 1;
                }
                Read("flash_none_" + w, w, Root.Query(className: "he-stat").ToList().SelectMany(e => e.Query<Label>().ToList()));
            }

            // ---------- kapalı reklam düğmesi ----------
            var hilo = Catalog.Get("hilo").NewData(); (hilo.x, hilo.z) = (-1.6f, 1.2f); World.I.ClampToRoom(hilo); World.I.Add(hilo); yield return 5;
            var first = G.Find<Staff>(); first.Assign(first.All[0], World.I.data.items.Last(i => i.type == "hilo").id);
            G.SkipNight(); yield return 20; G.NextDay(); yield return 10; // Ranking ilk geceden sonra açılır
            G.Set(Stat.Cash, 0, "Test"); yield return 200; // parası yetmeyenin düğmesi kapalıdır
            Click(MenuButton("Ranking")); yield return 5;
            foreach (var (w, h) in Sizes)
            {
                Size(w, h); yield return 25;
                var off = Root.Query(className: "rank-next").ToList().Where(b => b.ClassListContains("off")).ToList();
                Check(off.Count == 1, "kapalı reklam düğmesi yok");
                Read("ranking_" + w, w, off.SelectMany(b => b.Query<Label>().ToList()));
            }
            Click(MenuButton("Ranking")); yield return 5;

            // ---------- kumarhane: pencere açıkken bildirim ----------
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 5;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            G.Set(Stat.Cash, 200000, "Test");
            G.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Electricity));
            G.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water));
            G.Find<Rooms>().OpenAll(); yield return 5;
            CasinoVenue.Furnish(G);
            var staff = G.Find<Staff>();
            foreach (var t in G.Venue.hall.items.Where(Staff.NeedsDealer).ToList()) if (staff.DealerOf(t.id) == null) staff.Assign(staff.ForceHire(Role.Dealer), t.id);
            yield return 200;
            foreach (var (w, h) in Sizes)
            {
                Size(w, h); yield return 25;
                foreach (var menu in new[] { "Staff", "Venue" })
                {
                    Click(MenuButton(menu)); yield return 10;
                    Hud.I.Toast("$2,550 short"); yield return 40;
                    var box = Root.Q(className: "toast-in");
                    Check(Order(box) > Order(Root.Q("window")), $"{menu} {w}: bildirim pencerenin arkasında");
                    Check(box.worldBound.Overlaps(Root.Q(className: "he-window").worldBound), $"{menu} {w}: pencere bildirime değmiyor, ölçü boşa");
                    Read($"over_{menu}_{w}", w, new[] { (Label)box });
                    Click(MenuButton(menu)); yield return 200;
                }
            }

            // ---------- dolu gece ----------
            G.Set(Stat.Reputation, 90, "Test");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            while (G.Clock < 25 && G.Phase == Phase.Night) yield return 1;
            Hud.I.SetSpeed(1);
            foreach (var (w, h) in Sizes)
            {
                Size(w, h);
                foreach (bool near in new[] { false, true })
                {
                    if (near) { var ahead = IsoCamera.I.cam.transform.forward; ahead.y = 0; IsoCamera.I.target = ahead.normalized * -4.5f; IsoCamera.I.size = 6; } else IsoCamera.I.Frame();
                    yield return 60;
                    for (var e = Night($"night_{(near ? "near" : "whole")}_{w}"); e.MoveNext();) yield return e.Current;
                }
            }
        }

        /// Bildirim sürekli yenilenir, balonlar çoğaltılır: gerçek gecenin en kalabalık anı. Her karede yerler ölçülür.
        static IEnumerator Night(string name)
        {
            int pinned = 0, texts = 0, toasts = 0, high = 0, twoPins = 0, onToast = 0, twoTexts = 0, textOnPin = 0, most = -1;
            for (int i = 0; i < 300 && G.Phase == Phase.Night; i++)
            {
                if (i % 150 == 0) Hud.I.Toast(i % 300 == 0 ? "A whale walks in." : "The whale leaves happy.", true);
                if (i % 25 == 0 && Crowd.I.all.Where(a => a && a.role == Role.Guest).ToList() is { Count: > 0 } who) StoryUI.I.Bubble(who[i / 25 * 7 % who.Count].transform, 1.62f, i % 50 == 0 ? Ico.Glass : Ico.Coin, 3);
                float bar = Root.Q(className: "he-stat").parent.worldBound.yMax;
                var toast = Hud.I.ToastBox; bool shown = Root.Q(className: "toast").resolvedStyle.opacity > .3f;
                var gains = Root.Query(className: "gain").ToList().Where(e => e.layout.width > 0 && e.worldBound.yMax > 0 && e.resolvedStyle.opacity > .3f).Select(e => e.worldBound).ToList();
                var pins = Root.Query(className: "bubble-in").ToList().Where(e => e.layout.width > 0 && e.parent.worldBound.y > 0).Select(e => e.worldBound).ToList();
                pinned += pins.Count; texts += gains.Count; if (shown) toasts++;
                int now = gains.Concat(pins).Count(r => r.yMin < bar), pairs = Pairs(pins), rows = Pairs(gains), hit = shown ? gains.Concat(pins).Count(r => Deep(r, toast)) : 0;
                high += now; twoPins += pairs; twoTexts += rows; onToast += hit; textOnPin += gains.Count(g => pins.Any(p => Deep(g, p)));
                int full = shown ? pins.Count + gains.Count + 100 * (now + pairs + rows + hit) : 0;
                if (full > most) { most = full; Shot("toast_" + name); }
                yield return 1;
            }
            Debug.Log($"BILDIRIM OLCU {name}: balon {pinned}, yazı {texts}, bildirimli kare {toasts}; çubuğa taşan {high}, balon balonda {twoPins}, yazı yazıda {twoTexts}, bildirimde {onToast}, yazı balonda {textOnPin}");
            Check(pinned > 0 && texts > 0 && toasts > 0, name + ": ölçülecek işaret çıkmadı");
            Check(high == 0, $"{name}: {high} kez üst çubuğa taştı");
            Check(twoPins == 0, $"{name}: {twoPins} kez iki balon üst üste");
            Check(twoTexts == 0, $"{name}: {twoTexts} kez iki gelir yazısı üst üste");
            Check(onToast == 0, $"{name}: {onToast} kez bildirimin üstüne bindi");
        }
        static int Pairs(List<Rect> all) { int n = 0; for (int a = 0; a < all.Count; a++) for (int b = 0; b < a; b++) if (Deep(all[a], all[b])) n++; return n; }
        /// Bir pikselden derin çakışma.
        static bool Deep(Rect a, Rect b) => Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > 1 && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > 1;

        /// Öğenin çizim sırası: büyük olan öndedir.
        static int Order(VisualElement e) => Root.Query<VisualElement>().ToList().IndexOf(e);

        static void Read(string name, int w, IEnumerable<Label> labels)
        {
            Shot("toast_" + name);
            var shot = new Texture2D(2, 2); shot.LoadImage(System.IO.File.ReadAllBytes($"Builds/toast_{name}.png"));
            float scale = w / Root.worldBound.width;
            foreach (var l in labels.Where(l => l.worldBound.width > 1 && !string.IsNullOrWhiteSpace(l.text)))
            {
                float c = TopBarGallery.Pixels(shot, l.contentRect, l, scale);
                Debug.Log($"BILDIRIM OLCU {name} '{l.text}' {c:0.00}");
                Check(c >= Least, $"{name}: '{l.text}' kontrastı {c:0.00}");
            }
            Object.DestroyImmediate(shot);
        }
    }
}
