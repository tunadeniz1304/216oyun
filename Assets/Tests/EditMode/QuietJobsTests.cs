using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Küçük işleri personel çözer (#435): sahibi boştaysa simge çıkmaz.
    public class QuietJobsTests
    {
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd;
        Game g; Staff staff; Events events;

        [SetUp] public void Up()
        {
            oldWorld = World.I; oldCrowd = Crowd.I;
            World.I = null; Crowd.I = null;
        }

        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd;
        }

        /// scene: insanların yürüyebildiği bir salon.
        void Open(bool scene, int tier, params Role[] hired)
        {
            if (scene)
            {
                world = World.I = new GameObject("TestWorld").AddComponent<World>();
                crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            }
            events = new Events(new LitterEvent());
            staff = new Staff(); g = Make.Day(staff, events);
            g.Venue.tier = tier;
            if (scene)
            {
                world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
                world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
            }
            foreach (var r in hired) staff.ForceHire(r);
            if (scene) StaffFloor.Sync(true);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
        }

        void Run(float seconds)
        {
            for (float t = 0; t < seconds; t += .05f)
            {
                g.Tick(.05f);
                if (!crowd) continue;
                foreach (var a in crowd.all.ToArray()) a.Step(.05f);
            }
        }

        [TestCase(Role.Janitor)]
        [TestCase(Role.Manager)]
        public void A_free_owner_cleans_up_without_an_icon(Role role)
        {
            Open(true, 2, role);
            var live = events.Start("1.5");
            Assert.IsTrue(live.Quiet, "simge çıkmaz");
            Assert.AreEqual(role, live.helper.role, "beklemeden yola çıkar");
            Run(25);
            Assert.IsEmpty(events.Lives);
        }

        [Test] public void Without_staff_the_icon_comes_as_before()
        {
            Open(true, 2);
            var live = events.Start("1.5");
            Assert.IsFalse(live.Quiet);
            Run(5);
            Assert.AreEqual(1, events.Lives.Count);
        }

        [Test] public void A_busy_cleaner_leaves_the_icon()
        {
            Open(true, 2, Role.Janitor);
            var janitor = staff.Nearest(Role.Janitor, Vector2.zero);
            Assert.IsTrue(staff.Send(janitor, Vector2.zero, Act.Sweep, 30));
            var live = events.Start("1.5");
            Assert.IsFalse(live.Quiet);
            Assert.IsNull(live.helper);
        }

        [Test] public void The_icon_comes_back_if_the_cleaner_is_gone_on_the_way()
        {
            Open(true, 2, Role.Janitor);
            var live = events.Start("1.5");
            Run(.3f);
            staff.Fire(staff.All.Single(w => w.Role == Role.Janitor));
            g.Tick(.1f);
            Assert.IsFalse(live.Quiet);
            CollectionAssert.Contains(events.Lives.ToArray(), live);
        }

        [Test] public void Without_a_screen_the_owner_finishes_at_once()
        {
            Open(false, 2, Role.Janitor);
            Assert.IsNotNull(events.Start("1.5"));
            Assert.IsEmpty(events.Lives);
        }

        [TestCase(1, .5f)]
        [TestCase(2, .5f)]
        [TestCase(3, .25f)]
        public void Litter_comes_half_as_often_in_the_casino(int tier, float chance)
        {
            Open(false, tier);
            Assert.AreEqual(chance, ((LitterEvent)events.Find("1.5")).Chance);
        }

        [Test] public void The_casino_gets_half_as_many_cheats()
        {
            var cheats = NightNumbers.Of(GuestType.Cheat);
            Assert.AreEqual(.02f, cheats.mix[2]);
            Assert.AreEqual(.05f, cheats.mix[1], "2. mekân aynı");
        }
    }
}
