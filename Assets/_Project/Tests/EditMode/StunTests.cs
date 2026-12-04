using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>
    /// Стан: оглушённый не ходит и не атакует свой следующий ход, но отвечает на атаку.
    /// Свой юнит, оглушённый в свой ход, теряет остаток хода и весь следующий (уточнение пользователя).
    /// </summary>
    public class StunTests
    {
        private static GameEngine Setup()
        {
            var engine = StartLeftFirst();
            engine.SetMana(PlayerId.Left, 6);
            return engine;
        }

        [Test]
        public void StunnedEnemy_SkipsItsNextTurn_ThenRecovers()
        {
            var engine = Setup();
            var enemy = engine.Spawn(PlayerId.Right, 5, 2);

            var result = engine.CastNew(PlayerId.Left, CardIds.StunPoint, 5, 2);
            result.AssertAccepted();
            Assert.AreEqual(1, result.Events.OfType<UnitStunned>().Single().Turns);

            engine.EndTurn(); // ход Right
            Assert.IsTrue(enemy.IsStunned);
            engine.Move(enemy, 5, 3).AssertRejected(RuleViolation.UnitIsStunned);

            var ended = engine.EndTurn().Events; // конец хода Right — стан снят
            Assert.IsTrue(ended.OfType<UnitStunEnded>().Any(e => e.UnitId == enemy.Id));
            Assert.IsFalse(enemy.IsStunned);

            engine.EndTurn(); // конец хода Left — Right снова может ходить этим юнитом
            engine.Move(enemy, 5, 3).AssertAccepted();
        }

        [Test]
        public void StunnedUnit_StillCountersAttack()
        {
            var engine = Setup();
            var mine = engine.Spawn(PlayerId.Left, 4, 2);
            var enemy = engine.Spawn(PlayerId.Right, 5, 2);
            engine.CastNew(PlayerId.Left, CardIds.StunPoint, 5, 2).AssertAccepted();

            var result = engine.Attack(mine, enemy);

            result.AssertAccepted();
            Assert.IsTrue(result.Events.OfType<UnitDamaged>().Any(e => e.UnitId == mine.Id && e.Amount == 4), "Оглушённый отвечает.");
        }

        [Test]
        public void StunnedUnit_CannotAttack()
        {
            var engine = Setup();
            var enemy = engine.Spawn(PlayerId.Right, 5, 2);
            var mine = engine.Spawn(PlayerId.Left, 4, 2);
            engine.CastNew(PlayerId.Left, CardIds.StunPoint, 5, 2).AssertAccepted();
            engine.EndTurn();

            engine.Attack(enemy, mine).AssertRejected(RuleViolation.UnitIsStunned);
        }

        [Test]
        public void OwnUnit_StunnedOnOwnTurn_LosesRestOfTurn_AndNextTurn()
        {
            var engine = Setup();
            var mine = engine.Spawn(PlayerId.Left, 2, 2);

            var result = engine.CastNew(PlayerId.Left, CardIds.StunPoint, 2, 2);
            Assert.AreEqual(2, result.Events.OfType<UnitStunned>().Single().Turns);
            engine.Move(mine, 3, 2).AssertRejected(RuleViolation.UnitIsStunned);

            engine.EndTurn(); // Right
            engine.EndTurn(); // Left — следующий свой ход тоже пропускает
            Assert.IsTrue(mine.IsStunned);
            engine.Move(mine, 3, 2).AssertRejected(RuleViolation.UnitIsStunned);

            engine.EndTurn(); // Right
            engine.EndTurn(); // Left
            engine.Move(mine, 3, 2).AssertAccepted();
        }

        [Test]
        public void StunRow_HitsBothGenerals_WithOwnAndEnemyDurations()
        {
            var engine = Setup();
            engine.CastNew(PlayerId.Left, CardIds.StunRow, 4, 2).AssertAccepted();

            Assert.AreEqual(2, engine.State.GetGeneral(PlayerId.Left).StunnedTurns);
            Assert.AreEqual(1, engine.State.GetGeneral(PlayerId.Right).StunnedTurns);
        }

        [Test]
        public void StunSquare_StunsEveryoneIn3x3()
        {
            var engine = Setup();
            var a = engine.Spawn(PlayerId.Right, 5, 2);
            var b = engine.Spawn(PlayerId.Right, 6, 3);
            var c = engine.Spawn(PlayerId.Right, 7, 2);

            engine.CastNew(PlayerId.Left, CardIds.StunSquare, 5, 2).AssertAccepted();

            Assert.IsTrue(a.IsStunned);
            Assert.IsTrue(b.IsStunned);
            Assert.IsFalse(c.IsStunned);
        }

        [Test]
        public void RepeatedStun_DoesNotStack()
        {
            var engine = Setup();
            var enemy = engine.Spawn(PlayerId.Right, 5, 2);
            engine.CastNew(PlayerId.Left, CardIds.StunPoint, 5, 2).AssertAccepted();
            var second = engine.CastNew(PlayerId.Left, CardIds.StunPoint, 5, 2);

            second.AssertAccepted();
            Assert.AreEqual(1, enemy.StunnedTurns);
            Assert.IsEmpty(second.Events.OfType<UnitStunned>());
        }

        [Test]
        public void Clone_CopiesStun()
        {
            var engine = Setup();
            var enemy = engine.Spawn(PlayerId.Right, 5, 2);
            engine.CastNew(PlayerId.Left, CardIds.StunPoint, 5, 2).AssertAccepted();

            var copy = engine.State.Clone();
            Assert.AreEqual(1, copy.GetUnit(enemy.Id).StunnedTurns);
        }
    }
}
