using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Koltuk takımının yanındaki masada oynayan daha uzun kalır (#404).
    public class SofaStayTests
    {
        Game g;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Open()
        {
            g = Make.Map(new Rooms(), new VenueStats(), new NightShift(), new Staff());
            var v = Make.Room(2); (v.hall.room.w, v.hall.room.d) = (20, 12);
            g.MoveIn(v, 0); g.Set(Stat.Cash, 9000, "test");
        }
        ItemData Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData(); (d.x, d.z, d.id) = (x, z, g.Venue.hall.nextId++);
            g.Venue.hall.items.Add(d); return d;
        }
        GameTable Table(ItemData d) => g.Find<NightShift>().Plan().tables.Single(t => t.id == d.id);

        [Test] public void Only_a_sofa_close_to_the_table_makes_guests_stay()
        {
            Open(); var near = Put("hilo", 0, 3); var far = Put("hilo", 8, 3);
            Assert.AreEqual(1, Table(near).stay);
            var cool = Catalog.Get("aircon").NewData(); (cool.host, cool.u, cool.id) = (-1, 0, g.Venue.hall.nextId++); g.Venue.hall.items.Add(cool);
            Assert.AreEqual(1, Table(near).stay, "klima yalnız keyif verir");
            var sofa = Put("sofa", 1, 1);
            Assert.AreEqual(Zones.SofaStay, Table(near).stay); Assert.AreEqual(1, Table(far).stay);
            Put("sofa", -1, 1); Assert.AreEqual(Zones.SofaStay, Table(near).stay, "ikinci koltuk eklemez");
            g.Venue.hall.items.RemoveAll(i => i.type == "sofa"); Assert.AreEqual(1, Table(near).stay);
        }

        /// Süresi dolup kalkan müşterinin masada geçirdiği zaman. Başka nedenle gittiyse 0.
        static float Seated(int seed, float stay)
        {
            var s = new NightSim(new NightPlan { seed = seed, guests = 1, tables = { new GameTable { id = 1, type = "hilo", edge = .02f, seats = 4, stay = stay } } });
            float sat = -1, left = 0;
            s.Seated += _ => sat = s.Time; s.Left += x => left = x.why == Leave.Done ? s.Time : 0;
            for (int i = 0; i < 400; i++) s.Run(.25f);
            return left > 0 && sat >= 0 ? left - sat : 0;
        }
        [Test] public void Guests_next_to_the_sofa_play_longer()
        {
            var times = new List<float>();
            for (int seed = 0; seed < 60; seed++)
            {
                float plain = Seated(seed, 1), sofa = Seated(seed, Zones.SofaStay);
                if (plain > 0 && sofa > 0) { Assert.Greater(sofa, plain, $"tohum {seed}"); times.Add(sofa / plain); }
            }
            Assert.Greater(times.Count, 20); Assert.AreEqual(Zones.SofaStay, times.Average(), .02f);
        }

        [Test] public void The_panel_says_that_they_stay_longer()
        {
            Open(); StringAssert.Contains("stay longer", Zones.Note(g, Catalog.Get("sofa").NewData()));
            var sofa = Put("sofa", 1, 1); StringAssert.StartsWith("No table", Zones.Note(g, sofa));
            Put("hilo", 0, 3); StringAssert.Contains("1 table", Zones.Note(g, sofa)); StringAssert.Contains("stay longer", Zones.Note(g, sofa));
            Assert.IsFalse(Zones.Note(g, Catalog.Get("aircon").NewData()).Contains("stay longer"));
        }
    }
}
