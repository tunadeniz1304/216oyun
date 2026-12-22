using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Casino.Tests
{
    /// #308: 43 olayın hepsi var, fazlası yok; kartlar oynanabilir; yazılar kısa ve İngilizce.
    public class EventTextsTests
    {
        static readonly string[] InstantIds = { "1.1", "1.2", "1.4", "1.5", "2.1", "2.2", "2.5", "4.1", "4.3", "5.2", "6.2", "6.3" };
        static readonly string[] CardIds =
        {
            "1.3", "2.6", "2.8", "3.1", "3.2", "3.3", "3.4", "3.5", "5.1", "5.3", "5.4", "5.5", "6.1", "6.4", "6.5", "6.6", "6.7",
            "7.1", "7.2", "7.3", "8.1", "8.2", "8.3", "8.4", "8.5", "8.6", "9.1", "9.2", "9.3", "9.4", "9.6",
        };

        static IEnumerable<EventTexts.Entry> Of(EventTexts.Kind k) => EventTexts.All.Where(e => e.kind == k);

        /// Ekranda görünen her yazı, nerede olduğuyla.
        static IEnumerable<(string where, string text)> Texts()
        {
            foreach (EventTexts.Speaker s in Enum.GetValues(typeof(EventTexts.Speaker))) yield return (s.ToString(), EventTexts.Name(s));
            foreach (var e in EventTexts.All)
            {
                foreach (var t in new[] { e.title, e.hint, e.solved, e.missed }.Concat(e.intros)) if (t != null) yield return (e.id, t);
                foreach (var o in e.options) foreach (var t in new[] { o.label, o.result, o.fail, o.needs, o.laterGood, o.laterBad }) if (t != null) yield return (e.id + "/" + o.key, t);
            }
        }

        [Test]
        public void Listede43OlayVarFazlasiYok()
        {
            CollectionAssert.AreEquivalent(InstantIds, Of(EventTexts.Kind.Instant).Select(e => e.id));
            CollectionAssert.AreEquivalent(CardIds, Of(EventTexts.Kind.Card).Select(e => e.id));
            Assert.AreEqual(43, EventTexts.All.Count);
            foreach (var e in EventTexts.All) Assert.AreSame(e, EventTexts.Get(e.id));
        }

        [Test]
        public void HerKartta2Ile4SecenekVar()
        {
            foreach (var e in Of(EventTexts.Kind.Card))
            {
                Assert.That(e.options.Length, Is.InRange(2, 4), e.id);
                Assert.That(e.options.Select(o => o.key), Is.Unique, e.id);
                foreach (var o in e.options)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(o.label) || string.IsNullOrWhiteSpace(o.result), e.id + "/" + o.key);
                    Assert.AreEqual(o.laterGood == null, o.laterBad == null, e.id + "/" + o.key);
                    Assert.AreSame(o, e[o.key]);
                }
            }
        }

        [Test]
        public void AnlikOlaydaIpucuVeSonucVar()
        {
            foreach (var e in Of(EventTexts.Kind.Instant))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(e.hint) || string.IsNullOrWhiteSpace(e.solved), e.id);
                Assert.AreEqual(e.id == "6.3", e.missed == null, e.id + ": yalnız jackpot kendiliğinden çözülür");
                Assert.IsEmpty(e.options, e.id);
            }
        }

        [Test]
        public void TekrarGelenKartinUcGirisiVarVeSirayaGirer()
        {
            foreach (var e in Of(EventTexts.Kind.Card))
            {
                Assert.AreEqual(e.id == "9.6" ? 1 : 3, e.intros.Length, e.id);
                Assert.That(e.intros, Is.Unique, e.id);
            }
            var hasan = EventTexts.Get("6.1");
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 1, 2, 1 }, Enumerable.Range(0, 6).Select(i => Array.IndexOf(hasan.intros, hasan.Intro(i))));
            Assert.AreEqual(EventTexts.Get("9.6").intros[0], EventTexts.Get("9.6").Intro(5));
        }

        [Test]
        public void YazilarKisa()
        {
            foreach (var (where, t) in Texts())
            {
                Assert.LessOrEqual(t.Length, 110, where + ": " + t);
                Assert.LessOrEqual(Regex.Matches(t, @"[.!?]+(?=\s|$|”)").Count, 2, where + ": " + t);
                Assert.AreEqual(t.Trim(), t, where);
            }
            foreach (var e in EventTexts.All) foreach (var o in e.options) Assert.LessOrEqual(o.label.Length, 32, e.id + ": " + o.label);
        }

        [Test]
        public void TurkceHarfVeBilinmeyenYerTutucuYok()
        {
            foreach (var (where, t) in Texts())
            {
                Assert.IsFalse(Regex.IsMatch(t.Replace("Rıza", ""), "[çğıöşüÇĞİÖŞÜ]"), where + ": " + t);
                Assert.IsFalse(Regex.IsMatch(t.Replace("{name}", "").Replace("{rival}", ""), "[{}]"), where + ": " + t);
            }
        }
    }
}
