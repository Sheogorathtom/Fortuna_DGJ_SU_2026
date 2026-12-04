using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Interaction;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    public class TurnInteractionTests
    {
        private GameEngine _engine;
        private TurnInteraction _input;
        private Unit _general;

        [SetUp]
        public void SetUp()
        {
            _engine = StartLeftFirst();
            _input = new TurnInteraction(PlayerId.Left);
            _general = _engine.State.GetGeneral(PlayerId.Left);
        }

        [Test]
        public void ClickOwnUnit_SelectsIt_AndHighlightsMoves()
        {
            Assert.IsNull(_input.ClickCell(_engine, _general.Position));
            Assert.AreEqual(InteractionMode.UnitSelected, _input.Mode);

            var highlights = _input.GetHighlights(_engine);
            Assert.IsTrue(highlights.Any(h => h.Kind == HighlightKind.Selected && h.Cell == _general.Position));
            CollectionAssert.AreEquivalent(_engine.ReachableCells(_general), highlights.Where(h => h.Kind == HighlightKind.Move).Select(h => h.Cell));
        }

        [Test]
        public void ClickReachableCell_ReturnsMove_AndKeepsSelection()
        {
            _input.ClickCell(_engine, _general.Position);
            var command = _input.ClickCell(_engine, P(1, 2));

            Assert.IsInstanceOf<MoveCommand>(command);
            _engine.Execute(command).AssertAccepted();
            _input.Sync(_engine);
            Assert.AreEqual(InteractionMode.UnitSelected, _input.Mode);
            Assert.IsFalse(_input.GetHighlights(_engine).Any(h => h.Kind == HighlightKind.Move), "Already moved.");
        }

        [Test]
        public void PathPreview_EndsAtHoveredCell_AndIsEmptyForUnreachable()
        {
            _input.ClickCell(_engine, _general.Position);

            var path = _input.GetPathPreview(_engine, P(2, 2));
            Assert.IsNotEmpty(path);
            Assert.AreEqual(P(2, 2), path[path.Count - 1]);
            Assert.IsEmpty(_input.GetPathPreview(_engine, P(8, 0)));

            _input.Cancel();
            Assert.IsEmpty(_input.GetPathPreview(_engine, P(2, 2)), "No unit selected — no preview.");
        }

        [Test]
        public void ClickAdjacentEnemy_ReturnsAttack()
        {
            var enemy = _engine.Spawn(PlayerId.Right, 1, 2);
            _input.ClickCell(_engine, _general.Position);

            Assert.IsTrue(_input.GetHighlights(_engine).Any(h => h.Kind == HighlightKind.Attack && h.Cell == enemy.Position));
            Assert.IsInstanceOf<AttackCommand>(_input.ClickCell(_engine, enemy.Position));
        }

        [Test]
        public void ClickEmptyUnreachableCell_ClearsSelection()
        {
            _input.ClickCell(_engine, _general.Position);
            Assert.IsNull(_input.ClickCell(_engine, P(8, 0)));
            Assert.AreEqual(InteractionMode.Idle, _input.Mode);
        }

        [Test]
        public void NotMyTurn_IgnoresInput()
        {
            var bot = new TurnInteraction(PlayerId.Right);
            Assert.IsNull(bot.ClickCell(_engine, _engine.State.GetGeneral(PlayerId.Right).Position));
            Assert.AreEqual(InteractionMode.Idle, bot.Mode);
            Assert.IsNull(bot.EndTurn(_engine));
        }

        [Test]
        public void MinionCard_PlacementThenSummon()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.Minion);
            _engine.SetMana(PlayerId.Left, 6);

            _input.ClickCard(_engine, card.Id);
            Assert.AreEqual(InteractionMode.CardPlacement, _input.Mode);
            Assert.IsTrue(_input.GetHighlights(_engine).All(h => h.Kind == HighlightKind.Summon));

            var command = _input.ClickCell(_engine, P(1, 2));
            Assert.IsInstanceOf<PlayCardCommand>(command);
            _engine.Execute(command).AssertAccepted();
            Assert.AreEqual(InteractionMode.Idle, _input.Mode);
        }

        [Test]
        public void HealerCard_PlacementThenFriendlyTarget()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.Healer);
            var enemy = _engine.Spawn(PlayerId.Right, 2, 2);
            _engine.SetMana(PlayerId.Left, 6);

            _input.ClickCard(_engine, card.Id);
            Assert.IsNull(_input.ClickCell(_engine, P(1, 2)));
            Assert.AreEqual(InteractionMode.CardTarget, _input.Mode);
            Assert.IsTrue(_input.GetHighlights(_engine).Any(h => h.Kind == HighlightKind.Target && h.Cell == _general.Position));

            Assert.IsNull(_input.ClickCell(_engine, enemy.Position), "Врага лечить нельзя — ждём свою цель.");
            Assert.IsNull(_input.ClickCell(_engine, P(4, 4)), "Пустая клетка не цель.");

            var command = (PlayCardCommand)_input.ClickCell(_engine, _general.Position);
            Assert.AreEqual(P(1, 2), command.Placement);
            Assert.AreEqual(_general.Position, command.Target);
            _engine.Execute(command).AssertAccepted();
        }

        [Test]
        public void MageCard_PlacementPreview_ShowsCross()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.Mage);
            _engine.SetMana(PlayerId.Left, 6);

            _input.ClickCard(_engine, card.Id);
            CollectionAssert.AreEquivalent(new[] { P(1, 3), P(1, 1), P(0, 2), P(2, 2) }, _input.GetAreaPreview(_engine, P(1, 2)));
            Assert.IsEmpty(_input.GetAreaPreview(_engine, P(5, 2)), "Туда призвать нельзя — превью нет.");
        }

        [Test]
        public void CellAbility_AnyCellIsTarget_PreviewMatchesArea()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.FireballSquare);
            _engine.SetMana(PlayerId.Left, 6);

            _input.ClickCard(_engine, card.Id);
            Assert.AreEqual(InteractionMode.CardTarget, _input.Mode);
            Assert.AreEqual(9, _input.GetAreaPreview(_engine, P(4, 2)).Count);

            var command = (PlayCardCommand)_input.ClickCell(_engine, P(4, 4));
            Assert.AreEqual(P(4, 4), command.Target);
            _engine.Execute(command).AssertAccepted();
        }

        [Test]
        public void DiagonalAbility_RotateChangesVariant_AndPreview()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.HealDiagonal);
            _engine.SetMana(PlayerId.Left, 6);

            _input.ClickCard(_engine, card.Id);
            Assert.IsTrue(_input.CanCycleVariant(_engine));
            var first = _input.GetAreaPreview(_engine, P(4, 2)).ToList();

            _input.CycleVariant(_engine);
            Assert.AreEqual(1, _input.Variant);
            var second = _input.GetAreaPreview(_engine, P(4, 2)).ToList();
            CollectionAssert.AreNotEquivalent(first, second);

            var command = (PlayCardCommand)_input.ClickCell(_engine, P(4, 2));
            Assert.AreEqual(1, command.Variant);
            _engine.Execute(command).AssertAccepted();

            _input.CycleVariant(_engine);
            Assert.AreEqual(0, _input.Variant, "Нечего поворачивать без выбранной карты.");
        }

        [Test]
        public void PointAbility_CannotRotate()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.StunPoint);
            _engine.SetMana(PlayerId.Left, 6);
            _input.ClickCard(_engine, card.Id);
            Assert.IsFalse(_input.CanCycleVariant(_engine));
        }

        [Test]
        public void HealBoardCard_ConfirmByClickingCardAgain_HighlightsWholeBoard()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.HealBoard);
            _engine.SetMana(PlayerId.Left, 6);

            _input.ClickCard(_engine, card.Id);
            Assert.AreEqual(InteractionMode.CardConfirm, _input.Mode);
            Assert.AreEqual(45, _input.GetHighlights(_engine).Count(h => h.Kind == HighlightKind.Area));

            _engine.Execute(_input.ClickCard(_engine, card.Id)).AssertAccepted();
        }

        [Test]
        public void UnaffordableCard_IsSelected_WithoutHighlights()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.Minion);
            _engine.SetMana(PlayerId.Left, 0);

            _input.ClickCard(_engine, card.Id);
            Assert.AreEqual(InteractionMode.CardUnaffordable, _input.Mode);
            Assert.IsEmpty(_input.GetHighlights(_engine));
            Assert.IsNull(_input.ClickCell(_engine, P(1, 2)), "Нельзя призвать без маны.");
        }

        [Test]
        public void Sync_DropsCardThatLeftHand()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.HealBoard);
            _engine.SetMana(PlayerId.Left, 6);
            _input.ClickCard(_engine, card.Id);

            _engine.Execute(PlayCardCommand.Cast(PlayerId.Left, card.Id)).AssertAccepted();
            _input.Sync(_engine);
            Assert.AreEqual(InteractionMode.Idle, _input.Mode);
        }

        [Test]
        public void EndTurn_ClearsSelection()
        {
            _input.ClickCell(_engine, _general.Position);
            _engine.Execute(_input.EndTurn(_engine)).AssertAccepted();
            _input.Sync(_engine);
            Assert.AreEqual(InteractionMode.Idle, _input.Mode);
        }
    }
}
