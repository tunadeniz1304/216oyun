using System;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kayıt güvenliği, 3 yuva, eski kayıt taşıma, dönüş özeti ve 60. gece 3. taksit kapanışı (#669).
    public class SaveSafetyTests
    {
        string dir;

        [SetUp] public void Up()
        {
            dir = Path.Combine(Path.GetTempPath(), "HouseEdgeSaveSafety_" + Guid.NewGuid().ToString("N"));
            Saves.Dir = dir;
        }

        [TearDown] public void Down()
        {
            SaveUI.CloseOverlay();
            Game.Close();
            Sim.Hold = false;
            Saves.Dir = null;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        static Game OpenSaved(params GameSystem[] systems)
        {
            var g = Game.Open(systems);
            g.OnSaveCheck = f => Saves.TryWrite(Saves.ActiveSlot, f, out var err) ? null : err;
            g.NewGame();
            g.MoveIn(Make.Room(), 1500);
            return g;
        }

        static void Clear(Events e)
        {
            while (e != null && e.Card != null)
            {
                var c = e.Card;
                if (c.result == null && !c.stuck) e.Pick(c.choices.First(x => x.why == null).key);
                e.Continue();
            }
        }

        [Test] public void Write_failure_returns_false_and_keeps_error_without_silent_loss()
        {
            var g = OpenSaved();
            Saves.FailWrite = _ => true;
            g.Add(Stat.Cash, 321, "Hi-Lo");
            Assert.IsFalse(g.Save());
            Assert.IsNotNull(g.LastSaveError);

            // yazma tekrar açılınca güncel tutar kaydedilir
            Saves.FailWrite = null;
            Assert.IsTrue(g.Save());
            Assert.IsNull(g.LastSaveError);
            var f = Saves.ReadSlot(1, out var problem, out var fromBackup);
            Assert.IsNotNull(f);
            Assert.IsNull(problem);
            Assert.IsFalse(fromBackup);
            var reopened = Game.Open();
            reopened.Load(f);
            Assert.AreEqual(1821, reopened.Cash);
        }

        [Test] public void Backup_fallback_reports_night_and_backup_filename()
        {
            var g = OpenSaved();
            g.SkipNight();
            g.NextDay(); // 2. geceye çıktı ve yedekte 1. gece kaldı
            g.Add(Stat.Cash, 200, "Bonus");
            g.Save();
            File.WriteAllText(Saves.SlotPath(1), "{ broken");

            var f = Saves.ReadSlot(1, out var problem, out var fromBackup);
            Assert.IsNotNull(f);
            Assert.IsTrue(fromBackup);
            Assert.IsNotNull(problem);
            StringAssert.Contains($"night {f.core.night}", problem.ToLowerInvariant());
            StringAssert.Contains(Path.GetFileName(Saves.BackupPath(1)), problem);
        }

        [Test] public void Legacy_single_save_is_automatically_copied_to_slot_1()
        {
            Directory.CreateDirectory(dir);
            var g = Game.Open();
            g.NewGame();
            g.MoveIn(Make.Room(), 1500);
            g.Add(Stat.Cash, 444, "Legacy");
            string legacyJson = JsonUtility.ToJson(g.ToSave());
            Game.Close();

            File.WriteAllText(Saves.LegacyPath, legacyJson);
            var slots = Saves.InspectAll();
            Assert.IsTrue(slots[0].HasSave);
            Assert.IsFalse(slots[1].HasSave);
            Assert.IsFalse(slots[2].HasSave);
            Assert.IsTrue(File.Exists(Saves.LegacyPath), "eski dosya kopyalanmalı, silinmemeli");
            Assert.AreEqual(1944, Mathf.RoundToInt(slots[0].file.core.stats[0]));

            // 1. yuva silinince eski dosya geri gelmemeli
            Assert.IsTrue(Saves.DeleteSlot(1, out var err), err);
            var after = Saves.InspectAll();
            Assert.IsFalse(after[0].HasSave);
        }

        [Test] public void Three_independent_slots_store_auto_and_manual_timestamps()
        {
            var g1 = Game.Open(); g1.NewGame(); g1.MoveIn(VenueDefs.Of(1).Make(), 0); g1.SkipNight(); g1.NextDay();
            Assert.IsTrue(Saves.TryWrite(1, g1.ToSave(), out _, manual: false));
            Assert.IsTrue(Saves.TryWrite(1, g1.ToSave(), out _, manual: true));

            var g2 = Game.Open(); g2.NewGame(); g2.MoveIn(VenueDefs.Of(2).Make(), 0); g2.Add(Stat.Cash, 777, "Club");
            Assert.IsTrue(Saves.TryWrite(2, g2.ToSave(), out _, manual: false));
            Assert.IsTrue(Saves.TryWrite(2, g2.ToSave(), out _, manual: true));

            var g3 = Game.Open(); g3.NewGame(); g3.MoveIn(VenueDefs.Of(3).Make(), 0);
            Assert.IsTrue(Saves.TryWrite(3, g3.ToSave(), out _, manual: false));

            var all = Saves.InspectAll();
            Assert.AreEqual(2, all[0].night);
            Assert.AreEqual(VenueDefs.Of(2).name, all[1].venueName);
            Assert.AreEqual(VenueDefs.Of(3).name, all[2].venueName);
            Assert.IsNotEmpty(all[0].autoTime);
            Assert.IsNotEmpty(all[0].manualTime);
            Assert.IsNotEmpty(all[2].autoTime);
            Assert.IsNull(all[2].manualTime);
            Assert.AreEqual($"Slot 2: Night 1, {VenueDefs.Of(2).name}", all[1].Summary);

            Assert.IsTrue(Saves.DeleteSlot(2, out var err), err);
            all = Saves.InspectAll();
            Assert.IsTrue(all[0].HasSave);
            Assert.IsFalse(all[1].HasSave);
            Assert.IsTrue(all[2].HasSave);
        }

        [Test] public void Return_summary_reads_night_venue_next_goal_and_last_night_report()
        {
            var goals = new Goals();
            var g = Make.Day(goals);
            g.SkipNight();
            g.Core.report.lines.Clear();
            g.Core.report.lines.Add(new ReportLine { stat = Stat.Cash, amount = -412, why = "Rent", day = false });
            g.NextDay();

            var s = ReturnSummary.Build(g);
            StringAssert.Contains($"Night {g.Night}", s.heading);
            StringAssert.Contains(g.Venue.name, s.heading);
            StringAssert.StartsWith("Next goal: ", s.goalLine);
            StringAssert.Contains("-$412", s.lastNight);
            StringAssert.Contains("Rent", s.lastNight);
        }

        [Test] public void Night_60_three_missed_payments_fatal_seizure_ends_with_debt_not_nights()
        {
            var debt = new Debt();
            var g = Make.Day(debt, new Shop(), new ItemShop(), new CareerBook());
            var table = Catalog.Get("hilo").NewData();
            table.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(table);
            g.Find<Shop>().Settle();
            Assert.IsTrue(debt.Borrow(Lender.Shark, 500));
            debt.Data.shark.misses = DebtNumbers.Misses; // son gecede yeni taksit kaçmaz (#1233), haciz eskiden kaçanlaradır
            g.Set(Stat.Cash, 0, "test");
            g.Find<CareerBook>().JumpTo(Tuning.Nights);

            g.SkipNight();
            Assert.AreEqual(Phase.Report, g.Phase);
            g.NextDay();

            Assert.AreEqual(Phase.Over, g.Phase);
            Assert.AreEqual(Debt.Ending, g.Ending);
        }

        [Test] public void Night_60_three_missed_payments_survivable_seizure_takes_items_then_allows_keep_playing()
        {
            var debt = new Debt();
            var g = Make.Day(debt, new Shop(), new ItemShop(), new CareerBook());
            g.Set(Stat.Cash, 9000, "test");
            foreach (var key in new[] { "hilo", "jukebox" })
            {
                var d = Catalog.Get(key).NewData();
                d.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(d);
            }
            g.Find<Shop>().Settle();
            Assert.IsTrue(debt.Borrow(Lender.Shark, 100));
            debt.Data.shark.misses = DebtNumbers.Misses; // son gecede yeni taksit kaçmaz (#1233), haciz eskiden kaçanlaradır
            g.Set(Stat.Cash, 0, "test");
            g.Find<CareerBook>().JumpTo(Tuning.Nights);

            g.SkipNight();
            Assert.AreEqual(Phase.Report, g.Phase);
            g.NextDay();

            Assert.AreEqual(Phase.Over, g.Phase);
            Assert.AreEqual(Game.NightsDone, g.Ending);
            Assert.AreEqual(0, debt.Data.shark.left);
            Assert.AreEqual(1, g.Venue.hall.items.Count, "müzik kutusu alınmalı, masa kalmalı");
            StringAssert.Contains("Creditors took", new CareerSheet(g).reason);

            g.KeepPlaying();
            Assert.AreEqual(Phase.Day, g.Phase);
            Assert.AreEqual(Tuning.Nights + 1, g.Night);
            Assert.AreEqual(1, g.Venue.hall.items.Count, "61. gecede ikinci kez haciz olmamalı");
        }

        [Test] public void Saving_to_another_slot_reports_morning_copy_failure()
        {
            var g = OpenSaved();
            Saves.WriteMorning(g.ToSave());
            Saves.FailWrite = p => p == Saves.MorningPathOf(2);

            Assert.IsTrue(Saves.SaveTo(2, g.ToSave(), out var error));
            Assert.IsNotNull(error);
            StringAssert.Contains("morning", error.ToLowerInvariant());
            Assert.AreEqual(2, Saves.ActiveSlot);
            Assert.IsTrue(File.Exists(Saves.SlotPath(2)));
            Assert.IsFalse(File.Exists(Saves.MorningPathOf(2)));
        }

        [Test] public void SaveUI_EscTaken_tracks_open_modal()
        {
            Assert.IsFalse(SaveUI.EscTaken);
            SaveUI.ShowNewGameConfirm(new UnityEngine.UIElements.VisualElement(), new SlotInfo { slot = 1 }, () => { });
            Assert.IsTrue(SaveUI.ModalOpen);
            Assert.IsTrue(SaveUI.EscTaken);
            SaveUI.CloseOverlay();
            Assert.IsFalse(SaveUI.ModalOpen);
            Assert.IsFalse(SaveUI.EscTaken);
        }
    }
}
