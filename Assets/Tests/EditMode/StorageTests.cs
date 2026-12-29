using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// #974: karton kutu. Kutudaki eşya puan vermez, gider yazmaz, para oynatmaz; ayarı ve yıpranması olduğu gibi kalır.
    public class StorageTests
    {
        World world, oldWorld;
        Crowd crowd, oldCrowd;
        BuildController build, oldBuild;
        Game g;

        [SetUp] public void Up()
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
            (oldWorld, oldCrowd, oldBuild) = (World.I, Crowd.I, BuildController.I);
            ItemNames.Register();
            world = World.I = new GameObject("World").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            crowd = Crowd.I = new GameObject("Crowd").AddComponent<Crowd>();
            build = BuildController.I = new GameObject("Build").AddComponent<BuildController>();
            g = Make.Day(new Shop(), new ItemShop(), new TableWarnings(), new Wear(), new EdgePanel(), new Storage(), new Costs(), new VenueStats());
            g.Set(Stat.Cash, 50000, "test");
            world.Apply(g.Venue.hall, false);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
        }

        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            foreach (var c in new Component[] { build, crowd, world }) if (c) Object.DestroyImmediate(c.gameObject);
            (World.I, Crowd.I, BuildController.I) = (oldWorld, oldCrowd, oldBuild);
        }

        PlacedItem Put(string type, float x, int host = 0, float z = 0)
        {
            var d = Catalog.Get(type).NewData();
            (d.x, d.z, d.host) = (x, z, host);
            return world.Add(d);
        }

        [Test] public void A_table_comes_back_with_its_rule_wear_and_number()
        {
            Put("hilo", -3);
            var table = Put("blackjack", 2); var d = table.data;
            (d.rule, d.wear, d.broken, d.colA) = (1, 40, true, 3); int id = d.id, cash = g.Cash;
            build.Select(table);
            Assert.IsTrue(build.PutInBox());
            Assert.AreEqual((1, 1, cash), (world.data.items.Count, world.data.box.Count, g.Cash));
            Assert.IsNull(build.selected);

            Assert.IsTrue(build.TakeFromBox(id));
            Assert.AreEqual(BuildController.Mode.Place, build.mode);
            Assert.AreEqual(1, world.data.box.Count, "yerine konana kadar kutuda");
            LogAssert.ignoreFailingMessages = true;
            build.Cancel();
            Assert.AreEqual(1, world.data.box.Count, "vazgeçince kaybolmaz");

            var moved = world.data.box[0].Clone(); moved.z = 2; moved.wear = 0; moved.broken = false;
            var back = world.TakeFromBox(moved).data;
            Assert.AreEqual((id, 1, 40, true, 3, 2f), (back.id, back.rule, back.wear, back.broken, back.colA, back.z));
            Assert.AreEqual((0, cash), (world.data.box.Count, g.Cash));
            Assert.IsNull(world.TakeFromBox(moved), "aynı eşya iki kez çıkmaz");
        }

        [Test] public void A_night_in_the_box_keeps_the_price_rule_of_the_shop()
        {
            var plant = Put("plant", 0); int id = plant.data.id, cash = g.Cash; world.PutInBox(id);
            Economy.Age(g.Venue.hall); g.Find<Shop>().Loaded();
            float half = Economy.Worth(world.data.box[0]);
            Assert.AreEqual(Economy.Price(world.data.box[0]) / 2, half, .01f, "bir gece sonra yarı fiyat");
            world.TakeFromBox(world.data.box[0].Clone());
            Assert.AreEqual(cash, g.Cash);
            world.Remove(id);
            Assert.AreEqual(cash + Mathf.RoundToInt(half), g.Cash);
        }

        [Test] public void Undo_and_redo_carry_the_box_too()
        {
            var plant = Put("plant", 0); world.ClearUndo(); int cash = g.Cash;
            build.Select(plant); build.PutInBox();
            world.Undo(); Assert.AreEqual((1, 0, cash), (world.data.items.Count, world.data.box.Count, g.Cash));
            world.Redo(); Assert.AreEqual((0, 1, cash), (world.data.items.Count, world.data.box.Count, g.Cash));
            Assert.AreEqual(0, world.items.Count);
        }

        [Test] public void Boxed_camera_and_climate_do_nothing_and_cost_nothing()
        {
            var table = Put("hilo", 0, 0, 3); var ac = Put("aircon", 0, -1); var camera = Put("camera", 0, -1);
            var costs = g.Find<Costs>(); int power = costs.PowerDue;
            float comfort = g.Value(Mod.Comfort); int wear = ac.data.wear;
            Assert.Greater(power, 0);
            world.PutInBox(ac.data.id); world.PutInBox(camera.data.id);
            Assert.AreEqual(0, costs.PowerDue);
            Assert.Less(g.Value(Mod.Comfort), comfort);
            Assert.IsFalse(Zones.Sees(g, table.data.id));
            Assert.AreEqual(0, Zones.Mood(g, table.data));
            Assert.IsFalse(world.data.box.Exists(i => i.wear != wear));
        }

        [Test] public void Hangings_go_in_with_their_partition_and_trophies_stay()
        {
            var wall = Put("wall", 0); Put("painting", 0, wall.data.id);
            build.Select(wall); Assert.IsTrue(build.PutInBox()); Assert.AreEqual((0, 2), (world.data.items.Count, world.data.box.Count));
            wall = Put("wall", 0); Put(Trophies.Cup, 0, wall.data.id);
            build.Select(wall); Assert.IsFalse(build.PutInBox()); Assert.AreEqual(2, world.data.items.Count);
        }

        [Test] public void A_group_goes_in_together_and_comes_back_in_one_step()
        {
            var plant = Put("plant", 0); var wall = Put("wall", 2); Put("painting", 0, wall.data.id); var table = Put("hilo", -3);
            world.ClearUndo(); int cash = g.Cash;
            build.SelectGroup(new[] { plant, wall, table });
            Assert.IsTrue(build.PutInBox());
            CollectionAssert.AreEquivalent(new[] { "plant", "wall", "painting" }, world.data.box.Select(i => i.type));
            Assert.AreEqual(("hilo", cash, 0), (world.data.items.Single().type, g.Cash, build.GroupCount), "son çalışan oyun kalır");
            world.Undo();
            Assert.AreEqual((4, 0, false, cash), (world.data.items.Count, world.data.box.Count, world.CanUndo, g.Cash));
        }

        [Test] public void Of_two_selected_games_one_stays()
        {
            build.SelectGroup(new[] { Put("hilo", -2), Put("blackjack", 2) });
            Assert.IsTrue(build.PutInBox());
            Assert.AreEqual((1, 1), (world.data.items.Count, world.data.box.Count));
        }

        [Test] public void The_whole_box_is_picked_up_one_by_one_wall_items_last()
        {
            foreach (var type in new[] { "painting", "plant", "sofa" }) { var d = Catalog.Get(type).NewData(); d.id = world.data.nextId++; world.data.box.Add(d); }
            LogAssert.ignoreFailingMessages = true;
            Assert.IsTrue(build.TakeAllFromBox());
            Assert.AreEqual(("plant", 2, 3), (build.ghost.data.type, build.BoxLeft, world.data.box.Count));
            LogAssert.ignoreFailingMessages = true;
            build.Cancel();
            Assert.AreEqual((0, 3, BuildController.Mode.Idle), (build.BoxLeft, world.data.box.Count, build.mode), "vazgeçince hepsi kutuda");
            world.data.box.Clear(); Assert.IsFalse(build.TakeAllFromBox());
        }

        [Test] public void Hiding_items_in_the_box_does_not_open_the_doors_in_debt()
        {
            Put("hilo", -3); var sofa = Put("sofa", 2); int id = sofa.data.id, worth = Costs.SalePrice(sofa.data);
            world.PutInBox(id); g.Set(Stat.Cash, -10, "test");
            var costs = g.Find<Costs>();
            Assert.IsNotNull(costs.WhyClosed());
            CollectionAssert.AreEqual(new[] { id }, costs.ForSale.Select(i => i.id));
            Assert.IsTrue(costs.Sell(costs.ForSale[0]));
            Assert.AreEqual((0, worth - 10), (world.data.box.Count, g.Cash));
        }

        [Test] public void The_only_game_left_is_not_sold_from_the_box()
        {
            foreach (var type in new[] { "hilo", "blackjack" }) { var d = Catalog.Get(type).NewData(); d.id = world.data.nextId++; world.data.box.Add(d); }
            g.Find<Shop>().Loaded(); g.Set(Stat.Cash, -100000, "test");
            var costs = g.Find<Costs>(); Assert.AreEqual(2, costs.ForSale.Count);
            Assert.IsTrue(costs.Sell(costs.ForSale[0])); Assert.IsEmpty(costs.ForSale); Assert.IsNull(costs.WhyClosed());
        }

        [Test] public void The_last_working_game_stays_out_of_the_box()
        {
            var table = Put("hilo", 0); build.Select(table);
            Assert.IsFalse(build.PutInBox()); Assert.IsEmpty(world.data.box);
        }

        [Test] public void The_box_is_saved_and_old_saves_open_with_an_empty_one()
        {
            var plant = Put("plant", 0); world.PutInBox(plant.data.id);
            var again = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(world.data));
            Assert.AreEqual((0, 1, "plant"), (again.items.Count, again.box.Count, again.box[0].type));
            Assert.IsEmpty(JsonUtility.FromJson<LayoutData>("{\"nextId\":4,\"items\":[]}").box);
        }

        [Test] public void The_box_moves_to_the_new_venue()
        {
            var plant = Put("plant", 0); plant.data.wear = 0; world.PutInBox(plant.data.id);
            var box = g.Find<Storage>(); var old = g.Venue;
            box.MovingOut(old); Assert.IsEmpty(old.hall.box);
            old.hall = new LayoutData { nextId = 9 };
            box.MovedIn();
            Assert.AreEqual(("plant", 9, 10), (g.Venue.hall.box.Single().type, g.Venue.hall.box[0].id, g.Venue.hall.nextId));
        }

        [Test] public void Tips_are_short()
        {
            foreach (var (n, day) in new[] { (0, true), (1, true), (4, false) }) Assert.Less(StorageView.Tip(n, day).Length, 45);
            StringAssert.Contains("by day", StorageView.Tip(4, false));
        }
    }
}
