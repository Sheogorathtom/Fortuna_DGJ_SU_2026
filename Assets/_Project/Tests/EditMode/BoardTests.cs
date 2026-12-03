using System;
using System.Linq;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    public class BoardTests
    {
        [Test]
        public void DefaultBoard_Is9ColumnsBy5Rows()
        {
            var engine = Start();
            Assert.AreEqual(9, engine.State.Board.Width);
            Assert.AreEqual(5, engine.State.Board.Height);
            Assert.AreEqual(45, engine.State.Board.AllCells().Count());
        }

        [TestCase(0, 0, true)]
        [TestCase(8, 4, true)]
        [TestCase(-1, 0, false)]
        [TestCase(9, 0, false)]
        [TestCase(0, 5, false)]
        public void IsInside_RespectsBounds(int col, int row, bool expected)
        {
            var board = new Board(9, 5);
            Assert.AreEqual(expected, board.IsInside(P(col, row)));
        }

        [Test]
        public void Neighbors_InCorner_AreThree_InMiddle_AreEight()
        {
            var board = new Board(9, 5);
            Assert.AreEqual(3, board.NeighborsOf(P(0, 0)).Count());
            Assert.AreEqual(8, board.NeighborsOf(P(4, 2)).Count());
        }

        [Test]
        public void SpawnOnOccupiedCell_Throws()
        {
            var engine = Start();
            engine.Spawn(PlayerId.Left, 3, 3);
            Assert.Throws<InvalidOperationException>(() => engine.Spawn(PlayerId.Right, 3, 3));
        }

        [Test]
        public void GridPos_AdjacencyIncludesDiagonals()
        {
            Assert.IsTrue(P(2, 2).IsAdjacentTo(P(3, 3)));
            Assert.IsTrue(P(2, 2).IsAdjacentTo(P(2, 1)));
            Assert.IsFalse(P(2, 2).IsAdjacentTo(P(2, 2)));
            Assert.IsFalse(P(2, 2).IsAdjacentTo(P(4, 2)));
        }
    }
}
