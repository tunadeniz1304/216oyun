using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class StaffRulesTests
    {
        static readonly Role[] Hireable = { Role.Dealer, Role.Guard, Role.Waiter, Role.Janitor, Role.Technician, Role.Bartender, Role.Doorman, Role.Manager, Role.Accountant, Role.Singer };

        [TearDown] public void Down() { Game.Close(); Saves.Dir = null; }

        static Game Day(out Staff s, params GameSystem[] more)
        {
            s = new Staff();
            return Make.Day(more.Append(s).ToArray());
        }

        static ItemData Put(Game g, string type, int id)
        {
            var d = Catalog.Get(type).NewData(); d.id = id; g.Venue.hall.items.Add(d); return d;
        }

        static void SecondVenue(Game g) { g.OpenMap(); g.MoveIn(Make.Room(2), 0); }

        [Test] public void Three_candidates_differ_in_skill_and_wage_grows_with_it()
        {
            Day(out var s);
            foreach (var r in Hireable)
            {
                var pool = s.Pool(r);
                Assert.AreEqual(3, pool.Count, r.ToString());
                Assert.AreEqual(3, pool.Select(w => w.skill).Distinct().Count(), r.ToString());
                var bySkill = pool.OrderBy(w => w.skill).ToList();
                Assert.Less(bySkill[0].wage, bySkill[1].wage); Assert.Less(bySkill[1].wage, bySkill[2].wage);
                foreach (var w in pool) { Assert.AreEqual(r, w.Role); Assert.That(w.skill, Is.InRange(1, 5)); Assert.That(w.loyalty, Is.InRange(1, 5)); }
            }
            Assert.AreEqual(30, StaffTuning.Wage(Role.Dealer, 1)); Assert.AreEqual(80, StaffTuning.Wage(Role.Dealer, 5)); Assert.AreEqual(400, StaffTuning.Wage(Role.Singer, 5));
        }

        [Test] public void The_apprentice_comes_once_without_a_table()
        {
            var g = Day(out var s);
            var w = s.All.Single();
            Assert.AreEqual(Role.Dealer, w.Role); Assert.IsTrue(w.apprentice);
            Assert.AreEqual(1, w.skill); Assert.AreEqual(15, w.wage); Assert.AreEqual(5, w.loyalty); Assert.AreEqual(0, w.table);
            s.Fire(w); SecondVenue(g);
            Assert.AreEqual(0, s.All.Count);
        }

        [Test] public void An_old_save_gets_the_apprentice()
        {
            Saves.Dir = Path.Combine(Path.GetTempPath(), "HouseEdgeStaff_" + System.Guid.NewGuid().ToString("N"));
            var g = Game.Open(); g.OnSave = f => Saves.Write(f); g.NewGame(); g.MoveIn(Make.Room(), 1500);
            var s = new Staff(); var h = Game.Open(s); h.Load(Saves.Read(out _));
            Assert.AreEqual(Phase.Day, h.Phase); Assert.IsTrue(s.All.Single().apprentice); Assert.AreEqual(3, s.Pool(Role.Dealer).Count);
            Directory.Delete(Saves.Dir, true);
        }

        [Test] public void Locked_roles_say_why()
        {
            var safe = new Probe(); var g = Day(out var s, safe); g.Set(Stat.Cash, 10000, "Test");
            Assert.IsNull(s.WhyLocked(Role.Dealer));
            Assert.AreEqual("Needs a bar", s.WhyLocked(Role.Bartender)); Assert.IsNull(s.Hire(Role.Bartender, 0));
            Put(g, "bar", 1); Assert.IsNull(s.WhyLocked(Role.Bartender)); Assert.IsNotNull(s.Hire(Role.Bartender, 0)); Assert.AreEqual("You have enough", s.WhyLocked(Role.Bartender));
            Assert.AreEqual("Needs a stage", s.WhyLocked(Role.Singer)); Put(g, "stage", 2); Assert.IsNull(s.WhyLocked(Role.Singer)); s.Hire(Role.Singer, 0); Assert.IsNull(s.WhyLocked(Role.Singer), "piyanist de alınır"); s.Hire(Role.Singer, 0); Assert.AreEqual("You have enough", s.WhyLocked(Role.Singer));
            Assert.AreEqual("Needs a vault", s.WhyLocked(Role.Accountant)); safe.mods = m => m.Add(Staff.SafeRoom, 1, "Room"); Assert.IsNull(s.WhyLocked(Role.Accountant));
            Assert.AreEqual("Opens at venue 2", s.WhyLocked(Role.Doorman)); Assert.AreEqual("Opens at venue 2", s.WhyLocked(Role.Manager));
            SecondVenue(g); Assert.IsNull(s.WhyLocked(Role.Doorman)); Assert.IsNull(s.WhyLocked(Role.Manager));
            foreach (var (role, max) in new[] { (Role.Guard, 4), (Role.Waiter, 6), (Role.Janitor, 4), (Role.Technician, 3), (Role.Doorman, 2), (Role.Manager, 2) })
            {
                for (int i = 0; i < max; i++)
                {
                    if (s.Pool(role).Count == 0) Assert.IsTrue(s.Refresh(role), role.ToString());
                    Assert.IsNotNull(s.Hire(role, 0), role.ToString());
                }
                Assert.AreEqual("You have enough", s.WhyLocked(role)); Assert.IsNull(s.Hire(role, 0));
                Assert.AreEqual(max, s.Count(role));
            }
        }

        [Test] public void Hiring_takes_a_fee_and_does_not_replace_the_candidate()
        {
            var g = Day(out var s); int cash = g.Cash; var taken = s.Pool(Role.Guard)[1]; int fee = s.HireFee(taken);
            var w = s.Hire(Role.Guard, 1);
            Assert.AreSame(taken, w); Assert.AreEqual(cash - fee, g.Cash); Assert.AreEqual(1, w.hired);
            Assert.AreEqual(2, s.Pool(Role.Guard).Count); CollectionAssert.DoesNotContain(s.Pool(Role.Guard), w);
            Assert.AreEqual(2, s.Pool(Role.Guard).Select(x => x.skill).Distinct().Count());
            Assert.IsNull(s.Hire(Role.Guard, 7));
        }

        [Test] public void New_candidates_cost_twenty_dollars()
        {
            var g = Day(out var s); var before = s.Pool(Role.Dealer).Select(w => w.id).ToArray(); int cash = g.Cash;
            Assert.IsTrue(s.Refresh(Role.Dealer)); Assert.AreEqual(cash - 20, g.Cash); CollectionAssert.AreNotEquivalent(before, s.Pool(Role.Dealer).Select(w => w.id).ToArray());
            g.Set(Stat.Cash, 19, "Test"); var now = s.Pool(Role.Dealer).Select(w => w.id).ToArray();
            Assert.IsFalse(s.Refresh(Role.Dealer)); Assert.AreEqual(19, g.Cash); CollectionAssert.AreEqual(now, s.Pool(Role.Dealer).Select(w => w.id).ToArray());
        }

        [Test] public void Candidates_change_every_morning()
        {
            var g = Day(out var s); var before = s.Pool(Role.Dealer).Select(w => w.id).ToArray();
            g.SkipNight(); g.NextDay();
            CollectionAssert.AreNotEquivalent(before, s.Pool(Role.Dealer).Select(w => w.id).ToArray());
        }

        [Test] public void Tables_are_assigned_swapped_removed_and_restored()
        {
            var g = Day(out var s); var table = Put(g, "blackjack", 5); Put(g, "hilo", 6);
            var a = s.All[0]; var b = s.Hire(Role.Dealer, 0);
            s.Assign(a, 5); Assert.AreSame(a, s.DealerOf(5));
            s.Assign(b, 5); Assert.AreSame(b, s.DealerOf(5)); Assert.AreEqual(0, a.table);
            s.Assign(b, 6); Assert.IsNull(s.DealerOf(5)); Assert.AreSame(b, s.DealerOf(6));
            s.Assign(b, 5); g.Venue.hall.items.Remove(table); Assert.AreEqual(5, b.table);
            g.Venue.hall.items.Add(table); Assert.AreSame(b, s.DealerOf(5));
            s.Assign(b, 0); Assert.IsNull(s.DealerOf(5));
            var guard = s.Hire(Role.Guard, 0); s.Assign(guard, 5); Assert.IsNull(s.DealerOf(5));
        }

        [Test] public void A_table_without_a_dealer_is_closed()
        {
            var g = Day(out var s);
            var slot = Put(g, "slot", 1); Assert.IsFalse(Staff.NeedsDealer(slot));
            foreach (var type in new[] { "roulette", "blackjack", "hilo", "barbut" }) Assert.IsTrue(Staff.NeedsDealer(Catalog.Get(type).NewData()), type);
            Assert.IsFalse(Staff.NeedsDealer(Catalog.Get("fortune").NewData()), "çarkın başında kimse durmaz");
            var table = Put(g, "blackjack", 2);
            Assert.AreEqual("No dealer", g.OutOfUse(table)); Assert.IsNull(g.OutOfUse(slot));
            Assert.IsNull(s.WhyClosed(), "slot açık, gece açılır");
            g.Venue.hall.items.Remove(slot);
            Assert.AreEqual("Assign a dealer to a table", s.WhyClosed()); Assert.IsFalse(g.OpenNight());
            s.Assign(s.All[0], 2); Assert.IsNull(g.OutOfUse(table)); Assert.IsNull(s.WhyClosed());
        }

        [Test] public void The_night_uses_our_dealers_and_bartender()
        {
            var g = Day(out var s, new NightShift()); g.Core.seed = 3;
            Put(g, "hilo", 1); Put(g, "barbut", 2); Put(g, "bar", 3);
            var pro = s.Hire(Role.Dealer, 0); s.AddSkill(pro, 5); s.Assign(pro, 2);
            Assert.AreEqual("No bartender", g.OutOfUse(g.Venue.hall.items[2])); Assert.IsFalse(g.Find<NightShift>().Plan().bar);
            s.Hire(Role.Bartender, 0); Assert.IsTrue(g.Find<NightShift>().Plan().bar);
            Make.PlayNight(g);
            var tables = g.Find<NightShift>().Sim.Plan.tables;
            Assert.AreEqual(0, tables.Single(t => t.id == 1).hands, "krupiyesiz masa"); Assert.Greater(tables.Single(t => t.id == 2).hands, 0);
            Assert.AreEqual(5, tables.Single(t => t.id == 2).skill);
        }

        [Test] public void Firing_the_dealer_at_night_closes_the_table()
        {
            var g = Day(out var s, new NightShift()); g.Core.seed = 3; Put(g, "hilo", 1); s.Assign(s.All[0], 1); g.OpenNight();
            void Run(float seconds) { for (float t = 0; t < seconds; t += .05f) g.Tick(.05f); }
            Run(20); var table = g.Find<NightShift>().Sim.Plan.tables[0]; Assert.Greater(table.hands, 0);
            s.Fire(s.All[0]); Run(1.5f); int hands = table.hands;
            Run(10); Assert.IsFalse(table.open); Assert.AreEqual(hands, table.hands);
        }

        [Test] public void Firing_the_only_dealer_does_not_lock_a_broke_player()
        {
            var g = Day(out var s); Put(g, "blackjack", 2); s.Fire(s.All[0]); g.Set(Stat.Cash, 0, "Test");
            Assert.IsNotNull(g.WhyClosed());
            s.Assign(s.Hire(Role.Dealer, 0), 2);
            Assert.IsTrue(g.OpenNight());
        }

        [Test] public void Staff_stay_behind_when_the_venue_changes()
        {
            var g = Day(out var s); Put(g, "blackjack", 2); s.Assign(s.All[0], 2); s.Hire(Role.Guard, 0);
            var before = s.Pool(Role.Dealer).Select(w => w.id).ToArray();
            SecondVenue(g);
            Assert.AreEqual(0, s.All.Count, "kimse gelmez, ikinci çırak da yok");
            CollectionAssert.AreNotEquivalent(before, s.Pool(Role.Dealer).Select(w => w.id).ToArray());
            Put(g, "blackjack", 2); g.Set(Stat.Cash, 0, "Test"); Assert.IsNotNull(g.WhyClosed());
            s.Assign(s.Hire(Role.Dealer, 0), 2);
            Assert.IsTrue(g.OpenNight());
        }

        [Test] public void Staff_change_the_shared_values()
        {
            var g = Day(out var s); SecondVenue(g); Put(g, "bar", 1); var safe = 0f;
            Assert.AreEqual(1, g.Value(Mod.DrinkIncome));
            var waiter = s.Hire(Role.Waiter, 0); var tender = s.Hire(Role.Bartender, 0);
            Assert.AreEqual(1 + .04f * waiter.skill * Staff.Pace(waiter) + .1f * tender.skill * Staff.Pace(tender), g.Value(Mod.DrinkIncome), 1e-4f); // toplanır (#786)
            var cleaner = s.Hire(Role.Janitor, 0); Assert.AreEqual((2 + cleaner.skill) * Staff.Pace(cleaner), g.Value(Mod.Comfort), 1e-4f);
            var guard = s.Hire(Role.Guard, 0); var door = s.Hire(Role.Doorman, 0); Assert.AreEqual((5 + guard.skill) * Staff.Pace(guard) + (3 + door.skill) * Staff.Pace(door), g.Value(Mod.Security), 1e-4f + safe);
            var acc = StaffTestExtensions.ForceAccountant(s); Assert.AreEqual(1 - .03f * acc.skill * Staff.Pace(acc), g.Value(Mod.Costs), 1e-4f);
            Assert.AreEqual("Cleaner", g.Explain(Mod.Comfort).Single().why);
        }

        // ---------- işe alma ekranının yazdıkları (#412) ----------
        [Test] public void Every_role_says_what_it_does()
        {
            foreach (var r in Hireable)
            {
                string about = StaffTuning.About(r), gain = StaffTuning.Gain(r);
                StringAssert.StartsWith(StaffTuning.Title(r) + ": ", about); StringAssert.EndsWith(".", about);
                if (r is Role.Guard or Role.Janitor or Role.Doorman or Role.Manager) StringAssert.Contains("per skill point", gain);
                else StringAssert.StartsWith("Each skill point: ", gain);
                StringAssert.IsMatch(@"[+-]?\d+", gain);
                string brief = StaffTuning.GainShort(r); // ekranda yazan: kısa, sayısız (#910)
                StringAssert.StartsWith("Better ", brief); StringAssert.IsMatch(@"^\D+$", brief); Assert.LessOrEqual(brief.Length, 46); Assert.IsFalse(LangCheck.IsTurkish(brief));
                Assert.IsFalse(LangCheck.IsTurkish(about) || LangCheck.IsTurkish(gain), r.ToString());
                for (int skill = 1; skill <= StaffTuning.MaxLevel; skill++)
                    Assert.AreEqual(r == Role.Manager || r == Role.Dealer && skill > 3, StaffTuning.CardNote(r, skill) != null, $"{r} {skill}");
            }
            Assert.AreEqual(Hireable.Length, Hireable.Select(StaffTuning.About).Distinct().Count());
        }

        [Test] public void The_written_gain_is_what_a_skill_point_really_adds()
        {
            var g = Day(out var s, new Wear()); SecondVenue(g); Put(g, "bar", 1); Put(g, "stage", 2); Put(g, "mic", 3); // mikrofon platformun üstünde: şarkıcı çıkabilir
            void Same(Role r, Mod mod, string text, float unit)
            {
                var w = s.ForceHire(r); w.loyalty = 3; s.AddSkill(w, -10); float one = g.Value(mod); s.AddSkill(w, 1); float two = g.Value(mod);
                StringAssert.Contains(string.Format(text, Mathf.RoundToInt(Mathf.Abs(two - one) * unit)), StaffTuning.Gain(r));
                Assert.AreEqual(text.Contains("+"), two > one, r.ToString());
                s.Fire(w);
            }
            Same(Role.Waiter, Mod.DrinkIncome, "Drink income +{0}%", 100); Same(Role.Bartender, Mod.DrinkIncome, "Drink income +{0}%", 100);
            Same(Role.Janitor, Mod.Comfort, "+{0} per skill point", 1);
            Same(Role.Guard, Mod.Security, "+{0} per skill point", 1); Same(Role.Doorman, Mod.Security, "+{0} per skill point", 1);
            Same(Role.Accountant, Mod.Costs, "electricity -{0}%", 100); Same(Role.Technician, Mod.Breakdown, "Breakdowns -{0}%", 100);
            Same(Role.Singer, Mod.Appeal, "Appeal +{0}", 1); Same(Role.Singer, Mod.Demand, "guests +{0}%", 100);
        }

        // ---------- masaya oturma (#412) ----------
        [Test] public void New_dealers_sit_at_the_empty_tables()
        {
            var g = Day(out var s); Put(g, "slot", 1); Put(g, "blackjack", 2); Put(g, "hilo", 3); int told = 0; s.Changed += () => told++;
            var a = s.Hire(Role.Dealer, 0); Assert.AreEqual(1, told, "tek haber");
            var b = s.Hire(Role.Dealer, 0); var c = s.Hire(Role.Dealer, 0); var guard = s.Hire(Role.Guard, 0);
            Assert.AreEqual((2, 3, 0, 0), (a.table, b.table, c.table, guard.table)); Assert.AreEqual(0, s.EmptyTables().Count);
            Assert.AreEqual(0, s.All[0].table, "çırağın yerini oyuncu seçer: ilk gecenin yönlendirmesi bunu öğretir");
            s.Assign(c, 2); Assert.AreSame(c, s.DealerOf(2)); Assert.AreEqual(0, a.table, "elle değiştirme durur");
            s.Fire(b); Assert.AreEqual(0, s.ForceHire(Role.Dealer).table);
        }

        [Test] public void Filling_the_tables_seats_the_best_free_dealers_and_moves_nobody()
        {
            var g = Day(out var s); var pupil = s.All[0]; Assert.AreEqual(0, s.FillTables(), "masa yok");
            var low = s.ForceHire(Role.Dealer); var high = s.ForceHire(Role.Dealer); var busy = s.ForceHire(Role.Dealer); var sold = s.ForceHire(Role.Dealer);
            foreach (var (w, skill) in new[] { (low, 2), (high, 5), (busy, 1), (sold, 4) }) { s.AddSkill(w, -10); s.AddSkill(w, skill - 1); }
            Put(g, "hilo", 4); Put(g, "blackjack", 5); Put(g, "barbut", 6); Put(g, "slot", 7);
            s.Assign(busy, 5); s.Assign(sold, 99); // masası satılmış
            Assert.AreEqual(2, s.FillTables());
            Assert.AreEqual((4, 5, 6), (high.table, busy.table, sold.table)); Assert.AreEqual((0, 0), (low.table, pupil.table));
            Assert.AreEqual(0, s.FillTables(), "boş masa kalmadı"); Assert.IsTrue(g.OpenNight());
        }

        [Test] public void Skill_and_loyalty_stay_between_one_and_five()
        {
            Day(out var s); var w = s.Hire(Role.Guard, 0);
            s.AddLoyalty(w, 10); Assert.AreEqual(5, w.loyalty); s.AddLoyalty(w, -10); Assert.AreEqual(1, w.loyalty);
            s.AddSkill(w, 10); Assert.AreEqual(5, w.skill); Assert.AreEqual(90, w.wage); s.AddSkill(w, -10); Assert.AreEqual(1, w.skill); Assert.AreEqual(40, w.wage);
            s.AddSkill(s.All[0], 2); Assert.AreEqual(StaffTuning.Wage(Role.Dealer, 3), s.All[0].wage, "çırak geliştikçe maaşı diğerleriyle eşitlenir");
            Assert.AreEqual(StaffTuning.Wage(Role.Dealer, 3) + 40, s.Wages);
        }

        [Test] public void An_unpaid_night_costs_loyalty_and_sometimes_a_person()
        {
            int left = 0, stayed = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var g = Day(out var s); g.Core.seed = seed;
                var sour = s.Hire(Role.Guard, 0); sour.loyalty = 2; s.All[0].loyalty = 5;
                var gone = s.Unpaid();
                Assert.AreEqual(4, s.All[0].loyalty);
                if (gone == null) { stayed++; Assert.AreEqual(2, s.All.Count); Assert.AreEqual(1, sour.loyalty); }
                else { left++; Assert.AreSame(sour, gone); Assert.AreEqual(1, s.All.Count); }
            }
            Assert.Greater(left, 5); Assert.Greater(stayed, 5);
            Day(out var t); t.All[0].loyalty = 5; Assert.IsNull(t.Unpaid()); Assert.AreEqual(1, t.All.Count);
        }

        [Test] public void People_tables_candidates_and_faces_survive_a_save()
        {
            Saves.Dir = Path.Combine(Path.GetTempPath(), "HouseEdgeStaff_" + System.Guid.NewGuid().ToString("N"));
            var s = new Staff(); var g = Game.Open(s); g.OnSave = f => Saves.Write(f); g.NewGame(); g.MoveIn(Make.Room(), 1500);
            Put(g, "blackjack", 2); var w = s.Hire(Role.Dealer, 2); s.Assign(w, 2); s.Hire(Role.Waiter, 0); g.Save();
            var people = s.All.Select(x => JsonUtility.ToJson(x)).ToArray(); var pool = s.Pool(Role.Dealer).Select(x => JsonUtility.ToJson(x)).ToArray();
            var t = new Staff(); var h = Game.Open(t); h.Load(Saves.Read(out _));
            CollectionAssert.AreEqual(people, t.All.Select(x => JsonUtility.ToJson(x)).ToArray());
            CollectionAssert.AreEqual(pool, t.Pool(Role.Dealer).Select(x => JsonUtility.ToJson(x)).ToArray());
            Assert.AreEqual(w.id, t.DealerOf(2).id); Assert.AreEqual(w.MakeLook().Key, t.DealerOf(2).MakeLook().Key);
            Directory.Delete(Saves.Dir, true);
        }

        [Test] public void Making_a_look_does_not_disturb_random()
        {
            Day(out var s); var w = s.All[0];
            Random.InitState(3); float expected = Random.value;
            Random.InitState(3); var look = w.MakeLook();
            Assert.AreEqual(expected, Random.value);
            Assert.AreEqual(look.Key, w.MakeLook().Key); Assert.AreEqual(Role.Dealer, look.role);
        }

        [Test] public void Names_are_never_repeated()
        {
            Assert.GreaterOrEqual(StaffTuning.Names.Distinct().Count(), 24);
            var g = Day(out var s); g.Set(Stat.Cash, 50000, "Test");
            for (int i = 0; i < 60; i++)
            {
                if (s.Pool(Role.Dealer).Count == 0) s.Refresh(Role.Dealer);
                s.Hire(Role.Dealer, 0);
            }
            foreach (var r in Hireable) s.Pool(r);
            for (int i = 0; i < 10; i++) s.Refresh(Hireable[i]);
            var names = s.All.Select(w => w.name).Concat(Hireable.SelectMany(r => s.Pool(r)).Select(w => w.name)).ToList();
            CollectionAssert.AllItemsAreUnique(names);
        }

        [Test] public void Name_pools_match_character_gender_and_age()
        {
            Assert.AreEqual(StaffTuning.Names.Length, StaffTuning.Names.Distinct().Count(), "tekrar eden ad olmamalı");
            foreach (Gender g in System.Enum.GetValues(typeof(Gender)))
                foreach (AgeGroup a in System.Enum.GetValues(typeof(AgeGroup)))
                    Assert.GreaterOrEqual(StaffTuning.NamesFor(g, a).Length, 16, $"{g}/{a}");

            var cast = PersonCast.Everyone.Where(x => !x.StartsWith("who_", System.StringComparison.Ordinal)).ToList();
            Assert.GreaterOrEqual(cast.Count, 100);

            foreach (bool off in new[] { false, true })
            {
                PersonCast.Off = off;
                try
                {
                    var game = Day(out var s);
                    game.Set(Stat.Cash, 50000, "Test");
                    foreach (var r in Hireable)
                    {
                        foreach (var w in s.Pool(r))
                        {
                            var expected = PersonCast.ProfileOf(w.MakeLook());
                            Assert.IsTrue(StaffTuning.TryProfileOf(w.name, out var ng, out var na), $"{w.name} havuzda olmalı");
                            Assert.AreEqual(expected, (ng, na), $"off={off} role={r} name={w.name}");
                        }
                    }
                    // Bir havuz tükense bile cinsiyet korunur
                    for (int i = 0; i < 40; i++)
                    {
                        var w = s.ForceHire(Role.Dealer);
                        var expected = PersonCast.ProfileOf(w.MakeLook());
                        string baseName = w.name.Split(' ')[0];
                        Assert.IsTrue(StaffTuning.TryProfileOf(baseName, out var ng, out _), baseName);
                        Assert.AreEqual(expected.gender, ng, $"cinsiyet korunmalı: {w.name}");
                    }
                }
                finally { PersonCast.Off = false; Game.Close(); }
            }
        }
    }

    /// Büyük kazananın bahşişi (#931): krupiyelere bölünür, sadakat bir artar, kasaya girmez.
    public class TokeTests
    {
        [TearDown] public void Down() => Game.Close();

        [Test] public void The_toke_is_split_between_the_dealers_who_worked()
        {
            NightShift shift; Staff staff;
            var g = Make.Map(shift = new NightShift(), staff = new Staff());
            g.MoveIn(Make.Room(), 0); g.Core.night = 2; g.Set(Stat.Cash, 9000, "test");
            for (int i = 0; i < 2; i++) { var d = Catalog.Get("hilo").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); }
            foreach (var d in g.Venue.hall.items.Where(x => x.type == "hilo").ToList()) staff.Data.workers.Add(new Worker { id = 900 + d.id, name = "D" + d.id, role = "Dealer", skill = 3, loyalty = 3, table = d.id });
            var idle = new Worker { id = 990, name = "Idle", role = "Dealer", skill = 3, loyalty = 3 }; staff.Data.workers.Add(idle);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            shift.Sim.Plan.bar = true;
            while (shift.Sim.Plan.tables.Any(t => t.hands == 0) || shift.Sim.Inside.Count == 0) g.Tick(.1f);
            var who = shift.Sim.Inside[0]; who.wallet = 2000; float cash = g.Get(Stat.Cash);
            Assert.IsTrue(shift.Sim.BuyRound(who, 1000)); Assert.IsFalse(shift.Sim.BuyRound(who, 1000), "gecede bir kez");
            Assert.AreEqual(100, shift.Sim.Toke); float drinks = g.Get(Stat.Cash) - cash; Assert.Greater(drinks, 0); Assert.AreEqual(2000 - 100 - drinks, who.wallet, "bahşiş kasaya girmez");
            g.SkipNight();
            CollectionAssert.Contains(g.Report.good, "Toke split: $50 each");
            Assert.AreEqual((4, 3), (staff.Data.workers.First(w => w.table != 0 && w.Role == Role.Dealer).loyalty, idle.loyalty));
        }
    }

    static class StaffTestExtensions
    {
        /// Muhasebeci kasa odası ister; test için odayı açıp işe alır.
        public static Worker ForceAccountant(Staff s) => s.ForceHire(Role.Accountant);
    }
}
