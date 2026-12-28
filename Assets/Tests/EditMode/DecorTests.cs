using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Zemin kare kare, duvar parça parça satın alınır (#430).
    public class DecorTests
    {
        World oldWorld, world; Game g;
        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; oldWorld = World.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
            g = Make.Day(new Shop(), new ItemShop());
            g.Venue.tier = 2; g.Venue.hall = ClubVenue.Hall(); Show();
        }
        [TearDown] public void Down() { Game.Close(); Object.DestroyImmediate(world.gameObject); World.I = oldWorld; }
        void Show() { world.Apply(g.Venue.hall, false); world.ClearUndo(); g.Find<Shop>().Loaded(); }
        LayoutData L => world.data;
        void Settle() { g.Venue.hall = world.data; g.Find<Shop>().Settle(); }
        static RoomZone Bar => new() { room = nameof(RoomKind.Bar), x = -7, z = -8.2f, w = 4, d = 4, door = -7 };
        static Vector2Int[] Cells(int n) => Enumerable.Range(0, n).Select(i => new Vector2Int(i, 0)).ToArray();
        MeshRenderer[] Tiles => world.room.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "Tiles").ToArray();

        [Test] public void Every_floor_has_a_price() { for (int i = 0; i < Mats.FloorNames.Length; i++) Assert.That(Decor.FloorPrice(i), i < 12 ? Is.InRange(5, 15) : Is.InRange(16, 24), Mats.FloorNames[i]); }

        /// Kayıtta zeminin sıra numarası durur: eski zeminlerin yeri değişmez, yeniler sona gelir (#954).
        [Test] public void New_carpets_come_after_the_old_floors_and_stay_calm()
        {
            CollectionAssert.AreEqual(new[] { "FloorPlum", "FloorRed", "FloorNavy", "FloorGreen", "FloorWood", "FloorMarble", "FloorKaro", "FloorPlank", "FloorDance", "FloorBlack", "FloorDark", "FloorCasino" }, Mats.FloorKeys[..12]);
            Assert.AreEqual((22, 22), (Mats.FloorNames.Length, Mats.FloorKeys.Length));
            for (int i = 12; i < Mats.FloorKeys.Length; i++)
            {
                Assert.IsNotNull(Mats.Floor(i).GetTexture("_BaseMap"), Mats.FloorKeys[i]);
                var t = new Texture2D(2, 2); t.LoadImage(System.IO.File.ReadAllBytes("Assets/Resources/Tex/" + Mats.FloorKeys[i] + ".png"));
                float sum = 0, sq = 0; var px = t.GetPixels(); foreach (var p in px) { float l = p.grayscale * 255; sum += l; sq += l * l; }
                float mean = sum / px.Length; Assert.Less(mean, 65, Mats.FloorKeys[i] + " masaları bastırır"); Assert.Less(Mathf.Sqrt(sq / px.Length - mean * mean), 17, Mats.FloorKeys[i] + " göz alır");
                Object.DestroyImmediate(t);
            }
        }

        [Test] public void Tiles_cost_money_and_undo_gives_it_back()
        {
            int cash = g.Cash, p5 = Decor.FloorPrice(5, 2), p1 = Decor.FloorPrice(1, 2);
            world.Decorate(l => Decor.SetFloor(l, "", Cells(4), 5, true)); Settle();
            Assert.AreEqual(cash - 4 * p5, g.Cash); Assert.AreEqual(5, Decor.FloorAt(L, "", 3, 0)); Assert.AreEqual(L.room.floor, Decor.FloorAt(L, "", 4, 0));
            world.Decorate(l => Decor.SetFloor(l, "", Cells(4), 1, true)); Settle();
            Assert.AreEqual(cash - 4 * p5 - 4 * p1, g.Cash, "ucuzuyla değiştirmek eskisinin parasını geri vermez");
            Assert.AreEqual(4, L.tiles.Count);
            world.Undo(); Settle(); Assert.AreEqual(cash - 4 * p5, g.Cash); world.Undo(); Settle(); Assert.AreEqual(cash, g.Cash); Assert.IsEmpty(L.tiles);
            world.Redo(); Settle(); Assert.AreEqual(cash - 4 * p5, g.Cash);
        }
        [Test] public void What_already_looks_like_that_is_free()
        {
            Assert.AreEqual((0, 0), Decor.SetFloor(L, "", Cells(3), L.room.floor, false));
            Decor.SetFloor(L, "", Cells(2), 5, true); Assert.AreEqual((Decor.FloorPrice(5, 2), 1), Decor.SetFloor(L, "", Cells(3), 5, false)); Assert.AreEqual(2, L.tiles.Count, "fiyat sormak bir şey değiştirmez");
        }
        [Test] public void Wall_pieces_cost_10_each()
        {
            var back = Decor.Walls(L).Where(s => s.wall == 0).ToArray(); Assert.AreEqual(10, back.Length, "20 metrelik duvar");
            Assert.AreEqual((3 * Decor.WallPriceAt(2), 3), Decor.SetWalls(L, back.Take(3), 1, true)); Assert.AreEqual(Palette.RoomWalls[1], Decor.WallAt(L, back[0])); Assert.AreEqual(Palette.RoomWalls[L.room.wall], Decor.WallAt(L, back[3]));
        }

        [Test] public void The_floor_of_an_area_is_one_mesh()
        {
            Assert.IsEmpty(Tiles, "değişmemiş salon eskisi gibi çizilir");
            world.Decorate(l => { Decor.SetFloor(l, "", Cells(4), 5, true); Decor.SetFloor(l, "", new[] { new Vector2Int(0, 5) }, 1, true); });
            // eski kabuk karenin sonunda silinir, testte hemen
            var t = Tiles.Single(); var m = t.GetComponent<MeshFilter>().sharedMesh; Assert.AreEqual((3, 3), (m.subMeshCount, t.sharedMaterials.Length)); Assert.AreEqual(20 * 12 * 6, Enumerable.Range(0, 3).Sum(i => (int)m.GetIndexCount(i)));
            var b = m.bounds; Assert.AreEqual(20, b.size.x, .01f); Assert.AreEqual(12, b.size.z, .01f);
        }

        [Test] public void Rooms_have_their_own_tiles_and_walls()
        {
            L.rooms.Add(Bar); Show();
            Assert.AreEqual(2, Decor.Areas(L).Count()); Assert.AreEqual((nameof(RoomKind.Bar), new Vector2Int(0, 0)), Decor.CellAt(L, new Vector2(-8.9f, -10.1f))); Assert.IsNull(Decor.CellAt(L, new Vector2(3, -8)), "alınmamış yer boyanmaz");
            int hall = Decor.FloorAt(L, "", 0, 0); Decor.SetFloor(L, nameof(RoomKind.Bar), Decor.AllCells(HallPlan.Of(Bar)), 5, true); Assert.AreEqual(16, L.tiles.Count); Assert.AreEqual(hall, Decor.FloorAt(L, "", 0, 0));
            var walls = Decor.Walls(L).Where(s => s.room == nameof(RoomKind.Bar)).ToArray(); Assert.IsTrue(walls.Any(s => s.Inner) && walls.Any(s => !s.Inner)); Assert.IsFalse(Decor.Walls(L).Any(s => s.room == "" && s.wall == 2), "ön duvar odalarındır");
            foreach (var s in walls) { var p = s.at + s.rot * Vector3.back * .3f; Assert.IsTrue(HallPlan.Of(Bar).Contains(new Vector2(p.x, p.z)), $"duvar {s.wall}.{s.i} odaya bakmıyor"); }
            Assert.AreEqual(walls.Length, walls.Select(s => (s.wall, s.i)).Distinct().Count());
        }

        [Test] public void A_save_keeps_the_tiles_and_costs_nothing_to_open()
        {
            L.works.Add(nameof(RenovationKind.Paint));
            world.Decorate(l => { Decor.SetFloor(l, "", Cells(3), 5, true); Decor.SetWalls(l, Decor.Walls(l).Take(2), 1, true); }); Settle(); int cash = g.Cash; string key = Decor.Key(L);
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); var h = Game.Open(new Shop(), new ItemShop()); h.Load(f); h.Find<Shop>().Settle();
            Assert.AreEqual(cash, h.Cash); Assert.AreEqual(key, Decor.Key(h.Venue.hall)); Assert.AreEqual(3 * Decor.FloorPrice(5, 2) + 2 * Decor.WallPriceAt(2), h.Venue.hall.decor);
        }
        [Test] public void An_old_save_opens_with_one_floor_for_free()
        {
            string json = JsonUtility.ToJson(L); json = json.Substring(0, json.IndexOf(",\"tiles\"")) + "}"; // bu işten önceki kayıt
            var old = JsonUtility.FromJson<LayoutData>(json); int cash = g.Cash; g.Venue.hall = old; Show(); Settle();
            Assert.IsEmpty(old.tiles); Assert.IsEmpty(old.paints); Assert.AreEqual(cash, g.Cash); Assert.AreEqual(ClubVenue.Hall().room.floor, Decor.FloorAt(old, "", 0, 0)); Assert.IsEmpty(Tiles);
        }
        [Test] public void Paint_shows_only_on_a_painted_building()
        {
            Assert.IsFalse(Decor.PaintShows(L), "sıvası çıplak kulüp"); L.works.Add(nameof(RenovationKind.Paint)); Assert.IsTrue(Decor.PaintShows(L));
            Assert.IsTrue(Decor.PaintShows(StoryHall.BackRoom()), "arka odanın alt yarısı boyalıdır");
        }

        // ---------- yeni halının eşya çevresinde solması (#963) ----------
        MeshRenderer Shade => world.room.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == RoomView.ShadeName);
        Mesh ShadeMesh => Shade ? Shade.GetComponent<MeshFilter>().sharedMesh : null;
        bool Shaded => Shade && Shade.enabled && ShadeMesh.vertexCount > 0;
        void Paint(int floor) => world.Decorate(l => Decor.SetFloor(l, "", Decor.AllCells(HallPlan.Hall(l)), floor, true));
        ItemData Put(string type, float x, float z, float rot = 0) { var d = Catalog.Get(type).NewData(); d.x = x; d.z = z; d.rot = rot; return world.Add(d).data; }
        static float Nearest(Mesh mesh, Vector2 p) => mesh.vertices.Min(v => Vector2.Distance(new Vector2(v.x, v.z), p));

        [Test] public void Only_the_ten_new_carpets_shade_the_floor()
        {
            Assert.AreEqual(10, Mats.FloorKeys.Length - Mats.NewCarpetFrom, "yeni on halı");
            var l = new LayoutData { room = new RoomData { w = 8, d = 6 } };
            var cells = Decor.AllCells(HallPlan.Hall(l)).ToList();
            var item = Catalog.Get("hilo").NewData(); item.x = item.z = .5f; l.items.Add(item);
            var mesh = new Mesh();
            for (int floor = 0; floor < Mats.FloorKeys.Length; floor++)
            {
                l.tiles.Clear(); Decor.SetFloor(l, "", cells, floor, true);
                Assert.AreEqual(floor >= 12, Mats.NewCarpet(floor), Mats.FloorKeys[floor]);
                Assert.AreEqual(floor >= 12, RoomView.BuildShade(l, mesh), Mats.FloorKeys[floor]);
            }
            Object.DestroyImmediate(mesh);
        }

        [Test] public void Carpet_shade_has_a_soft_edge_and_one_draw_call()
        {
            var map = Mats.CarpetShadeMap;
            Assert.AreEqual(1f, map.GetPixel(32, 32).a, .01f); Assert.AreEqual(0f, map.GetPixel(0, 0).a, .001f); Assert.AreEqual(0f, map.GetPixel(0, 32).a, .001f);
            float mid = map.GetPixel(32, 55).a; Assert.That(mid, Is.InRange(.05f, .95f), "kenar yumuşak geçer");
            var mat = Mats.CarpetShade; Assert.AreEqual(map, mat.GetTexture("_BaseMap")); Assert.That(mat.GetColor("_BaseColor").a, Is.InRange(.05f, .3f), "biraz solar");

            Paint(12); Put("hilo", .5f, .5f);
            Assert.IsTrue(Shaded);
            Assert.AreEqual(1, world.room.GetComponentsInChildren<MeshRenderer>(true).Count(r => r.name == RoomView.ShadeName));
            Assert.AreEqual(1, ShadeMesh.subMeshCount); Assert.AreEqual(1, Shade.sharedMaterials.Length); Assert.AreEqual(mat, Shade.sharedMaterial);
            var b = ShadeMesh.bounds; Assert.Less(b.size.x, 6f, "boş yolun ucu boyanmaz"); Assert.Less(b.size.z, 6f);
            Assert.IsTrue(b.Contains(new Vector3(.5f, RoomView.ShadeY, .5f)));
        }

        [Test] public void Old_carpets_stay_full_colour_around_a_table()
        {
            Paint(11); Put("hilo", .5f, .5f);
            Assert.IsFalse(Shaded, "kumarhane halısı eski halılardandır");
        }

        [Test] public void Only_new_carpet_cells_are_shaded_in_a_mixed_floor()
        {
            world.Decorate(l =>
            {
                var all = Decor.AllCells(HallPlan.Hall(l)).ToList();
                Decor.SetFloor(l, "", all, 11, true);
                Decor.SetFloor(l, "", all.Where(c => c.x < 10).ToList(), 20, true);
            });
            Put("hilo", 0f, 0f);
            Assert.IsTrue(Shaded);
            Assert.IsTrue(ShadeMesh.vertices.Length > 0);
            Assert.IsTrue(ShadeMesh.vertices.All(v => v.x <= .001f), "eski kareye leke taşmaz");
        }

        [Test] public void The_shade_follows_a_moved_table_and_returns_when_it_is_removed()
        {
            Paint(20); var table = Put("hilo", -5.5f, .5f); int id = table.id;
            Assert.IsTrue(Shaded);
            Assert.Less(Nearest(ShadeMesh, new Vector2(-5.5f, .5f)), 1.5f);
            Assert.Greater(Nearest(ShadeMesh, new Vector2(4.5f, -2.5f)), 3f, "boş yol lekesiz");

            var d = table.Clone(); d.x = 4.5f; d.z = -2.5f; world.Replace(d);
            Assert.IsTrue(Shaded);
            Assert.Less(Nearest(ShadeMesh, new Vector2(4.5f, -2.5f)), 1.5f, "leke masayı izler");
            Assert.Greater(Nearest(ShadeMesh, new Vector2(-5.5f, .5f)), 3f, "eski yer düzelir");

            world.Remove(id);
            Assert.IsFalse(Shaded, "eşya kalkınca halı döner"); Assert.AreEqual(0, ShadeMesh.vertexCount);
        }

        [Test] public void Wall_items_do_not_shade_the_carpet()
        {
            Paint(12);
            var wall = Catalog.Get("painting").NewData(); wall.host = -1; wall.u = 0; world.Add(wall);
            Assert.IsFalse(Shaded);
            Put("hilo", .5f, .5f); Assert.IsTrue(Shaded);
        }

        [Test] public void A_loaded_new_carpet_still_shades_its_tables()
        {
            Paint(14); Put("roulette", .5f, .5f);
            var copy = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(L));
            var fresh = new GameObject("FreshRoom").AddComponent<RoomView>(); fresh.transform.SetParent(world.transform, false); world.room = fresh;
            world.Apply(copy, false);
            Assert.IsTrue(Shaded, "kayıttan açılınca leke yeniden kurulur");
        }

        [Test] public void Carpet_shade_build_stays_well_under_a_frame()
        {
            var l = new LayoutData { room = new RoomData { w = 20, d = 12 } };
            Decor.SetFloor(l, "", Decor.AllCells(HallPlan.Hall(l)).ToList(), 20, true);
            for (int i = 0; i < 24; i++) { var d = Catalog.Get(i % 2 == 0 ? "hilo" : "roulette").NewData(); d.x = -8 + (i % 6) * 3.2f; d.z = -4 + (i / 6) * 2.6f; l.items.Add(d); }
            var mesh = new Mesh(); Assert.IsTrue(RoomView.BuildShade(l, mesh));
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 20; i++) RoomView.BuildShade(l, mesh);
            sw.Stop(); float ms = (float)sw.Elapsed.TotalMilliseconds / 20;
            TestContext.Out.WriteLine($"{RoomView.ShadeName}: {mesh.vertexCount} vertices, 1 draw call, {ms:0.00} ms rebuild");
            Assert.Less(ms, 50f, "leke kurulumu bir karenin çok altında kalsın");
            Object.DestroyImmediate(mesh);
        }
    }
}
