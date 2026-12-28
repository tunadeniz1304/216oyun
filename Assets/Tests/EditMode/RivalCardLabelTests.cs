using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// 8.1, 8.2, 8.3 ve 8.6'nın düğmesinde yazan etkiler seçince gerçekten olanlardır; olan ama yazmayan etki de yoktur (#643).
    public class RivalCardLabelTests
    {
        static readonly District[] all = { District.Harbor, District.Market, District.Coast };
        Game g; Events events; Staff staff; Rivals rivals;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Show(int tier, string id)
        {
            events = new Events(new PriceCutEvent(), new CheatRumourEvent(), new PoachEvent(), new RivalRaidEvent(), new StarDealerEvent());
            staff = new Staff(); rivals = new Rivals();
            g = Make.Map(staff, events, rivals);
            g.Core.seed = 1234;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, 50000, "test");
            foreach (var s in new[] { Stat.Reputation, Stat.Heat, Stat.Trust }) g.Set(s, 50, "test"); // hiçbir etki sınıra takılmasın
            var dealer = staff.ForceHire(Role.Dealer);
            staff.AddSkill(dealer, 4 - dealer.skill);
            Assert.IsNull(events.Try(id), id);
        }

        /// Etiketteki işaretli sayı; yazmıyorsa 0.
        static float Said(string label, string pattern)
        {
            var m = Regex.Match(label, pattern);
            return m.Success ? float.Parse(m.Groups[1].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) : 0;
        }

        [Test] public void Every_effect_is_on_the_button_and_true(
            [Values(2, 3)] int tier,
            [Values("8.1 cut", "8.1 advertise", "8.1 sabotage", "8.2 notice", "8.2 rumour", "8.2 ignore", "8.3 counter", "8.3 let", "8.3 threaten", "8.6 open", "8.6 quiet", "8.8 wage", "8.8 leave")] string pick)
        {
            string id = pick.Split(' ')[0], key = pick.Split(' ')[1];
            Show(tier, id);
            var choice = events.Card.choices.Find(c => c.key == key);
            string label = choice.note ?? "";
            int Amount(Stat stat) => choice.effects.Where(c => c.stat == stat).Sum(c => c.amount);
            var target = id == "8.6" ? Rivals.DistrictOf(rivals.Data.raided) : VenueDefs.Of(tier).district;
            float reputation = g.Get(Stat.Reputation), heat = g.Get(Stat.Heat), trust = g.Get(Stat.Trust), demand = g.Value(Mod.Demand), edge = g.Value(Rivals.EdgeTimes);
            var before = all.Select(d => (rivals.Of(d).reputation, rivals.Of(d).appeal)).ToArray();

            events.Pick(key);

            Assert.AreEqual(g.Get(Stat.Heat) - heat, Amount(Stat.Heat), .001f, "ısı: " + label);
            Assert.AreEqual(g.Get(Stat.Reputation) - reputation, Amount(Stat.Reputation), .001f, "itibar: " + label);
            Assert.AreEqual(g.Get(Stat.Trust) - trust, Amount(Stat.Trust), .001f, "güven: " + label);
            Assert.AreEqual((g.Value(Mod.Demand) / demand - 1) * 100, Said(label, @"([+-]\d+)% guests"), .01f, "müşteri: " + label);
            Assert.AreEqual((1 - g.Value(Rivals.EdgeTimes) / edge) * 100, Said(label, @"Tables keep (\d+)% less"), .01f, "kasa payı: " + label);
            for (int i = 0; i < all.Length; i++)
            {
                bool hit = all[i] == target;
                Assert.AreEqual(rivals.Of(all[i]).reputation - before[i].reputation, hit ? Said(label, @"rival\sreputation\s([+-]\d+)") : 0, .001f, $"{all[i]} itibarı: {label}");
                Assert.AreEqual(rivals.Of(all[i]).appeal - before[i].appeal, hit ? Said(label, @"rival\sappeal\s([+-]\d+)") : 0, .001f, $"{all[i]} cazibesi: {label}");
            }
        }

        /// Etkiler yalnız düğmede: sonuç cümlesine sayı karışmaz.
        [Test] public void The_result_text_stays_a_plain_sentence()
        {
            foreach (var (id, key) in new[] { ("8.1", "sabotage"), ("8.2", "ignore"), ("8.3", "threaten"), ("8.6", "open") })
            {
                Show(2, id);
                events.Pick(key);
                StringAssert.DoesNotContain("(", events.Card.result);
                Game.Close();
            }
        }
    }
}
