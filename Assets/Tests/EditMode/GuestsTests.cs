using System.Collections.Generic;
using System.Linq;
using System.Text;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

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

        // ---------- kurallar ----------
        static ItemData Put(Game g, string key) { var d = Catalog.Get(key).NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); return d; }
        static Game Hall(int seed, string game, int rule, params GameSystem[] more) { var g = Make.Day(more.Append(new Guests()).Append(new NightShift()).ToArray()); g.Core.seed = seed; HouseEdge.SetRule(Put(g, game), rule); return g; }
        static Guests.Save Memory(Game g) => g.Find<Guests>().Data;
        static NightSim Night(Game g) => g.Find<NightShift>().Sim;
        /// İtibar her gece aynı tutulur: yalnız karışımın etkisi görülür.
        static (float locals, float tourists, float gamblers) Week(int rule)
        {
            float l = 0, t = 0, b = 0; const int runs = 30, nights = 6;
            for (int seed = 0; seed < runs; seed++)
            {
                var g = Hall(seed, "barbut", rule); // üç masa: koltuk sayısı gelenleri sınırlamasın
                for (int i = 0; i < 2; i++) HouseEdge.SetRule(Put(g, "barbut"), rule);
                for (int n = 0; n < nights; n++)
                {
                    if (n > 0) g.NextDay(); g.Set(Stat.Reputation, 40, "test"); g.SkipNight(); if (n < 2) continue;
                    foreach (var x in Night(g).Guests) if (x.kind == GuestType.Local) l++; else if (x.kind == GuestType.Tourist) t++; else if (x.kind == GuestType.Gambler) b++;
                }
            }
            float all = runs * (nights - 2); return (l / all, t / all, b / all);
        }

        [Test] public void High_edge_drives_tourists_away_but_gamblers_stay()
        {
            var fair = Week(0); var hard = Week(1);
            Assert.Less(hard.tourists, fair.tourists * .7f); Assert.GreaterOrEqual(hard.gamblers, fair.gamblers * .8f); Assert.Less(hard.locals, fair.locals);
        }

        [Test] public void Fair_tables_win_tourists_back()
        {
            var g = Hall(3, "hilo", 0); Memory(g).tourists = GuestTuning.PullFloor; Memory(g).locals = GuestTuning.PullFloor;
            for (int n = 0; n < 5; n++) { if (n > 0) g.NextDay(); g.SkipNight(); }
            Assert.Greater(Memory(g).tourists, .9f); Assert.Greater(Memory(g).locals, .9f);
        }

        [Test] public void Gamblers_are_never_scared_off()
        {
            var g = Hall(3, "barbut", 1); for (int n = 0; n < 5; n++) { if (n > 0) g.NextDay(); g.SkipNight(); }
            Assert.AreEqual(1 + GuestTuning.CallPerGame, g.Value(Guests.PullOf(GuestType.Gambler)), .001f); Assert.Less(g.Value(Guests.PullOf(GuestType.Tourist)), .4f); Assert.Less(g.Value(Mod.Demand), 1);
        }

        [Test] public void Happy_shopkeepers_bring_friends_the_next_night()
        {
            var g = Hall(3, "hilo", 1); Assert.AreEqual(1, g.Value(Mod.Demand)); g.SkipNight(); g.NextDay();
            Assert.Greater(Memory(g).friends, 0); Assert.Greater(g.Find<NightShift>().Plan().pull[GuestType.Local], 1); Assert.Greater(g.Value(Mod.Demand), 1); Assert.AreEqual(1, g.Value(Guests.PullOf(GuestType.Gambler)));
        }

        [Test] public void Friends_do_not_pile_up()
        {
            var g = Hall(3, "hilo", 1); for (int n = 0; n < 10; n++) { if (n > 0) g.NextDay(); g.SkipNight(); float seasonLocal = Rain.CurrentSeason(g) is Season.Autumn or Season.Spring ? 1.08f : 1f; Assert.LessOrEqual(Memory(g).friends, 1); Assert.LessOrEqual(g.Value(Guests.PullOf(GuestType.Local)), 2 * (1 + GuestTuning.CallPerGame) * seasonLocal + .001f); }
        }

        // ---------- açık oyunlar çağırır (#893) ----------
        static float Call(Game g, GuestType t) => g.Value(Guests.PullOf(t));

        [Test] public void Each_open_kind_of_game_calls_the_guests_who_like_it()
        {
            var g = Hall(3, "roulette", 0); const float one = GuestTuning.CallPerGame;
            Assert.AreEqual(1 + one, Call(g, GuestType.Tourist), .001f); Assert.AreEqual(1.08f, Call(g, GuestType.Local), .001f); Assert.AreEqual(1, Call(g, GuestType.Gambler));
            Put(g, "roulette"); Assert.AreEqual(1 + one, Call(g, GuestType.Tourist), .001f, "aynı türden ikinci masa saymaz");
            Put(g, "blackjack"); Assert.AreEqual(1 + 2 * one, Call(g, GuestType.Tourist), .001f); Assert.LessOrEqual(Call(g, GuestType.Tourist), 1 + GuestTuning.CallMost);
            Assert.AreEqual(1, Call(g, GuestType.Cheat)); Assert.AreEqual(1, Call(g, GuestType.Undercover));
            Assert.AreEqual(1, g.Value(Mod.Demand), .001f, "toplam müşteri artmaz");
        }

        [Test] public void A_closed_table_calls_nobody()
        {
            var closed = new Shut(); var g = Hall(3, "roulette", 0, closed); Assert.Greater(Call(g, GuestType.Tourist), 1);
            closed.on = true; Assert.AreEqual(1, Call(g, GuestType.Tourist));
        }
        class Shut : GameSystem { public bool on; public override string OutOfUse(ItemData d) => on ? "test" : null; }

        [Test] public void The_report_says_once_who_came_for_the_game()
        {
            var g = Hall(3, "roulette", 0); Put(g, "roulette"); int said = 0;
            for (int n = 0; n < 6; n++)
            {
                if (n > 0) g.NextDay(); g.Set(Stat.Reputation, 60, "test"); g.SkipNight();
                int tonight = g.Report.good.Count(x => x.Contains(" came for ")); Assert.LessOrEqual(tonight, 1); said += tonight;
                if (tonight > 0) CollectionAssert.Contains(g.Report.good, "Tourists came for the wheel.");
            }
            Assert.AreEqual(1, said);
        }

        /// Masalarda yer yok: kimse oynamaz, cüzdana yalnız test dokunur.
        static Game Tourists(out NightSim sim)
        {
            var g = Hall(3, "hilo", 1, new Probe { mods = m => { m.Times(Mod.Demand, 5, "test"); m.Times(Guests.PullOf(GuestType.Tourist), 100, "test"); } });
            for (int i = 0; i < 5; i++) Put(g, "barbut"); g.Set(Stat.Reputation, 80, "test"); g.OpenNight(); sim = Night(g); foreach (var t in sim.Plan.tables) t.seats = 0; return g;
        }
        static float Hurt(Game g) => g.Core.today.lines.Where(l => l.why == "Tourist lost too fast").Sum(l => l.amount);
        static void Run(Game g, float seconds) { for (float t = 0; t < seconds; t += .25f) g.Tick(.25f); }

        [Test] public void A_tourist_who_loses_fast_hurts_reputation()
        {
            var g = Tourists(out var sim); Run(g, 5); var x = sim.Inside.First(a => a.kind == GuestType.Tourist);
            float repBefore = g.Get(Stat.Reputation), trustBefore = g.Get(Stat.Trust);
            x.wallet = x.budget / 5; sim.SendAway(x);
            Assert.AreEqual(repBefore - GuestTuning.HurtReputation, g.Get(Stat.Reputation));
            Assert.AreEqual(trustBefore, g.Get(Stat.Trust), "orta güvene dokunmaz (#1379)");
            Assert.AreEqual(-GuestTuning.HurtReputation, Hurt(g));
        }

        [Test] public void High_trust_slows_further_trust_gain()
        {
            var low = Hall(3, "hilo", 0); low.Set(Stat.Trust, 50, "test"); Make.PlayNight(low);
            float lowGain = low.Get(Stat.Trust) - 50;

            var high = Hall(3, "hilo", 0); high.Set(Stat.Trust, Tuning.TrustHigh + 5, "test"); Make.PlayNight(high);
            float highGain = high.Get(Stat.Trust) - (Tuning.TrustHigh + 5);

            Assert.Greater(lowGain, 0);
            Assert.Less(highGain, lowGain);
        }

        [Test] public void Only_a_fast_and_heavy_loss_counts()
        {
            var g = Tourists(out var sim); Run(g, 5);
            var half = sim.Inside.First(a => a.kind == GuestType.Tourist); half.wallet = half.budget / 2; sim.SendAway(half);
            Guest late = null; sim.Arrived += a => { if (late == null && a.kind == GuestType.Tourist) late = a; }; Run(g, 3); Assert.NotNull(late);
            late.stay = Mathf.Max(late.stay, GuestTuning.FastSeconds + 5);
            Run(g, 14); foreach (var t in sim.Plan.tables) t.seats = 4; Run(g, GuestTuning.FastSeconds - 13); Assert.AreEqual(Leave.None, late.why, "hâlâ içeride"); float before = Hurt(g); late.wallet = 0; sim.SendAway(late); Assert.AreEqual(before, Hurt(g));
        }

        [Test] public void Bad_talk_stops_at_the_nightly_limit()
        {
            var g = Tourists(out var sim); sim.Arrived += a => { a.wallet = 0; sim.SendAway(a); }; Run(g, 60);
            Assert.Greater(sim.Guests.Count(a => a.kind == GuestType.Tourist), GuestTuning.HurtMost); Assert.AreEqual(-GuestTuning.HurtMost, Hurt(g));
        }

        /// Turist cezası yalnız yüksek güveni aşağı çeker (#1379): her güvende kesilince güven dibe iniyordu.
        [TestCase(20, 0), TestCase(50, 0), TestCase(90, GuestTuning.HurtMost)] public void Burned_tourists_only_pull_down_high_trust(int trust, int lost)
        {
            var g = Tourists(out var sim); g.Set(Stat.Trust, trust, "test"); sim.Arrived += a => { a.wallet = 0; sim.SendAway(a); }; Run(g, 60);
            Assert.AreEqual(-GuestTuning.HurtMost, Hurt(g), "itibar cezası her güvende sürer");
            Assert.AreEqual(-lost * GuestTuning.HurtTrust, g.Core.today.lines.Where(l => l.why == "Tourists felt burned").Sum(l => l.amount));
        }

        [Test] public void Skipping_gives_the_same_guest_memory()
        {
            var a = Hall(9, "barbut", 0); Make.PlayNight(a); var one = JsonUtility.ToJson(Memory(a)); var b = Hall(9, "barbut", 0); b.SkipNight(); Assert.AreEqual(one, JsonUtility.ToJson(Memory(b))); Assert.AreNotEqual(JsonUtility.ToJson(new Guests.Save()), one);
        }

        [Test] public void Guest_memory_is_saved()
        {
            var a = Hall(9, "barbut", 1); Memory(a).locals = .6f; Memory(a).tourists = .4f; Memory(a).friends = .5f; var json = JsonUtility.ToJson(a.ToSave());
            var b = Game.Open(new Guests(), new NightShift()); b.Load(JsonUtility.FromJson<SaveFile>(json)); Assert.AreEqual((.6f, .4f, .5f), (Memory(b).locals, Memory(b).tourists, Memory(b).friends));
            var old = JsonUtility.FromJson<SaveFile>(json); old.systems.RemoveAll(s => s.id == "Guests"); b = Game.Open(new Guests(), new NightShift()); b.Load(old); Assert.AreEqual((1f, 1f, 0f), (Memory(b).locals, Memory(b).tourists, Memory(b).friends));
        }

        [Test] public void A_new_venue_starts_fresh()
        {
            var g = Hall(9, "barbut", 1); Memory(g).locals = .5f; Memory(g).tourists = .3f; Memory(g).friends = 1; g.OpenMap(); Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            Assert.AreEqual((1f, 1f, 0f), (Memory(g).locals, Memory(g).tourists, Memory(g).friends));
        }

        // ---------- bilgi kutusu ----------
        [Test] public void The_card_names_the_type()
        {
            Assert.AreEqual("Shopkeeper", GuestPanel.Title(GuestType.Local)); Assert.AreEqual("Tourist", GuestPanel.Title(GuestType.Tourist)); Assert.AreEqual("Gambler", GuestPanel.Title(GuestType.Gambler)); Assert.AreEqual("Whale", GuestPanel.Title(GuestType.Whale));
        }
        [Test] public void Hidden_types_look_like_guests() { Assert.AreEqual("Guest", GuestPanel.Title(GuestType.Cheat)); Assert.AreEqual("Guest", GuestPanel.Title(GuestType.Undercover)); }
        [Test] public void Mood_words_follow_the_mood()
        {
            Assert.AreEqual("Happy", GuestPanel.MoodWord(60)); Assert.AreEqual("Okay", GuestPanel.MoodWord(59.9f)); Assert.AreEqual("Okay", GuestPanel.MoodWord(40)); Assert.AreEqual("Unhappy", GuestPanel.MoodWord(39.9f));
            Assert.AreEqual("+$40", GuestPanel.Winnings(40)); Assert.AreEqual("-$25", GuestPanel.Winnings(-25)); Assert.AreEqual("$0", GuestPanel.Winnings(0));
        }
        [Test] public void Events_get_the_click_first() { Assert.Greater(new GuestPanel().Order, new Events().Order); Assert.Greater(new GuestPanel().Order, new StaffTrouble().Order); }

        // ---------- salondaki görünüş ----------
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd;
        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; }
        [TearDown] public void Leave_scene()
        {
            if (crowd) Object.DestroyImmediate(crowd.gameObject); if (world) Object.DestroyImmediate(world.gameObject); World.I = oldWorld; Crowd.I = oldCrowd;
        }
        Game Scene()
        {
            world = World.I = new GameObject("TestWorld").AddComponent<World>(); crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            var g = Make.Map(new Guests(), new NightShift(), new NightFloor()); g.MoveIn(Make.Room(), 0); for (int i = 0; i < 6; i++) Put(g, "slot"); g.Set(Stat.Reputation, 80, "test");
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12; world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks())); return g;
        }

        [Test] public void Each_body_wears_the_look_of_its_type()
        {
            var g = Scene(); Assert.IsTrue(g.OpenNight(), g.WhyClosed()); var floor = g.Find<NightFloor>(); foreach (var t in Night(g).Plan.tables) t.seats = 0; // yer yok: el oynanmaz, ekran istenmez
            Run(g, 15); var inside = Night(g).Inside; Assert.Greater(inside.Count, 1);
            foreach (var x in inside) Assert.AreEqual(x.kind, floor.BodyOf(x).body.look.guest);
            Assert.IsNull(crowd.nextLook); Assert.AreEqual(GuestType.None, crowd.Send(Role.Guest).body.look.guest);
        }

        [Test] public void Guest_names_match_guest_looks_and_profiles()
        {
            var g = Scene(); Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            var guests = g.Find<Guests>(); var floor = g.Find<NightFloor>();
            foreach (var t in Night(g).Plan.tables) t.seats = 0;
            Run(g, 15);
            var inside = Night(g).Inside; Assert.Greater(inside.Count, 1);
            foreach (var x in inside)
            {
                string name = guests.NameOf(x.no);
                Assert.AreEqual(name, guests.NameOf(x.no), "aynı müşterinin adı değişmez");
                var bodyLook = floor.BodyOf(x).body.look;
                var expected = PersonCast.ProfileOf(Guests.Dress(x));
                Assert.AreEqual(expected.gender, PersonCast.ProfileOf(bodyLook).gender, $"beden cinsiyeti korunmalı: {name}");
                Assert.IsTrue(StaffTuning.TryProfileOf(name, out var ng, out var na), name);
                Assert.AreEqual(expected, (ng, na), $"tip={x.kind} ad={name}");
            }
        }
    }
}
