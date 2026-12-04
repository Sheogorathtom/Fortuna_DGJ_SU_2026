using System.Linq;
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

        [Test]
        public void BotOnTheRight_MovesFirst_ByDefault()
        {
            var state = Start().State;
            Assert.AreEqual(PlayerId.Right, state.CurrentPlayer);
            Assert.AreEqual(1, state.TurnNumber);
        }

        [Test]
        public void StartMatch_EmitsSpawnsThenHandsThenTurnStartThenMana()
        {
            var engine = GameEngine.CreateNew(new GameRules(), Seed);
            var events = engine.StartMatch();

            Assert.IsInstanceOf<UnitSpawned>(events[0]);
            Assert.IsInstanceOf<UnitSpawned>(events[1]);
            for (int i = 2; i < 12; i++) Assert.IsInstanceOf<CardDrawn>(events[i]);
            Assert.IsInstanceOf<TurnStarted>(events[12]);
            var mana = (ManaChanged)events.Single(e => e is ManaChanged);
            Assert.AreEqual(PlayerId.Right, mana.Player);
            Assert.AreEqual(2, mana.Mana);
        }

        [Test]
        public void StartMatch_Twice_Throws()
        {
            var engine = Start();
            Assert.Throws<System.InvalidOperationException>(() => engine.StartMatch());
        }

        [Test]
        public void InvalidRules_AreRejectedAtCreation()
        {
            var rules = new GameRules { FirstPlayerStartingMana = 7 };
            Assert.Throws<System.InvalidOperationException>(() => GameEngine.CreateNew(rules));
        }
    }
}
