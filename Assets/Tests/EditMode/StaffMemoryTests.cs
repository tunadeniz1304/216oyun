using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class StaffMemoryTests
    {
        Game g;
        Staff staff;
        Guests guests;
        Events events;

        GameSystem[] Systems() => new GameSystem[]
        {
            staff = new Staff(), guests = new Guests(), new HasanMemory(), new CoffeeHouse(), new Debt(), new Rivals(),
            events = new Events(new HasanEvent(), new ManInPhotoEvent(), new OldPaperEvent(), new PoachEvent(), new BrawlCard())
        };

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        [TestCase(1, .9f)] [TestCase(2, .9f)] [TestCase(3, 1f)] [TestCase(4, 1f)] [TestCase(5, 1.05f)]
        public void Loyalty_changes_every_job_except_dealing(int loyalty, float factor)
        {
            foreach (var role in StaffTuning.Roles)
            {
                var w = new Worker { role = role.ToString(), loyalty = loyalty };
                Assert.AreEqual(role == Role.Dealer ? 1 : factor, Staff.Pace(w), role.ToString());
                if (role == Role.Singer) { w.pianist = true; Assert.AreEqual(factor, Staff.Pace(w)); }
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void The_same_staff_effects_reach_live_and_skipped_nights(bool skip)
        {
            var shift = new NightShift();
            g = Make.Day(staff = new Staff(), shift, new Wear());
            foreach (var type in new[] { "slot", "bar" })
            {
                var item = Catalog.Get(type).NewData();
                item.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(item);
            }
            void Hire(Role role, int loyalty)
            {
                var w = staff.ForceHire(role);
                w.skill = 2;
                w.loyalty = loyalty;
            }
            Hire(Role.Janitor, 1); Hire(Role.Waiter, 2); Hire(Role.Bartender, 5);
            Hire(Role.Guard, 5); Hire(Role.Doorman, 1); Hire(Role.Accountant, 1); Hire(Role.Technician, 5);
            Assert.AreEqual(7 * 1.05f + 5 * .9f, g.Value(Mod.Security), .001f);
            Assert.AreEqual(1 - .06f * .9f, g.Value(Mod.Costs), .001f);
            Assert.AreEqual(1 - .24f * 1.05f, g.Value(Mod.Breakdown), .001f);
            Assert.AreEqual(4.375f / 1.05f, Wear.WorkSeconds(g), .001f);
            if (skip) g.SkipNight(); else Make.PlayNight(g);
            Assert.AreEqual(Phase.Report, g.Phase);
            Assert.AreEqual(4 * .9f, shift.Sim.Plan.comfort, .001f);
            Assert.AreEqual(1 + .08f * .9f + .2f * 1.05f, shift.Sim.Plan.drinkTimes, .001f); // garson ile barmenin payı toplanır (#786)
        }

        [TestCase(1, 540)] [TestCase(3, 600)] [TestCase(5, 630)]
        public void A_manager_counts_once_and_only_dismissal_is_remembered(int loyalty, int earned)
        {
            var old = new OldVenues();
            g = Make.Day(staff = new Staff(), old);
            var venue = Make.Room(1);
            g.Core.past.Add(venue);
            old.Data.venues.Add(new OldVenue { tier = 1, gross = 1000 });
            var manager = staff.ForceHire(Role.Manager);
            manager.skill = 3;
            manager.loyalty = loyalty;
            Assert.IsTrue(old.Hire(venue, manager));
            Assert.IsEmpty(staff.Data.fired);
            Assert.AreEqual(earned, old.EarnedBy(venue, manager));
            old.NightEnd(g.Core.today);
            Assert.AreEqual(earned, old.Of(1).earned);
            old.Dismiss(venue);
            Assert.AreEqual(manager.name, staff.Data.fired.Single().name);
        }

        [Test] public void Only_the_actual_hands_and_the_edge_at_the_time_count()
        {
            var shift = new NightShift();
            g = Make.Day(shift);
            g.Set(Stat.Cash, 5000, "test");
            shift.NightStart();
            var sim = shift.Sim;
            var a = new GameTable { type = "slot", edge = .02f, seats = 1 };
            var b = new GameTable { type = "slot", edge = .10f, seats = 1, vip = true };
            sim.Plan.tables.AddRange(new[] { a, b });
            var local = sim.Bring(GuestType.Local, 1).Single();
            var tourist = sim.Bring(GuestType.Tourist, 1, true).Single();
            var idle = sim.Bring(GuestType.Gambler, 1).Single();
            sim.Keep(idle, 60);
            sim.Played += (guest, table, _) =>
            {
                if (guest == local && guest.hands == 1) a.edge = .04f;
                else sim.SendAway(guest);
            };
            sim.Run(20);
            Assert.AreEqual((2, 1, 0), (a.hands, b.hands, idle.hands));
            // Esnaf iki el, turist bir el. Kumarbaz hiç oturmadı.
            Assert.AreEqual(((8 - 2) + (8 - 4) + (6 - 10)) / 3f, sim.TrustSum / 3, .001);
            shift.NightEnd(g.Core.today);
            Assert.AreEqual(.4f, g.Core.today.lines.Single(l => l.stat == Stat.Trust && l.why == "Fair tables").amount, .001f);
        }

        void Fire(string name)
        {
            var w = staff.ForceHire(Role.Waiter);
            w.name = name;
            staff.Fire(w);
        }

        void Reload(bool old = false)
        {
            var file = g.ToSave();
            if (old)
                foreach (var system in file.systems.Where(s => s.id is "Staff" or "Guests"))
                    system.json = Regex.Replace(system.json, @",""(?:fired|banned)"":\[[^\]]*\]", "");
            Game.Close();
            g = Game.Open(Systems());
            g.Load(file);
        }

        string Line(string id, int times = 0) => ((CardEvent)events.Find(id)).Intro(times);

        [Test] public void Five_names_and_nights_survive_and_old_saves_start_empty()
        {
            g = Make.Day(Systems());
            for (int i = 1; i <= 7; i++)
            {
                g.Core.night = i;
                Fire("Worker" + i);
                guests.Ban("Guest" + i);
            }
            Reload();
            CollectionAssert.AreEqual(Enumerable.Range(3, 5).Select(i => ("Worker" + i, i)), staff.Data.fired.Select(x => (x.name, x.night)));
            CollectionAssert.AreEqual(Enumerable.Range(3, 5).Select(i => ("Guest" + i, i)), guests.Data.banned.Select(x => (x.name, x.night)));
            StringAssert.Contains("Worker7", Line("8.3"));
            StringAssert.Contains("Worker6", Line("8.3", 1));
            StringAssert.Contains("Guest7", Line("1.3"));
            StringAssert.Contains("Guest6", Line("1.3", 1));
            Reload(true);
            foreach (var id in new[] { "8.3", "1.3" }) Assert.AreEqual(EventTexts.Get(id).Intro(0), Line(id));
            Fire("WorkerNew"); guests.Ban("GuestNew"); // ad listesinde olmayan adlar: zar aynı adı bir çalışana verirse test düşüyordu
            StringAssert.Contains("WorkerNew", Line("8.3"));
            StringAssert.Contains("GuestNew", Line("1.3"));
            StringAssert.DoesNotContain("WorkerNew", Line("8.3", 1));
            StringAssert.DoesNotContain("GuestNew", Line("1.3", 1));
            staff.ForceHire(Role.Waiter).name = "WorkerNew";
            StringAssert.DoesNotContain("WorkerNew", Line("8.3"));
        }

        [Test] public void Only_a_ban_records_the_two_fighters()
        {
            g = Make.Day(Systems());
            var fight = (BrawlCard)events.Find("1.3");
            fight.Choose("police");
            Assert.IsEmpty(guests.Data.banned);
            fight.Choose("ban");
            Assert.AreEqual(2, guests.Data.banned.Select(x => x.name).Distinct().Count());
            StringAssert.Contains(guests.Data.banned.Last().name, Line("1.3"));
        }

        [TestCase("keep", 2)] [TestCase("hang", 1)] [TestCase("sell", 0)]
        public void Hasan_remembers_the_photo_and_the_job(string photo, int index)
        {
            g = Make.Day(Systems());
            g.Find<CoffeeHouse>().Data.photo = photo;
            var original = EventTexts.Get("10.2").intros[index];
            Assert.AreEqual(original, Line("10.2"));
            var hasan = (HasanEvent)events.Find("6.1");
            Assert.AreNotEqual(hasan.SpeakerName, hasan.Text.title);
            hasan.Choose("job");
            Assert.AreEqual(original + ManInPhotoEvent.HiredIntro, Line("10.2"));
            staff.Fire(staff.All.Single(w => w.who == Worker.Hasan));
            Assert.AreEqual(original + ManInPhotoEvent.FiredIntro, Line("10.2"));
            Assert.AreEqual(EventTexts.Get("8.3").Intro(0), Line("8.3"));
            hasan.Choose("job");
            Assert.AreEqual(original + ManInPhotoEvent.HiredIntro, Line("10.2"));
        }

        [TestCase("chair", 1)] [TestCase("listen", 0)]
        public void Only_open_shark_debt_changes_the_offer(string visit, int index)
        {
            g = Make.Day(Systems());
            g.Find<CoffeeHouse>().Data.visit = visit;
            var debt = g.Find<Debt>();
            var original = EventTexts.Get("10.3").intros[index];
            debt.Of(Lender.Bank).left = 1;
            Assert.AreEqual(original, Line("10.3"));
            Assert.IsTrue(debt.Borrow(Lender.Shark, 500));
            Assert.AreEqual(original + OldPaperEvent.DebtIntro, Line("10.3"));
            debt.Of(Lender.Shark).left = 0;
            Assert.AreEqual(original, Line("10.3"));
        }
    }
}
