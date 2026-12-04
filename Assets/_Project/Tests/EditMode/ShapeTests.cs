using System.Linq;
using Fortuna.Core.Shapes;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>Формы на доске 5×9: клетки в центре и у краёв, без повторов и без клеток за краем.</summary>
    public class ShapeTests
    {
        private static readonly Board Board = new Board(9, 5);

        [Test]
        public void Point_IsTheAnchor_OrNothingOutside()
        {
            CollectionAssert.AreEqual(new[] { P(4, 2) }, new PointShape().GetCells(Board, P(4, 2), 0));
            Assert.IsEmpty(new PointShape().GetCells(Board, P(9, 2), 0));
        }

        [Test]
        public void Row_IsWholeRow_EdgeToEdge()
        {
            var cells = new RowShape().GetCells(Board, P(4, 3), 0);
            Assert.AreEqual(9, cells.Count);
            Assert.IsTrue(cells.All(c => c.Row == 3));
            Assert.AreEqual(9, cells.Select(c => c.Col).Distinct().Count());
        }

        [Test]
        public void Column_IsWholeColumn_EdgeToEdge()
        {
            var cells = new ColumnShape().GetCells(Board, P(7, 0), 0);
            CollectionAssert.AreEquivalent(new[] { P(7, 0), P(7, 1), P(7, 2), P(7, 3), P(7, 4) }, cells);
        }

        [Test]
        public void Diagonal_TwoVariants_EachOneLineThroughAnchor_NotCross()
        {
            var shape = new DiagonalShape();
            Assert.AreEqual(2, shape.VariantCount);

            CollectionAssert.AreEquivalent(new[] { P(2, 0), P(3, 1), P(4, 2), P(5, 3), P(6, 4) },
                shape.GetCells(Board, P(4, 2), DiagonalShape.Rising));
            CollectionAssert.AreEquivalent(new[] { P(2, 4), P(3, 3), P(4, 2), P(5, 1), P(6, 0) },
                shape.GetCells(Board, P(4, 2), DiagonalShape.Falling));
        }

        [Test]
        public void Diagonal_FromCorner_GoesToOppositeEdge()
        {
            var shape = new DiagonalShape();
            CollectionAssert.AreEquivalent(new[] { P(0, 0), P(1, 1), P(2, 2), P(3, 3), P(4, 4) },
                shape.GetCells(Board, P(0, 0), DiagonalShape.Rising));
            CollectionAssert.AreEqual(new[] { P(0, 0) }, shape.GetCells(Board, P(0, 0), DiagonalShape.Falling));
            CollectionAssert.AreEquivalent(new[] { P(4, 4), P(5, 3), P(6, 2), P(7, 1), P(8, 0) },
                shape.GetCells(Board, P(8, 0), DiagonalShape.Falling));
        }

        [Test]
        public void Square3x3_CenterAndEdges()
        {
            var shape = new SquareShape(1);
            Assert.AreEqual(9, shape.GetCells(Board, P(4, 2), 0).Count);
            CollectionAssert.AreEquivalent(new[] { P(0, 0), P(1, 0), P(0, 1), P(1, 1) }, shape.GetCells(Board, P(0, 0), 0));
            Assert.AreEqual(6, shape.GetCells(Board, P(4, 0), 0).Count);
            Assert.Contains(P(4, 2), shape.GetCells(Board, P(4, 2), 0), "3×3 включает саму цель.");
        }

        [Test]
        public void Cross_FourOrthogonalNeighbours_WithoutCenter()
        {
            var shape = new CrossShape();
            CollectionAssert.AreEquivalent(new[] { P(4, 3), P(4, 1), P(3, 2), P(5, 2) }, shape.GetCells(Board, P(4, 2), 0));
            CollectionAssert.AreEquivalent(new[] { P(0, 1), P(1, 0) }, shape.GetCells(Board, P(0, 0), 0));
        }

        [Test]
        public void WholeBoard_AllCells_NoAnchor()
        {
            var shape = new WholeBoardShape();
            Assert.IsFalse(shape.UsesAnchor);
            var cells = shape.GetCells(Board, default, 0);
            Assert.AreEqual(45, cells.Count);
            Assert.AreEqual(45, cells.Distinct().Count());
        }
    }
}
