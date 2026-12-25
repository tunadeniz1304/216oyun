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
        public const string LoyaltyHint = "Low loyalty risks theft or quitting. Unpaid wages lower it.";

        bool hiring, picking;
        Role role = Role.Dealer;
        int confirmFire, pickFor; // işten çıkarma onayı ve masa listesi açık olan kişi
        int trainFor; // eğitim onayı açık olan kişi
        int confirmHire; // onay bekleyen aday w.id
        bool confirmRefresh; // New candidates onayı açık mı
        bool trainAll; // toplu eğitim onay çubuğu açık mı
        bool busy; // toplu eğitim sırasında ara Redraw çağrılarını bastırmak için
        bool testing; // EditMode testlerinde window.panel == null iken çizim için
        Staff hooked; // S.Changed aboneliğini tek seferlik tutmak için

        Staff S => G.Find<Staff>();

        void ResetPrompts() { confirmFire = pickFor = trainFor = confirmHire = 0; confirmRefresh = trainAll = false; }

        // Değişikliklere tek sefer bağlanır; toplu eğitim sırasında arada yeniden çizmez.
        void Hook(Staff staff)
        {
            if (staff == null || hooked == staff) return;
            hooked = staff;
            staff.Changed += () => { if (!busy) { Redraw(); FillSection(); } };
        }

        public override void BuildUI(TycoonHud h)
        {
            hud = h;
            h.MenuButton(Ico.People, "Staff", () => Open(false));
            Hook(S);
        }

        void Open(bool hire)
        {
            hiring = hire;
            testing = false;
            ResetPrompts();
            hud.Window("Staff", p =>
            {
                window = TycoonHud.Box("staff-body", p, true);
                Redraw();
            }, "Staff");
        }

        // ---------- pencere ----------
        void Redraw()
        {
            if (window == null || !testing && window.panel == null) return;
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
            if (!hiring && Trainable(S).Count > 0)
                tabs.Add(Button("Train all (+1)", () => { trainAll = !trainAll; confirmFire = pickFor = trainFor = 0; Redraw(); }, trainAll ? "on train-all" : "train-all"));
            tabs.Add(Hud.Text($"Wages tonight {Lang.Money(S.Wages)}", "staff-wages"));

            if (hiring) HireTab();
            else
            {
                var list = TeamTab();
                if (window.panel != null) list.schedule.Execute(() => list.scrollOffset = offset);
            }
        }

        void Show(bool hire)
        {
            hiring = hire;
            ResetPrompts();
            Redraw();
        }

        /// Boştaki krupiyeleri oturtur, açık kalan masa varsa kaç tane olduğunu söyler.
        void Fill()
        {
            ResetPrompts();
            int seated = S.FillTables(), left = S.EmptyTables().Count;
            if (seated == 0) Sfx.Play("no");
            Hud.I?.Toast(left == 0 ? "Every table has a dealer" : left == 1 ? "1 table still needs a dealer" : $"{left} tables still need a dealer", seated > 0);
        }

        ScrollView TeamTab()
        {
            var list = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            list.AddToClassList("staff-list");

            window.Add(Hud.Text($"Loyalty: {LoyaltyHint}", "staff-loyalty-note staff-team-loyalty"));
            if (trainAll && Trainable(S).Count > 0)
            {
                var bar = TycoonHud.Box("staff-train staff-train-all", window);
                var targets = Trainable(S);
                var (count, totalCost, wageDelta) = BulkTrainSummary(S);
                string whyAll = WhyNotTrainAll();
                var text = TycoonHud.Box("staff-train-text", bar);
                text.Add(Hud.Text($"Train {count} {(count == 1 ? "worker" : "workers")} (+1 skill) · Total {Lang.Money(totalCost)} · Wages +{Lang.Money(wageDelta)} a night", "staff-train-info"));
                if (targets.TrueForAll(w => w.Role == targets[0].Role))
                    text.Add(Hud.Text(StaffTuning.Gain(targets[0].Role), "staff-train-gain"));
                else
                    text.Add(Hud.Text("Each worker gains +1 skill and +1 loyalty.", "staff-train-gain"));
                var actions = TycoonHud.Box("staff-train-actions", bar);
                var go = Button($"Sure? Train all {Lang.Money(totalCost)}", () =>
                {
                    if (WhyNotTrainAll() is { } reason) { Sfx.Play("no"); Hud.I?.Toast(reason); return; }
                    int n = TrainAll();
                    if (n > 0) Hud.I?.Toast($"Trained {n} {(n == 1 ? "worker" : "workers")} (+1 skill)", true);
                }, "train-go ask");
                go.EnableInClassList("off", whyAll != null);
                actions.Add(go);
                actions.Add(Button("Cancel", () => { trainAll = false; Redraw(); }, "train-cancel"));
            }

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

        /// Toplu eğitime uygun çalışanlar: en yüksek seviyede olmayanlar.
        public static List<Worker> Trainable(Staff staff) =>
            staff == null ? new List<Worker>() : InOrder(staff.All).FindAll(w => w.skill < StaffTuning.MaxLevel);

        /// Toplu eğitimin özeti: kişi sayısı, toplam ücret ve gecelik maaş artışı.
        public static (int count, int cost, int wageIncrease) BulkTrainSummary(Staff staff)
        {
            int count = 0, cost = 0, wageIncrease = 0;
            foreach (var w in Trainable(staff))
            {
                count++;
                cost += Staff.TrainPrice(w);
                wageIncrease += Staff.NextWage(w) - w.wage;
            }
            return (count, cost, wageIncrease);
        }

        /// Toplu eğitim neden yapılamaz; yapılabilirse null.
        public string WhyNotTrainAll()
        {
            if (S == null) return "Nobody works here yet.";
            var targets = Trainable(S);
            if (targets.Count == 0) return "Everyone is at max skill";
            if (G.Phase != Phase.Day) return "Only by day";
            if (G.Find<FirstNight>()?.Guiding == true) return FirstNight.Later;
            int total = BulkTrainSummary(S).cost;
            return G.Cash < total ? $"{Lang.Money(total - G.Cash)} short" : null;
        }

        /// Uygun bütün çalışanları bir seviye eğitir, kaç kişinin eğitildiğini döndürür.
        public int TrainAll()
        {
            if (WhyNotTrainAll() != null) return 0;
            var targets = Trainable(S);
            busy = true;
            int trained = 0;
            try { foreach (var w in targets) if (S.Train(w)) trained++; }
            finally { busy = false; }
            ResetPrompts();
            Redraw();
            FillSection();
            return trained;
        }

        /// Çalışanın listedeki işi: önce rolün adı, sonra çeşidi.
        public static string TitleOf(Worker w) => w.apprentice ? "Dealer, apprentice"
            : w.Role == Role.Singer ? $"{StaffTuning.Title(w.Role)}, {StaffTuning.Title(w).ToLowerInvariant()}" : StaffTuning.Title(w);

        void Row(VisualElement list, Worker w)
        {
            var row = TycoonHud.Box("staff-row", list);
            Face(row, w, "staff-face");

            var who = TycoonHud.Box("staff-who", row);
            who.Add(Hud.Text(w.name, "staff-name"));
            who.Add(Hud.Text(TitleOf(w), "staff-role"));

            Dots(row, "Skill", w.skill);
            Dots(row, "Loyalty", w.loyalty);
            row.Add(Hud.Text(Lang.Money(w.wage), "staff-pay"));

            var place = TycoonHud.Box("staff-place", row);
            if (w.Role == Role.Dealer)
                place.Add(Button(TableName(w.table) ?? "No table", () => { pickFor = pickFor == w.id ? 0 : w.id; confirmFire = 0; trainFor = 0; trainAll = false; Redraw(); }, pickFor == w.id ? "on wide" : "wide"));

            if (w.skill < StaffTuning.MaxLevel)
                row.Add(Button("Train", () => { trainFor = trainFor == w.id ? 0 : w.id; confirmFire = pickFor = 0; trainAll = false; Redraw(); }, trainFor == w.id ? "on train" : "train"));

            row.Add(Button(confirmFire == w.id ? $"Fire {w.name}?" : "Fire", () =>
            {
                trainFor = 0;
                trainAll = false;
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
                var text = TycoonHud.Box("staff-train-text", bar);
                string loyaltyNote = StaffTuning.TrainLoyalty > 0 && w.loyalty < StaffTuning.MaxLevel ? $" · Loyalty +{StaffTuning.TrainLoyalty}" : "";
                text.Add(Hud.Text($"Skill {w.skill} to {w.skill + 1} · Wage {Lang.Money(w.wage)} to {Lang.Money(next)} a night{loyaltyNote}", "staff-train-info"));
                text.Add(Hud.Text(StaffTuning.Gain(w.Role), "staff-train-gain"));
                var actions = TycoonHud.Box("staff-train-actions", bar);
                var go = Button($"Train {Lang.Money(price)}", () =>
                {
                    if (S.WhyNotTrain(w) is { } reason) { Sfx.Play("no"); Hud.I?.Toast(reason); return; }
                    if (S.Train(w))
                    {
                        if (w.skill >= StaffTuning.MaxLevel) trainFor = 0;
                        Hud.I?.Toast($"{w.name} reached skill {w.skill}", true);
                        Redraw();
                    }
                }, "train-go");
                go.EnableInClassList("off", why != null);
                actions.Add(go);
                actions.Add(Button("Cancel", () => { trainFor = 0; Redraw(); }, "train-cancel"));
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
                    if (locked) { Sfx.Play("no"); Hud.I?.Toast(why); return; }
                    Sfx.Play("click");
                    role = r;
                    confirmHire = 0;
                    confirmRefresh = false;
                    Redraw();
                });
            }

            var job = TycoonHud.Box("staff-job", window);
            job.Add(Hud.Text(StaffTuning.About(role), "staff-about"));
            job.Add(Hud.Text(StaffTuning.Gain(role), "staff-gain"));
            job.Add(Hud.Text($"Loyalty: {LoyaltyHint}", "staff-loyalty-note"));

            var cards = TycoonHud.Box("staff-cards", window);
            var pool = S.Pool(role);
            if (pool.Count == 0) cards.Add(Hud.Text("No candidates left today.", "staff-empty"));
            for (int i = 0; i < pool.Count; i++)
            {
                int index = i;
                var w = pool[i];
                var card = TycoonHud.Box("staff-card", cards);
                Face(card, w, "staff-face-big");
                card.Add(Hud.Text(w.name, "staff-name"));
                if (w.Role == Role.Singer) card.Add(Hud.Text(StaffTuning.Title(w), "staff-role"));
                Dots(card, "Skill", w.skill);
                Dots(card, "Loyalty", w.loyalty);
                if (StaffTuning.CardNote(w.Role, w.skill) is { } note) card.Add(Hud.Text(note, "staff-card-note"));
                card.Add(Hud.Text($"{Lang.Money(w.wage)} a night", "staff-card-pay"));
                int fee = S.HireFee(w);
                string whyHire = S.WhyCannotHire(role, index);
                bool asking = confirmHire == w.id && whyHire == null;
                string hireText = fee > 0 ? (asking ? $"Sure? Hire {Lang.Money(fee)}" : $"Hire {Lang.Money(fee)}") : (asking ? "Sure? Hire (free)" : "Hire (free)");
                var hire = Button(hireText, () =>
                {
                    if (S.WhyCannotHire(role, index) is { } why) { Sfx.Play("no"); Hud.I?.Toast(why); return; }
                    if (confirmHire != w.id) { confirmHire = w.id; confirmRefresh = false; Redraw(); return; }
                    confirmHire = 0;
                    confirmRefresh = false;
                    var hired = S.Hire(role, index);
                    if (hired != null) Hud.I?.Toast(TableName(hired.table) is { } at ? $"{hired.name} joins the team at {at}" : $"{hired.name} joins the team", true);
                }, asking ? "hire ask" : "hire");
                hire.EnableInClassList("off", whyHire != null);
                card.Add(hire);
            }

            if (role == Role.Singer) StarRow();
            var foot = TycoonHud.Box("staff-foot", window);
            int refreshPrice = StaffTuning.RefreshPriceOf(G.Venue?.tier ?? 1);
            bool canRefresh = G.Cash >= refreshPrice;
            bool askRefresh = confirmRefresh && canRefresh;
            var refresh = Button(askRefresh ? $"Sure? Refresh {Lang.Money(refreshPrice)}" : $"New candidates {Lang.Money(refreshPrice)}", () =>
            {
                if (G.Cash < refreshPrice) { Sfx.Play("no"); Hud.I?.Toast("Not enough cash"); return; }
                if (!confirmRefresh) { confirmRefresh = true; confirmHire = 0; Redraw(); return; }
                confirmRefresh = false;
                if (!S.Refresh(role)) { Sfx.Play("no"); Hud.I?.Toast("Not enough cash"); Redraw(); }
            }, askRefresh ? "refresh ask" : "refresh");
            refresh.EnableInClassList("off", !canRefresh);
            foot.Add(refresh);
        }

        /// Bir geceliğine ünlü şarkıcı (#427): ne getirdiği, ücreti ve tutma düğmesi.
        void StarRow()
        {
            if (G.Find<StarNight>() is not { } star) return;
            var row = TycoonHud.Box("staff-star", window);
            Face(row, StarNight.Person, "staff-face");
            var who = TycoonHud.Box("staff-star-who", row);
            who.Add(Hud.Text($"{StarNight.Name}, star singer", "staff-name"));
            who.Add(Hud.Text(StaffTuning.AboutStar, "staff-role"));
            string why = star.WhyNot();
            bool cancel = star.Booked && G.Phase == Phase.Day;
            row.Add(Hud.Text(star.Booked ? "Sings tonight" : star.Wait > 0 ? why : $"{Lang.Money(StarNumbers.Fee)} for one night", "staff-star-pay"));
            var button = Button(cancel ? "Cancel" : "Book for tonight", () =>
            {
                confirmHire = 0;
                confirmRefresh = false;
                if (cancel ? !star.Cancel() : !star.Book()) { Sfx.Play("no"); Hud.I?.Toast(star.WhyNot()); return; }
                Hud.I?.Toast(cancel ? "Show cancelled, your cash is back" : $"{StarNight.Name} sings tonight", true);
                Redraw();
            }, cancel ? "danger book" : "book");
            button.EnableInClassList("off", !cancel && why != null);
            row.Add(button);
        }

        // ---------- ortak parçalar ----------
        static VisualElement Button(string text, Action act, string cls)
        {
            var b = Hud.Btn(null, text, act, null, cls == null ? "staff-btn" : "staff-btn " + cls);
            b.userData = act;
            return b;
        }

        /// EditMode testleri için pencereyi köksüz çizer.
        public VisualElement DrawForTest(bool hire = false)
        {
            Hook(S);
            testing = true;
            hiring = hire;
            ResetPrompts();
            window = TycoonHud.Box("staff-body", null, true);
            Redraw();
            return window;
        }

        internal static void Dots(VisualElement parent, string label, int value)
        {
            bool loyalty = label == "Loyalty";
            var box = TycoonHud.Box("staff-stat", parent, loyalty);
            if (loyalty) box.tooltip = LoyaltyHint;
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
        void Face(VisualElement parent, Worker w, string cls)
        {
            if (testing) TycoonHud.Box(cls, parent);
            else Portrait(parent, w, cls);
        }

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
            Hud.I?.Toast(why);
            return true;
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Wage scale", () => $"x{StaffTuning.WageScaleOf(Role.Dealer, G.Venue?.tier ?? 1):0.#}, ad {Lang.Money(StaffTuning.RefreshPriceOf(G.Venue?.tier ?? 1))}");
            m.Button("Loyalty −1 (all)", () => { foreach (var w in S.All) S.AddLoyalty(w, -1); });
            m.Button("Loyalty +1 (all)", () => { foreach (var w in S.All) S.AddLoyalty(w, 1); });
            m.Button("Unpaid night", () => { var gone = S.Unpaid(); Hud.I?.Toast(gone == null ? "Nobody left" : $"{gone.name} quit", true); });
            m.Button("Hire every role", () => { foreach (var r in StaffTuning.Roles) S.ForceHire(r); });
            m.Button("Train first worker", () =>
            {
                Worker target = null;
                foreach (var w in S.All) if (w.skill < StaffTuning.MaxLevel) { target = w; break; }
                if (target == null) { Hud.I?.Toast("Everyone is at max skill"); return; }
                if (S.WhyNotTrain(target) is { } why) { Hud.I?.Toast(why); return; }
                if (S.Train(target)) Hud.I?.Toast($"{target.name} reached skill {target.skill} ({Lang.Money(target.wage)} a night)", true);
            });
            m.Button("Train all (+1)", () =>
            {
                if (WhyNotTrainAll() is { } why) { Hud.I?.Toast(why); return; }
                int n = TrainAll();
                Hud.I?.Toast($"Trained {n} {(n == 1 ? "worker" : "workers")} (+1 skill)", true);
            });
        }
    }
}
