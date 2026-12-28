using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Balina tünelden gelir, müdür karşılar (#933): ne zaman, salonda ne olur, gazete ve ısı.
    public class WhaleWelcomeTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        StoryUI oldUI;
        Game g;

        Whales Whales => g.Find<Whales>();
        NightSim Night => g.Find<NightShift>().Sim;
        Staff Staff => g.Find<Staff>();
        Agent Manager => crowd.all.Find(a => a.worker?.Role == Role.Manager);
        Agent BodyOf(Guest who) => g.Find<NightFloor>().BodyOf(who);
        float Line(Stat stat, string why) => g.Core.today.lines.Where(l => l.stat == stat && l.why == why).Sum(l => l.amount);

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            UnityEngine.Random.InitState(933);
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(3));
            g.Core.seed = 933;
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        void Furnish(bool office = true, bool manager = true)
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar, beden yine listeden çıkar
            CasinoVenue.Furnish(g);
            if (office && !Rooms.Has(RoomKind.Office)) Assert.IsTrue(g.Find<Rooms>().OpenOffice(), "müdür odasına yer yok");
            Assert.IsTrue(Rooms.Has(RoomKind.SecretEntrance));
            foreach (var w in Staff.All.Where(w => w.Role == Role.Manager).ToArray()) if (!manager) Staff.Fire(w);
            if (manager && !Staff.Has(Role.Manager)) Staff.ForceHire(Role.Manager);
            g.Set(Stat.Cash, 300000, "test");
            g.Set(Stat.Trust, 70, "test");
            g.Set(Stat.Reputation, 60, "test");
            g.Set(Stat.Heat, 40, "test");
        }
        void Open()
        {
            g.Find<Events>().Data.waiting.Clear();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            StaffFloor.Sync(true);
        }
        void Step(float dt = .05f)
        {
            var events = g.Find<Events>();
            while (events.Card is { } card)
            {
                if (card.result == null && !card.stuck) events.Pick(card.choices.First(c => c.why == null).key);
                events.Continue();
            }
            g.Tick(dt);
            foreach (var a in crowd.all.ToArray()) if (a && a.enabled) a.Step(dt);
            HatchView.I.Step(dt);
        }
        bool Until(Func<bool> done, float seconds)
        {
            for (float t = 0; t < seconds && !done() && g.Phase == Phase.Night; t += .05f) Step();
            return done();
        }
        void Finish()
        {
            for (int i = 0; i < 4000 && g.Phase == Phase.Night; i++) Step();
            Assert.AreNotEqual(Phase.Night, g.Phase);
        }

        // ---------- hangi kapı ----------
        [Test] public void The_back_way_needs_both_rooms_and_a_manager()
        {
            Furnish();
            Assert.IsTrue(Whales.BackDoor);
            foreach (var room in new[] { RoomKind.SecretEntrance, RoomKind.Office })
            {
                var zone = g.Venue.hall.rooms.Find(z => z.Is(room));
                g.Venue.hall.rooms.Remove(zone);
                Assert.IsFalse(Whales.BackDoor, room + " yok");
                g.Venue.hall.rooms.Add(zone);
                zone.opens = g.Night + 1;
                Assert.IsFalse(Whales.BackDoor, room + " daha yapılıyor");
                zone.opens = 0;
            }
            Assert.IsTrue(Whales.BackDoor);
            foreach (var w in Staff.All.Where(w => w.Role == Role.Manager).ToArray()) Staff.Fire(w);
            Assert.IsFalse(Whales.BackDoor, "müdür yok");
        }

        [Test] public void Without_a_manager_the_whale_uses_the_front_door()
        {
            Furnish(manager: false);
            Open();
            var who = Whales.Enter();
            Assert.IsNotNull(who);
            Assert.IsFalse(Whales.Discreet(who));
            Assert.IsTrue(BodyOf(who).enabled);
            Assert.AreEqual("Enter", BodyOf(who).StateName);
            Assert.IsFalse(Whales.CameUnseen);
            Assert.IsFalse(Whales.Welcome.On);
        }

        // ---------- karşılama ----------
        [Test] public void The_manager_meets_the_whale_and_holds_the_chair()
        {
            Furnish();
            Open();
            Assert.IsTrue(Until(() => Manager.Using, 15), "müdür masasında");
            var who = Whales.Enter();
            var body = BodyOf(who);
            Assert.IsTrue(Whales.Discreet(who));
            Assert.Less((body.Pos - HatchView.I.At).magnitude, .1f);
            Assert.Less(body.transform.position.y, -1, "tünelin dibinde başlar");
            var boss = Whales.Welcome.Host;
            Assert.AreSame(Manager, boss);
            Assert.IsTrue(StaffFloor.IsBusy(boss));
            Assert.IsTrue(Until(() => body.enabled, 5), "tünelden çıktı");
            Assert.AreEqual(0, body.transform.position.y, .01f);
            Assert.IsTrue(Until(() => body.Using, 30), "masasına oturdu: " + body.StateName);
            Assert.AreEqual(who.table.id, body.seat.item.data.id);
            Assert.IsTrue(Whales.Welcome.Held, "müdür sandalyeyi tuttu");
            Assert.IsTrue(Until(() => !Whales.Welcome.On, 5));
            Assert.IsFalse(StaffFloor.IsBusy(boss));
            Assert.IsTrue(Until(() => boss.Using, 30), "müdür yerine döndü: " + boss.StateName);
        }

        [Test] public void The_manager_gets_up_before_a_whale_that_comes_by_itself()
        {
            Furnish();
            bool ready = false;
            for (int seed = 1; seed < 40 && !ready; seed++)
            {
                g.Core.seed = seed;
                Open();
                if (float.IsInfinity(Whales.ComingIn)) { Finish(); g.NextDay(); g.Set(Stat.Cash, 300000, "test"); g.Set(Stat.Trust, 70, "test"); continue; }
                Until(() => Whales.Here != null, 60);
                if (Whales.Here == null) { Finish(); g.NextDay(); continue; }
                Assert.IsTrue(Whales.Welcome.On, "müdür önceden kalktı");
                Assert.Less((Whales.Welcome.Host.Pos - HatchView.I.At).magnitude, 3, "deliğin başında");
                ready = true;
            }
            Assert.IsTrue(ready, "hiç balina gelmedi");
        }

        /// Yürürken para kaybetmez, masada ön kapıdan gelen kadar kalır.
        [Test] public void The_first_hand_is_played_after_the_long_walk([Values] bool early)
        {
            Furnish();
            Open();
            var who = Whales.Enter();
            who.nature.quirk = early ? Quirk.Early : Quirk.Raises;
            who.walk = WhaleWelcome.LongerFor(who.nature.quirk);
            var body = BodyOf(who);
            body.hurry = WhaleWelcome.PaceOf(who);
            float start = g.Clock;
            Assert.IsTrue(Until(() => who.table != null, 1));
            Assert.IsTrue(Until(() => who.hands > 0 || who.why != Leave.None, 30));
            float first = g.Clock - start;
            Assert.AreEqual(Leave.None, who.why);
            Assert.GreaterOrEqual(first, WhaleWelcome.LongerFor(who.nature.quirk));
            Until(() => body.Using || who.why != Leave.None, 30);
            TestContext.Out.WriteLine($"ilk el {first:0.0}, oturdu {g.Clock - start:0.0}");
            Assert.IsTrue(body.Using, "hesaptan çıkmadan oturdu: " + who.why);
            Assert.Less(g.Clock - start - first, 5, "ilk elden az sonra masada");
        }

        /// Karşılama hesabı bekletmez: masası hemen bellidir, erken kalkan vaktinde gider.
        [Test] public void The_welcome_never_keeps_a_whale_that_wants_to_leave()
        {
            Furnish();
            Open();
            var who = Whales.Enter();
            var body = BodyOf(who);
            Assert.IsTrue(Until(() => who.table != null, 1), "hesapta masası hemen var: " + who.why + " " + who.nature.quirk + " " + string.Join(", ", Night.Plan.tables.Where(t => t.vip).Select(t => $"{t.type} {t.open} {t.players.Count}/{t.seats} {t.Felt} {Whales.Likes(t, who)}")));
            Until(() => body.enabled, 5);
            Night.SendAway(who, Leave.Done);
            Step();
            Assert.IsFalse(Whales.Welcome.On);
            Assert.IsTrue(Until(() => !crowd.all.Contains(body), 60), "gitti: " + body.StateName);
        }

        [Test] public void A_raid_ends_the_welcome_and_everybody_goes_down()
        {
            Furnish();
            Open();
            Until(() => g.Clock > 6, 10);
            var who = Whales.Enter();
            var body = BodyOf(who);
            Step();
            Assert.IsFalse(body.enabled, "daha çıkıyor");
            g.Find<SecretExit>().Flee();
            Step();
            Assert.IsFalse(Whales.Welcome.On);
            Assert.IsTrue(Until(() => HatchView.I.Left == 0, 20));
            Assert.IsFalse(crowd.all.Contains(body), "balina geri indi");
        }

        // ---------- gazete ve ısı ----------
        [Test] public void The_press_misses_it_and_heat_drops_once()
        {
            Furnish();
            Open();
            var who = Whales.Enter();
            Until(() => who.hands > 0, 40);
            Assert.Greater(who.hands, 0);
            Assert.IsTrue(Goals.Has(Goals.FirstWhale) || g.Find<Goals>().Whales > 0, "hedefe yine sayılır");
            Assert.IsFalse(PressPhoto.Has(NewsTexts.Whale));
            who.mood = 90;
            Night.SendAway(who, Leave.Done);
            Whales.Enter();
            Finish();
            Assert.IsFalse(PressPhoto.Has(NewsTexts.Whale));
            Assert.IsFalse(g.Find<Press>().Data.heard.Exists(h => h.key == NewsTexts.Whale));
            Assert.AreEqual(-PoliceNumbers.DiscreetHeat, g.Report.lines.Where(l => l.stat == Stat.Heat && l.why == PoliceNumbers.Discreet).Sum(l => l.amount), .01f, "iki balina, tek -1");
        }

        [Test] public void The_front_door_still_makes_the_news()
        {
            Furnish(manager: false);
            Open();
            var who = Whales.Enter();
            (who.hands, who.mood) = (1, 90); // oynarken fotoğraf çekilir, testte kamera yok
            Night.SendAway(who, Leave.Done);
            Finish();
            Assert.AreEqual(0, g.Report.lines.Count(l => l.why == PoliceNumbers.Discreet));
            Assert.IsTrue(g.Find<Press>().Data.heard.Exists(h => h.key == NewsTexts.Whale));
        }
    }
}
