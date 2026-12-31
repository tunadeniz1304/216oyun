using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Personel olaylarında gerçek seçim (#645): 3.1'in zammı ve bonusu, 3.2'nin kartsız hırsızlığı, Hasan Amca'nın bir kerelik güveni.
    public class StaffChoicesTests
    {
        World oldWorld; Crowd oldCrowd;
        Game g; Events events; Staff staff; StaffTrouble trouble; HasanMemory memory;

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; World.I = oldWorld; Crowd.I = oldCrowd; }

        GameSystem[] Systems(params GameEvent[] cards)
        {
            (events, staff, trouble, memory) = (new Events(cards.Length > 0 ? cards : new GameEvent[] { new RaiseEvent(), new HasanEvent() }), new Staff(), new StaffTrouble(), new HasanMemory());
            return new GameSystem[] { staff, events, trouble, memory };
        }

        void Open(params GameEvent[] cards)
        {
            g = Make.Map(Systems(cards));
            g.Core.seed = 1234;
            g.MoveIn(Make.Room(), 0);
            g.Set(Stat.Cash, 50000, "test");
            g.Set(Stat.Trust, 40, "test");
            staff.Fire(staff.All[0]); // hediye çırak
        }

        string Label(string key) => events.Card.choices.Single(c => c.key == key).note;
        void Pick(string key) { events.Pick(key); Assert.IsNotNull(events.Card.result, key + " seçilemedi"); }

        // ---------- 3.1 ----------
        Worker Asks(int loyalty = 2)
        {
            Open();
            var who = staff.ForceHire(Role.Guard);
            who.loyalty = loyalty;
            g.Venue.hall.items.Add(new ItemData { id = 9, type = "slot" });
            Assert.IsTrue(events.Open("3.1"));
            return who;
        }

        [Test] public void Both_buttons_say_what_they_do()
        {
            var who = Asks();
            Assert.AreEqual(1, events.Card.choices.Single(c => c.key == "accept").effects.Single().amount);
            Assert.AreEqual($"+{Lang.Money(RaiseEvent.RaiseOf(who.wage))} a night, no new request for 10 nights", Label("accept"));
            Assert.AreEqual("No new request for 6 nights", Label("bonus"));
        }

        [TestCase("accept", 1, 10)] [TestCase("bonus", 0, 6)] [TestCase("refuse", -1, 4)]
        public void Each_answer_keeps_its_word(string key, int loyalty, int quiet)
        {
            var who = Asks();
            int cash = g.Cash, wage = who.wage;
            Pick(key);
            Assert.AreEqual(2 + loyalty, who.loyalty);
            Assert.AreEqual(cash - (key == "bonus" ? wage * RaiseEvent.BonusNights : 0), g.Cash);
            Assert.AreEqual(wage + (key == "accept" ? RaiseEvent.RaiseOf(wage) : 0), who.wage);
            if (key != "refuse") StringAssert.EndsWith($"No new request for {quiet} nights.", events.Card.result);
            events.Continue();
            for (int night = 0; night < quiet; night++)
            {
                Assert.IsFalse(events.Rested("3.1", 4), "gece +" + night);
                g.SkipNight(); g.NextDay();
            }
            Assert.IsTrue(events.Rested("3.1", 4));
        }

        [Test] public void The_longer_rest_ends_with_the_next_request()
        {
            Asks();
            Pick("accept"); events.Continue();
            Assert.IsTrue(events.Open("3.1"));
            StringAssert.Contains("no new request for 14 nights", Label("accept"));
            StringAssert.Contains("No new request for 10 nights", Label("bonus"));
            Pick("refuse");
            Assert.AreEqual(0, events.Data.seen.Single(s => s.id == "3.1").rest);
        }

        [Test] public void A_raise_shows_the_nominal_change_even_at_the_cap()
        {
            Asks(StaffTuning.MaxLevel);
            Assert.AreEqual(1, events.Card.choices.Single(c => c.key == "accept").effects.Single().amount);
            StringAssert.DoesNotContain("loyalty", Label("bonus"));
        }

        /// Bu kadar gecede ne ödenir? Çalışan izin verilen ilk gece yeniden ister, hep aynı cevap verilir.
        static int Paid(int wage, bool raise, int nights)
        {
            int paid = 0, extra = 0, next = 0, times = 0;
            for (int night = 0; night < nights; night++)
            {
                if (night == next)
                {
                    next += 4 * ++times + (raise ? RaiseEvent.RaiseRest : RaiseEvent.BonusRest);
                    if (raise) extra += RaiseEvent.RaiseOf(wage + extra);
                    else paid += wage * RaiseEvent.BonusNights;
                }
                paid += extra;
            }
            return paid;
        }

        /// Çırak, garson, orta ve usta krupiye, kumarhanenin ustası: kısa sürede zam, uzun sürede bonus ucuzdur.
        [Test] public void Neither_is_always_cheaper([Values(15, 20, 30, 55, 80, 320)] int wage)
        {
            Assert.Less(Paid(wage, true, 5), Paid(wage, false, 5), "beş gece");
            Assert.Greater(Paid(wage, true, 30), Paid(wage, false, 30), "otuz gece");
        }

        // ---------- 3.2 ----------
        Worker Thief(int table, string type)
        {
            var d = Catalog.Get(type).NewData();
            d.id = table;
            g.Venue.hall.items.Add(d);
            var w = staff.ForceHire(Role.Dealer);
            staff.Assign(w, table);
            w.loyalty = 1;
            w.hired = -5;
            return w;
        }

        float Taken(string why) => -g.Report.lines.Where(l => l.stat == Stat.Cash && l.why == why).Sum(l => l.amount);

        /// 3.2 bu gece sorulmuş sayılır, kart gelemez.
        void JustAsked() { events.Data.seen.Clear(); events.Data.seen.Add(new Events.Seen { id = "3.2", times = 1, night = g.Night }); }

        [Test] public void Money_taken_without_the_card_names_the_thief_and_the_table()
        {
            Open(new TillEvent());
            var w = Thief(1, "blackjack");
            for (int night = 0; night < 20; night++)
            {
                JustAsked();
                Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                while (g.Phase is Phase.Night or Phase.Closing) { g.Tick(1); Assert.IsNull(events.Card); }
                string why = $"Missing cash: {w.name} (Blackjack)";
                if (Taken(why) > 0)
                {
                    Assert.AreEqual(0, Taken("Missing cash"));
                    Assert.AreEqual(-(int)Taken(why), new ReportSheet(g.Report).events.Single(x => x.name == why).amount);
                    return;
                }
                g.NextDay();
            }
            Assert.Fail("20 gecede hırsızlık olmadı");
        }

        /// Biri kartını beklerken öteki de çalar: kartı olmayanın adı rapora yazılır.
        [Test] public void A_second_thief_behind_the_first_card_is_named()
        {
            Open(new TillEvent(), new BrawlCard());
            var all = new[] { Thief(1, "blackjack"), Thief(2, "roulette") };
            for (int night = 0; night < 60; night++)
            {
                events.Data.seen.Clear();
                Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                events.Open("1.3"); // öndeki kart 3.2'yi sırada bekletir
                for (int i = 0; i < 700 && g.Phase == Phase.Night; i++) g.Tick(.1f);
                var named = g.Core.today.lines.Where(l => l.why.StartsWith("Missing cash: ")).ToArray();
                if (named.Length > 0)
                {
                    Assert.AreEqual(1, named.Length);
                    Assert.IsTrue(all.Any(w => named[0].why.Contains(w.name)));
                    return;
                }
                while (g.Phase is Phase.Night or Phase.Closing) g.Tick(1);
                g.NextDay();
            }
            Assert.Fail("iki hırsız aynı geceye denk gelmedi");
        }

        // ---------- 6.1 ----------
        Worker Hasan => staff.All.FirstOrDefault(w => w.who == Worker.Hasan);

        /// 6.1'de iş verir, güvendeki farkı döner.
        float Hire()
        {
            Assert.IsNull(events.Try("6.1"));
            bool promised = events.Card.choices.Single(c => c.key == "job").note.Contains("Customer trust +");
            Pick("job"); events.Continue();
            Assert.IsNotNull(Hasan);
            g.SkipNight(); // güven ilk gecesinin sonunda gelir (#688)
            float got = g.Report.lines.Where(l => l.stat == Stat.Trust && l.why == "Hasan Amca works here").Sum(l => l.amount);
            Assert.AreEqual(promised ? HasanTuning.JobTrust : 0, got);
            g.NextDay();
            return got;
        }

        void Reload(System.Func<string, string> change = null)
        {
            var file = g.ToSave();
            var mine = file.systems.Single(s => s.id == "HasanMemory");
            if (change != null) mine.json = change(mine.json);
            Game.Close();
            g = Game.Open(Systems());
            g.Load(file);
        }

        static string WithoutField(string json)
        {
            string old = Regex.Replace(json, ",\"worked\":(true|false)", "");
            Assert.AreNotEqual(json, old, "alan kayıtta yok");
            return old;
        }

        [TestCase(false)] [TestCase(true)] public void Only_the_first_job_brings_trust(bool reload)
        {
            Open();
            Assert.AreEqual(HasanTuning.JobTrust, Hire());
            for (int i = 0; i < 3; i++)
            {
                staff.AddSkill(Hasan, 1); staff.Raise(Hasan, 7);
                var (skill, wage, loyalty) = (Hasan.skill, Hasan.wage, Hasan.loyalty);
                staff.Fire(Hasan);
                if (reload) Reload();
                Assert.AreEqual(0, Hire(), "yeniden işe alınış " + i);
                Assert.AreEqual((skill, wage, loyalty), (Hasan.skill, Hasan.wage, Hasan.loyalty), "#593 hafızası");
            }
        }

        [Test] public void Playing_first_does_not_cost_him_the_first_job()
        {
            Open();
            Assert.IsNull(events.Try("6.1")); Pick("play"); events.Continue();
            Reload();
            Assert.AreEqual(HasanTuning.JobTrust, Hire());
        }

        [TestCase(true)] [TestCase(false)] public void An_old_save_knows_he_was_hired(bool fired)
        {
            Open(); Hire();
            if (fired) staff.Fire(Hasan);
            Reload(WithoutField);
            if (!fired) staff.Fire(Hasan);
            Assert.AreEqual(0, Hire());
        }

        /// Eski kayıtta işten çıkıp sonra oynamış, nedeni de yazmıyor: personelin hafızası yeter.
        [Test] public void An_old_save_reads_it_from_the_staff_memory()
        {
            Open(); Hire(); staff.Fire(Hasan);
            Reload(json => Regex.Replace(WithoutField(json).Replace("\"last\":\"job\"", "\"last\":\"play\""), "\"work\":\"[a-z]*\"", "\"work\":\"\""));
            Assert.AreEqual(("play", ""), (memory.Data.last, memory.Data.work));
            Assert.AreEqual(0, Hire());
        }

        [Test] public void An_old_save_where_he_never_worked_still_gets_the_trust()
        {
            Open();
            Assert.IsNull(events.Try("6.1")); Pick("refuse"); events.Continue();
            Reload(WithoutField);
            Assert.AreEqual(HasanTuning.JobTrust, Hire());
        }

        // ---------- işe alımda yüzler (#1143) ----------
        static string Face(Worker w) => PersonCast.Of(w.MakeLook());

        [Test] public void Candidates_in_a_list_never_share_a_face([Values(Role.Dealer, Role.Guard, Role.Waiter, Role.Janitor, Role.Technician, Role.Accountant)] Role role)
        {
            Open(); int changed = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                staff.Data.pools.Clear(); g.Core.seed = seed;
                var list = staff.Pool(role).ToList(); var names = staff.All.Select(w => w.name).ToList(); var skills = new System.Collections.Generic.List<int>();
                Assert.AreEqual(StaffTuning.Candidates, list.Count);
                CollectionAssert.AllItemsAreUnique(list.Select(Face), $"tohum {seed}");
                foreach (var w in list)
                {
                    // yüz değişse de yetenek, sadakat, maaş ve ad eski zardan gelir
                    var left = Enumerable.Range(1, StaffTuning.MaxLevel).Except(skills).ToList(); Assert.AreEqual(left[g.Dice("skill" + w.id).Next(left.Count)], w.skill); skills.Add(w.skill);
                    var dice = g.Dice("hire" + w.id); Assert.AreEqual(dice.Next(StaffTuning.HireLoyaltyMin, StaffTuning.HireLoyaltyMax + 1), w.loyalty);
                    if (dice.Next() != w.look) changed++;
                    var free = StaffTuning.NamesFor(w.MakeLook()).Except(names).ToList(); Assert.AreEqual(free[dice.Next(free.Count)], w.name); names.Add(w.name);
                    Assert.AreEqual(StaffTuning.Wage(role, w.skill, g.Venue.tier), w.wage);
                }
            }
            Assert.That(changed, Is.InRange(1, 599), "yalnız çakışan yüz değişir");
        }

        [Test] public void A_new_candidate_does_not_look_like_the_team()
        {
            Open(); var team = Enumerable.Range(0, 5).Select(_ => staff.ForceHire(Role.Dealer)).ToList();
            CollectionAssert.AllItemsAreUnique(team.Concat(staff.Pool(Role.Dealer)).Select(Face));
            var faces = team.Select(Face).ToList(); var file = UnityEngine.JsonUtility.FromJson<SaveFile>(UnityEngine.JsonUtility.ToJson(g.ToSave()));
            g = Make.Map(Systems()); g.Load(file); CollectionAssert.AreEqual(faces, staff.All.Select(Face), "kayıttaki yüz değişti");
        }

        /// Üç kişilik kadroda biri işteyken bile liste kendi içinde tekrar etmez, oyun da beklemez.
        [Test] public void A_small_cast_still_fills_the_list()
        {
            Open(); staff.ForceHire(Role.Accountant);
            CollectionAssert.AllItemsAreUnique(staff.Pool(Role.Accountant).Select(Face));
        }
    }
}
