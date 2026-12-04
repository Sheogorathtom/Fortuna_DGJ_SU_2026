using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>
    /// Итерация 2, баг 1.1: карты в бою не кончаются. В руке HandSize (4) случайных из купленных 7,
    /// сыгранная карта сразу возвращается в колоду, рука добирается в начале следующего своего хода.
    /// </summary>
    public class HandDrawTests
    {
        private static readonly string[] Fireballs = Enumerable.Repeat(CardIds.FireballPoint, 7).ToArray();

        private static GameEngine StartWith(string[] left, string[] right = null, GameRules rules = null, int seed = Seed)
        {
            var engine = GameEngine.CreateNew(rules ?? new GameRules(), seed);
            engine.StartBattle(new BattleSetup(PlayerId.Left, left, right ?? Fireballs));
            return engine;
        }

        private static CommandResult PlayFirst(GameEngine engine) =>
            engine.Cast(PlayerId.Left, engine.State.GetPlayer(PlayerId.Left).Hand[0], 4, 0);

        [Test]
        public void PlayedCard_ReturnsToDeckAtOnce_HandRefilledOnNextOwnTurn()
        {
            var engine = StartWith(Fireballs);
            var left = engine.State.GetPlayer(PlayerId.Left);
            var played = left.Hand[0];

            PlayFirst(engine).AssertAccepted();
            Assert.AreEqual(3, left.Hand.Count, "Замена — не сразу, а в начале следующего своего хода.");
            Assert.AreEqual(4, left.Deck.Count);
            Assert.Contains(played, left.Deck.ToList(), "Сыгранная карта сразу в колоде.");

            engine.EndTurn().AssertAccepted();               // ход бота: рука игрока не меняется
            Assert.AreEqual(3, left.Hand.Count);
            var result = engine.EndTurn();                   // снова ход игрока
            result.AssertAccepted();
            Assert.AreEqual(4, left.Hand.Count);
            Assert.AreEqual(3, left.Deck.Count);
            Assert.AreEqual(1, result.Events.OfType<CardDealt>().Count(e => e.Player == PlayerId.Left));
        }

        [Test]
        public void Cards_NeverRunOut()
        {
            var engine = StartWith(Fireballs);
            var left = engine.State.GetPlayer(PlayerId.Left);
            int played = 0;

            for (int turn = 0; turn < 15; turn++)
            {
                Assert.AreEqual(4, left.Hand.Count, $"Ход {turn + 1}: в руке снова 4.");
                PlayFirst(engine).AssertAccepted();
                played++;
                engine.EndTurn().AssertAccepted();
                engine.EndTurn().AssertAccepted();
            }

            Assert.AreEqual(15, played, "Больше 7 розыгрышей за бой.");
            Assert.AreEqual(7, left.Hand.Count + left.Deck.Count, "Карт по-прежнему 7.");
        }

        [Test]
        public void UnitCard_CanComeBack_WhileItsUnitIsAlive()
        {
            var engine = StartWith(Enumerable.Repeat(CardIds.Minion, 7).ToArray());
            var left = engine.State.GetPlayer(PlayerId.Left);
            var card = left.Hand[0];
            engine.SetMana(PlayerId.Left, 6);

            engine.Summon(PlayerId.Left, card, 1, 2).AssertAccepted();

            Assert.IsTrue(engine.State.Units.Any(u => u.DefinitionId == CardIds.Minion && u.IsAlive));
            Assert.Contains(card, left.Deck.ToList(), "Карта живого юнита уже в колоде и может выпасть снова.");
        }

        [Test]
        public void Draw_IsRandomButDeterministicBySeed()
        {
            var bought = new[] { CardIds.Minion, CardIds.Healer, CardIds.Mage, CardIds.FireballPoint, CardIds.HealDiagonal, CardIds.StunRow, CardIds.FireballSquare };
            string Hand(int seed) => string.Join(",", StartWith(bought, seed: seed).State.GetPlayer(PlayerId.Left).Hand.Select(c => c.Definition.Id));

            Assert.AreEqual(Hand(7), Hand(7), "Одно зерно — одна раздача.");
            Assert.IsTrue(Enumerable.Range(1, 20).Select(Hand).Distinct().Count() > 1, "Раздача случайна.");
        }

        [Test]
        public void HandSize_ComesFromRules()
        {
            var engine = StartWith(Fireballs, rules: new GameRules { HandSize = 2 });
            Assert.AreEqual(2, engine.State.GetPlayer(PlayerId.Left).Hand.Count);
            Assert.AreEqual(5, engine.State.GetPlayer(PlayerId.Left).Deck.Count);
        }

        [Test]
        public void HandSizeAboveBought_AllCardsInHand()
        {
            var engine = StartWith(Fireballs, rules: new GameRules { HandSize = 10 });
            Assert.AreEqual(7, engine.State.GetPlayer(PlayerId.Left).Hand.Count);
            Assert.AreEqual(0, engine.State.GetPlayer(PlayerId.Left).Deck.Count);
        }

        [Test]
        public void ZeroHandSize_IsInvalid()
        {
            Assert.Throws<System.InvalidOperationException>(() => new GameRules { HandSize = 0 }.Validate());
        }

        [Test]
        public void Clone_CopiesDeck_Independently()
        {
            var engine = StartWith(Fireballs);
            var copy = engine.State.Clone();
            PlayFirst(engine).AssertAccepted();

            Assert.AreEqual(3, copy.GetPlayer(PlayerId.Left).Deck.Count, "Копия не видит изменений оригинала.");
            Assert.AreEqual(4, engine.State.GetPlayer(PlayerId.Left).Deck.Count);
        }
    }
}
