using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Raporun altındaki küçük çizgi: son gecelerin kârı. Üstte tutar, ortada çizgi, altta gece.
    public class WeekLine : VisualElement
    {
        static readonly Color line = new Color32(0x2F, 0x6B, 0x45, 255), bad = new Color32(0xA3, 0x2D, 0x3B, 255), zero = new Color32(0xC9, 0xBD, 0xA0, 255);
        readonly int[] week;

        /// last: listedeki son gecenin numarası.
        public WeekLine(IReadOnlyList<int> profits, int last)
        {
            week = profits.ToArray();
            AddToClassList("rp-week");
            pickingMode = PickingMode.Ignore;
            Add(Hud.Text($"Profit of the last {week.Length} nights", "rp-week-name"));
            var days = TycoonHud.Box("rp-days", this);
            for (int i = 0; i < week.Length; i++)
            {
                var day = TycoonHud.Box("rp-day" + (i == week.Length - 1 ? " last" : ""), days);
                var sum = Hud.Text(Lang.Money(week[i]), "rp-day-sum");
                sum.EnableInClassList("neg", week[i] < 0);
                day.Add(sum);
                day.Add(Hud.Text($"{(i == 0 ? "Night " : "")}{last - week.Length + 1 + i}", "rp-day-no"));
            }
            days.generateVisualContent += c => Draw(c.painter2D, days.contentRect);
        }

        /// Gecelerin noktaları: sütunların ortasında, en az kâr altta, en çok kâr üstte. Hepsi aynıysa düz çizgi ortadan geçer.
        public static Vector2[] Points(IReadOnlyList<int> week, Rect area)
        {
            float low = week.Min(), high = week.Max();
            return week.Select((p, i) => new Vector2(area.x + area.width * (i + .5f) / week.Count, high > low ? Mathf.Lerp(area.yMax, area.y, (p - low) / (high - low)) : area.center.y)).ToArray();
        }

        void Draw(Painter2D p, Rect all)
        {
            const float text = 23; // üstteki ve alttaki yazının yeri
            var area = new Rect(all.x, all.y + text, all.width, all.height - 2 * text);
            var at = Points(week, area);
            if (week.Min() < 0 && week.Max() > 0)
            {
                float y = Mathf.Lerp(area.yMax, area.y, -week.Min() / (float)(week.Max() - week.Min()));
                (p.strokeColor, p.lineWidth) = (zero, 1.5f);
                p.BeginPath(); p.MoveTo(new Vector2(area.x, y)); p.LineTo(new Vector2(area.xMax, y)); p.Stroke();
            }
            (p.strokeColor, p.lineWidth, p.lineJoin) = (line, 3, LineJoin.Round);
            p.BeginPath(); p.MoveTo(at[0]);
            foreach (var x in at.Skip(1)) p.LineTo(x);
            p.Stroke();
            for (int i = 0; i < at.Length; i++)
            {
                p.fillColor = week[i] < 0 ? bad : line;
                p.BeginPath(); p.Arc(at[i], i == at.Length - 1 ? 6 : 4, 0, 360); p.Fill();
            }
        }
    }
}
