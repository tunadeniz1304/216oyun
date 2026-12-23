using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Oda penceresi: solda binanın planı, sağda satılan odalar (fiyat, gecelik kira, ne açtığı).
    public partial class Rooms
    {
        VisualElement body;
        RoomKind? hover; // planda parlayan oda

        public override void BuildUI(TycoonHud hud)
        {
            var b = hud.MenuButton(Ico.Room, "Rooms", () => hud.Window("Rooms", p =>
            {
                hover = null;
                Forget();
                body = TycoonHud.Box("rooms-body", p, true);
                Fill();
            }, "Rooms"));
            b.RemoveAt(0);
            b.Insert(0, new Drawing(26, PlanIcon)); // Ico.Room alttaki "Hall" düğmesinde
            G.Changed += (_, _, _) => Fill();
        }

        void Fill()
        {
            if (body?.panel == null || G.Venue == null) return;
            body.Clear();
            body.EnableInClassList("wide", Wide);

            var left = TycoonHud.Box("rooms-left", body);
            var plan = new Drawing(0, Plan);
            left.Add(plan);
            plan.AddToClassList("rooms-plan");
            plan.Add(Hud.Text("Main hall", "rooms-hall"));
            var sum = TycoonHud.Box("rooms-sum", left);
            Row(sum, "Rooms", $"{Hall.rooms.Count} / {Limit}");
            Row(sum, "Room rent", $"{Lang.Money(Due)} a night");
            if (Has(RoomKind.Vip) && G.Find<NightShift>() is { } night) Row(sum, "VIP guests tonight", night.Plan().vips.ToString());

            var list = TycoonHud.Box("rooms-list", body);
            var cards = TycoonHud.Box("rooms-cards", list);
            foreach (var r in OnSale) Card(cards, r, plan);
            if (OnSale.Count == 0) list.Add(Hud.Text("No rooms for sale here yet.", "rooms-about"));
            (Wide ? left : list).Add(Hud.Text(Notes(), "rooms-note"));
        }
        /// Üçten çok oda satılıyorsa kartlar iki sütuna dizilir, not planın altına iner.
        static bool Wide => OnSale.Count > 3;

        /// Alınan oda geri satılmaz; bir sonraki mekânın odaları da merak edilsin.
        string Notes()
        {
            string next = "";
            foreach (var r in RoomDefs.All) if (r.venue == G.Venue.tier + 1) next += (next == "" ? "" : ", ") + (next == "" ? r.name : r.name.StartsWith("VIP") ? r.name : r.name.ToLowerInvariant());
            return "A room stays with the building, it cannot be sold." + (next == "" ? "" : $"\nIn the next venue: {next}.");
        }

        static void Row(VisualElement parent, string name, string value)
        {
            var row = TycoonHud.Box("rooms-row", parent);
            row.Add(Hud.Text(name, "rooms-key"));
            row.Add(Hud.Text(value, "rooms-value"));
        }

        void Card(VisualElement list, RoomDef r, VisualElement plan)
        {
            bool mine = Has(r.kind);
            string why = mine ? null : WhyNot(r);
            var card = TycoonHud.Box("rooms-card" + (mine ? " mine" : ""), list, true);
            card.RegisterCallback<PointerEnterEvent>(_ => { hover = r.kind; plan.MarkDirtyRepaint(); });
            card.RegisterCallback<PointerLeaveEvent>(_ => { hover = null; plan.MarkDirtyRepaint(); });

            var colour = TycoonHud.Box("rooms-colour", card);
            colour.style.backgroundColor = Paint(r);
            var text = TycoonHud.Box("rooms-text", card);
            text.Add(Hud.Text(r.name, "rooms-name"));
            text.Add(Hud.Text(r.about + VenueStats.Gain(r.kind), "rooms-about"));

            var side = TycoonHud.Box("rooms-side", Wide ? text : card);
            side.Add(Hud.Text($"+{Lang.Money(r.rent)} rent a night", "rooms-rent"));
            if (mine) { side.Add(Hud.Text("Yours", "rooms-mine")); return; }
            bool ask = why == null && Asked(r);
            var buy = Hud.Btn(null, $"Buy for {Lang.Money(r.price)}" + (ask ? "?" : ""), () => Click(r), null, "rooms-buy");
            buy.EnableInClassList("off", why != null);
            buy.EnableInClassList("ask", ask);
            side.Add(buy);
            if (ask) why = "This cannot be undone";
            if (why != null) (Wide ? text : side).Add(Hud.Text(why, "rooms-why"));
        }

        void Click(RoomDef r)
        {
            if (WhyNot(r) is { } why) { Sfx.Play("no"); Hud.I.Toast(why); return; }
            if (!Press(r)) { Fill(); return; }
            Sfx.Play("place");
            Hud.I.Toast($"The {InText(r.kind)} is ready. {r.next}".TrimEnd(), true);
            Fill();
        }

        static Color Paint(RoomDef r) => Palette.Get(r.paint);

        // ---------- çizim ----------
        static readonly Color Ink = new(.18f, .26f, .34f), Paper = new(.98f, .985f, .99f), Street = new(.78f, .81f, .84f), Empty = new(.87f, .89f, .91f);

        /// Kuşbakışı plan: sokak solda, kapı sol duvarda, odalar altta. Renkler kartlardakiyle aynı, alınmamış yer soluk.
        void Plan(Painter2D p, Rect box)
        {
            var h = HallPlan.Hall(Hall);
            const float road = 1.6f, pad = .35f;
            float bottom = h.yMin - HallPlan.Wall - HallPlan.Depth;
            float s = Mathf.Min(box.width / (h.width + road + pad * 2), box.height / (h.yMax - bottom + pad * 2));
            float x0 = (box.width - (h.width + road + pad * 2) * s) / 2 + (road + pad) * s, y0 = (box.height - (h.yMax - bottom + pad * 2) * s) / 2 + pad * s;
            Vector2 At(float x, float z) => new(x0 + (x - h.xMin) * s, y0 + (h.yMax - z) * s);

            void Path(params Vector2[] a)
            {
                p.BeginPath();
                p.MoveTo(a[0]);
                for (int i = 1; i < a.Length; i++) p.LineTo(a[i]);
            }
            void Fill(Rect r, Color c)
            {
                p.fillColor = c;
                Path(At(r.xMin, r.yMin), At(r.xMin, r.yMax), At(r.xMax, r.yMax), At(r.xMax, r.yMin));
                p.ClosePath();
                p.Fill();
            }
            void Line(Color c, float width, params Vector2[] a) { p.strokeColor = c; p.lineWidth = width; Path(a); p.Stroke(); }
            void Frame(Rect r, Color c, float width) => Line(c, width, At(r.xMin, r.yMin), At(r.xMin, r.yMax), At(r.xMax, r.yMax), At(r.xMax, r.yMin), At(r.xMin, r.yMin));

            p.lineCap = LineCap.Butt;
            p.lineJoin = LineJoin.Miter;
            Fill(Rect.MinMaxRect(h.xMin - road - pad * .5f, bottom, h.xMin - .45f, h.yMax), Street);
            for (float z = bottom + .4f; z < h.yMax - .6f; z += 1.2f) Line(Paper, 3, At(h.xMin - road / 2 - .35f, z), At(h.xMin - road / 2 - .35f, z + .6f));

            Fill(h, Paper);
            foreach (var r in OnSale)
            {
                // binanın dışındaki ön yüz: kapının önündeki şerit
                var place = r.outside ? Rect.MinMaxRect(h.xMin - .62f, -1.9f, h.xMin - .12f, 1.9f) : Lot(r.kind);
                if (place is not { } lot) continue;
                bool mine = Has(r.kind), lit = hover == r.kind;
                var c = Paint(r);
                Fill(lot, mine ? c : Color.Lerp(Empty, c, lit ? .6f : .22f));
                Frame(lot, mine || lit ? Ink : new Color(.6f, .66f, .72f), mine ? 5 : 3);
            }
            Frame(h, Ink, 5);

            // kapılar: duvarda açıklık
            float half = World.DoorWidth / 2;
            Line(Paper, 9, At(h.xMin, -half), At(h.xMin, half));
            Line(Ink, 3, At(h.xMin, half), At(h.xMin + World.DoorWidth * .8f, half));
            foreach (var z in Hall.rooms)
            {
                float a = z.door - HallPlan.Doorway / 2, b = z.door + HallPlan.Doorway / 2;
                for (float y = 0; y <= HallPlan.Wall; y += HallPlan.Wall) Line(Paper, 9, At(a, h.yMin - y), At(b, h.yMin - y));
            }
        }

        static void PlanIcon(Painter2D p, Rect box)
        {
            float s = box.width / 24;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.lineWidth = 2.3f * s;
            void Path(params float[] a)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(a[0], a[1]) * s);
                for (int i = 2; i < a.Length; i += 2) p.LineTo(new Vector2(a[i], a[i + 1]) * s);
                p.Stroke();
            }
            Path(3, 4, 21, 4, 21, 20, 3, 20, 3, 4);
            Path(3, 13, 6, 13);
            Path(10, 13, 15, 13);
            Path(19, 13, 21, 13);
            Path(12, 13, 12, 20);
        }

        /// Painter2D ile çizilen öğe. size 0 ise ölçüsü stilden gelir.
        class Drawing : VisualElement
        {
            public Drawing(float size, Action<Painter2D, Rect> draw)
            {
                pickingMode = PickingMode.Ignore;
                if (size > 0) { style.width = style.height = size; style.flexShrink = 0; }
                generateVisualContent += c =>
                {
                    c.painter2D.strokeColor = c.painter2D.fillColor = resolvedStyle.color;
                    draw(c.painter2D, contentRect);
                };
            }
        }
    }
}
