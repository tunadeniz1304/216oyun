using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Personel penceresi (Team, Hire), masanın panelindeki krupiye satırı ve deneme düğmeleri.
    public class StaffPanel : GameSystem
    {
        TycoonHud hud;
        VisualElement window;   // pencerenin içi
        VisualElement section;  // seçili masanın panelindeki krupiye bölümü
        ItemData sectionItem;
        bool hiring, picking;
        Role role = Role.Dealer;
        int confirmFire, pickFor; // işten çıkarma onayı ve masa listesi açık olan kişi
        int trainFor; // eğitim onayı açık olan kişi

        Staff S => G.Find<Staff>();

        public override void BuildUI(TycoonHud h)
        {
            hud = h;
            h.MenuButton(Ico.People, "Staff", () => Open(false));
            var staff = S;
            if (staff != null) staff.Changed += () => { Redraw(); FillSection(); };
        }

        void Open(bool hire)
        {
            hiring = hire;
            confirmFire = pickFor = trainFor = 0;
            hud.Window("Staff", p =>
            {
                window = TycoonHud.Box("staff-body", p, true);
                Redraw();
            }, "Staff");
        }

        // ---------- pencere ----------
        void Redraw()
        {
            if (window?.panel == null) return;
            var old = window.Q<ScrollView>();
            var offset = old?.scrollOffset ?? default;
            window.Clear();

            var tabs = TycoonHud.Box("staff-tabs", window);
            tabs.Add(Button("Team", () => Show(false), !hiring ? "on tab" : "tab"));
            tabs.Add(Button("Hire", () => Show(true), hiring ? "on tab" : "tab"));
            TycoonHud.Box("staff-space", tabs);
            if (!hiring && S.Tables().Count > 0)
            {
                var fill = Button("Fill the tables", Fill, "fill");
                fill.EnableInClassList("off", S.EmptyTables().Count == 0);
                tabs.Add(fill);
            }
            tabs.Add(Hud.Text($"Wages tonight {Lang.Money(S.Wages)}", "staff-wages"));

            if (hiring) HireTab();
            else
            {
                var list = TeamTab();
                list.schedule.Execute(() => list.scrollOffset = offset);
            }
        }

        void Show(bool hire)
        {
            hiring = hire;
            confirmFire = pickFor = trainFor = 0;
            Redraw();
        }

        /// Boştaki krupiyeleri oturtur, açık kalan masa varsa kaç tane olduğunu söyler.
        void Fill()
        {
            confirmFire = pickFor = trainFor = 0;
            int seated = S.FillTables(), left = S.EmptyTables().Count;
            if (seated == 0) Sfx.Play("no");
            Hud.I.Toast(left == 0 ? "Every table has a dealer" : left == 1 ? "1 table still needs a dealer" : $"{left} tables still need a dealer", seated > 0);
        }

        ScrollView TeamTab()
        {
            var list = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            list.AddToClassList("staff-list");
            window.Add(list);
            if (S.All.Count == 0) list.Add(Hud.Text("Nobody works here yet.", "staff-empty"));

            foreach (var w in InOrder(S.All)) Row(list.contentContainer, w);
            return list;
        }

        /// Ekrandaki sıra: role göre, sonra işe giriş sırasıyla.
        internal static List<Worker> InOrder(IReadOnlyList<Worker> all)
        {
            var order = new List<Worker>(all);
            order.Sort((a, b) => Array.IndexOf(StaffTuning.Roles, a.Role) != Array.IndexOf(StaffTuning.Roles, b.Role)
                ? Array.IndexOf(StaffTuning.Roles, a.Role).CompareTo(Array.IndexOf(StaffTuning.Roles, b.Role))
                : a.id.CompareTo(b.id));
            return order;
        }
        /// Çalışanın listedeki işi: önce rolün adı, sonra çeşidi.
        public static string TitleOf(Worker w) => w.apprentice ? "Dealer, apprentice"
            : w.Role == Role.Singer ? $"{StaffTuning.Title(w.Role)}, {StaffTuning.Title(w).ToLowerInvariant()}" : StaffTuning.Title(w);

        void Row(VisualElement list, Worker w)
        {
            var row = TycoonHud.Box("staff-row", list);
            Portrait(row, w, "staff-face");

            var who = TycoonHud.Box("staff-who", row);
            who.Add(Hud.Text(w.name, "staff-name"));
            who.Add(Hud.Text(TitleOf(w), "staff-role"));

            Dots(row, "Skill", w.skill);
            Dots(row, "Loyalty", w.loyalty);
            row.Add(Hud.Text(Lang.Money(w.wage), "staff-pay"));

            var place = TycoonHud.Box("staff-place", row);
            if (w.Role == Role.Dealer)
                place.Add(Button(TableName(w.table) ?? "No table", () => { pickFor = pickFor == w.id ? 0 : w.id; confirmFire = 0; trainFor = 0; Redraw(); }, pickFor == w.id ? "on wide" : "wide"));

            if (w.skill < StaffTuning.MaxLevel)
                row.Add(Button("Train", () => { trainFor = trainFor == w.id ? 0 : w.id; confirmFire = pickFor = 0; Redraw(); }, trainFor == w.id ? "on train" : "train"));

            row.Add(Button(confirmFire == w.id ? "Sure?" : "Fire", () =>
            {
                trainFor = 0;
                if (confirmFire == w.id) { confirmFire = 0; S.Fire(w); return; }
                confirmFire = w.id;
                pickFor = 0;
                Redraw();
            }, confirmFire == w.id ? "danger sure fire" : "danger fire"));

            if (pickFor == w.id)
            {
                var options = TycoonHud.Box("staff-options", list);
                foreach (var d in S.Tables())
                {
                    var other = S.DealerOf(d.id);
                    string label = TableName(d.id) + (other != null && other != w ? $" ({other.name})" : "");
                    options.Add(Button(label, () => { pickFor = 0; S.Assign(w, d.id); }, w.table == d.id ? "on" : null));
                }
                options.Add(Button("No table", () => { pickFor = 0; S.Assign(w, 0); }, null));
            }
            if (trainFor == w.id && w.skill < StaffTuning.MaxLevel)
            {
                var bar = TycoonHud.Box("staff-train", list);
                int price = Staff.TrainPrice(w), next = Staff.NextWage(w);
                string why = S.WhyNotTrain(w);
                bar.Add(Hud.Text($"Skill {w.skill} to {w.skill + 1} · Wage {Lang.Money(w.wage)} to {Lang.Money(next)} a night", "staff-train-info"));
                var go = Button($"Train {Lang.Money(price)}", () =>
                {
                    if (S.WhyNotTrain(w) is { } reason) { Sfx.Play("no"); Hud.I.Toast(reason); return; }
                    trainFor = 0;
                    if (S.Train(w)) Hud.I.Toast($"{w.name} reached skill {w.skill}", true);
                }, "train-go");
                go.EnableInClassList("off", why != null);
                bar.Add(go);
                bar.Add(Button("Cancel", () => { trainFor = 0; Redraw(); }, null));
            }
        }

        void HireTab()
        {
            var roles = TycoonHud.Box("staff-roles", window);
            foreach (var r in StaffTuning.Roles)
            {
                string why = S.WhyLocked(r);
                bool locked = why != null && why != "You have enough";
                var b = TycoonHud.Box("staff-role-btn", roles, true);
                b.EnableInClassList("on", r == role);
                b.EnableInClassList("locked", locked);
                b.Add(Hud.Text(StaffTuning.Title(r), "staff-role-name"));
                b.Add(Hud.Text(why ?? $"{S.Count(r)} hired", "staff-role-why"));
                b.RegisterCallback<ClickEvent>(_ =>
                {
                    if (locked) { Sfx.Play("no"); Hud.I.Toast(why); return; }
                    Sfx.Play("click");
                    role = r;
                    Redraw();
                });
            }

            var job = TycoonHud.Box("staff-job", window);
            job.Add(Hud.Text(StaffTuning.About(role), "staff-about"));
            job.Add(Hud.Text(StaffTuning.Gain(role), "staff-gain"));

            var cards = TycoonHud.Box("staff-cards", window);
            var pool = S.Pool(role);
            if (pool.Count == 0) cards.Add(Hud.Text("No candidates left today.", "staff-empty"));
            for (int i = 0; i < pool.Count; i++)
            {
                int index = i;
                var w = pool[i];
                var card = TycoonHud.Box("staff-card", cards);
                Portrait(card, w, "staff-face-big");
                card.Add(Hud.Text(w.name, "staff-name"));
                if (w.Role == Role.Singer) card.Add(Hud.Text(StaffTuning.Title(w), "staff-role"));
                Dots(card, "Skill", w.skill);
                Dots(card, "Loyalty", w.loyalty);
                if (StaffTuning.CardNote(w.Role, w.skill) is { } note) card.Add(Hud.Text(note, "staff-card-note"));
                card.Add(Hud.Text($"{Lang.Money(w.wage)} a night", "staff-card-pay"));
                int fee = S.HireFee(w);
                string whyHire = S.WhyCannotHire(role, index);
                var hire = Button(fee > 0 ? $"Hire {Lang.Money(fee)}" : "Hire (free)", () =>
                {
                    if (S.WhyCannotHire(role, index) is { } why) { Sfx.Play("no"); Hud.I.Toast(why); return; }
                    var hired = S.Hire(role, index);
                    if (hired != null) Hud.I.Toast(TableName(hired.table) is { } at ? $"{hired.name} joins the team at {at}" : $"{hired.name} joins the team", true);
                }, "hire");
                hire.EnableInClassList("off", whyHire != null);
                card.Add(hire);
            }

            if (role == Role.Singer) StarRow();
            var foot = TycoonHud.Box("staff-foot", window);
            foot.Add(Button($"New candidates {Lang.Money(StaffTuning.RefreshPriceOf(G.Venue?.tier ?? 1))}", () =>
            {
                if (!S.Refresh(role)) { Sfx.Play("no"); Hud.I.Toast("Not enough cash"); }
            }, "refresh"));
        }

        /// Bir geceliğine ünlü şarkıcı (#427): ne getirdiği, ücreti ve tutma düğmesi.
        void StarRow()
        {
            if (G.Find<StarNight>() is not { } star) return;
            var row = TycoonHud.Box("staff-star", window);
            Portrait(row, StarNight.Person, "staff-face");
            var who = TycoonHud.Box("staff-star-who", row);
            who.Add(Hud.Text($"{StarNight.Name}, star singer", "staff-name"));
            who.Add(Hud.Text(StaffTuning.AboutStar, "staff-role"));
            string why = star.WhyNot();
            bool cancel = star.Booked && G.Phase == Phase.Day;
            row.Add(Hud.Text(star.Booked ? "Sings tonight" : star.Wait > 0 ? why : $"{Lang.Money(StarNumbers.Fee)} for one night", "staff-star-pay"));
            var button = Button(cancel ? "Cancel" : "Book for tonight", () =>
            {
                if (cancel ? !star.Cancel() : !star.Book()) { Sfx.Play("no"); Hud.I.Toast(star.WhyNot()); return; }
                Hud.I.Toast(cancel ? "Show cancelled, your cash is back" : $"{StarNight.Name} sings tonight", true);
                Redraw();
            }, cancel ? "danger book" : "book");
            button.EnableInClassList("off", !cancel && why != null);
            row.Add(button);
        }

        // ---------- ortak parçalar ----------
        static VisualElement Button(string text, Action act, string cls) => Hud.Btn(null, text, act, null, cls == null ? "staff-btn" : "staff-btn " + cls);

        internal static void Dots(VisualElement parent, string label, int value)
        {
            var box = TycoonHud.Box("staff-stat", parent);
            box.Add(Hud.Text(label, "staff-label"));
            var row = TycoonHud.Box("staff-dots", box);
            for (int i = 0; i < StaffTuning.MaxLevel; i++) TycoonHud.Box(i < value ? "staff-dot full" : "staff-dot", row);
        }

        /// "Blackjack 2"; masa yoksa null.
        string TableName(int id)
        {
            var tables = S.Tables();
            var d = tables.Find(t => t.id == id);
            if (d == null) return null;
            var same = tables.FindAll(t => t.type == d.type);
            string name = HouseEdge.Of(d.type).name; // eşya adları henüz Türkçe
            return same.Count > 1 ? $"{name} {same.IndexOf(d) + 1}" : name;
        }

        // ---------- yüzler ----------
        internal static void Portrait(VisualElement parent, Worker w, string cls) =>
            TycoonHud.Box(cls, parent).style.backgroundImage = Portraits.Of($"worker {w.role} {w.look} {w.who} {w.pianist}", w.MakeLook);

        // ---------- masanın paneli ----------
        public override void ItemPanel(ItemData d, VisualElement panel)
        {
            if (d.id != 0 && d.type == "bar" && S.OutOfUse(d) is { } why)
            {
                var note = Hud.Text("Closed: " + why.ToLowerInvariant(), "staff-seat-closed");
                note.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Staff"));
                panel.Insert(Mathf.Min(1, panel.childCount), note);
            }
            if (d.id == 0 || !Staff.NeedsDealer(d)) return;
            sectionItem = d;
            picking = false;
            section = new VisualElement();
            section.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Staff"));
            panel.Insert(Mathf.Min(1, panel.childCount), section); // başlığın hemen altında, ekrandan taşmasın
            FillSection(true);
        }

        void FillSection() => FillSection(false);

        void FillSection(bool first)
        {
            if (section == null || !first && section.panel == null) return;
            section.Clear();
            var d = sectionItem;
            var dealer = S.DealerOf(d.id);

            var head = TycoonHud.Box("staff-seat", section, true);
            head.Add(Hud.Text(dealer != null ? $"Dealer: {dealer.name}" : "Closed: no dealer", dealer != null ? "staff-seat-name" : "staff-seat-closed"));
            head.Add(Button(dealer != null ? "Change" : "Assign", () => { picking = !picking; FillSection(); }, picking ? "on small" : "small"));
            if (!picking) return;

            var options = TycoonHud.Box("staff-picks", section, true);
            bool any = false;
            foreach (var w in S.All)
            {
                if (w.Role != Role.Dealer) continue;
                any = true;
                string where = TableName(w.table) ?? "free";
                options.Add(Button($"{w.name}, skill {w.skill}, {where}", () => { picking = false; S.Assign(w, d.id); }, w.table == d.id ? "on pick" : "pick"));
            }
            if (dealer != null) options.Add(Button("No dealer", () => { picking = false; S.Assign(dealer, 0); }, "pick"));
            if (!any) options.Add(Button("Hire a dealer", () => { picking = false; role = Role.Dealer; hud.CloseWindow(); Open(true); }, "pick"));
        }

        // ---------- gece ve deneme ----------
        public override bool Clicked(PlacedItem item)
        {
            if (S.OutOfUse(item.data) is not { } why) return false;
            Sfx.Play("no");
            Hud.I.Toast(why);
            return true;
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Wage scale", () => $"x{StaffTuning.WageScaleOf(Role.Dealer, G.Venue?.tier ?? 1):0.#}, ad {Lang.Money(StaffTuning.RefreshPriceOf(G.Venue?.tier ?? 1))}");
            m.Button("Loyalty −1 (all)", () => { foreach (var w in S.All) S.AddLoyalty(w, -1); });
            m.Button("Loyalty +1 (all)", () => { foreach (var w in S.All) S.AddLoyalty(w, 1); });
            m.Button("Unpaid night", () => { var gone = S.Unpaid(); Hud.I.Toast(gone == null ? "Nobody left" : $"{gone.name} quit", true); });
            m.Button("Hire every role", () => { foreach (var r in StaffTuning.Roles) S.ForceHire(r); });
            m.Button("Train first worker", () =>
            {
                Worker target = null;
                foreach (var w in S.All) if (w.skill < StaffTuning.MaxLevel) { target = w; break; }
                if (target == null) { Hud.I.Toast("Everyone is at max skill"); return; }
                if (S.WhyNotTrain(target) is { } why) { Hud.I.Toast(why); return; }
                if (S.Train(target)) Hud.I.Toast($"{target.name} reached skill {target.skill} ({Lang.Money(target.wage)} a night)", true);
            });
        }
    }
}
