using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Hazır ekip (#941): üçü birlikte gelir, biri giderse üçü de gider.
    public class StaffCrewTests
    {
        Game g; Staff staff; StaffPanel panel; Rivals rivals; Events events;
        [SetUp] public void Up() => Lang.English = true;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; Lang.English = true; }

        void Open(int tier = 2, bool bar = true, int night = 10, params GameSystem[] more)
        {
            Game.Close();
            staff = new Staff(); panel = new StaffPanel(); rivals = new Rivals(); events = new Events(new PoachEvent());
            g = Make.Map(more.Concat(new GameSystem[] { staff, panel, rivals, events }).ToArray());
            g.MoveIn(Make.Room(tier), 0); g.Core.night = night; g.Set(Stat.Cash, 20000, "test");
            if (bar) Put("bar");
        }
        ItemData Put(string type) { var d = Catalog.Get(type).NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); return d; }
        List<Worker> Hired() { staff.CallCrew(); var crew = staff.Crew.ToList(); Assert.IsNull(staff.WhyCannotHireCrew()); Assert.IsTrue(staff.HireCrew()); return crew; }
        static VisualElement Btn(VisualElement root, string text) => root.Query(className: "staff-btn").ToList().FirstOrDefault(b => b.Q<Label>()?.text.StartsWith(text) == true);
        static void Press(VisualElement b) { Assert.IsNotNull(b); ((Action)b.userData)(); }
        static bool Says(VisualElement root, string text) => root.Query<Label>().ToList().Any(l => l.text.Contains(text));

        [TestCase(1)] [TestCase(2)] [TestCase(3)] public void Three_come_together_for_less_money_and_normal_wages(int tier)
        {
            Open(tier); int before = staff.All.Count, wages = staff.Wages, cash = g.Cash; staff.CallCrew(); var crew = staff.Crew.ToList();
            CollectionAssert.AreEqual(new[] { Role.Dealer, Role.Waiter, Role.Bartender }, crew.Select(w => w.Role)); CollectionAssert.AllItemsAreUnique(crew.Select(w => w.name));
            Assert.AreEqual(1, crew.Select(w => w.crew).Distinct().Count()); Assert.AreNotEqual(0, crew[0].crew);
            foreach (var w in crew)
            {
                Assert.That(w.loyalty, Is.InRange(4, 5)); Assert.That(w.skill, Is.InRange(CrewNumbers.SkillMin, CrewNumbers.SkillMax));
                Assert.AreEqual(0, w.raise, "ekip maaşına zam yok"); Assert.AreEqual(StaffTuning.Wage(w.Role, w.skill, tier), w.wage); Assert.AreEqual(w.wage, Staff.WageFor(w, w.skill, tier));
            }
            int fee = staff.CrewFee, alone = crew.Sum(w => StaffTuning.HireFee(w.Role, w.skill, tier)); Assert.Less(fee, alone);
            Assert.IsTrue(staff.HireCrew()); Assert.AreEqual(cash - fee, g.Cash); Assert.AreEqual(before + 3, staff.All.Count); Assert.AreEqual(wages + crew.Sum(w => w.wage), staff.Wages);
            Assert.IsEmpty(staff.Crew); Assert.IsFalse(staff.HireCrew(), "ikinci kez alınmaz");
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)] public void Crew_is_cheaper_upfront_and_earns_the_same_wages_as_single_hires(int tier)
        {
            Open(tier); staff.CallCrew(); var crew = staff.Crew.ToList();
            int alone = crew.Sum(w => StaffTuning.HireFee(w.Role, w.skill, tier));
            int normalWages = crew.Sum(w => StaffTuning.Wage(w.Role, w.skill, tier));
            Assert.AreEqual(Mathf.RoundToInt(alone * CrewNumbers.Fee), staff.CrewFee);
            Assert.Less(staff.CrewFee, alone, "paket tek tek almaktan ucuz");
            Assert.AreEqual(normalWages, staff.CrewWages, "gecelik maaş tek tek alınanla aynı");
            int fee = staff.CrewFee, cash = g.Cash; Assert.IsTrue(staff.HireCrew());
            Assert.AreEqual(cash - fee, g.Cash, "yalnız indirimli peşin bedel düştü");
            Assert.AreEqual(normalWages, crew.Sum(w => w.wage));
        }

        [Test] public void The_dealer_sits_at_an_empty_table()
        {
            Open(); foreach (var w in staff.All.ToList()) staff.Remove(w); var table = Put("roulette");
            Assert.AreEqual(table.id, Hired()[0].table);
        }

        [Test] public void They_come_now_and_then_and_stay_one_day()
        {
            int came = 0, last = -99;
            Open(night: 1);
            for (int n = 1; n <= 200; n++)
            {
                g.Core.night = n; staff.DayStart(); if (staff.Crew.Count == 0) continue;
                came++; Assert.AreEqual(3, staff.Crew.Count); Assert.GreaterOrEqual(n, CrewNumbers.From); Assert.GreaterOrEqual(n - last, CrewNumbers.Wait); last = n;
            }
            Assert.That(came, Is.InRange(8, 28));
        }

        [Test] public void Without_a_bar_nobody_comes()
        {
            Open(bar: false); for (int n = 5; n < 80; n++) { g.Core.night = n; staff.DayStart(); Assert.IsEmpty(staff.Crew); }
        }

        [Test] public void A_full_team_or_an_empty_safe_locks_the_offer()
        {
            Open(); staff.CallCrew(); g.Set(Stat.Cash, staff.CrewFee - 1, "test"); Assert.AreEqual("Not enough cash", staff.WhyCannotHireCrew());
            g.Set(Stat.Cash, 20000, "test"); staff.ForceHire(Role.Bartender); Assert.AreEqual("You have enough bartenders", staff.WhyCannotHireCrew());
            int all = staff.All.Count; Assert.IsFalse(staff.HireCrew()); Assert.AreEqual((20000, all), (g.Cash, staff.All.Count));
        }

        // ---------- biri giderse üçü de gider ----------
        [Test] public void Firing_any_one_of_them_sends_all_three([Values(0, 1, 2)] int who, [Values(true, false)] bool fired)
        {
            Open(); var other = staff.ForceHire(Role.Waiter); var crew = Hired(); g.Core.night++;
            if (fired) staff.Fire(crew[who]); else staff.Remove(crew[who]);
            foreach (var w in crew) Assert.IsFalse(staff.Holds(w), w.role); Assert.IsTrue(staff.Holds(other), "ekipten olmayan kalır");
            Assert.AreEqual(who != 0 || fired, rivals.Data.dealers.Exists(x => x.name == crew[0].name), "krupiye rakibe geçer; kendisi verildiyse kart karar verir");
        }

        [Test] public void Leaving_on_the_first_day_does_not_reach_a_rival()
        {
            Open(); var crew = Hired(); staff.Fire(crew[1]); Assert.IsFalse(staff.Holds(crew[0])); Assert.IsEmpty(rivals.Data.dealers);
        }

        [Test] public void An_unpaid_night_takes_the_whole_crew()
        {
            bool left = false;
            for (int seed = 0; seed < 40 && !left; seed++)
            {
                Open(); g.Core.seed = seed; var crew = Hired(); g.Core.night++; foreach (var w in staff.All) w.loyalty = 5; crew[2].loyalty = 2;
                if (staff.Unpaid() is not { } gone) continue;
                left = true; Assert.AreSame(crew[2], gone); foreach (var w in crew) Assert.IsFalse(staff.Holds(w));
                Assert.AreEqual($"{gone.name} quit. {crew[0].name} and {crew[1].name} left too.", staff.QuitText(gone)); Assert.IsTrue(rivals.Data.dealers.Exists(x => x.name == crew[0].name));
            }
            Assert.IsTrue(left);
        }

        [Test] public void A_rival_who_takes_the_dealer_takes_the_crew_and_the_card_says_so()
        {
            Open(); var crew = Hired(); g.Core.night++; foreach (var w in staff.All.ToList()) staff.AddSkill(w, 1 - w.skill); staff.AddSkill(crew[0], 4);
            Assert.IsNull(events.Try("8.3")); StringAssert.Contains($"{crew[1].name} and {crew[2].name} leave too", events.Card.choices.Find(c => c.key == "let").note);
            events.Pick("let"); foreach (var w in crew) Assert.IsFalse(staff.Holds(w));
        }

        [Test] public void The_last_dealer_of_the_day_goes_back_to_the_pool_alone()
        {
            Open(); foreach (var w in staff.All.ToList()) staff.Remove(w); var crew = Hired(); staff.Data.pools.Find(p => p.role == "Dealer")?.list.Clear();
            if (staff.Data.pools.Find(p => p.role == "Dealer") is not { } pool) { staff.Pool(Role.Dealer); pool = staff.Data.pools.Find(p => p.role == "Dealer"); pool.list.Clear(); }
            staff.Fire(crew[1]); Assert.AreEqual(1, pool.list.Count); var back = pool.list[0]; Assert.AreSame(crew[0], back); Assert.AreEqual((0, 0, StaffTuning.Wage(Role.Dealer, back.skill, 2)), (back.crew, back.raise, back.wage));
        }

        // ---------- taşınma ve kayıt ----------
        [TestCase(true)] [TestCase(false)] public void They_move_together_or_stay_together(bool come)
        {
            Open(); var crew = Hired(); g.OpenMap(); staff.Bring(come ? new[] { crew[1] } : new Worker[0]); g.MoveIn(Make.Room(3), 0);
            foreach (var w in crew) { Assert.AreEqual(come, staff.Holds(w)); Assert.AreEqual(!come, g.Core.past[0].people.Contains(w)); }
            Assert.AreEqual(3, crew.Distinct().Count()); if (come) Assert.AreEqual(1, staff.All.Count(w => w == crew[1]));
        }

        [Test] public void Old_crew_raise_is_kept_when_the_crew_moves()
        {
            Open(); var crew = Hired(); var dealer = crew[0];
            dealer.raise = 27; dealer.wage = StaffTuning.Wage(dealer.Role, dealer.skill, 2) + dealer.raise; // eski kayıttaki %20 zam
            g.OpenMap(); staff.Bring(new[] { dealer }); g.MoveIn(Make.Room(3), 0);
            foreach (var w in crew) Assert.IsTrue(staff.Holds(w), "ekip birlikte taşınır");
            Assert.AreEqual(27, dealer.raise); Assert.AreEqual(StaffTuning.Wage(dealer.Role, dealer.skill, 3) + 27, dealer.wage);
        }

        [Test] public void The_save_keeps_the_offer_and_the_crew()
        {
            Open(); var crew = Hired(); staff.CallCrew(); var names = staff.Crew.Select(w => w.name).ToList(); var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            Game.Close(); staff = new Staff(); g = Game.Open(staff, new Rivals()); g.Load(file);
            CollectionAssert.AreEqual(names, staff.Crew.Select(w => w.name)); var one = staff.All.Single(w => w.name == crew[0].name); Assert.AreEqual(2, staff.Mates(one).Count);
            staff.Fire(one); foreach (var w in crew) Assert.IsFalse(staff.All.Any(x => x.name == w.name));
        }

        [Test] public void Single_workers_and_old_saves_have_no_mates()
        {
            Open(); var a = staff.ForceHire(Role.Waiter); var b = staff.ForceHire(Role.Waiter); Assert.AreEqual(0, a.crew); Assert.IsEmpty(staff.Mates(a)); Assert.IsNull(staff.MatesNote(a)); staff.Fire(a); Assert.IsTrue(staff.Holds(b));
        }

        [Test] public void No_name_is_a_word_the_game_translates()
        {
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(ItemNames).TypeHandle); Assert.AreEqual("Light", Lang.T("Işık"), "eşya sözlüğü yüklü");
            foreach (var n in StaffTuning.Names.Concat(Rivals.StarNames)) Assert.AreEqual(n, Lang.T(n));
        }

        // ---------- pencere ----------
        [Test] public void The_card_shows_three_names_the_price_and_asks_once()
        {
            Open(); Assert.IsFalse(Says(panel.DrawForTest(true), "Crew of three")); staff.CallCrew(); var crew = staff.Crew.ToList(); var ui = panel.DrawForTest(true);
            foreach (var w in crew) Assert.IsTrue(Says(ui, w.name)); Assert.IsTrue(Says(ui, "If one leaves, all three leave.")); Assert.IsTrue(Says(ui, "20% less than one by one, at normal wages.")); Assert.IsTrue(Says(ui, Lang.Money(staff.CrewWages)));
            int all = staff.All.Count; string fee = Lang.Money(staff.CrewFee); Press(Btn(ui, "Hire all three " + fee)); Assert.AreEqual(all, staff.All.Count, "ilk basış yalnız sorar"); Press(Btn(ui, "Sure? Hire all three " + fee)); Assert.AreEqual(all + 3, staff.All.Count);
            var team = panel.DrawForTest(); Assert.IsTrue(Says(team, "Waiter, crew"));
        }

        [Test] public void Firing_warns_that_all_three_go()
        {
            Open(); foreach (var w in staff.All.ToList()) staff.Remove(w); Hired(); var ui = panel.DrawForTest(); Press(Btn(ui, "Fire")); Press(Btn(ui, "Fire all three?")); Assert.IsEmpty(staff.All);
        }
    }
}
