using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Geçen gecelerin çizgisi: tek ölçü, tek eksen. Mekân değişince dikey çizgi, baskın gecesinde kırmızı nokta. Gecenin üstüne gelince ayrıntısı yazar.
    public class NightGraph : VisualElement
    {
        public enum Show { Profit, Cash, Guests }

        /// Çizim alanının yüksekliği. Career.uss'teki .cr-plot ile aynıdır.
        public const float Height = 224;
        // rapordaki fişlerin turkuazı; baskının rengi yalnız baskına
        static readonly Color line = new Color32(0x1F, 0x7A, 0x78, 255), raid = new Color32(0xC0, 0x33, 0x2E, 255), ink = new Color32(0x2A, 0x26, 0x22, 255), paper = new Color32(0xF3, 0xE9, 0xCF, 255);

        readonly List<NightPast> nights;
        readonly Show show;
        readonly int first, count;
        readonly float low, high, step;
        /// Farenin altındaki gecenin yazısı. Kendi kutusudur: oyunda başka ipucu göstericisi yok.
        readonly VisualElement tip;

        public NightGraph(List<NightPast> nights, Show show)
        {
            (this.nights, this.show) = (nights, show);
            AddToClassList("cr-graph");
            first = nights[0].night;
            count = nights[^1].night - first + 1;
            var known = nights.Where(Has).Select(Value).DefaultIfEmpty(0).ToList();
            (low, high, step) = NightLog.Scale(known.Min(), known.Max());

            for (float v = low; v <= high + step / 2; v += step)
            {
                var name = Hud.Text(Say(v), "cr-axis");
                name.style.top = Y(v) - 9;
                Add(name);
            }
            var plot = TycoonHud.Box("cr-plot", this);
            plot.generateVisualContent += c => Draw(c.painter2D, plot.contentRect);
            Days(plot);
            Venues(plot);
            tip = TycoonHud.Box("cr-tip", plot);
            tip.Add(Hud.Text("", "cr-tip-text"));
            Point(null);
        }

        /// Geceyi anlatan kutuyu gösterir, null gizler. Kutu noktanın üstünü örtmez: çizginin boş yarısında durur.
        public void Point(NightPast n)
        {
            tip.style.display = n == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (n == null) return;
            tip.Q<Label>().text = Tip(n);
            float x = X(n.night), y = Has(n) ? Y(Value(n)) : 0;
            tip.style.left = x < .5f ? Length.Percent(x * 100 + 1.5f) : StyleKeyword.Auto;
            tip.style.right = x < .5f ? StyleKeyword.Auto : Length.Percent((1 - x) * 100 + 1.5f);
            tip.style.top = y > Height / 2 ? 24 : StyleKeyword.Auto;
            tip.style.bottom = y > Height / 2 ? StyleKeyword.Auto : 6;
        }

        bool Has(NightPast n) => show == Show.Profit || n.Known;
        float Value(NightPast n) => show switch { Show.Cash => n.cash, Show.Guests => n.guests, _ => n.profit };
        string Say(float v) => show == Show.Guests ? v.ToString("0") : Lang.Money(Mathf.RoundToInt(v));
        float Y(float v) => Height * (high - v) / (high - low);
        /// Gecenin çizimdeki yeri, 0-1.
        float X(int night) => (night - first + .5f) / count;

        /// Her gece bir sütun: üstüne gelince ne olduğu yazar.
        void Days(VisualElement plot)
        {
            var days = TycoonHud.Box("cr-days", plot);
            int every = count <= 12 ? 1 : count <= 35 ? 5 : count <= 130 ? 10 : 50;
            var by = nights.ToDictionary(n => n.night);
            for (int night = first; night < first + count; night++)
            {
                var day = TycoonHud.Box("cr-day", days);
                if (by.TryGetValue(night, out var n))
                {
                    day.pickingMode = PickingMode.Position;
                    day.RegisterCallback<PointerEnterEvent>(_ => Point(n));
                    day.RegisterCallback<PointerLeaveEvent>(_ => Point(null));
                }
                if (every > 1 && night % every != 0) continue;
                var no = Hud.Text(night.ToString(), "cr-night");
                no.style.left = Length.Percent(X(night) * 100);
                plot.Add(no);
            }
        }

        public static string Tip(NightPast n)
        {
            string text = $"Night {n.night}, {VenueDefs.Of(n.tier).name.ToLowerInvariant()}\nProfit {Lang.Money(n.profit)}";
            if (n.Known) text += $"\nCash {Lang.Money(n.cash)}\n{n.guests} {(n.guests == 1 ? "guest" : "guests")}";
            return n.raid ? text + "\nPolice raid" : text;
        }

        /// Mekânların adı, kendi bölümünün başında. Dar bölümde yazmaz.
        void Venues(VisualElement plot)
        {
            if (nights.All(n => n.tier == nights[0].tier)) return;
            for (int i = 0; i < nights.Count;)
            {
                int j = i;
                while (j < nights.Count && nights[j].tier == nights[i].tier) j++;
                float from = X(nights[i].night) - .5f / count, to = X(nights[j - 1].night) + .5f / count;
                if (to - from > .11f)
                {
                    var name = Hud.Text(VenueDefs.Of(nights[i].tier).name, "cr-place");
                    name.style.left = Length.Percent(from * 100);
                    plot.Add(name);
                }
                i = j;
            }
        }

        void Draw(Painter2D p, Rect r)
        {
            Vector2 At(NightPast n) => new(r.x + r.width * X(n.night), r.y + Y(Value(n)));
            void Rule(Vector2 a, Vector2 b, Color c, float w) { (p.strokeColor, p.lineWidth) = (c, w); p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.Stroke(); }
            void Dot(Vector2 at, float size, Color c) { p.fillColor = c; p.BeginPath(); p.Arc(at, size, 0, 360); p.Fill(); }

            for (float v = low; v <= high + step / 2; v += step)
            {
                bool zero = Mathf.Abs(v) < step / 2;
                Rule(new(r.x, r.y + Y(v)), new(r.xMax, r.y + Y(v)), new Color(ink.r, ink.g, ink.b, zero ? .55f : .13f), zero ? 1.5f : 1);
            }
            for (int i = 1; i < nights.Count; i++)
            {
                if (nights[i].tier == nights[i - 1].tier) continue;
                float x = r.x + r.width * (X(nights[i].night) - .5f / count);
                for (float y = r.y; y < r.yMax; y += 9) Rule(new(x, y), new(x, Mathf.Min(r.yMax, y + 5)), new Color(ink.r, ink.g, ink.b, .5f), 1.5f);
            }

            // eksik gece çizgiyi keser: arası bilinmiyor
            (p.lineJoin, p.lineCap) = (LineJoin.Round, LineCap.Round);
            for (int i = 0; i < nights.Count;)
            {
                if (!Has(nights[i])) { i++; continue; }
                int j = i + 1;
                while (j < nights.Count && Has(nights[j]) && nights[j].night == nights[j - 1].night + 1) j++;
                (p.strokeColor, p.lineWidth) = (line, 2.5f);
                p.BeginPath();
                p.MoveTo(At(nights[i]));
                for (int k = i + 1; k < j; k++) p.LineTo(At(nights[k]));
                p.Stroke();
                if (j == i + 1) Dot(At(nights[i]), 4, line);
                i = j;
            }
            if (count <= 31) foreach (var n in nights) if (Has(n)) Dot(At(n), 3.5f, line);
            foreach (var n in nights)
            {
                if (!n.raid || !Has(n)) continue;
                Dot(At(n), 7.5f, paper);
                Dot(At(n), 5.5f, raid);
            }
        }
    }

    /// "Stats" penceresi ve kariyer özetinin "Nights" sayfası: süzgeçler, çizgi ve ortalamalar.
    static class NightsView
    {
        static NightGraph.Show show;
        static int range, tier;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => (show, range, tier) = (NightGraph.Show.Profit, 0, 0);

        public static void Fill(VisualElement page, IReadOnlyList<NightPast> all)
        {
            page.Clear();
            if (all.Count == 0) { page.Add(Hud.Text("Finish a night first. Every night is written down here.", "cr-words")); return; }
            if (!all.Any(n => n.tier == tier)) tier = 0;

            void Redraw() => Fill(page, all);
            var filters = TycoonHud.Box("cr-filters", page);
            void Group(params (string name, bool on, Action pick)[] list)
            {
                var g = TycoonHud.Box("cr-group", filters);
                foreach (var (name, on, pick) in list) g.Add(CareerPage.Tab(name, on, () => { pick(); Redraw(); }));
            }
            Group(("Profit", show == NightGraph.Show.Profit, () => show = NightGraph.Show.Profit), ("Cash", show == NightGraph.Show.Cash, () => show = NightGraph.Show.Cash), ("Guests", show == NightGraph.Show.Guests, () => show = NightGraph.Show.Guests));
            Group(("7 nights", range == 7, () => range = 7), ("30 nights", range == 30, () => range = 30), ("All", range == 0, () => range = 0));
            var tiers = all.Select(n => n.tier).Distinct().OrderBy(t => t).ToList();
            if (tiers.Count > 1) Group(tiers.Select(t => (VenueDefs.Of(t).name, tier == t, (Action)(() => tier = t))).Prepend(("All venues", tier == 0, () => tier = 0)).ToArray());

            var nights = NightLog.Pick(all, range, tier);
            page.Add(new NightGraph(nights, show));
            Marks(page, nights);
            Figures(page, nights);
        }

        /// Çizgideki işaretler ne demek? Yalnız görünenler yazar.
        static void Marks(VisualElement page, List<NightPast> nights)
        {
            var row = TycoonHud.Box("cr-marks", page);
            void Mark(string cls, string text) { TycoonHud.Box(cls, row); row.Add(Hud.Text(text, "cr-mark-name")); }
            if (nights.Any(n => n.raid)) Mark("cr-raid", "Police raid");
            if (nights.Select(n => n.tier).Distinct().Count() > 1) Mark("cr-moved", "New venue");
            if (nights.Any(n => !n.Known)) row.Add(Hud.Text("Only the profit of the oldest nights is known.", "cr-mark-name"));
        }

        static void Figures(VisualElement page, List<NightPast> nights)
        {
            var row = TycoonHud.Box("cr-figures", page);
            void Figure(string name, string value, string under, bool bad = false)
            {
                var f = TycoonHud.Box("cr-figure", row);
                f.Add(Hud.Text(name, "cr-figure-name"));
                var v = Hud.Text(value, "cr-figure-value");
                v.EnableInClassList("neg", bad);
                f.Add(v);
                f.Add(Hud.Text(under, "cr-figure-name"));
            }
            var known = nights.Where(n => n.Known).ToList();
            int mean = Mathf.RoundToInt((float)nights.Average(n => n.profit));
            Figure("Profit a night", Lang.Money(mean), $"over {nights.Count} {(nights.Count == 1 ? "night" : "nights")}", mean < 0);
            if (known.Count > 0)
            {
                Figure("Earned and spent", Lang.Money(Mathf.RoundToInt((float)known.Average(n => n.income))), $"{Lang.Money(Mathf.RoundToInt((float)known.Average(n => n.cost)))} spent");
                Figure("Guests a night", known.Average(n => n.guests).ToString("0"), $"satisfaction {known.Average(n => n.satisfaction):0}");
            }
            var best = nights.OrderByDescending(n => n.profit).First();
            var worst = nights.OrderBy(n => n.profit).First();
            Figure("Best night", Lang.Money(best.profit), $"night {best.night}", best.profit < 0);
            if (nights.Count > 1) Figure("Worst night", Lang.Money(worst.profit), $"night {worst.night}", worst.profit < 0);
        }
    }
}
