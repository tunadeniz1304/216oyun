using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Personelin sahnedeki işi (#609): görünen muhasebeci, kesintisiz bardak, içki hazırlayan barmen, kavgayı ayıran fedai, eski mekânı izleyen müdür.
    public class StaffSceneTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI;
        Game g; Staff staff; NightShift shift; NightFloor floor; Casino.Tycoon.Events events;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; StaffFloor.DropErrands();
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            staff = new Staff(); shift = new NightShift(); floor = new NightFloor(); events = new Casino.Tycoon.Events(new BrawlEvent(), new BrawlCard());
            g = Make.Map(staff, shift, floor, events); g.Core.seed = 1;
            Assert.IsTrue(g.MoveIn(Make.Room(), 1500));
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12; Rebuild();
            Random.InitState(1); LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
        }

        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close(); GameMode.OldMenu = false; StaffFloor.DropErrands();
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        void Rebuild() => world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
        PlacedItem Put(string type, int id, float x, float z)
        {
            var d = Catalog.Get(type).NewData(); d.id = id; d.x = x; d.z = z; world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[id] = p; Rebuild(); return p;
        }
        Agent Hire(Role r) { var w = staff.ForceHire(r); Assert.IsNotNull(w); StaffFloor.Sync(true); return crowd.all.Single(a => a.worker == w); }
        PersonBody Body(Role r, Vector3 at = default) { var b = new GameObject(r.ToString()).AddComponent<PersonBody>(); b.transform.SetParent(crowd.transform); b.transform.position = at; b.Init(Casino.Look.For(r)); return b; }
        void Frame(bool night = true) { if (night) g.Tick(.05f); foreach (var a in crowd.all.ToArray()) if (a) { a.Step(.05f); a.body.Advance(.05f); } }

        // ---------- görünürlük ----------
        [Test] public void A_tall_item_hides_only_what_stands_behind_it()
        {
            Put("safe", 1, 0, 0);
            Assert.Greater(StaffFloor.Hidden(new Vector2(.55f, .55f)), 0, "kasanın arkası");
            Assert.LessOrEqual(StaffFloor.Hidden(new Vector2(-.8f, -.8f)), 0, "kasanın önü");
            Assert.LessOrEqual(StaffFloor.Hidden(new Vector2(4, 4)), 0, "uzak");
        }

        // ---------- bardak ----------
        [TestCase(0f), TestCase(90f), TestCase(180f)] public void The_glass_never_vanishes_on_its_way(float turn)
        {
            var waiter = Body(Role.Waiter); var guest = Body(Role.Guest, new Vector3(0, 0, .75f)); guest.transform.rotation = Quaternion.Euler(0, turn, 0); guest.act = Act.PlayTable;
            waiter.LiftGlass(StaffFloor.GiveSeconds); guest.TakeFrom(waiter, StaffFloor.GiveSeconds);
            Vector3? last = null; const float dt = 1 / 60f; bool handed = false;
            for (float t = 0; t < 1.6f; t += dt)
            {
                if (!handed && t >= StaffFloor.GiveSeconds * PersonBody.MeetAt) { waiter.HandTo(guest); handed = true; }
                waiter.Advance(dt); guest.Advance(dt); waiter.PoseAt(t); guest.PoseAt(t);
                Assert.AreEqual(1, (waiter.GlassWaits ? 1 : 0) + (waiter.GlassShown ? 1 : 0) + (guest.GlassShown ? 1 : 0), $"{t:0.00}: bardak tepside ya da tek elde");
                var at = (guest.GlassShown ? guest : waiter).GlassAt;
                if (last is { } l) Assert.Less((at - l).magnitude, .13f, $"{t:0.00}: bardak sıçramaz");
                last = at;
            }
            Assert.IsTrue(guest.HasGlass);
        }

        // ---------- barmen ----------
        Agent Barman()
        {
            Put("bar", 20, 0, -3.2f); var a = Hire(Role.Bartender);
            for (int i = 0; i < 600 && !a.Using; i++) Frame(false);
            a.body.PoseAt(0); return a;
        }

        [Test] public void The_bartender_shakes_pours_and_leaves_the_glass_on_the_counter()
        {
            var a = Barman(); Assert.IsTrue(a.body.AtBar); Assert.IsTrue(a.body.ShakerShown); Assert.IsFalse(a.body.GlassShown);
            Assert.AreEqual(a, StaffFloor.Barman()); int done = 0;
            Assert.IsTrue(a.body.Mix(1, () => done++)); Assert.IsFalse(a.body.Mix(2), "aynı anda tek içki");
            for (float t = 0; t < PersonBody.MixSeconds; t += .05f) { a.body.Advance(.05f); a.body.PoseAt(t); }
            Assert.AreEqual(1, done); Assert.IsFalse(a.body.Mixing); Assert.IsTrue(a.body.GlassShown, "bardak tezgâhta");
            Assert.AreEqual(Shapes.BarTop, a.body.GlassAt.y, .02f, "tezgâhın üstünde");
            Assert.IsTrue(a.seat.item.Footprint.Contains(new Vector2(a.body.GlassAt.x, a.body.GlassAt.z)));
        }

        [Test] public void A_drink_without_a_waiter_comes_after_it_is_mixed()
        {
            Put("hilo", 1, -1.5f, 2.2f); staff.Assign(staff.All[0], 1); var a = Barman();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed()); Guest first = null; shift.Sim.Drank += (x, _) => first ??= x;
            for (int i = 0; i < 6000 && first == null; i++) Frame();
            Assert.IsNotNull(first); var body = floor.BodyOf(first); Assert.IsFalse(body.body.HasGlass, "daha hazırlanıyor"); Assert.IsTrue(a.body.Mixing);
            for (int i = 0; i < 80 && !body.body.HasGlass; i++) Frame();
            Assert.IsTrue(body.body.HasGlass);
        }

        [Test] public void Old_modes_give_the_bartender_no_shaker()
        {
            Game.Close(); GameMode.OldMenu = true; var b = Body(Role.Bartender); b.act = Act.Tend; b.counter = .82f; b.PoseAt(0);
            Assert.IsFalse(b.AtBar); Assert.IsFalse(b.ShakerShown); Assert.IsFalse(b.Mix(0));
            var m = Body(Role.Manager); m.act = Act.Note; m.PoseAt(0); Assert.IsFalse(m.PhoneShown);
        }

        // ---------- fedai ----------
        [Test] public void The_guard_steps_between_the_fighters()
        {
            Put("hilo", 1, -1.5f, 2.2f); staff.Assign(staff.All[0], 1); var guard = Hire(Role.Guard);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 4000 && shift.Sim.Inside.Count() < 3; i++) Frame();
            var live = events.Start("1.2"); Assert.IsNotNull(live);
            if (!live.helper) events.Attend(live); Assert.AreEqual(guard, live.helper);
            for (int i = 0; i < 1200 && guard.body.Doing != Gesture.Part; i++) Frame();
            Assert.AreEqual(Gesture.Part, guard.body.Doing);
            Assert.IsTrue(events.Lives.Contains(live), "kavga ayırırken sürüyor");
            Assert.IsFalse(crowd.all.Any(a => a.body.act == Act.Fight && (a.Pos - guard.Pos).sqrMagnitude < 1), "yumruklar indi");
            for (int i = 0; i < 80; i++) Frame();
            Assert.IsFalse(events.Lives.Contains(live), "ayrıldılar");
        }

        // ---------- müdür ----------
        [Test] public void The_manager_checks_the_old_place_by_phone()
        {
            Put("cashier", 5, 2, -1); var a = Hire(Role.Manager); int busy = 0; bool phone = false;
            for (int i = 0; i < 2400; i++) { Frame(false); if (a.body.act != Act.Note) continue; busy++; a.body.PoseAt(i * .05f); phone |= a.body.PhoneShown; }
            Assert.IsTrue(phone); Assert.Greater(busy, 2400 * .4f, "sürenin çoğunda iş başında");
            a.body.act = Act.Walk; a.body.PoseAt(0); Assert.IsFalse(a.body.PhoneShown, "yürürken telefon yok");
        }
    }
}
