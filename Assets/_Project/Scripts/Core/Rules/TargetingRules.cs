using System.Collections.Generic;
using System.Linq;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;

namespace Fortuna.Core.Rules
{
    /// <summary>Проверка цели карты. Чистые функции: команда, подсветка целей в UI и бот используют одно и то же.</summary>
    public static class TargetingRules
    {
        /// <param name="targetId">UnitId.None — цель не выбрана.</param>
        public static ValidationResult Validate(GameState state, TargetRequirement requirement, UnitId targetId, out Unit target)
        {
            target = null;

            if (requirement.Mode == TargetMode.None) return ValidationResult.Ok; // лишнюю цель просто игнорируем

            if (targetId.IsNone)
                return requirement.Mode == TargetMode.Required
                    ? ValidationResult.Fail(RuleViolation.TargetRequired)
                    : ValidationResult.Ok;

            if (!state.TryGetUnit(targetId, out target))
                return ValidationResult.Fail(RuleViolation.TargetNotFound, $"{targetId} does not exist.");

            if (!requirement.Accepts(target))
            {
                var rejected = target;
                target = null;
                return ValidationResult.Fail(RuleViolation.InvalidTarget, $"{rejected} is not a valid target ({requirement.Filter}).");
            }

            return ValidationResult.Ok;
        }

        public static List<Unit> GetValidTargets(GameState state, TargetRequirement requirement) =>
            requirement.Mode == TargetMode.None
                ? new List<Unit>()
                : state.Units.Where(requirement.Accepts).ToList();
    }
}
