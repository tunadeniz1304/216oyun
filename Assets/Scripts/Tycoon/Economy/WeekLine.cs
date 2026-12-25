using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Raporun altındaki grafik: son gecelerin kârı fiş yığınlarıyla (#676). Bir fiş hep aynı paradır, zarar sıfırın altına iner.
    /// Tutarı yalnız en iyi, en kötü ve son gece yazar; ötekiler üstüne gelince görünür.
    public class WeekLine : VisualElement
    {
        // turkuaz ve kiremit: kırmızı ile yeşili ayıramayan oyuncu da ayırır, zarar ayrıca aşağı iner
        static readonly Color won = new Color32(0x1F, 0x7A, 0x78, 255), lost = new Color32(0xB5, 0x4A, 0x2C, 255), mark = new Color32(0xF3, 0xE9, 0xCF, 255), zero = new Color32(0x2A, 0x26, 0x22, 255);
        /// Üstte tutarın yeri, ortada yığınların yüksekliği, altta gecenin numarası. Toplamı Report.uss'teki .rp-days yüksekliğidir.
        const float Text = 25, Stack = 72;
        const float Thick = 12, Wide = 46;
        /// Bütün sütunların en uzunu en çok bu kadar fiş (artı ve eksi birlikte).
        public const int MostChips = 6;
        readonly int[] week;
        readonly int chip;

        /// last: listedeki son gecenin numarası.
        public WeekLine(IReadOnlyList<int> profits, int last)
        {
            week = profits.ToArray();
            chip = Chip(week);
            AddToClassList("rp-week");
            pickingMode = PickingMode.Ignore;
            var name = TycoonHud.Box("rp-week-name", this);
            name.Add(Hud.Text($"Last {week.Length} nights", "rp-week-title"));
            name.Add(Hud.Text($"One chip is {Lang.Money(chip)}", "rp-week-chip"));
            var days = TycoonHud.Box("rp-days", this);
            var (best, worst) = Marks(week);
            for (int i = 0; i < week.Length; i++)
            {
                int night = last - week.Length + 1 + i;
                var day = TycoonHud.Box("rp-day" + (i == week.Length - 1 ? " last" : ""), days);
                day.pickingMode = PickingMode.Position;
                day.tooltip = $"Night {night}: {Lang.Money(week[i])}";
                if (i == best || i == worst || i == week.Length - 1)
                {
                    var sum = Hud.Text(Lang.Money(week[i]), "rp-day-sum");
                    sum.EnableInClassList("neg", week[i] < 0);
                    sum.style.top = Mathf.Max(0, Bar(week, i, chip, Text, Stack).y - Text);
                    day.Add(sum);
                }
                day.Add(Hud.Text(night + (i == best ? ", best" : i == worst ? ", worst" : ""), "rp-day-no"));
            }
            days.generateVisualContent += c => Draw(c.painter2D, days.contentRect);
        }

        /// Bir fiş kaç para? $10, $20, $25, $50, $100 diye giden yuvarlak tutar: en iyi ve en kötü gecenin fişleri üst üste konunca MostChips'i geçmesin.
        public static int Chip(IReadOnlyList<int> week)
        {
            int up = Mathf.Max(0, week.Max()), down = Mathf.Max(0, -week.Min());
            for (long ten = 10; ; ten *= 10)
                foreach (long chip in new[] { ten, ten * 2, ten * 5 / 2, ten * 5 })
                    if (Chips(up, chip) + Chips(down, chip) <= MostChips) return (int)chip;
        }
        static long Chips(int money, long chip) => (money + chip - 1) / chip;

        /// En iyi ve en kötü gece. Üç geceden az varsa ya da hepsi eşitse -1.
        public static (int best, int worst) Marks(IReadOnlyList<int> week)
        {
            int high = week.Max(), low = week.Min();
            if (week.Count < 3 || high == low) return (-1, -1);
            var list = week.ToList();
            return (list.LastIndexOf(high), list.LastIndexOf(low));
        }

        /// i. gecenin yığını: y üst kenarı, height gerçek tutarın yüksekliği. Zararda y sıfır çizgisidir.
        public static Rect Bar(IReadOnlyList<int> week, int i, int chip, float top, float height)
        {
            float thick = Thickness(week, chip, height), line = Zero(week, chip, top, height), h = Mathf.Abs(week[i]) / (float)chip * thick;
            return new Rect(0, week[i] > 0 ? line - h : line, 0, h);
        }
        static float Thickness(IReadOnlyList<int> week, int chip, float height) => Mathf.Min(Thick, height / Mathf.Max(1, Chips(Mathf.Max(0, week.Max()), chip) + Chips(Mathf.Max(0, -week.Min()), chip)));
        /// Sıfır çizgisi: zararın fişleri altına tam sığar.
        static float Zero(IReadOnlyList<int> week, int chip, float top, float height) => top + height - Chips(Mathf.Max(0, -week.Min()), chip) * Thickness(week, chip, height);

        void Draw(Painter2D p, Rect all)
        {
            float line = Zero(week, chip, all.y + Text, Stack), thick = Thickness(week, chip, Stack), step = all.width / week.Length;
            for (int i = 0; i < week.Length; i++)
            {
                float x = all.x + step * (i + .5f) - Wide / 2, left = Mathf.Abs(week[i]) / (float)chip;
                var colour = week[i] < 0 ? lost : won;
                for (int n = 0; left > 0; n++, left--)
                {
                    // son fiş yarımsa ince çizilir: yükseklik hep gerçek tutardır
                    float h = Mathf.Max(1.5f, thick * Mathf.Min(1, left)), y = week[i] > 0 ? line - n * thick - h : line + n * thick;
                    var r = new Rect(x + (n % 2 == 0 ? -2 : 2), y + 1, Wide, Mathf.Max(1, h - 2)); // bir sağa bir sola kayık: fişler sayılabilsin
                    Box(p, r, colour);
                    if (left < 1) continue;
                    foreach (float at in new[] { .16f, .74f }) Box(p, new Rect(r.x + r.width * at, r.y, r.width * .1f, r.height), mark);
                }
            }
            (p.strokeColor, p.lineWidth) = (zero, 1.5f);
            p.BeginPath(); p.MoveTo(new Vector2(all.x, line)); p.LineTo(new Vector2(all.xMax, line)); p.Stroke();
        }

        static void Box(Painter2D p, Rect r, Color c)
        {
            p.fillColor = c;
            p.BeginPath();
            p.MoveTo(r.min); p.LineTo(new Vector2(r.xMax, r.y)); p.LineTo(r.max); p.LineTo(new Vector2(r.x, r.yMax));
            p.ClosePath();
            p.Fill();
        }
    }
}
