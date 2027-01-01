using System;
using System.Collections.Generic;
using System.Linq;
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
        public const string LoyaltyHint = "Unpaid wages lower loyalty. Dealers may steal. Others do less.";

        bool hiring, picking;
        readonly List<Worker> shown = new();
        Role role = Role.Dealer;
        int confirmFire, pickFor; // işten çıkarma onayı ve masa listesi açık olan kişi
        int trainFor; // eğitim onayı açık olan kişi
        int confirmHire; // onay bekleyen aday w.id
        bool confirmRefresh; // New candidates onayı açık mı
        bool trainAll; // toplu eğitim onay çubuğu açık mı
        Role? trainRole; // toplu eğitimde seçili rol filtresi; null: tüm kadro
        bool confirmBulkHire; // boş masalara toplu krupiye alımı onayı açık mı
        bool busy; // toplu eğitim sırasında ara Redraw çağrılarını bastırmak için
        bool testing; // EditMode testlerinde window.panel == null iken çizim için
        Staff hooked; // S.Changed aboneliğini tek seferlik tutmak için

        Staff S => G.Find<Staff>();

        bool confirmCrew, crewPage; // hazır ekip (#941): onayı ve sayfası açık mı
        bool ShowsCrew => crewPage && S.Crew.Count > 0;
        bool confirmStar; // ünlü şarkıcı 30.000 dolar: önce sorar (#650)
        void ResetPrompts() { confirmFire = pickFor = trainFor = confirmHire = 0; confirmRefresh = confirmBulkHire = confirmStar = confirmCrew = trainAll = false; trainRole = null; }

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
            h.MenuButton(Ico.Cap, "Staff", () => Open(false));
            Hook(S);
        }

        /// Team sekmesini açar (galeri ve F1).
        public void OpenTeam() => Open(false);
        void Open(bool hire)
        {
            hiring = hire;
            crewPage = false; // masadan "Hire a dealer" kendi rolünü açar
            testing = false;
            shown.Clear();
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

            if (G.Find<StaffTips>()?.Today is { } tip)
            {
                var speaker = S.All[0];
                var line = TycoonHud.Box("staff-tip", window);
                Face(line, speaker, "staff-face");
                line.Add(Hud.Text($"{speaker.name}: {tip}", "staff-bubble"));
            }

            var tabs = TycoonHud.Box("staff-tabs", window);
            tabs.Add(Button("Team", () => Show(false), !hiring ? "on tab" : "tab"));
            tabs.Add(Button("Hire", () => Show(true), hiring ? "on tab" : "tab"));
            TycoonHud.Box("staff-space", tabs);
            if (!hiring)
            {
                bool tables = S.EmptyTables().Count > 0, desks = S.EmptyWindows() > 0;
                bool hasTables = tables || S.Tables().Count > 0;
                if (hasTables || desks || S.Desks().Count > 0)
                {
                    string label = tables && desks ? "Fill all seats" : desks || !hasTables ? "Fill the cash desk" : "Fill the tables";
                    var fill = Button(label, Fill, "fill");
                    fill.EnableInClassList("off", !tables && !desks);
                    fill.SetEnabled(tables || desks);
                    tabs.Add(fill);
                }
            }
            if (!hiring && Trainable(S).Count > 0)
                tabs.Add(Button("Train all (+1)", () => { trainAll = !trainAll; if (!trainAll) trainRole = null; confirmFire = pickFor = trainFor = 0; Redraw(); }, trainAll ? "on train-all" : "train-all"));
            tabs.Add(Hud.Text($"Wages tonight {Lang.Money(S.Wages)}", "staff-wages"));

            string listClass = hiring ? "staff-hire-list" : "staff-list";
            if (hiring)
                HireTab(TycoonHud.Scroll(listClass, window));
            else { shown.Clear(); TeamTab(); }
            var current = window.Q<ScrollView>();
            if (window.panel != null && old != null && current != null && old.ClassListContains(listClass))
                current.schedule.Execute(() => current.scrollOffset = offset);
        }

        void Show(bool hire)
        {
            hiring = hire;
            crewPage = hire; // ekip geldiyse Hire onunla açılır
            ResetPrompts();
            Redraw();
        }

        /// Masa ve gişeleri tek seferde günceller.
        void Fill()
        {
            ResetPrompts();
            int seated;
            busy = true;
            try { seated = S.FillTables() + S.FillDesks(); }
            finally { busy = false; }
            Redraw();
            FillSection();
            int tables = S.EmptyTables().Count, desks = S.EmptyWindows();
            if (seated == 0) Sfx.Play("no");
            string message = tables > 0 && desks > 0 ? "Still need dealers and cashiers"
                : desks > 0 ? (desks == 1 ? "1 window still needs a cashier" : $"{desks} windows still need a cashier")
                : tables > 0 ? (tables == 1 ? "1 table still needs a dealer" : $"{tables} tables still need a dealer")
                : "All seats filled";
            Hud.I?.Toast(message, seated > 0);
        }

        void TeamTab()
        {
            if (G.Phase == Phase.Day && G.Cash < S.Wages)
            {
                string warning = "You cannot pay tonight's wages. Loyalty will drop.";
                // Maaştan sonra sadakati 1 olan ilk kişi ayrılabilir.
                foreach (var w in S.All)
                    if (w.loyalty <= 2) { warning += $" {w.name} may quit."; break; }
                window.Add(Hud.Text(warning, "staff-warning staff-unpaid"));
            }
            if (trainAll && Trainable(S).Count > 0)
            {
                if (trainRole is { } active && Trainable(S, active).Count == 0) trainRole = null;
                var bar = TycoonHud.Box("staff-train staff-train-all", window);
                var allRoles = TrainableRoles(S);
                if (allRoles.Count > 1)
                {
                    var filterRow = TycoonHud.Box("staff-train-roles", bar);
                    int allCount = Trainable(S).Count;
                    filterRow.Add(Button($"All staff ({allCount})", () => { trainRole = null; Redraw(); }, trainRole == null ? "on train-role" : "train-role"));
                    foreach (var (r, rCount) in allRoles)
                    {
                        var picked = r;
                        string chip = rCount == 1 ? $"{StaffTuning.Title(r)} (1)" : $"{RolePlural(r)} ({rCount})";
                        filterRow.Add(Button(chip, () => { trainRole = picked; Redraw(); }, trainRole == picked ? "on train-role" : "train-role"));
                    }
                }

                var targets = Trainable(S, trainRole);
                var (count, totalCost, wageDelta) = BulkTrainSummary(S, trainRole);
                string whyAll = WhyNotTrainAll(trainRole);
                string whoText = trainRole is { } sel ? RoleWord(sel, count) : (count == 1 ? "worker" : "workers");
                string confirmTarget = trainRole is { } selBtn ? RoleWord(selBtn, count) : "all";

                var row = TycoonHud.Box("staff-train-row", bar);
                var text = TycoonHud.Box("staff-train-text", row);
                text.Add(Hud.Text($"Train {count} {whoText} (+1 skill) · Total {Lang.Money(totalCost)} · Wages +{Lang.Money(wageDelta)} a night", "staff-train-info"));
                text.Add(Hud.Text(BulkTrainShort(targets), "staff-train-gain"));
                Hint(row, BulkTrainGain(targets));
                var actions = TycoonHud.Box("staff-train-actions", row);
                var selectedFilter = trainRole;
                var go = Button($"Sure? Train {confirmTarget} {Lang.Money(totalCost)}", () =>
                {
                    if (WhyNotTrainAll(selectedFilter) is { } reason) { Sfx.Play("no"); Hud.I?.Toast(reason); return; }
                    int n = TrainAll(selectedFilter);
                    if (n > 0)
                    {
                        string doneWho = selectedFilter is { } doneRole ? RoleWord(doneRole, n) : (n == 1 ? "worker" : "workers");
                        Hud.I?.Toast($"Trained {n} {doneWho} (+1 skill)", true);
                    }
                }, "train-go ask");
                go.EnableInClassList("off", whyAll != null);
                actions.Add(go);
                actions.Add(Button("Cancel", () => { trainAll = false; trainRole = null; Redraw(); }, "train-cancel"));
            }

            var list = TycoonHud.Scroll("staff-list", window);
            if (S.All.Count == 0) list.Add(Hud.Text("Nobody works here yet.", "staff-empty"));

            var grid = TycoonHud.Box("staff-grid", list);
            foreach (var w in InOrder(S.All)) Row(grid, w);
            KeeperRow(grid);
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

        /// Toplu eğitime uygun çalışanlar: en yüksek seviyede olmayanlar (isteğe bağlı rol filtresiyle).
        public static List<Worker> Trainable(Staff staff) => Trainable(staff, null);
        public static List<Worker> Trainable(Staff staff, Role? filter) =>
            staff == null ? new List<Worker>() : InOrder(staff.All).FindAll(w => w.skill < StaffTuning.MaxLevel && (filter == null || w.Role == filter.Value));

        /// Eğitilebilecek çalışanı olan roller, ekrandaki sırayla.
        public static List<(Role role, int count)> TrainableRoles(Staff staff)
        {
            var result = new List<(Role role, int count)>();
            if (staff == null) return result;
            var all = Trainable(staff);
            foreach (var r in StaffTuning.Roles)
            {
                int n = all.FindAll(w => w.Role == r).Count;
                if (n > 0) result.Add((r, n));
            }
            return result;
        }

        /// Toplu eğitimin özeti: kişi sayısı, toplam ücret ve gecelik maaş artışı.
        public static (int count, int cost, int wageIncrease) BulkTrainSummary(Staff staff) => BulkTrainSummary(staff, null);
        public static (int count, int cost, int wageIncrease) BulkTrainSummary(Staff staff, Role? filter)
        {
            int count = 0, cost = 0, wageIncrease = 0;
            foreach (var w in Trainable(staff, filter))
            {
                count++;
                cost += Staff.TrainPrice(w);
                wageIncrease += Staff.NextWage(w) - w.wage;
            }
            return (count, cost, wageIncrease);
        }

        /// Rolün çoğul İngilizce adı.
        public static string RolePlural(Role r) => r == Role.Doorman ? "Doormen" : StaffTuning.Title(r) + "s";

        /// Sayıya göre küçük harfli rol adı ("dealer" / "dealers", "doorman" / "doormen").
        static string RoleWord(Role r, int count) => (count == 1 ? StaffTuning.Title(r) : RolePlural(r)).ToLowerInvariant();

        /// Satırın her yeri ipucunu açar.
        static void Hint(VisualElement e, string text) { e.pickingMode = PickingMode.Position; e.tooltip = text; }

        /// Toplu eğitimin kısa cümlesi. Sayıları BulkTrainGain yazar, üzerine gelince görünür.
        public static string BulkTrainShort(IReadOnlyList<Worker> targets) =>
            targets == null || targets.Count == 0 ? "" : targets.All(w => w.Role == targets[0].Role) ? StaffTuning.GainShort(targets[0].Role) : "Everyone gets better at their job";

        /// Toplu eğitimde gösterilecek kazanç ve gerçek sadakat artışı satırı.
        public static string BulkTrainGain(IReadOnlyList<Worker> targets)
        {
            if (targets == null || targets.Count == 0) return "";
            int total = targets.Count;
            int loyaltyGain = 0;
            if (StaffTuning.TrainLoyalty > 0)
                foreach (var w in targets) if (w.loyalty < StaffTuning.MaxLevel) loyaltyGain++;

            bool sameRole = true;
            var firstRole = targets[0].Role;
            for (int i = 1; i < total; i++) if (targets[i].Role != firstRole) { sameRole = false; break; }

            if (sameRole)
            {
                string gain = StaffTuning.Gain(firstRole);
                if (StaffTuning.TrainLoyalty <= 0) return gain;
                if (loyaltyGain == 0) return $"{gain} · Loyalty already at max.";
                if (loyaltyGain == total)
                    return total == 1
                        ? $"{gain} · Loyalty +{StaffTuning.TrainLoyalty}."
                        : $"{gain} · Loyalty +{StaffTuning.TrainLoyalty} each.";
                return $"{gain} · Loyalty +{StaffTuning.TrainLoyalty} for {loyaltyGain} of {total} ({total - loyaltyGain} at max).";
            }

            if (StaffTuning.TrainLoyalty <= 0) return "Each worker gains +1 skill.";
            if (loyaltyGain == 0) return "Each worker gains +1 skill. Loyalty already at max.";
            if (loyaltyGain == total) return $"Each worker gains +1 skill and +{StaffTuning.TrainLoyalty} loyalty.";
            return $"Each worker gains +1 skill. Loyalty +{StaffTuning.TrainLoyalty} for {loyaltyGain} of {total} ({total - loyaltyGain} at max).";
        }

        /// Toplu eğitim neden yapılamaz; yapılabilirse null.
        public string WhyNotTrainAll() => WhyNotTrainAll(null);
        public string WhyNotTrainAll(Role? filter)
        {
            if (S == null) return "Nobody works here yet.";
            var targets = Trainable(S, filter);
            if (targets.Count == 0) return "Everyone is at max skill";
            if (G.Phase != Phase.Day) return "Only by day";
            if (G.Find<FirstNight>()?.Guiding == true) return FirstNight.Later;
            int total = BulkTrainSummary(S, filter).cost;
            return G.Cash < total ? $"{Lang.Money(total - G.Cash)} short" : null;
        }

        /// Uygun çalışanları (veya seçili roldekileri) bir seviye eğitir, kaç kişinin eğitildiğini döndürür.
        public int TrainAll() => TrainAll(null);
        public int TrainAll(Role? filter)
        {
            if (WhyNotTrainAll(filter) != null) return 0;
            var targets = Trainable(S, filter);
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
            : w.crew != 0 ? StaffTuning.Title(w) + ", crew"
            : w.Role == Role.Singer ? $"{StaffTuning.Title(w.Role)}, {StaffTuning.Title(w).ToLowerInvariant()}" : StaffTuning.Title(w);

        /// Gece çalışanın ne yaptığını gösteren rozet (#783): pencere açıkken yarım saniyede bir yenilenir. Gündüz görünmez.
        static void Doing(VisualElement parent, Func<StaffFloor.Doing?> ask)
        {
            var badge = Hud.Text("", "staff-doing"); parent.Add(badge);
            void Show()
            {
                var now = ask(); badge.style.display = now == null ? DisplayStyle.None : DisplayStyle.Flex;
                if (now is not { } d) return;
                badge.text = d.ToString(); badge.EnableInClassList("busy", d == StaffFloor.Doing.Busy); badge.EnableInClassList("active", d == StaffFloor.Doing.Active);
            }
            Show(); badge.schedule.Execute(Show).Every(500);
        }

        static Icon RoleIcon(Role role, int size)
        {
            var icon = new Icon(role switch
            {
                Role.Dealer => Ico.Tables, Role.Guard => Ico.Shield, Role.Waiter => Ico.Glass,
                Role.Janitor => Ico.Litter, Role.Technician => Ico.Wrench, Role.Bartender => Ico.Bottle,
                Role.Doorman => Ico.Door, Role.Manager => Ico.Cap, Role.Accountant => Ico.Book,
                Role.Singer => Ico.Stage, Role.Pianist => Ico.Note, Role.Cashier => Ico.Till,
                _ => Ico.People
            }, size);
            icon.AddToClassList("staff-role-icon");
            return icon;
        }

        /// Çay ocağıyla gelen çaycı: maaşı, puanı yoktur, atanmaz ve kovulmaz; yalnız salonda kimin çalıştığı görünsün.
        void KeeperRow(VisualElement list)
        {
            var tea = G.Find<TeaService>(); if (tea == null || !tea.HasKeeper) return;
            var row = TycoonHud.Box("staff-row", list);
            var face = TycoonHud.Box("staff-face-big", row);
            if (!testing) face.style.backgroundImage = Portraits.Of("tea keeper", TeaService.KeeperLook);
            var teaIcon = new Icon(Ico.Tea, 36);
            teaIcon.AddToClassList("staff-role-icon");
            row.Add(teaIcon);
            var who = TycoonHud.Box("staff-who", row);
            who.Add(Hud.Text("Tea keeper", "staff-name")); Doing(who, () => tea.KeeperDoing);
            row.Add(Hud.Text("Comes with the tea stove. No wage.", "staff-role"));
        }

        void Row(VisualElement list, Worker w)
        {
            var row = TycoonHud.Box("staff-row", list);
            Face(row, w, "staff-face-big");
            row.Add(RoleIcon(w.Role, 36));

            var who = TycoonHud.Box("staff-who", row);
            who.Add(Hud.Text(w.name, "staff-name"));
            who.Add(Hud.Text(TitleOf(w), "staff-role"));
            Doing(who, () => StaffFloor.DoingOf(w));

            row.Add(Hud.Text(Lang.Money(w.wage), "staff-pay"));
            Ratings(row, who, w);

            var place = TycoonHud.Box("staff-place", row);
            if (w.Role == Role.Dealer)
                place.Add(Button(TableName(w.table) ?? "No table", () => { pickFor = pickFor == w.id ? 0 : w.id; confirmFire = 0; trainFor = 0; trainAll = false; trainRole = null; Redraw(); }, pickFor == w.id ? "on wide" : "wide"));
            else if (w.Role == Role.Cashier)
                place.Add(Button(DeskName(w.table) ?? "No desk", () => { pickFor = pickFor == w.id ? 0 : w.id; confirmFire = 0; trainFor = 0; trainAll = false; trainRole = null; Redraw(); }, pickFor == w.id ? "on wide" : "wide"));
            else if (w.Role == Role.Guard && SecurityRoom.DeskOf(G) is { } cameras)
            {
                int target = S.Watching(w) ? 0 : cameras.id;
                place.Add(Button(target == 0 ? "Send to floor" : "Send to camera desk", () => S.Assign(w, target), "wide"));
            }

            var controls = TycoonHud.Box("staff-controls", row);
            if (w.skill < StaffTuning.MaxLevel)
                controls.Add(Button("Train", () => { trainFor = trainFor == w.id ? 0 : w.id; confirmFire = pickFor = 0; trainAll = false; trainRole = null; Redraw(); }, trainFor == w.id ? "on train" : "train"));

            controls.Add(Button(confirmFire == w.id ? S.Mates(w).Count > 0 ? "Fire all three?" : $"Fire {w.name}?" : "Fire", () =>
            {
                trainFor = 0;
                trainAll = false;
                trainRole = null;
                if (confirmFire == w.id) { confirmFire = 0; S.Fire(w); return; }
                confirmFire = w.id;
                pickFor = 0;
                Redraw();
            }, confirmFire == w.id ? "danger sure fire" : "danger fire"));

            if (pickFor == w.id && w.Role == Role.Cashier)
            {
                var options = TycoonHud.Box("staff-options", row);
                foreach (var d in S.Desks())
                    options.Add(Button($"{DeskName(d.id)} ({S.CashiersOf(d.id).Count} of {Staff.Windows(d)})", () => { pickFor = 0; trainAll = false; trainRole = null; S.Assign(w, d.id); }, w.table == d.id ? "on" : null));
                options.Add(Button("No desk", () => { pickFor = 0; trainAll = false; trainRole = null; S.Assign(w, 0); }, null));
            }
            else if (pickFor == w.id)
            {
                var options = TycoonHud.Box("staff-options", row);
                foreach (var d in S.Tables())
                {
                    var others = string.Join(", ", S.DealersOf(d.id).Where(x => x != w).Select(x => x.name));
                    string label = TableName(d.id) + (others.Length > 0 ? $" ({others})" : "");
                    options.Add(Button(label, () => { pickFor = 0; trainAll = false; trainRole = null; S.Assign(w, d.id); }, w.table == d.id ? "on" : null));
                }
                options.Add(Button("No table", () => { pickFor = 0; trainAll = false; trainRole = null; S.Assign(w, 0); }, null));
            }
            if (trainFor == w.id && w.skill < StaffTuning.MaxLevel)
            {
                var bar = TycoonHud.Box("staff-train", row);
                int price = Staff.TrainPrice(w), next = Staff.NextWage(w);
                string why = S.WhyNotTrain(w);
                var text = TycoonHud.Box("staff-train-text", bar);
                string loyaltyNote = StaffTuning.TrainLoyalty > 0 && w.loyalty < StaffTuning.MaxLevel ? $" · Loyalty +{StaffTuning.TrainLoyalty}" : "";
                text.Add(Hud.Text($"Skill {w.skill} to {w.skill + 1} · Wage {Lang.Money(w.wage)} to {Lang.Money(next)} a night{loyaltyNote}", "staff-train-info"));
                text.Add(Hud.Text(StaffTuning.GainShort(w.Role), "staff-train-gain"));
                Hint(bar, StaffTuning.Gain(w.Role));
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

        void HireTab(VisualElement window)
        {
            var roles = TycoonHud.Box("staff-roles", window);
            foreach (var r in StaffTuning.Roles)
            {
                string why = S.WhyLocked(r);
                bool full = why == "You have enough";
                bool locked = why != null && !full;
                int count = S.Count(r);
                var b = TycoonHud.Box("staff-role-btn", roles, true);
                b.EnableInClassList("on", r == role && !ShowsCrew);
                b.EnableInClassList("locked", locked);
                b.Add(RoleIcon(r, 34));
                var words = TycoonHud.Box("staff-role-words", b);
                var title = TycoonHud.Box("staff-role-title", words);
                title.Add(Hud.Text(StaffTuning.Title(r), "staff-role-name"));
                title.Add(Hud.Text(count.ToString(), "staff-role-why staff-role-count"));
                if (full) title.Add(Hud.Text("✓", "staff-role-why staff-role-status"));
                else if (locked) words.Add(Hud.Text(why, "staff-role-why staff-role-status"));
                if (!locked && count > 0) b.tooltip = $"{count} hired";
                b.RegisterCallback<ClickEvent>(_ =>
                {
                    if (locked) { Sfx.Play("no"); Hud.I?.Toast(why); return; }
                    Sfx.Play("click");
                    role = r;
                    crewPage = false;
                    confirmHire = 0;
                    confirmRefresh = false;
                    confirmBulkHire = confirmStar = confirmCrew = false;
                    Redraw();
                });
            }

            if (S.Crew.Count > 0) CrewTab(roles);
            for (int i = roles.childCount % 4; i > 0 && i < 4; i++) TycoonHud.Box("staff-role-gap", roles); // son sıra soldan dizilsin
            if (ShowsCrew) { CrewCards(window); return; }

            var job = TycoonHud.Box("staff-job", window);
            job.Add(Hud.Text(StaffTuning.About(role), "staff-about"));
            job.Add(Hud.Text(StaffTuning.GainShort(role), "staff-gain"));
            Hint(job, StaffTuning.Gain(role));
            if (role is Role.Waiter or Role.Bartender) job.Add(Hud.Text(S.BarNote, "staff-gain"));

            var cards = TycoonHud.Box("staff-cards", window);
            var pool = S.Pool(role);
            bool reveal = cards.panel != null && pool.Count > 0 && !shown.Contains(pool[0]);
            shown.Clear();
            shown.AddRange(pool);
            if (pool.Count == 0) cards.Add(Hud.Text("No candidates left today.", "staff-empty"));
            for (int i = 0; i < pool.Count; i++)
            {
                int index = i;
                var w = pool[i];
                var card = TycoonHud.Box("staff-card", cards);
                if (reveal)
                {
                    card.AddToClassList("entering");
                    card.schedule.Execute(() => card.RemoveFromClassList("entering")).StartingIn(30 + i * 120);
                }
                Face(card, w, "staff-face-big");
                card.Add(Hud.Text(w.name, "staff-name"));
                if (w.Role == Role.Singer) card.Add(Hud.Text(StaffTuning.Title(w), "staff-role"));
                Ratings(card, card, w);
                if (StaffTuning.CardNote(w.Role, w.skill) is { } note) card.Add(Hud.Text(note, "staff-card-note"));
                card.Add(Hud.Text($"{Lang.Money(w.wage)} a night", "staff-card-pay"));
                int fee = S.HireFee(w);
                string whyHire = S.WhyCannotHire(role, index);
                bool asking = confirmHire == w.id && whyHire == null;
                string freeHire = $"Hire (free · {Lang.Money(w.wage)}/night)";
                string hireText = fee > 0 ? (asking ? $"Sure? Hire {Lang.Money(fee)}" : $"Hire {Lang.Money(fee)}") : (asking ? $"Sure? {freeHire}" : freeHire);
                var hire = Button(hireText, () =>
                {
                    if (S.WhyCannotHire(role, index) is { } why) { Sfx.Play("no"); Hud.I?.Toast(why); return; }
                    confirmBulkHire = confirmStar = confirmCrew = false;
                    if (confirmHire != w.id) { confirmHire = w.id; confirmRefresh = false; ConfirmGate.Arm(("hire", w.id)); Redraw(); return; }
                    if (!ConfirmGate.Ready(("hire", w.id))) return;
                    confirmHire = 0;
                    confirmRefresh = false;
                    ConfirmGate.Clear();
                    var hired = S.Hire(role, index);
                    if (hired != null) Hud.I?.Toast((TableName(hired.table) ?? DeskName(hired.table)) is { } at ? $"{hired.name} joins the team at {at}" : $"{hired.name} joins the team", true);
                }, asking ? "hire ask" : "hire");
                hire.EnableInClassList("off", whyHire != null);
                card.Add(hire);
            }

            if (role == Role.Singer) StarRow(window);
            var foot = TycoonHud.Box("staff-foot", window);
            bool showBulkNote = false;
            int bulkCount = 0, bulkWages = 0;
            if (role == Role.Dealer)
            {
                var (count, cost, wages) = S.BulkDealerSummary();
                if (count > 0)
                {
                    bulkCount = count;
                    bulkWages = wages;
                    string whyBulk = S.WhyCannotHireDealers();
                    bool askBulk = confirmBulkHire && whyBulk == null;
                    showBulkNote = askBulk;
                    string who = count == 1 ? "1 dealer" : $"{count} dealers";
                    string price = cost > 0 ? Lang.Money(cost) : "(free)";
                    string label = askBulk ? $"Sure? Hire {who} {price}" : $"Hire {who} {price}";
                    var bulk = Button(label, () =>
                    {
                        if (S.WhyCannotHireDealers() is { } why) { Sfx.Play("no"); Hud.I?.Toast(why); return; }
                        if (!confirmBulkHire) { confirmBulkHire = true; confirmStar = confirmCrew = false; confirmHire = 0; confirmRefresh = false; Redraw(); return; }
                        confirmBulkHire = confirmStar = confirmCrew = false;
                        int n = S.HireDealersForEmptyTables();
                        if (n > 0) Hud.I?.Toast(n == 1 ? "Hired 1 dealer for an empty table" : $"Hired {n} dealers for empty tables", true);
                    }, askBulk ? "hire-bulk ask" : "hire-bulk");
                    bulk.EnableInClassList("off", whyBulk != null);
                    foot.Add(bulk);
                }
            }
            int refreshPrice = StaffTuning.RefreshPriceOf(G.Venue?.tier ?? 1);
            bool canRefresh = G.Cash >= refreshPrice;
            bool askRefresh = confirmRefresh && canRefresh;
            var refresh = Button(askRefresh ? $"Sure? Refresh {Lang.Money(refreshPrice)}" : $"New candidates {Lang.Money(refreshPrice)}", () =>
            {
                if (G.Cash < refreshPrice) { Sfx.Play("no"); Hud.I?.Toast("Not enough cash"); return; }
                confirmBulkHire = confirmStar = confirmCrew = false;
                if (!confirmRefresh) { confirmRefresh = true; confirmHire = 0; Redraw(); return; }
                confirmRefresh = false;
                if (!S.Refresh(role)) { Sfx.Play("no"); Hud.I?.Toast("Not enough cash"); Redraw(); }
            }, askRefresh ? "refresh ask" : "refresh");
            refresh.EnableInClassList("off", !canRefresh);
            foot.Add(refresh);
            if (showBulkNote)
                window.Add(Hud.Text($"Skill 1 {(bulkCount == 1 ? "dealer" : "dealers")} for {bulkCount} empty {(bulkCount == 1 ? "table" : "tables")} · Wages +{Lang.Money(bulkWages)} a night", "staff-bulk-note"));
        }

        /// Hazır ekip (#941): rol düğmelerinin sonunda, yalnız geldiği gün.
        void CrewTab(VisualElement roles)
        {
            var b = TycoonHud.Box("staff-role-btn", roles, true);
            b.EnableInClassList("on", ShowsCrew);
            var icon = new Icon(Ico.People, 34);
            icon.AddToClassList("staff-role-icon");
            b.Add(icon);
            var words = TycoonHud.Box("staff-role-words", b);
            words.Add(Hud.Text("Crew of three", "staff-role-name"));
            words.Add(Hud.Text("Only today", "staff-role-why"));
            b.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); crewPage = true; ResetPrompts(); Redraw(); });
        }

        /// Üç kişi adayların yerinde durur, tek düğmeyle alınır.
        void CrewCards(VisualElement window)
        {
            var job = TycoonHud.Box("staff-job", window);
            job.Add(Hud.Text("Crew: a dealer, a waiter and a bartender who come together.", "staff-about"));
            job.Add(Hud.Text($"Hire all three for {Mathf.RoundToInt((1f - CrewNumbers.Fee) * 100)}% less than one by one, at normal wages.", "staff-gain"));
            job.Add(Hud.Text("If one leaves, all three leave.", "staff-gain"));
            var crew = S.Crew;
            var cards = TycoonHud.Box("staff-cards", window);
            foreach (var w in crew)
            {
                var card = TycoonHud.Box("staff-card", cards);
                Face(card, w, "staff-face-big");
                card.Add(Hud.Text(w.name, "staff-name"));
                card.Add(Hud.Text(StaffTuning.Title(w), "staff-role"));
                Ratings(card, card, w);
                card.Add(Hud.Text($"{Lang.Money(w.wage)} a night", "staff-card-pay"));
            }
            var foot = TycoonHud.Box("staff-foot", window);
            int fee = S.CrewFee;
            string why = S.WhyCannotHireCrew();
            bool ask = confirmCrew && why == null;
            var button = Button(ask ? $"Sure? Hire all three {Lang.Money(fee)}" : $"Hire all three {Lang.Money(fee)}", () =>
            {
                if (S.WhyCannotHireCrew() is { } no) { Sfx.Play("no"); Hud.I?.Toast(no); return; }
                bool sure = confirmCrew;
                ResetPrompts();
                if (!sure) { confirmCrew = true; Redraw(); return; }
                string names = string.Join(", ", crew.Select(w => w.name));
                if (S.HireCrew()) Hud.I?.Toast($"{names} join the team", true);
            }, ask ? "hire-bulk ask" : "hire-bulk");
            button.EnableInClassList("off", why != null);
            foot.Add(button);
            window.Add(Hud.Text(why ?? $"Wages +{Lang.Money(S.CrewWages)} a night", why != null ? "staff-bulk-note staff-warning" : "staff-bulk-note"));
        }

        /// Bir geceliğine ünlü şarkıcı (#427): ne getirdiği, ücreti ve tutma düğmesi.
        void StarRow(VisualElement window)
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
            bool ask = confirmStar && !cancel && why == null;
            var button = Button(cancel ? "Cancel" : ask ? $"Sure? Book for {Lang.Money(StarNumbers.Fee)}" : "Book for tonight", () =>
            {
                bool sure = confirmStar;
                confirmHire = 0;
                confirmRefresh = false;
                confirmBulkHire = confirmStar = confirmCrew = false;
                if (!cancel && !sure && star.WhyNot() == null) { confirmStar = true; Redraw(); return; }
                if (cancel ? !star.Cancel() : !star.Book()) { Sfx.Play("no"); Hud.I?.Toast(star.WhyNot()); return; }
                Hud.I?.Toast(cancel ? "Show cancelled, your cash is back" : $"{StarNight.Name} sings tonight", true);
                Redraw();
            }, cancel ? "danger book" : ask ? "book ask" : "book");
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
            hiring = crewPage = hire;
            ResetPrompts();
            window = TycoonHud.Box("staff-body", null, true);
            Redraw();
            return window;
        }

        static void Ratings(VisualElement card, VisualElement warnings, Worker w)
        {
            if (w.skill >= 4) card.AddToClassList($"tier-{w.skill}");
            Dots(card, "Skill", w.skill);
            var hearts = Rating(card, "Loyalty", w.loyalty);
            float pace = Staff.Pace(w);
            if (pace != 1) warnings.Add(Hud.Text((pace < 1 ? "Low loyalty: −" : "Loyal: +") + Mathf.RoundToInt(Mathf.Abs(pace - 1) * 100) + "%", "staff-role"));
            float risk = w.Role == Role.Dealer ? StaffEventTuning.TheftChance(w.loyalty) : 0;
            if (risk > 0)
            {
                string chance = $"{Mathf.RoundToInt(100 * risk)}% chance each night";
                hearts.tooltip += $" Theft: {chance}.";
                if (w.loyalty <= StaffEventTuning.ThiefLoyalty) Warning(warnings, "May steal", chance);
            }
            if (w.loyalty == 1) Warning(warnings, "About to quit", "May quit if wages go unpaid");
        }

        static void Warning(VisualElement parent, string text, string hint)
        {
            var label = Hud.Text(text, "staff-warning");
            label.pickingMode = PickingMode.Position;
            label.tooltip = hint;
            parent.Add(label);
        }

        internal static void Dots(VisualElement parent, string label, int value) => Rating(parent, label, value);

        static VisualElement Rating(VisualElement parent, string label, int value)
        {
            bool loyalty = label == "Loyalty";
            var box = TycoonHud.Box("staff-stat", parent, loyalty);
            if (loyalty) box.tooltip = LoyaltyHint;
            var name = TycoonHud.Box("staff-rate", box);
            name.Add(Hud.Text(label, "staff-label"));
            var number = Hud.Text(value.ToString(), "staff-number"); // simgeleri saymadan okunsun (#777)
            number.EnableInClassList("low", loyalty && value <= 2);
            name.Add(number);
            var row = TycoonHud.Box("staff-dots", box);
            for (int i = 0; i < StaffTuning.MaxLevel; i++)
            {
                var icon = new Icon(loyalty ? Ico.Heart : Ico.Star, 19);
                icon.AddToClassList("staff-dot");
                icon.EnableInClassList("full", i < value);
                row.Add(icon);
            }
            return box;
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

        /// "Cash desk 2"; banko yoksa null.
        string DeskName(int id)
        {
            var desks = S.Desks();
            int at = desks.FindIndex(d => d.id == id);
            return at < 0 ? null : desks.Count > 1 ? $"Cash desk {at + 1}" : "Cash desk";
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
            if (d.id != 0 && Bars.Is(d.type) && S.OutOfUse(d) is { } why)
            {
                var note = Hud.Text("Closed: " + why.ToLowerInvariant(), "staff-seat-closed");
                note.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Staff"));
                panel.Insert(Mathf.Min(1, panel.childCount), note);
            }
            if (d.id == 0 || !Staff.NeedsDealer(d) && !Staff.IsDesk(d) && !SecurityRoom.IsDesk(d)) return;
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
            if (Staff.IsDesk(d)) { FillDesk(d); return; }
            if (SecurityRoom.IsDesk(d)) { FillCameras(d); return; }
            var dealers = S.DealersOf(d.id);
            var dealer = dealers.FirstOrDefault();
            bool full = S.HasDealers(d);

            var head = TycoonHud.Box("staff-seat", section, true);
            head.Add(Hud.Text(dealer != null ? "Dealer: " + string.Join(", ", dealers.Select(x => x.name)) : "Closed: no dealer", full ? "staff-seat-name" : "staff-seat-closed"));
            head.Add(Button(full ? "Change" : "Assign", () => { picking = !picking; FillSection(); }, picking ? "on small" : "small"));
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

        /// Bankonun gişeleri: kim duruyor, boş gişe var mı? Kasiyeri olmayan gişeye müşteri gitmez.
        void FillDesk(ItemData d)
        {
            var there = S.CashiersOf(d.id);
            int windows = Staff.Windows(d);
            var head = TycoonHud.Box("staff-seat", section, true);
            head.Add(Hud.Text(there.Count == 0 ? "Closed: no cashier" : $"Cashiers: {there.Count} of {windows}", there.Count > 0 ? "staff-seat-name" : "staff-seat-closed"));
            head.Add(Button(there.Count > 0 ? "Change" : "Assign", () => { picking = !picking; FillSection(); }, picking ? "on small" : "small"));
            if (!picking) return;

            var options = TycoonHud.Box("staff-picks", section, true);
            foreach (var w in S.All)
            {
                if (w.Role != Role.Cashier) continue;
                bool here = w.table == d.id;
                options.Add(Button($"{w.name}, skill {w.skill}, {(here ? "here" : DeskName(w.table)?.ToLowerInvariant() ?? "free")}", () => S.Assign(w, here ? 0 : d.id), here ? "on pick" : "pick"));
            }
            if (S.WhyLocked(Role.Cashier) == null) options.Add(Button("Hire a cashier", () => { picking = false; role = Role.Cashier; hud.CloseWindow(); Open(true); }, "pick"));
        }

        /// Kamera masasının görevlisi (#993). Seçilen fedai salondan ayrılır.
        void FillCameras(ItemData d)
        {
            var watcher = S.WatcherOf(d.id);
            var head = TycoonHud.Box("staff-seat", section, true);
            head.Add(Hud.Text(watcher != null ? $"Bouncer: {watcher.name}" : "No bouncer: half power", watcher != null ? "staff-seat-name" : "staff-seat-closed"));
            head.Add(Button(watcher != null ? "Change" : "Assign", () => { picking = !picking; FillSection(); }, picking ? "on small" : "small"));
            if (!picking) return;

            var note = Hud.Text("This bouncer will not stop fights or robbers.", "staff-seat-name");
            note.style.whiteSpace = WhiteSpace.Normal;
            section.Add(note);
            var options = TycoonHud.Box("staff-picks", section, true);
            foreach (var w in S.All)
            {
                if (w.Role != Role.Guard) continue;
                bool here = w.table == d.id;
                options.Add(Button($"{w.name}, skill {w.skill}, {(here ? "here" : "on the floor")}", () => { picking = false; S.Assign(w, d.id); }, here ? "on pick" : "pick"));
            }
            if (watcher != null) options.Add(Button("No bouncer", () => { picking = false; S.Assign(watcher, 0); }, "pick"));
            if (S.WhyLocked(Role.Guard) == null) options.Add(Button("Hire a bouncer", () => { picking = false; role = Role.Guard; hud.CloseWindow(); Open(true); }, "pick"));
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
            m.Row("Wage scale", () => $"x{Lang.Dec(StaffTuning.WageScaleOf(Role.Dealer, G.Venue?.tier ?? 1), "0.#")}, ad {Lang.Money(StaffTuning.RefreshPriceOf(G.Venue?.tier ?? 1))}");
            m.Button("Loyalty −1 (all)", () => { foreach (var w in S.All) S.AddLoyalty(w, -1); });
            m.Button("Loyalty +1 (all)", () => { foreach (var w in S.All) S.AddLoyalty(w, 1); });
            m.Button("Set loyalty to 1 (all)", () => { foreach (var w in S.All) S.AddLoyalty(w, 1 - w.loyalty); });
            m.Button("Set loyalty to 5 (all)", () => { foreach (var w in S.All) S.AddLoyalty(w, 5 - w.loyalty); });
            m.Button("Unpaid night", () => { var gone = S.Unpaid(); Hud.I?.Toast(gone == null ? "Nobody left" : S.QuitText(gone), true); });
            m.Button("Crew arrives today", () => { S.CallCrew(); Open(true); Show(true); });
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
            m.Button("Train dealers (+1)", () =>
            {
                if (WhyNotTrainAll(Role.Dealer) is { } why) { Hud.I?.Toast(why); return; }
                int n = TrainAll(Role.Dealer);
                Hud.I?.Toast($"Trained {n} {RoleWord(Role.Dealer, n)} (+1 skill)", true);
            });
            m.Button("Hire dealers for empty tables", () =>
            {
                if (S.WhyCannotHireDealers() is { } why) { Hud.I?.Toast(why); return; }
                int n = S.HireDealersForEmptyTables();
                Hud.I?.Toast(n == 1 ? "Hired 1 dealer for an empty table" : $"Hired {n} dealers for empty tables", true);
            });
        }
    }
}
