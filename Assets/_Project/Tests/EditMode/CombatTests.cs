using System.Linq;
using Fortuna.Core.Commands;
using Fortuna.Core.Events;
using Fortuna.Core.Rules;
using NUnit.Framework;
using static Fortuna.Core.Tests.TestGame;

namespace Fortuna.Core.Tests
{
    public class CombatTests
    {
        private static readonly UnitStats Tank = new UnitStats("tank", maxHp: 10, attack: 1, moveRange: 2);

        // ---------- Урон и ответный удар ----------

        [Test]
        public void Attack_DealsDamage_AndDefenderCountersSimultaneously()
        {
            var engine = StartLeftFirst();
            var attacker = engine.Spawn(PlayerId.Left, 3, 2, Tank);   // 1 / 10
            var defender = engine.Spawn(PlayerId.Right, 4, 2, Healer); // 2 / 3

            engine.Attack(attacker, defender).AssertAccepted();

            Assert.AreEqual(2, defender.Hp);
            Assert.AreEqual(8, attacker.Hp);
            Assert.IsTrue(attacker.HasAttacked);
        }

        [Test]
        public void Attack_Diagonal_IsAllowed()
        {
            var engine = StartLeftFirst();
            var attacker = engine.Spawn(PlayerId.Left, 3, 2, Tank);
            var defender = engine.Spawn(PlayerId.Right, 4, 3, Tank);
            engine.Attack(attacker, defender).AssertAccepted();
        }

        [Test]
        public void DefenderKilled_StillCounters()
        {
            var engine = StartLeftFirst();
            var attacker = engine.Spawn(PlayerId.Left, 3, 2, Minion);  // 4 / 3
            var defender = engine.Spawn(PlayerId.Right, 4, 2, Healer); // 2 / 3

            engine.Attack(attacker, defender).AssertAccepted();

            Assert.IsFalse(engine.State.TryGetUnit(defender.Id, out _), "Хилер погиб и убран с доски.");
            Assert.AreEqual(1, attacker.Hp, "Ответный удар нанесён, хотя защитник погиб.");
        }

        [Test]
        public void BothUnits_CanDieInOneAttack()
        {
            var engine = StartLeftFirst();
            var a = engine.Spawn(PlayerId.Left, 3, 2, Minion);
            var b = engine.Spawn(PlayerId.Right, 4, 2, Minion);

            var result = engine.Attack(a, b);

            result.AssertAccepted();
            Assert.IsTrue(engine.State.Board.IsEmpty(P(3, 2)));
            Assert.IsTrue(engine.State.Board.IsEmpty(P(4, 2)));
            Assert.AreEqual(2, result.Events.OfType<UnitDied>().Count());
        }

        [Test]
        public void Hp_NeverGoesBelowZero_EventReportsDamage()
        {
            var engine = StartLeftFirst();
            var attacker = engine.Spawn(PlayerId.Left, 3, 2, Minion);  // 4 atk
            var defender = engine.Spawn(PlayerId.Right, 4, 2, Healer); // 3 hp

            var damaged = engine.Attack(attacker, defender).Events.OfType<UnitDamaged>().First(e => e.UnitId == defender.Id);

            Assert.AreEqual(4, damaged.Amount);
            Assert.AreEqual(0, damaged.HpAfter);
            Assert.AreEqual(attacker.Id, damaged.SourceId);
        }

        [Test]
        public void AttackEvents_AreInAnimationOrder()
        {
            var engine = StartLeftFirst();
            var a = engine.Spawn(PlayerId.Left, 3, 2, Minion);
            var b = engine.Spawn(PlayerId.Right, 4, 2, Minion);

            var types = engine.Attack(a, b).Events.Select(e => e.GetType()).ToArray();

            CollectionAssert.AreEqual(new[]
            {
                typeof(UnitAttacked), typeof(UnitDamaged), typeof(UnitDamaged), typeof(UnitDied), typeof(UnitDied),
            }, types);
        }

