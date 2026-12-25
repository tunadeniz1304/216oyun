using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Yan yana makineler birebir kopya durmaz, cam, metal, ahşap ve porselen boyadan ayrılır, koltuklar dikişlidir (#605).
    public class MachineVarietyTests
    {
        static readonly string[] Machine = { "rocket", "mines", "videopoker" };
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;

        [SetUp] public void Up()
        {
            Game.Close();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        void Open(int tier)
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(tier));
            g.Set(Stat.Cash, 90000, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); }; // GameRunner.HallChanged
        }
        static ItemData D(string type, int id = 0) { var d = Catalog.Get(type).NewData(); d.id = id; return d; }
        static string Picture(Mesh m) => string.Join(" ", m.vertices.Select(v => v.ToString("0.000"))) + string.Join(" ", m.uv.Select(v => v.ToString("0.000")));
        static string Waiting(string type, int look)
        {
            var c = new ScreenCanvas(ScreenArt.Frame(type));
            ScreenArt.Draw(c, type, null, 0, look);
            var m = new Mesh();
            c.Into(m);
            string s = Picture(m);
            Object.DestroyImmediate(m);
            return s;
        }

        // ---------- makineler ----------
        [TestCase(2)] [TestCase(3)] public void Furnished_machines_differ_in_colour_and_screen(int tier)
        {
            Open(tier);
            Assert.AreEqual(0, tier == 2 ? ClubVenue.Furnish(g) : CasinoVenue.Furnish(g));
            foreach (var row in world.data.items.Where(i => Machine.Contains(i.type)).GroupBy(i => i.type))
            {
                Assert.Greater(row.Count(), 1, row.Key);
                Assert.AreEqual(row.Count(), row.Select(i => (i.colA, i.colB)).Distinct().Count(), row.Key + ": renk");
                Assert.AreEqual(row.Count(), row.Select(Shapes.ScreenLook).Distinct().Count(), row.Key + ": ekran");
                var def = Catalog.Get(row.Key);
                foreach (var i in row)
                {
                    Assert.That(i.colA, Is.InRange(0, def.a.options.Length - 1));
                    Assert.That(i.colB, Is.InRange(0, def.b?.options.Length - 1 ?? 0));
                }
            }
        }

        [Test] public void A_machine_the_player_painted_is_left_alone()
        {
            Open(3);
            var p = world.Add(D("mines"));
            p.data.colA = 4;
            VenueColours.DressAll();
            Assert.AreEqual(4, p.data.colA);
        }

        [Test] public void A_bought_machine_still_comes_in_one_colour()
        {
            Open(3);
            foreach (var type in Machine)
            {
                var (one, two) = (VenueColours.Dress(D(type)), VenueColours.Dress(D(type)));
                Assert.AreEqual((one.colA, one.colB), (two.colA, two.colB), type);
            }
        }

        [TestCase("rocket")] [TestCase("mines")] [TestCase("videopoker")]
        public void Every_waiting_screen_is_another_picture(string type)
        {
            Assert.AreEqual(Shapes.Screens + 1, Enumerable.Range(0, Shapes.Screens + 1).Select(i => Waiting(type, i)).Distinct().Count());
            Open(2);
            Assert.AreEqual(Shapes.Screens, Enumerable.Range(1, Shapes.Screens).Select(id => Shapes.ScreenLook(D(type, id))).Distinct().Count());
            var d = D(type, 9);
            Assert.AreEqual(Shapes.ScreenLook(d), Shapes.ScreenLook(JsonUtility.FromJson<ItemData>(JsonUtility.ToJson(d))), "kayıt değiştirmez");
            Assert.AreEqual(0, Shapes.ScreenLook(D(type)), "dükkân resmi ilk ekrandır");
            Assert.AreNotSame(Catalog.Build(D(type, 1)).mesh, Catalog.Build(D(type, 2)).mesh);
            Assert.AreSame(Catalog.Build(D(type, 1)).mesh, Catalog.Build(D(type, 1 + Shapes.Screens)).mesh, "önbellekten");
        }

        [Test] public void Old_modes_keep_the_first_screen()
        {
            Assert.IsFalse(GameMode.HouseEdge);
            foreach (var type in Machine) { Assert.AreEqual(0, Shapes.ScreenLook(D(type, 5))); Assert.AreEqual("", Shapes.Local(D(type, 5))); }
        }

        // ---------- malzemeler ----------
        /// Dokuya basılmış değer: tablo değişip Casino > Kurulumu Yenile unutulursa burada görülür.
        static Color Baked(string file, Pal p)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            t.LoadImage(File.ReadAllBytes($"{Application.dataPath}/Resources/Tex/{file}.png"));
            var uv = Palette.UV(p);
            var c = t.GetPixel((int)(uv.x * t.width), (int)(uv.y * t.height));
            Object.DestroyImmediate(t);
            return c;
        }
        static float Shine(Pal p) => Baked("PaletteSurface", p).a;
        static float Metal(Pal p) => Baked("PaletteSurface", p).r;

        [Test] public void Glass_metal_and_glaze_shine_more_than_paint()
        {
            foreach (var p in new[] { Pal.BottleGreen, Pal.BottleAmber, Pal.BottleRed, Pal.BottleTeal, Pal.BottleYellow, Pal.BottleNavy, Pal.BottlePurple, Pal.GlassClear, Pal.Porcelain })
            {
                Assert.Greater(Shine(p), .8f, p.ToString());
                Assert.AreEqual(0, Metal(p), .01f, p.ToString());
            }
            Assert.Greater(Shine(Pal.Steel), Shine(Pal.Gray) + .3f);
            Assert.Greater(Metal(Pal.Steel), .3f);
            Assert.Greater(Shine(Pal.WoodDark), Shine(Pal.FeltGreen));
            Assert.Less(Shine(Pal.FeltGreen), .1f, "çuha mat kalır");
        }

        [Test] public void Every_colour_is_in_the_texture()
        {
            for (var p = Pal.BottleGreen; p < Pal.Count; p++)
            {
                var (want, got) = (Palette.Get(p), Baked("Palette", p));
                Assert.AreEqual(want.r, got.r, .01f, p.ToString()); Assert.AreEqual(want.g, got.g, .01f, p.ToString()); Assert.AreEqual(want.b, got.b, .01f, p.ToString());
            }
        }

        [Test] public void Every_wood_has_a_second_tone_close_to_it()
        {
            foreach (var wood in Palette.Woods)
            {
                var (a, b) = (Palette.Get(wood), Palette.Get(Palette.Grain(wood)));
                float far = Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
                Assert.That(far, Is.InRange(.05f, .3f), wood.ToString());
            }
        }

        [TestCase("bar")] [TestCase("barshelf")] public void Bottles_are_part_see_through(string type)
        {
            var b = Catalog.Build(D(type));
            Assert.Contains((int)Sub.Glass, b.subs);
            Assert.IsTrue(Has(b, Pal.BottleGreen), "içki camın parlak renginde");
        }

        static bool Has(Built b, Pal p) { var uv = Palette.UV(p); return b.mesh.uv.Any(v => (v - uv).sqrMagnitude < 1e-7f); }

        // ---------- koltuklar ----------
        [TestCase("sofa")] [TestCase("armchair")] public void The_seats_have_piping_buttons_and_wood(string type)
        {
            var def = Catalog.Get(type);
            for (int a = 0; a < def.a.options.Length; a++)
            {
                var d = D(type);
                d.colA = a;
                var b = Catalog.Build(d);
                var (fabric, seam) = (def.a.options[a], Palette.Seam(def.a.options[a]));
                Assert.AreNotEqual(fabric, seam, fabric.ToString());
                Assert.IsTrue(Has(b, seam) && Has(b, def.b.options[d.colB]), fabric.ToString());
                var m = b.mesh.bounds;
                Assert.LessOrEqual(m.max.x, b.footS.x / 2 + .006f); Assert.LessOrEqual(m.max.z, b.footS.y / 2 + .001f); Assert.GreaterOrEqual(m.min.z, -b.footS.y / 2 - .001f);
                Assert.AreEqual(0, m.min.y, .001f);
                Assert.Less(b.mesh.triangles.Length / 3, 5000);
                foreach (var s in b.seats) Assert.AreEqual(.38f, s.height, .001f, "oturma yüksekliği aynı");
            }
        }
    }
}
