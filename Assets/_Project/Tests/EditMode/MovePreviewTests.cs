using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Interaction;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>
    /// Итерация 2, §2.1–2.2: ходы при наведении (свой — что может сейчас, враг — что сможет в свой ход,
    /// оглушённый — ничего), закрепление кликом, стрелка совпадает с путём движения.
    /// </summary>
    public class MovePreviewTests
    {
        private GameEngine _engine;
        private TurnInteraction _input;

        [SetUp]
        public void SetUp()
        {
            _engine = StartLeftFirst();
            _input = new TurnInteraction(PlayerId.Left);
        }

        [Test]
        public void HoverOwnUnit_ShowsItsMoves_NotPinned()
        {
            var unit = _engine.Spawn(PlayerId.Left, 3, 2);

            var preview = _input.GetMovePreview(_engine, unit.Position);

            Assert.AreEqual(unit.Id, preview.Unit);
            Assert.IsTrue(preview.IsOwn);
            Assert.IsFalse(preview.IsPinned);
            CollectionAssert.AreEquivalent(_engine.ReachableCells(unit), preview.Cells);
            Assert.AreEqual(InteractionMode.Idle, _input.Mode, "Наведение ничего не выбирает.");
        }

        [Test]
        public void HoverEnemy_ShowsItsMoves()
        {
            var enemy = _engine.Spawn(PlayerId.Right, 5, 2);

            var preview = _input.GetMovePreview(_engine, enemy.Position);

            Assert.IsFalse(preview.IsOwn);
            CollectionAssert.AreEquivalent(_engine.ReachableCells(enemy), preview.Cells);
            CollectionAssert.IsNotEmpty(preview.Cells);
        }

        [Test]
        public void HoverEnemy_ThatMovedOnItsTurn_StillShowsNextTurnMoves()
        {
            var enemy = _engine.Spawn(PlayerId.Right, 5, 2);
            _engine.EndTurn().AssertAccepted();
            _engine.Move(enemy, 6, 2).AssertAccepted();
            _engine.EndTurn().AssertAccepted();
            Assert.IsTrue(enemy.HasMoved);

            CollectionAssert.AreEquivalent(_engine.ReachableCells(enemy), _input.GetMovePreview(_engine, enemy.Position).Cells);
        }

        [Test]
        public void HoverEnemy_JustSummoned_ShowsMoves()
        {
            var enemy = _engine.Spawn(PlayerId.Right, 5, 2, summoningSick: true);
            CollectionAssert.IsNotEmpty(_input.GetMovePreview(_engine, enemy.Position).Cells, "В свой ход он уже сможет ходить.");
        }

        [Test]
        public void HoverOwnUnit_AlreadyMoved_ShowsNothing()
        {
            var unit = _engine.Spawn(PlayerId.Left, 3, 2);
            _engine.Move(unit, 4, 2).AssertAccepted();

            var preview = _input.GetMovePreview(_engine, unit.Position);

            Assert.AreEqual(unit.Id, preview.Unit);
            CollectionAssert.IsEmpty(preview.Cells);
        }

        [Test]
        public void HoverOwnUnit_JustSummoned_ShowsNothing()
        {
            var unit = _engine.Spawn(PlayerId.Left, 3, 2, summoningSick: true);
            CollectionAssert.IsEmpty(_input.GetMovePreview(_engine, unit.Position).Cells);
        }

        [TestCase(PlayerId.Left)]
        [TestCase(PlayerId.Right)]
        public void HoverStunned_ShowsNothing(PlayerId owner)
        {
            var unit = _engine.Spawn(owner, 4, 2);
            unit.StunnedTurns = 1;
            CollectionAssert.IsEmpty(_input.GetMovePreview(_engine, unit.Position).Cells);
        }

        [Test]
        public void HoverOwnUnit_DuringEnemyTurn_ShowsNextTurnMoves()
        {
            var unit = _engine.Spawn(PlayerId.Left, 3, 2);
            _engine.Move(unit, 4, 2).AssertAccepted();
            _engine.EndTurn().AssertAccepted();

            var preview = _input.GetMovePreview(_engine, unit.Position);

            Assert.IsTrue(preview.IsOwn);
            CollectionAssert.AreEquivalent(_engine.ReachableCells(unit), preview.Cells);
        }

        [Test]
        public void HoverEmptyCell_ShowsNothing()
        {
            Assert.IsTrue(_input.GetMovePreview(_engine, P(4, 4)).IsNone);
            Assert.IsTrue(_input.GetMovePreview(_engine, null).IsNone);
        }

        [Test]
        public void ClickOwnUnit_PinsItsMoves_WhileHoveringElsewhere()
        {
            var unit = _engine.Spawn(PlayerId.Left, 3, 2);
            var enemy = _engine.Spawn(PlayerId.Right, 6, 2);
            _input.ClickCell(_engine, unit.Position);

            var preview = _input.GetMovePreview(_engine, enemy.Position);

            Assert.AreEqual(unit.Id, preview.Unit);
            Assert.IsTrue(preview.IsPinned);
            CollectionAssert.AreEquivalent(_engine.ReachableCells(unit), preview.Cells);
        }

        [Test]
        public void ClickSelectedUnitAgain_Unpins()
        {
            var unit = _engine.Spawn(PlayerId.Left, 3, 2);
            _input.ClickCell(_engine, unit.Position);
            _input.ClickCell(_engine, unit.Position);

            Assert.AreEqual(InteractionMode.Idle, _input.Mode);
            Assert.IsFalse(_input.GetMovePreview(_engine, P(4, 4)).IsPinned);
        }

        [Test]
        public void CardSelected_NoMovePreview()
        {
            var unit = _engine.Spawn(PlayerId.Left, 3, 2);
            _engine.SetMana(PlayerId.Left, 6);
            var card = _engine.GiveCard(PlayerId.Left, CardIds.FireballPoint);
            _input.ClickCard(_engine, card.Id);

            Assert.IsTrue(_input.GetMovePreview(_engine, unit.Position).IsNone);
        }

        [Test]
        public void PathPreview_IsExactlyThePathTheUnitWalks()
        {
            var unit = _engine.Spawn(PlayerId.Left, 3, 2, new UnitStats("runner", 3, 1, 3));
            _engine.Spawn(PlayerId.Right, 4, 2); // враг на прямой — путь в обход, диагональ стоит 2
            _input.ClickCell(_engine, unit.Position);
            var target = P(5, 3);

            var preview = _input.GetPathPreview(_engine, target).ToList();
            var command = _input.ClickCell(_engine, target);
            Assert.IsInstanceOf<MoveCommand>(command);
            var result = _engine.Execute(command);
            result.AssertAccepted();

            var moved = result.Events.OfType<UnitMoved>().Single();
            CollectionAssert.AreEqual(preview, moved.Path);
            Assert.IsFalse(preview.Contains(P(4, 2)), "Сквозь врага нельзя.");
        }
    }
}
