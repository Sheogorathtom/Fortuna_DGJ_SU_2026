using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Events;
using Fortuna.Core.Rules;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>Ходит Left, генерал Left в (0,2), маны 6 — чтобы проверять правила карт, а не маны.</summary>
    public class PlayCardTests
    {
        private static Fortuna.Core.Engine.GameEngine Setup()
        {
            var engine = StartLeftFirst();
            engine.SetMana(PlayerId.Left, 6);
            return engine;
        }

        // ---------- Призыв ----------

        [Test]
        public void SummonMinion_NextToGeneral_SpendsManaAndSpawnsSleepingUnit()
        {
            var engine = Setup();
            var card = engine.GiveCard(PlayerId.Left, CardIds.Minion);
            var player = engine.State.GetPlayer(PlayerId.Left);

            var result = engine.Summon(PlayerId.Left, card, 1, 2);

            result.AssertAccepted();
            Assert.AreEqual(3, player.Mana);
            Assert.IsNull(player.FindInHand(card.Id));
            var unit = engine.State.GetUnitAt(P(1, 2));
            Assert.AreEqual(CardIds.Minion, unit.DefinitionId);
            Assert.AreEqual(PlayerId.Left, unit.Owner);
            Assert.AreEqual(4, unit.Attack);
            Assert.AreEqual(3, unit.Hp);
            Assert.IsTrue(unit.IsSummoningSick);
            Assert.IsFalse(unit.CanMove);
            Assert.IsFalse(unit.CanAttack);

            var types = result.Events.Select(e => e.GetType()).ToArray();
            CollectionAssert.AreEqual(new[] { typeof(CardPlayed), typeof(ManaChanged), typeof(UnitSpawned) }, types);
        }

        [Test]
        public void Summon_NextToAnyOwnUnit_IsAllowed()
        {
            var engine = Setup();
            engine.Spawn(PlayerId.Left, 5, 2);
            var card = engine.GiveCard(PlayerId.Left, CardIds.Minion);
            engine.Summon(PlayerId.Left, card, 6, 3).AssertAccepted();
        }

        [Test]
        public void Summon_FarFromOwnUnits_IsRejected()
        {
            var engine = Setup();
            var card = engine.GiveCard(PlayerId.Left, CardIds.Minion);
            engine.Summon(PlayerId.Left, card, 4, 2).AssertRejected(RuleViolation.InvalidSummonCell);
        }

        [Test]
        public void Summon_NextToEnemyOnly_IsRejected()
        {
            var engine = Setup();
            var card = engine.GiveCard(PlayerId.Left, CardIds.Minion);
            engine.Summon(PlayerId.Left, card, 7, 2).AssertRejected(RuleViolation.InvalidSummonCell); // рядом с генералом Right
        }

        [Test]
        public void Summon_OnOccupiedCell_IsRejected()
        {
            var engine = Setup();
            engine.Spawn(PlayerId.Left, 1, 2);
            var card = engine.GiveCard(PlayerId.Left, CardIds.Minion);
            engine.Summon(PlayerId.Left, card, 1, 2).AssertRejected(RuleViolation.CellOccupied);
        }

        [Test]
        public void Summon_OutOfBoard_OrWithoutCell_IsRejected()
        {
            var engine = Setup();
            var card = engine.GiveCard(PlayerId.Left, CardIds.Minion);
            engine.Summon(PlayerId.Left, card, -1, 2).AssertRejected(RuleViolation.OutOfBoard);
            engine.Execute(PlayCardCommand.Cast(PlayerId.Left, card.Id)).AssertRejected(RuleViolation.PlacementRequired);
        }

        [Test]
        public void NotEnoughMana_IsRejected()
        {
            var engine = StartLeftFirst(); // у первого игрока 2 маны, миньон стоит 3
            var card = engine.GiveCard(PlayerId.Left, CardIds.Minion);
            engine.Summon(PlayerId.Left, card, 1, 2).AssertRejected(RuleViolation.NotEnoughMana);
            Assert.IsNotNull(engine.State.GetPlayer(PlayerId.Left).FindInHand(card.Id));
        }

        [Test]
        public void CardNotInHand_OrNotYourTurn_IsRejected()
        {
            var engine = Setup();
            var enemyCard = engine.GiveCard(PlayerId.Right, CardIds.FireballPoint);
            engine.Execute(PlayCardCommand.Cast(PlayerId.Left, enemyCard.Id)).AssertRejected(RuleViolation.CardNotInHand);
            engine.Execute(PlayCardCommand.Cast(PlayerId.Right, enemyCard.Id)).AssertRejected(RuleViolation.NotYourTurn);
        }

        [Test]
        public void SummonCells_AreFreeCellsAroundOwnUnits()
        {
            var engine = Setup(); // генерал Left в углу-краю (0,2): соседи (0,1),(0,3),(1,1),(1,2),(1,3)
            var cells = SummonRules.GetSummonCells(engine.State, PlayerId.Left);
            CollectionAssert.AreEquivalent(new[] { P(0, 1), P(0, 3), P(1, 1), P(1, 2), P(1, 3) }, cells);
        }

        // ---------- Хилер ----------

        [Test]
        public void Healer_HealsFriendlyTarget_By2()
        {
            var engine = Setup();
            var general = engine.State.GetGeneral(PlayerId.Left);
            general.Hp = 20;
            var card = engine.GiveCard(PlayerId.Left, CardIds.Healer);

            var result = engine.Summon(PlayerId.Left, card, 1, 2, general);

            result.AssertAccepted();
            Assert.AreEqual(22, general.Hp);
            Assert.AreEqual(2, engine.State.GetPlayer(PlayerId.Left).Mana, "Хилер стоит 4.");
            var healed = result.Events.OfType<UnitHealed>().Single();
            Assert.AreEqual(engine.State.GetUnitAt(P(1, 2)).Id, healed.SourceId, "Источник лечения — призванный хилер.");
        }

        [Test]
        public void Heal_NeverExceedsMaxHp()
        {
            var engine = Setup();
            var general = engine.State.GetGeneral(PlayerId.Left);
            general.Hp = 24;
            var card = engine.GiveCard(PlayerId.Left, CardIds.Healer);

            var result = engine.Summon(PlayerId.Left, card, 1, 2, general);

            Assert.AreEqual(25, general.Hp);
            Assert.AreEqual(1, result.Events.OfType<UnitHealed>().Single().Amount);
        }

        [Test]
        public void Healer_RequiresTarget()
        {
            var engine = Setup();
            var card = engine.GiveCard(PlayerId.Left, CardIds.Healer);
            engine.Summon(PlayerId.Left, card, 1, 2).AssertRejected(RuleViolation.TargetRequired);
            Assert.IsTrue(engine.State.Board.IsEmpty(P(1, 2)));
        }

        [Test]
        public void Healer_CanTargetFullHpFriendly()
        {
            var engine = Setup();
            var full = engine.State.GetGeneral(PlayerId.Left);
            var result = engine.Summon(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Healer), 1, 2, full);
            result.AssertAccepted();
            Assert.AreEqual(25, full.Hp);
            Assert.AreEqual(0, result.Events.OfType<UnitHealed>().Single().Amount);
        }

        [Test]
        public void Healer_CannotTargetEnemy_OrEmptyCell_OrOutsideBoard()
        {
            var engine = Setup();
            var enemy = engine.Spawn(PlayerId.Right, 6, 2);
            enemy.Hp = 1;
            var card = engine.GiveCard(PlayerId.Left, CardIds.Healer);

            engine.Summon(PlayerId.Left, card, 1, 2, enemy).AssertRejected(RuleViolation.InvalidTarget);
            engine.Execute(PlayCardCommand.Summon(PlayerId.Left, card.Id, P(1, 2), P(5, 0))).AssertRejected(RuleViolation.InvalidTarget);
            engine.Execute(PlayCardCommand.Summon(PlayerId.Left, card.Id, P(1, 2), P(-1, 0))).AssertRejected(RuleViolation.InvalidTarget);
            Assert.AreEqual(1, enemy.Hp);
        }

        // ---------- Маг ----------

        [Test]
        public void Mage_SummonsFourMinions_AroundItself_ThatActImmediately()
        {
            var engine = Setup();
            engine.Spawn(PlayerId.Left, 2, 1);
            var card = engine.GiveCard(PlayerId.Left, CardIds.Mage);

            var result = engine.Summon(PlayerId.Left, card, 3, 2);

            result.AssertAccepted();
            Assert.AreEqual(1, engine.State.GetPlayer(PlayerId.Left).Mana, "Маг стоит 5.");
            var mage = engine.State.GetUnitAt(P(3, 2));
            Assert.AreEqual(CardIds.Mage, mage.DefinitionId);
            Assert.IsTrue(mage.IsSummoningSick, "Сам маг действует со следующего хода.");

            var minionCells = new[] { P(3, 3), P(3, 1), P(2, 2), P(4, 2) };
            foreach (var cell in minionCells)
            {
                var minion = engine.State.GetUnitAt(cell);
                Assert.IsNotNull(minion, $"Нет миньона в {cell}.");
                Assert.AreEqual(CardIds.MageMinion, minion.DefinitionId);
                Assert.AreEqual(PlayerId.Left, minion.Owner);
                Assert.AreEqual(1, minion.Attack);
                Assert.AreEqual(1, minion.Hp);
                Assert.IsTrue(minion.CanMove && minion.CanAttack, "Миньоны мага действуют сразу.");
            }
            Assert.AreEqual(5, result.Events.OfType<UnitSpawned>().Count());
        }

        [Test]
        public void Mage_OccupiedAndOffBoardPlusCells_ReplacedByFreeNeighbours()
        {
            var engine = Setup();
            engine.Spawn(PlayerId.Right, 1, 3);
            var card = engine.GiveCard(PlayerId.Left, CardIds.Mage);

            // (0,3): сверху (0,4) свободна, снизу — генерал (0,2), слева — край, справа — враг (1,3).
            // Вокруг свободны ещё (1,4) и (1,2) — итерация 2, баг 1.2: миньоны встают туда.
            var result = engine.Summon(PlayerId.Left, card, 0, 3);

            result.AssertAccepted();
            var minions = engine.State.Units.Where(u => u.DefinitionId == CardIds.MageMinion).Select(u => u.Position).ToList();
            CollectionAssert.AreEquivalent(new[] { P(0, 4), P(1, 4), P(1, 2) }, minions);
        }

        [Test]
        public void MageMinion_CanMoveAndAttack_RightAway()
        {
            var engine = Setup();
            engine.Spawn(PlayerId.Left, 2, 1);
            var enemy = engine.Spawn(PlayerId.Right, 5, 2);
            engine.Summon(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Mage), 3, 2).AssertAccepted();

            var minion = engine.State.GetUnitAt(P(4, 2));
            engine.Attack(minion, enemy).AssertAccepted();
            Assert.AreEqual(2, enemy.Hp);
        }

        // ---------- Расширяемость ----------

        [Test]
        public void NewCard_FromExistingShapesAndEffects_NeedsNoCode()
        {
            // «Огненная стена»: 3 маны, 1 урона по всему ряду — только данные.
            var wall = CardData.CreateSpell("fire-wall", "Огненная стена", 3,
                TargetRequirement.AnyCell, new Shapes.RowShape(), new Effects.DamageEffect(1));
            var cards = DefaultCards.CreateCatalog().All.Append(wall);
            var engine = StartLeftFirst(new GameRules { Cards = new CardCatalog(cards) });
            engine.SetMana(PlayerId.Left, 6);

            engine.CastNew(PlayerId.Left, "fire-wall", 4, 2).AssertAccepted();

            Assert.AreEqual(24, engine.State.GetGeneral(PlayerId.Left).Hp);
            Assert.AreEqual(24, engine.State.GetGeneral(PlayerId.Right).Hp);
        }
    }
}
