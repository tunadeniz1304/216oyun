using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.WP4
{
    [TestFixture]
    public class IsometricGridMathTests
    {
        [Test]
        public void CellCenter_OriginIsWorldOrigin()
        {
            IsoWorldPosition position = IsometricGridMath.GridCellCenterToWorld(0, 0);
            Assert.AreEqual(0f, position.X, 0.0001f);
            Assert.AreEqual(0f, position.Y, 0.0001f);
        }

        [Test]
        public void CellCenter_XStepsRightDown_YStepsLeftDown()
        {
            IsoWorldPosition xStep = IsometricGridMath.GridCellCenterToWorld(1, 0);
            Assert.AreEqual(0.5f, xStep.X, 0.0001f);
            Assert.AreEqual(-0.25f, xStep.Y, 0.0001f);

            IsoWorldPosition yStep = IsometricGridMath.GridCellCenterToWorld(0, 1);
            Assert.AreEqual(-0.5f, yStep.X, 0.0001f);
            Assert.AreEqual(-0.25f, yStep.Y, 0.0001f);

            IsoWorldPosition diagonal = IsometricGridMath.GridCellCenterToWorld(2, 2);
            Assert.AreEqual(0f, diagonal.X, 0.0001f);
            Assert.AreEqual(-1f, diagonal.Y, 0.0001f);
        }

        [Test]
        public void FootprintCenter_TwoByTwoRouletteIsAtDiamondCenter()
        {
            IsoWorldPosition center = IsometricGridMath.FootprintCenterToWorld(0, 0, 2, 2);
            Assert.AreEqual(0f, center.X, 0.0001f);
            // Hücre merkezleri (0,0)->(0,0) ve (1,1)->(0,-0.5); merkezleri arası nokta -0.25.
            Assert.AreEqual(-0.25f, center.Y, 0.0001f);
        }

        [Test]
        public void FootprintCenter_SingleCellEqualsCellCenter()
        {
            IsoWorldPosition footprint = IsometricGridMath.FootprintCenterToWorld(3, 1, 1, 1);
            IsoWorldPosition cell = IsometricGridMath.GridCellCenterToWorld(3, 1);
            Assert.AreEqual(cell.X, footprint.X, 0.0001f);
            Assert.AreEqual(cell.Y, footprint.Y, 0.0001f);
        }

        [Test]
        public void WorldRoundTrip_ReturnsSameCell()
        {
            int[,] cells = { { 0, 0 }, { 3, 1 }, { 5, 4 }, { 2, 7 } };
            for (int i = 0; i < cells.GetLength(0); i++)
            {
                IsoWorldPosition world = IsometricGridMath.GridCellCenterToWorld(cells[i, 0], cells[i, 1]);
                int cellX, cellY;
                IsometricGridMath.WorldToCell(world.X, world.Y, out cellX, out cellY);
                Assert.AreEqual(cells[i, 0], cellX);
                Assert.AreEqual(cells[i, 1], cellY);
            }
        }

        [Test]
        public void SortingOrder_SingleCellUsesDiagonalSum()
        {
            Assert.AreEqual(0, IsometricGridMath.GetSortingOrder(0, 0));
            Assert.AreEqual(10, IsometricGridMath.GetSortingOrder(1, 0));
            Assert.AreEqual(20, IsometricGridMath.GetSortingOrder(0, 2));
        }

        [Test]
        public void ItemSpriteMirror_D25QuarterTurns()
        {
            // D-25: 0/180 derece A goreli, 90/270 yatay ayna (flipX).
            Assert.IsFalse(ItemPlacementView.IsMirroredQuarterTurn(0));
            Assert.IsTrue(ItemPlacementView.IsMirroredQuarterTurn(1));
            Assert.IsFalse(ItemPlacementView.IsMirroredQuarterTurn(2));
            Assert.IsTrue(ItemPlacementView.IsMirroredQuarterTurn(3));
            Assert.IsTrue(ItemPlacementView.IsMirroredQuarterTurn(-1));
            Assert.IsFalse(ItemPlacementView.IsMirroredQuarterTurn(4));
        }

        [Test]
        public void SortingOrder_FootprintUsesFarCornerCell()
        {
            // 2x2 at (0,0): far corner (1,1) -> 20, in front of single cell (0,1) -> 10.
            Assert.AreEqual(20, IsometricGridMath.GetSortingOrder(0, 0, 2, 2));
            Assert.Greater(IsometricGridMath.GetSortingOrder(0, 0, 2, 2),
                IsometricGridMath.GetSortingOrder(0, 1, 1, 1));
            // 2x2 at (2,3): far corner (3,4) -> 70.
            Assert.AreEqual(70, IsometricGridMath.GetSortingOrder(2, 3, 2, 2));
        }
    }
}
