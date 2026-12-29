using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Tombala (#966): kural, masadaki el, gece ve kayıt.
    public class TombalaTests
    {
        const string Key = "tombala";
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
            g.NewGame(966); g.MoveIn(Make.Room(), 1500);
            world = World.I = new GameObject("TombalaWorld").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("TombalaRoom").AddComponent<RoomView>();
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
            Assert.AreEqual("Tombala", HouseEdge.Of(Key).name);
            Assert.IsTrue(GameMode.InShop(def)); Assert.IsFalse(GameMode.Locked(def));
            CollectionAssert.Contains(VenueDefs.Of(1).games, Key);
            Assert.AreEqual(450, ItemStats.Of(Key).price);
            Assert.AreEqual(.08f, HouseEdge.Edge(d));
            Assert.IsFalse(HouseEdge.NeedsDealer(Key)); Assert.IsFalse(def.Machine);
            Assert.AreEqual(4, Catalog.Build(d).seats.Count(s => s.kind == SeatKind.Table));
            Assert.AreEqual(0, Catalog.Build(d).seats.Count(s => s.kind == SeatKind.Dealer));
        }

        /// Yüz bin el, her biri $100. Şans payı ±%2 (üç standart sapma).
        [Test] public void The_house_keeps_what_the_card_says()
        {
            var info = HouseEdge.Of(Key); var dice = new System.Random(966); long take = 0;
            for (int i = 0; i < 100000; i++) { int gain = HouseEdge.Deal(info, 100, Tombala.HouseShare, dice); Assert.IsTrue(gain is 100 or -400); take += gain; }
            Assert.AreEqual(Tombala.HouseShare, take / 1e7f, .02f);
        }

        /// Kazananın kartı dolar, kaybedeninki eksik kalır, oynamayanınki boştur.
        [Test] public void The_winner_fills_the_card([Values(false, true)] bool still)
        {
            Effects.Fewer = still;
            Open(out _, out _);
            var item = Place();
            var round = new TombalaRound(item.transform.GetChild(0), Tombala.Players);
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
                        else if (hand[i] == 1) Assert.AreEqual(TombalaRound.Marks, round.Marked(i));
                        else Assert.That(round.Marked(i), Is.InRange(1, TombalaRound.Marks - 1));
                    }
                    while (!round.Ready) round.Step(.05f);
                }
            round.Hide(0); Assert.AreEqual(0, round.Marked(0));
            round.Clear(); Assert.IsFalse(round.IsFull(1)); Assert.IsFalse(round.Playing);
        }

        /// Kafes kendi kendine dönmez (#1172): kolun yanındaki iki sandalyeden biri oynuyorsa o çevirir, eli kolda kalır.
        [Test] public void The_cage_turns_only_by_a_hand()
        {
            Effects.Fewer = false; Open(out _, out _);
            var item = Place(); var visual = item.transform.GetChild(0); var cage = visual.Find(TombalaRound.Cage);
            var round = new TombalaRound(visual, Tombala.Players, turners: new[] { 2, 0 });
            foreach (var (hand, turner) in new[] { (new int?[] { -1, -1, 1, null }, 2), (new int?[] { -1, 1, null, null }, 0), (new int?[] { null, 1, null, -1 }, -1) })
            {
                round.Begin(hand, new System.Random(1)); Assert.AreEqual(turner, round.Turner); bool turned = false;
                while (!round.Landed)
                {
                    var before = cage.localRotation; round.Step(.05f);
                    if (Quaternion.Angle(before, cage.localRotation) < .5f) continue;
                    turned = true;
                    if (round.Time < TombalaRound.Turned) Assert.Less((round.ThrowerHand(turner).Value - (cage.localPosition + cage.localRotation * TombalaRound.TombalaGrip)).magnitude, .001f, "el kolda");
                }
                Assert.AreEqual(turner >= 0, turned);
                for (int s = 0; s < Tombala.Players; s++) if (s != turner) Assert.IsNull(round.ThrowerHand(s));
            }
        }

        /// Masanın çıkardığı her ses listede olmalı, yoksa sessizce atılır.
        [Test] public void Every_sound_of_the_round_is_heard()
        {
            Open(out _, out _);
            var item = Place(); var said = new System.Collections.Generic.List<string>();
            var round = (TombalaRound)GamePacks.Of(Key).MakeRound(item.transform.GetChild(0), null, Tombala.Players);
            round.Sounded = (sound, _) => said.Add(sound);
            round.Begin(new int?[] { 1, -1, -1, -1 }, new System.Random(1));
            while (!round.Ready) round.Step(.05f);
            Assert.IsNotEmpty(said);
            foreach (var sound in said) CollectionAssert.Contains(TableSounds.All, sound);
            Assert.AreEqual("tombala", GamePacks.Of(Key).HandSound);
            Assert.AreEqual("tombala", HallSounds.SoundOf(Key));
            Assert.AreEqual("tombala", TableSounds.Of(Key));
            Assert.IsTrue(TableSounds.Main("tombala"));
            Assert.IsTrue(SoundKit.All.Any(s => s.name == "tombala"));
            CollectionAssert.Contains(said, "tombala", "top düşüşü oyunun imza sesiyle duyulur");
            CollectionAssert.DoesNotContain(said, "peg", "plinko sesi kalmadı");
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
            Assert.AreEqual(table.take, g.Report.lines.Single(r => r.why == "Tombala" && !r.day && r.stat == Stat.Cash).amount);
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
