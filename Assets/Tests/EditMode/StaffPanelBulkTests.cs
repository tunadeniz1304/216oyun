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
    /// #639: Rol bazlı toplu eğitim, gerçek sadakat özeti, toplu krupiye alımı ve bedava ilk krupiye kuralı.
    public class StaffPanelBulkTests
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

        static ItemData Put(Game g, string type, int id)
        {
            var d = Catalog.Get(type).NewData();
            d.id = id;
            g.Venue.hall.items.Add(d);
            return d;
        }

        static void Press(VisualElement btn)
        {
            Assert.IsNotNull(btn);
            Assert.IsInstanceOf<Action>(btn.userData);
            ((Action)btn.userData)();
        }

        static VisualElement FindButton(VisualElement root, string text) =>
            root.Query(className: "staff-btn").ToList().FirstOrDefault(b => b.Q<Label>()?.text == text);

        [Test] public void Bouncer_button_names_the_destination_in_both_directions()
        {
            var g = Day(out var staff, out var panel);
            var guard = staff.ForceHire(Role.Guard);
            Assert.IsNull(FindButton(panel.DrawForTest(), "Send to camera desk"));
            var cameras = Put(g, SecurityRoom.Desk, 101);
            var ui = panel.DrawForTest();
            Press(FindButton(ui, "Send to camera desk"));
            Assert.AreSame(guard, staff.WatcherOf(cameras.id));
            Press(FindButton(ui, "Send to floor"));
            Assert.AreEqual(0, guard.table);
            Assert.IsNotNull(FindButton(ui, "Send to camera desk"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Fill_works_with_only_a_cashier_missing(bool withTable)
        {
            var g = Day(out var staff, out var panel);
            if (withTable) staff.Assign(staff.All[0], Put(g, "blackjack", 101).id);
            var desk = Put(g, "cashier", 102);
            desk.len = 2.8f;
            var first = staff.ForceHire(Role.Cashier);
            staff.Assign(first, desk.id);
            var second = staff.ForceHire(Role.Cashier);
            Assert.IsEmpty(staff.EmptyTables());
            Assert.AreEqual(1, staff.EmptyWindows());
            var ui = panel.DrawForTest();
            var fill = FindButton(ui, "Fill the cash desk");
            Assert.IsNotNull(fill);
            Assert.IsTrue(fill.enabledSelf);
            Assert.IsFalse(fill.ClassListContains("off"));
            Press(fill);
            Assert.AreEqual(desk.id, second.table);
            Assert.AreEqual(0, staff.EmptyWindows());
            Assert.IsFalse(ui.Q(className: "fill").enabledSelf);
        }

        [Test] public void Fill_all_seats_assigns_both_roles_and_tracks_remaining_vacancies()
        {
            var g = Day(out var staff, out var panel);
            var table = Put(g, "blackjack", 101);
            var desk = Put(g, "cashier", 102);
            desk.len = 1.4f;
            var cashier = staff.ForceHire(Role.Cashier);
            var ui = panel.DrawForTest();
            Press(FindButton(ui, "Fill all seats"));
            Assert.AreEqual(desk.id, cashier.table);
            Assert.AreEqual(table.id, staff.All[0].table);
            staff.Assign(staff.All[0], 0);
            Assert.IsTrue(FindButton(ui, "Fill the tables").enabledSelf);
        }

        // ---------- rol bazlı toplu eğitim ----------
        [Test] public void Role_filtered_bulk_train_shows_role_chips_and_trains_only_selected_role()
        {
            var g = Day(out var staff, out var panel, cash: 25000);
            var d1 = staff.All[0]; // çırak krupiye, yetenek 1
            d1.loyalty = 3;
            var d2 = staff.ForceHire(Role.Dealer); d2.skill = 2; d2.wage = Staff.WageFor(d2, 2); d2.loyalty = 4;
            var guard = staff.ForceHire(Role.Guard); guard.skill = 2; guard.wage = Staff.WageFor(guard, 2); guard.loyalty = 3;
            var waiterMax = staff.ForceHire(Role.Waiter); waiterMax.skill = StaffTuning.MaxLevel; waiterMax.wage = Staff.WageFor(waiterMax, StaffTuning.MaxLevel);

            var roles = StaffPanel.TrainableRoles(staff);
            CollectionAssert.AreEqual(new[] { (Role.Dealer, 2), (Role.Guard, 1) }, roles);
            Assert.AreEqual("Doormen", StaffPanel.RolePlural(Role.Doorman));
            Assert.AreEqual("Dealers", StaffPanel.RolePlural(Role.Dealer));

            var (dealerCount, dealerCost, dealerWage) = StaffPanel.BulkTrainSummary(staff, Role.Dealer);
            Assert.AreEqual(2, dealerCount);
            Assert.AreEqual(Staff.TrainPrice(d1) + Staff.TrainPrice(d2), dealerCost);
            Assert.AreEqual((Staff.NextWage(d1) - d1.wage) + (Staff.NextWage(d2) - d2.wage), dealerWage);

            var ui = panel.DrawForTest(hire: false);
            Press(FindButton(ui, "Train all (+1)"));

            var roleChips = ui.Query(className: "train-role").ToList();
            CollectionAssert.AreEqual(new[] { "All staff (3)", "Dealers (2)", "Bouncer (1)" }, roleChips.Select(c => c.Q<Label>().text).ToArray());
            Assert.IsTrue(roleChips[0].ClassListContains("on"));

            // Krupiye filtresini seç
            Press(roleChips[1]);
            roleChips = ui.Query(className: "train-role").ToList();
            Assert.IsTrue(roleChips[1].ClassListContains("on"));
            Assert.IsFalse(roleChips[0].ClassListContains("on"));

            var bar = ui.Q(className: "staff-train-all");
            string info = bar.Q<Label>(className: "staff-train-info")?.text;
            StringAssert.Contains("Train 2 dealers (+1 skill)", info);
            StringAssert.Contains(Lang.Money(dealerCost), info);
            StringAssert.Contains(Lang.Money(dealerWage), info);

            var confirm = bar.Q(className: "train-go");
            Assert.AreEqual($"Sure? Train dealers {Lang.Money(dealerCost)}", confirm.Q<Label>().text);
            CollectionAssert.IsEmpty(LangCheck.In(ui), "Rol filtreli toplu eğitimde Türkçe metin olmamalı");

            // Onayla: yalnız krupiyeler eğitilir, fedai ve en yüksek seviyedeki garson değişmez
            int cashBefore = g.Cash;
            Press(confirm);
            Assert.AreEqual(cashBefore - dealerCost, g.Cash);
            Assert.AreEqual((2, 3, 2, StaffTuning.MaxLevel), (d1.skill, d2.skill, guard.skill, waiterMax.skill));
            Assert.AreEqual((4, 5, 3), (d1.loyalty, d2.loyalty, guard.loyalty));
            Assert.IsNull(ui.Q(className: "staff-train-all"));

            // Yetersiz kasada rol filtresi için onay düğmesi kapalı görünür
            var nextDealerCost = StaffPanel.BulkTrainSummary(staff, Role.Dealer).cost;
            g.Set(Stat.Cash, nextDealerCost - 1, "test");
            Press(FindButton(ui, "Train all (+1)"));
            Press(FindButton(ui, "Dealers (2)"));
            confirm = ui.Q(className: "staff-train-all").Q(className: "train-go");
            Assert.IsTrue(confirm.ClassListContains("off"));
            Press(confirm);
            Assert.AreEqual(nextDealerCost - 1, g.Cash);
            Assert.AreEqual((2, 3), (d1.skill, d2.skill));
        }

        // ---------- toplu eğitimde gerçek sadakat özeti ----------
        [Test] public void Bulk_train_loyalty_summary_reports_real_gains_for_single_and_mixed_roles()
        {
            var g = Day(out var staff, out var panel, cash: 30000);
            var d1 = staff.All[0]; // çırak: sadakat 5
            Assert.AreEqual(StaffTuning.MaxLevel, d1.loyalty);

            // Tek rolde hepsi 5 sadakatte
            string singleMax = StaffPanel.BulkTrainGain(new[] { d1 });
            StringAssert.Contains(StaffTuning.Gain(Role.Dealer), singleMax);
            StringAssert.Contains("Loyalty already at max.", singleMax);

            // Tek rolde 1 kişi 5'in altında
            d1.loyalty = 3;
            string singleOne = StaffPanel.BulkTrainGain(new[] { d1 });
            StringAssert.Contains(StaffTuning.Gain(Role.Dealer), singleOne);
            StringAssert.Contains("Loyalty +1.", singleOne);

            // Tek rolde birden fazla kişi, hepsi 5'in altında
            var d2 = staff.ForceHire(Role.Dealer); d2.skill = 2; d2.loyalty = 4;
            var d3 = staff.ForceHire(Role.Dealer); d3.skill = 2; d3.loyalty = 2;
            string singleAll = StaffPanel.BulkTrainGain(new[] { d1, d2, d3 });
            StringAssert.Contains(StaffTuning.Gain(Role.Dealer), singleAll);
            StringAssert.Contains("Loyalty +1 each.", singleAll);

            // Tek rolde kısmi sadakat artışı (2'si artar, 1'i zaten 5)
            d3.loyalty = StaffTuning.MaxLevel;
            string singlePartial = StaffPanel.BulkTrainGain(new[] { d1, d2, d3 });
            StringAssert.Contains(StaffTuning.Gain(Role.Dealer), singlePartial);
            StringAssert.Contains("Loyalty +1 for 2 of 3 (1 at max).", singlePartial);

            // Karma kadro: hepsi 5'in altında
            var guard = staff.ForceHire(Role.Guard); guard.skill = 2; guard.loyalty = 3;
            d3.loyalty = 3;
            Assert.AreEqual("Each worker gains +1 skill and +1 loyalty.", StaffPanel.BulkTrainGain(new[] { d1, d2, guard }));

            // Karma kadro: kısmi (1'i zaten 5)
            d2.loyalty = StaffTuning.MaxLevel;
            Assert.AreEqual("Each worker gains +1 skill. Loyalty +1 for 2 of 3 (1 at max).", StaffPanel.BulkTrainGain(new[] { d1, d2, guard }));

            // Karma kadro: hepsi zaten 5
            d1.loyalty = StaffTuning.MaxLevel;
            guard.loyalty = StaffTuning.MaxLevel;
            Assert.AreEqual("Each worker gains +1 skill. Loyalty already at max.", StaffPanel.BulkTrainGain(new[] { d1, d2, guard }));

            // Ekranda gösterilen satır ile gerçek sadakat artışı tutarlı
            d1.loyalty = 3;
            d2.loyalty = StaffTuning.MaxLevel;
            d3.loyalty = StaffTuning.MaxLevel;
            guard.loyalty = 4;
            var ui = panel.DrawForTest(hire: false);
            Press(FindButton(ui, "Train all (+1)"));
            (string text, string tip) Shown()
            {
                var gain = ui.Q(className: "staff-train-all").Q<Label>(className: "staff-train-gain");
                var row = gain.parent.parent;
                Assert.AreEqual(PickingMode.Position, row.pickingMode);
                return (gain.text, row.tooltip);
            }
            var (shortMixed, shownMixed) = Shown();
            Assert.AreEqual("Everyone gets better at their job", shortMixed);
            Assert.AreEqual("Each worker gains +1 skill. Loyalty +1 for 2 of 4 (2 at max).", shownMixed);

            Press(FindButton(ui, "Dealers (3)"));
            var (shortDealers, shownDealers) = Shown();
            Assert.AreEqual(StaffTuning.GainShort(Role.Dealer), shortDealers);
            StringAssert.Contains(StaffTuning.Gain(Role.Dealer), shownDealers);
            StringAssert.Contains("Loyalty +1 for 1 of 3 (2 at max).", shownDealers);

            int loyaltyBeforeSum = d1.loyalty + d2.loyalty + d3.loyalty;
            Press(ui.Q(className: "staff-train-all").Q(className: "train-go"));
            int loyaltyAfterSum = d1.loyalty + d2.loyalty + d3.loyalty;
            Assert.AreEqual(1, loyaltyAfterSum - loyaltyBeforeSum, "yalnız sadakati 5'in altında olan 1 krupiye artmalı");
        }

        // ---------- boş masalar için toplu krupiye alımı ----------
        [Test] public void Bulk_dealer_hire_fills_casino_empty_tables_with_two_clicks_and_keeps_candidates()
        {
            var g = Day(out var staff, out var panel, cash: 50000);
            g.OpenMap();
            g.MoveIn(Make.Room(3), 0);
            g.Set(Stat.Cash, 50000, "test");

            // Kumarhanenin 14 krupiyeli masası: 5 rulet, 4 blackjack, 2 barbut, 2 hilo, 1 poker
            int nextId = 1;
            for (int i = 0; i < 5; i++) Put(g, "roulette", nextId++);
            for (int i = 0; i < 4; i++) Put(g, "blackjack", nextId++);
            for (int i = 0; i < 2; i++) Put(g, "barbut", nextId++);
            for (int i = 0; i < 2; i++) Put(g, "hilo", nextId++);
            Put(g, "poker", nextId++);
            Assert.AreEqual(14, staff.EmptyTables().Count);

            int unitFee = StaffTuning.HireFee(Role.Dealer, 1, 3);
            int unitWage = StaffTuning.Wage(Role.Dealer, 1, 3);
            var (count, cost, wages) = staff.BulkDealerSummary();
            Assert.AreEqual((14, 14 * unitFee, 14 * unitWage), (count, cost, wages));
            Assert.IsNull(staff.WhyCannotHireDealers());

            var poolBefore = staff.Pool(Role.Dealer).Select(w => w.id).ToArray();
            var ui = panel.DrawForTest(hire: true);

            // Tekil 3 aday kartı korunur
            Assert.AreEqual(3, ui.Query(className: "hire").ToList().Count);
            var bulkBtn = ui.Q(className: "hire-bulk");
            Assert.IsNotNull(bulkBtn);
            Assert.AreEqual($"Hire 14 dealers {Lang.Money(cost)}", bulkBtn.Q<Label>().text);
            Assert.IsFalse(bulkBtn.ClassListContains("ask"));
            Assert.IsNull(ui.Q(className: "staff-bulk-note"));

            // İlk tık onay ister, para düşmez ve kimse alınmaz
            int cashBefore = g.Cash;
            Press(bulkBtn);
            Assert.AreEqual(cashBefore, g.Cash);
            Assert.AreEqual(0, staff.All.Count);
            bulkBtn = ui.Q(className: "hire-bulk");
            Assert.AreEqual($"Sure? Hire 14 dealers {Lang.Money(cost)}", bulkBtn.Q<Label>().text);
            Assert.IsTrue(bulkBtn.ClassListContains("ask"));
            var note = ui.Q<Label>(className: "staff-bulk-note");
            Assert.IsNotNull(note);
            StringAssert.Contains("Skill 1 dealers for 14 empty tables", note.text);
            StringAssert.Contains(Lang.Money(wages), note.text);
            CollectionAssert.IsEmpty(LangCheck.In(ui), "Toplu krupiye alım ekranında Türkçe metin olmamalı");

            // İkinci tık 14 krupiyeyi işe alır ve bütün boş masalara oturtur
            Press(bulkBtn);
            Assert.AreEqual(cashBefore - cost, g.Cash);
            Assert.AreEqual(14, staff.Count(Role.Dealer));
            Assert.AreEqual(0, staff.EmptyTables().Count);
            Assert.IsTrue(staff.All.All(w => w.Role == Role.Dealer && w.skill == 1 && w.table != 0));
            CollectionAssert.AreEqual(poolBefore, staff.Pool(Role.Dealer).Select(w => w.id).ToArray(), "aday havuzu korunur");
            CollectionAssert.AllItemsAreUnique(staff.All.Select(w => w.name).Concat(staff.Pool(Role.Dealer).Select(w => w.name)).ToList());
            Assert.IsNull(ui.Q(className: "hire-bulk"), "boş masa kalmayınca toplu alım düğmesi gizlenir");
        }

        [Test] public void Bulk_dealer_hire_checks_cash_and_resets_confirmation_on_other_actions()
        {
            var g = Day(out var staff, out var panel, cash: 5000);
            Assert.AreEqual("No empty tables", staff.WhyCannotHireDealers());
            var ui = panel.DrawForTest(hire: true);
            Assert.IsNull(ui.Q(className: "hire-bulk"));

            Put(g, "blackjack", 1);
            Put(g, "hilo", 2);
            Put(g, "barbut", 3);
            var (_, cost, _) = staff.BulkDealerSummary();

            // Kasa yetmezse kapalı görünür, onay açılmaz ve kimse alınmaz
            g.Set(Stat.Cash, cost - 1, "test");
            Assert.AreEqual("Not enough cash", staff.WhyCannotHireDealers());
            ui = panel.DrawForTest(hire: true);
            var bulkBtn = ui.Q(className: "hire-bulk");
            Assert.IsTrue(bulkBtn.ClassListContains("off"));
            Press(bulkBtn);
            bulkBtn = ui.Q(className: "hire-bulk");
            Assert.IsFalse(bulkBtn.ClassListContains("ask"));
            Assert.AreEqual(3, staff.EmptyTables().Count);

            // Yeterli kasada ilk tık onay açar, tekil aday kartına basmak toplu onayı kapatır
            g.Set(Stat.Cash, 5000, "test");
            ui = panel.DrawForTest(hire: true);
            Press(ui.Q(className: "hire-bulk"));
            Assert.IsTrue(ui.Q(className: "hire-bulk").ClassListContains("ask"));

            Press(ui.Query(className: "hire").ToList()[0]);
            Assert.IsFalse(ui.Q(className: "hire-bulk").ClassListContains("ask"));
            Assert.IsTrue(ui.Query(className: "hire").ToList()[0].ClassListContains("ask"));
        }

        // ---------- ilk bedava krupiye kuralı açığı ----------
        [Test] public void Firing_all_dealers_with_cash_does_not_reopen_free_dealer_hiring()
        {
            var g = Day(out var staff, out var panel, cash: 5000);
            staff.Fire(staff.All[0]); // çırak kovuldu, krupiye sayısı 0 ama kasa $5,000
            Assert.AreEqual(0, staff.Count(Role.Dealer));

            var ui = panel.DrawForTest(hire: true);
            var pool = staff.Pool(Role.Dealer);
            foreach (var c in pool)
            {
                int expected = StaffTuning.HireFee(Role.Dealer, c.skill, 1);
                Assert.AreEqual(expected, staff.HireFee(c), "parası varken tüm krupiyeleri kovmak bedava alım açmamalı");
            }
            foreach (var btn in ui.Query(className: "hire").ToList())
                StringAssert.DoesNotContain("(free)", btn.Q<Label>().text);

            int fee = staff.HireFee(pool[0]);
            int beforeCash = g.Cash;
            Assert.IsNotNull(staff.Hire(Role.Dealer, 0));
            Assert.AreEqual(beforeCash - fee, g.Cash);

            // 3. mekânda tüm krupiyeleri kovup 5. seviye adayı bedava çekme açığı kapalı
            g.OpenMap();
            g.MoveIn(Make.Room(3), 0);
            g.Set(Stat.Cash, 5000, "test");
            var high = staff.Pool(Role.Dealer).OrderByDescending(w => w.skill).First();
            high.skill = StaffTuning.MaxLevel;
            high.wage = StaffTuning.Wage(Role.Dealer, StaffTuning.MaxLevel, 3);
            Assert.AreEqual(160, staff.HireFee(high));

            // Kasa en ucuz adaya yetiyorsa pahalı aday bedava olmaz
            var low = staff.Pool(Role.Dealer).First(w => w != high);
            low.skill = 1;
            low.wage = StaffTuning.Wage(Role.Dealer, 1, 3);
            int lowFee = StaffTuning.HireFee(Role.Dealer, 1, 3);
            g.Set(Stat.Cash, lowFee, "test");
            Assert.AreEqual(lowFee, staff.HireFee(low));
            Assert.AreEqual(160, staff.HireFee(high));

            // Gerçekten parasız oyuncu ($0) kilitlenmez; ilk krupiyeden sonra ikinci ücretli olur
            g.Set(Stat.Cash, 0, "test");
            Assert.AreEqual(0, staff.HireFee(high));
            var rescued = staff.Hire(Role.Dealer, 0);
            Assert.IsNotNull(rescued);
            Assert.AreEqual(0, g.Cash);
            Assert.Greater(staff.HireFee(staff.Pool(Role.Dealer)[0]), 0);
            Assert.AreEqual("Not enough cash", staff.WhyCannotHire(Role.Dealer, 0));

            // Kaydedip yükleyince de aynı kural korunur
            g.Set(Stat.Cash, 5000, "test");
            staff.Fire(rescued);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var loadedStaff = new Staff();
            var loadedGame = Game.Open(loadedStaff);
            loadedGame.Load(file);
            Assert.Greater(loadedStaff.HireFee(loadedStaff.Pool(Role.Dealer)[0]), 0);
        }

        // ---------- yeni stillerde kontrast ve 720p düğme yüksekliği ----------
        [Test] public void New_bulk_styles_keep_contrast_and_720p_button_height()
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

            foreach (var sel in new[] { ".btn.staff-btn.train-role", ".btn.staff-btn.hire-bulk" })
            {
                float px = Mathf.Max(ContrastTests.Press, float.Parse(Prop(sel, "height").Replace("px", ""), CultureInfo.InvariantCulture));
                Assert.GreaterOrEqual(px * 2f / 3f, 32f, sel);
            }

            float noteSize = float.Parse(Prop(".staff-bulk-note", "font-size").Replace("px", ""), CultureInfo.InvariantCulture);
            Assert.GreaterOrEqual(noteSize, 18f);
            Assert.GreaterOrEqual(Ratio(Prop(".staff-bulk-note", "color"), ContrastTests.WithTokens("var(--slate)")), Least, ".staff-bulk-note");
        }
    }
}
