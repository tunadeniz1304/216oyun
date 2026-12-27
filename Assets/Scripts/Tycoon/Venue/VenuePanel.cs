using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Mekân penceresi: solda beş değer, sağda beş tadilat, altta bakım fonu (Wear). Bir tadilat alınınca soldaki sayı hemen değişir.
    public partial class VenueStats
    {
        VisualElement body, upkeep, repairs;
        bool details, look; // pencere kısa kartlarla açılır, uzun yazılar ipucunda durur (#784)

        public override void BuildUI(TycoonHud hud)
        {
            hud.MenuButton(Ico.Venue, "Venue", () => hud.Window("Venue", p =>
            {
                look = false;
                Tabs(p[0]);
                body = TycoonHud.Box("vs-body", TycoonHud.Scroll("vs-scroll", p), true);
                upkeep = TycoonHud.Box("wear-fund", p, true);
                repairs = TycoonHud.Box("wear-repair-bar", p, true);
                G.Find<Wear>()?.ForgetAll();
                G.Find<Renovation>()?.Forget();
                Fill();
            }, "VenueStats"));
            G.Changed += (_, _, _) => { if (!look) Fill(); }; // görünüş paraya bakmaz, yazılan ad yarım kalmasın
            ZoneView.Attach(hud);
        }

        /// Pencerenin başlığındaki iki sekme: değerler ile tadilat, mekânın görünüşü (#683).
        void Tabs(VisualElement head)
        {
            var tabs = TycoonHud.Box("vs-tabs", null);
            head.Insert(1, tabs);
            VisualElement values = null, looks = null;
            values = Hud.Btn(null, "Upgrades", () => Show(false), null, "vs-tab");
            looks = Hud.Btn(null, "Look", () => Show(true), null, "vs-tab");
            tabs.Add(values);
            tabs.Add(looks);
            Mark();

            void Show(bool on) { look = on; Mark(); Fill(); }
            void Mark() { values.EnableInClassList("on", !look); looks.EnableInClassList("on", look); }
        }

        void Fill()
        {
            if (body?.panel == null || G.Venue == null) return;
            body.Clear();
            body.EnableInClassList("brief", !details && !look);
            upkeep.style.display = repairs.style.display = look ? DisplayStyle.None : DisplayStyle.Flex;
            if (look) { BrandPanel.Draw(body); return; }
            G.Find<Wear>()?.FundRow(upkeep);
            G.Find<Wear>()?.RepairBar(repairs);

            var left = TycoonHud.Box("vs-values", body);
            foreach (var v in Five) Value(left, v);
            StyleCard(left);
            G.Find<HouseWay>()?.Row(left);
            left.Add(Hud.Text("Copies of an item add less Appeal. Items out of use add nothing.", "vs-note"));

            if (G.Find<Renovation>() is not { } works) return;
            var right = TycoonHud.Box("vs-works", body);
            var head = TycoonHud.Box("vs-works-head", right);
            head.Add(Hud.Text($"Renovations: {Renovation.Done} / {VenueNumbers.Renovations.Length} done", "vs-works-sum"));
            head.Add(Hud.Btn(null, details ? "Summary" : "Details", () => { details = !details; Fill(); }, null, "vs-toggle"));
            foreach (var r in VenueNumbers.Renovations)
            {
                if (details) Work(right, works, r);
                else CompactWork(right, works, r);
            }
            string total = works.PaidTotal > 0 ? $"Paid for renovations: {Lang.Money(works.PaidTotal)}. They" : "Renovations";
            head.pickingMode = PickingMode.Position;
            head.tooltip = total + " stay with the building.";
            right.Add(Hud.Text(total + " stay with the building. The next venue starts with its own.", "vs-note"));
        }

        void Value(VisualElement list, VenueValue v)
        {
            var card = TycoonHud.Box("vs-value", list);
            var head = TycoonHud.Box("vs-head", card);
            var title = TycoonHud.Box("vs-title", head);
            var badge = TycoonHud.Box("vs-badge", title);
            badge.AddToClassList(v.badge);
            badge.Add(new Icon(v.icon, 22));
            title.Add(Hud.Text(v.name, "vs-name"));
            var pill = TycoonHud.Box("vs-pill", head);
            pill.AddToClassList(v.badge);
            pill.Add(Hud.Text(Shown(v), "vs-total"));
            card.Add(Hud.Text(!Full(v) ? v.about : v.mod == Mod.Appeal ? "At the limit for normal guests. New decor still raises Style." : "At the limit: more adds nothing.", "vs-about"));
            card.Add(Hud.Text(From(v), "vs-from"));
            if (v.mod == Mod.Security && RobberyEvent.RiskLine(G) is { Length: > 0 } risk) card.Add(Hud.Text(risk, "vs-from"));
            Tip(card);
        }

        /// Stil kartı: farklı dekor çeşidi ve özel müşteri çarpanı.
        void StyleCard(VisualElement list)
        {
            var (_, kinds) = StyleSummary(G);
            int stars = StyleStars(G);
            float factor = StyleFactor(G);
            var card = TycoonHud.Box("vs-value", list);
            card.AddToClassList("vs-style-card");
            var head = TycoonHud.Box("vs-head", card);
            var title = TycoonHud.Box("vs-title", head);
            var badge = TycoonHud.Box("vs-badge", title);
            badge.AddToClassList("style");
            badge.Add(new Icon(Ico.Star, 22));
            title.Add(Hud.Text("Style", "vs-name"));
            var pill = TycoonHud.Box("vs-pill", head);
            pill.AddToClassList("style");
            pill.Add(Hud.Text($"{stars} / {MaxStyleStars}", "vs-total"));
            card.Add(Hud.Text(G.Venue.tier < 2 ? "Starts working at venue 2: whales, celebrities and reporters." : "Diverse decor draws more whales, celebrities and reporters.", "vs-about"));
            card.Add(Hud.Text(kinds == 0 ? "No decor yet" : $"{kinds} decor types, +{Mathf.RoundToInt((factor - 1) * 100)}% special visits", "vs-from"));
            Tip(card);
        }

        /// Özette gizlenen açıklamalar kartın ipucunda okunur.
        void Tip(VisualElement card)
        {
            if (details) return;
            card.pickingMode = PickingMode.Position;
            card.tooltip = string.Join("\n", card.Query<Label>().ToList().Where(l => l.ClassListContains("vs-about") || l.ClassListContains("vs-from")).Select(l => l.text));
        }

        /// En büyük katkılar yazılır, kalanı tek parçada toplanır.
        string From(VenueValue v)
        {
            const int most = 4;
            var all = Sources(v);
            if (all.Count == 0) return "Nothing yet";
            string text = string.Join(", ", all.Take(most).Select(s => $"{s.why} {s.amount}".Replace(' ', '\u00A0'))); // ad ile sayısı aynı satırda kalsın
            return all.Count > most ? $"{text} and {all.Count - most} more" : text;
        }

        void Work(VisualElement list, Renovation works, RenovationDef r)
        {
            bool done = Renovation.Has(r.kind);
            string why = done ? null : works.WhyNot(r);
            var card = TycoonHud.Box("vs-work" + (done ? " done" : ""), list, true);
            var text = TycoonHud.Box("vs-text", card);
            var head = TycoonHud.Box("vs-line", text);
            head.Add(Hud.Text(r.name, "vs-name"));
            var (appeal, comfort) = works.Gives(r);
            if (appeal != 0) head.Add(Hud.Text($"Appeal {Signed(appeal)}{AtLimit(Mod.Appeal)}", "vs-gain"));
            if (comfort != 0) head.Add(Hud.Text($"Comfort {Signed(comfort)}{AtLimit(Mod.Comfort)}", "vs-gain"));
            text.Add(Hud.Text(r.about, "vs-about"));
            if (r.kind == RenovationKind.Electricity && Renovation.PowerNote() is { } note) text.Add(Hud.Text(note, "vs-warn"));

            var side = TycoonHud.Box("vs-side", card);
            if (done)
            {
                side.Add(Hud.Text("Done", "vs-done"));
                if (works.Paid(r.kind) is { } paid) Under($"Paid {Lang.Money(paid)}");
                return;
            }
            int price = works.Price(r);
            bool ask = why == null && works.Asked(r);
            var buy = Hud.Btn(null, $"Buy for {Lang.Money(price)}" + (ask ? "?" : ""), () => Click(works, r), null, "vs-buy");
            buy.EnableInClassList("off", why != null);
            buy.EnableInClassList("ask", ask);
            side.Add(buy);
            if (ask) why = "This cannot be undone";
            if (why != null) side.Add(Hud.Text(why, "vs-why"));
            else if (price < works.FullPrice(r)) Under($"Was {Lang.Money(works.FullPrice(r))}");

            void Under(string words)
            {
                var line = Hud.Text(words, "vs-why"); // Hud.Text tek sınıf alır
                line.AddToClassList("good");
                side.Add(line);
            }
        }

        /// Özetteki tadilat satırı: ad, katkı ve sağda durum ya da alım düğmesi. Açıklaması, eksiği ve eski fiyatı ipucunda.
        void CompactWork(VisualElement list, Renovation works, RenovationDef r)
        {
            bool done = Renovation.Has(r.kind);
            string why = done ? null : works.WhyNot(r);
            var row = TycoonHud.Box("vs-work" + (done ? " done" : ""), list, true);
            row.AddToClassList("compact");
            row.Add(Hud.Text(r.name, "vs-name"));
            var (appeal, comfort) = works.Gives(r);
            string gain = string.Join(" ", new[]
            {
                appeal != 0 ? $"Appeal {Signed(appeal)}{AtLimit(Mod.Appeal)}" : null,
                comfort != 0 ? $"Comfort {Signed(comfort)}{AtLimit(Mod.Comfort)}" : null
            }.Where(s => s != null));
            if (gain.Length > 0) row.Add(Hud.Text(gain, "vs-gain"));
            TycoonHud.Box("vs-spacer", row);
            string power = r.kind == RenovationKind.Electricity ? Renovation.PowerNote() : null;
            row.tooltip = string.Join("\n", new[] { r.about, power, why }.Where(s => s != null));
            if (done)
            {
                row.Add(Hud.Text("Done", "vs-done"));
                return;
            }
            int price = works.Price(r);
            bool ask = why == null && works.Asked(r);
            var buy = Hud.Btn(null, $"Buy for {Lang.Money(price)}" + (ask ? "?" : ""), () => Click(works, r), null, "vs-buy");
            buy.AddToClassList("compact");
            buy.EnableInClassList("off", why != null);
            buy.EnableInClassList("ask", ask);
            string say = ask ? "This cannot be undone" : why == null && price < works.FullPrice(r) ? $"Was {Lang.Money(works.FullPrice(r))}" : null;
            if (say != null)
            {
                var line = Hud.Text(say, "vs-why");
                line.EnableInClassList("good", !ask);
                row.Add(line);
            }
            row.Add(buy);
        }

        /// Seçili eşyanın panelinde, fiyatın altında: her gece ne yakar, mekâna ne katar? İkisi de alınmadan görünsün.
        public override void ItemPanel(ItemData d, VisualElement panel)
        {
            void Line(string text, string style)
            {
                var line = Hud.Text(text, style);
                line.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/VenueStats"));
                panel.Add(line);
            }
            if (G.Find<Costs>()?.PowerOf(d) is > 0 and var cost) Line($"Running cost: {Lang.Money(cost)} a night", "vs-cost");
            if (Effects(d) is { Length: > 0 } adds) Line(adds, "vs-adds");
            if (d.type == "safe") Line("Robbers who get away take less of your cash. One safe is enough.", "vs-adds");
            if (Adds(d, Mod.Comfort) > 0 && Full(Five[1])) Line($"Comfort is at its limit of {NightNumbers.ComfortCeiling(G.Venue.tier)}. More adds nothing.", "vs-cost");
            if (Zones.Note(G, d) is { } where) Line(where, Zones.Wasted(G, d) ? "vs-cost" : "vs-adds");
        }

        void Click(Renovation works, RenovationDef r)
        {
            G.Find<Wear>()?.ForgetAll();
            if (works.WhyNot(r) is { } why) { Sfx.Play("no"); Hud.I.Toast(why); return; }
            if (!works.Press(r)) { Fill(); return; }
            Sfx.Play("place");
            Hud.I.Toast($"{r.name}: done", true);
            Fill();
        }
    }

    /// Elektriksiz makine ve susuz lavabo: hangisi, neden ve ne yapmalı.
    public partial class Renovation
    {
        const string Where = "Fix it in the Venue window.";

        /// Eşya neden çalışmıyor, tek cümle. Elektrik ve su tamamsa null.
        public static string Trouble(ItemData d)
        {
            if (NeedsWater(d.type) && !Has(RenovationKind.Water)) return "No water: the building needs plumbing.";
            if (!IsMachine(d.type) || Powered(d)) return null;
            int n = Machines(d);
            return n > VenueNumbers.MachineLimit ? $"No power: this row has {n} machines, the old wiring runs {VenueNumbers.MachineLimit}." : $"No power: the old wiring already runs {VenueNumbers.MachineLimit} machines.";
        }

        /// Tadilat kartının altı: şu an kaç makine çalışıyor, hangileri kapalı. Söylenecek bir şey yoksa null.
        public static string PowerNote()
        {
            if (Hall == null || Has(RenovationKind.Electricity)) return null;
            int all = 0, on = 0;
            var off = new Dictionary<string, int>();
            foreach (var d in Hall.items)
            {
                int n = Machines(d);
                all += n;
                if (n == 0) continue;
                if (Powered(d)) on += n;
                else off[HouseEdge.Of(d.type).name] = off.GetValueOrDefault(HouseEdge.Of(d.type).name) + n;
            }
            if (off.Count > 0) return $"{on} of {all} machines run. No power: {string.Join(", ", off.Select(x => x.Value > 1 ? $"{x.Key} x{x.Value}" : x.Key))}.";
            return NoMachines ? "Not needed here: no gaming machines." : null;
        }

        /// Seçili eşyanın panelinde, başlığın hemen altında. Alırken de görünür: parası ödenmeden bilinsin.
        public override void ItemPanel(ItemData d, VisualElement panel)
        {
            if (Trouble(d) is not { } why) return;
            var note = Hud.Text($"{why} {Where}", "vs-trouble");
            note.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/VenueStats"));
            panel.Insert(Mathf.Min(1, panel.childCount), note);
        }

        // ---------- yeni konan makine ----------
        HashSet<int> known = new();

        public override void BuildUI(TycoonHud hud) => G.Changed += (stat, _, _) => { if (stat == Stat.Cash && G.Phase == Phase.Day) Notice(); };

        /// Alışverişten sonra elektriksiz kalan makine varsa söyler ve üstünde gösterir.
        void Notice()
        {
            var off = Off();
            int fresh = off.FirstOrDefault(id => !known.Contains(id));
            known = off;
            if (fresh == 0 || !Hud.I || Hall.items.Find(i => i.id == fresh) is not { } d) return;
            Hud.I.Toast(Trouble(d));
            if (World.I && World.I.items.TryGetValue(fresh, out var p) && StoryUI.I) StoryUI.I.Bubble(p.transform, p.built.height + .3f, Ico.BulbOff, 4);
        }
    }
}
