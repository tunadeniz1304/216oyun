using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Kasa bankosunun kasiyeri ve tezgâhı, kalabalığın yüzleri, 2. ve 3. mekânın arka ve yan parselleri (#607).
    public class CasinoLifeTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;
        Random.State dice;

        [SetUp] public void Up()
        {
            Game.Close();
            dice = Random.state;
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
        }
        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false;
            Game.Close();
            Random.state = dice;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        // ---------- kasiyer ----------
        void OpenCasino()
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar: gönderilen insan ve değişen eşyanın eski şekli
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(3));
            g.Set(Stat.Cash, 90000, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); }; // GameRunner.HallChanged
        }
        /// Crowd bir tur bakar: kim eksik, kim fazla.
        void Look()
        {
            typeof(Crowd).GetField("spawnIn", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(crowd, 0f);
            typeof(Crowd).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(crowd, null);
        }
        Agent[] Cashiers => crowd.all.Where(a => a.role == Role.Cashier && !a.wantsOut).ToArray();

        [Test] public void The_cage_is_run_by_cashiers_on_the_payroll()
        {
            OpenCasino();
            Look();
            Assert.IsEmpty(Cashiers, "banko yokken kasiyer de yok");
            CasinoVenue.Furnish(g);
            var bank = world.items.Values.Single(i => i.data.type == "cashier");
            crowd.Clear(); // oyun bu salonla açılmış gibi
            Look();
            Assert.AreEqual(2, Cashiers.Length, "her gişeye bir kasiyer (#647)");
            foreach (var a in Cashiers)
            {
                Assert.AreEqual(bank.data.id, a.worker.table, "işe alınıp atanan kasiyer (#693)");
                Assert.AreSame(bank, a.seat.item, "bankosunun arkasında");
                Assert.AreEqual(SeatKind.Cashier, a.seat.spec.kind);
                Assert.AreEqual(Act.Tend, a.body.act);
            }
            Assert.AreEqual(crowd.all.Count(x => x.worker != null), g.Find<Staff>().All.Count, "öbür çalışanlar birer kişi");
            for (int i = 0; i < 3; i++) Look();
            Assert.AreEqual(2, Cashiers.Length, "üçüncüsü gelmez");
        }

        [Test] public void When_the_cage_is_sold_the_cashiers_wait_for_another()
        {
            OpenCasino();
            CasinoVenue.Furnish(g);
            crowd.Clear();
            Look();
            var were = Cashiers;
            Assert.AreEqual(2, were.Length);
            world.Remove(world.items.Values.Single(i => i.data.type == "cashier").data.id);
            Look();
            Assert.IsTrue(were.All(a => a && !a.wantsOut && a.seat == null), "işten çıkmaz, gişesi kalmaz");
            Assert.AreEqual(2, g.Find<Staff>().Count(Role.Cashier));
        }

        static HashSet<Pal> Colours(string type, out Mesh mesh)
        {
            var b = Catalog.Build(Catalog.Get(type).NewData());
            mesh = b.mesh;
            var all = ((Pal[])System.Enum.GetValues(typeof(Pal))).ToLookup(Palette.UV);
            return mesh.uv.Distinct().SelectMany(u => all[u]).ToHashSet();
        }

        [Test] public void The_cage_and_the_chip_case_have_their_equipment()
        {
            var desk = Colours("cashier", out _);
            foreach (var p in new[] { Pal.GlassClear, Pal.GlowGreen, Pal.FeltGreen, Pal.Steel, Pal.Charcoal }) Assert.IsTrue(desk.Contains(p), $"banko: {p}");
            var chips = Colours("chips", out var m);
            Assert.IsTrue(chips.Contains(Pal.GlassClear), "çip vitrininin camı");
            Assert.LessOrEqual(m.bounds.max.y, .76f, "cam eşyanın boyunu aşmaz");
        }

        // ---------- yüzler ----------
        /// Aynı kişinin istenen yüzle gelen hâli: başta görünmeyen renkler değiştirilerek bulunur.
        static Look With(int face, System.Func<Look, Look> change = null)
        {
            foreach (Pal shoe in System.Enum.GetValues(typeof(Pal)))
            {
                var l = new Look { skin = Pal.Skin2, hair = Pal.Hair1, style = Hair.Bald, top = Pal.Teal, bottom = Pal.Navy, accent = Pal.White, sleeves = true, build = Build.Normal, shoe = shoe };
                if (change != null) l = change(l);
                if (PersonMesh.FaceOf(l) == face) return l;
            }
            Assert.Fail("yüz bulunamadı: " + face);
            return default;
        }
        static Vector3[] Head(Look l, MoodFace mood = MoodFace.Neutral) { var k = new MeshKit(); PersonMesh.Head(k, l, mood); var m = k.ToMesh("test", out _); var v = m.vertices; Object.DestroyImmediate(m); return v; }
        static Vector3[] Head(Look l, Pal colour, MoodFace mood = MoodFace.Neutral)
        {
            var k = new MeshKit();
            PersonMesh.Head(k, l, mood);
            var m = k.ToMesh("test", out _);
            var (uv, c) = (m.uv, Palette.UV(colour));
            var v = m.vertices.Where((_, i) => (uv[i] - c).sqrMagnitude < 1e-9f).ToArray();
            Object.DestroyImmediate(m);
            return v;
        }

        [Test] public void Every_guest_type_comes_with_all_the_faces()
        {
            Make.Map();
            Assert.That(PersonMesh.Faces.Length, Is.InRange(6, 8));
            foreach (GuestType t in System.Enum.GetValues(typeof(GuestType)))
            {
                var seen = new int[PersonMesh.Faces.Length];
                for (int i = 0; i < 400; i++)
                {
                    Random.InitState(i);
                    var l = Casino.Look.For(t);
                    int f = PersonMesh.FaceOf(l);
                    Assert.AreEqual(f, PersonMesh.FaceOf(l));
                    seen[f]++;
                }
                Assert.That(seen.Min(), Is.GreaterThan(400 / seen.Length / 3), $"{t}: {string.Join(" ", seen)}");
            }
        }

        [Test] public void Staff_known_people_and_old_modes_keep_their_face()
        {
            foreach (Who w in System.Enum.GetValues(typeof(Who))) Assert.AreEqual(0, PersonMesh.FaceOf(Casino.Look.Of(w)));
            foreach (Role r in System.Enum.GetValues(typeof(Role))) Assert.AreEqual(0, PersonMesh.FaceOf(Casino.Look.For(r)), "eski modda " + r);
            Make.Map();
            foreach (Role r in System.Enum.GetValues(typeof(Role))) if (r != Role.Guest) Assert.AreEqual(0, PersonMesh.FaceOf(Casino.Look.For(r)), r.ToString());
        }

        [Test] public void The_faces_really_differ()
        {
            var jaw = new List<float>(); var nose = new List<float>(); var eyes = new List<float>(); var mouth = new List<float>(); var brows = new List<float>();
            for (int f = 0; f < PersonMesh.Faces.Length; f++)
            {
                var l = With(f);
                jaw.Add(Head(l, Pal.Skin2).Where(v => v.y > .06f && v.y < .13f).Max(v => v.x));
                nose.Add(Head(l, Pal.Skin2).Max(v => v.z));
                eyes.Add(Head(l, Pal.Eye).Where(v => v.x > 0).Average(v => v.x));
                mouth.Add(Head(l, Pal.RedDark).Max(v => v.x));
                var brow = Head(l, Pal.Hair2).Where(v => v.x > 0).ToArray();
                brows.Add(brow.OrderBy(v => v.x).Take(8).Average(v => v.y) - brow.OrderBy(v => v.x).TakeLast(8).Average(v => v.y));
            }
            void Spread(List<float> v, float least, string what) => Assert.Greater(v.Max() - v.Min(), least, $"{what}: {string.Join(" ", v)}");
            Spread(jaw, .015f, "çene");
            Spread(nose, .012f, "burun");
            Spread(eyes, .015f, "göz aralığı");
            Spread(mouth, .015f, "ağız");
            Spread(brows, .01f, "kaş eğimi");
            var keys = Enumerable.Range(0, jaw.Count).Select(i => $"{jaw[i]:0.000} {nose[i]:0.000} {eyes[i]:0.000} {mouth[i]:0.000} {brows[i]:0.000}");
            Assert.AreEqual(jaw.Count, keys.Distinct().Count(), "iki yüz aynı");
        }

        [Test] public void Every_face_holds_together([Values] MoodFace mood)
        {
            for (int f = 0; f < PersonMesh.Faces.Length; f++)
            {
                foreach (var v in Head(With(f), Pal.RedDark, mood))
                {
                    var q = v - new Vector3(0, .2f, 0);
                    Assert.That(new Vector3(q.x / .205f, q.y / .2f, q.z / .19f).magnitude, Is.InRange(.92f, 1.1f), $"yüz {f}: ağız kopuk ya da gömülü");
                }
                if (mood == MoodFace.Neutral) Assert.Greater(Head(With(f), Pal.Hair2, mood).Min(v => v.y), .226f, $"yüz {f}: kaş gözlüğe giriyor");
                foreach (var v in Head(With(f), mood)) Assert.Less(Mathf.Abs(v.x), .24f, $"yüz {f}: baş çok geniş");
            }
        }

        [Test] public void The_beard_covers_every_jaw()
        {
            for (int f = 0; f < PersonMesh.Faces.Length; f++)
            {
                var l = With(f, x => { x.beard = true; x.style = Hair.Short; return x; });
                float Wide(Pal p) => Head(l, p).Where(v => v.y > .07f && v.y < .11f && Mathf.Abs(v.z) < .08f).Max(v => v.x);
                Assert.GreaterOrEqual(Wide(l.hair), Wide(l.skin), $"yüz {f}: çene sakaldan taşıyor");
            }
        }

        // ---------- çevre ----------
        static Site Around(int tier) { var v = VenueDefs.Of(tier); var r = v.hall().room; var s = new Site(new RoomData { w = r.w, d = r.d }); SurroundingShapes.Build(v.district, s); return s; }
        static Vector3[] Points(MeshKit k) => k.ToMesh("test", out _).vertices;

        /// Kamera dönünce öne gelen iki yanda yapılar gizliyken boş zemin kalmaz.
        [Test] public void The_back_and_the_side_are_not_bare([Values(2, 3)] int tier)
        {
            var s = Around(tier);
            var props = Points(s.props).Where(p => p.y > 0).ToArray();
            const float cell = 4;
            void Filled(float x0, float x1, float z0, float z1, string where)
            {
                int empty = 0, all = 0;
                for (float x = x0; x + cell <= x1 + .1f; x += cell)
                    for (float z = z0; z + cell <= z1 + .1f; z += cell, all++)
                        if (!props.Any(p => p.x >= x && p.x < x + cell && p.z >= z && p.z < z + cell)) empty++;
                Assert.LessOrEqual(empty, all * .1f, $"{tier} {where}: {all} parçanın {empty} tanesi boş");
            }
            Filled(s.left, s.right, s.back + 4, s.back + 16, "arka");
            Filled(s.right + 4, s.right + 16, s.front, s.back, "yan");
            Filled(s.right + 5, s.right + 17, s.back + 5, s.back + 17, "köşe");
        }

        /// Otopark yapıların altındadır: yapılar görünürken araba duvardan ya da çatıdan taşmaz.
        [Test] public void The_cars_stay_inside_the_buildings_that_hide_them([Values(2, 3)] int tier)
        {
            var s = Around(tier);
            float gap = tier == 2 ? 5 : 6, deep = tier == 2 ? 4.4f : 6;
            foreach (var p in Points(s.props))
            {
                bool back = p.z > s.back + 5 && p.z < s.back + 5 + deep && p.x > s.left && p.x < s.right;
                bool side = p.x > s.right + gap && p.x < s.right + gap + deep && p.z > s.front + 6 && p.z < s.back;
                if (back || side) Assert.Less(p.y, 2.4f, $"{tier}: {p}");
            }
        }
    }
}
