using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Rakip son davranışı hatırlar, giden krupiye onun salonunda çalışır, 8.2'de "Prove it" (#840).
    public class RivalMemoryTests
    {
        static readonly District[] all = { District.Harbor, District.Market, District.Coast };
        Game g; Events events; Staff staff; Rivals rivals; Press press;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        GameSystem[] Systems() => new GameSystem[]
        {
            staff = new Staff(), rivals = new Rivals(), press = new Press(),
            events = new Events(new PriceCutEvent(), new CheatRumourEvent(), new PoachEvent(), new WeekBetEvent(), new FreeTeaEvent(), new RivalRaidEvent(), new RivalShowEvent())
        };

        void Open(int tier = 2, int seed = 1234)
        {
            g = Make.Map(Systems());
            g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, 50000, "test");
            foreach (var s in new[] { Stat.Reputation, Stat.Heat, Stat.Trust }) g.Set(s, 50, "test");
        }

        void Show(string id) => Assert.IsNull(events.Try(id), id);
        void Answer(string key) { events.Pick(key); if (events.Card != null) events.Continue(); }
        Feeling Feels(District d) => rivals.Of(d).Feeling;
        string Line(string id, int times = 0) => ((CardEvent)events.Find(id)).Intro(times);

        Worker Dealer(string name = "Selim", int hired = 0)
        {
            var w = staff.ForceHire(Role.Dealer);
            (w.name, w.hired) = (name, hired);
            staff.AddSkill(w, 4 - w.skill);
            return w;
        }

        // ---------- tavır ----------
        [Test] public void A_new_rival_is_cold_and_talks_as_always()
        {
            Open();
            foreach (var d in all) Assert.AreEqual(Feeling.Cold, Feels(d));
            Assert.AreEqual(EventTexts.Get("8.1").Intro(0), Line("8.1"));
            Assert.IsNull(EventTexts.Greeting(District.Market, Feeling.Cold, 0));
        }

        [TestCase("8.1", "sabotage", Feeling.Hostile)] [TestCase("8.1", "cut", Feeling.Cold)] [TestCase("8.1", "advertise", Feeling.Cold)]
        [TestCase("8.2", "rumour", Feeling.Hostile)] [TestCase("8.2", "notice", Feeling.Cold)] [TestCase("8.2", "ignore", Feeling.Cold)] [TestCase("8.2", "prove", Feeling.Cold)]
        [TestCase("8.3", "threaten", Feeling.Hostile)] [TestCase("8.3", "let", Feeling.Friendly)] [TestCase("8.3", "counter", Feeling.Cold)]
        public void The_last_deed_decides_only_the_local_rival(string id, string key, Feeling want)
        {
            Open();
            Dealer();
            Show(id);
            Answer(key);
            foreach (var d in all) Assert.AreEqual(d == District.Market ? want : Feeling.Cold, Feels(d), d.ToString());
        }

        [TestCase("open", Feeling.Hostile)] [TestCase("quiet", Feeling.Friendly)]
        public void Taking_their_guests_on_a_raid_night_makes_an_enemy(string key, Feeling want)
        {
            Open();
            Show("8.6");
            Answer(key);
            Assert.AreEqual(want, Feels(Rivals.DistrictOf(rivals.Data.raided)));
        }

        [Test] public void Taking_the_bet_is_friendly()
        {
            Open();
            var d = rivals.Closest();
            Show("8.4");
            Answer("accept");
            Assert.AreEqual(Feeling.Friendly, Feels(d));
        }

        [Test] public void The_first_sentence_of_the_next_card_tells_the_feeling()
        {
            Open();
            Show("8.1");
            Answer("sabotage");
            Show("8.2");
            StringAssert.StartsWith(EventTexts.Greeting(District.Market, Feeling.Hostile, 0), events.Card.line);
            Answer("ignore");
            rivals.Remember(District.Market, true);
            StringAssert.StartsWith(EventTexts.Greeting(District.Market, Feeling.Friendly, 0), Line("8.2"));
            Assert.AreEqual(EventTexts.Get("8.6").Intro(0), Line("8.6"), "haberi personel verir");
            StringAssert.StartsWith("Evening, old friend", Line("8.5"), "Liman'ın tavrı ayrı");
        }

        [Test] public void Only_the_words_change_never_the_numbers()
        {
            Open();
            Show("8.1");
            string Numbers() => string.Join("|", events.Card.choices.Select(c => $"{c.key} {c.cost} {c.note} {string.Join(",", (c.effects ?? new StatChange[0]).Select(x => x.stat + " " + x.amount))}"));
            string cold = Numbers();
            events.Pick("cut");
            events.Continue();
            rivals.Data.cutNight = 0;
            g.Set(Stat.Cash, 50000, "test");
            rivals.Remember(District.Market, false);
            Show("8.1");
            Assert.AreEqual(cold, Numbers());
        }

        // ---------- giden krupiye ----------
        [Test] public void A_fired_dealer_works_for_the_local_rival_and_is_named_on_its_cards()
        {
            Open();
            staff.Fire(Dealer());
            Assert.AreEqual("Selim", rivals.DealersAt(District.Market).Single().name);
            Assert.IsEmpty(rivals.DealersAt(District.Coast));
            StringAssert.Contains("Selim", Line("8.1", 0));
            StringAssert.Contains("Selim", Line("8.2", 1));
            StringAssert.DoesNotContain("Selim", Line("8.5"));
            Assert.AreEqual(1, Regex.Matches(Line("8.3"), "Selim").Count, "ad bir kez geçer"); StringAssert.Contains("Selim works for us now", Line("8.3"));
        }

        [Test] public void Others_and_one_day_hires_do_not_join_the_rival()
        {
            Open();
            var waiter = staff.ForceHire(Role.Waiter);
            waiter.hired = 0;
            staff.Fire(waiter);
            staff.Fire(Dealer("Nil", g.Night));
            Assert.IsEmpty(rivals.Data.dealers);
            for (int i = 0; i < 2; i++) { StringAssert.DoesNotContain("Nil", Line("8.3", i)); StringAssert.DoesNotContain(waiter.name, Line("8.3", i)); StringAssert.DoesNotContain("works for us now", Line("8.3", i)); }
        }

        [Test] public void The_poached_dealer_goes_too_and_is_forgotten_when_back()
        {
            Open();
            var w = Dealer("Selim", g.Night);
            Show("8.3");
            Answer("let");
            Assert.AreEqual(1, rivals.DealersAt(District.Market).Count);
            Dealer();
            Assert.IsEmpty(rivals.DealersAt(District.Market));
            Assert.IsNull(rivals.Gossip(District.Market, 0));
        }

        [Test] public void The_name_fades_from_the_cards_after_two_weeks_and_five_are_kept()
        {
            Open();
            for (int i = 0; i < 7; i++) staff.Fire(Dealer("Dealer" + i));
            Assert.AreEqual(RivalNumbers.DealersKept, rivals.Data.dealers.Count);
            Assert.AreEqual("Dealer6", rivals.Gossip(District.Market, 0));
            g.Core.night += RivalNumbers.MentionNights;
            Assert.IsNull(rivals.Gossip(District.Market, 0));
            Assert.AreEqual(5, rivals.DealersAt(District.Market).Count, "salonda çalışmayı sürdürür");
        }

        [Test] public void The_paper_writes_the_name()
        {
            Open();
            staff.Fire(Dealer());
            g.SkipNight();
            press.Data.heard.RemoveAll(h => h.key != NewsTexts.Dealer);
            press.Data.printed.Clear();
            g.NextDay();
            Assert.AreEqual(NewsTexts.Dealer, press.Fresh?.key);
            StringAssert.Contains("Selim", press.Fresh.head + press.Fresh.text);
            StringAssert.Contains(Rivals.Name(District.Market), press.Fresh.head + press.Fresh.text);
            StringAssert.DoesNotContain("{", press.Fresh.head + press.Fresh.text);
        }

        // ---------- 8.2 Prove it ----------
        [Test] public void The_chance_is_on_the_button_and_follows_trust()
        {
            Open();
            Assert.AreEqual(.5f, RivalNumbers.ProveChance(50), .001f);
            Assert.AreEqual((.2f, .8f), (RivalNumbers.ProveChance(0), RivalNumbers.ProveChance(100)));
            Assert.AreEqual(.5f, ((CardEvent)events.Find("8.2")).Chance("prove"));
            Assert.IsNull(((CardEvent)events.Find("8.2")).Chance("notice"));
        }

        [Test] public void A_lie_costs_the_rival_and_the_truth_costs_us()
        {
            int won = 0, lost = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                Open(2, seed);
                float theirs = rivals.Of(District.Market).reputation, trust = g.Get(Stat.Trust);
                Show("8.2");
                events.Pick("prove");
                float ours = g.Get(Stat.Reputation) - 50, them = rivals.Of(District.Market).reputation - theirs;
                var option = EventTexts.Get("8.2").Option("prove");
                if (ours == 0) { won++; Assert.AreEqual(RivalNumbers.ProveReputation, them, .001f); Assert.AreEqual(option.result.Replace("{rival}", "Kadife Kulüp"), events.Card.result); }
                else { lost++; Assert.AreEqual(RivalNumbers.ProveShame, ours, .001f); Assert.AreEqual(0, them, .001f); Assert.AreEqual(option.fail.Replace("{rival}", "Kadife Kulüp"), events.Card.result); }
                Assert.AreEqual(trust, g.Get(Stat.Trust));
                Game.Close();
            }
            Assert.That(won, Is.InRange(10, 30));
            Assert.Greater(lost, 0);
        }

        // ---------- kayıt ve yazı ----------
        [TestCase(false)] [TestCase(true)]
        public void The_memory_is_saved_and_old_saves_start_cold(bool old)
        {
            Open();
            rivals.Remember(District.Market, false);
            staff.Fire(Dealer());
            var file = g.ToSave();
            var saved = file.systems.Single(s => s.id == "Rivals");
            StringAssert.Contains("\"feeling\":-1", saved.json);
            if (old) saved.json = Regex.Replace(Regex.Replace(saved.json, @",""feeling"":-?\d+", ""), @",""dealers"":\[[^\]]*\]", "");
            Game.Close();
            g = Game.Open(Systems());
            g.Load(file);
            Assert.AreEqual(old ? Feeling.Cold : Feeling.Hostile, Feels(District.Market));
            Assert.AreEqual(old ? 0 : 1, rivals.DealersAt(District.Market).Count);
        }

        [Test] public void Greetings_are_short_and_all_different()
        {
            var lines = (from d in all from f in new[] { Feeling.Hostile, Feeling.Friendly } from t in new[] { 0, 1 } select EventTexts.Greeting(d, f, t)).ToList();
            CollectionAssert.AllItemsAreUnique(lines);
            foreach (var l in lines) { Assert.LessOrEqual(l.Length, 60, l); StringAssert.EndsWith(".", l); }
        }

        [Test] public void The_same_person_stands_in_the_rival_hall()
        {
            for (int look = 1; look <= 20; look++)
            {
                var w = new Worker { role = nameof(Role.Dealer), look = look };
                Assert.AreEqual(PersonCast.Of(w.MakeLook()), PersonCast.Of(RivalHall.LookOf(new FormerDealer { name = "Selim", look = look })));
            }
        }
    }
}
