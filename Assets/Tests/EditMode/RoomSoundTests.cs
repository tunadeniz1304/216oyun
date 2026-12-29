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
    /// Sayım odası makinesi, yapım perdesi ve döner kapı kendi seslerini tetikler (#1173).
    public class RoomSoundTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        IsoCamera oldCam, cam;
        Func<float> oldClock;
        bool oldMuted, oldFewer;
        GameObject sfxGo, camGo, deskGo, doorGo, crowdGo;
        Game g;
        PlacedItem door;
        readonly List<(string sound, float at)> heard = new();
        float now;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            StaffFloor.DropErrands();
            (oldWorld, oldCrowd, oldCam) = (World.I, Crowd.I, IsoCamera.I);
            (oldClock, oldMuted, oldFewer) = (Sfx.Clock, Sfx.Muted, Effects.Fewer);
            (World.I, Crowd.I) = (null, null);
            heard.Clear();
            now = 100;

            sfxGo = new GameObject("TestSfx");
            var sfx = sfxGo.AddComponent<Sfx>();
            // Düzenleme kipinde Awake kendiliğinden çağrılmaz: hoparlörleri ve sesleri elle kur.
            typeof(Sfx).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(sfx, null);
            Sfx.Muted = true;
            Sfx.Clock = () => now;
            Sfx.ResetNow();
            Sfx.Heard += OnHeard;

            camGo = new GameObject("TestCam");
            cam = camGo.AddComponent<IsoCamera>();
            cam.target = Vector3.zero;
            cam.size = 8.2f;
            IsoCamera.I = cam;
        }

        [TearDown] public void Down()
        {
            Sfx.Heard -= OnHeard;
            if (crowd) crowd.all.Clear();
            if (door)
                for (int i = 0; i < 12; i++) RevolvingDoor.Turn(door, .25f); // statik dönüş ve ses sayacı sıfırlanır
            if (crowdGo) Object.DestroyImmediate(crowdGo);
            if (deskGo) Object.DestroyImmediate(deskGo);
            if (doorGo) Object.DestroyImmediate(doorGo);
            if (world) Object.DestroyImmediate(world.gameObject);
            if (sfxGo) Object.DestroyImmediate(sfxGo);
            if (camGo) Object.DestroyImmediate(camGo);
            Game.Close();
            StaffFloor.DropErrands();
            Sfx.Muted = oldMuted;
            Sfx.Clock = oldClock;
            Effects.Fewer = oldFewer;
            (World.I, Crowd.I, IsoCamera.I) = (oldWorld, oldCrowd, oldCam);
            (world, crowd, cam, g, door) = (null, null, null, null, null);
            (sfxGo, camGo, deskGo, doorGo, crowdGo) = (null, null, null, null, null);
        }

        void OnHeard(string sound) => heard.Add((sound, now));
        int Count(string sound) => heard.Count(h => h.sound == sound);
        float[] Times(string sound) => heard.Where(h => h.sound == sound).Select(h => h.at).ToArray();

        [Test] public void The_counting_machine_is_heard_while_counting_and_stops_after()
        {
            deskGo = new GameObject("CountDesk");
            var cash = new CashCount(deskGo.transform, new Rect(1, -2, .6f, 4));

            for (float t = 0; t < 3f; t += .05f) { now += .05f; cash.Pose(.05f, Mathf.Clamp01(t / 12f), true); }
            Assert.That(Count("cashcount"), Is.InRange(2, 4), "sayım sırasında arayla duyulur, her karede değil");
            var times = Times("cashcount");
            for (int i = 1; i < times.Length; i++) Assert.GreaterOrEqual(times[i] - times[i - 1], 1f, "aralık en az 1 saniye");

            heard.Clear();
            for (float t = 0; t < 3f; t += .05f) { now += .05f; cash.Pose(.05f, .2f, false); }
            Assert.AreEqual(0, Count("cashcount"), "sayım durunca makine susar");

            heard.Clear();
            for (float t = 0; t < 3f; t += .05f) { now += .05f; cash.Pose(.05f, 1f, true); }
            Assert.AreEqual(0, Count("cashcount"), "sayım bitince makine susar");
        }

        [Test] public void The_curtain_of_a_new_room_is_heard_even_when_effects_are_fewer()
        {
            g = Game.Open(new Rooms());
            g.NewGame(1173);
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 0));
            g.Set(Stat.Cash, 500000, "test");
            var shop = g.Find<Rooms>();
            Assert.IsNull(shop.WhyNot(Rooms.Def(RoomKind.Bar)));
            Assert.IsTrue(shop.Buy(Rooms.Def(RoomKind.Bar)));
            var zone = g.Venue.hall.rooms.Single(z => z.Is(RoomKind.Bar));
            zone.opens = g.Night; // bu sabah açılıyor
            world = new GameObject("TestWorld").AddComponent<World>();
            World.I = world;
            world.data = g.Venue.hall;
            var at = HallPlan.AtDoor(world.data, zone, .01f);
            cam.target = new Vector3(at.x, 0, at.y);

            RoomCurtain.Drop();
            Assert.AreEqual(1, Count("curtain"), "perde düşünce duyulur");

            heard.Clear(); now += 1.5f; Effects.Fewer = true;
            RoomCurtain.Drop();
            Assert.AreEqual(1, Count("curtain"), "az efektte görsel düşmese de duyulur");

            heard.Clear(); now += 1.5f; zone.opens = 0;
            RoomCurtain.Drop();
            Assert.AreEqual(0, Count("curtain"), "açılan oda yoksa sessiz");
        }

        [Test] public void The_revolving_door_is_heard_while_someone_passes_and_silent_when_empty()
        {
            doorGo = new GameObject("RevolvingDoor");
            door = doorGo.AddComponent<PlacedItem>();
            door.Set(Catalog.Get(Service.Door).NewData(), Vector3.zero, Quaternion.identity, false);
            Assert.IsNotNull(door.Part(RevolvingDoor.Wings), "kanat parçası yok");
            crowdGo = new GameObject("TestCrowd");
            crowd = Crowd.I = crowdGo.AddComponent<Crowd>();

            for (int i = 0; i < 20; i++) { now += .05f; RevolvingDoor.Turn(door, .05f); }
            Assert.AreEqual(0, Count("revolving"), "kimse yokken sessiz");

            var guest = new GameObject("Guest").AddComponent<Agent>();
            guest.transform.SetParent(crowdGo.transform);
            guest.transform.position = new Vector3(.5f, 0, 0);
            crowd.all.Add(guest);
            var wings = door.Part(RevolvingDoor.Wings);
            var before = wings.localRotation;
            for (int i = 0; i < 100; i++) { now += .05f; RevolvingDoor.Turn(door, .05f); }
            Assert.Greater(Quaternion.Angle(before, wings.localRotation), 1f, "kapı döndü");
            Assert.That(Count("revolving"), Is.InRange(1, 6), "kapı dönerken arayla duyulur, her karede değil");
            var times = Times("revolving");
            for (int i = 1; i < times.Length; i++) Assert.GreaterOrEqual(times[i] - times[i - 1], 1f, "aralık korunur");

            crowd.all.Clear();
            heard.Clear();
            for (int i = 0; i < 80; i++) { now += .05f; RevolvingDoor.Turn(door, .05f); }
            Assert.AreEqual(0, Count("revolving"), "kimse yokken ses yok");
        }
    }
}
