using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kahvehanenin üç kartlık hikâyesi (#426, #689): her mekânda sırayla, son kartın etkisi kalıcı.
    public class CoffeeHouseTests
    {
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd;
        Game g; Events events; Staff staff; CoffeeHouse house; HasanMemory hasan;

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; }

        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd;
        }

        static GameEvent[] Deck(params GameEvent[] more) => new GameEvent[] { new OldPhotoEvent(), new ManInPhotoEvent(), new OldPaperEvent() }.Concat(more).ToArray();

        void Open(int tier = 1, int night = 1, GameEvent[] deck = null, int seed = 1234)
        {
            (events, staff, house, hasan) = (new Events(deck ?? Deck()), new Staff(), new CoffeeHouse(), new HasanMemory());
            g = Make.Map(staff, events, house, hasan);
            (g.Core.seed, g.Core.night) = (seed, night);
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, 5000, "test"); g.Set(Stat.Trust, 50, "test"); g.Set(Stat.Reputation, 30, "test");
            g.Venue.hall.items.Add(new ItemData { id = 1, type = "slot" });
        }

        void Answer(string key = null)
        {
            events.Pick(key ?? events.Card.choices.First(c => c.why == null).key);
            events.Continue();
        }

        void Come(string id, string key) { Assert.IsNull(events.Try(id), id); Answer(key); }

        /// Bir günü oynar, gelen kartları gecesiyle yazar.
        void Play(List<(int night, string id)> came)
        {
            for (events.Step(); events.Card != null; events.Step()) { came.Add((g.Night, events.Card.what.Id)); Answer(); }
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 400 && g.Phase is Phase.Night or Phase.Closing; i++)
            {
                g.Tick(.5f);
                while (events.Card != null) { came.Add((g.Night, events.Card.what.Id)); Answer(); }
            }
            g.NextDay();
        }

        // ---------- ne zaman ----------
        [Test] public void The_three_cards_come_on_nights_12_15_and_18_and_only_once()
        {
            for (int seed = 0; seed < 5; seed++)
            {
                Open(seed: seed, deck: Deck(new FakeCard("1.3") { cooldown = 1 }, new FakeCard("2.6") { cooldown = 1 }));
                var came = new List<(int night, string id)>();
                while (g.Night < 40) Play(came);
                CollectionAssert.AreEqual(new[] { (12, "10.1"), (15, "10.2"), (18, "10.3") }, came.Where(c => EventCalendar.Story.Contains(c.id)).ToArray(), "tohum " + seed);
                Assert.IsTrue(came.GroupBy(c => c.night).All(n => n.Count() <= 2), "gecede en çok iki kart");
                Game.Close();
            }
        }

        [Test] public void A_night_with_its_own_event_pushes_the_card_by_one()
        {
            var seen = new Dictionary<string, int>();
            string On(int night) => EventCalendar.StoryOn(night, 1, id => seen.GetValueOrDefault(id));
            Assert.IsNull(On(11)); Assert.AreEqual("10.1", On(12)); Assert.AreEqual("10.1", On(13));
            Assert.IsNull(On(14), "haftanın iddiası"); Assert.IsNull(On(30), "bayram");
            seen["10.1"] = 18; Assert.IsNull(On(20)); Assert.IsNull(On(21)); Assert.AreEqual("10.2", On(22));
            seen["10.2"] = 22; Assert.IsNull(On(24)); Assert.AreEqual("10.3", On(25));
            seen["10.3"] = 25; for (int n = 26; n < 60; n++) Assert.IsNull(On(n));
            Assert.AreEqual("10.1", EventCalendar.StoryOn(12, 2, _ => 0)); Assert.IsNull(EventCalendar.StoryOn(12, 0, _ => 0));
        }

        [Test] public void A_skipped_night_does_not_lose_the_card()
        {
            Open(night: 11); g.SkipNight(); g.NextDay();
            Assert.AreEqual(12, g.Night); g.SkipNight(); g.NextDay();
            var came = new List<(int, string)>(); Play(came);
            CollectionAssert.AreEqual(new[] { (13, "10.1") }, came);
        }

        [Test] public void An_old_save_deep_in_the_first_venue_still_gets_the_story()
        {
            Open(night: 26); var file = g.ToSave(); file.systems.RemoveAll(s => s.id == "CoffeeHouse");
            Game.Close();
            (events, staff, house, hasan) = (new Events(Deck()), new Staff(), new CoffeeHouse(), new HasanMemory());
            g = Game.Open(staff, events, house, hasan); g.Load(file);
            var came = new List<(int night, string id)>(); while (g.Night < 40) Play(came);
            CollectionAssert.AreEqual(new[] { (26, "10.1"), (29, "10.2"), (32, "10.3") }, came);
        }

        // ---------- erken taşınan ----------
        [TestCase(12)] [TestCase(13)] [TestCase(16)] public void Moving_early_keeps_the_story_on_schedule(int leave)
        {
            Open(); var came = new List<(int night, string id)>();
            while (g.Night < leave) Play(came);
            g.OpenMap(); Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            g.Venue.hall.items.Add(new ItemData { id = 1, type = "slot" });
            float demand = g.Value(Mod.Demand);
            while (g.Night < 40) Play(came);
            CollectionAssert.AreEqual(new[] { (12, "10.1"), (15, "10.2"), (18, "10.3") }, came);
            Assert.AreEqual(1, demand);
            foreach (var id in EventCalendar.Story) Come(id, null);
        }

        // ---------- F1 ----------
        [Test] public void They_can_be_called_in_any_order()
        {
            foreach (var order in new[] { new[] { 0, 1, 2 }, new[] { 2, 1, 0 }, new[] { 1, 1, 2 } })
            {
                Open();
                foreach (int i in order) Come(EventCalendar.Story[i], null);
                Game.Close();
            }
        }

        // ---------- seçimler ----------
        [TestCase("hang", 0, 0, 1)] [TestCase("keep", 0, 2, 0)] [TestCase("sell", 40, 0, 0)]
        public void What_happens_to_the_photo(string key, int cash, int trust, int reputation)
        {
            Open(); Come("10.1", key);
            Assert.AreEqual((5000 + cash, 50f + trust, 30f + reputation, key), (g.Cash, g.Get(Stat.Trust), g.Get(Stat.Reputation), house.Data.photo));
        }

        [TestCase("chair", -60, 4)] [TestCase("listen", 0, 1)] [TestCase("play", 40, -4)]
        public void What_the_owner_is_told(string key, int cash, int trust)
        {
            Open(); Come("10.2", key);
            Assert.AreEqual((5000 + cash, 50f + trust), (g.Cash, g.Get(Stat.Trust)));
            Assert.AreEqual(key == "play" ? 1 : 0, hasan.Data.plays, "oynarsa 6.1'deki gibi birikimi azalır");
        }

        [TestCase("hang", "on your wall")] [TestCase("keep", "kept this for me")] [TestCase("sell", "Necmi showed me")]
        public void He_knows_what_you_did_with_the_photo(string key, string says)
        {
            Open(); Come("10.1", key); events.Try("10.2");
            StringAssert.Contains(says, events.Card.line);
        }

        [Test] public void Riza_has_heard_about_the_chair()
        {
            Open(); events.Try("10.3"); StringAssert.StartsWith("I won", events.Card.line); StringAssert.Contains("$300", events.Card.line); Answer("leave");
            Come("10.2", "chair"); events.Try("10.3"); StringAssert.StartsWith("You gave Hasan a chair", events.Card.line);
        }

        [Test] public void Without_cash_the_paper_stays_with_Riza()
        {
            Open(); g.Set(Stat.Cash, 100, "test"); events.Try("10.3");
            CollectionAssert.AreEqual(new[] { "leave" }, events.Card.choices.Where(c => c.why == null).Select(c => c.key).ToArray());
        }

        // ---------- kalıcı sonuç ----------
        [TestCase("give", true, 0)] [TestCase("frame", false, 3)] [TestCase("leave", false, 0)]
        public void The_last_choice_lasts_after_moving_and_loading(string key, bool friends, int comfort)
        {
            Open(); float usual = g.Value(Mod.Comfort); Come("10.3", key);
            Assert.AreEqual(5000 - (key == "leave" ? 0 : 300), g.Cash);
            void Same(string when)
            {
                Assert.AreEqual(friends ? 1.15f : 1, g.Value(Tycoon.Guests.PullOf(GuestType.Local)), .001f, when);
                Assert.AreEqual(friends, g.Value(Mod.Demand) > 1.02f, when); Assert.Less(g.Value(Mod.Demand), 1.06f, "küçük kalır");
                Assert.AreEqual(usual + comfort, g.Value(Mod.Comfort), .001f, when);
            }
            Same("ilk mekân");
            g.OpenMap(); Assert.IsTrue(g.MoveIn(Make.Room(2), 0)); Same("kulüp");
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); Game.Close();
            house = new CoffeeHouse(); g = Game.Open(new Staff(), new Events(Deck()), house, new HasanMemory()); g.Load(file);
            Assert.AreEqual(key, house.Data.paper); Same("kayıt");
        }

        // ---------- Hasan Amca'nın kendisi ----------
        void Scene()
        {
            world = World.I = new GameObject("TestWorld").AddComponent<World>(); crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            Open(); world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
            world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
        }
        Agent[] Bodies => crowd.all.Where(a => a.body.look.Key == Look.Of(Who.Hasan).Key).ToArray();

        [TestCase("chair")] [TestCase("listen")] public void He_walks_in_and_goes_home_after_the_talk(string key)
        {
            Scene(); Assert.IsNull(events.Try("10.2")); Assert.AreEqual(1, Bodies.Length); Assert.IsFalse(Bodies[0].wantsOut);
            Answer(key); Assert.IsTrue(Bodies[0].wantsOut);
        }

        [Test] public void If_he_plays_he_stays_for_a_while() { Scene(); events.Try("10.2"); Answer("play"); Assert.IsFalse(Bodies[0].wantsOut); }

        [Test] public void Working_here_he_does_not_walk_in_twice_and_only_talks()
        {
            Scene(); staff.HireHasan(); int bodies = crowd.all.Count;
            Assert.IsNull(events.Try("10.2")); Assert.AreEqual(bodies, crowd.all.Count);
            Assert.AreEqual("He works here now", events.Card.choices.Single(c => c.key == "play").why); Assert.IsFalse(events.Card.choices.Exists(c => c.key == "chair"), "sandalye önerildi"); // #497
            Answer("listen"); Assert.AreEqual(1, staff.All.Count(w => w.who == Worker.Hasan));
        }

        [Test] public void Working_at_the_old_place_he_calls_and_does_not_come()
        {
            Scene(); g.Core.past.Add(new VenueData { tier = 1, people = { new Worker { who = Worker.Hasan, role = nameof(Role.Waiter) } } });
            Assert.IsNull(events.Try("10.2")); Assert.IsEmpty(Bodies, "konuk olarak geldi"); Assert.IsTrue(events.Card.what.Phone);
            StringAssert.Contains(ManInPhotoEvent.AwayIntro, events.Card.line); Assert.IsFalse(events.Card.choices.Exists(c => c.key == "chair"));
            Assert.AreEqual("He is at work", events.Card.choices.Single(c => c.key == "play").why);
            Answer("listen"); Assert.IsEmpty(Bodies); Assert.Greater(events.NightSeen("10.2"), 0, "hikâye sürer");
        }

        [Test] public void He_does_not_come_to_play_on_the_same_night()
        {
            Open(night: 15, deck: Deck(new HasanEvent())); Come("10.2", "listen");
            Assert.IsFalse(events.Find("6.1").CanHappen()); g.Core.night = 16; Assert.IsTrue(events.Find("6.1").CanHappen());
        }
    }
}
