using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Baskın anı (#836): karttan önceki bekleyiş ve Necmi'nin defterden okuduğu cümle.
    public class RaidMomentTests
    {
        World oldWorld; Crowd oldCrowd;
        Game g; Events events; Police police; CareerBook book;
        int staged;

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; staged = 0; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; World.I = oldWorld; Crowd.I = oldCrowd; }

        GameSystem[] Systems(params GameEvent[] cards)
        {
            (events, police, book) = (new Events(cards), new Police(), new CareerBook());
            return new GameSystem[] { events, police, book };
        }

        void Open(int seed = 7, int night = 10, float heat = 50, params GameEvent[] cards)
        {
            Game.Close(); Sim.Hold = false;
            g = Make.Map(Systems(cards.Length > 0 ? cards : new GameEvent[] { new RaidEvent() }));
            g.Core.seed = seed;
            g.MoveIn(Make.Room(), 0);
            g.Core.night = night;
            g.Set(Stat.Cash, 20000, "test");
            g.Set(Stat.Heat, heat, "test");
        }

        /// Ekran varmış gibi: an kabul edilir, kart bekler.
        void Screen() => police.Stage = _ => { staged++; return true; };

        /// Baskının geldiği bir tohum bulur ve o âna kadar yürütür.
        int RaidNight(bool screen, int from = 0)
        {
            for (int seed = from; seed < from + 300; seed++)
            {
                Open(seed, heat: 100);
                if (screen) Screen();
                Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                while (g.Phase == Phase.Night && events.Card == null && !police.Announcing) g.Tick(.5f);
                if (events.Card != null || police.Announcing) return seed;
            }
            Assert.Fail("baskın gelmedi");
            return -1;
        }

        void Decide(string id, string key)
        {
            Assert.IsNull(events.Try(id), id);
            events.Pick(key);
            events.Continue();
        }

        // ---------- cümle ----------
        [Test] public void Without_a_decision_there_is_no_sentence() { Open(); Assert.IsNull(police.Memory); }

        [TestCase("pay", "Night 6. You paid Haydar to look away.")]
        [TestCase("refuse", "Night 6. You told Haydar no.")]
        public void The_sentence_comes_from_a_real_decision_and_its_night(string key, string sentence)
        {
            Open(night: 6, cards: new CommissionerEvent());
            Decide("5.1", key);
            Assert.IsNull(police.Memory, "bu gecenin kararı henüz eski değil");
            g.Core.night = 14;
            Assert.AreEqual(sentence, police.Memory);
        }

        [Test] public void The_newest_earlier_decision_is_read()
        {
            Open();
            book.Note("5.1 pay", 3); book.Note("5.5 bribe", 8); book.Note("5.1 refuse", 10);
            Assert.AreEqual("Night 8. You paid the inspector to look away.", police.Memory);
        }

        [Test] public void Only_listed_decisions_are_written()
        {
            Open();
            book.Note("5.4 lawyer", 4); book.Note("1.3 pay", 4);
            Assert.AreEqual(0, book.Data.deeds.Count);
        }

        [Test] public void Every_sentence_belongs_to_a_real_option()
        {
            foreach (var key in new[] { "5.1 pay", "5.1 refuse", "5.3 pay", "5.4 bribe", "5.5 bribe" })
            {
                var part = key.Split(' ');
                Assert.IsNotNull(EventTexts.Memory(key), key);
                Assert.IsNotNull(EventTexts.Get(part[0]).Option(part[1]), key);
            }
        }

        [Test] public void A_pushed_back_envelope_is_not_a_payment()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                Open(seed, heat: 0);
                g.OpenNight(); g.Tick(1);
                g.Set(Stat.Heat, 90, "test");
                Assert.IsNull(events.Try("5.4"));
                events.Pick("bribe");
                if (events.Card.result != null) continue;
                Assert.AreEqual(0, book.Data.deeds.Count);
                return;
            }
            Assert.Fail("rüşvet hep tuttu");
        }

        // ---------- bekleyiş ----------
        [Test] public void Without_a_screen_the_card_opens_at_once()
        {
            RaidNight(false);
            Assert.IsFalse(police.Announcing);
            Assert.IsInstanceOf<RaidEvent>(events.Card.what);
        }

        [Test] public void With_a_screen_the_card_waits_for_the_moment()
        {
            RaidNight(true);
            Assert.AreEqual(1, staged);
            Assert.IsNull(events.Card);
            Assert.IsFalse(police.Raiding);
            police.Strike();
            Assert.IsInstanceOf<RaidEvent>(events.Card.what);
            Assert.IsTrue(police.Raiding);
            Assert.IsFalse(police.Announcing);
        }

        [Test] public void The_raid_is_the_same_with_and_without_the_moment()
        {
            (float, int, bool, string) Run(int seed, bool screen)
            {
                Assert.AreEqual(seed, RaidNight(screen, seed));
                if (screen) police.Strike();
                float at = g.Clock;
                string costs = string.Join(",", events.Card.choices.Select(c => $"{c.key} {c.cost} {c.chance}"));
                events.Pick("bribe");
                return (at, g.Cash, events.Card.result != null, costs);
            }
            int found = RaidNight(false);
            Assert.AreEqual(Run(found, false), Run(found, true));
        }

        [Test] public void A_skipped_night_does_not_wait()
        {
            int seed = RaidNight(false);
            Open(seed, heat: 100);
            Screen();
            Assert.IsFalse(g.SkipNight(), "baskın geceyi durdurur");
            Assert.AreEqual(0, staged);
            Assert.IsInstanceOf<RaidEvent>(events.Card.what);
        }

        [Test] public void Skipping_during_the_moment_brings_the_card()
        {
            RaidNight(true);
            g.SkipNight();
            Assert.IsFalse(police.Announcing);
            Assert.IsInstanceOf<RaidEvent>(events.Card.what);
        }

        [Test] public void Closing_the_night_clears_the_moment()
        {
            RaidNight(true);
            g.CloseEarly();
            Assert.IsFalse(police.Announcing);
            police.Strike();
            Assert.IsNull(events.Card);
        }

        [Test] public void The_moment_is_at_most_three_seconds()
        {
            Assert.LessOrEqual(RaidMoment.Seconds("Night 6."), 3);
            Assert.Less(RaidMoment.Seconds(null), RaidMoment.Seconds("Night 6."));
        }

        // ---------- kayıt ----------
        [Test] public void Decisions_survive_the_save_and_old_saves_load()
        {
            Open();
            book.Note("5.5 bribe", 4);
            var json = JsonUtility.ToJson(g.ToSave());

            void Load(SaveFile f) { Game.Close(); g = Game.Open(Systems(new RaidEvent())); g.Load(f); }
            Load(JsonUtility.FromJson<SaveFile>(json));
            Assert.AreEqual("Night 4. You paid the inspector to look away.", police.Memory);

            var old = JsonUtility.FromJson<SaveFile>(json);
            var part = old.systems.Single(s => s.id == nameof(CareerBook));
            part.json = Regex.Replace(part.json, ",\"deeds\":\\[[^\\]]*\\]", "");
            StringAssert.DoesNotContain("deeds", part.json);
            Load(old);
            Assert.IsNull(police.Memory);
            Assert.AreEqual(0, book.Data.deeds.Count);
        }
    }
}
