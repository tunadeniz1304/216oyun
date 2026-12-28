using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Slot sırasındaki üç gövde (#508, yeni model #998): T tepe lambalı, A alçak ve ampullü, P kolsuz.
    public class SlotBodyTests
    {
        World oldWorld, world;
        [SetUp] public void Up() { Game.Close(); GameMode.OldMenu = false; oldWorld = World.I; world = World.I = new GameObject("TestWorld").AddComponent<World>(); world.data.room.w = 14; world.data.room.d = 11; world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform); }
        [TearDown] public void Down() { Object.DestroyImmediate(world.gameObject); World.I = oldWorld; Game.Close(); }

        static ItemData Row(int machines, int game = 4) { var d = Catalog.Get("slot").NewData(); d.len = machines; d.variant = game; return d; }
        /// Sıradaki gövdeler, soldan sağa. Modelin kendisinden okunur: kol var mı, tepesi ne kadar yüksek?
        static string Bodies(ItemData d)
        {
            var b = Catalog.Build(d); var v = b.mesh.vertices; string all = "";
            foreach (var s in b.seats)
            {
                float x = s.pos.x; bool lever = v.Any(p => p.x - x is > .35f and < .42f && p.y is > 1.05f and < 1.25f); float top = v.Where(p => Mathf.Abs(p.x - x) < .3f).Max(p => p.y);
                all += !lever ? 'P' : top > 1.6f ? 'T' : top < 1.5f ? 'A' : '?';
            }
            return all;
        }

        [Test] public void Seven_machines_in_a_row_show_three_bodies()
        {
            Game.Open(); Assert.AreEqual("TAPTAPT", Bodies(Row(7)));
            for (int n = 1; n <= 8; n++) Assert.AreEqual("TAPTAPTA"[..n], Bodies(Row(n)), "sıra uzayınca eskiler değişmez");
        }
        /// Dükkânın sırası üç makine: yan yana konan sıralarda da aynı gövde yan yana gelmez.
        [Test] public void The_shop_row_has_one_of_each_in_every_game()
        {
            Game.Open(); Assert.AreEqual(3, Catalog.Get("slot").NewData().len); for (int g = 0; g < 5; g++) Assert.AreEqual("TAP", Bodies(Row(3, g)));
        }
        [Test] public void Colour_place_and_turning_do_not_change_the_body()
        {
            Game.Open(); var d = Row(4, 1); string was = Bodies(d);
            for (int c = 0; c < Catalog.Get("slot").a.options.Length; c++) { var e = d.Clone(); e.id = c; e.colA = c; e.x = c; e.rot = 90 * c; Assert.AreEqual(was, Bodies(e)); }
        }
        [Test] public void The_row_is_the_same_after_saving()
        {
            Game.Open(); var d = Row(7); Assert.IsTrue(ItemShop.FindSpot(world, d)); var p = world.Add(d); var kept = p.data.Clone(); int id = kept.id; string was = Bodies(p.data); var at = p.seats.Select(s => s.Pos).ToList();
            var saved = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(world.data)); if (saved.items.Count == 0) saved.items.Add(p.data.Clone());
            world.Apply(saved, false); var q = world.items[id]; Assert.IsTrue(kept.Same(q.data)); Assert.AreEqual(was, Bodies(q.data)); for (int i = 0; i < 7; i++) Assert.Less(Vector3.Distance(at[i], q.seats[i].Pos), .001f);
        }

        /// Dış ölçü, tabure, ekran ve ışık eskisi gibi: eski kayıttaki slot yerinden oynamaz, sığdığı yere sığar.
        [Test] public void Size_seats_and_screens_stay_where_they_were()
        {
            foreach (int game in Enumerable.Range(0, 5)) foreach (int n in new[] { 1, 2, 3, 7, 8 })
            {
                Game.Close(); var old = Catalog.Build(Row(n, game)); Game.Open(); var now = Catalog.Build(Row(n, game)); string at = $"oyun {game}, {n} makine";
                Assert.AreEqual((old.footC, old.footS, old.height), (now.footC, now.footS, now.height), at);
                CollectionAssert.AreEqual(old.seats, now.seats, at); CollectionAssert.AreEqual(old.lights, now.lights, at);
                CollectionAssert.AreEqual(old.partMeshes.Select(p => (p.kind, p.pos)), now.partMeshes.Select(p => (p.kind, p.pos)), at);
                Bounds a = old.mesh.bounds, b = now.mesh.bounds; a.Expand(.002f); Assert.IsTrue(a.Contains(b.min) && a.Contains(b.max), $"{at}: {a.min} {a.max} dışına taştı {b.min} {b.max}");
            }
        }
        [Test] public void Nothing_covers_the_reels()
        {
            Game.Open(); var f = ScreenArt.Frame("slot"); var b = Catalog.Build(Row(3)); var v = b.mesh.vertices;
            foreach (var s in b.seats) foreach (var p in v)
            {
                var q = Quaternion.Inverse(f.Rot) * (p - new Vector3(s.pos.x, 0, .25f) - f.at); if (Mathf.Abs(q.x) < f.w / 2 - .01f && Mathf.Abs(q.y) < f.h / 2 - .01f && q.z is < 0 and > -.12f) Assert.Fail($"ekranın önünde parça var: {q}");
            }
        }
        /// Dolu slot salonu yavaşlamasın: aynı malzemeler, en çok eskisi kadar köşe.
        [Test] public void The_new_bodies_cost_no_more_than_the_old_one()
        {
            var old = Catalog.Build(Row(8)); Game.Open(); var now = Catalog.Build(Row(8)); TestContext.Out.WriteLine($"köşe: eski {old.mesh.vertexCount}, yeni {now.mesh.vertexCount}");
            CollectionAssert.AreEquivalent(old.subs, now.subs); Assert.LessOrEqual(now.mesh.vertexCount, old.mesh.vertexCount * 1.05f); foreach (var n in now.mesh.normals) if (n.sqrMagnitude is < .9f or > 1.1f) Assert.Fail("bozuk normal");
        }
        [Test] public void Old_modes_keep_the_single_body()
        {
            Assert.IsFalse(GameMode.HouseEdge); for (int g = 0; g < 5; g++) Assert.AreEqual("TTTTTTT", Bodies(Row(7, g)));
            Game.Open(); Assert.AreEqual("TAPTAPT", Bodies(Row(7)), "aynı oturumda moddan moda geçince model karışmaz"); Game.Close(); Assert.AreEqual("TTTTTTT", Bodies(Row(7)));
        }
    }
}
