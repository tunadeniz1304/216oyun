using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Yükleme kapısı kepengi/kasası ve mutfak kapaklı tepsi servisi sesleri (#1173).
    public class VenueServiceSoundTests
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic;

        World oldWorld, world; Crowd oldCrowd, crowd; IsoCamera oldCam, cam;
        LoadingShutter oldShutter;
        Func<float> oldClock; bool oldMuted;
        GameObject sfxGo, camGo, root;
        Game g;
        readonly List<string> heard = new();
        Action<string> onHeard;
        float now;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            StaffFloor.DropErrands();
            (oldWorld, oldCrowd, oldCam, oldShutter) = (World.I, Crowd.I, IsoCamera.I, LoadingShutter.I);
            (oldClock, oldMuted) = (Sfx.Clock, Sfx.Muted);
            World.I = null; Crowd.I = null;
            heard.Clear();
            now = 10f;
            Sfx.Muted = true;
            Sfx.Clock = () => now;
            sfxGo = new GameObject("TestSfx");
            var sfx = sfxGo.AddComponent<Sfx>();
            // Düzenleme kipinde Awake kendiliğinden çağrılmaz: hoparlörleri ve sesleri elle kur.
            typeof(Sfx).GetMethod("Awake", Any).Invoke(sfx, null);
            Sfx.ResetNow();
            camGo = new GameObject("TestCam");
            cam = camGo.AddComponent<IsoCamera>();
            cam.target = Vector3.zero; cam.size = 8.2f;
            IsoCamera.I = cam;
            onHeard = k => heard.Add(k);
            Sfx.Heard += onHeard;
        }

        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Sfx.Heard -= onHeard;
            Game.Close();
            StaffFloor.DropErrands();
            Sim.Hold = false;
            LoadingShutter.I = null;
            LoadingShutter.Wanted = false;
            LoadingShutter.Stock = LoadingDoor.Load;
            if (root) Object.DestroyImmediate(root);
            if (world) Object.DestroyImmediate(world.gameObject);
            if (sfxGo) Object.DestroyImmediate(sfxGo);
            if (camGo) Object.DestroyImmediate(camGo);
            LoadingShutter.I = oldShutter;
            World.I = oldWorld; Crowd.I = oldCrowd; IsoCamera.I = oldCam;
            Sfx.Clock = oldClock; Sfx.Muted = oldMuted;
            Sfx.ResetNow();
            (root, world, crowd, g, cam) = (null, null, null, null, null);
        }

        static LayoutData LoadingLayout()
        {
            var l = new LayoutData();
            l.rooms.Add(new RoomZone { room = nameof(RoomKind.LoadingDoor), x = 0, z = 0, w = 3, d = 2, edge = HallPlan.AtFront });
            return l;
        }

        static int Count(List<string> list, string sound) => list.Count(x => x == sound);

        [Test] public void Shutter_plays_once_for_each_move_not_every_frame()
        {
            Assert.IsTrue(Sfx.Knows("shutter"), "shutter SoundKit'te yok");
            root = new GameObject("ShutterRoot");
            LoadingShutter.Of(root.transform, LoadingLayout());
            var shutter = LoadingShutter.I;
            Assert.IsNotNull(shutter);
            cam.target = shutter.transform.position;
            heard.Clear();
            now = 10f;
            Sfx.ResetNow();
            var update = typeof(LoadingShutter).GetMethod("Update", Any);

            Assert.IsFalse(LoadingShutter.Wanted);
            LoadingShutter.Wanted = true;
            for (int i = 0; i < 30; i++) { now += .05f; update.Invoke(shutter, null); }
            Assert.AreEqual(1, Count(heard, "shutter"), "kepenk açılırken bir kez çalmalı, her karede değil");

            LoadingShutter.Wanted = true;
            update.Invoke(shutter, null);
            Assert.AreEqual(1, Count(heard, "shutter"), "aynı hedef yeniden ses çıkarmaz");

            now += .5f;
            LoadingShutter.Wanted = false;
            for (int i = 0; i < 30; i++) { now += .05f; update.Invoke(shutter, null); }
            Assert.AreEqual(2, Count(heard, "shutter"), "kepenk kapanırken de bir kez çalmalı");
        }

        // ---------- kamyonet ----------
        Game Open(int tier)
        {
            Game.Close();
            var game = Game.Open(new GameSystem[] { new Rooms(), new LoadingDoor(), new VenueStats() });
            game.NewGame();
            game.MoveIn(VenueDefs.Of(tier).Make(), 0);
            game.Set(Stat.Cash, 90000, "test");
            return game;
        }

        StreetLife Street(int tier)
        {
            GameMode.OldMenu = false;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
            g = Open(tier);
            Assert.IsTrue(g.Find<Rooms>().Buy(RoomDefs.Of(RoomKind.LoadingDoor)));
            world.Apply(g.Venue.hall, false);
            var site = new Site(world.data.room);
            SurroundingShapes.Build(tier == 2 ? District.Market : District.Coast, site);
            root = new GameObject("Around");
            var m = Resources.Load<Material>("Mats/Backdrop");
            var walls = new Transform[4];
            for (int i = 0; i < 4; i++) { walls[i] = new GameObject("Tall").transform; walls[i].SetParent(root.transform); }
            return StreetLife.Of(root, site, m, m, Resources.Load<Material>("Mats/Glow"), walls);
        }

        bool Until(StreetLife life, Func<bool> done, float seconds)
        {
            for (float t = 0; t < seconds && !done(); t += .05f) { now += .05f; life.Step(.05f); }
            return done();
        }

        [TestCase(2)] [TestCase(3)] public void Van_delivery_plays_shutter_and_one_crate_per_crate(int tier)
        {
            Assert.IsTrue(Sfx.Knows("shutter"), "shutter SoundKit'te yok");
            Assert.IsTrue(Sfx.Knows("crate"), "crate SoundKit'te yok");
            var life = Street(tier);
            Assert.IsNotNull(life);
            Assert.IsNotNull(LoadingShutter.I);
            cam.target = LoadingShutter.I.transform.position;
            heard.Clear();
            now = 10f;
            Sfx.ResetNow();

            Assert.IsTrue(Until(life, () => life.VanDocked, 30), "kamyonet yanaşmadı");
            Assert.IsTrue(LoadingShutter.Wanted);
            Assert.AreEqual(1, Count(heard, "shutter"), "kepenk açılırken bir kez");
            Assert.AreEqual(0, Count(heard, "crate"), "henüz kasa inmedi");

            Assert.IsTrue(Until(life, () => !life.VanHere, 90), "kamyonet gitmedi");
            Assert.AreEqual(3, Count(heard, "crate"), "üç kasa için üç kasa sesi");
            Assert.AreEqual(2, Count(heard, "shutter"), "kepenk açılıp kapandı, her karede değil");
            Assert.AreEqual((LoadingDoor.Load, false), (LoadingShutter.Stock, LoadingShutter.Wanted));
        }

        // ---------- mutfak ----------
        [Test] public void Serving_a_covered_plate_plays_cloche_once()
        {
            Assert.IsTrue(Sfx.Knows("cloche"), "cloche SoundKit'te yok");
            g = Make.Map(new Staff());
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.data = new LayoutData();
            root = new GameObject("PlateProps");
            var targetGo = new GameObject("Guest"); targetGo.transform.SetParent(root.transform, false);
            var target = targetGo.AddComponent<Agent>();
            var waiterGo = new GameObject("Waiter"); waiterGo.transform.SetParent(root.transform, false);
            waiterGo.transform.position = Vector3.zero;
            var waiter = waiterGo.AddComponent<Agent>();
            waiter.role = Role.Waiter;
            waiter.worker = new Worker { role = nameof(Role.Waiter), loyalty = 3 };
            waiter.body = waiterGo.AddComponent<PersonBody>();
            waiter.body.Init(Casino.Look.For(Role.Waiter));
            waiter.body.Cover(true);
            Assert.IsTrue(waiter.body.Covered);

            var orderType = typeof(StaffFloor).GetNestedType("DrinkOrder", BindingFlags.NonPublic);
            Assert.IsNotNull(orderType);
            object order = Activator.CreateInstance(orderType);
            orderType.GetField("guest").SetValue(order, new Guest { why = Leave.None });
            orderType.GetField("target").SetValue(order, target);
            orderType.GetField("kitchen").SetValue(order, new RoomZone());
            int served = 0;
            orderType.GetField("serve").SetValue(order, (Action)(() => served++));
            orderType.GetField("giving").SetValue(order, true);
            orderType.GetField("plated").SetValue(order, true);
            orderType.GetField("going").SetValue(order, true);
            var run = typeof(StaffFloor).GetMethod("RunDrink", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(run);

            heard.Clear();
            now = 10f;
            Sfx.ResetNow();
            run.Invoke(null, new[] { waiter, order });
            Assert.AreEqual(1, served);
            Assert.IsFalse(waiter.body.Covered, "kapak kalktı");
            Assert.AreEqual(1, Count(heard, "cloche"), "servis anında kapak sesi bir kez");

            now += .1f;
            run.Invoke(null, new[] { waiter, order });
            Assert.AreEqual(1, Count(heard, "cloche"), "kapak zaten açıkken yeniden çalmaz");

            waiter.body.Cover(true);
            now += .1f;
            run.Invoke(null, new[] { waiter, order });
            Assert.AreEqual(2, Count(heard, "cloche"), "yeni kapaklı servis yeni ses");
        }
    }
}
