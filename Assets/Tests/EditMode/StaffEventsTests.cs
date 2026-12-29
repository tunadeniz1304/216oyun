using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Personel olayları: 3.2 kasadan çekme, 3.3 ortak krupiye, 3.4 hırpalayan fedai, 3.5 avans.
    public class StaffEventsTests
    {
        Game g; Events events; Staff staff; StaffTrouble trouble; Worker w;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        /// Masasında tek krupiyesi olan salon. Hediye çırak gönderilir.
        void Open(int loyalty = 1, int cash = 5000, int tier = 1)
        {
            events = new Events(new TillEvent(), new PartnerEvent(), new RoughEvent(), new PartsEvent(), new BrawlCard());
            staff = new Staff();
            trouble = new StaffTrouble();
            g = Make.Map(staff, events, trouble);
            g.Core.seed = 1234;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, cash, "test");
            var table = Catalog.Get("roulette").NewData();
            table.id = 1;
            g.Venue.hall.items.Add(table);
            staff.Fire(staff.All[0]);
            w = staff.ForceHire(Role.Dealer);
            w.loyalty = loyalty;
            staff.Assign(w, 1);
        }

        /// Geceleri ekransız geçirir.
        void Pass(int nights)
        {
            for (int i = 0; i < nights; i++) { g.SkipNight(); g.NextDay(); }
        }

        /// Kart çıkana kadar geceleri oynar; kart açık, gece sürüyor olarak döner.
        void PlayUntilCard()
        {
            for (int night = 0; night < 20; night++)
            {
                Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                for (int i = 0; i < 700 && g.Phase == Phase.Night; i++)
                {
                    g.Tick(.1f);
                    if (events.Card != null) return;
                }
                while (g.Phase is Phase.Night or Phase.Closing) g.Tick(1);
                g.NextDay();
            }
            Assert.Fail("20 gecede hırsızlık olmadı");
        }

        // ---------- hırsızlık ----------
        [Test] public void A_disloyal_dealer_steals_within_a_few_nights()
        {
            Open();
            int cash = g.Cash;
            Pass(10);
            Assert.Less(g.Cash, cash);
        }

        [Test] public void A_fully_loyal_dealer_never_steals()
        {
            Open(5);
            int cash = g.Cash;
            Pass(40);
            Assert.AreEqual(cash, g.Cash);
        }

        [Test] public void Nobody_steals_in_the_first_two_nights()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                Open();
                g.Core.seed = seed;
                int cash = g.Cash;
                Pass(2);
                Assert.AreEqual(cash, g.Cash, "tohum " + seed);
            }
        }

        [Test] public void A_dealer_without_a_table_cannot_steal()
        {
            Open();
            staff.Assign(w, 0);
            int cash = g.Cash;
            g.Venue.hall.items.Add(new ItemData { id = 2, type = "slot" }); // gece açılabilsin
            Pass(20);
            Assert.AreEqual(cash, g.Cash);
        }

        [Test] public void The_money_is_really_gone_and_in_the_report()
        {
            Open();
            for (int i = 0; i < 20; i++)
            {
                int cash = g.Cash;
                g.SkipNight();
                if (g.Cash < cash)
                {
                    int got = cash - g.Cash;
                    Assert.That(got, Is.InRange(w.wage / 2, w.wage));
                    Assert.AreEqual($"Missing cash: {w.name} (Roulette)", g.Report.lines.Single(l => l.stat == Stat.Cash).why); // kartsız gece çalanı söyler (#645)
                    Assert.AreEqual(-got, g.Report.Total(Stat.Cash));
                    Assert.AreEqual(got, g.Report.TablesShort); Assert.AreEqual(0, g.Report.CashShort); // kapanış sayımı (#909)
                    return;
                }
                g.NextDay();
            }
            Assert.Fail("20 gecede hırsızlık olmadı");
        }

        [TestCase(0)] [TestCase(-200)]
        public void An_empty_till_is_not_robbed(int cash)
        {
            Open(cash: cash);
            Pass(15);
            Assert.AreEqual(cash, g.Cash);
        }

        // ---------- 3.2 ----------
        [Test] public void The_theft_opens_the_card_with_the_thief()
        {
            Open();
            int cash = g.Cash;
            PlayUntilCard();
            Assert.AreEqual("3.2", events.Card.what.Id);
            StringAssert.Contains(w.name, events.Card.line);
            int after = g.Cash;
            Assert.Less(after, cash);
            events.Pick("ignore");
            Assert.AreEqual(after, g.Cash, "para bir kere eksilir");
        }

        [Test] public void The_card_waits_three_nights()
        {
            Open();
            PlayUntilCard();
            int first = g.Night;
            events.Pick("raise");
            w.loyalty = 1;
            events.Continue();
            while (g.Phase is Phase.Night or Phase.Closing) g.Tick(1);
            g.NextDay();
            PlayUntilCard();
            Assert.GreaterOrEqual(g.Night - first, 3);
        }

        [Test] public void A_thief_fired_while_the_card_waits_costs_nothing_more()
        {
            Open();
            for (int night = 0; night < 20; night++)
            {
                g.OpenNight();
                events.Open("1.3"); // önde başka bir kart dursun, 3.2 sıraya girsin
                int cash = g.Cash;
                for (int i = 0; i < 700 && trouble.Caught == null; i++) g.Tick(.1f);
                if (trouble.Caught != null)
                {
                    Assert.AreEqual(cash, g.Cash, "para kart açılınca eksilir");
                    staff.Fire(w);
                    events.Pick("ban");
                    events.Continue();
                    Assert.IsNull(events.Card);
                    Assert.AreEqual(cash, g.Cash);
                    return;
                }
                while (g.Phase is Phase.Night or Phase.Closing) g.Tick(1);
                g.NextDay();
            }
            Assert.Fail("20 gecede hırsızlık olmadı");
        }

        [Test] public void F1_card_also_takes_the_money()
        {
            Open();
            int cash = g.Cash;
            Assert.IsNull(events.Try("3.2"));
            Assert.Less(g.Cash, cash);
            StringAssert.Contains(w.name, events.Card.line);
        }

        [TestCase("fire")] [TestCase("raise")] [TestCase("ignore")]
        public void Each_answer_does_its_job(string key)
        {
            Open(loyalty: 2);
            events.Try("3.2");
            int wage = w.wage, cash = g.Cash;
            events.Pick(key);
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(key != "fire", staff.All.Contains(w));
            Assert.AreEqual(wage + (key == "raise" ? RaiseEvent.RaiseOf(wage) : 0), w.wage);
            Assert.AreEqual(key == "raise" ? 4 : key == "ignore" ? 1 : 2, w.loyalty);
        }

        [Test] public void Police_needs_a_camera()
        {
            Open();
            int cash = g.Cash;
            events.Try("3.2");
            var police = events.Card.choices.Single(c => c.key == "police");
            Assert.AreEqual("No camera sees that table.", police.why);
            events.Pick("ignore");
            events.Continue();

            var camera = Catalog.Get("camera").NewData();
            camera.id = 2;
            camera.host = -1; // arka duvarın ortası, masayı görür
            g.Venue.hall.items.Add(camera);
            w.loyalty = 1;
            cash = g.Cash;
            events.Try("3.2");
            events.Pick("police");
            Assert.AreEqual(cash, g.Cash, "çalınan geri gelir");
            Assert.IsFalse(staff.All.Contains(w));
        }

        [Test] public void Firing_the_only_dealer_does_not_lock_the_next_night()
        {
            Open();
            events.Try("3.2");
            events.Pick("fire");
            events.Continue();
            g.Set(Stat.Cash, -100, "test");
            Assert.IsNotNull(g.WhyClosed());
            var next = staff.Hire(Role.Dealer, 0);
            staff.Assign(next, 1);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
        }

        // ---------- 3.3 ----------
        /// Masada biri otururken gece açık.
        Guest Seated(NightShift shift)
        {
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 700 && !shift.Sim.Inside.Exists(x => x.table != null); i++) g.Tick(.1f);
            return shift.Sim.Inside.Find(x => x.table != null);
        }

        NightShift OpenWithGuests()
        {
            var shift = new NightShift();
            events = new Events(new PartnerEvent());
            staff = new Staff();
            trouble = new StaffTrouble();
            g = Make.Map(staff, shift, events, trouble, new Guests());
            g.Core.seed = 1234;
            g.MoveIn(Make.Room(2), 0);
            g.Set(Stat.Cash, 5000, "test");
            var table = Catalog.Get("roulette").NewData();
            table.id = 1;
            g.Venue.hall.items.Add(table);
            staff.Fire(staff.All[0]);
            w = staff.ForceHire(Role.Dealer);
            w.loyalty = 2;
            staff.Assign(w, 1);
            return shift;
        }

        [TestCase("both")] [TestCase("warn")]
        public void The_partner_card_takes_more_and_sends_the_guest_away(string key)
        {
            var guest = Seated(OpenWithGuests());
            Assert.IsNotNull(guest);
            int before = g.Cash;
            Assert.IsTrue(events.Open("3.3"));
            Assert.GreaterOrEqual(before - g.Cash, w.wage - 1, "iki kat: en az bir maaş (yuvarlama)");
            Assert.LessOrEqual(before - g.Cash, 2 * w.wage);
            StringAssert.Contains(w.name, events.Card.line);
            events.Pick(key);
            Assert.AreEqual(Leave.SentAway, guest.why);
            var guests = g.Find<Guests>();
            Assert.AreEqual(guests.NameOf(guest.no), guests.Data.banned.Single().name);
            Assert.AreEqual(key == "warn", staff.All.Contains(w));
            Assert.AreEqual(key == "warn" ? 1 : 2, w.loyalty, "uyarılan gücenir (#688)");
        }

        [Test] public void A_warned_dealer_stays_and_can_do_it_again()
        {
            var shift = OpenWithGuests();
            Pass(2);
            w.loyalty = 2;
            Assert.IsNotNull(Seated(shift));
            Assert.IsTrue(events.Find("3.3").CanHappen());
            events.Try("3.3");
            events.Pick("warn");
            events.Continue();
            Assert.IsTrue(trouble.CanSteal(w));
        }

        // ---------- 3.4 ----------
        [TestCase("apologise", 1)] [TestCase("apologise", 2)] [TestCase("apologise", 3)] [TestCase("back", 2)] [TestCase("fire", 2)]
        public void The_rough_bouncer_card_has_a_price_for_each_answer(string key, int tier)
        {
            Open(tier: tier);
            Assert.AreEqual("This cannot happen now", events.Try("3.4"), "fedai yok");
            var best = staff.ForceHire(Role.Guard);
            var worst = staff.ForceHire(Role.Guard);
            best.skill = 5;
            worst.skill = 1;
            Assert.IsNull(events.Try("3.4"));
            int cash = g.Cash;
            float reputation = g.Get(Stat.Reputation), heat = g.Get(Stat.Heat);
            events.Pick(key);
            Assert.AreEqual(cash - (key == "apologise" ? StaffEventTuning.Doctor[tier - 1] : 0), g.Cash);
            Assert.AreEqual(reputation - (key == "back" ? 4 : 0), g.Get(Stat.Reputation));
            Assert.AreEqual(heat + (key == "back" ? 6 : 0), g.Get(Stat.Heat));
            Assert.AreEqual(key != "fire", staff.All.Contains(worst));
            Assert.IsTrue(staff.All.Contains(best));
        }

        [Test] public void The_bouncer_at_the_cameras_and_an_empty_room_are_left_alone()
        {
            var shift = OpenWithGuests(); Game.Close();
            (events, staff, shift) = (new Events(new RoughEvent(), new StakeEvent()), new Staff(), new NightShift());
            g = Make.Map(staff, shift, events, new Guests()); g.MoveIn(Make.Room(2), 0); g.Set(Stat.Cash, 50000, "test");
            g.Venue.hall.items.Add(new ItemData { id = 7, type = "cameradesk" });
            var watcher = staff.ForceHire(Role.Guard); watcher.skill = 1; staff.Assign(watcher, 7); Assert.IsTrue(staff.Watching(watcher));
            Assert.AreEqual("This cannot happen now", events.Try("3.4"), "tek fedai kamerada");
            var floor = staff.ForceHire(Role.Guard); floor.skill = 5;
            Assert.IsNull(events.Try("3.4")); events.Pick("fire"); events.Continue();
            Assert.IsTrue(staff.All.Contains(watcher)); Assert.IsFalse(staff.All.Contains(floor));
            staff.ForceHire(Role.Guard); events.Data.waiting.Clear();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed()); shift.Sim.Guests.Clear();
            foreach (var id in new[] { "3.4", "6.8" }) Assert.IsFalse(events.Find(id).CanHappen(), id + ": boş salon");
            shift.Sim.Bring(GuestType.Local, 1);
            foreach (var id in new[] { "3.4", "6.8" }) Assert.IsTrue(events.Find(id).CanHappen(), id);
        }

        // ---------- 3.5 ----------
        void Slot() => g.Venue.hall.items.Add(new ItemData { id = 9, type = "slot" });

        [Test] public void The_advance_halves_breakdowns_for_seven_nights()
        {
            Open(tier: 2);
            Slot();
            var tech = staff.ForceHire(Role.Technician);
            Assert.IsTrue(events.Find("3.5").CanHappen());
            Assert.IsNull(events.Try("3.5"));
            Assert.AreEqual(tech.name, events.Card.what.SpeakerName);
            int cash = g.Cash;
            events.Pick("give");
            Assert.AreEqual(cash - StaffEventTuning.Parts[1], g.Cash);
            events.Continue();
            Assert.IsFalse(events.Find("3.5").CanHappen(), "kutu dolu");
            w.loyalty = 5;
            for (int i = 0; i < 7; i++)
            {
                Assert.AreEqual(.5f, g.Value(Mod.Breakdown), "gece " + i);
                Pass(1);
            }
            Assert.AreEqual(1, g.Value(Mod.Breakdown));
            Assert.IsTrue(events.Find("3.5").CanHappen());
        }

        [Test] public void Parts_are_left_behind_when_moving()
        {
            Open(tier: 2);
            trouble.GiveParts();
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Make.Room(3), 0));
            Assert.IsFalse(trouble.HasParts);
            Assert.AreEqual(1, g.Value(Mod.Breakdown));
        }

        [Test] public void Parts_survive_a_save()
        {
            Open(tier: 2);
            trouble.GiveParts();
            var file = g.ToSave();
            var other = new StaffTrouble();
            Game.Open(new Staff(), other).Load(file);
            Assert.IsTrue(other.HasParts);
        }

        [Test] public void These_three_start_at_the_second_venue()
        {
            Open(tier: 1);
            staff.ForceHire(Role.Guard);
            staff.ForceHire(Role.Technician);
            Slot();
            Assert.AreEqual(2, events.Find("3.3").MinTier);
            foreach (var id in new[] { "3.4", "3.5" }) // 3.3 masada müşteri ister
            {
                Assert.AreEqual(2, events.Find(id).MinTier, id);
                Assert.IsNull(events.Try(id), id + ": F1'den 1. mekânda da açılır");
                events.Pick(events.Card.choices.Last().key);
                events.Continue();
            }
        }
    }
}
