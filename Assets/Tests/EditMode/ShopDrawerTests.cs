using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Dükkân şeridi, zemin fırçasının canlı önizlemesi ve "Best free spot" yazısının yeri (#776).
    public class ShopDrawerTests
    {
        World oldWorld, world; BuildController oldBuild; Game g;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; (oldWorld, oldBuild) = (World.I, BuildController.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
            BuildController.I = new GameObject("TestBuild").AddComponent<BuildController>();
            g = Make.Day(new Shop(), new ItemShop());
            g.Venue.tier = 2; g.Venue.hall = ClubVenue.Hall(); world.Apply(g.Venue.hall, false); world.ClearUndo(); g.Find<Shop>().Loaded();
        }
        [TearDown] public void Down()
        {
            Decorating.Stop(); Game.Close();
            foreach (var o in new[] { "FloorSample", "DecorMark" }) if (Sample(o) is { } s) Object.DestroyImmediate(s);
            Object.DestroyImmediate(BuildController.I.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, BuildController.I) = (oldWorld, oldBuild);
        }
        static GameObject Sample(string name = "FloorSample") => Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).FirstOrDefault(r => r.name == name)?.gameObject;
        static Ray Down(float x, float z) => new(new Vector3(x, 5, z), Vector3.down);
        static MaterialPropertyBlock Paint() { var b = new MaterialPropertyBlock(); Sample().GetComponent<MeshRenderer>().GetPropertyBlock(b); return b; }

        [Test] public void The_chosen_floor_lies_under_the_brush_before_it_is_bought()
        {
            int cash = g.Cash, tiles = world.data.tiles.Count;
            Decorating.PickFloor(5); Decorating.Aim(Down(.3f, .3f), false, false, false);
            var s = Sample(); Assert.IsNotNull(s); Assert.IsTrue(s.activeSelf);
            Assert.AreEqual(Mats.Floor(5).GetTexture("_BaseMap"), Paint().GetTexture("_BaseMap"));
            Assert.Less(Paint().GetColor("_BaseColor").a, 1, "yarı saydam değil");
            Assert.AreEqual(4, s.GetComponent<MeshFilter>().sharedMesh.vertexCount, "tek kare");
            Assert.AreEqual(cash, g.Cash); Assert.AreEqual(tiles, world.data.tiles.Count, "önizleme satın aldı");
        }

        /// Alınınca desen kaymasın: önizlemenin dokusu, döşenen karenin dokusuyla aynı yerdedir.
        [Test] public void The_pattern_does_not_shift_when_it_is_bought()
        {
            Decorating.PickFloor(5); Decorating.Aim(Down(.3f, .3f), false, false, false);
            var look = Sample().GetComponent<MeshFilter>().sharedMesh;
            var (at, uv) = (look.vertices, look.uv);
            Assert.IsTrue(Decorating.Buy());
            var tiles = world.room.GetComponentsInChildren<MeshFilter>().First(m => m.name == "Tiles").sharedMesh; var (v, u) = (tiles.vertices, tiles.uv);
            for (int i = 0; i < at.Length; i++)
                Assert.IsTrue(Enumerable.Range(0, v.Length).Any(k => Mathf.Abs(v[k].x - at[i].x) + Mathf.Abs(v[k].z - at[i].z) < .001f && (u[k] - uv[i]).magnitude < .001f), $"köşe {at[i]}");
        }

        [Test] public void The_preview_follows_the_brush_and_goes_away_with_it()
        {
            Decorating.PickFloor(5); Decorating.Aim(Down(.3f, .3f), false, false, false);
            Decorating.PickFloor(1); Decorating.Aim(Down(.3f, .3f), false, false, false);
            Assert.AreEqual(Mats.Floor(1).GetTexture("_BaseMap"), Paint().GetTexture("_BaseMap"), "aynı karede zemin değişince eskisi kaldı");
            Decorating.Aim(Down(500, 500), false, false, false); Assert.IsFalse(Sample().activeSelf, "salonun dışında");
            Decorating.Aim(Down(.3f, .3f), false, false, false); Assert.IsTrue(Sample().activeSelf);
            Decorating.PickColor(2); Decorating.Aim(Down(.3f, .3f), false, false, false); Assert.IsFalse(Sample().activeSelf, "duvar fırçasında");
            Decorating.PickFloor(5); Decorating.Aim(Down(.3f, .3f), false, false, false); Decorating.Stop(); Assert.IsFalse(Sample().activeSelf, "bırakınca");
        }

        // ---------- boş yer yazısı ----------
        static readonly Rect screen = new(10, 100, 1900, 640);
        static readonly Vector2 tag = new(160, 36);
        [Test] public void The_label_stands_above_the_free_spot()
        {
            Assert.AreEqual(new Vector2(420, 364), Hud.TagPlace(new Vector2(500, 400), tag, screen, Rect.zero));
        }
        [TestCase(-300, 400)] [TestCase(2500, 400)] [TestCase(500, -50)] [TestCase(500, 1000)] public void The_label_never_leaves_the_screen(float x, float y)
        {
            var at = Hud.TagPlace(new Vector2(x, y), tag, screen, Rect.zero);
            Assert.That(at.x, Is.InRange(screen.xMin, screen.xMax - tag.x)); Assert.That(at.y, Is.InRange(screen.yMin, screen.yMax - tag.y));
        }
        [Test] public void The_label_does_not_cover_the_card_details()
        {
            var box = new Rect(400, 600, 500, 130);
            var at = Hud.TagPlace(new Vector2(500, 660), tag, screen, box);
            Assert.IsFalse(new Rect(at, tag).Overlaps(box));
        }
    }
}
