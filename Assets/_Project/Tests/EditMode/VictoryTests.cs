using System.Linq;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    public class VictoryTests
    {
        /// <summary>Генералы стоят рядом: Left (3,2), Right (4,2). Ходит Left.</summary>
        private static GameEngine StartWithAdjacentGenerals() => Start(new GameRules
        {
            FirstPlayer = PlayerId.Left,
            LeftGeneralStart = P(3, 2),
            RightGeneralStart = P(4, 2),
        });

        [Test]
        public void KillingEnemyGeneral_WinsTheMatch()
        {
            var engine = StartWithAdjacentGenerals();
            var enemyGeneral = engine.State.GetGeneral(PlayerId.Right);
            enemyGeneral.Hp = 2;
            var myGeneral = engine.State.GetGeneral(PlayerId.Left);

            var result = engine.Attack(myGeneral, enemyGeneral);

            result.AssertAccepted();
            Assert.IsTrue(engine.State.IsOver);
            Assert.AreEqual(PlayerId.Left, engine.State.Winner);
            Assert.IsFalse(engine.State.IsDraw);
            var gameOver = (GameOver)result.Events.Last();
            Assert.AreEqual(PlayerId.Left, gameOver.Winner);
        }

        [Test]
        public void BothGeneralsDie_IsDraw()
        {
            var engine = StartWithAdjacentGenerals();
            var left = engine.State.GetGeneral(PlayerId.Left);
            var right = engine.State.GetGeneral(PlayerId.Right);
            left.Hp = 2;
            right.Hp = 2;

            var result = engine.Attack(left, right); // удар и смертельный ответ

            result.AssertAccepted();
            Assert.IsTrue(engine.State.IsOver);
            Assert.IsNull(engine.State.Winner);
            Assert.IsTrue(engine.State.IsDraw);
            Assert.IsNull(((GameOver)result.Events.Last()).Winner);
        }

        [Test]
        public void AttackerGeneralKilledByCounter_Loses()
        {
            var engine = StartLeftFirst();
            var general = engine.State.GetGeneral(PlayerId.Left); // (0,2)
            general.Hp = 3;
            var enemy = engine.Spawn(PlayerId.Right, 1, 2, Minion); // 4 atk

            engine.Attack(general, enemy).AssertAccepted();

            Assert.IsTrue(engine.State.IsOver);
            Assert.AreEqual(PlayerId.Right, engine.State.Winner);
        }

        [Test]
        public void KillingMinions_DoesNotEndGame_NorHurtGeneral()
        {
            var engine = StartLeftFirst();
            var mine = engine.Spawn(PlayerId.Left, 3, 2, Minion);
            var enemy = engine.Spawn(PlayerId.Right, 4, 2, Minion);

            engine.Attack(mine, enemy).AssertAccepted();

            Assert.IsFalse(engine.State.IsOver);
            Assert.AreEqual(25, engine.State.GetGeneral(PlayerId.Left).Hp);
            Assert.AreEqual(25, engine.State.GetGeneral(PlayerId.Right).Hp);
        }

        [Test]
        public void AfterGameOver_AllCommandsAreRejected()
        {
            var engine = StartWithAdjacentGenerals();
            var right = engine.State.GetGeneral(PlayerId.Right);
            right.Hp = 1;
            engine.Attack(engine.State.GetGeneral(PlayerId.Left), right).AssertAccepted();

            engine.Execute(new EndTurnCommand(PlayerId.Left)).AssertRejected(RuleViolation.GameOver);
            engine.Move(engine.State.GetGeneral(PlayerId.Left), 2, 2).AssertRejected(RuleViolation.GameOver);
        }

        [Test]
        public void Clone_KeepsGameOverState()
        {
            var engine = StartWithAdjacentGenerals();
            var right = engine.State.GetGeneral(PlayerId.Right);
            right.Hp = 1;
            engine.Attack(engine.State.GetGeneral(PlayerId.Left), right);

            var copy = engine.State.Clone();
            Assert.IsTrue(copy.IsOver);
            Assert.AreEqual(PlayerId.Left, copy.Winner);
        }
    }
}
