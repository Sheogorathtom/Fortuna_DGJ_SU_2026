using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Commands
{
    /// <summary>
    /// Атака соседнего врага. Урон и ответный удар одновременны: значения атаки берутся до урона,
    /// защитник отвечает всегда, даже погибая. Смерти и победу обрабатывает StateChecks после команды.
    /// </summary>
    public sealed class AttackCommand : ICommand
    {
        public PlayerId Issuer { get; }
        public UnitId AttackerId { get; }
        public UnitId TargetId { get; }

        public AttackCommand(PlayerId issuer, UnitId attackerId, UnitId targetId)
        {
            Issuer = issuer;
            AttackerId = attackerId;
            TargetId = targetId;
        }

        public ValidationResult Validate(GameContext context)
        {
            var result = CommandGuards.IsIssuersTurn(context, Issuer);
            if (!result.IsValid) return result;

            result = CommandGuards.OwnsUnit(context, Issuer, AttackerId, out var attacker);
            if (!result.IsValid) return result;

            if (attacker.IsSummoningSick) return ValidationResult.Fail(RuleViolation.UnitIsSummoningSick);

            if (attacker.IsStunned) return ValidationResult.Fail(RuleViolation.UnitIsStunned);
            if (attacker.HasAttacked) return ValidationResult.Fail(RuleViolation.UnitAlreadyAttacked);

            if (!context.State.TryGetUnit(TargetId, out var target))
                return ValidationResult.Fail(RuleViolation.TargetNotFound, $"{TargetId} does not exist.");
            if (!AttackRules.IsEnemy(attacker, target))
                return ValidationResult.Fail(RuleViolation.CannotAttackAlly);
            if (!AttackRules.IsInRange(attacker, target))
                return ValidationResult.Fail(RuleViolation.TargetNotInRange, $"{target.Position} is not adjacent to {attacker.Position}.");

            return ValidationResult.Ok;
        }

        public void Execute(GameContext context)
        {
            var attacker = context.State.GetUnit(AttackerId);
            var target = context.State.GetUnit(TargetId);

            attacker.MarkAttacked();
            context.Emit(new UnitAttacked(attacker.Id, target.Id, attacker.Position, target.Position));

            // Фиксируем урон обеих сторон ДО применения — так удар и ответ одновременны.
            int damageToTarget = attacker.Attack;
            // Оглушённый защитник не контратакует (решение пользователя): ответного удара нет.
            bool counters = !target.IsStunned;
            int counterDamage = counters ? target.Attack : 0;

            DamageRules.Deal(context, target, damageToTarget, attacker.Id);
            if (counters) DamageRules.Deal(context, attacker, counterDamage, target.Id);

            // Занять клетку убитого (FIXES_v2 §4): убил атакой и сам выжил. Убитый уходит сразу, чтобы клетка освободилась.
            if (context.Rules.Experimental.OccupyKilledCell && !target.IsAlive && attacker.IsAlive && !target.IsGeneral)
            {
                var cell = target.Position;
                var from = attacker.Position;
                context.State.RemoveUnit(target);
                context.Emit(new UnitDied(target.Id, target.Owner, cell, false));
                context.State.MoveUnit(attacker, cell);
                context.Emit(new UnitMoved(attacker.Id, from, cell, new[] { cell }));
            }
        }
    }
}
