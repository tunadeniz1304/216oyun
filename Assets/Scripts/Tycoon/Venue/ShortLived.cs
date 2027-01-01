using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Kalıcı olmayan süsler (#983): çiçek kulesi yedi gecede solar, buz kuğu bir gecede erir. Ayaklı saat de saat başı buradan çalar.
    /// Mekânda geçen geceler eşyanın kendi yıpranma alanında durur (ItemData.wear): bozulmayan eşyada o alan boştur, yeni alan gerekmez.
    public class ShortLived : GameSystem
    {
        public const string Flowers = "flowertower", Swan = "iceswan", Clock = "grandclock";
        /// Çiçek kaç gece dayanır, yenilemek kaça?
        public const int FreshNights = 7, FreshPrice = 120;
        public const string Dry = "Wilted";

        static LayoutData Hall => Game.I?.Venue?.hall;
        /// Ekran eşyanın kopyasını sorabilir; solan, salondaki kaydıdır.
        static ItemData Real(ItemData d) => d.id == 0 ? d : Hall?.items.Find(i => i.id == d.id) ?? d;

        public static bool Wilted(ItemData d) => d.type == Flowers && d.wear >= FreshNights;
        /// Solan kule hiçbir şey katmaz.
        public override string OutOfUse(ItemData d) => Wilted(Real(d)) ? Dry : null;

        // ---------- gece sonu ----------
        public override void NightEnd(NightReport report)
        {
            if (Hall == null || G.OnBoat) return; // salon kapalıydı
            var melted = Hall.items.Where(d => d.type == Swan).ToList();
            if (melted.Count > 0)
            {
                Melt(melted);
                report.notes.Add(melted.Count == 1 ? "The ice swan melted." : "The ice swans melted.");
            }
            int dry = 0;
            foreach (var d in Hall.items)
            {
                if (d.type != Flowers || Wilted(d)) continue;
                d.wear++;
                if (!Wilted(d)) continue;
                Redraw(d);
                dry++;
            }
            if (dry > 0) report.notes.Add(dry == 1 ? "The flower tower wilted. Order fresh flowers by day." : $"{dry} flower towers wilted. Order fresh flowers by day.");
        }

        /// Eriyen kuğu bedelsiz gider: dükkân onu satılmış sayıp para vermez.
        void Melt(List<ItemData> gone)
        {
            var shop = G.Find<Shop>();
            foreach (var d in gone) shop?.Forget(d.id);
            if (World.I && World.I.data == Hall) World.I.RemoveAll(new HashSet<int>(gone.Select(d => d.id)));
            else Hall.items.RemoveAll(gone.Contains);
        }

        /// Solan ya da yenilenen kulenin modeli değişir.
        static void Redraw(ItemData d)
        {
            if (World.I && World.I.data == Hall && World.I.items.TryGetValue(d.id, out var p) && p) p.Set(d, p.transform.position, p.transform.rotation, false);
        }

        // ---------- çiçekçi ----------
        /// Gündüz neden yenilenemiyor? Yenilenebiliyorsa null.
        public string WhyNot(ItemData d)
        {
            if (G.Phase != Phase.Day) return "Only by day";
            if (!Wilted(Real(d))) return "Still fresh";
            return G.Cash < FreshPrice ? $"{Lang.Money(FreshPrice - G.Cash)} short" : null;
        }

        /// Parasını öder, çiçekler tazelenir. Geri alma listesindeki eski hâller de tazelenir: parası ödenen çiçek geri alınmaz.
        public bool Refresh(ItemData d)
        {
            if (d.id == 0 || d.type != Flowers || WhyNot(d) != null) return false;
            Renew(new List<int> { d.id });
            return true;
        }

        /// Salondaki solmuş kuleler (#1332).
        public static List<ItemData> AllWilted => Hall?.items.FindAll(Wilted) ?? new List<ItemData>();
        public static int AllPrice => AllWilted.Count * FreshPrice;
        /// Solmuşların hepsi neden birden yenilenemiyor? Yenilenebiliyorsa null.
        public string WhyNotAll()
        {
            if (G.Phase != Phase.Day) return "Only by day";
            if (AllWilted.Count == 0) return "Still fresh";
            return G.Cash < AllPrice ? $"{Lang.Money(AllPrice - G.Cash)} short" : null;
        }
        /// Solmuş kulelerin hepsini tek seferde yeniler, kaçını yenilediğini söyler.
        public int RefreshAll()
        {
            if (WhyNotAll() != null) return 0;
            var ids = AllWilted.Select(d => d.id).ToList();
            Renew(ids);
            return ids.Count;
        }

        void Renew(List<int> ids)
        {
            if (BuildController.I) BuildController.I.Cancel(); // elde taşınan eşya eski hâliyle geri konmasın
            var all = Hall.items.FindAll(i => ids.Contains(i.id));
            foreach (var d in all) d.wear = 0;
            if (World.I && World.I.data == Hall) World.I.Extend(l => { foreach (var old in l.items) if (ids.Contains(old.id)) old.wear = 0; });
            foreach (var d in all) Redraw(d);
            G.Add(Stat.Cash, -FreshPrice * all.Count, "Flowers");
        }

        public override void ItemPanel(ItemData d, VisualElement panel)
        {
            if (d.type != Flowers) return;
            int left = FreshNights - Real(d).wear;
            var line = Hud.Text(left <= 0 ? "Wilted. It adds nothing now." : left == 1 ? "Fresh for one more night" : $"Fresh for {left} more nights", left <= 0 ? "vs-cost" : "vs-adds");
            line.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/VenueStats"));
            panel.Add(line);
            if (d.id == 0 || left > 0) return;
            Order(panel, $"Fresh flowers for {Lang.Money(FreshPrice)}", FreshPrice, () => WhyNot(d), () => Refresh(d), "wear-repair");
            // başka solan da varsa hepsi buradan yenilenir (#1332)
            int count = AllWilted.Count, total = AllPrice;
            if (count > 1) Order(panel, $"Refresh all {count} for {Lang.Money(total)}", total, WhyNotAll, () => RefreshAll() > 0, "wear-repair flowers-all");
        }

        /// Çiçekçi düğmesi: ilk basış bedeliyle sorar, ikincisi öder.
        static void Order(VisualElement panel, string text, int price, System.Func<string> whyNot, System.Func<bool> pay, string cls)
        {
            VisualElement button = null;
            System.Action act = () =>
            {
                if (whyNot() is { } why) { Sfx.Play("no"); Hud.I?.Toast(why); return; }
                if (!button.ClassListContains("ask"))
                {
                    button.AddToClassList("ask");
                    button.Q<Label>().text = $"Sure? {Lang.Money(price)}";
                    return;
                }
                if (!pay()) return;
                Sfx.Play("place");
                Hud.I?.Toast("Fresh flowers are in", true);
            };
            button = Hud.Btn(null, text, act, null, cls);
            button.userData = act;
            button.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Wear"));
            button.EnableInClassList("off", whyNot() != null);
            panel.Add(button);
        }

        // ---------- ayaklı saat ----------
        int hour;
        public override void NightStart() => hour = G.Minutes / 60;
        /// Saat başı bir kez, kaç saat olursa olsun tek ses. Hızlı atlanan gecede susar.
        public override void Tick(float dt)
        {
            int now = G.Minutes / 60;
            if (now == hour) return;
            hour = now;
            if (!G.Skipping && !G.OnBoat && Hall != null && Hall.items.Exists(d => d.type == Clock)) Sfx.Play("chime");
        }

        public override void Dev(DevMenu m)
        {
            m.Button("Wilt the flower towers", () =>
            {
                if (Hall == null) return;
                foreach (var d in Hall.items) if (d.type == Flowers) { d.wear = FreshNights; Redraw(d); }
            });
            m.Button("Chime the clock", () => Sfx.Play("chime"));
        }
    }
}
