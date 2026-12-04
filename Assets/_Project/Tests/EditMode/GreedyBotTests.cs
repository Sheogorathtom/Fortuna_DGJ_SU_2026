using System;
using System.Linq;
using Fortuna.AI;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    public class GreedyBotTests
    {
        private readonly GreedyBot _bot = new GreedyBot();

        [Test]
        public void TakesLethal_WhenEnemyGeneralCanBeKilled()
        {
            var engine = StartLeftFirst();
            var enemyGeneral = engine.State.GetGeneral(PlayerId.Right);
            enemyGeneral.Hp = 2;
            var attacker = engine.Spawn(PlayerId.Left, 7, 2);

            var command = _bot.ChooseAction(engine, PlayerId.Left);

            Assert.IsInstanceOf<AttackCommand>(command, "Direct lethal attack beats every other action.");
            Assert.AreEqual(attacker.Id, ((AttackCommand)command).AttackerId);
            engine.Execute(command).AssertAccepted();
            Assert.AreEqual(PlayerId.Left, engine.State.Winner);
        }

        [Test]
        public void TakesLethal_ByMovingFirst()
        {
            var engine = StartLeftFirst();
            engine.State.GetGeneral(PlayerId.Right).Hp = 2;
            engine.Spawn(PlayerId.Left, 5, 2); // ход 2 → (7,2), затем удар по генералу на (8,2)

            PlayOwnTurn(engine, PlayerId.Left);

            Assert.AreEqual(PlayerId.Left, engine.State.Winner);
        }

        [Test]
        public void SummonsMinion_WhenManaAllows()
        {
            var engine = StartLeftFirst();
            engine.GiveCard(PlayerId.Left, CardIds.Minion);
            engine.SetMana(PlayerId.Left, 3);

            var command = _bot.ChooseAction(engine, PlayerId.Left);

            Assert.IsInstanceOf<PlayCardCommand>(command);
            Assert.IsTrue(engine.Execute(command).IsAccepted);
        }

        [Test]
        public void KillsEnemyMinion_DuringItsTurn()
        {
            var engine = StartLeftFirst();
            var mine = engine.Spawn(PlayerId.Left, 4, 2);
            var enemy = engine.Spawn(PlayerId.Right, 5, 2, Healer); // 3 HP, 2 ATK: мой миньон (4 ATK) убивает и выживает

            PlayOwnTurn(engine, PlayerId.Left);

            Assert.IsFalse(engine.State.TryGetUnit(enemy.Id, out _), "Enemy minion should be dead.");
            Assert.IsTrue(engine.State.TryGetUnit(mine.Id, out _), "My minion survives the counter.");
        }

        [Test]
        public void NotItsTurn_ReturnsEndTurnForItsSide()
        {
            var engine = StartLeftFirst();
            var command = _bot.ChooseAction(engine, PlayerId.Right);
            Assert.IsInstanceOf<EndTurnCommand>(command);
            Assert.IsFalse(engine.Validate(command).IsValid);
        }

        /// <summary>Бот против бота: каждая команда принята движком, партия заканчивается.</summary>
        [TestCase(1)]
        [TestCase(2)]
        public void BotVsBot_AlwaysLegal_AndFinishes(int seed)
        {
            var engine = Start(seed: seed);
            for (int step = 0; step < 5000 && !engine.State.IsOver; step++)
            {
                var command = _bot.ChooseAction(engine, engine.State.CurrentPlayer);
                engine.Execute(command).AssertAccepted();
            }
            Assert.IsTrue(engine.State.IsOver, $"Game did not finish, turn {engine.State.TurnNumber}.");
        }

        /// <summary>Бот обыгрывает случайного игрока (стороны чередуются).</summary>
        [Test]
        public void BeatsRandomPlayer_InMostGames()
        {
            const int games = 6;
            int wins = 0;
            for (int game = 0; game < games; game++)
            {
                var botSide = game % 2 == 0 ? PlayerId.Left : PlayerId.Right;
                var engine = Start(seed: 100 + game);
                var random = new Random(game);

                for (int step = 0; step < 5000 && !engine.State.IsOver; step++)
                {
                    var command = engine.State.CurrentPlayer == botSide
                        ? _bot.ChooseAction(engine, botSide)
                        : RandomAction(engine, random);
                    engine.Execute(command).AssertAccepted();
                }
                if (engine.State.Winner == botSide) wins++;
            }
            Assert.GreaterOrEqual(wins, games - 1, $"Bot won {wins}/{games}.");
        }

        /// <summary>Бот делает действия, пока сам не закончит ход (или партия не кончится).</summary>
        private void PlayOwnTurn(GameEngine engine, PlayerId side)
        {
            for (int i = 0; i < 100 && !engine.State.IsOver && engine.State.CurrentPlayer == side; i++)
                engine.Execute(_bot.ChooseAction(engine, side)).AssertAccepted();
        }

        private static ICommand RandomAction(GameEngine engine, Random random)
        {
            var actions = LegalActions.Enumerate(engine);
            var nonEnd = actions.Where(a => !(a is EndTurnCommand)).ToList();
            return nonEnd.Count > 0 && random.NextDouble() < 0.85
                ? nonEnd[random.Next(nonEnd.Count)]
                : actions.First(a => a is EndTurnCommand);
        }
    }
}
