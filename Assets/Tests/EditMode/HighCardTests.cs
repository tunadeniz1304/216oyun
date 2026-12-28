using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// High card (#964): kural, masadaki kartlar, gece ve kayıt.
    public class HighCardTests
    {
        const string Key = "highcard";
        World previous, world;
        bool fewer;

        [SetUp] public void Up() { previous = World.I; fewer = Effects.Fewer; Effects.Fewer = false; Game.Close(); GameMode.OldMenu = false; }
        [TearDown] public void Down()
        {
            Game.Close();
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = previous; Effects.Fewer = fewer; GameMode.OldMenu = false;
        }

        Game Open(out Staff staff, out NightShift shift)
        {
            shift = new NightShift(); staff = new Staff();
            var g = Game.Open(shift, new Wear(), new ItemShop(), new Machines(), staff);
            g.NewGame(964); g.MoveIn(Make.Room(), 1500);
            world = World.I = new GameObject("HighCardWorld").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("HighCardRoom").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(g.Venue.hall, false);
            return g;
        }

        PlacedItem Place()
        {
            var d = Catalog.Get(Key).NewData();
            Assert.IsTrue(ItemShop.FindSpot(world, d));
            return world.Add(d);
        }

        [Test] public void The_shop_card_tells_the_rule_and_the_house_share()
        {
            Open(out _, out _);
            var def = Catalog.Get(Key); var d = def.NewData();
            Assert.AreEqual("High card", HouseEdge.Of(Key).name);
            Assert.IsTrue(GameMode.InShop(def)); Assert.IsFalse(GameMode.Locked(def));
            CollectionAssert.Contains(VenueDefs.Of(1).games, Key);
            Assert.AreEqual(500, ItemStats.Of(Key).price);
            Assert.AreEqual(.0288f, HouseEdge.Edge(d));
            Assert.IsTrue(HouseEdge.NeedsDealer(Key)); Assert.IsFalse(def.Machine);
            Assert.AreEqual(3, Catalog.Build(d).seats.Count(s => s.kind == SeatKind.Table));
            Assert.AreEqual(1, Catalog.Build(d).seats.Count(s => s.kind == SeatKind.Dealer));
        }

        /// Yüz bin el, her biri $100. Şans payı ±%1 (üç standart sapma).
        [Test] public void The_house_keeps_what_the_card_says()
        {
            var info = HouseEdge.Of(Key); var dice = new System.Random(964); long take = 0;
            for (int i = 0; i < 100000; i++) { int gain = HouseEdge.Deal(info, 100, HighCard.HouseShare, dice); Assert.AreEqual(100, Math.Abs(gain)); take += gain; }
            Assert.AreEqual(HighCard.HouseShare, take / 1e7f, .01f);
        }

        /// Masada görünen kartlar herkesin sonucuna uyar.
        [Test] public void The_higher_card_wins([Values(false, true)] bool still)
        {
            Effects.Fewer = still;
            Open(out _, out _);
            var item = Place(); var visual = item.transform.GetChild(0);
            var round = new HighCardRound(visual, Catalog.Build(item.data), HighCard.Players);
            var dice = new System.Random(1);
            foreach (var hand in new[] { new int?[] { 1, -1, 0 }, new int?[] { 1, 1, 1 }, new int?[] { -1, null, -1 }, new int?[] { 0, 0, null } })
                for (int n = 0; n < 20; n++)
                {
                    round.Begin(hand, dice);
                    Assert.IsTrue(round.Playing);
                    while (!round.Landed) round.Step(.05f);
                    for (int i = 0; i < hand.Length; i++)
                        if (hand[i] is { } want) Assert.AreEqual(want, Math.Sign(round.Rank(i) - round.DealerRank));
                        else Assert.AreEqual(-1, round.Rank(i));
                    while (!round.Ready) round.Step(.05f);
                }
            round.Hide(0); Assert.AreEqual(-1, round.Rank(0));
            round.Clear(); Assert.AreEqual(-1, round.DealerRank); Assert.IsFalse(round.Playing);
        }

        [Test] public void A_night_is_played_reported_and_saved()
        {
            var g = Open(out var staff, out var shift);
            var item = Place();
            Assert.AreEqual("No dealer", staff.OutOfUse(item.data));
            int cash = g.Cash;
            Assert.IsTrue(Machines.Preview(Key));
            staff.Assign(staff.ForceHire(Role.Dealer), item.data.id);
            item.Bets.Step(.1f, Array.Empty<bool>()); Assert.IsTrue(item.Bets.InHand(0));
            for (int i = 0; i < 100; i++) item.Bets.Step(.1f, Array.Empty<bool>());
            Assert.IsFalse(item.Bets.Shown(0)); Assert.AreEqual(cash, g.Cash);
            Make.PlayNight(g);
            var table = shift.Sim.Plan.tables.Single();
            Assert.Greater(table.hands, 0);
            Assert.AreEqual(table.take, g.Report.lines.Single(r => r.why == "High card" && !r.day && r.stat == Stat.Cash).amount);
            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var loaded = Game.Open(new NightShift(), new Wear(), new ItemShop(), new Staff());
            loaded.Load(save);
            Assert.AreEqual(Key, loaded.Venue.hall.items.Single().type);
        }

        [Test] public void Old_modes_do_not_have_it()
        {
            GameMode.OldMenu = true;
            Assert.IsFalse(Catalog.All.Exists(c => c.key == Key));
        }
    }
}
