using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Limanın arka ve yan parseli, kasketin altında kalan saç, elde taşınan cam bardak (#648).
    public class HarborCapGlassTests
    {
        static Vector3[] Points(MeshKit k) => k.Empty ? new Vector3[0] : k.ToMesh("test", out _).vertices;
        static Site Around(District d, float w, float depth) { var s = new Site(new RoomData { w = w, d = depth }); SurroundingShapes.Build(d, s); return s; }

        // ---------- liman ----------
        /// Her 3 metrede bir eşya ya da yapı olmalı ki boş beton kalmasın.
        [Test] public void No_part_of_the_back_and_side_lots_is_bare([Values(0, 3, 9)] int more)
        {
            var r = VenueDefs.Of(1).hall().room; var s = Around(District.Harbor, r.w + more, r.d + more);
            var props = s.tall.Append(s.props).SelectMany(Points).Where(p => p.y > .02f).Select(p => new Vector2(p.x, p.z)).ToArray();
            for (float x = s.left; x <= s.right + 14; x++)
                for (float z = s.front; z <= s.back + 13; z++)
                {
                    if (x < s.right && z < s.back) continue; // bina
                    var at = new Vector2(x, z);
                    if (!props.Any(p => (p - at).sqrMagnitude < 9)) Assert.Fail($"boş beton: {at}");
                }
        }

        [Test] public void The_harbour_is_not_heavier_than_the_other_places()
        {
            int Weight(VenueDef v) { var r = v.hall().room; var s = Around(v.district, r.w, r.d); return s.tall.Append(s.props).Append(s.ground).Append(s.town).Sum(k => Points(k).Length); }
            var all = VenueDefs.All.Select(Weight).ToArray();
            Debug.Log("ÇEVRE nokta: " + string.Join(", ", all));
            Assert.Less(all[0], Mathf.Min(all[1], all[2]));
        }

        // ---------- kasket ----------
        [Test] public void Hair_never_shows_through_a_flat_cap([Values] Hair style, [Values(Build.Thin, Build.Wide)] Build build)
        {
            var l = Look.For(GuestType.Local);
            (l.style, l.hair, l.build, l.top, l.beard, l.mustache, l.glasses) = (style, Pal.Hair5, build, Pal.Gray, false, false, false);
            var kit = new MeshKit(); PersonMesh.Head(kit, l);
            var mesh = kit.ToMesh("test", out _); var g = new GameObject("Head");
            try
            {
                var c = g.AddComponent<MeshCollider>(); c.sharedMesh = mesh;
                var tri = mesh.triangles; var uv = mesh.uv; var hair = Palette.UV(Pal.Hair5); var skin = Palette.UV(l.skin);
                var centre = new Vector3(0, .34f, 0); // kubbenin içi; ışınlar biraz kayık, tam dikişten geçen ışın iki yüzün arasından sızar
                foreach (float pitch in new[] { 90f, 70, 50, 35 })
                    for (int yaw = 0; yaw < 360; yaw += 30)
                    {
                        var turn = Quaternion.Euler(pitch, yaw, 0);
                        for (float x = -.2f; x <= .2f; x += .02f)
                            for (float y = -.2f; y <= .2f; y += .02f)
                            {
                                if (!c.Raycast(new Ray(centre + turn * new Vector3(x + .0037f, y + .0023f, -2), turn * Vector3.forward), out var hit, 4) || hit.point.y < .335f) continue;
                                var seen = uv[tri[hit.triangleIndex * 3]];
                                if ((seen - hair).sqrMagnitude < 1e-9f || (seen - skin).sqrMagnitude < 1e-9f) Assert.Fail($"{style}: kasketin üstünde saç ya da ten, {hit.point}");
                            }
                    }
            }
            finally { Object.DestroyImmediate(g); Object.DestroyImmediate(mesh); }
        }

        // ---------- bardak ----------
        World oldWorld; GameObject world;
        [SetUp] public void Up() { Game.Close(); GameMode.OldMenu = false; oldWorld = World.I; world = new GameObject("TestWorld"); World.I = world.AddComponent<World>(); }
        [TearDown] public void Down() { Game.Close(); Object.DestroyImmediate(world); World.I = oldWorld; }

        PersonBody Body(Role role)
        {
            var g = Make.Day(new Staff()); World.I.data = g.Venue.hall;
            var b = new GameObject(role.ToString()).AddComponent<PersonBody>(); b.transform.SetParent(world.transform); b.Init(Look.For(role)); b.PoseAt(0);
            return b;
        }
        static List<MeshRenderer> Glasses(PersonBody b) => b.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Glass").ToList();

        static void IsClear(MeshRenderer r, Pal drink)
        {
            CollectionAssert.AreEqual(new[] { Mats.Of(Sub.Palette), Mats.Of(Sub.Glass) }, r.sharedMaterials, "ortak içki ve cam malzemesi, kopya değil");
            var m = r.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; var uv = m.uv;
            var liquid = Enumerable.Range(0, v.Length).Where(i => (uv[i] - Palette.UV(Palette.Bottle(drink))).sqrMagnitude < 1e-9f).Select(i => v[i]).ToList();
            var glass = m.GetTriangles(1).Select(i => v[i]).ToList();
            Assert.Greater(liquid.Count, 0, "içki yok"); Assert.Greater(glass.Count, 0, "cam yok");
            Assert.Greater(glass.Max(p => p.y), liquid.Max(p => p.y) + .01f, "bardak ağzına kadar dolu");
            Assert.Greater(glass.Max(p => p.x), liquid.Max(p => p.x), "içki camın dışında");
            Assert.That(m.bounds.size.y, Is.InRange(.065f, .075f), "eldeki yeri boyuna göre ayarlı");
        }

        [Test] public void Every_carried_drink_is_clear_glass_with_liquid_inside()
        {
            Pal[] drinks = { Pal.Orange, Pal.Red, Pal.Yellow };
            var tray = Glasses(Body(Role.Waiter));
            Assert.AreEqual(PersonBody.FullTray, tray.Count);
            for (int i = 0; i < tray.Count; i++) IsClear(tray[i], drinks[i]);
            PersonBody a = Body(Role.Guest), b = Body(Role.Guest);
            foreach (var p in new[] { a, b }) { p.GiveGlass(5, 1); p.PoseAt(0); IsClear(Glasses(p).Single(), Pal.Red); }
            Assert.AreSame(Glasses(a)[0].GetComponent<MeshFilter>().sharedMesh, Glasses(b)[0].GetComponent<MeshFilter>().sharedMesh, "herkes aynı modeli paylaşır");
        }
    }
}
