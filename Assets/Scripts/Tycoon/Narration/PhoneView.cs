using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Telefon ekranı: rakip patronlar kapıya gelmez, arar (CardEvent.Phone). Çevirmeli bir telefon, kadranın ortasında arayanın yüzü.
    /// Kartın yazıları ve seçenekleri aynı kalır (EventView); haftanın iddiasının sonucu da böyle gelir (RankingView).
    public static class PhoneView
    {
        static readonly Color Body = new(.62f, .16f, .2f), Edge = new(.42f, .09f, .13f), Dial = new(.95f, .91f, .82f), Hole = new(.3f, .24f, .22f), Shine = new(.78f, .3f, .33f), Cord = new(.2f, .14f, .15f);

        /// Kartın soluna konur. ringing: ahize birkaç kere titrer.
        public static VisualElement Add(VisualElement parent, Look caller, bool ringing)
        {
            parent.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Phone"));
            var phone = TycoonHud.Box("ph", parent);
            var body = TycoonHud.Box("ph-body", phone);
            body.generateVisualContent += DrawBody;
            TycoonHud.Box("ph-face", body).style.backgroundImage = Portraits.Of("event " + caller.Key, () => caller);
            var handset = TycoonHud.Box("ph-handset", phone);
            handset.generateVisualContent += DrawHandset;
            if (ringing) Shake(handset, 0);
            return phone;
        }

        /// 40 ms'lik adımlarla iki kısa titreme.
        static void Shake(VisualElement e, int step)
        {
            const int Ring = 10, Pause = 6;
            bool on = step < Ring || step is >= Ring + Pause and < Ring * 2 + Pause;
            e.style.rotate = new Rotate(on ? step % 2 == 0 ? -4 : 4 : 0);
            if (step < Ring * 2 + Pause) e.schedule.Execute(() => Shake(e, step + 1)).StartingIn(40);
        }

        static void Fill(Painter2D p, Color c, params Vector2[] points)
        {
            p.fillColor = c;
            p.BeginPath();
            p.MoveTo(points[0]);
            for (int i = 1; i < points.Length; i++) p.LineTo(points[i]);
            p.ClosePath();
            p.Fill();
        }
        static void Disc(Painter2D p, Color c, Vector2 at, float r)
        {
            p.fillColor = c;
            p.BeginPath();
            p.Arc(at, r, 0, 360);
            p.Fill();
        }

        /// Gövde aşağıya doğru genişler; üstünde çatal, ortasında delikli kadran.
        static void DrawBody(MeshGenerationContext c)
        {
            var p = c.painter2D;
            var r = c.visualElement.contentRect;
            float w = r.width, h = r.height;
            foreach (float x in new[] { .3f, .7f }) Fill(p, Edge, new(w * x - 13, 0), new(w * x + 13, 0), new(w * x + 17, 24), new(w * x - 17, 24)); // çatal
            Fill(p, Edge, new(w * .16f, 20), new(w * .84f, 20), new(w, h - 12), new(w - 8, h), new(8, h), new(0, h - 12));
            Fill(p, Body, new(w * .17f, 14), new(w * .83f, 14), new(w - 5, h - 16), new(5, h - 16));
            Fill(p, Shine, new(w * .19f, 18), new(w * .81f, 18), new(w * .82f, 23), new(w * .18f, 23));

            var mid = new Vector2(w / 2, h * .54f);
            Disc(p, Edge, mid, 91);
            Disc(p, Dial, mid, 86);
            for (int i = 0; i < 10; i++)
            {
                float a = (i * 29 + 40) * Mathf.Deg2Rad;
                Disc(p, Hole, mid + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * 70, 9.5f);
            }
            float stop = 18 * Mathf.Deg2Rad;
            p.strokeColor = Cord;
            p.lineWidth = 6;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(mid + new Vector2(Mathf.Cos(stop), Mathf.Sin(stop)) * 60);
            p.LineTo(mid + new Vector2(Mathf.Cos(stop), Mathf.Sin(stop)) * 84);
            p.Stroke();
        }

        /// Ahize: iki kulaklık ve kavisli sap, ucundan sarmal kablo iner.
        static void DrawHandset(MeshGenerationContext c)
        {
            var p = c.painter2D;
            var r = c.visualElement.contentRect;
            float w = r.width, h = r.height;
            p.lineCap = LineCap.Round;
            p.strokeColor = Cord;
            p.lineWidth = 3.5f;
            p.BeginPath();
            p.MoveTo(new(16, h - 6));
            for (int i = 1; i <= 26; i++) p.LineTo(new(6 + Mathf.Cos(i * 1.6f) * 6, h - 6 + i * 4.4f));
            p.Stroke();

            foreach (var (colour, wide) in new[] { (Edge, 34f), (Body, 27f) })
            {
                p.strokeColor = colour;
                p.lineWidth = wide;
                p.BeginPath();
                p.MoveTo(new(30, h - 26));
                p.BezierCurveTo(new(w * .24f, 6), new(w * .76f, 6), new(w - 30, h - 26));
                p.Stroke();
            }
            foreach (float x in new[] { 28, w - 28 })
            {
                Fill(p, Edge, new(x - 27, h - 26), new(x + 27, h - 26), new(x + 31, h), new(x - 31, h));
                Fill(p, Body, new(x - 24, h - 30), new(x + 24, h - 30), new(x + 27, h - 7), new(x - 27, h - 7));
            }
        }
    }
}
