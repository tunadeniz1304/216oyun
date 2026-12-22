using System.Collections.Generic;
using System.Linq;
using System.Text;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Müşteri tipleri: karışım, kurallar, bilgi kutusu.
    public class GuestsTests
    {
        [TearDown] public void Down() => Game.Close();

        // ---------- karışım ----------
        static NightPlan Plan(int seed, Dictionary<GuestType, float> pull = null) => new() { seed = seed, guests = 8, tier = 1, pull = pull, tables = new List<GameTable> { new() { id = 1, type = "hilo", edge = .05f, seats = 6 } } };
        static Dictionary<GuestType, float> Pull(float locals, float tourists, float gamblers) => new() { { GuestType.Local, locals }, { GuestType.Tourist, tourists }, { GuestType.Gambler, gamblers } };
        static NightSim Play(NightPlan p, StringBuilder diary = null)
        {
            var s = new NightSim(p); if (diary != null) { s.Arrived += g => diary.Append($"{g.no}:{g.kind}:{g.budget} "); s.Played += (g, _, gain) => diary.Append($"{g.no}:{gain} "); }
            for (float t = 0; t < 80; t += .05f) s.Run(.05f); s.Close(); return s;
        }
        static int Count(GuestType k, Dictionary<GuestType, float> pull) { int n = 0; for (int seed = 0; seed < 100; seed++) n += Play(Plan(seed, pull)).Guests.Count(g => g.kind == k); return n; }

        [Test] public void Without_pulls_the_night_is_the_same()
        {
            for (int seed = 0; seed < 10; seed++) { var a = new StringBuilder(); var b = new StringBuilder(); Play(Plan(seed), a); Play(Plan(seed, Pull(1, 1, 1)), b); Assert.AreEqual(a.ToString(), b.ToString()); }
        }

        [Test] public void A_low_pull_brings_fewer_of_that_type()
        {
            int usual = Count(GuestType.Tourist, null), few = Count(GuestType.Tourist, Pull(1, .3f, 1)); Assert.Less(few, usual / 2);
            Assert.Greater(Count(GuestType.Gambler, Pull(1, .3f, 1)), Count(GuestType.Gambler, null));
        }

        [Test] public void Only_three_types_come_to_the_first_venue()
        {
            var seen = new HashSet<GuestType>(); for (int seed = 0; seed < 60; seed++) foreach (var g in Play(Plan(seed, Pull(2, .3f, 1))).Guests) seen.Add(g.kind);
            CollectionAssert.AreEquivalent(new[] { GuestType.Local, GuestType.Tourist, GuestType.Gambler }, seen);
            // hepsi sıfırsa temel paylar geçerli: kimse gelmeme hatası olmaz
            var none = Play(Plan(1, Pull(0, 0, 0))); Assert.AreEqual(8, none.Guests.Count); Assert.IsTrue(none.Guests.All(g => g.kind is GuestType.Local or GuestType.Tourist or GuestType.Gambler));
        }
    }
}
