using System.Linq;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Match;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>
    /// Лимит ходов (уточнение пользователя): по умолчанию его нет. Если задан — после последнего хода
    /// побеждает генерал с большим HP, поровну — ничья.
    /// </summary>
    public class TurnLimitTests
    {
        private static GameEngine StartWithLimit(int limit) => Start(new GameRules { TurnLimit = limit });

        private static void SetGeneralHp(GameEngine engine, PlayerId player, int hp) => engine.State.GetGeneral(player).Hp = hp;

        [Test]
        public void ByDefault_ThereIsNoLimit()
        {
            Assert.AreEqual(0, new GameRules().TurnLimit);
            var engine = Start();
            for (int i = 0; i < 200; i++) engine.EndTurn().AssertAccepted();
            Assert.IsFalse(engine.State.IsOver);
            Assert.AreEqual(201, engine.State.TurnNumber);
        }

        [Test]
        public void BeforeLastTurnEnds_BattleGoesOn()
        {
            var engine = StartWithLimit(4);
            for (int i = 0; i < 3; i++) engine.EndTurn().AssertAccepted();
            Assert.AreEqual(4, engine.State.TurnNumber);
            Assert.IsFalse(engine.State.IsOver);
        }

        [Test]
        public void AfterLastTurn_GeneralWithMoreHpWins()
        {
            var engine = StartWithLimit(4);
            for (int i = 0; i < 3; i++) engine.EndTurn().AssertAccepted();
            SetGeneralHp(engine, PlayerId.Left, 7);
            SetGeneralHp(engine, PlayerId.Right, 12);

            var result = engine.EndTurn();

            result.AssertAccepted();
            Assert.IsTrue(engine.State.IsOver);
            Assert.AreEqual(PlayerId.Right, engine.State.Winner);
            Assert.AreEqual(BattleEndReason.TurnLimit, engine.State.EndReason);
            Assert.AreEqual(4, engine.State.TurnNumber, "Следующий ход не начинается.");
            var over = result.Events.OfType<GameOver>().Single();
            Assert.AreEqual(PlayerId.Right, over.Winner);
            Assert.AreEqual(BattleEndReason.TurnLimit, over.Reason);
            Assert.IsFalse(result.Events.OfType<TurnStarted>().Any());
        }

        [Test]
        public void AfterLastTurn_EqualGeneralHp_IsDraw()
        {
            var engine = StartWithLimit(2);
            engine.EndTurn().AssertAccepted();
            SetGeneralHp(engine, PlayerId.Left, 9);
            SetGeneralHp(engine, PlayerId.Right, 9);

            engine.EndTurn().AssertAccepted();

            Assert.IsTrue(engine.State.IsDraw);
            Assert.AreEqual(BattleEndReason.TurnLimit, engine.State.EndReason);
        }

        [Test]
        public void AfterLimit_CommandsAreRejected()
        {
            var engine = StartWithLimit(1);
            engine.EndTurn().AssertAccepted();
            Assert.IsTrue(engine.State.IsOver);
            Assert.IsFalse(engine.EndTurn().IsAccepted);
        }

        [Test]
        public void GeneralKilled_ReasonIsGeneralKilled()
        {
            var engine = StartLeftFirst(new GameRules { TurnLimit = 30 });
            var enemy = engine.State.GetGeneral(PlayerId.Right);
            enemy.Hp = 1;
            var attacker = engine.Spawn(PlayerId.Left, enemy.Position.Col - 1, enemy.Position.Row);

            var result = engine.Attack(attacker, enemy);

            result.AssertAccepted();
            Assert.AreEqual(PlayerId.Left, engine.State.Winner);
            Assert.AreEqual(BattleEndReason.GeneralKilled, result.Events.OfType<GameOver>().Single().Reason);
        }

        [Test]
        public void Clone_KeepsEndReason()
        {
            var engine = StartWithLimit(1);
            engine.EndTurn().AssertAccepted();
            Assert.AreEqual(BattleEndReason.TurnLimit, engine.State.Clone().EndReason);
        }

        [Test]
        public void NegativeLimit_IsInvalid()
        {
            Assert.Throws<System.InvalidOperationException>(() => new GameRules { TurnLimit = -1 }.Validate());
        }

        [Test]
        public void Match_RoundEndedByLimit_CarriesReason_AndCountsWin()
        {
            var rules = new MatchRules();
            rules.Battle.TurnLimit = 2;
            var match = new MatchEngine(rules, Seed);
            match.Start();
            match.FinishAuctionAndBeginBattle();

            var first = match.Battle.State.CurrentPlayer;
            match.Execute(new EndTurnCommand(first)).AssertAccepted();
            match.Battle.State.GetGeneral(PlayerId.Left).Hp = 20;
            match.Battle.State.GetGeneral(PlayerId.Right).Hp = 5;
            var result = match.Execute(new EndTurnCommand(first.Opponent()));

            result.AssertAccepted();
            var ended = result.Events.OfType<RoundEnded>().Single();
            Assert.AreEqual(PlayerId.Left, ended.Winner);
            Assert.AreEqual(BattleEndReason.TurnLimit, ended.Reason);
            Assert.AreEqual(1, match.State.WinsOf(PlayerId.Left));
        }
    }
}
