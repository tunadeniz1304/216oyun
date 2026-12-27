using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Güvenlik kamerasının görüş konisi (#780): yalnız baktığı yönü görür, yön seçeneği gerçekten işe yarar.
    public class CameraConeTests
    {
        Game g;
        LayoutData Hall => g.Venue.hall;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        /// 20 x 12 boş salon.
        void Open()
        {
            g = Make.Map(new Rooms(), new VenueStats(), new NightShift(), new Staff());
            var v = Make.Room(2); v.hall.room.w = 20; v.hall.room.d = 12;
            g.MoveIn(v, 0); Hall.items.Clear();
        }
        ItemData Add(ItemData d) { d.id = Hall.nextId++; Hall.items.Add(d); return d; }
        ItemData Put(string type, float x, float z) { var d = Catalog.Get(type).NewData(); (d.x, d.z) = (x, z); return Add(d); }
        ItemData Camera(int host, float u, int variant = 0, int side = 0) { var d = Catalog.Get("camera").NewData(); (d.host, d.u, d.variant, d.side) = (host, u, variant, side); return Add(d); }

        [Test] public void The_direction_decides_which_table_it_sees()
        {
            Open(); var left = Put("slot", -4.5f, 4); var ahead = Put("slot", 0, 2); var right = Put("slot", 4.5f, 4); var c = Camera(-1, 0);
            bool[] Seen() => new[] { left, ahead, right }.Select(t => Zones.Sees(g, t.id)).ToArray();
            CollectionAssert.AreEqual(new[] { false, true, false }, Seen(), "düz");
            c.variant = 1; CollectionAssert.AreEqual(new[] { true, true, false }, Seen(), "sola");
            c.variant = 2; CollectionAssert.AreEqual(new[] { false, true, true }, Seen(), "sağa");
        }

        [Test] public void On_every_wall_it_looks_into_the_hall()
        {
            Open();
            foreach (int host in new[] { -1, -2, -3, -4 })
                foreach (int variant in new[] { 0, 1, 2 })
                {
                    var c = Camera(host, 0, variant); var at = Zones.From(Hall, c); var look = Zones.Look(Hall, c);
                    Assert.AreEqual(1, look.magnitude, .001f);
                    Assert.IsTrue(Zones.Covers(Hall, c, at + look * 3), $"duvar {host}, yön {variant}");
                    Assert.IsFalse(Zones.Covers(Hall, c, at - look * .1f), "arkasını görmez");
                    Assert.IsFalse(Zones.Covers(Hall, c, at + look * 7.1f), "7 m'den ötesini görmez");
                }
        }

        /// Çizilen koni ile duran model aynı yöne bakar: modelin merceği, yön seçeneğinin gösterdiği yandadır.
        [Test] public void The_model_turns_with_the_cone()
        {
            Open();
            foreach (int variant in new[] { 1, 2 })
            {
                var c = Camera(-1, 0, variant); var mesh = Catalog.Build(c).mesh; var tip = mesh.vertices.OrderBy(v => v.z).First();
                Assert.Greater(tip.x * Zones.Look(Hall, c).x, 0, $"yön {variant}");
            }
        }

        [Test] public void On_a_partition_it_looks_from_its_own_side()
        {
            Open(); var wall = Put("wall", 0, 0); var front = Put("slot", 0, -3); var back = Put("slot", 0, 3); var c = Camera(wall.id, 0);
            Assert.IsTrue(Zones.Sees(g, front.id)); Assert.IsFalse(Zones.Sees(g, back.id));
            c.side = 1; Assert.IsFalse(Zones.Sees(g, front.id)); Assert.IsTrue(Zones.Sees(g, back.id));
            (c.side, c.u) = (0, .5f); Assert.AreEqual(.5f, Zones.From(Hall, c).x, .001f, "asıldığı noktadan bakar");
            wall.rot = 90; var look = Zones.Look(Hall, c); Assert.AreEqual(-1, look.x, .001f); Assert.AreEqual(-.5f, Zones.From(Hall, c).y, .001f, "duvarla birlikte döner");
        }

        [Test] public void The_outline_is_a_cone_with_its_tip_at_the_camera()
        {
            Open(); var c = Camera(-1, 0, 2); var o = Zones.Outline(Hall, c); var look = Zones.Look(Hall, c);
            Assert.AreEqual(Zones.From(Hall, c), o[0]);
            Assert.AreEqual(Zones.Arc("camera"), Vector2.Angle(o[1] - o[0], o[^1] - o[0]), .2f);
            foreach (var p in o.Skip(1)) Assert.LessOrEqual(Vector2.Angle(look, p - o[0]), Zones.Arc("camera") / 2 + .1f);
        }

        [Test] public void The_others_still_reach_all_around()
        {
            Open(); var sofa = Put("sofa", 0, 0);
            for (int a = 0; a < 360; a += 30) Assert.IsTrue(Zones.Covers(Hall, sofa, new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * 2.9f), a + "°");
        }

        [Test] public void The_best_spot_counts_only_what_the_cone_sees()
        {
            Open(); foreach (float x in new[] { -6f, -5, -4 }) Put("slot", x, 2);
            var best = Zones.Best(Hall, Catalog.Get("camera").NewData(), _ => true);
            Assert.AreEqual(3, Zones.Reached(Hall, best).Count);
        }
    }
}
