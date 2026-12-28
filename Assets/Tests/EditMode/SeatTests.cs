using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// House Edge'in yeni koltuk, sandalye ve taburesi; ayrı satılan lamba, sütun ve piyano (#956).
    public class SeatTests
    {
        World oldWorld;
        [SetUp] public void Up() { oldWorld = World.I; Game.Close(); GameMode.OldMenu = false; }
        [TearDown] public void Down()
        {
            Game.Close();

            World.I = oldWorld; GameMode.OldMenu = false;
        }

        static Built Model(string type, int id = 0) { var d = Catalog.Get(type).NewData(); d.id = id; return Catalog.Build(d); }

        /// Eski kayıttaki masa ve koltuk düzeni bozulmasın: yalnız görünüş değişir.
        [Test] public void New_seats_keep_the_old_place_and_the_old_modes_keep_the_old_look([Values("armchair", "chair", "stool")] string type)
        {
            var old = Model(type);
            Game.Open(new Shop()).NewGame();
            var now = Model(type);
            CollectionAssert.AreNotEqual(old.mesh.vertices, now.mesh.vertices, "yeni model");
            Assert.AreEqual((old.footC, old.footS), (now.footC, now.footS));
            CollectionAssert.AreEqual(old.seats.Select(s => (s.pos, s.yaw, s.height, s.kind)), now.seats.Select(s => (s.pos, s.yaw, s.height, s.kind)));
            Game.Close();
            CollectionAssert.AreEqual(old.mesh.vertices, Model(type).mesh.vertices, "eski modlar kendi modelinde");
        }

        /// Oturanın bacağı mindere, sırtı arkalığa girmez; minder de altında boşluk bırakmaz.
        [Test] public void The_guest_sits_on_the_cushion_not_in_it([Values("armchair", "chair", "stool")] string type, [Values(3, 4, 5)] int id)
        {
            Game.Open(new Shop()).NewGame();
            var b = Model(type, id);
            var seat = b.seats.Single();
            var turn = Quaternion.Inverse(Quaternion.Euler(0, seat.yaw, 0)); // oturanın önü +z
            var points = new System.Collections.Generic.List<Vector3>(); // büyük yüzün köşesi uzakta kalır, içinden de nokta al
            var (v3, tri) = (b.mesh.vertices, b.mesh.triangles);
            for (int i = 0; i < tri.Length; i += 3) for (int p = 0; p <= 8; p++) for (int q = 0; q <= 8 - p; q++) points.Add((v3[tri[i]] * p + v3[tri[i + 1]] * q + v3[tri[i + 2]] * (8 - p - q)) / 8);
            var body = points.Select(v => turn * (v - new Vector3(seat.pos.x, 0, seat.pos.z))).Where(v => Mathf.Abs(v.x) < .12f).ToList();
            float top = body.Where(v => v.z is > -.08f and < .14f && v.y < seat.height + .1f).Max(v => v.y);
            Assert.That(top, Is.InRange(seat.height - .03f, seat.height + .015f), "minderin üstü");
            Assert.IsFalse(body.Any(v => v.y > seat.height + .05f && v.z > -.1f), "arkalık gövdenin içinde");
            Assert.IsTrue(body.Any(v => v.y > seat.height + .15f && v.z < -.1f), "arkalık yerinde");
        }

        [Test] public void Seats_stay_light()
        {
            Game.Open(new Shop()).NewGame();
            Assert.Less(Model("armchair").mesh.triangles.Length / 3, 3500);
            Assert.Less(Model("fanlamp").mesh.triangles.Length / 3, 3000);
        }

        [Test] public void New_pieces_are_sold_beside_the_old_ones([Values("fanlamp", "mirrorcolumn", "grandpiano")] string key)
        {
            var shop = new Shop();
            var g = Make.Day(shop, new ItemShop());
            var def = Catalog.Get(key);
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsTrue(GameMode.Locked(def), "kumarhanede açılır");
            Assert.AreEqual(3, ItemStats.Of(key).venue);
            foreach (var old in new[] { "lamp", "column", "piano" }) Assert.IsNotNull(ItemStats.Of(old), old);
            Assert.AreEqual((100, 250, 1000), (ItemStats.Of("lamp").price, ItemStats.Of("column").price, ItemStats.Of("piano").price));

            var b = Model(key);
            Assert.AreEqual(0, b.mesh.bounds.min.y, .01f, "yere basar");
            var half = b.footS / 2 + Vector2.one * .04f;
            Assert.IsTrue(b.mesh.vertices.All(v => Mathf.Abs(v.x - b.footC.x) <= half.x && Mathf.Abs(v.z - b.footC.y) <= half.y), "kapladığı yerin içinde");

            var d = def.NewData(); d.id = 7;
            g.Venue.hall.items.Add(d);
            var h = Game.Open(new Shop(), new ItemShop());
            h.Load(JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())));
            Assert.IsTrue(d.Same(h.Venue.hall.items.Single(i => i.id == 7)));
        }

        [Test] public void Old_modes_do_not_sell_the_new_pieces()
        {
            GameMode.OldMenu = true;
            foreach (var key in new[] { "fanlamp", "mirrorcolumn", "grandpiano" }) Assert.IsFalse(Catalog.All.Exists(d => d.key == key), key);
        }
    }
}
