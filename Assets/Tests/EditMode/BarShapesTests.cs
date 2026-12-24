using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// İçki rafı ve çay ocağı (#429): raf kumarhanede başka görünür ama aynı üründür, modeller eşyanın yerinden taşmaz ve ağırlaşmaz.
    public class BarShapesTests
    {
        [TearDown] public void Down() => Game.Close();

        static Built Model(string type, float len = 0) { var d = Catalog.Get(type).NewData(); if (len > 0) d.len = len; return Catalog.Build(d); }
        static void In(int tier) { Game.Close(); var g = Make.Map(); var v = VenueDefs.Of(tier).Make(); g.MoveIn(v, 0); }
        static int Triangles(Built b) => b.mesh.triangles.Length / 3;

        [Test] public void The_shelf_looks_richer_only_in_the_casino()
        {
            var plain = Model("barshelf"); In(1); Assert.AreSame(plain.mesh, Model("barshelf").mesh); In(2); Assert.AreSame(plain.mesh, Model("barshelf").mesh);
            In(3); var gold = Model("barshelf"); Assert.AreNotSame(plain.mesh, gold.mesh); Assert.AreSame(gold.mesh, Model("barshelf").mesh, "önbellekten");
            Assert.AreEqual(plain.footS, gold.footS); Assert.AreSame(Model("tea").mesh, Model("tea").mesh); In(2); Assert.AreSame(plain.mesh, Model("barshelf").mesh, "geri dönünce sade");
        }
        [Test] public void It_is_the_same_product_everywhere()
        {
            var d = Catalog.Get("barshelf").NewData(); In(2); int price = ItemStats.Price(d), appeal = ItemStats.Value(d, Mod.Appeal); In(3); Assert.AreEqual(price, ItemStats.Price(d)); Assert.AreEqual(appeal, ItemStats.Value(d, Mod.Appeal)); Assert.AreEqual(1, Catalog.All.Count(i => i.key.StartsWith("barshelf")));
        }
        [TestCase("barshelf", 1f)] [TestCase("barshelf", 2f)] [TestCase("barshelf", 5f)] [TestCase("tea", 1.2f)] [TestCase("tea", 1.6f)] [TestCase("tea", 2.4f)] [TestCase("bar", 2.8f)]
        public void Nothing_sticks_out(string type, float len)
        {
            foreach (int tier in new[] { 1, 3 })
            {
                In(tier); var b = Model(type, len); var m = b.mesh.bounds; float w = b.footS.x / 2 + .03f, d = b.footS.y / 2 + .06f;
                Assert.LessOrEqual(m.max.x - b.footC.x, w); Assert.GreaterOrEqual(m.min.x - b.footC.x, -w); Assert.LessOrEqual(m.max.z - b.footC.y, d); Assert.GreaterOrEqual(m.min.z - b.footC.y, -d); Assert.GreaterOrEqual(m.min.y, -.001f);
                foreach (var v in b.mesh.vertices) if (!float.IsFinite(v.x + v.y + v.z)) Assert.Fail("bozuk nokta");
            }
        }
        [Test] public void The_models_stay_light() { In(3); Assert.Less(Triangles(Model("barshelf", 2.4f)), 13000); Assert.Less(Triangles(Model("tea")), 13000); }
        [Test] public void The_new_colour_is_in_the_texture()
        {
            var t = Resources.Load<Texture2D>("Tex/Palette"); var uv = Palette.UV(Pal.Copper); var want = Palette.Get(Pal.Copper);
            var file = new Texture2D(2, 2); file.LoadImage(System.IO.File.ReadAllBytes(Application.dataPath + "/Resources/Tex/Palette.png")); var c = file.GetPixel((int)(uv.x * file.width), (int)(uv.y * file.height)); Object.DestroyImmediate(file);
            Assert.IsNotNull(t); Assert.AreEqual(want.r, c.r, .01f, "Casino > Kurulumu Yenile çalıştırılmamış"); Assert.AreEqual(want.g, c.g, .01f); Assert.AreEqual(want.b, c.b, .01f);
        }
    }
}
