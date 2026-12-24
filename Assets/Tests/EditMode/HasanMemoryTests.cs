using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Hasan Amca işe alındığını ve kovulduğunu hatırlar (#497): 6.1'in giriş cümlesi ve 10.2'nin sandalyesi.
    public class HasanMemoryTests
    {
        const string LetGo = "You let me go";

        World oldWorld; Crowd oldCrowd;
        Game g; Events events; Staff staff; HasanMemory memory;

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; World.I = oldWorld; Crowd.I = oldCrowd; }

        GameSystem[] Systems(bool staffFirst = true)
        {
            (events, staff, memory) = (new Events(new HasanEvent(), new ManInPhotoEvent()), new Staff(), new HasanMemory());
            return staffFirst ? new GameSystem[] { staff, events, memory, new CoffeeHouse(), new Costs(), new OldVenues() }
                : new GameSystem[] { memory, events, staff, new CoffeeHouse(), new Costs(), new OldVenues() };
        }

        void Open(bool staffFirst = true)
        {
            g = Make.Map(Systems(staffFirst));
            g.Core.seed = 1234;
            g.MoveIn(Make.Room(), 0);
            g.Set(Stat.Cash, 5000, "test");
            g.Venue.hall.items.Add(new ItemData { id = 1, type = "slot" });
        }

        Worker Hasan => staff.All.FirstOrDefault(w => w.who == Worker.Hasan);

        string Line(string id)
        {
            Assert.IsNull(events.Try(id), id);
            return events.Card.line;
        }

        void Answer(string key) { events.Pick(key); Assert.IsNotNull(events.Card.result, key + " seçilemedi"); events.Continue(); }
        void Hire() { Line("6.1"); Answer("job"); Assert.IsNotNull(Hasan); }
        bool Offered(string key) => events.Card.choices.Exists(c => c.key == key);
        string WhyNot(string key) => events.Card.choices.Single(c => c.key == key).why;

        /// Kaydeder, başka bir oyunda açar.
        void Reload(System.Func<string, string> change = null)
        {
            var file = g.ToSave();
            var mine = file.systems.Single(s => s.id == "HasanMemory");
            if (change != null) mine.json = change(mine.json);
            Game.Close();
            g = Game.Open(Systems());
            g.Load(file);
        }

        /// Eski kayıtta alan yoktur.
        static string WithoutField(string json)
        {
            string old = Regex.Replace(json, ",\"work\":\"[^\"]*\"", "");
            Assert.AreNotEqual(json, old, "alan kayıtta yok");
            return old;
        }

        // ---------- üç hâl ----------
        [Test] public void Never_hired_he_says_the_usual_things_and_can_have_a_chair()
        {
            Open();
            Assert.AreEqual(EventTexts.Get("6.1").intros[0], Line("6.1")); Answer("play");
            Assert.AreEqual(EventTexts.Get("6.1").intros[1], Line("6.1")); Answer("refuse");
            Line("10.2"); Assert.IsNull(WhyNot("chair")); Assert.IsNull(WhyNot("play"));
        }

        [Test] public void Working_here_he_is_not_given_a_chair()
        {
            Open(); Hire();
            int cash = g.Cash;
            Line("10.2");
            Assert.IsFalse(Offered("chair"));
            Assert.IsNull(WhyNot("listen")); Assert.IsFalse(events.Card.stuck);
            events.Pick("chair");
            Assert.IsNull(events.Card.result, "olmayan seçenek seçildi"); Assert.AreEqual(cash, g.Cash);
            Answer("listen");
        }

        [Test] public void Fired_he_says_so_and_can_have_a_chair_again()
        {
            Open(); Hire();
            staff.Fire(Hasan);
            StringAssert.Contains(LetGo, Line("6.1")); Answer("play");
            StringAssert.Contains(LetGo, Line("6.1")); Answer("refuse");
            Line("10.2"); Assert.IsNull(WhyNot("chair"));
        }

        [Test] public void His_line_follows_the_rules_of_the_other_texts()
        {
            Open(); Hire(); staff.Fire(Hasan);
            string line = Line("6.1");
            Assert.LessOrEqual(line.Length, 120);
            Assert.LessOrEqual(Regex.Matches(line, @"[.!?…]+(?=\s|$)").Count, 2);
            Assert.IsTrue(line.All(c => c < 128 && !char.IsDigit(c) && c != '\'' && c != '"'), line);
            CollectionAssert.DoesNotContain(EventTexts.Get("6.1").intros, line);
        }

        // ---------- yeniden işe girince ----------
        [Test] public void Hired_again_he_works_and_fired_again_he_remembers()
        {
            Open(); Hire(); staff.Fire(Hasan); Hire();
            Line("10.2"); Assert.IsFalse(Offered("chair")); Answer("listen");
            g.SkipNight(); g.NextDay();
            Assert.IsNotNull(Hasan);
            staff.Fire(Hasan);
            StringAssert.Contains(LetGo, Line("6.1"));
        }

        // ---------- kovulmadan ayrılınca ----------
        [TestCase(false)] [TestCase(true)] public void Quitting_over_wages_is_not_being_fired(bool reload)
        {
            Open(); Hire();
            foreach (var w in staff.All.Where(w => w.who != Worker.Hasan).ToArray()) staff.Fire(w);
            for (int i = 0; i < 40 && Hasan != null; i++)
            {
                if (g.Phase == Phase.Report) g.NextDay();
                Hasan.loyalty = 1;
                g.Set(Stat.Cash, -500, "test");
                g.SkipNight();
            }
            Assert.IsNull(Hasan, "hiç ayrılmadı");
            Assert.IsTrue(g.Report.notes.Contains("Hasan Amca quit."));
            if (reload) Reload();
            g.NextDay();
            StringAssert.DoesNotContain(LetGo, Line("6.1"));
        }

        [TestCase(true)] [TestCase(false)] public void Left_behind_with_the_old_venue_he_was_not_fired(bool staffFirst)
        {
            Open(staffFirst); Hire();
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Make.Room(2), 0)); // müdürsüz mekân satılır, Hasan Amca da onunla kalır
            Assert.IsNull(Hasan); Assert.IsEmpty(g.Core.past);
            StringAssert.DoesNotContain(LetGo, Line("6.1"));
        }

        [TestCase(true)] [TestCase(false)] public void Fired_just_before_moving_he_remembers_in_the_new_venue(bool staffFirst)
        {
            Open(staffFirst); Hire();
            staff.Fire(Hasan);
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            StringAssert.Contains(LetGo, Line("6.1"));
        }

        [TestCase(true)] [TestCase(false)] public void Moving_with_you_he_still_works_and_can_be_fired_there(bool staffFirst)
        {
            Open(staffFirst); Hire();
            g.OpenMap();
            staff.Bring(new[] { Hasan });
            Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            Assert.IsNotNull(Hasan);
            staff.Fire(Hasan);
            StringAssert.Contains(LetGo, Line("6.1"));
        }

        // ---------- kayıt ----------
        [Test] public void Saved_between_hiring_and_firing()
        {
            Open(); Hire(); Reload();
            Line("10.2"); Assert.IsFalse(Offered("chair")); Answer("listen");
            g.SkipNight(); g.NextDay(); // 10.2'nin gecesinde 6.1 gelmez
            staff.Fire(Hasan);
            Reload();
            StringAssert.Contains(LetGo, Line("6.1"));
        }

        [Test] public void Fired_by_day_and_remembered_nights_later()
        {
            Open(); Hire(); staff.Fire(Hasan);
            g.SkipNight(); Reload(); g.NextDay();
            StringAssert.Contains(LetGo, Line("6.1"));
        }

        [Test] public void An_old_save_opens_without_the_field()
        {
            Open(); Line("6.1"); Answer("play"); Reload(WithoutField);
            Assert.AreEqual(("play", 1), (memory.Data.last, memory.Data.plays));
            Assert.AreEqual(EventTexts.Get("6.1").intros[1], Line("6.1"));
        }

        [Test] public void An_old_save_where_he_works_learns_it_on_opening()
        {
            Open(); Hire(); Reload(WithoutField);
            Line("10.2"); Assert.IsFalse(Offered("chair")); Answer("listen");
            g.SkipNight(); g.NextDay(); // 10.2'nin gecesinde 6.1 gelmez
            staff.Fire(Hasan);
            StringAssert.Contains(LetGo, Line("6.1"));
        }

        /// Eski kayıtta neden ayrıldığı bilinmez: kovuldu denmez.
        [Test] public void An_old_save_where_he_is_already_gone_does_not_guess()
        {
            Open(); Hire(); staff.Fire(Hasan); Reload(WithoutField);
            StringAssert.DoesNotContain(LetGo, Line("6.1"));
        }
    }
}
