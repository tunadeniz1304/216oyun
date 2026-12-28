using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class AutoRouletteTests
    {
        const string Key = "autoroulette";
        World previous, world;
        bool fewer, oldMenu;

        [SetUp] public void Up()
        {
            previous = World.I;
            Game.Close();
            oldMenu = GameMode.OldMenu;
            GameMode.OldMenu = false;
            fewer = Effects.Fewer;
            ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = previous;
            GameMode.OldMenu = oldMenu;
            if (Effects.Fewer != fewer) Effects.Fewer = fewer;
        }

        [Test] public void Single_zero_pays_the_advertised_edge_over_a_hundred_thousand_hands()
        {
            var d = Catalog.Get(Key).NewData();
            var info = HouseEdge.Of(Key);
            Assert.AreEqual("Single zero", info.rules.Single().name);
            StringAssert.Contains("2.7%", EdgePanel.Say(d, 3));
            var table = new GameTable { type = Key, edge = HouseEdge.Edge(d) };
            Assert.AreEqual(1f / 37, table.edge);
            var dice = new System.Random(972);
            var gains = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 100000; i++) gains.Add(table.Hand(100, dice));
            CollectionAssert.AreEquivalent(new[] { 100, -100, -200, -800, -3500 }, gains);
            Assert.AreEqual(table.edge, (double)table.take / table.bets, .0002);
            var regular = HouseEdge.Of("roulette");
            Assert.Less(8 * info.stake / info.pace, regular.stake / regular.pace);
            Assert.AreEqual("Roulette", regular.name);
            Assert.AreEqual(2, regular.rules.Length);
            Assert.IsTrue(HouseEdge.NeedsDealer("roulette"));
            Assert.IsNull(GamePacks.Of("roulette"));
        }

        static Game CasinoDay(params GameSystem[] systems)
        {
            var game = Game.Open(systems);
            game.NewGame(972);
            Assert.IsTrue(game.MoveIn(Make.Room(3), 0));
            game.Set(Stat.Cash, 60000, "test");
            return game;
        }

        [Test] public void Casino_only_machine_opens_without_staff_reports_and_reloads()
        {
            var shift = new NightShift();
            var staff = new Staff();
            var g = CasinoDay(shift, new ItemShop(), staff);
            var def = Catalog.Get(Key);
            Assert.IsTrue(GameMode.InShop(def));
            for (int tier = 1; tier <= 3; tier++)
            {
                g.Venue.tier = tier;
                Assert.AreEqual(tier < 3, GameMode.Locked(def));
                Assert.AreEqual(tier == 3, VenueDefs.Of(tier).games.Contains(Key));
            }
            var d = def.NewData();
            Assert.AreEqual(3200, ItemStats.Price(d));
            Assert.IsTrue(ItemStats.Breaks(Key));
            Assert.IsTrue(def.Machine);
            Assert.IsFalse(Staff.NeedsDealer(d));
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            Assert.IsEmpty(staff.EmptyTables());
            Assert.AreEqual(0, staff.BulkDealerSummary().count);
            Assert.IsNull(g.OutOfUse(d));
            Make.PlayNight(g);
            var table = shift.Sim.Plan.tables.Single();
            Assert.IsTrue(table.loud);
            Assert.AreEqual(8, table.seats);
            Assert.Greater(table.hands, 0);
            Assert.AreEqual(table.take, g.Report.lines.Single(r => !r.day && r.stat == Stat.Cash && r.why == "Electronic roulette").amount);
            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var loaded = Game.Open(new NightShift(), new ItemShop(), new Staff());
            loaded.Load(save);
            var again = loaded.Venue.hall.items.Single();
            Assert.AreEqual(Key, again.type);
            Assert.AreEqual(1f / 37, HouseEdge.Edge(again));
            Assert.IsNull(loaded.OutOfUse(again));
            Game.Close();
            GameMode.OldMenu = true;
            Assert.IsNull(HouseEdge.Of(Key));
            Assert.IsFalse(Catalog.All.Exists(card => card.key == Key));
        }

        [Test] public void Machine_room_power_and_sounds_follow_the_dealerless_table()
        {
            var rooms = new Rooms();
            var works = new Renovation();
            var g = CasinoDay(rooms, works);
            g.Venue.hall.room.w = CasinoVenue.Width;
            Assert.IsTrue(rooms.Buy(Rooms.Def(RoomKind.SlotHall)));
            var at = Rooms.Area(RoomKind.SlotHall).Value.center;
            Assert.IsNull(Rooms.WhyNotHere(Key, at));
            Assert.IsNotNull(Rooms.WhyNotHere("roulette", at));
            Assert.IsTrue(Renovation.IsMachine(Key));
            Assert.AreEqual("wheel", HallSounds.SoundOf(Key));
            Assert.AreEqual("wheel", TableSounds.Of(Key));
            Assert.AreEqual("beep", WinSignature.Sound(Key));
            CollectionAssert.DoesNotContain(Machines.Keys, Key);
            for (int i = 0; i <= VenueNumbers.MachineLimit; i++)
            {
                var d = Catalog.Get(Key).NewData();
                d.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(d);
                Assert.AreEqual(1, Renovation.Machines(d));
                Assert.AreEqual(i < VenueNumbers.MachineLimit ? null : Renovation.NoPower, works.OutOfUse(d));
            }
        }

        PlacedItem Place()
        {
            var g = CasinoDay(new ItemShop(), new Machines());
            world = World.I = new GameObject("World").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(g.Venue.hall, false);
            var d = Catalog.Get(Key).NewData();
            Assert.IsTrue(ItemShop.FindSpot(world, d));
            var item = world.Add(d);
            Assert.AreEqual(8, item.built.seats.Count);
            Assert.IsTrue(item.built.seats.All(s => s.kind == SeatKind.Table && s.height > 0));
            Assert.IsNull(item.Ball);
            Assert.IsEmpty(item.Screens);
            return item;
        }

        [Test] public void Wheel_turns_idle_and_ball_lands_on_the_winning_colour()
        {
            Effects.Fewer = false;
            var item = Place();
            var wheel = item.transform.Find("Model/wheel");
            var ball = item.transform.Find("Model/ball");
            Transform Screen(int i) => item.transform.Find("Model/" + AutoRouletteRound.Glow(i));
            Mesh Face(int i) => Screen(i).GetComponent<MeshFilter>().sharedMesh;
            var red = Face(0);
            var black = Face(1);
            var taken = new bool[8];
            item.Bets.Step(.5f, taken);
            Assert.AreNotEqual(Quaternion.identity, wheel.localRotation);
            taken[0] = taken[2] = taken[7] = true;
            item.Bets.Step(0, taken);
            item.Bets.Played(0, -100);
            item.Bets.Played(2, 100);
            item.Bets.Played(7, -200);
            item.Bets.Step(.2f, taken);
            for (int i = 0; i < 8; i++)
                Assert.AreEqual(taken[i], Screen(i).gameObject.activeSelf);
            item.Bets.Step(2.9f, taken);
            Assert.IsTrue(item.Bets.Told(0));
            Assert.IsTrue(ball.gameObject.activeSelf);
            var delta = Quaternion.Inverse(wheel.localRotation) * (ball.localPosition - wheel.localPosition);
            float pocket = Mathf.Repeat(Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg, 360) * RouletteBall.Pockets / 360;
            Assert.AreEqual(.5f, pocket - Mathf.Floor(pocket), .001f);
            var colour = RouletteBall.ColourOf((int)pocket);
            Assert.AreNotEqual(RouletteBall.Colour.Green, colour);
            Assert.AreEqual(colour == RouletteBall.Colour.Red ? red : black, Face(0));
            Assert.AreEqual(Face(0), Face(7));
            Assert.AreNotEqual(Face(0), Face(2));
            Assert.AreEqual(.033f, delta.y, .0001f);
        }

        [Test] public void Fewer_effects_preview_only_reveals_the_ball_in_its_pocket()
        {
            Effects.Fewer = true;
            var item = Place();
            var wheel = item.transform.Find("Model/wheel");
            var ball = item.transform.Find("Model/ball");
            var empty = new bool[8];
            int cash = Game.I.Cash;
            Assert.IsTrue(Machines.Preview(Key));
            item.Bets.Step(.5f, empty);
            Assert.IsFalse(ball.gameObject.activeSelf);
            item.Bets.Step(2.5f, empty);
            Assert.IsTrue(ball.gameObject.activeSelf);
            var position = ball.localPosition;
            item.Bets.Step(.4f, empty);
            Assert.AreEqual(position, ball.localPosition);
            Assert.AreEqual(Quaternion.identity, wheel.localRotation);
            Assert.AreEqual(cash, Game.I.Cash);
        }
    }
}
