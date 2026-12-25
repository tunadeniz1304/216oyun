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

        public override void BuildUI(TycoonHud hud)
        {
            hud.MenuButton(Ico.Wrench, "Venue", () => hud.Window("Venue", p =>
            {
                body = TycoonHud.Box("vs-body", TycoonHud.Scroll("vs-scroll", p), true);
                upkeep = TycoonHud.Box("wear-fund", p, true);
                repairs = TycoonHud.Box("wear-repair-bar", p, true);
                G.Find<Wear>()?.ForgetAll();
                G.Find<Renovation>()?.Forget();
                Fill();
            }, "VenueStats"));
            G.Changed += (_, _, _) => Fill();
            ZoneView.Attach(hud);
        }

        void Fill()
        {
            if (body?.panel == null || G.Venue == null) return;
            body.Clear();
            G.Find<Wear>()?.FundRow(upkeep);
            G.Find<Wear>()?.RepairBar(repairs);

            var left = TycoonHud.Box("vs-values", body);
            foreach (var v in Five) Value(left, v);
            left.Add(Hud.Text("Copies of an item add less Appeal. Items out of use add nothing.", "vs-note"));

            if (G.Find<Renovation>() is not { } works) return;
            var right = TycoonHud.Box("vs-works", body);
            foreach (var r in VenueNumbers.Renovations) Work(right, works, r);
            string total = works.PaidTotal > 0 ? $"Paid for renovations: {Lang.Money(works.PaidTotal)}. They" : "Renovations";
            right.Add(Hud.Text(total + " stay with the building. The next venue starts with its own.", "vs-note"));
        }

        void Value(VisualElement list, VenueValue v)
        {
            var card = TycoonHud.Box("vs-value", list);
            var head = TycoonHud.Box("vs-head", card);
            head.Add(Hud.Text(v.name, "vs-name"));
            head.Add(Hud.Text(Shown(v), "vs-total"));
            card.Add(Hud.Text(!Full(v) ? v.about : v.mod == Mod.Appeal ? "At the limit: more brings no guests." : "At the limit: more adds nothing.", "vs-about"));
            card.Add(Hud.Text(From(v), "vs-from"));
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
            if (r.appeal != 0) head.Add(Hud.Text($"Appeal {Signed(r.appeal)}", "vs-gain"));
            if (r.comfort != 0) head.Add(Hud.Text($"Comfort {Signed(r.comfort)}", "vs-gain"));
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
            if (Adds(d, Mod.Comfort) > 0 && Full(Five[1])) Line($"Comfort is at its limit of {NightNumbers.ComfortCeiling}. More adds nothing.", "vs-cost");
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
