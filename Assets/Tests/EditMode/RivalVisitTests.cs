using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Rakip patronun ziyareti (#833): ne sıklıkla gelir, gazete ne yazar, rakibe ne olur.
    public class RivalVisitTests
    {
        Game g; NightShift shift; Rivals rivals; Press press;
        World oldWorld; Crowd oldCrowd;

        [SetUp] public void Up()
        {
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            World.I = null; Crowd.I = null;
        }

        [TearDown] public void Down()
        {
            Game.Close();
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        GameSystem[] Systems() => new GameSystem[] { shift = new NightShift(), rivals = new Rivals(), press = new Press(), new Guests() };

        void Open(int tier = 1, int seed = 7, string game = "hilo", int tables = 6)
        {
            Game.Close();
            g = Make.Map(Systems());
            g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, 100000, "test");
            for (int i = 0; i < tables; i++)
            {
                var d = Catalog.Get(game).NewData();
                d.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(d);
            }
        }

        /// Ziyaretin beklendiği ilk gece.
        int FirstVisit() => Enumerable.Range(1, 40).First(n => Rivals.VisitNight(g.Core.seed, n));

        void Night() { Assert.IsTrue(g.SkipNight()); g.NextDay(); }
        List<string> Heard() => press.Data.heard.Select(h => h.key).Where(k => k.StartsWith("boss-")).ToList();

        /// Geceyi yarıya kadar oynatır, herkesin keyfini mood yapıp kapatır.
        void Evening(float mood)
        {
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            while (g.Phase == Phase.Night && g.Clock < Tuning.NightLength - 10) g.Tick(.1f);
            foreach (var x in shift.Sim.Guests) x.mood = mood;
            g.CloseEarly();
        }

        [Test] public void Visits_come_every_eight_to_ten_nights()
        {
            var gaps = new HashSet<int>();
            for (int seed = 0; seed < 50; seed++)
            {
                var nights = Enumerable.Range(1, 400).Where(n => Rivals.VisitNight(seed, n)).ToList();
                Assert.That(nights[0], Is.InRange(RivalNumbers.VisitFirst, RivalNumbers.VisitFirst + 1), $"tohum {seed}");
                for (int i = 1; i < nights.Count; i++) gaps.Add(nights[i] - nights[i - 1]);
            }
            CollectionAssert.AreEquivalent(new[] { 8, 9, 10 }, gaps);
        }

        [Test] public void The_same_seed_brings_the_same_visits()
        {
            List<int> Play()
            {
                Open();
                var came = new List<int>();
                for (int i = 0; i < 30; i++)
                {
                    int night = g.Night;
                    Night();
                    if (rivals.Visitor != null) came.Add(night);
                }
                return came;
            }
            var first = Play();
            Assert.GreaterOrEqual(first.Count, 2);
            CollectionAssert.AreEqual(Enumerable.Range(1, 30).Where(n => Rivals.VisitNight(7, n)), first);
            CollectionAssert.AreEqual(first, Play());
        }

        [Test] public void The_boss_next_door_comes_with_their_own_look_and_name()
        {
            var names = new HashSet<string>();
            var looks = new HashSet<string>();
            foreach (int tier in new[] { 1, 2, 3 })
            {
                Open(tier);
                rivals.CallBoss();
                Night();
                Assert.AreEqual(VenueDefs.Of(tier).district, rivals.Visitor, $"mekân {tier}");
                var who = WeekBetEvent.BossOf(rivals.Visitor.Value);
                names.Add(EventTexts.Name(who));
                looks.Add(EventFaces.Of(who).Key);
            }
            Assert.AreEqual(3, names.Count);
            Assert.AreEqual(3, looks.Count);
        }

        [Test] public void The_boss_changes_nothing_in_our_night()
        {
            (int cash, int guests, float joy, float trust) Play(bool boss)
            {
                Open();
                if (boss) rivals.CallBoss();
                Assert.IsTrue(g.SkipNight());
                Assert.AreEqual(boss, rivals.Visitor != null);
                return (g.Cash, shift.Sim.Guests.Count, g.Get(Stat.Satisfaction), g.Get(Stat.Trust));
            }
            Assert.AreEqual(Play(false), Play(true));
        }

        [Test] public void A_good_night_is_praised_and_a_bad_one_needled()
        {
            Open();
            rivals.CallBoss();
            Evening(20);
            CollectionAssert.AreEqual(new[] { NewsTexts.Visit(District.Harbor, false, false) }, Heard());
            g.NextDay();
            Assert.AreEqual(NewsTexts.Visit(District.Harbor, false, false), press.Fresh?.key, "ertesi sabah basılır");
            StringAssert.Contains("Liman Kahvesi", press.Fresh.text);

            Open();
            rivals.CallBoss();
            Evening(95);
            Assert.That(Heard().Single(), Is.EqualTo(NewsTexts.Visit(District.Harbor, true, false)).Or.EqualTo(NewsTexts.Visit(District.Harbor, true, true)));
        }

        [Test] public void Every_boss_says_one_sentence_of_their_own()
        {
            var texts = new List<string>();
            foreach (District d in new[] { District.Harbor, District.Market, District.Coast })
                foreach (var (good, copied) in new[] { (true, false), (false, false), (true, true) })
                {
                    var story = NewsTexts.Of(NewsTexts.Visit(d, good, copied));
                    Assert.IsNotNull(story);
                    Assert.Greater(story.runs.Length, 1, "tek yazılı haber oyunda bir kere çıkar");
                    foreach (var (_, text) in story.runs)
                    {
                        Assert.AreEqual(1, text.Count(c => c is '.' or '!' or '?'), text);
                        texts.Add(text);
                    }
                }
            CollectionAssert.AllItemsAreUnique(texts);
        }

        [Test] public void A_copied_rule_moves_the_rivals_share_for_that_night_only()
        {
            (int here, int other, int next) Play(int seed, bool boss, out bool copied)
            {
                Open(1, seed);
                if (boss) rivals.CallBoss();
                Evening(95);
                copied = Heard().Contains(NewsTexts.Visit(District.Harbor, true, true));
                int here = rivals.Of(District.Harbor).guests, other = rivals.Of(District.Market).guests;
                g.NextDay();
                Night();
                return (here, other, rivals.Of(District.Harbor).guests);
            }

            for (int seed = 1; seed < 60; seed++)
            {
                var taken = Play(seed, true, out bool copied);
                if (!copied) continue;
                var plain = Play(seed, false, out _);
                Assert.Greater(taken.here, plain.here);
                Assert.That(taken.here, Is.EqualTo(plain.here * RivalNumbers.CopyShare).Within(1));
                Assert.AreEqual(plain.other, taken.other);
                Assert.That(taken.next, Is.EqualTo(plain.next).Within(2), "ertesi gece pay eskisi gibi");
                return;
            }
            Assert.Fail("hiçbir tohumda kural kopyalanmadı");
        }

        [Test] public void Continuing_a_save_neither_repeats_nor_loses_the_visit()
        {
            Open();
            int night = FirstVisit();
            g.Core.night = night;
            var evening = JsonUtility.ToJson(g.ToSave());

            void Load(string save)
            {
                g = Game.Open(Systems());
                g.Load(JsonUtility.FromJson<SaveFile>(save));
            }

            Night();
            var sentence = Heard().Count > 0 ? Heard().Single() : press.Fresh?.key;
            Assert.IsNotNull(sentence);
            var morning = JsonUtility.ToJson(g.ToSave());

            // sabah kaydından: cümle aynen durur, ikinci ziyaret olmaz
            Load(morning);
            Assert.AreEqual(sentence, press.Fresh?.key);
            Night();
            Assert.IsNull(rivals.Visitor);
            Assert.IsEmpty(Heard());

            // akşam kaydından: patron aynı gece yine gelir, cümle bir kere sıraya girer
            Load(evening);
            Assert.IsTrue(g.SkipNight());
            Assert.IsNotNull(rivals.Visitor);
            CollectionAssert.AreEqual(new[] { sentence }, Heard());
        }

        [Test] public void Nobody_comes_without_a_free_table()
        {
            Open(tables: 0);
            rivals.CallBoss();
            Night();
            Assert.IsNull(rivals.Visitor);

            Open(game: "slot");
            rivals.CallBoss();
            Night();
            Assert.IsNull(rivals.Visitor, "patron makinede değil masada oynar");

            Open();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            foreach (var t in shift.Sim.Plan.tables) t.seats = 0;
            Assert.IsFalse(rivals.CallBoss());
            g.CloseEarly();
            Assert.IsNull(rivals.Visitor);
            Assert.IsEmpty(Heard());
        }

        [Test] public void Closing_before_the_boss_arrives_means_no_visit()
        {
            Open();
            rivals.CallBoss();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            g.CloseEarly();
            Assert.IsNull(rivals.Visitor);
            Assert.IsEmpty(Heard());
        }

        [Test] public void A_raided_rival_does_not_visit()
        {
            Open();
            g.Core.night = FirstVisit();
            rivals.Data.raidNight = g.Night;
            rivals.Data.raided = "harbor";
            Night();
            Assert.IsNull(rivals.Visitor);
        }

        [Test] public void A_skipped_night_and_a_played_night_agree()
        {
            (District? who, string heard) Play(bool skip)
            {
                Open();
                rivals.CallBoss();
                if (skip) Assert.IsTrue(g.SkipNight()); else Make.PlayNight(g);
                return (rivals.Visitor, Heard().Single());
            }
            Assert.AreEqual(Play(true), Play(false));
        }
    }
}
