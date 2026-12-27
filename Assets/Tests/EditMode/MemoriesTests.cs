using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Duvardaki hatıralar (#824): ilk gece fotoğrafı ve büyük olay plaketleri.
    public class MemoriesTests
    {
        World oldWorld, world;
        Crowd oldCrowd;

        [SetUp]
        public void Up()
        {
            ItemNames.Register();
            oldWorld = World.I;
            oldCrowd = Crowd.I;
            World.I = null;
            Crowd.I = null;
        }

        [TearDown]
        public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            if (world) Object.DestroyImmediate(world.gameObject);
            world = null;
            World.I = oldWorld;
            Crowd.I = oldCrowd;
        }

        static string SamplePhoto()
        {
            var t = new Texture2D(64, 34, TextureFormat.RGB24, false);
            try
            {
                var px = new Color32[64 * 34];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(180, 150, 110, 255);
                t.SetPixels32(px);
                t.Apply();
                return PressPhoto.ToJpgBase64(t, 64, 75);
            }
            finally { Object.DestroyImmediate(t); }
        }

        static SaveFile Copy(Game g) => JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));

        void AttachWorld(LayoutData hall)
        {
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(hall, false);
        }

        [Test]
        public void At_most_six_plaques_are_kept_and_the_oldest_drops()
        {
            var memories = new Memories();
            var g = Make.Day(memories);
            for (int n = 1; n <= 8; n++)
            {
                g.Core.night = n;
                memories.Remember(n % 2 == 0 ? Memories.Robbery : Memories.Raid);
            }

            Assert.AreEqual(Memories.MaxPlaques, memories.Plaques.Count);
            CollectionAssert.AreEqual(new[] { 3, 4, 5, 6, 7, 8 }, memories.Plaques.Select(p => p.night));
            Assert.AreEqual("Raid, night 3", Memories.PlaqueText(memories.Plaques[0]));
        }

        [Test]
        public void Same_event_on_the_same_night_is_not_added_twice()
        {
            var memories = new Memories();
            var g = Make.Day(memories);
            g.Core.night = 14;
            memories.Remember(Memories.Raid);
            memories.Remember(Memories.Raid);
            Assert.AreEqual(1, memories.Plaques.Count);
            Assert.AreEqual("Raid, night 14", Memories.PlaqueText(memories.Plaques[0]));

            memories.Remember(Memories.Robbery);
            Assert.AreEqual(2, memories.Plaques.Count);

            g.Core.night = 15;
            memories.Remember(Memories.Raid);
            Assert.AreEqual(3, memories.Plaques.Count);
        }

        [Test]
        public void Hangs_only_once_when_photo_exists()
        {
            var memories = new Memories();
            var g = Make.Day(memories, new Goals());
            AttachWorld(g.Venue.hall);

            Assert.IsNull(Trophies.Waiting(g));
            Assert.IsFalse(Trophies.Hang(g));

            memories.SetPhoto(SamplePhoto(), g.Night);
            Assert.AreEqual(Trophies.Memories, Trophies.Waiting(g));
            Assert.IsTrue(Trophies.Hang(g));
            Assert.AreEqual(1, g.Venue.hall.items.Count(i => i.type == Trophies.Memories));
            Assert.IsNull(Trophies.Waiting(g));
            Assert.IsFalse(Trophies.Hang(g));
        }

        [Test]
        public void Cannot_be_sold_or_bought_and_has_English_name()
        {
            Make.Day(new ItemShop(), new Memories());
            var def = Catalog.Get(Trophies.Memories);
            Assert.IsNotNull(def);
            Assert.IsTrue(def.wall);
            Assert.IsTrue(def.houseEdge);
            Assert.IsTrue(Trophies.Is(Trophies.Memories));
            Assert.IsFalse(GameMode.InShop(def));
            Assert.AreEqual(0, ItemStats.Price(def.NewData()));
            Assert.IsFalse(ItemStats.Breaks(Trophies.Memories));
            Assert.AreEqual("First night", Lang.T(def.name));
        }

        [Test]
        public void Photo_and_plaques_survive_moving_and_wait_to_hang_again()
        {
            var memories = new Memories();
            var g = Make.Map(memories, new Goals(), new Moving());
            g.MoveIn(Make.Room(1), 0);
            string photo = SamplePhoto();
            memories.SetPhoto(photo, 1);
            g.Core.night = 7;
            memories.Remember(Memories.Raid);
            var item = Catalog.Get(Trophies.Memories).NewData();
            item.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(item);
            Assert.IsNull(Trophies.Waiting(g));

            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            Assert.AreEqual(photo, memories.Data.photo);
            Assert.AreEqual(1, memories.Data.photoNight);
            Assert.AreEqual(1, memories.Plaques.Count);
            Assert.AreEqual(Memories.Raid, memories.Plaques[0].what);
            Assert.AreEqual(7, memories.Plaques[0].night);
            Assert.AreEqual(Trophies.Memories, Trophies.Waiting(g));
        }

        [Test]
        public void Save_and_load_keep_photo_and_plaques()
        {
            var memories = new Memories();
            var g = Make.Day(memories);
            string photo = SamplePhoto();
            memories.SetPhoto(photo, 2);
            g.Core.night = 9;
            memories.Remember(Memories.Robbery);
            g.Core.night = 14;
            memories.Remember(Memories.Raid);

            var file = Copy(g);
            var loaded = new Memories();
            var h = Game.Open(loaded);
            h.Load(file);

            Assert.AreEqual(photo, loaded.Data.photo);
            Assert.AreEqual(2, loaded.Data.photoNight);
            Assert.AreEqual(2, loaded.Plaques.Count);
            Assert.AreEqual("Robbery, night 9", Memories.PlaqueText(loaded.Plaques[0]));
            Assert.AreEqual("Raid, night 14", Memories.PlaqueText(loaded.Plaques[1]));
        }

        [Test]
        public void Old_save_without_memories_opens_cleanly()
        {
            var g = Make.Day();
            g.Core.night = 5;
            var file = Copy(g);
            file.systems.RemoveAll(s => s.id == nameof(Memories));

            var memories = new Memories();
            var h = Game.Open(memories);
            Assert.DoesNotThrow(() => h.Load(file));
            Assert.IsFalse(memories.HasPhoto);
            Assert.AreEqual(0, memories.Data.photoNight);
            Assert.IsEmpty(memories.Plaques);
            Assert.IsNull(Trophies.Waiting(h));

            // Eski kayıtta fotoğraf bir sonraki gecede çekilince photoNight o gece olur.
            memories.SetPhoto(SamplePhoto(), h.Night);
            Assert.AreEqual(5, memories.Data.photoNight);
            Assert.AreEqual(Trophies.Memories, Trophies.Waiting(h));
        }

        [Test]
        public void Appeal_and_comfort_do_not_change()
        {
            var stats = new VenueStats();
            var memories = new Memories();
            var g = Make.Day(stats, memories);
            float appeal = g.Value(Mod.Appeal), comfort = g.Value(Mod.Comfort), style = VenueStats.StyleScore(g);

            var d = Catalog.Get(Trophies.Memories).NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);

            Assert.AreEqual(0, ItemStats.Value(d, Mod.Appeal));
            Assert.AreEqual(0, ItemStats.Value(d, Mod.Comfort));
            Assert.AreEqual(appeal, g.Value(Mod.Appeal));
            Assert.AreEqual(comfort, g.Value(Mod.Comfort));
            Assert.AreEqual(style, VenueStats.StyleScore(g));
        }

        [Test]
        public void Screenless_night_does_not_crash_and_leaves_photo_for_later()
        {
            var memories = new Memories();
            var g = Make.Day(memories);
            Assert.DoesNotThrow(() => g.SkipNight());
            Assert.IsFalse(memories.HasPhoto);

            g.NextDay();
            Assert.IsTrue(g.OpenNight());
            Assert.DoesNotThrow(() => { while (g.Phase == Phase.Night) g.Tick(1); });
            Assert.IsFalse(memories.HasPhoto);
        }

        [Test]
        public void Survived_raid_robbery_and_burst_pipe_add_plaques()
        {
            var events = new Events(new RaidEvent(), new RobberyEvent(), new PipeEvent());
            var police = new Police();
            var building = new Building();
            var rooms = new Rooms();
            var memories = new Memories();
            var g = Make.Map(events, police, building, rooms, new Renovation(), new Staff(), memories);
            g.MoveIn(VenueDefs.Of(1).Make(), 0);
            g.Core.night = 14;
            g.Set(Stat.Cash, 20000, "test");
            g.Venue.hall.works.Add(nameof(RenovationKind.Water));
            Assert.IsTrue(rooms.Buy(RoomDefs.Of(RoomKind.Toilet)));
            g.Set(Stat.Heat, 0, "test");

            Assert.IsTrue(g.OpenNight());
            g.Tick(1);

            // Baskın atlatılır.
            Assert.IsNull(events.Try("5.4"));
            events.Pick("lawyer");
            events.Continue();

            // Soygun çözülür.
            Assert.IsNull(events.Try("4.3"));
            events.Attend(events.Lives.Single());

            // Boru patlar.
            Assert.IsNull(events.Try("2.5"));
            events.Attend(events.Lives.Single());

            CollectionAssert.AreEqual(
                new[] { "Raid, night 14", "Robbery, night 14", "Burst pipe, night 14" },
                memories.Plaques.Select(Memories.PlaqueText));

            // Gece bitince paylaşılan olay metinleri geri döner ve aynı baskın ikinci kez yazılmaz.
            g.SkipNight();
            Assert.AreEqual(3, memories.Plaques.Count);
        }

        [Test]
        public void Lost_raid_does_not_add_a_plaque()
        {
            var events = new Events(new RaidEvent());
            var memories = new Memories();
            var g = Make.Map(events, new Police(), memories);
            g.MoveIn(Make.Room(), 0);
            g.Core.night = 10;
            g.Set(Stat.Cash, 0, "test");
            g.Set(Stat.Heat, 0, "test");

            Assert.IsTrue(g.OpenNight());
            g.Tick(1);
            Assert.IsNull(events.Try("5.4"));
            events.Continue();
            g.Tick(.05f);

            Assert.AreEqual(Phase.Over, g.Phase);
            Assert.IsEmpty(memories.Plaques);
        }

        [Test]
        public void Model_key_changes_with_plaques_and_photo_encodes_small()
        {
            var memories = new Memories();
            var g = Make.Day(memories);
            var d = Catalog.Get(Trophies.Memories).NewData();
            string emptyKey = Shapes.Local(d);
            var emptyBuilt = Catalog.Build(d);
            Assert.IsTrue(emptyBuilt.partMeshes.Exists(p => p.kind == MemoryPhoto.Part));

            g.Core.night = 14;
            memories.Remember(Memories.Raid);
            string oneKey = Shapes.Local(d);
            Assert.AreNotEqual(emptyKey, oneKey);
            var oneBuilt = Catalog.Build(d);
            Assert.Greater(oneBuilt.mesh.vertexCount, emptyBuilt.mesh.vertexCount);
            Assert.LessOrEqual(oneBuilt.mesh.bounds.max.z, .001f);

            var big = new Texture2D(720, 380, TextureFormat.RGB24, false);
            try
            {
                var px = new Color32[720 * 380];
                for (int y = 0; y < 380; y++)
                    for (int x = 0; x < 720; x++)
                        px[y * 720 + x] = new Color32((byte)(x % 256), (byte)(y % 256), 120, 255);
                big.SetPixels32(px);
                big.Apply();
                string encoded = PressPhoto.ToJpgBase64(big);
                Assert.IsNotEmpty(encoded);
                byte[] bytes = Convert.FromBase64String(encoded);
                Assert.Less(bytes.Length, 20 * 1024);
                Assert.AreEqual("", PressPhoto.ToJpgBase64(null));
            }
            finally { Object.DestroyImmediate(big); }
        }
    }
}
