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
    /// Loans, Rooms ve hedef panelinin kontrastını çekilen resmin piksellerinden ölçer; dolu kulüpte ve kumarhanede gelir yazılarıyla
    /// balonların üst çubuğun altında kaldığına bakar (#590). Resimler Builds/topbar_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class TopBarGallery
    {
        [MenuItem("Casino/Üst Çubuk Galerisi")]
        public static void Run() => PlayGallery.Run("UST CUBUK", Walk);

        const float Least = 4.5f;
        static readonly (int w, int h)[] Sizes = { (1600, 900), (1280, 720) };
        static Game G => Game.I;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Click(Root.Q(className: "map-buy")); yield return 3;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi"); yield return 5;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            yield return 200; // uyarılar kaybolsun

            // ---------- odalar: kapalı, açık, sorulan, alınmış ----------
            G.Set(Stat.Cash, 500, "Test"); Click(MenuButton("Rooms")); yield return 10;
            for (var e = Read("rooms_poor", "rooms-buy"); e.MoveNext();) yield return e.Current;
            G.Set(Stat.Cash, 90000, "Test"); yield return 10;
            for (var e = Read("rooms_open", "rooms-buy"); e.MoveNext();) yield return e.Current;
            Click(Root.Query(className: "rooms-buy").ToList().Find(b => !b.ClassListContains("off"))); yield return 10;
            for (var e = Read("rooms_ask", "ask"); e.MoveNext();) yield return e.Current;
            Click(MenuButton("Rooms")); yield return 5;
            G.Find<Rooms>().OpenAll(); Click(MenuButton("Rooms")); yield return 10;
            for (var e = Read("rooms_mine", "rooms-mine", "rooms-rent"); e.MoveNext();) yield return e.Current;
            Click(MenuButton("Rooms")); yield return 5;

            // ---------- borç: soru ve faizsiz süre ----------
            Click(MenuButton("Loans")); yield return 10;
            VisualElement Shark() => Root.Query(className: "loan-col").ToList().Last().Q(className: "loan-offer");
            Click(Shark()); yield return 10;
            for (var e = Read("loans_sure", "sure"); e.MoveNext();) yield return e.Current;
            Click(Shark()); yield return 10;
            for (var e = Read("loans_free", "loan-free"); e.MoveNext();) yield return e.Current;
            Click(MenuButton("Loans")); yield return 200;

            G.Find<Debt>().Data.score = 100; G.Set(Stat.Cash, 100, "Test"); yield return 10; // ödemeye parası yetmiyor: kapalı düğme
            Click(MenuButton("Loans")); yield return 10;
            for (var e = Read("loans_poor", "loan-offer", "loan-why"); e.MoveNext();) yield return e.Current;
            Click(MenuButton("Loans")); G.Set(Stat.Cash, 90000, "Test"); yield return 10;

            // ---------- hedefler ----------
            if (Hud.I.DrawerOpen) Click(Root.Q(className: "bl").Q(className: "btn"));
            yield return 30;
            for (var e = Read("goals", "done"); e.MoveNext();) yield return e.Current;

            // ---------- gece: kulüp ve kumarhane ----------
            for (var e = Night(2, "club"); e.MoveNext();) yield return e.Current;
            G.SkipNight(); yield return 20; G.NextDay(); yield return 10;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 5;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            for (var e = Night(3, "casino"); e.MoveNext();) yield return e.Current;
        }

        // ---------- gece ----------
        /// Salon dolar; kamera ekranın üst kenarına masa gelecek kadar aşağı bakar. Her karede işaretlerin yeri ölçülür.
        static IEnumerator Night(int tier, string name)
        {
            G.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Electricity));
            G.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water));
            G.Find<Rooms>().OpenAll(); yield return 5;
            if (tier == 2) ClubVenue.Furnish(G); else CasinoVenue.Furnish(G);
            G.Set(Stat.Reputation, 90, "Test"); G.Set(Stat.Cash, 200000, "Test");
            var staff = G.Find<Staff>();
            foreach (var t in G.Venue.hall.items.Where(Staff.NeedsDealer).ToList()) if (staff.DealerOf(t.id) == null) staff.Assign(staff.ForceHire(Role.Dealer), t.id);
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            while (G.Clock < 25 && G.Phase == Phase.Night) yield return 1;

            foreach (var (w, h) in Sizes)
            {
                Size(w, h); var ahead = IsoCamera.I.cam.transform.forward; ahead.y = 0; IsoCamera.I.target = ahead.normalized * -4.5f; IsoCamera.I.size = 6; yield return 60;
                int seen = 0, high = 0, texts = 0, pairs = 0, worst = 0;
                for (int i = 0; i < 900 && G.Phase == Phase.Night; i++)
                {
                    float bar = Root.Q(className: "he-stat").parent.worldBound.yMax;
                    var gains = Root.Query(className: "gain").ToList().Where(e => e.layout.width > 0 && e.worldBound.yMax > 0 && e.resolvedStyle.opacity > .3f).Select(e => e.worldBound).ToList();
                    var pins = Root.Query(className: "bubble-in").ToList().Where(e => e.layout.width > 0 && e.parent.worldBound.y > 0).Select(e => e.worldBound).ToList();
                    seen += pins.Count; texts += gains.Count;
                    int now = gains.Concat(pins).Count(r => r.yMin < bar), on = 0;
                    for (int a = 0; a < gains.Count; a++) for (int b = 0; b < a; b++) if (Deep(gains[a], gains[b])) on++;
                    high += now; pairs += on;
                    if (now + on > worst || i == 450) { worst = Mathf.Max(worst, now + on); Shot($"topbar_{name}_{w}"); }
                    yield return 1;
                }
                Debug.Log($"UST CUBUK OLCU {name} {w}x{h}: balon {seen}, yazı {texts}, çubuğun üstüne taşan {high}, üst üste yazı {pairs}");
                Check(texts > 0 && seen > 0, $"{name} {w}: ölçülecek yazı ya da balon çıkmadı");
                Check(high == 0, $"{name} {w}: {high} kez üst çubuğa taştı");
                Check(pairs == 0, $"{name} {w}: {pairs} kez iki gelir yazısı üst üste");
            }
        }
        /// Bir pikselden derin çakışma.
        static bool Deep(Rect a, Rect b) => Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > 1 && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > 1;

        // ---------- kontrast ----------
        /// Verilen sınıftaki öğelerin içindeki yazıları iki boyda, çekilen resmin piksellerinden ölçer.
        static IEnumerator Read(string name, params string[] parts)
        {
            foreach (var (w, h) in Sizes)
            {
                Size(w, h); yield return 25;
                Shot($"topbar_{name}_{w}");
                var shot = new Texture2D(2, 2); shot.LoadImage(System.IO.File.ReadAllBytes($"Builds/topbar_{name}_{w}.png"));
                float scale = w / Root.worldBound.width;
                foreach (var part in parts)
                {
                    var found = Root.Query(className: part).ToList().SelectMany(e => e is Label ? new List<Label> { (Label)e } : e.Query<Label>().ToList()).Where(l => l.worldBound.width > 1 && !string.IsNullOrWhiteSpace(l.text)).Distinct().ToList();
                    Check(found.Count > 0, $"{name}: {part} görünmüyor");
                    foreach (var l in found)
                    {
                        float c = Pixels(shot, l.contentRect, l, scale);
                        Debug.Log($"UST CUBUK OLCU {name} {w} .{l.GetClasses().LastOrDefault()} '{l.text}' {c:0.00}");
                        Check(c >= Least, $"{name} {w}: '{l.text}' kontrastı {c:0.00}");
                    }
                }
                Object.DestroyImmediate(shot);
            }
        }

        /// Yazının kutusunda en çok görülen renk zemindir, ona en uzak renk yazının dolu yeridir.
        internal static float Pixels(Texture2D shot, Rect inside, VisualElement l, float scale)
        {
            var r = l.LocalToWorld(inside);
            int x0 = Mathf.Max(0, Mathf.CeilToInt(r.xMin * scale)), x1 = Mathf.Min(shot.width, Mathf.FloorToInt(r.xMax * scale)), y0 = Mathf.Max(0, Mathf.CeilToInt(shot.height - r.yMax * scale)), y1 = Mathf.Min(shot.height, Mathf.FloorToInt(shot.height - r.yMin * scale));
            if (x1 <= x0 || y1 <= y0) return 0;
            var all = shot.GetPixels(x0, y0, x1 - x0, y1 - y0);
            float back = Light(all.GroupBy(c => (Color32)c).OrderByDescending(g => g.Count()).First().First());
            return all.Max(c => { float v = Light(c); return (Mathf.Max(v, back) + .05f) / (Mathf.Min(v, back) + .05f); });
        }

        static float Light(Color c)
        {
            static float Line(float v) => v <= .04045f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
            return .2126f * Line(c.r) + .7152f * Line(c.g) + .0722f * Line(c.b);
        }
    }
}
