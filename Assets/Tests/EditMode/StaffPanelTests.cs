using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// #594: Personel panelinde iki tık onaylar, Fire {name}?, sadakat ipucu, eğitim kazancı ve toplu/ardışık eğitim.
    public class StaffPanelTests
    {
        [SetUp] public void Up() => Lang.English = true;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; Lang.English = true; }

        static Game Day(out Staff staff, out StaffPanel panel, int cash = 5000, params GameSystem[] more)
        {
            staff = new Staff();
            panel = new StaffPanel();
            var g = Make.Day(more.Concat(new GameSystem[] { staff, panel }).ToArray());
            g.Set(Stat.Cash, cash, "test");
            return g;
        }

        static void Press(VisualElement btn)
        {
            Assert.IsNotNull(btn);
            Assert.IsInstanceOf<Action>(btn.userData);
            ((Action)btn.userData)();
        }

        static VisualElement FindButton(VisualElement root, string text) =>
            root.Query(className: "staff-btn").ToList().FirstOrDefault(b => b.Q<Label>()?.text == text);

        static List<string> Labels(VisualElement root) =>
            root.Query<Label>().ToList().Select(l => l.text).ToList();

        [Test] public void Team_grid_and_hire_use_the_same_distinct_role_icons()
        {
            Day(out var staff, out var panel);
            foreach (var role in StaffTuning.Roles)
                if (staff.Count(role) == 0) staff.ForceHire(role);
            var grid = panel.DrawForTest().Q(className: "staff-grid");
            Assert.IsNotNull(grid);
            Assert.AreEqual(staff.All.Count, grid.childCount);
            var hire = panel.DrawForTest(true);
            var buttons = hire.Query(className: "staff-role-btn").ToList()
                .ToDictionary(b => b.Q<Label>(className: "staff-role-name").text);
            var icons = new HashSet<Ico>();
            Assert.AreEqual(StaffTuning.Roles.Length, grid.childCount);
            for (int i = 0; i < StaffTuning.Roles.Length; i++)
            {
                var role = StaffTuning.Roles[i];
                var button = buttons[StaffTuning.Title(role)];
                Assert.AreEqual(staff.Count(role).ToString(), button.Q<Label>(className: "staff-role-count").text);
                var icon = button.Q<Icon>(className: "staff-role-icon");
                Assert.IsNotNull(icon);
                Assert.IsTrue(icons.Add(icon.Kind), role.ToString());
                Assert.IsNotNull(Icon.TextureOf(icon.Kind));
                var card = grid[i];
                Assert.IsTrue(card.ClassListContains("staff-row"));
                Assert.IsNotNull(card.Q(className: "staff-face-big"));
                Assert.AreEqual(staff.All.Single(w => w.Role == role).name, card.Q<Label>(className: "staff-name").text);
                Assert.AreEqual(icon.Kind, card.Q<Icon>(className: "staff-role-icon").Kind);
            }
        }

        // ---------- iki tık onaylar ----------
        [Test] public void Hire_takes_two_clicks_and_shows_sure_label()
        {
            var g = Day(out var staff, out var panel, cash: 5000);
            var ui = panel.DrawForTest(hire: true);

            var pool = staff.Pool(Role.Dealer);
            var first = pool[0];
            var second = pool[1];
            int fee1 = staff.HireFee(first);
            int fee2 = staff.HireFee(second);
            int beforeCount = staff.All.Count;
            int beforeCash = g.Cash;

            // İlk tık yalnız onay ister, para düşmez ve kişi alınmaz
            var hireBtns = ui.Query(className: "hire").ToList();
            Assert.AreEqual(3, hireBtns.Count);
            Assert.AreEqual($"Hire {Lang.Money(fee1)}", hireBtns[0].Q<Label>().text);
            Press(hireBtns[0]);

            Assert.AreEqual(beforeCash, g.Cash);
            Assert.AreEqual(beforeCount, staff.All.Count);
            hireBtns = ui.Query(className: "hire").ToList();
            Assert.AreEqual($"Sure? Hire {Lang.Money(fee1)}", hireBtns[0].Q<Label>().text);
            Assert.IsTrue(hireBtns[0].ClassListContains("ask"));

            // Başka bir adaya basınca önceki onay kapanır, yalnız yeni aday sorulur
            Press(hireBtns[1]);
            Assert.AreEqual(beforeCash, g.Cash);
            hireBtns = ui.Query(className: "hire").ToList();
            Assert.AreEqual($"Hire {Lang.Money(fee1)}", hireBtns[0].Q<Label>().text);
            Assert.IsFalse(hireBtns[0].ClassListContains("ask"));
            Assert.AreEqual($"Sure? Hire {Lang.Money(fee2)}", hireBtns[1].Q<Label>().text);
            Assert.IsTrue(hireBtns[1].ClassListContains("ask"));

            // İkinci tık adayı işe alır ve bedeli kasadan düşer
            Press(hireBtns[1]);
            Assert.AreEqual(beforeCash - fee2, g.Cash);
            Assert.AreEqual(beforeCount + 1, staff.All.Count);
            Assert.IsTrue(staff.All.Any(w => w.id == second.id));
        }

        [Test] public void New_candidates_takes_two_clicks_and_shows_sure_refresh()
        {
            var g = Day(out var staff, out var panel, cash: 5000);
            var ui = panel.DrawForTest(hire: true);

            int price = StaffTuning.RefreshPriceOf(1);
            var beforeIds = staff.Pool(Role.Dealer).Select(w => w.id).ToArray();
            int beforeCash = g.Cash;

            // İlk tık onay ister
            var refresh = ui.Q(className: "refresh");
            Assert.AreEqual($"New candidates {Lang.Money(price)}", refresh.Q<Label>().text);
            Press(refresh);

            Assert.AreEqual(beforeCash, g.Cash);
            CollectionAssert.AreEqual(beforeIds, staff.Pool(Role.Dealer).Select(w => w.id).ToArray());
            refresh = ui.Q(className: "refresh");
            Assert.AreEqual($"Sure? Refresh {Lang.Money(price)}", refresh.Q<Label>().text);
            Assert.IsTrue(refresh.ClassListContains("ask"));

            // İkinci tık havuzu yeniler
            Press(refresh);
            Assert.AreEqual(beforeCash - price, g.Cash);
            CollectionAssert.AreNotEqual(beforeIds, staff.Pool(Role.Dealer).Select(w => w.id).ToArray());
            refresh = ui.Q(className: "refresh");
            Assert.AreEqual($"New candidates {Lang.Money(price)}", refresh.Q<Label>().text);
            Assert.IsFalse(refresh.ClassListContains("ask"));

            // Para yetmezse onay durumuna girmez ve kapalı görünür
            g.Set(Stat.Cash, price - 1, "test");
            ui = panel.DrawForTest(hire: true);
            refresh = ui.Q(className: "refresh");
            Assert.IsTrue(refresh.ClassListContains("off"));
            Press(refresh);
            refresh = ui.Q(className: "refresh");
            Assert.AreEqual($"New candidates {Lang.Money(price)}", refresh.Q<Label>().text);
            Assert.IsFalse(refresh.ClassListContains("ask"));
        }

        [Test] public void Fire_confirmation_names_the_worker()
        {
            Day(out var staff, out var panel, cash: 5000);
            var ui = panel.DrawForTest(hire: false);

            var worker = staff.All[0];
            var fire = ui.Q(className: "fire");
            Assert.AreEqual("Fire", fire.Q<Label>().text);

            // İlk tık kişinin adını sorar, yalnız "Sure?" demez
            Press(fire);
            Assert.IsTrue(staff.Holds(worker));
            fire = ui.Q(className: "fire");
            Assert.AreEqual($"Fire {worker.name}?", fire.Q<Label>().text);
            Assert.AreNotEqual("Sure?", fire.Q<Label>().text);
            Assert.IsTrue(fire.ClassListContains("sure"));

            // İkinci tık işten çıkarır
            Press(fire);
            Assert.IsFalse(staff.Holds(worker));
        }

        // ---------- sadakat ipucu ve dil ----------
        [Test] public void Loyalty_hint_is_only_in_the_heart_tooltip_on_both_tabs()
        {
            Day(out var staff, out var panel, cash: 5000);

            // Team sekmesi: satır yok, açıklama kalplerin ipucunda
            var team = panel.DrawForTest(hire: false);
            Assert.IsFalse(Labels(team).Any(t => t.Contains(StaffPanel.LoyaltyHint)), "Team sekmesinde sadakat açıklaması satırı olmamalı");
            Assert.IsNull(team.Q(className: "staff-loyalty-note"));
            foreach (var row in team.Query(className: "staff-row").ToList())
            {
                var heart = row.Query(className: "staff-stat").ToList().FirstOrDefault(e => e.Q<Label>(className: "staff-label")?.text == "Loyalty");
                Assert.IsNotNull(heart);
                StringAssert.StartsWith(StaffPanel.LoyaltyHint, heart.tooltip);
            }
            CollectionAssert.IsEmpty(LangCheck.In(team), "Team sekmesinde Türkçe metin olmamalı");

            // Hire sekmesi: satır yok, açıklama aday kartlarındaki kalplerin ipucunda
            var hire = panel.DrawForTest(hire: true);
            Assert.IsFalse(Labels(hire).Any(t => t.Contains(StaffPanel.LoyaltyHint)), "Hire sekmesinde sadakat açıklaması satırı olmamalı");
            Assert.IsNull(hire.Q(className: "staff-loyalty-note"));
            var cards = hire.Query(className: "staff-card").ToList();
            Assert.IsNotEmpty(cards);
            foreach (var card in cards)
            {
                var heart = card.Query(className: "staff-stat").ToList().FirstOrDefault(e => e.Q<Label>(className: "staff-label")?.text == "Loyalty");
                Assert.IsNotNull(heart);
                StringAssert.StartsWith(StaffPanel.LoyaltyHint, heart.tooltip);
            }
            CollectionAssert.IsEmpty(LangCheck.In(hire), "Hire sekmesinde Türkçe metin olmamalı");
        }

        // ---------- tekil eğitim kazancı ve ardışık eğitim ----------
        [Test] public void Team_training_panel_shows_role_gain_and_stays_open_across_levels()
        {
            var g = Day(out var staff, out var panel, cash: 10000);
            var w = staff.All[0]; // çırak krupiye, skill 1
            Assert.AreEqual(1, w.skill);

            var ui = panel.DrawForTest(hire: false);
            Press(FindButton(ui, "Train"));

            var trainBar = ui.Q(className: "staff-train");
            Assert.IsNotNull(trainBar);
            Assert.AreEqual(StaffTuning.GainShort(w.Role), trainBar.Q<Label>(className: "staff-train-gain")?.text);
            Assert.AreEqual((StaffTuning.Gain(w.Role), PickingMode.Position), (trainBar.tooltip, trainBar.pickingMode), "sayılar satırın üzerine gelince");
            string info = trainBar.Q<Label>(className: "staff-train-info")?.text;
            StringAssert.Contains("Skill 1 to 2", info);
            StringAssert.Contains(Lang.Money(Staff.NextWage(w)), info);

            // 1 -> 2 -> 3 -> 4 -> 5 boyunca eğitim satırı yeniden açmaya gerek kalmadan açık kalır
            for (int level = 1; level < StaffTuning.MaxLevel; level++)
            {
                int price = Staff.TrainPrice(w);
                int cashBefore = g.Cash;
                var go = ui.Q(className: "train-go");
                Assert.IsNotNull(go);
                Assert.AreEqual($"Train {Lang.Money(price)}", go.Q<Label>().text);
                Press(go);

                Assert.AreEqual(level + 1, w.skill);
                Assert.AreEqual(cashBefore - price, g.Cash);
                if (w.skill < StaffTuning.MaxLevel)
                {
                    var stillOpen = ui.Q(className: "staff-train");
                    Assert.IsNotNull(stillOpen, $"seviye {w.skill} sonrasında eğitim satırı açık kalmalı");
                    StringAssert.Contains($"Skill {w.skill} to {w.skill + 1}", stillOpen.Q<Label>(className: "staff-train-info")?.text);
                    Assert.AreEqual(StaffTuning.GainShort(w.Role), stillOpen.Q<Label>(className: "staff-train-gain")?.text);
                }
                else
                {
                    Assert.IsNull(ui.Q(className: "staff-train"), "en yüksek seviyede eğitim satırı kapanmalı");
                }
            }
        }

        // ---------- toplu eğitim ----------
        [Test] public void Train_all_shows_total_cost_and_trains_everyone_after_confirmation()
        {
            var g = Day(out var staff, out var panel, cash: 20000);
            var w1 = staff.All[0]; // skill 1, dealer
            w1.loyalty = 3;
            var w2 = staff.ForceHire(Role.Dealer); w2.skill = 2; w2.wage = Staff.WageFor(w2, 2); w2.loyalty = 2;
            var w3 = staff.ForceHire(Role.Guard); w3.skill = 3; w3.wage = Staff.WageFor(w3, 3); w3.loyalty = 4;
            var wMax = staff.ForceHire(Role.Waiter); wMax.skill = StaffTuning.MaxLevel; wMax.wage = Staff.WageFor(wMax, StaffTuning.MaxLevel); wMax.loyalty = 3;

            var (count, cost, wageIncrease) = StaffPanel.BulkTrainSummary(staff);
            Assert.AreEqual(3, count);
            Assert.AreEqual(Staff.TrainPrice(w1) + Staff.TrainPrice(w2) + Staff.TrainPrice(w3), cost);
            Assert.AreEqual((Staff.NextWage(w1) - w1.wage) + (Staff.NextWage(w2) - w2.wage) + (Staff.NextWage(w3) - w3.wage), wageIncrease);

            var ui = panel.DrawForTest(hire: false);
            int cashBefore = g.Cash;

            // İlk tık toplam bedel ve onay çubuğunu açar, harcama yapmaz
            var bulkBtn = FindButton(ui, "Train all (+1)");
            Assert.IsNotNull(bulkBtn);
            Press(bulkBtn);
            Assert.AreEqual(cashBefore, g.Cash);
            Assert.AreEqual((1, 2, 3, StaffTuning.MaxLevel), (w1.skill, w2.skill, w3.skill, wMax.skill));

            var bar = ui.Q(className: "staff-train-all");
            Assert.IsNotNull(bar);
            string summary = bar.Q<Label>(className: "staff-train-info")?.text;
            StringAssert.Contains("3 workers", summary);
            StringAssert.Contains(Lang.Money(cost), summary);
            StringAssert.Contains(Lang.Money(wageIncrease), summary);

            var confirm = bar.Q(className: "train-go");
            Assert.AreEqual($"Sure? Train all {Lang.Money(cost)}", confirm.Q<Label>().text);
            Assert.IsTrue(confirm.ClassListContains("ask"));
            Assert.IsFalse(confirm.ClassListContains("off"));

            // İkinci tık uygun olanları +1 eğitir ve sadakatlerini artırır
            Press(confirm);
            Assert.AreEqual(cashBefore - cost, g.Cash);
            Assert.AreEqual((2, 3, 4, StaffTuning.MaxLevel), (w1.skill, w2.skill, w3.skill, wMax.skill));
            Assert.AreEqual((4, 3, 5, 3), (w1.loyalty, w2.loyalty, w3.loyalty, wMax.loyalty));
            Assert.IsNull(ui.Q(className: "staff-train-all"));

            // Kasa toplam bedele yetmiyorsa onay düğmesi kapalı kalır ve kimse eğitilmez
            var nextCost = StaffPanel.BulkTrainSummary(staff).cost;
            g.Set(Stat.Cash, nextCost - 1, "test");
            Press(FindButton(ui, "Train all (+1)"));
            bar = ui.Q(className: "staff-train-all");
            confirm = bar.Q(className: "train-go");
            Assert.IsTrue(confirm.ClassListContains("off"));
            Press(confirm);
            Assert.AreEqual(nextCost - 1, g.Cash);
            Assert.AreEqual((2, 3, 4), (w1.skill, w2.skill, w3.skill));
        }

        // ---------- kontrast ve 720p düğme yüksekliği (#538) ----------
        [Test] public void New_staff_panel_styles_keep_contrast_and_720p_button_height()
        {
            const float Least = 4.5f;
            string sheet = ContrastTests.WithTokens(Regex.Replace(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", "Tycoon", "Staff.uss")), @"/\*.*?\*/", "", RegexOptions.Singleline));

            string Prop(string selector, string prop)
            {
                foreach (Match m in Regex.Matches(sheet, @"([^{}]+)\{([^}]*)\}"))
                {
                    if (Array.IndexOf(Array.ConvertAll(m.Groups[1].Value.Split(','), s => s.Trim()), selector) < 0) continue;
                    var v = Regex.Match(m.Groups[2].Value, $@"(?:^|;)\s*{prop}:\s*([^;]+)");
                    if (v.Success) return v.Groups[1].Value.Trim();
                }
                Assert.Fail($"{selector} içinde {prop} yok");
                return null;
            }

            static float Light(string hex)
            {
                Assert.IsTrue(ColorUtility.TryParseHtmlString(hex, out var c), hex);
                static float Line(float v) => v <= .04045f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
                return .2126f * Line(c.r) + .7152f * Line(c.g) + .0722f * Line(c.b);
            }
            static float Ratio(string a, string b)
            {
                float la = Light(a), lb = Light(b);
                return (Mathf.Max(la, lb) + .05f) / (Mathf.Min(la, lb) + .05f);
            }

            // Onay ve kapalı düğmeler en az 4.5:1 kontrastta, kapalı düğme soluklaştırılmaz
            foreach (var sel in new[] { ".btn.staff-btn.ask", ".btn.staff-btn.ask:hover", ".btn.staff-btn.sure", ".btn.staff-btn.sure:hover", ".btn.staff-btn.off" })
                Assert.GreaterOrEqual(Ratio(Prop(sel, "color"), Prop(sel, "background-color")), Least, sel);
            Assert.AreEqual("1", Prop(".btn.staff-btn.off", "opacity"));

            Assert.AreEqual("row", Prop(".staff-grid", "flex-direction"));
            Assert.AreEqual("wrap", Prop(".staff-grid", "flex-wrap"));
            float width = float.Parse(Prop(".staff-row", "width").TrimEnd('%'), CultureInfo.InvariantCulture);
            float margin = float.Parse(Prop(".staff-row", "margin").Split(' ')[1].TrimEnd('%'), CultureInfo.InvariantCulture);
            Assert.AreEqual(3, Mathf.FloorToInt(100 / (width + 2 * margin)));
            foreach (var label in new[] { ".staff-name", ".staff-role", ".staff-pay", ".staff-warning" })
                Assert.GreaterOrEqual(Ratio(Prop(label, "color"), Prop(".staff-row", "background-color")), Least, label);

            // Eğitim satırı yazıları en az 4.5:1 kontrastta
            string trainBg = Prop(".staff-train", "background-color");
            Assert.GreaterOrEqual(Ratio(Prop(".staff-train-info", "color"), trainBg), Least, ".staff-train-info");
            Assert.GreaterOrEqual(Ratio(Prop(".staff-train-gain", "color"), trainBg), Least, ".staff-train-gain");

            // 720p'de tüm düğmeler en az 32 px yüksekliğinde (#1154)
            foreach (var sel in new[] { ".btn.staff-btn.train-all", ".btn.staff-btn.train-go", ".btn.staff-btn.train-cancel", ".btn.staff-btn.hire", ".btn.staff-btn.refresh", ".btn.staff-btn.fire" })
            {
                float px = Mathf.Max(ContrastTests.Press, float.Parse(Prop(sel, "height").Replace("px", ""), CultureInfo.InvariantCulture));
                Assert.GreaterOrEqual(px * 2f / 3f, 32f, sel);
            }
        }
    }
}
