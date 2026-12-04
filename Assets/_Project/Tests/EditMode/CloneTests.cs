using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>Бот симулирует ходы на копии — копия обязана быть полностью независимой.</summary>
    public class CloneTests
    {
        [Test]
        public void SimulationClone_DoesNotAffectRealMatch()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 2, 2);

            var sim = engine.CloneForSimulation();
            var simUnit = sim.State.GetUnit(unit.Id);
            sim.Move(simUnit, 4, 2).AssertAccepted();
            sim.State.CurrentPlayerState.TrySpendMana(1);
            sim.EndTurn().AssertAccepted();

            Assert.AreEqual(P(2, 2), unit.Position);
            Assert.IsFalse(unit.HasMoved);
            Assert.AreEqual(unit.Id, engine.State.Board.GetUnitIdAt(P(2, 2)));
            Assert.IsTrue(engine.State.Board.IsEmpty(P(4, 2)));
            Assert.AreEqual(PlayerId.Left, engine.State.CurrentPlayer);
            Assert.AreEqual(engine.State.CurrentPlayerState.MaxMana, engine.State.CurrentPlayerState.Mana);
        }

        [Test]
        public void Clone_PreservesEverything()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 2, 2);
            engine.Move(unit, 3, 2);

            var copy = engine.State.Clone();
            var copyUnit = copy.GetUnit(unit.Id);

            Assert.AreEqual(engine.State.CurrentPlayer, copy.CurrentPlayer);
            Assert.AreEqual(engine.State.TurnNumber, copy.TurnNumber);
            Assert.AreEqual(unit.Position, copyUnit.Position);
            Assert.AreEqual(unit.HasMoved, copyUnit.HasMoved);
            Assert.AreEqual(engine.State.GetGeneral(PlayerId.Right).Id, copy.GetGeneral(PlayerId.Right).Id);
            Assert.AreNotSame(unit, copyUnit);
        }

        [Test]
        public void Clone_ContinuesUnitIds_WithoutCollisions()
        {
            var engine = StartLeftFirst();
            var copy = engine.State.Clone();
            var a = engine.Spawn(PlayerId.Left, 2, 2);
            var b = copy.SpawnUnit(PlayerId.Left, Minion, P(2, 2), false);
            Assert.AreEqual(a.Id, b.Id, "Одинаковая история → одинаковые Id (детерминизм для бота и реплеев).");
        }
    }
}
