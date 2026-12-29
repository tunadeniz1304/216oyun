using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Jeton itici (#969): ödeme, makinedeki el, gece ve kayıt.
    public class CoinPusherTests
    {
        const string Key = "coinpusher";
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
            g.NewGame(969); g.MoveIn(Make.Room(), 1500);
            world = World.I = new GameObject("CoinWorld").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("CoinRoom").AddComponent<RoomView>();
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

        [Test] public void The_shop_card_tells_the_payout()
        {
            Open(out _, out _);
            var def = Catalog.Get(Key); var d = def.NewData();
            Assert.AreEqual("Coin pusher", HouseEdge.Of(Key).name);
            CollectionAssert.Contains(VenueDefs.Of(2).games, Key); CollectionAssert.DoesNotContain(VenueDefs.Of(1).games, Key);
            Assert.AreEqual(900, ItemStats.Of(Key).price);
            Assert.AreEqual(.08f, HouseEdge.Edge(d), .0001f);
            HouseEdge.SetPayout(d, 10); Assert.AreEqual(86, HouseEdge.PayoutOf(d));
            HouseEdge.SetPayout(d, 100); Assert.AreEqual(96, HouseEdge.PayoutOf(d));
            Assert.IsFalse(HouseEdge.NeedsDealer(Key)); Assert.IsTrue(def.Machine); Assert.IsTrue(Renovation.IsMachine(Key));
            Assert.AreEqual(1, Catalog.Build(d).seats.Count(s => s.kind == SeatKind.Slot));
        }

        /// Yüz bin el, her biri $100. Şans payı ±%2 (üç standart sapma).
        [Test] public void The_house_keeps_what_the_card_says([Values(86, 92, 96)] int payout)
        {
            var info = HouseEdge.Of(Key); var dice = new System.Random(payout); long take = 0;
            for (int i = 0; i < 100000; i++) take += HouseEdge.Deal(info, 100, (100 - payout) / 100f, dice);
            Assert.AreEqual((100 - payout) / 100f, take / 1e7f, .02f);
        }

        /// Raf öne gidip geri gelir; jetonlar yalnız kazanan elde tepsiye düşer.
        [Test] public void Coins_fall_only_when_the_player_wins([Values(false, true)] bool still)
        {
            Effects.Fewer = still;
            Open(out _, out _);
            var item = Place();
            var round = new CoinRound(item.transform.GetChild(0));
            var dice = new System.Random(1);
            foreach (int hand in new[] { 1, -1, 1, 1, -1 })
            {
                round.Begin(new int?[] { hand }, dice);
                Assert.AreEqual(0, round.Fallen);
                float most = 0;
                while (!round.Landed) { round.Step(.05f); most = Mathf.Max(most, round.Pushed01); }
                Assert.AreEqual(hand > 0 ? CoinRound.Prize : 0, round.Fallen);
                Assert.AreEqual(still ? 0 : 1, most, .02f);
                while (!round.Ready) round.Step(.05f);
                Assert.AreEqual(0, round.Pushed01, .001f);
            }
            round.Clear(); Assert.AreEqual(0, round.Fallen); Assert.IsFalse(round.Playing);
        }

        /// Masanın çıkardığı her ses listede olmalı, yoksa sessizce atılır.
        [Test] public void Every_sound_of_the_round_is_heard()
        {
            Open(out _, out _);
            var item = Place(); var said = new System.Collections.Generic.List<string>();
            var round = new CoinRound(item.transform.GetChild(0));
            round.Sounded = (sound, _) => said.Add(sound);
            round.Begin(new int?[] { 1 }, new System.Random(1));
            while (!round.Ready) round.Step(.05f);
            Assert.IsNotEmpty(said);
            foreach (var sound in said) CollectionAssert.Contains(TableSounds.All, sound);
            Assert.AreEqual("coinpusher", GamePacks.Of(Key).HandSound);
            Assert.AreEqual("coinpusher", HallSounds.SoundOf(Key));
            Assert.AreEqual("coinpusher", TableSounds.Of(Key));
            Assert.IsTrue(TableSounds.Main("coinpusher"));
            Assert.IsTrue(SoundKit.All.Any(s => s.name == "coinpusher"));
            CollectionAssert.Contains(said, "coinpusher", "jeton düşüşü kendi sesiyle duyulur");
            CollectionAssert.Contains(said, "chips", "kazanan jetonlar tepsiye dökülür");
            CollectionAssert.DoesNotContain(said, "clack", "çarkıfelek sesi kalmadı");
        }

        [Test] public void A_night_is_played_reported_and_saved()
        {
            var g = Open(out var staff, out var shift);
            var item = Place();
            int cash = g.Cash;
            Assert.IsTrue(Machines.Preview(Key));
            Assert.IsNull(staff.OutOfUse(item.data));
            item.Bets.Step(.1f, Array.Empty<bool>()); Assert.IsTrue(item.Bets.InHand(0));
            for (int i = 0; i < 100; i++) item.Bets.Step(.1f, Array.Empty<bool>());
            Assert.IsFalse(item.Bets.Shown(0)); Assert.AreEqual(cash, g.Cash);
            Make.PlayNight(g);
            var table = shift.Sim.Plan.tables.Single();
            Assert.Greater(table.hands, 0);
            Assert.AreEqual(table.take, g.Report.lines.Single(r => r.why == "Coin pusher" && !r.day && r.stat == Stat.Cash).amount);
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