        [Test]
        public void General_CanAttack()
        {
            var engine = StartLeftFirst();
            var general = engine.State.GetGeneral(PlayerId.Left); // (0,2), 2 atk
            var enemy = engine.Spawn(PlayerId.Right, 1, 2, Tank);

            engine.Attack(general, enemy).AssertAccepted();

            Assert.AreEqual(8, enemy.Hp);
            Assert.AreEqual(24, general.Hp);
        }

        [Test]
        public void CanAttack_AfterMoving()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 2, 2, Tank);
            var enemy = engine.Spawn(PlayerId.Right, 5, 2, Tank);
            engine.Move(unit, 4, 2).AssertAccepted();
            engine.Attack(unit, enemy).AssertAccepted();
        }

        [Test]
        public void CannotMove_AfterAttack_ViaCommand()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 3, 2, Tank);
            var enemy = engine.Spawn(PlayerId.Right, 4, 2, Tank);
            engine.Attack(unit, enemy).AssertAccepted();
            engine.Move(unit, 3, 3).AssertRejected(RuleViolation.UnitAlreadyAttacked);
        }

        // ---------- Запреты ----------

        [Test]
        public void CannotAttack_Twice()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 3, 2, Tank);
            var enemy = engine.Spawn(PlayerId.Right, 4, 2, Tank);
            engine.Attack(unit, enemy).AssertAccepted();
            engine.Attack(unit, enemy).AssertRejected(RuleViolation.UnitAlreadyAttacked);
        }

        [Test]
        public void CannotAttack_NotAdjacent()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 3, 2, Tank);
            var enemy = engine.Spawn(PlayerId.Right, 5, 2, Tank);
            engine.Attack(unit, enemy).AssertRejected(RuleViolation.TargetNotInRange);
            Assert.IsFalse(unit.HasAttacked);
        }

        [Test]
        public void CannotAttack_Ally()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 3, 2, Tank);
            var ally = engine.Spawn(PlayerId.Left, 4, 2, Tank);
            engine.Attack(unit, ally).AssertRejected(RuleViolation.CannotAttackAlly);
        }

        [Test]
        public void CannotAttack_WhenSummoningSick()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 3, 2, Tank, summoningSick: true);
            var enemy = engine.Spawn(PlayerId.Right, 4, 2, Tank);
            engine.Attack(unit, enemy).AssertRejected(RuleViolation.UnitIsSummoningSick);
        }

        [Test]
        public void CannotAttack_WithEnemyUnit()
        {
            var engine = StartLeftFirst();
            var mine = engine.Spawn(PlayerId.Left, 3, 2, Tank);
            var enemy = engine.Spawn(PlayerId.Right, 4, 2, Tank);
            engine.Execute(new AttackCommand(PlayerId.Left, enemy.Id, mine.Id)).AssertRejected(RuleViolation.NotYourUnit);
        }

        [Test]
        public void CannotAttack_UnknownTarget()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 3, 2, Tank);
            engine.Execute(new AttackCommand(PlayerId.Left, unit.Id, new UnitId(999))).AssertRejected(RuleViolation.TargetNotFound);
        }

        // ---------- Подсказки для UI/бота ----------

        [Test]
        public void AttackableTargets_AreAdjacentEnemiesOnly()
        {
            var engine = StartLeftFirst();
            var unit = engine.Spawn(PlayerId.Left, 3, 2, Tank);
            var e1 = engine.Spawn(PlayerId.Right, 4, 2, Tank);
            var e2 = engine.Spawn(PlayerId.Right, 2, 1, Tank);
            engine.Spawn(PlayerId.Left, 3, 3, Tank);  // союзник рядом
            engine.Spawn(PlayerId.Right, 5, 2, Tank); // враг далеко

            var targets = AttackRules.GetAttackableTargets(engine.State, unit);

            CollectionAssert.AreEquivalent(new[] { e1, e2 }, targets);
        }
    }
}
