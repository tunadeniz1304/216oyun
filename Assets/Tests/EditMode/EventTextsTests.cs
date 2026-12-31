using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class EventTextsTests
    {
        static readonly string[] Instant = "1.1 1.2 1.4 1.5 1.6 2.1 2.2 2.5 4.1 4.3 5.2 6.2 6.3 7.5".Split(' ');
        static readonly string[] Cards = "1.3 1.7 2.6 2.8 3.1 3.2 3.3 3.4 3.5 5.1 5.3 5.4 5.5 6.1 6.4 6.5 6.6 6.7 6.8 7.1 7.2 7.3 7.4 8.1 8.2 8.3 8.4 8.5 8.6 8.7 8.8 8.9 9.1 9.2 9.3 9.4 9.6 9.8 9.9 9.10 9.11 9.12 10.1 10.2 10.3 11.1 11.2 11.3 12.1 12.2 13.1 13.2 13.3 13.4".Split(' ');

        static IEnumerable<EventText> AllCards => EventTexts.All.Where(e => !e.instant);

        // OLAYLAR.md sırası numara sırasıyla aynı
        [Test] public void All_68_events_and_nothing_else()
        {
            var want = Instant.Concat(Cards).OrderBy(x => int.Parse(x.Split('.')[0])).ThenBy(x => int.Parse(x.Split('.')[1])).ToArray();
            Assert.AreEqual(68, want.Length);
            CollectionAssert.AreEqual(want, EventTexts.All.Select(e => e.id).ToArray());
            foreach (var e in EventTexts.All) { Assert.AreEqual(Instant.Contains(e.id), e.instant, e.id); Assert.AreSame(e, EventTexts.Get(e.id)); Assert.IsNotEmpty(e.title, e.id); }
        }

        [TestCase("2.3")] [TestCase("2.4")] [TestCase("2.7")] [TestCase("4.2")] [TestCase("5.6")] [TestCase("9.5")] [TestCase("9.7")]
        public void Shelved_events_are_missing(string id) => Assert.Throws<KeyNotFoundException>(() => EventTexts.Get(id));

        [TestCase("1.3", 3)] [TestCase("1.7", 3)] [TestCase("2.6", 3)] [TestCase("2.8", 3)] [TestCase("3.1", 3)] [TestCase("3.2", 4)] [TestCase("3.3", 2)] [TestCase("3.4", 3)] [TestCase("3.5", 2)]
        [TestCase("5.1", 2)] [TestCase("5.3", 3)] [TestCase("5.4", 3)] [TestCase("5.5", 3)] [TestCase("6.1", 3)] [TestCase("6.4", 5)] [TestCase("6.5", 3)] [TestCase("6.6", 2)] [TestCase("6.7", 2)] [TestCase("6.8", 2)]
        [TestCase("7.1", 3)] [TestCase("7.2", 4)] [TestCase("7.3", 2)] [TestCase("7.4", 2)] [TestCase("8.1", 3)] [TestCase("8.2", 4)] [TestCase("8.3", 3)] [TestCase("8.4", 2)] [TestCase("8.5", 2)] [TestCase("8.6", 2)] [TestCase("8.7", 2)] [TestCase("8.8", 3)] [TestCase("8.9", 3)]
        [TestCase("9.1", 4)] [TestCase("9.2", 3)] [TestCase("9.3", 2)] [TestCase("9.4", 2)] [TestCase("9.6", 2)] [TestCase("9.8", 3)] [TestCase("9.9", 4)] [TestCase("9.10", 2)] [TestCase("9.11", 3)] [TestCase("9.12", 3)]
        [TestCase("10.1", 3)] [TestCase("10.2", 3)] [TestCase("10.3", 3)]
        [TestCase("11.1", 3)] [TestCase("11.2", 3)] [TestCase("11.3", 3)] [TestCase("12.1", 2)] [TestCase("12.2", 2)]
        [TestCase("13.1", 2)] [TestCase("13.2", 2)] [TestCase("13.3", 2)] [TestCase("13.4", 2)]
        public void Cards_have_2_to_4_complete_options(string id, int count)
        {
            var e = EventTexts.Get(id);
            Assert.AreEqual(count, e.options.Length);
            Assert.AreEqual(count, e.options.Select(o => o.key).Distinct().Count());
            foreach (var o in e.options) { Assert.IsNotEmpty(o.key); Assert.IsNotEmpty(o.label); Assert.IsNotEmpty(o.result); Assert.AreSame(o, e.Option(o.key)); }
            Assert.Throws<KeyNotFoundException>(() => e.Option("nothing"));
        }

        [Test] public void Instants_have_hint_and_both_endings()
        {
            foreach (var e in EventTexts.All.Where(e => e.instant))
            {
                Assert.IsNotEmpty(e.hint, e.id); Assert.IsNotEmpty(e.solved, e.id);
                if (e.id == "6.3") Assert.IsNull(e.missed); else Assert.IsNotEmpty(e.missed, e.id);
            }
        }

        [Test] public void Repeating_cards_have_different_intros()
        {
            foreach (var e in AllCards)
            {
                if (EventCalendar.Story.Contains(e.id)) { CollectionAssert.AllItemsAreUnique(e.intros); continue; } // bir kere gelir, cümlesini önceki seçim belirler
                int want = e.id switch { "9.6" or "9.9" => 1, "5.3" => 6, _ => 3 };
                Assert.AreEqual(want, e.intros.Distinct().Count(), e.id); Assert.AreEqual(want, e.intros.Length, e.id);
                Assert.AreEqual(e.intros[0], e.Intro(0), e.id);
                if (want == 1) { Assert.AreEqual(e.intros[0], e.Intro(4), e.id); continue; }
                for (int i = 1; i <= 6; i++) { Assert.AreNotEqual(e.intros[0], e.Intro(i), e.id); Assert.AreNotEqual(e.Intro(i - 1), e.Intro(i), e.id); }
            }
        }

        [TestCase("5.4", "bribe")] [TestCase("5.4", "backdoor")] [TestCase("5.5", "bribe")] [TestCase("7.1", "haggle")] [TestCase("2.8", "haggle")] [TestCase("2.8", "buy")] [TestCase("8.4", "accept")] [TestCase("6.6", "accept")] [TestCase("6.4", "onemore")] [TestCase("6.8", "accept")] [TestCase("7.2", "hand")] [TestCase("8.8", "quiet")] [TestCase("11.2", "double")] [TestCase("11.3", "bribe")] [TestCase("11.3", "bluff")]
        public void Chance_options_have_a_fail_line(string id, string key) => Assert.IsNotEmpty(EventTexts.Get(id).Option(key).fail);

        [Test] public void Only_chance_options_have_a_fail_line() => Assert.AreEqual(19, AllCards.Sum(e => e.options.Count(o => o.fail != null)));

        [TestCase("3.2", "police")] [TestCase("5.4", "backdoor")] [TestCase("5.5", "books")] [TestCase("7.1", "resist")] [TestCase("7.2", "bouncer")] [TestCase("11.1", "vip")]
        public void Conditional_options_say_why(string id, string key) => Assert.IsNotEmpty(EventTexts.Get(id).Option(key).needs);

        [Test] public void Only_conditional_options_say_why() => Assert.AreEqual(6, AllCards.Sum(e => e.options.Count(o => o.needs != null)));

        static void Check(string id, string text, int max)
        {
            if (text == null) return;
            string at = $"{id}: {text}";
            Assert.LessOrEqual(text.Length, max, at);
            Assert.LessOrEqual(Regex.Matches(text, @"[.!?…]+(?=\s|$)").Count, 2, at);
            var rest = Regex.Replace(text, "Kara Necmi|Haydar|Rıza|Hasan Amca|Altın Saray|Kadife Kulüp|Liman Kahvesi|Liman", "");
            Assert.AreEqual(-1, rest.IndexOfAny("çğıöşüÇĞİÖŞÜ".ToCharArray()), at);
            Assert.IsFalse(Regex.IsMatch(Regex.Replace(text, @"\{(name|rival|cost|odds|loss)\}", ""), @"[{}$0-9'""]"), at);
        }

        /// Oyuncunun parasının tek adı var: Cash (#415). Necmi kendi ağzıyla konuşabilir, "Steel safe" eşya adıdır.
        [Test] public void The_money_is_always_called_cash()
        {
            foreach (var e in EventTexts.All)
            {
                var said = new[] { e.title, e.hint, e.solved, e.missed }.Concat(e.speaker == Speaker.Necmi || e.instant ? new string[0] : e.intros).Concat(e.instant ? new string[0] : e.options.SelectMany(o => new[] { o.label, o.result, o.fail, o.needs }));
                foreach (var t in said) if (t != null) Assert.IsFalse(Regex.IsMatch(t, @"\b(till|the safe|empty safe)\b", RegexOptions.IgnoreCase), $"{e.id}: {t}");
            }
        }

        [Test] public void Texts_are_short_English()
        {
            foreach (var e in EventTexts.All)
            {
                Check(e.id, e.title, 120); Check(e.id, e.hint, 60); Check(e.id, e.solved, 120); Check(e.id, e.missed, 120);
                if (e.instant) continue;
                foreach (var t in e.intros) Check(e.id, t, 120);
                foreach (var o in e.options) { Check(e.id, o.label, 28); Check(e.id, o.result, 120); Check(e.id, o.fail, 120); Check(e.id, o.needs, 120); }
            }
            foreach (Speaker s in Enum.GetValues(typeof(Speaker))) { Assert.IsNotEmpty(EventTexts.Name(s)); Check(s.ToString(), EventTexts.Name(s), 28); }
        }
    }
}
