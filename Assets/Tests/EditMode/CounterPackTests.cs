using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class CounterPackTests
    {
        [SetUp] public void Up() { Game.Close(); GameMode.OldMenu = false; ItemNames.Register(); }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static ItemData Put(Game g, string type, float x = 0, float z = 0)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            d.x = x;
            d.z = z;
            g.Venue.hall.items.Add(d);
            return d;
        }

        [TestCase("samovar", 220)]
        [TestCase("gumball", 150)]
        [TestCase("ceilingfan", 200)]
        [TestCase("crttv", 280)]
        [TestCase("sodafridge", 340)]
        public void First_venue_items_have_a_model_a_description_and_survive_loading(string key, int price)
        {
            var g = Make.Day(new ItemShop());
            var def = Catalog.Get(key);
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsFalse(GameMode.Locked(def));
            var d = Put(g, key);
            Assert.AreEqual(price, ItemStats.Price(d));
            var description = ItemPacks.All.Single(p => p.Key == key).Description;
            StringAssert.EndsWith(".", description);
            CollectionAssert.Contains(ItemShop.Details(d), description);
            var b = Catalog.Build(d);
            Assert.Greater(b.mesh.vertexCount, 0);
            Assert.IsEmpty(b.seats);
            if (key == "ceilingfan")
            {
                Assert.IsTrue(def.flat);
                Assert.IsEmpty(b.nav);
                Assert.IsEmpty(b.lights);
                var fan = b.partMeshes.Single(p => p.kind == "fan");
                Assert.Greater(fan.pos.y + fan.mesh.bounds.min.y, 2);
                Assert.LessOrEqual(fan.mesh.bounds.size.x, b.footS.x);
            }
            else
            {
                Assert.AreEqual(0, b.mesh.bounds.min.y, .001f);
                Assert.LessOrEqual(b.mesh.bounds.size.x, b.footS.x + .001f);
                Assert.LessOrEqual(b.mesh.bounds.size.z, b.footS.y + .001f);
            }
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var h = Game.Open(new ItemShop());
            h.Load(file);
            Assert.IsTrue(d.Same(h.Venue.hall.items.Single()));
        }

        class Outage : GameSystem
        {
            public ItemData off;
            public override string OutOfUse(ItemData d) => d == off ? "Off" : null;
        }

        [Test] public void Samovars_need_a_working_stove_and_reach_from_the_stove()
        {
            var outage = new Outage();
            var g = Make.Day(outage);
            var table = Put(g, "hilo", -2.5f);
            var pot = Put(g, "samovar", 1.5f);
            Assert.AreEqual(0, Zones.Mood(g, table));
            var tea = Put(g, "tea");
            Assert.AreEqual(2, Zones.Mood(g, table));
            outage.off = tea;
            Assert.AreEqual(0, Zones.Mood(g, table));
            outage.off = pot;
            Assert.AreEqual(0, Zones.Mood(g, table));
            outage.off = null;
            pot.x = -3.5f;
            Assert.AreEqual(0, Zones.Mood(g, table));
            Put(g, "samovar", 1.5f);
            Put(g, "samovar", -1.5f);
            Assert.AreEqual(2, Zones.Mood(g, table));
            table.x = 3.5f;
            Assert.AreEqual(0, Zones.Mood(g, table));
        }

        [Test] public void Only_the_strongest_working_cooling_counts()
        {
            var outage = new Outage();
            var g = Make.Day(outage);
            g.Venue.hall.room.d = 10;
            var table = Put(g, "hilo", 0, 2);
            Put(g, "ceilingfan", -1, 2);
            Put(g, "ceilingfan", 1, 2);
            Assert.AreEqual(2, Zones.Mood(g, table));
            var ac = Put(g, "aircon");
            ac.host = -1;
            Assert.AreEqual(4, Zones.Mood(g, table));
            outage.off = ac;
            Assert.AreEqual(2, Zones.Mood(g, table));
            table.z = -1;
            Assert.AreEqual(0, Zones.Mood(g, table));
        }

        [TestCase("tv")]
        [TestCase("crttv")]
        public void Both_screens_show_the_scheduled_derby_without_a_card(string type)
        {
            var city = new CityNights();
            var g = Make.Day(city, new Wear());
            var tv = Put(g, type);
            Assert.IsTrue(city.HasTv);
            Assert.IsFalse(city.DerbyTonight);
            g.Core.night = EventCalendar.FirstNight("9.1");
            Assert.IsTrue(city.DerbyTonight);
            tv.broken = true;
            Assert.IsFalse(city.HasTv);
        }

        static Game Run(bool vending, int copies, bool skip)
        {
            var g = vending ? Make.Day(new NightShift(), new Vending()) : Make.Day(new NightShift());
            g.Core.seed = 9;
            HouseEdge.SetRule(Put(g, "hilo"), 1);
            for (int i = 0; i < copies; i++)
            {
                Put(g, "gumball");
                Put(g, "sodafridge");
            }
            if (skip) g.SkipNight(); else Make.PlayNight(g);
            return g;
        }

        [Test] public void Without_machines_the_same_seed_gives_the_same_night()
        {
            string Report(bool vending) => JsonUtility.ToJson(Run(vending, 0, true).Report);
            Assert.AreEqual(Report(false), Report(true));
        }

        [Test] public void Vending_has_one_income_row_two_per_type_and_the_same_cash_on_skip()
        {
            var one = Run(true, 1, false);
            int income = new ReportSheet(one.Report).income.Single(r => r.name == "Vending").amount;
            Assert.That(income, Is.InRange(1, 28));
            var two = Run(true, 2, false);
            Assert.AreEqual(2 * income, two.Report.lines.Single(l => l.why == "Vending").amount);
            Assert.AreEqual(two.Cash, Run(true, 2, true).Cash);
            Assert.AreEqual(two.Cash, Run(true, 3, true).Cash);
            Assert.AreEqual(one.Cash - income, Run(false, 0, false).Cash);
        }

        [Test] public void No_sales_without_guests_or_with_an_outage()
        {
            var outage = new Outage();
            var g = Make.Day(outage, new NightShift(), new Vending());
            outage.off = Put(g, "sodafridge");
            Put(g, "hilo");
            g.SkipNight();
            Assert.IsFalse(g.Report.lines.Any(l => l.why == "Vending"));
            g = Make.Day(new NightShift(), new Vending());
            Put(g, "gumball");
            g.SkipNight();
            Assert.IsFalse(g.Report.lines.Any(l => l.why == "Vending"));
        }
    }
}
