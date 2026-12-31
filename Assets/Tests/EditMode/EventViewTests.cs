using System;
using Casino.Tycoon;
using NUnit.Framework;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Ekrana dokunmayan kısım: deneme listesi ve yüzler.
    public class EventViewTests
    {
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        [Test] public void Every_event_can_be_called_from_the_dev_menu()
        {
            var events = new Events();
            var g = Make.Day(events);
            Assert.AreEqual(52, EventTexts.All.Count);

            foreach (var night in new[] { false, true })
            {
                if (night) Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                foreach (var t in EventTexts.All)
                {
                    var answer = events.Try(t.id);
                    if (events.Find(t.id) == null) Assert.AreEqual("Not made yet", answer, t.id);
                    else Assert.AreNotEqual("Not made yet", answer, t.id);
                }
                while (events.Card != null) Answer(events);
            }
        }

        static void Answer(Events e)
        {
            foreach (var c in e.Card.choices)
                if (c.why == null) { e.Pick(c.key); break; }
            e.Continue();
        }

        [Test] public void Every_written_event_matches_its_kind()
        {
            var events = new Events();
            foreach (var t in EventTexts.All)
                if (events.Find(t.id) is { } e) Assert.AreEqual(t.instant, e is InstantEvent, t.id);
        }

        [Test] public void Every_speaker_has_a_face()
        {
            var before = Random.state;
            foreach (Speaker s in Enum.GetValues(typeof(Speaker)))
                Assert.AreEqual(EventFaces.Of(s).Key, EventFaces.Of(s).Key, s.ToString());
            Assert.AreEqual(before, Random.state);
        }

        [Test] public void Event_strip_returns_empty_when_no_events()
        {
            var (shown, overflow) = EventStrip.Pick(Array.Empty<Live>());
            Assert.IsEmpty(shown);
            Assert.AreEqual(0, overflow);
        }
    }
}
