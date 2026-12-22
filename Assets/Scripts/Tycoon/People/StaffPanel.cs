using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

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
            confirmFire = pickFor = 0;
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
            confirmFire = pickFor = 0;
            Redraw();
        }

        ScrollView TeamTab()
        {
            var list = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            list.AddToClassList("staff-list");
            window.Add(list);
            if (S.All.Count == 0) list.Add(Hud.Text("Nobody works here yet.", "staff-empty"));

            var order = new List<Worker>(S.All);
            order.Sort((a, b) => Array.IndexOf(StaffTuning.Roles, a.Role) != Array.IndexOf(StaffTuning.Roles, b.Role)
                ? Array.IndexOf(StaffTuning.Roles, a.Role).CompareTo(Array.IndexOf(StaffTuning.Roles, b.Role))
                : a.id.CompareTo(b.id));
            foreach (var w in order) Row(list.contentContainer, w);
            return list;
        }

        void Row(VisualElement list, Worker w)
        {
            var row = TycoonHud.Box("staff-row", list);
            Portrait(row, w, "staff-face");

            var who = TycoonHud.Box("staff-who", row);
            who.Add(Hud.Text(w.name, "staff-name"));
            who.Add(Hud.Text(w.apprentice ? "Dealer, apprentice" : StaffTuning.Title(w.Role), "staff-role"));

            Dots(row, "Skill", w.skill);
            Dots(row, "Loyalty", w.loyalty);
            row.Add(Hud.Text(Lang.Money(w.wage), "staff-pay"));

            var place = TycoonHud.Box("staff-place", row);
            if (w.Role == Role.Dealer)
                place.Add(Button(TableName(w.table) ?? "No table", () => { pickFor = pickFor == w.id ? 0 : w.id; confirmFire = 0; Redraw(); }, pickFor == w.id ? "on wide" : "wide"));

            row.Add(Button(confirmFire == w.id ? "Sure?" : "Fire", () =>
            {
                if (confirmFire == w.id) { confirmFire = 0; S.Fire(w); return; }
                confirmFire = w.id;
                pickFor = 0;
                Redraw();
            }, confirmFire == w.id ? "danger sure fire" : "danger fire"));

            if (pickFor != w.id) return;
            var options = TycoonHud.Box("staff-options", list);
            foreach (var d in Tables())
            {
                var other = S.DealerOf(d.id);
                string label = TableName(d.id) + (other != null && other != w ? $" ({other.name})" : "");
                options.Add(Button(label, () => { pickFor = 0; S.Assign(w, d.id); }, w.table == d.id ? "on" : null));
            }
            options.Add(Button("No table", () => { pickFor = 0; S.Assign(w, 0); }, null));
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

            bool shut = S.WhyLocked(role) != null;
            var cards = TycoonHud.Box("staff-cards", window);
            var pool = S.Pool(role);
            for (int i = 0; i < pool.Count; i++)
            {
                int index = i;
                var w = pool[i];
                var card = TycoonHud.Box("staff-card", cards);
                Portrait(card, w, "staff-face-big");
                card.Add(Hud.Text(w.name, "staff-name"));
                Dots(card, "Skill", w.skill);
                Dots(card, "Loyalty", w.loyalty);
                card.Add(Hud.Text($"{Lang.Money(w.wage)} a night", "staff-card-pay"));
                var hire = Button("Hire", () =>
                {
                    if (S.WhyLocked(role) is { } why) { Sfx.Play("no"); Hud.I.Toast(why); return; }
                    var hired = S.Hire(role, index);
                    if (hired != null) Hud.I.Toast($"{hired.name} joins the team", true);
                }, "hire");
                hire.EnableInClassList("off", shut);
                card.Add(hire);
            }

            var foot = TycoonHud.Box("staff-foot", window);
            foot.Add(Button($"New candidates {Lang.Money(StaffTuning.RefreshPrice)}", () =>
            {
                if (!S.Refresh(role)) { Sfx.Play("no"); Hud.I.Toast("Not enough cash"); }
            }, "refresh"));
        }

        // ---------- ortak parçalar ----------
        static VisualElement Button(string text, Action act, string cls) => Hud.Btn(null, text, act, null, cls == null ? "staff-btn" : "staff-btn " + cls);

        static void Dots(VisualElement parent, string label, int value)
        {
            var box = TycoonHud.Box("staff-stat", parent);
            box.Add(Hud.Text(label, "staff-label"));
            var row = TycoonHud.Box("staff-dots", box);
            for (int i = 0; i < StaffTuning.MaxLevel; i++) TycoonHud.Box(i < value ? "staff-dot full" : "staff-dot", row);
        }

        List<ItemData> Tables()
        {
            var list = G.Venue?.hall.items.FindAll(Staff.NeedsDealer) ?? new List<ItemData>();
            list.Sort((a, b) => a.id.CompareTo(b.id));
            return list;
        }

        /// "Blackjack 2"; masa yoksa null.
        string TableName(int id)
        {
            var tables = Tables();
            var d = tables.Find(t => t.id == id);
            if (d == null) return null;
            var same = tables.FindAll(t => t.type == d.type);
            string name = HouseEdge.Of(d.type).name; // eşya adları henüz Türkçe
            return same.Count > 1 ? $"{name} {same.IndexOf(d) + 1}" : name;
        }

        // ---------- yüzler ----------
        static readonly Dictionary<(string, int), Texture2D> faces = new();

        static void Portrait(VisualElement parent, Worker w, string cls) => TycoonHud.Box(cls, parent).style.backgroundImage = FaceOf(w);

        /// Yüz, oyundaki modelin kendisinden çekilir (StoryUI.Portraits yöntemi).
        static Texture2D FaceOf(Worker w)
        {
            if (faces.TryGetValue((w.role, w.look), out var t) && t) return t;

            const int N = 192;
            var at = new Vector3(60, -300, 0);
            var camera = new GameObject("StaffPortraitCam");
            var cam = camera.AddComponent<Camera>();
            cam.enabled = false; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.38f, .5f, .5f);
            cam.nearClipPlane = .1f; cam.farClipPlane = 20; cam.allowHDR = false;
            var rt = new RenderTexture(N, N, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            cam.targetTexture = rt;

            var model = new GameObject("StaffPortrait");
            model.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 180, 0));
            var look = w.MakeLook();
            var body = model.AddComponent<PersonBody>();
            body.Init(look);
            body.enabled = false;

            bool hat = look.hat != Hat.None;
            var rot = Quaternion.Euler(6, -22, 0);
            cam.orthographicSize = hat ? .43f : .37f;
            camera.transform.SetPositionAndRotation(at + Vector3.up * (hat ? 1.01f : .95f) - rot * Vector3.forward * 6, rot);
            cam.Render();

            t = new Texture2D(N, N, TextureFormat.RGB24, false);
            var before = RenderTexture.active;
            RenderTexture.active = rt;
            t.ReadPixels(new Rect(0, 0, N, N), 0, 0);
            t.Apply();
            RenderTexture.active = before;

            model.SetActive(false); // Destroy kare sonunda; sıradaki portreye karışmasın
            Object.Destroy(model);
            cam.targetTexture = null;
            Object.Destroy(camera);
            rt.Release();
            Object.Destroy(rt);
            return faces[(w.role, w.look)] = t;
        }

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
            m.Button("Loyalty −1 (all)", () => { foreach (var w in S.All) S.AddLoyalty(w, -1); });
            m.Button("Loyalty +1 (all)", () => { foreach (var w in S.All) S.AddLoyalty(w, 1); });
            m.Button("Unpaid night", () => { var gone = S.Unpaid(); Hud.I.Toast(gone == null ? "Nobody left" : $"{gone.name} quit", true); });
            m.Button("Hire every role", () => { foreach (var r in StaffTuning.Roles) S.ForceHire(r); });
        }
    }
}
