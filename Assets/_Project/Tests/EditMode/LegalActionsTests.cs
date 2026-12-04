using System;
using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    public class LegalActionsTests
    {
        [Test]
        public void AtStart_IncludesEndTurn_GeneralMoves_AndAffordableCards()
        {
            var engine = Start();
            var actions = LegalActions.Enumerate(engine);

            Assert.IsTrue(actions.Any(a => a is EndTurnCommand));
            Assert.IsTrue(actions.OfType<MoveCommand>().Any());
            Assert.IsTrue(actions.OfType<PlayCardCommand>().Any(), "2 маны хватает на способности за 2.");
            Assert.IsTrue(actions.All(a => a.Issuer == PlayerId.Right));
        }

        [Test]
        public void EveryListedAction_IsAcceptedByEngine()
        {
            var engine = StartLeftFirst();
            engine.SetMana(PlayerId.Left, 6);
            engine.GiveCard(PlayerId.Left, CardIds.Healer);
            engine.Spawn(PlayerId.Right, 1, 3);

            foreach (var action in LegalActions.Enumerate(engine))
            {
                var sim = engine.CloneForSimulation();
                Assert.IsTrue(sim.Execute(action).IsAccepted, action.GetType().Name);
            }
        }

        [Test]
        public void Healer_EveryOption_TargetsFriendlyUnit()
        {
            var engine = StartLeftFirst();
            engine.SetMana(PlayerId.Left, 6);
            engine.Spawn(PlayerId.Right, 3, 3);
            var healer = engine.GiveCard(PlayerId.Left, CardIds.Healer);
            var summons = LegalActions.Enumerate(engine).OfType<PlayCardCommand>().Where(c => c.CardId == healer.Id).ToList();

            Assert.IsNotEmpty(summons);
            Assert.IsTrue(summons.All(c => c.Target.HasValue && engine.State.GetUnitAt(c.Target.Value)?.Owner == PlayerId.Left));
        }

        [Test]
        public void DiagonalAbility_ListsBothVariants_ForEveryCell()
        {
            var engine = StartLeftFirst();
            engine.SetMana(PlayerId.Left, 6);
            var card = engine.GiveCard(PlayerId.Left, CardIds.HealDiagonal);
            var casts = LegalActions.Enumerate(engine).OfType<PlayCardCommand>().Where(c => c.CardId == card.Id).ToList();

            Assert.AreEqual(45 * 2, casts.Count);
        }

        [Test]
        public void GameOver_HasNoActions()
        {
            var engine = StartLeftFirst();
            engine.State.IsOver = true;
            Assert.IsEmpty(LegalActions.Enumerate(engine));
        }

        /// <summary>
        /// Fuzz: обе стороны делают случайные разрешённые действия до конца партии.
        /// Ловит исключения и рассинхрон доски и юнитов на тысячах реальных ситуаций.
        /// </summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void RandomGames_RunToTheEnd_WithoutBreakingInvariants(int seed)
        {
            var engine = Start(seed: seed);
            var random = new Random(seed);

            for (int step = 0; step < 3000 && !engine.State.IsOver; step++)
            {
                var actions = LegalActions.Enumerate(engine);
                Assert.IsNotEmpty(actions, "У текущего игрока всегда есть хотя бы «Дальше».");

                // Чаще действуем, реже заканчиваем ход — партия получается насыщенной.
                var nonEnd = actions.Where(a => !(a is EndTurnCommand)).ToList();
                var action = nonEnd.Count > 0 && random.NextDouble() < 0.85
                    ? nonEnd[random.Next(nonEnd.Count)]
                    : actions.First(a => a is EndTurnCommand);

                engine.Execute(action).AssertAccepted();
                AssertInvariants(engine.State, engine.Rules);
            }

            // Колоды больше нет, поэтому случайная партия не обязана закончиться: проверяем только инварианты.
        }

        private static void AssertInvariants(GameState state, GameRules rules)
        {
            foreach (var unit in state.Units)
            {
                Assert.IsTrue(unit.IsAlive, $"{unit} should have been removed.");
                Assert.LessOrEqual(unit.Hp, unit.MaxHp);
                Assert.AreEqual(unit.Id, state.Board.GetUnitIdAt(unit.Position));
            }
            int occupied = state.Board.AllCells().Count(c => !state.Board.IsEmpty(c));
            Assert.AreEqual(state.Units.Count(), occupied);

            foreach (var id in new[] { PlayerId.Left, PlayerId.Right })
            {
                var player = state.GetPlayer(id);
                Assert.LessOrEqual(player.Hand.Count, DefaultCards.CreateSampleHand().Count, "Руки только уменьшаются.");
                Assert.GreaterOrEqual(player.Mana, 0);
                Assert.LessOrEqual(player.MaxMana, rules.MaxMana);
            }
        }
    }
}
