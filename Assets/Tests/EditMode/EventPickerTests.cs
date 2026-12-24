using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Rastgele kartların sıklığı (#499).
    public class EventPickerTests
    {
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        [Test] public void The_first_two_nights_have_no_random_card()
        {
            for (int night = 1; night <= 2; night++) for (double r = 0; r < 1; r += .05) Assert.AreEqual(0, Events.CardsOn(night, r));
        }

        /// Gecede en çok iki kart (OLAYLAR.md), son 15 gecede ortalaması daha yüksek.
        [Test] public void The_last_fifteen_nights_bring_more_cards_but_never_more_than_two()
        {
            var dice = Enumerable.Range(0, 1000).Select(i => (i + .5) / 1000).ToArray();
            foreach (var night in new[] { 3, 20, 45 }) Assert.AreEqual(.95, dice.Average(r => Events.CardsOn(night, r)), .001, night + ". gece");
            foreach (var night in new[] { 46, 60, 80 })
            {
                Assert.AreEqual(1.4, dice.Average(r => Events.CardsOn(night, r)), .001, night + ". gece");
                Assert.AreEqual(2, dice.Max(r => Events.CardsOn(night, r)));
            }
        }

        /// Ağırlıkları aynı iki karttan hiç görülmemişi yaklaşık üç kat sık seçilir.
        [Test] public void A_card_never_seen_comes_before_the_one_we_know()
        {
            int known = 0, fresh = 0;
            for (int seed = 0; seed < 12; seed++)
            {
                var events = new Events(new FakeCard("3.1") { morning = true, cooldown = 1 }, new FakeCard("1.3") { morning = true, cooldown = 1 });
                var g = Make.Day(events);
                g.Core.seed = seed;
                for (int i = 0; i < 40; i++)
                {
                    events.Data.seen.Clear(); // her sabah aynı durum: biri çok görüldü, öteki hiç
                    events.Data.seen.Add(new Events.Seen { id = "3.1", times = 5, night = -9 });
                    g.SkipNight(); g.NextDay();
                    if (events.Data.waiting.Count != 1) continue; // iki kart gelince ikisi de gelir
                    if (events.Data.waiting[0] == "3.1") known++; else fresh++;
                }
                Game.Close();
            }
            Assert.Greater(known, 0, "bilinen kart da gelmeli");
            Assert.AreEqual(3, fresh / (float)known, 1.1f, $"yeni {fresh}, bilinen {known}");
        }

        [Test] public void A_card_with_no_weight_stays_out() // baskın, eksik kasa: kendi yerinden gelir
        {
            var events = new Events(new FakeCard("3.1") { morning = true, cooldown = 1, weight = 0 });
            var g = Make.Day(events);
            for (int i = 0; i < 30; i++) { g.SkipNight(); g.NextDay(); Assert.IsEmpty(events.Data.waiting); }
        }
    }
}
