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
    }
}
