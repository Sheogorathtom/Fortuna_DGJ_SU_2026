using Fortuna.Core.Cards;
using Fortuna.Core.Engine;
using Fortuna.Core.Match;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>FIXES_v2-Доработки: стан не действует на генералов, потолок бафов атаки.</summary>
    public class PolishTests
    {
        private static GameEngine Start(ExperimentalRules ex)
        {
            var engine = StartLeftFirst(new GameRules { Experimental = ex });
            engine.SetMana(PlayerId.Left, 6);
            return engine;
        }

        [Test]
        public void Stun_Off_GeneralStunned()
        {
            var engine = Start(ExperimentalRules.Classic());
            var general = engine.State.GetGeneral(PlayerId.Right);
            engine.CastNew(PlayerId.Left, CardIds.StunPoint, general.Position.Col, general.Position.Row).AssertAccepted();
            Assert.Greater(general.StunnedTurns, 0);
        }

        [Test]
        public void Stun_Switch_RowStunsUnitOnSameRowButNotGeneral()
        {
            var engine = Start(new ExperimentalRules { StunSparesGenerals = true });
            var general = engine.State.GetGeneral(PlayerId.Right);
            var enemy = engine.Spawn(PlayerId.Right, general.Position.Col - 2, general.Position.Row);
            engine.CastNew(PlayerId.Left, CardIds.StunRow, general.Position.Col, general.Position.Row).AssertAccepted();
            Assert.AreEqual(0, general.StunnedTurns);
            Assert.Greater(enemy.StunnedTurns, 0);
        }

        [Test]
        public void BuffLimit_CapsTotalAtBasePlusCap()
        {
            var engine = Start(new ExperimentalRules { BuffAttackLimit = true, BuffAttackCap = 3 });
            var unit = engine.Spawn(PlayerId.Left, 3, 2);
            int basis = unit.Stats.Attack;
            engine.CastNew(PlayerId.Left, CardIds.BuffAttack2, 3, 2).AssertAccepted();
            Assert.AreEqual(basis + 2, unit.Attack);
            engine.CastNew(PlayerId.Left, CardIds.BuffAttack2, 3, 2).AssertAccepted();
            Assert.AreEqual(basis + 3, unit.Attack, "Второй баф обрезан до потолка +3.");
            engine.SetMana(PlayerId.Left, 6);
            engine.CastNew(PlayerId.Left, CardIds.BuffAttack3, 3, 2).AssertAccepted();
            Assert.AreEqual(basis + 3, unit.Attack);
        }

        [Test]
        public void BuffLimit_Off_BuffsStack()
        {
            var engine = Start(ExperimentalRules.Classic());
            var unit = engine.Spawn(PlayerId.Left, 3, 2);
            int basis = unit.Stats.Attack;
            engine.CastNew(PlayerId.Left, CardIds.BuffAttack3, 3, 2).AssertAccepted();
            engine.CastNew(PlayerId.Left, CardIds.BuffAttack3, 3, 2).AssertAccepted();
            Assert.AreEqual(basis + 6, unit.Attack);
        }
    }
}
