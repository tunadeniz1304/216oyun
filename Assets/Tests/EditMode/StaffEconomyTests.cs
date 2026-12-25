using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// #593: eğitim bedeli, sabah gelen adaylar, muhasebeci maaşı, fedai tavanı ve Hasan'ın hafızası.
    public class StaffEconomyTests
    {
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static Game Day(out Staff staff, params GameSystem[] more)
        {
            staff = new Staff();
            var g = Make.Day(more.Append(staff).ToArray());
            g.Set(Stat.Cash, 9000, "test");
            return g;
        }

        // ---------- eğitim ve adaylar ----------
        [Test] public void Training_costs_about_as_much_as_finding_the_same_skill_outside([Values(1, 2, 3)] int tier)
        {
            foreach (var r in StaffTuning.Roles)
                for (int skill = 1; skill < StaffTuning.MaxLevel; skill++)
                {
                    int train = StaffTuning.TrainPrice(r, skill, tier), hire = StaffTuning.HireFee(r, skill + 1, tier) + StaffTuning.RefreshPriceOf(tier);
                    Assert.LessOrEqual(train, StaffTuning.HireFee(r, skill + 1, tier) * 2 + 1, $"{r} {skill}");
                    if (r is not (Role.Manager or Role.Singer or Role.Accountant)) Assert.Less(train, hire * 1.5f, $"{r} {skill}");
                }
        }

        [Test] public void Training_also_earns_loyalty()
        {
            Day(out var s);
            var w = s.ForceHire(Role.Guard);
            w.skill = 2; w.loyalty = 3;
            Assert.IsTrue(s.Train(w));
            Assert.AreEqual((3, 4), (w.skill, w.loyalty));
            w.loyalty = StaffTuning.MaxLevel;
            Assert.IsTrue(s.Train(w));
            Assert.AreEqual(StaffTuning.MaxLevel, w.loyalty);
        }

        [Test] public void Only_one_new_candidate_comes_each_morning()
        {
            var g = Day(out var s);
            var before = s.Pool(Role.Guard).Select(w => w.id).ToArray();
            g.SkipNight(); g.NextDay();
            var after = s.Pool(Role.Guard).Select(w => w.id).ToArray();
            Assert.AreEqual(3, after.Length);
            CollectionAssert.AreEqual(before.Skip(1), after.Take(2), "en eskisi gider, kalanlar bekler");
            Assert.AreEqual(3, s.Pool(Role.Guard).Select(w => w.skill).Distinct().Count());

            g.Set(Stat.Cash, 9000, "test");
            for (int i = 0; i < 3; i++) Assert.IsNotNull(s.Hire(Role.Guard, 0));
            Assert.AreEqual(0, s.Pool(Role.Guard).Count);
            g.SkipNight(); g.NextDay();
            Assert.AreEqual(1, s.Pool(Role.Guard).Count, "boşalan havuz birer birer dolar");
        }

        [Test] public void Performers_all_change_each_morning()
        {
            var g = Day(out var s);
            var before = s.Pool(Role.Singer).Select(w => w.id).ToArray();
            g.SkipNight(); g.NextDay();
            Assert.AreEqual(3, s.Pool(Role.Singer).Count);
            CollectionAssert.IsEmpty(s.Pool(Role.Singer).Select(w => w.id).Intersect(before));
        }

        // ---------- muhasebeci ----------
        [TestCase(2)] [TestCase(3)]
        public void A_good_accountant_pays_for_himself_with_every_room_open(int tier)
        {
            var g = Make.Map(new Staff(), new Rooms());
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            int rent = CostNumbers.Rent[tier - 1] + RoomDefs.FrontOf(tier).rent + Rooms.OnSale.Sum(r => Rooms.RentOf(r, 0, tier));
            float power = rent * .1f; // az elektrik: salon doldukça indirim daha da büyür
            foreach (int skill in new[] { 4, 5 })
            {
                float saved = (rent + power) * StaffTuning.AccountantCosts * skill;
                int wage = StaffTuning.Wage(Role.Accountant, skill, tier);
                TestContext.Out.WriteLine($"T{tier} skill {skill}: rent {rent}, saved {saved:0}, wage {wage}");
                Assert.GreaterOrEqual(saved, wage * .9f, $"yetenek {skill}");
            }
        }

        [Test] public void The_accountant_says_the_big_help_is_with_bribes() =>
            StringAssert.Contains("big help is with bribes", StaffTuning.About(Role.Accountant));

        // ---------- fedai ----------
        [Test] public void The_guard_limit_matches_the_protection_limit()
        {
            int max = StaffTuning.Max(Role.Guard);
            Assert.AreEqual(4, max);
            Assert.AreEqual(PoliceNumbers.BlockMost, PoliceNumbers.BlockChance(max - 1, false, false), 1e-4f, "tavan en çok bir kişi önce dolar");
            Assert.Less(PoliceNumbers.BlockChance(max - 2, false, false), PoliceNumbers.BlockMost);
            string about = StaffTuning.About(Role.Guard);
            StringAssert.Contains("25%", about);
            StringAssert.Contains("85%", about);
        }

        [Test] public void Extra_guards_in_an_old_save_stay()
        {
            var g = Day(out var s);
            for (int i = 0; i < 6; i++) s.ForceHire(Role.Guard);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var again = new Staff();
            Game.Open(again).Load(file);
            Assert.AreEqual(6, again.Count(Role.Guard));
            Assert.AreEqual("You have enough", again.WhyLocked(Role.Guard));
        }

        // ---------- Hasan Amca ----------
        [Test] public void Hasan_comes_back_with_his_skill_raise_and_loyalty()
        {
            var events = new Events(new HasanEvent());
            var g = Day(out var s, events, new HasanMemory());
            string Offer() => events.Find("6.1") is HasanEvent e ? e.Fill(e.Text.Option("job").label) : "";
            StringAssert.Contains(Lang.Money(StaffTuning.Wage(Role.Waiter, 2)), Offer());

            var w = s.HireHasan();
            s.AddSkill(w, 2);
            s.Raise(w, 7);
            w.loyalty = 3;
            int wage = w.wage, id = w.id;
            s.Fire(w);

            // arada kaydedilip yüklense de hatırlanır
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            events = new Events(new HasanEvent());
            s = new Staff();
            g = Game.Open(s, events, new HasanMemory());
            g.Load(file);
            StringAssert.Contains(Lang.Money(wage), Offer(), "kart gerçek maaşı yazar");

            Assert.IsNull(events.Try("6.1"));
            events.Pick("job");
            var back = s.All.Single(x => x.who == Worker.Hasan);
            Assert.AreEqual((4, 3, 7, wage), (back.skill, back.loyalty, back.raise, back.wage));
            Assert.AreNotEqual(id, back.id);
            s.AddSkill(back, 1);
            Assert.AreEqual(StaffTuning.Wage(Role.Waiter, 5) + 7, back.wage, "zam eğitimde de korunur");
        }

        [Test] public void A_save_without_the_memory_starts_him_fresh()
        {
            var g = Day(out var s);
            s.Data.hasan = null;
            var w = s.HireHasan();
            Assert.AreEqual((HasanTuning.Skill, HasanTuning.Loyalty, 0), (w.skill, w.loyalty, w.raise));
            Assert.AreEqual(StaffTuning.Wage(Role.Waiter, HasanTuning.Skill), w.wage);
        }
    }
}
