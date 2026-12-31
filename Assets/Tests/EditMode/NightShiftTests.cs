using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Hesap motorunun oyuna bağlanması: kasa, rapor, memnuniyet, itibar, güven.
    public class NightShiftTests
    {
        [TearDown] public void Down() => Game.Close();

        static ItemData Put(Game g, string key) { var d = Catalog.Get(key).NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); return d; }
        static Game Hall(int seed, string game, int rule, params GameSystem[] more) { var g = Make.Day(more.Append(new NightShift()).ToArray()); g.Core.seed = seed; HouseEdge.SetRule(Put(g, game), rule); return g; }

        [Test] public void What_the_tables_earn_is_what_the_till_gets()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                var g = Hall(seed, "hilo", 1); Put(g, "barbut"); int before = g.Cash; Make.PlayNight(g); var sim = g.Find<NightShift>().Sim; Assert.AreEqual(sim.Take, g.Cash - before); Assert.AreEqual(sim.Take, g.Report.Total(Stat.Cash, false), .01f);
                foreach (var t in sim.Plan.tables) Assert.AreEqual(t.take, g.Report.lines.Where(l => l.stat == Stat.Cash && l.why == HouseEdge.Of(t.type).name).Sum(l => l.amount), .01f, t.type);
            }
        }
        [Test] public void Skipping_a_night_gives_the_same_result_as_watching_it() { var a = Hall(9, "hilo", 1); Make.PlayNight(a); int cash = a.Cash; float rep = a.Get(Stat.Reputation); var b = Hall(9, "hilo", 1); b.SkipNight(); Assert.AreEqual(cash, b.Cash); Assert.AreEqual(rep, b.Get(Stat.Reputation), .001f); }
        [Test] public void Loading_the_evening_replays_the_same_night() { var a = Hall(9, "hilo", 1); var f = UnityEngine.JsonUtility.FromJson<SaveFile>(UnityEngine.JsonUtility.ToJson(a.ToSave())); Make.PlayNight(a); int cash = a.Cash; var b = Game.Open(new NightShift()); b.Load(f); Make.PlayNight(b); Assert.AreEqual(cash, b.Cash); }

        static (float first, float rep, float trust, float joy) Week(string game, int rule)
        {
            float first = 0, rep = 0, trust = 0, joy = 0; const int runs = 30; for (int seed = 0; seed < runs; seed++) { var g = Hall(seed, game, rule); int before = g.Cash; g.SkipNight(); first += g.Cash - before; for (int n = 1; n < 6; n++) { g.NextDay(); g.SkipNight(); } rep += g.Get(Stat.Reputation); trust += g.Get(Stat.Trust); joy += g.Get(Stat.Satisfaction); } return (first / runs, rep / runs, trust / runs, joy / runs);
        }
        [Test] public void A_higher_edge_earns_more_tonight_and_costs_reputation_later()
        {
            var fair = Week("barbut", 0); var hard = Week("barbut", 1); Assert.Greater(hard.first, fair.first * 1.3f); Assert.Less(hard.rep, fair.rep - 8); Assert.Less(hard.trust, fair.trust - 5); Assert.Less(hard.joy, fair.joy - 10); Assert.Greater(fair.rep, 20); Assert.Greater(fair.trust, 50);
        }

        [Test] public void The_report_says_why() { var g = Hall(3, "barbut", 1); Make.PlayNight(g); var r = g.Report; foreach (var s in new[] { Stat.Satisfaction, Stat.Trust }) Assert.IsTrue(r.lines.Any(l => l.stat == s && l.why == "High house edge"), s.ToString()); }
        [Test] public void Satisfaction_shows_how_tonights_guests_felt() { var g = Hall(3, "hilo", 1); Make.PlayNight(g); Assert.AreEqual(g.Find<NightShift>().Sim.Mood, g.Get(Stat.Satisfaction), .06f); }
        /// Gösterge gece içinde iner ve gece sonunda zıplamaz (#446).
        [Test] public void A_bad_night_shows_on_the_gauge_while_it_lasts()
        {
            var g = Hall(3, "barbut", 1); g.OpenNight(); var sim = g.Find<NightShift>().Sim;
            for (int i = 0; i < 1200 && g.Phase == Phase.Night; i++) g.Tick(.05f); float late = g.Get(Stat.Satisfaction); Assert.AreEqual(Phase.Night, g.Phase); Assert.Less(late, 45);
            foreach (var x in sim.Inside) x.mood = 0; for (int i = 0; i < 25; i++) g.Tick(.05f); Assert.Less(g.Get(Stat.Satisfaction), late, "kavga hemen görünür");
            while (g.Phase != Phase.Report) g.Tick(.05f); Assert.AreEqual(sim.Mood, g.Get(Stat.Satisfaction), .06f);
            Assert.AreEqual(g.Get(Stat.Satisfaction) - g.Report.Start(Stat.Satisfaction), g.Report.Total(Stat.Satisfaction), .01f); Assert.AreEqual(1, g.Report.lines.Count(l => l.stat == Stat.Satisfaction && !l.day), "raporda tek neden");
        }
        [TestCase(true)] [TestCase(false)] public void What_a_card_took_is_still_gone_in_the_morning(bool day)
        {
            float Joy(float card, int nights)
            {
                var g = Hall(3, "hilo", 1); if (day) g.Add(Stat.Satisfaction, card, "Brawl at the door"); g.OpenNight(); for (int i = 0; i < 400; i++) g.Tick(.05f);
                if (!day) { float now = g.Get(Stat.Satisfaction); g.Add(Stat.Satisfaction, card, "Brawl at the door"); for (int i = 0; i < 25; i++) g.Tick(.05f); Assert.Less(g.Get(Stat.Satisfaction), now + card + 4, "geri zıplamaz"); }
                while (g.Phase != Phase.Report) g.Tick(.05f); g.NextDay(); if (nights > 1) { g.SkipNight(); g.NextDay(); } return g.Get(Stat.Satisfaction);
            }
            Assert.AreEqual(Joy(-.001f, 1) - 8, Joy(-8, 1), .11f); Assert.AreEqual(Joy(-.001f, 2), Joy(-8, 2), 4, "bir gece sonra unutulur");
        }
        [Test] public void Happy_guests_bring_more_the_next_night_and_unhappy_ones_fewer()
        {
            int Come(float joy) { var g = Hall(3, "hilo", 1); for (int i = 0; i < 4; i++) Put(g, "roulette"); g.SkipNight(); g.NextDay(); g.Set(Stat.Reputation, 60, "test"); g.Set(Stat.Satisfaction, joy, "test"); return g.Find<NightShift>().Plan().guests; }
            int usual = Come(75); Assert.AreEqual(usual * .9f, Come(50), 1); Assert.AreEqual(usual * 1.1f, Come(85), 1); Assert.Less(Come(50), usual); Assert.Greater(Come(85), usual); Assert.AreEqual(usual, Come(NightNumbers.JoyLow)); Assert.AreEqual(usual, Come(NightNumbers.JoyHigh));
            var first = Hall(3, "hilo", 1); Assert.AreEqual(1, first.Value(Mod.Demand), "ilk geceden önce soracak kimse yok");
        }
        [Test] public void A_night_without_guests_changes_nothing() { var g = Make.Day(new NightShift()); Make.PlayNight(g); Assert.AreEqual(1500, g.Cash); Assert.AreEqual(20, g.Get(Stat.Reputation)); Assert.AreEqual(50, g.Get(Stat.Satisfaction)); Assert.AreEqual(50, g.Get(Stat.Trust)); }

        [Test] public void Nobody_plays_in_the_dark()
        {
            var g = Hall(3, "hilo", 1); g.OpenNight(); for (int i = 0; i < 400; i++) g.Tick(.05f); int hands = g.Find<NightShift>().Sim.Plan.tables[0].hands; Assert.Greater(hands, 0); g.LightsOff = true; for (int i = 0; i < 200; i++) g.Tick(.05f); Assert.AreEqual(hands, g.Find<NightShift>().Sim.Plan.tables[0].hands); g.LightsOff = false; for (int i = 0; i < 200; i++) g.Tick(.05f); Assert.Greater(g.Find<NightShift>().Sim.Plan.tables[0].hands, hands);
        }

        [Test] public void A_second_game_brings_more_guests() { var g = Hall(3, "hilo", 1); g.Set(Stat.Reputation, 40, "x"); int one = g.Find<NightShift>().Plan().guests; Put(g, "barbut"); Assert.GreaterOrEqual(g.Find<NightShift>().Plan().guests, one + 2); Assert.AreEqual(4, g.Value(Mod.Appeal)); }

        class Rules : GameSystem { public string off; public string offType; public int? skill; public float drinks = 1; public override string OutOfUse(ItemData d) => d.type == offType ? off : null; public override int? DealerSkill(ItemData d) => skill; public override void Mods(ModSheet m) => m.Times(Mod.DrinkIncome, drinks, "Waiter"); }
        [Test] public void Another_system_can_close_a_table_or_send_its_own_dealer()
        {
            var r = new Rules { offType = "hilo", off = "No dealer", skill = 5 }; var g = Hall(3, "hilo", 1, r); Put(g, "barbut"); Assert.AreEqual("No dealer", g.OutOfUse(g.Venue.hall.items[0])); Assert.IsNull(g.OutOfUse(g.Venue.hall.items[1])); Make.PlayNight(g);
            var t = g.Find<NightShift>().Sim.Plan.tables; Assert.AreEqual(0, t.First(x => x.type == "hilo").hands); Assert.Greater(t.First(x => x.type == "barbut").hands, 0); Assert.AreEqual(5, t[0].skill);
        }
        [Test] public void Drinks_need_a_counter_that_works()
        {
            float Bar(bool counter, string off, float times) { var g = Hall(3, "hilo", 1, new Rules { offType = "bar", off = off, drinks = times }); if (counter) Put(g, "bar"); Make.PlayNight(g); return g.Report.lines.Where(l => l.why == "Drinks").Sum(l => l.amount); }
            Assert.AreEqual(0, Bar(false, null, 1)); Assert.AreEqual(0, Bar(true, "No barman", 1)); float plain = Bar(true, null, 1); Assert.Greater(plain, 0); Assert.Greater(Bar(true, null, 1.5f), plain);
        }
        [Test] public void Taking_a_table_away_at_night_stops_its_game() { var g = Hall(3, "hilo", 1); g.OpenNight(); for (int i = 0; i < 400; i++) g.Tick(.05f); var t = g.Find<NightShift>().Sim.Plan.tables[0]; int hands = t.hands; g.Venue.hall.items.Clear(); for (int i = 0; i < 40; i++) g.Tick(.05f); hands = t.hands; for (int i = 0; i < 600; i++) g.Tick(.05f); Assert.AreEqual(hands, t.hands); }
        [Test] public void An_unpaid_win_hurts_trust() { float with = 0, without = 0; for (int seed = 0; seed < 12; seed++) { var g = Hall(seed, "hilo", 1); Make.PlayNight(g); with += g.Get(Stat.Trust); g = Hall(seed, "hilo", 1); g.Add(Stat.Cash, -g.Cash, "x"); Make.PlayNight(g); Assert.GreaterOrEqual(g.Cash, 0); without += g.Get(Stat.Trust); } Assert.Less(without, with - 24); }

        [Test] public void Trust_drop_empties_tables_and_upsets_guests()
        {
            var g = Hall(3, "hilo", 1);
            Put(g, "barbut");
            g.OpenNight();
            var sim = g.Find<NightShift>().Sim;
            for (int i = 0; i < 400; i++) g.Tick(.05f);
            int seatedBefore = sim.Plan.tables.Sum(t => t.players.Count);
            Assert.Greater(seatedBefore, 0, "masalarda oturan müşteri yok");

            int reacted = 0;
            sim.Distrusted += _ => reacted++;
            g.Add(Stat.Trust, -15, "Test");
            g.Tick(.05f);

            Assert.Greater(reacted, 0, "güven düşüşünde tepki veren müşteri olmadı");
            Assert.Greater(sim.DistrustReacted, 0);
            int seatedAfter = sim.Plan.tables.Sum(t => t.players.Count);
            Assert.Less(seatedAfter, seatedBefore, "güven düşünce masalardan kalkan olmadı");
        }
    }
}
