using System.Collections.Generic;
using Fortuna.Core.Cards;
using Fortuna.Core.Commands;

namespace Fortuna.Core.Rules
{
    /// <summary>
    /// Цель и область карты. Чистые функции: команда, подсветка в UI и бот используют одно и то же,
    /// поэтому превью области всегда совпадает с тем, куда реально попадёт эффект.
    /// </summary>
    public static class TargetingRules
    {
        /// <param name="target">Выбранная клетка; null — цель не выбрана.</param>
        public static ValidationResult ValidateTarget(GameState state, PlayerId caster, TargetRequirement requirement, GridPos? target)
        {
            if (!requirement.IsRequired) return ValidationResult.Ok; // лишнюю цель просто игнорируем
            if (!target.HasValue) return ValidationResult.Fail(RuleViolation.TargetRequired);
            if (!requirement.Accepts(state, caster, target.Value))
                return ValidationResult.Fail(RuleViolation.InvalidTarget, $"{target.Value} is not a valid {requirement.Kind} target.");
            return ValidationResult.Ok;
        }

        public static ValidationResult ValidateVariant(CardDefinition definition, int variant) =>
            variant >= 0 && variant < definition.VariantCount
                ? ValidationResult.Ok
                : ValidationResult.Fail(RuleViolation.InvalidVariant, $"{definition.Id} has {definition.VariantCount} variant(s), got {variant}.");

        /// <summary>Клетки, которые можно выбрать целью (пусто, если цели у карты нет).</summary>
        public static List<GridPos> GetValidTargetCells(GameState state, PlayerId caster, TargetRequirement requirement)
        {
            var cells = new List<GridPos>();
            if (!requirement.IsRequired) return cells;
            foreach (var cell in state.Board.AllCells())
                if (requirement.Accepts(state, caster, cell)) cells.Add(cell);
            return cells;
        }

        /// <summary>
        /// Клетки области эффектов карты. Якорь — цель, а без цели — клетка призыва;
        /// у формы без якоря (всё поле) он не нужен.
        /// </summary>
        public static List<GridPos> GetArea(Board board, CardDefinition definition, GridPos? placement, GridPos? target, int variant)
        {
            var area = definition.Area;
            if (area == null) return new List<GridPos>();

            var anchor = definition.Target.IsRequired ? target : placement;
            if (area.UsesAnchor && !anchor.HasValue) return new List<GridPos>();
            return area.GetCells(board, anchor ?? default, variant);
        }
    }
}
