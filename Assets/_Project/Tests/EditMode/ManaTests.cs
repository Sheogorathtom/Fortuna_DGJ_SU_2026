using System.Collections.Generic;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    public class ManaTests
    {
        /// <summary>Проходит n полных раундов и записывает максимум маны каждой стороны в начале её хода.</summary>
        private static (List<int> first, List<int> second) RecordMaxMana(int rounds)
        {
            var engine = Start();
            var first = new List<int>();
            var second = new List<int>();
            for (int i = 0; i < rounds; i++)
            {
                first.Add(engine.State.CurrentPlayerState.MaxMana);
                engine.EndTurn().AssertAccepted();
                second.Add(engine.State.CurrentPlayerState.MaxMana);
                engine.EndTurn().AssertAccepted();
            }
            return (first, second);
        }

        [Test]
        public void FirstPlayer_Starts2_GrowsBy1_CapsAt6()
        {
            var (first, _) = RecordMaxMana(7);
            CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 6, 6, 6 }, first);
        }

        [Test]
        public void SecondPlayer_Starts3_GrowsBy1_CapsAt6()
        {
            var (_, second) = RecordMaxMana(6);
            CollectionAssert.AreEqual(new[] { 3, 4, 5, 6, 6, 6 }, second);
        }

        [Test]
        public void ManaRefills_AndLeftoverDoesNotCarryOver()
        {
            var engine = Start();
            var bot = engine.State.CurrentPlayerState; // Right, 2/2

            Assert.IsTrue(bot.TrySpendMana(1));
            Assert.AreEqual(1, bot.Mana);

            engine.EndTurn();
            engine.EndTurn(); // снова ход бота

            Assert.AreEqual(3, bot.MaxMana);
            Assert.AreEqual(3, bot.Mana, "Запас восполняется до максимума, остаток не добавляется сверху.");
        }

        [Test]
        public void CannotSpendMoreThanCurrentMana()
        {
            var player = Start().State.CurrentPlayerState;
            Assert.IsFalse(player.TrySpendMana(3));
            Assert.AreEqual(2, player.Mana);
            Assert.IsFalse(player.CanAfford(-1));
        }

        [Test]
        public void OpponentMana_IsNotRefilledOnYourTurn()
        {
            var engine = Start();
            engine.EndTurn(); // ход Left: 3/3
            var left = engine.State.GetPlayer(PlayerId.Left);
            left.TrySpendMana(3);
            engine.EndTurn(); // ход Right
            Assert.AreEqual(0, left.Mana);
        }

        [TestCase(PlayerId.Left)]
        [TestCase(PlayerId.Right)]
        public void StartingMana_FollowsBattleFirstPlayer_NotSide(PlayerId first)
        {
            var engine = Start(first: first);
            Assert.AreEqual(2, engine.State.GetPlayer(first).Mana);

            engine.EndTurn();
            Assert.AreEqual(3, engine.State.GetPlayer(first.Opponent()).Mana);
        }
    }
}
