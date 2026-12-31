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
        bool look;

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
            body.EnableInClassList("brief", !look);
            upkeep.style.display = repairs.style.display = look ? DisplayStyle.None : DisplayStyle.Flex;
            if (look) { BrandPanel.Draw(body); return; }
            G.Find<Wear>()?.FundRow(upkeep);
            G.Find<Wear>()?.RepairBar(repairs);

            Upgrades(body);
        }

        void Upgrades(VisualElement parent)
        {
            var left = TycoonHud.Box("vs-values", parent);
            foreach (var v in Five) Value(left, v);
            StyleCard(left);
            G.Find<HouseWay>()?.Row(left);

            if (G.Find<Renovation>() is not { } works) return;
            var right = TycoonHud.Box("vs-works", parent);
            var head = TycoonHud.Box("vs-works-head", right);
            head.Add(Hud.Text($"Renovations: {Renovation.Done} / {VenueNumbers.Renovations.Length} done", "vs-works-sum"));
            foreach (var r in VenueNumbers.Renovations) CompactWork(right, works, r);
            string total = works.PaidTotal > 0 ? $"Paid for renovations: {Lang.Money(works.PaidTotal)}. They" : "Renovations";
            head.pickingMode = PickingMode.Position;
            head.tooltip = total + " stay with the building.";

            if (G.Find<MafiaRetaliation>() is { } mafia) MafiaProtection(right, mafia);
        }

        void MafiaProtection(VisualElement list, MafiaRetaliation mafia)
        {
            var head = TycoonHud.Box("vs-works-head", list);
            head.Add(Hud.Text("Street protection", "vs-works-sum"));

            ProtectionRow(list, "Steel shutter", $"Privacy +{MafiaNumbers.ShutterPrivacyBonus}, blocks {MafiaNumbers.ShutterMaxHits} drive-bys",
                mafia.Data.steelShutter, $"Installed ({mafia.Data.shutterHits}/{MafiaNumbers.ShutterMaxHits})",
                mafia.SteelShutterCost, () => mafia.BuySteelShutter());

            ProtectionRow(list, "Bouncer booth", $"Security +{MafiaNumbers.BoothSecurityBonus}, halves sledgehammer risk",
                mafia.Data.guardBooth, "Installed",
                mafia.GuardBoothCost, () => mafia.BuyGuardBooth());
        }

        void ProtectionRow(VisualElement list, string name, string about, bool owned, string ownedText, int price, System.Func<bool> buyAction)
        {
            var row = TycoonHud.Box("vs-work" + (owned ? " done" : ""), list, true);
            row.AddToClassList("compact");
            row.Add(Hud.Text(name, "vs-name"));
            TycoonHud.Box("vs-spacer", row);
            string why = owned ? null : G.Phase != Phase.Day ? "Only by day" : G.Cash < price ? $"{Lang.Money(price - G.Cash)} short" : null;
            row.tooltip = why != null ? $"{about}\n{why}" : about;
            if (owned)
            {
                row.Add(Hud.Text(ownedText, "vs-done"));
                return;
            }
            var buy = Hud.Btn(null, $"Buy for {Lang.Money(price)}", () =>
            {
                if (why != null) { Sfx.Play("no"); Hud.I.Toast(why); return; }
                if (!buyAction()) { Sfx.Play("no"); return; }
                Hud.I.Toast($"{name}: installed", true);
                Fill();
            }, null, "vs-buy compact");
            buy.EnableInClassList("off", why != null);
            row.Add(buy);
        }

        void Value(VisualElement list, VenueValue v)
        {
            var card = TycoonHud.Box("vs-value", list, true);
            var head = TycoonHud.Box("vs-head", card);
            var title = TycoonHud.Box("vs-title", head);
            var badge = TycoonHud.Box("vs-badge", title);
            badge.AddToClassList(v.badge);
            badge.Add(new Icon(v.icon, 22));
            title.Add(Hud.Text(v.name, "vs-name"));
            var pill = TycoonHud.Box("vs-pill", head);
            pill.AddToClassList(v.badge);
            pill.Add(Hud.Text(Shown(v), "vs-total"));
            string about = v.about;
            if (Full(v))
            {
                card.AddToClassList("full");
                bool appeal = v.mod == Mod.Appeal;
                card.Add(Hud.Text(appeal ? "Guests cannot be drawn any further" : "Guests cannot get more comfortable", "vs-full"));
                about = $"{(appeal ? "Limit for normal guests" : "Limit")}: {Limit(v)}, you have {Number(Total(v))}." + (appeal ? " New decor still raises Style." : "");
            }
            card.tooltip = about + "\n" + From(v);
            if (v.mod == Mod.Security && RobberyEvent.RiskLine(G) is { Length: > 0 } risk) card.tooltip += "\n" + risk;
        }

        void StyleCard(VisualElement list)
        {
            var (_, kinds) = StyleSummary(G);
            int stars = StyleStars(G);
            float factor = StyleFactor(G);
            var card = TycoonHud.Box("vs-value", list, true);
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
            string about = G.Venue.tier < 2 ? "Starts working at venue 2: whales, celebrities and reporters." : "Diverse decor draws more whales, celebrities and reporters.";
            card.tooltip = about + "\n" + (kinds == 0 ? "No decor yet" : $"{kinds} decor types, +{Mathf.RoundToInt((factor - 1) * 100)}% special visits");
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
                appeal != 0 ? $"Appeal {Signed(appeal)}" : null,
                comfort != 0 ? $"Comfort {Signed(comfort)}" : null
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
            int full = works.FullPrice(r);
            if (price < full) row.tooltip += $"\nWas {Lang.Money(full)}";
            if (ask) row.Add(Hud.Text("This cannot be undone", "vs-why"));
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
            if (!ShortLived.Wilted(d) && Effects(d) is { Length: > 0 } adds) Line(adds, "vs-adds");
            if (d.type is SlotFloor.Kiosk or SlotFloor.Change && d.id != 0 && SlotFloor.Cashier(G) is { } active && active.id != d.id)
                Line("Another machine already handles payouts.", "vs-cost");
            else if (ItemPacks.Does(d.type) is { } does) Line(does, "vs-adds");
            if (ClubMoneyNumbers.Income(d.type) > 0) Line(ClubMoneyNumbers.ExtraDecorHint, ItemShop.ExtraDecor(G, d) ? "vs-cost" : "vs-adds");
            if (d.type == "safe") Line("Robbers who get away take less of your cash. One safe is enough.", "vs-adds");
            if (RobberyEvent.BonusLine(G, d) is { } bonus) Line(bonus, Zones.SeesCash(G, d) ? "vs-adds" : "vs-cost");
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

        public override void BuildUI(TycoonHud hud)
        {
            G.Changed += (stat, _, _) => { if (stat == Stat.Cash && G.Phase == Phase.Day) Notice(); };
            if (World.I) World.I.Changed += PlaceTools;
        }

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
