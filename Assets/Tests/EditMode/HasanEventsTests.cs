using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// 6.1 Hasan Amca: oynar, evine döner ya da işe girer.
    public class HasanEventsTests
    {
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd;
        Game g; Events events; Staff staff; HasanMemory memory;

        [SetUp] public void Up()
        {
            oldWorld = World.I; oldCrowd = Crowd.I;
            World.I = null; Crowd.I = null;
        }

        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd;
        }

        void Open(int tier = 1, bool scene = false)
        {
            if (scene)
            {
                world = World.I = new GameObject("TestWorld").AddComponent<World>();
                crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            }
            events = new Events(new HasanEvent());
            staff = new Staff();
            memory = new HasanMemory();
            g = Make.Map(staff, events, memory);
            g.Core.seed = 1234;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, 1000, "test");
            g.Set(Stat.Trust, 50, "test");
            g.Venue.hall.items.Add(new ItemData { id = 1, type = "slot" }); // gece açılabilsin
            if (!scene) return;
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
            world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
        }

        void Come(string key)
        {
            Assert.IsNull(events.Try("6.1"));
            events.Pick(key);
            events.Continue();
        }

        Worker Hasan => staff.All.FirstOrDefault(w => w.who == Worker.Hasan);

        // ---------- kart ----------
        [Test] public void Hasan_comes_on_the_second_night()
        {
            Open();
            g.SkipNight(); g.NextDay();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 200 && events.Card == null; i++) g.Tick(.1f);
            Assert.AreEqual("6.1", events.Card?.what.Id);
        }

        [TestCase(1, 60)] [TestCase(2, 290)] [TestCase(3, 1300)]
        public void Letting_him_play_pays_and_costs_trust(int tier, int money)
        {
            Open(tier);
            Come("play");
            Assert.AreEqual(1000 + money, g.Cash);
            Assert.AreEqual(46, g.Get(Stat.Trust));
            var lines = g.Core.today.lines;
            Assert.IsTrue(lines.Any(l => l.stat == Stat.Cash && l.why == "Hasan Amca"));
            Assert.IsTrue(lines.Any(l => l.stat == Stat.Trust && l.why == "Hasan Amca lost it all"));
        }

        [Test] public void Each_time_he_has_less_and_it_hurts_more()
        {
            Open();
            var money = new[] { 60, 36, 22, 13, 10, 10 };
            var trust = new[] { 4, 6, 8, 10, 10, 10 };
            for (int i = 0; i < money.Length; i++)
            {
                g.Set(Stat.Trust, 90, "test");
                int cash = g.Cash;
                Come("play");
                Assert.AreEqual(money[i], g.Cash - cash, "kez " + i);
                Assert.AreEqual(90 - trust[i], g.Get(Stat.Trust), "kez " + i);
            }
        }

        [Test] public void Turning_him_away_helps_him_recover()
        {
            Open();
            Come("play");
            Come("play");
            float trust = g.Get(Stat.Trust);
            int cash = g.Cash;
            Come("refuse");
            Assert.AreEqual(trust + 2, g.Get(Stat.Trust));
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(1, memory.Data.plays);
            Come("refuse");
            Come("refuse");
            Assert.AreEqual(0, memory.Data.plays);
        }

        [Test] public void He_comes_back_sooner_after_playing_than_after_a_refusal()
        {
            Open();
            var card = events.Find("6.1");
            Assert.AreEqual(4, card.Cooldown);
            Come("play");
            Assert.AreEqual(2, card.Cooldown);
            Come("refuse");
            Assert.AreEqual(7, card.Cooldown);
        }

        // ---------- iş ----------
        [Test] public void The_job_puts_him_on_the_staff_list()
        {
            Open();
            Come("job");
            var w = Hasan;
            Assert.AreEqual("Hasan Amca", w.name);
            Assert.AreEqual(Role.Waiter, w.Role);
            Assert.AreEqual(2, w.skill);
            Assert.AreEqual(5, w.loyalty);
            Assert.AreEqual(StaffTuning.Wage(Role.Waiter, 2), w.wage);
            Assert.AreEqual(50, g.Get(Stat.Trust), "güven ilk gecesinin sonunda gelir (#688)");
            Assert.AreEqual(1000, g.Cash);
        }

        [Test] public void Once_hired_he_does_not_come_as_a_guest()
        {
            Open();
            Come("job");
            Assert.IsFalse(events.Find("6.1").CanHappen());
            Assert.AreEqual("This cannot happen now", events.Try("6.1"));
        }

        [Test] public void Fired_he_may_come_again()
        {
            Open();
            Come("job");
            staff.Fire(Hasan);
            Assert.IsNull(events.Try("6.1"));
        }

        [Test] public void Left_in_the_old_venue_he_works_there_and_comes_again_only_when_he_is_free()
        {
            Open();
            Come("play");
            Come("job");
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            Assert.IsNull(Hasan);
            Assert.AreEqual(1, memory.Data.plays, "aynı insan");
            Assert.IsNotNull(events.Try("6.1"), "eski mekânda çalışıyor, müşteri olarak gelmez");
            g.Core.past[0].people.Clear();
            Assert.IsNull(events.Try("6.1"));
        }

        [Test] public void A_full_team_closes_the_job()
        {
            Open();
            for (int i = 0; i < StaffTuning.Max(Role.Waiter); i++) staff.ForceHire(Role.Waiter);
            events.Try("6.1");
            Assert.AreEqual("You have enough", events.Card.choices.Single(c => c.key == "job").why);
            events.Pick("job");
            Assert.IsNull(Hasan);
        }

        // ---------- kayıt ----------
        [Test] public void He_keeps_his_face_after_loading()
        {
            Open();
            Come("job");
            var face = Look.Of(Who.Hasan);
            face.role = Role.Waiter;
            Assert.AreEqual(face.Key, Hasan.MakeLook().Key);
            var file = g.ToSave();
            var other = new Staff();
            var remembered = new HasanMemory();
            Game.Open(other, remembered).Load(file);
            Assert.AreEqual(face.Key, other.All.Single(w => w.name == "Hasan Amca").MakeLook().Key);
            Assert.AreEqual("job", remembered.Data.last);
        }

        [Test] public void Old_saves_open()
        {
            Open();
            var file = g.ToSave();
            file.systems.RemoveAll(s => s.id == "HasanMemory");
            var staffSave = file.systems.Single(s => s.id == "Staff");
            staffSave.json = staffSave.json.Replace(",\"who\":\"\"", "");
            StringAssert.DoesNotContain("\"who\"", staffSave.json);

            var other = new Staff();
            var remembered = new HasanMemory();
            Game.Open(other, remembered).Load(file);
            Assert.AreEqual("", remembered.Data.last);
            Assert.AreEqual(0, remembered.Data.plays);
            Assert.AreEqual(Role.Dealer, other.All.Single().MakeLook().role);
        }

        // ---------- salonda ----------
        void Run(float seconds)
        {
            for (float t = 0; t < seconds; t += .05f)
            {
                g.Tick(.05f);
                foreach (var a in crowd.all.ToArray()) a.Step(.05f);
            }
        }

        Agent[] Bodies => crowd.all.Where(a => a.body.look.Key == Look.Of(Who.Hasan).Key).ToArray();

        Agent Walks_in()
        {
            Open(scene: true);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            Assert.IsNull(events.Try("6.1"));
            var a = Bodies.Single();
            Assert.Less(a.Pos.x, -world.data.room.w / 2, "kapıdan girer");
            return a;
        }

        [TestCase("play")] [TestCase("refuse")]
        public void He_walks_in_and_leaves(string key)
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar, beden yine listeden çıkar
            Walks_in();
            events.Pick(key);
            events.Continue();
            Run(60); // içeride oyun yeri yok: bakınır, sonra çıkar
            Assert.IsEmpty(Bodies);
        }

        [Test] public void Playing_he_sits_about_twenty_seconds_at_a_free_machine()
        {
            var a = Walks_in();
            var d = Catalog.Get("slot").NewData(); d.id = 2; d.z = 2; world.data.items.Add(d);
            var p = new GameObject("slot").AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[d.id] = p;
            world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(x => x.NavBlocks()));

            events.Pick("play");
            events.Continue();
            for (int i = 0; i < 400 && !a.Using; i++) Run(.05f);
            Assert.IsTrue(a.Using, "oturmadı");
            Run(18);
            Assert.IsTrue(a.Using, "erken kalktı");
            Run(4);
            Assert.IsFalse(a.Using);
            Assert.IsTrue(a.wantsOut);
        }

        [Test] public void In_debt_he_can_still_be_answered()
        {
            Open();
            g.Set(Stat.Cash, -100, "test");
            events.Try("6.1");
            Assert.IsFalse(events.Card.stuck);
            Assert.IsTrue(events.Card.choices.All(c => c.why == null));
            events.Pick("play");
            Assert.AreEqual(-100 + HasanTuning.Money[0], g.Cash);
        }

        [Test] public void The_job_takes_the_guest_body_away_at_once()
        {
            LogAssert.ignoreFailingMessages = true;
            Walks_in();
            events.Pick("job");
            Assert.IsEmpty(Bodies);
        }

        [Test] public void The_night_end_sends_him_out()
        {
            var a = Walks_in();
            g.SkipNight();
            Assert.IsNull(events.Card);
            Assert.IsTrue(a.wantsOut);
        }

        [Test] public void There_is_never_a_second_body()
        {
            LogAssert.ignoreFailingMessages = true;
            Walks_in();
            events.Pick("refuse");
            events.Continue();
            events.Try("6.1");
            Assert.AreEqual(1, Bodies.Length);
        }
    }
}
