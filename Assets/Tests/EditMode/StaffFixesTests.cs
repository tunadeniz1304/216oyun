using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// #546: Personel al-kov açığı, eğitim/terfi, çırak maaşı, muhasebeci açıklaması ve sadakat bildirimi.
    public class StaffFixesTests
    {
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static Game Day(out Staff staff, params GameSystem[] more)
        {
            staff = new Staff();
            return Make.Day(more.Append(staff).ToArray());
        }

        // ---------- işe al-kov ve aday havuzu açığı ----------
        [Test] public void Hiring_and_firing_same_day_does_not_refresh_the_candidate_pool()
        {
            var g = Day(out var s);
            g.Set(Stat.Cash, 5000, "test");
            var before = s.Pool(Role.Guard).Select(w => w.id).ToArray();
            var first = s.Pool(Role.Guard)[0];
            int fee = s.HireFee(first);
            Assert.GreaterOrEqual(fee, StaffTuning.HireFeeMin);

            var hired = s.Hire(Role.Guard, 0);
            Assert.AreSame(first, hired);
            Assert.AreEqual(5000 - fee, g.Cash);
            Assert.AreEqual(2, s.Pool(Role.Guard).Count);

            s.Fire(hired);
            Assert.AreEqual(2, s.Pool(Role.Guard).Count, "kovunca yeni aday üretilmez");
            CollectionAssert.IsSubsetOf(s.Pool(Role.Guard).Select(w => w.id), before);

            // Kaydedip yükleyince de boşalan yer geri dolmaz
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var again = new Staff();
            var loaded = Game.Open(again);
            loaded.Load(file);
            Assert.AreEqual(2, again.Pool(Role.Guard).Count);
            CollectionAssert.AreEqual(s.Pool(Role.Guard).Select(w => w.id), again.Pool(Role.Guard).Select(w => w.id));

            // 20 dolarla yenileyince 3 yeni aday gelir
            Assert.IsTrue(again.Refresh(Role.Guard));
            Assert.AreEqual(3, again.Pool(Role.Guard).Count);
        }

        [Test] public void Hiring_needs_the_fee_except_for_the_first_dealer()
        {
            var g = Day(out var s);
            s.Fire(s.All[0]); // çırak gitti, krupiye yok
            g.Set(Stat.Cash, 0, "test");

            Assert.AreEqual(0, s.HireFee(s.Pool(Role.Dealer)[0]), "hiç krupiye yokken ilk krupiye bedava");
            Assert.IsNull(s.WhyCannotHire(Role.Dealer, 0));
            var d1 = s.Hire(Role.Dealer, 0);
            Assert.IsNotNull(d1);
            Assert.AreEqual(0, g.Cash);

            Assert.Greater(s.HireFee(s.Pool(Role.Dealer)[0]), 0);
            Assert.AreEqual("Not enough cash", s.WhyCannotHire(Role.Dealer, 0));
            Assert.IsNull(s.Hire(Role.Dealer, 0));

            Assert.AreEqual("Not enough cash", s.WhyCannotHire(Role.Guard, 0));
            Assert.IsNull(s.Hire(Role.Guard, 0));
        }

        [Test] public void Firing_every_dealer_on_the_same_day_never_locks_a_broke_player_or_spawns_new_candidates()
        {
            var g = Day(out var s);
            var originalIds = s.Pool(Role.Dealer).Select(w => w.id).ToArray();
            s.Fire(s.All[0]);
            g.Set(Stat.Cash, 0, "test");

            Worker last = null;
            for (int i = 0; i < 3; i++)
            {
                last = s.Hire(Role.Dealer, 0);
                Assert.IsNotNull(last);
                s.Fire(last);
            }
            Assert.AreEqual(1, s.Pool(Role.Dealer).Count, "kilitlenmeyi önlemek için yalnız son kovulan geri döner");
            Assert.AreEqual(last.id, s.Pool(Role.Dealer)[0].id);
            CollectionAssert.Contains(originalIds, s.Pool(Role.Dealer)[0].id);
        }

        [Test] public void Hiring_and_firing_a_singer_does_not_refresh_singers()
        {
            var rooms = new Rooms();
            var g = Make.Map(new Probe(), new ItemShop(), new Shop(), new Staff(), rooms, new StageRoom());
            g.MoveIn(VenueDefs.Of(3).Make(), 0);
            g.Set(Stat.Cash, 20000, "test");
            Assert.IsTrue(rooms.OpenStage());
            var s = g.Find<Staff>();

            var singerIds = s.Pool(Role.Singer).Select(w => w.id).ToArray();
            var hired = s.Hire(Role.Singer, 0);
            Assert.IsTrue(s.Pool(Role.Singer).All(w => w.pianist));
            s.Fire(hired);
            Assert.AreEqual(2, s.Pool(Role.Singer).Count);
            Assert.IsFalse(s.Pool(Role.Singer).Any(w => w.pianist));
            CollectionAssert.IsSubsetOf(s.Pool(Role.Singer).Select(w => w.id), singerIds);
        }

        [Test] public void A_technician_must_work_one_night_before_free_repairs()
        {
            var wear = new Wear();
            var g = Day(out var s, wear);
            g.Set(Stat.Cash, 5000, "test");
            var machine = Catalog.Get("jukebox").NewData();
            machine.id = g.Venue.hall.nextId++;
            machine.broken = true;
            g.Venue.hall.items.Add(machine);

            var tech = s.Hire(Role.Technician, 0);
            Assert.IsNotNull(tech);
            Assert.IsFalse(s.HasSettled(Role.Technician), "bugün işe alındı");

            Assert.IsTrue(g.OpenNight());
            Assert.IsTrue(Wear.IsBroken(machine), "ilk gecesinden önce bedava tamir etmez");

            g.SkipNight();
            g.NextDay();
            Assert.IsTrue(s.HasSettled(Role.Technician), "bir gece çalıştı");
            Assert.IsFalse(Wear.IsBroken(machine), "ertesi sabah bozuk eşyayı tamir eder");
        }

        // ---------- personel eğitimi ve çırak maaşı ----------
        [Test] public void Training_raises_skill_and_wage_and_charges_cash()
        {
            var g = Day(out var s);
            g.Set(Stat.Cash, 5000, "test");
            var guard = s.ForceHire(Role.Guard);
            guard.skill = 2;
            guard.wage = StaffTuning.Wage(Role.Guard, 2);
            s.Raise(guard, 5); // zam eğitimde korunmalı

            int price = Staff.TrainPrice(guard);
            int nextWage = Staff.NextWage(guard);
            Assert.AreEqual(StaffTuning.Wage(Role.Guard, 3) * StaffTuning.TrainNights, price);
            Assert.AreEqual(StaffTuning.Wage(Role.Guard, 3) + 5, nextWage);
            Assert.IsNull(s.WhyNotTrain(guard));

            int cash = g.Cash;
            Assert.IsTrue(s.Train(guard));
            Assert.AreEqual(3, guard.skill);
            Assert.AreEqual(nextWage, guard.wage);
            Assert.AreEqual(cash - price, g.Cash);
            Assert.AreEqual("Staff training", g.Core.today.lines.Last(l => l.stat == Stat.Cash).why);
        }

        [Test] public void Training_checks_day_guide_cash_and_max_skill()
        {
            var first = new FirstNight();
            var g = Day(out var s, first);
            var w = s.All[0];
            Assert.AreEqual(FirstNight.Later, s.WhyNotTrain(w));
            Assert.IsFalse(s.Train(w));

            g = Day(out s);
            w = s.All[0];
            g.Set(Stat.Cash, Staff.TrainPrice(w) - 1, "test");
            Assert.AreEqual("$1 short", s.WhyNotTrain(w));
            Assert.IsFalse(s.Train(w));

            g.Set(Stat.Cash, 10000, "test");
            g.OpenNight();
            Assert.AreEqual("Only by day", s.WhyNotTrain(w));
            Assert.IsFalse(s.Train(w));

            g.SkipNight();
            g.NextDay();
            while (w.skill < StaffTuning.MaxLevel) Assert.IsTrue(s.Train(w));
            Assert.AreEqual(StaffTuning.MaxLevel, w.skill);
            Assert.AreEqual("Already at max skill", s.WhyNotTrain(w));
            Assert.IsFalse(s.Train(w));
        }

        [Test] public void Apprentice_wage_grows_consistently_with_skill()
        {
            var events = new Events(new LessonEvent());
            var g = Day(out var s, events);
            g.Set(Stat.Cash, 5000, "test");
            var apprentice = s.All.Single(w => w.apprentice);

            Assert.AreEqual(1, apprentice.skill);
            Assert.AreEqual(StaffTuning.ApprenticeWage, apprentice.wage);
            Assert.AreEqual(StaffTuning.Wage(Role.Dealer, 2), Staff.NextWage(apprentice));

            // 9.3 Necmi dersiyle yükselince normal krupiye maaşına çıkar
            Assert.IsNull(events.Try("9.3"));
            events.Pick("pay");
            events.Pick(apprentice.id.ToString());
            Assert.AreEqual(2, apprentice.skill);
            Assert.AreEqual(StaffTuning.Wage(Role.Dealer, 2), apprentice.wage);

            // Personel eğitimiyle 5. yeteneğe kadar aynı ölçekte büyür
            events.Continue();
            while (apprentice.skill < StaffTuning.MaxLevel) Assert.IsTrue(s.Train(apprentice));
            Assert.AreEqual(StaffTuning.Wage(Role.Dealer, 5), apprentice.wage);
        }

        // ---------- muhasebeci açıklaması ----------
        [Test] public void Accountant_description_mentions_both_bribe_effects()
        {
            string about = StaffTuning.About(Role.Accountant);
            StringAssert.Contains("Haydar", about);
            StringAssert.Contains("20%", about);
            StringAssert.Contains("tax", about.ToLowerInvariant());
            StringAssert.Contains("no Heat", about);
            Assert.IsFalse(LangCheck.IsTurkish(about));
        }

        // ---------- sadakat değişimi bildirimleri ----------
        [Test] public void Loyalty_changes_appear_in_StatChanges_and_event_cards()
        {
            var events = new Events(new RaiseEvent(), new TillEvent(), new GangEvent(), new PoachEvent(), new HolidayEvent());
            var g = Make.Map(new Staff(), new StaffTrouble(), new Rivals(), events);
            g.MoveIn(Make.Room(2), 0);
            g.Set(Stat.Cash, 9000, "test");
            var s = g.Find<Staff>();

            // 3.1 Zam isteği: reddedince −1, kabul edince +1 (sınırda değilken)
            var guard = s.ForceHire(Role.Guard);
            guard.loyalty = 3;
            Assert.IsNull(events.Try("3.1"));
            events.Pick("refuse");
            var tag = events.Card.changes.Single(c => c.label != null);
            Assert.AreEqual($"{guard.name} loyalty −1", tag.ToString());
            Assert.AreEqual($"{guard.name} loyalty −1", StatNames.Say(tag));
            Assert.IsFalse(tag.Good);
            Assert.AreEqual(0, events.Card.changes.Where(c => c.stat == Stat.Cash).Sum(c => c.amount), "sadakat nakde karışmaz");
            events.Continue();

            Assert.IsNull(events.Try("3.1"));
            events.Pick("accept");
            var up = events.Card.changes.Single(c => c.label != null);
            Assert.AreEqual($"{guard.name} loyalty +1", up.ToString());
            Assert.IsTrue(up.Good);
            events.Continue();

            // 7.1 Çete harcı: Fight back hem Heat +6 hem fedai sadakat −1 gösterir
            Assert.IsNull(events.Try("7.1"));
            events.Pick("resist");
            CollectionAssert.Contains(events.Card.changes.Select(c => c.ToString()).ToArray(), "Heat +6");
            CollectionAssert.Contains(events.Card.changes.Select(c => c.ToString()).ToArray(), $"{guard.name} loyalty −1");
            events.Continue();

            // 8.3 Ayartma: Make a better offer krupiye sadakat +1 gösterir
            var dealer = s.ForceHire(Role.Dealer);
            s.AddSkill(dealer, 4 - dealer.skill);
            dealer.loyalty = 3;
            Assert.IsNull(events.Try("8.3"));
            events.Pick("counter");
            CollectionAssert.Contains(events.Card.changes.Select(c => c.ToString()).ToArray(), $"{dealer.name} loyalty +1");
            events.Continue();
        }

        [Test] public void Holiday_refusal_lists_small_teams_and_summarises_large_teams()
        {
            var events = new Events(new HolidayEvent());
            var g = Make.Map(new Staff(), new CityNights(), events);
            g.MoveIn(Make.Room(2), 0);
            var s = g.Find<Staff>();
            var guard = s.ForceHire(Role.Guard);
            guard.loyalty = 3;

            // 2 kişi: her çalışanın adı tek tek görünür
            Assert.IsNull(events.Try("9.4"));
            events.Pick("refuse");
            Assert.AreEqual(3, events.Card.changes.Count, "iki çalışan ve ün (#742)");
            CollectionAssert.Contains(events.Card.changes.Select(c => c.ToString()).ToArray(), "Reputation −2");
            CollectionAssert.Contains(events.Card.changes.Select(c => c.ToString()).ToArray(), $"{s.All[0].name} loyalty −1");
            CollectionAssert.Contains(events.Card.changes.Select(c => c.ToString()).ToArray(), $"{guard.name} loyalty −1");
            events.Continue();

            // 4+ kişi hep birlikte aynı miktarda değişince özetlenir
            for (int i = 0; i < 3; i++) s.ForceHire(Role.Waiter).loyalty = 3;
            Assert.IsNull(events.Try("9.4"));
            events.Pick("refuse");
            CollectionAssert.AreEquivalent(new[] { "All staff loyalty −1", "Reputation −2" }, events.Card.changes.Select(c => c.ToString()).ToArray());
            Assert.IsTrue(events.Card.changes.All(c => !c.Good));
        }
    }
}
