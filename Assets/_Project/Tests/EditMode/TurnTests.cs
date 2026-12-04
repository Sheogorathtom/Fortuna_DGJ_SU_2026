using System.Linq;
using Fortuna.Core.Commands;
using Fortuna.Core.Events;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    public class TurnTests
    {
        [Test]
        public void EndTurn_PassesTurnToOpponent_AndIncrementsCounter()
        {
            var engine = Start();
            var result = engine.EndTurn();

            result.AssertAccepted();
            Assert.AreEqual(PlayerId.Left, engine.State.CurrentPlayer);
            Assert.AreEqual(2, engine.State.TurnNumber);

            var ended = (TurnEnded)result.Events.First(e => e is TurnEnded);
            var started = (TurnStarted)result.Events.First(e => e is TurnStarted);
            Assert.AreEqual(PlayerId.Right, ended.Player);
            Assert.AreEqual(PlayerId.Left, started.Player);
        }

        [Test]
        public void EndTurn_ByWrongPlayer_IsRejected()
        {
            var engine = Start(); // ходит Right
            engine.Execute(new EndTurnCommand(PlayerId.Left)).AssertRejected(RuleViolation.NotYourTurn);
            Assert.AreEqual(PlayerId.Right, engine.State.CurrentPlayer);
        }

        [Test]
        public void Commands_BeforeStartBattle_AreRejected()
        {
            var engine = Engine.GameEngine.CreateNew(new GameRules());
            engine.Execute(new EndTurnCommand(PlayerId.Right)).AssertRejected(RuleViolation.GameNotStarted);
        }

        [Test]
        public void SummonedUnit_CannotActThisTurn_ButCanOnOwnersNextTurn()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 2, 2, summoningSick: true);

            engine.Move(unit, 3, 2).AssertRejected(RuleViolation.UnitIsSummoningSick);

            engine.EndTurn(); // ход Right — юнит Left всё ещё «только что призван»
            Assert.IsTrue(unit.IsSummoningSick);

            engine.EndTurn(); // снова Left
            Assert.IsFalse(unit.IsSummoningSick);
            engine.Move(unit, 3, 2).AssertAccepted();
        }

        [Test]
        public void MoveAndAttackFlags_ResetAtOwnersNextTurn_Only()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 2, 2);
            engine.Move(unit, 3, 2).AssertAccepted();
            unit.MarkAttacked();

            engine.EndTurn(); // Right
            Assert.IsTrue(unit.HasMoved);
            Assert.IsTrue(unit.HasAttacked);

            engine.EndTurn(); // Left
            Assert.IsFalse(unit.HasMoved);
            Assert.IsFalse(unit.HasAttacked);
        }
    }
}
