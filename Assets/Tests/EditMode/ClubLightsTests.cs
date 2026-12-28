using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kulübün ışıkları ve sisi (#996).
    public class ClubLightsTests
    {
        World old, world; Game g; bool flashes, effects;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; ItemPacks.Reset(); ItemNames.Register();
            (flashes, effects) = (Settings.FewerFlashes, Effects.Fewer);
            Settings.FewerFlashes = Effects.Fewer = false;
            g = Game.Open(new ItemShop()); g.NewGame(996);
            Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            g.Venue.hall.room.look = ClubVenue.Look;
            old = World.I; world = World.I = new GameObject("LightWorld").AddComponent<World>();
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
        }

        [TearDown] public void Down()
        {
            Game.Close(); (Settings.FewerFlashes, Effects.Fewer) = (flashes, effects);
            Object.DestroyImmediate(world.gameObject); World.I = old;
            ItemPacks.Reset(); ItemNames.Register();
        }

        (PlacedItem item, ClubLight light) Put(string key, float x = 0, float z = 0)
        {
            var d = Catalog.Get(key).NewData(); d.id = world.data.nextId++; d.x = x; d.z = z; world.data.items.Add(d);
            var p = new GameObject(key).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[d.id] = p;
            return (p, p.GetComponentInChildren<ClubLight>());
        }
        /// Geceyi verilen oranına getirir.
        void At(float share) { if (g.Phase == Phase.Day) Assert.IsTrue(g.OpenNight()); while (g.Clock < Tuning.NightLength * share && g.Phase == Phase.Night) g.Tick(.1f); }
        static void Run(ClubLight l, float seconds) { for (float t = 0; t < seconds; t += .05f) l.Step(.05f); }
        static Vector3[] Places(ClubLight l) => l.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "Glow" && r.enabled).Select(r => r.transform.localPosition).ToArray();

        [TestCase("discoball", 400)]
        [TestCase("lasers", 650)]
        [TestCase("smokemachine", 350)]
        [TestCase("bubblelamp", 280)]
        [TestCase("lavalamp", 90)]
        [TestCase("neonpalm", 340)]
        [TestCase("neonarrow", 320)]
        public void Each_light_is_sold_in_the_club_and_survives_a_save(string key, int price)
        {
            var def = Catalog.Get(key);
            Assert.IsTrue(def.houseEdge && GameMode.InShop(def) && !GameMode.Locked(def));
            Assert.AreEqual(2, ItemStats.Of(key).venue);
            Assert.AreEqual(price, ItemStats.Price(def.NewData()));
            var (p, _) = Put(key); var d = p.data;
            Assert.IsTrue(ItemShop.Details(d).First().EndsWith("."));
            var b = Catalog.Build(d); var box = b.mesh.bounds;
            Assert.AreEqual(key is "neonpalm" or "neonarrow", def.wall);
            if (def.wall) Assert.LessOrEqual(box.max.z, .001f);
            else if (!def.flat) Assert.AreEqual(0, box.min.y, .002f);
            Assert.LessOrEqual(Mathf.Abs(box.center.x - b.footC.x) + box.extents.x, b.footS.x / 2 + .005f);
            float depth = def.wall ? box.extents.y : Mathf.Abs(box.center.z - b.footC.y) + box.extents.z;
            Assert.LessOrEqual(depth, b.footS.y / 2 + .005f);
            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var loaded = Game.Open(new ItemShop()); loaded.Load(save);
            Assert.IsTrue(d.Same(loaded.Venue.hall.items.Single(i => i.type == key)));
        }

        [TestCase("lasers")]
        [TestCase("smokemachine")]
        public void Lasers_and_fog_work_only_in_the_busy_hours(string key)
        {
            var (_, l) = Put(key);
            Run(l, 5); Assert.AreEqual(0, l.Shown, "gündüz");
            At(.1f); Run(l, 5); Assert.AreEqual(0, l.Shown, "erken");
            At(BusyHours.From + .02f); Run(l, 5); Assert.Greater(l.Shown, 0, "kalabalık saat");
            At(BusyHours.To + .02f); Run(l, 5); Assert.AreEqual(0, l.Shown, "geç");
        }

        [Test] public void Fewer_flashes_holds_the_laser_and_thins_the_fog()
        {
            var (_, laser) = Put("lasers"); var (_, fog) = Put("smokemachine", 3);
            At(BusyHours.From + .02f); Run(laser, 3); Run(fog, 9);
            int thick = fog.Shown; var before = Places(laser); Run(laser, 1);
            Assert.AreNotEqual(before, Places(laser), "gezinir");
            Settings.FewerFlashes = true;
            Run(laser, .1f); before = Places(laser); Run(laser, 2); Run(fog, .1f);
            Assert.Greater(laser.Shown, 0, "yanar");
            Assert.AreEqual(before, Places(laser), "sabit durur");
            Assert.Less(fog.Shown, thick, "sis azalır");
        }

        [Test] public void The_disco_ball_lights_the_floor_all_night_but_not_outside()
        {
            var (_, l) = Put("discoball"); var (_, edge) = Put("discoball", 6.5f);
            Run(l, 3); Assert.AreEqual(0, l.Shown, "gündüz");
            At(.05f); Run(l, 3); Run(edge, 3);
            Assert.AreEqual(12, l.Shown);
            Assert.That(edge.Shown, Is.InRange(1, 11), "duvarın arkasına düşmez");
            var before = Places(l); Settings.FewerFlashes = true; Run(l, .1f); before = Places(l); Run(l, 2);
            Assert.AreEqual(before, Places(l));
        }

        [Test] public void Busy_hours_are_only_the_middle_of_an_open_night()
        {
            Assert.IsFalse(BusyHours.On(null)); Assert.IsFalse(BusyHours.On(g), "gündüz");
            At(.1f); Assert.IsFalse(BusyHours.On(g));
            At(BusyHours.From + .01f); Assert.IsTrue(BusyHours.On(g));
            At(BusyHours.To + .01f); Assert.IsFalse(BusyHours.On(g));
        }

        [Test] public void Broken_lights_go_dark()
        {
            var (p, l) = Put("lasers"); At(BusyHours.From + .02f); Run(l, 3); Assert.Greater(l.Shown, 0);
            p.data.broken = true;
            Run(l, 3); Assert.AreEqual(0, l.Shown);
        }

        [Test] public void Bubbles_and_lava_stay_in_their_glass()
        {
            foreach (var (key, low, high, wide) in new[] { ("bubblelamp", .2f, 1.6f, .001f), ("lavalamp", .25f, .55f, .1f) })
            {
                var (_, l) = Put(key); var parts = l.transform.Cast<Transform>().Where(t => t.name is Shapes.Bubbles or Shapes.Lava).ToArray();
                Assert.Greater(parts.Length, 5);
                var x = parts.Select(t => t.localPosition.x).ToArray();
                for (int i = 0; i < 400; i++)
                {
                    l.Step(.1f);
                    for (int k = 0; k < parts.Length; k++) { Assert.That(parts[k].localPosition.y, Is.InRange(low - .001f, high + .001f)); Assert.AreEqual(key == "bubblelamp" ? x[k] : k < 4 ? -.17f : .17f, parts[k].localPosition.x, wide); }
                }
            }
        }

        [Test] public void Neon_arrows_cost_a_little_privacy()
        {
            var d = Catalog.Get("neonarrow").NewData(); var sign = Catalog.Get("neon").NewData();
            Assert.Less(ItemStats.Value(d, Mod.Privacy), 0);
            Assert.Greater(ItemStats.Value(d, Mod.Privacy), ItemStats.Value(sign, Mod.Privacy));
        }
    }
}
