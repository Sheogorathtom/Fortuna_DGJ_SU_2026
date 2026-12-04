using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Effects;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Shapes;
using Fortuna.Core.Turns;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>
    /// Итерация 2, баг 1.2: маг призывает до 4 миньонов. Сначала «плюс»; занятые и заграничные клетки плюса
    /// заменяются случайными свободными из 8 вокруг мага; мест меньше — миньонов меньше; всё занято — никого.
    /// </summary>
    public class MageSummonTests
    {
        private static readonly UnitStats MageStats = DefaultCards.CreateCatalog().Get(CardIds.Mage).UnitStats;

        private static List<GridPos> Minions(GameEngine engine) =>
            engine.State.Units.Where(u => u.DefinitionId == CardIds.MageMinion).Select(u => u.Position).ToList();

        /// <summary>Применить призыв мага напрямую к магу в клетке (col,row) — для позиций, куда карту не поставить.</summary>
        private static void ApplySummon(GameEngine engine, Unit mage, int count = 4)
        {
            var context = new GameContext(engine.State, engine.Rules, TurnSystem.CreateDefault(), new List<IGameEvent>());
            var cells = new CrossShape().GetCells(engine.State.Board, mage.Position, 0);
            new SummonEffect(DefaultCards.MageMinionStats, actsImmediately: true, count).Apply(new EffectContext(context, mage.Owner, mage.Id, cells));
        }

        [Test]
        public void NoNeighbours_Plus()
        {
            var engine = StartLeftFirst();
            engine.SetMana(PlayerId.Left, 6);
            engine.Spawn(PlayerId.Left, 2, 1);

            engine.Summon(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Mage), 3, 2).AssertAccepted();

            CollectionAssert.AreEquivalent(new[] { P(3, 3), P(3, 1), P(2, 2), P(4, 2) }, Minions(engine));
        }

        [Test]
        public void OnePlusCellTaken_StillFourMinions_ExtraOnFreeDiagonal()
        {
            var engine = StartLeftFirst();
            engine.SetMana(PlayerId.Left, 6);
            engine.Spawn(PlayerId.Left, 2, 1);
            engine.Spawn(PlayerId.Right, 4, 2); // правая клетка плюса — враг

            engine.Summon(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Mage), 3, 2).AssertAccepted();

            var minions = Minions(engine);
            Assert.AreEqual(4, minions.Count);
            CollectionAssert.IsSubsetOf(new[] { P(3, 3), P(3, 1), P(2, 2) }, minions, "Свободные клетки плюса заняты первыми.");
            var extra = minions.Except(new[] { P(3, 3), P(3, 1), P(2, 2) }).Single();
            CollectionAssert.Contains(new[] { P(2, 3), P(4, 3), P(4, 1) }, extra, "Четвёртый — на свободной диагонали.");
        }

        [Test]
        public void FreeCorner_ThreeMinions()
        {
            var engine = StartLeftFirst();
            var mage = engine.Spawn(PlayerId.Left, 8, 4, MageStats);

            ApplySummon(engine, mage);

            CollectionAssert.AreEquivalent(new[] { P(8, 3), P(7, 4), P(7, 3) }, Minions(engine));
        }

        [Test]
        public void AllNeighboursTaken_NoMinions()
        {
            var engine = StartLeftFirst();
            var mage = engine.Spawn(PlayerId.Left, 4, 2, MageStats);
            for (int dc = -1; dc <= 1; dc++)
            for (int dr = -1; dr <= 1; dr++)
                if (dc != 0 || dr != 0) engine.Spawn(dc < 0 ? PlayerId.Left : PlayerId.Right, 4 + dc, 2 + dr);

            ApplySummon(engine, mage);

            Assert.IsEmpty(Minions(engine));
        }

        [Test]
        public void FewerFreeCellsThanCount_AsManyAsFit()
        {
            var engine = StartLeftFirst();
            var mage = engine.Spawn(PlayerId.Left, 4, 2, MageStats);
            // Заняты весь плюс и две диагонали — свободны две клетки.
            foreach (var cell in new[] { P(4, 3), P(4, 1), P(3, 2), P(5, 2), P(3, 3), P(5, 1) })
                engine.Spawn(PlayerId.Right, cell.Col, cell.Row);

            ApplySummon(engine, mage);

            CollectionAssert.AreEquivalent(new[] { P(5, 3), P(3, 1) }, Minions(engine));
        }

        [Test]
        public void Count_ComesFromData()
        {
            var engine = StartLeftFirst();
            var mage = engine.Spawn(PlayerId.Left, 4, 2, MageStats);

            ApplySummon(engine, mage, count: 2);

            Assert.AreEqual(2, Minions(engine).Count);
        }
    }
}
