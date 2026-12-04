using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    public class MatchSetupTests
    {
        [Test]
        public void Generals_StartInMiddleRow_OnEdgeColumns_With25Hp()
        {
            var state = Start().State;

            var left = state.GetGeneral(PlayerId.Left);
            var right = state.GetGeneral(PlayerId.Right);

            Assert.AreEqual(P(0, 2), left.Position);
            Assert.AreEqual(P(8, 2), right.Position);
            Assert.AreEqual(25, left.Hp);
            Assert.AreEqual(25, right.MaxHp);
            Assert.AreEqual(2, left.Attack);
            Assert.AreEqual(3, left.MoveRange);
            Assert.IsTrue(left.IsGeneral);
            Assert.AreEqual(2, state.Units.Count());
        }

        [TestCase(PlayerId.Left)]
        [TestCase(PlayerId.Right)]
        public void FirstPlayer_ComesFromBattleSetup(PlayerId first)
        {
            var state = Start(first: first).State;
            Assert.AreEqual(first, state.CurrentPlayer);
            Assert.AreEqual(first, state.FirstPlayer);
            Assert.AreEqual(1, state.TurnNumber);
        }

        [Test]
        public void StartBattle_EmitsSpawnsThenHandsThenTurnStartThenMana()
        {
            var engine = GameEngine.CreateNew(new GameRules(), Seed);
            var events = engine.StartBattle(Setup(PlayerId.Left));

            Assert.IsInstanceOf<UnitSpawned>(events[0]);
            Assert.IsInstanceOf<UnitSpawned>(events[1]);
            for (int i = 2; i < 16; i++) Assert.IsInstanceOf<CardDealt>(events[i]);
            Assert.AreEqual(PlayerId.Left, ((CardDealt)events[2]).Player, "Первым карты получает первый игрок.");
            Assert.IsInstanceOf<TurnStarted>(events[16]);
            var mana = (ManaChanged)events.Single(e => e is ManaChanged);
            Assert.AreEqual(PlayerId.Left, mana.Player);
            Assert.AreEqual(2, mana.Mana);
        }

        [Test]
        public void Hands_ComeFromSetup_AllCardsAvailableAtStart()
        {
            var left = new[] { CardIds.Minion, CardIds.Healer, CardIds.Mage, CardIds.FireballPoint, CardIds.Minion, CardIds.StunRow, CardIds.HealBoard };
            var right = new[] { CardIds.HealPoint, CardIds.StunSquare, CardIds.Minion, CardIds.Minion, CardIds.Mage, CardIds.Healer, CardIds.FireballColumn };
            var engine = GameEngine.CreateNew(new GameRules(), Seed);
            engine.StartBattle(new BattleSetup(PlayerId.Left, left, right));

            CollectionAssert.AreEqual(left, engine.State.GetPlayer(PlayerId.Left).Hand.Select(c => c.Definition.Id));
            CollectionAssert.AreEqual(right, engine.State.GetPlayer(PlayerId.Right).Hand.Select(c => c.Definition.Id));
        }

        [Test]
        public void NoDraw_AtEndOfTurn_HandOnlyShrinks()
        {
            var engine = StartLeftFirst();
            int leftBefore = engine.State.GetPlayer(PlayerId.Left).Hand.Count;
            int rightBefore = engine.State.GetPlayer(PlayerId.Right).Hand.Count;

            var events = engine.EndTurn().Events.Concat(engine.EndTurn().Events).ToList();

            Assert.AreEqual(leftBefore, engine.State.GetPlayer(PlayerId.Left).Hand.Count);
            Assert.AreEqual(rightBefore, engine.State.GetPlayer(PlayerId.Right).Hand.Count);
            Assert.IsFalse(events.OfType<CardDealt>().Any());
        }

        [Test]
        public void UnknownCardInHand_IsRejectedAtStart()
        {
            var engine = GameEngine.CreateNew(new GameRules(), Seed);
            var setup = new BattleSetup(PlayerId.Left, new[] { "no-such-card" }, new string[0]);
            Assert.Throws<System.InvalidOperationException>(() => engine.StartBattle(setup));
        }

        [Test]
        public void StartBattle_Twice_Throws()
        {
            var engine = Start();
            Assert.Throws<System.InvalidOperationException>(() => engine.StartBattle(Setup(PlayerId.Left)));
        }

        [Test]
        public void InvalidRules_AreRejectedAtCreation()
        {
            var rules = new GameRules { FirstPlayerStartingMana = 7 };
            Assert.Throws<System.InvalidOperationException>(() => GameEngine.CreateNew(rules));
        }
    }
}
