using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Çay ocağının modeli, çaycının personel listesindeki satırı ve çalışanların durum rozeti (#783).
    public class TeaCounterTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI;

        [SetUp] public void Up() { Game.Close(); GameMode.OldMenu = false; (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I); }
        [TearDown] public void Down()
        {
            Game.Close(); StaffFloor.DropErrands();
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        Game Open(out TeaService tea, out Staff staff, out StaffPanel panel)
        {
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>(); StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            tea = new TeaService(); staff = new Staff(); panel = new StaffPanel();
            var g = Game.Open(tea, new Rooms(), staff, new NightShift(), new NightFloor(), panel);
            g.NewGame(783); g.MoveIn(VenueDefs.Of(1).Make(), 1500); world.Apply(g.Venue.hall, false);
            var hilo = Catalog.Get("hilo").NewData(); hilo.x = 0; hilo.z = 0; world.Add(hilo);
            staff.Assign(staff.All[0], world.data.items[^1].id); StaffFloor.Sync(true);
            return g;
        }

        [Test] public void The_kettle_on_the_stove_does_not_touch_the_pipe()
        {
            var b = Catalog.Build(Catalog.Get("soba").NewData()); var blue = Palette.UV(Pal.Blue); var v = b.mesh.vertices; var uv = b.mesh.uv;
            float near = float.MaxValue; int seen = 0;
            for (int i = 0; i < v.Length; i++) if (v[i].y > .9f && (uv[i] - blue).sqrMagnitude < 1e-6f) { seen++; near = Mathf.Min(near, new Vector2(v[i].x, v[i].z - .02f).magnitude); }
            Assert.Greater(seen, 50, "çaydanlık bulunamadı"); Assert.Greater(near, .066f, "borunun yarıçapı ve bileziği 6,4 cm");
        }

        [Test] public void Staff_show_what_they_are_doing_only_at_night()
        {
            var g = Open(out _, out var staff, out _); var dealer = staff.All[0];
            Assert.IsNull(StaffFloor.DoingOf(dealer), "gündüz rozet yok");
            Assert.IsTrue(g.OpenNight(), g.WhyClosed()); StaffFloor.Sync(true);
            var body = crowd.all.First(a => a.worker == dealer); Assert.AreEqual(StaffFloor.Doing.Idle, StaffFloor.DoingOf(dealer), "masada müşteri yok");
            var table = world.items.Values.First(p => p.data.type == "hilo"); var chair = table.seats.First(s => !s.IsStaff);
            var guest = new GameObject("Guest").AddComponent<Agent>(); guest.transform.SetParent(crowd.transform); guest.Init(Role.Guest, Vector2.zero, true); chair.user = guest;
            if (body.Using) Assert.AreEqual(StaffFloor.Doing.Active, StaffFloor.DoingOf(dealer));
            Assert.IsTrue(StaffFloor.Send(body, body.Pos + Vector2.right * .5f, Act.Look, 5, null)); Assert.AreEqual(StaffFloor.Doing.Busy, StaffFloor.DoingOf(dealer));
        }

        [Test] public void The_tea_keeper_is_listed_without_wage_or_buttons()
        {
            var g = Open(out var tea, out var staff, out var panel); int wages = staff.Wages, people = staff.All.Count;
            var row = panel.DrawForTest(false).Query(className: "staff-row").ToList().Last();
            Assert.AreEqual("Tea keeper", row.Q<Label>(className: "staff-name").text); Assert.IsEmpty(row.Query(className: "staff-btn").ToList(), "eğitilmez, kovulmaz");
            Assert.AreEqual((wages, people), (staff.Wages, staff.All.Count)); Assert.IsNull(tea.KeeperDoing);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed()); Assert.AreEqual(StaffFloor.Doing.Idle, tea.KeeperDoing);
            tea.ForceServe(); Assert.AreEqual(StaffFloor.Doing.Busy, tea.KeeperDoing);
            for (int i = 0; i < 200 && tea.KeeperDoing == StaffFloor.Doing.Busy; i++) g.Tick(.02f);
            Assert.AreEqual(StaffFloor.Doing.Idle, tea.KeeperDoing);
        }
    }
}
