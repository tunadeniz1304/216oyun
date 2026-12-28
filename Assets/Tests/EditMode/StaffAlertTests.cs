using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Gergin gecede salon sıkılaşır (#924).
    public class StaffAlertTests
    {
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd; Game g; Staff staff; Police police;

        [SetUp] public void Up()
        {
            oldWorld = World.I; oldCrowd = Crowd.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            staff = new Staff(); police = new Police(); g = Make.Day(staff, police, new StaffAlert());
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
            world.nav.Rebuild(world.data.room, Enumerable.Empty<Obb>());
            g.Set(Stat.Heat, 20, "Test");
            foreach (var r in new[] { Role.Guard, Role.Doorman, Role.Waiter }) staff.ForceHire(r);
        }

        [TearDown] public void Down()
        {
            Game.Close();
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd;
        }

        void Night() { g.Core.night = PoliceNumbers.SafeNights + 1; g.OpenNight(); }
        void Tick(float seconds) { for (float t = 0; t < seconds; t += .1f) g.Tick(.1f); }
        int Ready => staff.All.Count(StaffAlert.On);

        [Test] public void A_calm_night_changes_nothing()
        {
            Night(); g.Set(Stat.Heat, PoliceNumbers.RaidHot - 1, "Test"); Tick(8);
            Assert.IsFalse(StaffAlert.Tense(g));
            Assert.AreEqual(0, Ready);
            StringAssert.DoesNotContain("alert", GaugeInfo.HeatNote(g));
        }

        [Test] public void Heat_brings_everyone_to_order_one_by_one_and_back()
        {
            Night(); g.Set(Stat.Heat, PoliceNumbers.RaidHot, "Test"); Tick(.2f);
            Assert.AreEqual(0, Ready, "hemen değil");
            StringAssert.Contains("Staff on alert.", GaugeInfo.HeatNote(g));
            Tick(StaffAlert.Slowest + .3f);
            Assert.AreEqual(staff.All.Count, Ready);
            g.Set(Stat.Heat, 30, "Test"); Tick(.2f);
            Assert.AreEqual(staff.All.Count, Ready, "dönüş de hemen değil");
            StringAssert.DoesNotContain("alert", GaugeInfo.HeatNote(g));
            Tick(StaffAlert.Slowest + .3f);
            Assert.AreEqual(0, Ready);
        }

        [Test] public void A_raid_rumour_is_enough_but_a_paid_one_is_not()
        {
            Night(); police.Rumour(.5f); Assert.IsFalse(StaffAlert.Tense(g));
            police.Rumour(PoliceNumbers.RumourTimes); Assert.IsTrue(StaffAlert.Tense(g));
        }

        [Test] public void The_day_is_never_tense()
        {
            g.Set(Stat.Heat, 100, "Test");
            Assert.IsFalse(StaffAlert.Tense(g));
            StringAssert.DoesNotContain("alert", GaugeInfo.HeatNote(g));
        }

        [Test] public void A_new_night_starts_calm()
        {
            Night(); g.Set(Stat.Heat, 80, "Test"); Tick(StaffAlert.Slowest + 1); Assert.Greater(Ready, 0);
            g.Find<StaffAlert>().NightStart();
            Assert.AreEqual(0, Ready);
        }

        [Test] public void Delays_are_small_and_not_the_same()
        {
            var all = Enumerable.Range(1, 11).Select(i => StaffAlert.Delay(new Worker { id = i })).ToList();
            Assert.That(all, Has.All.InRange(.5f, StaffAlert.Slowest));
            Assert.Greater(all.Distinct().Count(), 5);
        }
    }
}
