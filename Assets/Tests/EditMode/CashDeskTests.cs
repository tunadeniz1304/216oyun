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
    /// Kasa bankosunun gişeleri ve tabelası, yan yana duran karışık slot sıraları (#647).
    public class CashDeskTests
    {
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
            LogAssert.ignoreFailingMessages = false;
            Game.Close();
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        void Open(int tier)
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(tier));
            g.Set(Stat.Cash, 90000, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); }; // GameRunner.HallChanged
        }

        // ---------- gişeler ----------
        static ItemData Desk(float len) { var d = Catalog.Get("cashier").NewData(); d.len = len; return d; }
        static List<float> At(Built b, SeatKind kind) => b.seats.Where(s => s.kind == kind).Select(s => s.pos.x).ToList();

        [Test] public void Every_window_has_a_cashier_across_the_counter([Values(1.6f, 2.4f, 3.2f, 4.4f, 7f)] float len)
        {
            Game.Open();
            var b = Catalog.Build(Desk(len));
            Assert.IsNotEmpty(At(b, SeatKind.Stand));
            CollectionAssert.AreEqual(At(b, SeatKind.Stand), At(b, SeatKind.Cashier));
        }

        [Test] public void Old_modes_pay_the_same_cashiers_as_before()
        {
            foreach (var (len, cashiers, windows) in new[] { (1.6f, 1, 1), (3.2f, 1, 2), (3.6f, 2, 3) })
            {
                Game.Close();
                var b = Catalog.Build(Desk(len));
                Assert.AreEqual((cashiers, windows), (At(b, SeatKind.Cashier).Count, At(b, SeatKind.Stand).Count), len.ToString());
                Game.Open();
                Assert.AreEqual(windows, At(Catalog.Build(Desk(len)), SeatKind.Cashier).Count, "aynı oturumda moddan moda geçince karışmaz");
            }
        }

        [Test] public void At_night_someone_stands_at_every_window()
        {
            Open(3);
            CasinoVenue.Furnish(g);
            crowd.Clear(); // oyun bu salonla açılmış gibi
            for (int i = 0; i < 3; i++)
            {
                typeof(Crowd).GetField("spawnIn", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(crowd, 0f);
                typeof(Crowd).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(crowd, null);
            }
            var posts = world.items.Values.Single(i => i.data.type == "cashier").seats.Where(s => s.spec.kind == SeatKind.Cashier).ToList();
            Assert.AreEqual(2, posts.Count);
            foreach (var s in posts) { Assert.IsTrue(s.user && s.user.Using, "gişe boş"); Assert.AreEqual(Role.Cashier, s.user.role); }
        }

        // ---------- tabela ----------
        [Test] public void The_sign_reads_the_right_way_from_both_sides()
        {
            var m = Catalog.Build(Desk(3.2f)).mesh;
            var r = PrintAtlas.Get("cashier");
            var (v, uv, n) = (m.vertices, m.uv, m.normals);
            foreach (var face in new[] { Vector3.back, Vector3.forward })
            {
                int At(float u, float w) => Enumerable.Range(0, v.Length).Where(i => (uv[i] - new Vector2(u, w)).sqrMagnitude < 1e-9f && Vector3.Dot(n[i], face) > .9f).DefaultIfEmpty(-1).First();
                int left = At(r.xMin, r.yMin), right = At(r.xMax, r.yMin), top = At(r.xMin, r.yMax);
                Assert.IsTrue(left >= 0 && right >= 0 && top >= 0, $"{face} yüzünde yazı yok");
                Assert.Greater(Vector3.Dot(v[right] - v[left], Vector3.Cross(Vector3.up, -face)), .5f, $"{face}: yazı ters");
                Assert.Greater(v[top].y, v[left].y, $"{face}: yazı baş aşağı");
            }
        }

        // ---------- slot sıraları ----------
        static ItemData Row(int id, int len = 7, int game = 4) { var d = Catalog.Get("slot").NewData(); (d.id, d.len, d.variant) = (id, len, game); return d; }
        /// Makineler soldan sağa: gövde (kuleli, kemerli, düğmeli) ve oyun. Modelin kendisinden okunur.
        static string[] Machines(ItemData d)
        {
            var b = Catalog.Build(d);
            var (v, uv) = (b.mesh.vertices, b.mesh.uv);
            return b.seats.Select(s =>
            {
                float x = s.pos.x;
                bool lever = v.Any(p => p.x - x is > .35f and < .42f && p.y is > 1.05f and < 1.25f);
                float top = v.Where(p => Mathf.Abs(p.x - x) < .3f).Max(p => p.y);
                int game = Enumerable.Range(0, 4).Single(k => { var r = PrintAtlas.Get("marquee" + k); return Enumerable.Range(0, v.Length).Any(i => Mathf.Abs(v[i].x - x) < .3f && Inside(r, uv[i])); });
                return (!lever ? "P" : top > 1.6f ? "T" : "A") + game;
            }).ToArray();
        }
        static bool Inside(Rect r, Vector2 p) => p.x > r.xMin - 1e-5f && p.x < r.xMax + 1e-5f && p.y > r.yMin - 1e-5f && p.y < r.yMax + 1e-5f;

        [Test] public void The_next_row_goes_on_where_the_last_one_ended()
        {
            Game.Open();
            var one = Machines(Row(0, 7));
            CollectionAssert.AreEqual(new[] { "T0", "A1", "P2", "T3", "A0", "P1", "T2" }, one);
            CollectionAssert.AreEqual(one, Machines(Row(1)), "salonun ilk sırası dükkândaki resmi gibi");
            CollectionAssert.AreEqual(new[] { "A3", "P0", "T1", "A2", "P3", "T0", "A1" }, Machines(Row(2)));
        }

        /// Dükkânın üçlü sırası da: art arda alınan iki sıranın hiçbir makinesi eşiyle aynı sırada değil, değdikleri iki makine de farklı.
        [Test] public void Rows_bought_one_after_another_are_not_twins([Values(3, 4, 7)] int len)
        {
            Game.Open();
            for (int id = 1; id < 26; id++)
            {
                var (a, b) = (Machines(Row(id, len)), Machines(Row(id + 1, len)));
                for (int i = 0; i < len; i++) Assert.AreNotEqual(a[i], b[i], $"{id}. ve {id + 1}. sıra, {i}. makine");
                Assert.AreNotEqual(a[^1], b[0], $"{id}");
                Assert.AreNotEqual(b[^1], a[0], $"{id}");
            }
        }

        [Test] public void A_chosen_game_and_old_modes_stay_the_same()
        {
            var old = Machines(Row(0));
            for (int id = 1; id < 13; id++) CollectionAssert.AreEqual(old, Machines(Row(id)), "eski mod");
            Game.Open();
            for (int game = 0; game < 4; game++) CollectionAssert.AreEqual(Machines(Row(0, 7, game)), Machines(Row(5, 7, game)));
        }

        [Test] public void Side_by_side_rows_differ_in_the_ready_halls_and_stay_after_loading([Values(2, 3)] int tier)
        {
            Open(tier);
            Assert.AreEqual(0, tier == 2 ? ClubVenue.Furnish(g) : CasinoVenue.Furnish(g));
            var rows = world.items.Values.Where(i => i.data.type == "slot").OrderBy(i => i.data.id).ToList();
            var looks = rows.Select(r => Machines(r.data)).ToList();
            foreach (var (a, b) in tier == 2 ? new[] { (0, 1) } : new[] { (0, 1), (2, 3) }) // arka duvarın iki sırası; kumarhanede odaların önündeki iki sıra da
            {
                Assert.AreEqual(looks[a].Length, looks[b].Length);
                for (int i = 0; i < looks[a].Length; i++) Assert.AreNotEqual(looks[a][i], looks[b][i]);
            }
            for (int i = 0; i < rows.Count; i++) CollectionAssert.AreEqual(looks[i].Select(x => x[1] - '0'), rows[i].Screens.Select(s => s.look), "canlı ekranın çerçevesi makinenin oyununda");

            var ids = rows.Select(r => r.data.id).ToList();
            world.Apply(JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(world.data)), false);
            CollectionAssert.AreEqual(looks.SelectMany(x => x), ids.SelectMany(id => Machines(world.items[id].data)), "kayıttan sonra aynı");
        }
    }
}
