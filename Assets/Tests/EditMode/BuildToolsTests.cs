using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class BuildToolsTests
    {
        World world, oldWorld;
        Crowd crowd, oldCrowd;
        BuildController build, oldBuild;
        Game g;

        [SetUp] public void Up()
        {
            (oldWorld, oldCrowd, oldBuild) = (World.I, Crowd.I, BuildController.I);
            ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            foreach (var c in new Component[] { build, crowd, world }) if (c) Object.DestroyImmediate(c.gameObject);
            (World.I, Crowd.I, BuildController.I) = (oldWorld, oldCrowd, oldBuild);
        }

        void Hall()
        {
            world = World.I = new GameObject("World").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            crowd = Crowd.I = new GameObject("Crowd").AddComponent<Crowd>();
            build = BuildController.I = new GameObject("Build").AddComponent<BuildController>();
            g = Make.Day(new Shop(), new ItemShop(), new Wear());
            g.Set(Stat.Cash, 50000, "test");
            world.Apply(g.Venue.hall, false);
            world.Changed += () => { g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
        }

        PlacedItem Put(string type, float x, int host = 0)
        {
            var d = Catalog.Get(type).NewData();
            d.x = x; d.host = host;
            return world.Add(d);
        }

        void Pick(params PlacedItem[] items) { world.ClearUndo(); build.SelectGroup(items); }

        [Test] public void A_common_step_can_take_a_vacated_place_and_undo_keeps_the_records()
        {
            Hall();
            var a = Put("plant", -2); var b = Put("jukebox", 0);
            b.data.wear = 73; b.data.broken = true;
            Pick(a, b);
            Assert.AreEqual(.25f, BuildController.SnapStep);
            Assert.AreEqual(BuildController.SnapStep, BuildController.GridStep);
            Assert.IsTrue(build.MoveGroup(new Vector2(2.06f, 0)));
            Assert.AreEqual((0f, 2f), (a.data.x, b.data.x));
            Assert.AreSame(world.data.items.Single(i => i.id == b.data.id), b.data);
            Assert.AreEqual((73, true), (b.data.wear, b.data.broken));
            world.Undo();
            Assert.AreEqual((-2f, 0f), (a.data.x, b.data.x));
            Assert.IsFalse(world.CanUndo);
        }

        [Test] public void One_blocked_destination_rejects_everything_including_internal_overlap()
        {
            Hall();
            var a = Put("plant", -2); var b = Put("plant", 0); Put("plant", 2);
            Pick(a, b);
            Assert.IsFalse(build.MoveGroup(new Vector2(2, 0)));
            Assert.IsFalse(build.MoveGroup(new Vector2(-50, 0)));
            Assert.AreEqual((-2f, 0f), (a.data.x, b.data.x));
            Assert.IsFalse(world.CanUndo);
            var overlap = Put("plant", 0);
            Pick(b, overlap);
            Assert.IsFalse(build.MoveGroup(Vector2.up * 2));
            Assert.IsFalse(world.CanUndo);
        }

        [Test] public void Quarter_turn_rotates_positions_and_facing_in_one_step()
        {
            Hall();
            var a = Put("plant", -2); var b = Put("plant", 2);
            Pick(a, b);
            Assert.IsTrue(build.RotateGroup(1));
            Assert.AreEqual((0f, 2f, 90f), (a.data.x, a.data.z, a.data.rot));
            Assert.AreEqual((0f, -2f, 90f), (b.data.x, b.data.z, b.data.rot));
            world.Undo();
            Assert.AreEqual((-2f, 2f), (a.data.x, b.data.x));
            Assert.IsFalse(world.CanUndo);
        }

        [Test] public void Wall_hangings_follow_the_partition_but_are_not_box_selected()
        {
            Hall();
            var wall = Put("wall", -2); var camera = Put("camera", 0, wall.data.id);
            var plant = Put("plant", 2);
            Pick(camera); Assert.IsNull(build.selected);
            Pick(camera, plant); Assert.AreSame(plant, build.selected);
            Pick(camera, plant, wall);
            Assert.AreEqual(2, build.GroupCount);
            Assert.IsNull(build.Current);
            var at = camera.transform.position;
            Assert.IsTrue(build.MoveGroup(Vector2.up));
            Assert.AreEqual(at + Vector3.forward, camera.transform.position);
            world.Undo();
            Assert.AreEqual(at, camera.transform.position);
        }

        [Test] public void A_platform_changes_the_height_of_items_it_passes_under()
        {
            Hall();
            var stage = Put("stage", -3); var plant = Put("plant", 0); var other = Put("plant", 2);
            Pick(stage, other);
            Assert.IsTrue(build.MoveGroup(Vector2.right * 3));
            Assert.Greater(plant.transform.position.y, 0);
            world.Undo();
            Assert.AreEqual(0, plant.transform.position.y);
        }

        [Test] public void Selling_needs_two_presses_skips_trophies_and_refunds_once()
        {
            Hall();
            var a = Put("plant", -2); var b = Put("jukebox", 2); var cup = Put(Trophies.Cup, 0, -1);
            int cash = g.Cash, sale = Costs.SalePrice(a.data) + Costs.SalePrice(b.data);
            Pick(a, b, cup);
            Assert.IsFalse(build.SellGroup());
            Assert.AreEqual(cash, g.Cash);
            build.RotateGroup(1);
            world.ClearUndo();
            Assert.IsFalse(build.SellGroup());
            Assert.IsTrue(build.SellGroup());
            Assert.AreSame(cup.data, world.data.items.Single());
            Assert.AreEqual(cash + sale, g.Cash);
            world.Undo();
            Assert.AreEqual(3, world.items.Count);
            Assert.AreEqual(cash, g.Cash);
            Assert.IsFalse(world.CanUndo);
        }

        [Test] public void A_trophy_also_protects_its_partition()
        {
            Hall();
            var wall = Put("wall", 0); Put(Trophies.Cup, 0, wall.data.id);
            Pick(wall, Put("plant", 3));
            build.Delete(); build.Delete();
            Assert.AreEqual(2, world.items.Count);
            Assert.IsTrue(world.items.ContainsKey(wall.data.id));
        }

        [Test] public void Two_games_cannot_both_be_sold_when_only_a_broken_one_would_remain()
        {
            Hall();
            var a = Put("hilo", -3); var b = Put("hilo", 0);
            Pick(a, b);
            build.Delete(); build.Delete();
            Assert.AreEqual(2, world.items.Count);
            Put("slot", 3).data.broken = true;
            Pick(a, b);
            build.Delete(); build.Delete();
            Assert.AreEqual(3, world.items.Count);
            Assert.IsFalse(world.CanUndo);
        }

        [Test] public void Each_new_list_waits_half_a_second_and_the_card_owns_speed_keys()
        {
            var events = new Events(new RaiseEvent());
            var staff = new Staff();
            g = Make.Day(staff, events);
            staff.ForceHire(Role.Guard).loyalty = 1;
            Assert.IsTrue(BuildController.SpeedKeysAllowed);
            Assert.IsTrue(events.Open("3.1"));
            Assert.IsFalse(BuildController.SpeedKeysAllowed);
            Assert.IsFalse(EventView.MayAnswer(1, 1.49f));
            Assert.IsTrue(EventView.MayAnswer(1, 1.5f));
            Assert.IsFalse(EventView.MayAnswer(1.5f, 1.75f));
        }

        ItemData Add(string type)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            return d;
        }

        [Test] public void The_book_counts_each_guest_once_without_changing_the_night()
        {
            (int, int, int, float) Play(bool record)
            {
                var shift = new NightShift();
                g = record ? Make.Day(shift, new TableBook()) : Make.Day(shift);
                g.Core.seed = 681;
                var d = Add("slot");
                g.SkipNight(); g.NextDay();
                var t = shift.Sim.Plan.tables.Single();
                var players = shift.Sim.Guests.Where(x => x.hands > 0).ToList();
                Assert.IsNotEmpty(players);
                if (record)
                {
                    var value = HeatMap.Read(g, d);
                    Assert.AreEqual(t.take, value.take);
                    Assert.AreEqual(Mathf.RoundToInt(players.Average(x => x.mood)), value.mood);
                }
                return (g.Cash, t.take, t.hands, shift.Sim.Mood);
            }
            Assert.AreEqual(Play(false), Play(true));
        }

        [Test] public void Live_values_use_current_players_and_only_working_cameras()
        {
            g = Make.Day(new NightShift(), new TableBook(), new Wear());
            var d = Add("slot"); d.z = 3;
            Assert.AreEqual((null as int?, 0, true), HeatMap.Read(g, d));
            var camera = Add("camera"); camera.host = -1;
            Assert.IsFalse(HeatMap.Read(g, d).blind);
            camera.broken = true;
            Assert.IsTrue(HeatMap.Read(g, d).blind);
            Assert.IsTrue(g.OpenNight());
            var table = g.Find<NightShift>().Sim.Plan.tables.Single();
            table.take = -57;
            table.players.Add(new Guest { table = table, mood = 40 });
            table.players.Add(new Guest { table = table, mood = 50 });
            Assert.AreEqual(((int?)-57, 45, true), HeatMap.Read(g, d));
        }

        [Test] public void Old_book_keeps_earnings_without_inventing_mood()
        {
            var book = new TableBook();
            g = Make.Day(book);
            var d = Add("slot");
            var file = g.ToSave();
            file.systems.Single(s => s.id == book.Id).json =
                "{\"books\":[{\"id\":" + d.id + ",\"type\":\"slot\",\"nights\":[{\"night\":1,\"take\":320}]}]}";
            g.Load(file);
            Assert.AreEqual(((int?)320, 0, true), HeatMap.Read(g, d));
        }

        [Test] public void Grid_is_not_built_when_off_and_toggles_cleanly()
        {
            Hall();
            build.StepGrid(false);
            Assert.IsFalse(build.GridVisible);
            Assert.IsNull(build.transform.Find("Grid"));
            build.snap = false;
            build.StepGrid(true);
            Assert.IsFalse(build.GridVisible);
            Assert.IsNull(build.transform.Find("Grid"));
            build.snap = true;
            build.StepGrid(true);
            Assert.IsTrue(build.GridVisible);
            Assert.IsNotNull(build.transform.Find("Grid"));
            build.StepGrid(false);
            Assert.IsFalse(build.GridVisible);
        }
    }
}
