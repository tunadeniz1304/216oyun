using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Bingo (#984): kural, çekiliş, yer, gece ve kayıt.
    public class BingoTests
    {
        const string Key = "bingo";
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
            g.NewGame(984); g.MoveIn(Make.Room(2), 1500); (g.Venue.hall.room.w, g.Venue.hall.room.d) = (14, 12);
            world = World.I = new GameObject("BingoWorld").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("BingoRoom").AddComponent<RoomView>();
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
            Assert.AreEqual("Bingo", HouseEdge.Of(Key).name);
            Assert.IsTrue(GameMode.InShop(def)); Assert.IsFalse(GameMode.Locked(def));
            CollectionAssert.Contains(VenueDefs.Of(2).games, Key); CollectionAssert.DoesNotContain(VenueDefs.Of(1).games, Key);
            Assert.AreEqual(2000, ItemStats.Of(Key).price);
            Assert.AreEqual(.08f, HouseEdge.Edge(d));
            Assert.IsTrue(HouseEdge.NeedsDealer(Key));
            Assert.AreEqual(20, Catalog.Build(d).seats.Count(s => s.kind == SeatKind.Table));
            Assert.AreEqual(1, Catalog.Build(d).seats.Count(s => s.kind == SeatKind.Dealer));
        }

        /// Yüz bin el, her biri $100. Şans payı ±%2 (üç standart sapma).
        [Test] public void The_house_keeps_what_the_card_says()
        {
            var info = HouseEdge.Of(Key); var dice = new System.Random(984); long take = 0;
            for (int i = 0; i < 100000; i++) { int gain = HouseEdge.Deal(info, 100, Bingo.HouseShare, dice); Assert.IsTrue(gain is 100 or -400 or -1400); take += gain; }
            Assert.AreEqual(Bingo.HouseShare, take / 1e7f, .02f);
        }

        /// Kazananın kartı dolar, kaybedeninki eksik kalır, oynamayanınki boştur.
        [Test] public void The_winner_fills_the_card([Values(false, true)] bool still)
        {
            Effects.Fewer = still;
            Open(out _, out _);
            var item = Place();
            var round = new TombalaRound(item.transform.GetChild(0), Bingo.Players, Bingo.Marks);
            var dice = new System.Random(1);
            foreach (var hand in new[] { new int?[] { 1, -1, null, -1 }, new int?[] { -1, -1, -1, -1 }, new int?[] { 1, 1, null, null } })
                for (int n = 0; n < 10; n++)
                {
                    round.Begin(hand, dice);
                    round.Step(.05f); Assert.AreEqual(0, round.Marked(0));
                    while (!round.Landed) round.Step(.05f);
                    for (int i = 0; i < hand.Length; i++)
                    {
                        Assert.AreEqual(hand[i] == 1, round.IsFull(i));
                        if (hand[i] == null) Assert.AreEqual(0, round.Marked(i));
                        else if (hand[i] == 1) Assert.AreEqual(Bingo.Marks, round.Marked(i));
                        else Assert.That(round.Marked(i), Is.InRange(1, Bingo.Marks - 1));
                    }
                    while (!round.Ready) round.Step(.05f);
                }
            round.Hide(0); Assert.AreEqual(0, round.Marked(0));
            round.Clear(); Assert.IsFalse(round.IsFull(1)); Assert.IsFalse(round.Playing);
        }

        /// Masanın çıkardığı her ses listede olmalı, yoksa sessizce atılır.
        [Test] public void Every_sound_of_the_round_is_heard()
        {
            Open(out _, out _);
            var item = Place(); var said = new System.Collections.Generic.List<string>();
            var round = (TombalaRound)GamePacks.Of(Key).MakeRound(item.transform.GetChild(0), null, Bingo.Players);
            round.Sounded = (sound, _) => said.Add(sound);
            round.Begin(new int?[] { 1, -1, -1, -1 }, new System.Random(1));
            while (!round.Ready) round.Step(.05f);
            Assert.IsNotEmpty(said);
            foreach (var sound in said) CollectionAssert.Contains(TableSounds.All, sound);
            Assert.AreEqual("bingo", GamePacks.Of(Key).HandSound);
            Assert.AreEqual("bingo", HallSounds.SoundOf(Key));
            Assert.AreEqual("bingo", TableSounds.Of(Key));
            Assert.IsTrue(TableSounds.Main("bingo"));
            Assert.IsTrue(SoundKit.All.Any(s => s.name == "bingo"));
            CollectionAssert.Contains(said, "bingo", "top düşüşü bingonun imza sesiyle duyulur");
            CollectionAssert.DoesNotContain(said, "clack", "çarkıfelek sesi kalmadı");
        }

        [Test] public void A_night_is_played_reported_and_saved()
        {
            var g = Open(out var staff, out var shift);
            var item = Place();
            int cash = g.Cash;
            Assert.IsTrue(Machines.Preview(Key));
            Assert.IsNotNull(staff.OutOfUse(item.data), "sunucusuz oynanmaz");
            staff.Assign(staff.ForceHire(Role.Dealer), item.data.id);
            Assert.IsNull(staff.OutOfUse(item.data));
            item.Bets.Step(.1f, Array.Empty<bool>()); Assert.IsTrue(item.Bets.InHand(0));
            for (int i = 0; i < 100; i++) item.Bets.Step(.1f, Array.Empty<bool>());
            Assert.IsFalse(item.Bets.Shown(0)); Assert.AreEqual(cash, g.Cash);
            Make.PlayNight(g);
            var table = shift.Sim.Plan.tables.Single();
            Assert.Greater(table.hands, 0);
            Assert.AreEqual(table.take, g.Report.lines.Single(r => r.why == "Bingo" && !r.day && r.stat == Stat.Cash).amount);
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
