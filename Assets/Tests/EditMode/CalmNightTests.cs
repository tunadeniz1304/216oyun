using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Gece küçük işlerle dolmasın, kart kimsenin ağzından konuşmasın (#552).
    public class CalmNightTests
    {
        class Brawl : BrawlEvent { public override float Chance => 0; }

        Game g; Events events; Staff staff; NightShift shift;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        /// Slotlu bir kulüp; çalışan yalnız hired.
        void Open(GameEvent[] list, params Role[] hired)
        {
            events = new Events(list);
            (staff, shift) = (new Staff(), new NightShift());
            var mix = new Probe { mods = m => m.Times(Guests.PullOf(GuestType.Cheat), 20, "test") };
            g = Make.Map(staff, new Wear(), shift, new HiddenGuests(), new CityNights(), new SpecialGuests(), events, mix);
            g.Core.seed = 7;
            g.MoveIn(Make.Room(2), 0);
            for (int i = 0; i < 12; i++) Add("slot");
            Add("camera").host = -1; // arka duvarın ortası, slotları görür
            g.Set(Stat.Cash, 50000, "test");
            foreach (var w in staff.All.ToArray()) staff.Fire(w);
            foreach (var r in hired) staff.ForceHire(r);
        }
        ItemData Add(string type)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            return d;
        }

        // ---------- hileci ----------
        /// Bir gecede görünen hileci simgesi ve kapı dışarı edilen hileci sayısı.
        (int icons, int caught) Night()
        {
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            var seen = new HashSet<Live>();
            for (int i = 0; i < 1500 && g.Phase == Phase.Night; i++) { g.Tick(.05f); seen.UnionWith(events.Lives); }
            return (seen.Count(l => l.what is CheatEvent), shift.Sim.Guests.Count(x => x.kind == GuestType.Cheat && x.why == Leave.SentAway));
        }

        [Test] public void A_guard_catches_the_cheat_without_an_icon()
        {
            Open(new GameEvent[] { new CheatEvent(), new Brawl(), new BrawlCard() }, Role.Guard);
            var (icons, caught) = Night();
            Assert.AreEqual(0, icons);
            Assert.Greater(caught, 0);
            Assert.AreEqual(0, g.Core.today.lines.Count(l => l.why == "Fight"), "fedai yakalayınca kavga çıkmaz");
        }

        [Test] public void Without_a_guard_the_cheat_is_yours()
        {
            Open(new GameEvent[] { new CheatEvent(), new Brawl(), new BrawlCard() });
            var (icons, caught) = Night();
            Assert.Greater(icons, 0);
            Assert.AreEqual(0, caught);
        }

        // ---------- aynı kart ----------
        [Test] public void The_same_card_waits_longer_every_time()
        {
            events = new Events(new FakeCard("2.6") { morning = true, cooldown = 4 });
            g = Make.Day(events);
            g.Core.seed = 5;
            g.Core.endless = true; // 60. gecede bitmesin
            var came = new List<int>();
            for (int i = 0; i < 200; i++)
            {
                events.Step();
                if (events.Card != null) { came.Add(g.Night); events.Pick("ignore"); events.Continue(); }
                g.SkipNight();
                g.NextDay();
            }
            Assert.GreaterOrEqual(came.Count, 5);
            for (int i = 1; i < came.Count; i++) Assert.GreaterOrEqual(came[i] - came[i - 1], 4 * i, $"{i + 1}. geliş: {string.Join(", ", came)}");
        }

        [Test] public void A_card_never_seen_does_not_wait()
        {
            events = new Events(new FakeCard("2.6"));
            g = Make.Day(events);
            Assert.IsTrue(events.Rested("2.6", 4));
            events.Data.seen.Add(new Events.Seen { id = "2.6", times = 1, night = g.Night });
            Assert.IsFalse(events.Rested("2.6", 0), "aynı gece ikinci kez gelmez");
        }

        // ---------- personelin ağzından ----------
        static GameEvent[] Spoken => new GameEvent[] { new HolidayEvent(), new DerbyEvent(), new BrawlCard(), new Brawl(), new LessonEvent() };

        [TestCase("9.4")] [TestCase("9.1")] [TestCase("1.3")]
        public void Staff_cards_need_staff(string id)
        {
            Open(Spoken);
            Assert.AreEqual(Speaker.Staff, EventTexts.Get(id).speaker);
            Assert.IsNotNull(events.Try(id));
            staff.ForceHire(Role.Guard);
            Assert.IsNull(events.Try(id));
            Assert.AreEqual("Your staff", events.Card.what.SpeakerName);
        }

        /// Personelin ağzından konuşan bütün kartlar rastgele seçimde de elenir (8.6 gibi).
        [Test] public void Random_staff_cards_never_come_to_an_empty_team()
        {
            Open(new GameEvent[] { new FakeCard("8.6") { morning = true, cooldown = 1 } });
            g.Core.endless = true;
            for (int i = 0; i < 40; i++) { Assert.IsEmpty(events.Data.waiting); g.SkipNight(); g.NextDay(); }
            staff.ForceHire(Role.Guard);
            int came = 0;
            for (int i = 0; i < 40; i++) { g.SkipNight(); g.NextDay(); came += events.Data.waiting.Count; }
            Assert.Greater(came, 0);
        }

        [Test] public void The_holiday_night_opens_without_staff()
        {
            Open(Spoken);
            g.Core.night = 29;
            g.SkipNight();
            g.NextDay();
            Assert.AreEqual(30, g.Night);
            events.Step();
            Assert.IsNull(events.Card);
            Assert.IsNull(g.WhyClosed());
        }

        /// Kazananın parası cevapsız kalamaz: personel yoksa kartı Necmi söyler.
        [Test] public void The_unpaid_jackpot_is_told_by_Necmi_when_nobody_works()
        {
            Open(new GameEvent[] { new EmptySafeEvent() });
            Assert.IsNull(events.Try("6.4"));
            Assert.AreEqual("Kara Necmi", events.Card.what.SpeakerName);
            Assert.AreEqual(EventFaces.Of(Speaker.Necmi).Key, events.Card.what.MakeFace().Key);
        }

        [Test] public void A_fight_without_staff_ends_by_itself()
        {
            Open(Spoken);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 600 && shift.Sim.Inside.Count(x => x.table != null) < 3; i++) g.Tick(.05f);
            Assert.IsNotNull(events.Start("1.2"));
            for (int i = 0; i < 30 / .05f; i++) g.Tick(.05f);
            Assert.IsEmpty(events.Lives);
            Assert.IsNull(events.Card);
            Assert.IsFalse(Sim.Hold);
        }

        // ---------- 9.3 ----------
        [Test] public void The_lesson_says_the_new_wage_before_you_choose()
        {
            Open(Spoken, Role.Guard, Role.Waiter, Role.Technician);
            var apprentice = staff.ForceHire(Role.Dealer);
            (apprentice.apprentice, apprentice.skill, apprentice.wage) = (true, 1, StaffTuning.ApprenticeWage);
            staff.Raise(staff.All[0], 7); // zam alan da doğru yazsın
            foreach (var w in staff.All.ToArray())
            {
                if (w.skill >= StaffTuning.MaxLevel) w.skill = 4;
                Assert.IsNull(events.Try("9.3"));
                StringAssert.EndsWith("Skill and wage go up for good, no loyalty gain", events.Card.choices.Single(c => c.key == "pay").label);
                events.Pick("pay");
                string label = events.Card.choices.Single(c => c.key == w.id.ToString()).label;
                int before = w.wage, skill = w.skill;
                events.Pick(w.id.ToString());
                events.Continue();
                StringAssert.Contains($"skill {skill} to {w.skill}", label);
                StringAssert.EndsWith((before == w.wage ? $"wage stays {Lang.Money(w.wage)}" : $"wage {Lang.Money(before)} to {Lang.Money(w.wage)}") + ", no loyalty gain", label);
            }
        }

        // ---------- 1.3 ----------
        [Test] public void The_fight_card_does_not_count_tables()
        {
            foreach (var line in EventTexts.Get("1.3").intros) StringAssert.DoesNotMatch("table (one|two|three)", line);
        }
    }
}
