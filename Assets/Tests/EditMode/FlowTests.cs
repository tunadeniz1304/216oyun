using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class FlowTests
    {
        [TearDown] public void Down() => Game.Close();

        [Test] public void NewGame_opens_the_map_with_the_agreed_starting_values()
        {
            var g = Make.Map(); Assert.AreEqual(Phase.Map, g.Phase); Assert.AreEqual(1, g.Night);
            Assert.AreEqual(3000, g.Cash); Assert.AreEqual(20, g.Get(Stat.Reputation)); Assert.AreEqual(0, g.Get(Stat.Heat)); Assert.AreEqual(50, g.Get(Stat.Satisfaction)); Assert.AreEqual(50, g.Get(Stat.Trust));
        }

        [Test] public void MoveIn_takes_the_price_and_starts_the_day() { var g = Make.Map(); Assert.IsTrue(g.MoveIn(Make.Room(), 1500)); Assert.AreEqual(Phase.Day, g.Phase); Assert.AreEqual(1500, g.Cash); Assert.AreEqual(1, g.Venue.tier); }
        [Test] public void MoveIn_without_enough_cash_changes_nothing() { var g = Make.Map(); Assert.IsFalse(g.MoveIn(Make.Room(), 3001)); Assert.AreEqual(Phase.Map, g.Phase); Assert.AreEqual(3000, g.Cash); Assert.IsNull(g.Venue); }

        [Test] public void Night_lasts_between_60_and_90_seconds_then_the_report_comes()
        {
            var g = Make.Day(); Assert.IsTrue(g.OpenNight()); float t = 0; while (g.Phase == Phase.Night && t < 200) { g.Tick(.05f); t += .05f; }
            Assert.That(t, Is.InRange(60f, 90f)); Assert.AreEqual(Phase.Report, g.Phase); Assert.AreEqual(1, g.Report.night);
        }
        [Test] public void Paused_time_does_not_move_the_night() { var g = Make.Day(); g.OpenNight(); for (int i = 0; i < 5000; i++) g.Tick(0); Assert.AreEqual(Phase.Night, g.Phase); Assert.AreEqual(0, g.Clock); }
        [Test] public void Closing_the_report_starts_the_next_day() { var g = Make.Day(); Make.PlayNight(g); g.NextDay(); Assert.AreEqual(Phase.Day, g.Phase); Assert.AreEqual(2, g.Night); }

        [Test] public void A_system_can_keep_the_doors_shut_with_a_reason()
        {
            var p = new Probe { closed = "No dealer" }; var g = Make.Day(p); Assert.AreEqual("No dealer", g.WhyClosed()); Assert.IsFalse(g.OpenNight()); Assert.AreEqual(Phase.Day, g.Phase);
            p.closed = null; Assert.IsTrue(g.OpenNight());
        }

        [Test] public void Systems_hear_every_step_in_order()
        {
            var p = new Probe(); var g = Make.Day(p); Make.PlayNight(g); g.NextDay();
            CollectionAssert.AreEqual(new[] { "NewGame", "MovedIn", "DayStart", "NightStart", "NightEnd", "DayStart" }, p.log); Assert.AreEqual(Tuning.NightLength, p.ticked, .1f);
        }
        [Test] public void Lower_order_runs_first() { var a = new LateProbe(); var b = new Probe(); string first = null; a.onEnd = _ => first ??= "late"; b.onEnd = _ => first ??= "early"; var g = Make.Day(a, b); Make.PlayNight(g); Assert.AreEqual("early", first); }

        [Test] public void Visiting_the_map_by_day_does_not_restart_the_day() { var p = new Probe(); var g = Make.Day(p); g.OpenMap(); Assert.AreEqual(Phase.Map, g.Phase); g.CloseMap(); Assert.AreEqual(Phase.Day, g.Phase); Assert.AreEqual(1, p.Data.days); }
        [Test] public void The_first_map_cannot_be_closed_without_a_venue() { var g = Make.Map(); g.CloseMap(); Assert.AreEqual(Phase.Map, g.Phase); }

        [Test] public void Sixty_nights_end_the_story_but_the_player_can_go_on()
        {
            var g = Make.Day(); for (int n = 1; n <= 60; n++) { Assert.AreEqual(n, g.Night); g.SkipNight(); g.NextDay(); }
            Assert.AreEqual(Phase.Over, g.Phase); Assert.AreEqual(Game.NightsDone, g.Ending); g.KeepPlaying(); Assert.AreEqual(Phase.Day, g.Phase); Assert.AreEqual(61, g.Night);
            g.SkipNight(); g.NextDay(); Assert.AreEqual(62, g.Night);
        }
        [Test] public void Losing_in_the_middle_of_the_night_stops_everything()
        {
            var p = new Probe(); var g = Make.Day(p); g.OpenNight(); p.onTick = () => { if (g.Clock > 10) g.GameOver("raid"); }; for (int i = 0; i < 4000; i++) g.Tick(.05f);
            Assert.AreEqual(Phase.Over, g.Phase); Assert.AreEqual("raid", g.Ending); Assert.Less(p.ticked, 11); CollectionAssert.DoesNotContain(p.log, "NightEnd"); g.KeepPlaying(); Assert.AreEqual(Phase.Over, g.Phase);
        }
        [Test] public void Losing_while_the_night_is_counted_does_not_open_the_report() { var p = new Probe(); var g = Make.Day(p); p.onEnd = _ => g.GameOver("debt"); Make.PlayNight(g); Assert.AreEqual(Phase.Over, g.Phase); }

        [Test] public void With_a_screen_the_night_waits_for_the_room_to_empty()
        {
            var g = Make.Day(); bool empty = false; g.RoomEmpty = () => empty; g.OpenNight(); while (g.Phase == Phase.Night) g.Tick(.05f); Assert.AreEqual(Phase.Closing, g.Phase); g.Tick(1); Assert.AreEqual(Phase.Closing, g.Phase); empty = true; g.Tick(.05f); Assert.AreEqual(Phase.Report, g.Phase);
        }
        [Test] public void A_stuck_guest_cannot_block_the_morning() { var g = Make.Day(); g.RoomEmpty = () => false; Make.PlayNight(g); Assert.AreEqual(Phase.Report, g.Phase); }

        [Test] public void The_same_seed_rolls_the_same_dice()
        {
            var g = Make.Day(); g.Core.seed = 7; int a = g.Dice("raid").Next(), b = g.Dice("raid").Next(), c = g.Dice("theft").Next(); Assert.AreEqual(a, b); Assert.AreNotEqual(a, c); g.SkipNight(); g.NextDay(); Assert.AreNotEqual(a, g.Dice("raid").Next());
        }
        [Test] public void Real_systems_are_found_by_themselves_and_have_different_names()
        {
            var all = Game.FindSystems(); Assert.IsTrue(all.Exists(s => s is Shop)); var ids = all.ConvertAll(s => s.Id); CollectionAssert.AllItemsAreUnique(ids);
        }
    }
}
