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
    /// Üst çubuğun ısı yazısı, büyük yazıda üst çubuk ile mekân penceresi, ısı haritası düğmesi ve rapordaki mühür (#729).
    /// Resimler Builds/hudtext_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class HudTextGallery
    {
        [MenuItem("Casino/Üst Çubuk Yazıları Galerisi")]
        public static void Run() => PlayGallery.Run("CUBUK YAZI", Walk);

        const int Quiet = 40;
        static readonly (int w, int h)[] Sizes = { (1280, 720), (1600, 900), (1280, 960) };
        static Game G => Game.I;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Click(Root.Q(className: "map-buy")); yield return 3;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            G.Find<FirstNight>().Again(false);
            // ---------- ısı yazısı: baskınsız ilk geceler, sonra tehlike ----------
            Size(1280, 720);
            foreach (var (night, heat, says) in new[] { (2, 85, "Safe"), (3, 45, "Safe"), (4, 20, "Calm"), (4, 45, "Watch"), (4, 70, "Hot"), (4, 85, "Danger"), (4, 100, "Danger") })
            {
                G.Core.night = night; G.Set(Stat.Heat, heat, "Test"); G.Set(Stat.Cash, 1500 + heat, "Test"); yield return 5;
                var box = Root.Q("gauge Heat"); string now = box.Q<Label>(className: "he-state").text;
                Check(now == says, $"gece {night} ısı {heat}: '{now}' yazıyor, '{says}' olmalı");
                Point(box, true); yield return 3;
                string tip = Root.Q<Label>(className: "he-tip-text").text;
                Check(night <= 3 ? tip.Contains("No raids on nights 1-3") : heat < 30 || tip.Contains("Raid risk tonight: " + RaidRisk.Percent(G)), $"gece {night} ısı {heat} ipucu: {tip}");
                if (heat == 85) { yield return 80; Shot($"hudtext_heat_{night}"); }
                Point(box, false); yield return 2;
            }

            // ---------- ısı haritası düğmesi ----------
            VisualElement MapButton() => Root.Q(className: "br").Query(className: "btn").ToList().Find(b => b.tooltip?.StartsWith("Heat map") == true);
            Check(MapButton() != null && Legend == null, "Heat map düğmesi yok");
            Click(MapButton()); yield return 5;
            Check(Legend != null && MapButton().ClassListContains("on"), "düğme haritayı açmadı"); Shot("hudtext_map_on");
            Click(MapButton()); yield return 5;
            Check(Legend == null && !MapButton().ClassListContains("on"), "düğme haritayı kapatmadı");
            int Buttons() => Root.Query(className: "btn").ToList().Count(b => b.tooltip != null && b.tooltip.StartsWith("Heat map") && Seen(b));
            GameRunner.I.ToMenu(); yield return 10;
            Check(Buttons() == 0, "ana menüde Heat map düğmesi duruyor");
            GameRunner.I.Continue(); yield return 20;
            if (SaveUI.ModalOpen) { Click(Root.Q(className: "sv-summary").Q(className: "btn")); yield return 5; }
            Check(!SaveUI.ModalOpen, "dönüş özeti kapanmadı");
            Check(G != null && Buttons() == 1, $"kayıttan devamda {Buttons()} Heat map düğmesi var");

            // ---------- üst çubuk ve mekân penceresi ----------
            for (int tier = 1; tier <= 3; tier++)
            {
                if (tier > 1) { Check(G.Find<Moving>().Jump(tier) == null, tier + ". mekâna geçilemedi"); yield return 5; while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; } }
                G.Core.night = 38; Full(); yield return 200;
                foreach (var (w, h) in Sizes)
                    foreach (var text in new[] { TextSize.Large, TextSize.Normal })
                    {
                        Size(w, h); Settings.Text = text; yield return Quiet;
                        Shot($"hudtext_{tier}_{w}x{h}_{text}"); Bar($"{tier} {w}x{h} {text}"); Dock($"{tier} {w}x{h} {text}");
                        if (h == 900) continue;
                        Click(MenuButton("Venue")); yield return Quiet;
                        var s = Root.Q<ScrollView>(className: "vs-scroll"); var more = Root.Q(className: "he-more");
                        bool cut = s.contentContainer.layout.height > s.contentViewport.layout.height + 1;
                        Debug.Log($"CUBUK YAZI OLCU pencere {tier} {w}x{h} {text}: içerik {s.contentContainer.layout.height:0}, görünen {s.contentViewport.layout.height:0}");
                        Shot($"hudtext_{tier}_{w}x{h}_{text}_venue");
                        Check(Seen(more) == cut, $"{tier} {w} {text}: kaydırma şeridi {Seen(more)}, içerik {(cut ? "sığmıyor" : "sığıyor")}");
                        if (cut)
                        {
                            Check(Root.Q(className: "vs-body").worldBound.xMax <= s.verticalScroller.worldBound.xMin + 1, $"{tier} {w} {text}: kaydırma çubuğu sütunu örtüyor");
                            s.scrollOffset = new Vector2(0, 9999); yield return 5;
                            Check(!Seen(more), $"{tier} {w} {text}: sona gelince şerit sönmedi"); Shot($"hudtext_{tier}_{w}x{h}_{text}_venue_end");
                        }
                        Click(MenuButton("Venue")); yield return 5;
                        // Rooms: şerit kayan bölümün altında, yanındaki sütuna taşmadan durur
                        Click(MenuButton("Rooms")); yield return Quiet;
                        var list = Root.Q("window").Q<ScrollView>(className: "he-list"); var strip = list?.hierarchy.Children().FirstOrDefault(c => c.ClassListContains("he-more"));
                        if (Seen(strip)) Check(strip.worldBound.yMin >= list.contentViewport.worldBound.yMax - 1 && strip.worldBound.xMax <= list.worldBound.xMax + 1 && strip.worldBound.yMax <= Root.Q("window").Q(className: "he-window").worldBound.yMax, $"{tier} {w} {text}: Rooms şeridi yerinde değil {strip.worldBound}");
                        Shot($"hudtext_{tier}_{w}x{h}_{text}_rooms");
                        Click(MenuButton("Rooms")); yield return 5;
                    }
            }

            // ---------- dolu kumarhanede gece ----------
            Size(1280, 720); Settings.Text = TextSize.Normal;
            CasinoVenue.Furnish(G); var staff = G.Find<Staff>();
            foreach (var t in G.Venue.hall.items.Where(Staff.NeedsDealer).ToList()) if (staff.DealerOf(t.id) == null) staff.Assign(staff.ForceHire(Role.Dealer), t.id);
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(3); while (G.Clock < 20 && G.Phase == Phase.Night) yield return 1;
            Hud.I.SetSpeed(0);
            foreach (var (w, h) in Sizes)
                foreach (var text in new[] { TextSize.Large, TextSize.Normal })
                {
                    Size(w, h); Settings.Text = text; Full(); yield return Quiet;
                    Shot($"hudtext_night_{w}x{h}_{text}"); Bar($"gece {w}x{h} {text}"); Dock($"gece {w}x{h} {text}");
                }
            Size(1280, 720); Click(MapButton()); yield return 5;
            Check(Legend != null, "gece düğme haritayı açmadı"); Shot("hudtext_map_night"); Click(MapButton());

            // ---------- rapordaki mühür ----------
            G.Set(Stat.Heat, 0, "Test"); G.SkipNight(); // baskın kartı geceyi durdurmasın
            for (int i = 0; i < 300 && G.Phase != Phase.Report; i++) yield return 1;
            yield return Quiet;
            var stamp = Root.Q<Label>(className: "rp-stamp"); Shot("hudtext_report");
            if (stamp.text != "IN THE RED") { stamp.text = "IN THE RED"; stamp.AddToClassList("neg"); yield return 5; Shot("hudtext_report"); }
            var shot = new Texture2D(2, 2); shot.LoadImage(System.IO.File.ReadAllBytes("Builds/hudtext_report.png"));
            float ink = TopBarGallery.Pixels(shot, stamp.contentRect, stamp, 1280 / Root.worldBound.width); Object.DestroyImmediate(shot);
            Debug.Log($"CUBUK YAZI OLCU mühür {ink:0.00}"); Check(ink >= 4.5f, $"mühür kontrastı {ink:0.00}");
        }

        static VisualElement Legend => Root.Q(className: "heat-legend");
        static bool Seen(VisualElement e) => e != null && e.resolvedStyle.display != DisplayStyle.None && e.resolvedStyle.visibility == Visibility.Visible;
        static void Full()
        {
            G.Set(Stat.Cash, 1234567, "Test"); G.Set(Stat.Heat, 85, "Test"); G.Set(Stat.Reputation, 100, "Test"); G.Set(Stat.Satisfaction, 100, "Test");
        }
        static void Point(VisualElement e, bool on)
        {
            using EventBase move = on ? PointerEnterEvent.GetPooled() : PointerLeaveEvent.GetPooled();
            move.target = e; e.SendEvent(move);
        }

        /// Raydaki chip'ler birbirine ve alttaki kutulara değmiyor mu?
        static void Dock(string when)
        {
            var boxes = Root.Query(className: "he-chip").ToList().Where(b => b.worldBound.width > 1).Append(Root.Q(className: "bl")).Append(Root.Q(className: "br")).ToList();
            foreach (var a in boxes)
            {
                Check(a.worldBound.xMin >= 0 && a.worldBound.xMax <= Root.worldBound.xMax, $"{when}: '{a.Q<Label>()?.text}' ekrandan taşıyor");
                if (!a.ClassListContains("he-chip")) foreach (var c in a.Children().Where(c => c.worldBound.width > 1)) Check(c.worldBound.xMin >= a.worldBound.xMin - 1 && c.worldBound.xMax <= a.worldBound.xMax + 1, $"{when}: '{a.Q<Label>()?.text}' düğmesinin içi taşıyor");
                foreach (var b in boxes) if (a != b) Check(!a.worldBound.Overlaps(b.worldBound), $"{when}: '{a.Q<Label>()?.text}' ile '{b.Q<Label>()?.text}' üst üste");
            }
        }

        static void Bar(string when)
        {
            var bar = Root.Q(className: "he-topbar"); var corner = Root.Q(className: "tr"); var r = bar.worldBound;
            Debug.Log($"CUBUK YAZI OLCU {when}: çubuk {r}, köşe {corner.worldBound}, ekran {Root.worldBound}");
            Check(r.xMin >= 0 && r.xMax <= corner.worldBound.xMin, when + ": üst çubuk sığmıyor");
            foreach (var l in bar.Query<Label>().ToList())
            {
                var need = l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                bool inside = l.worldBound.xMin >= l.parent.parent.worldBound.xMin - .5f && l.worldBound.xMax <= l.parent.parent.worldBound.xMax + .5f;
                Check(need.x <= l.contentRect.width + 1 && inside, $"{when}: '{l.text}' kesiliyor");
            }
        }
    }
}
