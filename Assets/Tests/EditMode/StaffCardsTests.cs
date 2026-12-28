using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    public class StaffCardsTests
    {
        Game g;
        Staff staff;
        StaffPanel panel;
        StaffTips tips;

        [SetUp] public void Up()
        {
            g = Make.Day(staff = new Staff(), panel = new StaffPanel(), tips = new StaffTips(), new Renovation());
        }

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Morning() { g.SkipNight(); g.NextDay(); Assert.AreEqual(Phase.Day, g.Phase); }

        void Put(string type)
        {
            var item = Catalog.Get(type).NewData();
            item.id = g.Venue.hall.nextId++;
            item.len = 1;
            g.Venue.hall.items.Add(item);
        }

        [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void Rows_and_candidates_show_skill_and_loyalty(int skill)
        {
            var candidate = staff.Pool(Role.Dealer)[0];
            staff.All[0].skill = candidate.skill = skill;
            staff.All[0].loyalty = candidate.loyalty = 1;
            var row = panel.DrawForTest().Q(className: "staff-row");
            var card = panel.DrawForTest(true).Q(className: "staff-card");
            Assert.IsFalse(card.ClassListContains("entering"));
            foreach (var view in new[] { row, card })
            {
                Assert.AreEqual(skill == 4, view.ClassListContains("tier-4"));
                Assert.AreEqual(skill == 5, view.ClassListContains("tier-5"));
                var icons = view.Query<Icon>(className: "staff-dot").ToList();
                Assert.AreEqual(10, icons.Count);
                for (int i = 0; i < 10; i++)
                {
                    Assert.AreEqual(i < 5 ? Ico.Star : Ico.Heart, icons[i].Kind);
                    Assert.AreEqual(i < skill || i == 5, icons[i].ClassListContains("full"));
                }
                var labels = view.Query<Label>(className: "staff-warning").ToList();
                Assert.AreEqual("45% chance each night", labels.Single(l => l.text == "May steal").tooltip);
                Assert.AreEqual("May quit if wages go unpaid", labels.Single(l => l.text == "About to quit").tooltip);
                StringAssert.Contains("45% chance each night", view.Query(className: "staff-stat").ToList()[1].tooltip);
            }
        }

        [Test] public void A_small_risk_is_only_on_the_hearts_and_other_roles_only_quit()
        {
            staff.All[0].loyalty = 3;
            staff.ForceHire(Role.Guard).loyalty = 1;
            var rows = panel.DrawForTest().Query(className: "staff-row").ToList();
            Assert.IsNull(rows[0].Q(className: "staff-warning"));
            StringAssert.Contains("8% chance each night", rows[0].Query(className: "staff-stat").ToList()[1].tooltip);
            Assert.AreEqual("About to quit", rows[1].Query<Label>(className: "staff-warning").ToList().Single().text);
            Assert.AreEqual(StaffPanel.LoyaltyHint, rows[1].Query(className: "staff-stat").ToList()[1].tooltip);
        }

        [Test] public void Gains_include_the_base_and_the_extra_per_point()
        {
            string extra = $", +{StaffTuning.PerSkill} per skill point";
            Assert.AreEqual($"Security +{StaffTuning.GuardSecurity}{extra}", StaffTuning.Gain(Role.Guard));
            Assert.AreEqual($"Comfort +{StaffTuning.CleanerComfort}{extra}", StaffTuning.Gain(Role.Janitor));
            Assert.AreEqual($"Security +{StaffTuning.DoormanSecurity}{extra}. Turns away {Mathf.RoundToInt(100 * HiddenNumbers.TurnAway)}% per skill point", StaffTuning.Gain(Role.Doorman));
            Assert.AreEqual($"Old venue income {Mathf.RoundToInt(100 * OldVenueNumbers.Share)}%, +{Mathf.RoundToInt(100 * OldVenueNumbers.PerSkill)}% per skill point", StaffTuning.Gain(Role.Manager));
            StringAssert.StartsWith(StaffTuning.Gain(Role.Guard), StaffPanel.BulkTrainGain(new[] { staff.ForceHire(Role.Guard) }));
        }

        [Test] public void Theft_falls_with_each_heart()
        {
            var chances = Enumerable.Range(1, 5).Select(StaffEventTuning.TheftChance).ToArray();
            CollectionAssert.AreEqual(new[] { .45f, .20f, .08f, .02f, 0f }, chances);
            for (int i = 1; i < chances.Length; i++) Assert.Less(chances[i], chances[i - 1]);
        }

        [TestCase(3)] [TestCase(4)]
        public void A_settled_dealer_can_steal_even_above_the_partner_limit(int loyalty)
        {
            g = Make.Day(staff = new Staff(), new StaffTrouble());
            Put("blackjack");
            staff.FillTables();
            var dealer = staff.All[0];
            dealer.loyalty = loyalty;
            for (int i = 0; i < StaffEventTuning.Settled; i++) Morning();
            // Şansın altında kalan bir zar seç.
            for (g.Core.seed = 1; g.Core.seed < 1000; g.Core.seed++)
                if (g.Dice("theft" + dealer.id).NextDouble() < StaffEventTuning.TheftChance(loyalty)) break;
            int before = g.Cash;
            Morning();
            Assert.Less(g.Cash, before);
        }

        [Test] public void Unpaid_names_the_first_worker_at_one_after_the_drop()
        {
            const string warning = "You cannot pay tonight's wages. Loyalty will drop.";
            g.Set(Stat.Cash, 0, "test");
            Assert.AreEqual(warning, panel.DrawForTest().Q<Label>(className: "staff-unpaid").text);
            staff.All[0].loyalty = 2;
            staff.ForceHire(Role.Guard).loyalty = 1;
            Assert.AreEqual($"{warning} {staff.All[0].name} may quit.", panel.DrawForTest().Q<Label>(className: "staff-unpaid").text);
            Assert.IsNull(panel.DrawForTest(true).Q(className: "staff-unpaid"));
            g.Set(Stat.Cash, staff.Wages, "test");
            Assert.IsNull(panel.DrawForTest().Q(className: "staff-unpaid"));
        }

        [Test] public void Morning_picks_one_tip_in_order_and_rechecks_it()
        {
            Put("blackjack");
            for (int i = 0; i <= VenueNumbers.MachineLimit; i++) Put("slot");
            g.Set(Stat.Cash, 0, "test");
            Assert.IsNull(panel.DrawForTest().Q(className: "staff-tip"));
            Morning();
            Assert.AreEqual("A table has no dealer. Fill the tables.", tips.Today);
            Assert.IsFalse(tips.Data.seen.Exists(s => s.key == "wages"), "maaş uyarısı ipucu olmamalı");
            var bubble = panel.DrawForTest().Q(className: "staff-tip");
            Assert.IsNotNull(bubble.Q(className: "staff-face"));
            Assert.AreEqual($"{staff.All[0].name}: {tips.Today}", bubble.Q<Label>().text);
            staff.FillTables();
            Assert.IsNull(tips.Today);
            Morning();
            Assert.AreEqual("New wiring runs all machines.", tips.Today);
        }

        [Test] public void Table_tip_counts_missing_dealers()
        {
            Put("blackjack");
            Put("roulette");
            staff.FillTables();
            Morning();
            Assert.AreEqual("Two tables, one dealer. Hire one.", tips.Today);
            Put("blackjack");
            Assert.AreEqual("Three tables, one dealer. Hire two.", tips.Today);
        }

        [Test] public void The_pick_and_five_night_wait_survive_loading_without_opening_staff()
        {
            Put("blackjack");
            g.Set(Stat.Cash, 0, "test");
            Morning();
            const string tableTip = "A table has no dealer. Fill the tables.";
            Assert.AreEqual(tableTip, tips.Today);
            var file = g.ToSave();
            g = Game.Open(new Staff(), tips = new StaffTips());
            g.Load(file);
            Assert.AreEqual(tableTip, tips.Today);
            for (int i = 1; i < 5; i++) { Morning(); Assert.IsNull(tips.Today); }
            Morning();
            Assert.AreEqual(tableTip, tips.Today);
        }

        [Test] public void No_tip_during_guidance_or_without_a_speaker()
        {
            var guide = new FirstNight();
            g = Make.Day(staff = new Staff(), tips = new StaffTips(), guide);
            g.Set(Stat.Cash, -1, "test");
            tips.DayStart();
            Assert.IsNull(tips.Today);
            guide.Data.done = true;
            staff.Fire(staff.All[0]);
            tips.DayStart();
            Assert.IsNull(tips.Today);
            Assert.IsEmpty(tips.Data.seen);
        }
    }
}
