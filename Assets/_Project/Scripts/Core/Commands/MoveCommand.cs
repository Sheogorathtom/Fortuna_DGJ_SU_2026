using Fortuna.Core.Engine;
using Fortuna.Core.Events;
using Fortuna.Core.Rules;

namespace Fortuna.Core.Commands
{
    /// <summary>Переместить своего юнита в свободную достижимую клетку.</summary>
    public sealed class MoveCommand : ICommand
    {
        public PlayerId Issuer { get; }
        public UnitId UnitId { get; }
        public GridPos Target { get; }

        public MoveCommand(PlayerId issuer, UnitId unitId, GridPos target)
        {
            Issuer = issuer;
            UnitId = unitId;
            Target = target;
        }

        public ValidationResult Validate(GameContext context) => Validate(context, out _);

        public void Execute(GameContext context)
        {
            Validate(context, out var path); // путь нужен для события; проверка дешёвая на доске 5×9
            var unit = context.State.GetUnit(UnitId);
            var from = unit.Position;

            context.State.MoveUnit(unit, Target);
            unit.MarkMoved();

            context.Emit(new UnitMoved(unit.Id, from, Target, path.Steps));
        }

        private ValidationResult Validate(GameContext context, out MovePath path)
        {
            path = null;

            var result = CommandGuards.IsIssuersTurn(context, Issuer);
            if (!result.IsValid) return result;

            result = CommandGuards.OwnsUnit(context, Issuer, UnitId, out var unit);
            if (!result.IsValid) return result;

            if (unit.IsSummoningSick) return ValidationResult.Fail(RuleViolation.UnitIsSummoningSick);

            if (unit.IsStunned) return ValidationResult.Fail(RuleViolation.UnitIsStunned);
            if (unit.HasAttacked) return ValidationResult.Fail(RuleViolation.UnitAlreadyAttacked, "A unit cannot move after attacking.");
            if (unit.HasMoved) return ValidationResult.Fail(RuleViolation.UnitAlreadyMoved);

            var board = context.State.Board;
            if (!board.IsInside(Target)) return ValidationResult.Fail(RuleViolation.OutOfBoard, $"{Target} is outside the board.");
            if (!board.IsEmpty(Target)) return ValidationResult.Fail(RuleViolation.CellOccupied, $"{Target} is occupied.");

            path = MovementRules.FindPath(context.State, context.Rules, unit, Target);
            if (path == null)
                return ValidationResult.Fail(RuleViolation.Unreachable, $"{Target} is out of {unit} move range.");

            return ValidationResult.Ok;
        }
    }
}
