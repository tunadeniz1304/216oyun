using System.Collections.Generic;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Üst çubuktaki GUESTS göstergesi paydada gerçek salon kapasitesini yazar (#775).
    public class TopBarGuestsTests
    {
        [TearDown] public void Down() => Game.Close();

        [Test] public void Guest_capacity_matches_real_capacity_for_nine_open_seats()
        {
            var tables = new List<GameTable>
            {
                new() { seats = 4 },
                new() { seats = 5 },
                new() { seats = 6, open = false },
                new() { seats = 0 }
            };
            Assert.AreEqual(NightNumbers.Capacity(9), GaugeInfo.GuestCapacity(tables));
            Assert.AreEqual(14, GaugeInfo.GuestCapacity(tables));
            Assert.AreEqual(0, GaugeInfo.GuestCapacity(null));
        }

        [Test] public void Guest_capacity_includes_star_night_crowd_and_vip_tables()
        {
            var tables = new List<GameTable>
            {
                new() { seats = 9 },
                new() { seats = 4, vip = true },
                new() { seats = 6, vip = true, open = false }
            };
            int crowded = (int)System.Math.Ceiling(9 * StarNumbers.Crowd);
            Assert.AreEqual(12, crowded);
            Assert.AreEqual(NightNumbers.Capacity(12), 18);
            Assert.AreEqual(18 + NightNumbers.Capacity(4), GaugeInfo.GuestCapacity(tables, show: true));
            Assert.AreEqual(NightNumbers.Capacity(9) + NightNumbers.Capacity(4), GaugeInfo.GuestCapacity(tables));
        }

        [Test] public void Guests_now_uses_hall_capacity_by_day_and_night_and_updates_when_table_closes()
        {
            var g = Make.Day(new NightShift(), new VenueStats(), new Staff());
            var table = Catalog.Get("hilo").NewData();
            table.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(table);
            var staff = g.Find<Staff>();
            staff.ForceHire(Role.Dealer);
            staff.FillTables();

            int openSeats = GaugeInfo.OpenSeatsNow(g);
            var (dayInside, dayCapacity) = GaugeInfo.GuestsNow(g);
            Assert.Greater(openSeats, 0);
            Assert.AreEqual(0, dayInside);
            Assert.AreEqual(NightNumbers.Capacity(openSeats), dayCapacity);
            Assert.Greater(dayCapacity, openSeats);

            Assert.IsTrue(g.OpenNight());
            var (_, nightCapacity) = GaugeInfo.GuestsNow(g);
            Assert.AreEqual(dayCapacity, nightCapacity);

            var sim = g.Find<NightShift>().Sim;
            sim.Plan.tables[0].open = false;
            var (_, closedCapacity) = GaugeInfo.GuestsNow(g);
            Assert.AreEqual(0, closedCapacity);
        }

        [Test] public void Guests_tip_shows_open_seats_and_is_english()
        {
            var g = Make.Day(new NightShift(), new VenueStats(), new Staff());
            var table = Catalog.Get("hilo").NewData();
            table.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(table);
            var staff = g.Find<Staff>();
            staff.ForceHire(Role.Dealer);
            staff.FillTables();

            string tip = GaugeInfo.GuestsTip(g);
            StringAssert.Contains("hall capacity", tip);
            StringAssert.Contains("open seats", tip);
            StringAssert.Contains("More seats let more guests come in.", tip);
            Assert.IsFalse(LangCheck.IsTurkish(tip));

            string none = GaugeInfo.GuestsTip(null);
            StringAssert.Contains("hall capacity", none);
            StringAssert.Contains("More seats let more guests come in.", none);
            Assert.IsFalse(LangCheck.IsTurkish(none));
        }
    }
}
