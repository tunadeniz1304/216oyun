using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Kind = Casino.Tycoon.DailyOrder.Kind;
using Choice = Casino.Tycoon.DailyOrder.Choice;

namespace Casino.Tests
{
    public class GoalPanelTests
    {
        Game g;
        DailyOrder order;

        [TearDown] public void Down() => Game.Close();

        void Start()
        {
            g = Make.Map(order = new DailyOrder(), new NightShift(), new CityNights(), new LateGoals());
            g.Core.night = 3;
            g.MoveIn(VenueDefs.Of(3).Make(), 0);
            var table = Catalog.Get("hilo").NewData();
            table.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(table);
        }

        void Night(int hands)
        {
            Assert.IsTrue(g.OpenNight());
            g.Tick(2);
            var sim = g.Find<NightShift>().Sim;
            Assert.IsNotEmpty(sim.Guests);
            sim.Plan.tables.Single().hands = hands;
            g.CloseEarly();
            g.NextDay();
        }

        int Target(Kind kind)
        {
            for (int seed = 0; seed < 100; seed++)
            {
                g.Core.seed = seed;
                order.Data.kind = Kind.None;
                order.DayStart();
                if (order.Data.kind == kind) return order.Data.target;
            }
            Assert.Fail("No order: " + kind);
            return 0;
        }

        void Reload(SaveFile save)
        {
            g = Game.Open(order = new DailyOrder(), new NightShift(), new CityNights(), new LateGoals());
            g.Load(JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(save)));
        }

        [Test] public void Lower_median_ignores_a_peak_and_drops_the_oldest_of_four()
        {
            Start();
            Night(10);
            Assert.AreEqual(11, Target(Kind.Hands));
            Night(1000);
            Assert.AreEqual(11, Target(Kind.Hands));
            Night(20);
            Reload(g.ToSave());
            Assert.AreEqual(22, Target(Kind.Hands));
            Assert.AreEqual(22, Target(Kind.GameHands));
            Night(40);
            CollectionAssert.AreEqual(new[] { 1000, 20, 40 }, order.Data.nights.Select(n => n.hands));
            Assert.AreEqual(45, Target(Kind.Hands));
        }

        [Test] public void Game_uses_only_the_nights_it_was_played()
        {
            Start();
            Night(40);
            Night(0);
            Night(10);
            Assert.AreEqual(11, Target(Kind.GameHands));
            Night(0);
            Assert.AreEqual(11, Target(Kind.GameHands));
        }

        [Test] public void Special_and_empty_nights_do_not_replace_ordinary_history()
        {
            Start();
            g.Find<CityNights>().Data.holiday = g.Night;
            Night(80);
            Reload(g.ToSave());
            order.DayStart();
            Assert.IsFalse(order.Visible);
            Night(10);
            g.Find<LateGoals>().Data.galaNight = g.Night;
            Night(90);
            var city = g.Find<CityNights>().Data;
            city.pressFrom = city.pressUntil = g.Night;
            Night(100);
            Assert.AreEqual(100, order.Data.hands);
            Assert.IsTrue(g.OpenNight());
            g.CloseEarly();
            g.NextDay();
            Assert.AreEqual(0, order.Data.guests);
            Assert.AreEqual(1, order.Data.nights.Count);
            Assert.AreEqual(11, Target(Kind.Hands));
        }

        [Test] public void Old_save_counts_once_and_moving_clears_both_histories()
        {
            Start();
            var save = g.ToSave();
            save.systems.Single(s => s.id == order.Id).json =
                @"{""hands"":36,""guests"":5,""games"":[{""key"":""hilo"",""n"":36}]}";
            Reload(save);
            Assert.AreEqual(40, Target(Kind.GameHands));
            Night(80);
            Assert.AreEqual(40, Target(Kind.Hands));
            Assert.AreEqual(2, order.Data.nights.Count);
            order.Data.streak = 2;
            order.MovedIn();
            Assert.IsEmpty(order.Data.nights);
            Assert.IsEmpty(order.Data.games);
            Assert.AreEqual(0, order.Data.guests);
            Assert.AreEqual(0, order.Data.hands);
            Assert.AreEqual(0, order.Data.streak);
        }

        void Finish(Choice choice = Choice.Accepted, bool hit = true)
        {
            order.Data.kind = Kind.Hands;
            order.Data.target = hit ? 1 : 50;
            if (choice != Choice.Pending) order.Answer(choice == Choice.Accepted);
            Night(10);
        }

        [Test] public void Three_completions_pay_once_across_reload_then_start_again()
        {
            Start();
            Finish();
            Finish();
            Reload(g.ToSave());
            Assert.AreEqual(2, order.Data.streak);
            Finish();
            Assert.AreEqual(0, order.Data.streak);
            Assert.AreEqual(1, g.Report.lines.Single(l => l.stat == Stat.Reputation && l.why == "Daily order streak").amount);
            Assert.AreEqual(1, g.Report.good.Count(x => x == "3 daily orders in a row. Reputation +1"));
            Finish();
            Assert.AreEqual(1, order.Data.streak);
            Assert.IsFalse(g.Report.good.Any(x => x.Contains("in a row")));
        }

        [TestCase(Choice.Refused)]
        [TestCase(Choice.Accepted)]
        [TestCase(Choice.Pending)]
        public void Refusal_miss_or_silence_breaks_the_run(Choice choice)
        {
            Start();
            Finish();
            Finish();
            Finish(choice, false);
            Assert.AreEqual(0, order.Data.streak);
            Finish();
            Assert.AreEqual(1, order.Data.streak);
        }

        [Test] public void Casino_has_thirteen_places_and_one_hotel_front()
        {
            var goals = new Goals();
            g = Make.Map(goals, new Rooms());
            g.MoveIn(VenueDefs.Of(3).Make(), 0);
            Assert.AreEqual(13, Rooms.Limit); // sekiz yer, sayım odası (#1004), yükleme kapısı (#1007), mutfak (#1005), bahis salonu (#1008) ve teras (#1006)
            Assert.AreEqual(13, Rooms.OnSale.Count(r => !r.outside));
            CollectionAssert.AreEqual(new[] { RoomKind.Front, RoomKind.Restaurant }, Rooms.OnSale.Where(r => r.outside).Select(r => r.kind)); // lokanta (#935), mutfak (#1005) ve teras (#1006) hedefe girmez
            Assert.AreEqual("Open all rooms and the hotel front. Restaurant, kitchen and terrace are optional", Goals.Of(Goals.EveryRoom).text);
            Assert.AreEqual("0 / 12", goals.Progress(Goals.EveryRoom));
            g.Venue.hall.works.Add(nameof(RoomKind.Front));
            Assert.IsEmpty(Rooms.Owned);
            Assert.AreEqual("1 / 12", goals.Progress(Goals.EveryRoom));
        }
    }
}
