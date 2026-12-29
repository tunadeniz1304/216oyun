using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// #903: Hire rol düğmeleri yalnız sayı ya da tik gösterir; maaş uyarısı yalnız Team'deki kırmızı satırdır.
    public class StaffHireBadgeTests
    {
        [SetUp] public void Up() => Lang.English = true;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; Lang.English = true; }

        static Game Day(out Staff staff, out StaffPanel panel, int cash = 5000)
        {
            staff = new Staff();
            panel = new StaffPanel();
            var g = Make.Day(staff, panel);
            g.Set(Stat.Cash, cash, "test");
            return g;
        }

        static Game DayWithTips(out Staff staff, out StaffPanel panel, out StaffTips tips, int cash = 5000)
        {
            staff = new Staff();
            panel = new StaffPanel();
            tips = new StaffTips();
            var g = Make.Day(staff, panel, tips, new Renovation());
            g.Set(Stat.Cash, cash, "test");
            return g;
        }

        static void Put(Game g, string type)
        {
            var item = Catalog.Get(type).NewData();
            item.id = g.Venue.hall.nextId++;
            item.len = 1;
            g.Venue.hall.items.Add(item);
        }

        static VisualElement RoleButton(VisualElement root, string title) =>
            root.Query(className: "staff-role-btn").ToList().Find(b => b.Q<Label>(className: "staff-role-name")?.text == title);

        static string RoleMark(VisualElement root, string title) =>
            RoleButton(root, title)?.Q<Label>(className: "staff-role-status")?.text ??
            RoleButton(root, title)?.Q<Label>(className: "staff-role-count")?.text;

        [Test] public void Role_buttons_show_zero_and_add_hired_tooltip_for_more()
        {
            Day(out var staff, out var panel);
            var ui = panel.DrawForTest(hire: true);

            // Başlangıçtaki çırak krupiye sayılır
            Assert.AreEqual("1", RoleMark(ui, "Dealer"));
            Assert.AreEqual("1 hired", RoleButton(ui, "Dealer").tooltip);

            // Çalışanı olmayan rol sıfır gösterir.
            var guard = RoleButton(ui, "Bouncer");
            Assert.AreEqual("0", RoleMark(ui, "Bouncer"));
            Assert.IsTrue(string.IsNullOrEmpty(guard.tooltip));
            Assert.IsFalse(guard.ClassListContains("locked"));

            var tech = RoleButton(ui, "Technician");
            Assert.AreEqual("0", RoleMark(ui, "Technician"));
            Assert.IsTrue(string.IsNullOrEmpty(tech.tooltip));
            Assert.IsFalse(ui.Query<Label>(className: "staff-role-why").ToList().Any(l => l.text.Contains("hired")), "sayı anlamı hover'da olmalı");

            staff.ForceHire(Role.Guard);
            ui = panel.DrawForTest(hire: true);
            Assert.AreEqual("1", RoleMark(ui, "Bouncer"));
            Assert.AreEqual("1 hired", RoleButton(ui, "Bouncer").tooltip);
        }

        [Test] public void Role_buttons_show_tick_when_full_and_reason_when_locked()
        {
            Day(out var staff, out var panel);
            var ui = panel.DrawForTest(hire: true);

            var bartender = RoleButton(ui, "Bartender");
            Assert.AreEqual("Needs a bar", RoleMark(ui, "Bartender"));
            Assert.IsTrue(bartender.ClassListContains("locked"));
            Assert.IsTrue(string.IsNullOrEmpty(bartender.tooltip));
            Assert.AreEqual("Opens at venue 2", RoleMark(ui, "Doorman"));

            for (int i = 0; i < StaffTuning.Max(Role.Guard); i++) staff.ForceHire(Role.Guard);
            Assert.AreEqual("You have enough", staff.WhyLocked(Role.Guard));
            ui = panel.DrawForTest(hire: true);
            var full = RoleButton(ui, "Bouncer");
            Assert.AreEqual("✓", RoleMark(ui, "Bouncer"));
            Assert.AreEqual(StaffTuning.Max(Role.Guard).ToString(), full.Q<Label>(className: "staff-role-count").text);
            Assert.IsFalse(full.ClassListContains("locked"));
            Assert.AreEqual($"{StaffTuning.Max(Role.Guard)} hired", full.tooltip);
        }

        [Test] public void Wage_shortage_keeps_only_the_team_red_line_and_other_tips_still_work()
        {
            var g = DayWithTips(out var staff, out var panel, out var tips, cash: 0);
            tips.DayStart();
            Assert.IsNull(tips.Today, "maaş kısayken ipucu seçilmemeli");
            CollectionAssert.IsEmpty(tips.Data.seen);

            var team = panel.DrawForTest(hire: false);
            var warning = team.Q<Label>(className: "staff-unpaid");
            Assert.IsNotNull(warning);
            StringAssert.StartsWith("You cannot pay tonight's wages.", warning.text);
            Assert.IsNull(team.Q(className: "staff-tip"), "maaş balonu çıkmamalı");

            var hire = panel.DrawForTest(hire: true);
            Assert.IsNull(hire.Q<Label>(className: "staff-unpaid"), "kırmızı satır yalnız Team sekmesinde");
            Assert.IsNull(hire.Q(className: "staff-tip"));

            // Diğer ipuçları (masa, elektrik) çalışmaya devam eder
            Put(g, "blackjack");
            tips.DayStart();
            Assert.AreEqual("A table has no dealer. Fill the tables.", tips.Today);
            var bubble = panel.DrawForTest(hire: false).Q(className: "staff-tip");
            Assert.IsNotNull(bubble);
            Assert.AreEqual($"{staff.All[0].name}: {tips.Today}", bubble.Q<Label>().text);

            // Eski kayıttaki maaş ipucu açılınca da gösterilmez
            tips.Data.seen.Add(new StaffTips.Seen { key = "wages", night = g.Night });
            Assert.IsNull(tips.Today);
        }
    }
}
