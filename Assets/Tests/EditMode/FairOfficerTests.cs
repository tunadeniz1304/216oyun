using System;
using System.Collections.Generic;
using System.Linq;
using Casino.EditorTools;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Sivil polisin adil süresi, tanınan polisi uğurlamak, sarhoşun sıklığı ve denge raporundaki simgeler (#602).
    public class FairOfficerTests
    {
        class Brawl : BrawlEvent { public override float Chance => 0; }

        Game g; Events events; NightShift shift; HiddenGuests hidden; GameObject helper;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; if (helper) Object.DestroyImmediate(helper); }

        /// Kapıları açık, masaları dolu bir 2. mekân; kendiliğinden sivil polis ve hileci gelmez.
        void Hall(int doorman = 0)
        {
            var staff = new Staff(); shift = new NightShift(); hidden = new HiddenGuests(); events = new Events(new OfficerEvent(), new Brawl(), new BrawlCard());
            g = Make.Map(staff, new Wear(), shift, hidden, events, new Probe { mods = m => { m.Times(Guests.PullOf(GuestType.Cheat), 0, "test"); m.Times(Guests.PullOf(GuestType.Undercover), 0, "test"); } });
            g.Core.seed = 1; g.MoveIn(Make.Room(2), 0);
            for (int i = 0; i < 12; i++) { var d = Catalog.Get("slot").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); }
            g.Set(Stat.Cash, 50000, "test"); if (doorman > 0) staff.ForceHire(Role.Doorman).skill = doorman;
            Assert.IsTrue(g.OpenNight(), g.WhyClosed()); Run(30); foreach (var x in shift.Sim.Inside) { x.wallet = 100000; x.mood = 100; }
        }
        void Run(float seconds, Action each = null) { for (float t = 0; t < seconds && g.Phase == Phase.Night; t += .05f) { each?.Invoke(); g.Tick(.05f); } }
        Guest Cop() { var cop = shift.Sim.Inside.Last(x => x.table != null && x.hands > 0); cop.kind = GuestType.Undercover; return cop; }
        float Line(Stat s, string why) => g.Core.today.lines.Where(l => l.stat == s && l.why == why).Sum(l => l.amount);
        float Seen => Line(Stat.Heat, "Undercover officer");

        // ---------- süre ----------
        [Test] public void The_player_has_time_to_answer_but_not_forever()
        {
            foreach (float icon in new[] { HallTuning.DrunkSeconds, HallTuning.FightSeconds }) Assert.That(HiddenNumbers.SeeSeconds, Is.InRange(icon * .5f, icon * .8f));
            Hall(); Cop(); var fight = events.Start("1.2"); Run(10); Assert.AreEqual(0, Seen, "on saniyede yetişen ceza almaz"); events.Attend(fight); Run(5); Assert.AreEqual(0, Seen);
        }
        [Test] public void A_new_fight_starts_a_new_count()
        {
            Hall(); Cop(); var fight = events.Start("1.2"); Run(9); events.Attend(fight); Run(1); Assert.IsNotNull(events.Start("1.2")); Run(9); Assert.AreEqual(0, Seen, "iki kısa kavga toplanmaz"); Run(4); Assert.AreEqual(HiddenNumbers.SeenHeat, Seen);
        }
        [Test] public void Help_on_the_way_stops_the_count()
        {
            Hall(); Cop(); var fight = events.Start("1.2"); helper = new GameObject("yardım", typeof(Agent)); var a = helper.GetComponent<Agent>();
            Run(15, () => { if (events.Lives.Contains(fight)) fight.helper = a; }); Assert.AreEqual(0, Seen);
        }

        // ---------- uğurlamak ----------
        [Test] public void Showing_out_a_known_officer_costs_nothing()
        {
            Hall(doorman: 5); var cop = Cop(); Assert.IsFalse(hidden.Recognised(cop), "daha kimse bakmadı"); Run(1); Assert.IsTrue(hidden.Recognised(cop));
            float trust = g.Get(Stat.Trust), reputation = g.Get(Stat.Reputation); Assert.IsFalse(hidden.ThrowOut(cop), "hileci değil");
            Assert.AreEqual(Leave.SentAway, cop.why); Assert.AreEqual((trust, reputation), (g.Get(Stat.Trust), g.Get(Stat.Reputation))); Assert.AreEqual(0, Seen);
        }
        [Test] public void The_badge_from_the_dev_menu_counts_as_known()
        {
            Hall(); var badge = events.Start("5.2"); Assert.IsNotNull(badge); Assert.IsTrue(hidden.Recognised(badge.guest)); hidden.ThrowOut(badge.guest); Assert.AreEqual(0, Line(Stat.Trust, "Threw out the wrong guest"));
        }
        [Test] public void An_unknown_officer_is_still_the_wrong_guest()
        {
            Hall(); var cop = Cop(); Run(1); Assert.IsFalse(hidden.Recognised(cop)); hidden.ThrowOut(cop); Assert.AreEqual(-HiddenNumbers.WrongTrust, Line(Stat.Trust, "Threw out the wrong guest"), .001f);
        }

        // ---------- sarhoş ve rapor ----------
        [Test] public void A_drunk_comes_about_once_a_week() => Assert.That(1 / new DrunkEvent().Chance, Is.InRange(5f, 9f));

        [Test] public void The_balance_report_counts_every_instant_event()
        {
            var all = typeof(InstantEvent).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(InstantEvent)) && !t.IsAbstract).Select(t => ((InstantEvent)Activator.CreateInstance(t)).Id);
            CollectionAssert.AreEquivalent(all, BalanceReport.Icons.Select(i => i.id)); Assert.AreEqual(12, BalanceReport.Icons.Length);

            var r = new BotResult(); r.at[1] = 1; r.icons["1/1.1"] = 3; r.icons["1/6.3"] = 2; string table = BalanceReport.Table(BotPlayer.Style("balanced"), new List<BotResult> { r });
            foreach (var (id, name) in BalanceReport.Icons) StringAssert.Contains($"{id} {name} | {(id == "1.1" ? "3.00" : id == "6.3" ? "2.00" : "0.00")} |", table);
        }
    }
}
