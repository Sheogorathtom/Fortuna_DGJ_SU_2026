using System.Linq;
using Fortuna.Core.Interaction;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>Итерация 2, §2.1: соседние клетки сливаются в одну область с общим контуром без щелей.</summary>
    public class RegionOutlineTests
    {
        [Test]
        public void Empty_NoLoops()
        {
            CollectionAssert.IsEmpty(RegionOutline.Build(new GridPos[0]));
        }

        [Test]
        public void SingleCell_FourCorners_CounterClockwise()
        {
            var loops = RegionOutline.Build(new[] { P(2, 1) });

            Assert.AreEqual(1, loops.Count);
            CollectionAssert.AreEqual(new[] { P(2, 1), P(3, 1), P(3, 2), P(2, 2) }, loops[0]);
        }

        [Test]
        public void AdjacentCells_MergeIntoOneRectangle()
        {
            var loops = RegionOutline.Build(new[] { P(0, 0), P(1, 0), P(2, 0), P(0, 1), P(1, 1), P(2, 1) });

            Assert.AreEqual(1, loops.Count, "Нет внутренних линий между клетками.");
            CollectionAssert.AreEqual(new[] { P(0, 0), P(3, 0), P(3, 2), P(0, 2) }, loops[0]);
        }

        [Test]
        public void LShape_SixCorners()
        {
            var loops = RegionOutline.Build(new[] { P(0, 0), P(1, 0), P(0, 1) });

            Assert.AreEqual(1, loops.Count);
            CollectionAssert.AreEqual(new[] { P(0, 0), P(2, 0), P(2, 1), P(1, 1), P(1, 2), P(0, 2) }, loops[0]);
        }

        [Test]
        public void Ring_OuterAndHole()
        {
            var cells = Enumerable.Range(0, 3).SelectMany(c => Enumerable.Range(0, 3).Select(r => P(c, r))).Where(p => p != P(1, 1));

            var loops = RegionOutline.Build(cells);

            Assert.AreEqual(2, loops.Count);
            CollectionAssert.AreEquivalent(new[] { P(0, 0), P(3, 0), P(3, 3), P(0, 3) }, loops[0]);
            CollectionAssert.AreEquivalent(new[] { P(1, 1), P(2, 1), P(2, 2), P(1, 2) }, loops[1]);
        }

        [Test]
        public void CellsTouchingByCorner_SeparateLoops()
        {
            var loops = RegionOutline.Build(new[] { P(0, 0), P(1, 1) });

            Assert.AreEqual(2, loops.Count);
            Assert.IsTrue(loops.All(l => l.Count == 4));
            CollectionAssert.AreEquivalent(new[] { P(0, 0), P(1, 0), P(1, 1), P(0, 1) }, loops[0]);
            CollectionAssert.AreEquivalent(new[] { P(1, 1), P(2, 1), P(2, 2), P(1, 2) }, loops[1]);
        }

        [Test]
        public void TypicalMoveArea_GeneralRange3_OneLoop()
        {
            // Ромбовидная область ходов генерала посреди доски — одна петля.
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 4, 2, new UnitStats("g", 10, 1, 3));
            var cells = engine.ReachableCells(unit).Concat(new[] { unit.Position });

            Assert.AreEqual(1, RegionOutline.Build(cells).Count);
        }
    }
}
