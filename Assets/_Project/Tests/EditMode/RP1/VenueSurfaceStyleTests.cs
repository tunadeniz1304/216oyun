using System.Linq;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.RP1
{
    /// <summary>M13 A paketi: yüzey stili kimliği çözümü ve sprite anahtarları.</summary>
    public class VenueSurfaceStyleTests
    {
        [Test]
        public void KnownStyles_MatchGridKitSkins_AndIncludeDefault()
        {
            var ids = VenueSurfaceStyles.KnownStyleIds;
            CollectionAssert.AreEquivalent(new[] { "warm_wood", "dark_slate", "mint_teal" }, ids);
            CollectionAssert.Contains(ids, VenueSurfaceStyles.DefaultStyleId);
            foreach (string id in ids)
            {
                Assert.IsTrue(VenueSurfaceStyles.IsKnown(id));
                Assert.AreEqual(id, VenueSurfaceStyles.Resolve(id));
            }
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("kit_t1")]
        [TestCase("warm wood")]
        [TestCase("warm_wood/floor_tile")]
        public void Resolve_UnknownFallsBackToDefault(string id)
        {
            Assert.IsFalse(VenueSurfaceStyles.IsKnown(id));
            Assert.AreEqual(VenueSurfaceStyles.DefaultStyleId, VenueSurfaceStyles.Resolve(id));
        }

        [TestCase("MINT_TEAL", "mint_teal")]
        [TestCase("  Dark_Slate ", "dark_slate")]
        public void Resolve_NormalizesCaseAndWhitespace(string input, string expected)
        {
            Assert.IsTrue(VenueSurfaceStyles.IsKnown(input));
            Assert.AreEqual(expected, VenueSurfaceStyles.Resolve(input));
        }

        [Test]
        public void SpriteKey_IsStyleSlashPart_ForEveryPieceKind()
        {
            var expected = new[]
            {
                (VenueGridKitPieceKind.Floor, "floor_tile"),
                (VenueGridKitPieceKind.WallLeft, "wall_left_seg"),
                (VenueGridKitPieceKind.WallRight, "wall_right_seg"),
                (VenueGridKitPieceKind.WallLeftEnd, "wall_left_end"),
                (VenueGridKitPieceKind.WallRightEnd, "wall_right_end"),
                (VenueGridKitPieceKind.CornerInner, "corner_inner"),
                (VenueGridKitPieceKind.WallLeftDoor, "wall_left_door"),
                (VenueGridKitPieceKind.WallRightDoor, "wall_right_door"),
            };
            foreach (string style in VenueSurfaceStyles.KnownStyleIds)
                foreach (var (kind, part) in expected)
                    Assert.AreEqual(style + "/" + part, VenueSurfaceStyles.SpriteKey(style, kind));
        }

        [Test]
        public void SpriteKey_DiffersPerStyle_AndUnknownUsesDefault()
        {
            var keys = VenueSurfaceStyles.KnownStyleIds
                .Select(s => VenueSurfaceStyles.SpriteKey(s, VenueGridKitPieceKind.Floor)).ToList();
            Assert.AreEqual(keys.Count, keys.Distinct().Count());
            Assert.AreEqual(
                VenueSurfaceStyles.SpriteKey(VenueSurfaceStyles.DefaultStyleId, VenueGridKitPieceKind.WallLeft),
                VenueSurfaceStyles.SpriteKey("bilinmeyen", VenueGridKitPieceKind.WallLeft));
        }

        [Test]
        public void KnownStyleIds_ReturnsCopy_CannotMutateRegistry()
        {
            var ids = (string[])VenueSurfaceStyles.KnownStyleIds;
            ids[0] = "tampered";
            Assert.IsFalse(VenueSurfaceStyles.KnownStyleIds.Contains("tampered"));
            Assert.IsFalse(VenueSurfaceStyles.IsKnown("tampered"));
        }
    }
}
