using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// 1. mekân soba yerleşimi, çay ocağı canlılığı ve afro/kıvırcık saç oranları (#556).
    public class BackRoomPolishTests
    {
        World oldWorld; Crowd oldCrowd; StoryUI oldUI; World world; Crowd crowd; Random.State dice;

        [SetUp] public void Up()
        {
            Game.Close();
            dice = Random.state;
            oldWorld = World.I;
            oldCrowd = Crowd.I;
            oldUI = StoryUI.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            Random.state = dice;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld;
            Crowd.I = oldCrowd;
            StoryUI.I = oldUI;
        }

        Game OpenBackRoom(out TeaService tea, out Rooms rooms, out Staff staff)
        {
            tea = new TeaService();
            rooms = new Rooms();
            staff = new Staff();
            var g = Game.Open(tea, rooms, staff, new NightShift(), new NightFloor());
            g.NewGame(556);
            g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            world.Apply(g.Venue.hall, false);
            return g;
        }

        static Mesh HeadMesh(Look l)
        {
            var kit = new MeshKit();
            PersonMesh.Head(kit, l);
            return kit.ToMesh("hair-test", out _);
        }

        [Test] public void First_venue_soba_stands_in_back_left_corner_clear_of_all_rooms()
        {
            OpenBackRoom(out _, out var rooms, out _);
            rooms.OpenAll();
            Assert.AreEqual(3, world.data.rooms.Count, "1. mekânın üç odası açılmalı");

            var soba = world.items.Values.Single(p => p.data.type == "soba");
            Assert.Less(soba.data.x, -3f, "soba sol arka köşede olmalı");
            Assert.Greater(soba.data.z, 2.5f, "soba arka duvara yaslı olmalı");
            Assert.AreEqual(0f, soba.data.rot, .01f, "sobanın önü salona dönük olmalı");

            var foot = soba.Footprint;
            var hall = HallPlan.Hall(world.data);
            Assert.GreaterOrEqual(foot.c.x - foot.Extents.x, hall.xMin - .001f, "soba sol duvardan taşmasın");
            Assert.LessOrEqual(foot.c.x + foot.Extents.x, hall.xMax + .001f, "soba sağ duvardan taşmasın");
            Assert.GreaterOrEqual(foot.c.y - foot.Extents.y, hall.yMin - .001f, "soba ön duvardan taşmasın");
            Assert.LessOrEqual(foot.c.y + foot.Extents.y, hall.yMax + .001f, "soba arka duvardan taşmasın");
            Assert.Greater(foot.c.y - foot.Extents.y, 0f, "soba ön odalardan uzak olmalı");

            foreach (var zone in world.data.rooms)
                Assert.IsFalse(foot.Overlaps(HallPlan.Way(world.data, zone), .02f), $"soba {zone.room} kapısını kapatmamalı");

            foreach (var other in world.items.Values)
            {
                if (other == soba || other.def.wall || other.def.flat) continue;
                Assert.IsFalse(foot.Overlaps(other.Footprint, .02f), $"soba {other.data.type} ile çakışmamalı");
            }

            // Eski mod arka odası da aynı temiz yerleşimi korur ve çay masasını kaybetmez.
            var oldHall = StoryHall.BackRoom();
            Assert.IsTrue(oldHall.items.Exists(i => i.type == "round"), "eski modda çay masası kalmalı");
            Assert.IsTrue(oldHall.items.Exists(i => i.type == "tea"));
            var oldSoba = oldHall.items.Single(i => i.type == "soba");
            Assert.Less(oldSoba.x, -3f);
            Assert.Greater(oldSoba.z, 2.5f);
        }

        [Test] public void Tea_counter_has_live_keeper_without_stealing_bartender_seat()
        {
            OpenBackRoom(out var teaService, out _, out _);
            var tea = world.items.Values.Single(p => p.data.type == "tea");

            Assert.IsTrue(teaService.HasKeeper, "çay ocağının arkasında görevli olmalı");
            var keeper = tea.transform.Find(TeaService.KeeperName);
            Assert.IsNotNull(keeper, "çaycı eşyanın altında olmalı");
            Assert.IsNotNull(keeper.GetComponent<PersonBody>(), "çaycı gövdesi olmalı");
            Assert.AreEqual(.16f, keeper.localPosition.z, .02f, "çaycı tezgâhın arkasında durmalı");
            Assert.IsEmpty(tea.seats, "House Edge'de çay ocağı barmen koltuğunu almamalı");

            // Çay ocağı satılınca görevli de temizlenir.
            world.Remove(tea.data.id);
            Assert.IsFalse(teaService.HasKeeper, "çay ocağı silinince çaycı kalmamalı");
        }

        [Test] public void Tea_tray_glasses_change_during_night_and_refill()
        {
            var g = OpenBackRoom(out var teaService, out _, out var staff);
            var hilo = Catalog.Get("hilo").NewData();
            hilo.x = 0; hilo.z = 0;
            world.Add(hilo);
            staff.Assign(staff.All[0], world.data.items[^1].id);
            StaffFloor.Sync(true);

            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            var tea = world.items.Values.Single(p => p.data.type == "tea");
            var model = tea.transform.Find("Model");
            Assert.IsNotNull(model);

            int ActiveCups()
            {
                int n = 0;
                for (int i = 0; i < TeaService.TrayCapacity; i++)
                {
                    var cup = model.Find(TeaService.CupPart(i));
                    Assert.IsNotNull(cup, $"{TeaService.CupPart(i)} parçası yok");
                    if (cup.gameObject.activeSelf) n++;
                }
                return n;
            }

            Assert.AreEqual(TeaService.TrayCapacity, teaService.CupsOnTray);
            Assert.AreEqual(TeaService.TrayCapacity, ActiveCups());

            // Gece ilerledikçe en az bir bardak servis edilir ve tepsideki bardak sayısı değişir.
            bool sawServedCup = false, sawTrayDrop = false;
            for (int i = 0; i < 60 && g.Phase == Phase.Night; i++)
            {
                g.Tick(.5f);
                foreach (var a in crowd.all.ToArray()) a.Step(.5f);
                if (teaService.ServedCupVisible) sawServedCup = true;
                if (ActiveCups() < TeaService.TrayCapacity) sawTrayDrop = true;
            }
            Assert.Greater(teaService.ServedCount, 0, "gece boyunca hiç çay servis edilmedi");
            Assert.IsTrue(sawTrayDrop, "tepsideki bardak sayısı azalmadı");
            Assert.IsTrue(sawServedCup, "servis bardağı hiç görünmedi");

            // Tepsi tamamen boşalana kadar servis et, sonra kendiliğinden yeniden dolmasını doğrula.
            while (teaService.CupsOnTray > 0) teaService.ForceServe();
            Assert.AreEqual(0, ActiveCups(), "boş tepside aktif bardak kalmamalı");

            for (int i = 0; i < 40 && teaService.CupsOnTray < TeaService.TrayCapacity; i++)
                g.Tick(.25f);
            Assert.AreEqual(TeaService.TrayCapacity, teaService.CupsOnTray, "boşalan tepsi yeniden dolmalı");
            Assert.AreEqual(TeaService.TrayCapacity, ActiveCups(), "dolu tepside 6 bardak aktif olmalı");

            // Anında doldurma ve servis yardımcı metotları çalışır.
            teaService.ForceServe();
            Assert.AreEqual(TeaService.TrayCapacity - 1, ActiveCups());
            teaService.RefillNow();
            Assert.AreEqual(TeaService.TrayCapacity, ActiveCups());
            Assert.IsFalse(teaService.ServedCupVisible);
        }

        [Test] public void Afro_and_curly_hair_stay_within_shoulder_width_with_distinct_silhouettes()
        {
            var cases = new (Build build, float headScale, float shoulderWidth)[]
            {
                (Build.Normal, .87f, 2f * (.158f + .05f)),
                (Build.Wide, .90f, 2f * (.158f * 1.3f + .05f * 1.22f)),
                (Build.None, .87f, 2f * (.158f + .05f)),
            };

            foreach (var (build, headScale, shoulderWidth) in cases)
            {
                Random.InitState(556);
                var baseLook = Look.For(Role.Guest);
                baseLook.build = build;
                baseLook.hat = Hat.None;
                baseLook.beard = false;
                baseLook.mustache = false;
                baseLook.glasses = false;
                baseLook.gear = Gear.None;
                baseLook.hair = Pal.Hair1;
                baseLook.skin = Pal.Skin2;

                var shortLook = baseLook; shortLook.style = Hair.Short;
                var curlyLook = baseLook; curlyLook.style = Hair.Curly;
                var afroLook = baseLook; afroLook.style = Hair.Afro;

                var shortMesh = HeadMesh(shortLook);
                var curlyMesh = HeadMesh(curlyLook);
                var afroMesh = HeadMesh(afroLook);
                try
                {
                    float shortW = shortMesh.bounds.size.x;
                    float curlyW = curlyMesh.bounds.size.x;
                    float afroW = afroMesh.bounds.size.x;

                    float minAfroGap = build == Build.None ? .01f : .02f;
                    Assert.LessOrEqual(afroW * headScale, shoulderWidth, $"{build}: afro ({afroW * headScale:0.000}) omuz genişliğini ({shoulderWidth:0.000}) aşıyor");
                    Assert.LessOrEqual(curlyW * headScale, shoulderWidth, $"{build}: kıvırcık ({curlyW * headScale:0.000}) omuz genişliğini ({shoulderWidth:0.000}) aşıyor");
                    Assert.Greater(afroW, shortW + minAfroGap, $"{build}: afro kısa saçtan ayırt edilebilir genişlikte olmalı");
                    if (build != Build.None) Assert.Greater(curlyW, shortW + .005f, $"{build}: kıvırcık kısa saçtan belirgin olmalı");
                    Assert.Greater(afroW, curlyW, $"{build}: afro kıvırcıktan biraz daha dolgun olmalı");
                    Assert.Less(afroW, .49f, $"{build}: afro kabuğu eski şişkin oranın altında olmalı");
                    Assert.Less(curlyW, .48f, $"{build}: kıvırcık kabuğu eski şişkin oranın altında olmalı");
                }
                finally
                {
                    Object.DestroyImmediate(shortMesh);
                    Object.DestroyImmediate(curlyMesh);
                    Object.DestroyImmediate(afroMesh);
                }
            }
        }
    }
}
