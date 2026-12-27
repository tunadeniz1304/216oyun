using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class HotTableTests
    {
        Game game;
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        StoryUI oldUI;
        Random.State dice;
        bool castOff;
        NightFloor floor;
        NightSim sim;
        PlacedItem table;
        Agent winner;
        Probe probe;
        const float Step = .05f;
        int Count => crowd.all.Count(a => a.WatchingTable);

        [SetUp] public void Up()
        {
            Game.Close();
            (oldWorld, oldCrowd, oldUI, dice, castOff) = (World.I, Crowd.I, StoryUI.I, Random.state, PersonCast.Off);
            Random.InitState(913);
            PersonCast.Off = true;
            world = World.I = new GameObject("World").AddComponent<World>();
            crowd = Crowd.I = new GameObject("Crowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            var shift = new NightShift();
            game = Make.Day(shift, floor = new NightFloor(), probe = new Probe());
            game.Core.seed = 913;
            world.data = game.Venue.hall;
            world.data.room.w = 16;
            world.data.room.d = 10;
            var d = Catalog.Get("hilo").NewData();
            d.id = 1;
            world.data.items.Add(d);
            table = new GameObject("Table").AddComponent<PlacedItem>();
            table.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d);
            table.Set(d, pos, rot, false);
            world.items[d.id] = table;
            world.nav.Rebuild(world.data.room, table.NavBlocks());
            Assert.IsTrue(game.OpenNight());
            sim = shift.Sim;
            sim.Plan.tables.Single().seats = 1;
            winner = floor.BodyOf(sim.Bring(GuestType.Local, 1)[0]);
            sim.Run(NightSim.Step);
            winner.Step(Step);
            winner.StartAt(table.seats.First(s => s.spec.kind == SeatKind.Table));
        }

        [TearDown] public void Down()
        {
            floor?.Cheer.Clear();
            WinGlow.Hide();
            Game.Close();
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I, Random.state, PersonCast.Off) = (oldWorld, oldCrowd, oldUI, dice, castOff);
        }

        Agent Idle(float x, float z)
        {
            var a = floor.BodyOf(sim.Bring(GuestType.Local, 1)[0]);
            Assert.IsTrue(a.GoExactly(new Vector2(x, z), Act.Look, 90));
            for (int i = 0; i < 500 && a.Strolling; i++) a.Step(Step);
            Assert.AreEqual("Think", a.StateName);
            return a;
        }

        void Fill()
        {
            for (int i = 0; i < 6; i++) Idle(i * 1.5f - 3.75f, 3.6f);
        }

        void Win(float now = 0) => Assert.IsTrue(floor.Cheer.React(winner, table, now));

        // Yalnız görüntüyü ilerlet. Hesap boşta kalanları eve göndermesin.
        void Frame()
        {
            foreach (var a in crowd.all) if (a.WatchingTable) a.Step(Step);
            floor.Tick(Step);
        }

        [Test] public void Neighbours_arrive_in_two_waves_then_leave_individually()
        {
            Fill();
            Win();
            int first = Count;
            Assert.That(first, Is.InRange(2, 3));
            var walking = new HashSet<Agent>();
            var arrived = new Dictionary<Agent, float>();
            var left = new HashSet<Agent>();
            float start = -1, joined = -1;
            for (int i = 1; i <= 650; i++)
            {
                Frame();
                float now = i * Step;
                Assert.LessOrEqual(Count, 5);
                if (Count > first && joined < 0) joined = now;
                foreach (var a in crowd.all)
                {
                    if (a.WatchingTable && a.Strolling) walking.Add(a);
                    if (a.WatchingTable && walking.Contains(a) && !a.Strolling && !arrived.ContainsKey(a))
                    {
                        if (start < 0) start = now;
                        arrived.Add(a, now);
                        Assert.IsNull(a.seat);
                        Assert.IsTrue(world.nav.IsFree(a.Pos));
                        Assert.Less(Vector2.Distance(a.Pos, table.Footprint.c), 3.5f);
                        foreach (var b in arrived.Keys)
                            if (a != b && b.WatchingTable) Assert.GreaterOrEqual(Vector2.Distance(a.Pos, b.Pos), .6f);
                    }
                    if (!a.WatchingTable && arrived.TryGetValue(a, out float at) && left.Add(a))
                        Assert.That(now - at, Is.InRange(9.95f, 15.1f));
                }
            }
            Assert.That(joined - start, Is.InRange(2.9f, 5.1f));
            Assert.That(arrived.Count, Is.InRange(first + 1, first + 2));
            Assert.AreEqual(arrived.Count, left.Count);
            Assert.Zero(Count);
        }

        PlacedItem Slot(int id, float x)
        {
            var d = Catalog.Get("slot").NewData();
            (d.id, d.x, d.z) = (id, x, 3.6f);
            world.data.items.Add(d);
            var p = new GameObject("Slot").AddComponent<PlacedItem>();
            p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d);
            p.Set(d, pos, rot, false);
            return world.items[d.id] = p;
        }

        // Gerçek gecede boşta gezen neredeyse yoktur: seyirci komşu makinelerden kalkar.
        [Test] public void Players_nearby_get_up_to_watch_one_from_each_game()
        {
            var slots = new[] { Slot(2, -4), Slot(3, 0), Slot(4, 4) };
            world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
            var players = slots.Select(p =>
            {
                var a = floor.BodyOf(sim.Bring(GuestType.Local, 1)[0]);
                a.Step(Step);
                a.StartAt(p.seats.First(s => s.spec.kind == SeatKind.Slot));
                return a;
            }).ToList();
            Win();
            Assert.That(Count, Is.InRange(2, 3));
            Assert.IsTrue(winner.Using);
            var came = players.Where(a => a.WatchingTable).ToList();
            Assert.IsTrue(came.All(a => a.seat == null));
            var near = new HashSet<Agent>();
            for (int i = 0; i < 700; i++)
            {
                Frame();
                foreach (var a in came)
                    if (a.WatchingTable && !a.Strolling && Vector2.Distance(a.Pos, table.Footprint.c) < 3.5f) near.Add(a);
            }
            Assert.AreEqual(came.Count, near.Count);
            Assert.Zero(Count);
        }

        [Test] public void Guests_in_another_room_cannot_join()
        {
            world.data.rooms.Add(new RoomZone { room = "Bar", w = 6, d = 4, z = -7.2f });
            world.nav.Rebuild(HallPlan.All(world.data), table.NavBlocks().Concat(HallPlan.Blocks(world.data)));
            Idle(-1, -6);
            Idle(1, -6);
            Win();
            Assert.Zero(Count);
        }

        [Test] public void No_standing_space_means_no_crowd()
        {
            Fill();
            world.nav.Rebuild(world.data.room, new[] { Obb.Of(Vector2.zero, 0, Vector2.zero, new Vector2(7, 6)) });
            Win();
            Assert.Zero(Count);
        }

        [Test] public void Seat_and_departure_interrupt_the_walk_immediately()
        {
            var a = Idle(-2, 3.6f);
            var b = Idle(2, 3.6f);
            Win();
            for (int i = 0; i < 15; i++) Frame();
            Assert.AreEqual(2, Count);
            var guest = floor.GuestOf(a);
            sim.Plan.tables.Single().seats++;
            sim.Run(NightSim.Step);
            Assert.IsNotNull(guest.table);
            Assert.IsFalse(a.WatchingTable);
            Assert.AreSame(a, floor.BodyOf(guest));
            sim.SendAway(floor.GuestOf(b));
            Assert.IsTrue(b.wantsOut);
            Assert.Zero(Count);
        }

        [Test] public void A_second_cheer_does_not_reset_the_table_cooldown()
        {
            Fill();
            Win();
            Assert.Greater(Count, 0);
            foreach (var a in crowd.all) if (a.WatchingTable) a.Halt(Act.Look, 90);
            Frame();
            Win(32);
            Assert.Zero(Count);
            Win(40);
            Assert.That(Count, Is.InRange(2, 3));
        }

        [Test] public void A_new_task_keeps_its_own_route()
        {
            var a = Idle(-2, 3.6f);
            Idle(2, 3.6f);
            Win();
            Assert.IsTrue(a.WatchingTable);
            a.brain = x => x.Halt(Act.Note, 2);
            Assert.IsTrue(a.GoExactly(new Vector2(-4, 3), Act.Note, 2));
            floor.Tick(Step);
            Assert.IsFalse(a.WatchingTable);
            Assert.IsTrue(a.Strolling);
        }

        [Test] public void A_busy_guest_and_a_vip_are_not_candidates()
        {
            var busy = Idle(-2, 3.6f);
            var vip = Idle(2, 3.6f);
            floor.GuestOf(vip).vip = true;
            busy.Halt(Act.Fight, 20);
            Idle(0, 3.6f);
            Win();
            Assert.Zero(Count);
        }

        [Test] public void A_muted_reaction_does_not_start_a_crowd()
        {
            Fill();
            game.LightsOff = true;
            Win();
            Assert.Zero(Count);
            game.LightsOff = false;
            Assert.IsFalse(floor.Cheer.React(winner, table, 1));
            Assert.Zero(Count);
            Win(8);
            Assert.That(Count, Is.InRange(2, 3));
        }

        [Test] public void Skipping_blocks_even_a_direct_reaction()
        {
            Fill();
            bool tried = false;
            probe.onTick = () =>
            {
                if (tried) return;
                tried = true;
                Assert.IsTrue(game.Skipping);
                Win();
                Assert.Zero(Count);
            };
            Assert.IsTrue(game.SkipNight());
            Assert.IsTrue(tried);
        }

        [Test] public void Watching_leaves_the_seeded_night_unchanged()
        {
            Fill();
            var other = new NightSim(game.Find<NightShift>().Plan()) { Till = () => 1500 };
            other.Plan.tables.Single().seats = 1;
            other.Bring(GuestType.Local, 1);
            other.Run(NightSim.Step);
            for (int i = 0; i < 6; i++) other.Bring(GuestType.Local, 1);
            Win();
            for (int i = 0; i < 160; i++) Frame();
            Assert.Greater(Count, 0);
            var t = sim.Plan.tables.Single();
            var expected = other.Plan.tables.Single();
            Assert.AreEqual(expected.players.Count, t.players.Count);
            Assert.AreEqual(other.Mood, sim.Mood);
            Assert.AreEqual(1500, game.Cash);
            other.Till = () => 1500 + other.Take;
            other.Run(Tuning.NightLength);
            other.Close();
            Assert.IsTrue(game.SkipNight());
            Assert.AreEqual(expected.bets, t.bets);
            Assert.AreEqual(expected.hands, t.hands);
            Assert.AreEqual(other.Take, sim.Take);
            Assert.AreEqual(other.Mood, sim.Mood);
            Assert.AreEqual(1500 + other.Take, game.Cash);
        }
    }
}
