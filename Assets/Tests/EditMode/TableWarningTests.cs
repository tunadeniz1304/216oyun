using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class TableWarningTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; Game g;
        TableWarnings Warnings => g.Find<TableWarnings>();

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; ItemNames.Register(); }
        [TearDown] public void Down()
        {
            Game.Close();
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd;
        }

        static ItemData Item(string type, int id, float x = 0, float z = 0)
        {
            var d = Catalog.Get(type).NewData(); d.id = id; d.x = x; d.z = z; return d;
        }
        /// Sahnesi olan salon: verilen eşyalar yerli yerinde.
        void Stage(params ItemData[] items)
        {
            g = Make.Day(new NightFloor(), new TableWarnings());
            var hall = g.Venue.hall; hall.items.AddRange(items); hall.nextId = items.Length + 1;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(hall, false); world.ClearUndo(); Sync();
        }
        /// Oyunda bunu GameRunner yapar.
        void Sync() => g.Venue.hall = world.data;

        // ---------- masasız gece ----------
        [Test] public void A_night_without_game_tables_is_asked_once_before_it_opens()
        {
            g = Make.Day(new TableWarnings());
            Assert.AreEqual("No game tables yet", g.AskFirst());
            Assert.IsFalse(g.PressOpen(), "tek tıkla açıldı");
            Assert.AreEqual(Phase.Day, g.Phase);
            Assert.IsTrue(g.Asked);
            Assert.IsTrue(g.PressOpen());
            Assert.AreEqual(Phase.Night, g.Phase);
        }

        [Test] public void With_a_game_table_the_doors_open_at_once()
        {
            g = Make.Day(new TableWarnings()); g.Venue.hall.items.Add(Item("hilo", 1));
            Assert.IsNull(g.AskFirst());
            Assert.IsTrue(g.PressOpen());
        }

        [Test] public void The_question_is_forgotten_once_there_is_a_table_again()
        {
            g = Make.Day(new TableWarnings());
            Assert.IsFalse(g.PressOpen()); Assert.IsTrue(g.Asked);
            g.Venue.hall.items.Add(Item("hilo", 1));
            Assert.IsFalse(g.Asked);
            g.Venue.hall.items.Clear();
            Assert.IsFalse(g.PressOpen(), "eski soru geçerli kaldı");
        }

        // ---------- yolu kapanan masa ----------
        [Test] public void A_fenced_off_table_is_reported_until_the_barriers_go()
        {
            Stage(Item("hilo", 1, 2));
            var table = g.Venue.hall.items[0];
            Assert.IsNull(Warnings.Warning(table));
            Assert.IsNull(Warnings.Look());

            Warnings.FenceEntrance(); Sync();
            Assert.AreEqual("Guests cannot reach this table", Warnings.Warning(table));
            Assert.AreEqual("Guests cannot reach this table", Warnings.Look(), "yeni kapanan masa bildirilmedi");
            Assert.IsNull(Warnings.Look(), "aynı masa iki kere bildirildi");

            foreach (var rope in world.data.items.FindAll(i => i.type == "rope")) world.Remove(rope.id);
            Sync();
            Assert.IsNull(Warnings.Warning(g.Venue.hall.items[0]));
        }

        // ---------- üst üste eşya ----------
        [Test] public void A_second_rug_is_not_laid_on_the_first()
        {
            Stage(Item("rug", 1, 1, 1));
            Assert.IsFalse(world.CanPlace(Item("rug", 0, 1.5f, 1), out var why));
            Assert.AreEqual("There is already a rug here", why);
            Assert.IsTrue(world.CanPlace(Item("rug", 0, -3, -2), out _), "boş yere halı konmuyor");
            Assert.IsTrue(world.CanPlace(Item("hilo", 0, 1, 1), out _), "halının üstüne masa konmuyor");
            Assert.IsTrue(world.CanPlace(world.data.items[0], out _), "halı kendi yeriyle çakışıyor");
        }

        [Test] public void A_rug_still_goes_under_a_table()
        {
            Stage(Item("hilo", 1, 1, 1));
            Assert.IsTrue(world.CanPlace(Item("rug", 0, 1, 1), out _));
        }

        [Test] public void Hanging_lights_do_not_stack()
        {
            Stage(Item("chandelier", 1, 1, 1));
            foreach (var key in new[] { "chandelier", "pendant" })
            {
                Assert.IsFalse(world.CanPlace(Item(key, 0, 1, 1), out var why), key);
                Assert.AreEqual("There is already a light here", why);
            }
            Assert.IsTrue(world.CanPlace(Item("rug", 0, 1, 1), out _), "avizenin altına halı konmuyor");
        }

        [Test] public void Rugs_already_stacked_in_an_old_save_stay()
        {
            Stage(Item("rug", 1, 1, 1), Item("rug", 2, 1, 1));
            Assert.AreEqual(2, world.items.Count);
        }

        [Test] public void Old_modes_stack_rugs_as_before()
        {
            Stage(Item("rug", 1, 1, 1));
            Game.Close();
            Assert.IsTrue(world.CanPlace(Item("rug", 0, 1, 1), out _));
        }

        [Test] public void The_shop_finds_room_for_a_rug_beside_the_first()
        {
            Stage(Item("rug", 1));
            var rug = Item("rug", 0);
            Assert.IsTrue(ItemShop.FindSpot(world, rug));
            Assert.IsTrue(world.CanPlace(rug, out _));
        }
    }
}
