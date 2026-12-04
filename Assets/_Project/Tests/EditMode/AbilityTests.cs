using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;
using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Shapes;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    /// <summary>
    /// Пул способностей GDD §4: эффект × форма, на всех в области (свои, чужие, генералы).
    /// Ходит Left, генералы в (0,2) и (8,2), маны 6.
    /// </summary>
    public class AbilityTests
    {
        private static GameEngine Setup()
        {
            var engine = StartLeftFirst();
            engine.SetMana(PlayerId.Left, 6);
            return engine;
        }

        // ---------- Фаербол ----------

        [Test]
        public void FireballPoint_Deals3_ToUnitInCell_IncludingGeneral()
        {
            var engine = Setup();
            var result = engine.CastNew(PlayerId.Left, CardIds.FireballPoint, 8, 2);

            result.AssertAccepted();
            Assert.AreEqual(22, engine.State.GetGeneral(PlayerId.Right).Hp, "Точка — 3 урона (итерация 2 §2.5).");
            Assert.AreEqual(4, engine.State.GetPlayer(PlayerId.Left).Mana);
            CollectionAssert.AreEqual(new[] { P(8, 2) }, result.Events.OfType<CardPlayed>().Single().Area);
        }

        [Test]
        public void FireballPoint_OnEmptyCell_IsAllowed_AndHitsNobody()
        {
            var engine = Setup();
            var result = engine.CastNew(PlayerId.Left, CardIds.FireballPoint, 4, 4);

            result.AssertAccepted();
            Assert.IsEmpty(result.Events.OfType<UnitDamaged>());
            Assert.AreEqual(4, engine.State.GetPlayer(PlayerId.Left).Mana);
        }

        [Test]
        public void FireballColumn_Deals2_ToWholeColumn_OwnAndEnemy()
        {
            var engine = Setup();
            var mine = engine.Spawn(PlayerId.Left, 4, 0, Healer);
            var enemy = engine.Spawn(PlayerId.Right, 4, 4);
            var aside = engine.Spawn(PlayerId.Right, 3, 0);

            engine.CastNew(PlayerId.Left, CardIds.FireballColumn, 4, 2).AssertAccepted();

            Assert.AreEqual(1, mine.Hp, "Свой юнит тоже получает урон; линия — 2 (итерация 2 §2.5).");
            Assert.AreEqual(1, enemy.Hp);
            Assert.AreEqual(3, aside.Hp);
        }

        [Test]
        public void FireballSquare_Deals2_InTarget3x3()
        {
            var engine = Setup();
            var center = engine.Spawn(PlayerId.Right, 5, 2);
            var corner = engine.Spawn(PlayerId.Right, 6, 3);
            var outside = engine.Spawn(PlayerId.Right, 7, 2);

            engine.CastNew(PlayerId.Left, CardIds.FireballSquare, 5, 2).AssertAccepted();

            Assert.AreEqual(1, center.Hp);
            Assert.AreEqual(1, corner.Hp);
            Assert.AreEqual(3, outside.Hp);
        }

        [Test]
        public void FireballSquare_KillingBothGenerals_IsDraw()
        {
            var engine = Setup();
            var right = engine.State.GetGeneral(PlayerId.Right);
            engine.State.MoveUnit(right, P(1, 2));
            right.Hp = 2;
            engine.State.GetGeneral(PlayerId.Left).Hp = 2;

            var result = engine.CastNew(PlayerId.Left, CardIds.FireballSquare, 0, 2);

            Assert.IsTrue(engine.State.IsDraw);
            Assert.IsInstanceOf<GameOver>(result.Events.Last());
        }

        // ---------- Хил ----------

        [Test]
        public void HealPoint_Heals4_NotAboveMax_EnemyToo()
        {
            var engine = Setup();
            var enemy = engine.Spawn(PlayerId.Right, 5, 2);
            enemy.Hp = 1;

            var result = engine.CastNew(PlayerId.Left, CardIds.HealPoint, 5, 2);

            result.AssertAccepted();
            Assert.AreEqual(3, enemy.Hp, "Лечение не выше максимума и действует на врагов.");
            Assert.AreEqual(2, result.Events.OfType<UnitHealed>().Single().Amount);
        }

        [Test]
        public void HealDiagonal_HealsOnlyChosenDiagonal()
        {
            var engine = Setup();
            var rising = engine.Spawn(PlayerId.Left, 5, 3, new UnitStats("tank", 10, 1, 2));
            var falling = engine.Spawn(PlayerId.Left, 5, 1, new UnitStats("tank", 10, 1, 2));
            rising.Hp = 1;
            falling.Hp = 1;

            engine.CastNew(PlayerId.Left, CardIds.HealDiagonal, 4, 2, DiagonalShape.Falling).AssertAccepted();

            Assert.AreEqual(1, rising.Hp);
            Assert.AreEqual(3, falling.Hp, "Линия лечит на 2 (итерация 2 §2.5).");
        }

        [Test]
        public void HealBoard_NeedsNoTarget_HealsEveryone()
        {
            var engine = Setup();
            engine.State.GetGeneral(PlayerId.Left).Hp = 20;
            engine.State.GetGeneral(PlayerId.Right).Hp = 24;

            var result = engine.Cast(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.HealBoard));

            result.AssertAccepted();
            Assert.AreEqual(21, engine.State.GetGeneral(PlayerId.Left).Hp, "Всё поле лечит на 1 (итерация 2 §2.5).");
            Assert.AreEqual(25, engine.State.GetGeneral(PlayerId.Right).Hp);
            Assert.AreEqual(45, result.Events.OfType<CardPlayed>().Single().Area.Count);
            Assert.AreEqual(2, engine.State.GetPlayer(PlayerId.Left).Mana);
        }

        // ---------- Проверки цели и варианта ----------

        [Test]
        public void CellAbility_RequiresTarget_InsideBoard()
        {
            var engine = Setup();
            var card = engine.GiveCard(PlayerId.Left, CardIds.FireballPoint);

            engine.Execute(PlayCardCommand.Cast(PlayerId.Left, card.Id)).AssertRejected(RuleViolation.TargetRequired);
            engine.Execute(PlayCardCommand.Cast(PlayerId.Left, card.Id, P(9, 0))).AssertRejected(RuleViolation.InvalidTarget);
            Assert.AreEqual(6, engine.State.GetPlayer(PlayerId.Left).Mana, "Мана не тратится на отклонённую карту.");
        }

        [Test]
        public void Variant_MustExistForShape()
        {
            var engine = Setup();
            engine.Execute(PlayCardCommand.Cast(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.FireballPoint).Id, P(4, 2), 1))
                  .AssertRejected(RuleViolation.InvalidVariant);
            engine.Execute(PlayCardCommand.Cast(PlayerId.Left, engine.GiveCard(PlayerId.Left, CardIds.HealDiagonal).Id, P(4, 2), 2))
                  .AssertRejected(RuleViolation.InvalidVariant);
        }

        [Test]
        public void AllElevenAbilities_AreInDefaultCatalog()
        {
            var catalog = DefaultCards.CreateCatalog();
            foreach (var id in CardIds.Abilities)
                Assert.AreEqual(CardKind.Spell, catalog.Get(id).Kind, id);
            Assert.AreEqual(11, CardIds.Abilities.Count, "9 из GDD + 2 бафа атаки (итерация 2 §2.4).");
        }
    }
}
