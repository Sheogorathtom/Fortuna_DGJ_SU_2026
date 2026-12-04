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
            var enemyCard = engine.GiveCard(PlayerId.Right, CardIds.Strike);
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
        public void Healer_HealsTarget_By2()
        {
            var engine = Setup();
            var general = engine.State.GetGeneral(PlayerId.Left);
            general.Hp = 20;
            var card = engine.GiveCard(PlayerId.Left, CardIds.Healer);

            var result = engine.Summon(PlayerId.Left, card, 1, 2, general);

            result.AssertAccepted();
            Assert.AreEqual(22, general.Hp);
            Assert.AreEqual(4, engine.State.GetPlayer(PlayerId.Left).Mana);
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
        public void Healer_CanBeSummonedWithoutTarget()
        {
            var engine = Setup();
            var card = engine.GiveCard(PlayerId.Left, CardIds.Healer);
            var result = engine.Summon(PlayerId.Left, card, 1, 2);
            result.AssertAccepted();
            Assert.IsEmpty(result.Events.OfType<UnitHealed>());
        }

        [Test]
        public void Healer_CanTargetFullHpUnit_AndEnemy()
        {
            var engine = Setup();
            var enemy = engine.Spawn(PlayerId.Right, 6, 2);
            enemy.Hp = 1;
            var full = engine.State.GetGeneral(PlayerId.Left);

            engine.Summon(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Healer), 1, 2, full).AssertAccepted();
            Assert.AreEqual(25, full.Hp);

            engine.Summon(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Healer), 1, 1, enemy).AssertAccepted();
            Assert.AreEqual(3, enemy.Hp, "Можно вылечить врага.");
        }

        [Test]
        public void Healer_UnknownTarget_IsRejected()
        {
            var engine = Setup();
            var card = engine.GiveCard(PlayerId.Left, CardIds.Healer);
            engine.Execute(PlayCardCommand.Summon(PlayerId.Left, card.Id, P(1, 2), new UnitId(999)))
                  .AssertRejected(RuleViolation.TargetNotFound);
            Assert.IsTrue(engine.State.Board.IsEmpty(P(1, 2)));
        }

        // ---------- Удар ----------

        [Test]
        public void Strike_Deals2_ToAnyMinion_IncludingOwn()
        {
            var engine = Setup();
            var enemy = engine.Spawn(PlayerId.Right, 6, 2, Healer);
            var mine = engine.Spawn(PlayerId.Left, 3, 3, Healer);

            engine.Cast(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Strike), enemy).AssertAccepted();
            engine.Cast(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Strike), mine).AssertAccepted();

            Assert.AreEqual(1, enemy.Hp);
            Assert.AreEqual(1, mine.Hp);
            Assert.AreEqual(4, engine.State.GetPlayer(PlayerId.Left).Mana);
        }

        [Test]
        public void Strike_KillsWoundedUnit()
        {
            var engine = Setup();
            var enemy = engine.Spawn(PlayerId.Right, 6, 2);
            enemy.Hp = 2;
            var result = engine.Cast(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Strike), enemy);
            Assert.AreEqual(1, result.Events.OfType<UnitDied>().Count());
            Assert.IsTrue(engine.State.Board.IsEmpty(P(6, 2)));
        }

        [Test]
        public void Strike_CannotTargetGeneral()
        {
            var engine = Setup();
            var enemyGeneral = engine.State.GetGeneral(PlayerId.Right);
            var card = engine.GiveCard(PlayerId.Left, CardIds.Strike);
            engine.Cast(PlayerId.Left, card, enemyGeneral).AssertRejected(RuleViolation.InvalidTarget);
            Assert.AreEqual(6, engine.State.GetPlayer(PlayerId.Left).Mana, "Мана не тратится на отклонённую карту.");
        }

        [Test]
        public void Strike_RequiresTarget()
        {
            var engine = Setup();
            var card = engine.GiveCard(PlayerId.Left, CardIds.Strike);
            engine.Cast(PlayerId.Left, card).AssertRejected(RuleViolation.TargetRequired);
        }

        [Test]
        public void StrikeTargets_AreAllNonGeneralUnits()
        {
            var engine = Setup();
            var a = engine.Spawn(PlayerId.Right, 6, 2);
            var b = engine.Spawn(PlayerId.Left, 3, 3);
            var strike = engine.Rules.Cards.Get(CardIds.Strike);
            CollectionAssert.AreEquivalent(new[] { a, b }, TargetingRules.GetValidTargets(engine.State, strike.Target));
        }

        // ---------- Взрыв ----------

        [Test]
        public void Blast_Damages_EveryUnit_IncludingOwnGeneral()
        {
            var engine = Setup();
            var mine = engine.Spawn(PlayerId.Left, 3, 3, Healer);   // 3 hp
            var enemy = engine.Spawn(PlayerId.Right, 6, 2, Healer); // 3 hp
            var weak = engine.Spawn(PlayerId.Right, 6, 3, Healer);
            weak.Hp = 2;

            var result = engine.Cast(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Blast));

            result.AssertAccepted();
            Assert.AreEqual(23, engine.State.GetGeneral(PlayerId.Left).Hp);
            Assert.AreEqual(23, engine.State.GetGeneral(PlayerId.Right).Hp);
            Assert.AreEqual(1, mine.Hp);
            Assert.AreEqual(1, enemy.Hp);
            Assert.IsFalse(engine.State.TryGetUnit(weak.Id, out _));
            Assert.AreEqual(4, engine.State.GetPlayer(PlayerId.Left).Mana);
        }

        [Test]
        public void Blast_KillingBothGenerals_IsDraw()
        {
            var engine = Setup();
            engine.State.GetGeneral(PlayerId.Left).Hp = 2;
            engine.State.GetGeneral(PlayerId.Right).Hp = 2;

            var result = engine.Cast(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.Blast));

            Assert.IsTrue(engine.State.IsDraw);
            Assert.IsInstanceOf<GameOver>(result.Events.Last());
        }

        // ---------- Расширяемость ----------

        [Test]
        public void NewCard_FromExistingEffects_NeedsNoCode()
        {
            // «Огненный шар»: 3 маны, 4 урона любой цели, включая генерала — только данные.
            var fireball = CardDefinition.CreateSpell("fireball", "Огненный шар", 3,
                TargetRequirement.Required(TargetFilter.AnyUnit), new Effects.DamageEffect(4));
            var cards = DefaultCards.CreateCatalog().All.Append(fireball);
            var engine = Start(new GameRules { FirstPlayer = PlayerId.Left, Cards = new CardCatalog(cards) });
            engine.SetMana(PlayerId.Left, 6);

            engine.Cast(PlayerId.Left, engine.GiveCard(PlayerId.Left, "fireball"), engine.State.GetGeneral(PlayerId.Right))
                  .AssertAccepted();

            Assert.AreEqual(21, engine.State.GetGeneral(PlayerId.Right).Hp);
        }
    }
}
