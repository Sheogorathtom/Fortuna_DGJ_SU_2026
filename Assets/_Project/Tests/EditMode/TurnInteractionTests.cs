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
        public void HealerCard_PlacementThenTarget_OrSkip()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.Healer);
            _engine.SetMana(PlayerId.Left, 6);

            _input.ClickCard(_engine, card.Id);
            Assert.IsNull(_input.ClickCell(_engine, P(1, 2)));
            Assert.AreEqual(InteractionMode.CardTarget, _input.Mode);
            Assert.IsTrue(_input.CanSkipTarget(_engine));

            var command = (PlayCardCommand)_input.SkipTarget(_engine);
            Assert.AreEqual(P(1, 2), command.Placement);
            Assert.IsTrue(command.TargetId.IsNone);
            _engine.Execute(command).AssertAccepted();
        }

        [Test]
        public void HealerCard_TargetClick_BuildsSummonWithTarget()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.Healer);
            _engine.SetMana(PlayerId.Left, 6);

            _input.ClickCard(_engine, card.Id);
            _input.ClickCell(_engine, P(1, 2));
            var command = (PlayCardCommand)_input.ClickCell(_engine, _general.Position);

            Assert.AreEqual(_general.Id, command.TargetId);
            _engine.Execute(command).AssertAccepted();
        }

        [Test]
        public void StrikeCard_RequiresTarget_IgnoresGeneral()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.Strike);
            var enemy = _engine.Spawn(PlayerId.Right, 5, 2);
            _engine.SetMana(PlayerId.Left, 6);

            _input.ClickCard(_engine, card.Id);
            Assert.AreEqual(InteractionMode.CardTarget, _input.Mode);
            Assert.IsFalse(_input.CanSkipTarget(_engine));
            Assert.IsNull(_input.ClickCell(_engine, _general.Position), "Generals are not valid Strike targets.");

            var command = (PlayCardCommand)_input.ClickCell(_engine, enemy.Position);
            Assert.AreEqual(enemy.Id, command.TargetId);
            _engine.Execute(command).AssertAccepted();
        }

        [Test]
        public void BlastCard_ConfirmByClickingCardAgain()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.Blast);
            _engine.SetMana(PlayerId.Left, 6);

            _input.ClickCard(_engine, card.Id);
            Assert.AreEqual(InteractionMode.CardConfirm, _input.Mode);
            Assert.AreEqual(_engine.State.Units.Count(), _input.GetHighlights(_engine).Count);

            _engine.Execute(_input.ClickCard(_engine, card.Id)).AssertAccepted();
        }

        [Test]
        public void UnaffordableCard_CanOnlyBeReplaced()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.Minion);
            _engine.SetMana(PlayerId.Left, 0);

            _input.ClickCard(_engine, card.Id);
            Assert.AreEqual(InteractionMode.CardUnaffordable, _input.Mode);
            Assert.IsEmpty(_input.GetHighlights(_engine));
            Assert.IsTrue(_input.CanReplace(_engine));

            _engine.Execute(_input.Replace(_engine)).AssertAccepted();
            Assert.IsFalse(_input.CanReplace(_engine));
        }

        [Test]
        public void Sync_DropsCardThatLeftHand()
        {
            var card = _engine.GiveCard(PlayerId.Left, CardIds.Blast);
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
