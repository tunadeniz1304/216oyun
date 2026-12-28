using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Issue #953: 1. mekânın yıpranmış duvarı. Beş hasar (çatlak, tuğla, nem, soyulan boya, çöken döşeme)
    /// resimdeki gibi kurulur; renkler duvara uyar; tadilatları temizler; eski modlar bozulmaz.
    public class WornWallTests
    {
        World previousWorld;

        [SetUp] public void Up() { Game.Close(); previousWorld = World.I; World.I = null; Make.Day(); }
        [TearDown] public void Down() { Game.Close(); World.I = previousWorld; }

        static readonly Pal[] Pals = ((Pal[])Enum.GetValues(typeof(Pal))).Where(p => p != Pal.Count).ToArray();
        static readonly (Pal p, Vector2 uv)[] PalUv = Pals.Select(p => (p, Palette.UV(p))).ToArray();

        internal static Dictionary<Pal, int> PaletteTriangles(Mesh mesh)
        {
            var counts = new Dictionary<Pal, int>();
            var uv = mesh.uv; if (uv == null || uv.Length == 0) return counts;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var tris = mesh.GetTriangles(sub);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    var u = uv[tris[i]];
                    foreach (var (p, at) in PalUv)
                        if ((u - at).sqrMagnitude < 1e-8f) { counts[p] = counts.TryGetValue(p, out int n) ? n + 1 : 1; break; }
                }
            }
            return counts;
        }

        internal static int Triangles(Mesh mesh)
        {
            int n = 0; for (int sub = 0; sub < mesh.subMeshCount; sub++) n += mesh.GetTriangles(sub).Length / 3;
            return n;
        }

        static (Mesh mesh, int[] subs) BuildWall(Pal paint, HallState state, int seed = 1, float x0 = -4f, float x1 = 4f)
        {
            var k = new MeshKit();
            WornParts.BackRoomWall(k, seed, x0, x1, paint, Pal.WoodMid, true, true, state);
            var m = k.ToMesh("wornwall", out var subs);
            return (m, subs);
        }

        // ---------- beş hasar ----------
        [Test] public void The_worn_back_room_has_cracks_brick_damp_peeling_and_broken_floor()
        {
            var old = new HallState();
            var (wall, _) = BuildWall(Pal.WallGreen, old);
            var colors = PaletteTriangles(wall);
            Assert.Greater(colors.GetValueOrDefault(Pal.Brick), 120, "sıvanın altından görünen tuğla yok");
            Assert.Greater(colors.GetValueOrDefault(Pal.BrickDark), 40, "harç ve koyu tuğla yok");
            Assert.Greater(colors.GetValueOrDefault(Pal.SlabBrown), 10, "koyu sıva/çatlak tonu yok");
            var tones = Shapes.WallTones(Pal.WallGreen);
            Assert.Greater(colors.GetValueOrDefault(tones.light), 20, "soyulan boyanın açık kenarı yok");
            Assert.Greater(colors.GetValueOrDefault(tones.dark), 10, "soyulan boyanın koyu kenarı yok");
            int oldTri = Triangles(wall);
            Assert.Greater(oldTri, 4000, "harap duvar bugünkü gibi yalın kalmış");
            Object.DestroyImmediate(wall);

            var (clean, _) = BuildWall(Pal.WallGreen, new HallState { walls = true, paint = true });
            var cc = PaletteTriangles(clean);
            Assert.AreEqual(0, cc.GetValueOrDefault(Pal.Brick), "onarılan duvarda tuğla kaldı");
            Assert.AreEqual(0, cc.GetValueOrDefault(Pal.SlabBrown), "onarılan duvarda hasar tonu kaldı");
            Assert.Less(Triangles(clean), oldTri, "onarılan duvar eskisi kadar dolu");
            Object.DestroyImmediate(clean);

            var root = new GameObject("FloorTest");
            var hall = new Rect(-4.5f, -4f, 9f, 8f);
            WornParts.Floor(root.transform, hall, true);
            var worn = root.transform.Find("WornFloor");
            Assert.IsNotNull(worn, "çöken döşeme yok");
            int floorTris = 0; bool dark = false, wood = false, debris = false;
            foreach (var f in worn.GetComponentsInChildren<MeshFilter>())
            {
                var m = f.sharedMesh; floorTris += Triangles(m);
                Assert.Less(m.bounds.max.y, .0085f, "zemin hasarı halının altına sığmıyor: " + f.name);
                Assert.GreaterOrEqual(m.bounds.min.y, 0f);
                var fc = PaletteTriangles(m);
                if (fc.ContainsKey(Pal.WoodBlack) || fc.ContainsKey(Pal.Black)) dark = true;
                if (fc.ContainsKey(Pal.WoodMid) || fc.ContainsKey(Pal.WoodLight)) wood = true;
                if (fc.ContainsKey(Pal.Plaster) || fc.ContainsKey(Pal.Brick)) debris = true;
            }
            Assert.Greater(floorTris, 1500, "çöken döşeme yeterince ayrıntılı değil");
            Assert.IsTrue(dark && wood && debris, $"döşemede oyuk {dark}, kırık tahta {wood}, moloz {debris}");
            Object.DestroyImmediate(root);
        }

        [Test] public void Cracks_taper_from_thick_to_thin_and_branch()
        {
            var k = new MeshKit();
            Shapes.WallCrack(k, new System.Random(5), 0f, 2.8f, .2f, -4f, 4f, Pal.Plaster, -.0082f, -.0090f, 1f);
            var m = k.ToMesh("crack", out _);
            Assert.GreaterOrEqual(m.bounds.min.z, -Shapes.WallRelief - 1e-4f, "çatlak süslerin önüne taşıyor");
            float minY = m.vertices.Min(v => v.y);
            Assert.IsTrue(m.vertices.Any(v => v.y > 2.5f) && minY < 1.5f, $"çatlak aşağı inmiyor: en alt {minY:F2}");
            // Çekirdek şerit (en önde, koyu): üstteki parçalar alttakilerden kalın olmalı.
            var core = new List<int>();
            for (int sub = 0; sub < m.subMeshCount; sub++) core.AddRange(m.GetTriangles(sub));
            float topArea = 0, lowArea = 0; int top = 0, low = 0;
            for (int i = 0; i < core.Count; i += 3)
            {
                var a = m.vertices[core[i]]; var b = m.vertices[core[i + 1]]; var c = m.vertices[core[i + 2]];
                if (a.z < -.0087f && b.z < -.0087f && c.z < -.0087f)
                {
                    float area = Vector3.Cross(b - a, c - a).magnitude * .5f, y = (a.y + b.y + c.y) / 3f;
                    if (y > 2.35f) { topArea += area; top++; }
                    if (y < 1.65f) { lowArea += area; low++; }
                }
            }
            Assert.Greater(top, 4, "çatlak üstte yok");
            Assert.Greater(low, 2, "çatlak ince ucu yok");
            Assert.Greater(topArea / top, lowArea / low * 1.35f, "çatlak kalından inceye gitmiyor");
            Assert.Greater(core.Count, 90, "çatlak dallanmıyor");
            Object.DestroyImmediate(m);
        }

        // ---------- renk duvara uyar ----------
        [Test] public void Damage_colors_follow_the_wall_paint()
        {
            Assert.AreEqual(Pal.Red, Shapes.WallTones(Pal.WallRed).light);
            Assert.AreEqual(Pal.CarBlue, Shapes.WallTones(Pal.WallNavy).light);
            var (red, _) = BuildWall(Pal.WallRed, new HallState());
            var (navy, _) = BuildWall(Pal.WallNavy, new HallState());
            var rc = PaletteTriangles(red); var nc = PaletteTriangles(navy);
            Assert.Greater(rc.GetValueOrDefault(Pal.Red), 10, "kırmızı duvarda kırmızı soyulma yok");
            Assert.Greater(rc.GetValueOrDefault(Pal.RedDark), 5, "kırmızı duvarda koyu kırmızı yok");
            Assert.AreEqual(0, rc.GetValueOrDefault(Pal.CarBlue), "kırmızı duvarda lacivert ton var");
            Assert.Greater(nc.GetValueOrDefault(Pal.CarBlue), 10, "lacivert duvarda lacivert soyulma yok");
            Assert.Greater(nc.GetValueOrDefault(Pal.Navy), 5, "lacivert duvarda koyu lacivert yok");
            Assert.AreEqual(0, nc.GetValueOrDefault(Pal.Red), "lacivert duvarda kırmızı ton var");
            Object.DestroyImmediate(red); Object.DestroyImmediate(navy);
        }

        [Test] public void Hanging_items_sit_in_front_of_the_relief()
        {
            Assert.LessOrEqual(Shapes.WallRelief, .018f, "kabartma asılı süslerin içine girer");
            float relief = -Shapes.WallRelief - .002f;
            foreach (var key in new[] { "sconce", "painting", "poster", "mirror", "clock", "neon", "suits", "tv", "drape", "pilaster", "led" })
            {
                var b = Catalog.Build(Catalog.Get(key).NewData());
                Assert.IsTrue(b.mesh.vertexCount > 0, key);
                Assert.LessOrEqual(b.mesh.bounds.min.z, relief, $"{key} hasarın önünde kalmıyor");
            }
            // Afişin baskısı da hasarın önünde olmalı, yalnız çivileri değil.
            var poster = Catalog.Build(Catalog.Get("poster").NewData());
            int pi = Array.IndexOf(poster.subs, (int)Sub.Print); Assert.GreaterOrEqual(pi, 0);
            var pt = poster.mesh.GetTriangles(pi); Assert.IsNotEmpty(pt);
            Assert.LessOrEqual(pt.Max(i => poster.mesh.vertices[i].z), relief, "afişin baskısı hasarın arkasında kalıyor");
        }

        [Test] public void Every_damage_primitive_stays_shallow_and_inside_the_wall_run()
        {
            void Check(string name, Action<MeshKit, System.Random> draw) { var k = new MeshKit(); draw(k, new System.Random(3)); var m = k.ToMesh(name, out _); Assert.Greater(m.triangles.Length, 0, name); Assert.GreaterOrEqual(m.bounds.min.z, -Shapes.WallRelief - 1e-4f, name); Assert.LessOrEqual(m.bounds.min.z, -.005f, name); Assert.Greater(m.bounds.min.x, -.05f, name + " sol"); Assert.Less(m.bounds.max.x, 8.05f, name + " sağ"); Assert.Less(m.bounds.max.y, 3.01f, name + " üst"); Object.DestroyImmediate(m); }
            Check("crack", (k, d) => Shapes.WallCrack(k, d, 4, 2.85f, 1.2f, 0, 8, Pal.WallRed, -.013f, -.014f, 1f));
            Check("brick", (k, d) => Shapes.WallBrick(k, d, 4, 2.1f, .42f, .27f, .05f, 7.95f, 1.2f, 2.8f, Pal.WallRed, -.0062f, -Shapes.WallRelief));
            Check("peel", (k, d) => Shapes.WallPeeling(k, d, 4, .65f, .46f, .3f, .05f, 7.95f, .12f, 1.05f, Pal.WallRed, -.0133f, -.0162f));
            Check("damp", (k, d) => Shapes.WallDamp(k, d, 4, 2.1f, .34f, .42f, .05f, 7.95f, 1.2f, 2.8f, Pal.Plaster, -.0062f, -.0082f));
        }

        // ---------- tadilat temizler ----------
        [Test] public void Renovations_clean_the_damage_they_own()
        {
            var oldState = new HallState();
            var (oldWall, _) = BuildWall(Pal.WallGreen, oldState); int oldTris = Triangles(oldWall);
            var oldColors = PaletteTriangles(oldWall);

            var (paintedOnly, _) = BuildWall(Pal.WallGreen, new HallState { paint = true }); int paintTris = Triangles(paintedOnly);
            var pc = PaletteTriangles(paintedOnly);
            Assert.Greater(pc.GetValueOrDefault(Pal.Brick), 100, "boya tuğlaları kapatmamalı");
            Assert.Less(paintTris, oldTris - 500, "boya nemi ve soyulmayı temizlemedi");
            Assert.Greater(pc.GetValueOrDefault(Pal.WallGreen), oldColors.GetValueOrDefault(Pal.WallGreen), "boya üst duvarı boyamadı");

            var (wallsOnly, _) = BuildWall(Pal.WallGreen, new HallState { walls = true }); int wallTris = Triangles(wallsOnly);
            var wc = PaletteTriangles(wallsOnly);
            Assert.AreEqual(0, wc.GetValueOrDefault(Pal.Brick), "duvar tadilatı tuğlaları kapatmadı");
            Assert.Less(wallTris, oldTris - 1000, "duvar tadilatı çatlakları ve tuğlaları temizlemedi");

            var (clean, _) = BuildWall(Pal.WallGreen, new HallState { walls = true, paint = true }); int cleanTris = Triangles(clean);
            var cc = PaletteTriangles(clean);
            Assert.AreEqual(0, cc.GetValueOrDefault(Pal.Brick));
            Assert.AreEqual(0, cc.GetValueOrDefault(Pal.SlabBrown), "boya nemi temizlemedi");
            Assert.Less(cleanTris, wallTris - 100, "boya duvardaki nemi temizlemedi");
            Assert.Less(cleanTris, paintTris - 1000, "duvar tadilatı boyanın altındaki izleri temizlemedi");
            Object.DestroyImmediate(oldWall); Object.DestroyImmediate(paintedOnly); Object.DestroyImmediate(wallsOnly); Object.DestroyImmediate(clean);
        }
    }

    /// Kulübün deposu ve kumarhanenin bodrumu (#961): her mekânın kendi hasarı var, her tadilat kendi izini kaldırır.
    public class WornVenueTests
    {
        [SetUp] public void Up() => Game.Close();

        static Dictionary<Pal, int> Wall(bool club, bool walls, bool paint, bool fresh = false)
        {
            var k = new MeshKit(); var s = new HallState { walls = walls, paint = paint, fresh = fresh };
            if (club) ClubShell.Run(k, 0, -6, 6, true, Pal.WallViolet, Pal.Purple, true, true, s); else CasinoShell.Run(k, 0, -6, 6, true, Pal.WallNavy, Pal.WoodRed, true, true, s);
            var m = k.ToMesh("worn", out _); var c = WornWallTests.PaletteTriangles(m);
            foreach (var v in m.vertices) if (!float.IsFinite(v.x + v.y + v.z)) Assert.Fail("bozuk nokta");
            Assert.Less(m.triangles.Length / 3, 16000, "duvar ağırlaştı");
            Object.DestroyImmediate(m); return c;
        }
        static int Of(Dictionary<Pal, int> c, Pal p) => c.GetValueOrDefault(p);

        [Test] public void The_club_is_an_old_warehouse_and_the_casino_an_old_hotel()
        {
            var (club, casino) = (Wall(true, false, false), Wall(false, false, false));
            Assert.Greater(Of(club, Pal.Brick), 300, "depoda çıplak tuğla");
            Assert.Greater(Of(club, Pal.LeatherDark), 100, "paslı kiriş");
            Assert.Greater(Of(club, Pal.Teal) + Of(club, Pal.Orange), 10, "yırtık afiş");
            Assert.Greater(Of(casino, Pal.GoldDark), 200, "yaldızlı duvar kâğıdı");
            Assert.Greater(Of(casino, Pal.BottleGreen), 20, "fayans");
            Assert.AreEqual(0, Of(club, Pal.BottleGreen) + Of(club, Pal.WallRed), "kulüpte otelin izi");
            Assert.AreEqual(0, Of(casino, Pal.Teal) + Of(casino, Pal.Gray), "kumarhanede deponun izi");
        }

        [Test] public void Each_renovation_takes_its_own_marks([Values(true, false)] bool club)
        {
            var (walls, paint, done) = (Wall(club, true, false), Wall(club, false, true), Wall(club, true, true));
            Assert.AreEqual(0, Of(walls, Pal.Brick), "duvar tadilatı tuğlayı kapatır");
            Assert.Greater(Of(paint, Pal.Brick), 50, "boya tuğlayı kapatmaz");
            if (club) { Assert.Greater(Of(walls, Pal.Teal) + Of(walls, Pal.Orange), 10, "afiş boyaya kadar durur"); Assert.AreEqual(0, Of(paint, Pal.Teal) + Of(paint, Pal.Orange), "boya afişi kaldırır"); }
            else { Assert.Greater(Of(walls, Pal.WallRed), 100, "duvar kâğıdı boyaya kadar durur"); Assert.AreEqual(0, Of(paint, Pal.WallRed), "boya duvar kâğıdını kaldırır"); Assert.AreEqual(0, Of(walls, Pal.BottleGreen), "fayansın yerine lambri"); }
            foreach (var p in new[] { Pal.Brick, Pal.LeatherDark, Pal.PlasterDark, Pal.BottleGreen }) Assert.AreEqual(0, Of(done, p), "biten duvarda " + p);
        }

        /// Yeni alınan odada otelin kâğıdı, deponun afişi olmaz: yalnız sıva ve birkaç tuğla.
        [Test] public void A_new_room_is_only_bare([Values(true, false)] bool club)
        {
            var c = Wall(club, false, false, true);
            Assert.AreEqual(0, Of(c, Pal.WallRed) + Of(c, Pal.BottleGreen) + Of(c, Pal.Teal) + Of(c, Pal.Orange));
        }

        [Test] public void The_floor_marks_stay_under_a_rug([Values(true, false)] bool tiles)
        {
            var k = new MeshKit(); for (int i = 0; i < 6; i++) Shapes.OldFloorPatch(k, new Vector2(i * 2, 0), .6f, new System.Random(i), tiles);
            var m = k.ToMesh("patch", out _);
            Assert.GreaterOrEqual(m.bounds.min.y, 0); Assert.Less(m.bounds.max.y, .0062f);
            Object.DestroyImmediate(m);
        }
    }

    /// Gerçek salonda 1. mekân: hasarlı kabuk, tadilatla temizlenir.
    public class WornWallHallTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; Game g; Renovation works;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; oldWorld = World.I; oldCrowd = Crowd.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>(); crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
            g = Game.Open(works = new Renovation()); g.NewGame(); g.OpenMap(); g.Set(Stat.Cash, 30000, "test");
            g.MoveIn(VenueDefs.Of(1).Make(), VenueDefs.Of(1).price);
            world.Apply(g.Venue.hall, false); world.ClearUndo();
        }
        [TearDown] public void Down() { Game.Close(); GameMode.OldMenu = false; Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject); World.I = oldWorld; Crowd.I = oldCrowd; }

        bool Exists(string name) => world.room.GetComponentsInChildren<Transform>(true).Any(t => t.name == name);
        Dictionary<Pal, int> WallColors()
        {
            var counts = new Dictionary<Pal, int>();
            // Boru ve kablo duvarları (High1, High3) kendi renklerini katmasın: yalnız sıva duvarları.
            foreach (var f in world.room.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name is "High0" or "High2"))
                foreach (var kv in WornWallTests.PaletteTriangles(f.sharedMesh)) counts[kv.Key] = counts.TryGetValue(kv.Key, out int n) ? n + kv.Value : kv.Value;
            return counts;
        }
        void Renovate(string kind) { world.data.works.Add(kind); world.Rebuild(); }

        [Test] public void The_first_venue_is_run_down_and_each_renovation_leaves_it_cleaner()
        {
            Assert.IsTrue(Exists("WornFloor"), "çöken döşeme salonda yok");
            var old = WallColors();
            Assert.Greater(old.GetValueOrDefault(Pal.Brick), 100, "duvarda görünen tuğla yok");
            Assert.IsTrue(old.ContainsKey(Pal.SlabBrown), "duvarda hasar tonu yok");

            Renovate("Walls");
            var walls = WallColors();
            Assert.AreEqual(0, walls.GetValueOrDefault(Pal.Brick), "duvar onarılınca tuğla kaldı");
            Assert.IsTrue(Exists("WornFloor"), "duvar onarımı zemini onarmamalı");

            Renovate("Floor");
            Assert.IsFalse(Exists("WornFloor"), "zemin tadilatı çöken döşemeyi temizlemedi");

            Renovate("Paint");
            var clean = WallColors();
            Assert.AreEqual(0, clean.GetValueOrDefault(Pal.Brick));
            Assert.IsFalse(clean.ContainsKey(Pal.SlabBrown), "boya sonrası duvarda hasar tonu kaldı");
            Assert.IsTrue(clean.ContainsKey(Pal.PlasterDark) || clean.ContainsKey(Pal.Cream) || clean.ContainsKey(Pal.WoodMid), "boyanan duvar çizilmemiş");
        }
    }
}
