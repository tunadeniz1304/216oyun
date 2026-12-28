using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Gazetenin "Tonight" satırı (#841): ne yazar, ne değiştirir, ne kadar doğru çıkar.
    public class TomorrowNewsTests
    {
        Game g; Press press; Events events;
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

        GameSystem[] Systems() => new GameSystem[] { new Moving(), new NightShift(), new Police(), events = new Events(new RobberyEvent()), press = new Press() };

        void Open(int seed = 7, int night = 1)
        {
            g = Make.Map(Systems());
            g.Core.seed = seed;
            g.MoveIn(Make.Room(), 0);
            g.Core.night = night;
            g.Set(Stat.Cash, 5000, "test");
        }

        void Say(string key, bool real = true) => press.Data.tonight = new Press.Tip { key = key, night = g.Night, real = real };

        /// Açılış gecesini geçer: ertesi sabah gazete ve satırı vardır.
        void Morning() { Assert.IsTrue(g.SkipNight()); g.NextDay(); }

        (float guests, float drinks, float robbery, float pulls) Values() => (g.Value(Mod.Demand), g.Value(Mod.DrinkIncome), g.Value(Press.RobberyTimes),
            g.Value(Tycoon.Guests.PullOf(GuestType.Local)) + g.Value(Tycoon.Guests.PullOf(GuestType.Tourist)) + g.Value(Tycoon.Guests.PullOf(GuestType.Gambler)));

        [Test] public void Every_line_is_short_and_changes_something()
        {
            Assert.That(NewsTexts.Tonights.Count(t => t.key != NewsTexts.Vault), Is.InRange(8, 10));
            CollectionAssert.AllItemsAreUnique(NewsTexts.Tonights.Select(t => t.key));
            Open();
            var plain = Values();
            foreach (var news in NewsTexts.Tonights)
            {
                Assert.LessOrEqual(news.text.Length, 60, news.text);
                Assert.IsFalse(LangCheck.IsTurkish(news.text), news.text);
                Say(news.key);
                if (news.crew) Assert.Greater(press.Crew, 0, "etkisi grubun kendisidir (#915)");
                else Assert.AreNotEqual(plain, Values(), news.key);
            }
        }

        [Test] public void The_effect_lasts_for_that_night_only()
        {
            Open();
            var plain = Values();
            foreach (var news in NewsTexts.Tonights)
            {
                Say(news.key);
                var changed = Values();
                g.Core.night++;
                Assert.IsNull(press.Tonight);
                Assert.AreEqual(plain, Values(), news.key);
                g.Core.night--;
                Assert.AreEqual(changed, Values());
                Say(news.key, false);
                Assert.AreEqual(plain, Values(), "doğru çıkmayan haberin etkisi yok");
            }
        }

        [Test] public void The_line_comes_with_the_morning_paper()
        {
            Open();
            Assert.IsNull(press.Tonight, "gazetesiz sabah");
            Morning();
            Assert.IsNotNull(press.Fresh);
            Assert.IsNotNull(press.Tonight);
            press.Read();
            Morning();
            Assert.IsNull(press.Fresh);
            Assert.IsNull(press.Tonight);
        }

        [Test] public void Most_lines_come_true_and_the_vault_hint_is_never_false()
        {
            int lines = 0, real = 0, vault = 0;
            for (int seed = 0; seed < 400; seed++)
            {
                Open(seed, PoliceNumbers.SafeNights + 1);
                g.Venue.opened = g.Night;
                Morning();
                Assert.IsNotNull(press.Tonight);
                if (press.Tonight.key == NewsTexts.Vault) { vault++; Assert.IsTrue(press.Data.tonight.real); continue; }
                lines++;
                if (press.Data.tonight.real) real++;
            }
            Assert.That(real / (float)lines, Is.InRange(.7f, .9f));
            Assert.That(vault / 400f, Is.InRange(.1f, .3f));
        }

        [Test] public void No_vault_hint_while_no_robber_can_come()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                Open(seed);
                Morning(); // 2. gece: soyguncu daha gelmez
                Assert.AreNotEqual(NewsTexts.Vault, press.Tonight.key);
            }
        }

        [Test] public void The_vault_hint_raises_the_chance_without_making_it_certain()
        {
            int Came(bool hint)
            {
                int came = 0;
                for (int seed = 0; seed < 200; seed++)
                {
                    Open(seed, PoliceNumbers.SafeNights + 1);
                    if (hint) Say(NewsTexts.Vault);
                    Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                    for (int i = 0; i < 62 && g.Phase == Phase.Night; i++)
                    {
                        g.Tick(1);
                        if (events.Lives.Any(e => e.what is RobberyEvent)) { came++; break; }
                    }
                }
                return came;
            }

            Open(night: PoliceNumbers.SafeNights + 1);
            float risk = RobberyEvent.Risk(g);
            Say(NewsTexts.Vault);
            Assert.Greater(RobberyEvent.Risk(g), risk);
            Assert.Less(RobberyEvent.Risk(g), 1);

            int plain = Came(false), hinted = Came(true);
            Assert.Greater(hinted, plain);
            Assert.Less(hinted, 100);
        }

        [Test] public void Loading_a_save_gives_the_same_line()
        {
            Open();
            var evening = JsonUtility.ToJson(g.ToSave());
            Morning();
            var first = JsonUtility.ToJson(press.Data.tonight);
            var morning = JsonUtility.ToJson(g.ToSave());

            void Load(string save)
            {
                g = Game.Open(Systems());
                g.Load(JsonUtility.FromJson<SaveFile>(save));
            }

            Load(morning);
            Assert.AreEqual(first, JsonUtility.ToJson(press.Data.tonight));
            Load(evening);
            Morning();
            Assert.AreEqual(first, JsonUtility.ToJson(press.Data.tonight));
        }

        [Test] public void An_old_save_loads_without_a_line()
        {
            Open();
            var save = g.ToSave();
            save.systems.Find(s => s.id == press.Id).json = "{\"printed\":[1],\"fresh\":false}";
            g = Game.Open(Systems());
            g.Load(save);
            Assert.IsNull(press.Tonight);
            CollectionAssert.AreEqual(new List<int> { 1 }, press.Printed);
            Assert.AreEqual(1, g.Value(Mod.Demand));
        }
    }
}
