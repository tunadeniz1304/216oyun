using System;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Blender'da kurulmuş piyano ve mikrofon (#690, Tools/make_stage_props.py) ve onları okuyan ModelFile.
    public class StageModelTests
    {
        [SetUp] public void Up() { Game.Close(); GameMode.OldMenu = false; }
        [TearDown] public void Down() { Game.Close(); GameMode.OldMenu = false; }

        static ItemData D(string type) => Catalog.Get(type).NewData();

        [Test] public void The_file_is_whole([Values("piano", "mic")] string name)
        {
            var m = ModelFile.Get(name);
            Assert.IsNotNull(m);
            Assert.AreEqual(m.corners.Length, m.colours.Length * 3);
            Assert.IsTrue(m.corners.All(c => c >= 0 && c < m.points.Length));
            Assert.IsTrue(m.colours.All(c => c < m.slots.Length));
            Assert.IsTrue(m.normals.All(n => Mathf.Abs(n.magnitude - 1) < .01f));
            foreach (var s in m.slots) if (s is not ("A" or "B" or "B2")) Assert.IsTrue(Enum.TryParse<Pal>(s, out _), s + " Palette'te yok");
            Assert.AreSame(m, ModelFile.Get(name), "bir kere okunur");
        }

        /// Yüzler dışa bakar: ters dönmüş üçgen oyunda görünmez.
        [Test] public void Faces_point_the_way_they_are_lit([Values("piano", "mic")] string name)
        {
            var m = ModelFile.Get(name);
            int wrong = 0;
            for (int i = 0; i < m.corners.Length; i += 3)
            {
                Vector3 a = m.points[m.corners[i]], b = m.points[m.corners[i + 1]], c = m.points[m.corners[i + 2]];
                var light = m.normals[m.corners[i]] + m.normals[m.corners[i + 1]] + m.normals[m.corners[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), light) < 0) wrong++;
            }
            Assert.Less(wrong, m.colours.Length / 200f, "ters yüz");
        }

        [Test] public void Something_else_is_not_read_as_a_model() => Assert.Throws<InvalidDataException>(() => ModelFile.Read(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));

        [Test] public void The_stage_star_items_are_detailed_and_fit()
        {
            Make.Day();
            foreach (var (type, least, most) in new[] { ("piano", 5000, 12000), ("mic", 2500, 6000) })
            {
                var b = Catalog.Build(D(type));
                Assert.That(b.mesh.triangles.Length / 3, Is.InRange(least, most), type);
                var box = b.mesh.bounds;
                Assert.AreEqual(0, box.min.y, .002f, type + " yere basar");
                Assert.LessOrEqual(box.max.y, b.height + .02f, type);
                Assert.LessOrEqual(Mathf.Max(box.max.x, -box.min.x), b.footS.x / 2 + .01f, type);
                Assert.LessOrEqual(box.max.z, b.footC.y + b.footS.y / 2 + .01f, type);
                Assert.GreaterOrEqual(box.min.z, b.footC.y - b.footS.y / 2 - .01f, type);
            }
        }

        [Test] public void The_player_still_picks_the_cloth_and_the_wood()
        {
            Make.Day();
            Vector2[] Uv(int a, int b) { var d = D("piano"); (d.colA, d.colB) = (a, b); return Catalog.Build(d).mesh.uv; }
            int Of(Vector2[] uv, Pal p) => uv.Count(u => (u - Palette.UV(p)).sqrMagnitude < 1e-8f);
            var def = Catalog.Get("piano");
            var (first, second) = (Uv(0, 3), Uv(3, 5));
            Assert.Greater(Of(first, def.a.options[0]), 50);
            Assert.Greater(Of(first, def.b.options[3]), 500);
            Assert.Greater(Of(second, def.a.options[3]), 50);
            Assert.Greater(Of(second, def.b.options[5]), 500);
            Assert.AreEqual(0, Of(second, def.b.options[3]));
        }

        [Test] public void The_players_keep_their_places()
        {
            Make.Day();
            var piano = Catalog.Build(D("piano")).seats.Single();
            Assert.AreEqual((SeatKind.Pianist, .4f), (piano.kind, piano.height));
            Assert.AreEqual(-.48f, piano.pos.z, .001f);
            Assert.AreEqual(SeatKind.Singer, Catalog.Build(D("mic")).seats.Single().kind);
        }

        [Test] public void Old_modes_keep_the_old_piano()
        {
            GameMode.OldMenu = true;
            Assert.IsFalse(GameMode.HouseEdge);
            Assert.Less(Catalog.Build(D("piano")).mesh.triangles.Length / 3, 1000);
            Assert.Less(Catalog.Build(D("mic")).mesh.triangles.Length / 3, 1000);
        }
    }
}
