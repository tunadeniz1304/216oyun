using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Gazetenin kuralları: ne zaman çıkar, ne yazar.
    public class PressTests
    {
        Game g;
        Press press;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        /// 1. mekânda birinci gündüz. night: her gecenin sonunda çağrılır.
        void Open(Action<int> night = null)
        {
            press = new Press();
            g = Make.Day(new Probe { onEnd = _ => night?.Invoke(g.Night) }, new Moving(), press);
        }
        void Pass(int nights = 1) { for (int i = 0; i < nights; i++) { g.SkipNight(); g.NextDay(); } }
        static int Most(IReadOnlyList<int> mornings) => mornings.Count == 0 ? 0 : mornings.Max(m => mornings.Count(n => n >= m && n < m + 10));

        [Test] public void The_opening_is_in_the_paper_the_next_morning()
        {
            Open();
            Assert.IsNull(press.Fresh, "ilk gün gazete yok");
            Pass();
            Assert.AreEqual(NewsTexts.QuietOpening(1), press.Fresh?.key);
            Assert.AreEqual(2, press.Fresh.morning);
            press.Read();
            Pass();
            Assert.IsNull(press.Fresh, "olaysız gecenin sabahında gazete yok");
        }

        [Test] public void A_new_venue_always_gets_its_paper()
        {
            Open(n => { press.Tell(NewsTexts.Raid); press.Tell(NewsTexts.Interview); });
            Pass(9);
            foreach (int tier in new[] { 2, 3 })
            {
                g.OpenMap();
                Assert.IsTrue(g.MoveIn(new VenueData { tier = tier, name = VenueDefs.Of(tier).name, hall = new LayoutData() }, 0));
                Pass();
                Assert.AreEqual(NewsTexts.QuietOpening(tier), press.Fresh?.key);
            }
        }

        [Test] public void Ten_nights_never_bring_more_than_four_papers()
        {
            Open(n => { foreach (var s in NewsTexts.All) if (!s.key.StartsWith("opening")) press.Tell(s.key, "Kadife Kulüp"); });
            Pass(60);
            Assert.LessOrEqual(Most(press.Printed), PressNumbers.Most);
            Assert.Greater(press.Printed.Count, 15, "haber varken gazete de çıkmalı");
        }

        [Test] public void Ordinary_news_leaves_room_between_papers()
        {
            Open(n => press.Tell(NewsTexts.Brawl));
            Pass(40);
            for (int i = 1; i < press.Printed.Count; i++) Assert.GreaterOrEqual(press.Printed[i] - press.Printed[i - 1], PressNumbers.Gap);
            Assert.LessOrEqual(Most(press.Printed), PressNumbers.Free);
        }

        [Test] public void The_same_headline_never_comes_twice_in_a_row()
        {
            foreach (var only in NewsTexts.All.Where(s => s.runs.Length > 1).Select(s => s.key).Append(null))
            {
                var heads = new List<string>();
                var dice = new System.Random(4);
                Open(n => press.Tell(only ?? NewsTexts.All[dice.Next(3, NewsTexts.All.Length)].key, "Kadife Kulüp"));
                for (int i = 0; i < 50; i++) { Pass(); if (press.Fresh is { } p) { heads.Add(p.head); press.Read(); } }
                Assert.Greater(heads.Count, 5, only);
                for (int i = 1; i < heads.Count; i++) Assert.AreNotEqual(heads[i - 1], heads[i], only);
            }
        }

        [Test] public void Big_news_does_not_wait_for_small_news()
        {
            Open(n => { if (n == 2) press.Tell(NewsTexts.Raid); });
            Pass(2);
            Assert.AreEqual(NewsTexts.Raid, press.Fresh?.key, "açılıştan bir gece sonra da basılır");
        }

        [Test] public void The_biggest_story_wins_and_small_ones_get_old()
        {
            Open(n => { if (n != 5) return; press.Tell(NewsTexts.Brawl); press.Tell(NewsTexts.Raid); press.Tell(NewsTexts.Notice); });
            Pass(5);
            Assert.AreEqual(NewsTexts.Raid, press.Fresh?.key);
            press.Read();
            Pass(6);
            Assert.AreEqual(2, press.Printed.Count, "eskiyen haber sonradan basılmaz");
        }

        [Test] public void A_promised_story_waits_for_its_turn()
        {
            Open(n => { if (n == 1) press.Tell(NewsTexts.Interview); });
            Pass();
            Assert.AreEqual(NewsTexts.QuietOpening(1), press.Fresh?.key);
            Pass();
            Assert.AreEqual(NewsTexts.Interview, press.Fresh?.key);
        }

        [Test] public void An_unread_paper_survives_a_reload_and_a_read_one_does_not_come_back()
        {
            Open();
            Pass();
            var head = press.Fresh.head;
            Reload();
            Assert.AreEqual(head, press.Fresh?.head);
            press.Read();
            Reload();
            Assert.IsNull(press.Fresh);

            void Reload()
            {
                var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
                press = new Press();
                g = Game.Open(new Probe(), new Moving(), press);
                g.Load(save);
            }
        }

        [Test] public void A_raid_and_a_rival_raid_become_news()
        {
            Open(n => { if (n == 5) g.Count(Police.Counter); });
            Pass(5);
            Assert.AreEqual(NewsTexts.Raid, press.Fresh?.key);
            Assert.AreEqual("Police visit the back room, leave empty-handed", press.Fresh.head);
        }

        [Test] public void Number_one_is_news()
        {
            var goals = new Goals();
            press = new Press();
            g = Make.Day(goals, press);
            goals.Force(Goals.NumberOne);
            Pass();
            Assert.AreEqual(NewsTexts.NumberOne, press.Fresh?.key);
        }

        [Test] public void Every_story_is_one_short_paragraph_without_holes()
        {
            CollectionAssert.AllItemsAreUnique(NewsTexts.All.Select(s => s.key));
            foreach (var s in NewsTexts.All)
                foreach (var (head, text) in s.runs)
                {
                    string all = (head + text).Replace("{venue}", "").Replace("{Venue}", "").Replace("{rival}", "");
                    foreach (var t in new[] { head, text }) Assert.IsFalse(t.StartsWith("{venue}") || t.Contains(". {venue}"), "cümle başında {Venue}: " + t);
                    Assert.IsFalse(all.Contains("{") || all.Contains("}"), $"{s.key}: {head}");
                    Assert.IsFalse(LangCheck.IsTurkish(all), s.key);
                    Assert.LessOrEqual(head.Length, 48, head);
                    Assert.LessOrEqual(text.Length, 200, text);
                    Assert.IsFalse(text.Contains("\n"), "tek paragraf: " + s.key);
                }
        }

        /// Bütün oyunla, kartlar cevaplanarak: ilk 10 gecede en çok 4 gazete, açılış ertesi sabah.
        [Test] public void The_real_game_prints_a_few_papers_in_ten_nights()
        {
            for (int seed = 1; seed <= 4; seed++)
            {
                g = Game.Open(Game.FindSystems());
                g.NewGame();
                g.Core.seed = seed;
                g.MoveIn(VenueDefs.Of(1).Make(), 1500);
                press = g.Find<Press>();
                var staff = g.Find<Staff>();
                var events = g.Find<Events>();
                var table = Catalog.Get("hilo").NewData();
                table.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(table);
                staff.Assign(staff.All[0], table.id);
                for (int night = 1; night <= 10; night++)
                {
                    g.Set(Stat.Cash, 9000, "test");
                    Answer();
                    if (!g.OpenNight()) g.SkipNight();
                    for (int i = 0; i < 1500 && g.Phase == Phase.Night; i++) { Answer(); g.Tick(.1f); }
                    Assert.AreEqual(Phase.Report, g.Phase, $"tohum {seed} gece {night}");
                    g.NextDay();
                    if (night == 1) Assert.AreEqual(NewsTexts.Opening(1, g.Find<NightShift>().Sim.Guests.Count), press.Fresh?.key);
                }
                Assert.LessOrEqual(press.Printed.Count, 4, $"tohum {seed}: {string.Join(", ", press.Printed)}");

                void Answer()
                {
                    events.Step();
                    while (events.Card != null)
                    {
                        if (events.Card.result == null && !events.Card.stuck) events.Pick(events.Card.choices.First(c => c.why == null).key);
                        events.Continue();
                        events.Step();
                    }
                }
            }
        }
    }

    /// 9.2 gazeteci ve telefonla gelen kartlar.
    public class ReporterTests
    {
        Game g;
        Events events;
        Press press;
        CityNights city;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Open(int tier = 2)
        {
            events = new Events(new ReporterEvent());
            press = new Press();
            city = new CityNights();
            g = Make.Map(events, press, city);
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, 5000, "test");
            Assert.IsNull(events.Try("9.2"));
        }
        void Answer(string key) { events.Pick(key); events.Continue(); }
        float Interview => g.Explain(Mod.Demand).SingleOrDefault(l => l.why == "Interview")?.times ?? 1;

        [Test] public void An_interview_brings_guests_for_three_nights_and_heat()
        {
            Open();
            Answer("interview");
            Assert.AreEqual(CityTuning.InterviewHeat, g.Get(Stat.Heat));
            Assert.AreEqual(5000, g.Cash);
            Assert.AreEqual(1, Interview, "gazete daha çıkmadı");
            for (int i = 0; i < 3; i++)
            {
                g.SkipNight();
                g.NextDay();
                Assert.AreEqual(CityTuning.InterviewDemand, Interview, .001f, $"{i + 1}. gece");
            }
            g.SkipNight();
            g.NextDay();
            Assert.AreEqual(1, Interview);
        }

        [Test] public void The_interview_is_printed_the_next_morning()
        {
            Open();
            g.Venue.opened = 1; // açılış gecesi geçmiş
            g.SkipNight(); g.NextDay(); g.SkipNight(); g.NextDay();
            events.Try("9.2");
            if (events.Card == null) { Assert.IsTrue(events.Open("9.2")); }
            Answer("interview");
            g.SkipNight();
            g.NextDay();
            Assert.AreEqual(NewsTexts.Interview, press.Fresh?.key);
        }

        [Test] public void Silence_costs_money_and_nothing_is_written()
        {
            Open();
            Answer("silence");
            Assert.AreEqual(5000 - CityTuning.Hush[1], g.Cash);
            Assert.AreEqual(0, g.Get(Stat.Heat));
            Assert.AreEqual(0, press.Data.heard.Count);
        }

        [Test] public void The_door_costs_reputation()
        {
            Open();
            float before = g.Get(Stat.Reputation);
            Answer("door");
            Assert.AreEqual(before - CityTuning.DoorReputation, g.Get(Stat.Reputation));
            Assert.AreEqual(NewsTexts.NoComment, press.Data.heard.Single().key);
        }

        [Test] public void The_effect_stays_in_the_old_venue()
        {
            Open();
            Answer("interview");
            g.OpenMap();
            g.MoveIn(Make.Room(3), 0);
            g.SkipNight();
            g.NextDay();
            Assert.AreEqual(1, Interview);
        }

        [Test] public void Reporters_come_from_the_second_venue_on() => Assert.AreEqual(2, new ReporterEvent().MinTier);

        [Test] public void Rival_bosses_call_and_everyone_else_comes_in_person()
        {
            var all = new Events();
            foreach (var t in EventTexts.All)
                if (all.Find(t.id) is CardEvent c) Assert.AreEqual(t.id is "8.1" or "8.2" or "8.3" or "8.4" or "8.5" or "8.7", c.Phone, t.id);
        }

        [Test] public void A_notice_against_the_rumour_is_printed()
        {
            events = new Events(new CheatRumourEvent());
            press = new Press();
            g = Make.Map(events, press, new Rivals());
            g.MoveIn(Make.Room(2), 0);
            g.Set(Stat.Cash, 5000, "test");
            Assert.IsNull(events.Try("8.2"));
            Answer("notice");
            Assert.AreEqual(NewsTexts.Notice, press.Data.heard.Single().key);
        }
    }

    /// Altı büyük anın yazıları ve kadrosu. Oynanışını Anlatım Galerisi gezer.
    public class MomentsTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;

        [SetUp] public void Up()
        {
            Game.Close();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            var g = Game.Open(Game.FindSystems());
            g.NewGame();
            g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            world.Apply(g.Venue.hall, false);
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        [Test] public void There_are_six_short_scenes()
        {
            var scenes = Moments.All.Select(m => m.make()).ToList();
            CollectionAssert.AreEquivalent(new[] { "opening-1", "opening-2", "opening-3", "raid", "seizure", "number-one" }, scenes.Select(s => s.key));
            foreach (var s in scenes)
            {
                Assert.That(s.beats.Count(b => b.who != null), Is.InRange(2, 4), s.key + ": 2-4 replik");
                Assert.That(s.beats.Sum(b => b.seconds), Is.InRange(6, 12), s.key + " kısa olmalı");
                Assert.AreEqual(1, s.beats.Count(b => b.photo != null), s.key + ": gazeteye tek kare");
                Assert.IsNotNull(NewsTexts.Of(s.beats.Single(b => b.photo != null).photo), s.key);
                foreach (var b in s.beats)
                {
                    Assert.LessOrEqual(b.line.Length, 80, b.line);
                    foreach (var t in new[] { b.who, b.small, b.line }) Assert.IsFalse(LangCheck.IsTurkish(t), t);
                }
            }
        }

        [Test] public void The_opening_names_its_venue()
        {
            foreach (var v in VenueDefs.All) Assert.AreEqual(v.name, Moments.Opening(v).beats[0].line);
        }

        /// Üçü de aynı sahnedir; kumarhanede üstüne konfeti ve kıyının eski patronu eklenir.
        [Test] public void The_casino_opens_bigger_than_the_others()
        {
            var scenes = VenueDefs.All.Select(Moments.Opening).ToList();
            CollectionAssert.AreEqual(new[] { false, false, true }, scenes.Select(s => s.confetti));
            CollectionAssert.AreEqual(new[] { 3, 3, 4 }, scenes.Select(s => s.beats.Count));
            CollectionAssert.AreEqual(new[] { false, false, true }, scenes.Select(s => s.beats.Any(b => b.who == EventTexts.Name(Speaker.PalaceBoss))));
            Assert.AreEqual(scenes[0].beats[^1].line, scenes[2].beats[^1].line, "kapılar aynı sözle açılır");
        }

        [Test] public void The_bank_and_the_shark_speak_for_themselves()
        {
            string Who(params Lender[] came) => Moments.Seizure(came).beats[^1].who;
            Assert.AreEqual("Rıza", Who(Lender.Shark));
            Assert.AreEqual("The bank", Who(Lender.Bank));
            Assert.AreEqual("Rıza", Who(Lender.Bank, Lender.Shark));
        }

        [Test] public void The_game_stands_still_during_a_scene()
        {
            try { Sim.Scene = true; Assert.AreEqual(0, Sim.Dt); }
            finally { Sim.Scene = false; }
        }
    }
}
