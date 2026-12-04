using Fortuna.Core.Commands;
using Fortuna.Core.Events;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    public class MovementTests
    {
        // ---------- Дальность ----------

        [Test]
        public void Minion_Moves2Orthogonal_But1Diagonal()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 4, 2);
            var reach = engine.ReachableCells(unit);

            CollectionAssert.Contains(reach, P(6, 2));     // 2 по прямой
            CollectionAssert.Contains(reach, P(5, 3));     // 1 по диагонали = цена 2
            CollectionAssert.Contains(reach, P(4, 4));
            CollectionAssert.DoesNotContain(reach, P(7, 2)); // 3 по прямой
            CollectionAssert.DoesNotContain(reach, P(6, 3)); // диагональ + прямой = 3
            CollectionAssert.DoesNotContain(reach, P(4, 2)); // своя клетка
            // ромб радиуса 2 без занятых клеток: 4 + 8 = 12
            Assert.AreEqual(12, reach.Length);
        }

        [Test]
        public void General_Moves3_DiagonalPlusOrthogonal_ButNotTwoDiagonals()
        {
            var engine = StartLeftFirst();
            var general = engine.State.GetGeneral(PlayerId.Left); // (0,2)
            var reach = engine.ReachableCells(general);

            CollectionAssert.Contains(reach, P(3, 2));      // 3 по прямой
            CollectionAssert.Contains(reach, P(2, 3));      // диагональ(2) + прямой(1)
            CollectionAssert.DoesNotContain(reach, P(2, 4)); // две диагонали = 4
            CollectionAssert.DoesNotContain(reach, P(4, 2));
        }

        [Test]
        public void Move_ToReachableCell_UpdatesBoardAndUnit()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 2, 2);

            var result = engine.Move(unit, 4, 2);

            result.AssertAccepted();
            Assert.AreEqual(P(4, 2), unit.Position);
            Assert.IsTrue(engine.State.Board.IsEmpty(P(2, 2)));
            Assert.AreEqual(unit.Id, engine.State.Board.GetUnitIdAt(P(4, 2)));
            Assert.IsTrue(unit.HasMoved);
        }

        [Test]
        public void MoveEvent_ContainsStepByStepPath_WithoutTeleport()
        {
            var engine = StartLeftFirst();
            var general = engine.State.GetGeneral(PlayerId.Left); // (0,2)

            var moved = (UnitMoved)engine.Move(general, 2, 3).Events[0];

            Assert.AreEqual(P(0, 2), moved.From);
            Assert.AreEqual(P(2, 3), moved.To);
            Assert.AreEqual(P(2, 3), moved.Path[moved.Path.Count - 1]);
            var previous = moved.From;
            foreach (var step in moved.Path)
            {
                Assert.IsTrue(previous.IsAdjacentTo(step), $"{previous} -> {step} is not a single step");
                previous = step;
            }
        }

        // ---------- Запреты ----------

        [Test]
        public void CannotMove_OutOfRange()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 2, 2);
            engine.Move(unit, 5, 2).AssertRejected(RuleViolation.Unreachable);
            Assert.AreEqual(P(2, 2), unit.Position, "Отклонённая команда не меняет состояние.");
        }

        [Test]
        public void CannotMove_OntoOccupiedCell()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 2, 2);
            engine.Spawn(PlayerId.Left, 3, 2);
            engine.Move(unit, 3, 2).AssertRejected(RuleViolation.CellOccupied);
        }

        [Test]
        public void CannotMove_OutOfBoard()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 0, 0);
            engine.Move(unit, -1, 0).AssertRejected(RuleViolation.OutOfBoard);
        }

        [Test]
        public void CannotMove_Twice()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 2, 2);
            engine.Move(unit, 3, 2).AssertAccepted();
            engine.Move(unit, 4, 2).AssertRejected(RuleViolation.UnitAlreadyMoved);
        }

        [Test]
        public void CannotMove_AfterAttacking()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 2, 2);
            unit.MarkAttacked();
            engine.Move(unit, 3, 2).AssertRejected(RuleViolation.UnitAlreadyAttacked);
        }

        [Test]
        public void CannotMove_EnemyUnit()
        {
            var engine = StartLeftFirst();
            var enemy = engine.Spawn(PlayerId.Right, 5, 2);
            engine.Execute(new MoveCommand(PlayerId.Left, enemy.Id, P(5, 3)))
                  .AssertRejected(RuleViolation.NotYourUnit);
        }

        [Test]
        public void CannotMove_OnOpponentsTurn()
        {
            var engine = Start(); // ходит Right
            var leftGeneral = engine.State.GetGeneral(PlayerId.Left);
            engine.Move(leftGeneral, 1, 2).AssertRejected(RuleViolation.NotYourTurn);
        }

        [Test]
        public void CannotMove_UnknownUnit()
        {
            var engine = StartLeftFirst();
            engine.Execute(new MoveCommand(PlayerId.Left, new UnitId(999), P(1, 1)))
                  .AssertRejected(RuleViolation.UnitNotFound);
        }

        // ---------- Проход сквозь юнитов ----------

        [Test]
        public void CanPassThrough_Allies()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 2, 2);
            engine.Spawn(PlayerId.Left, 3, 2);
            engine.Move(unit, 4, 2).AssertAccepted();
        }

        [Test]
        public void CannotPassThrough_Enemies()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 2, 2);
            engine.Spawn(PlayerId.Right, 3, 2);
            engine.Move(unit, 4, 2).AssertRejected(RuleViolation.Unreachable);
        }

        [Test]
        public void PassThroughAllies_CanBeDisabledInRules()
        {
            var engine = Start(new GameRules { FirstPlayer = PlayerId.Left, CanPassThroughAllies = false });
            var unit = engine.Spawn(PlayerId.Left, 2, 2);
            engine.Spawn(PlayerId.Left, 3, 2);
            engine.Move(unit, 4, 2).AssertRejected(RuleViolation.Unreachable);
        }

        [Test]
        public void DiagonalStep_IsAllowed_EvenIfOrthogonalNeighborsAreEnemies()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 2, 2);
            engine.Spawn(PlayerId.Right, 3, 2);
            engine.Spawn(PlayerId.Right, 2, 3);
            engine.Move(unit, 3, 3).AssertAccepted();
        }

        [Test]
        public void MoveRange_IsReadFromRules()
        {
            var rules = new GameRules
            {
                FirstPlayer = PlayerId.Left,
                GeneralStats = new UnitStats("general", 25, 2, moveRange: 1, isGeneral: true),
            };
            var engine = Start(rules);
            var general = engine.State.GetGeneral(PlayerId.Left);
            Assert.AreEqual(3, engine.ReachableCells(general).Length); // (1,2), (0,1), (0,3)
        }
    }
}
