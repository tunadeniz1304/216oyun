using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Yıpranmanın ekranı: seçili eşyanın dayanıklılık çubuğu ve tamir düğmesi, mekân penceresinin altındaki bakım fonu, salondaki anahtar işaretleri.
    public partial class Wear
    {
        const string Uss = "UI/Tycoon/Wear";

        public override void BuildUI(TycoonHud hud) => WearMarks.Attach(hud, this, G);

        // ---------- seçili eşya ----------
        public override void ItemPanel(ItemData d, VisualElement panel)
        {
            asked = (0, 0); // panel yeniden çizildi: yarım kalan soru unutulur
            if (!ItemStats.Breaks(d.type)) return;
            int left = Durability(d);
            bool broken = IsBroken(d), worn = left < WearNumbers.BreaksUnder;

            // ruletin paneli ekran boyundadır: onda düğme çubuğun yanına, ihtimal başlığa sığar
            bool tight = IsWheel(d);

            var box = TycoonHud.Box("wear" + (broken ? " broken" : worn ? " worn" : "") + (tight ? " tight" : ""), panel);
            box.styleSheets.Add(Resources.Load<StyleSheet>(Uss));
            var text = TycoonHud.Box("wear-text", box);
            var head = TycoonHud.Box("wear-head", text);
            head.Add(Hud.Text(tight && worn ? State(d, broken, worn) : "Durability", "wear-name"));
            head.Add(Hud.Text(broken ? Broken : left + "%", "wear-value")); // yeni eşya da durabilir: "100%" ile "Broken" yan yana yazmasın (#680)
            var bar = TycoonHud.Box("wear-bar", text);
            TycoonHud.Box("wear-fill", bar).style.width = Length.Percent(broken ? 0 : left);
            TycoonHud.Box("wear-edge", bar).style.left = Length.Percent(WearNumbers.BreaksUnder); // arızanın başladığı yer
            // sağlam eşyada yazı yok: ne kadar yıprandığı ipucunda (#784)
            if (!tight && (broken || worn)) text.Add(Hud.Text(State(d, broken, worn), "wear-say"));
            else { box.pickingMode = PickingMode.Position; box.tooltip = State(d, broken, worn); }

            if (d.id == 0 || broken && HasTechnician || left >= 100 && !broken) return;
            string price = Lang.Money(RepairPrice(d));
            VisualElement repair = null;
            repair = Hud.Btn(Ico.Wrench, tight ? price : $"Repair for {price}", () => Click(d, repair), null, "wear-repair");
            repair.EnableInClassList("off", WhyNot(d) != null);
            box.Add(repair);

            // başka bekleyen de varsa hepsi buradan onarılır (#731); ruletin panelinde yer yok, orada mekân penceresindeki düğme kalır
            ForgetAll();
            if (tight || Repairable().Count < 2) return;
            VisualElement every = null;
            System.Action act = () => ClickEvery(every);
            every = Hud.Btn(Ico.Wrench, $"Repair all ({Lang.Money(RepairAllPrice())})", act, null, "wear-repair wear-repair-every");
            every.userData = act;
            every.EnableInClassList("off", WhyNotRepairAll() != null);
            box.Add(every);
        }

        void ClickEvery(VisualElement button)
        {
            int done = PressAll();
            if (done > 0) { Sfx.Play("place"); Hud.I?.Toast(done == 1 ? "Repaired 1 item" : $"Repaired {done} items", true); return; }
            if (!AskedAll) { Sfx.Play("no"); Hud.I?.Toast(WhyNotRepairAll() ?? "Not possible now"); return; }
            Sfx.Play("click");
            Confirm(button, RepairAllPrice());
        }

        /// Düğme bedeliyle sorar, altına geri alınmadığı yazılır.
        static void Confirm(VisualElement button, int price)
        {
            button.AddToClassList("ask");
            button.Q<Label>().text = $"Pay {Lang.Money(price)}?";
            var box = button.parent;
            if (box.parent.Q(className: "wear-undo") == null) box.parent.Insert(box.parent.IndexOf(box) + 1, Warning());
        }

        string State(ItemData d, bool broken, bool worn)
        {
            if (broken) return HasTechnician ? "Your technician will repair it." : "Out of use until repaired.";
            if (!worn) return $"Loses {NightlyWear}% every night. Breaks down often below {WearNumbers.BreaksUnder}%.";
            string chance = Mathf.RoundToInt(Chance(d) * 100) + "%";
            return IsWheel(d) ? $"Drift: {chance}" : $"Can break down tonight: {chance}";
        }

        /// Tamir geri alınmaz: ilk basış bedeliyle sorar, aynı eşyaya ikinci basış öder (Renovation.Press ile aynı). Bedel arada değiştiyse yeniden sorar.
        (int id, int price) asked;
        public bool Asked(ItemData d) => d.id != 0 && asked == (d.id, RepairPrice(d));
        /// true: tamir edildi. false: soruldu (Asked) ya da yapılamıyor (WhyNot).
        public bool Press(ItemData d)
        {
            bool sure = Asked(d);
            asked = (0, 0);
            if (d.id == 0 || WhyNot(d) != null) return false;
            if (sure) return Repair(d);
            asked = (d.id, RepairPrice(d));
            return false;
        }

        void Click(ItemData d, VisualElement button)
        {
            if (!Press(d))
            {
                if (!Asked(d)) { Sfx.Play("no"); Hud.I.Toast(WhyNot(d) ?? "Not possible now"); return; }
                Sfx.Play("click");
                Confirm(button, RepairPrice(d));
                return;
            }
            Sfx.Play("place");
            Hud.I.Toast($"The {ItemNames.InText(d)} is like new", true);
        }

        /// Tadilat ve oda sorularındaki uyarının aynısı (#638).
        static Label Warning()
        {
            var l = Hud.Text("This cannot be undone", "wear-undo");
            l.styleSheets.Add(Resources.Load<StyleSheet>(Uss));
            return l;
        }

        /// Toplu tamir geri alınmaz: ilk basış toplam bedeliyle sorar, ikinci basış öder. Sayı ya da bedel değiştiyse yeniden sorar.
        (int count, int price) askedAll;
        VisualElement lastRepairBar;
        public bool AskedAll => askedAll.count > 0 && askedAll == (Repairable().Count, RepairAllPrice());
        public void ForgetAll() => askedAll = (0, 0);
        /// > 0: tamir edilen eşya sayısı. 0: soruldu (AskedAll) ya da yapılamıyor (WhyNotRepairAll).
        public int PressAll()
        {
            var list = Repairable();
            int price = RepairAllPrice();
            bool sure = list.Count > 0 && askedAll == (list.Count, price);
            ForgetAll();
            if (WhyNotRepairAll() != null) return 0;
            if (sure) return RepairAll();
            askedAll = (list.Count, price);
            return 0;
        }

        /// Mekân penceresinin altında toplu tamir çubuğu: Repairable() listesini tek seferde onarır. Teknisyen varken yıpranmışlar için durur (#680).
        public void RepairBar(VisualElement bar)
        {
            if (bar == null) return;
            lastRepairBar = bar;
            bar.Clear();
            if (!bar.styleSheets.Contains(Resources.Load<StyleSheet>(Uss))) bar.styleSheets.Add(Resources.Load<StyleSheet>(Uss));
            var list = Repairable();
            if (list.Count == 0)
            {
                ForgetAll();
                bar.style.display = DisplayStyle.None;
                return;
            }
            bar.style.display = DisplayStyle.Flex;
            int broken = list.Count(IsBroken), worn = list.Count - broken, price = RepairAllPrice();
            string info = broken > 0 && worn > 0 ? $"{broken} broken, {worn} worn"
                : broken > 0 ? (broken == 1 ? "1 broken item" : $"{broken} broken items")
                : (worn == 1 ? "1 worn item" : $"{worn} worn items");
            bar.Add(Hud.Text(info, "wear-repair-info"));

            bool ask = AskedAll;
            if (ask) bar.Add(Warning());
            string why = WhyNotRepairAll();
            System.Action act = () => ClickAll(bar);
            var btn = Hud.Btn(Ico.Wrench, ask ? $"Pay {Lang.Money(price)}?" : $"Repair all ({Lang.Money(price)})", act, null, "wear-repair wear-repair-all");
            btn.userData = act;
            btn.EnableInClassList("ask", ask);
            btn.EnableInClassList("off", why != null);
            bar.Add(btn);
        }

        void ClickAll(VisualElement bar)
        {
            int done = PressAll();
            if (done == 0)
            {
                if (!AskedAll) { Sfx.Play("no"); Hud.I?.Toast(WhyNotRepairAll() ?? "Not possible now"); return; }
                Sfx.Play("click");
                RepairBar(bar);
                return;
            }
            Sfx.Play("place");
            Hud.I?.Toast(done == 1 ? "Repaired 1 item" : $"Repaired {done} items", true);
            RepairBar(bar);
        }

        // ---------- bakım fonu ----------
        /// Mekân penceresinin altındaki satır: ne kadar ödeneceği ve arızaya etkisi.
        public void FundRow(VisualElement row)
        {
            row.Clear();
            if (!row.styleSheets.Contains(Resources.Load<StyleSheet>(Uss))) row.styleSheets.Add(Resources.Load<StyleSheet>(Uss));
            var text = TycoonHud.Box("wear-fund-text", row);
            text.Add(Hud.Text("Maintenance fund", "wear-fund-name"));

            var options = TycoonHud.Box("wear-fund-opts", row);
            for (int i = 0; i < WearNumbers.Fund.Length; i++)
            {
                int level = i;
                var f = WearNumbers.Fund[i];
                var o = Hud.Text(f.share == 0 ? f.name : $"{f.name} {Lang.Money(FundCost(f))}", "opt");
                o.AddToClassList("wear-fund-opt");
                o.EnableInClassList("on", i == Level);
                o.pickingMode = PickingMode.Position;
                o.RegisterCallback<ClickEvent>(_ =>
                {
                    if (SetFund(level) is { } why) { Sfx.Play("no"); Hud.I.Toast(why); return; }
                    ForgetAll();
                    if (lastRepairBar != null) RepairBar(lastRepairBar);
                    Sfx.Play("click");
                    FundRow(row);
                });
                options.Add(o);
            }

            var side = TycoonHud.Box("wear-fund-side", row);
            side.Add(Hud.Text("Items wear out every night", "wear-fund-total"));
            // aynı işi yapanlar tek yazıda: üç teknisyen de satırı uzatmaz
            var why = G.Explain(Mod.Breakdown).GroupBy(l => l.why).Select(l => $"{l.Key} x{VenueStats.Number(l.Aggregate(1f, (all, x) => all * x.times))}").ToList();
            string total = $"Wear {NightlyWear}% a night, breakdowns x{VenueStats.Number(G.Value(Mod.Breakdown))}";
            row.pickingMode = PickingMode.Position; // satırın her yeri ipucunu açar
            row.tooltip = string.Join("\n", why.Prepend(total).Prepend("Paid nightly for fewer breakdowns."));
        }

        // ---------- sabah ----------
        /// Dün geceden kalan arızalar: teknisyenin tamir ettikleri ya da oyuncunun bakması gerekenler.
        void Say(List<ItemData> repaired)
        {
            if (!Hud.I || Hall == null) return;
            if (repaired.Count > 0) { Hud.I.Toast(repaired.Count == 1 ? $"Your technician repaired the {ItemNames.InText(repaired[0])}" : $"Your technician repaired {repaired.Count} things", true); return; }
            var broken = Hall.items.FindAll(IsBroken);
            if (broken.Count > 0) Hud.I.Toast(broken.Count == 1 ? $"The {ItemNames.InText(broken[0])} is broken. Click it to repair it." : $"{broken.Count} things are broken. Click the wrench to repair them.");
        }
    }
}
