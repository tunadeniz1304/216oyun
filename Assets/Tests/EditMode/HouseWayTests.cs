using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Evin tarzı (#849): üç kapı, iki güçlü bir zayıf yan, mekân başına tek değişiklik.
    public class HouseWayTests
    {
        Game g; HouseWay house; Events events;
        bool hold;
        [SetUp] public void Hold() { hold = Sim.Hold; Sim.Hold = false; }
        [TearDown] public void Close() { Game.Close(); Sim.Hold = hold; }

        void Open(int tier = 2)
        {
            g = Make.Map(Game.FindSystems().ToArray()); house = g.Find<HouseWay>(); events = g.Find<Events>();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0); g.RoomEmpty = () => false; g.Set(Stat.Cash, 50000, "test"); events.Data.waiting.Clear();
        }
        void Answer(string key) { events.Pick(key); events.Continue(); }

        [Test] public void The_first_venue_is_not_asked() { Open(1); Assert.IsFalse(house.Asks); events.Step(); Assert.IsNull(events.Card); Assert.IsFalse(events.Open("9.8")); }

        [Test] public void A_new_venue_asks_once_on_its_first_morning()
        {
            Open(); events.Step(); Assert.AreEqual("9.8", events.Card.what.Id);
            CollectionAssert.AreEqual(new[] { "high", "full", "back" }, events.Card.choices.Select(c => c.key));
            Answer("high"); Assert.AreEqual(Way.High, house.Now); events.Step(); Assert.IsNull(events.Card);
        }

        [Test] public void Every_door_shows_two_strengths_and_one_weakness_and_does_exactly_that()
        {
            Open(3); events.Open("9.8");
            foreach (var r in WayNumbers.All)
            {
                Assert.AreEqual(2, r.strong.Length); string note = events.Card.choices.Single(c => c.key == r.key).note;
                foreach (var e in r.strong.Append(r.weak)) StringAssert.Contains($"{e.tag} x{Lang.Dec(e.times, "0.##")}", note);
                foreach (var e in r.strong) Assert.IsTrue(e.mod == Mod.HeatGain || e.mod == Tycoon.Guests.PullOf(GuestType.Undercover) ? e.times < 1 : e.times > 1, e.tag);
                Assert.Less(r.weak.times, 1);
                house.ResetData(); var was = r.strong.Append(r.weak).Select(e => g.Value(e.mod)).ToArray();
                Assert.IsTrue(house.Pick(r.way)); int i = 0;
                foreach (var e in r.strong.Append(r.weak)) Assert.AreEqual(was[i++] * e.times, g.Value(e.mod), .001f, r.name + " " + e.tag);
            }
        }

        [Test] public void The_way_can_change_only_once_per_venue()
        {
            Open(); Assert.IsTrue(house.Pick(Way.High)); Assert.IsTrue(house.Pick(Way.High)); Assert.IsTrue(house.CanPick, "aynısını seçmek hakkı yakmaz");
            Assert.IsTrue(house.Pick(Way.Back)); Assert.IsFalse(house.CanPick); Assert.IsFalse(house.Pick(Way.Full)); Assert.AreEqual(Way.Back, house.Now); Assert.IsFalse(events.Open("9.8"));
            g.OpenMap(); g.MoveIn(VenueDefs.Of(3).Make(), 0); Assert.AreEqual(Way.None, house.Now); Assert.IsTrue(house.CanPick); Assert.IsTrue(house.Asks);
        }

        [Test] public void Running_out_of_time_keeps_the_way_you_have()
        {
            Open(); events.Open("9.8"); Assert.AreEqual("full", events.TimeoutChoice.key); Answer("back");
            events.Open("9.8"); Assert.AreEqual("back", events.TimeoutChoice.key); Answer("back"); Assert.IsTrue(house.CanPick);
        }

        [Test] public void The_choice_survives_the_save_and_old_saves_are_not_stopped()
        {
            Open(); house.Pick(Way.High); house.Pick(Way.Full); var json = JsonUtility.ToJson(g.ToSave());
            Game.Close(); g = Game.Open(Game.FindSystems()); g.Load(JsonUtility.FromJson<SaveFile>(json)); house = g.Find<HouseWay>(); Assert.AreEqual(Way.Full, house.Now); Assert.IsFalse(house.CanPick);
            var old = JsonUtility.FromJson<SaveFile>(json); old.systems.RemoveAll(s => s.id == house.Id); old.core.night += 3;
            Game.Close(); g = Game.Open(Game.FindSystems()); g.Load(old); house = g.Find<HouseWay>(); Assert.AreEqual(Way.None, house.Now); Assert.IsFalse(house.Asks); Assert.IsTrue(house.CanPick);
        }

        [Test] public void The_light_follows_the_way_only_a_little()
        {
            Open(); Assert.AreEqual(Vector3.one, HouseWay.Light);
            foreach (var r in WayNumbers.All) { house.ResetData(); house.Pick(r.way); Assert.AreEqual(r.light, HouseWay.Light); Assert.Less((r.light - Vector3.one).magnitude, .25f); }
        }
    }
}
