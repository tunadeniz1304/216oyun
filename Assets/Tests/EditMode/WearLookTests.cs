using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class WearLookTests
    {
        World world, previous;
        Wear wear;
        Game game;

        [SetUp] public void Open()
        {
            previous = World.I;
            World.I = null;
            wear = new Wear();
            game = Make.Day(wear);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.data = game.Venue.hall;
        }

        [TearDown] public void Close()
        {
            wear.Look.Clear();
            Object.DestroyImmediate(world.gameObject);
            Game.Close();
            World.I = previous;
            Sim.Hold = false;
        }

        ItemData Put(string type, int age = 0)
        {
            var d = Catalog.Get(type).NewData();
            d.id = world.data.nextId++;
            d.x = d.id * 1.2f - 3;
            d.wear = age;
            world.data.items.Add(d);
            return d;
        }

        void Show()
        {
            world.Apply(world.data, false);
            wear.Look.Apply(world, wear.Level);
        }

        [Test] public void First_night_is_clean_then_dust_builds_up()
        {
            Assert.AreEqual((0f, 0, 0f), WearLook.Finish(0, 0));
            Assert.AreEqual(1, WearLook.Finish(0, WearNumbers.PerNight).dust);
            Assert.Greater(WearLook.Finish(0, 40).dust, 1);
            Assert.Greater(WearLook.Finish(0, 40).dim, 0f);
            Put("jukebox");
            Show();
            Assert.IsFalse(world.room.transform.Find("Shell/Floor").GetComponent<MeshRenderer>().HasPropertyBlock());
            Assert.IsNull(world.room.transform.Find("Shell/Dust"));
        }

        [Test] public void Polish_follows_fund_and_new_tiles_without_changing_materials()
        {
            Show();
            var floor = world.room.transform.Find("Shell/Floor").GetComponent<MeshRenderer>();
            float before = floor.sharedMaterial.GetFloat("_Smoothness");
            var block = new MaterialPropertyBlock();
            float Gloss(MeshRenderer r)
            {
                wear.Look.Apply(world, wear.Level);
                r.GetPropertyBlock(block, 0);
                return block.GetFloat("_Smoothness");
            }
            wear.SetFund(1);
            float basic = Gloss(floor);
            Assert.Greater(basic, before);
            wear.SetFund(2);
            Assert.Greater(Gloss(floor), basic);
            Assert.AreEqual(before, floor.sharedMaterial.GetFloat("_Smoothness"));
            world.Decorate(l => l.tiles.Add(new FloorTile { room = "", x = 0, z = 0, floor = 4 }));
            var tiles = world.room.transform.Find("Shell/Tiles").GetComponent<MeshRenderer>();
            Assert.Greater(Gloss(tiles), tiles.sharedMaterial.GetFloat("_Smoothness"));
            game.OpenMap();
            Assert.IsTrue(game.MoveIn(Make.Room(2), 0));
            Assert.IsFalse(tiles.HasPropertyBlock());
        }

        [Test] public void Unfunded_floor_dulls_as_nights_pass()
        {
            Color Floor(int age)
            {
                world.data.items.Clear();
                Put("jukebox", age);
                Show();
                var r = world.room.transform.Find("Shell/Floor").GetComponent<MeshRenderer>();
                if (!r.HasPropertyBlock()) return r.sharedMaterial.GetColor("_BaseColor");
                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block, 0);
                return block.GetColor("_BaseColor");
            }
            var clean = Floor(0);
            var worn = Floor(4);
            var old = Floor(40);
            Assert.Less(worn.r, clean.r);
            Assert.Less(old.r, worn.r);
            Assert.Greater(old.r, clean.r * .8f, "abartısız");
        }

        [Test] public void Same_save_selects_same_seat_and_exit_restores_lamp()
        {
            Put("jukebox", 16);
            Put("chair");
            Put("stool");
            var lamp = Put("lamp");
            Show();
            int Taped() => world.items.Values.Single(p => p.Body.transform.Find("Tape") != null).data.id;
            int id = Taped();
            string saved = JsonUtility.ToJson(game.ToSave());
            wear.Look.Clear();
            wear = new Wear();
            game = Game.Open(wear);
            game.Load(JsonUtility.FromJson<SaveFile>(saved));
            world.data = game.Venue.hall;
            world.data.items.Reverse();
            Show();
            Assert.AreEqual(id, Taped());
            var body = world.items[lamp.id].Body;
            var light = body.transform.parent.GetComponentInChildren<Light>();
            var dimmed = light.color;
            Assert.IsTrue(body.HasPropertyBlock());
            Assert.IsNotNull(world.room.transform.Find("Shell/Dust"));
            game.OpenMap();
            Assert.IsTrue(game.MoveIn(Make.Room(2), 0));
            Assert.IsFalse(body.HasPropertyBlock());
            Assert.Greater(light.color.maxColorComponent, dimmed.maxColorComponent);
            Assert.IsNull(world.room.transform.Find("Shell/Dust"));
            Assert.IsNull(world.items[id].Body.transform.Find("Tape"));
        }

        [Test] public void Newly_placed_lamp_stays_dim_until_closing_switches_it_off()
        {
            Put("jukebox", 24);
            Show();
            var lamp = world.Add(Catalog.Get("lamp").NewData());
            int slot = System.Array.IndexOf(lamp.built.subs, (int)Sub.Glow);
            var block = new MaterialPropertyBlock();
            Color Read()
            {
                wear.Look.Apply(world, wear.Level);
                lamp.Body.GetPropertyBlock(block, slot);
                return block.GetColor("_BaseColor");
            }
            var dim = Read();
            Assert.IsTrue(Mats.Of(Sub.Glow).GetColor("_BaseColor") * .42f == dim);
            lamp.Hold();
            Assert.AreEqual(dim, Read());
            lamp.Sleep();
            Assert.AreNotEqual(dim, Read());
            lamp.Wake();
            Assert.AreEqual(dim, Read());
        }

        [TestCase(0, 0, 4)]
        [TestCase(1, 1, 3)]
        [TestCase(2, 3, 2)]
        public void Look_preserves_cost_wear_and_report(int level, int cost, int loss)
        {
            var d = Put("jukebox", 20);
            wear.SetFund(level);
            int cash = game.Cash, repair = Wear.RepairPrice(d);
            float chance = wear.Chance(d);
            Show();
            Assert.AreEqual(chance, wear.Chance(d));
            Assert.AreEqual(repair, Wear.RepairPrice(d));
            Assert.AreEqual(cost, wear.FundTonight);
            game.SkipNight();
            Assert.AreEqual(20 + loss, d.wear);
            Assert.AreEqual(cash - cost, game.Cash);
            Assert.AreEqual(cost == 0 ? 0 : 1, game.Report.lines.Count(l => l.why == "Maintenance"));
        }
    }
}
