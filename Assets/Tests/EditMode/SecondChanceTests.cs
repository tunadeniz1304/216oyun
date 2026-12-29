using System;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Kaybedene ikinci şans (#425): baskın ya da hacizle biten oyun, mekânın ilk sabahından bir kez sürer. Bütün sistemlerle, ekransız.
    public class SecondChanceTests
    {
        Game g;
        [SetUp] public void Up() => Saves.Dir = Path.Combine(Path.GetTempPath(), "HouseEdgeChance_" + Guid.NewGuid().ToString("N"));
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            if (Directory.Exists(Saves.Dir)) Directory.Delete(Saves.Dir, true);
            Saves.Dir = null;
        }

        // ---------- hazırlık ----------
        void Open(SaveFile f = null, int seed = 77)
        {
            g = Game.Open(Game.FindSystems());
            g.OnSave = Saves.Write;
            g.OnMovedIn = Saves.WriteMorning; // GameRunner.Begin gibi
            if (f == null) g.NewGame(seed); else g.Load(f);
        }
        void Reopen(bool expectBackup = false)
        {
            var f = Saves.ReadSlot(Saves.ActiveSlot, out var problem, out var fromBackup);
            Assert.AreEqual(expectBackup, fromBackup);
            if (expectBackup) StringAssert.Contains(".bak", problem); else Assert.IsNull(problem);
            Open(f);
        }
        void Move(int tier) { if (g.Phase == Phase.Day) g.OpenMap(); g.Set(Stat.Cash, 30000, "test"); Assert.IsTrue(g.MoveIn(VenueDefs.Of(tier).Make(), 6000)); }
        void Put(string type) { var d = Catalog.Get(type).NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); }
        int Count(string type) => g.Venue.hall.items.Count(i => i.type == type);
        void Clear()
        {
            var events = g.Find<Events>();
            for (events.Step(); events.Card is { } card; events.Step()) // sabah bekleyen kart da cevaplansın
            {
                if (card.result == null && card.choices.LastOrDefault(c => c.why == null) is { } open) events.Pick(open.key);
                events.Continue();
            }
        }
        void Night()
        {
            Clear();
            while (!g.SkipNight()) Clear();
            Assert.AreEqual(Phase.Report, g.Phase);
            g.NextDay();
            Clear();
        }
        /// Gerçek baskın: para yok, gizli giriş yok, çıkış da yok.
        void Raid()
        {
            Clear();
            g.Set(Stat.Heat, 0, "test");
            Put("hilo"); // krupiyesiz kapı açılmaz
            g.Find<Staff>().Assign(g.Find<Staff>().ForceHire(Role.Dealer), g.Venue.hall.items[^1].id);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            g.Tick(1);
            Clear();
            g.Set(Stat.Cash, 0, "test");
            var events = g.Find<Events>();
            Assert.IsNull(events.Try("5.4"));
            Assert.IsTrue(events.Card.stuck);
            events.Continue();
            g.Tick(.1f); // oyun kart kapanınca, sonraki karede biter
            Assert.AreEqual(Phase.Over, g.Phase);
            Assert.AreEqual(Police.Ending, g.Ending);
        }
        /// GameRunner.TryAgain gibi.
        void TryAgain()
        {
            var f = Saves.SecondChance(g.Core);
            Assert.IsNotNull(f);
            Saves.UseChance(f);
            Open(f);
        }
        bool Offered => Saves.SecondChance(g.Core) != null;

        /// Arka odada bir gece, sonra kulüpte iki gece ve baskın.
        (int night, int cash, int items) LoseInTheClub()
        {
            Open();
            Move(1);
            Put("hilo");
            Night();
            Move(2);
            var first = (g.Night, g.Cash, g.Venue.hall.items.Count);
            Put("barbut");
            Night();
            Night();
            Raid();
            return first;
        }

        // ---------- dönüş ----------
        [Test] public void A_raid_in_the_club_goes_back_to_its_first_morning()
        {
            var (night, cash, items) = LoseInTheClub();
            Assert.AreEqual(night + 2, g.Night);
            TryAgain();
            Assert.AreEqual(Phase.Day, g.Phase);
            Assert.AreEqual(2, g.Venue.tier);
            Assert.AreEqual(night, g.Night);
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(items, g.Venue.hall.items.Count);
            Assert.AreEqual(0, Count("barbut"));
            Assert.IsNull(g.Ending);
            Night();
            Assert.AreEqual(night + 1, g.Night);
        }
        [Test] public void A_seizure_offers_it_too() { Open(); Move(1); g.GameOver(Debt.Ending); Assert.IsTrue(Offered); }
        [Test] public void Closing_the_game_on_the_last_page_keeps_the_chance() { LoseInTheClub(); Reopen(); Assert.AreEqual(Phase.Over, g.Phase); Assert.IsTrue(Offered); }

        // ---------- bir kez ----------
        [Test] public void The_second_loss_has_no_way_back() { LoseInTheClub(); TryAgain(); Night(); Raid(); Assert.IsFalse(Offered); Reopen(); Assert.IsFalse(Offered); }
        [Test] public void Reopening_does_not_give_the_chance_back()
        {
            var (night, _, _) = LoseInTheClub();
            TryAgain();
            Reopen(); // hiç kaydetmeden kapandı
            Assert.AreEqual(Phase.Day, g.Phase);
            Assert.AreEqual(night, g.Night);
            Assert.IsTrue(g.Core.retried);
            Raid();
            Assert.IsFalse(Offered);
        }
        [Test] public void The_backup_from_before_does_not_give_it_back_either()
        {
            LoseInTheClub();
            TryAgain();
            File.WriteAllText(Saves.FilePath, "{ yarım"); // yedekte kaybedilmiş oyun var
            Reopen(expectBackup: true);
            Assert.AreEqual(Phase.Over, g.Phase);
            Assert.IsFalse(Offered);
        }
        [Test] public void The_next_venue_does_not_give_it_back() { LoseInTheClub(); TryAgain(); Move(3); Raid(); Assert.IsFalse(Offered); }

        // ---------- düğme olmayan oyunlar ----------
        [Test] public void Sixty_nights_offer_no_second_chance() { Open(); Move(1); g.GameOver(Game.NightsDone); Assert.IsFalse(Offered); }
        [Test] public void A_running_game_offers_none() { Open(); Move(1); Assert.IsFalse(Offered); }
        [Test] public void An_old_save_without_the_morning_ends_quietly() { LoseInTheClub(); File.Delete(Saves.MorningPath); Reopen(); Assert.IsFalse(Offered); }
        [Test] public void The_morning_of_another_venue_does_not_count() { Open(); Move(1); g.OnMovedIn = null; Night(); Move(2); g.GameOver(Police.Ending); Assert.IsFalse(Offered); }
        [Test] public void A_new_game_does_not_use_the_old_one()
        {
            LoseInTheClub();
            Open(seed: 78);
            Assert.IsFalse(Offered);
            g.OnMovedIn = null; // eski dosya yerinde kalsın
            Move(1);
            Night();
            Move(2);
            g.GameOver(Police.Ending);
            Assert.IsFalse(Offered);
        }
        [Test] public void A_new_game_has_its_own_chance() { LoseInTheClub(); TryAgain(); Open(seed: 78); Move(1); g.GameOver(Police.Ending); Assert.IsTrue(Offered); }

        // ---------- başka yuvaya elle kayıt (#1232) ----------
        [Test] public void Saving_to_another_slot_brings_the_morning_along()
        {
            Open(); Move(1);
            Assert.IsTrue(Saves.SaveTo(2, g.ToSave(), out var error), error);
            Assert.AreEqual(2, Saves.ActiveSlot);
            Reopen();
            Assert.IsNotNull(g.Venue);
            g.GameOver(Police.Ending);
            TryAgain();
            Assert.AreEqual(Phase.Day, g.Phase); Assert.IsNull(g.Ending);
        }
        [Test] public void Another_slot_does_not_give_a_used_chance_back()
        {
            LoseInTheClub(); TryAgain();
            Assert.IsTrue(Saves.SaveTo(3, g.ToSave(), out var error), error);
            Reopen(); Raid();
            Assert.IsFalse(Offered);
        }
        [Test] public void A_failed_save_keeps_the_old_slot_and_its_files()
        {
            Open(); Move(1);
            Assert.IsTrue(Saves.TryWrite(2, g.ToSave(), out _));
            string before = File.ReadAllText(Saves.SlotPath(2));
            Saves.FailWrite = _ => true;
            Assert.IsFalse(Saves.SaveTo(2, g.ToSave(), out var error)); Assert.IsNotNull(error);
            Assert.AreEqual(1, Saves.ActiveSlot);
            Assert.AreEqual(before, File.ReadAllText(Saves.SlotPath(2)));
            Assert.IsFalse(File.Exists(Saves.MorningPathOf(2)));
        }

        // ---------- dosyalar ----------
        [Test] public void The_morning_is_kept_beside_the_real_save()
        {
            Open();
            Move(1);
            string morning = File.ReadAllText(Saves.MorningPath);
            Night();
            Assert.AreEqual(morning, File.ReadAllText(Saves.MorningPath));
            Assert.AreEqual(2, Saves.Read(out _).core.night);
            Move(2);
            Assert.AreNotEqual(morning, File.ReadAllText(Saves.MorningPath));
        }
    }
}
