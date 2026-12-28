using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Müşteriyi kızdıran masanın adı raporda (#1130).
    public class HarshTableNoteTests
    {
        World oldWorld; Crowd oldCrowd; UnityEngine.Random.State oldRandom;
        [SetUp] public void Up() { (oldWorld, oldCrowd) = (World.I, Crowd.I); oldRandom = UnityEngine.Random.state; World.I = null; Crowd.I = null; ItemNames.Register(); }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; (World.I, Crowd.I) = (oldWorld, oldCrowd); UnityEngine.Random.state = oldRandom; }

        /// Yalnız barbut masaları olan bir gece. rule: 0 yumuşak (%8,3), 1 sert (%16,7).
        static NightReport Night(int rule, float trust = 50)
        {
            var g = Game.Open(Game.FindSystems()); g.NewGame(1130);
            Assert.IsNull(g.Find<Moving>().Jump(2));
            g.Venue.hall.items.RemoveAll(d => HouseEdge.Of(d.type) != null);
            var staff = g.Find<Staff>();
            for (int i = 0; i < 3; i++)
            {
                var d = Catalog.Get("barbut").NewData(); d.id = g.Venue.hall.nextId++; HouseEdge.SetRule(d, rule); g.Venue.hall.items.Add(d);
                staff.Assign(staff.ForceHire(Role.Dealer), d.id);
            }
            g.Find<Shop>().Settle();
            g.Set(Stat.Cash, 20000, "test"); g.Set(Stat.Reputation, 50, "test"); g.Set(Stat.Trust, trust, "test");
            var e = g.Find<Events>();
            void Answer() { for (int i = 0; i < 20 && e.Card != null; i++) { if (e.Card.result == null && e.Card.choices.Find(c => c.why == null) is { } c) e.Pick(c.key); e.Continue(); } }
            Answer();
            Assert.IsNull(g.WhyClosed());
            for (int i = 0; i < 50 && !g.SkipNight(); i++) Answer();
            Assert.AreEqual(Phase.Report, g.Phase);
            return g.Report;
        }
        static string[] Notes(NightReport r) => r.notes.Where(n => n.EndsWith("too harsh.")).ToArray();

        [Test] public void The_harsh_table_is_named_once([Values(0, 50)] int trust)
        {
            var notes = Notes(Night(1, trust));
            CollectionAssert.AreEqual(new[] { "Guests found Street craps too harsh." }, notes);
            Assert.IsFalse(LangCheck.IsTurkish(notes[0]), notes[0]);
        }

        [Test] public void Fair_tables_get_no_line() => Assert.IsEmpty(Notes(Night(0)));

        [Test] public void The_worst_of_two_harsh_games_is_named_and_an_unplayed_table_is_not()
        {
            GameTable T(string type, int hands, double mood) => new() { type = type, hands = hands, edgeMood = mood };
            Assert.AreEqual("barbut", HarshTable.Worst(new[] { T("hilo", 40, 90), T("roulette", 50, -80), T("barbut", 20, -60), T("barbut", 20, -60) }));
            Assert.AreEqual("roulette", HarshTable.Worst(new[] { T("roulette", 5, -8), T("barbut", 0, 0) }), "kulübün masasında el oynanmaz");
            Assert.IsNull(HarshTable.Worst(new[] { T("hilo", 40, 90), T("barbut", 0, 0) }));
            Assert.IsNull(HarshTable.Worst(new GameTable[0]));
        }
    }
}
