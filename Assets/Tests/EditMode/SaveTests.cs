using System.IO;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class SaveTests
    {
        string dir;
        [SetUp] public void Up() { dir = Path.Combine(Path.GetTempPath(), "HouseEdgeTest_" + System.Guid.NewGuid().ToString("N")); Saves.Dir = dir; }
        [TearDown] public void Down() { Game.Close(); Saves.Dir = null; if (Directory.Exists(dir)) Directory.Delete(dir, true); }

        static Game Saved(params GameSystem[] s) { var g = Game.Open(s); g.OnSave = f => Saves.Write(f); g.NewGame(); g.MoveIn(Make.Room(), 1500); return g; }
        static Game Reopen(params GameSystem[] s) { var g = Game.Open(s); var f = Saves.Read(out var p); Assert.IsNull(p); Assert.IsNotNull(f); g.Load(f); return g; }

        [Test] public void The_game_goes_on_from_the_same_night()
        {
            var p = new Probe(); var g = Saved(p); g.Venue.hall.items.Add(new ItemData { id = 4, type = "hilo", x = 1.5f }); g.Add(Stat.Heat, 17, "Fight"); g.Count("fights"); Make.PlayNight(g); g.NextDay(); g.Add(Stat.Cash, -300, "Plant"); p.Data.note = "sakla"; g.Save();
            var q = new Probe(); var h = Reopen(q); Assert.AreEqual(Phase.Day, h.Phase); Assert.AreEqual(2, h.Night); Assert.AreEqual(1200, h.Cash); Assert.AreEqual(17, h.Get(Stat.Heat)); Assert.AreEqual(1, h.CountOf("fights")); Assert.AreEqual("hilo", h.Venue.hall.items[0].type); Assert.AreEqual(1.5f, h.Venue.hall.items[0].x);
            Assert.AreEqual("sakla", q.Data.note); Assert.AreEqual(2, q.Data.days); CollectionAssert.AreEqual(new[] { "Loaded" }, q.log); Assert.AreEqual(-300, h.Core.today.Total(Stat.Cash));
        }
        [Test] public void Quitting_on_the_report_brings_the_report_back() { var g = Saved(); g.OpenNight(); g.Add(Stat.Cash, 75, "Hi-Lo"); g.SkipNight(); var h = Reopen(); Assert.AreEqual(Phase.Report, h.Phase); Assert.AreEqual(75, h.Report.Total(Stat.Cash, false)); h.NextDay(); Assert.AreEqual(2, h.Night); }
        [Test] public void Quitting_in_the_night_returns_to_that_evening() { var g = Saved(); g.Add(Stat.Cash, -400, "Table"); g.OpenNight(); g.Tick(20); g.Add(Stat.Cash, 999, "Hi-Lo"); var h = Reopen(); Assert.AreEqual(Phase.Day, h.Phase); Assert.AreEqual(1, h.Night); Assert.AreEqual(1100, h.Cash); }
        [Test] public void Saving_during_the_night_is_refused() { var g = Saved(); g.OpenNight(); g.Tick(20); g.Add(Stat.Cash, 999, "Hi-Lo"); g.Save(); Assert.AreEqual(1500, Reopen().Cash); }
        [Test] public void A_finished_game_still_opens() { var g = Saved(); g.GameOver("raid"); var h = Reopen(); Assert.AreEqual(Phase.Over, h.Phase); Assert.AreEqual("raid", h.Ending); }
        [Test] public void The_first_map_is_saved_too() { var g = Game.Open(); g.OnSave = f => Saves.Write(f); g.NewGame(); var h = Reopen(); Assert.AreEqual(Phase.Map, h.Phase); Assert.IsNull(h.Venue); }

        [Test] public void A_system_added_later_starts_fresh_in_an_old_save() { Saved(); var q = new Probe(); Reopen(q); CollectionAssert.AreEqual(new[] { "NewGame", "Loaded" }, q.log); }
        [Test] public void Data_of_a_missing_system_is_not_thrown_away() { var p = new Probe(); var g = Saved(p); p.Data.note = "Berke"; g.Save(); var h = Reopen(); h.OnSave = f => Saves.Write(f); h.Save(); var q = new Probe(); Reopen(q); Assert.AreEqual("Berke", q.Data.note); }

        [Test] public void A_broken_file_falls_back_to_the_previous_one()
        {
            var g = Saved(); g.Add(Stat.Cash, -100, "A"); g.Save(); g.Add(Stat.Cash, -100, "B"); g.Save();
            Saves.FlushPendingWrites();
            File.WriteAllText(Saves.FilePath, "{ yarım");
            var f = Saves.Read(out var problem); Assert.IsNotNull(f); Assert.IsNotNull(problem);
            StringAssert.Contains("night 1", problem.ToLowerInvariant()); StringAssert.Contains(".bak", problem);
            var h = Game.Open(); h.Load(f); Assert.AreEqual(1400, h.Cash);
        }
        [Test] public void A_save_from_a_newer_version_is_refused_and_kept() { var g = Saved(); var f = g.ToSave(); f.version = Saves.Version + 1; Saves.FlushPendingWrites(); File.WriteAllText(Saves.FilePath, JsonUtility.ToJson(f)); Assert.IsNull(Saves.Read(out var why)); StringAssert.Contains("newer", why); Assert.IsTrue(File.Exists(Saves.FilePath)); }
        [Test] public void Without_a_file_there_is_nothing_to_continue() { Assert.IsFalse(Saves.Exists); Assert.IsNull(Saves.Read(out var why)); Assert.IsNull(why); }
        [Test] public void The_menu_can_read_the_night_without_loading() { var g = Saved(); g.SkipNight(); g.NextDay(); Assert.AreEqual(2, Saves.Read(out _).core.night); }
        [Test] public void Every_save_carries_the_version() { Saved(); Assert.AreEqual(Saves.Version, Saves.Read(out _).version); }
        [Test] public void Async_write_flushes_before_read() { var g = Saved(); g.Add(Stat.Cash, 123, "Test"); g.Save(); var f = Saves.Read(out var err); Assert.IsNull(err); Assert.IsNotNull(f); Assert.AreEqual(1623, Mathf.RoundToInt(f.core.stats[0])); }
        [Test] public void Rapid_async_saves_flush_latest_to_disk()
        {
            var g = Saved();
            for (int i = 0; i < 20; i++) { g.Add(Stat.Cash, 1, "Rapid"); g.Save(); }
            Saves.FlushPendingWrites();
            var f = Saves.Read(out var err);
            Assert.IsNull(err);
            Assert.AreEqual(1520, Mathf.RoundToInt(f.core.stats[0]));
        }
    }
}
