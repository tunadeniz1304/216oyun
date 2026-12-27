using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Bar çalışanlarının payı toplanır ve sınırlıdır; güveni düşük yere daha az müşteri gelir, adı çıkar (#786).
    public class BarStaffTests
    {
        [TearDown] public void Down() => Game.Close();

        static Game Bar(out Staff s, int tier = 2, int bars = 1)
        {
            s = new Staff(); var g = Make.Map(s, new NightShift()); g.MoveIn(Make.Room(tier), 0); g.Add(Stat.Cash, 90000, "Test"); s.Data.workers.Clear();
            for (int i = 0; i < bars; i++) { var d = Catalog.Get("bar").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); }
            return g;
        }
        static Worker Add(Staff s, Role r, int skill) { var w = s.ForceHire(r); w.loyalty = 3; s.AddSkill(w, skill - w.skill); return w; }

        [Test] public void Each_person_adds_the_same_no_matter_who_else_works()
        {
            var g = Bar(out var s); float before = g.Value(Mod.DrinkIncome);
            for (int i = 0; i < 5; i++) { Add(s, Role.Waiter, 3); Assert.AreEqual(before + .12f, g.Value(Mod.DrinkIncome), 1e-4f, i + 1 + ". garson"); before = g.Value(Mod.DrinkIncome); }
            Add(s, Role.Bartender, 5); Assert.AreEqual(before + .5f, g.Value(Mod.DrinkIncome), 1e-4f, "barmen");
        }

        [Test] public void A_full_bar_stops_at_the_limit()
        {
            var g = Bar(out var s, 3, 3); for (int i = 0; i < 6; i++) Add(s, Role.Waiter, 5); for (int i = 0; i < 3; i++) Add(s, Role.Bartender, 5);
            Assert.AreEqual(1 + StaffTuning.DrinksMost, g.Value(Mod.DrinkIncome), 1e-4f); Assert.Greater(1.2f * 6 + 1.5f * 3, StaffTuning.DrinksMost);
            StringAssert.Contains("More people will not raise it", s.BarNote);
            s.Data.workers.RemoveAll(w => w.Role == Role.Bartender); Assert.AreEqual("Your bar staff adds 120% to drinks now, 150% at most.", s.BarNote); Assert.IsFalse(LangCheck.IsTurkish(s.BarNote));
        }

        [Test] public void Other_bonuses_still_multiply_the_staff()
        {
            var g = Bar(out var s); Add(s, Role.Waiter, 5); var sheet = g.Explain(Mod.DrinkIncome); Assert.AreEqual(1, sheet.Count(l => l.why == "Bar staff"), "tek satır"); Assert.AreEqual(1.2f, sheet.Single(l => l.why == "Bar staff").times, 1e-4f);
        }

        // ---------- düşük güven ----------
        [Test] public void Only_low_trust_keeps_guests_away()
        {
            Assert.AreEqual(1, NightNumbers.TrustDemand(100)); Assert.AreEqual(1, NightNumbers.TrustDemand(Tuning.TrustLow)); float was = 1;
            for (float t = Tuning.TrustLow - 1; t >= 0; t--) { Assert.Less(NightNumbers.TrustDemand(t), was); was = NightNumbers.TrustDemand(t); }
            Assert.AreEqual(1 - NightNumbers.DistrustFewer, NightNumbers.TrustDemand(0), 1e-4f);
        }

        [Test] public void The_plan_and_the_panel_see_it()
        {
            var g = Bar(out _); for (int i = 0; i < 12; i++) { var d = Catalog.Get("roulette").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); }
            g.Set(Stat.Reputation, 60, "Test"); g.Set(Stat.Trust, 50, "Test"); int fine = g.Find<NightShift>().Plan().guests; g.Set(Stat.Trust, 0, "Test"); int low = g.Find<NightShift>().Plan().guests;
            Assert.AreEqual(fine * (1 - NightNumbers.DistrustFewer), low, 1); Assert.AreEqual(1, g.Explain(Mod.Demand).Count(l => l.why == "Low customer trust"));
            g.Set(Stat.Trust, 50, "Test"); Assert.IsFalse(g.Explain(Mod.Demand).Exists(l => l.why == "Low customer trust"));
        }

        [TestCase(1, 5f, 0f)] [TestCase(2, 5f, 1f)] [TestCase(3, 5f, 1.5f)] [TestCase(3, 60f, 0f)] public void The_name_of_a_distrusted_house_suffers(int tier, float trust, float most)
        {
            var g = Make.Map(new NightShift()); g.MoveIn(Make.Room(tier), 0); g.Add(Stat.Cash, 90000, "Test"); for (int i = 0; i < 3; i++) { var d = Catalog.Get("slot").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); }
            g.Set(Stat.Reputation, 60, "Test"); g.Set(Stat.Trust, trust, "Test"); Make.PlayNight(g);
            float lost = -g.Report.lines.Where(l => l.stat == Stat.Reputation && l.why == "Low customer trust").Sum(l => l.amount);
            if (most == 0) Assert.AreEqual(0, lost); else Assert.That(lost, Is.InRange(.1f, most));
        }
    }
}
