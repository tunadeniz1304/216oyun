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
    /// #731: tek eşyayı iki basışta satma, grubu kopyalama, eşya panelinden toplu tamir ve hissedilen payın ipucu.
    public class SellCopyTests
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
            g = Make.Day(new Shop(), new ItemShop(), new TableWarnings(), new Wear(), new EdgePanel());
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

        [Test] public void One_item_is_sold_on_the_second_press_and_undo_brings_it_back()
        {
            var plant = Put("plant", 0);
            int cash = g.Cash, sale = Costs.SalePrice(plant.data);
            world.ClearUndo();
            build.Select(plant);
            build.Delete();
            Assert.AreEqual((1, cash), (world.items.Count, g.Cash));
            build.Delete();
            Assert.AreEqual((0, cash + sale), (world.items.Count, g.Cash));
            Assert.IsNull(build.selected);
            world.Undo();
            Assert.AreEqual((1, cash), (world.items.Count, g.Cash));
            Assert.IsFalse(world.CanUndo);
        }

        [Test] public void The_question_is_forgotten_when_the_selection_or_the_hall_changes()
        {
            var a = Put("plant", -2); var b = Put("plant", 2);
            build.Select(a); build.Delete();
            build.Select(b); build.Delete();
            Assert.AreEqual(2, world.items.Count, "soru başka eşyaya geçmez");
            build.Rotate(1); build.Delete();
            Assert.AreEqual(2, world.items.Count, "çevirince yeniden sorar");
            build.Delete();
            Assert.AreSame(a.data, world.data.items.Single());
        }

        [Test] public void A_partition_sells_with_its_hangings_but_never_with_a_trophy()
        {
            var wall = Put("wall", 0); Put("camera", 0, wall.data.id);
            int cash = g.Cash, sale = world.data.items.Sum(Costs.SalePrice);
            build.Select(wall); build.Delete(); build.Delete();
            Assert.AreEqual((0, cash + sale), (world.items.Count, g.Cash));

            wall = Put("wall", 0); Put(Trophies.Cup, 0, wall.data.id);
            build.Select(wall); build.Delete(); build.Delete();
            Assert.AreEqual(2, world.items.Count);
        }

        [Test] public void Copying_a_group_keeps_its_shape_pays_once_and_undoes_in_one_step()
        {
            var a = Put("plant", -1); var b = Put("jukebox", 1, 0, 1);
            b.data.wear = 70; b.data.broken = true;
            world.ClearUndo();
            int cash = g.Cash;
            float price = Economy.Price(a.data) + Economy.Price(b.data);
            build.SelectGroup(new[] { a, b });
            build.Duplicate();
            Assert.AreEqual((2, cash, true, price), (world.data.items.Count, g.Cash, build.CopyAsked, build.CopyCost), "önce bedelini gösterir");
            build.Duplicate();
            Assert.AreEqual(4, world.items.Count);
            Assert.AreEqual(2, build.GroupCount, "kopya seçili kalır");
            Assert.AreEqual(cash - Mathf.RoundToInt(price), g.Cash);
            var a2 = world.data.items.Last(i => i.type == "plant"); var b2 = world.data.items.Last(i => i.type == "jukebox");
            Assert.AreNotEqual(a.data.id, a2.id);
            Assert.AreEqual(4, world.data.items.Select(i => i.id).Distinct().Count());
            Assert.AreEqual((b.data.x - a.data.x, b.data.z - a.data.z), (b2.x - a2.x, b2.z - a2.z));
            Assert.AreEqual((0, false), ((int)b2.wear, b2.broken), "kopya yenidir");
            Assert.AreEqual((70, true), ((int)world.data.items.Find(i => i.id == b.data.id).wear, b.data.broken));
            foreach (var d in world.data.items) Assert.IsTrue(world.CanPlace(d, out var why), why);
            world.Undo();
            Assert.AreEqual((2, cash), (world.items.Count, g.Cash));
            Assert.IsFalse(world.CanUndo);
        }

        [Test] public void Hangings_are_copied_with_their_partition_and_trophies_are_not()
        {
            var wall = Put("wall", -2); Put("camera", 0, wall.data.id); Put(Trophies.Cup, 0, wall.data.id);
            build.SelectGroup(new[] { wall, Put("plant", 2) });
            Assert.IsTrue(build.CopyGroup() && build.PlaceCopy());
            var walls = world.data.items.FindAll(i => i.type == "wall"); var cameras = world.data.items.FindAll(i => i.type == "camera");
            Assert.AreEqual((2, 2), (walls.Count, cameras.Count));
            CollectionAssert.AreEquivalent(walls.Select(w => w.id), cameras.Select(c => c.host));
            Assert.AreEqual(1, world.data.items.Count(i => i.type == Trophies.Cup));
        }

        [Test] public void A_copy_needs_money_and_room()
        {
            var a = Put("plant", -1); var b = Put("plant", 1);
            build.SelectGroup(new[] { a, b });
            g.Set(Stat.Cash, Mathf.CeilToInt(Economy.Price(a.data) * 2) - 1, "test");
            int cash = g.Cash;
            world.ClearUndo();
            Assert.IsFalse(build.CopyGroup());
            Assert.AreEqual((2, cash, false), (world.items.Count, g.Cash, world.CanUndo));

            g.Set(Stat.Cash, 5000000, "test");
            int copies = 0;
            while (copies < 400 && build.CopyGroup() && build.PlaceCopy()) copies++;
            Assert.That(copies, Is.InRange(1, 399), "salon dolunca durur");
            cash = g.Cash; int count = world.items.Count;
            Assert.IsFalse(build.CopyGroup());
            Assert.AreEqual((count, cash), (world.items.Count, g.Cash));
        }

        [Test] public void A_cancelled_copy_costs_nothing()
        {
            var a = Put("plant", -1); var b = Put("plant", 1);
            world.ClearUndo(); int cash = g.Cash, next = world.data.nextId;
            foreach (var stop in new Action[] { build.DropCopy, () => build.Select(null), build.Cancel, () => build.MoveGroup(new Vector2(0, .25f)), () => build.Delete() })
            {
                build.SelectGroup(new[] { world.items[a.data.id], world.items[b.data.id] });
                Assert.IsTrue(build.CopyGroup());
                stop();
                Assert.IsFalse(build.CopyAsked); Assert.IsFalse(build.PlaceCopy());
                Assert.AreEqual((2, cash, next), (world.data.items.Count, g.Cash, world.data.nextId));
                Assert.IsEmpty(Object.FindObjectsByType<PlacedItem>(FindObjectsSortMode.None).Where(p => p.name == "CopyGhost"));
            }
            build.SelectGroup(new[] { world.items[a.data.id], world.items[b.data.id] });
            Assert.IsTrue(build.CopyGroup()); g.Set(Stat.Cash, 1, "test");
            Assert.IsFalse(build.PlaceCopy(), "para arada harcandıysa kurulmaz"); Assert.AreEqual(2, world.data.items.Count);
        }

        [Test] public void The_item_panel_repairs_everything_after_a_second_press()
        {
            var a = Put("jukebox", -2); Put("jukebox", 2);
            var wear = g.Find<Wear>();
            VisualElement Panel() { var p = new VisualElement(); wear.ItemPanel(a.data, p); return p; }
            a.data.wear = 50;
            Assert.IsNull(Panel().Q(className: "wear-repair-every"), "tek eşyada kendi düğmesi yeter");
            world.data.items[1].wear = 40;
            int cash = g.Cash, price = wear.RepairAllPrice();
            var button = Panel().Q(className: "wear-repair-every");
            Assert.AreEqual($"Repair all ({Lang.Money(price)})", button.Q<Label>().text);
            ((Action)button.userData)();
            Assert.AreEqual($"Pay {Lang.Money(price)}?", button.Q<Label>().text);
            Assert.AreEqual(cash, g.Cash);
            ((Action)button.userData)();
            Assert.AreEqual(cash - price, g.Cash);
            Assert.IsEmpty(wear.Repairable());
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void The_felt_edge_has_a_hint_only_when_it_differs(int rule)
        {
            var d = Catalog.Get("blackjack").NewData(); d.id = 90; HouseEdge.SetRule(d, rule);
            var panel = new VisualElement();
            g.Find<EdgePanel>().ItemPanel(d, panel);
            var say = panel.Query<Label>().ToList().Single(l => l.text.StartsWith("House keeps"));
            Assert.AreEqual(say.text.Contains("guests feel"), say.tooltip == EdgePanel.WhyFelt);
        }
    }
}
