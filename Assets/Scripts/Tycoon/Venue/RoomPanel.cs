using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Oda penceresi: solda binanın planı, sağda satılan odalar (fiyat, gecelik kira, ne açtığı).
    public partial class Rooms
    {
        VisualElement body;
        RoomKind? hover; // planda parlayan oda
        RoomKind? selected; // kartı ve planda seçili oda
        readonly Dictionary<RoomKind, VisualElement> cardOf = new();
        bool hoverWider; // genişletme düğmesinin üstünde: planda salonun uzayacağı yer görünür
        float hoverSize; // alınmamış odanın üstünde durulan boyu: planda açılacağı yer görünür

        public static string FreeSpaceText(LayoutData hall) => $"{Lang.Dec(RoomOrder.Free(hall), "0.0")} of {Lang.Dec(hall.room.w, "0.0")} m";
        public static string WidthText(float width) => $"{Lang.Dec(width, "0.0")} m";

        public override void BuildUI(TycoonHud hud)
        {
            var b = hud.MenuButton(Ico.Room, "Rooms", () => hud.Window("Rooms", p =>
            {
                hover = null;
                hoverWider = false;
                selected = null;
                cardOf.Clear();
                Forget();
                body = TycoonHud.Box("rooms-body", TycoonHud.Scroll("rooms-scroll", p), true);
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
            cardOf.Clear();
            body.EnableInClassList("wide", Wide);

            var left = TycoonHud.Box("rooms-left", body);
            var plan = new Drawing(0, Plan, true);
            left.Add(plan);
            plan.AddToClassList("rooms-plan");
            plan.Add(Hud.Text("Main hall", "rooms-hall"));
            plan.RegisterCallback<PointerMoveEvent>(e => { hover = PlanHit(Hall, OnSale, plan.contentRect, e.localPosition, hoverWider && !IsWide); plan.MarkDirtyRepaint(); });
            plan.RegisterCallback<PointerLeaveEvent>(_ => { hover = null; plan.MarkDirtyRepaint(); });
            plan.RegisterCallback<ClickEvent>(e => { if (PlanHit(Hall, OnSale, plan.contentRect, e.localPosition, hoverWider && !IsWide) is { } hit) { Select(hit, plan); Sfx.Play("click"); } });
            var sum = TycoonHud.Box("rooms-sum", left);
            Row(sum, "Rooms", $"{Hall.rooms.Count} / {Limit}");
            Row(sum, "Free space", FreeSpaceText(Hall));
            Row(sum, "Room rent", NoRent ? "$0, building owned" : $"{Lang.Money(Due)} a night");
            if (PaidTotal > 0) Row(sum, "Paid in total", Lang.Money(PaidTotal));
            if (Has(RoomKind.Vip) && G.Find<NightShift>() is { } night) Row(sum, "VIP guests tonight", night.Plan().vips.ToString());

            if (SellsWider) WiderCard(left, plan);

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
            var card = TycoonHud.Box("rooms-card" + (mine ? " mine" : ""), list, true);
            cardOf[r.kind] = card;
            card.EnableInClassList("selected", selected == r.kind);
            card.RegisterCallback<ClickEvent>(_ => Select(r.kind, plan));
            var sizes = r.outside ? new float[] { 0 } : Sizes(r.kind);
            card.RegisterCallback<PointerEnterEvent>(_ => { hover = r.kind; hoverSize = sizes[0]; plan.MarkDirtyRepaint(); });
            card.RegisterCallback<PointerLeaveEvent>(_ => { hover = null; plan.MarkDirtyRepaint(); });

            var colour = TycoonHud.Box("rooms-colour", card);
            colour.style.backgroundColor = Paint(r);
            var text = TycoonHud.Box("rooms-text", card);
            var head = TycoonHud.Box("rooms-head", text);
            var chip = TycoonHud.Box("rooms-ico", head);
            chip.style.backgroundColor = Paint(r);
            var glyph = new Icon(RoomIcon(r.kind), 20);
            glyph.style.color = Color.white;
            chip.Add(glyph);
            head.Add(Hud.Text(r.name, "rooms-name"));
            text.Add(Hud.Text(r.about + VenueStats.Gain(r.kind), "rooms-about"));

            var side = TycoonHud.Box("rooms-side", Wide ? text : card);
            if (mine) { Mine(side, r); return; }

            // her boyun düğmesi: fiyatı ve altında kirası
            string why = null;
            string[] whys = Array.ConvertAll(sizes, w => WhyNot(r, w));
            for (int i = 0; i < sizes.Length; i++)
            {
                float width = sizes[i];
                bool ask = whys[i] == null && Asked(r, width);
                string label = sizes.Length == 1 ? "Buy for" : i == 0 ? "Small" : "Large";
                var buy = Hud.Btn(null, $"{label} {Lang.Money(PriceOf(r, width))}" + (ask ? "?" : ""), () => Click(r, width), null, "rooms-buy" + (sizes.Length > 1 ? " two" : ""));
                buy.Add(Hud.Text((width > 0 ? $"{WidthText(width)}, " : "") + (NoRent ? "$0 rent" : $"+{Lang.Money(DueOf(RentOf(r, width)))} a night"), "rooms-buy-rent"));
                buy.EnableInClassList("off", whys[i] != null);
                buy.EnableInClassList("ask", ask);
                buy.RegisterCallback<PointerEnterEvent>(_ => { hoverSize = width; plan.MarkDirtyRepaint(); });
                side.Add(buy);
                if (ask) why = "This cannot be undone";
            }
            // iki boyun da engeli aynıysa bir kere, yalnız büyüğününse onun adıyla
            why ??= whys[0];
            if (why == null && whys.Length > 1 && whys[1] != null) why = "Large: " + char.ToLowerInvariant(whys[1][0]) + whys[1][1..];
            if (why != null) (Wide ? text : side).Add(Hud.Text(why, "rooms-why"));
        }

        /// Planın altındaki kart: salonu bir kez genişletir.
        void WiderCard(VisualElement left, VisualElement plan)
        {
            var card = TycoonHud.Box("rooms-wider" + (IsWide ? " mine" : ""), left, true);
            var text = TycoonHud.Box("rooms-wider-text", card);
            text.Add(Hud.Text(WiderName, "rooms-name"));
            text.Add(Hud.Text($"{Lang.Dec(WiderBy, "0")} m more floor at the far end.", "rooms-about"));
            if (IsWide)
            {
                if (Data.Of(WiderKey) is { } paid) text.Add(Hud.Text($"Paid {Lang.Money(paid)}", "rooms-about"));
                card.Add(Hud.Text("Yours", "rooms-mine"));
                return;
            }

            card.RegisterCallback<PointerEnterEvent>(_ => { hoverWider = true; plan.MarkDirtyRepaint(); });
            card.RegisterCallback<PointerLeaveEvent>(_ => { hoverWider = false; plan.MarkDirtyRepaint(); });
            string why = WhyNotWider();
            var buy = Hud.Btn(null, Lang.Money(WiderPrice) + (AskedWider ? "?" : ""), ClickWider, null, "rooms-buy");
            buy.EnableInClassList("off", why != null);
            buy.EnableInClassList("ask", AskedWider);
            card.Add(buy);
            if (AskedWider) why = "This cannot be undone";
            if (why != null) text.Add(Hud.Text(why, "rooms-why"));
        }

        void ClickWider()
        {
            if (WhyNotWider() is { } why) { Sfx.Play("no"); Hud.I.Toast(why); return; }
            if (!PressWider()) { Fill(); return; }
            hoverWider = false;
            Sfx.Play("place");
            Hud.I.Toast("The hall is wider. Put something in it.", true);
            Fill();
        }

        /// Alınmış odanın alt satırı: ödenen bedel, kirası ve komşusuyla yer değiştirme okları.
        void Mine(VisualElement side, RoomDef r)
        {
            var zone = Hall.rooms.Find(z => z.room == r.kind.ToString());
            var money = Wide ? TycoonHud.Box("rooms-money", side) : side;
            if (Paid(r.kind) is { } paid) money.Add(Hud.Text($"Paid {Lang.Money(paid)}", "rooms-about"));
            money.Add(Hud.Text(NoRent ? "$0 rent, owned" : $"+{Lang.Money(DueOf(zone != null ? RentOf(zone, Tier) : r.rent))} rent a night", "rooms-rent"));
            var row = TycoonHud.Box("rooms-own", side);
            row.Add(Hud.Text("Yours", "rooms-mine"));
            if (r.kind is RoomKind.Bar or RoomKind.Vault or RoomKind.Stage)
                row.Add(Hud.Btn(Ico.People, "Staff", () => { TycoonHud.I.CloseWindow(); TycoonHud.I.Press("Staff"); }, null, "rooms-role"));
            if (zone == null || WhyNotSwap(r.kind, -1) == "" && WhyNotSwap(r.kind, 1) == "") return;
            foreach (int to in new[] { -1, 1 })
            {
                string why = WhyNotSwap(r.kind, to);
                var arrow = Hud.Btn(null, null, () => Trade(r, to), null, "rooms-swap");
                arrow.name = to < 0 ? "swap-left" : "swap-right";
                arrow.Add(new Drawing(20, (p, box) => Arrow(p, box, to)));
                arrow.EnableInClassList("off", why != null);
                row.Add(arrow);
            }
        }

        void Trade(RoomDef r, int side)
        {
            string why = WhyNotSwap(r.kind, side);
            if (why == "") why = side < 0 ? "Nothing to swap with on the street side" : "Nothing to swap with on this side";
            if (why != null) { Sfx.Play("no"); Hud.I.Toast(why); return; }
            var all = RoomOrder.Sorted(Hall);
            var other = RoomDefs.Of(all[all.FindIndex(z => z.room == r.kind.ToString()) + side]);
            Swap(r.kind, side);
            Sfx.Play("place");
            Hud.I.Toast($"The {InText(r.kind)} and the {InText(other.kind)} changed places", true);
            Fill();
        }

        void Click(RoomDef r, float width)
        {
            if (WhyNot(r, width) is { } why) { Sfx.Play("no"); Hud.I.Toast(why); return; }
            if (!Press(r, width)) { Fill(); return; }
            Sfx.Play("place");
            Hud.I.Toast($"The {InText(r.kind)} is ready. {r.next}".TrimEnd(), true);
            Fill();
        }

        static Color Paint(RoomDef r) => Palette.Get(r.paint);

        static Ico RoomIcon(RoomKind kind) => kind switch
        {
            RoomKind.Front => Ico.Door,
            RoomKind.Toilet => Ico.Drop,
            RoomKind.Bar => Ico.Glass,
            RoomKind.SlotHall => Ico.Seven,
            RoomKind.Vault => Ico.Shield,
            RoomKind.SecretEntrance => Ico.Out,
            RoomKind.Vip => Ico.Star,
            RoomKind.Stage => Ico.Bulb,
            _ => Ico.Room,
        };

        void Select(RoomKind kind, VisualElement plan)
        {
            selected = kind;
            foreach (var (k, c) in cardOf) if (c != null) c.EnableInClassList("selected", k == kind);
            plan?.MarkDirtyRepaint();
        }

        // ---------- çizim ----------
        static readonly Color Ink = new(.18f, .26f, .34f), Paper = new(.98f, .985f, .99f), Street = new(.78f, .81f, .84f), Empty = new(.87f, .89f, .91f);

        /// Planın ölçeği ve kayması: çizim de tıklama da aynı sayıları kullanır.
        static (float s, float x0, float y0, Rect h) PlanTransform(LayoutData hall, Rect box, float more)
        {
            var h = HallPlan.Hall(hall);
            const float road = 1.6f, pad = .35f;
            float bottom = h.yMin - HallPlan.Wall - HallPlan.Depth;
            float s = Mathf.Min(box.width / (h.width + more + road + pad * 2), box.height / (h.yMax - bottom + pad * 2));
            float x0 = (box.width - (h.width + more + road + pad * 2) * s) / 2 + (road + pad) * s;
            float y0 = (box.height - (h.yMax - bottom + pad * 2) * s) / 2 + pad * s;
            return (s, x0, y0, h);
        }

        /// Odanın planda kapladığı yer (dünya birimi): ön yüz şeridi, alınmış oda ya da görünen önizleme.
        static Rect? PlanLot(LayoutData hall, RoomDef r, Rect h, bool owned, bool lit, float previewWidth)
        {
            if (r.outside) return Rect.MinMaxRect(h.xMin - .62f, -1.9f, h.xMin - .12f, 1.9f);
            if (owned)
            {
                foreach (var z in hall.rooms) if (z.room == r.kind.ToString()) return HallPlan.Of(z);
                return null;
            }
            return lit ? Preview(r.kind, previewWidth) : (Rect?)null;
        }

        /// Planda tıklanan noktadaki oda: alınmış odalar, ön yüz ve alınmamış odaların açılacağı yer.
        public static RoomKind? PlanHit(LayoutData hall, IEnumerable<RoomDef> onSale, Rect box, Vector2 localPos, bool widerPreview = false)
        {
            if (hall == null || onSale == null) return null;
            var (s, x0, y0, h) = PlanTransform(hall, box, widerPreview ? WiderBy : 0);
            if (s <= 0) return null;
            var world = new Vector2(h.xMin + (localPos.x - x0) / s, h.yMax - (localPos.y - y0) / s);
            foreach (var z in hall.rooms)
                if (HallPlan.Of(z).Contains(world) && RoomDefs.Of(z) is { } owned) return owned.kind;
            var list = new List<RoomDef>();
            foreach (var r in onSale) list.Add(r);
            var front = Rect.MinMaxRect(h.xMin - .62f, -1.9f, h.xMin - .12f, 1.9f);
            foreach (var r in list) if (r.outside && front.Contains(world)) return r.kind;
            foreach (var r in list)
            {
                if (r.outside) continue;
                bool owned = false;
                foreach (var z in hall.rooms) if (z.room == r.kind.ToString()) { owned = true; break; }
                if (owned) continue;
                if (PlanLot(hall, r, h, false, true, 0) is { } lot && lot.Contains(world)) return r.kind;
            }
            return null;
        }

        /// Kuşbakışı plan: sokak solda, kapı sol duvarda, odalar altta. Renkler kartlardakiyle aynı, alınmamış yer soluk.
        void Plan(Painter2D p, Rect box)
        {
            float more = hoverWider && !IsWide ? WiderBy : 0;
            var (s, x0, y0, h) = PlanTransform(Hall, box, more);
            const float road = 1.6f, pad = .35f;
            float bottom = h.yMin - HallPlan.Wall - HallPlan.Depth;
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

            if (more > 0)
            {
                var far = new Rect(h.xMax, h.yMin, more, h.height);
                Fill(far, Color.Lerp(Empty, Palette.Get(Pal.Gold), .5f));
                Frame(far, Ink, 3);
            }
            Fill(h, Paper);
            // boş kalan ön kenar, üstünde alınanlar; alınmamış oda yalnız kartının üstündeyken ya da seçiliyken, açılacağı yerde görünür
            var strip = Rect.MinMaxRect(h.xMin, bottom, h.xMax, h.yMin);
            Fill(strip, Empty);
            Frame(strip, new Color(.6f, .66f, .72f), 3);
            foreach (var r in OnSale)
            {
                bool mine = Has(r.kind), lit = hover == r.kind || selected == r.kind;
                // binanın dışındaki ön yüz: kapının önündeki şerit
                var place = PlanLot(Hall, r, h, mine, lit, hoverSize);
                if (place is not { } lot) continue;
                var c = Paint(r);
                Fill(lot, mine ? c : Color.Lerp(Empty, c, lit ? .6f : .22f));
                Frame(lot, mine || lit ? Ink : new Color(.6f, .66f, .72f), mine ? 5 : 3);
                if (selected == r.kind) Frame(lot, Palette.Get(Pal.Gold), 6);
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

        static void Arrow(Painter2D p, Rect box, int side)
        {
            float s = box.width / 24, x = side < 0 ? 15 : 9, tip = side < 0 ? 8 : 16;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.lineWidth = 3.4f * s;
            p.BeginPath();
            p.MoveTo(new Vector2(x, 5) * s);
            p.LineTo(new Vector2(tip, 12) * s);
            p.LineTo(new Vector2(x, 19) * s);
            p.Stroke();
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
            public Drawing(float size, Action<Painter2D, Rect> draw, bool pick = false)
            {
                pickingMode = pick ? PickingMode.Position : PickingMode.Ignore;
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
